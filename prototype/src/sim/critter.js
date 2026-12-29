import { along, angleTo, distance, pushOut, confine } from './geometry.js';

const SPEC = { hp: 190, speed: 3.6, radius: 0.55, bite: 9, windup: 0.45, rest: 1 };

/** Petite bête qui fonce sur le héros le plus proche. */
export class Critter {
  constructor(hunt, x, z) {
    Object.assign(this, { hunt, x, z, r: SPEC.radius, hp: SPEC.hp, maxHp: SPEC.hp, angle: Math.PI, bite: 0, rest: 1.5 });
  }

  step(dt) {
    const target = this.hunt.heroes.filter((h) => h.up).sort((a, b) => distance(this, a) - distance(this, b))[0];
    if (!target) return;
    this.angle = angleTo(this, target);
    this.rest -= dt;
    if (this.bite > 0) {
      this.bite -= dt;
      if (this.bite <= 0 && distance(this, target) < 1.9) this.hunt.hurt(target, SPEC.bite, this);
      return;
    }
    if (distance(this, target) > 1.4) {
      Object.assign(this, along(this, this.angle, SPEC.speed * dt));
    } else if (this.rest <= 0) {
      this.bite = SPEC.windup;
      this.rest = SPEC.windup + SPEC.rest;
    }
    pushOut(this, this.r, this.hunt.solids);
    pushOut(this, this.r, this.hunt.critters.filter((c) => c !== this));
    confine(this, this.r, [this.hunt.region]);
  }

  take(damage, hero, angle, push = 0.8) {
    const amount = Math.round(damage);
    this.hp -= amount;
    this.bite = 0;
    Object.assign(this, along(this, angle, push));
    hero.gainSuper(amount);
    this.hunt.emit('hit', { x: this.x, z: this.z, amount, weak: false, zone: 'critter', by: hero.id });
    if (this.hp <= 0) this.hunt.emit('pop', { x: this.x, z: this.z });
  }
}
