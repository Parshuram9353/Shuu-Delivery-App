import * as THREE from 'three';
import { MeshBuilder, meshFrom, makeMaterial, mulberry32 } from './geom.js';

// ---- District layout (identical to Unity CityLayout) ----
export const BLOCK = 84, ROAD = 14, SIDE = 3.5, GRID = 3, CELL = 98, EXTENT = 308;
export const blockCenter = (row, col) => [14 + col * CELL + BLOCK / 2, 14 + row * CELL + BLOCK / 2];
export const blockRect = (row, col) => {
  const [cx, cz] = blockCenter(row, col);
  return { x0: cx - BLOCK / 2, x1: cx + BLOCK / 2, z0: cz - BLOCK / 2, z1: cz + BLOCK / 2 };
};

const D2R = Math.PI / 180;
const V = (x, y, z) => new THREE.Vector3(x, y, z);

function yawOffset(x, z, yawDeg, lx, ly, lz) {
  const c = Math.cos(yawDeg * D2R), s = Math.sin(yawDeg * D2R);
  return [x + lx * c + lz * s, ly, z - lx * s + lz * c];
}

function makeSignMesh(text, w, h, color, bg) {
  const canvas = document.createElement('canvas');
  canvas.width = 512; canvas.height = Math.max(64, Math.round(512 * (h / w)));
  const ctx = canvas.getContext('2d');
  if (bg) { ctx.fillStyle = bg; ctx.fillRect(0, 0, canvas.width, canvas.height); }
  ctx.fillStyle = color;
  ctx.font = `bold ${Math.floor(canvas.height * 0.55)}px Arial, sans-serif`;
  ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
  ctx.fillText(text, canvas.width / 2, canvas.height / 2, canvas.width * 0.94);
  const tex = new THREE.CanvasTexture(canvas);
  tex.colorSpace = THREE.SRGBColorSpace;
  tex.anisotropy = 4;
  const mesh = new THREE.Mesh(
    new THREE.PlaneGeometry(w, h),
    new THREE.MeshBasicMaterial({ map: tex, transparent: true })
  );
  return mesh;
}

