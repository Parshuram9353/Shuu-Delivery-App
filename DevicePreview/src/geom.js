import * as THREE from 'three';
import { COLORS, EMISSIVE } from './palette.js';

const D2R = Math.PI / 180;
const V = (x, y, z) => new THREE.Vector3(x, y, z);

export function makeMaterial(name) {
  const emissive = EMISSIVE.has(name);
  return new THREE.MeshLambertMaterial({
    color: COLORS[name] ?? 0xffffff,
    emissive: emissive ? COLORS[name] : 0x000000,
    emissiveIntensity: emissive ? 0.85 : 0,
  });
}

/**
 * Flat-shaded low-poly mesh builder (port of the Unity MeshBuilder).
 * One submesh-group per material; optional global transform lets whole
 * buildings be placed/rotated while merging into a single city mesh.
 */
export class MeshBuilder {
  constructor() {
    this.parts = new Map();
    this.tris = 0;
    this.tPos = V(0, 0, 0);
    this.tQuat = new THREE.Quaternion();
    this.hasTransform = false;
  }

  setTransform(x, y, z, yawDeg = 0) {
    this.tPos.set(x, y, z);
    this.tQuat.setFromEuler(new THREE.Euler(0, yawDeg * D2R, 0));
    this.hasTransform = true;
  }

  clearTransform() { this.hasTransform = false; }

  _bucket(mat) {
    if (!this.parts.has(mat)) this.parts.set(mat, { pos: [], nrm: [] });
    return this.parts.get(mat);
  }

  tri(a, b, c, mat, hint) {
    if (this.hasTransform) {
      a = a.clone().applyQuaternion(this.tQuat).add(this.tPos);
      b = b.clone().applyQuaternion(this.tQuat).add(this.tPos);
      c = c.clone().applyQuaternion(this.tQuat).add(this.tPos);
      hint = hint.clone().applyQuaternion(this.tQuat);
    }
    const n = new THREE.Vector3().subVectors(b, a).cross(new THREE.Vector3().subVectors(c, a));
    if (n.dot(hint) < 0) { const t = b; b = c; c = t; n.negate(); }
    if (n.lengthSq() < 1e-10) n.set(0, 1, 0); else n.normalize();
    const p = this._bucket(mat);
    p.pos.push(a.x, a.y, a.z, b.x, b.y, b.z, c.x, c.y, c.z);
    p.nrm.push(n.x, n.y, n.z, n.x, n.y, n.z, n.x, n.y, n.z);
    this.tris++;
  }

  face(a, b, c, d, mat, hint) { this.tri(a, b, c, mat, hint); this.tri(a, c, d, mat, hint); }

