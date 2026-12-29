import * as THREE from 'three';
import { blob, clay, horn, limb, plate, put, weld } from './clay.js';
import { paintMaterial } from './paint.js';

const DARK = '#241733';
const WHITE = '#fff8ea';

/** Yeux, sourcils et bouche. `x`, `y` : devant et hauteur du visage. */
function face({ x, y, gap, size, brow, smile, tooth = false }) {
  const parts = [];
  for (const s of [-1, 1]) {
    parts.push(
      put(new THREE.SphereGeometry(size, 12, 10), WHITE, [x, y, s * gap], [0, 0, 0], [0.5, 1, 0.8]),
      put(new THREE.SphereGeometry(size * 0.55, 10, 8), DARK, [x + size * 0.36, y - size * 0.05, s * gap * 0.93], [0, 0, 0], [0.5, 1, 0.8]),
      put(new THREE.CapsuleGeometry(size * 0.2, size * 1.7, 3, 8), brow, [x + 0.03, y + size * 1.35, s * gap], [Math.PI / 2 - s * 0.22, 0, 0]),
    );
  }
  const mouth = new THREE.Shape();
  mouth.moveTo(-smile, 0.03);
  mouth.quadraticCurveTo(0, -0.02, smile, 0.075);
  mouth.quadraticCurveTo(smile * 0.5, -0.15, -smile * 0.4, -0.09);
  mouth.closePath();
  const grin = (color, k, dx) => put(new THREE.ExtrudeGeometry(mouth, { depth: 0.03, bevelEnabled: false }), color, [x + dx, y - size * 2.05, 0], [0, Math.PI / 2, 0], k);
  parts.push(grin(DARK, 1.18, -0.01), grin(WHITE, 0.92, 0.012));
  if (tooth) parts.push(put(new THREE.BoxGeometry(0.04, 0.07, 0.045), DARK, [x + 0.045, y - size * 2.12, -0.02]));
  return parts;
}

const shoe = (color, sole, s = 1) => [
  clay([blob([0.08 * s, 0.09 * s, 0], [0.2 * s, 0.11 * s, 0.12 * s])], color, { cell: 0.035 }),
  put(new THREE.CylinderGeometry(0.13 * s, 0.14 * s, 0.05, 14), sole, [0.07 * s, 0.03, 0], [0, 0, 0], [1.5, 1, 0.95]),
];

/** Jambe dont le pivot est à la hanche, à la hauteur `hip`. */
function leg(hip, cloth, skin, foot, { r = 0.15, cuff = 0.3 } = {}) {
  const parts = [
    clay([limb([0, 0, 0], [0, -hip + cuff, 0], r, r * 0.85)], cloth, { cell: 0.045 }),
    put(new THREE.CylinderGeometry(r * 0.55, r * 0.5, cuff, 10), skin, [0, -hip + cuff / 2 + 0.05, 0]),
  ];
  for (const g of foot) parts.push(g.translate(0, -hip, 0));
  return parts;
}

/** Bras dont le pivot est à l'épaule, main devant. */
function arm(sleeve, skin, glove, { r = 0.11, reach = 0.55, drop = 0.42 } = {}) {
  const elbow = [reach * 0.25, -drop, 0];
  const hand = [reach, -drop * 0.75, 0];
  return [
    clay([limb([0, 0, 0], elbow, r, r * 0.85)], sleeve, { cell: 0.04 }),
    clay([limb(elbow, hand, r * 0.8, r * 0.7)], skin, { cell: 0.04 }),
    clay([blob(hand, r * 1.25)], glove, { cell: 0.035 }),
  ];
}

const bolt = (at, color = '#ffd84a', r = 0.05) => put(new THREE.SphereGeometry(r, 8, 6), color, at);

