import * as THREE from 'three';
import { blob, clay, glossy, horn, limb, mark, plate, put, tint } from './clay.js';
import {
  DARK, WHITE, armWeight, band, bareArm, belt, collar, fist, folds, head, on, skeleton, sleeve, sneaker, spot, strands, torsoWeight, trousers,
} from './human.js';
import { noise } from './noise.js';

const HALF = Math.PI / 2;
const both = (make) => ['L', 'R'].flatMap(make);
const rounded = (r, h, color, at, turn, scale) => put(new THREE.CapsuleGeometry(r, h, 4, 10), color, at, turn, scale);
const disc = (r, h, color, at, turn, sides = 22) => put(new THREE.CylinderGeometry(r, r, h, sides), color, at, turn);
const ring = (r, t, color, at, turn, scale) => put(new THREE.TorusGeometry(r, t, 8, 22), color, at, turn, scale);
const ball = (r, color, at, scale = [1, 1, 1]) => put(new THREE.SphereGeometry(r, 12, 9), color, at, [0, 0, 0], scale);

/** Écrou à six pans percé. */
function nut(r, color, depth = r * 0.7) {
  const shape = [];
  for (let i = 0; i < 6; i += 1) shape.push([Math.cos(i * Math.PI / 3) * r, Math.sin(i * Math.PI / 3) * r]);
  const hole = [];
  for (let i = 0; i < 12; i += 1) hole.push([Math.cos(i * Math.PI / 6) * r * 0.5, Math.sin(i * Math.PI / 6) * r * 0.5]);
  return glossy(plate(shape, depth, color, { holes: [hole], bevel: r * 0.1 }), 0.8);
}

/** Roue dentée percée. */
function gear(r, color, teeth = 9) {
  const shape = [];
  for (let i = 0; i < teeth * 4; i += 1) {
    const a = (i / (teeth * 4)) * Math.PI * 2;
    const q = i % 4 < 2 ? r : r * 0.78;
    shape.push([Math.cos(a) * q, Math.sin(a) * q]);
  }
  const hole = [];
  for (let i = 0; i < 12; i += 1) hole.push([Math.cos(i * Math.PI / 6) * r * 0.32, Math.sin(i * Math.PI / 6) * r * 0.32]);
  return glossy(plate(shape, r * 0.3, color, { holes: [hole], bevel: r * 0.05 }), 0.7);
}

const spring = (r, color) => {
  const points = [];
  for (let i = 0; i <= 36; i += 1) points.push([Math.cos(i * 0.62) * r * 0.62, (i / 36 - 0.5) * r * 2, Math.sin(i * 0.62) * r * 0.62]);
  return glossy(horn(points, r * 0.16, color, { steps: 72, sides: 6, taper: () => 1 }), 0.8);
};

export const SCRAPS = [
  () => nut(0.2, '#19c7b0'), () => gear(0.23, '#ffd23a'), () => spring(0.2, '#ff5fa8'),
  () => glossy(disc(0.22, 0.07, '#ded6ff', [0, 0, 0]), 0.9), () => nut(0.17, '#ff7a1f', 0.2), () => gear(0.19, '#5b7dff', 7),
];