  box(center, size, mat, euler) {
    const q = euler ? new THREE.Quaternion().setFromEuler(new THREE.Euler(euler[0] * D2R, euler[1] * D2R, euler[2] * D2R, 'YXZ')) : null;
    const hx = size[0] / 2, hy = size[1] / 2, hz = size[2] / 2;
    const P = (x, y, z) => {
      const v = V(x * hx, y * hy, z * hz);
      if (q) v.applyQuaternion(q);
      return v.add(center);
    };
    const R = (v) => (q ? v.clone().applyQuaternion(q) : v);
    this.face(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), mat, R(V(0, 0, 1)));
    this.face(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), mat, R(V(0, 0, -1)));
    this.face(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), mat, R(V(1, 0, 0)));
    this.face(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), mat, R(V(-1, 0, 0)));
    this.face(P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1), mat, R(V(0, 1, 0)));
    this.face(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), mat, R(V(0, -1, 0)));
  }

  cylinder(center, rTop, rBottom, height, sides, mat, euler) {
    sides = Math.max(3, sides);
    const q = euler ? new THREE.Quaternion().setFromEuler(new THREE.Euler(euler[0] * D2R, euler[1] * D2R, euler[2] * D2R, 'YXZ')) : null;
    const hy = height / 2;
    const T = (p) => { if (q) p.applyQuaternion(q); return p.add(center); };
    const topC = T(V(0, hy, 0));
    const botC = T(V(0, -hy, 0));
    for (let i = 0; i < sides; i++) {
      const a0 = (i * 2 * Math.PI) / sides;
      const a1 = ((i + 1) * 2 * Math.PI) / sides;
      const b0 = T(V(Math.cos(a0) * rBottom, -hy, Math.sin(a0) * rBottom));
      const b1 = T(V(Math.cos(a1) * rBottom, -hy, Math.sin(a1) * rBottom));
      const t0 = T(V(Math.cos(a0) * rTop, hy, Math.sin(a0) * rTop));
      const t1 = T(V(Math.cos(a1) * rTop, hy, Math.sin(a1) * rTop));
      const mid = b0.clone().add(b1).add(t0).add(t1).multiplyScalar(0.25);
      const axisMid = topC.clone().add(botC).multiplyScalar(0.5);
      const radial = mid.sub(axisMid);
      this.face(b0, b1, t1, t0, mat, radial);
      const upHint = q ? V(0, 1, 0).applyQuaternion(q) : V(0, 1, 0);
      if (rTop > 0.001) this.tri(topC, t1, t0, mat, upHint);
      if (rBottom > 0.001) this.tri(botC, b0, b1, mat, upHint.clone().negate());
    }
  }

  sphere(center, radius, rings, segments, mat) {
    rings = Math.max(2, rings); segments = Math.max(3, segments);
    const P = (r, s) => {
      const theta = (r * Math.PI) / rings;
      const phi = (s * 2 * Math.PI) / segments;
      return center.clone().add(V(
        Math.sin(theta) * Math.cos(phi),
        Math.cos(theta),
        Math.sin(theta) * Math.sin(phi)
      ).multiplyScalar(radius));
    };
    for (let r = 0; r < rings; r++) {
      for (let s = 0; s < segments; s++) {
        const a = P(r, s), b = P(r, s + 1), c = P(r + 1, s + 1), d = P(r + 1, s);
        const hint = a.clone().add(b).add(c).add(d).multiplyScalar(0.25).sub(center);
        if (r === 0) this.tri(a, c, d, mat, hint);
        else if (r === rings - 1) this.tri(a, b, c, mat, hint);
        else this.face(a, b, c, d, mat, hint);
      }
    }
  }

  quad(center, normal, up, width, height, mat, doubleSided = false) {
    normal = normal.clone().normalize();
    up = up.clone().sub(normal.clone().multiplyScalar(up.dot(normal))).normalize();
    const right = new THREE.Vector3().crossVectors(up, normal);
    const u = right.multiplyScalar(width / 2);
    const v = up.clone().multiplyScalar(height / 2);
    this.face(center.clone().sub(u).sub(v), center.clone().add(u).sub(v), center.clone().add(u).add(v), center.clone().sub(u).add(v), mat, normal);
    if (doubleSided) {
      this.face(center.clone().add(u).sub(v), center.clone().sub(u).sub(v), center.clone().sub(u).add(v), center.clone().add(u).add(v), mat, normal.clone().negate());
    }
  }

  prism(center, width, depth, height, mat) {
    const hw = width / 2, hd = depth / 2;
    const bl0 = center.clone().add(V(-hw, 0, -hd));
    const bl1 = center.clone().add(V(hw, 0, -hd));
    const br0 = center.clone().add(V(-hw, 0, hd));
    const br1 = center.clone().add(V(hw, 0, hd));
    const r0 = center.clone().add(V(-hw, height, 0));
    const r1 = center.clone().add(V(hw, height, 0));
    this.face(br0, br1, r1, r0, mat, V(0, 0.6, 1));
    this.face(bl1, bl0, r0, r1, mat, V(0, 0.6, -1));
    this.tri(bl0, br0, r0, mat, V(-1, 0, 0));
    this.tri(br1, bl1, r1, mat, V(1, 0, 0));
    this.face(bl0, bl1, br1, br0, mat, V(0, -1, 0));
  }

  pyramid(base, width, depth, height, mat) {
    const hw = width / 2, hd = depth / 2;
    const a = base.clone().add(V(-hw, 0, -hd));
    const b = base.clone().add(V(hw, 0, -hd));
    const c = base.clone().add(V(hw, 0, hd));
    const d = base.clone().add(V(-hw, 0, hd));
    const apex = base.clone().add(V(0, height, 0));
    this.tri(a, b, apex, mat, V(0, 0.5, -1));
    this.tri(b, c, apex, mat, V(1, 0.5, 0));
    this.tri(c, d, apex, mat, V(0, 0.5, 1));
    this.tri(d, a, apex, mat, V(-1, 0.5, 0));
    this.face(a, d, c, b, mat, V(0, -1, 0));
  }

  build() {
    const names = [...this.parts.keys()];
    let positions = [];
    let normals = [];
    const groups = [];
    let start = 0;
    const materials = names.map((n) => makeMaterial(n));
    names.forEach((n, i) => {
      const p = this.parts.get(n);
      const count = p.pos.length / 3;
      groups.push({ start, count, materialIndex: i });
      positions = positions.concat(p.pos);
      normals = normals.concat(p.nrm);
      start += count;
    });
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(positions, 3));
    g.setAttribute('normal', new THREE.Float32BufferAttribute(normals, 3));
    groups.forEach((gr) => g.addGroup(gr.start, gr.count, gr.materialIndex));
    g.computeBoundingSphere();
    return { geometry: g, materials };
  }
}

export function meshFrom(builder, name, shadows = true) {
  const { geometry, materials } = builder.build();
  const m = new THREE.Mesh(geometry, materials);
  m.name = name;
  m.castShadow = shadows;
  m.receiveShadow = shadows;
  return m;
}

/** Deterministic RNG (mulberry32) so the city matches every run. */
export function mulberry32(seed) {
  let a = seed >>> 0;
  return function () {
    a |= 0; a = (a + 0x6D2B79F5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}