function door() {
  const outline = [[-0.62, -0.75], [0.6, -0.75], [0.68, 0.1], [0.42, 0.78], [-0.36, 0.78], [-0.62, 0.15]];
  const window = [[-0.44, 0.18], [0.5, 0.18], [0.32, 0.64], [-0.28, 0.64]];
  const sticker = (x, y, r, color, sides = 20) => put(new THREE.CylinderGeometry(r, r, 0.04, sides), color, [x, y, 0.1], [Math.PI / 2, 0, 0]);
  return [
    plate(outline, 0.1, (x, y) => (y < -0.42 ? '#ff7a1f' : '#19b8a6'), { holes: [window] }),
    plate([[-0.6, -0.36], [0.65, -0.22], [0.66, -0.08], [-0.6, -0.22]], 0.13, '#ffd23a', { bevel: 0.01 }),
    sticker(-0.36, -0.55, 0.13, '#ff3f8e'), sticker(-0.36, -0.55, 0.07, '#fff3c4', 5),
    sticker(0.02, -0.52, 0.11, '#5b3fd6', 6), sticker(0.36, -0.55, 0.14, '#fff3c4'), sticker(0.36, -0.55, 0.08, '#e8263c', 3),
    put(new THREE.CapsuleGeometry(0.035, 0.16, 3, 8), WHITE, [0.45, 0.04, 0.1], [0, 0, Math.PI / 2]),
  ];
}

