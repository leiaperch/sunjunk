import { CHAMPIONS, SCRAPS } from './champions.js';
import { weld } from './clay.js';
import { BONES, on } from './human.js';

const SCRAP_SPOTS = [[0.0, 0.16, 0.05], [0.1, -0.14, 0.12], [0.14, 0.02, -0.16], [0.24, 0.12, 0.1], [0.05, 0.02, 0.22], [0.22, -0.06, -0.04]];

/** Champion complet : maillage attaché et squelette au repos. */
export function champion(id) {
  const { joints, parts, prop, scrapAt = [0, 0, 0] } = CHAMPIONS[id]();
  const grip = joints.prop;
  const all = [...parts, ...on(prop.map((g) => g.translate(...grip)), 'prop')];
  SCRAPS.forEach((make, i) => {
    joints[`scrap${i}`] = SCRAP_SPOTS[i].map((v, k) => v + scrapAt[k] + grip[k]);
    if (id !== 'magpie') return;
    all.push(...on(make().rotateX(i * 1.3).rotateY(i * 0.9 + 0.4).translate(...joints[`scrap${i}`]), `scrap${i}`));
  });
  return { geometry: weld(all), bones: BONES.map(([name, parent]) => ({ name, parent, at: joints[name] })) };
}
