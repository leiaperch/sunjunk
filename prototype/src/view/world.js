import * as THREE from 'three';
import { FLOWER, MAP } from '../sim/config.js';
import { seeded } from '../sim/geometry.js';
import { blob, clay, horn, limb, plate, put, weld } from './clay.js';
import { flatMaterial, noise, paintMaterial } from './paint.js';

const GROUND = { x0: -58, x1: 128, z0: -62, z1: 44, cell: 1.7 };
const SKY = '#8f7bea';

/** Distance à la zone de jeu, négative dedans. */
function outside(x, z) {
  let best = Infinity;
  for (const r of MAP.regions) {
    let cx = r.x;
    let cz = r.z;
    if (r.kind === 'capsule') {
      const dx = r.bx - r.ax;
      const dz = r.bz - r.az;
      const t = Math.min(1, Math.max(0, ((x - r.ax) * dx + (z - r.az) * dz) / (dx * dx + dz * dz)));
      cx = r.ax + dx * t;
      cz = r.az + dz * t;
    }
    best = Math.min(best, Math.hypot(x - cx, z - cz) - r.r);
  }
  return best;
}

/** Hauteur du sable : plat où l'on se bat, dunes autour. */
export function sandHeight(x, z) {
  const d = outside(x, z);
  const dune = noise(x * 0.055 + 3, z * 0.075) * 7 + noise(x * 0.16, z * 0.13 + 7) * 1.6;
  const rise = Math.min(1, Math.max(0, (d - 0.3) / 13));
  const near = z > 12 ? 0.35 : 1;
  return rise * rise * dune * near + Math.min(1, Math.max(0, (d + 0.4) / 1.6)) * 0.45;
}

const SAND_VERTEX = `
varying vec3 vWorld;
//main
vWorld = (modelMatrix * vec4(transformed, 1.0)).xyz;
`;
/** Rides de vent peintes, douces au sol et franches sur les dunes. */
const SAND_FRAGMENT = `
varying vec3 vWorld;
//main
float bend = sin(vWorld.x * 0.21) * 1.7 + sin(vWorld.x * 0.07 + vWorld.z * 0.05) * 3.0;
float ripple = sin(vWorld.z * 1.35 + bend + vWorld.x * 0.3);
float high = smoothstep(0.5, 2.5, vWorld.y);
float edge = smoothstep(0.55, 0.62, ripple);
diffuseColor.rgb = mix(diffuseColor.rgb, diffuseColor.rgb * vec3(0.93, 0.84, 1.0), edge * mix(0.3, 0.75, high));
`;

function groundMesh() {
  const { x0, x1, z0, z1, cell } = GROUND;
  const g = new THREE.PlaneGeometry(x1 - x0, z1 - z0, Math.round((x1 - x0) / cell), Math.round((z1 - z0) / cell));
  g.rotateX(-Math.PI / 2);
  g.translate((x0 + x1) / 2, 0, (z0 + z1) / 2);
  const p = g.attributes.position;
  const color = new Float32Array(p.count * 3);
  const c = new THREE.Color();
  const pink = new THREE.Color('#ff9fb0');
  const yellow = new THREE.Color('#ffd98a');
  const coral = new THREE.Color('#ff7f9c');
  const violet = new THREE.Color('#a76be0');
  for (let i = 0; i < p.count; i += 1) {
    const x = p.getX(i);
    const z = p.getZ(i);
    const y = sandHeight(x, z);
    p.setY(i, y);
    const drift = noise(x * 0.06, z * 0.09 + 20);
    c.copy(pink).lerp(yellow, Math.min(1, Math.max(0, (drift - 0.3) * 1.9)));
    c.lerp(coral, Math.min(0.6, Math.max(0, y - 0.3) * 0.12));
    c.lerp(violet, Math.min(0.75, Math.max(0, y - 3) * 0.17));
    c.toArray(color, i * 3);
  }
  g.setAttribute('color', new THREE.BufferAttribute(color, 3));
  g.computeVertexNormals();
  const mesh = new THREE.Mesh(g, paintMaterial({ rim: 0, vertex: SAND_VERTEX, fragment: SAND_FRAGMENT }));
  mesh.receiveShadow = true;
  return mesh;
}

const PAINTS = ['#19b8a6', '#ffd23a', '#ff5fa8', '#5b3fd6', '#ff7a1f', '#29a9ff'];

