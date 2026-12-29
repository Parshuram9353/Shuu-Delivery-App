import * as THREE from 'three';
import { buildCity } from './city.js';
import { buildScooter, Bike } from './scooter.js';
import { buildRider, RiderPose, Walker } from './rider.js';
import { GameAudio } from './audio.js';
import { createUI } from './ui.js';

const clamp01 = (v) => Math.min(1, Math.max(0, v));
const smooth = (t) => t * t * (3 - 2 * t);

export function startGame(container) {
  const renderer = new THREE.WebGLRenderer({ antialias: true, powerPreference: 'high-performance' });
  renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 1.75));
  renderer.setSize(window.innerWidth, window.innerHeight);
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = THREE.PCFSoftShadowMap;
  container.appendChild(renderer.domElement);

  const scene = new THREE.Scene();
  scene.background = new THREE.Color(0x9cc4e4);
  scene.fog = new THREE.FogExp2(0xbfd1e6, 0.0045);

  const camera = new THREE.PerspectiveCamera(60, window.innerWidth / window.innerHeight, 0.1, 420);

  scene.add(new THREE.HemisphereLight(0xbfd8ff, 0x8a7f6a, 0.95));
  const sun = new THREE.DirectionalLight(0xfff4e0, 1.7);
  sun.castShadow = true;
  sun.shadow.mapSize.set(1024, 1024);
  sun.shadow.camera.left = -45;
  sun.shadow.camera.right = 45;
  sun.shadow.camera.top = 45;
  sun.shadow.camera.bottom = -45;
  sun.shadow.camera.near = 1;
  sun.shadow.camera.far = 160;
  sun.shadow.bias = -0.0005;
  scene.add(sun);
  scene.add(sun.target);

  const world = buildCity(scene);
  const rig = buildScooter();
  scene.add(rig.group);
  const bike = new Bike(rig, world.spawn);
  const riderRig = buildRider();
  scene.add(riderRig.group);
  const pose = new RiderPose(riderRig);
  const walker = new Walker(world.spawn);
  const audio = new GameAudio();
  const ui = createUI(document.getElementById('ui'));

  let mode = 'riding';
  let paused = false;
  let started = false;
  let transition = null;
  let snapCam = true;
  const camPos = new THREE.Vector3(world.spawn.x, 2.5, world.spawn.z - 6);

  rig.seatAnchor.attach(riderRig.group);
  riderRig.group.position.set(0, 0, 0);
  riderRig.group.rotation.set(0, 0, 0);
  pose.state = 'ride';
  bike.onDamage = (impact) => audio.thud(impact);

  function setPaused(p) {
    paused = p;
    ui.showPause(p);
    if (p) ui.clearTouch();
  }

  function respawn() {
    bike.teleport(world.spawn.x, world.spawn.z, world.spawn.yaw);
    transition = null;
    mode = 'riding';
    bike.mounted = true;
    rig.seatAnchor.attach(riderRig.group);
    riderRig.group.position.set(0, 0, 0);
    riderRig.group.rotation.set(0, 0, 0);
    pose.state = 'ride';
    walker.pos.set(world.spawn.x, 0, world.spawn.z);
    walker.yaw = world.spawn.yaw;
    snapCam = true;
  }

  function startMount() {
    mode = 'transition';
    bike.mounted = false;
    scene.attach(riderRig.group);
    const toPos = new THREE.Vector3();
    const toQuat = new THREE.Quaternion();
    rig.seatAnchor.getWorldPosition(toPos);
    rig.seatAnchor.getWorldQuaternion(toQuat);
    pose.state = 'ride';
    transition = {
      t: 0, dur: 0.35,
      fromPos: riderRig.group.position.clone(),
      fromQuat: riderRig.group.quaternion.clone(),
      toPos, toQuat,
      then: () => {
        rig.seatAnchor.attach(riderRig.group);
        riderRig.group.position.set(0, 0, 0);
        riderRig.group.quaternion.identity();
        bike.mounted = true;
        mode = 'riding';
      },
    };
  }

  function startDismount() {
    mode = 'transition';
    bike.mounted = false;
    scene.attach(riderRig.group);
    const toPos = new THREE.Vector3();
    rig.dismountPoint.getWorldPosition(toPos);
    toPos.y = world.groundHeight(toPos.x, toPos.z);
    const toQuat = new THREE.Quaternion().setFromEuler(new THREE.Euler(0, bike.yaw, 0));
    pose.state = 'idle';
    transition = {
      t: 0, dur: 0.3,
      fromPos: riderRig.group.position.clone(),
      fromQuat: riderRig.group.quaternion.clone(),
      toPos, toQuat,
      then: () => {
        mode = 'onfoot';
        walker.pos.copy(toPos);
        walker.yaw = bike.yaw;
        walker.groundY = toPos.y;
      },
    };
  }

  function tryInteract() {
    if (mode === 'transition') return;
    if (mode === 'riding') {
      if (bike.speedKmh <= 6) startDismount();
      else ui.flash('Slow down below 6 km/h to get off');
    } else {
      if (walker.pos.distanceTo(bike.pos) <= 2.6) startMount();
      else ui.flash('Walk closer to the scooter to ride');
    }
  }

  ui.onStart(() => { audio.unlock(); started = true; });
  ui.onPauseButtons({
    resume: () => setPaused(false),
    respawn: () => { setPaused(false); respawn(); },
    quit: () => { setPaused(false); started = false; ui.showStart(); },
  });

  window.addEventListener('resize', () => {
    renderer.setSize(window.innerWidth, window.innerHeight);
    camera.aspect = window.innerWidth / window.innerHeight;
    camera.updateProjectionMatrix();
  });
  document.addEventListener('visibilitychange', () => {
    if (document.hidden && started && !paused) setPaused(true);
  });
  window.__back = () => { if (started) setPaused(!paused); };

  let last = performance.now();
  function frame(now) {
    requestAnimationFrame(frame);
    const dt = Math.min(0.05, (now - last) / 1000);
    last = now;
    ui.poll();
    const input = ui.input;

    if (started && input.pausePressed) {
      input.pausePressed = false;
      setPaused(!paused);
    }

    if (started && !paused) {
      if (input.interactPressed) { input.interactPressed = false; tryInteract(); }
      if (input.hornPressed) { input.hornPressed = false; if (mode === 'riding') audio.horn(); }

      if (mode !== 'onfoot') bike.update(dt, input, world);
      else walker.update(dt, input, world);

      if (transition) {
        transition.t += dt;
        const e = smooth(clamp01(transition.t / transition.dur));
        riderRig.group.position.lerpVectors(transition.fromPos, transition.toPos, e);
        riderRig.group.quaternion.slerpQuaternions(transition.fromQuat, transition.toQuat, e);
        if (transition.t >= transition.dur) {
          const fn = transition.then;
          transition = null;
          fn();
        }
      }

      if (mode === 'riding') {
        pose.moveSpeed = 0;
        pose.steer = bike.steer;
        pose.speedNorm = clamp01(bike.speedKmh / 60);
      } else if (mode === 'onfoot') {
        pose.moveSpeed = walker.speed;
        pose.steer = 0;
        pose.speedNorm = 0;
        pose.state = walker.speed > 0.1 ? 'walk' : 'idle';
        riderRig.group.position.set(walker.pos.x, walker.groundY, walker.pos.z);
        riderRig.group.rotation.y = walker.yaw;
      }
      pose.update(dt);

      // Camera
      const onFoot = mode === 'onfoot';
      const target = onFoot ? walker.pos : bike.pos;
      const yaw = onFoot ? walker.yaw : bike.yaw;
      const gy = onFoot ? walker.groundY : bike.groundY;
      const dist = onFoot ? 4.2 : 5.6;
      const height = onFoot ? 1.9 : 2.3;
      const fx = Math.sin(yaw), fz = Math.cos(yaw);
      const desired = new THREE.Vector3(target.x - fx * dist, gy + height, target.z - fz * dist);
      if (snapCam) { camPos.copy(desired); snapCam = false; }
      else camPos.lerp(desired, 1 - Math.exp(-6 * dt));
      camera.position.copy(camPos);
      camera.lookAt(target.x + fx * 1.2, gy + 1.1, target.z + fz * 1.2);
      const fovT = 60 + (mode === 'riding' ? clamp01(bike.speedKmh / 60) * 10 : 0);
      camera.fov += (fovT - camera.fov) * (1 - Math.exp(-4 * dt));
      camera.updateProjectionMatrix();

      sun.position.set(target.x + 30, 50, target.z + 20);
      sun.target.position.set(target.x, 0, target.z);
      sun.target.updateMatrixWorld();

      audio.update(clamp01(bike.speedKmh / 60), mode === 'riding' ? input.throttle : 0, bike.mounted, bike.fuel > 0);

      // HUD
      ui.hud.setSpeed(Math.round(bike.speedKmh));
      ui.hud.setFuel(bike.fuel / bike.fuelCapacity);
      ui.hud.setDamage(bike.damage / 100);
      ui.hud.setInteract(mode === 'riding' ? 'GET OFF' : 'RIDE');
      let hint = bike.zoneHint || ui.flashMessage();
      if (!hint) {
        if (onFoot) {
          hint = walker.pos.distanceTo(bike.pos) <= 2.6
            ? 'Press E or RIDE to get on the scooter'
            : 'Walk to your scooter (LEFT/RIGHT turn, GAS walks)';
        } else if (bike.fuel <= 0) {
          hint = 'Out of fuel! Pause > Respawn, then refuel at Fuel Point';
        } else {
          hint = 'Explore the district - Fuel Point refuels, Shuu Garage repairs';
        }
      }
      ui.hud.setHint(hint);
    }

    // Signals animate even on the start screen.
    const t = now / 1000;
    for (const s of world.signals) {
      const tt = (t + s.offset) % 18;
      s.glows.green.visible = tt < 8;
      s.glows.yellow.visible = tt >= 8 && tt < 10;
      s.glows.red.visible = tt >= 10;
    }

    renderer.render(scene, camera);
  }
  requestAnimationFrame(frame);
}