/** Portière de camion peinte. Face extérieure vers +x, poignée de prise à l'origine. */
export function truckDoor() {
  const shell = [[-0.56, -0.66], [0.5, -0.66], [0.57, -0.5], [0.6, 0.06], [0.42, 0.7], [0.34, 0.76], [-0.36, 0.76], [-0.46, 0.68], [-0.57, 0.1]];
  const glass = [[-0.43, 0.14], [0.47, 0.14], [0.32, 0.62], [-0.33, 0.62]];
  const teal = '#12b5a6';
  const wave = (offset) => (x) => -0.27 + offset - Math.sin(x * 5.2 + 0.6) * 0.09;
  const stripe = (from, to, color) => {
    const xs = Array.from({ length: 21 }, (_, i) => -0.5 + i * 0.05);
    return plate([...xs.map((x) => [x, Math.max(-0.6, from(x))]), ...xs.reverse().map((x) => [x, to(x)])], 0.008, color, { bevel: 0.002, at: [0, 0, 0.078] });
  };
  const sticker = (x, y, r, color, sides = 20, turn = 0) => disc(r, 0.012, color, [x, y, 0.083], [HALF, turn, 0], sides);
  const bodywork = [stripe(() => -0.6, wave(-0.17), '#ff7a1f'), stripe(wave(-0.17), wave(-0.08), '#ffd23a'), stripe(wave(-0.08), wave(0), '#ff3f8e')];
  const parts = [
    glossy(plate(shell, 0.09, teal, { holes: [glass], bevel: 0.03 }), 0.6),
    ...bodywork.map((g) => glossy(g, 0.35)),
    glossy(plate([[-0.55, -0.02], [0.57, -0.02], [0.58, 0.05], [-0.56, 0.05]], 0.13, '#fff3c4', { bevel: 0.012 }), 0.6),
    glossy(plate([[-0.4, 0.16], [0.44, 0.16], [0.44, 0.19], [-0.4, 0.19]], 0.1, DARK, { bevel: 0.006 }), 0.4),
    sticker(-0.3, -0.18, 0.105, '#fff3c4'), sticker(-0.3, -0.18, 0.085, '#ff3f8e', 5), sticker(-0.3, -0.175, 0.03, '#fff3c4'),
    sticker(0.02, -0.13, 0.085, '#5b3fd6', 6), sticker(0.02, -0.13, 0.05, '#ffd23a', 3, 0.3),
    sticker(0.32, -0.2, 0.1, '#ffd23a'), sticker(0.35, -0.17, 0.018, DARK), sticker(0.28, -0.17, 0.018, DARK),
    glossy(rounded(0.026, 0.15, '#ded6ff', [0.4, 0.015, 0.105], [0, 0, HALF]), 1),
    glossy(clay([limb([-0.52, 0.2, 0.04], [-0.62, 0.24, 0.16], 0.03), blob([-0.63, 0.31, 0.19], [0.07, 0.11, 0.05])], '#ff7a1f', { cell: 0.02, k: 0.03 }), 0.5),
    /* Côté intérieur : garniture et sangle de prise. */
    plate([[-0.46, -0.58], [0.42, -0.58], [0.47, -0.06], [-0.47, -0.06]], 0.04, '#7a5cf0', { at: [0, 0, -0.07], bevel: 0.012 }),
    horn([[-0.16, 0.0, -0.09], [-0.1, 0.0, -0.17], [0.1, 0.0, -0.17], [0.16, 0.0, -0.09]], 0.026, '#ffd23a', { taper: () => 1 }),
  ];
  return parts.map((g) => g.translate(0, 0, 0.17).rotateY(HALF));
}

function zip(j, y0, y1, x, color) {
  return on(glossy(rounded(0.011, y1 - y0, color, [x, (y0 + y1) / 2, 0]), 0.8), torsoWeight(j));
}

