import { FLOWER, HEROES, HUNT, LIZARD, MAP, PASSIVE } from './config.js';
import { Critter } from './critter.js';
import { along, angleTo, confine, distance, seeded } from './geometry.js';
import { Hero } from './hero.js';
import { Lizard } from './lizard.js';
import { bounce } from './marbles.js';
import { think } from './bots.js';

const TEAM_OFFSETS = [[0, 0], [-1.6, -2.4], [-1.6, 2.4]];
/** Positions des petites bêtes, vague après vague. */
const WAVES = [
  [[-4, 1], [-2.5, 5], [-4, 7.5]],
  [[-2, -6], [2, 6], [-10, -5], [-1, 10]],
];
const CACTUS_HEAL = 45;
const PICK_RANGE = 1.5;

/** Une partie complète. L'affichage lit l'état et vide `events`. */
export class Hunt {
  constructor({ team, player = 0, seed = 1, hp = LIZARD.hp }) {
    this.rng = seeded(seed);
    this.time = 0;
    this.stage = 'arrival';
    this.region = MAP.dunes;
    this.events = [];
    this.rocks = MAP.rocks.map((r) => ({ ...r, kind: 'rock' }));
    this.flowers = MAP.flowers.map((f) => ({
      ...f, r: FLOWER.baseRadius, kind: 'flower', state: 'up', hits: 0, t: 0,
      shade: along(f, f.fall, FLOWER.shadeDistance),
    }));
    this.solids = [...this.rocks, ...this.flowers];
    this.cacti = MAP.cacti.map((c) => ({ ...c, used: false }));
    this.scraps = MAP.scraps.map((s) => ({ ...s, y: 0 }));
    this.scrapFound = 0;
    this.marbles = [];
    this.spits = [];
    this.puddles = [];
    this.paints = [];
    this.door = null;
    this.heroes = team.map((id, i) => new Hero(this, id, {
      x: MAP.start.x + TEAM_OFFSETS[i][0], z: MAP.start.z + TEAM_OFFSETS[i][1],
    }, i === player ? 'player' : 'bot', i));
    this.lizard = new Lizard(this, { x: 8.5, z: 0.5, angle: Math.PI * 0.85, hp });
    this.waves = [...WAVES];
    this.critters = [];
    this.nextWave();
    this.log = { horns: 0, tail: false, machine: false, stuns: 0, shades: 0, downs: 0, stages: {} };
  }

  emit(type, data = {}) {
    this.events.push({ type, x: data.x, z: data.z, ...data.constructor === Object ? data : {} });
  }

  get over() { return this.stage === 'won' || this.stage === 'lost'; }
  get player() { return this.heroes.find((h) => h.control === 'player'); }

  setStage(stage) {
    this.stage = stage;
    this.log.stages[stage] = this.time;
    this.emit('stage', { stage });
  }

  /** @param {object|null} input commandes du joueur, voir Hero.obey */
  step(dt, input) {
    if (this.over) return;
    this.time += dt;
    for (const hero of this.heroes) {
      const orders = hero.control === 'player' ? input : think(this, hero, dt);
      hero.step(dt, orders);
    }
    this.lizard.step(dt);
    for (const c of this.critters) c.step(dt);
    this.critters = this.critters.filter((c) => c.hp > 0);
    this.stepFlowers(dt);
    this.stepMarbles(dt);
    this.stepSpits(dt);
    this.stepGround(dt);
    this.stepPickups();
    this.progress();
  }

  nextWave() {
    const wave = this.waves.shift() ?? [];
    this.critters = wave.map(([x, z]) => new Critter(this, x, z));
    for (const c of this.critters) this.emit('burrow', { x: c.x, z: c.z });
  }

  progress() {
    if (!this.critters.length && this.waves.length) this.nextWave();
    if (this.stage === 'arrival') {
      const ready = this.time > HUNT.arrival || this.critters.length === 0;
      if (ready) this.lizard.wake();
      if (this.lizard.state !== 'bask') this.setStage('first');
    }
    if (this.stage === 'first' && this.lizard.life < HUNT.startLeaveAt && this.lizard.state !== 'dig') {
      this.lizard.leave();
      this.setStage('chase');
    }
    if (this.stage === 'ruins' && this.lizard.life < HUNT.finalAt) {
      this.lizard.coreShown = true;
      this.setStage('final');
    }
    if (this.lizard.hp <= 0) {
      this.lizard.enter('dead');
      this.log.machine = true;
      this.setStage('won');
    } else if (this.heroes.every((h) => !h.up) || this.time > HUNT.limit) {
      this.setStage('lost');
    }
  }

  arriveInRuins() {
    this.region = MAP.ruins;
    this.setStage('ruins');
    this.emit('emerge', this.lizard);
  }

