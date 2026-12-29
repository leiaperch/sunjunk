/** Bruit de valeur lissé, entre 0 et 1. */
export function noise(x, y, z = 0) {
  const ix = Math.floor(x);
  const iy = Math.floor(y);
  const iz = Math.floor(z);
  const ease = (t) => t * t * (3 - 2 * t);
  const fx = ease(x - ix);
  const fy = ease(y - iy);
  const fz = ease(z - iz);
  const h = (a, b, c) => {
    let v = Math.imul(a, 374761393) ^ Math.imul(b, 668265263) ^ Math.imul(c, 1274126177);
    v = Math.imul(v ^ (v >>> 13), 1103515245);
    return ((v ^ (v >>> 16)) >>> 0) / 4294967296;
  };
  const mix = (a, b, t) => a + (b - a) * t;
  const slice = (c) => mix(
    mix(h(ix, iy, c), h(ix + 1, iy, c), fx),
    mix(h(ix, iy + 1, c), h(ix + 1, iy + 1, c), fx), fy,
  );
  return mix(slice(iz), slice(iz + 1), fz);
}
