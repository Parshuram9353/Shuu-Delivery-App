import * as THREE from 'three';
import { MeshBuilder, meshFrom } from './geom.js';

const V = (x, y, z) => new THREE.Vector3(x, y, z);
const D2R = Math.PI / 180;
const clamp = (v, a, b) => Math.min(b, Math.max(a, v));

/** Rider rig with animatable joints (port of ModelFactory.BuildRider). Root at feet. */
export function buildRider() {
  const group = new THREE.Group();
  group.name = 'Rider';
  const joint = (parent, name, x, y, z) => {
    const j = new THREE.Group();
    j.name = name;
    j.position.set(x, y, z);
    parent.add(j);
    return j;
  };

  const hips = joint(group, 'Hips', 0, 0.95, 0);
  const torso = joint(hips, 'Torso', 0, 0.18, 0);
  const neck = joint(torso, 'Neck', 0, 0.32, 0);
  const shoulderL = joint(torso, 'ShoulderL', -0.24, 0.26, 0);
  const shoulderR = joint(torso, 'ShoulderR', 0.24, 0.26, 0);
  const elbowL = joint(shoulderL, 'ElbowL', 0, -0.28, 0);
  const elbowR = joint(shoulderR, 'ElbowR', 0, -0.28, 0);
  const hipL = joint(hips, 'HipL', -0.11, -0.05, 0);
  const hipR = joint(hips, 'HipR', 0.11, -0.05, 0);
  const kneeL = joint(hipL, 'KneeL', 0, -0.42, 0);
  const kneeR = joint(hipR, 'KneeR', 0, -0.42, 0);

  let mb = new MeshBuilder();
  mb.box(V(0, 0, 0), [0.30, 0.18, 0.18], 'PantsNavy');
  hips.add(meshFrom(mb, 'Pelvis'));

  mb = new MeshBuilder();
  mb.box(V(0, 0.10, 0), [0.36, 0.40, 0.22], 'JacketOrange');
  mb.box(V(0, 0.12, 0.115), [0.30, 0.08, 0.01], 'JacketWhite');
  mb.box(V(0, 0.10, -0.19), [0.30, 0.36, 0.16], 'BackpackOrange');
  mb.box(V(0, 0.14, -0.275), [0.20, 0.14, 0.01], 'JacketWhite');
  mb.box(V(-0.10, 0.16, 0.02), [0.05, 0.30, 0.24], 'BackpackOrange');
  mb.box(V(0.10, 0.16, 0.02), [0.05, 0.30, 0.24], 'BackpackOrange');
  torso.add(meshFrom(mb, 'Torso'));

  mb = new MeshBuilder();
  mb.box(V(0, 0.10, 0), [0.19, 0.21, 0.19], 'SkinTan');
  mb.sphere(V(0, 0.16, 0), 0.145, 5, 8, 'HelmetWhite');
  mb.box(V(0, 0.10, 0.10), [0.17, 0.09, 0.02], 'HelmetVisor');
  mb.box(V(0, 0.29, 0), [0.04, 0.03, 0.20], 'ScooterRed');
  neck.add(meshFrom(mb, 'Head'));

  mb = new MeshBuilder();
  mb.box(V(0, -0.14, 0), [0.10, 0.28, 0.10], 'JacketOrange');
  shoulderL.add(meshFrom(mb, 'UpperArmL'));
  shoulderR.add(meshFrom(mb, 'UpperArmR'));

  mb = new MeshBuilder();
  mb.box(V(0, -0.13, 0), [0.09, 0.26, 0.09], 'SkinTan');
  mb.box(V(0, -0.27, 0), [0.10, 0.07, 0.10], 'SkinTan');
  elbowL.add(meshFrom(mb, 'ForearmL'));
  elbowR.add(meshFrom(mb, 'ForearmR'));

  mb = new MeshBuilder();
  mb.box(V(0, -0.21, 0), [0.13, 0.42, 0.14], 'PantsNavy');
  hipL.add(meshFrom(mb, 'ThighL'));
  hipR.add(meshFrom(mb, 'ThighR'));

  mb = new MeshBuilder();
  mb.box(V(0, -0.20, 0), [0.11, 0.40, 0.12], 'PantsNavy');
  mb.box(V(0, -0.42, 0.05), [0.12, 0.08, 0.24], 'ShoeDark');
  kneeL.add(meshFrom(mb, 'ShinL'));
  kneeR.add(meshFrom(mb, 'ShinR'));

  return { group, hips, torso, neck, shoulderL, shoulderR, elbowL, elbowR, hipL, hipR, kneeL, kneeR, hipsBaseY: 0.95 };
}

/** Procedural pose blending (port of RiderAnimator). */
export class RiderPose {
  constructor(rig) {
    this.rig = rig;
    this.state = 'ride';
    this.phase = 0;
    this.moveSpeed = 0;
    this.steer = 0;
    this.speedNorm = 0;
  }

