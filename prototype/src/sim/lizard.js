import { HUNT, LIZARD, MAP } from './config.js';
import { along, angleGap, angleTo, clamp, confine, distance, pushOut, turnToward } from './geometry.js';

const EMPTY = 0.06;
const FULL = 0.9;
const SHADE_PATIENCE = 5.5;
const UNDERGROUND_SPEED = 7.5;
const TUNNEL = [{ x: 14, z: 0 }, { x: 50, z: -3 }, { x: 64, z: -3 }];

/** Le lézard : états, attaques et parties cassables. */
export class Lizard {
  constructor(hunt, { x, z, angle, hp }) {
    this.hunt = hunt;
    this.x = x;
    this.z = z;
    this.r = 1.9;
    this.angle = angle;
    this.hp = hp;
    this.maxHp = hp;
    this.sun = 1;
    this.state = 'bask';
    this.t = 0;
    this.pause = 1;
    this.attack = null;
    this.target = null;
    this.retarget = 0;
    this.tailDown = 0;
    this.shadeTime = 0;
    this.horns = { left: 2, hp: LIZARD.hornHp };
    this.tail = { broken: false, hp: LIZARD.tailHp };
    this.coreShown = false;
    this.moving = 0;
  }

  get empty() { return this.sun <= EMPTY; }
  get full() { return this.sun >= FULL; }
  get underground() { return this.state === 'under'; }
  get coreOpen() { return this.coreShown && (this.empty || this.state === 'stun'); }

  /** Cercles de contact, de la tête à la queue. */
  circles() {
    const at = (d, r, part) => ({ ...along(this, this.angle, d), r, part });
    const list = [
      at(3, 1.15, this.horns.left ? 'horns' : 'head'),
      at(0, this.r, 'body'),
      at(-2.7, 1.1, 'tail'),
    ];
    if (!this.tail.broken) list.push(at(-4.6, 0.75, 'tail'));
    return list;
  }

  enter(state) {
    this.state = state;
    this.t = 0;
    this.attack = null;
    this.moving = 0;
  }

  wake() {
    if (this.state !== 'bask') return;
    this.enter('hunt');
    this.pause = 1.2;
    this.hunt.emit('roar', this);
  }

  stun(duration, cause) {
    if (this.underground || this.state === 'dead') return;
    this.enter('stun');
    this.stunFor = duration;
    this.hunt.emit('stun', { x: this.x, z: this.z, cause });
  }

  leave() {
    this.enter('dig');
    this.hunt.emit('dig', this);
  }

  step(dt) {
    this.t += dt;
    this.tailDown = Math.max(0, this.tailDown - dt);
    this.updateSun(dt);
    const act = {
      hunt: () => this.prowl(dt),
      seekSun: () => this.seekSun(dt),
      attack: () => this.runAttack(dt),
      stun: () => { if (this.t >= this.stunFor) this.resume(1); },
      dig: () => { if (this.t >= 0.9) this.goUnder(); },
      under: () => this.tunnel(dt),
      emerge: () => { if (this.t >= 1) this.resume(0.8); },
    }[this.state];
    act?.();
    if (!this.underground) {
      confine(this, this.r, [this.hunt.region]);
      if (this.state !== 'attack') pushOut(this, this.r, this.hunt.solids);
    }
  }

  updateSun(dt) {
    if (this.underground || this.state === 'dead') return;
    const shaded = this.hunt.inShade(this);
    if (shaded) {
      this.sun = Math.max(0, this.sun - dt / LIZARD.drainTime);
      this.shadeTime = this.empty ? this.shadeTime + dt : 0;
      return;
    }
    this.shadeTime = 0;
    if (this.state === 'stun') return;
    const wasFull = this.full;
    const final = this.hunt.stage === 'final' ? 1.6 : 1;
    const weaker = this.horns.left ? 1 : 0.6;
    this.sun = Math.min(1, this.sun + (dt / LIZARD.chargeTime) * final * weaker);
    if (!wasFull && this.full) this.hunt.emit('sunFull', this);
  }

  resume(pause) {
    this.enter('hunt');
    this.pause = pause;
  }

  chooseTarget(dt) {
    this.retarget -= dt;
    if (this.target?.up && this.retarget > 0) return;
    this.retarget = 3.5;
    let best = 0;
    this.target = null;
    for (const hero of this.hunt.heroes) {
      if (!hero.up) continue;
      const score = hero.spec.threat / (distance(this, hero) + 4);
      if (score > best) {
        best = score;
        this.target = hero;
      }
    }
  }

