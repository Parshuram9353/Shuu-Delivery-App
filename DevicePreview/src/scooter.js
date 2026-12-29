import * as THREE from 'three';
import { MeshBuilder, meshFrom } from './geom.js';

const V = (x, y, z) => new THREE.Vector3(x, y, z);

/** Playable scooter rig (port of ModelFactory.BuildScooter). Root at ground, +Z forward. */
export function buildScooter() {
  const group = new THREE.Group();
  group.name = 'Scooter';
  const leanRoot = new THREE.Group();
  group.add(leanRoot);

  const mb = new MeshBuilder();
  mb.box(V(0, 0.30, 0.10), [0.42, 0.06, 0.55], 'ScooterTeal');
  mb.box(V(0, 0.55, 0.62), [0.40, 0.55, 0.10], 'ScooterTeal', [-12, 0, 0]);
  mb.cylinder(V(0, 0.82, 0.55), 0.04, 0.04, 0.5, 8, 'MetalSilver', [-15, 0, 0]);
  mb.cylinder(V(0, 1.02, 0.50), 0.03, 0.03, 0.56, 8, 'MetalSilver', [0, 0, 90]);
  mb.cylinder(V(-0.27, 1.02, 0.50), 0.045, 0.045, 0.10, 8, 'SeatBlack', [0, 0, 90]);
  mb.cylinder(V(0.27, 1.02, 0.50), 0.045, 0.045, 0.10, 8, 'SeatBlack', [0, 0, 90]);
  mb.box(V(0, 0.86, 0.67), [0.16, 0.12, 0.06], 'Headlight');
  mb.box(V(0, 0.44, 0.66), [0.16, 0.08, 0.42], 'ScooterTeal', [8, 0, 0]);
  mb.box(V(0, 0.50, -0.45), [0.36, 0.30, 0.62], 'ScooterTeal');
  mb.cylinder(V(0, 0.62, -0.45), 0.18, 0.18, 0.36, 10, 'ScooterTeal', [0, 0, 90]);
  mb.box(V(0, 0.74, -0.28), [0.32, 0.10, 0.55], 'SeatBlack');
  mb.box(V(0, 0.40, -0.66), [0.16, 0.08, 0.36], 'ScooterTeal');
  mb.box(V(0, 0.60, -0.78), [0.12, 0.08, 0.04], 'Taillight');
  mb.cylinder(V(0.16, 0.28, -0.45), 0.045, 0.045, 0.5, 8, 'MetalSilver', [90, 0, 0]);
  mb.cylinder(V(0, 0.80, -0.62), 0.02, 0.02, 0.30, 6, 'MetalSilver', [0, 0, 90]);
  mb.cylinder(V(-0.30, 1.10, 0.48), 0.015, 0.015, 0.16, 6, 'MetalDark', [0, 0, 20]);
  mb.cylinder(V(0.30, 1.10, 0.48), 0.015, 0.015, 0.16, 6, 'MetalDark', [0, 0, -20]);
  mb.box(V(-0.33, 1.19, 0.48), [0.10, 0.07, 0.02], 'GlassDark');
  mb.box(V(0.33, 1.19, 0.48), [0.10, 0.07, 0.02], 'GlassDark');
  leanRoot.add(meshFrom(mb, 'ScooterBody'));

  const fork = new THREE.Group();
  fork.position.set(0, 0, 0.66);
  leanRoot.add(fork);
  const fmb = new MeshBuilder();
  fmb.cylinder(V(-0.08, 0.36, -0.02), 0.025, 0.025, 0.34, 6, 'MetalSilver', [10, 0, 0]);
  fmb.cylinder(V(0.08, 0.36, -0.02), 0.025, 0.025, 0.34, 6, 'MetalSilver', [10, 0, 0]);
  fork.add(meshFrom(fmb, 'ScooterFork'));

  const wheel = (name) => {
    const wmb = new MeshBuilder();
    wmb.cylinder(V(0, 0, 0), 0.28, 0.28, 0.12, 12, 'TireDark', [0, 0, 90]);
    wmb.cylinder(V(0, 0, 0), 0.13, 0.13, 0.13, 10, 'HubSilver', [0, 0, 90]);
    return meshFrom(wmb, name);
  };
  const frontWheel = wheel('FrontWheel');
  frontWheel.position.set(0, 0.23, 0);
  fork.add(frontWheel);
  const rearWheel = wheel('RearWheel');
  rearWheel.position.set(0, 0.23, -0.66);
  leanRoot.add(rearWheel);

  const seatAnchor = new THREE.Object3D();
  seatAnchor.position.set(0, -0.10, -0.13);
  group.add(seatAnchor);
  const dismountPoint = new THREE.Object3D();
  dismountPoint.position.set(-0.85, 0, -0.2);
  group.add(dismountPoint);

  return { group, leanRoot, fork, frontWheel, rearWheel, seatAnchor, dismountPoint };
}

const clamp = (v, a, b) => Math.min(b, Math.max(a, v));
const moveTowards = (cur, target, maxDelta) =>
  Math.abs(target - cur) <= maxDelta ? target : cur + Math.sign(target - cur) * maxDelta;

