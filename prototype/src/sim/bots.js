import { BOT, HEROES, HUNT, LIZARD } from './config.js';
import { along, angleGap, angleTo, distance } from './geometry.js';
import { trace } from './marbles.js';

const IDEAL = { roz: 2.6, magpie: 2.7, carom: 8.5, drip: 3.4 };
const AIM_SAMPLES = 40;
const AIM_PERIOD = 0.35;
const STILL = { mx: 0, mz: 0 };

/** Commandes d'un bot pour ce pas de temps. */
export function think(hunt, hero, dt) {
  const mind = hero.mind;
  mind.clock = (mind.clock ?? hero.index * 0.13) + dt;
  if (!hero.up) return STILL;
  const flee = dodge(hunt, hero, mind, dt);
  const orders = flee ?? goal(hunt, hero, mind);
  const shot = strike(hunt, hero, mind);
  if (shot) orders.fire = shot;
  const special = hero.ready ? useSuper(hunt, hero, mind) : null;
  if (special) orders.special = special;
  return orders;
}

function go(hero, to, stop = 0.35) {
  const d = distance(hero, to);
  if (d < stop) return { ...STILL };
  const a = angleTo(hero, to);
  const v = Math.min(1, d / 0.8);
  return { mx: Math.cos(a) * v, mz: Math.sin(a) * v };
}

const run = (angle) => ({ mx: Math.cos(angle), mz: Math.sin(angle) });

/** Danger le plus pressant, perçu après le temps de réaction. */
function dodge(hunt, hero, mind, dt) {
  const escape = threat(hunt, hero);
  if (escape === null) {
    mind.alarm = 0;
    return null;
  }
  mind.alarm = (mind.alarm ?? 0) + dt;
  return mind.alarm >= BOT.reaction ? run(escape) : null;
}

function threat(hunt, hero) {
  const { lizard } = hunt;
  const a = lizard.attack;
  if (a?.kind === 'charge') {
    const d = distance(lizard, hero);
    const off = angleGap(a.angle, angleTo(lizard, hero));
    const front = Math.cos(off) * d;
    const side = Math.sin(off) * d;
    const holding = hero.id === 'roz' && hunt.door;
    if (!holding && front > -1 && front < a.reach + 3 && Math.abs(side) < a.half + 1.4) {
      return a.angle + (side >= 0 ? 1 : -1) * Math.PI / 2;
    }
  }
  if (a?.kind === 'sweep' && a.phase === 'windup' && lizard.inSweep(hero, a.radius + 0.6)) {
    const gap = distance(lizard, hero);
    const side = Math.sign(angleGap(lizard.angle + Math.PI, angleTo(lizard, hero))) || 1;
    return gap > a.radius * 0.6 ? angleTo(lizard, hero) : angleTo(lizard, hero) + side * Math.PI / 2;
  }
  const spit = hunt.spits.find((s) => distance(s, hero) < LIZARD.spit.radius + 0.7);
  if (spit && !(hero.id === 'roz' && hero.hasDoor)) return angleTo(spit, hero);
  const puddle = hunt.puddles.find((p) => distance(p, hero) < p.r + 0.4);
  return puddle ? angleTo(puddle, hero) : null;
}

function goal(hunt, hero, mind) {
  const fallen = hunt.heroes.find((h) => !h.up && distance(h, hero) < 24);
  if (fallen && nearest(hunt, hero, fallen)) return go(hero, fallen, HUNT.reviveRange * 0.6);
  if (hero.hp < hero.maxHp * 0.45) {
    const care = healing(hunt, hero);
    if (care) return go(hero, care, 0.8);
  }
  if (hunt.critters.length) {
    const prey = closest(hero, hunt.critters);
    return keep(hero, prey, IDEAL[hero.id] - 0.8);
  }
  if (hunt.stage === 'arrival') return go(hero, { x: 1 + hero.index, z: 4 - hero.index * 3 });
  if (hunt.stage === 'chase') return follow(hunt, hero, mind);
  const flower = shadeDuty(hunt, hero, mind);
  if (flower) return go(hero, flower, flower.r + 1.1);
  return fight(hunt, hero);
}