const BUILD = {
  roz() {
    const skin = '#c67c50';
    const orange = '#ff7a1f';
    const teal = '#159e93';
    return {
      hip: 0.72, shoulder: [0, 1.42, 0.52], head: [0.02, 1.62, 0], stance: 0.24,
      torso: [
        clay([blob([0, 0.95, 0], [0.42, 0.42, 0.48]), blob([0.02, 1.3, 0], [0.4, 0.3, 0.56])], (x, y) => (y > 1.02 ? orange : teal), { k: 0.2 }),
        put(new THREE.TorusGeometry(0.44, 0.045, 8, 24), '#ffd23a', [0, 0.86, 0], [Math.PI / 2, 0, 0], [0.98, 1.1, 1]),
        put(new THREE.CapsuleGeometry(0.05, 0.86, 4, 8), '#5b3fd6', [0.33, 1.2, 0], [0.75, 0, 0.1]),
        put(new THREE.CylinderGeometry(0.3, 0.34, 0.09, 20), '#d9d2f0', [0, 1.6, -0.62], [-0.5, 0, 0]),
        put(new THREE.SphereGeometry(0.1, 10, 8), '#ff3f8e', [0, 1.66, -0.65]),
        plate([[-0.3, -0.22], [0.3, -0.22], [0.3, 0.22], [-0.3, 0.22]], 0.05, '#2f49c9', { at: [0, 1.62, 0.64], turn: [Math.PI / 2 + 0.5, 0, 0] }),
        put(new THREE.BoxGeometry(0.62, 0.02, 0.03), '#ffd23a', [0, 1.66, 0.62], [0.5, 0, 0]),
      ],
      face: [
        clay([blob([0.02, 0.3, 0], [0.33, 0.36, 0.34]), blob([0.12, 0.12, 0], [0.24, 0.16, 0.24])], skin, { k: 0.15, cell: 0.05 }),
        ...face({ x: 0.33, y: 0.36, gap: 0.13, size: 0.075, brow: '#3b2030', smile: 0.17, tooth: true }),
        clay([blob([-0.08, 0.46, 0], [0.34, 0.3, 0.37]), blob([-0.3, 0.62, 0], 0.2), limb([-0.36, 0.72, 0], [-0.75, 0.62, 0.1], 0.19, 0.12), limb([-0.7, 0.62, 0.08], [-0.92, 0.3, 0.16], 0.14, 0.05), limb([-0.4, 0.74, 0], [-0.7, 0.86, -0.18], 0.13, 0.04)], '#4a2238', { k: 0.1, cell: 0.05 }),
        put(new THREE.TorusGeometry(0.17, 0.05, 8, 14), '#ffd23a', [-0.36, 0.68, 0], [0, 1.2, 0]),
      ],
      left: arm(orange, skin, teal, { r: 0.17, reach: 0.62, drop: 0.46 }),
      right: arm(orange, skin, teal, { r: 0.17, reach: 0.62, drop: 0.46 }),
      legs: () => leg(0.72, teal, skin, shoe('#ff3f8e', '#fff3c4', 1.25), { r: 0.21, cuff: 0.2 }),
      prop: door().map((g) => g.rotateY(Math.PI / 2)), propAt: [0.62, -0.42, -0.36], hand: 'right',
    };
  },
  magpie() {
    const skin = '#e8a878';
    const blue = '#2a4be0';
    const yellow = '#ffd21f';
    const spikes = [[-0.1, 0.75, 0, 0.2], [0.12, 0.72, 0.2, 0.05], [0.1, 0.72, -0.22, 0.05], [-0.35, 0.6, 0.3, 0.2], [-0.35, 0.62, -0.3, 0.2], [-0.5, 0.42, 0, 0.3], [-0.42, 0.2, 0.3, 0.3], [-0.42, 0.2, -0.3, 0.3], [0, 0.45, 0.46, 0], [0, 0.45, -0.46, 0]];
    return {
      hip: 0.56, shoulder: [0, 1.08, 0.27], head: [0, 1.14, 0], stance: 0.13,
      torso: [
        clay([blob([0, 0.95, 0], [0.24, 0.25, 0.29]), blob([0, 0.7, 0], [0.22, 0.2, 0.26])], (x, y) => (y > 0.74 ? blue : '#2036a8'), { k: 0.1, cell: 0.045 }),
        put(new THREE.TorusGeometry(0.24, 0.05, 8, 20), yellow, [0, 0.74, 0], [Math.PI / 2, 0, 0]),
        put(new THREE.TorusGeometry(0.2, 0.08, 8, 20), blue, [0, 1.16, 0], [Math.PI / 2, 0, 0]),
        put(new THREE.CapsuleGeometry(0.025, 0.3, 3, 6), yellow, [0.235, 0.95, 0], [0, 0, 0.05]),
        put(new THREE.BoxGeometry(0.03, 0.12, 0.12), '#ff5fa8', [0.215, 0.95, 0.14]),
      ],
      face: [
        clay([blob([0.02, 0.3, 0], [0.31, 0.32, 0.33])], skin, { cell: 0.05 }),
        ...face({ x: 0.31, y: 0.31, gap: 0.13, size: 0.085, brow: DARK, smile: 0.12 }),
        clay([blob([-0.1, 0.42, 0], [0.34, 0.32, 0.38]), ...spikes.map(([x, y, z, drop]) => limb([x * 0.5, 0.42 + (y - 0.42) * 0.5, z * 0.5], [x * 1.5, y + 0.12 - drop, z * 1.45], 0.17, 0.02))], '#1d1430', { k: 0.05, cell: 0.05 }),
        put(new THREE.CapsuleGeometry(0.03, 0.16, 3, 6), '#ff5fa8', [0.2, 0.62, 0.2], [0.6, 0, 0.4]),
      ],
      left: arm(blue, blue, yellow, { r: 0.09, reach: 0.4, drop: 0.3 }),
      right: arm(blue, blue, yellow, { r: 0.09, reach: 0.4, drop: 0.3 }),
      legs: () => leg(0.56, blue, skin, shoe(yellow, blue, 1.05), { r: 0.14, cuff: 0.14 }),
      prop: [
        put(new THREE.CylinderGeometry(0.04, 0.04, 1.7, 10), '#7a5cf0', [0.35, 0.1, 0], [0, 0, -Math.PI / 2]),
        put(new THREE.TorusGeometry(0.24, 0.1, 10, 20, Math.PI), '#f0264f', [1.28, 0.1, 0], [0, 0, Math.PI / 2]),
        put(new THREE.CylinderGeometry(0.1, 0.1, 0.24, 12), '#f0264f', [1.38, 0.34, 0], [0, 0, Math.PI / 2]),
        put(new THREE.CylinderGeometry(0.1, 0.1, 0.24, 12), '#f0264f', [1.38, -0.14, 0], [0, 0, Math.PI / 2]),
        put(new THREE.CylinderGeometry(0.105, 0.105, 0.12, 12), WHITE, [1.54, 0.34, 0], [0, 0, Math.PI / 2]),
        put(new THREE.CylinderGeometry(0.105, 0.105, 0.12, 12), WHITE, [1.54, -0.14, 0], [0, 0, Math.PI / 2]),
      ],
      propAt: [0.4, -0.22, 0], hand: 'right', scrapAt: [1.5, 0.1, 0],
    };
  },
  carom() {
    const skin = '#6d3d28';
    const pink = '#ff2e88';
    const navy = '#27357f';
    const curls = [];
    for (let i = 0; i < 26; i += 1) {
      const a = i * 2.4;
      const y = i / 26;
      const r = Math.sqrt(1 - y * y) * 0.32;
      curls.push(blob([-0.05 + Math.cos(a) * r, 0.42 + y * 0.26, Math.sin(a) * r], 0.1));
    }
    return {
      hip: 0.9, shoulder: [0, 1.52, 0.27], head: [0, 1.62, 0], stance: 0.12,
      torso: [
        clay([blob([0, 1.4, 0], [0.22, 0.24, 0.3]), blob([0, 1.05, 0], [0.19, 0.24, 0.23])], (x, y) => (y > 1.2 ? pink : navy), { k: 0.12, cell: 0.045 }),
        put(new THREE.TorusGeometry(0.19, 0.06, 8, 18), pink, [0, 1.62, 0], [Math.PI / 2, 0, 0]),
        put(new THREE.CylinderGeometry(0.16, 0.16, 0.07, 18), '#ffd84a', [-0.02, 1.02, 0.25], [Math.PI / 2, 0, 0]),
        put(new THREE.TorusGeometry(0.21, 0.04, 8, 18), '#ffd84a', [0, 1.02, 0], [Math.PI / 2, 0, 0]),
        ...[[-0.12, 0.86, -0.24, '#29c7ff'], [0.02, 0.84, -0.28, '#ffd84a'], [-0.06, 0.96, -0.27, '#7dff5a'], [0.08, 0.95, -0.25, WHITE]].map(([x, y, z, c]) => bolt([x, y, z], c, 0.085)),
      ],
      face: [
        clay([blob([0, 0.28, 0], [0.26, 0.32, 0.27])], skin, { cell: 0.045 }),
        ...face({ x: 0.255, y: 0.31, gap: 0.11, size: 0.07, brow: DARK, smile: 0.11 }),
        clay(curls, '#2b1626', { k: 0.03, cell: 0.045 }),
        put(new THREE.TorusGeometry(0.07, 0.02, 6, 14), '#ffd84a', [0, 0.14, 0.27]),
        put(new THREE.TorusGeometry(0.07, 0.02, 6, 14), '#ffd84a', [0, 0.14, -0.27]),
      ],
      left: arm(navy, skin, pink, { r: 0.085, reach: 0.55, drop: 0.36 }),
      right: arm(navy, skin, pink, { r: 0.085, reach: 0.55, drop: 0.36 }),
      legs: () => leg(0.9, navy, skin, shoe(pink, WHITE, 1.05), { r: 0.12, cuff: 0.2 }),
      prop: [
        horn([[0, -0.55, 0], [0, 0.15, 0], [0.02, 0.42, 0.18], [0.04, 0.85, 0.32]], 0.075, (x, y) => (y > 0.3 ? '#ffd84a' : '#19b8a6'), { taper: () => 1 }),
        horn([[0, 0.15, 0], [0.02, 0.42, -0.18], [0.04, 0.85, -0.32]], 0.075, (x, y) => (y > 0.3 ? '#ffd84a' : '#19b8a6'), { taper: () => 1 }),
        put(new THREE.CapsuleGeometry(0.1, 0.24, 4, 10), pink, [0, -0.32, 0]),
        limbBand([0.04, 0.8, 0.32], [-0.35, 0.55, 0]), limbBand([0.04, 0.8, -0.32], [-0.35, 0.55, 0]),
        bolt([-0.38, 0.55, 0], '#29c7ff', 0.11), bolt([0.04, 0.85, 0.32], pink, 0.1), bolt([0.04, 0.85, -0.32], pink, 0.1),
      ],
      propAt: [0.55, -0.1, 0], hand: 'right',
    };
  },
  drip() {
    const skin = '#eab38d';
    const red = '#ea2740';
    const mint = '#4ce8a8';
    const splat = (x, y, z) => {
      const v = Math.sin(x * 23) * Math.sin(y * 19 + 1) * Math.sin(z * 21 + 2);
      return v > 0.42 ? '#ffd21f' : v < -0.42 ? mint : red;
    };
    const crest = [];
    for (let i = 0; i < 6; i += 1) {
      const a = 0.35 + i * 0.42;
      crest.push(limb([Math.cos(a) * 0.24, 0.34 + Math.sin(a) * 0.24, 0], [Math.cos(a) * 0.5 - 0.1, 0.38 + Math.sin(a) * 0.62, 0], 0.11, 0.025));
    }
    return {
      hip: 0.76, shoulder: [0, 1.3, 0.25], head: [0, 1.38, 0], stance: 0.12,
      torso: [
        clay([blob([0, 1.18, 0], [0.2, 0.23, 0.27])], '#2d2340', { cell: 0.045 }),
        clay([blob([0.02, 0.95, 0], [0.24, 0.26, 0.28]), blob([0.12, 1.12, 0], [0.13, 0.15, 0.17])], splat, { k: 0.1, cell: 0.045 }),
        put(new THREE.CapsuleGeometry(0.035, 0.3, 3, 8), red, [0.12, 1.32, 0.15], [0, 0, 0.6]),
        put(new THREE.CapsuleGeometry(0.035, 0.3, 3, 8), red, [0.12, 1.32, -0.15], [0, 0, 0.6]),
        put(new THREE.CapsuleGeometry(0.19, 0.36, 6, 16), (x, y) => (y > 1.24 ? '#ff5fa8' : y > 1.02 ? '#ffd21f' : '#19a9e6'), [-0.36, 1.12, 0]),
        put(new THREE.CylinderGeometry(0.06, 0.08, 0.14, 10), WHITE, [-0.36, 1.56, 0]),
      ],
      face: [
        clay([blob([0, 0.29, 0], [0.26, 0.31, 0.27])], skin, { cell: 0.045 }),
        ...face({ x: 0.255, y: 0.31, gap: 0.11, size: 0.072, brow: '#1f7a58', smile: 0.1 }),
        clay(crest, mint, { k: 0.06, cell: 0.04 }),
        put(new THREE.SphereGeometry(0.05, 8, 6), '#ffd21f', [0.2, 0.18, 0.16], [0, 0, 0], [0.4, 1, 1]),
      ],
      left: arm(skin, skin, '#2d2340', { r: 0.08, reach: 0.46, drop: 0.34 }),
      right: arm(skin, skin, '#2d2340', { r: 0.08, reach: 0.46, drop: 0.34 }),
      legs: () => leg(0.76, splat, skin, shoe('#2d2340', WHITE, 1.05), { r: 0.14, cuff: 0.18 }),
      prop: [
        put(new THREE.CylinderGeometry(0.05, 0.06, 0.5, 10), '#7a5cf0', [0.2, 0.06, 0], [0, 0, -Math.PI / 2]),
        put(new THREE.CylinderGeometry(0.13, 0.05, 0.18, 14), '#ffd21f', [0.52, 0.06, 0], [0, 0, -Math.PI / 2]),
        put(new THREE.CapsuleGeometry(0.045, 0.14, 3, 8), '#ff5fa8', [0.05, -0.08, 0], [0, 0, 0.3]),
      ],
      propAt: [0.46, -0.2, 0], hand: 'right',
    };
  },
};

