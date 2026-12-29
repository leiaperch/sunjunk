import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

/**
 * Modelage par champs de distance : des volumes simples fondus ensemble,
 * puis maillés par « surface nets ». Repère local : +x devant, +y haut.
 */

const V = (a) => new THREE.Vector3(...a);
const FINEST_PER_RADIUS = 0.7;
let coarse = 1;

/** Grossit les mailles des prochains modèles, sans avaler leurs parties fines. */
export function setCoarseness(factor) { coarse = factor; }

/** Ellipsoïde, éventuellement pivoté autour de z (`tilt`) ou de y (`yaw`). */
export function blob(at, radii, { tilt = 0, yaw = 0 } = {}) {
  const c = V(at);
  const r = Array.isArray(radii) ? radii : [radii, radii, radii];
  const back = new THREE.Matrix4().makeRotationFromEuler(new THREE.Euler(0, yaw, tilt, 'YZX')).invert();
  const e = back.elements;
  const min = Math.min(...r);
  const reach = Math.max(...r);
  return {
    thin: min,
    lo: [c.x - reach, c.y - reach, c.z - reach],
    hi: [c.x + reach, c.y + reach, c.z + reach],
    d(x, y, z) {
      const px = x - c.x;
      const py = y - c.y;
      const pz = z - c.z;
      const qx = (e[0] * px + e[4] * py + e[8] * pz) / r[0];
      const qy = (e[1] * px + e[5] * py + e[9] * pz) / r[1];
      const qz = (e[2] * px + e[6] * py + e[10] * pz) / r[2];
      return (Math.sqrt(qx * qx + qy * qy + qz * qz) - 1) * min;
    },
  };
}

/** Cône arrondi de `a` (rayon ra) à `b` (rayon rb). */
export function limb(a, b, ra, rb = ra) {
  const A = V(a);
  const D = V(b).sub(A);
  const length = D.lengthSq() || 1;
  const pad = Math.max(ra, rb);
  return {
    thin: Math.max(0.02, Math.min(ra, rb)),
    lo: a.map((v, i) => Math.min(v, b[i]) - pad),
    hi: a.map((v, i) => Math.max(v, b[i]) + pad),
    d(x, y, z) {
      const px = x - A.x;
      const py = y - A.y;
      const pz = z - A.z;
      const t = Math.min(1, Math.max(0, (px * D.x + py * D.y + pz * D.z) / length));
      const qx = px - D.x * t;
      const qy = py - D.y * t;
      const qz = pz - D.z * t;
      return Math.sqrt(qx * qx + qy * qy + qz * qz) - (ra + (rb - ra) * t);
    },
  };
}

function smoothMin(a, b, k) {
  const h = Math.max(k - Math.abs(a - b), 0) / k;
  return Math.min(a, b) - h * h * k * 0.25;
}

function blend(prims, k, rough) {
  return (x, y, z) => {
    let d = prims[0].d(x, y, z);
    for (let i = 1; i < prims.length; i += 1) d = smoothMin(d, prims[i].d(x, y, z), k);
    return rough ? d + rough(x, y, z) : d;
  };
}

const CORNERS = [[0, 0, 0], [1, 0, 0], [0, 1, 0], [1, 1, 0], [0, 0, 1], [1, 0, 1], [0, 1, 1], [1, 1, 1]];
const EDGES = [[0, 1], [2, 3], [4, 5], [6, 7], [0, 2], [1, 3], [4, 6], [5, 7], [0, 4], [1, 5], [2, 6], [3, 7]];

/**
 * Maille des volumes fondus.
 * @param {object[]} prims volumes
 * @param {string|function} color couleur, ou fonction (x, y, z, normale) → couleur
 * @param {{k?:number, cell?:number, rough?:function}} options fondu et finesse en mètres
 */