  someoneIn(zone) {
    return this.heroes.some((h) => h.up && distance(h, zone) < zone.r - 3);
  }

  /** Zones où un héros peut marcher. */
  get walkable() {
    if (this.stage === 'arrival' || this.stage === 'first') return [MAP.regions[0]];
    if (this.stage === 'chase') return MAP.regions;
    return [MAP.regions[2], MAP.regions[1]];
  }

  shadeOver(p) {
    return this.flowers.find((f) => f.state === 'down' && distance(p, f.shade) < FLOWER.shadeRadius) ?? null;
  }

  inShade(p) { return this.shadeOver(p) !== null; }

  hitFlower(flower) {
    if (flower.state !== 'up') return;
    flower.hits += 1;
    this.emit('flowerHit', { x: flower.x, z: flower.z });
    if (flower.hits < FLOWER.hits) return;
    flower.state = 'down';
    flower.t = 0;
    this.log.shades += 1;
    this.emit('flowerDown', { x: flower.shade.x, z: flower.shade.z });
  }

  stepFlowers(dt) {
    for (const f of this.flowers) {
      if (f.state === 'up') continue;
      f.t += dt;
      if (f.state === 'down' && f.t > FLOWER.folded) Object.assign(f, { state: 'rest', t: 0 });
      else if (f.state === 'rest' && f.t > FLOWER.rest) Object.assign(f, { state: 'up', t: 0, hits: 0 });
    }
  }

  /** Dégâts d'un héros sur une partie du lézard. Un super ne recharge pas le suivant. */
  strikeLizard(hero, part, damage, at, fromSuper = false) {
    const shooter = hero.spec.role === 'Tireur' ? PASSIVE.shooterWeak : 0;
    const result = this.lizard.receive({ part, damage, shooter });
    if (!result) return 0;
    hero.dealt += result.amount;
    if (!fromSuper) hero.gainSuper(result.amount);
    this.emit(result.blocked ? 'clang' : 'hit', {
      x: at.x, z: at.z, amount: result.amount, weak: result.weak, zone: result.zone, by: hero.id,
    });
    if (result.broke) this.partBroken(result.broke);
    return result.amount;
  }

  partBroken(broke) {
    if (broke === 'horn') this.log.horns += 1;
    else this.log.tail = true;
    const at = this.lizard.circles()[broke === 'horn' ? 0 : 2];
    this.emit('break', { part: broke, x: at.x, z: at.z });
    this.lizard.stun(LIZARD.stun, 'break');
  }

  hurt(hero, amount, from, push) {
    if (!hero.up || hero.safe > 0) return;
    hero.hp -= amount;
    hero.calm = 0;
    this.emit('hurt', { x: hero.x, z: hero.z, amount, index: hero.index });
    if (push !== undefined) hero.shove(push, 5);
    if (hero.hp > 0) return;
    hero.hp = 0;
    hero.up = false;
    hero.revive = 0;
    hero.scrap = 0;
    this.log.downs += 1;
    this.emit('down', { x: hero.x, z: hero.z, index: hero.index });
  }

  launchSpits(from) {
    const mouth = along(from, from.angle, 3.4);
    for (const hero of this.heroes) {
      if (!hero.up) continue;
      const jitter = () => (this.rng() - 0.5) * 0.8;
      this.spits.push({
        from: mouth, x: hero.x + jitter(), z: hero.z + jitter(), t: 0, flight: LIZARD.spit.flight,
      });
    }
    this.emit('spit', mouth);
  }

  /** La portière de Roz arrête les crachats destinés à elle ou à un allié derrière elle. */
  doorCatches(spit) {
    const roz = this.heroes.find((h) => h.id === 'roz' && h.up && h.hasDoor);
    if (!roz || distance(roz, spit) > 2.6) return false;
    const toSpitter = angleTo(roz, spit.from);
    const facing = Math.cos(roz.angle - toSpitter) > 0.4;
    const behind = Math.cos(angleTo(roz, spit) - toSpitter) < 0.35 || distance(roz, spit) < 1.1;
    return facing && behind;
  }

  stepSpits(dt) {
    for (const s of this.spits) {
      s.t += dt;
      if (s.t < s.flight) continue;
      s.done = true;
      if (this.doorCatches(s)) {
        this.emit('blocked', { x: s.x, z: s.z });
        continue;
      }
      this.puddles.push({ x: s.x, z: s.z, r: LIZARD.spit.radius, t: 0 });
      this.emit('splash', { x: s.x, z: s.z });
      for (const h of this.heroes) {
        if (distance(h, s) < LIZARD.spit.radius) this.hurt(h, LIZARD.spit.damage, s);
      }
    }
    this.spits = this.spits.filter((s) => !s.done);
  }

