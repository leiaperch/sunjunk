/** Fait jouer des bots : `node tests/balance.js [parties par équipe]`. */
import { STEP, HERO_IDS } from '../src/sim/config.js';
import { Hunt } from '../src/sim/hunt.js';
import { think } from '../src/sim/bots.js';

const RUNS = Number(process.argv[2] ?? 24);
const clock = (s) => `${Math.floor(s / 60)}:${String(Math.round(s % 60)).padStart(2, '0')}`;

/** `pilot` vrai : le premier héros frappe à cadence humaine. */
export function play(team, seed, pilot = true) {
  const hunt = new Hunt({ team, seed, player: pilot ? 0 : -1 });
  if (pilot) hunt.player.mind.solo = true;
  while (!hunt.over) {
    hunt.step(STEP, pilot ? think(hunt, hunt.player, STEP) : null);
    hunt.events.length = 0;
  }
  return hunt;
}

function report(team) {
  const hunts = Array.from({ length: RUNS }, (_, i) => play(team, i + 1));
  const won = hunts.filter((h) => h.stage === 'won');
  const times = won.map((h) => h.time).sort((a, b) => a - b);
  const mean = (f) => (hunts.reduce((s, h) => s + f(h), 0) / RUNS).toFixed(1);
  const share = team.map((id, i) => `${id} ${mean((h) => h.heroes[i].dealt / 1000)}k`).join(' ');
  const at = (stage) => clock(hunts.reduce((s, h) => s + (h.log.stages[stage] ?? 0), 0) / RUNS);
  console.log([
    team.join('+').padEnd(20),
    `gagné ${won.length}/${RUNS}`,
    times.length ? `durée ${clock(times[0])} / ${clock(times[times.length >> 1])} / ${clock(times.at(-1))}` : 'aucune victoire',
    `étapes ${at('first')} ${at('chase')} ${at('ruins')} ${at('final')}`,
    `cornes ${mean((h) => h.log.horns)} queue ${mean((h) => Number(h.log.tail))} ombres ${mean((h) => h.log.shades)}`,
    `à terre ${mean((h) => h.log.downs)}`,
    share,
  ].join(' | '));
}

/** Avec un troisième argument, ne joue que les équipes menées par ce héros. */
if (process.argv[1]?.endsWith('balance.js')) {
  const leads = process.argv[3] ? [process.argv[3]] : HERO_IDS;
  for (const lead of leads) {
    const rest = HERO_IDS.filter((id) => id !== lead);
    for (const out of rest) report([lead, ...rest.filter((id) => id !== out)]);
  }
}
