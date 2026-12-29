import * as THREE from 'three';
import { LIZARD } from '../sim/config.js';
import { distance } from '../sim/geometry.js';
import { flatMaterial, paintMaterial } from './paint.js';
import { critterGeometry } from './beast.js';
import { doorGeometry, scrapGeometry } from './heroes.js';

const PUFFS = 220;
const SAND = ['#ffc1b0', '#ffd79a', '#ff9fb4'];
const TEAM = { roz: '#ff8a2a', magpie: '#3f62ff', carom: '#ff2e88', drip: '#2fdc9a' };
const PAINT = ['#4ce8a8', '#ffd21f', '#ff5fa8', '#29c7ff'];
const FLAT = -Math.PI / 2;
const UNIT = new THREE.Vector3(1, 1, 1);

/** Étoile d'impact à branches inégales, façon bande dessinée. */
function burstGeometry(points = 9) {
  const shape = new THREE.Shape();
  for (let i = 0; i <= points * 2; i += 1) {
    const a = (i / (points * 2)) * Math.PI * 2;
    const r = i % 2 ? 0.42 : 0.85 + ((i * 7) % 5) * 0.07;
    if (i) shape.lineTo(Math.cos(a) * r, Math.sin(a) * r);
    else shape.moveTo(Math.cos(a) * r, Math.sin(a) * r);
  }
  return new THREE.ShapeGeometry(shape);
}

/** Tache de peinture aux bords ronds. */
function splatGeometry(seed) {
  const shape = new THREE.Shape();
  const steps = 72;
  for (let i = 0; i <= steps; i += 1) {
    const a = (i / steps) * Math.PI * 2;
    const r = 0.86 + Math.sin(a * 5 + seed) * 0.09 + Math.sin(a * 9 + seed * 2) * 0.06;
    if (i) shape.lineTo(Math.cos(a) * r, Math.sin(a) * r);
    else shape.moveTo(Math.cos(a) * r, Math.sin(a) * r);
  }
  return new THREE.ShapeGeometry(shape, 1).rotateX(FLAT);
}

/** Secteur ou bande posés au sol, tournés vers +x. */
const laneGeometry = () => new THREE.PlaneGeometry(1, 2).rotateX(FLAT).translate(0.5, 0, 0);
const fanGeometry = (half) => new THREE.CircleGeometry(1, 40, -half, half * 2).rotateX(FLAT);

/** Une forme au sol avec son contour et son remplissage qui progresse. */
class Warning {
  constructor(geometry, group, color = '#ff2b5e') {
    this.base = new THREE.Mesh(geometry, flatMaterial(color, 0.28));
    this.fill = new THREE.Mesh(geometry, flatMaterial(color, 0.5));
    this.edge = new THREE.LineSegments(new THREE.EdgesGeometry(geometry, 30), new THREE.LineBasicMaterial({ color: '#fff3c4' }));
    this.group = new THREE.Group();
    this.group.add(this.base, this.fill, this.edge);
    this.group.position.y = 0.09;
    this.fill.position.y = 0.02;
    this.edge.position.y = 0.03;
    this.group.visible = false;
    group.add(this.group);
  }

  show({ x, z }, angle, sx, sz, progress, along = false) {
    this.group.visible = true;
    this.group.position.set(x, 0.09, z);
    this.group.rotation.y = -angle;
    this.group.scale.set(sx, 1, sz);
    this.fill.scale.set(Math.max(0.01, progress), 1, along ? 1 : Math.max(0.01, progress));
  }

  hide() { this.group.visible = false; }
}

/** Garde une réserve d'objets et en montre autant que nécessaire. */
class Pool {
  constructor(make, group) {
    this.make = make;
    this.group = group;
    this.items = [];
  }

  sync(list, apply) {
    while (this.items.length < list.length) {
      const item = this.make(this.items.length);
      this.group.add(item);
      this.items.push(item);
    }
    this.items.forEach((item, i) => {
      item.visible = i < list.length;
      if (item.visible) apply(item, list[i], i);
    });
  }
}

export class Effects {
  #puffs = [];
  #bursts = [];
  #m = new THREE.Matrix4();
  #q = new THREE.Quaternion();
  #c = new THREE.Color();

