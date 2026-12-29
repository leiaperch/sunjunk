import * as THREE from 'three';
import { HEROES } from '../sim/config.js';
import { along, distance } from '../sim/geometry.js';
import { trace } from '../sim/marbles.js';
import { BeastPuppet } from './beast.js';
import { setCoarseness } from './clay.js';
import { Effects } from './effects.js';
import { HeroPuppet } from './heroes.js';
import { sandHeight, World } from './world.js';

const MAX_RATIO = 2;
const MIN_RATIO = 0.8;
const SLOW_FRAME = 1 / 40;
const BUMP_EVERY = 0.07;
const COARSE = 1.45;
const TILT = 0.93;
const FOV = 38;
/** Part de l'écran, du centre vers les bords, où le joueur doit rester. */
const KEEP = 0.45;

/** Rendu d'une partie : caméra, marionnettes, monde et effets. */
export class Stage {
  constructor(canvas, { calm = false } = {}) {
    this.calm = calm;
    this.renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
    this.renderer.toneMapping = THREE.NoToneMapping;
    this.renderer.shadowMap.enabled = true;
    this.renderer.shadowMap.type = THREE.PCFShadowMap;
    this.ratio = Math.min(window.devicePixelRatio || 1, MAX_RATIO);
    this.renderer.setPixelRatio(this.ratio);
    this.camera = new THREE.PerspectiveCamera(FOV, 1, 1, 160);
    this.look = new THREE.Vector3();
    this.shakeLeft = 0;
    this.time = 0;
    this.slow = 0;
    this.resize();
  }

  resize() {
    const w = window.innerWidth;
    const h = window.innerHeight;
    this.renderer.setSize(w, h, false);
    this.camera.aspect = w / h;
    const tall = Math.max(0, 1 - this.camera.aspect);
    this.back = 25 + tall * 15;
    /** En portrait, la vue tourne d'un quart : la piste, qui va vers +x, monte dans l'écran. */
    this.turn = w < h ? Math.PI / 2 : 0;
    this.camera.updateProjectionMatrix();
  }

  load(hunt) {
    this.scene?.traverse((o) => {
      if (o.isMesh) o.geometry.dispose();
    });
    this.scene = new THREE.Scene();
    this.hunt = hunt;
    setCoarseness(COARSE);
    this.world = new World(hunt, this.scene);
    this.beast = new BeastPuppet();
    this.scene.add(this.beast.root);
    this.heroes = hunt.heroes.map((h) => {
      const puppet = new HeroPuppet(h.id);
      this.scene.add(puppet.root);
      return puppet;
    });
    this.effects = new Effects(hunt, this.scene);
    this.bump = 0;
    this.look.set(hunt.heroes[0].x, 0, hunt.heroes[0].z);
    this.placeCamera(1);
  }

  react(e) {
    this.effects.react(e);
    const shakes = { break: 0.7, doorHit: 0.6, stun: 0.45, emerge: 0.7, blast: 0.4, hurt: e.index === 0 ? 0.35 : 0, dash: 0.15, bet: e.won ? 0.6 : 0 };
    if (shakes[e.type] && !this.calm) this.shakeLeft = Math.max(this.shakeLeft, shakes[e.type]);
    if (e.type === 'hit' && e.zone !== 'critter') this.beast.flash(e.weak ? '#fff13a' : '#ffffff', e.weak ? 0.7 : 0.35);
    if (e.type === 'hurt') this.heroes[e.index].flash('#ff2b5e');
    if (e.type === 'flowerHit') this.world.flowers.find((f) => f.flower.x === e.x && f.flower.z === e.z)?.hit();
    if (e.type === 'revive') this.heroes[e.index].flash('#7dff5a');
  }

  /** @param {{angle:number, special:boolean, reach:number}|null} aim visée en cours du joueur */
  update(dt, aim) {
    this.time += dt;
    const { hunt, time } = this;
    this.beast.update(hunt.lizard, dt, time);
    hunt.heroes.forEach((h, i) => {
      const p = this.heroes[i];
      p.pose({ speed: h.speed, swing: h.swing, up: h.up, scrap: h.scrap, armed: h.hasDoor, happy: hunt.stage === 'won' }, dt, time);
      p.root.position.set(h.x, sandHeight(h.x, h.z) + p.lift, h.z);
      p.root.rotation.y = hunt.stage === 'won' ? -Math.PI / 2 - this.turn : -h.angle;
    });
    this.trail(dt);
    this.world.update(dt, time, this.look);
    this.preview(aim);
    this.effects.update(dt, time, this.camera);
    this.placeCamera(Math.min(1, dt * 5));
    this.shakeLeft = Math.max(0, this.shakeLeft - dt * 1.8);
  }

