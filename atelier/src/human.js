import * as THREE from 'three';
import { bind, blob, clay, fieldOf, horn, limb, mark, put, tint } from './clay.js';
import { noise } from './noise.js';

/** Anatomie commune des champions. Repère : +x devant, +y haut, +z à droite du personnage. */

export const DARK = '#241733';
export const WHITE = '#fff8ea';
const SPLAY = 0.62;
const { smoothstep } = THREE.MathUtils;

export const BONES = [
  ['hips', null], ['chest', 'hips'], ['head', 'chest'], ['hair', 'head'],
  ['armL', 'chest'], ['foreL', 'armL'], ['handL', 'foreL'], ['armR', 'chest'], ['foreR', 'armR'], ['handR', 'foreR'],
  ['legL', 'hips'], ['shinL', 'legL'], ['footL', 'shinL'], ['legR', 'hips'], ['shinR', 'legR'], ['footR', 'shinR'],
  ['prop', 'chest'], ['scrap0', 'prop'], ['scrap1', 'prop'], ['scrap2', 'prop'], ['scrap3', 'prop'], ['scrap4', 'prop'], ['scrap5', 'prop'],
];
export const BONE_IDS = Object.fromEntries(BONES.map(([name], i) => [name, i]));
export const on = (list, weigh) => (Array.isArray(list) ? list : [list]).map((g) => bind(g, weigh, BONE_IDS));

const SIDES = [['L', -1], ['R', 1]];

/** Position de repos de chaque os, à partir des mesures du personnage. */
export function skeleton(m) {
  const joints = {
    hips: [0, m.hip, 0], chest: [0, m.waist, 0], head: [m.headX ?? 0.01, m.neck, 0],
    hair: [m.hairAt[0], m.neck + m.hairAt[1], 0],
  };
  for (const [s, k] of SIDES) {
    const arm = [0, m.shoulder, k * m.shoulderW];
    const along = (from, d) => [from[0], from[1] - Math.cos(SPLAY) * d, from[2] + k * Math.sin(SPLAY) * d];
    joints[`arm${s}`] = arm;
    joints[`fore${s}`] = along(arm, m.upper);
    joints[`hand${s}`] = along(arm, m.upper + m.fore);
    joints[`leg${s}`] = [0, m.hip - 0.02, k * m.hipW];
    joints[`shin${s}`] = [0.02, m.knee, k * (m.hipW + 0.02)];
    joints[`foot${s}`] = [0, m.ankle ?? 0.11, k * (m.hipW + 0.03)];
  }
  joints.prop = [...joints.handR];
  return joints;
}

const add = (a, b) => a.map((v, i) => v + b[i]);
const mix = (a, b, t) => a.map((v, i) => v + (b[i] - v) * t);

/** Poids le long d'un bras, de l'épaule à la main. */
export function armWeight(j, side, soft = 0.05) {
  const k = side === 'R' ? 1 : -1;
  const dir = [0, -Math.cos(SPLAY), k * Math.sin(SPLAY)];
  const along = (at, x, y, z) => (x - at[0]) * dir[0] + (y - at[1]) * dir[1] + (z - at[2]) * dir[2];
  return (x, y, z) => {
    const a = smoothstep(along(j[`arm${side}`], x, y, z), -soft * 2.4, soft);
    const f = smoothstep(along(j[`fore${side}`], x, y, z), -soft, soft);
    const h = smoothstep(along(j[`hand${side}`], x, y, z), -soft * 0.7, soft * 0.4);
    return { chest: 1 - a, [`arm${side}`]: a * (1 - f), [`fore${side}`]: a * f * (1 - h), [`hand${side}`]: a * f * h };
  };
}

/** Poids du bassin aux pieds. */
export function legWeight(j, soft = 0.07) {
  return (x, y, z) => {
    const right = smoothstep(z, -0.05, 0.05);
    const thigh = 1 - smoothstep(y, j.legR[1] - soft * 1.6, j.legR[1] + soft * 0.6);
    const shin = 1 - smoothstep(y, j.shinR[1] - soft, j.shinR[1] + soft);
    const out = { hips: 1 - thigh };
    for (const [s, w] of [['L', 1 - right], ['R', right]]) {
      out[`leg${s}`] = thigh * (1 - shin) * w;
      out[`shin${s}`] = thigh * shin * w;
    }
    return out;
  };
}