  stepGround(dt) {
    for (const p of this.puddles) p.t += dt;
    this.puddles = this.puddles.filter((p) => p.t < LIZARD.spit.puddle);
    for (const p of this.paints) p.t += dt;
    this.paints = this.paints.filter((p) => p.t < p.duration);
    for (const hero of this.heroes) {
      if (!hero.up) {
        if (this.paints.some((p) => p.revives && distance(hero, p) < p.r)) hero.rise();
        continue;
      }
      if (this.puddles.some((p) => distance(hero, p) < p.r)) hero.burn(LIZARD.spit.puddleDps * dt);
      const best = this.paints.reduce((m, p) => (distance(hero, p) < p.r && p.heal > (m?.heal ?? 0) ? p : m), null);
      if (best) hero.mend(best.heal * dt, best.owner);
    }
  }

  stepMarbles(dt) {
    for (const m of this.marbles) {
      m.t += dt;
      m.x += m.vx * dt;
      m.z += m.vz * dt;
      if (m.t > m.life) {
        m.done = true;
        this.emit('fade', m.lucky ? { x: m.x, z: m.z, lost: true } : { x: m.x, z: m.z });
        continue;
      }
      if (this.marbleHits(m)) continue;
      const solid = bounce(m, this.solids, this.door);
      if (!solid) continue;
      m.bounces += 1;
      this.emit('bounce', { x: m.x, z: m.z, count: m.bounces });
      if (solid.kind === 'flower') this.hitFlower(solid);
      if (m.bounces > m.maxBounces) m.done = true;
    }
    this.marbles = this.marbles.filter((m) => !m.done);
  }

  marbleHits(m) {
    const critter = this.critters.find((c) => distance(c, m) < c.r + m.radius);
    const damage = m.lucky ? m.damage : m.damage * m.growth ** m.bounces;
    if (critter) {
      critter.take(damage, m.owner, Math.atan2(m.vz, m.vx));
      m.done = true;
      return true;
    }
    if (this.lizard.underground) return false;
    const circle = this.lizard.circles().find((c) => distance(c, m) < c.r + m.radius);
    if (!circle) return false;
    m.done = true;
    if (!m.lucky) {
      this.strikeLizard(m.owner, circle.part, damage, m);
      return true;
    }
    const won = m.bounces > 0 && circle.part === m.lucky;
    this.emit('bet', { x: m.x, z: m.z, won });
    if (won) this.strikeLizard(m.owner, circle.part, damage * 2, m, true);
    return true;
  }

  stepPickups() {
    for (const hero of this.heroes) {
      if (!hero.up) continue;
      for (const s of this.scraps) {
        if (s.taken || distance(hero, s) > PICK_RANGE) continue;
        if (s.owner && hero.id !== 'magpie') continue;
        s.taken = true;
        if (!s.owner) this.scrapFound += 1;
        hero.collect();
        this.emit('scrap', { x: s.x, z: s.z });
      }
      const cactus = this.cacti.find((c) => !c.used && distance(hero, c) < 1.7);
      if (cactus && hero.hp < hero.maxHp * 0.8) {
        cactus.used = true;
        hero.mend(CACTUS_HEAL);
        this.emit('cactus', { x: cactus.x, z: cactus.z });
      }
    }
    this.scraps = this.scraps.filter((s) => !s.taken);
  }

  plantDoor(hero, angle) {
    const spec = HEROES.roz.super;
    const at = along(hero, angle, 1.6);
    this.door = { ...at, angle, half: spec.half, depth: 0.3, t: 0, duration: spec.duration, owner: hero };
    this.emit('door', at);
  }

  doorBlocks(p, radius) {
    if (!this.door) return false;
    const dx = p.x - this.door.x;
    const dz = p.z - this.door.z;
    const front = Math.abs(dx * Math.cos(this.door.angle) + dz * Math.sin(this.door.angle));
    const side = Math.abs(-dx * Math.sin(this.door.angle) + dz * Math.cos(this.door.angle));
    return front < this.door.depth + radius && side < this.door.half + radius * 0.6;
  }

  breakDoor() {
    this.emit('doorHit', this.door);
    this.log.stuns += 1;
    this.door = null;
  }

  confineHero(hero) { confine(hero, hero.r, this.walkable); }

  /** Ce que l'équipe rapporte, victoire ou non. */
  loot() {
    const bonus = this.heroes.some((h) => h.spec.role === 'Casseur') ? 1 : 0;
    const count = (n) => (n > 0 ? n + bonus : 0);
    return {
      horns: count(this.log.horns),
      tail: count(this.log.tail ? 1 : 0),
      machine: this.log.machine ? 1 : 0,
      scrap: this.scrapFound,
    };
  }
}