export function buildCity(scene) {
  const B = new MeshBuilder();
  const colliders = [];
  const zones = [];
  const signals = [];
  const restaurants = [];
  const houses = [];
  const rng = mulberry32(42);

  const addCollider = (x, z, w, d, yaw = 0) => {
    const rot = Math.abs(Math.round(yaw / 90)) % 2 === 1;
    const hw = (rot ? d : w) / 2, hd = (rot ? w : d) / 2;
    colliders.push({ x0: x - hw, x1: x + hw, z0: z - hd, z1: z + hd });
  };
  const place = (x, z, yaw) => B.setTransform(x, 0, z, yaw);
  const sign = (text, x, z, yaw, lx, ly, lz, w, h, color, bg) => {
    const m = makeSignMesh(text, w, h, color, bg);
    const [wx, wy, wz] = yawOffset(x, z, yaw, lx, ly, lz);
    m.position.set(wx, wy, wz);
    m.rotation.y = yaw * D2R;
    scene.add(m);
  };

  // ---------- helpers ported from PropFactory ----------
  const windowAt = (px, py, pz, yaw) => {
    B.box(V(px, py, pz), [1.3, 1.5, 0.06], 'WindowFrame', [0, yaw, 0]);
    const [ox, , oz] = yawOffset(0, 0, yaw, 0, 0, 0.02);
    B.box(V(px + ox, py, pz + oz), [1.05, 1.25, 0.06], 'WindowGlass', [0, yaw, 0]);
  };
  const windows = (w, d, floors, fh, front, back, sides) => {
    for (let f = 0; f < floors; f++) {
      const y = f * fh + fh * 0.55;
      const count = Math.max(1, Math.floor(w / 3.2));
      for (let i = 0; i < count; i++) {
        const x = -w / 2 + (i + 0.5) * (w / count);
        if (front) windowAt(x, y, d / 2 + 0.03, 0);
        if (back) windowAt(x, y, -d / 2 - 0.03, 180);
      }
      if (sides) { windowAt(w / 2 + 0.03, y, 0, 90); windowAt(-w / 2 - 0.03, y, 0, -90); }
    }
  };

  const house = (w, d, floors, wall, sloped, tank) => {
    const h = floors * 3;
    B.box(V(0, h / 2, 0), [w, h, d], wall);
    windows(w, d, floors, 3, true, true, true);
    B.box(V(0, 1.1, d / 2 + 0.04), [1.0, 2.2, 0.08], 'DoorWood');
    B.box(V(0, 2.5, d / 2 + 0.35), [1.7, 0.08, 0.75], 'AwningRed', [12, 0, 0]);
    B.box(V(0, 0.08, d / 2 + 0.45), [1.6, 0.16, 0.9], 'ConcreteGray');
    if (sloped) {
      B.prism(V(0, h, 0), w + 0.5, d + 0.5, 1.6, 'BrickRed');
    } else {
      B.box(V(0, h + 0.08, 0), [w + 0.3, 0.16, d + 0.3], 'RoofSlab');
      B.box(V(0, h + 0.35, d / 2), [w + 0.3, 0.4, 0.15], 'Parapet');
      B.box(V(0, h + 0.35, -d / 2), [w + 0.3, 0.4, 0.15], 'Parapet');
      B.box(V(w / 2, h + 0.35, 0), [0.15, 0.4, d], 'Parapet');
      B.box(V(-w / 2, h + 0.35, 0), [0.15, 0.4, d], 'Parapet');
      if (tank) {
        B.cylinder(V(w * 0.25, h + 0.55, -d * 0.2), 0.5, 0.5, 0.8, 10, 'PlasticDark');
        B.cylinder(V(w * 0.25, h + 0.98, -d * 0.2), 0.52, 0.52, 0.06, 10, 'SeatBlack');
      }
      B.box(V(-w * 0.28, h + 0.35, d * 0.22), [0.7, 0.5, 0.35], 'MetalSilver');
    }
  };

  const apartment = (w, d, floors, wall) => {
    const h = floors * 3;
    B.box(V(0, h / 2, 0), [w, h, d], wall);
    windows(w, d, floors, 3, false, true, true);
    for (let f = 0; f < floors; f++) {
      const y = f * 3 + 0.1;
      for (const bx of [-w * 0.25, w * 0.25]) {
        const z = d / 2 + 0.6;
        B.box(V(bx, y, z), [3, 0.15, 1.2], 'RoofSlab');
        B.box(V(bx, y + 0.9, z + 0.55), [3, 0.08, 0.06], 'MetalPole');
        for (let b = -1; b <= 1; b++) B.box(V(bx + b * 1.2, y + 0.45, z + 0.55), [0.06, 0.9, 0.06], 'MetalPole');
        B.box(V(bx, y + 1.4, d / 2 + 0.03), [1.6, 2.0, 0.06], 'WindowGlass');
      }
    }
    B.box(V(0, 1.2, d / 2 + 0.04), [1.6, 2.4, 0.08], 'DoorDark');
    B.box(V(0, 2.7, d / 2 + 0.5), [2.6, 0.1, 1.0], 'AwningGreen');
    B.box(V(0, h + 0.08, 0), [w + 0.3, 0.16, d + 0.3], 'RoofSlab');
    B.box(V(-w * 0.25, h + 0.6, -d * 0.2), [1.1, 0.9, 1.1], 'PlasticDark');
    B.box(V(w * 0.25, h + 0.6, -d * 0.2), [1.1, 0.9, 1.1], 'PlasticDark');
    B.box(V(0, h + 1.1, d * 0.2), [3, 2.2, 3], wall);
    B.box(V(0, h - 0.8, d / 2 + 0.12), [7, 1.0, 0.2], 'SignBlue');
  };

  const shop = (wall, signColor, awn) => {
    const w = 5, d = 8;
    B.box(V(0, 4.5, 0), [w, 9, d], wall);
    windows(w, d, 2, 3, false, true, false);
    windowAt(-1.2, 5.4, d / 2 + 0.03, 0); windowAt(1.2, 5.4, d / 2 + 0.03, 0);
    windowAt(-1.2, 8.0, d / 2 + 0.03, 0); windowAt(1.2, 8.0, d / 2 + 0.03, 0);
    B.box(V(0, 1.4, d / 2 + 0.03), [3.6, 2.4, 0.08], 'GlassDark');
    B.box(V(1.5, 1.1, d / 2 + 0.06), [0.9, 2.2, 0.08], 'DoorWood');
    B.box(V(0, 3.1, d / 2 + 0.13), [4.6, 0.9, 0.26], signColor);
    for (let i = 0; i < 5; i++) {
      B.box(V(-2.2 + i * 1.1, 2.55, d / 2 + 0.7), [1.05, 0.06, 1.4], i % 2 === 0 ? awn : 'AwningWhite', [15, 0, 0]);
    }
  };

  const temple = () => {
    B.box(V(0, 2, 0), [6, 4, 6], 'TempleCream');
    B.box(V(0, 1.1, 3.04), [1.4, 2.2, 0.1], 'DoorWood');
    let y = 4, size = 5;
    for (let i = 0; i < 4; i++) {
      B.box(V(0, y + 0.8, 0), [size, 1.6, size], i % 2 === 0 ? 'TempleCream' : 'TempleGold');
      B.box(V(0, y + 0.8, size / 2 + 0.02), [size * 0.4, 0.9, 0.06], 'ShrineRed');
      y += 1.6; size -= 0.9;
    }
    B.sphere(V(0, y + 0.3, 0), 0.5, 5, 8, 'TempleGold');
    B.cylinder(V(0, y + 1.1, 0), 0.03, 0.03, 1.4, 6, 'MetalPole');
    B.quad(V(0.35, y + 1.5, 0), V(0, 0, 1), V(0, 1, 0), 0.7, 0.4, 'FlagSaffron', true);
    for (let i = 0; i < 3; i++) B.box(V(0, 0.1 + i * 0.18, 3.6 + i * 0.4), [3 - i * 0.4, 0.2, 0.5], 'ConcreteGray');
  };

  const petrol = () => {
    B.box(V(0, 5, 0), [14, 0.4, 10], 'CanopyWhite');
    B.box(V(0, 4.7, 5), [14, 0.5, 0.2], 'CanopyRed');
    B.box(V(0, 4.7, -5), [14, 0.5, 0.2], 'CanopyRed');
    for (const [px, pz] of [[-6, -4], [6, -4], [-6, 4], [6, 4]]) B.box(V(px, 2.5, pz), [0.35, 5, 0.35], 'MetalPole');
    for (const px of [-2.5, 2.5]) {
      B.box(V(px, 0.9, 0), [0.6, 1.8, 0.45], 'PumpRed');
      B.box(V(px, 1.5, 0.24), [0.4, 0.35, 0.03], 'PumpWhite');
      B.cylinder(V(px + 0.35, 1.0, 0), 0.03, 0.03, 0.7, 6, 'SeatBlack');
      B.box(V(px, 0.05, 0), [1.2, 0.1, 1.2], 'ConcreteGray');
    }
    B.cylinder(V(-7.5, 2.5, 5.5), 0.1, 0.1, 5, 8, 'MetalPole');
    B.box(V(-7.5, 4.6, 5.5), [2.6, 1.6, 0.25], 'SignGreen');
    B.box(V(0, 1.5, -8), [6, 3, 4], 'CanopyWhite');
    B.box(V(0, 1.2, -5.96), [3, 2, 0.08], 'GlassDark');
    B.box(V(0, 3.15, -8), [6.4, 0.3, 4.4], 'CanopyRed');
  };

  const garage = () => {
    B.box(V(0, 2.5, 0), [14, 5, 10], 'WallMustard');
    B.box(V(0, 1.9, 5.0), [6, 3.8, 0.6], 'DoorDark');
    B.box(V(0, 3.4, 5.32), [6, 1.0, 0.12], 'MetalSilver');
    B.box(V(-5, 1.1, 5.04), [1.2, 2.2, 0.1], 'DoorWood');
    B.box(V(0, 4.5, 5.15), [9, 1.1, 0.3], 'SignOrange');
    B.box(V(0, 5.1, 0), [14.4, 0.2, 10.4], 'RoofSlab');
    B.cylinder(V(4, 5.6, -2), 0.5, 0.5, 0.8, 10, 'PlasticDark');
    B.box(V(5.5, 1.0, 5.6), [2.4, 0.9, 0.6], 'BenchWood');
    B.box(V(5.5, 2.2, 5.1), [2.4, 1.4, 0.1], 'MetalPole');
  };

  const auto = () => {
    B.box(V(0, 0.65, 0), [1.2, 0.7, 2.2], 'AutoGreen');
    B.box(V(0, 1.75, -0.1), [1.25, 0.12, 1.9], 'AutoYellow');
    B.box(V(0, 1.3, -0.6), [1.2, 0.8, 0.9], 'AutoBlack');
    B.box(V(0, 1.0, 1.0), [1.1, 0.6, 0.3], 'AutoYellow');
    B.quad(V(0, 1.35, 0.95), V(0, 0.3, 1), V(0, 1, 0), 1.0, 0.6, 'GlassDark', true);
    B.box(V(0, 0.95, 1.16), [0.2, 0.15, 0.05], 'Headlight');
    B.cylinder(V(0, 0.3, 0.95), 0.3, 0.3, 0.1, 10, 'TireDark', [0, 0, 90]);
    B.cylinder(V(-0.6, 0.3, -0.7), 0.3, 0.3, 0.1, 10, 'TireDark', [0, 0, 90]);
    B.cylinder(V(0.6, 0.3, -0.7), 0.3, 0.3, 0.1, 10, 'TireDark', [0, 0, 90]);
  };

  const car = (color) => {
    B.box(V(0, 0.55, 0), [1.7, 0.55, 3.9], color);
    B.box(V(0, 1.05, -0.2), [1.55, 0.5, 2.0], color);
    B.quad(V(0, 1.05, 0.85), V(0, 0.35, 1), V(0, 1, 0), 1.4, 0.55, 'GlassDark', true);
    B.quad(V(0, 1.05, -1.25), V(0, 0.35, -1), V(0, 1, 0), 1.4, 0.55, 'GlassDark', true);
    B.box(V(-0.78, 1.05, -0.2), [0.02, 0.4, 1.8], 'GlassDark');
    B.box(V(0.78, 1.05, -0.2), [0.02, 0.4, 1.8], 'GlassDark');
    for (const [px, pz] of [[-0.8, 1.25], [0.8, 1.25], [-0.8, -1.25], [0.8, -1.25]])
      B.cylinder(V(px, 0.32, pz), 0.32, 0.32, 0.18, 10, 'TireDark', [0, 0, 90]);
    B.box(V(-0.55, 0.6, 1.96), [0.3, 0.15, 0.05], 'Headlight');
    B.box(V(0.55, 0.6, 1.96), [0.3, 0.15, 0.05], 'Headlight');
    B.box(V(-0.55, 0.6, -1.96), [0.3, 0.15, 0.05], 'Taillight');
    B.box(V(0.55, 0.6, -1.96), [0.3, 0.15, 0.05], 'Taillight');
  };

  const bus = () => {
    B.box(V(0, 1.6, 0), [2.4, 2.6, 9], 'BusBlue');
    B.box(V(0, 1.0, 0), [2.42, 0.4, 9.02], 'BusWhite');
    B.box(V(-1.21, 2.2, 0), [0.02, 0.9, 8], 'GlassDark');
    B.box(V(1.21, 2.2, 0), [0.02, 0.9, 8], 'GlassDark');
    B.quad(V(0, 2.2, 4.51), V(0, 0, 1), V(0, 1, 0), 2.0, 1.0, 'GlassDark', true);
    B.box(V(0, 2.9, 4.4), [2.0, 0.4, 0.1], 'SignYellow');
    for (const z of [3, -1.5, -3]) {
      B.cylinder(V(-1.1, 0.45, z), 0.45, 0.45, 0.25, 10, 'TireDark', [0, 0, 90]);
      B.cylinder(V(1.1, 0.45, z), 0.45, 0.45, 0.25, 10, 'TireDark', [0, 0, 90]);
    }
  };

  const scooterProp = (color) => {
    B.box(V(0, 0.3, 0.1), [0.42, 0.06, 0.55], color);
    B.box(V(0, 0.55, 0.62), [0.4, 0.55, 0.1], color, [-12, 0, 0]);
    B.box(V(0, 0.5, -0.45), [0.36, 0.3, 0.62], color);
    B.box(V(0, 0.74, -0.28), [0.32, 0.1, 0.55], 'SeatBlack');
    B.cylinder(V(0, 1.0, 0.5), 0.03, 0.03, 0.5, 6, 'MetalSilver', [0, 0, 90]);
    B.cylinder(V(0, 0.28, 0.66), 0.28, 0.28, 0.1, 10, 'TireDark', [0, 0, 90]);
    B.cylinder(V(0, 0.28, -0.66), 0.28, 0.28, 0.1, 10, 'TireDark', [0, 0, 90]);
  };

  const treeA = () => {
    B.cylinder(V(0, 0.8, 0), 0.16, 0.22, 1.6, 7, 'TreeTrunk');
    B.sphere(V(0, 2.3, 0), 1.3, 5, 7, 'LeafA');
    B.sphere(V(0.7, 2.0, 0.3), 0.9, 4, 6, 'LeafB');
    B.sphere(V(-0.6, 2.1, -0.4), 0.85, 4, 6, 'LeafA');
  };
  const treeB = () => {
    B.cylinder(V(0, 0.7, 0), 0.14, 0.2, 1.4, 7, 'TreeTrunk');
    B.cylinder(V(0, 2.2, 0), 0.05, 1.4, 2.6, 7, 'LeafB');
    B.cylinder(V(0, 3.6, 0), 0.03, 0.9, 1.6, 7, 'LeafA');
  };
  const streetlight = () => {
    B.cylinder(V(0, 3, 0), 0.08, 0.11, 6, 8, 'MetalPole');
    B.box(V(0, 5.9, 0.6), [0.08, 0.08, 1.3], 'MetalPole');
    B.box(V(0, 5.82, 1.2), [0.5, 0.12, 0.28], 'LampGlow');
  };
  const bench = () => {
    B.box(V(0, 0.45, 0), [1.8, 0.08, 0.5], 'BenchWood');
    B.box(V(0, 0.75, -0.22), [1.8, 0.5, 0.07], 'BenchWood', [-10, 0, 0]);
    B.box(V(-0.75, 0.22, 0), [0.08, 0.45, 0.45], 'BenchMetal');
    B.box(V(0.75, 0.22, 0), [0.08, 0.45, 0.45], 'BenchMetal');
  };
  const bin = () => {
    B.cylinder(V(0, 0.4, 0), 0.28, 0.32, 0.8, 9, 'MetalDark');
    B.cylinder(V(0, 0.82, 0), 0.3, 0.3, 0.05, 9, 'SignGreen');
  };
  const fruitCart = () => {
    B.box(V(0, 0.8, 0), [1.5, 0.15, 1.0], 'CrateWood');
    B.box(V(0, 0.55, 0), [1.3, 0.4, 0.85], 'CrateWood');
    B.cylinder(V(-0.6, 0.3, 0.45), 0.3, 0.3, 0.08, 8, 'TireDark', [0, 0, 90]);
    B.cylinder(V(0.6, 0.3, 0.45), 0.3, 0.3, 0.08, 8, 'TireDark', [0, 0, 90]);
    B.box(V(-0.4, 0.95, 0), [0.5, 0.15, 0.7], 'FruitOrange');
    B.box(V(0.3, 0.95, 0), [0.5, 0.15, 0.7], 'FruitGreen');
    B.cylinder(V(0, 1.6, 0), 0.03, 0.03, 1.6, 6, 'MetalPole');
    B.pyramid(V(0, 2.3, 0), 2.0, 1.6, 0.5, 'UmbrellaRed');
  };
  const busStop = () => {
    B.box(V(0, 2.6, 0), [3.2, 0.12, 1.5], 'AwningGreen');
    B.box(V(-1.5, 1.3, -0.6), [0.1, 2.6, 0.1], 'MetalPole');
    B.box(V(1.5, 1.3, -0.6), [0.1, 2.6, 0.1], 'MetalPole');
    B.box(V(0, 1.5, -0.7), [3.0, 1.8, 0.05], 'GlassDark');
    B.box(V(0, 0.5, -0.3), [2.6, 0.08, 0.4], 'BenchWood');
    B.box(V(1.8, 2.9, 0), [0.7, 0.5, 0.08], 'SignBlue');
  };
  const hedge = (w) => B.box(V(0, 0.5, 0), [w, 1, 0.8], 'Hedge');
  const speedBreaker = (w) => {
    const n = Math.ceil(w / 0.8);
    for (let i = 0; i < n; i++) B.box(V(-w / 2 + 0.4 + i * 0.8, 0.05, 0), [0.78, 0.1, 0.45], i % 2 === 0 ? 'RoadLineYellow' : 'SeatBlack');
  };
  const manhole = () => B.cylinder(V(0, 0.015, 0), 0.4, 0.4, 0.03, 10, 'MetalDark');
  const utilityBox = () => {
    B.box(V(0, 0.6, 0), [0.8, 1.2, 0.5], 'MetalPole');
    B.quad(V(0, 0.8, 0.26), V(0, 0, 1), V(0, 1, 0), 0.5, 0.4, 'SignYellow');
  };
  const fountain = () => {
    B.cylinder(V(0, 0.25, 0), 2.6, 2.8, 0.5, 12, 'PathStone');
    B.cylinder(V(0, 0.48, 0), 2.4, 2.4, 0.06, 12, 'WaterBlue');
    B.cylinder(V(0, 0.9, 0), 0.25, 0.35, 1.0, 8, 'PathStone');
    B.cylinder(V(0, 1.45, 0), 0.8, 0.6, 0.2, 10, 'PathStone');
    B.cylinder(V(0, 1.56, 0), 0.7, 0.7, 0.04, 10, 'WaterBlue');
  };
  const gazebo = () => {
    B.box(V(0, 0.1, 0), [4, 0.2, 4], 'PathStone');
    for (const [px, pz] of [[-1.7, -1.7], [1.7, -1.7], [-1.7, 1.7], [1.7, 1.7]]) B.box(V(px, 1.4, pz), [0.2, 2.6, 0.2], 'BenchWood');
    B.pyramid(V(0, 2.7, 0), 4.6, 4.6, 1.4, 'AwningRed');
  };
  const construction = () => {
    for (let ix = 0; ix < 3; ix++) for (let iz = 0; iz < 2; iz++) B.box(V(-6 + ix * 6, 4.5, -3 + iz * 6), [0.4, 9, 0.4], 'SkeletonSteel');
    for (let f = 0; f < 3; f++) B.box(V(0, 3 + f * 3, 0), [13, 0.25, 7], 'ConcreteGray');
    B.box(V(8, 6, 0), [0.5, 12, 0.5], 'SignYellow');
    B.box(V(4, 12, 0), [12, 0.4, 0.4], 'SignYellow');
  };
  const warehouse = (w, d) => {
    B.box(V(0, 3, 0), [w, 6, d], 'WallBlue');
    B.box(V(0, 2.2, d / 2 + 0.04), [5, 4.4, 0.1], 'MetalSilver');
    B.prism(V(0, 6, 0), w + 0.4, d + 0.4, 1.4, 'RoofSlab');
  };
  const billboard = () => {
    B.cylinder(V(-2.5, 2.5, 0), 0.12, 0.14, 5, 8, 'MetalPole');
    B.cylinder(V(2.5, 2.5, 0), 0.12, 0.14, 5, 8, 'MetalPole');
    B.box(V(0, 5.5, 0), [6.4, 3.2, 0.2], 'MetalDark');
    B.box(V(0, 5.5, 0.11), [6.0, 2.8, 0.02], 'BillboardWhite');
  };

  const trafficLight = (x, z, yaw, offset) => {
    place(x, z, yaw);
    B.cylinder(V(0, 2.25, 0), 0.09, 0.12, 4.5, 8, 'MetalPole');
    B.box(V(0, 4.4, 0.7), [0.08, 0.08, 1.5], 'MetalPole');
    B.box(V(0, 3.9, 1.4), [0.35, 1.0, 0.3], 'SignalBody');
    B.cylinder(V(0, 4.2, 1.56), 0.11, 0.11, 0.04, 10, 'SignalRed', [90, 0, 0]);
    B.cylinder(V(0, 3.9, 1.56), 0.11, 0.11, 0.04, 10, 'SignalYellow', [90, 0, 0]);
    B.cylinder(V(0, 3.6, 1.56), 0.11, 0.11, 0.04, 10, 'SignalGreen', [90, 0, 0]);
    B.clearTransform();
    addCollider(x, z, 0.3, 0.3, yaw);
    const glows = {};
    for (const [name, ly, mat] of [['red', 4.2, 'SignalRed'], ['yellow', 3.9, 'SignalYellow'], ['green', 3.6, 'SignalGreen']]) {
      const g = new THREE.Mesh(new THREE.SphereGeometry(0.14, 6, 4), makeMaterial(mat));
      const [wx, wy, wz] = yawOffset(x, z, yaw, 0, ly, 1.6);
      g.position.set(wx, wy, wz);
      g.visible = false;
      scene.add(g);
      glows[name] = g;
    }
    signals.push({ glows, offset });
  };

  // ---------- ground, roads, sidewalks ----------
  const c = EXTENT / 2;
  B.box(V(c, -0.1, c), [EXTENT + 570, 0.2, EXTENT + 570], 'Ground');

  for (let iz = 0; iz <= GRID; iz++) {
    const z = iz * CELL + ROAD / 2;
    B.box(V(c, 0.01, z), [EXTENT, 0.02, ROAD], 'Asphalt');
    B.box(V(c, 0.03, z - ROAD / 2 + 0.6), [EXTENT, 0.02, 0.18], 'RoadLineWhite');
    B.box(V(c, 0.03, z + ROAD / 2 - 0.6), [EXTENT, 0.02, 0.18], 'RoadLineWhite');
    for (let x = 3; x < EXTENT - 3; x += 6) {
      let near = false;
      for (let ix = 0; ix <= GRID; ix++) if (Math.abs(x - (ix * CELL + ROAD / 2)) < 10) near = true;
      if (!near) B.box(V(x, 0.03, z), [3, 0.02, 0.2], 'RoadLineYellow');
    }
  }
  for (let ix = 0; ix <= GRID; ix++) {
    const x = ix * CELL + ROAD / 2;
    for (let iz = 0; iz < GRID; iz++) {
      const z0 = iz * CELL + ROAD;
      B.box(V(x, 0.01, z0 + BLOCK / 2), [ROAD, 0.02, BLOCK], 'Asphalt');
      B.box(V(x - ROAD / 2 + 0.6, 0.03, z0 + BLOCK / 2), [0.18, 0.02, BLOCK], 'RoadLineWhite');
      B.box(V(x + ROAD / 2 - 0.6, 0.03, z0 + BLOCK / 2), [0.18, 0.02, BLOCK], 'RoadLineWhite');
      for (let z = z0 + 3; z < z0 + BLOCK - 3; z += 6) B.box(V(x, 0.03, z), [0.2, 0.02, 3], 'RoadLineYellow');
    }
  }
  for (let ix = 0; ix <= GRID; ix++) {
    for (let iz = 0; iz <= GRID; iz++) {
      const jx = ix * CELL + ROAD / 2, jz = iz * CELL + ROAD / 2;
      for (let s = -3; s <= 3; s++) {
        B.box(V(jx + s * 1.7, 0.03, jz + 8.6), [0.7, 0.02, 3], 'RoadLineWhite');
        B.box(V(jx + s * 1.7, 0.03, jz - 8.6), [0.7, 0.02, 3], 'RoadLineWhite');
        B.box(V(jx + 8.6, 0.03, jz + s * 1.7), [3, 0.02, 0.7], 'RoadLineWhite');
        B.box(V(jx - 8.6, 0.03, jz + s * 1.7), [3, 0.02, 0.7], 'RoadLineWhite');
      }
    }
  }
  for (let row = 0; row < GRID; row++) {
    for (let col = 0; col < GRID; col++) {
      const r = blockRect(row, col);
      const cx = (r.x0 + r.x1) / 2, cz = (r.z0 + r.z1) / 2;
      B.box(V(cx, 0.075, r.z1 - SIDE / 2), [BLOCK, 0.15, SIDE], 'Sidewalk');
      B.box(V(cx, 0.075, r.z0 + SIDE / 2), [BLOCK, 0.15, SIDE], 'Sidewalk');
      B.box(V(r.x1 - SIDE / 2, 0.075, cz), [SIDE, 0.15, BLOCK - SIDE * 2], 'Sidewalk');
      B.box(V(r.x0 + SIDE / 2, 0.075, cz), [SIDE, 0.15, BLOCK - SIDE * 2], 'Sidewalk');
    }
  }

  // ---------- blocks ----------
  const houseWalls = ['WallCream', 'WallPeach', 'WallTeal', 'WallMustard', 'WallPink', 'WallBlue', 'WallLavender'];
  const randomHouse = (x, z, yaw) => {
    const w = 8.5 + rng() * 2.5, d = 8 + rng() * 2;
    const floors = 1 + Math.floor(rng() * 2);
    const wall = houseWalls[Math.floor(rng() * houseWalls.length)];
    const sloped = rng() < 0.4, tank = rng() < 0.7;
    place(x, z, yaw); house(w, d, floors, wall, sloped, tank); B.clearTransform();
    addCollider(x, z, w, d, yaw);
    houses.push({ x, z });
  };

  // Residential A (0,0) & C (2,2)
  for (const [row, col, withConstruction] of [[0, 0, false], [2, 2, true]]) {
    const [cx, cz] = blockCenter(row, col);
    for (const x of [cx - 26, cx, cx + 26]) {
      randomHouse(x, cz - 29, 180);
      if (!(withConstruction && x > cx + 20)) randomHouse(x, cz + 29, 0);
    }
    if (withConstruction) { place(cx + 26, cz + 26, 0); construction(); B.clearTransform(); addCollider(cx + 26, cz + 26, 13, 7, 0); }
    for (let i = 0; i < 4; i++) {
      const x = cx - 30 + i * 20, z = cz + (i % 2 === 0 ? -8 : 8);
      place(x, z, 0); (rng() < 0.5 ? treeA : treeB)(); B.clearTransform();
      addCollider(x, z, 0.6, 0.6);
    }
  }

  // Commercial (0,1)
  {
    const [cx, cz] = blockCenter(0, 1);
    const shops = [
      ['Spice Garden', 'WallCream', 'SignGreen', 'AwningGreen'],
      ['Biryani House', 'WallPeach', 'SignRed', 'AwningRed'],
      ['Dosa Corner', 'WallMustard', 'SignYellow', 'AwningRed'],
      ['Sweet Mart', 'WallWhite', 'SignOrange', 'AwningGreen'],
    ];
    shops.forEach(([name, wall, sc, awn], i) => {
      const x = cx - 9 + i * 6, z = cz + 32;
      place(x, z, 0); shop(wall, sc, awn); B.clearTransform();
      addCollider(x, z, 5, 8, 0);
      sign(name, x, z, 0, 0, 3.1, 4.28, 4.2, 0.7, '#ffffff');
      if (i < 3) restaurants.push({ x, z, name });
    });
    place(cx, cz - 26, 0); warehouse(18, 12); B.clearTransform(); addCollider(cx, cz - 26, 18, 12);
    place(cx - 18, cz + 2, 90); car('CarWhite'); B.clearTransform(); addCollider(cx - 18, cz + 2, 1.8, 4, 90);
    place(cx - 8, cz + 2, 90); car('CarBlue'); B.clearTransform(); addCollider(cx - 8, cz + 2, 1.8, 4, 90);
    place(cx + 8, cz + 2, 90); auto(); B.clearTransform(); addCollider(cx + 8, cz + 2, 1.3, 2.4, 90);
    place(cx + 16, cz + 2, 90); scooterProp('ScooterRed'); B.clearTransform();
    place(cx - 6, cz + 38, 0); bench(); B.clearTransform();
    place(cx + 6, cz + 38, 0); bench(); B.clearTransform();
    place(cx + 30, cz + 38, 0); billboard(); B.clearTransform(); addCollider(cx + 30, cz + 38, 6.4, 0.4);
    sign('SHUU EATS', cx + 30, cz + 38, 0, 0, 6.1, 0.14, 5.6, 1.0, '#e66a1a');
    sign('Fast Delivery Across The City', cx + 30, cz + 38, 0, 0, 5.0, 0.14, 5.6, 0.6, '#26324a');
    place(cx + 20, cz + 38, 0); bin(); B.clearTransform();
  }

  // Petrol (0,2)
  {
    const [cx, cz] = blockCenter(0, 2);
    place(cx + 5, cz, -90); petrol(); B.clearTransform();
    addCollider(cx + 13, cz, 6, 4, -90); // shop block
    zones.push({ x0: cx + 1, x1: cx + 9, z0: cz - 6, z1: cz + 6, kind: 'fuel' });
    sign('FUEL POINT', cx + 5, cz, -90, -7.5, 4.85, 5.64, 2.4, 0.5, '#ffffff');
    sign('Petrol  96.5', cx + 5, cz, -90, -7.5, 4.35, 5.64, 2.4, 0.4, '#ffe666');
    place(cx - 22, cz + 24, 90); auto(); B.clearTransform(); addCollider(cx - 22, cz + 24, 1.3, 2.4, 90);
    place(cx - 24, cz - 20, 90); utilityBox(); B.clearTransform();
    place(cx + 26, cz + 30, 0); treeA(); B.clearTransform(); addCollider(cx + 26, cz + 30, 0.6, 0.6);
    place(cx + 26, cz - 30, 0); treeB(); B.clearTransform(); addCollider(cx + 26, cz - 30, 0.6, 0.6);
  }

  // Park (1,0)
  {
    const [cx, cz] = blockCenter(1, 0);
    B.box(V(cx, 0.16, cz), [70, 0.04, 3], 'PathStone');
    B.box(V(cx, 0.16, cz), [3, 0.04, 70], 'PathStone');
    place(cx, cz, 0); fountain(); B.clearTransform(); addCollider(cx, cz, 5.6, 5.6);
    place(cx + 20, cz + 18, 0); gazebo(); B.clearTransform(); addCollider(cx + 20, cz + 18, 4, 4);
    place(cx - 8, cz + 6, 90); bench(); B.clearTransform();
    place(cx + 8, cz - 6, -90); bench(); B.clearTransform();
    place(cx - 6, cz - 14, 0); bench(); B.clearTransform();
    for (let i = 0; i < 12; i++) {
      const x = cx - 32 + rng() * 64, z = cz - 32 + rng() * 64;
      if (Math.abs(x - cx) < 6 || Math.abs(z - cz) < 6) continue;
      place(x, z, rng() * 360); (rng() < 0.6 ? treeA : treeB)(); B.clearTransform();
      addCollider(x, z, 0.6, 0.6);
    }
    place(cx, cz - 38, 0); hedge(70); B.clearTransform(); addCollider(cx, cz - 38, 70, 0.8);
    place(cx, cz + 38, 0); hedge(70); B.clearTransform(); addCollider(cx, cz + 38, 70, 0.8);
    place(cx - 38, cz, 90); hedge(70); B.clearTransform(); addCollider(cx - 38, cz, 70, 0.8, 90);
    place(cx + 38, cz, 90); hedge(70); B.clearTransform(); addCollider(cx + 38, cz, 70, 0.8, 90);
    place(cx + 5, cz + 5, 0); bin(); B.clearTransform();
  }

  // Apartments (1,1)
  {
    const [cx, cz] = blockCenter(1, 1);
    const specs = [[cx - 19, cz + 24, 0, 'WallPeach', 'SUNRISE A', 5], [cx + 19, cz + 24, 0, 'WallTeal', 'SUNRISE B', 5], [cx, cz - 24, 180, 'WallCream', 'SUNRISE C', 4]];
    for (const [x, z, yaw, wall, name, floors] of specs) {
      place(x, z, yaw); apartment(16, 12, floors, wall); B.clearTransform();
      addCollider(x, z, 16, 12, yaw);
      sign(name, x, z, yaw, 0, floors * 3 - 0.8, 6.24, 6.6, 0.8, '#ffffff');
      houses.push({ x, z });
    }
    place(cx - 8, cz, 0); treeA(); B.clearTransform(); addCollider(cx - 8, cz, 0.6, 0.6);
    place(cx + 8, cz, 0); treeB(); B.clearTransform(); addCollider(cx + 8, cz, 0.6, 0.6);
    place(cx, cz + 5, 180); bench(); B.clearTransform();
    place(cx + 34, cz - 10, 90); car('CarRed'); B.clearTransform(); addCollider(cx + 34, cz - 10, 1.8, 4, 90);
    place(cx + 34, cz + 4, 90); car('CarGray'); B.clearTransform(); addCollider(cx + 34, cz + 4, 1.8, 4, 90);
    place(cx + 34, cz + 14, 90); scooterProp('ScooterTeal'); B.clearTransform();
  }

  // Garage (1,2)
  {
    const [cx, cz] = blockCenter(1, 2);
    place(cx + 8, cz, -90); garage(); B.clearTransform();
    addCollider(cx + 8, cz, 14, 10, -90);
    zones.push({ x0: cx - 3, x1: cx + 3, z0: cz - 3.5, z1: cz + 3.5, kind: 'repair' });
    sign('SHUU GARAGE', cx + 8, cz, -90, 0, 4.5, 5.32, 8.4, 0.9, '#ffffff');
    place(cx - 12, cz - 14, -90); scooterProp('ScooterRed'); B.clearTransform();
    place(cx - 12, cz - 8, -90); scooterProp('ScooterTeal'); B.clearTransform();
    place(cx - 12, cz + 12, -90); scooterProp('ScooterRed'); B.clearTransform();
    place(cx - 24, cz + 26, -90); billboard(); B.clearTransform(); addCollider(cx - 24, cz + 26, 6.4, 0.4, -90);
    sign('SHUU GARAGE', cx - 24, cz + 26, -90, 0, 6.1, 0.14, 5.6, 1.0, '#e66a1a');
    sign('Repairs And Upgrades', cx - 24, cz + 26, -90, 0, 5.0, 0.14, 5.6, 0.6, '#26324a');
    place(cx - 24, cz - 26, -90); utilityBox(); B.clearTransform();
    place(cx - 16, cz + 20, 0); bin(); B.clearTransform();
    place(cx + 26, cz + 30, 0); treeA(); B.clearTransform(); addCollider(cx + 26, cz + 30, 0.6, 0.6);
  }

  // Temple Street (2,0)
  {
    const [cx, cz] = blockCenter(2, 0);
    place(cx, cz + 16, 0); temple(); B.clearTransform(); addCollider(cx, cz + 16, 6, 6);
    randomHouse(cx - 26, cz - 27, 180);
    randomHouse(cx + 26, cz - 27, 180);
    randomHouse(cx - 26, cz + 27, 0);
    randomHouse(cx + 26, cz + 27, 0);
    place(cx - 12, cz + 16, 0); treeA(); B.clearTransform(); addCollider(cx - 12, cz + 16, 0.6, 0.6);
    place(cx + 12, cz + 16, 0); treeB(); B.clearTransform(); addCollider(cx + 12, cz + 16, 0.6, 0.6);
    place(cx + 14, cz - 34, 0); fruitCart(); B.clearTransform(); addCollider(cx + 14, cz - 34, 1.6, 1.1);
  }

  // Market (2,1)
  {
    const [cx, cz] = blockCenter(2, 1);
    const shops = [
      ['Kirana Store', 'WallTeal', 'SignBlue', 'AwningRed'],
      ['MedPlus', 'WallWhite', 'SignGreen', 'AwningGreen'],
      ['Electro World', 'WallBlue', 'SignBlue', 'AwningRed'],
      ['Chai Point', 'WallMustard', 'SignOrange', 'AwningGreen'],
    ];
    shops.forEach(([name, wall, sc, awn], i) => {
      const x = cx - 9 + i * 6, z = cz - 32;
      place(x, z, 180); shop(wall, sc, awn); B.clearTransform();
      addCollider(x, z, 5, 8, 180);
      sign(name, x, z, 180, 0, 3.1, 4.28, 4.2, 0.7, '#ffffff');
      if (name === 'Chai Point') restaurants.push({ x, z, name });
    });
    place(cx + 18, cz - 40, 180); busStop(); B.clearTransform(); addCollider(cx + 18, cz - 40, 3.2, 1.5, 180);
    sign('BUS STOP', cx + 18, cz - 40, 180, 1.8, 2.9, 0.05, 0.65, 0.4, '#ffffff');
    place(cx + 16, cz - 49, 90); bus(); B.clearTransform(); addCollider(cx + 16, cz - 49, 2.5, 9.2, 90);
    sign('401 MARKET', cx + 16, cz - 49, 90, 0, 2.9, 4.46, 1.9, 0.35, '#1a1a1a');
    place(cx - 16, cz - 40, 0); fruitCart(); B.clearTransform(); addCollider(cx - 16, cz - 40, 1.6, 1.1);
    randomHouse(cx - 16, cz + 28, 0);
    randomHouse(cx + 16, cz + 28, 0);
    place(cx, cz + 10, 0); treeB(); B.clearTransform(); addCollider(cx, cz + 10, 0.6, 0.6);
  }

  // ---------- street furniture ----------
  for (let iz = 0; iz <= GRID; iz++) {
    const z = iz * CELL + ROAD / 2;
    let side = 0;
    for (let x = 25; x < EXTENT - 10; x += 45) {
      const south = side % 2 === 0;
      const lz = z + (south ? -8.3 : 8.3);
      place(x, lz, south ? 0 : 180); streetlight(); B.clearTransform();
      addCollider(x, lz, 0.3, 0.3);
      side++;
    }
  }
  for (let ix = 0; ix <= GRID; ix++) {
    const x = ix * CELL + ROAD / 2;
    let side = 0;
    for (let z = 40; z < EXTENT - 10; z += 45) {
      const west = side % 2 === 0;
      const lx = x + (west ? -8.3 : 8.3);
      place(lx, z, west ? 90 : -90); streetlight(); B.clearTransform();
      addCollider(lx, z, 0.3, 0.3);
      side++;
    }
  }
  for (let ix = 1; ix <= 2; ix++) {
    for (let iz = 1; iz <= 2; iz++) {
      const cx = ix * CELL + ROAD / 2, cz = iz * CELL + ROAD / 2;
      trafficLight(cx - 8.5, cz + 8.5, 180, 0);
      trafficLight(cx + 8.5, cz - 8.5, -90, 9);
    }
  }
  for (let row = 0; row < GRID; row++) {
    for (let col = 0; col < GRID; col++) {
      const r = blockRect(row, col);
      for (const f of [0.22, 0.78]) {
        const x = r.x0 + f * BLOCK;
        place(x, r.z0 + 1.8, 0); (rng() < 0.5 ? treeA : treeB)(); B.clearTransform();
        addCollider(x, r.z0 + 1.8, 0.6, 0.6);
        place(x, r.z1 - 1.8, 0); (rng() < 0.5 ? treeA : treeB)(); B.clearTransform();
        addCollider(x, r.z1 - 1.8, 0.6, 0.6);
      }
      if (rng() < 0.6) { place(r.x0 + 1.8, (r.z0 + r.z1) / 2, 0); bin(); B.clearTransform(); }
    }
  }
  for (let i = 0; i < 10; i++) {
    place(20 + rng() * (EXTENT - 40), 20 + rng() * (EXTENT - 40), 0); manhole(); B.clearTransform();
  }
  place(56, 105, 0); speedBreaker(12); B.clearTransform();
  place(203, 154, 90); speedBreaker(12); B.clearTransform();
  place(154, 203, 0); speedBreaker(12); B.clearTransform();
  place(113.8, 60, 90); utilityBox(); B.clearTransform();
  place(194.2, 240, -90); utilityBox(); B.clearTransform();

  // ---------- boundary & skyline ----------
  colliders.push({ x0: -3, x1: -1, z0: -2, z1: EXTENT + 2 });
  colliders.push({ x0: EXTENT + 1, x1: EXTENT + 3, z0: -2, z1: EXTENT + 2 });
  colliders.push({ x0: -2, x1: EXTENT + 2, z0: -3, z1: -1 });
  colliders.push({ x0: -2, x1: EXTENT + 2, z0: EXTENT + 1, z1: EXTENT + 3 });
  for (const m of [56, 154, 252]) {
    place(m, -0.5, 0); hedge(80); B.clearTransform();
    place(m, EXTENT + 0.5, 0); hedge(80); B.clearTransform();
    place(-0.5, m, 90); hedge(80); B.clearTransform();
    place(EXTENT + 0.5, m, 90); hedge(80); B.clearTransform();
  }
  const muted = ['WallBlue', 'ConcreteGray', 'Parapet', 'WallLavender', 'RoofSlab'];
  for (let i = 0; i < 36; i++) {
    const angle = (i * 2 * Math.PI) / 36 + rng() * 0.1;
    const radius = 200 + rng() * 70;
    const w = 12 + rng() * 14, h = 10 + rng() * 35, d = 12 + rng() * 14;
    const x = c + Math.cos(angle) * radius, z = c + Math.sin(angle) * radius;
    place(x, z, rng() * 360);
    B.box(V(0, h / 2 - 0.5, 0), [w, h, d], muted[Math.floor(rng() * muted.length)]);
    B.clearTransform();
  }

  // ---------- commit static city ----------
  const cityMesh = meshFrom(B, 'City');
  cityMesh.receiveShadow = true;
  scene.add(cityMesh);

  const groundHeight = (x, z) => {
    for (let row = 0; row < GRID; row++) {
      for (let col = 0; col < GRID; col++) {
        const r = blockRect(row, col);
        if (x >= r.x0 && x <= r.x1 && z >= r.z0 && z <= r.z1) {
          const edge = Math.min(x - r.x0, r.x1 - x, z - r.z0, r.z1 - z);
          return edge < SIDE ? 0.15 : 0;
        }
      }
    }
    return 0;
  };

  return {
    colliders, zones, signals, restaurants, houses, groundHeight,
    spawn: { x: 203, z: 144, yaw: 0 },
    cityMesh,
  };
}