export const torsoWeight = (j, soft = 0.09) => (x, y) => {
  const c = smoothstep(y, j.chest[1] - soft, j.chest[1] + soft);
  return { chest: c, hips: 1 - c };
};

/** Plis de tissu qui se resserrent vers `at` (hauteur de l'ourlet). */
export const folds = (at, reach, depth = 0.012) => (x, y, z) => {
  const near = Math.exp(-(((y - at) / reach) ** 2));
  return Math.sin((y - at) * 62 + noise(x * 9, y * 5, z * 9) * 6) * depth * near + (noise(x * 7, y * 9, z * 7) - 0.5) * depth * 0.9;
};

/** Pièce plaquée sur un volume : garde ce qui est à l'intérieur de `clip` (distance négative dedans). */
export const overlay = (prims, color, clip, { thick = 0.006, k = 0.06, cell = 0.02, rough = null, edge = 5 } = {}) =>
  clay(prims, color, { k, cell, rough: (x, y, z) => (rough ? rough(x, y, z) : 0) - thick + Math.max(0, clip(x, y, z)) * edge });

/** Bande horizontale qui suit le volume. */
export const band = (prims, color, y, half, options = {}) => overlay(prims, color, (_, py) => Math.abs(py - y) - half, { thick: 0.016, ...options });

/** Tache ronde aux bords irréguliers. */
export const spot = ([sx, sy, sz], r) => (x, y, z) => Math.hypot(x - sx, y - sy, z - sz) - r * (0.72 + noise(x * 24 + sx * 9, y * 24, z * 24) * 0.6);

/** Col montant évasé, ouvert devant. */
export function collar(at, r0, r1, height, color, { tilt = 0.25, open = 0.5, thick = 0.022, deep = 1.15 } = {}) {
  const profile = [[r0, 0], [(r0 + r1) / 2 + 0.006, height * 0.5], [r1, height], [r1 - thick * 0.5, height + thick * 0.5], [r1 - thick, height], [r0 - thick, 0]];
  const g = new THREE.LatheGeometry(profile.map(([x, y]) => new THREE.Vector2(x, y)), 30, Math.PI / 2 + open / 2, Math.PI * 2 - open);
  return tint(g.scale(1, 1, deep).rotateZ(tilt).translate(...at), color);
}

/** Pantalon : bassin et deux jambes, bouffant selon `loose`. */
export function trousers(j, color, { thigh = 0.1, knee = 0.085, hem = 0.075, hemAt, pelvis, cell = 0.026, puff = 0, patches = [] }) {
  const prims = [blob([-0.01, j.hips[1] + 0.02, 0], pelvis), blob([-pelvis[0] * 0.14, j.hips[1] - 0.05, 0], [pelvis[0] * 0.94, pelvis[1] * 0.8, pelvis[2] * 0.88])];
  for (const [s] of SIDES) {
    const leg = j[`leg${s}`];
    const shin = j[`shin${s}`];
    const foot = [j[`foot${s}`][0], hemAt, j[`foot${s}`][2]];
    prims.push(limb(leg, shin, thigh, knee), limb(shin, foot, knee, hem));
    if (puff) prims.push(blob(mix(shin, foot, 0.62), [puff, puff * 1.05, puff]));
  }
  const rough = folds(hemAt + 0.05, 0.13);
  const g = clay(prims, color, { k: 0.06, cell, rough });
  return on([g, ...patches.map(([tone, clip, thick = 0.007]) => overlay(prims, tone, clip, { thick, cell: cell * 0.85, rough }))], legWeight(j));
}

/** Ceinture plaquée sur le bassin. */
export function belt(j, color, y, [rx, rz], half = 0.024, extra = []) {
  return on([band([blob([-0.005, y, 0], [rx, 0.2, rz])], color, y, half, { cell: 0.018, thick: 0.004 }), ...extra], torsoWeight(j));
}