function roz() {
  const skin = '#c67c50';
  const orange = '#ff8418';
  const teal = '#12958c';
  const yellow = '#ffd23a';
  const j = skeleton({ hip: 0.9, waist: 1.1, neck: 1.66, shoulder: 1.53, shoulderW: 0.36, upper: 0.33, fore: 0.31, hipW: 0.185, knee: 0.5, ankle: 0.12, hairAt: [-0.16, 0.45] });
  const w = torsoWeight(j);
  const face = head(j, {
    skin, scale: 1.12, width: 1.06, jaw: 1.18, neck: 0.085, nose: 1.25, iris: '#7a4a1e', brow: '#3b1c2c', browSize: 0.0145, lid: 0.66, grin: 0.036, gap: true, smile: 0.066, lash: true,
  });
  const hair = '#43203a';
  const spine = [[-0.2, 0.47, 0], [-0.36, 0.55, 0], [-0.56, 0.5, 0], [-0.74, 0.34, 0], [-0.84, 0.14, 0]];
  const girth = [0.06, 0.14, 0.2, 0.17, 0.07];
  const mass = spine.slice(1).map((p, i) => limb(spine[i], p, girth[i], girth[i + 1]));
  const tufts = [];
  for (let i = 0; i < 30; i += 1) {
    const s = 1 + (i / 30) * 2.95;
    const n = Math.floor(s);
    const at = spine[n].map((v, q) => v + (spine[n + 1][q] - v) * (s - n));
    const r = girth[n] + (girth[n + 1] - girth[n]) * (s - n);
    const a = i * 2.4;
    const out = [0, Math.sin(a), Math.cos(a)];
    const long = 0.13 + noise(i * 1.7, 3) * 0.1;
    const p0 = at.map((v, q) => v + out[q] * r * 0.55);
    const p1 = [p0[0] - long * 0.5, p0[1] + out[1] * r * 0.55 - 0.01, p0[2] + out[2] * r * 0.55];
    tufts.push([[p0, p1, [p1[0] - long, p1[1] + out[1] * long * 0.45 - 0.05, p1[2] + out[2] * long * 0.5]], 0.066]);
  }
  const cap = clay([
    blob([-0.045, 0.335, 0], [0.178, 0.185, 0.182]), blob([-0.14, 0.42, 0], [0.09, 0.09, 0.09]),
    limb([0.1, 0.45, 0.02], [0.165, 0.37, 0.1], 0.035, 0.012), limb([0.1, 0.45, 0.05], [0.1, 0.27, 0.176], 0.03, 0.01), limb([0.08, 0.45, -0.05], [0.12, 0.3, -0.172], 0.03, 0.01),
    limb([0.13, 0.44, 0], [0.19, 0.38, -0.05], 0.028, 0.008),
  ], hair, { k: 0.03, cell: 0.017, rough: (x, y, z) => Math.sin(Math.atan2(z, y - 0.3) * 22) * 0.004 });
  const solar = [
    glossy(plate([[-0.17, -0.12], [0.17, -0.12], [0.17, 0.12], [-0.17, 0.12]], 0.028, '#2b46d8', { bevel: 0.008 }), 1),
    ...[-0.085, 0, 0.085].map((x) => put(new THREE.BoxGeometry(0.008, 0.23, 0.05), '#a9d4ff', [x, 0, 0])),
    ...[-0.04, 0.04].map((y) => put(new THREE.BoxGeometry(0.33, 0.008, 0.05), '#a9d4ff', [0, y, 0])),
    plate([[-0.19, -0.14], [0.19, -0.14], [0.19, 0.14], [-0.19, 0.14]], 0.02, yellow, { bevel: 0.01, at: [0, 0, -0.018] }),
  ].map((g) => g.rotateX(-HALF).rotateX(-0.62).translate(0, 1.66, -0.45));
  const cap2 = [
    glossy(disc(0.17, 0.035, '#e6e0ff', [0, 0, 0]), 1), glossy(ring(0.16, 0.022, '#b9b0e0', [0, 0.015, 0], [HALF, 0, 0]), 1),
    ...[0, 1, 2, 3, 4].map((i) => disc(0.026, 0.045, '#6a5aa8', [Math.cos(i * 1.257) * 0.095, 0, Math.sin(i * 1.257) * 0.095], [0, 0, 0], 12)),
    glossy(ball(0.05, '#ff3f8e', [0, 0.02, 0], [1, 0.6, 1]), 1),
  ].map((g) => g.rotateX(0.78).translate(0, 1.655, 0.46));
  const parts = [
    ...on(clay([blob([0.045, 1.17, 0], [0.235, 0.17, 0.27]), blob([0, 1.02, 0], [0.22, 0.13, 0.27])], skin, { k: 0.1, cell: 0.03 }), w),
    ...on(ball(0.018, '#8a4a30', [0.272, 1.14, 0], [0.4, 1.2, 0.8]), w),
    ...on(clay([blob([0.01, 1.42, 0], [0.265, 0.23, 0.33]), blob([0.1, 1.41, 0.12], [0.18, 0.15, 0.16]), blob([0.1, 1.41, -0.12], [0.18, 0.15, 0.16]), blob([-0.03, 1.55, 0], [0.19, 0.12, 0.3])], orange, { k: 0.09, cell: 0.027, rough: folds(1.24, 0.09, 0.014) }), w),
    ...on(band([blob([0.01, 1.42, 0], [0.262, 0.23, 0.325]), blob([0.02, 1.25, 0], [0.235, 0.1, 0.285])], '#ffb02e', 1.235, 0.03, { cell: 0.024 }), w),
    ...on(collar([-0.02, 1.575, 0], 0.135, 0.175, 0.13, '#ffb02e', { tilt: 0.22, open: 0.95, thick: 0.034, deep: 1.2 }), 'chest'),
    ...on(glossy(rounded(0.012, 0.2, '#fff3c4', [0.287, 1.42, 0], [0, 0, 0.02]), 0.8), 'chest'),
    ...trousers(j, teal, { thigh: 0.17, knee: 0.155, hem: 0.1, hemAt: 0.27, pelvis: [0.24, 0.17, 0.29], puff: 0.158, cell: 0.03 }),
    ...on(clay([limb([0.16, 0.72, 0.29], [0.13, 0.6, 0.3], 0.06, 0.07)], '#0f7f86', { cell: 0.024 }), 'legR'),
    ...belt(j, yellow, 1.015, [0.252, 0.302], 0.034, [glossy(plate([[-0.055, -0.045], [0.055, -0.045], [0.055, 0.045], [-0.055, 0.045]], 0.03, '#e8263c', { at: [0.262, 1.015, 0], turn: [0, HALF, 0], bevel: 0.01 }), 0.9)]),
    ...both((s) => [
      ...sleeve(j, s, orange, { r0: 0.135, r1: 0.105, end: 1.42, cuff: '#ffb02e', cell: 0.027, deep: 0.014 }),
      ...bareArm(j, s, skin, { from: 1, r0: 0.08, r1: 0.068 }), ...fist(j, s, '#6a3fd0', 0.074, skin),
      ...on(clay([limb([0, 0.14, j[`foot${s}`][2]], [0, 0.3, j[`foot${s}`][2]], 0.066, 0.07)], WHITE, { cell: 0.02 }), `shin${s}`),
      ...sneaker(j, s, { main: '#ff3f8e', sole: WHITE, toe: '#ffd23a', size: 1.42 }),
    ]),
    ...on(solar, 'armL'), ...on(cap2, 'armR'),
    ...face.parts, ...face.place([cap], 'head'),
    ...face.place([strands(tufts, hair, { k: 0.05, cell: 0.022, extra: mass, rough: (x, y, z) => Math.sin(Math.atan2(z, y - 0.45) * 17 + x * 9) * 0.006 })], (x, y, z) => { const a = THREE.MathUtils.smoothstep(-x, 0.2, 0.38); return { hair: a, head: 1 - a, _: 0 * y * z }; }),
    ...face.place([ring(0.062, 0.026, yellow, [-0.225, 0.465, 0], [0, HALF, 0])], 'head'),
    ...face.place([glossy(ring(0.026, 0.007, yellow, [-0.015, 0.155, 0.172], [0, 0.3, 0]), 1), glossy(ring(0.026, 0.007, yellow, [-0.015, 0.155, -0.172], [0, -0.3, 0]), 1)], 'head'),
  ];
  return { joints: j, parts, prop: truckDoor() };
}