/** Ruine : tambour de machine ou rocher drapé de tôles repeintes. */
function rockGeometry(r, i) {
  const rng = seeded(i * 71 + 5);
  const stone = [blob([0, r * 0.45, 0], [r * 0.95, r * 0.95, r * 0.9]), blob([r * 0.35, r * 1.05, -r * 0.2], [r * 0.55, r * 0.6, r * 0.5]), blob([-r * 0.4, r * 0.3, r * 0.3], [r * 0.55, r * 0.6, r * 0.5])];
  const parts = [clay(stone, (x, y) => (y > r * 1.1 ? '#c9a4ff' : y > r * 0.5 ? '#a97cf0' : '#7f57cf'), {
    k: 0.3, cell: 0.16, rough: (x, y, z) => (noise(x * 1.7 + i * 9, y * 2.6, z * 1.7) - 0.5) * 0.3,
  })];
  if (i % 2) {
    parts.push(
      put(new THREE.CylinderGeometry(r * 0.62, r * 0.62, r * 1.1, 24), PAINTS[i % 6], [r * 0.2, r * 0.75, r * 0.55], [1.2, 0.3, 0.2]),
      put(new THREE.TorusGeometry(r * 0.62, r * 0.09, 8, 24), '#fff3c4', [r * 0.32, r * 0.55, r * 1.08], [-0.37, 0.3, 0.2]),
    );
  }
  for (let k = 0; k < 3; k += 1) {
    const a = rng() * 6.28;
    parts.push(put(new THREE.SphereGeometry(0.16 + rng() * 0.16, 10, 8), '#4fc46a', [Math.cos(a) * r * 0.9, 0.12, Math.sin(a) * r * 0.9], [0, 0, 0], [1.3, 0.8, 1.3]));
  }
  return weld(parts);
}

function cactusGeometry() {
  const lobes = [limb([0, 0, 0], [0, 1.35, 0], 0.32, 0.3), limb([0, 0.65, 0], [0.55, 0.75, 0], 0.17), limb([0.55, 0.75, 0], [0.6, 1.25, 0], 0.18), limb([0, 0.45, 0], [-0.5, 0.55, 0.1], 0.15), limb([-0.5, 0.55, 0.1], [-0.55, 0.95, 0.1], 0.16)];
  return weld([
    clay(lobes, (x, y, z) => (Math.sin(Math.atan2(z, x) * 8) > 0.3 ? '#1fae86' : '#38d6a0'), { k: 0.12, cell: 0.07 }),
    ...[[0, 1.7, 0, 0.2], [0.6, 1.45, 0, 0.13], [-0.55, 1.15, 0.1, 0.12]].map(([x, y, z, r]) => put(new THREE.IcosahedronGeometry(r, 1), '#ff3f8e', [x, y, z])),
  ]);
}

const PETALS = 7;

function flowerParts() {
  const stem = weld([
    horn([[0, 0, 0], [0.25, 1.4, 0], [-0.1, 2.8, 0], [0, 4, 0]], 0.42, (x, y) => (Math.floor(y * 1.4) % 2 ? '#19a97e' : '#2fcf8f'), { taper: (t) => 1 - t * 0.35 }),
    clay([blob([0, 0.2, 0], [0.85, 0.5, 0.85])], '#5b3fd6', { cell: 0.12 }),
    ...[0.4, 2.4, 4.6].map((a, i) => put(clay([blob([1, 0.45, 0], [0.95, 0.12, 0.45], { tilt: 0.4 })], '#38d68a', { cell: 0.09 }), '#38d68a', [0, i * 0.12, 0], [0, a, 0])),
  ]);
  const heart = weld([
    clay([blob([0, 0, 0], [0.85, 0.42, 0.85])], '#ffd23a', { cell: 0.1 }),
    put(new THREE.TorusGeometry(0.7, 0.14, 8, 24), '#ff7a1f', [0, 0.16, 0], [Math.PI / 2, 0, 0]),
    put(new THREE.SphereGeometry(0.4, 14, 10), '#fff3c4', [0, 0.28, 0], [0, 0, 0], [1, 0.6, 1]),
  ]);
  const outline = [[0.6, -0.42], [1.4, -0.82], [3, -0.72], [3.35, 0], [3, 0.72], [1.4, 0.82], [0.6, 0.42]];
  const lines = [];
  for (let i = 0; i < 4; i += 1) lines.push(put(new THREE.BoxGeometry(0.04, 1.4, 0.03), '#8fd4ff', [1.25 + i * 0.52, 0, 0.08]));
  lines.push(put(new THREE.BoxGeometry(2.3, 0.04, 0.03), '#8fd4ff', [2, 0, 0.08]));
  const petal = weld([
    plate(outline, 0.08, '#ff5fa8', { bevel: 0.04 }),
    plate(outline.map(([x, y]) => [0.18 + x * 0.93, y * 0.82]), 0.13, '#3a4be0', { bevel: 0.01 }),
    ...lines,
  ]).rotateX(-Math.PI / 2);
  return { stem, heart, petal };
}

