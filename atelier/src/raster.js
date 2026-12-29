import { writeFileSync } from 'node:fs';
import { deflateSync } from 'node:zlib';
import * as THREE from 'three';

/** Rendu logiciel sans carte graphique, pour juger une forme depuis la ligne de commande. */

const LIGHT = new THREE.Vector3(0.45, 0.8, 0.4).normalize();
const SUN = [1.12, 1.04, 0.9];
const SHADE = [0.5, 0.42, 0.72];

function crc32(buffer) {
  let c = ~0;
  for (const b of buffer) {
    c ^= b;
    for (let k = 0; k < 8; k += 1) c = (c >>> 1) ^ (0xedb88320 & -(c & 1));
  }
  return ~c >>> 0;
}

function chunk(type, data) {
  const body = Buffer.concat([Buffer.from(type), data]);
  const out = Buffer.alloc(body.length + 8);
  out.writeUInt32BE(data.length, 0);
  body.copy(out, 4);
  out.writeUInt32BE(crc32(body), body.length + 4);
  return out;
}

export function savePng(path, width, height, rgb) {
  const head = Buffer.alloc(13);
  head.writeUInt32BE(width, 0);
  head.writeUInt32BE(height, 4);
  head.set([8, 2, 0, 0, 0], 8);
  const raw = Buffer.alloc((width * 3 + 1) * height);
  for (let y = 0; y < height; y += 1) rgb.copy(raw, y * (width * 3 + 1) + 1, y * width * 3, (y + 1) * width * 3);
  writeFileSync(path, Buffer.concat([
    Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', deflateSync(raw)), chunk('IEND', Buffer.alloc(0)),
  ]));
}

const encode = (v) => Math.round(255 * Math.min(1, Math.max(0, v)) ** (1 / 2.2));

/** Image de `views` côte à côte : { geometry, yaw, pitch, center, span }. */
export function sheet(path, views, size = 480, ratio = 1.35) {
  const ss = 2;
  const w = size;
  const h = Math.round(size * ratio);
  const out = Buffer.alloc(w * views.length * h * 3);
  views.forEach((view, index) => {
    const W = w * ss;
    const H = h * ss;
    const depth = new Float32Array(W * H).fill(Infinity);
    const color = new Float32Array(W * H * 3);
    for (let i = 0; i < W * H; i += 1) color.set([0.95, 0.42, 0.5], i * 3);
    const look = new THREE.Vector3(Math.cos(view.yaw) * Math.cos(view.pitch), Math.sin(view.pitch), Math.sin(view.yaw) * Math.cos(view.pitch));
    const right = new THREE.Vector3(0, 1, 0).cross(look).normalize();
    const up = look.clone().cross(right);
    const { position, normal, color: tint, mark } = view.geometry.attributes;
    const k = H / view.span;
    const p = new THREE.Vector3();
    const n = new THREE.Vector3();
    const project = (i) => {
      p.fromBufferAttribute(position, i).sub(view.center);
      return [W / 2 + p.dot(right) * k, H / 2 - p.dot(up) * k, -p.dot(look), i];
    };
    const count = view.geometry.index ? view.geometry.index.count : position.count;
    const id = (i) => (view.geometry.index ? view.geometry.index.getX(i) : i);
    for (let t = 0; t < count; t += 3) {
      const [a, b, c] = [project(id(t)), project(id(t + 1)), project(id(t + 2))];
      const area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]);
      if (area >= 0) continue;
      const x0 = Math.max(0, Math.ceil(Math.min(a[0], b[0], c[0])));
      const x1 = Math.min(W - 1, Math.floor(Math.max(a[0], b[0], c[0])));
      const y0 = Math.max(0, Math.ceil(Math.min(a[1], b[1], c[1])));
      const y1 = Math.min(H - 1, Math.floor(Math.max(a[1], b[1], c[1])));
      for (let y = y0; y <= y1; y += 1) {
        for (let x = x0; x <= x1; x += 1) {
          const u = ((b[0] - x) * (c[1] - y) - (b[1] - y) * (c[0] - x)) / area;
          const v = ((c[0] - x) * (a[1] - y) - (c[1] - y) * (a[0] - x)) / area;
          const q = 1 - u - v;
          if (u < 0 || v < 0 || q < 0) continue;
          const z = u * a[2] + v * b[2] + q * c[2];
          const o = y * W + x;
          if (z >= depth[o]) continue;
          depth[o] = z;
          n.set(0, 0, 0);
          const rgb = [0, 0, 0];
          let gloss = 0;
          for (const [f, s] of [[u, a], [v, b], [q, c]]) {
            n.x += normal.getX(s[3]) * f; n.y += normal.getY(s[3]) * f; n.z += normal.getZ(s[3]) * f;
            rgb[0] += tint.getX(s[3]) * f; rgb[1] += tint.getY(s[3]) * f; rgb[2] += tint.getZ(s[3]) * f;
            if (mark) gloss += mark.getZ(s[3]) * f;
          }
          n.normalize();
          const lit = THREE.MathUtils.smoothstep(n.dot(LIGHT), -0.15, 0.55);
          const rim = (1 - Math.max(0, n.dot(look))) ** 3 * 0.25;
          const half = LIGHT.clone().add(look).normalize();
          const spec = gloss * Math.max(0, n.dot(half)) ** 50 * 0.8;
          for (let i = 0; i < 3; i += 1) color[o * 3 + i] = rgb[i] * (SHADE[i] + (SUN[i] - SHADE[i]) * lit) + rim * [1, 0.72, 0.62][i] + spec;
        }
      }
    }
    for (let y = 0; y < h; y += 1) {
      for (let x = 0; x < w; x += 1) {
        for (let i = 0; i < 3; i += 1) {
          let s = 0;
          for (let j = 0; j < ss * ss; j += 1) s += color[((y * ss + (j >> 1)) * W + x * ss + (j & 1)) * 3 + i];
          out[(y * w * views.length + index * w + x) * 3 + i] = encode(s / (ss * ss));
        }
      }
    }
  });
  savePng(path, w * views.length, h, out);
}