const closest = (from, list) => list.reduce((m, c) => (!m || distance(from, c) < distance(from, m) ? c : m), null);

function nearest(hunt, hero, to) {
  const helpers = hunt.heroes.filter((h) => h.up && h.control === 'bot');
  return closest(to, helpers) === hero || hero.control === 'player';
}

function healing(hunt, hero) {
  const spots = [
    ...hunt.cacti.filter((c) => !c.used && distance(c, hunt.region) < hunt.region.r),
    ...hunt.paints,
  ];
  const spot = closest(hero, spots);
  return spot && distance(spot, hero) < 14 ? spot : null;
}

function follow(hunt, hero, mind) {
  const scrap = hunt.scraps.find((s) => s.x > hero.x - 1 && distance(s, hero) < 5);
  if (scrap && hero.id === 'magpie') return go(hero, scrap);
  mind.path = hero.x < 13 ? { x: 14, z: 0 } : hero.x < 49 ? { x: 51, z: -3 } : { x: 63, z: -3 };
  return go(hero, { x: mind.path.x, z: mind.path.z + (hero.index - 1) * 2 });
}

/** Un seul bot s'occupe de rabattre la fleur, après avoir laissé sa chance au joueur. */
function shadeDuty(hunt, hero, mind) {
  const { lizard } = hunt;
  const down = hunt.flowers.some((f) => f.state === 'down' && distance(f, hunt.region) < hunt.region.r + 3);
  if (down || lizard.empty || hero.control === 'player' && hero.id !== 'carom' && hunt.heroes.length > 1 && !mind.solo) {
    mind.wait = 0;
    return null;
  }
  const bots = hunt.heroes.filter((h) => h.up && h.control === 'bot' && h.id !== 'carom');
  if (bots[0] !== hero) return null;
  mind.wait = (mind.wait ?? 0) + 1 / 60;
  if (mind.wait < BOT.flowerPatience) return null;
  const ready = hunt.flowers.filter((f) => f.state === 'up' && distance(f, hunt.region) < hunt.region.r + 1);
  return closest(lizard, ready);
}

/** Position de combat, en gardant l'ombre entre le lézard et soi. */
function fight(hunt, hero) {
  const { lizard } = hunt;
  if (lizard.underground) return go(hero, hunt.region, 6);
  const shade = hunt.flowers.find((f) => f.state === 'down' && distance(f, hunt.region) < hunt.region.r + 3);
  if (shade && !hunt.inShade(lizard) && lizard.state !== 'stun' && lizard.target === hero) {
    return go(hero, along(shade.shade, angleTo(lizard, shade.shade), 2.5));
  }
  const spot = lizard.weakSpot();
  if (hero.id === 'carom') return keep(hero, lizard, IDEAL.carom);
  const flank = lizard.angle + (hero.index % 2 ? 1 : -1) * 1.1;
  const at = spot.part === 'tail'
    ? along(spot, lizard.angle + Math.PI + (hero.index % 2 ? 0.9 : -0.9), spot.r + 1.4)
    : along(spot, spot.part === 'body' ? flank + Math.PI / 4 : flank, spot.r + 1.5);
  return go(hero, at, 0.5);
}

function keep(hero, to, ideal) {
  const d = distance(hero, to);
  if (Math.abs(d - ideal) < 0.7) return { ...STILL };
  return run(d > ideal ? angleTo(hero, to) : angleTo(to, hero));
}