  constructor(hunt, scene) {
    this.hunt = hunt;
    this.group = new THREE.Group();
    scene.add(this.group);
    const puff = paintMaterial({ rim: 0.6, vertexColors: false });
    this.cloud = new THREE.InstancedMesh(new THREE.IcosahedronGeometry(1, 2), puff, PUFFS);
    this.cloud.frustumCulled = false;
    this.cloud.count = 0;
    this.cloud.setColorAt(0, new THREE.Color());
    this.group.add(this.cloud);
    this.lane = new Warning(laneGeometry(), this.group);
    this.fan = new Warning(fanGeometry(LIZARD.sweep.half), this.group);
    const shared = {
      disc: new THREE.CircleGeometry(1, 36).rotateX(FLAT),
      ring: new THREE.RingGeometry(0.9, 1, 40).rotateX(FLAT),
      ball: new THREE.SphereGeometry(1, 16, 12),
      burst: burstGeometry(),
      critter: critterGeometry(),
      door: doorGeometry(),
      splats: [0, 1.7, 3.1, 4.6].map(splatGeometry),
      scraps: [0, 1, 2, 3, 4].map(scrapGeometry),
    };
    this.shared = shared;
    const mesh = (g, m) => new THREE.Mesh(g, m);
    this.targets = new Pool(() => {
      const g = new THREE.Group();
      g.add(mesh(shared.disc, flatMaterial('#ff2b5e', 0.3)), mesh(shared.disc, flatMaterial('#ff2b5e', 0.5)), mesh(shared.ring, flatMaterial('#fff3c4', 0.95)));
      return g;
    }, this.group);
    this.globs = new Pool(() => mesh(shared.ball, paintMaterial({ vertexColors: false, color: '#c04dff' })), this.group);
    this.puddles = new Pool((i) => mesh(shared.splats[i % 4], flatMaterial('#8a2be2', 0.72)), this.group);
    this.paints = new Pool((i) => mesh(shared.splats[i % 4], flatMaterial(PAINT[i % 4], 0.85)), this.group);
    this.marbles = new Pool(() => mesh(shared.ball, paintMaterial({ vertexColors: false, rim: 2 })), this.group);
    this.scraps = new Pool((i) => mesh(shared.scraps[i % 5], paintMaterial()), this.group);
    this.critters = new Pool(() => {
      const m = mesh(shared.critter, paintMaterial());
      m.castShadow = true;
      return m;
    }, this.group);
    this.stars = new Pool(() => mesh(shared.burst, flatMaterial('#ffffff', 0.98)), this.group);
    this.door = mesh(shared.door, paintMaterial());
    this.door.scale.set(1.7, 1.7, 2.5);
    this.door.castShadow = true;
    this.door.visible = false;
    this.group.add(this.door);
    this.markers = hunt.heroes.map((h) => {
      const ring = mesh(shared.ring, flatMaterial(h === hunt.player ? '#ffffff' : TEAM[h.id], h === hunt.player ? 0.95 : 0.6));
      this.group.add(ring);
      return ring;
    });
    this.aim = this.makeAim();
    this.weak = mesh(new THREE.ConeGeometry(0.55, 1.1, 4).rotateX(Math.PI), new THREE.MeshBasicMaterial({ color: '#fff13a' }));
    this.group.add(this.weak);
  }

  makeAim() {
    const line = new THREE.Mesh(new THREE.BufferGeometry(), flatMaterial('#ffffff', 0.8));
    line.frustumCulled = false;
    const disc = new THREE.Mesh(this.shared.disc, flatMaterial('#ffffff', 0.35));
    this.group.add(line, disc);
    line.visible = false;
    disc.visible = false;
    return { line, disc, fans: new Map() };
  }

