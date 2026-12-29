import assert from 'node:assert/strict';
import { test } from 'node:test';
import { FLOWER, HERO_IDS, HEROES, LIZARD, STEP } from '../src/sim/config.js';
import { distance } from '../src/sim/geometry.js';
import { Hunt } from '../src/sim/hunt.js';

const make = (team = ['roz', 'magpie', 'drip']) => {
  const hunt = new Hunt({ team, seed: 7 });
  hunt.waves = [];
  hunt.critters = [];
  hunt.lizard.wake();
  return hunt;
};
const wait = (hunt, seconds) => {
  for (let t = 0; t < seconds; t += STEP) hunt.lizard.updateSun(STEP);
};
const fold = (hunt, index = 0) => {
  for (let i = 0; i < FLOWER.hits; i += 1) hunt.hitFlower(hunt.flowers[index]);
  return hunt.flowers[index];
};

test('les cornes résistent au soleil et cassent à l\'ombre', () => {
  const hunt = make();
  const { lizard } = hunt;
  assert.equal(lizard.receive({ part: 'horns', damage: 5000, shooter: 0 }).blocked, true);
  assert.equal(lizard.horns.left, 2);
  const flower = fold(hunt);
  Object.assign(lizard, { x: flower.shade.x, z: flower.shade.z });
  wait(hunt, LIZARD.drainTime + 0.1);
  assert.equal(lizard.empty, true);
  assert.equal(lizard.receive({ part: 'horns', damage: LIZARD.hornHp, shooter: 0 }).broke, 'horn');
  assert.equal(lizard.horns.left, 1);
});

test('une fleur rabattue se relève puis se repose avant de resservir', () => {
  const hunt = make();
  const flower = fold(hunt);
  assert.equal(flower.state, 'down');
  hunt.stepFlowers(FLOWER.folded + 0.1);
  assert.equal(flower.state, 'rest');
  hunt.hitFlower(flower);
  assert.equal(flower.state, 'rest');
  hunt.stepFlowers(FLOWER.rest + 0.1);
  assert.equal(flower.state, 'up');
});

test('la portière plantée assomme le lézard qui charge', () => {
  const hunt = make();
  const { lizard } = hunt;
  const roz = hunt.heroes[0];
  Object.assign(lizard, { x: 0, z: 0, angle: 0 });
  Object.assign(roz, { x: 9, z: 0 });
  lizard.target = roz;
  lizard.enter('attack');
  lizard.charge();
  hunt.plantDoor(roz, Math.PI);
  for (let t = 0; t < 2 && lizard.state !== 'stun'; t += STEP) lizard.step(STEP);
  assert.equal(lizard.state, 'stun');
  assert.equal(hunt.door, null);
});

test('le pari de Carom ne paie qu\'après un rebond sur la bonne partie', () => {
  const hunt = make(['carom', 'magpie', 'drip']);
  const [carom] = hunt.heroes;
  const tail = hunt.lizard.circles()[2];
  const throwAt = (bounces, lucky) => {
    const before = hunt.lizard.hp;
    hunt.marbleHits({ x: tail.x, z: tail.z, vx: 1, vz: 0, radius: 0.5, damage: 100, growth: 1, bounces, lucky, owner: carom });
    return before - hunt.lizard.hp;
  };
  assert.equal(throwAt(0, 'tail'), 0);
  assert.equal(throwAt(1, 'horns'), 0);
  assert.ok(throwAt(1, 'tail') > 0);
});

test('un allié à terre se relève quand on reste à côté', () => {
  const hunt = make();
  const [roz, magpie] = hunt.heroes;
  hunt.hurt(roz, 999, hunt.lizard);
  assert.equal(roz.up, false);
  Object.assign(magpie, { x: roz.x + 1, z: roz.z });
  Object.assign(hunt.heroes[2], { x: roz.x + 9 });
  for (let t = 0; t < 3.1; t += STEP) roz.step(STEP, null);
  assert.equal(roz.up, true);
});

test('le butin garde les pièces cassées après une défaite et récompense un Casseur', () => {
  const hunt = make(['roz', 'carom', 'drip']);
  hunt.partBroken('horn');
  for (const h of hunt.heroes) hunt.hurt(h, 999, hunt.lizard);
  hunt.progress();
  assert.equal(hunt.stage, 'lost');
  assert.equal(hunt.loot().horns, 1);
  const crew = make(['magpie', 'carom', 'drip']);
  crew.partBroken('horn');
  assert.equal(crew.loot().horns, 2);
});

test('personne ne sort du terrain ni ne devient NaN', () => {
  for (const id of HERO_IDS) {
    const hunt = new Hunt({ team: [id, ...HERO_IDS.filter((h) => h !== id).slice(0, 2)], seed: 3 });
    for (let t = 0; t < 60 && !hunt.over; t += STEP) {
      hunt.step(STEP, { mx: 1, mz: Math.sin(t), fire: { angle: t }, special: { angle: t } });
      for (const h of hunt.heroes) assert.ok(Number.isFinite(h.x) && distance(h, { x: 33, z: 0 }) < 60);
    }
  }
});

test('chaque champion court à sa propre vitesse', () => {
  for (const id of ['roz', 'magpie', 'carom', 'drip']) {
    const hunt = new Hunt({ team: [id, ...['roz', 'magpie', 'drip'].filter((x) => x !== id).slice(0, 2)], player: 0, seed: 1 });
    const from = hunt.player.x;
    for (let i = 0; i < 30; i += 1) hunt.step(STEP, { mx: 1, mz: 0 });
    const speed = (hunt.player.x - from) / (30 * STEP);
    assert.ok(Math.abs(speed - HEROES[id].speed) < 0.6, `${id} court à ${speed.toFixed(1)} m/s`);
  }
});