function strike(hunt, hero, mind) {
  if (hero.cooldown > 0) return null;
  if (hero.id === 'carom') return aimMarble(hunt, hero, mind, HEROES.carom.attack);
  const prey = closest(hero, hunt.critters);
  if (prey && distance(prey, hero) < hero.weapon.range + prey.r) return { angle: angleTo(hero, prey) };
  if (mind.wait >= BOT.flowerPatience) {
    const flower = closest(hero, hunt.flowers.filter((f) => f.state === 'up'));
    if (flower && distance(flower, hero) < hero.weapon.range + flower.r) return { angle: angleTo(hero, flower) };
  }
  if (hunt.lizard.underground || hunt.stage === 'arrival') return null;
  const reach = (c) => distance(hero, c) - c.r < hero.weapon.range;
  const spot = hunt.lizard.weakSpot();
  if (reach(spot)) return { angle: angleTo(hero, spot) };
  const any = hunt.lizard.circles().find(reach);
  return any ? { angle: angleTo(hero, any) } : null;
}

/** Cherche l'angle qui touche la bonne partie avec le plus de rebonds utiles. */
function aimMarble(hunt, hero, mind, spec, needBounce = false) {
  if (!needBounce && mind.clock < (mind.nextAim ?? 0)) return null;
  mind.nextAim = mind.clock + AIM_PERIOD;
  const prey = closest(hero, hunt.critters);
  if (prey) return { angle: angleTo(hero, prey) };
  const { lizard } = hunt;
  if (lizard.underground || hunt.stage === 'arrival') return null;
  const circles = lizard.circles();
  const touch = (m) => circles.find((c) => distance(c, m) < c.r + m.radius)?.part ?? null;
  const want = lizard.weakSpot().part;
  let best = null;
  const offset = hunt.rng() * Math.PI * 2;
  for (let i = 0; i <= AIM_SAMPLES; i += 1) {
    const direct = i === AIM_SAMPLES;
    if (direct && needBounce) break;
    const angle = direct ? angleTo(hero, lizard.weakSpot()) : offset + (i / AIM_SAMPLES) * Math.PI * 2;
    const shot = trace(along(hero, angle, 0.9), angle, spec, hunt.solids, hunt.door, touch);
    if (!shot.part || (needBounce && (shot.part !== want || !shot.bounces))) continue;
    const score = (shot.part === want ? 1.6 : 1) * (spec.bounce ?? 1) ** shot.bounces;
    if (!best || score > best.score) best = { score, angle };
  }
  return best ? { angle: best.angle } : null;
}

function useSuper(hunt, hero, mind) {
  const { lizard } = hunt;
  return {
    roz: () => {
      const a = lizard.attack;
      if (a?.kind !== 'charge' || a.phase !== 'windup' || a.t < a.windup * 0.5) return null;
      const off = angleGap(a.angle, angleTo(lizard, hero));
      const inLane = Math.cos(off) > 0 && Math.abs(Math.sin(off) * distance(lizard, hero)) < 2.4;
      return inLane ? { angle: angleTo(hero, lizard) } : null;
    },
    magpie: () => {
      if (hero.scrap < 4 || lizard.underground) return null;
      const spot = lizard.weakSpot();
      const open = lizard.empty || lizard.state === 'stun' || lizard.tailDown > 0.3;
      return open && distance(hero, spot) - spot.r < 3.5 ? { angle: angleTo(hero, spot) } : null;
    },
    carom: () => {
      if (hunt.critters.length || mind.clock < (mind.nextBet ?? 0)) return null;
      mind.nextBet = mind.clock + 0.6;
      if (!lizard.empty && lizard.state !== 'stun') return null;
      return aimMarble(hunt, hero, mind, HEROES.carom.super, true);
    },
    drip: () => {
      const fallen = hunt.heroes.some((h) => !h.up && distance(h, hero) < 9);
      const hurt = hunt.heroes.filter((h) => h.up && h.hp < h.maxHp * 0.55 && distance(h, hero) < 8).length;
      return fallen || hurt >= 2 || hero.hp < hero.maxHp * 0.35 ? { angle: null } : null;
    },
  }[hero.id]();
}