  puff({ x, z }, count, { color, y = 0.4, size = 0.5, speed = 4, up = 3, life = 0.7, angle = null, spread = Math.PI } = {}) {
    for (let i = 0; i < count; i += 1) {
      if (this.#puffs.length >= PUFFS) this.#puffs.shift();
      const a = angle === null ? Math.random() * Math.PI * 2 : angle + (Math.random() - 0.5) * spread;
      const v = speed * (0.4 + Math.random() * 0.8);
      const list = color ?? SAND;
      this.#puffs.push({
        x, y, z, vx: Math.cos(a) * v, vz: Math.sin(a) * v, vy: up * Math.random(),
        s: size * (0.6 + Math.random() * 0.7), t: 0, life: life * (0.7 + Math.random() * 0.6),
        color: Array.isArray(list) ? list[Math.floor(Math.random() * list.length)] : list,
      });
    }
  }

  burst({ x, z }, color, size, y = 1.6) {
    this.#bursts.push({ x, y, z, color, size, t: 0, life: 0.16, turn: Math.random() * 6 });
  }

  /** @param {number} dt durée de l'image @param {number} time horloge @param {THREE.Camera} camera */
  update(dt, time, camera) {
    this.updatePuffs(dt);
    this.updateWarnings();
    const { hunt } = this;
    this.targets.sync(hunt.spits, (g, s) => {
      g.position.set(s.x, 0.1, s.z);
      g.scale.setScalar(LIZARD.spit.radius);
      g.children[1].scale.setScalar(Math.max(0.01, s.t / s.flight));
      g.children[1].position.y = 0.01;
    });
    this.globs.sync(hunt.spits, (m, s) => {
      const k = s.t / s.flight;
      m.position.set(s.from.x + (s.x - s.from.x) * k, 1.8 + Math.sin(k * Math.PI) * 4 - k * 1.6, s.from.z + (s.z - s.from.z) * k);
      m.scale.set(0.42, 0.42 + Math.sin(time * 20) * 0.06, 0.42);
    });
    const spread = (p) => Math.min(1, p.t * 8) * Math.min(1, (p.life - p.t) * 2.5);
    this.puddles.sync(hunt.puddles, (m, p, i) => {
      m.position.set(p.x, 0.07 + i * 0.002, p.z);
      m.scale.setScalar(Math.max(0.01, p.r * spread({ t: p.t, life: LIZARD.spit.puddle })) * (1 + Math.sin(time * 5 + i) * 0.03));
    });
    this.paints.sync(hunt.paints, (m, p, i) => {
      m.position.set(p.x, 0.055 + i * 0.002, p.z);
      m.rotation.y = p.x * 3;
      m.scale.setScalar(Math.max(0.01, p.r * 1.12 * spread({ t: p.t, life: p.duration })));
    });
    this.marbles.sync(hunt.marbles, (m, p) => {
      m.position.set(p.x, 0.9, p.z);
      m.scale.setScalar(p.radius * (p.lucky ? 1.2 : 1 + p.bounces * 0.28));
      m.material.color.set(p.lucky ? '#ffd21f' : ['#29c7ff', '#7dff5a', '#ffd21f', '#ff4f4f'][Math.min(3, p.bounces)]);
    });
    this.scraps.sync(hunt.scraps, (m, s, i) => {
      m.position.set(s.x, 0.55 + Math.sin(time * 3 + i) * 0.12, s.z);
      m.rotation.set(0.5, time * 1.6 + i, 0);
      m.scale.setScalar(1.7);
    });
    this.critters.sync(hunt.critters, (m, c) => {
      const hop = Math.abs(Math.sin(time * 9 + c.x));
      m.position.set(c.x, hop * 0.22 + (c.bite > 0 ? 0.35 : 0), c.z);
      m.rotation.y = -c.angle;
      m.scale.set(1, c.bite > 0 ? 0.75 : 1, 1);
    });
    this.updateBursts(dt, camera);
    this.updateDoor(dt);
    this.updateMarkers(time);
  }

  updatePuffs(dt) {
    this.#puffs = this.#puffs.filter((p) => p.t < p.life);
    this.#puffs.forEach((p, i) => {
      p.t += dt;
      p.x += p.vx * dt;
      p.z += p.vz * dt;
      p.y = Math.max(p.s * 0.3, p.y + p.vy * dt);
      const drag = Math.exp(-3.2 * dt);
      p.vx *= drag;
      p.vz *= drag;
      p.vy *= drag;
      const k = p.t / p.life;
      const s = p.s * Math.min(1, k * 7) * (1 - k * k);
      this.#m.compose(new THREE.Vector3(p.x, p.y, p.z), this.#q, UNIT.clone().multiplyScalar(Math.max(0.001, s)));
      this.cloud.setMatrixAt(i, this.#m);
      this.cloud.setColorAt(i, this.#c.set(p.color));
    });
    this.cloud.count = this.#puffs.length;
    this.cloud.instanceMatrix.needsUpdate = true;
    this.cloud.instanceColor.needsUpdate = true;
  }

  updateWarnings() {
    const { lizard } = this.hunt;
    const a = lizard.attack;
    const k = a?.phase === 'windup' ? Math.min(1, a.t / a.windup) : 0;
    this.lane.hide();
    this.fan.hide();
    if (!k) return;
    if (a.kind === 'charge') this.lane.show(lizard, a.angle, a.reach + 2.5, a.half + 0.5, k, true);
    if (a.kind === 'sweep') this.fan.show(lizard, lizard.angle + Math.PI, a.radius, a.radius, k);
  }

  updateBursts(dt, camera) {
    for (const b of this.#bursts) b.t += dt;
    this.#bursts = this.#bursts.filter((b) => b.t < b.life);
    this.stars.sync(this.#bursts, (m, b) => {
      m.position.set(b.x, b.y, b.z);
      m.quaternion.copy(camera.quaternion);
      m.rotateZ(b.turn);
      m.scale.setScalar(b.size * (0.6 + Math.min(1, (b.t / b.life) * 2) * 0.6));
      m.material.color.set(b.color);
      m.renderOrder = 5;
      m.material.depthTest = false;
    });
  }

  updateDoor(dt) {
    const { door } = this.hunt;
    if (door && !this.door.visible) this.door.position.y = 4;
    this.door.visible = Boolean(door);
    if (!door) return;
    this.door.position.set(door.x, this.door.position.y + (1.15 - this.door.position.y) * Math.min(1, dt * 18), door.z);
    this.door.rotation.y = -door.angle;
  }

  updateMarkers(time) {
    const { heroes, lizard } = this.hunt;
    this.markers.forEach((ring, i) => {
      const h = heroes[i];
      ring.position.set(h.x, 0.1, h.z);
      ring.scale.setScalar((h.r + 0.45) * (h.ready && h.up ? 1.15 + Math.sin(time * 8) * 0.12 : 1));
    });
    const spot = lizard.underground || ['bask', 'dead', 'dig', 'emerge'].includes(lizard.state) ? null : weakMark(lizard);
    this.weak.visible = Boolean(spot);
    if (!spot) return;
    this.weak.position.set(spot.x, spot.y + Math.sin(time * 7) * 0.2, spot.z);
    this.weak.rotation.y = time * 3;
  }

  /** Aperçu de visée. `shape` : {fan, range}, {points} ou {at, r}. */
  showAim(hero, angle, shape, ready = true) {
    const { line, disc, fans } = this.aim;
    this.hideAim();
    const color = ready ? '#ffffff' : '#c9b8e8';
    if (shape.points) {
      line.visible = true;
      line.geometry.dispose();
      line.geometry = ribbon(shape.points, 0.16);
      line.material.color.set(shape.good ? '#fff13a' : color);
    }
    if (shape.fan) {
      const key = shape.fan.toFixed(2);
      if (!fans.has(key)) {
        const m = new THREE.Mesh(fanGeometry(shape.fan), flatMaterial('#ffffff', 0.32));
        this.group.add(m);
        fans.set(key, m);
      }
      const m = fans.get(key);
      m.visible = true;
      m.position.set(hero.x, 0.12, hero.z);
      m.rotation.y = -angle;
      m.scale.setScalar(shape.range);
      m.material.color.set(color);
    }
    if (shape.at) {
      disc.visible = true;
      disc.position.set(shape.at.x, 0.12, shape.at.z);
      disc.scale.setScalar(shape.r);
    }
  }

  hideAim() {
    this.aim.line.visible = false;
    this.aim.disc.visible = false;
    for (const m of this.aim.fans.values()) m.visible = false;
  }

  /** Réagit aux événements visuels de la simulation. */
  react(e) {
    const at = { x: e.x, z: e.z };
    const near = distance(at, this.hunt.lizard) < 9;
    ({
      roar: () => this.puff(at, 26, { size: 0.8, speed: 9 }),
      dig: () => this.puff(at, 40, { size: 1.1, speed: 9, up: 7 }),
      under: () => this.puff(at, 30, { size: 1.2, speed: 7, up: 8 }),
      emerge: () => this.puff(at, 60, { size: 1.3, speed: 12, up: 9, life: 1.1 }),
      burrow: () => this.puff(at, 10, { size: 0.5, up: 5 }),
      dash: () => this.puff(at, 24, { size: 0.9, speed: 6 }),
      sweep: () => this.puff(at, 26, { size: 0.7, speed: 12, angle: e.angle + Math.PI, spread: LIZARD.sweep.half * 2 }),
      stun: () => { this.puff(at, 26, { size: 0.9, speed: 8 }); this.burst(at, '#fff13a', 3.4, 3); },
      hit: () => { this.burst(at, e.weak ? '#fff13a' : '#ffffff', e.weak ? 1.9 : 1.15, near ? 1.7 : 1); if (e.weak) this.puff(at, 5, { color: ['#fff13a', '#ff9d3a'], size: 0.26, speed: 8, y: 1.6, up: 6 }); },
      clang: () => { this.burst(at, '#ffb14a', 0.9, 2.1); this.puff(at, 2, { color: ['#ffd23a', '#fff3c4'], size: 0.14, speed: 9, y: 2, up: 6, life: 0.35 }); },
      break: () => { this.burst(at, '#ffffff', 5, 2.4); this.puff(at, 46, { color: ['#ffd23a', '#ff7a1f', '#fff3c4', '#ff4fa0'], size: 0.45, speed: 14, y: 2, up: 12, life: 1.2 }); },
      hurt: () => this.burst(at, '#ff2b5e', 1.5, 1.2),
      down: () => this.puff(at, 14, { size: 0.5 }),
      revive: () => this.puff(at, 16, { color: ['#7dff5a', '#fff3c4'], size: 0.3, up: 7 }),
      splash: () => this.puff(at, 14, { color: ['#b04dff', '#8a2be2'], size: 0.36, speed: 6, up: 5 }),
      blocked: () => { this.burst(at, '#6fe8ff', 2, 1.4); },
      door: () => this.puff(at, 18, { size: 0.6, speed: 6 }),
      doorHit: () => { this.burst(at, '#ffffff', 4.2, 1.8); this.puff(at, 22, { color: ['#ff7a1f', '#19b8a6'], size: 0.3, speed: 11, y: 1.5, up: 8 }); },
      blast: () => { this.burst(at, '#ffd23a', 4, 1.4); this.puff(at, 34, { color: PAINT, size: 0.42, speed: 17, y: 1.2, angle: e.angle, spread: 1.6, up: 5 }); },
      paint: () => this.puff(at, e.r > 3 ? 40 : 6, { color: PAINT, size: e.r > 3 ? 0.45 : 0.22, speed: e.r > 3 ? 9 : 4, up: e.r > 3 ? 9 : 4 }),
      bounce: () => this.burst(at, '#6fe8ff', 0.7 + e.count * 0.2, 0.9),
      bet: () => this.burst(at, e.won ? '#fff13a' : '#8a7ab0', e.won ? 5 : 1.6, 2),
      scrap: () => this.puff(at, 7, { color: PAINT, size: 0.2, up: 6 }),
      cactus: () => this.puff(at, 14, { color: ['#38d6a0', '#6fe8ff'], size: 0.28, up: 7 }),
      pop: () => { this.burst(at, '#ffd23a', 2.2, 0.8); this.puff(at, 14, { color: ['#ffb02e', '#ff7a3a', '#fff3c4'], size: 0.4, speed: 7, up: 5 }); },
      flowerHit: () => { this.burst(at, '#7dff5a', 1.7, 1); this.puff(at, 6, { color: ['#ffd23a'], size: 0.2, up: 7 }); },
      flowerDown: () => this.puff(at, 22, { color: ['#8a5cf0', '#c9a4ff'], size: 0.5, speed: 8 }),
    })[e.type]?.();
  }
}

/** Où poser la flèche quand une partie est vraiment fragile. */
function weakMark(lizard) {
  const c = lizard.circles();
  if (lizard.coreOpen) return { ...c[1], y: 4.6 };
  if (lizard.horns.left && lizard.empty) return { ...c[0], y: 4.4 };
  if (!lizard.tail.broken && (lizard.tailDown > 0 || lizard.state === 'stun')) return { ...c[2], y: 2.7 };
  return null;
}

/** Ruban plat le long d'une ligne brisée. */
function ribbon(points, width) {
  const pos = [];
  for (let i = 0; i < points.length - 1; i += 1) {
    const a = points[i];
    const b = points[i + 1];
    const length = distance(a, b) || 1;
    const nx = (-(b.z - a.z) / length) * width;
    const nz = ((b.x - a.x) / length) * width;
    const y = 0.13;
    pos.push(a.x + nx, y, a.z + nz, b.x + nx, y, b.z + nz, b.x - nx, y, b.z - nz);
    pos.push(a.x + nx, y, a.z + nz, b.x - nx, y, b.z - nz, a.x - nx, y, a.z - nz);
  }
  return new THREE.BufferGeometry().setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
}

export const heroColor = (id) => TEAM[id];
