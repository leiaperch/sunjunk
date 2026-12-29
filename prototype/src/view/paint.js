import * as THREE from 'three';

const RIM = `
  float rim = pow(1.0 - clamp(dot(normalize(vViewPosition), normal), 0.0, 1.0), 3.0);
  outgoingLight += rim * vec3(1.0, 0.72, 0.62) * 0.28 * uRim;
  outgoingLight = mix(outgoingLight, uFlash.rgb, uFlash.a);
`;

/** Matière peinte à la main : couleur des sommets, liseré chaud, éclair au coup reçu. */
export function paintMaterial({ rim = 1, vertex = '', fragment = '', uniforms = {}, ...options } = {}) {
  const material = new THREE.MeshLambertMaterial({ vertexColors: true, ...options });
  material.uniforms = {
    uRim: { value: rim }, uFlash: { value: new THREE.Vector4(1, 1, 1, 0) }, ...uniforms,
  };
  const declared = Object.keys(material.uniforms).map((name) => {
    const { value } = material.uniforms[name];
    const type = typeof value === 'number' ? 'float' : value.isVector4 ? 'vec4' : 'vec3';
    return `uniform ${type} ${name};`;
  }).join('\n');
  material.onBeforeCompile = (shader) => {
    Object.assign(shader.uniforms, material.uniforms);
    shader.vertexShader = shader.vertexShader
      .replace('#include <common>', `#include <common>\n${declared}\n${vertex.split('//main')[0]}`)
      .replace('#include <begin_vertex>', `#include <begin_vertex>\n${vertex.split('//main')[1] ?? ''}`);
    shader.fragmentShader = shader.fragmentShader
      .replace('#include <common>', `#include <common>\n${declared}\n${fragment.split('//main')[0]}`)
      .replace('#include <color_fragment>', `#include <color_fragment>\n${fragment.split('//main')[1] ?? ''}`)
      .replace('#include <opaque_fragment>', `${RIM}\n#include <opaque_fragment>`);
  };
  material.customProgramCacheKey = () => `paint:${vertex}:${fragment}`;
  return material;
}

/** Matière sans lumière pour les effets au sol et les aplats. */
export function flatMaterial(color, opacity = 1) {
  return new THREE.MeshBasicMaterial({
    color, transparent: opacity < 1, opacity, depthWrite: opacity >= 1, side: THREE.DoubleSide,
  });
}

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
