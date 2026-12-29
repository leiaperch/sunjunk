import * as THREE from 'three';
import { HERO_IDS } from '../sim/config.js';
import { noise, paintMaterial } from './paint.js';
import { HeroPuppet } from './heroes.js';

/** Places au sol, la première pour le champion choisi. */
const WIDE = [[0, 0], [-2.5, -2.6], [2.5, -2.8], [0.9, -5.2]];
const TALL = [[-0.62, 0], [0.95, -2.2], [0.25, -6], [2.2, -6.4]];

/** Les quatre champions sur une dune ; celui qu'on choisit passe devant. */
export class Showcase {
  constructor() {
    this.scene = new THREE.Scene();
    this.scene.background = new THREE.Color('#8f7bea');
    this.scene.fog = new THREE.Fog('#e39ae0', 14, 46);
    this.camera = new THREE.PerspectiveCamera(30, 1, 0.5, 90);
    const sun = new THREE.DirectionalLight('#fff0c8', 3.1);
    sun.position.set(-5, 9, 7);
    sun.castShadow = true;
    sun.shadow.mapSize.set(1024, 1024);
    sun.shadow.normalBias = 0.04;
    Object.assign(sun.shadow.camera, { left: -8, right: 8, top: 8, bottom: -8 });
    this.scene.add(sun, new THREE.HemisphereLight('#c8b4ff', '#ff9fc0', 1.75), dune());
    this.puppets = HERO_IDS.map((id) => {
      const p = new HeroPuppet(id);
      p.root.rotation.y = -Math.PI / 2;
      this.scene.add(p.root);
      return p;
    });
    this.time = 0;
    this.spots = WIDE;
    this.pick('magpie', true);
  }

  pick(id, now = false) {
    const rest = HERO_IDS.filter((x) => x !== id);
    this.goals = HERO_IDS.map((x) => (x === id ? this.spots[0] : this.spots[1 + rest.indexOf(x)]));
    this.chosen = HERO_IDS.indexOf(id);
    if (now) this.puppets.forEach((p, i) => p.root.position.set(this.goals[i][0], 0, this.goals[i][1]));
  }

  update(dt) {
    this.time += dt;
    this.puppets.forEach((p, i) => {
      const [x, z] = this.goals[i];
      const at = p.root.position;
      const k = Math.min(1, dt * 7);
      const far = Math.hypot(x - at.x, z - at.z);
      at.x += (x - at.x) * k;
      at.z += (z - at.z) * k;
      p.pose({ speed: far > 0.3 ? 4 : 0, swing: 0, up: true, scrap: 3, armed: true, happy: false }, dt, this.time + i);
      p.root.rotation.y = -Math.PI / 2 + (i === this.chosen ? Math.sin(this.time * 0.7) * 0.4 + 0.15 : (at.x > 0 ? -0.3 : 0.3));
    });
  }

  /** Laisse la place au texte : en bas en portrait, à droite en paysage. */
  frame(width, height) {
    const wide = width >= height;
    const spots = wide ? WIDE : TALL;
    if (spots !== this.spots) {
      this.spots = spots;
      this.pick(HERO_IDS[this.chosen], true);
    }
    this.camera.aspect = width / height;
    this.camera.clearViewOffset();
    this.camera.fov = wide ? 30 : 38;
    this.camera.position.set(0, 2.5, wide ? 9.5 : 11.5);
    this.camera.lookAt(0, 1.15, 0);
    if (wide) this.camera.setViewOffset(width, height, width * 0.2, 0, width, height);
    else this.camera.setViewOffset(width, height, 0, height * 0.17, width, height);
    this.camera.updateProjectionMatrix();
  }
}

function dune() {
  const g = new THREE.PlaneGeometry(90, 60, 90, 60).rotateX(-Math.PI / 2).translate(0, 0, -18);
  const p = g.attributes.position;
  const color = new Float32Array(p.count * 3);
  const c = new THREE.Color();
  const pink = new THREE.Color('#ff9fb0');
  const yellow = new THREE.Color('#ffd98a');
  const violet = new THREE.Color('#a76be0');
  for (let i = 0; i < p.count; i += 1) {
    const x = p.getX(i);
    const z = p.getZ(i);
    const away = Math.min(1, Math.max(0, (-z - 7) / 14));
    const y = away * noise(x * 0.12 + 4, z * 0.14) * 7;
    p.setY(i, y);
    c.copy(pink).lerp(yellow, noise(x * 0.16, z * 0.3)).lerp(violet, Math.min(0.7, y * 0.16)).toArray(color, i * 3);
  }
  g.setAttribute('color', new THREE.BufferAttribute(color, 3));
  g.computeVertexNormals();
  const mesh = new THREE.Mesh(g, paintMaterial({ rim: 0 }));
  mesh.receiveShadow = true;
  return mesh;
}
