import * as THREE from 'three';
import { blob, clay, horn, limb, put, weld } from './clay.js';
import { noise, paintMaterial } from './paint.js';

const LIME = '#8fe01e';
const ACID = '#c9f53a';
const DEEP = '#2f9b3a';
const BELLY = '#f4f59a';
const WART = '#ffd23a';
const DARK = '#241733';

const hide = (x, y, z, n) => {
  const patch = noise(x * 1.3 + 9, y * 1.3, z * 1.3 + 4);
  if (n.y < -0.35) return BELLY;
  if (patch > 0.66) return DEEP;
  return patch < 0.36 ? ACID : LIME;
};
const rough = (x, y, z) => (noise(x * 2.2, y * 2.2, z * 2.2) - 0.5) * 0.12;

/** Pustules posées sur le dos d'un ellipsoïde. */
function warts(count, [cx, cy, cz], [rx, ry, rz], size, keep = () => true) {
  const list = [];
  for (let i = 0; i < count; i += 1) {
    const u = 0.12 + (i / count) * 0.75;
    const a = i * 2.399;
    const s = Math.sin(u * Math.PI * 0.5);
    const p = [cx + Math.cos(a) * s * rx, cy + Math.cos(u * Math.PI * 0.5) * ry, cz + Math.sin(a) * s * rz];
    if (!keep(p)) continue;
    const r = size * (0.7 + noise(i * 3.1, 2) * 0.7);
    list.push(put(new THREE.SphereGeometry(r, 10, 8), i % 3 ? WART : '#ff9d3a', p, [0, 0, 0], [1, 1.15, 1]));
  }
  return list;
}

function bodyGeometry() {
  return weld([
    clay([
      blob([0.2, 1.55, 0], [2, 1.15, 1.5]), blob([-1.4, 1.4, 0], [1.2, 0.95, 1.15]),
      blob([1.5, 1.6, 0], [1, 0.95, 1.05]),
      blob([1.25, 1.25, 1.25], [0.75, 0.75, 0.55]), blob([1.25, 1.25, -1.25], [0.75, 0.75, 0.55]),
      blob([-1.35, 1.2, 1.1], [0.8, 0.75, 0.55]), blob([-1.35, 1.2, -1.1], [0.8, 0.75, 0.55]),
    ], hide, { k: 0.55, cell: 0.13, rough }),
    ...warts(34, [0.1, 1.5, 0], [2, 1.2, 1.5], 0.17, ([x, , z]) => Math.abs(z) > 0.62 || Math.abs(x) > 1.4),
  ]);
}

function headGeometry() {
  const eye = (s) => [
    put(new THREE.SphereGeometry(0.27, 14, 12), '#fff3a0', [0.72, 0.62, s * 0.62]),
    put(new THREE.SphereGeometry(0.15, 10, 8), DARK, [0.93, 0.66, s * 0.7], [0, 0, 0], [0.7, 1.2, 0.7]),
    clay([limb([0.45, 0.98, s * 0.8], [1.02, 0.76, s * 0.42], 0.17, 0.12)], DEEP, { cell: 0.07 }),
  ];
  const teeth = [];
  for (let i = 0; i < 9; i += 1) {
    const a = -1.15 + i * 0.29;
    teeth.push(put(new THREE.ConeGeometry(0.085, 0.24, 7), '#fff8ea', [0.72 + Math.cos(a) * 0.86, -0.1, Math.sin(a) * 0.72], [Math.PI, 0, 0]));
  }
  return weld([
    clay([
      blob([0.25, 0.3, 0], [0.95, 0.72, 0.95]), blob([1.05, 0.12, 0], [0.75, 0.42, 0.74]),
      limb([-0.9, 0.05, 0], [0, 0.2, 0], 0.85, 0.75),
    ], hide, { k: 0.4, cell: 0.1, rough }),
    ...eye(1), ...eye(-1), ...teeth,
    put(new THREE.SphereGeometry(0.07, 8, 6), DARK, [1.72, 0.32, 0.2]),
    put(new THREE.SphereGeometry(0.07, 8, 6), DARK, [1.72, 0.32, -0.2]),
    ...warts(9, [0.1, 0.35, 0], [0.8, 0.65, 0.8], 0.11),
  ]);
}