  walk(to, dt, factor = 1) {
    const goal = angleTo(this, to);
    this.angle = turnToward(this.angle, goal, LIZARD.turn * dt);
    const mood = this.full ? 1.25 : this.empty ? 0.72 : 1;
    const facing = Math.max(0, Math.cos(angleGap(this.angle, goal)));
    const v = LIZARD.speed * mood * factor * facing;
    this.x += Math.cos(this.angle) * v * dt;
    this.z += Math.sin(this.angle) * v * dt;
    this.moving = v;
  }

  prowl(dt) {
    this.chooseTarget(dt);
    this.moving = 0;
    if (!this.target) return;
    if (this.shadeTime > SHADE_PATIENCE) {
      this.enter('seekSun');
      return;
    }
    if (distance(this, this.target) > 4.2) this.walk(this.target, dt);
    else this.angle = turnToward(this.angle, angleTo(this, this.target), LIZARD.turn * 0.6 * dt);
    this.pause -= dt * (this.full ? 1.25 : this.empty ? 0.75 : 1);
    if (this.pause <= 0) this.startAttack();
  }

  seekSun(dt) {
    const flower = this.hunt.shadeOver(this);
    if (!flower || this.t > 4) {
      this.shadeTime = 0;
      this.resume(0.6);
      return;
    }
    const exit = along(this, angleTo(flower.shade, this), 6);
    this.walk(exit, dt, 1.5);
  }

  startAttack() {
    const { rng, heroes } = this.hunt;
    const gap = distance(this, this.target);
    const behind = heroes.some((h) => h.up && this.inSweep(h, LIZARD.sweep.radius - 0.8));
    const weights = {
      sweep: behind ? 3 : 0,
      charge: gap > 4.5 ? 3 : 1.4,
      spit: gap > 3 ? 1.6 : 0.8,
    };
    let roll = rng() * (weights.sweep + weights.charge + weights.spit);
    const kind = Object.keys(weights).find((k) => (roll -= weights[k]) <= 0) ?? 'charge';
    this.enter('attack');
    this[kind]();
  }

  inSweep(p, radius) {
    if (distance(this, p) > radius) return false;
    return Math.abs(angleGap(this.angle + Math.PI, angleTo(this, p))) < LIZARD.sweep.half;
  }

  charge(again = false) {
    const c = LIZARD.charge;
    this.attack = {
      kind: 'charge', phase: 'windup', again, angle: this.angle, t: 0,
      windup: again ? c.again : c.windup, reach: c.reach,
      half: this.full || again ? c.halfFull : c.half,
      left: c.reach, struck: new Set(),
    };
    this.hunt.emit('windup', { kind: 'charge', x: this.x, z: this.z });
  }

  sweep() {
    this.attack = {
      kind: 'sweep', phase: 'windup', t: 0, windup: LIZARD.sweep.windup,
      radius: this.full ? LIZARD.sweep.radiusFull : LIZARD.sweep.radius,
    };
    this.hunt.emit('windup', { kind: 'sweep', x: this.x, z: this.z });
  }

  spit() {
    this.attack = { kind: 'spit', phase: 'windup', t: 0, windup: LIZARD.spit.windup };
    this.hunt.emit('windup', { kind: 'spit', x: this.x, z: this.z });
  }

  runAttack(dt) {
    const a = this.attack;
    a.t += dt;
    if (a.phase === 'windup') {
      if (a.kind === 'charge' && a.t < a.windup * 0.4 && this.target?.up) {
        this.angle = turnToward(this.angle, angleTo(this, this.target), 5 * dt);
        a.angle = this.angle;
      }
      if (a.t >= a.windup) this.release(a);
      return;
    }
    if (a.kind === 'charge') this.dash(a, dt);
    else if (a.t >= a.recover) this.resume(1.3);
  }

  release(a) {
    a.phase = 'go';
    a.t = 0;
    if (a.kind === 'charge') {
      this.hunt.emit('dash', this);
      return;
    }
    if (a.kind === 'sweep') {
      this.hunt.emit('sweep', { x: this.x, z: this.z, radius: a.radius, angle: this.angle });
      for (const hero of this.hunt.heroes) {
        if (hero.up && this.inSweep(hero, a.radius)) this.hunt.hurt(hero, LIZARD.sweep.damage, this);
      }
      this.tailDown = LIZARD.sweep.down;
      a.recover = LIZARD.sweep.down;
      return;
    }
    this.hunt.launchSpits(this);
    a.recover = 0.9;
  }