function magpie() {
  const skin = '#e8a878';
  const blue = '#2a50ee';
  const deep = '#2038b4';
  const yellow = '#ffd21f';
  const j = skeleton({ hip: 0.66, waist: 0.82, neck: 1.075, shoulder: 1.055, shoulderW: 0.16, upper: 0.21, fore: 0.2, hipW: 0.085, knee: 0.375, ankle: 0.1, hairAt: [-0.05, 0.4] });
  const w = torsoWeight(j, 0.07);
  const face = head(j, { skin, scale: 1.16, width: 1.02, neck: 0.05, iris: '#8a5a1c', brow: '#1d1430', browSize: 0.0125, lid: 0.74, grin: 0.02, smile: 0.05, lash: true });
  const black = '#1d1430';
  const spikes = [];
  for (let i = 0; i < 26; i += 1) {
    const t = (i + 0.5) / 26;
    const a = i * 2.39996;
    const up = 1 - t * 1.35;
    const r = Math.sqrt(Math.max(0, 1 - up * up));
    const dir = [Math.cos(a) * r - 0.22, up * 0.9 + 0.12, Math.sin(a) * r];
    if (dir[0] > 0.42 && dir[1] < 0.45) continue;
    const long = 0.055 + noise(i * 2.3, 5) * 0.075;
    const root = [-0.045 + dir[0] * 0.13, 0.31 + dir[1] * 0.13, dir[2] * 0.13];
    const mid = root.map((v, q) => v + dir[q] * (0.07 + long * 0.4));
    spikes.push([[root, mid, [mid[0] + dir[0] * long - 0.02, mid[1] + dir[1] * long - 0.03 - t * 0.09, mid[2] + dir[2] * long * 0.8]], 0.082]);
  }
  for (const [z, x, y] of [[-0.07, 0.2, 0.36], [0.02, 0.215, 0.39], [0.1, 0.19, 0.34]]) spikes.push([[[0.06, 0.45, z * 0.5], [0.155, 0.44, z], [x, y, z * 1.5]], 0.045]);
  const cap = blob([-0.035, 0.33, 0], [0.175, 0.182, 0.178]);
  const locks = strands(spikes, black, { k: 0.032, cell: 0.0165 });
  const parts = [
    ...on(clay([blob([0.0, 0.99, 0], [0.132, 0.12, 0.165]), blob([0, 0.88, 0], [0.12, 0.09, 0.14])], blue, { k: 0.08, cell: 0.02, rough: folds(0.85, 0.06, 0.01) }), w),
    ...on(clay([blob([0.0, 1.05, 0], [0.137, 0.055, 0.175])], yellow, { cell: 0.018 }), 'chest'),
    ...on(collar([0, 1.075, 0], 0.075, 0.1, 0.075, deep, { tilt: 0.18, open: 0.8, thick: 0.022 }), 'chest'),
    ...zip(j, 0.87, 1.08, 0.139, yellow),
    ...belt(j, yellow, 0.8, [0.134, 0.152], 0.02, [rounded(0.008, 0.09, yellow, [0.135, 0.755, 0.02], [0, 0, 0.08]), rounded(0.008, 0.07, yellow, [0.135, 0.765, -0.02], [0, 0, 0.05])]),
    ...trousers(j, blue, { patches: [[yellow, (x, y, z) => Math.max(Math.abs(y - 0.475) - 0.055, -x + 0.02, Math.abs(z - 0.1) - 0.055)], ['#ff5fa8', (x, y, z) => Math.max(Math.abs(y - 0.31) - 0.045, -x + 0.03, Math.abs(z + 0.11) - 0.06)], [deep, (x, y, z) => Math.max(Math.abs(y - 0.5) - 0.05, x + 0.02, Math.abs(z + 0.09) - 0.05)]], thigh: 0.088, knee: 0.086, hem: 0.055, hemAt: 0.2, pelvis: [0.13, 0.11, 0.145], puff: 0.088, cell: 0.019 }),
    ...on(clay([blob([0.01, 0.55, 0.185], [0.055, 0.065, 0.025])], yellow, { cell: 0.013 }), 'legR'),
    ...on(clay([blob([0.01, 0.55, -0.185], [0.055, 0.065, 0.025])], '#ff5fa8', { cell: 0.013 }), 'legL'),
    ...both((s) => [
      ...sleeve(j, s, blue, { r0: 0.058, r1: 0.054, end: 1.8, cuff: yellow, cell: 0.017, deep: 0.008 }),
      ...on(clay([blob(j[`fore${s}`], [0.062, 0.05, 0.062])], yellow, { cell: 0.016 }), armWeight(j, s)),
      ...fist(j, s, yellow, 0.05, yellow),
      ...on(clay([limb([0, 0.1, j[`foot${s}`][2]], [0, 0.22, j[`foot${s}`][2]], 0.038, 0.042)], skin, { cell: 0.014 }), `shin${s}`),
      ...on(ring(0.056, 0.018, yellow, [0, 0.2, j[`foot${s}`][2]], [HALF, 0, 0]), `shin${s}`),
      ...sneaker(j, s, { main: blue, sole: WHITE, toe: yellow, size: 1.02 }),
    ]),
    ...face.parts,
    ...face.place([clay([cap], black, { cell: 0.017 }), locks], (x, y) => { const a = THREE.MathUtils.smoothstep(Math.hypot(x + 0.04, y - 0.32), 0.19, 0.34) * 0.8; return { hair: a, head: 1 - a }; }),
    ...face.place([rounded(0.012, 0.055, '#ff5fa8', [0.1, 0.395, 0.17], [0.5, 0, 0.7]), rounded(0.012, 0.055, yellow, [0.075, 0.36, 0.182], [0.4, 0, 0.7])], 'head'),
  ];
  const red = '#f0264f';
  const prop = [
    glossy(disc(0.028, 1.5, '#8a6cff', [0.3, 0, 0], [0, 0, HALF], 12), 0.7),
    ...[-0.28, -0.1, 0.08].map((x) => ring(0.03, 0.012, yellow, [x, 0, 0], [0, HALF, 0])),
    glossy(nut(0.07, '#19c7b0', 0.05).rotateY(HALF).translate(-0.46, 0, 0), 0.8),
    glossy(put(new THREE.TorusGeometry(0.2, 0.075, 12, 26, Math.PI), red, [1.2, 0, 0], [0, 0, HALF]), 0.8),
    ...[0.2, -0.2].flatMap((y) => [glossy(disc(0.075, 0.2, red, [1.3, y, 0], [0, 0, HALF]), 0.8), glossy(disc(0.079, 0.09, '#f2eeff', [1.44, y, 0], [0, 0, HALF]), 1)]),
    ring(0.085, 0.03, yellow, [1.0, 0, 0], [0, HALF, 0]),
    mark(put(new THREE.IcosahedronGeometry(0.06, 1), '#7df2ff', [1.1, 0, 0]), { kind: 2 }),
  ];
  return { joints: j, parts, prop, scrapAt: [1.42, 0, 0] };
}