  trail(dt) {
    const { lizard } = this.hunt;
    this.bump += dt;
    if (this.bump < BUMP_EVERY) return;
    this.bump = 0;
    if (lizard.underground) this.effects.puff(lizard, 5, { size: 1.3, speed: 2.5, up: 4, life: 0.9 });
    else if (lizard.attack?.kind === 'charge' && lizard.attack.phase === 'go') this.effects.puff(along(lizard, lizard.angle, -2), 4, { size: 0.9, speed: 3 });
  }

  preview(aim) {
    const { hunt, effects } = this;
    const hero = hunt.player;
    if (!aim || !hero?.up) {
      effects.hideAim();
      return;
    }
    effects.showAim(hero, aim.angle, aimShape(hunt, hero, aim), aim.special || hero.cooldown <= 0);
  }

  placeCamera(k) {
    const hero = this.hunt.player ?? this.hunt.heroes[0];
    const { lizard } = this.hunt;
    const goal = new THREE.Vector3(hero.x, 0, hero.z);
    const gap = distance(hero, lizard);
    if (gap < 24) {
      const half = this.back * Math.tan((FOV * Math.PI) / 360) * KEEP;
      const angle = Math.atan2(lizard.z - hero.z, lizard.x - hero.x) - this.turn;
      const most = Math.min((half * this.camera.aspect) / Math.max(0.01, Math.abs(Math.cos(angle))), half / Math.max(0.01, Math.abs(Math.sin(angle))));
      goal.lerp(new THREE.Vector3(lizard.x, 0, lizard.z), Math.min(0.32, most / Math.max(gap, 0.1)));
    }
    this.look.lerp(goal, k);
    const ax = -Math.sin(this.turn);
    const az = Math.cos(this.turn);
    const away = Math.cos(TILT) * this.back;
    this.camera.position.set(this.look.x + ax * away, Math.sin(TILT) * this.back, this.look.z + az * away);
    this.camera.lookAt(this.look.x - ax * 0.6, 0.8, this.look.z - az * 0.6);
    if (this.shakeLeft > 0) {
      const s = this.shakeLeft * this.shakeLeft;
      this.camera.position.x += Math.sin(this.time * 71) * s;
      this.camera.position.y += Math.sin(this.time * 83) * s;
    }
  }

  /** Point du sol sous un point de l'écran. */
  ground(px, py) {
    const ray = new THREE.Raycaster();
    ray.setFromCamera(new THREE.Vector2((px / window.innerWidth) * 2 - 1, 1 - (py / window.innerHeight) * 2), this.camera);
    const at = ray.ray.intersectPlane(new THREE.Plane(new THREE.Vector3(0, 1, 0), 0), new THREE.Vector3());
    return at ? { x: at.x, z: at.z } : null;
  }

  /** Position écran d'un point du monde. */
  project(x, y, z) {
    const v = new THREE.Vector3(x, y, z).project(this.camera);
    return { x: ((v.x + 1) / 2) * window.innerWidth, y: ((1 - v.y) / 2) * window.innerHeight, seen: Math.abs(v.x) < 1 && Math.abs(v.y) < 1 && v.z < 1 };
  }

  /** Baisse la définition quand l'appareil peine. */
  adapt(dt) {
    this.slow = dt > SLOW_FRAME ? this.slow + 1 : Math.max(0, this.slow - 0.5);
    if (this.slow < 40 || this.ratio <= MIN_RATIO) return;
    this.slow = 0;
    this.ratio = Math.max(MIN_RATIO, this.ratio * 0.8);
    this.renderer.setPixelRatio(this.ratio);
    this.resize();
  }

  render() { this.renderer.render(this.scene, this.camera); }
}

function aimShape(hunt, hero, aim) {
  const { special } = aim;
  const spec = special ? HEROES[hero.id].super : hero.weapon;
  if (hero.id === 'carom') {
    const touch = (m) => hunt.lizard.underground ? null
      : hunt.lizard.circles().find((c) => distance(c, m) < c.r + m.radius)?.part;
    const shot = trace(along(hero, aim.angle, 0.9), aim.angle, spec, hunt.solids, hunt.door, touch);
    const good = special ? shot.bounces > 0 && shot.part === hunt.lizard.weakSpot().part : Boolean(shot.part);
    return { points: shot.points, good };
  }
  if (special && hero.id === 'roz') return { at: along(hero, aim.angle, 1.6), r: 1.7 };
  if (special && hero.id === 'drip') return { at: along(hero, aim.angle, Math.min(aim.reach, spec.reach)), r: spec.radius };
  return { fan: spec.half, range: spec.range + 0.6 };
}