function limbBand(a, b) {
  return clay([limb(a, b, 0.03)], '#fff3c4', { cell: 0.025 });
}

const templates = new Map();

function template(id) {
  if (!templates.has(id)) {
    const p = BUILD[id]();
    templates.set(id, {
      ...p, torso: weld(p.torso), face: weld(p.face), left: weld(p.left), right: weld(p.right),
      leg: weld(p.legs()), prop: weld(p.prop),
    });
  }
  return templates.get(id);
}

const SCRAP = [
  () => put(new THREE.TorusGeometry(0.2, 0.09, 8, 14), '#19b8a6'),
  () => put(new THREE.CylinderGeometry(0.2, 0.2, 0.12, 6), '#ffd84a'),
  () => put(new THREE.CapsuleGeometry(0.1, 0.3, 4, 8), '#ff5fa8'),
  () => put(new THREE.CylinderGeometry(0.24, 0.24, 0.07, 18), '#e6dcff'),
  () => put(new THREE.IcosahedronGeometry(0.2, 1), '#ff7a1f'),
];
const SCRAP_SPOTS = [[0.1, 0.28, 0], [0.12, -0.24, 0.08], [0.3, 0.02, 0.2], [0.3, 0.04, -0.22], [0.42, 0.1, 0]];

/** Morceau de ferraille colorée, `i` choisit la forme. */
export const scrapGeometry = (i) => SCRAP[i % SCRAP.length]();