const jawGeometry = () => weld([
  clay([blob([0.75, 0, 0], [0.88, 0.26, 0.68])], (x, y) => (y > 0.06 ? '#ff5f8a' : BELLY), { cell: 0.09 }),
  put(new THREE.CapsuleGeometry(0.16, 0.7, 4, 10), '#ff3f6e', [0.85, 0.18, 0], [0, 0, Math.PI / 2], [1, 1, 1.5]),
]);

const LEG_AT = [[1.25, 1.1, 1.5], [1.25, 1.1, -1.5], [-1.4, 1.05, 1.35], [-1.4, 1.05, -1.35]];

function legGeometry(front) {
  const parts = [clay([
    limb([0, 0.1, 0], [front ? 0.25 : -0.2, -0.5, 0.2], 0.55, 0.42), limb([front ? 0.25 : -0.2, -0.5, 0.2], [0.2, -0.85, 0.25], 0.42, 0.36),
    blob([0.4, -0.9, 0.25], [0.52, 0.2, 0.42]),
  ], hide, { k: 0.3, cell: 0.1 })];
  for (const z of [-0.05, 0.25, 0.55]) {
    parts.push(put(new THREE.ConeGeometry(0.11, 0.3, 7), DARK, [0.92, -0.95, z], [0, 0, -Math.PI / 2]));
  }
  return weld(parts);
}

const TAIL = [[1.25, 0.8, 0.62], [1.2, 0.62, 0.45], [1.1, 0.45, 0.3], [1, 0.3, 0.12]];

const tailGeometry = ([length, a, b], last) => weld([
  clay([limb([0, 0, 0], [-length, 0, 0], a, b)], hide, { cell: 0.09, rough }),
  ...[0.25, 0.65].map((t) => put(new THREE.ConeGeometry(a * 0.36, a * 0.75, 8), WART, [-length * t, a * 0.95 + (b - a) * t, 0], [0, 0, 0.35])),
  ...(last ? [put(new THREE.IcosahedronGeometry(0.42, 1), '#ff9d3a', [-length, 0.02, 0]), ...[0, 1, 2, 3, 4].map((i) => put(new THREE.ConeGeometry(0.13, 0.4, 7), WART, [-length - Math.cos(i * 1.25) * 0.42, Math.sin(i * 1.25) * 0.42, 0], [0, 0, i * 1.25 + Math.PI / 2]))] : []),
]);

const HORN_VERTEX = `
attribute float progress;
varying float vProgress;
//main
vProgress = progress;
`;
/** Six segments s'allument de la base à la pointe ; éteints, ils laissent voir des fentes. */
const HORN_FRAGMENT = `
varying float vProgress;
//main
float slot = vProgress * 6.0;
float lit = step(floor(slot) + 0.5, uSun * 6.0);
float groove = smoothstep(0.0, 0.1, fract(slot)) * smoothstep(1.0, 0.9, fract(slot));
vec3 off = mix(vec3(0.16, 0.08, 0.28), vec3(0.42, 0.33, 0.62), groove);
vec3 on = mix(vec3(1.0, 0.3, 0.02), vec3(1.0, 0.86, 0.22), groove);
diffuseColor.rgb = mix(off, on, lit);
`;
const HORN_GLOW = 0.55;

function machineGeometry() {
  return weld([
    put(new THREE.CylinderGeometry(0.62, 0.7, 0.3, 20), '#7a5cf0', [0, 0, 0]),
    put(new THREE.TorusGeometry(0.62, 0.1, 8, 24), '#ffd23a', [0, 0.16, 0], [Math.PI / 2, 0, 0]),
    ...[0, 1, 2, 3, 4, 5].map((i) => put(new THREE.CapsuleGeometry(0.06, 0.24, 3, 8), '#19b8a6', [Math.cos(i * 1.047) * 0.78, 0.05, Math.sin(i * 1.047) * 0.78])),
  ]);
}

/** Écaille du dos qui s'écarte pour montrer la machine. */
const coverGeometry = (s) => clay([blob([0, 0.08, s * 0.42], [1.05, 0.2, 0.5])], (x, y, z, n) => (n.y > 0.3 ? '#4fbf2c' : DEEP), { cell: 0.09 });