function carom() {
  const skin = '#6d3d28';
  const pink = '#ff2e88';
  const navy = '#2b3a94';
  const j = skeleton({ hip: 0.99, waist: 1.17, neck: 1.525, shoulder: 1.47, shoulderW: 0.19, upper: 0.29, fore: 0.27, hipW: 0.1, knee: 0.54, ankle: 0.1, hairAt: [-0.03, 0.44] });
  const w = torsoWeight(j, 0.08);
  const face = head(j, { skin, scale: 1.0, width: 0.94, neck: 0.052, iris: '#3a1c12', brow: '#1a0d14', lid: 0.56, grin: 0, smile: 0.046, lips: '#8c3b3f', lash: true });
  const dark = '#2b1626';
  const tips = ['#ffd23a', '#29d3c0', '#ff2e88', '#ffd23a', '#8a6cff'];
  const locks = [];
  const beads = [];
  const root = [-0.05, 0.48, 0];
  for (let i = 0; i < 19; i += 1) {
    const a = i * 2.39996;
    const q = Math.sqrt((i + 0.5) / 19);
    const dir = [Math.cos(a) * q * 0.8 - 0.12, 1 - q * 0.62, Math.sin(a) * q * 0.85];
    const long = 0.16 + noise(i * 1.3, 8) * 0.1;
    const mid = root.map((v, k) => v + dir[k] * long * 0.75);
    const end = [mid[0] + dir[0] * long * 1.0, mid[1] + dir[1] * long * 0.3 - q * 0.1, mid[2] + dir[2] * long * 1.0];
    locks.push([[root, mid, end], 0.034]);
    beads.push(ball(0.021, tips[i % tips.length], end, [1, 1.3, 1]));
  }
  const falls = [[0.1, 0.44, 0.1, 0.16, 0.2, 0.155], [0.05, 0.44, 0.13, 0.05, 0.13, 0.19], [-0.02, 0.42, -0.14, 0.0, 0.12, -0.19], [0.12, 0.45, -0.06, 0.18, 0.27, -0.14]];
  for (const [a, b, c, d, e, f] of falls) {
    locks.push([[[a, b, c], [(a + d) / 2 + 0.035, (b + e) / 2, (c + f) / 2 + Math.sign(f) * 0.018], [d, e, f]], 0.027]);
    beads.push(ball(0.018, tips[beads.length % tips.length], [d, e, f], [1, 1.3, 1]));
  }
  const sway = (x, y) => { const a = THREE.MathUtils.smoothstep(y, 0.5, 0.66) * 0.9; return { hair: a, head: 1 - a, _: x * 0 }; };
  const parts = [
    ...on(clay([blob([0.01, 1.36, 0], [0.165, 0.165, 0.215]), blob([0.015, 1.2, 0], [0.175, 0.11, 0.2]), blob([-0.01, 1.47, 0], [0.12, 0.08, 0.19])], pink, { k: 0.09, cell: 0.022, rough: folds(1.13, 0.09, 0.016) }), w),
    ...on(band([blob([0.012, 1.16, 0], [0.168, 0.12, 0.19])], '#d81d70', 1.115, 0.026, { cell: 0.018, thick: 0.004 }), w),
    ...on(clay([limb([0.12, 1.17, 0.09], [0.165, 1.24, 0.03], 0.028), limb([0.12, 1.17, -0.09], [0.165, 1.24, -0.03], 0.028)], '#d81d70', { k: 0.03, cell: 0.017 }), w),
    ...on([clay([blob([-0.125, 1.47, 0], [0.07, 0.085, 0.13]), blob([-0.15, 1.41, 0], [0.045, 0.07, 0.07])], '#ff62a6', { k: 0.06, cell: 0.02 }), collar([-0.01, 1.5, 0], 0.12, 0.14, 0.07, '#ff62a6', { tilt: 0.3, open: 0.5, thick: 0.045, deep: 1.1 })], 'chest'),
    ...on([rounded(0.007, 0.12, WHITE, [0.165, 1.42, 0.04], [0, 0, 0.1]), rounded(0.007, 0.1, WHITE, [0.165, 1.43, -0.04], [0, 0, 0.1])], 'chest'),
    ...trousers(j, navy, { thigh: 0.108, knee: 0.104, hem: 0.115, hemAt: 0.14, pelvis: [0.14, 0.13, 0.17], cell: 0.022 }),
    ...on([1, -1].map((k) => rounded(0.009, 0.62, '#29d3c0', [0.0, 0.52, k * (j.shinR[2] + 0.1)], [0, 0, 0])), (x, y, z) => { const s = z > 0 ? 'R' : 'L'; const a = THREE.MathUtils.smoothstep(y, 0.47, 0.61); return { [`leg${s}`]: a, [`shin${s}`]: 1 - a }; }),
    ...belt(j, '#ffd23a', 1.07, [0.147, 0.176], 0.018),
    /* Sachet de billes transparent. */
    ...on([
      mark(tint(new THREE.SphereGeometry(0.085, 16, 12).scale(0.75, 1.1, 1), '#c9ecff').translate(0.06, 0.93, 0.235), { kind: 3, gloss: 1 }),
      ...[['#ffd23a', 0.05, 0.88, 0.22], ['#29d3c0', 0.09, 0.9, 0.25], ['#ff5fa8', 0.04, 0.93, 0.26], ['#7dff5a', 0.075, 0.95, 0.215], ['#8a6cff', 0.055, 0.985, 0.24]].map(([c, x, y, z]) => glossy(ball(0.027, c, [x, y, z]), 1)),
      ring(0.045, 0.012, '#ffd23a', [0.06, 1.02, 0.235], [HALF, 0, 0]),
    ], 'hips'),
    ...both((s) => [
      ...sleeve(j, s, pink, { r0: 0.08, r1: 0.076, end: 1.62, cuff: '#d81d70', cell: 0.02, deep: 0.014 }),
      ...bareArm(j, s, skin, { from: 1, r0: 0.045, r1: 0.04 }), ...fist(j, s, skin, 0.048),
      ...sneaker(j, s, { main: WHITE, sole: '#29d3c0', toe: pink, lace: navy, size: 1.12 }),
    ]),
    ...face.parts,
    ...face.place([clay([blob([-0.035, 0.345, 0], [0.17, 0.165, 0.16])], dark, { cell: 0.016, rough: (x, y, z) => Math.sin(z * 95) * 0.004 }), ring(0.062, 0.022, pink, [-0.05, 0.505, 0], [HALF, 0, 0])], 'head'),
    ...face.place([strands(locks, dark, { k: 0.008, cell: 0.0145 }), ...beads.map((g) => glossy(g, 0.6))], sway),
    ...face.place([glossy(ring(0.034, 0.007, '#ffd23a', [-0.01, 0.145, 0.158], [0, 0.2, 0]), 1), glossy(ring(0.034, 0.007, '#ffd23a', [-0.01, 0.145, -0.158], [0, -0.2, 0]), 1)], 'head'),
  ];
  /* Lance-pierre en tube de cadre de vélo. */
  const tube = (points, color, r = 0.05) => glossy(horn(points, r, color, { taper: () => 1, sides: 12 }), 0.75);
  const pour = (x, y) => (y > 0.5 ? '#ffd23a' : y > 0.2 && y < 0.27 ? '#ff2e88' : '#12b5a6');
  const prop = [
    tube([[0, -0.5, 0], [0, 0.1, 0], [0.01, 0.34, 0.14], [0.02, 0.74, 0.27]], pour), tube([[0, 0.06, 0], [0.01, 0.34, -0.14], [0.02, 0.74, -0.27]], pour),
    ...[-0.12, -0.04, 0.04].map((y) => ring(0.052, 0.022, '#ff2e88', [0, y, 0], [HALF, 0, 0])),
    glossy(ball(0.066, '#ffd23a', [0, -0.5, 0]), 0.8),
    ...[0.27, -0.27].flatMap((z) => [ring(0.056, 0.02, '#8a6cff', [0.02, 0.7, z], [HALF, 0, 0]), glossy(ball(0.06, '#ff2e88', [0.02, 0.76, z]), 0.6), horn([[0.02, 0.7, z], [-0.14, 0.6, z * 0.6], [-0.3, 0.5, z * 0.12]], 0.016, '#fff3c4', { taper: () => 1, sides: 7 })]),
    clay([blob([-0.31, 0.5, 0], [0.03, 0.05, 0.06])], '#8a6cff', { cell: 0.014 }),
    glossy(ball(0.05, '#7dff5a', [-0.28, 0.5, 0]), 1),
  ];
  return { joints: j, parts, prop };
}