/** Fleur solaire : trois écrous au pied comptent les coups, puis la tête bascule. */
class FlowerPuppet {
  constructor(flower, parts, scene) {
    this.flower = flower;
    this.material = paintMaterial();
    this.headMaterial = paintMaterial({ transparent: true });
    this.root = new THREE.Group();
    this.root.position.set(flower.x, 0, flower.z);
    this.root.rotation.y = -flower.fall;
    this.stalk = new THREE.Group();
    this.root.add(this.stalk);
    const mesh = (g, parent, material = this.material) => {
      const m = new THREE.Mesh(g, material);
      m.castShadow = true;
      parent.add(m);
      return m;
    };
    mesh(parts.stem, this.stalk);
    this.head = new THREE.Group();
    this.head.position.y = 4;
    this.stalk.add(this.head);
    mesh(parts.heart, this.head, this.headMaterial);
    this.petals = Array.from({ length: PETALS }, (_, i) => {
      const pivot = new THREE.Group();
      pivot.rotation.y = (i / PETALS) * Math.PI * 2;
      this.head.add(pivot);
      return mesh(parts.petal, pivot, this.headMaterial);
    });
    this.pips = [0, 1, 2].map((i) => {
      const pip = mesh(put(new THREE.CylinderGeometry(0.22, 0.22, 0.2, 6), '#ffd23a'), this.root);
      const a = Math.PI / 2 + flower.fall + (i - 1) * 0.7;
      pip.position.set(Math.cos(a) * 1.1, 0.32, Math.sin(a) * 1.1);
      return pip;
    });
    this.ring = new THREE.Mesh(new THREE.RingGeometry(1.35, 1.55, 40).rotateX(-Math.PI / 2), flatMaterial('#fff3c4', 0.8));
    this.ring.position.set(flower.x, 0.05, flower.z);
    this.shade = new THREE.Mesh(shadeGeometry(), flatMaterial('#5a2ab8', 0.5));
    this.shade.position.set(flower.shade.x, 0.04, flower.shade.z);
    scene.add(this.root, this.ring, this.shade);
    this.lean = 0;
    this.shock = 0;
  }

  hit() { this.shock = 1; }

  update(dt, time) {
    const { flower } = this;
    const down = flower.state === 'down';
    const left = FLOWER.folded - flower.t;
    this.lean += ((down ? 1 : 0) - this.lean) * Math.min(1, dt * (down ? 6 : 2));
    this.shock = Math.max(0, this.shock - dt * 3);
    this.stalk.rotation.z = -this.lean * 0.62 + Math.sin(time * 40) * this.shock * 0.05 + Math.sin(time * 0.9 + flower.x) * 0.02;
    this.head.rotation.z = (1 - this.lean) * 0.35 + this.lean * 0.55;
    const closed = flower.state === 'rest' ? 1 : 0;
    this.petals.forEach((p) => { p.rotation.z += ((closed ? 1.15 : 0.12) - p.rotation.z) * Math.min(1, dt * 4); });
    this.headMaterial.opacity = 1 - this.lean * 0.62;
    this.pips.forEach((pip, i) => { pip.visible = flower.state === 'up' && i >= flower.hits; pip.rotation.y = time; });
    this.ring.visible = flower.state === 'up';
    this.ring.scale.setScalar(1 + Math.sin(time * 3) * 0.06);
    const blink = down && left < 3 ? 0.35 + Math.abs(Math.sin(time * 6)) * 0.4 : 1;
    this.shade.visible = this.lean > 0.05;
    this.shade.scale.setScalar(this.lean);
    this.shade.material.opacity = 0.5 * blink;
  }
}

/** Ombre portée dessinée : une fleur aux pétales ronds, de la taille exacte de la zone utile. */
function shadeGeometry() {
  const shape = new THREE.Shape();
  for (let i = 0; i <= 140; i += 1) {
    const a = (i / 140) * Math.PI * 2;
    const r = FLOWER.shadeRadius * (0.93 + 0.07 * Math.cos(a * PETALS));
    if (i) shape.lineTo(Math.cos(a) * r, Math.sin(a) * r);
    else shape.moveTo(Math.cos(a) * r, Math.sin(a) * r);
  }
  return new THREE.ShapeGeometry(shape).rotateX(-Math.PI / 2);
}

