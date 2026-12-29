import * as THREE from 'three';
import { champion } from './build.js';
import { sheet } from './raster.js';

const [, , id = 'roz', out = 'apercu.png', mode = 'corps'] = process.argv;
const started = Date.now();
const { geometry, bones } = champion(id);
const at = (name) => bones.find((b) => b.name === name).at;
const tall = at('head')[1] + 0.75;
const views = mode === 'tete'
  ? [0, -0.6, -1.5].map((yaw) => ({ geometry, yaw: yaw + 0.0001, pitch: 0.05, center: new THREE.Vector3(at('head')[0], at('head')[1] + 0.27, 0), span: 0.95 }))
  : [-0.35, -1.5, Math.PI - 0.5].map((yaw) => ({ geometry, yaw, pitch: 0.12, center: new THREE.Vector3(0.1, tall / 2, 0), span: tall * 1.08 }));
sheet(out, views, 420, mode === 'tete' ? 1 : 1.4);
console.log(id, geometry.attributes.position.count / 3, 'triangles', Date.now() - started, 'ms');