/** Marionnette du lézard, pilotée par l'état de la simulation. */
export class BeastPuppet {
  constructor() {
    this.material = paintMaterial();
    this.hornMaterial = paintMaterial({
      vertex: HORN_VERTEX, fragment: HORN_FRAGMENT, uniforms: { uSun: { value: 1 } }, emissive: '#ff8a1a', emissiveIntensity: 0,
    });
    this.coreMaterial = new THREE.MeshBasicMaterial({ color: '#ff4fa0', toneMapped: false });
    this.root = new THREE.Group();
    this.body = new THREE.Group();
    this.root.add(this.body);
    const part = (geometry, parent, at, material = this.material) => {
      const mesh = new THREE.Mesh(geometry, material);
      mesh.castShadow = true;
      mesh.position.set(...at);
      parent.add(mesh);
      return mesh;
    };
    part(bodyGeometry(), this.body, [0, 0, 0]);
    this.head = part(headGeometry(), this.body, [2.5, 1.55, 0]);
    this.jaw = part(jawGeometry(), this.head, [0.15, -0.28, 0]);
    this.horns = [1, -1].map((s) => part(horn([
      [0.05, 0.75, s * 0.55], [-0.35, 1.25, s * 1.15], [0, 1.45, s * 1.75], [0.85, 1.15, s * 1.85], [1.5, 1.05, s * 1.35],
    ], 0.36, '#ffffff', { steps: 40, sides: 12 }), this.head, [0, 0, 0], this.hornMaterial));
    this.stumps = [1, -1].map((s) => {
      const stump = part(put(new THREE.CylinderGeometry(0.24, 0.36, 0.4, 10), '#fff3c4', [0, 0, 0], [s * 0.6, 0, 0.3]), this.head, [0, 0.9, s * 0.65]);
      stump.visible = false;
      return stump;
    });
    const front = legGeometry(true);
    const back = legGeometry(false);
    this.legs = LEG_AT.map(([x, y, z], i) => {
      const leg = part(i < 2 ? front : back, this.body, [x, y, z]);
      if (z < 0) leg.scale.z = -1;
      return leg;
    });
    this.tail = [];
    let parent = this.body;
    TAIL.forEach((spec, i) => {
      const at = i === 0 ? [-2.1, 1.25, 0] : [-TAIL[i - 1][0], 0, 0];
      parent = part(tailGeometry(spec, i === TAIL.length - 1), parent, at);
      this.tail.push(parent);
    });
    this.machine = part(machineGeometry(), this.body, [-0.2, 2.55, 0]);
    this.core = part(new THREE.IcosahedronGeometry(0.45, 2), this.machine, [0, 0.25, 0], this.coreMaterial);
    this.covers = [1, -1].map((s) => part(coverGeometry(s), this.body, [-0.2, 2.68, 0]));
    this.phase = 0;
    this.open = 0;
    this.droop = 0;
    this.jawOpen = 0;
    this.rolled = 0;
  }