/** Cabane de tôles peintes, camion et grandes ruines hors de la zone de jeu. */
function hutGeometry(seed) {
  const rng = seeded(seed);
  const parts = [];
  const wall = (x, z, turn) => {
    for (let i = 0; i < 4; i += 1) {
      const h = 1.9 + rng() * 0.7;
      parts.push(plate([[-0.42, 0], [0.42, 0], [0.4, h], [-0.43, h - 0.15]], 0.07, PAINTS[Math.floor(rng() * 6)], { at: [x + Math.cos(turn) * (i - 1.5) * 0.84, 0, z - Math.sin(turn) * (i - 1.5) * 0.84], turn: [0, turn, (rng() - 0.5) * 0.08] }));
    }
  };
  wall(0, 1.7, 0);
  wall(0, -1.7, 0);
  wall(1.7, 0, Math.PI / 2);
  wall(-1.7, 0, Math.PI / 2);
  parts.push(
    plate([[-2.2, -2.1], [2.2, -2.2], [2.1, 2.2], [-2.1, 2.1]], 0.1, '#ff5fa8', { at: [0, 2.6, 0], turn: [-Math.PI / 2, 0.12, 0] }),
    plate([[-1, -1.4], [1.1, -1.3], [1, 1.3], [-1.1, 1.4]], 0.08, '#3a4be0', { at: [0.5, 2.85, 0.2], turn: [-Math.PI / 2, 0.12, 0.2] }),
    put(new THREE.CylinderGeometry(0.05, 0.05, 2.6, 8), '#fff3c4', [-1.7, 3.6, -1.5]),
    plate([[0, 0], [1.3, 0.3], [0, 0.8]], 0.03, '#ffd23a', { at: [-1.65, 4, -1.5], bevel: 0 }),
  );
  return weld(parts);
}

function truckGeometry() {
  const wheel = (x, z) => [
    put(new THREE.TorusGeometry(0.5, 0.24, 10, 22), '#3a2a5a', [x, 0.7, z]),
    put(new THREE.CylinderGeometry(0.3, 0.3, 0.3, 14), '#ffd23a', [x, 0.7, z], [Math.PI / 2, 0, 0]),
  ];
  return weld([
    clay([blob([1.9, 1.7, 0], [1.05, 1.05, 1.15]), blob([2.6, 1.25, 0], [0.75, 0.55, 1])], (x, y) => (y > 1.75 ? '#fff3c4' : '#ff7a1f'), { k: 0.4, cell: 0.12 }),
    plate([[-2.6, 0.9], [1, 0.9], [1, 1.3], [-2.6, 1.3]], 2.1, '#19b8a6'),
    plate([[-2.6, 1.3], [0.9, 1.3], [0.9, 2.5], [-2.6, 2.1]], 0.1, '#ff5fa8', { at: [0, 0, -1.05] }),
    plate([[-2.6, 1.3], [0.9, 1.3], [0.9, 1.9], [-2.6, 1.8]], 0.1, '#ffd23a', { at: [0, 0, 1.05] }),
    plate([[0, 0], [0.9, 0], [0.8, 0.7], [0.1, 0.7]], 2.05, '#3a4be0', { at: [1.8, 1.75, 0], bevel: 0.02 }),
    ...[[2, 1.05], [2, -1.05], [-1.6, 1.05], [-1.6, -1.05]].flatMap(([x, z]) => wheel(x, z)),
    ...[0.5, -0.5].map((z) => put(new THREE.SphereGeometry(0.2, 10, 8), '#fff8ea', [3.28, 1.35, z])),
  ]);
}

const HUTS = [[-21, -15, 0.4], [33, -13, -0.3], [92, -10, 0.8], [46, -21, 0.2], [-4, -25, 1]];
const RELICS = [[20, -19, 1.9, 0.5], [60, -34, 2.6, -0.4], [-28, -2, 1.7, 0.2], [98, 6, 2.2, 1], [5, -40, 3, 0.3], [84, -30, 2.2, 0.9]];
const TUFTS = 90;
const SLICES = [14, 48];