  dash(a, dt) {
    const step = LIZARD.charge.speed * dt;
    this.x += Math.cos(a.angle) * step;
    this.z += Math.sin(a.angle) * step;
    a.left -= step;
    this.moving = LIZARD.charge.speed;
    for (const hero of this.hunt.heroes) {
      if (!hero.up || a.struck.has(hero)) continue;
      if (distance(along(this, a.angle, 1.6), hero) < a.half + 0.9) {
        a.struck.add(hero);
        this.hunt.hurt(hero, LIZARD.charge.damage, this, a.angle);
      }
    }
    if (this.hunt.doorBlocks(along(this, a.angle, 2.4), 1.2)) {
      this.hunt.breakDoor();
      this.stun(LIZARD.stunDoor, 'door');
      return;
    }
    const nose = { ...along(this, a.angle, 1.6) };
    if (pushOut(nose, 1.5, this.hunt.rocks)) {
      this.stun(LIZARD.stun, 'rock');
      return;
    }
    const edge = confine({ x: this.x, z: this.z }, this.r, [this.hunt.region]);
    if (edge || a.left <= 0) this.endDash(a);
  }

  endDash(a) {
    if (this.full && !a.again && this.target?.up) {
      this.enter('attack');
      this.angle = turnToward(this.angle, angleTo(this, this.target), 1.6);
      this.charge(true);
      return;
    }
    this.resume(1.4);
  }

  goUnder() {
    this.enter('under');
    this.leg = 0;
    this.hunt.emit('under', this);
  }

  tunnel(dt) {
    const goal = TUNNEL[Math.min(this.leg, TUNNEL.length - 1)];
    const d = distance(this, goal);
    if (d > 0.5) {
      const a = angleTo(this, goal);
      this.angle = a;
      const step = Math.min(d, UNDERGROUND_SPEED * dt);
      this.x += Math.cos(a) * step;
      this.z += Math.sin(a) * step;
      return;
    }
    if (this.leg < TUNNEL.length - 1) {
      this.leg += 1;
      return;
    }
    if (this.hunt.someoneIn(MAP.ruins) || this.t > HUNT.chaseMax + 8) {
      this.enter('emerge');
      this.sun = 0.5;
      this.angle = Math.PI;
      this.hunt.arriveInRuins();
    }
  }

  /** Applique un coup. Renvoie les dégâts réels et l'effet sur la partie. */
  receive({ part, damage, shooter }) {
    if (this.underground || this.state === 'dead' || this.state === 'emerge') return null;
    this.wake();
    const down = this.state === 'stun';
    const zone = part === 'body' && this.coreOpen && (shooter || down) ? 'core' : part;
    const result = { zone, weak: false, blocked: false, broke: null };
    let factor = this.empty || down ? 1.2 : 0.8;
    if (zone === 'horns') {
      if (this.empty) {
        result.weak = true;
        factor = 1.35;
      } else {
        result.blocked = true;
        factor = 0.35;
      }
    } else if (zone === 'tail' && !this.tail.broken && (this.tailDown > 0 || down)) {
      result.weak = true;
      factor = 1.35;
    } else if (zone === 'core') {
      result.weak = true;
      factor = 1.7;
    }
    if (result.weak && shooter) factor *= shooter;
    result.amount = Math.round(damage * factor);
    this.hp = Math.max(0, this.hp - result.amount);
    if (result.weak) result.broke = this.wear(zone, result.amount);
    return result;
  }

  wear(zone, amount) {
    if (zone === 'horns') {
      this.horns.hp -= amount;
      if (this.horns.hp > 0) return null;
      this.horns.left -= 1;
      this.horns.hp = LIZARD.hornHp;
      return 'horn';
    }
    if (zone === 'tail') {
      this.tail.hp -= amount;
      if (this.tail.hp > 0) return null;
      this.tail.broken = true;
      return 'tail';
    }
    return null;
  }

  /** Partie à viser en ce moment. */
  weakSpot() {
    const circles = this.circles();
    if (this.coreShown) return { part: 'body', ...circles[1] };
    if (this.horns.left && this.empty) return { ...circles[0] };
    if (!this.tail.broken) return { ...circles[2] };
    return { ...circles[1] };
  }

  get life() { return clamp(this.hp / this.maxHp, 0, 1); }
}
