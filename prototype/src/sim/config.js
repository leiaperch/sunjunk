/** Réglages du prototype. Distances en mètres, durées en secondes. */

export const STEP = 1 / 60;

export const MAP = {
  regions: [
    { kind: 'circle', x: 0, z: 0, r: 17 },
    { kind: 'capsule', ax: 12, az: 0, bx: 52, bz: -3, r: 5 },
    { kind: 'circle', x: 66, z: -3, r: 20 },
  ],
  dunes: { kind: 'circle', x: 0, z: 0, r: 17 },
  ruins: { kind: 'circle', x: 66, z: -3, r: 20 },
  start: { x: -13, z: 4 },
  rocks: [
    { x: -8, z: -10, r: 1.7 },
    { x: 9, z: 10.5, r: 1.9 },
    { x: 12.2, z: -7.5, r: 1.5 },
    { x: -10.5, z: 10.5, r: 1.4 },
    { x: 53, z: 8.5, r: 1.8 },
    { x: 79.5, z: 8.5, r: 2 },
    { x: 81, z: -11, r: 1.7 },
    { x: 57, z: -16, r: 1.9 },
    { x: 67, z: -20, r: 1.5 },
  ],
  flowers: [
    { x: 1.5, z: -10.5, fall: Math.PI / 2 },
    { x: 55, z: -4, fall: 0.25 },
    { x: 71, z: 9.5, fall: -1.9 },
    { x: 77, z: -4.5, fall: -2.7 },
  ],
  cacti: [
    { x: -14, z: -4 },
    { x: 24, z: 3 },
    { x: 41, z: -5.5 },
    { x: 63, z: 13.5 },
    { x: 84, z: -2 },
  ],
  scraps: [
    { x: 20, z: -2 }, { x: 26, z: 1 }, { x: 31, z: -3 }, { x: 37, z: 0 }, { x: 43, z: -2 }, { x: 48, z: 0 },
  ],
};

export const HUNT = {
  limit: 420,
  arrival: 30,
  chaseMax: 16,
  startLeaveAt: 0.74,
  finalAt: 0.36,
  reviveTime: 3,
  reviveRange: 2,
};

export const FLOWER = { hits: 3, folded: 12, rest: 20, shadeRadius: 5.4, shadeDistance: 5.6, baseRadius: 0.9 };

export const LIZARD = {
  hp: 34000,
  speed: 3.3,
  turn: 2.3,
  chargeTime: 6,
  drainTime: 3,
  hornHp: 1000,
  tailHp: 2000,
  charge: { windup: 1, again: 0.75, speed: 17, reach: 16, half: 1.6, halfFull: 2.1, damage: 38 },
  sweep: { windup: 0.8, radius: 6, radiusFull: 7, half: 1.9, damage: 28, down: 2 },
  spit: { windup: 1, flight: 0.9, radius: 1.8, damage: 18, puddle: 6, puddleDps: 12 },
  stun: 3,
  stunDoor: 4,
};

export const HEROES = {
  roz: {
    name: 'Roz', role: 'Rempart', hp: 175, speed: 4.9, radius: 0.75, threat: 2.6,
    attack: { damage: 60, cooldown: 0.9, range: 2.7, half: 1 },
    fists: { damage: 42, cooldown: 0.5, range: 2.2, half: 0.8, stride: 1.22 },
    super: { name: 'Frein à main', need: 1000, duration: 5, half: 1.7, reach: 4 },
  },
  magpie: {
    name: 'Magpie', role: 'Casseur', hp: 115, speed: 5.3, radius: 0.5, threat: 1,
    attack: { damage: 56, perScrap: 17, cooldown: 0.72, slow: 0.1, range: 3, half: 1.2, maxScrap: 5 },
    super: { name: 'Grand débarras', need: 1700, damage: 90, perScrap: 115, range: 5, half: 0.8 },
  },
  carom: {
    name: 'Carom', role: 'Tireur', hp: 95, speed: 5.4, radius: 0.5, threat: 0.9,
    attack: { damage: 58, bounce: 1.5, bounces: 3, cooldown: 0.8, speed: 24, life: 1.5, radius: 0.28 },
    super: { name: 'Quitte ou double', need: 1500, damage: 620, bounces: 4, speed: 21, life: 2.4, radius: 0.55 },
  },
  drip: {
    name: 'Drip', role: 'Réparateur', hp: 105, speed: 5.4, radius: 0.5, threat: 0.8,
    attack: { damage: 38, cooldown: 0.68, range: 4.6, half: 0.5 },
    paint: { radius: 1.7, duration: 6, heal: 13, max: 7 },
    super: { name: "Chef-d'œuvre", need: 800, radius: 4.6, reach: 6, duration: 6, heal: 32 },
  },
};

export const HERO_IDS = Object.keys(HEROES);

export const BOT = { reaction: 0.42, cooldown: 1.55, flowerPatience: 7 };

/** Hors des coups pendant `delay` secondes, un héros récupère `rate` de sa vie par seconde. */
export const REST = { delay: 4, rate: 0.07 };

export const PASSIVE = { shooterWeak: 1.25, repairRevive: 2 / 3 };