/** Marionnette d'un champion : pièces articulées et animation. */
export class HeroPuppet {
  constructor(id) {
    const t = template(id);
    this.id = id;
    this.t = t;
    this.material = paintMaterial();
    this.root = new THREE.Group();
    this.body = new THREE.Group();
    this.root.add(this.body);
    const part = (geometry, parent, at) => {
      const mesh = new THREE.Mesh(geometry, this.material);
      mesh.castShadow = true;
      mesh.position.set(...at);
      parent.add(mesh);
      return mesh;
    };
    part(t.torso, this.body, [0, 0, 0]);
    this.head = part(t.face, this.body, t.head);
    const [x, y, z] = t.shoulder;
    this.left = part(t.left, this.body, [x, y, -z]);
    this.right = part(t.right, this.body, [x, y, z]);
    this.legs = [-1, 1].map((s) => part(t.leg, this.root, [0, t.hip, s * t.stance]));
    this.prop = part(t.prop, this.right, t.propAt);
    this.scraps = t.scrapAt
      ? SCRAP_SPOTS.map((spot, i) => {
        const mesh = part(scrapGeometry(i), this.prop, spot.map((v, a) => v + t.scrapAt[a] - (a === 0 ? 0.1 : 0)));
        mesh.rotation.set(i * 1.3, i * 0.7, i);
        return mesh;
      })
      : [];
    this.phase = 0;
    this.fall = 0;
    this.lift = 0;
  }