export function clay(prims, color, { k = 0.12, cell: asked = 0.06, rough = null } = {}) {
  const cell = Math.max(asked, Math.min(asked * coarse, Math.min(...prims.map((p) => p.thin)) * FINEST_PER_RADIUS));
  const pad = cell * 2 + (rough ? 0.2 : 0);
  const lo = [0, 1, 2].map((i) => Math.min(...prims.map((p) => p.lo[i])) - pad);
  const hi = [0, 1, 2].map((i) => Math.max(...prims.map((p) => p.hi[i])) + pad);
  const n = lo.map((v, i) => Math.ceil((hi[i] - v) / cell) + 1);
  const field = blend(prims, k, rough);
  const values = new Float32Array(n[0] * n[1] * n[2]);
  const at = (i, j, l) => i + n[0] * (j + n[1] * l);
  for (let l = 0; l < n[2]; l += 1) {
    for (let j = 0; j < n[1]; j += 1) {
      for (let i = 0; i < n[0]; i += 1) {
        values[at(i, j, l)] = field(lo[0] + i * cell, lo[1] + j * cell, lo[2] + l * cell);
      }
    }
  }
  const ids = new Int32Array(values.length).fill(-1);
  const pos = [];
  const corner = new Float32Array(8);
  for (let l = 0; l < n[2] - 1; l += 1) {
    for (let j = 0; j < n[1] - 1; j += 1) {
      for (let i = 0; i < n[0] - 1; i += 1) {
        let inside = 0;
        for (let c = 0; c < 8; c += 1) {
          corner[c] = values[at(i + CORNERS[c][0], j + CORNERS[c][1], l + CORNERS[c][2])];
          if (corner[c] < 0) inside += 1;
        }
        if (inside === 0 || inside === 8) continue;
        const sum = [0, 0, 0];
        let count = 0;
        for (const [a, b] of EDGES) {
          if ((corner[a] < 0) === (corner[b] < 0)) continue;
          const t = corner[a] / (corner[a] - corner[b]);
          for (let x = 0; x < 3; x += 1) sum[x] += CORNERS[a][x] + (CORNERS[b][x] - CORNERS[a][x]) * t;
          count += 1;
        }
        ids[at(i, j, l)] = pos.length / 3;
        pos.push(lo[0] + (i + sum[0] / count) * cell, lo[1] + (j + sum[1] / count) * cell, lo[2] + (l + sum[2] / count) * cell);
      }
    }
  }
  const index = [];
  const strides = [1, n[0], n[0] * n[1]];
  for (let l = 1; l < n[2] - 1; l += 1) {
    for (let j = 1; j < n[1] - 1; j += 1) {
      for (let i = 1; i < n[0] - 1; i += 1) {
        const o = at(i, j, l);
        const inside = values[o] < 0;
        for (let axis = 0; axis < 3; axis += 1) {
          if (inside === values[o + strides[axis]] < 0) continue;
          const u = strides[(axis + 1) % 3];
          const v = strides[(axis + 2) % 3];
          const q = [ids[o - u - v], ids[o - v], ids[o], ids[o - u]];
          if (inside) index.push(q[0], q[1], q[2], q[0], q[2], q[3]);
          else index.push(q[0], q[2], q[1], q[0], q[3], q[2]);
        }
      }
    }
  }
  const nor = new Float32Array(pos.length);
  const normal = new THREE.Vector3();
  const e = cell * 0.5;
  for (let p = 0; p < pos.length; p += 3) {
    const [x, y, z] = [pos[p], pos[p + 1], pos[p + 2]];
    normal.set(
      field(x + e, y, z) - field(x - e, y, z),
      field(x, y + e, z) - field(x, y - e, z),
      field(x, y, z + e) - field(x, y, z - e),
    ).normalize();
    normal.toArray(nor, p);
  }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
  g.setAttribute('normal', new THREE.BufferAttribute(nor, 3));
  g.setIndex(index);
  return tint(g, color);
}

const SHADE = new THREE.Color('#5a2a9c');
const LIGHT = new THREE.Color('#fff3c4');

/** Pose la couleur aux sommets, plus violette dessous et plus chaude dessus. */
export function tint(geometry, color) {
  const { position, normal } = geometry.attributes;
  const out = new Float32Array(position.count * 3);
  const c = new THREE.Color();
  const n = new THREE.Vector3();
  for (let i = 0; i < position.count; i += 1) {
    n.fromBufferAttribute(normal, i);
    c.set(typeof color === 'function' ? color(position.getX(i), position.getY(i), position.getZ(i), n) : color);
    const under = Math.max(0, -n.y) * 0.32 + (1 - Math.abs(n.y)) * 0.07;
    c.lerp(SHADE, under).lerp(LIGHT, Math.max(0, n.y - 0.35) * 0.2);
    c.toArray(out, i * 3);
  }
  geometry.setAttribute('color', new THREE.BufferAttribute(out, 3));
  return geometry;
}

/** Forme standard placée et teintée. */
export function put(geometry, color, at = [0, 0, 0], turn = [0, 0, 0], scale = 1) {
  const s = Array.isArray(scale) ? V(scale) : new THREE.Vector3(scale, scale, scale);
  const m = new THREE.Matrix4().compose(V(at), new THREE.Quaternion().setFromEuler(new THREE.Euler(...turn)), s);
  geometry.applyMatrix4(m);
  return tint(geometry, color);
}