/** Arcade bike physics (faithful feel to the Unity raycast bike, ground-clamped). */
export class Bike {
  constructor(rig, spawn) {
    this.rig = rig;
    this.pos = new THREE.Vector3(spawn.x, 0, spawn.z);
    this.yaw = spawn.yaw;
    this.speed = 0;
    this.steer = 0;
    this.fuel = 6;
    this.fuelCapacity = 6;
    this.damage = 0;
    this.mounted = true;
    this.spin = 0;
    this.groundY = 0;
    this.zoneHint = null;
    this.onDamage = null;
  }

  get speedKmh() { return Math.abs(this.speed) * 3.6; }

  update(dt, input, world) {
    const throttle = this.mounted ? input.throttle : 0;
    const brake = this.mounted ? input.brake : 0;
    const steerIn = this.mounted ? input.steer : 0;
    this.steer = moveTowards(this.steer, steerIn, 3.5 * dt);

    const derate = 1 - 0.6 * (this.damage / 100);
    if (throttle > 0 && this.fuel > 0 && this.speed < 17) this.speed += throttle * 6 * derate * dt;
    if (brake > 0) {
      if (this.speed > 0.5) this.speed = Math.max(0, this.speed - brake * 12 * dt);
      else if (this.fuel > 0 && this.speed > -2.5) this.speed -= brake * 3 * dt;
    }
    const s = Math.abs(this.speed);
    if (s > 0.01) this.speed -= Math.sign(this.speed) * (0.02 * this.speed * this.speed + 0.15) * dt;
    if (Math.abs(this.speed) < 0.03 && throttle === 0 && brake === 0) this.speed = 0;

    const factor = clamp(s / 6, 0, 1) / (1 + s * 0.025);
    const yawRate = this.steer * 1.7 * factor * (this.speed < -0.3 ? -1 : 1);
    this.yaw += yawRate * dt;

    this.pos.x += Math.sin(this.yaw) * this.speed * dt;
    this.pos.z += Math.cos(this.yaw) * this.speed * dt;

    // Collisions (circle vs AABB)
    const r = 0.55;
    for (const c of world.colliders) {
      if (this.pos.x < c.x0 - r || this.pos.x > c.x1 + r || this.pos.z < c.z0 - r || this.pos.z > c.z1 + r) continue;
      const cx = clamp(this.pos.x, c.x0, c.x1);
      const cz = clamp(this.pos.z, c.z0, c.z1);
      const dx = this.pos.x - cx, dz = this.pos.z - cz;
      const d2 = dx * dx + dz * dz;
      if (d2 >= r * r) continue;
      const d = Math.sqrt(d2);
      if (d < 1e-4) {
        const left = this.pos.x - c.x0, right = c.x1 - this.pos.x;
        const back = this.pos.z - c.z0, front = c.z1 - this.pos.z;
        const m = Math.min(left, right, back, front);
        if (m === left) this.pos.x = c.x0 - r;
        else if (m === right) this.pos.x = c.x1 + r;
        else if (m === back) this.pos.z = c.z0 - r;
        else this.pos.z = c.z1 + r;
      } else {
        const push = (r - d) / d;
        this.pos.x += dx * push;
        this.pos.z += dz * push;
      }
      const impact = Math.abs(this.speed);
      if (impact > 4) {
        this.damage = clamp(this.damage + (impact - 4) * 3, 0, 100);
        if (this.onDamage) this.onDamage(impact);
      }
      this.speed *= -0.25;
    }

    this.pos.x = clamp(this.pos.x, 2, 306);
    this.pos.z = clamp(this.pos.z, 2, 306);

    const gh = world.groundHeight(this.pos.x, this.pos.z);
    this.groundY += (gh - this.groundY) * Math.min(1, dt * 10);

    // Fuel (demo-scaled so a tank lasts ~2 minutes of hard riding)
    if (this.mounted && (throttle > 0 || s > 0.5)) {
      this.fuel = Math.max(0, this.fuel - (0.004 + throttle * 0.03 + s * 0.0008) * dt);
    }

    // Service zones
    this.zoneHint = null;
    for (const z of world.zones) {
      if (this.pos.x < z.x0 || this.pos.x > z.x1 || this.pos.z < z.z0 || this.pos.z > z.z1) continue;
      if (s > 0.8) continue;
      if (z.kind === 'fuel') {
        if (this.fuel < this.fuelCapacity) { this.fuel = Math.min(this.fuelCapacity, this.fuel + 1.5 * dt); this.zoneHint = 'Refueling... stay stopped'; }
        else this.zoneHint = 'Tank full - ride on!';
      } else {
        if (this.damage > 0) { this.damage = Math.max(0, this.damage - 15 * dt); this.zoneHint = 'Repairing... stay stopped'; }
        else this.zoneHint = 'Scooter in perfect shape!';
      }
    }

    // Visuals
    this.spin += (this.speed / 0.28) * dt;
    const rig = this.rig;
    rig.group.position.set(this.pos.x, this.groundY, this.pos.z);
    rig.group.rotation.y = this.yaw;
    rig.leanRoot.rotation.z = -this.steer * factor * 0.25;
    rig.fork.rotation.y = this.steer * 0.45;
    rig.frontWheel.rotation.x = this.spin;
    rig.rearWheel.rotation.x = this.spin;
  }

  teleport(x, z, yaw) {
    this.pos.set(x, 0, z);
    this.yaw = yaw;
    this.speed = 0;
    this.steer = 0;
    this.groundY = 0;
  }
}