  blendJoint(j, x, y, z, k) {
    j.rotation.x += (x * D2R - j.rotation.x) * k;
    j.rotation.y += (y * D2R - j.rotation.y) * k;
    j.rotation.z += (z * D2R - j.rotation.z) * k;
  }

  update(dt) {
    const r = this.rig;
    const k = 1 - Math.exp(-10 * dt);
    this.phase += this.moveSpeed * 1.6 * dt * 2 * Math.PI;
    const swing = Math.sin(this.phase);
    const swingOpp = Math.sin(this.phase + Math.PI);

    if (this.state === 'ride') {
      this.blendJoint(r.hipL, -82, 0, -6, k);
      this.blendJoint(r.hipR, -82, 0, 6, k);
      this.blendJoint(r.kneeL, 82, 0, 0, k);
      this.blendJoint(r.kneeR, 82, 0, 0, k);
      this.blendJoint(r.shoulderL, -62, 0, 8, k);
      this.blendJoint(r.shoulderR, -62, 0, -8, k);
      this.blendJoint(r.elbowL, -25, 0, 0, k);
      this.blendJoint(r.elbowR, -25, 0, 0, k);
      const lean = 10 + this.speedNorm * 8;
      this.blendJoint(r.torso, lean, this.steer * 6, -this.steer * 8, k);
      this.blendJoint(r.neck, -lean * 0.6, 0, 0, k);
      r.hips.position.y += (r.hipsBaseY - r.hips.position.y) * k;
    } else if (this.state === 'walk') {
      const amp = clamp(this.moveSpeed / 2.4, 0, 1);
      this.blendJoint(r.hipL, swing * 32 * amp, 0, 0, k);
      this.blendJoint(r.hipR, swingOpp * 32 * amp, 0, 0, k);
      this.blendJoint(r.kneeL, Math.max(0, -swing) * 48 * amp, 0, 0, k);
      this.blendJoint(r.kneeR, Math.max(0, -swingOpp) * 48 * amp, 0, 0, k);
      this.blendJoint(r.shoulderL, swingOpp * 24 * amp, 0, 3, k);
      this.blendJoint(r.shoulderR, swing * 24 * amp, 0, -3, k);
      this.blendJoint(r.elbowL, -18, 0, 0, k);
      this.blendJoint(r.elbowR, -18, 0, 0, k);
      this.blendJoint(r.torso, 4 * amp, swing * 3 * amp, 0, k);
      this.blendJoint(r.neck, -3 * amp, 0, 0, k);
      const bob = Math.abs(Math.sin(this.phase)) * 0.045 * amp;
      r.hips.position.y += (r.hipsBaseY + bob - r.hips.position.y) * k;
    } else {
      const breathe = Math.sin(performance.now() / 1000 * 2) * 1.5;
      this.blendJoint(r.torso, breathe, 0, 0, k);
      this.blendJoint(r.neck, 0, 0, 0, k);
      this.blendJoint(r.shoulderL, 0, 0, 4, k);
      this.blendJoint(r.shoulderR, 0, 0, -4, k);
      this.blendJoint(r.elbowL, -8, 0, 0, k);
      this.blendJoint(r.elbowR, -8, 0, 0, k);
      this.blendJoint(r.hipL, 0, 0, 0, k);
      this.blendJoint(r.hipR, 0, 0, 0, k);
      this.blendJoint(r.kneeL, 0, 0, 0, k);
      this.blendJoint(r.kneeR, 0, 0, 0, k);
      r.hips.position.y += (r.hipsBaseY - r.hips.position.y) * k;
    }
  }
}

/** On-foot movement (port of PlayerController). */
export class Walker {
  constructor(spawn) {
    this.pos = new THREE.Vector3(spawn.x, 0, spawn.z);
    this.yaw = 0;
    this.speed = 0;
    this.groundY = 0;
  }

  update(dt, input, world) {
    this.yaw += input.steer * 2.6 * dt;
    const forward = input.throttle * 2.4 - input.brake * 1.2;
    this.speed = Math.abs(forward);
    this.pos.x += Math.sin(this.yaw) * forward * dt;
    this.pos.z += Math.cos(this.yaw) * forward * dt;

    const r = 0.3;
    for (const c of world.colliders) {
      if (this.pos.x < c.x0 - r || this.pos.x > c.x1 + r || this.pos.z < c.z0 - r || this.pos.z > c.z1 + r) continue;
      const cx = clamp(this.pos.x, c.x0, c.x1);
      const cz = clamp(this.pos.z, c.z0, c.z1);
      const dx = this.pos.x - cx, dz = this.pos.z - cz;
      const d2 = dx * dx + dz * dz;
      if (d2 >= r * r || d2 < 1e-8) continue;
      const d = Math.sqrt(d2);
      const push = (r - d) / d;
      this.pos.x += dx * push;
      this.pos.z += dz * push;
    }
    this.pos.x = clamp(this.pos.x, 2, 306);
    this.pos.z = clamp(this.pos.z, 2, 306);
    const gh = world.groundHeight(this.pos.x, this.pos.z);
    this.groundY += (gh - this.groundY) * Math.min(1, dt * 10);
  }
}
