import { angleTo, distance } from './geometry.js';

/**
 * Rebond d'une bille sur un cercle ou sur la portière plantée.
 * Renvoie l'obstacle touché, ou null.
 */
export function bounce(marble, circles, door) {
  for (const c of circles) {
    const min = c.r + marble.radius;
    if (distance(marble, c) >= min) continue;
    const a = angleTo(c, marble);
    reflect(marble, Math.cos(a), Math.sin(a));
    marble.x = c.x + Math.cos(a) * (min + 0.01);
    marble.z = c.z + Math.sin(a) * (min + 0.01);
    return c;
  }
  if (door && hitsDoor(marble, door)) {
    const nx = Math.cos(door.angle);
    const nz = Math.sin(door.angle);
    const side = (marble.x - door.x) * nx + (marble.z - door.z) * nz >= 0 ? 1 : -1;
    reflect(marble, nx * side, nz * side);
    const depth = marble.radius + door.depth + 0.01;
    const off = depth * side - ((marble.x - door.x) * nx + (marble.z - door.z) * nz);
    marble.x += nx * off;
    marble.z += nz * off;
    return door;
  }
  return null;
}

function hitsDoor(p, door) {
  const dx = p.x - door.x;
  const dz = p.z - door.z;
  const front = dx * Math.cos(door.angle) + dz * Math.sin(door.angle);
  const side = -dx * Math.sin(door.angle) + dz * Math.cos(door.angle);
  return Math.abs(front) < door.depth + p.radius && Math.abs(side) < door.half + p.radius;
}

function reflect(m, nx, nz) {
  const dot = m.vx * nx + m.vz * nz;
  if (dot >= 0) return;
  m.vx -= 2 * dot * nx;
  m.vz -= 2 * dot * nz;
}

const TRACE_STEP = 1 / 60;

/**
 * Trajet prévu d'une bille : points de passage, rebonds et partie touchée.
 * Le lézard est supposé immobile pendant le trajet.
 */
export function trace(origin, angle, spec, circles, door, touch) {
  const m = {
    x: origin.x, z: origin.z, radius: spec.radius,
    vx: Math.cos(angle) * spec.speed, vz: Math.sin(angle) * spec.speed,
  };
  const points = [{ x: m.x, z: m.z }];
  let bounces = 0;
  for (let t = 0; t < spec.life; t += TRACE_STEP) {
    m.x += m.vx * TRACE_STEP;
    m.z += m.vz * TRACE_STEP;
    const part = touch(m);
    if (part) {
      points.push({ x: m.x, z: m.z });
      return { points, bounces, part };
    }
    if (bounce(m, circles, door)) {
      points.push({ x: m.x, z: m.z });
      bounces += 1;
      if (bounces > spec.bounces) return { points, bounces, part: null };
    }
  }
  points.push({ x: m.x, z: m.z });
  return { points, bounces, part: null };
}
