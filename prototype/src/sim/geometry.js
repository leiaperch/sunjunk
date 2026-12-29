/** Géométrie du plan x, z. Un angle a pointe vers (cos a, sin a). */

/** `Math.sqrt` plutôt que `Math.hypot`, bien plus lent dans V8. */
export function distance(a, b) {
  const dx = a.x - b.x;
  const dz = a.z - b.z;
  return Math.sqrt(dx * dx + dz * dz);
}
export const angleTo = (a, b) => Math.atan2(b.z - a.z, b.x - a.x);
export const clamp = (v, lo, hi) => Math.min(hi, Math.max(lo, v));

export function angleGap(a, b) {
  const d = (b - a) % (Math.PI * 2);
  if (d > Math.PI) return d - Math.PI * 2;
  if (d < -Math.PI) return d + Math.PI * 2;
  return d;
}

export function turnToward(from, to, step) {
  return from + clamp(angleGap(from, to), -step, step);
}

export const along = (p, angle, d) => ({ x: p.x + Math.cos(angle) * d, z: p.z + Math.sin(angle) * d });

/** Point du segment ab le plus proche de p. */
export function closestOnSegment(p, a, b) {
  const dx = b.x - a.x;
  const dz = b.z - a.z;
  const length = dx * dx + dz * dz || 1;
  const t = clamp(((p.x - a.x) * dx + (p.z - a.z) * dz) / length, 0, 1);
  return { x: a.x + dx * t, z: a.z + dz * t, t };
}

const axisOf = (region, p) => (region.kind === 'circle'
  ? region
  : closestOnSegment(p, { x: region.ax, z: region.az }, { x: region.bx, z: region.bz }));

/** Ramène p dans l'union des zones. Renvoie vrai si p touchait le bord. */
export function confine(p, radius, regions) {
  let best = null;
  for (const region of regions) {
    const axis = axisOf(region, p);
    const over = Math.hypot(p.x - axis.x, p.z - axis.z) - (region.r - radius);
    if (over <= 0) return false;
    if (!best || over < best.over) best = { over, axis, limit: region.r - radius };
  }
  const a = Math.atan2(p.z - best.axis.z, p.x - best.axis.x);
  p.x = best.axis.x + Math.cos(a) * best.limit;
  p.z = best.axis.z + Math.sin(a) * best.limit;
  return true;
}

/** Repousse p hors des cercles. Renvoie le premier cercle touché. */
export function pushOut(p, radius, circles) {
  let touched = null;
  for (const c of circles) {
    const d = distance(p, c);
    const min = radius + c.r;
    if (d >= min) continue;
    const a = d > 1e-4 ? angleTo(c, p) : 0;
    p.x = c.x + Math.cos(a) * min;
    p.z = c.z + Math.sin(a) * min;
    touched ??= c;
  }
  return touched;
}

/** Suite pseudo-aléatoire reproductible (mulberry32). */
export function seeded(seed) {
  let s = seed >>> 0;
  return () => {
    s = (s + 0x6d2b79f5) >>> 0;
    let t = Math.imul(s ^ (s >>> 15), 1 | s);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}