  /** @param {{speed:number, swing:number, up:boolean, scrap:number, armed:boolean, happy?:boolean}} s */
  pose(s, dt, time) {
    const pace = Math.min(1, s.speed / 4);
    this.phase += dt * (3 + s.speed * 2.1);
    const step = Math.sin(this.phase);
    this.legs[0].rotation.z = step * 0.85 * pace;
    this.legs[1].rotation.z = -step * 0.85 * pace;
    const bounce = Math.abs(Math.cos(this.phase)) * 0.1 * pace + Math.sin(time * 2.4) * 0.015;
    this.body.position.y = bounce;
    this.body.rotation.z = -0.12 * pace;
    this.head.rotation.z = 0.08 * pace + Math.sin(time * 1.7) * 0.03;
    this.left.rotation.z = -step * 0.6 * pace;
    const hit = s.swing > 0 ? Math.sin(Math.min(1, 1 - s.swing / 0.28) * Math.PI) : 0;
    const ranged = this.id === 'carom' || this.id === 'drip';
    this.right.rotation.z = ranged ? 0.5 + hit * 0.25 : step * 0.18 * pace + hit * 0.3;
    this.body.rotation.y = ranged ? hit * 0.15 : s.swing > 0 ? Math.cos((1 - s.swing / 0.28) * Math.PI) * -1.15 : 0;
    if (s.happy) {
      const hop = Math.abs(Math.sin(time * 5 + this.id.length));
      this.body.position.y = hop * 0.35;
      this.left.rotation.z = 2.4;
      this.right.rotation.z = 1.4 + hop * 0.4;
    }
    this.prop.visible = s.armed;
    this.scraps.forEach((m, i) => { m.visible = i < s.scrap; });
    const goal = s.up ? 0 : 1;
    this.fall += (goal - this.fall) * Math.min(1, dt * 9);
    this.root.rotation.z = this.fall * 1.45;
    this.lift = this.fall * 0.3;
    const flash = this.material.uniforms.uFlash.value;
    flash.w = Math.max(0, flash.w - dt * 5);
  }

  flash(color = '#ffffff', strength = 0.75) {
    const c = new THREE.Color(color);
    this.material.uniforms.uFlash.value.set(c.r, c.g, c.b, strength);
  }
}

/** Portière seule, pour quand Roz la plante. */
export const doorGeometry = () => template('roz').prop;
