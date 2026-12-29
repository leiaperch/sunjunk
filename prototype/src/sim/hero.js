import { BOT, HEROES, HUNT, PASSIVE, REST } from './config.js';
import { along, angleGap, angleTo, distance, pushOut } from './geometry.js';

const BUFFER = 0.3;
const RISE_LIFE = 0.45;
const RISE_SAFE = 1.2;

/** Un champion, joué par une personne ou par un bot. */
export class Hero {
  constructor(hunt, id, at, control, index) {
    this.hunt = hunt;
    this.id = id;
    this.index = index;
    this.control = control;
    this.spec = HEROES[id];
    this.x = at.x;
    this.z = at.z;
    this.r = this.spec.radius;
    this.angle = 0;
    this.hp = this.spec.hp;
    this.maxHp = this.spec.hp;
    this.up = true;
    this.revive = 0;
    this.safe = 0;
    this.calm = 0;
    this.cooldown = 0;
    this.swing = 0;
    this.super = 0;
    this.scrap = 0;
    this.dealt = 0;
    this.healed = 0;
    this.speed = 0;
    this.push = { x: 0, z: 0 };
    this.pending = null;
    this.mind = {};
  }

  get hasDoor() { return this.id !== 'roz' || this.hunt.door?.owner !== this; }
  get weapon() { return this.id === 'roz' && !this.hasDoor ? this.spec.fists : this.spec.attack; }
  get ready() { return this.super >= 1; }

  gainSuper(amount) {
    if (this.id === 'roz' && !this.hasDoor) return;
    this.super = Math.min(1, this.super + amount / this.spec.super.need);
  }

  /**
   * @param {{mx:number, mz:number, fire?:{angle:?number}, special?:{angle:?number, reach?:number}}|null} orders
   * `angle` nul demande la visée automatique.
   */
  step(dt, orders) {
    this.safe = Math.max(0, this.safe - dt);
    this.cooldown = Math.max(0, this.cooldown - dt);
    this.swing = Math.max(0, this.swing - dt);
    if (this.hunt.door?.owner === this) this.tickDoor(dt);
    if (!this.up) {
      this.tickRevive(dt);
      return;
    }
    this.calm += dt;
    if (this.calm > REST.delay) this.mend(this.maxHp * REST.rate * dt);
    this.move(dt, orders);
    if (orders?.fire) this.pending = { ...orders.fire, t: BUFFER };
    if (orders?.special && this.ready) this.special(orders.special);
    if (!this.pending) return;
    this.pending.t -= dt;
    if (this.cooldown <= 0) {
      this.fire(this.pending.angle ?? this.autoAim());
      this.pending = null;
    } else if (this.pending.t <= 0) this.pending = null;
  }

  move(dt, orders) {
    const mx = orders?.mx ?? 0;
    const mz = orders?.mz ?? 0;
    const length = Math.hypot(mx, mz);
    const v = this.spec.speed * (this.weapon.stride ?? 1) * Math.min(1, length);
    this.speed = v;
    if (length > 0.05) {
      this.x += (mx / length) * v * dt;
      this.z += (mz / length) * v * dt;
      if (this.swing <= 0) this.angle = Math.atan2(mz, mx);
    }
    this.x += this.push.x * dt;
    this.z += this.push.z * dt;
    const decay = Math.exp(-7 * dt);
    this.push.x *= decay;
    this.push.z *= decay;
    pushOut(this, this.r, this.hunt.solids);
    if (!this.hunt.lizard.underground) pushOut(this, this.r, this.hunt.lizard.circles().slice(0, 2));
    this.hunt.confineHero(this);
  }

  shove(angle, force) {
    this.push.x += Math.cos(angle + Math.PI / 2) * force;
    this.push.z += Math.sin(angle + Math.PI / 2) * force;
  }

  tickDoor(dt) {
    const door = this.hunt.door;
    door.t += dt;
    if (door.t > door.duration) this.hunt.door = null;
  }

  tickRevive(dt) {
    const helper = this.hunt.heroes.find((h) => h.up && distance(h, this) < HUNT.reviveRange);
    if (!helper) {
      this.revive = Math.max(0, this.revive - dt * 0.5);
      return;
    }
    const time = HUNT.reviveTime * (helper.spec.role === 'Réparateur' ? PASSIVE.repairRevive : 1);
    this.revive += dt / time;
    if (this.revive >= 1) this.rise();
  }

  rise() {
    this.up = true;
    this.hp = this.maxHp * RISE_LIFE;
    this.safe = RISE_SAFE;
    this.revive = 0;
    this.hunt.emit('revive', { x: this.x, z: this.z, index: this.index });
  }

  burn(amount) {
    if (this.safe > 0) return;
    this.calm = 0;
    this.hp -= amount;
    if (this.hp <= 0) this.hunt.hurt(this, 1);
  }

  mend(amount, owner) {
    const real = Math.min(amount, this.maxHp - this.hp);
    if (real <= 0) return;
    this.hp += real;
    if (!owner) return;
    owner.healed += real;
    owner.gainSuper(real * 3);
  }

  collect() {
    if (this.id === 'magpie') this.scrap = Math.min(this.spec.attack.maxScrap, this.scrap + 1);
  }