/** Manche de l'épaule vers `end` (0 : épaule, 1 : coude, 2 : poignet). */
export function sleeve(j, side, color, { from = 0.1, r0 = 0.09, r1 = 0.075, end = 1.85, cuff = null, cell = 0.024, deep = 0.01 }) {
  const arm = j[`arm${side}`];
  const elbow = j[`fore${side}`];
  const hand = j[`hand${side}`];
  const stop = end <= 1 ? mix(arm, elbow, end) : mix(elbow, hand, end - 1);
  const prims = [limb(add(arm, [0, 0.0, 0]), end <= 1 ? stop : elbow, r0 + from * 0.1, end <= 1 ? r1 : (r0 + r1) / 2)];
  if (end > 1) prims.push(limb(elbow, stop, (r0 + r1) / 2, r1));
  const parts = [clay(prims, color, { k: 0.05, cell, rough: folds(stop[1] + 0.06, 0.1, deep) })];
  if (cuff) {
    const dir = new THREE.Vector3(...hand).sub(new THREE.Vector3(...elbow)).normalize();
    const g = new THREE.TorusGeometry(r1 * 0.94, r1 * 0.3, 8, 18);
    g.applyQuaternion(new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0, 0, 1), dir));
    parts.push(tint(g.translate(...stop), cuff));
  }
  return on(parts, armWeight(j, side));
}

/** Peau du bras, du départ `from` au poignet. */
export function bareArm(j, side, color, { from = 0, r0 = 0.06, r1 = 0.045, muscle = 0 }) {
  const arm = j[`arm${side}`];
  const elbow = j[`fore${side}`];
  const hand = j[`hand${side}`];
  const prims = [limb(elbow, hand, (r0 + r1) / 2, r1 * 0.85), blob(mix(elbow, hand, 0.3), r1 * 1.22)];
  if (from < 1) prims.push(limb(mix(arm, elbow, from), elbow, r0, (r0 + r1) / 2));
  if (muscle) prims.push(blob(mix(arm, elbow, 0.12), r0 * (1.1 + muscle)), blob(add(mix(arm, elbow, 0.55), [0.02, 0, 0]), r0 * (1 + muscle * 0.7)));
  return on([clay(prims, color, { k: 0.05, cell: 0.022 })], armWeight(j, side));
}

/** Poing fermé, prêt à tenir un manche horizontal. */
export function fist(j, side, color, size = 0.055, skin = color) {
  const k = side === 'R' ? 1 : -1;
  const at = j[`hand${side}`];
  const dir = [0, -Math.cos(SPLAY), k * Math.sin(SPLAY)];
  const P = (d, out, fwd) => add(at, [fwd, dir[1] * d + Math.sin(SPLAY) * out * 1, dir[2] * d + k * Math.cos(SPLAY) * out].map((v) => v * size));
  const palm = [limb(P(-0.4, 0, 0), P(0.9, 0.15, 0), size * 0.8, size * 0.92)];
  const parts = [clay(palm, color, { k: 0.03, cell: size * 0.24 })];
  const fingers = [];
  for (let i = 0; i < 4; i += 1) {
    const f = (i - 1.5) * 0.52;
    fingers.push(limb(P(1.55, 0.45, f), P(1.75, -0.55, f), size * 0.36, size * 0.33), limb(P(1.75, -0.55, f), P(0.95, -0.95, f), size * 0.33, size * 0.28));
  }
  parts.push(clay(fingers, skin, { k: 0.01, cell: size * 0.17 }));
  parts.push(clay([limb(P(0.2, -0.3, 0.75), P(1.1, -0.85, 0.75), size * 0.36, size * 0.3)], skin, { cell: size * 0.17 }));
  return on(parts, `hand${side}`);
}

/** Basket montante. */
export function sneaker(j, side, { main, sole, toe = main, lace = WHITE, size = 1 }) {
  const f = j[`foot${side}`];
  const base = [f[0], 0, f[2]];
  const s = size;
  const parts = [
    clay([limb([0.0, 0.075 * s, 0], [0.13 * s, 0.062 * s, 0], 0.062 * s, 0.052 * s), limb([-0.02 * s, 0.09 * s, 0], [-0.025 * s, 0.17 * s, 0], 0.056 * s, 0.06 * s)], main, { k: 0.04, cell: 0.018 }),
    clay([blob([0.17 * s, 0.055 * s, 0], [0.068 * s, 0.052 * s, 0.064 * s])], toe, { cell: 0.016 }),
    clay([limb([-0.045 * s, 0.022 * s, 0], [0.165 * s, 0.022 * s, 0], 0.066 * s, 0.072 * s)], sole, { cell: 0.018, rough: (x, y) => Math.max(0, y - 0.036 * s, 0.004 - y) * 2.2 }),
  ];
  for (let i = 0; i < 3; i += 1) {
    parts.push(put(new THREE.CapsuleGeometry(0.0085 * s, 0.062 * s, 2, 6), lace, [(0.045 + i * 0.032) * s, (0.139 - i * 0.012) * s, 0], [Math.PI / 2, 0, 0]));
  }
  return on(parts.map((g) => g.translate(...base)), `foot${side}`);
}