function drip() {
  const skin = '#eab38d';
  const red = '#ee2a42';
  const mint = '#48eaa9';
  const splats = [[mint, [0.1, 0.62, 0.14], 0.05], ['#ffd21f', [0.12, 0.5, -0.11], 0.055], ['#29c7ff', [0.08, 0.4, 0.15], 0.045], [mint, [0.1, 0.72, -0.12], 0.035], ['#ff5fa8', [0.12, 0.33, -0.08], 0.035],
    ['#ffd21f', [-0.12, 0.66, 0.1], 0.06], ['#29c7ff', [-0.12, 0.76, -0.09], 0.05], [mint, [-0.1, 0.42, -0.12], 0.055], ['#ffd21f', [0.02, 0.58, 0.2], 0.04], ['#29c7ff', [0.02, 0.6, -0.2], 0.05]]
    .map(([tone, at, r]) => [tone, spot(at, r)]);
  const j = skeleton({ hip: 0.86, waist: 1.02, neck: 1.335, shoulder: 1.3, shoulderW: 0.18, upper: 0.26, fore: 0.25, hipW: 0.095, knee: 0.48, ankle: 0.1, hairAt: [-0.02, 0.44] });
  const w = torsoWeight(j, 0.08);
  const face = head(j, {
    skin, scale: 1.04, width: 0.98, neck: 0.055, jaw: 1.05, iris: '#1f8f6a', brow: '#1f8a62', browSize: 0.013, lid: 0.68, grin: 0.018, smile: 0.05,
    paint: (x, y, z) => (y > 0.33 && x < 0.13 - Math.max(0, y - 0.42) ? '#8fcfa4' : skin),
  });
  const crest = [];
  for (let i = 0; i < 9; i += 1) {
    const t = i / 8;
    const a = 0.62 + t * 2.1;
    const root = [Math.cos(a) * 0.155 - 0.01, 0.31 + Math.sin(a) * 0.16, 0];
    const long = 0.2 + Math.sin(t * Math.PI * 0.85 + 0.25) * 0.15;
    const mid = [root[0] + Math.cos(a) * long * 0.45 + 0.01, root[1] + Math.sin(a) * long * 0.6, Math.sin(i * 2) * 0.012];
    crest.push([[root, mid, [mid[0] + Math.cos(a) * long * 0.4 - 0.1, mid[1] + Math.sin(a) * long * 0.55 + 0.02, Math.sin(i * 3) * 0.02]], 0.06]);
  }
  const tank = [
    glossy(put(new THREE.CapsuleGeometry(0.105, 0.3, 8, 22), (x, y) => { const q = y + Math.sin(x * 22) * 0.02; return q > 1.26 ? '#8a6cff' : q > 1.12 ? '#ff5fa8' : q > 1.0 ? '#ffd21f' : '#19a9e6'; }, [-0.24, 1.14, 0]), 0.9),
    glossy(disc(0.04, 0.09, '#e6e0ff', [-0.24, 1.42, 0]), 1), glossy(ring(0.05, 0.014, red, [-0.24, 1.47, 0], [HALF, 0, 0]), 0.8),
    ring(0.108, 0.013, '#2d2340', [-0.24, 1.2, 0], [HALF, 0, 0]), ring(0.108, 0.013, '#2d2340', [-0.24, 1.05, 0], [HALF, 0, 0]),
    horn([[-0.24, 0.99, 0.08], [-0.2, 0.86, 0.22], [-0.05, 0.84, 0.3], [0.05, 0.94, 0.3]], 0.016, mint, { taper: () => 1, steps: 24, sides: 8 }),
  ];
  const strap = (k) => horn([[0.125, 1.16, k * 0.085], [0.125, 1.28, k * 0.095], [0.04, 1.365, k * 0.1], [-0.09, 1.33, k * 0.09], [-0.14, 1.14, k * 0.05]], 0.021, red, { taper: () => 1, steps: 26, sides: 8 });
  const parts = [
    ...on(clay([blob([0, 1.23, 0], [0.12, 0.135, 0.17]), blob([0, 1.07, 0], [0.115, 0.13, 0.145]), blob([-0.005, 1.31, 0], [0.09, 0.05, 0.15])], '#3a2c5e', { k: 0.08, cell: 0.02 }), w),
    ...on(clay([limb([-0.01, 1.3, 0], [0.005, 1.4, 0], 0.068, 0.056), limb([0, 1.325, -0.1], [0, 1.325, 0.1], 0.05)], skin, { k: 0.05, cell: 0.018 }), 'chest'),
    ...on(plate([[-0.095, -0.1], [0.095, -0.1], [0.085, 0.1], [-0.085, 0.1]], 0.03, red, { at: [0.128, 1.09, 0], turn: [0, HALF, 0], bevel: 0.012 }), w),
    ...on(plate([[-0.05, -0.035], [0.05, -0.035], [0.05, 0.035], [-0.05, 0.035]], 0.02, '#c91f36', { at: [0.153, 1.1, 0], turn: [0, HALF, 0], bevel: 0.008 }), w),
    ...on([strap(1), strap(-1)], w), ...on([glossy(ball(0.022, '#ffd21f', [0.15, 1.18, 0.085]), 0.9), glossy(ball(0.022, '#ffd21f', [0.15, 1.18, -0.085]), 0.9)], w),
    ...trousers(j, red, { patches: splats, thigh: 0.1, knee: 0.095, hem: 0.08, hemAt: 0.24, pelvis: [0.14, 0.14, 0.165], cell: 0.02 }),
    ...on(tank, 'chest'),
    ...both((s) => [
      ...bareArm(j, s, skin, { r0: 0.05, r1: 0.042, muscle: 0.18 }),
      ...fist(j, s, '#3a2c5e', 0.05, skin),
      ...on(ring(0.043, 0.013, s === 'L' ? '#ffd21f' : '#ff5fa8', [0, 0, 0], [s === 'L' ? -0.95 : 0.95, 0, 0]).translate(j[`hand${s}`][0], j[`hand${s}`][1] + 0.03, j[`hand${s}`][2] * 0.955), `fore${s}`),
      ...on([ring(0.082, 0.02, '#ff9aa6', [0, 0.235, j[`foot${s}`][2]], [HALF, 0, 0]), clay([limb([0, 0.12, j[`foot${s}`][2]], [0, 0.25, j[`foot${s}`][2]], 0.042, 0.045)], '#ffd21f', { cell: 0.015 })], `shin${s}`),
      ...sneaker(j, s, { main: '#3a2c5e', sole: WHITE, toe: WHITE, lace: mint, size: 1.1 }),
    ]),
    ...face.parts,
    ...face.place([strands(crest, (x, y) => (y > 0.62 ? '#a8ffd9' : mint), { k: 0.05, cell: 0.015 })], (x, y) => { const a = THREE.MathUtils.smoothstep(Math.hypot(x, y - 0.3), 0.2, 0.36) * 0.85; return { hair: a, head: 1 - a }; }),
    ...face.place([glossy(ball(0.017, '#ffd21f', [-0.01, 0.185, 0.168]), 1), glossy(ball(0.017, '#ffd21f', [-0.01, 0.185, -0.168]), 1)], 'head'),
  ];
  const prop = [
    clay([limb([0, 0.02, 0], [-0.03, -0.11, 0], 0.03, 0.036)], '#ff5fa8', { cell: 0.014 }),
    glossy(disc(0.034, 0.3, '#8a6cff', [0.12, 0.05, 0], [0, 0, HALF], 14), 0.8), glossy(ring(0.036, 0.012, '#ffd21f', [0.05, 0.05, 0], [0, HALF, 0]), 0.8),
    glossy(put(new THREE.CylinderGeometry(0.075, 0.03, 0.1, 18), '#ffd21f', [0.31, 0.05, 0], [0, 0, -HALF]), 0.8),
    glossy(put(new THREE.CapsuleGeometry(0.045, 0.07, 5, 12), mint, [0.1, 0.13, 0]), 0.9), horn([[0.06, 0.02, 0], [0.07, -0.04, 0], [0.03, -0.05, 0]], 0.009, DARK, { taper: () => 1, sides: 6 }),
  ];
  return { joints: j, parts, prop };
}

export const CHAMPIONS = { roz, magpie, carom, drip };