  /** Cible la plus proche à portée, sinon la direction du regard. */
  autoAim() {
    const reach = this.id === 'carom' ? 26 : (this.weapon.range + 2.2);
    const { critters, lizard, flowers } = this.hunt;
    const near = (list) => list
      .map((c) => ({ c, d: distance(this, c) - (c.r ?? 0) }))
      .filter((e) => e.d < reach)
      .sort((a, b) => a.d - b.d)[0];
    const weak = lizard.underground ? null : lizard.weakSpot();
    if (weak && distance(this, weak) - (weak.r ?? 0) < reach) return angleTo(this, weak);
    const beast = near([...critters, ...(lizard.underground ? [] : lizard.circles())]);
    const flower = this.id === 'carom' ? null : near(flowers.filter((f) => f.state === 'up'));
    if (flower && (!beast || flower.d + 0.6 < beast.d)) return angleTo(this, flower.c);
    return beast ? angleTo(this, beast.c) : this.angle;
  }

  fire(angle) {
    this.angle = angle;
    this.swing = 0.28;
    const slow = this.control === 'bot' ? BOT.cooldown : 1;
    const extra = this.id === 'magpie' ? this.spec.attack.slow * this.scrap : 0;
    this.cooldown = (this.weapon.cooldown + extra) * slow;
    this.hunt.emit('swing', { x: this.x, z: this.z, by: this.id, angle, index: this.index });
    if (this.id === 'carom') this.shoot(angle, this.spec.attack);
    else this.slash(angle);
  }

  slash(angle) {
    const w = this.weapon;
    const damage = w.damage + (w.perScrap ?? 0) * this.scrap;
    const touched = this.sweepArc(angle, w.range, w.half, damage);
    if (this.id === 'magpie' && touched) this.collect();
    if (this.id === 'drip') this.paintAt(along(this, angle, 2.6), this.spec.paint);
  }

  /** Frappe tout ce qui se trouve dans l'arc. Renvoie vrai si une bête est touchée. */
  sweepArc(angle, range, half, damage, fromSuper = false) {
    const inArc = (c) => {
      const d = distance(this, c) - c.r;
      if (d > range) return false;
      const margin = Math.atan2(c.r, Math.max(0.6, distance(this, c)));
      return Math.abs(angleGap(angle, angleTo(this, c))) < half + margin;
    };
    let touched = false;
    for (const critter of this.hunt.critters.filter(inArc)) {
      critter.take(damage, this, angle, this.id === 'roz' ? 3 : 0.8);
      touched = true;
    }
    for (const flower of this.hunt.flowers.filter(inArc)) this.hunt.hitFlower(flower);
    if (this.hunt.lizard.underground) return touched;
    const aimed = (c) => Math.abs(angleGap(angle, angleTo(this, c))) * 1.5 + distance(this, c) - c.r;
    const best = this.hunt.lizard.circles().filter(inArc).sort((a, b) => aimed(a) - aimed(b))[0];
    if (!best) return touched;
    this.hunt.strikeLizard(this, best.part, damage, along(best, angleTo(best, this), best.r), fromSuper);
    return true;
  }

  shoot(angle, spec, lucky = null) {
    this.hunt.marbles.push({
      ...along(this, angle, 0.9), vx: Math.cos(angle) * spec.speed, vz: Math.sin(angle) * spec.speed,
      radius: spec.radius, damage: spec.damage, growth: spec.bounce ?? 1, maxBounces: spec.bounces,
      life: spec.life, t: 0, bounces: 0, owner: this, lucky,
    });
  }

  paintAt(at, spec, revives = false) {
    const mine = this.hunt.paints.filter((p) => p.owner === this && !p.revives);
    if (mine.length >= this.spec.paint.max) mine[0].t = mine[0].duration;
    this.hunt.paints.push({
      ...at, r: spec.radius, duration: spec.duration, heal: spec.heal, t: 0, owner: this, revives,
    });
    this.hunt.emit('paint', { x: at.x, z: at.z, r: spec.radius });
  }

  special({ angle, reach }) {
    const aim = angle ?? this.autoAim();
    this.super = 0;
    this.angle = aim;
    this.swing = 0.4;
    this.hunt.emit('super', { x: this.x, z: this.z, by: this.id, index: this.index, name: this.spec.super.name });
    ({
      roz: () => this.hunt.plantDoor(this, aim),
      magpie: () => this.unload(aim),
      carom: () => this.shoot(aim, this.spec.super, this.hunt.lizard.weakSpot().part),
      drip: () => this.masterpiece(aim, reach),
    })[this.id]();
  }

  unload(angle) {
    const s = this.spec.super;
    this.sweepArc(angle, s.range, s.half, s.damage + s.perScrap * this.scrap, true);
    this.hunt.emit('blast', { x: this.x, z: this.z, angle, range: s.range });
    for (let i = 0; i < this.scrap; i += 1) {
      const a = angle + Math.PI + (i - (this.scrap - 1) / 2) * 0.7;
      const at = along(this, a, 2.4 + this.hunt.rng());
      this.hunt.scraps.push({ ...at, owner: this });
    }
    this.scrap = 0;
  }

  masterpiece(angle, reach) {
    const s = this.spec.super;
    const fallen = this.hunt.heroes.find((h) => !h.up && distance(h, this) < s.reach + s.radius);
    const at = reach === undefined && fallen
      ? { x: fallen.x, z: fallen.z }
      : along(this, angle, reach === undefined ? 0 : Math.min(reach, s.reach));
    this.paintAt(at, s, true);
  }
}