/** Tête : crâne, traits posés sur la peau et cou. Repère local, origine à la base du cou. */
export function head(j, look) {
  const s = look.scale ?? 1;
  const w = look.width ?? 1;
  const jaw = look.jaw ?? 1;
  const prims = [
    blob([-0.005, 0.3, 0], [0.18, 0.19, 0.165 * w]),
    blob([0.04, 0.185, 0], [0.13, 0.12, 0.116 * w * jaw]),
    blob([0.095, 0.105, 0], [0.055, 0.045, 0.055 * jaw]),
    blob([0.085, 0.2, 0.072 * w], [0.055, 0.05, 0.05]), blob([0.085, 0.2, -0.072 * w], [0.055, 0.05, 0.05]),
    limb([0.165, 0.245, 0], [0.198, 0.2, 0], 0.014, 0.024 * (look.nose ?? 1)),
  ];
  const ears = [1, -1].map((k) => blob([-0.015, 0.225, k * 0.158 * w], [0.034, 0.05, 0.02], { yaw: k * 0.4 }));
  const neck = limb([-0.02, -0.08, 0], [0, 0.12, 0], look.neck ?? 0.062, (look.neck ?? 0.062) * 0.95);
  const field = fieldOf([...prims, ...ears, neck], 0.045);
  const skin = clay([...prims, ...ears, neck], look.paint ?? look.skin, { k: 0.045, cell: 0.0135 });

  const onFace = (y, z, lift) => {
    let x = 0.34;
    for (let i = 0; i < 90; i += 1) {
      const d = field(x, y, z);
      if (d < 0.0004) break;
      x -= Math.max(0.0006, d * 0.7);
    }
    return [x + lift, y, z];
  };
  const stroke = (points, radius, color, taper, lift = 0.001) => horn(points.map(([y, z]) => onFace(y, z, lift)), radius, color, { steps: 14, sides: 6, taper });
  /** Surface posée sur la peau entre deux courbes (u de -1 à 1) → [y, z]. */
  const patch = (low, high, color, lift, n = 12, m = 4) => {
    const pos = [];
    const nor = [];
    const index = [];
    for (let i = 0; i <= n; i += 1) {
      const u = (i / n) * 2 - 1;
      for (let q = 0; q <= m; q += 1) {
        const [y, z] = mix(low(u), high(u), q / m);
        const p = onFace(y, z, lift);
        const e = 0.004;
        const g = new THREE.Vector3(field(p[0] + e, y, z) - field(p[0] - e, y, z), field(p[0], y + e, z) - field(p[0], y - e, z), field(p[0], y, z + e) - field(p[0], y, z - e)).normalize();
        pos.push(...p);
        nor.push(g.x, g.y, g.z);
        if (i < n && q < m) {
          const o = i * (m + 1) + q;
          index.push(o, o + 1, o + m + 1, o + 1, o + m + 2, o + m + 1);
        }
      }
    }
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
    g.setAttribute('normal', new THREE.Float32BufferAttribute(nor, 3));
    g.setIndex(index);
    return tint(g, color);
  };

  const parts = [skin];
  const eyeY = 0.252;
  const eyeZ = 0.07 * w;
  const ew = 0.043;
  const eh = 0.034;
  const lidded = look.lid ?? 0.72;
  for (const k of [1, -1]) {
    const tilt = (u) => u * k * 0.007;
    const arch = (u) => Math.sqrt(Math.max(0, 1 - u * u));
    const top = (u) => eyeY + eh * lidded * arch(u) ** 0.8 + tilt(u);
    const bottom = (u) => eyeY - eh * 0.62 * arch(u) + tilt(u);
    const disc = (cy, cz, r, color, lift) => patch(
      (u) => [Math.max(bottom((cz + u * r - k * eyeZ) / ew), cy - r * arch(u)), cz + u * r],
      (u) => [Math.min(top((cz + u * r - k * eyeZ) / ew), cy + r * arch(u)), cz + u * r], color, lift, 10, 3);
    const gaze = k * eyeZ - k * 0.004;
    parts.push(
      patch((u) => [bottom(u), k * eyeZ + u * ew], (u) => [top(u), k * eyeZ + u * ew], WHITE, 0.0035),
      disc(eyeY + 0.003, gaze, 0.0235, look.iris, 0.0055), disc(eyeY + 0.003, gaze, 0.0125, DARK, 0.0075),
      mark(put(new THREE.SphereGeometry(0.0052, 6, 5), '#ffffff', onFace(eyeY + 0.011, gaze + 0.008, 0.0085)), { gloss: 1 }),
      stroke([-1.06, -0.6, 0, 0.6, 1.06].map((u) => [top(Math.max(-1, Math.min(1, u))) + 0.002, k * eyeZ + u * ew]), 0.0085, DARK, (t) => 0.55 + 0.6 * Math.sin(t * Math.PI), 0.004),
    );
    if (look.lash) parts.push(stroke([[top(k) + 0.002, k * (eyeZ + ew * 0.95)], [top(k) + 0.012, k * (eyeZ + ew * 1.35)]], 0.0075, DARK, (t) => 1 - t * 0.9, 0.004));
    const lift = k > 0 ? 0.013 : 0;
    parts.push(stroke([[eyeY + 0.052 + lift * 0.4, k * 0.022], [eyeY + 0.066 + lift, k * 0.066], [eyeY + 0.05 + lift * 1.2, k * 0.118]], look.browSize ?? 0.0115, look.brow, (t) => 1.1 - t * 0.7, 0.004));
  }
  const smile = look.smile ?? 0.055;
  const curve = (u) => 0.128 + (u + 0.25) ** 2 * 0.022 + u * 0.008;
  const open = look.grin ?? 0.03;
  const lipLow = (u) => [curve(u) - open * Math.sqrt(Math.max(0, 1 - u * u)), u * smile];
  const lipTop = (u) => [curve(u) + 0.002, u * smile];
  if (look.grin) {
    parts.push(patch(lipLow, lipTop, '#5a1530', 0.003, 14, 4));
    parts.push(patch((u) => [curve(u) - open * 0.62 * Math.sqrt(Math.max(0, 1 - u * u)), u * smile * 0.93], (u) => [curve(u), u * smile * 0.93], WHITE, 0.005, 14, 3));
    if (look.gap) parts.push(patch((u) => [curve(0.1) - open * 0.66, 0.006 + u * 0.0072], (u) => [curve(0.1), 0.006 + u * 0.0072], DARK, 0.0072, 3, 2));
  }
  parts.push(stroke([-1.08, -0.5, 0, 0.5, 1.08].map((u) => [curve(u) + 0.002, u * smile]), 0.0052, '#4a1830', (t) => 0.5 + Math.sin(t * Math.PI), 0.003));
  if (!look.grin) parts.push(stroke([-0.55, 0, 0.55].map((u) => [curve(u) - 0.012, u * smile]), 0.008, look.lips, (t) => 0.3 + Math.sin(t * Math.PI), 0.0));
  const place = (list, weigh) => on(list.map((g) => g.scale(s, s, s).translate(...j.head)), weigh);
  return { parts: place(parts, 'head'), place, onFace };
}

/** Mèches effilées : liste de [points, rayon] fondues entre elles. */
export function strands(list, color, { k = 0.02, cell = 0.016, extra = [], rough = null } = {}) {
  const prims = [...extra];
  for (const [points, radius] of list) {
    for (let i = 1; i < points.length; i += 1) {
      const t0 = (i - 1) / (points.length - 1);
      const t1 = i / (points.length - 1);
      prims.push(limb(points[i - 1], points[i], radius * (1 - t0 * 0.75), radius * (1 - t1 * 0.75)));
    }
  }
  return clay(prims, color, { k, cell, rough });
}