/** Tôle aux bords arrondis, épaisse selon z, avec trous éventuels. */
export function plate(points, depth, color, { holes = [], bevel = 0.03, at, turn, scale } = {}) {
  const shape = new THREE.Shape(points.map(([x, y]) => new THREE.Vector2(x, y)));
  for (const h of holes) shape.holes.push(new THREE.Path(h.map(([x, y]) => new THREE.Vector2(x, y))));
  const g = new THREE.ExtrudeGeometry(shape, {
    depth, bevelEnabled: bevel > 0, bevelThickness: bevel, bevelSize: bevel, bevelSegments: 2,
  });
  g.translate(0, 0, -depth / 2);
  return put(g, color, at, turn, scale);
}

/** Tube effilé le long d'une courbe. */
export function horn(points, radius, color, { steps = 28, sides = 10, taper = (t) => 1 - t * 0.85 } = {}) {
  const curve = new THREE.CatmullRomCurve3(points.map(V));
  const g = new THREE.TubeGeometry(curve, steps, 1, sides, false);
  const p = g.attributes.position;
  const center = new THREE.Vector3();
  const v = new THREE.Vector3();
  const progress = new Float32Array(p.count);
  for (let i = 0; i <= steps; i += 1) {
    const t = i / steps;
    curve.getPointAt(t, center);
    for (let j = 0; j <= sides; j += 1) {
      const id = i * (sides + 1) + j;
      v.fromBufferAttribute(p, id).sub(center).multiplyScalar(radius * taper(t)).add(center);
      p.setXYZ(id, v.x, v.y, v.z);
      progress[id] = t;
    }
  }
  g.computeVertexNormals();
  g.setAttribute('progress', new THREE.BufferAttribute(progress, 1));
  return tint(g, color);
}

/**
 * Pose les marques lues par le shader : `progress` le long d'une corne, `kind`
 * (0 peinture, 1 corne, 2 lueur, 3 verre), `gloss` de 0 à 1, `sway` pour le vent.
 */
export function mark(geometry, { progress = 0, kind = 0, gloss = 0, sway = 0 } = {}) {
  const { position, progress: along } = geometry.attributes;
  const out = new Float32Array(position.count * 4);
  for (let i = 0; i < position.count; i += 1) {
    const s = typeof sway === 'function' ? sway(position.getX(i), position.getY(i), position.getZ(i)) : sway;
    out.set([along ? along.getX(i) : progress, kind, gloss, s], i * 4);
  }
  geometry.setAttribute('mark', new THREE.BufferAttribute(out, 4));
  return geometry;
}

export const glossy = (geometry, gloss = 0.7) => mark(geometry, { gloss });

const BONES_PER_VERTEX = 4;

/** Attache une géométrie au squelette. `weigh` : nom d'os, ou (x, y, z) → { os: poids }. */
export function bind(geometry, weigh, boneIds) {
  const { position } = geometry.attributes;
  const bone = new Float32Array(position.count * BONES_PER_VERTEX);
  const weight = new Float32Array(position.count * BONES_PER_VERTEX);
  for (let i = 0; i < position.count; i += 1) {
    const w = typeof weigh === 'string' ? { [weigh]: 1 } : weigh(position.getX(i), position.getY(i), position.getZ(i));
    const list = Object.entries(w).filter(([, v]) => v > 0.004).sort((a, b) => b[1] - a[1]).slice(0, BONES_PER_VERTEX);
    const total = list.reduce((s, [, v]) => s + v, 0);
    list.forEach(([name, v], k) => {
      if (!(name in boneIds)) throw new Error(`os inconnu : ${name}`);
      bone[i * BONES_PER_VERTEX + k] = boneIds[name];
      weight[i * BONES_PER_VERTEX + k] = v / total;
    });
  }
  geometry.setAttribute('bone', new THREE.BufferAttribute(bone, BONES_PER_VERTEX));
  geometry.setAttribute('weight', new THREE.BufferAttribute(weight, BONES_PER_VERTEX));
  return geometry;
}

const KEPT = ['position', 'normal', 'color', 'mark', 'bone', 'weight'];

/** Fusionne des géométries en gardant couleurs, marques et attaches. */
export function weld(list) {
  const skinned = list.some((g) => g.attributes.bone);
  return mergeGeometries(list.map((g) => {
    if (!g.attributes.mark) mark(g);
    if (skinned && !g.attributes.bone) throw new Error('géométrie sans attache');
    const flat = g.index ? g.toNonIndexed() : g;
    for (const name of Object.keys(flat.attributes)) if (!KEPT.includes(name)) flat.deleteAttribute(name);
    return flat;
  }));
}

/** Champ de distance d'un ensemble de volumes fondus. */
export const fieldOf = (prims, k, rough = null) => blend(prims, k, rough);