  update(lizard, dt, time) {
    const { root, body, head } = this;
    const attack = lizard.attack;
    const windup = attack?.phase === 'windup' ? Math.min(1, attack.t / attack.windup) : 0;
    const ease = (from, to, speed) => from + (to - from) * Math.min(1, dt * speed);
    root.position.set(lizard.x, 0, lizard.z);
    root.rotation.y = -lizard.angle;
    const buried = { dig: Math.min(1, lizard.t / 0.9), under: 1, emerge: 1 - Math.min(1, lizard.t / 0.7) }[lizard.state] ?? 0;
    this.rolled = lizard.state === 'dead' ? Math.min(0.35, this.rolled + dt * 0.6) : 0;
    root.visible = lizard.state !== 'under';
    this.phase += dt * lizard.moving * 1.7;
    const pace = Math.min(1, lizard.moving / 3);
    this.legs.forEach((leg, i) => {
      const swing = Math.sin(this.phase + (i === 0 || i === 3 ? 0 : Math.PI));
      leg.rotation.z = swing * 0.5 * pace;
      if (attack?.kind === 'charge' && windup && i === 0) leg.rotation.z = Math.sin(time * 16) * 0.6;
    });
    const low = lizard.state === 'stun' || lizard.state === 'dead' || lizard.state === 'bask' ? 1 : 0;
    this.droop = ease(this.droop, low, 7);
    body.position.y = -buried * 3.6 - this.droop * 0.5 + Math.abs(Math.sin(this.phase)) * 0.1 * pace + Math.sin(time * 1.6) * 0.03;
    body.rotation.z = buried * -0.35 + (attack?.kind === 'charge' && windup ? -0.12 * windup : 0);
    body.rotation.x = this.rolled;
    const shake = lizard.state === 'stun' ? Math.sin(time * 9) * 0.25 : 0;
    head.rotation.z = -this.droop * 0.35 + (attack?.kind === 'spit' ? 0.35 * windup : 0) + Math.sin(time * 1.3) * 0.04;
    head.rotation.y = shake;
    const cheeks = attack?.kind === 'spit' && windup ? 1 + windup * 0.22 : 1;
    head.scale.set(1, cheeks, cheeks);
    const gape = attack?.phase === 'go' || lizard.state === 'stun' ? 0.5 : attack?.kind === 'charge' ? 0.25 : 0.08;
    this.jawOpen = ease(this.jawOpen, gape, 14);
    this.jaw.rotation.z = -this.jawOpen;
    this.poseTail(attack, windup, lizard, time);
    this.hornMaterial.uniforms.uSun.value = lizard.sun;
    this.hornMaterial.emissiveIntensity = lizard.sun * HORN_GLOW * (lizard.full ? 0.9 + Math.sin(time * 9) * 0.3 : 0.6);
    this.horns.forEach((h, i) => { h.visible = i < lizard.horns.left; });
    this.stumps.forEach((s, i) => { s.visible = i >= lizard.horns.left; });
    this.open = ease(this.open, lizard.coreShown ? (lizard.coreOpen ? 1 : 0.35) : 0, 6);
    this.covers.forEach((c, i) => {
      c.position.z = (i ? -1 : 1) * this.open * 0.75;
      c.rotation.x = (i ? -1 : 1) * this.open * 0.9;
    });
    this.machine.visible = this.open > 0.05;
    this.core.scale.setScalar(0.8 + Math.sin(time * 7) * 0.12 + (lizard.coreOpen ? 0.25 : 0));
    this.coreMaterial.color.set(lizard.state === 'dead' ? '#5a4a7a' : lizard.coreOpen ? '#ff4fa0' : '#a03a78');
    const flash = this.material.uniforms.uFlash.value;
    flash.w = Math.max(0, flash.w - dt * 6);
  }

  poseTail(attack, windup, lizard, time) {
    let bend = Math.sin(time * 1.8) * 0.12;
    if (attack?.kind === 'sweep') {
      const swing = attack.phase === 'go' ? Math.min(1, attack.t / 0.22) : 0;
      bend = attack.phase === 'go' ? 0.62 - swing * 1.24 : 0.62 * windup;
      if (attack.phase === 'go' && attack.t > 0.35) bend = -0.62 * Math.max(0, 1 - (attack.t - 0.35) * 2);
    }
    const laid = lizard.tailDown > 0 ? -0.16 : 0;
    this.tail.forEach((seg, i) => {
      seg.rotation.y = bend * (0.7 + i * 0.2);
      seg.rotation.z = (i === 0 ? 0.2 : -0.06) + laid * (i < 2 ? 1 : 0);
      seg.visible = i < 2 || !lizard.tail.broken;
    });
  }

  flash(color, strength = 0.55) {
    const c = new THREE.Color(color);
    this.material.uniforms.uFlash.value.set(c.r, c.g, c.b, strength);
  }
}

/** Petite bête : boule poilue à grandes dents, même famille de couleurs que le lézard. */
export function critterGeometry() {
  return weld([
    clay([blob([0, 0.5, 0], [0.55, 0.45, 0.5]), limb([-0.4, 0.5, 0], [-0.9, 0.7, 0], 0.18, 0.05),
      blob([0.25, 0.14, 0.32], 0.17), blob([0.25, 0.14, -0.32], 0.17), blob([-0.25, 0.14, 0.32], 0.17), blob([-0.25, 0.14, -0.32], 0.17),
      limb([0, 0.8, 0.25], [-0.1, 1.15, 0.42], 0.13, 0.03), limb([0, 0.8, -0.25], [-0.1, 1.15, -0.42], 0.13, 0.03),
    ], (x, y, z, n) => (n.y < -0.2 ? BELLY : y > 0.72 ? '#ff7a3a' : '#ffb02e'), { k: 0.15, cell: 0.06 }),
    ...[1, -1].flatMap((s) => [
      put(new THREE.SphereGeometry(0.13, 10, 8), '#fff8ea', [0.45, 0.66, s * 0.2]),
      put(new THREE.SphereGeometry(0.07, 8, 6), DARK, [0.55, 0.67, s * 0.2]),
      put(new THREE.ConeGeometry(0.06, 0.18, 6), '#fff8ea', [0.52, 0.36, s * 0.12]),
    ]),
  ]);
}