export class World {
  constructor(hunt, scene) {
    this.hunt = hunt;
    this.scene = scene;
    this.group = new THREE.Group();
    scene.add(this.group);
    scene.background = new THREE.Color(SKY);
    scene.fog = new THREE.Fog('#c79af0', 55, 115);
    this.addLights();
    this.group.add(groundMesh());
    const material = paintMaterial();
    const still = [[], [], []];
    const place = (g, x, z, turn = 0, scale = 1, y = sandHeight(x, z)) => {
      still[SLICES.filter((edge) => x > edge).length].push(g.applyMatrix4(new THREE.Matrix4().compose(
        new THREE.Vector3(x, y, z), new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(0, 1, 0), turn), new THREE.Vector3(scale, scale, scale),
      )));
    };
    hunt.rocks.forEach((r, i) => place(rockGeometry(r.r, i), r.x, r.z, i, 1, -0.1));
    HUTS.forEach(([x, z, turn], i) => place(hutGeometry(i * 13 + 3), x, z, turn));
    place(truckGeometry(), -20.5, 3.5, 0.15);
    const parts = flowerParts();
    RELICS.forEach(([x, z, scale, turn]) => {
      const heads = Array.from({ length: PETALS }, (_, i) => parts.petal.clone().rotateZ(0.12).rotateY((i / PETALS) * Math.PI * 2));
      const g = weld([parts.stem.clone(), weld([parts.heart.clone(), ...heads]).rotateZ(0.5).translate(0, 4, 0)]);
      place(g.rotateZ(0.16), x, z, turn + 2.6, scale, sandHeight(x, z) - 1.2 * scale);
    });
    this.addTufts(place);
    for (const slice of still) {
      const mesh = new THREE.Mesh(weld(slice), material);
      mesh.castShadow = true;
      mesh.receiveShadow = true;
      this.group.add(mesh);
    }
    this.flowers = hunt.flowers.map((f) => new FlowerPuppet(f, parts, this.group));
    const cactus = cactusGeometry();
    this.cacti = hunt.cacti.map((c, i) => {
      const m = new THREE.Mesh(cactus, paintMaterial());
      m.position.set(c.x, 0, c.z);
      m.rotation.y = i * 1.4;
      m.castShadow = true;
      this.group.add(m);
      return m;
    });
  }

  addLights() {
    this.sun = new THREE.DirectionalLight('#fff0c8', 3.1);
    this.sun.castShadow = true;
    this.sun.shadow.mapSize.set(1536, 1536);
    this.sun.shadow.bias = -0.0006;
    this.sun.shadow.normalBias = 0.05;
    const c = this.sun.shadow.camera;
    Object.assign(c, { left: -26, right: 26, top: 26, bottom: -26, near: 5, far: 90 });
    this.group.add(this.sun, this.sun.target, new THREE.HemisphereLight('#c8b4ff', '#ff9fc0', 1.75));
  }

  /** Touffes et galets dans les dunes, en bordure de la zone de jeu. */
  addTufts(place) {
    const rng = seeded(404);
    for (let i = 0, tries = 0; i < TUFTS && tries < 2000; tries += 1) {
      const x = -30 + rng() * 128;
      const z = -34 + rng() * 60;
      const d = outside(x, z);
      if (d < 0.4 || d > 13) continue;
      i += 1;
      const blades = Array.from({ length: 5 }, (_, k) => put(new THREE.ConeGeometry(0.09, 0.7 + rng() * 0.5, 5), k % 2 ? '#2fcf9a' : '#7be06a', [Math.cos(k * 1.26) * 0.16, 0.3, Math.sin(k * 1.26) * 0.16], [Math.sin(k * 1.26) * 0.5, 0, -Math.cos(k * 1.26) * 0.5]));
      place(i % 3 ? weld(blades) : weld([put(new THREE.IcosahedronGeometry(0.35 + rng() * 0.3, 1), i % 2 ? '#a97cf0' : '#ff8fb8', [0, 0.1, 0], [0, 0, 0], [1.3, 0.7, 1])]), x, z, rng() * 6);
    }
  }

  update(dt, time, focus) {
    this.sun.position.set(focus.x - 16, 34, focus.z + 13);
    this.sun.target.position.set(focus.x, 0, focus.z);
    for (const f of this.flowers) f.update(dt, time);
    this.cacti.forEach((m, i) => {
      const { used } = this.hunt.cacti[i];
      const goal = used ? 0.55 : 1;
      m.scale.setScalar(m.scale.x + (goal - m.scale.x) * Math.min(1, dt * 5));
      if (used) m.material.color.set('#9a86b8');
    });
  }
}
