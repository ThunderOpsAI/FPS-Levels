import * as THREE from 'three';

// =============================================================================
// SHARED PROCEDURAL MATERIALS & GEOMETRY CACHE (zero GC / minimal GPU buffers)
// =============================================================================

interface SharedPropMaterials {
  rubber: THREE.MeshStandardMaterial;
  alloyRim: THREE.MeshStandardMaterial;
  chrome: THREE.MeshStandardMaterial;
  darkSteel: THREE.MeshStandardMaterial;
  gunmetal: THREE.MeshStandardMaterial;
  glassTinted: THREE.MeshStandardMaterial;
  glassWrecked: THREE.MeshStandardMaterial;
  headlightGlow: THREE.MeshStandardMaterial;
  taillightGlow: THREE.MeshStandardMaterial;
  amberGlow: THREE.MeshStandardMaterial;
  taxiSignGlow: THREE.MeshStandardMaterial;
  navGreenGlow: THREE.MeshStandardMaterial;
  navRedGlow: THREE.MeshStandardMaterial;
  emberGlow: THREE.MeshStandardMaterial;
  charredMetal: THREE.MeshStandardMaterial;
  oliveArmor: THREE.MeshStandardMaterial;
  oliveCanvas: THREE.MeshStandardMaterial;
  desertTanArmor: THREE.MeshStandardMaterial;
  desertCanvas: THREE.MeshStandardMaterial;
  arcticArmor: THREE.MeshStandardMaterial;
  arcticCanvas: THREE.MeshStandardMaterial;
  snowCap: THREE.MeshStandardMaterial;
  woodPlank: THREE.MeshStandardMaterial;
  jerrycanRed: THREE.MeshStandardMaterial;
  hazardYellow: THREE.MeshStandardMaterial;
  terracotta: THREE.MeshStandardMaterial;
  brass: THREE.MeshStandardMaterial;
  trashBag: THREE.MeshStandardMaterial;
  rust: THREE.MeshStandardMaterial;
  aluminum: THREE.MeshStandardMaterial;
  hydrantRed: THREE.MeshStandardMaterial;
  reflectiveYellow: THREE.MeshStandardMaterial;
  boxTruckWhite: THREE.MeshStandardMaterial;
  boxTruckBlue: THREE.MeshStandardMaterial;
  concreteDark: THREE.MeshStandardMaterial;
  bladeCyanGlow: THREE.MeshStandardMaterial;
  bladeRedGlow: THREE.MeshStandardMaterial;
  bladeAmberGlow: THREE.MeshStandardMaterial;
  shatteredGlass: THREE.MeshStandardMaterial;
}

let cachedMats: SharedPropMaterials | null = null;
const signMatCache = new Map<string, THREE.MeshStandardMaterial>();

function getSignMaterial(opts: {
  key: string;
  lines: string[];
  bg: string;
  border: string;
  textColor: string;
  accent?: string;
  emissive?: number;
  emissiveIntensity?: number;
  width?: number;
  height?: number;
  vertical?: boolean;
}): THREE.MeshStandardMaterial {
  const existing = signMatCache.get(opts.key);
  if (existing) return existing;

  const w = opts.width ?? (opts.vertical ? 128 : 512);
  const h = opts.height ?? (opts.vertical ? 512 : 160);
  const canvas = document.createElement('canvas');
  canvas.width = w;
  canvas.height = h;
  const ctx = canvas.getContext('2d')!;

  ctx.fillStyle = opts.bg;
  ctx.fillRect(0, 0, w, h);

  // Subtle metallic/weathered border
  ctx.strokeStyle = opts.border;
  ctx.lineWidth = Math.max(6, Math.round(Math.min(w, h) * 0.06));
  ctx.strokeRect(ctx.lineWidth / 2, ctx.lineWidth / 2, w - ctx.lineWidth, h - ctx.lineWidth);

  if (opts.accent) {
    ctx.fillStyle = opts.accent;
    if (opts.vertical) {
      ctx.fillRect(10, 14, w - 20, 14);
      ctx.fillRect(10, h - 28, w - 20, 14);
    } else {
      ctx.fillRect(14, h - 22, w - 28, 10);
    }
  }

  ctx.fillStyle = opts.textColor;
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';

  if (opts.vertical) {
    const chars = opts.lines[0].split('');
    const fontSize = Math.floor(Math.min(w * 0.62, (h - 70) / Math.max(1, chars.length)));
    ctx.font = `900 ${fontSize}px system-ui, -apple-system, sans-serif`;
    const step = (h - 74) / Math.max(1, chars.length);
    chars.forEach((ch, idx) => {
      ctx.fillText(ch, w / 2, 42 + step * (idx + 0.5));
    });
  } else {
    const lineCount = opts.lines.length;
    const baseSize = Math.floor(Math.min(h / (lineCount + 0.7), w / 10));
    opts.lines.forEach((line, idx) => {
      const fs = idx === 0 ? Math.round(baseSize * 1.05) : Math.round(baseSize * 0.72);
      ctx.font = `800 ${fs}px system-ui, -apple-system, sans-serif`;
      const y = (h / (lineCount + 1)) * (idx + 1);
      ctx.fillText(line, w / 2, y);
    });
  }

  const tex = new THREE.CanvasTexture(canvas);
  tex.colorSpace = THREE.SRGBColorSpace;
  tex.anisotropy = 4;
  tex.needsUpdate = true;

  const mat = new THREE.MeshStandardMaterial({
    map: tex,
    roughness: 0.42,
    metalness: 0.18,
    emissive: opts.emissive !== undefined ? new THREE.Color(opts.emissive) : new THREE.Color(0x000000),
    emissiveMap: opts.emissive !== undefined ? tex : null,
    emissiveIntensity: opts.emissiveIntensity ?? 0,
  });
  signMatCache.set(opts.key, mat);
  return mat;
}

function getSharedMats(): SharedPropMaterials {
  if (cachedMats) return cachedMats;
  cachedMats = {
    rubber: new THREE.MeshStandardMaterial({ color: 0x16181c, roughness: 0.9, metalness: 0.06 }),
    alloyRim: new THREE.MeshStandardMaterial({ color: 0x9aa4b2, roughness: 0.28, metalness: 0.85 }),
    chrome: new THREE.MeshStandardMaterial({ color: 0xd4dce6, roughness: 0.16, metalness: 0.94 }),
    darkSteel: new THREE.MeshStandardMaterial({ color: 0x262c34, roughness: 0.48, metalness: 0.72 }),
    gunmetal: new THREE.MeshStandardMaterial({ color: 0x363f4a, roughness: 0.42, metalness: 0.78 }),
    glassTinted: new THREE.MeshStandardMaterial({ color: 0x102030, roughness: 0.12, metalness: 0.88 }),
    glassWrecked: new THREE.MeshStandardMaterial({ color: 0x1a1918, roughness: 0.65, metalness: 0.32 }),
    headlightGlow: new THREE.MeshStandardMaterial({
      color: 0xfefce8,
      emissive: 0xfef08a,
      emissiveIntensity: 1.65,
      roughness: 0.15,
    }),
    taillightGlow: new THREE.MeshStandardMaterial({
      color: 0x991b1b,
      emissive: 0xdc2626,
      emissiveIntensity: 1.35,
      roughness: 0.2,
    }),
    amberGlow: new THREE.MeshStandardMaterial({
      color: 0xf59e0b,
      emissive: 0xd97706,
      emissiveIntensity: 1.45,
      roughness: 0.2,
    }),
    taxiSignGlow: new THREE.MeshStandardMaterial({
      color: 0xfef08a,
      emissive: 0xfacc15,
      emissiveIntensity: 1.85,
      roughness: 0.25,
    }),
    navGreenGlow: new THREE.MeshStandardMaterial({
      color: 0x4ade80,
      emissive: 0x16a34a,
      emissiveIntensity: 2.0,
      roughness: 0.15,
    }),
    navRedGlow: new THREE.MeshStandardMaterial({
      color: 0xf87171,
      emissive: 0xdc2626,
      emissiveIntensity: 2.0,
      roughness: 0.15,
    }),
    emberGlow: new THREE.MeshStandardMaterial({
      color: 0xf97316,
      emissive: 0xea580c,
      emissiveIntensity: 2.4,
      roughness: 0.35,
    }),
    charredMetal: new THREE.MeshStandardMaterial({ color: 0x2a2623, roughness: 0.88, metalness: 0.34 }),
    oliveArmor: new THREE.MeshStandardMaterial({ color: 0x46513d, roughness: 0.66, metalness: 0.3 }),
    oliveCanvas: new THREE.MeshStandardMaterial({ color: 0x565c47, roughness: 0.92, metalness: 0.04 }),
    desertTanArmor: new THREE.MeshStandardMaterial({ color: 0x9c8662, roughness: 0.68, metalness: 0.28 }),
    desertCanvas: new THREE.MeshStandardMaterial({ color: 0xb69c72, roughness: 0.92, metalness: 0.03 }),
    arcticArmor: new THREE.MeshStandardMaterial({ color: 0x586875, roughness: 0.62, metalness: 0.38 }),
    arcticCanvas: new THREE.MeshStandardMaterial({ color: 0x7a8a96, roughness: 0.9, metalness: 0.05 }),
    snowCap: new THREE.MeshStandardMaterial({ color: 0xe6eff8, roughness: 0.88, metalness: 0.04 }),
    woodPlank: new THREE.MeshStandardMaterial({ color: 0x6e4e32, roughness: 0.88, metalness: 0.04 }),
    jerrycanRed: new THREE.MeshStandardMaterial({ color: 0x8f2424, roughness: 0.56, metalness: 0.32 }),
    hazardYellow: new THREE.MeshStandardMaterial({ color: 0xd99416, roughness: 0.48, metalness: 0.35 }),
    terracotta: new THREE.MeshStandardMaterial({ color: 0x9c4a2b, roughness: 0.86, metalness: 0.04 }),
    brass: new THREE.MeshStandardMaterial({ color: 0xc29848, roughness: 0.32, metalness: 0.82 }),
    trashBag: new THREE.MeshStandardMaterial({ color: 0x1e2228, roughness: 0.45, metalness: 0.12 }),
    rust: new THREE.MeshStandardMaterial({ color: 0x5c3422, roughness: 0.86, metalness: 0.36 }),
    aluminum: new THREE.MeshStandardMaterial({ color: 0xb5bec9, roughness: 0.4, metalness: 0.65 }),
    hydrantRed: new THREE.MeshStandardMaterial({ color: 0x9f1d1d, roughness: 0.46, metalness: 0.42 }),
    reflectiveYellow: new THREE.MeshStandardMaterial({
      color: 0xfacc15,
      emissive: 0xca8a04,
      emissiveIntensity: 0.65,
      roughness: 0.3,
    }),
    boxTruckWhite: new THREE.MeshStandardMaterial({ color: 0xcbd2da, roughness: 0.54, metalness: 0.22 }),
    boxTruckBlue: new THREE.MeshStandardMaterial({ color: 0x264466, roughness: 0.48, metalness: 0.36 }),
    concreteDark: new THREE.MeshStandardMaterial({ color: 0x585e66, roughness: 0.9, metalness: 0.06 }),
    bladeCyanGlow: new THREE.MeshStandardMaterial({
      color: 0x67e8f9,
      emissive: 0x06b6d4,
      emissiveIntensity: 1.5,
      roughness: 0.22,
    }),
    bladeRedGlow: new THREE.MeshStandardMaterial({
      color: 0xfca5a5,
      emissive: 0xdc2626,
      emissiveIntensity: 1.5,
      roughness: 0.22,
    }),
    bladeAmberGlow: new THREE.MeshStandardMaterial({
      color: 0xfde68a,
      emissive: 0xd97706,
      emissiveIntensity: 1.5,
      roughness: 0.22,
    }),
    shatteredGlass: new THREE.MeshStandardMaterial({
      color: 0x8ea9bd,
      roughness: 0.22,
      metalness: 0.55,
      transparent: true,
      opacity: 0.52,
      side: THREE.DoubleSide,
    }),
  };
  return cachedMats;
}

// Cached procedural sculpted geometries so dozens of vehicles share GPU buffers
const geomCache = new Map<string, THREE.BufferGeometry>();

function getCachedGeom(key: string, builder: () => THREE.BufferGeometry): THREE.BufferGeometry {
  let g = geomCache.get(key);
  if (!g) {
    g = builder();
    geomCache.set(key, g);
  }
  return g;
}

// Helper: build a detailed multi-part wheel (tire + sidewall rim + lug hub)
function buildWheelAssembly(
  radius: number,
  width: number,
  military = false,
  wrecked = false,
): THREE.Group {
  const m = getSharedMats();
  const wg = new THREE.Group();

  const tireGeom = getCachedGeom(`tire_${radius}_${width}`, () => {
    const g = new THREE.CylinderGeometry(radius, radius, width, 16);
    g.rotateZ(Math.PI / 2);
    return g;
  });
  const tire = new THREE.Mesh(tireGeom, m.rubber);
  tire.castShadow = true;
  wg.add(tire);

  const rimR = radius * (military ? 0.54 : 0.62);
  const rimGeom = getCachedGeom(`rim_${rimR.toFixed(2)}_${width}`, () => {
    const g = new THREE.CylinderGeometry(rimR, rimR, width + 0.025, 12);
    g.rotateZ(Math.PI / 2);
    return g;
  });
  const rim = new THREE.Mesh(
    rimGeom,
    wrecked ? m.charredMetal : military ? m.darkSteel : m.alloyRim,
  );
  wg.add(rim);

  const hubR = rimR * 0.42;
  const hubGeom = getCachedGeom(`hub_${hubR.toFixed(2)}_${width}`, () => {
    const g = new THREE.CylinderGeometry(hubR, hubR, width + 0.055, 8);
    g.rotateZ(Math.PI / 2);
    return g;
  });
  const hub = new THREE.Mesh(hubGeom, military ? m.gunmetal : m.chrome);
  wg.add(hub);

  return wg;
}

// Helper: create a beveled ExtrudeGeometry from a 2D side silhouette (Z = length, Y = height, extruded along X)
function createSideExtrudedHull(
  points: [number, number][],
  width: number,
  bevelSize = 0.07,
  bevelThickness = 0.07,
): THREE.BufferGeometry {
  const shape = new THREE.Shape();
  shape.moveTo(points[0][0], points[0][1]);
  for (let i = 1; i < points.length; i++) {
    shape.lineTo(points[i][0], points[i][1]);
  }
  shape.closePath();

  const innerW = Math.max(0.1, width - bevelThickness * 2);
  const geom = new THREE.ExtrudeGeometry(shape, {
    depth: innerW,
    bevelEnabled: true,
    bevelSegments: 2,
    steps: 1,
    bevelSize,
    bevelThickness,
  });
  // ExtrudeGeometry puts 2D shape in XY and extrudes along +Z.
  // Rotate -PI/2 around Y so 2D X -> +Z (profile negative X = -Z front, positive X = +Z rear), 2D Y -> +Y, extrusion -> X centered at 0.
  geom.translate(0, 0, -innerW / 2);
  geom.rotateY(-Math.PI / 2);
  geom.computeVertexNormals();
  return geom;
}

// =============================================================================
// 1. DETAILED VEHICLES, ARMOR, AIRCRAFT & VESSELS
// =============================================================================

export function createDetailedCivilianCar(opts: {
  bodyMat: THREE.Material;
  variant: 'sedan' | 'suv' | 'taxi';
  wrecked?: boolean;
}): THREE.Group {
  const m = getSharedMats();
  const car = new THREE.Group();
  const wrecked = Boolean(opts.wrecked);
  const bodyMat = wrecked ? m.charredMetal : opts.bodyMat;
  const glassMat = wrecked ? m.glassWrecked : m.glassTinted;
  const isSuv = opts.variant === 'suv';

  // Body assembly group (tilts slightly toward damaged front-right hub when wrecked)
  const chassisGroup = new THREE.Group();
  if (wrecked) {
    chassisGroup.rotation.z = -0.055;
    chassisGroup.rotation.x = 0.03;
    chassisGroup.position.y = -0.06;
  }
  car.add(chassisGroup);

  // Sculpted side-profile chassis (front is -Z, rear is +Z)
  const hullKey = isSuv ? 'car_suv_hull' : 'car_sedan_hull';
  const hullGeom = getCachedGeom(hullKey, () => {
    const profile: [number, number][] = isSuv
      ? [
          [-2.15, 0.38],
          [-2.18, 0.82],
          [-2.02, 1.05],
          [-1.08, 1.14],
          [-0.68, 1.78],
          [1.68, 1.78],
          [1.98, 1.12],
          [2.12, 0.96],
          [2.12, 0.38],
        ]
      : [
          [-2.2, 0.36],
          [-2.22, 0.72],
          [-2.05, 0.94],
          [-0.98, 1.04],
          [-0.52, 1.56],
          [0.86, 1.56],
          [1.45, 1.04],
          [2.12, 0.96],
          [2.18, 0.42],
        ];
    return createSideExtrudedHull(profile, 1.94, 0.08, 0.08);
  });

  const hull = new THREE.Mesh(hullGeom, bodyMat);
  hull.castShadow = true;
  hull.receiveShadow = true;
  chassisGroup.add(hull);

  // Dark underbody rocker skirts, wheel-well fender arches & chassis floor
  const underbody = new THREE.Mesh(
    getCachedGeom('car_underbody', () => new THREE.BoxGeometry(1.78, 0.18, 4.15)),
    m.darkSteel,
  );
  underbody.position.set(0, 0.34, 0);
  chassisGroup.add(underbody);

  const archGeom = getCachedGeom('car_fender_arch', () => {
    const g = new THREE.TorusGeometry(0.47, 0.055, 6, 12, Math.PI);
    g.rotateY(Math.PI / 2);
    return g;
  });
  for (const wx of [-0.97, 0.97]) {
    for (const wz of [-1.34, 1.32]) {
      const arch = new THREE.Mesh(archGeom, m.darkSteel);
      arch.position.set(wx, isSuv ? 0.45 : 0.41, wz);
      chassisGroup.add(arch);
    }
  }

  // Molded front & rear bumpers + license plates (skewed/dangling when wrecked)
  const bumperGeom = getCachedGeom('car_bumper', () => new THREE.BoxGeometry(2.04, 0.24, 0.26));
  const frontBumper = new THREE.Mesh(bumperGeom, m.darkSteel);
  frontBumper.position.set(wrecked ? 0.06 : 0, wrecked ? 0.42 : 0.46, -2.18);
  if (wrecked) {
    frontBumper.rotation.z = -0.14;
    frontBumper.rotation.y = 0.08;
  }
  chassisGroup.add(frontBumper);

  const rearBumper = new THREE.Mesh(bumperGeom, m.darkSteel);
  rearBumper.position.set(wrecked ? -0.05 : 0, wrecked ? 0.42 : 0.48, 2.16);
  if (wrecked) {
    rearBumper.rotation.z = 0.12;
  }
  chassisGroup.add(rearBumper);

  const plateGeom = getCachedGeom('car_plate', () => new THREE.BoxGeometry(0.46, 0.13, 0.03));
  for (const pz of [-2.32, 2.3]) {
    const plate = new THREE.Mesh(plateGeom, wrecked ? m.rust : m.aluminum);
    plate.position.set(0, 0.49, pz);
    chassisGroup.add(plate);
  }

  // Multi-slat radiator grille + chrome/charred emblem bar
  const grille = new THREE.Mesh(
    getCachedGeom('car_grille', () => new THREE.BoxGeometry(0.98, 0.25, 0.08)),
    m.darkSteel,
  );
  grille.position.set(0, 0.72, -2.23);
  chassisGroup.add(grille);

  for (const gy of [0.66, 0.72, 0.78]) {
    const slat = new THREE.Mesh(
      getCachedGeom('car_grille_bar', () => new THREE.BoxGeometry(0.92, 0.025, 0.1)),
      wrecked ? m.rust : m.chrome,
    );
    slat.position.set(0, gy, -2.24);
    chassisGroup.add(slat);
  }

  // Dual recessed headlight bezels + glowing lamps + amber turn indicators & rear taillights
  const headGeom = getCachedGeom('car_headlight', () => new THREE.BoxGeometry(0.36, 0.16, 0.08));
  const amberGeom = getCachedGeom('car_turnind', () => new THREE.BoxGeometry(0.11, 0.14, 0.08));
  for (const sx of [-0.68, 0.68]) {
    const hl = new THREE.Mesh(headGeom, wrecked ? m.glassWrecked : m.headlightGlow);
    hl.position.set(sx, 0.75, -2.21);
    chassisGroup.add(hl);

    if (!wrecked) {
      const ind = new THREE.Mesh(amberGeom, m.amberGlow);
      ind.position.set(sx * 1.24, 0.75, -2.18);
      chassisGroup.add(ind);
    }

    const tl = new THREE.Mesh(headGeom, wrecked ? m.glassWrecked : m.taillightGlow);
    tl.position.set(sx, 0.78, 2.17);
    chassisGroup.add(tl);
  }

  // Windshield, cabin glass, or shattered hollow interior when wrecked
  const wsGeom = getCachedGeom(
    isSuv ? 'car_suv_ws' : 'car_sedan_ws',
    () => new THREE.BoxGeometry(1.66, isSuv ? 0.68 : 0.62, 0.08),
  );
  if (!wrecked) {
    const frontWs = new THREE.Mesh(wsGeom, glassMat);
    frontWs.position.set(0, isSuv ? 1.44 : 1.29, isSuv ? -0.89 : -0.76);
    frontWs.rotation.x = isSuv ? 0.56 : 0.68;
    chassisGroup.add(frontWs);

    // Dual windshield wiper blades
    for (const wx of [-0.36, 0.32]) {
      const wiper = new THREE.Mesh(
        getCachedGeom('car_wiper', () => new THREE.BoxGeometry(0.52, 0.03, 0.03)),
        m.rubber,
      );
      wiper.position.set(wx, isSuv ? 1.19 : 1.07, isSuv ? -1.08 : -0.96);
      wiper.rotation.z = 0.14;
      chassisGroup.add(wiper);
    }

    const rearWs = new THREE.Mesh(wsGeom, glassMat);
    rearWs.position.set(0, isSuv ? 1.44 : 1.29, isSuv ? 1.84 : 1.16);
    rearWs.rotation.x = isSuv ? -0.42 : -0.72;
    chassisGroup.add(rearWs);

    const sideWinGeom = getCachedGeom(
      isSuv ? 'car_suv_sw' : 'car_sedan_sw',
      () => new THREE.BoxGeometry(1.86, isSuv ? 0.52 : 0.44, isSuv ? 2.28 : 1.56),
    );
    const sideWin = new THREE.Mesh(sideWinGeom, glassMat);
    sideWin.position.set(0, isSuv ? 1.44 : 1.3, isSuv ? 0.5 : 0.18);
    chassisGroup.add(sideWin);
  } else {
    // Hollow blown-out dark cabin interior with charred dashboard, steering wheel & twin seats
    const cabinVoid = new THREE.Mesh(
      getCachedGeom('car_wreck_void', () => new THREE.BoxGeometry(1.86, 0.46, 1.56)),
      m.rubber,
    );
    cabinVoid.position.set(0, isSuv ? 1.42 : 1.28, 0.18);
    chassisGroup.add(cabinVoid);

    // Jagged shattered glass shards clinging to upper windshield corners
    for (const sx of [-0.62, 0.64]) {
      const shard = new THREE.Mesh(
        getCachedGeom('car_glass_shard', () => new THREE.ConeGeometry(0.24, 0.34, 3)),
        m.shatteredGlass,
      );
      shard.position.set(sx, isSuv ? 1.55 : 1.38, isSuv ? -0.82 : -0.7);
      shard.rotation.set(0.65, 0, sx > 0 ? -0.45 : 0.45);
      chassisGroup.add(shard);
    }

    // Visible charred steering wheel & front seat headrests inside open cabin
    const steering = new THREE.Mesh(
      getCachedGeom('car_wreck_steer', () => new THREE.TorusGeometry(0.17, 0.025, 6, 10)),
      m.darkSteel,
    );
    steering.position.set(-0.42, isSuv ? 1.28 : 1.16, -0.42);
    steering.rotation.x = 0.45;
    chassisGroup.add(steering);

    for (const sx of [-0.42, 0.42]) {
      const seatBack = new THREE.Mesh(
        getCachedGeom('car_wreck_seat', () => new THREE.BoxGeometry(0.46, 0.48, 0.12)),
        m.charredMetal,
      );
      seatBack.position.set(sx, isSuv ? 1.34 : 1.22, 0.08);
      seatBack.rotation.x = -0.18;
      chassisGroup.add(seatBack);
    }

    // Partially ajar crumpled driver's door (stays within collider footprint)
    const ajarDoor = new THREE.Mesh(
      getCachedGeom('car_ajar_door', () => new THREE.BoxGeometry(0.1, 0.72, 1.02)),
      m.rust,
    );
    ajarDoor.position.set(-1.08, 0.86, -0.18);
    ajarDoor.rotation.y = -0.34;
    ajarDoor.castShadow = true;
    chassisGroup.add(ajarDoor);
  }

  // B-pillar divider, door handles & wing mirrors
  const pillarGeom = getCachedGeom('car_pillar', () => new THREE.BoxGeometry(1.88, 0.48, 0.11));
  const bPillar = new THREE.Mesh(pillarGeom, m.darkSteel);
  bPillar.position.set(0, isSuv ? 1.44 : 1.3, 0.14);
  chassisGroup.add(bPillar);

  const handleGeom = getCachedGeom('car_handle', () => new THREE.BoxGeometry(0.06, 0.05, 0.16));
  for (const sx of [-0.98, 0.98]) {
    for (const hz of [-0.15, 0.65]) {
      const handle = new THREE.Mesh(handleGeom, wrecked ? m.charredMetal : m.chrome);
      handle.position.set(sx, isSuv ? 1.06 : 0.96, hz);
      chassisGroup.add(handle);
    }
  }

  const mirrorGeom = getCachedGeom('car_mirror', () => new THREE.BoxGeometry(0.24, 0.12, 0.14));
  for (const sx of [-1.05, 1.05]) {
    if (wrecked && sx > 0) continue; // Sheared off passenger mirror on wrecked car
    const mirror = new THREE.Mesh(mirrorGeom, bodyMat);
    mirror.position.set(sx, isSuv ? 1.18 : 1.08, isSuv ? -0.68 : -0.58);
    chassisGroup.add(mirror);
  }

  // Variant roof details: SUV roof rails + crossbars + rear spare tire, or Taxi checkered trim + roof sign
  if (isSuv) {
    const railGeom = getCachedGeom('suv_rail', () => new THREE.BoxGeometry(0.07, 0.08, 2.05));
    for (const sx of [-0.68, 0.68]) {
      const rail = new THREE.Mesh(railGeom, m.darkSteel);
      rail.position.set(sx, 1.88, 0.48);
      chassisGroup.add(rail);
    }
    for (const cz of [-0.25, 1.15]) {
      const bar = new THREE.Mesh(
        getCachedGeom('suv_xbar', () => new THREE.BoxGeometry(1.42, 0.05, 0.07)),
        m.darkSteel,
      );
      bar.position.set(0, 1.9, cz);
      chassisGroup.add(bar);
    }
    const rearSpare = buildWheelAssembly(0.36, 0.22, true, wrecked);
    rearSpare.rotation.y = Math.PI / 2;
    rearSpare.position.set(0, 1.08, 2.24);
    chassisGroup.add(rearSpare);
  } else if (opts.variant === 'taxi') {
    const signBase = new THREE.Mesh(
      getCachedGeom('taxi_base', () => new THREE.BoxGeometry(0.66, 0.08, 0.24)),
      m.darkSteel,
    );
    signBase.position.set(0, 1.64, 0.1);
    if (wrecked) signBase.rotation.z = 0.22;
    chassisGroup.add(signBase);
    const signGlow = new THREE.Mesh(
      getCachedGeom('taxi_sign', () => new THREE.BoxGeometry(0.58, 0.18, 0.18)),
      wrecked ? m.charredMetal : m.taxiSignGlow,
    );
    signGlow.position.set(0, 1.74, 0.1);
    if (wrecked) signGlow.rotation.z = 0.22;
    chassisGroup.add(signGlow);

    // Taxi side accent stripe
    for (const sx of [-0.98, 0.98]) {
      const stripe = new THREE.Mesh(
        getCachedGeom('taxi_stripe', () => new THREE.BoxGeometry(0.03, 0.08, 3.2)),
        wrecked ? m.charredMetal : m.darkSteel,
      );
      stripe.position.set(sx, 0.78, 0.0);
      chassisGroup.add(stripe);
    }
  } else if (!wrecked) {
    // Sedans get subtle rear roof radio stub antenna
    const ant = new THREE.Mesh(
      getCachedGeom('car_ant', () => new THREE.CylinderGeometry(0.012, 0.02, 0.42, 5)),
      m.darkSteel,
    );
    ant.position.set(0, 1.76, 0.72);
    ant.rotation.x = -0.32;
    chassisGroup.add(ant);
  }

  // Exhaust tailpipe (dangling crooked when wrecked)
  const exhaust = new THREE.Mesh(
    getCachedGeom('car_exhaust', () => {
      const g = new THREE.CylinderGeometry(0.05, 0.05, 0.48, 8);
      g.rotateX(Math.PI / 2);
      return g;
    }),
    wrecked ? m.rust : m.gunmetal,
  );
  exhaust.position.set(-0.62, wrecked ? 0.24 : 0.33, 2.24);
  if (wrecked) {
    exhaust.rotation.x = 0.32;
    exhaust.rotation.y = -0.25;
  }
  chassisGroup.add(exhaust);

  // 4 detailed wheels (wrecked car has front-right blown wheel exposing steel brake rotor + detached tire nearby!)
  const wheelR = isSuv ? 0.44 : 0.39;
  for (const wx of [-0.94, 0.94]) {
    for (const wz of [-1.34, 1.32]) {
      if (wrecked && wz < 0 && wx > 0) {
        // Exposed steel brake rotor disc + bent suspension knuckle
        const rotor = new THREE.Mesh(
          getCachedGeom('car_rotor', () => new THREE.CylinderGeometry(0.22, 0.22, 0.08, 12).rotateZ(Math.PI / 2)),
          m.rust,
        );
        rotor.position.set(wx - 0.06, 0.28, wz);
        car.add(rotor);

        // Blown-off tire resting flat on the asphalt next to the car
        const looseTire = buildWheelAssembly(wheelR, 0.28, false, true);
        looseTire.rotation.z = Math.PI / 2;
        looseTire.position.set(1.26, 0.14, -0.58);
        car.add(looseTire);
        continue;
      }
      const wheel = buildWheelAssembly(wheelR, 0.28, false, wrecked);
      wheel.position.set(wx, wheelR, wz);
      if (wrecked && wz < 0 && wx < 0) {
        wheel.rotation.y = 0.28; // Turned steering knuckle on remaining front wheel
      }
      car.add(wheel);
    }
  }

  // High-detail wrecked engine bay: buckled open hood, exposed cast engine block, finned radiator, embers & debris
  if (wrecked) {
    const poppedHood = new THREE.Mesh(
      getCachedGeom('car_popped_hood', () => new THREE.BoxGeometry(1.66, 0.08, 1.18)),
      m.charredMetal,
    );
    poppedHood.position.set(0.04, 1.38, -1.36);
    poppedHood.rotation.x = 0.56;
    poppedHood.rotation.z = 0.11;
    poppedHood.castShadow = true;
    chassisGroup.add(poppedHood);

    // Rusty bent hood prop / creased heat shield
    const rustPatch = new THREE.Mesh(
      getCachedGeom('car_hood_rust', () => new THREE.BoxGeometry(1.15, 0.09, 0.65)),
      m.rust,
    );
    rustPatch.position.set(-0.08, 1.38, -1.4);
    rustPatch.rotation.x = 0.56;
    rustPatch.rotation.z = 0.11;
    chassisGroup.add(rustPatch);

    // Exposed engine block + valve covers + finned radiator core inside open bay
    const engBlock = new THREE.Mesh(
      getCachedGeom('car_eng_block', () => new THREE.BoxGeometry(0.76, 0.42, 0.72)),
      m.gunmetal,
    );
    engBlock.position.set(0, 0.96, -1.52);
    chassisGroup.add(engBlock);

    const radCore = new THREE.Mesh(
      getCachedGeom('car_rad_core', () => new THREE.BoxGeometry(1.18, 0.38, 0.12)),
      m.rust,
    );
    radCore.position.set(0, 0.92, -2.02);
    chassisGroup.add(radCore);

    const embers = new THREE.Mesh(
      getCachedGeom('car_embers', () => new THREE.BoxGeometry(0.95, 0.18, 0.78)),
      m.emberGlow,
    );
    embers.position.set(0, 1.06, -1.56);
    chassisGroup.add(embers);

    // Scattered charred sheet-metal debris shards on the pavement beside rockers
    for (const [dx, dz, ry] of [[-1.12, -1.65, 0.4], [1.14, 1.55, 1.1], [-0.95, 1.95, -0.6]]) {
      const shard = new THREE.Mesh(
        getCachedGeom('car_debris_chunk', () => new THREE.BoxGeometry(0.36, 0.05, 0.24)),
        m.charredMetal,
      );
      shard.position.set(dx, 0.04, dz);
      shard.rotation.y = ry;
      car.add(shard);
    }
  }

  return car;
}

export function createDetailedMilitaryTruck(opts: {
  theme: 'urban' | 'arctic' | 'desert';
  wrecked?: boolean;
}): THREE.Group {
  const m = getSharedMats();
  const truck = new THREE.Group();
  const wrecked = Boolean(opts.wrecked);
  const armorMat = wrecked
    ? m.charredMetal
    : opts.theme === 'arctic'
      ? m.arcticArmor
      : opts.theme === 'desert'
        ? m.desertTanArmor
        : m.oliveArmor;
  const canvasMat = wrecked
    ? m.charredMetal
    : opts.theme === 'arctic'
      ? m.arcticCanvas
      : opts.theme === 'desert'
        ? m.desertCanvas
        : m.oliveCanvas;
  const glassMat = wrecked ? m.glassWrecked : m.glassTinted;

  // Heavy steel ladder chassis frame rails + crossmembers + differential hubs
  for (const sx of [-0.58, 0.58]) {
    const rail = new THREE.Mesh(
      getCachedGeom('trk_rail', () => new THREE.BoxGeometry(0.18, 0.26, 6.95)),
      m.darkSteel,
    );
    rail.position.set(sx, 0.82, -0.15);
    truck.add(rail);
  }

  // Side saddle fuel tanks, battery stowage locker & mounted red jerrycans between axles
  for (const sx of [-1.18, 1.18]) {
    const fuelTank = new THREE.Mesh(
      getCachedGeom('trk_fueltank', () => {
        const g = new THREE.CylinderGeometry(0.28, 0.28, 1.35, 10);
        g.rotateX(Math.PI / 2);
        return g;
      }),
      m.gunmetal,
    );
    fuelTank.position.set(sx, 0.82, -0.78);
    truck.add(fuelTank);

    // Stepped cab entry running board
    const step = new THREE.Mesh(
      getCachedGeom('trk_step', () => new THREE.BoxGeometry(0.32, 0.08, 0.92)),
      m.darkSteel,
    );
    step.position.set(sx * 1.06, 0.88, -1.86);
    truck.add(step);
  }
  const jerrycan = new THREE.Mesh(
    getCachedGeom('trk_jerrycan', () => new THREE.BoxGeometry(0.22, 0.44, 0.34)),
    wrecked ? m.rust : m.jerrycanRed,
  );
  jerrycan.position.set(-1.26, 1.14, -1.08);
  truck.add(jerrycan);

  // Heavy front steel bumper + recovery winch drum + red tow shackles + armored bullbar brush guard
  const frontBumper = new THREE.Mesh(
    getCachedGeom('trk_bumper', () => new THREE.BoxGeometry(2.68, 0.36, 0.34)),
    m.darkSteel,
  );
  frontBumper.position.set(0, 0.96, -3.72);
  if (wrecked) frontBumper.rotation.z = -0.09;
  truck.add(frontBumper);

  const winchDrum = new THREE.Mesh(
    getCachedGeom('trk_winch', () => new THREE.CylinderGeometry(0.16, 0.16, 0.56, 10).rotateZ(Math.PI / 2)),
    m.gunmetal,
  );
  winchDrum.position.set(0, 1.04, -3.82);
  truck.add(winchDrum);

  for (const sx of [-0.72, 0.72]) {
    const shackle = new THREE.Mesh(
      getCachedGeom('trk_shackle', () => new THREE.TorusGeometry(0.085, 0.028, 6, 10)),
      wrecked ? m.rust : m.jerrycanRed,
    );
    shackle.position.set(sx, 0.92, -3.92);
    truck.add(shackle);
  }

  const bullBarTop = new THREE.Mesh(
    getCachedGeom('trk_bulltop', () => new THREE.BoxGeometry(2.35, 0.08, 0.08)),
    m.darkSteel,
  );
  bullBarTop.position.set(0, 1.56, -3.86);
  truck.add(bullBarTop);
  for (const sx of [-0.9, -0.35, 0.35, 0.9]) {
    const strut = new THREE.Mesh(
      getCachedGeom('trk_bullstrut', () => new THREE.BoxGeometry(0.08, 0.62, 0.08)),
      m.darkSteel,
    );
    strut.position.set(sx, 1.28, -3.84);
    truck.add(strut);
  }

  // Sculpted armored engine nose + cab silhouette (front is -Z)
  const cabGeom = getCachedGeom('trk_cab_profile', () =>
    createSideExtrudedHull(
      [
        [-3.62, 1.02],
        [-3.62, 1.72],
        [-3.45, 1.88],
        [-2.52, 1.94],
        [-2.38, 2.72],
        [-1.32, 2.72],
        [-1.32, 1.02],
      ],
      2.46,
      0.06,
      0.06,
    ),
  );
  const cab = new THREE.Mesh(cabGeom, armorMat);
  cab.castShadow = true;
  cab.receiveShadow = true;
  truck.add(cab);

  // Multi-bar louvered front radiator grille + caged twin headlights
  const radGrille = new THREE.Mesh(
    getCachedGeom('trk_radgrille', () => new THREE.BoxGeometry(1.42, 0.64, 0.1)),
    m.darkSteel,
  );
  radGrille.position.set(0, 1.44, -3.65);
  truck.add(radGrille);

  for (let i = 0; i < 4; i++) {
    const bar = new THREE.Mesh(
      getCachedGeom('trk_radslat', () => new THREE.BoxGeometry(1.34, 0.045, 0.13)),
      wrecked ? m.rust : m.gunmetal,
    );
    bar.position.set(0, 1.22 + i * 0.145, -3.66);
    truck.add(bar);
  }

  for (const sx of [-0.94, 0.94]) {
    const hl = new THREE.Mesh(
      getCachedGeom('trk_hl', () => new THREE.CylinderGeometry(0.14, 0.14, 0.1, 10).rotateX(Math.PI / 2)),
      wrecked ? m.glassWrecked : m.headlightGlow,
    );
    hl.position.set(sx, 1.38, -3.65);
    truck.add(hl);
  }

  // Split armored windshield + wipers + brow visor + 3 glowing roof clearance marker lights
  for (const sx of [-0.52, 0.52]) {
    const pane = new THREE.Mesh(
      getCachedGeom('trk_wspane', () => new THREE.BoxGeometry(0.92, 0.56, 0.08)),
      glassMat,
    );
    pane.position.set(sx, 2.34, -2.47);
    pane.rotation.x = 0.18;
    truck.add(pane);

    const wiper = new THREE.Mesh(
      getCachedGeom('trk_wiper', () => new THREE.BoxGeometry(0.46, 0.035, 0.04)),
      m.rubber,
    );
    wiper.position.set(sx, 2.15, -2.54);
    wiper.rotation.z = 0.22;
    truck.add(wiper);
  }

  const browVisor = new THREE.Mesh(
    getCachedGeom('trk_visor', () => new THREE.BoxGeometry(2.42, 0.08, 0.34)),
    m.darkSteel,
  );
  browVisor.position.set(0, 2.7, -2.54);
  browVisor.rotation.x = 0.25;
  truck.add(browVisor);

  if (!wrecked) {
    for (const mx of [-0.45, 0, 0.45]) {
      const marker = new THREE.Mesh(
        getCachedGeom('trk_marker', () => new THREE.BoxGeometry(0.12, 0.07, 0.08)),
        m.amberGlow,
      );
      marker.position.set(mx, 2.76, -2.35);
      truck.add(marker);
    }
  }

  const sideWin = new THREE.Mesh(
    getCachedGeom('trk_sidewin', () => new THREE.BoxGeometry(2.5, 0.52, 0.78)),
    glassMat,
  );
  sideWin.position.set(0, 2.32, -1.86);
  truck.add(sideWin);

  // Articulated wing mirror frames + dual vertical exhaust stacks with heat shields + whip antenna
  for (const sx of [-1.44, 1.44]) {
    const mirArm = new THREE.Mesh(
      getCachedGeom('trk_mirarm', () => new THREE.BoxGeometry(0.32, 0.045, 0.045)),
      m.darkSteel,
    );
    mirArm.position.set(sx * 0.9, 2.42, -2.26);
    truck.add(mirArm);

    const mir = new THREE.Mesh(
      getCachedGeom('trk_mirror', () => new THREE.BoxGeometry(0.12, 0.38, 0.18)),
      m.darkSteel,
    );
    mir.position.set(sx, 2.28, -2.26);
    truck.add(mir);
  }
  for (const sx of [-1.22, 1.22]) {
    const exhaustStack = new THREE.Mesh(
      getCachedGeom('trk_stack', () => new THREE.CylinderGeometry(0.075, 0.085, 2.25, 8)),
      wrecked ? m.rust : m.gunmetal,
    );
    exhaustStack.position.set(sx, 2.24, -1.24);
    truck.add(exhaustStack);

    const heatShield = new THREE.Mesh(
      getCachedGeom('trk_shield', () => new THREE.CylinderGeometry(0.11, 0.11, 1.15, 8)),
      m.darkSteel,
    );
    heatShield.position.set(sx, 1.92, -1.24);
    truck.add(heatShield);
  }

  const antenna = new THREE.Mesh(
    getCachedGeom('trk_antenna', () => new THREE.CylinderGeometry(0.015, 0.025, 2.2, 5)),
    m.darkSteel,
  );
  antenna.position.set(-1.12, 3.6, -1.42);
  truck.add(antenna);

  // Spare tire tucked between cab and cargo bed
  const spare = buildWheelAssembly(0.48, 0.34, true, wrecked);
  spare.rotation.y = Math.PI / 2;
  spare.position.set(-0.5, 1.56, -1.1);
  truck.add(spare);

  // Cargo bed flatbed + armored side walls + wooden interior troop benches + strapped supply crates
  const bedBase = new THREE.Mesh(
    getCachedGeom('trk_bedbase', () => new THREE.BoxGeometry(2.74, 0.92, 4.65)),
    armorMat,
  );
  bedBase.position.set(0, 1.46, 1.24);
  bedBase.castShadow = true;
  bedBase.receiveShadow = true;
  truck.add(bedBase);

  // Interior troop benches & supply crates visible from the rear / through torn wrecked bows
  for (const bx of [-0.96, 0.96]) {
    const bench = new THREE.Mesh(
      getCachedGeom('trk_bench', () => new THREE.BoxGeometry(0.42, 0.09, 4.15)),
      wrecked ? m.charredMetal : m.woodPlank,
    );
    bench.position.set(bx, 2.02, 1.24);
    truck.add(bench);
  }
  const bedCrate1 = new THREE.Mesh(
    getCachedGeom('trk_bedcrate', () => new THREE.BoxGeometry(0.95, 0.72, 1.15)),
    wrecked ? m.charredMetal : m.woodPlank,
  );
  bedCrate1.position.set(-0.22, 2.26, 2.18);
  bedCrate1.rotation.y = wrecked ? 0.35 : 0.08;
  truck.add(bedCrate1);

  // Canopy bow hoop geometry (curved tubular steel rib)
  const bowGeom = getCachedGeom('trk_bow_hoop', () => {
    const g = new THREE.TorusGeometry(1.32, 0.055, 6, 16, Math.PI);
    return g;
  });

  if (!wrecked) {
    // Intact arched ribbed canvas troop-carrier canopy (slightly inset from rear so interior crates peek out)
    const canopyGeom = getCachedGeom('trk_canopy_arch', () => {
      const s = new THREE.Shape();
      s.moveTo(-1.32, 0);
      s.lineTo(-1.32, 0.82);
      s.quadraticCurveTo(-1.26, 1.36, -0.68, 1.42);
      s.lineTo(0.68, 1.42);
      s.quadraticCurveTo(1.26, 1.36, 1.32, 0.82);
      s.lineTo(1.32, 0);
      s.closePath();
      const g = new THREE.ExtrudeGeometry(s, {
        depth: 4.18,
        bevelEnabled: true,
        bevelSegments: 2,
        bevelSize: 0.04,
        bevelThickness: 0.04,
      });
      g.translate(0, 0, -2.09);
      g.computeVertexNormals();
      return g;
    });
    const canopy = new THREE.Mesh(canopyGeom, canvasMat);
    canopy.position.set(0, 1.88, 1.1);
    canopy.castShadow = true;
    canopy.receiveShadow = true;
    truck.add(canopy);

    // Rolled-up rear canvas flap above rear entry opening
    const rolledFlap = new THREE.Mesh(
      getCachedGeom('trk_rolledflap', () => new THREE.CylinderGeometry(0.16, 0.16, 2.45, 10).rotateZ(Math.PI / 2)),
      canvasMat,
    );
    rolledFlap.position.set(0, 3.16, 3.24);
    truck.add(rolledFlap);
  } else {
    // WRECKED TRANSPORT TRUCK: torn scorched front tarp + exposed bent skeletal steel roof hoops!
    const tornCanopyGeom = getCachedGeom('trk_canopy_torn', () => {
      const s = new THREE.Shape();
      s.moveTo(-1.32, 0);
      s.lineTo(-1.32, 0.78);
      s.quadraticCurveTo(-1.22, 1.28, -0.62, 1.32);
      s.lineTo(0.62, 1.32);
      s.quadraticCurveTo(1.22, 1.28, 1.32, 0.78);
      s.lineTo(1.32, 0);
      s.closePath();
      const g = new THREE.ExtrudeGeometry(s, {
        depth: 1.75,
        bevelEnabled: true,
        bevelSegments: 1,
        bevelSize: 0.03,
        bevelThickness: 0.03,
      });
      g.translate(0, 0, -0.875);
      g.computeVertexNormals();
      return g;
    });
    const tornTarp = new THREE.Mesh(tornCanopyGeom, m.charredMetal);
    tornTarp.position.set(0, 1.88, -0.05);
    tornTarp.rotation.z = 0.07;
    tornTarp.castShadow = true;
    truck.add(tornTarp);

    // 3 bare bent skeletal steel bow ribs exposed over the burnt rear cargo bed
    for (const [bz, bendZ, bendX] of [[1.05, 0.08, 0.06], [2.15, -0.14, -0.09], [3.2, 0.18, 0.12]]) {
      const bow = new THREE.Mesh(bowGeom, m.rust);
      bow.position.set(0, 1.98, bz);
      bow.rotation.z = bendZ;
      bow.rotation.x = bendX;
      truck.add(bow);
    }
  }

  // External structural canopy stake pockets & tie-down ribs along cargo sides
  for (const rz of [-0.65, 0.6, 1.85, 3.05]) {
    const rib = new THREE.Mesh(
      getCachedGeom('trk_rib', () => new THREE.BoxGeometry(2.78, 0.96, 0.09)),
      m.darkSteel,
    );
    rib.position.set(0, 1.48, rz);
    truck.add(rib);
  }

  // Rear taillights + mudflaps + dropped tailgate on wrecked trucks
  for (const sx of [-1.06, 1.06]) {
    const tl = new THREE.Mesh(
      getCachedGeom('trk_tl', () => new THREE.BoxGeometry(0.32, 0.14, 0.08)),
      wrecked ? m.glassWrecked : m.taillightGlow,
    );
    tl.position.set(sx, 1.02, 3.58);
    truck.add(tl);

    const mudflap = new THREE.Mesh(
      getCachedGeom('trk_mudflap', () => new THREE.BoxGeometry(0.46, 0.42, 0.05)),
      m.rubber,
    );
    mudflap.position.set(sx * 1.15, 0.68, 3.36);
    if (wrecked && sx > 0) mudflap.rotation.z = 0.38;
    truck.add(mudflap);
  }

  // Arctic theme: snowdrift caps on cab & canopy top
  if (opts.theme === 'arctic' && !wrecked) {
    const snowCanopy = new THREE.Mesh(
      getCachedGeom('trk_snow_top', () => new THREE.BoxGeometry(2.15, 0.14, 4.15)),
      m.snowCap,
    );
    snowCanopy.position.set(0, 3.34, 1.1);
    truck.add(snowCanopy);
    const snowCab = new THREE.Mesh(
      getCachedGeom('trk_snow_cab', () => new THREE.BoxGeometry(2.2, 0.12, 1.05)),
      m.snowCap,
    );
    snowCab.position.set(0, 2.78, -1.85);
    truck.add(snowCab);
  }

  // Wrecked cab engine fire: buckled tilted hood, exposed glowing engine block & spilled tailgate crate
  if (wrecked) {
    const buckledHood = new THREE.Mesh(
      getCachedGeom('trk_buckled_hood', () => new THREE.BoxGeometry(2.15, 0.1, 1.25)),
      m.rust,
    );
    buckledHood.position.set(0.05, 2.16, -2.98);
    buckledHood.rotation.x = 0.36;
    buckledHood.rotation.z = -0.09;
    truck.add(buckledHood);

    const ember = new THREE.Mesh(
      getCachedGeom('trk_ember', () => new THREE.BoxGeometry(1.42, 0.28, 1.02)),
      m.emberGlow,
    );
    ember.position.set(0, 1.96, -3.08);
    truck.add(ember);

    // Spilled battered wooden crate lying just inside rear bumper overhang
    const spilledCrate = new THREE.Mesh(
      getCachedGeom('trk_spill_crate', () => new THREE.BoxGeometry(0.86, 0.54, 0.72)),
      m.woodPlank,
    );
    spilledCrate.position.set(0.45, 0.27, 3.92);
    spilledCrate.rotation.y = 0.42;
    truck.add(spilledCrate);
  }

  // 6x6 Heavy off-road wheels (bent front axle on wrecked trucks)
  for (const wx of [-1.32, 1.32]) {
    for (const wz of [-2.68, 0.72, 2.28]) {
      const wheel = buildWheelAssembly(0.58, 0.44, true, wrecked);
      wheel.position.set(wx, 0.58, wz);
      if (wrecked && wz < 0 && wx < 0) {
        wheel.rotation.z = 0.24;
        wheel.rotation.y = -0.22;
      }
      truck.add(wheel);
    }
  }

  return truck;
}

export function createDetailedUrbanBoxTruck(opts: {
  wrecked?: boolean;
  livery?: 'white' | 'blue';
}): THREE.Group {
  const m = getSharedMats();
  const truck = new THREE.Group();
  const wrecked = Boolean(opts.wrecked);
  const cabMat = wrecked ? m.charredMetal : opts.livery === 'blue' ? m.boxTruckBlue : m.boxTruckWhite;
  const boxMat = wrecked ? m.charredMetal : m.boxTruckWhite;
  const stripeMat = wrecked ? m.rust : opts.livery === 'blue' ? m.hazardYellow : m.boxTruckBlue;
  const glassMat = wrecked ? m.glassWrecked : m.glassTinted;

  // Steel ladder chassis frame + rear hydraulic step bumper + side fuel tank
  for (const sx of [-0.56, 0.56]) {
    const rail = new THREE.Mesh(
      getCachedGeom('btrk_rail', () => new THREE.BoxGeometry(0.16, 0.24, 6.75)),
      m.darkSteel,
    );
    rail.position.set(sx, 0.78, -0.05);
    truck.add(rail);
  }
  const fuelCyl = new THREE.Mesh(
    getCachedGeom('btrk_fuel', () => new THREE.CylinderGeometry(0.24, 0.24, 1.25, 10).rotateX(Math.PI / 2)),
    m.aluminum,
  );
  fuelCyl.position.set(-1.08, 0.74, -0.65);
  truck.add(fuelCyl);

  // Cab-over-engine forward cab silhouette (front is -Z)
  const cabGeom = getCachedGeom('btrk_cab', () =>
    createSideExtrudedHull(
      [
        [-3.45, 0.88],
        [-3.45, 1.78],
        [-3.22, 2.66],
        [-1.62, 2.66],
        [-1.62, 0.88],
      ],
      2.42,
      0.07,
      0.07,
    ),
  );
  const cab = new THREE.Mesh(cabGeom, cabMat);
  cab.castShadow = true;
  cab.receiveShadow = true;
  truck.add(cab);

  // Aerodynamic rooftop wind deflector fairing above cab
  const fairingGeom = getCachedGeom('btrk_fairing', () =>
    createSideExtrudedHull(
      [
        [-3.05, 2.68],
        [-1.68, 3.42],
        [-1.62, 2.68],
      ],
      2.22,
      0.04,
      0.04,
    ),
  );
  const fairing = new THREE.Mesh(fairingGeom, cabMat);
  truck.add(fairing);

  // Wide panoramic cab-over windshield + twin wipers + front bumper + chrome grille + twin headlights
  const ws = new THREE.Mesh(
    getCachedGeom('btrk_ws', () => new THREE.BoxGeometry(2.14, 0.78, 0.08)),
    glassMat,
  );
  ws.position.set(0, 2.18, -3.35);
  ws.rotation.x = 0.24;
  truck.add(ws);

  const sideWin = new THREE.Mesh(
    getCachedGeom('btrk_swin', () => new THREE.BoxGeometry(2.46, 0.66, 0.92)),
    glassMat,
  );
  sideWin.position.set(0, 2.14, -2.38);
  truck.add(sideWin);

  const grille = new THREE.Mesh(
    getCachedGeom('btrk_grille', () => new THREE.BoxGeometry(1.56, 0.44, 0.08)),
    m.darkSteel,
  );
  grille.position.set(0, 1.42, -3.49);
  truck.add(grille);

  const bumper = new THREE.Mesh(
    getCachedGeom('btrk_bumper', () => new THREE.BoxGeometry(2.52, 0.3, 0.26)),
    m.darkSteel,
  );
  bumper.position.set(0, 0.92, -3.52);
  if (wrecked) bumper.rotation.z = 0.1;
  truck.add(bumper);

  for (const sx of [-0.95, 0.95]) {
    const hl = new THREE.Mesh(
      getCachedGeom('btrk_hl', () => new THREE.BoxGeometry(0.36, 0.18, 0.08)),
      wrecked ? m.glassWrecked : m.headlightGlow,
    );
    hl.position.set(sx, 1.24, -3.48);
    truck.add(hl);

    // Tall vertical cab-over wing mirrors
    const mir = new THREE.Mesh(
      getCachedGeom('btrk_mir', () => new THREE.BoxGeometry(0.11, 0.44, 0.18)),
      m.darkSteel,
    );
    mir.position.set(sx * 1.42, 2.15, -3.02);
    truck.add(mir);
  }

  // Tall corrugated aluminum freight cargo box + external vertical frame ribs + fleet stripe
  const cargoBox = new THREE.Mesh(
    getCachedGeom('btrk_box', () => new THREE.BoxGeometry(2.68, 2.48, 4.95)),
    boxMat,
  );
  cargoBox.position.set(0, 2.34, 1.02);
  cargoBox.castShadow = true;
  cargoBox.receiveShadow = true;
  truck.add(cargoBox);

  // Fleet horizontal livery stripe + corner aluminum trim rails
  const liveryStripe = new THREE.Mesh(
    getCachedGeom('btrk_stripe', () => new THREE.BoxGeometry(2.72, 0.36, 4.88)),
    stripeMat,
  );
  liveryStripe.position.set(0, 2.18, 1.02);
  truck.add(liveryStripe);

  for (const rz of [-1.25, -0.15, 0.95, 2.05, 3.15]) {
    const rib = new THREE.Mesh(
      getCachedGeom('btrk_rib', () => new THREE.BoxGeometry(2.73, 2.42, 0.07)),
      wrecked ? m.rust : m.aluminum,
    );
    rib.position.set(0, 2.34, rz);
    truck.add(rib);
  }

  // Rear roll-up slatted shutter door + steel dock bumper + taillights + mudflaps
  const rearDoor = new THREE.Mesh(
    getCachedGeom('btrk_rdoor', () => new THREE.BoxGeometry(2.26, wrecked ? 1.15 : 2.18, 0.08)),
    wrecked ? m.rust : m.aluminum,
  );
  rearDoor.position.set(0, wrecked ? 2.86 : 2.32, 3.5);
  truck.add(rearDoor);

  if (wrecked) {
    // Partially jammed-open rear shutter revealing dark cargo bay + tilted supply crate
    const bayVoid = new THREE.Mesh(
      getCachedGeom('btrk_void', () => new THREE.BoxGeometry(2.22, 1.12, 0.1)),
      m.rubber,
    );
    bayVoid.position.set(0, 1.72, 3.49);
    truck.add(bayVoid);

    const palletCrate = new THREE.Mesh(
      getCachedGeom('btrk_pcrate', () => new THREE.BoxGeometry(0.95, 0.72, 0.85)),
      m.woodPlank,
    );
    palletCrate.position.set(-0.35, 1.56, 3.32);
    palletCrate.rotation.y = 0.25;
    truck.add(palletCrate);

    const ember = new THREE.Mesh(
      getCachedGeom('btrk_ember', () => new THREE.BoxGeometry(1.35, 0.26, 0.85)),
      m.emberGlow,
    );
    ember.position.set(0, 1.68, -3.15);
    truck.add(ember);
  } else {
    // Upper corner amber & red clearance markers
    for (const sx of [-1.22, 1.22]) {
      const fMarker = new THREE.Mesh(
        getCachedGeom('btrk_fmark', () => new THREE.BoxGeometry(0.12, 0.08, 0.08)),
        m.amberGlow,
      );
      fMarker.position.set(sx, 3.48, -1.46);
      truck.add(fMarker);
    }
  }

  const rearStep = new THREE.Mesh(
    getCachedGeom('btrk_rstep', () => new THREE.BoxGeometry(2.58, 0.16, 0.36)),
    m.darkSteel,
  );
  rearStep.position.set(0, 0.92, 3.58);
  truck.add(rearStep);

  for (const sx of [-1.04, 1.04]) {
    const tl = new THREE.Mesh(
      getCachedGeom('btrk_tl', () => new THREE.BoxGeometry(0.32, 0.14, 0.08)),
      wrecked ? m.glassWrecked : m.taillightGlow,
    );
    tl.position.set(sx, 1.08, 3.52);
    truck.add(tl);
  }

  // Heavy commercial wheels (4-wheel / dual-rear look)
  for (const wx of [-1.24, 1.24]) {
    const fw = buildWheelAssembly(0.52, 0.36, true, wrecked);
    fw.position.set(wx, 0.52, -2.28);
    if (wrecked && wx > 0) fw.rotation.z = -0.18;
    truck.add(fw);

    const rw = buildWheelAssembly(0.54, 0.48, true, wrecked);
    rw.position.set(wx, 0.54, 1.88);
    truck.add(rw);
  }

  return truck;
}

export function createDetailedTrackedTank(opts: {
  theme: 'arctic' | 'urban' | 'desert';
}): THREE.Group {
  const m = getSharedMats();
  const tank = new THREE.Group();
  const armorMat =
    opts.theme === 'arctic'
      ? m.arcticArmor
      : opts.theme === 'desert'
        ? m.desertTanArmor
        : m.oliveArmor;

  // Sloped composite glacis main hull via ExtrudeGeometry (front is -Z)
  const hullGeom = getCachedGeom('tank_hull_profile', () =>
    createSideExtrudedHull(
      [
        [-3.45, 0.88],
        [-2.78, 1.56],
        [2.65, 1.62],
        [3.35, 1.38],
        [3.22, 0.68],
        [-2.95, 0.62],
      ],
      2.68,
      0.08,
      0.08,
    ),
  );
  const hull = new THREE.Mesh(hullGeom, armorMat);
  hull.castShadow = true;
  hull.receiveShadow = true;
  tank.add(hull);

  // Armored side skirts + Reactive Armor (ERA) bricks along flanks & front glacis
  const skirtGeom = getCachedGeom('tank_skirt', () => new THREE.BoxGeometry(0.16, 0.62, 6.25));
  const eraGeom = getCachedGeom('tank_era', () => new THREE.BoxGeometry(0.28, 0.22, 0.54));
  for (const sx of [-1.84, 1.84]) {
    const skirt = new THREE.Mesh(skirtGeom, armorMat);
    skirt.position.set(sx, 1.05, 0);
    skirt.castShadow = true;
    tank.add(skirt);

    for (let i = 0; i < 6; i++) {
      const era = new THREE.Mesh(eraGeom, m.gunmetal);
      era.position.set(sx + (sx > 0 ? 0.08 : -0.08), 1.08, -2.35 + i * 0.92);
      tank.add(era);
    }
  }

  // Twin caterpillar track assemblies: track belt + 6 pairs of road wheels + front/rear sprockets
  const trackBeltGeom = getCachedGeom('tank_track_belt', () =>
    createSideExtrudedHull(
      [
        [-3.18, 0.62],
        [-2.78, 0.1],
        [2.78, 0.1],
        [3.18, 0.66],
        [2.95, 1.02],
        [-2.95, 1.02],
      ],
      0.66,
      0.04,
      0.04,
    ),
  );
  for (const sx of [-1.52, 1.52]) {
    const belt = new THREE.Mesh(trackBeltGeom, m.rubber);
    belt.position.set(sx, 0, 0);
    belt.castShadow = true;
    tank.add(belt);

    for (let i = 0; i < 6; i++) {
      const rw = buildWheelAssembly(0.37, 0.7, true, false);
      rw.position.set(sx, 0.43, -2.3 + i * 0.92);
      tank.add(rw);
    }
    for (const sz of [-2.96, 2.96]) {
      const sprocket = buildWheelAssembly(0.32, 0.72, true, false);
      sprocket.position.set(sx, 0.72, sz);
      tank.add(sprocket);
    }
  }

  // Dual armored headlights + front tow hooks
  for (const sx of [-1.08, 1.08]) {
    const hl = new THREE.Mesh(
      getCachedGeom('tank_hl', () => new THREE.CylinderGeometry(0.11, 0.11, 0.14, 8).rotateX(Math.PI / 2)),
      m.headlightGlow,
    );
    hl.position.set(sx, 1.46, -3.1);
    tank.add(hl);
  }

  // Rear engine deck louvered radiator grilles + twin external fuel drums
  const deckGrille = new THREE.Mesh(
    getCachedGeom('tank_deck_grille', () => new THREE.BoxGeometry(2.1, 0.08, 1.75)),
    m.darkSteel,
  );
  deckGrille.position.set(0, 1.65, 2.05);
  tank.add(deckGrille);

  for (const sx of [-0.75, 0.75]) {
    const drum = new THREE.Mesh(
      getCachedGeom('tank_drum', () => new THREE.CylinderGeometry(0.28, 0.28, 1.15, 10).rotateZ(Math.PI / 2)),
      m.gunmetal,
    );
    drum.position.set(sx, 1.48, 3.45);
    tank.add(drum);
  }

  // Angular low-profile composite turret (faceted chamfered profile)
  const turretGroup = new THREE.Group();
  turretGroup.position.set(0, 1.64, -0.3);
  turretGroup.rotation.y = 0.08;

  const turretHull = new THREE.Mesh(
    getCachedGeom('tank_turret_body', () =>
      createSideExtrudedHull(
        [
          [-1.65, 0.06],
          [-1.32, 0.78],
          [1.25, 0.84],
          [1.82, 0.62],
          [1.72, 0.08],
        ],
        2.32,
        0.1,
        0.1,
      ),
    ),
    armorMat,
  );
  turretHull.castShadow = true;
  turretHull.receiveShadow = true;
  turretGroup.add(turretHull);

  // Turret cheek ERA blocks + smoke grenade discharger tubes (4 per side)
  for (const sx of [-1.24, 1.24]) {
    const cheek = new THREE.Mesh(
      getCachedGeom('tank_cheek', () => new THREE.BoxGeometry(0.22, 0.44, 1.15)),
      m.gunmetal,
    );
    cheek.position.set(sx, 0.42, -0.78);
    cheek.rotation.y = sx > 0 ? 0.22 : -0.22;
    turretGroup.add(cheek);

    for (let s = 0; s < 3; s++) {
      const smoke = new THREE.Mesh(
        getCachedGeom('tank_smoke', () => new THREE.CylinderGeometry(0.055, 0.055, 0.34, 6)),
        m.darkSteel,
      );
      smoke.position.set(sx + (sx > 0 ? 0.08 : -0.08), 0.56 + s * 0.05, -0.15 + s * 0.14);
      smoke.rotation.x = -0.68;
      smoke.rotation.z = sx > 0 ? -0.35 : 0.35;
      turretGroup.add(smoke);
    }
  }

  // Armored gun mantlet + 125mm smoothbore main barrel + bore evacuator + muzzle brake
  const mantlet = new THREE.Mesh(
    getCachedGeom('tank_mantlet', () => new THREE.BoxGeometry(0.95, 0.52, 0.62)),
    m.gunmetal,
  );
  mantlet.position.set(0, 0.46, -1.62);
  turretGroup.add(mantlet);

  const barrel = new THREE.Mesh(
    getCachedGeom('tank_barrel', () => new THREE.CylinderGeometry(0.1, 0.135, 4.1, 10).rotateX(Math.PI / 2)),
    m.gunmetal,
  );
  barrel.position.set(0, 0.48, -3.55);
  barrel.castShadow = true;
  turretGroup.add(barrel);

  const evacuator = new THREE.Mesh(
    getCachedGeom('tank_evac', () => new THREE.CylinderGeometry(0.17, 0.17, 0.72, 10).rotateX(Math.PI / 2)),
    m.darkSteel,
  );
  evacuator.position.set(0, 0.48, -3.35);
  turretGroup.add(evacuator);

  const muzzleBrake = new THREE.Mesh(
    getCachedGeom('tank_mbrake', () => new THREE.CylinderGeometry(0.14, 0.12, 0.36, 10).rotateX(Math.PI / 2)),
    m.darkSteel,
  );
  muzzleBrake.position.set(0, 0.48, -5.65);
  turretGroup.add(muzzleBrake);

  // Commander cupola, optic sight pod, roof pintle MG & dual whip antennas
  const cupola = new THREE.Mesh(
    getCachedGeom('tank_cupola', () => new THREE.CylinderGeometry(0.42, 0.46, 0.24, 10)),
    m.gunmetal,
  );
  cupola.position.set(0.48, 0.96, 0.22);
  turretGroup.add(cupola);

  const mgMount = new THREE.Mesh(
    getCachedGeom('tank_mg', () => new THREE.BoxGeometry(0.12, 0.16, 0.95)),
    m.darkSteel,
  );
  mgMount.position.set(0.55, 1.24, -0.1);
  turretGroup.add(mgMount);

  const sightPod = new THREE.Mesh(
    getCachedGeom('tank_sight', () => new THREE.BoxGeometry(0.36, 0.28, 0.38)),
    m.darkSteel,
  );
  sightPod.position.set(-0.52, 0.96, -0.58);
  turretGroup.add(sightPod);

  for (const sx of [-0.72, 0.72]) {
    const ant = new THREE.Mesh(
      getCachedGeom('tank_ant', () => new THREE.CylinderGeometry(0.015, 0.025, 2.35, 5)),
      m.darkSteel,
    );
    ant.position.set(sx, 1.92, 1.45);
    turretGroup.add(ant);
  }

  // Rear bustle stowage rack
  const bustleRack = new THREE.Mesh(
    getCachedGeom('tank_bustle', () => new THREE.BoxGeometry(1.95, 0.32, 0.56)),
    m.darkSteel,
  );
  bustleRack.position.set(0, 0.54, 1.98);
  turretGroup.add(bustleRack);

  tank.add(turretGroup);

  if (opts.theme === 'arctic') {
    const snowTop = new THREE.Mesh(
      getCachedGeom('tank_snow_turret', () => new THREE.BoxGeometry(1.9, 0.11, 2.15)),
      m.snowCap,
    );
    snowTop.position.set(0, 2.52, -0.32);
    tank.add(snowTop);
  }

  return tank;
}

export function createDetailedDesertMrap(): THREE.Group {
  const m = getSharedMats();
  const apc = new THREE.Group();

  // Mine-resistant V-hull armored profile (front is -Z)
  const hullGeom = getCachedGeom('mrap_hull', () =>
    createSideExtrudedHull(
      [
        [-3.45, 0.85],
        [-3.45, 1.62],
        [-3.18, 1.85],
        [-1.92, 1.92],
        [-1.56, 2.74],
        [3.12, 2.74],
        [3.28, 1.68],
        [3.18, 0.82],
      ],
      2.96,
      0.09,
      0.09,
    ),
  );
  const hull = new THREE.Mesh(hullGeom, m.desertTanArmor);
  hull.castShadow = true;
  hull.receiveShadow = true;
  apc.add(hull);

  // Angled lower V-belly skid plate + heavy front ramming bullbar & winch drum
  const vPlate = new THREE.Mesh(
    getCachedGeom('mrap_vplate', () => new THREE.BoxGeometry(2.2, 0.34, 6.2)),
    m.darkSteel,
  );
  vPlate.position.set(0, 0.72, -0.1);
  apc.add(vPlate);

  const ramBumper = new THREE.Mesh(
    getCachedGeom('mrap_bumper', () => new THREE.BoxGeometry(3.15, 0.42, 0.42)),
    m.darkSteel,
  );
  ramBumper.position.set(0, 1.06, -3.62);
  apc.add(ramBumper);

  const winch = new THREE.Mesh(
    getCachedGeom('mrap_winch', () => new THREE.CylinderGeometry(0.18, 0.18, 0.68, 10).rotateZ(Math.PI / 2)),
    m.gunmetal,
  );
  winch.position.set(0, 1.24, -3.66);
  apc.add(winch);

  // Louvered armored radiator & caged LED headlights
  const grille = new THREE.Mesh(
    getCachedGeom('mrap_grille', () => new THREE.BoxGeometry(1.56, 0.56, 0.1)),
    m.darkSteel,
  );
  grille.position.set(0, 1.54, -3.5);
  apc.add(grille);

  for (const sx of [-1.08, 1.08]) {
    const hl = new THREE.Mesh(
      getCachedGeom('mrap_hl', () => new THREE.BoxGeometry(0.32, 0.16, 0.08)),
      m.headlightGlow,
    );
    hl.position.set(sx, 1.52, -3.5);
    apc.add(hl);
  }

  // Split armored windshield & ballistic side vision ports with dark frames
  for (const sx of [-0.62, 0.62]) {
    const wsFrame = new THREE.Mesh(
      getCachedGeom('mrap_wsframe', () => new THREE.BoxGeometry(1.06, 0.62, 0.12)),
      m.darkSteel,
    );
    wsFrame.position.set(sx, 2.34, -1.78);
    wsFrame.rotation.x = 0.36;
    apc.add(wsFrame);

    const wsGlass = new THREE.Mesh(
      getCachedGeom('mrap_wsglass', () => new THREE.BoxGeometry(0.9, 0.46, 0.14)),
      m.glassTinted,
    );
    wsGlass.position.set(sx, 2.34, -1.79);
    wsGlass.rotation.x = 0.36;
    apc.add(wsGlass);
  }

  for (const sx of [-1.52, 1.52]) {
    for (const pz of [-0.95, 0.25, 1.45]) {
      const portFrame = new THREE.Mesh(
        getCachedGeom('mrap_portf', () => new THREE.BoxGeometry(0.08, 0.44, 0.72)),
        m.darkSteel,
      );
      portFrame.position.set(sx, 2.32, pz);
      apc.add(portFrame);

      const portGlass = new THREE.Mesh(
        getCachedGeom('mrap_portg', () => new THREE.BoxGeometry(0.1, 0.32, 0.58)),
        m.glassTinted,
      );
      portGlass.position.set(sx, 2.32, pz);
      apc.add(portGlass);
    }

    // Side stowage boxes & red fuel jerrycans on rear flanks
    const jerry = new THREE.Mesh(
      getCachedGeom('mrap_jerry', () => new THREE.BoxGeometry(0.24, 0.56, 0.4)),
      m.jerrycanRed,
    );
    jerry.position.set(sx + (sx > 0 ? 0.08 : -0.08), 1.65, 2.58);
    apc.add(jerry);

    // Side boarding steps
    const step = new THREE.Mesh(
      getCachedGeom('mrap_step', () => new THREE.BoxGeometry(0.26, 0.08, 1.6)),
      m.darkSteel,
    );
    step.position.set(sx, 0.84, -0.45);
    apc.add(step);
  }

  // 360-degree armored gunner turret shield + heavy autocannon + ammo box
  const turretRing = new THREE.Mesh(
    getCachedGeom('mrap_tring', () => new THREE.CylinderGeometry(0.95, 1.05, 0.22, 12)),
    m.darkSteel,
  );
  turretRing.position.set(0, 2.86, -0.3);
  apc.add(turretRing);

  const shieldFront = new THREE.Mesh(
    getCachedGeom('mrap_gshield', () => new THREE.BoxGeometry(1.42, 0.74, 0.14)),
    m.desertTanArmor,
  );
  shieldFront.position.set(0, 3.24, -1.1);
  shieldFront.rotation.x = 0.18;
  apc.add(shieldFront);

  for (const sx of [-0.82, 0.82]) {
    const wing = new THREE.Mesh(
      getCachedGeom('mrap_gwing', () => new THREE.BoxGeometry(0.14, 0.7, 0.92)),
      m.desertTanArmor,
    );
    wing.position.set(sx, 3.24, -0.62);
    wing.rotation.y = sx > 0 ? -0.35 : 0.35;
    apc.add(wing);
  }

  const gunReceiver = new THREE.Mesh(
    getCachedGeom('mrap_gunrec', () => new THREE.BoxGeometry(0.32, 0.32, 1.15)),
    m.darkSteel,
  );
  gunReceiver.position.set(0, 3.28, -0.82);
  apc.add(gunReceiver);

  const gunBarrel = new THREE.Mesh(
    getCachedGeom('mrap_gunbar', () => new THREE.CylinderGeometry(0.075, 0.1, 2.45, 8).rotateX(Math.PI / 2)),
    m.gunmetal,
  );
  gunBarrel.position.set(0, 3.28, -2.42);
  apc.add(gunBarrel);

  // Rooftop tactical luggage rack & whip comms antennas
  const roofRack = new THREE.Mesh(
    getCachedGeom('mrap_roofrack', () => new THREE.BoxGeometry(2.3, 0.24, 1.75)),
    m.darkSteel,
  );
  roofRack.position.set(0, 2.9, 1.78);
  apc.add(roofRack);

  for (const sx of [-1.25, 1.25]) {
    const ant = new THREE.Mesh(
      getCachedGeom('mrap_ant', () => new THREE.CylinderGeometry(0.016, 0.026, 2.4, 5)),
      m.darkSteel,
    );
    ant.position.set(sx, 3.9, 2.85);
    apc.add(ant);
  }

  // Oversized 6x6 tactical run-flat wheels
  for (const wx of [-1.58, 1.58]) {
    for (const wz of [-2.35, 0.3, 2.18]) {
      const wheel = buildWheelAssembly(0.64, 0.48, true, false);
      wheel.position.set(wx, 0.64, wz);
      apc.add(wheel);
    }
  }

  return apc;
}

export function createDetailedAssaultHelicopter(opts: {
  hullMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const heli = new THREE.Group();

  // Sculpted streamlined fuselage silhouette (nose points +Z, tail points -Z)
  const fuseGeom = getCachedGeom('heli_fuse', () => {
    const s = new THREE.Shape();
    s.moveTo(-7.2, 0.65);
    s.lineTo(-4.8, 0.72);
    s.lineTo(-2.5, 2.45);
    s.lineTo(2.4, 2.48);
    s.lineTo(5.6, 1.48);
    s.lineTo(6.35, 0.85);
    s.lineTo(4.9, 0.52);
    s.lineTo(-3.2, 0.56);
    s.closePath();
    const g = new THREE.ExtrudeGeometry(s, {
      depth: 2.4,
      bevelEnabled: true,
      bevelSegments: 2,
      bevelSize: 0.24,
      bevelThickness: 0.24,
    });
    g.translate(0, 0, -1.2);
    // Map +X (shape nose) -> +Z
    g.rotateY(-Math.PI / 2);
    g.computeVertexNormals();
    return g;
  });
  const fuse = new THREE.Mesh(fuseGeom, opts.hullMat);
  fuse.position.y = 0.65;
  fuse.castShadow = true;
  fuse.receiveShadow = true;
  heli.add(fuse);

  // Armored sloped multi-pane cockpit canopy + chin FLIR ball & nose rotary gun
  const canopy = new THREE.Mesh(
    getCachedGeom('heli_canopy', () => new THREE.BoxGeometry(2.28, 1.12, 3.1)),
    m.glassTinted,
  );
  canopy.position.set(0, 2.38, 3.85);
  canopy.rotation.x = 0.32;
  heli.add(canopy);

  const flirBall = new THREE.Mesh(
    getCachedGeom('heli_flir', () => new THREE.SphereGeometry(0.36, 12, 10)),
    m.darkSteel,
  );
  flirBall.position.set(0, 1.28, 6.28);
  heli.add(flirBall);

  const chinGun = new THREE.Mesh(
    getCachedGeom('heli_chingun', () => new THREE.CylinderGeometry(0.08, 0.1, 1.55, 8).rotateX(Math.PI / 2)),
    m.gunmetal,
  );
  chinGun.position.set(0, 1.02, 5.45);
  heli.add(chinGun);

  // Twin dorsal turbine engine nacelles with circular intakes & exhaust ports
  for (const sx of [-1.18, 1.18]) {
    const nacelle = new THREE.Mesh(
      getCachedGeom('heli_nacelle', () => new THREE.CylinderGeometry(0.54, 0.58, 3.6, 12).rotateX(Math.PI / 2)),
      m.gunmetal,
    );
    nacelle.position.set(sx, 3.12, 0.45);
    nacelle.castShadow = true;
    heli.add(nacelle);

    const intake = new THREE.Mesh(
      getCachedGeom('heli_intake', () => new THREE.CylinderGeometry(0.42, 0.42, 0.16, 10).rotateX(Math.PI / 2)),
      m.darkSteel,
    );
    intake.position.set(sx, 3.12, 2.28);
    heli.add(intake);
  }

  // Stub weapon wings with rocket pods & anti-armor missiles
  for (const sx of [-1, 1]) {
    const wing = new THREE.Mesh(
      getCachedGeom('heli_wing', () => new THREE.BoxGeometry(2.65, 0.24, 1.35)),
      opts.hullMat,
    );
    wing.position.set(sx * 2.55, 2.15, 0.85);
    wing.rotation.z = sx * -0.14;
    wing.castShadow = true;
    heli.add(wing);

    const rocketPod = new THREE.Mesh(
      getCachedGeom('heli_rpod', () => new THREE.CylinderGeometry(0.28, 0.28, 1.65, 10).rotateX(Math.PI / 2)),
      m.darkSteel,
    );
    rocketPod.position.set(sx * 2.45, 1.72, 1.05);
    heli.add(rocketPod);

    const navLight = new THREE.Mesh(
      getCachedGeom('heli_nav', () => new THREE.SphereGeometry(0.11, 8, 8)),
      sx > 0 ? m.navGreenGlow : m.navRedGlow,
    );
    navLight.position.set(sx * 3.88, 2.02, 0.85);
    heli.add(navLight);
  }

  // Tapered tail boom + horizontal stabilizers + swept vertical fin + tail rotor
  const tailBoom = new THREE.Mesh(
    getCachedGeom('heli_boom', () => new THREE.CylinderGeometry(0.36, 0.78, 8.8, 10).rotateX(Math.PI / 2)),
    opts.hullMat,
  );
  tailBoom.position.set(0, 2.38, -7.2);
  tailBoom.castShadow = true;
  heli.add(tailBoom);

  const hStab = new THREE.Mesh(
    getCachedGeom('heli_hstab', () => new THREE.BoxGeometry(3.4, 0.14, 0.88)),
    opts.hullMat,
  );
  hStab.position.set(0, 2.48, -10.35);
  heli.add(hStab);

  const vFin = new THREE.Mesh(
    getCachedGeom('heli_vfin', () => new THREE.BoxGeometry(0.24, 2.85, 1.65)),
    opts.hullMat,
  );
  vFin.position.set(0, 3.45, -11.35);
  vFin.rotation.x = -0.32;
  heli.add(vFin);

  const tailRotor = new THREE.Mesh(
    getCachedGeom('heli_trotor', () => new THREE.BoxGeometry(0.08, 2.25, 0.22)),
    m.darkSteel,
  );
  tailRotor.position.set(0.32, 3.65, -11.45);
  heli.add(tailRotor);
  const tailRotor2 = tailRotor.clone();
  tailRotor2.rotation.x = Math.PI / 2;
  heli.add(tailRotor2);

  // Heavy tubular landing skids & shock struts grounded cleanly at y = 0
  for (const sx of [-1.45, 1.45]) {
    const skid = new THREE.Mesh(
      getCachedGeom('heli_skid', () => new THREE.CylinderGeometry(0.09, 0.09, 6.8, 8).rotateX(Math.PI / 2)),
      m.darkSteel,
    );
    skid.position.set(sx, 0.12, 1.15);
    heli.add(skid);

    for (const sz of [-0.6, 2.85]) {
      const strut = new THREE.Mesh(
        getCachedGeom('heli_strut', () => new THREE.CylinderGeometry(0.07, 0.07, 1.25, 6)),
        m.gunmetal,
      );
      strut.position.set(sx * 0.88, 0.72, sz);
      strut.rotation.z = sx > 0 ? 0.26 : -0.26;
      heli.add(strut);
    }
  }

  // Main 4-blade rotor mast, swashplate hub & tapered composite blades
  const rotorMast = new THREE.Mesh(
    getCachedGeom('heli_mast', () => new THREE.CylinderGeometry(0.32, 0.44, 1.05, 10)),
    m.darkSteel,
  );
  rotorMast.position.set(0, 3.72, 0.55);
  heli.add(rotorMast);

  const rotorCap = new THREE.Mesh(
    getCachedGeom('heli_rcap', () => new THREE.CylinderGeometry(0.55, 0.62, 0.34, 12)),
    m.gunmetal,
  );
  rotorCap.position.set(0, 4.24, 0.55);
  heli.add(rotorCap);

  for (let i = 0; i < 4; i++) {
    const ang = (i / 4) * Math.PI * 2 + 0.35;
    const blade = new THREE.Mesh(
      getCachedGeom('heli_blade', () => new THREE.BoxGeometry(7.8, 0.08, 0.46)),
      m.darkSteel,
    );
    blade.position.set(Math.cos(ang) * 4.1, 4.28, 0.55 + Math.sin(ang) * 4.1);
    blade.rotation.y = -ang;
    blade.castShadow = true;
    heli.add(blade);
  }

  return heli;
}

export function createDetailedArcticTransportPlane(opts: {
  fuselageMat: THREE.Material;
  trimMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const plane = new THREE.Group();

  // Main cylindrical pressurized cargo fuselage + tapered nose & tail cone (+Z is nose)
  const fuselage = new THREE.Mesh(
    getCachedGeom('aplane_fuse', () => new THREE.CylinderGeometry(1.82, 1.72, 18.5, 16).rotateX(Math.PI / 2)),
    opts.fuselageMat,
  );
  fuselage.position.set(0, 2.75, 0.4);
  fuselage.castShadow = true;
  fuselage.receiveShadow = true;
  plane.add(fuselage);

  // Red arctic rescue cheatline stripe along fuselage flanks
  const liveryStripe = new THREE.Mesh(
    getCachedGeom('aplane_livery', () => new THREE.CylinderGeometry(1.85, 1.75, 17.6, 16).rotateX(Math.PI / 2)),
    opts.trimMat,
  );
  liveryStripe.scale.set(1, 0.24, 1);
  liveryStripe.position.set(0, 2.78, 0.4);
  plane.add(liveryStripe);

  const nose = new THREE.Mesh(
    getCachedGeom('aplane_nose', () => new THREE.ConeGeometry(1.82, 4.2, 14).rotateX(Math.PI / 2)),
    opts.trimMat,
  );
  nose.position.set(0, 2.65, 11.7);
  plane.add(nose);

  const tailCone = new THREE.Mesh(
    getCachedGeom('aplane_tcone', () => new THREE.ConeGeometry(1.72, 5.4, 14).rotateX(-Math.PI / 2)),
    opts.fuselageMat,
  );
  tailCone.position.set(0, 2.95, -11.5);
  plane.add(tailCone);

  // Flight-deck wraparound cockpit windshield
  const cockpitGlass = new THREE.Mesh(
    getCachedGeom('aplane_glass', () => new THREE.BoxGeometry(2.35, 0.72, 1.65)),
    m.glassTinted,
  );
  cockpitGlass.position.set(0, 3.65, 9.65);
  cockpitGlass.rotation.x = 0.25;
  plane.add(cockpitGlass);

  // High-mounted swept wings with red polar wingtips & winglets
  for (const sx of [-1, 1]) {
    const wing = new THREE.Mesh(
      getCachedGeom('aplane_wing', () => new THREE.BoxGeometry(13.2, 0.42, 3.55)),
      opts.fuselageMat,
    );
    wing.position.set(sx * 6.8, 4.25, 0.9);
    wing.rotation.y = sx * -0.09;
    wing.rotation.z = sx * -0.03;
    wing.castShadow = true;
    plane.add(wing);

    const wingTip = new THREE.Mesh(
      getCachedGeom('aplane_wtip', () => new THREE.BoxGeometry(2.6, 0.44, 3.2)),
      opts.trimMat,
    );
    wingTip.position.set(sx * 12.1, 4.08, 0.35);
    wingTip.rotation.y = sx * -0.09;
    plane.add(wingTip);

    const winglet = new THREE.Mesh(
      getCachedGeom('aplane_winglet', () => new THREE.BoxGeometry(0.18, 1.45, 1.6)),
      opts.trimMat,
    );
    winglet.position.set(sx * 13.4, 4.72, 0.18);
    winglet.rotation.z = sx * -0.22;
    plane.add(winglet);

    const nav = new THREE.Mesh(
      getCachedGeom('aplane_nav', () => new THREE.SphereGeometry(0.16, 8, 8)),
      sx > 0 ? m.navGreenGlow : m.navRedGlow,
    );
    nav.position.set(sx * 13.5, 4.18, 0.8);
    plane.add(nav);
  }

  // 4 turboprop engine nacelles + spinners + 4-blade propellers
  for (const ex of [-8.8, -4.4, 4.4, 8.8]) {
    const eng = new THREE.Mesh(
      getCachedGeom('aplane_eng', () => new THREE.CylinderGeometry(0.56, 0.5, 3.4, 10).rotateX(Math.PI / 2)),
      m.gunmetal,
    );
    eng.position.set(ex, 3.85, 2.35);
    eng.castShadow = true;
    plane.add(eng);

    const spinner = new THREE.Mesh(
      getCachedGeom('aplane_spin', () => new THREE.ConeGeometry(0.42, 0.78, 10).rotateX(Math.PI / 2)),
      opts.trimMat,
    );
    spinner.position.set(ex, 3.85, 4.35);
    plane.add(spinner);

    for (let b = 0; b < 2; b++) {
      const prop = new THREE.Mesh(
        getCachedGeom('aplane_prop', () => new THREE.BoxGeometry(3.2, 0.2, 0.08)),
        m.darkSteel,
      );
      prop.position.set(ex, 3.85, 4.15);
      prop.rotation.z = b * (Math.PI / 2) + 0.35;
      plane.add(prop);
    }
  }

  // Swept vertical stabilizer + high T-tail horizontal stabilizer
  const tailFin = new THREE.Mesh(
    getCachedGeom('aplane_vfin', () => new THREE.BoxGeometry(0.38, 5.8, 3.9)),
    opts.trimMat,
  );
  tailFin.position.set(0, 6.1, -10.8);
  tailFin.rotation.x = -0.26;
  tailFin.castShadow = true;
  plane.add(tailFin);

  const tailPlane = new THREE.Mesh(
    getCachedGeom('aplane_hstab', () => new THREE.BoxGeometry(10.2, 0.3, 2.35)),
    opts.fuselageMat,
  );
  tailPlane.position.set(0, 8.75, -11.6);
  plane.add(tailPlane);

  // Grounded tricycle landing gear struts + twin wheel bogies
  const noseGearStrut = new THREE.Mesh(
    getCachedGeom('aplane_ngstrut', () => new THREE.CylinderGeometry(0.1, 0.1, 1.3, 8)),
    m.gunmetal,
  );
  noseGearStrut.position.set(0, 0.95, 8.8);
  plane.add(noseGearStrut);
  for (const wx of [-0.26, 0.26]) {
    const nw = buildWheelAssembly(0.42, 0.24, true, false);
    nw.position.set(wx, 0.42, 8.8);
    plane.add(nw);
  }
  for (const gx of [-2.25, 2.25]) {
    const strut = new THREE.Mesh(
      getCachedGeom('aplane_mgstrut', () => new THREE.CylinderGeometry(0.14, 0.14, 1.45, 8)),
      m.gunmetal,
    );
    strut.position.set(gx, 1.02, -0.35);
    plane.add(strut);
    for (const gz of [-0.95, 0.25]) {
      const mw = buildWheelAssembly(0.54, 0.34, true, false);
      mw.position.set(gx, 0.54, gz);
      plane.add(mw);
    }
  }

  return plane;
}

export function createDetailedForklift(bodyMat: THREE.Material): THREE.Group {
  const m = getSharedMats();
  const fl = new THREE.Group();

  // Heavy lower chassis & rounded rear counterweight
  const chassis = new THREE.Mesh(
    getCachedGeom('fl_chassis', () => new THREE.BoxGeometry(1.36, 0.72, 2.05)),
    bodyMat,
  );
  chassis.position.set(0, 0.62, -0.05);
  chassis.castShadow = true;
  fl.add(chassis);

  const counterWeight = new THREE.Mesh(
    getCachedGeom('fl_cw', () => new THREE.CylinderGeometry(0.66, 0.68, 0.86, 12)),
    m.darkSteel,
  );
  counterWeight.position.set(0, 0.68, -0.95);
  fl.add(counterWeight);

  // Driver seat + steering column + steering wheel
  const seat = new THREE.Mesh(
    getCachedGeom('fl_seat', () => new THREE.BoxGeometry(0.56, 0.52, 0.52)),
    m.rubber,
  );
  seat.position.set(0, 1.18, -0.35);
  fl.add(seat);

  const steerCol = new THREE.Mesh(
    getCachedGeom('fl_scol', () => new THREE.CylinderGeometry(0.05, 0.06, 0.78, 6)),
    m.darkSteel,
  );
  steerCol.position.set(0, 1.24, 0.42);
  steerCol.rotation.x = -0.35;
  fl.add(steerCol);

  const steerWheel = new THREE.Mesh(
    getCachedGeom('fl_swheel', () => new THREE.TorusGeometry(0.2, 0.035, 6, 12)),
    m.rubber,
  );
  steerWheel.position.set(0, 1.56, 0.28);
  steerWheel.rotation.x = 1.15;
  fl.add(steerWheel);

  // Open 4-post ROPS overhead safety cage + roof amber warning beacon
  for (const [px, pz] of [[-0.58, -0.82], [0.58, -0.82], [-0.58, 0.62], [0.58, 0.62]]) {
    const post = new THREE.Mesh(
      getCachedGeom('fl_post', () => new THREE.CylinderGeometry(0.045, 0.045, 1.28, 6)),
      m.darkSteel,
    );
    post.position.set(px, 1.62, pz);
    fl.add(post);
  }
  const cageRoof = new THREE.Mesh(
    getCachedGeom('fl_roof', () => new THREE.BoxGeometry(1.26, 0.09, 1.54)),
    m.darkSteel,
  );
  cageRoof.position.set(0, 2.26, -0.1);
  fl.add(cageRoof);

  const beacon = new THREE.Mesh(
    getCachedGeom('fl_beacon', () => new THREE.CylinderGeometry(0.08, 0.1, 0.16, 8)),
    m.amberGlow,
  );
  beacon.position.set(0, 2.38, -0.68);
  fl.add(beacon);

  // Dual hydraulic lifting mast rails + backrest + twin tapered steel forks
  for (const mx of [-0.36, 0.36]) {
    const mastRail = new THREE.Mesh(
      getCachedGeom('fl_mrail', () => new THREE.BoxGeometry(0.14, 2.45, 0.16)),
      m.darkSteel,
    );
    mastRail.position.set(mx, 1.38, 1.12);
    fl.add(mastRail);

    const fork = new THREE.Mesh(
      getCachedGeom('fl_fork', () => new THREE.BoxGeometry(0.14, 0.06, 1.25)),
      m.gunmetal,
    );
    fork.position.set(mx * 0.9, 0.16, 1.78);
    fl.add(fork);
  }
  const carriage = new THREE.Mesh(
    getCachedGeom('fl_carriage', () => new THREE.BoxGeometry(0.95, 0.56, 0.1)),
    m.gunmetal,
  );
  carriage.position.set(0, 0.45, 1.2);
  fl.add(carriage);

  // 4 solid rubber industrial wheels
  for (const wx of [-0.68, 0.68]) {
    const fw = buildWheelAssembly(0.32, 0.24, true, false);
    fw.position.set(wx, 0.32, 0.65);
    fl.add(fw);
    const rw = buildWheelAssembly(0.26, 0.22, true, false);
    rw.position.set(wx, 0.26, -0.78);
    fl.add(rw);
  }

  return fl;
}

export function createDetailedCargoShip(opts: {
  hullMat: THREE.Material;
  redMat: THREE.Material;
  bridgeMat: THREE.Material;
  containerMats: THREE.Material[];
}): THREE.Group {
  const m = getSharedMats();
  const ship = new THREE.Group();

  // Pointed sculpted hull silhouette (ExtrudeGeometry top-down bow -> stern)
  const makeHullSlice = (key: string, width: number, length: number, height: number) =>
    getCachedGeom(key, () => {
      const s = new THREE.Shape();
      const hw = width / 2;
      const hl = length / 2;
      s.moveTo(-hw, -hl);
      s.lineTo(hw, -hl);
      s.lineTo(hw, hl * 0.55);
      s.quadraticCurveTo(hw * 0.85, hl * 0.86, 0, hl);
      s.quadraticCurveTo(-hw * 0.85, hl * 0.86, -hw, hl * 0.55);
      s.closePath();
      const g = new THREE.ExtrudeGeometry(s, {
        depth: height,
        bevelEnabled: true,
        bevelSegments: 2,
        bevelSize: 0.2,
        bevelThickness: 0.2,
      });
      g.rotateX(-Math.PI / 2);
      g.rotateY(Math.PI);
      g.computeVertexNormals();
      return g;
    });

  const lowerHull = new THREE.Mesh(makeHullSlice('ship_lower', 13.6, 48, 2.4), opts.redMat);
  lowerHull.position.y = -0.4;
  ship.add(lowerHull);

  const upperHull = new THREE.Mesh(makeHullSlice('ship_upper', 14.4, 51, 3.2), opts.hullMat);
  upperHull.position.y = 1.9;
  upperHull.castShadow = true;
  ship.add(upperHull);

  // Raised forecastle bow deck & deck coaming
  const forecastle = new THREE.Mesh(makeHullSlice('ship_bow', 13.4, 15, 1.5), opts.hullMat);
  forecastle.position.set(0, 4.9, 17.8);
  ship.add(forecastle);

  // Multi-tier stern superstructure bridge with wraparound illuminated bridge deck
  const tier1 = new THREE.Mesh(new THREE.BoxGeometry(11.8, 4.2, 10.2), opts.bridgeMat);
  tier1.position.set(0, 7.1, -16.2);
  tier1.castShadow = true;
  ship.add(tier1);

  const tier2 = new THREE.Mesh(new THREE.BoxGeometry(10.2, 3.4, 8.2), opts.bridgeMat);
  tier2.position.set(0, 10.8, -16.4);
  ship.add(tier2);

  const bridgeWings = new THREE.Mesh(new THREE.BoxGeometry(15.2, 1.8, 3.4), opts.bridgeMat);
  bridgeWings.position.set(0, 12.6, -14.2);
  ship.add(bridgeWings);

  const bridgeGlass = new THREE.Mesh(new THREE.BoxGeometry(14.4, 0.95, 3.52), m.glassTinted);
  bridgeGlass.position.set(0, 12.75, -14.2);
  ship.add(bridgeGlass);

  // Funnel smokestack with red livery band + radar mast + aviation beacon
  const funnel = new THREE.Mesh(new THREE.CylinderGeometry(1.15, 1.45, 5.2, 12), opts.redMat);
  funnel.position.set(0, 14.4, -18.8);
  ship.add(funnel);
  const funnelCap = new THREE.Mesh(new THREE.CylinderGeometry(1.18, 1.18, 0.9, 12), m.darkSteel);
  funnelCap.position.set(0, 17.2, -18.8);
  ship.add(funnelCap);

  const mast = new THREE.Mesh(new THREE.CylinderGeometry(0.16, 0.28, 7.6, 8), m.gunmetal);
  mast.position.set(0, 17.2, -14.2);
  ship.add(mast);
  const crossArm = new THREE.Mesh(new THREE.BoxGeometry(4.4, 0.18, 0.18), m.gunmetal);
  crossArm.position.set(0, 19.2, -14.2);
  ship.add(crossArm);
  const beacon = new THREE.Mesh(new THREE.SphereGeometry(0.4, 8, 8), m.navRedGlow);
  beacon.position.set(0, 21.1, -14.2);
  ship.add(beacon);

  // Orange enclosed lifeboats hung on starboard & port davits
  for (const sx of [-6.4, 6.4]) {
    const boat = new THREE.Mesh(new THREE.CapsuleGeometry(0.65, 2.2, 6, 8).rotateX(Math.PI / 2), m.hazardYellow);
    boat.position.set(sx, 8.2, -15.5);
    ship.add(boat);
  }

  // Stacked multi-color shipping container rows across the mid-ship hold
  const bayZs = [-6.5, 5.5, 16.5];
  bayZs.forEach((bz, bi) => {
    for (let col = -1; col <= 1; col++) {
      const tiers = bi === 2 ? 1 : col === 0 ? 3 : 2;
      for (let t = 0; t < tiers; t++) {
        const mat = opts.containerMats[(bi * 3 + col + t + 4) % opts.containerMats.length];
        const box = new THREE.Mesh(new THREE.BoxGeometry(3.2, 2.8, 10.6), mat);
        box.position.set(col * 3.45, 6.4 + t * 2.85, bz);
        box.castShadow = true;
        ship.add(box);
      }
    }
  });

  return ship;
}

export function createDetailedIcebreakerTug(opts: {
  rustHullMat: THREE.Material;
  cabinMat: THREE.Material;
  accentMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const tug = new THREE.Group();

  // Ice-reinforced pointed tug hull
  const hullGeom = getCachedGeom('tug_hull', () => {
    const s = new THREE.Shape();
    s.moveTo(-3.6, -9.5);
    s.lineTo(3.6, -9.5);
    s.lineTo(3.8, 3.8);
    s.quadraticCurveTo(3.2, 8.2, 0, 10.8);
    s.quadraticCurveTo(-3.2, 8.2, -3.8, 3.8);
    s.closePath();
    const g = new THREE.ExtrudeGeometry(s, {
      depth: 3.1,
      bevelEnabled: true,
      bevelSegments: 2,
      bevelSize: 0.16,
      bevelThickness: 0.16,
    });
    g.rotateX(-Math.PI / 2);
    g.rotateY(Math.PI);
    g.computeVertexNormals();
    return g;
  });
  const hull = new THREE.Mesh(hullGeom, opts.rustHullMat);
  hull.castShadow = true;
  hull.receiveShadow = true;
  tug.add(hull);

  // Heavy bow rubber fender & deck gunwale rim
  const bowFender = new THREE.Mesh(new THREE.TorusGeometry(0.95, 0.34, 8, 12), m.rubber);
  bowFender.rotation.x = Math.PI / 2;
  bowFender.position.set(0, 2.35, 10.4);
  tug.add(bowFender);

  // Snow blanket on foredeck
  const deckSnow = new THREE.Mesh(new THREE.BoxGeometry(6.2, 0.28, 14.5), m.snowCap);
  deckSnow.position.set(0, 3.28, 0.2);
  tug.add(deckSnow);

  // Two-tier pilothouse superstructure with recessed wraparound glass & wing doors
  const lowerCabin = new THREE.Mesh(new THREE.BoxGeometry(5.2, 2.8, 6.4), opts.cabinMat);
  lowerCabin.position.set(0, 4.6, -1.8);
  lowerCabin.castShadow = true;
  tug.add(lowerCabin);

  const upperBridge = new THREE.Mesh(new THREE.BoxGeometry(4.4, 2.1, 4.4), opts.cabinMat);
  upperBridge.position.set(0, 6.95, -1.4);
  tug.add(upperBridge);

  const bridgeGlass = new THREE.Mesh(new THREE.BoxGeometry(4.52, 0.86, 3.6), m.glassTinted);
  bridgeGlass.position.set(0, 7.2, -1.1);
  tug.add(bridgeGlass);

  const bridgeSnow = new THREE.Mesh(new THREE.BoxGeometry(4.6, 0.24, 4.6), m.snowCap);
  bridgeSnow.position.set(0, 8.1, -1.4);
  tug.add(bridgeSnow);

  // Slanted twin-band Soviet icebreaker smokestack & mast
  const stack = new THREE.Mesh(new THREE.CylinderGeometry(0.74, 0.92, 4.4, 12), opts.accentMat);
  stack.position.set(0, 6.9, 2.4);
  stack.rotation.x = -0.14;
  tug.add(stack);
  const stackCap = new THREE.Mesh(new THREE.CylinderGeometry(0.78, 0.78, 0.72, 12), m.darkSteel);
  stackCap.position.set(0, 9.1, 2.1);
  stackCap.rotation.x = -0.14;
  tug.add(stackCap);

  const mast = new THREE.Mesh(new THREE.CylinderGeometry(0.11, 0.18, 4.8, 8), m.gunmetal);
  mast.position.set(0, 10.4, -1.6);
  tug.add(mast);
  const beacon = new THREE.Mesh(new THREE.SphereGeometry(0.3, 8, 8), m.navRedGlow);
  beacon.position.set(0, 12.85, -1.6);
  tug.add(beacon);

  return tug;
}

// =============================================================================
// 2. ARCHITECTURAL DETAIL ENHANCERS (BUILDINGS ACROSS ALL 3 LEVELS)
// =============================================================================

export function createCityBlockDetails(opts: {
  cx: number;
  cz: number;
  w: number;
  d: number;
  height: number;
  style: 'brick' | 'plaster' | 'office' | 'warehouse';
  trimMat: THREE.Material;
  penthouseMat: THREE.Material;
  woodMat: THREE.Material;
  awningMat: THREE.Material;
  beaconMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const g = new THREE.Group();
  g.position.set(opts.cx, 0, opts.cz);

  const { w, d, height, style } = opts;
  // Deterministic architectural seed per building footprint for consistent modular variety
  const seed = Math.abs(Math.round(opts.cx * 13 + opts.cz * 7 + w * 3 + d * 5));
  const variant = seed % 4;
  const alongX = w >= d;

  // 1) Hollow framed rooftop parapet walls + corner cap blocks
  const paraH = style === 'office' ? 0.95 : 0.78;
  const paraT = 0.44;
  const northPara = new THREE.Mesh(new THREE.BoxGeometry(w + 0.4, paraH, paraT), opts.trimMat);
  northPara.position.set(0, height + paraH / 2 - 0.08, -d / 2);
  g.add(northPara);
  const southPara = northPara.clone();
  southPara.position.z = d / 2;
  g.add(southPara);
  const westPara = new THREE.Mesh(new THREE.BoxGeometry(paraT, paraH, d + 0.4), opts.trimMat);
  westPara.position.set(-w / 2, height + paraH / 2 - 0.08, 0);
  g.add(westPara);
  const eastPara = westPara.clone();
  eastPara.position.x = w / 2;
  g.add(eastPara);

  // 2) Architectural corner pilasters & intermediate vertical facade mullions
  const pilasterW = style === 'office' ? 0.58 : 0.44;
  const pilasterMat = style === 'office' ? m.gunmetal : opts.trimMat;
  for (const sx of [-1, 1]) {
    for (const sz of [-1, 1]) {
      const pilaster = new THREE.Mesh(
        new THREE.BoxGeometry(pilasterW, height + 0.15, pilasterW),
        pilasterMat,
      );
      pilaster.position.set(sx * (w / 2 + 0.04), height / 2, sz * (d / 2 + 0.04));
      g.add(pilaster);
    }
  }
  // Office towers & wide warehouses get intermediate rhythmic structural bays/fins
  if ((style === 'office' || style === 'warehouse') && w >= 18) {
    const finCount = Math.min(5, Math.floor(w / 9));
    for (let i = 1; i < finCount; i++) {
      const fx = -w / 2 + (w * i) / finCount;
      for (const sz of [-1, 1]) {
        const fin = new THREE.Mesh(
          new THREE.BoxGeometry(style === 'office' ? 0.28 : 0.42, height, 0.26),
          style === 'office' ? m.gunmetal : m.darkSteel,
        );
        fin.position.set(fx, height / 2, sz * (d / 2 + 0.08));
        g.add(fin);
      }
    }
  }

  // 3) Ground-floor belt course & mid-story horizontal cornice ledges
  const belt = new THREE.Mesh(new THREE.BoxGeometry(w + 0.48, 0.38, d + 0.48), opts.trimMat);
  belt.position.set(0, 3.85, 0);
  g.add(belt);

  if (height >= 14) {
    const midLedge = new THREE.Mesh(new THREE.BoxGeometry(w + 0.44, 0.28, d + 0.44), opts.trimMat);
    midLedge.position.set(0, height * 0.56, 0);
    g.add(midLedge);
  }

  // 4) Modular Facade Attachments (all elevated >= 3.45m so sidewalks & alleys stay 100% clear!)
  if (style === 'brick' || style === 'plaster') {
    // Storefront pitched awnings with steel support struts
    if (w >= 12 && d >= 12) {
      const awningLen = Math.min(w * 0.54, 11.2);
      for (const sz of [-1, 1]) {
        const awning = new THREE.Mesh(new THREE.BoxGeometry(awningLen, 0.14, 1.32), opts.awningMat);
        awning.position.set(0, 3.55, sz * (d / 2 + 0.6));
        awning.rotation.x = sz * 0.24;
        g.add(awning);

        for (const ax of [-awningLen * 0.42, awningLen * 0.42]) {
          const rod = new THREE.Mesh(new THREE.CylinderGeometry(0.03, 0.03, 1.15, 5), m.darkSteel);
          rod.position.set(ax, 3.92, sz * (d / 2 + 0.42));
          rod.rotation.x = sz * -0.78;
          g.add(rod);
        }
      }
    }

    // Module A: Multi-story Wrought-Iron Fire Escape with zig-zag staircases (on even brick/plaster blocks)
    if (height >= 12 && variant % 2 === 0) {
      const feGroup = new THREE.Group();
      const floors = Math.min(3, Math.floor((height - 4.2) / 3.4));
      for (let f = 0; f < floors; f++) {
        const fy = 4.35 + f * 3.35;
        const landing = new THREE.Mesh(
          getCachedGeom('fe_landing', () => new THREE.BoxGeometry(3.4, 0.1, 0.92)),
          m.darkSteel,
        );
        landing.position.set(0, fy, 0.46);
        feGroup.add(landing);

        const railFront = new THREE.Mesh(
          getCachedGeom('fe_railf', () => new THREE.BoxGeometry(3.4, 0.08, 0.06)),
          m.darkSteel,
        );
        railFront.position.set(0, fy + 0.92, 0.9);
        feGroup.add(railFront);

        for (const rx of [-1.66, -0.55, 0.55, 1.66]) {
          const post = new THREE.Mesh(
            getCachedGeom('fe_post', () => new THREE.BoxGeometry(0.06, 0.92, 0.06)),
            m.darkSteel,
          );
          post.position.set(rx, fy + 0.46, 0.9);
          feGroup.add(post);
        }

        // Diagonal iron stair flight connecting to floor above
        if (f < floors - 1) {
          const stair = new THREE.Mesh(
            getCachedGeom('fe_stair', () => new THREE.BoxGeometry(0.54, 0.1, 4.1)),
            m.darkSteel,
          );
          stair.position.set(0, fy + 1.68, 0.52);
          stair.rotation.y = Math.PI / 2;
          stair.rotation.x = f % 2 === 0 ? -0.92 : 0.92;
          feGroup.add(stair);
        }
      }
      // Attach on the primary street-facing wall
      if (alongX) {
        feGroup.position.set((seed % 3 - 1) * Math.min(w * 0.22, 4), 0, d / 2);
      } else {
        feGroup.rotation.y = Math.PI / 2;
        feGroup.position.set(w / 2, 0, (seed % 3 - 1) * Math.min(d * 0.22, 4));
      }
      g.add(feGroup);
    }

    // Module B: Cantilevered Concrete Apartment Balconies with metal railings & terracotta planters
    if (height >= 12 && variant % 2 === 1) {
      const balcCols = alongX ? Math.min(3, Math.max(1, Math.floor(w / 8.5))) : Math.min(3, Math.max(1, Math.floor(d / 8.5)));
      const balcFloors = Math.min(3, Math.floor((height - 4.4) / 3.5));
      for (let f = 0; f < balcFloors; f++) {
        const by = 4.5 + f * 3.45;
        for (let c = 0; c < balcCols; c++) {
          const balc = new THREE.Group();
          const slab = new THREE.Mesh(
            getCachedGeom('balc_slab', () => new THREE.BoxGeometry(2.85, 0.18, 0.88)),
            opts.trimMat,
          );
          slab.position.set(0, 0, 0.44);
          balc.add(slab);

          const topRail = new THREE.Mesh(
            getCachedGeom('balc_rail', () => new THREE.BoxGeometry(2.85, 0.08, 0.06)),
            m.darkSteel,
          );
          topRail.position.set(0, 0.95, 0.85);
          balc.add(topRail);

          for (const px of [-1.36, -0.45, 0.45, 1.36]) {
            const p = new THREE.Mesh(
              getCachedGeom('balc_post', () => new THREE.BoxGeometry(0.06, 0.9, 0.06)),
              m.darkSteel,
            );
            p.position.set(px, 0.48, 0.85);
            balc.add(p);
          }

          if ((f + c + seed) % 2 === 0) {
            const planter = new THREE.Mesh(
              getCachedGeom('balc_planter', () => new THREE.BoxGeometry(0.95, 0.26, 0.26)),
              m.terracotta,
            );
            planter.position.set(0, 0.22, 0.66);
            balc.add(planter);
          }

          const span = (alongX ? w : d) - 5.5;
          const pos = balcCols === 1 ? 0 : -span / 2 + (span * c) / (balcCols - 1);
          if (alongX) {
            balc.position.set(pos, by, d / 2);
          } else {
            balc.rotation.y = Math.PI / 2;
            balc.position.set(w / 2, by, pos);
          }
          g.add(balc);
        }
      }
    }

    // Module C: Wall-mounted Exterior AC Condenser Cages (y >= 4.9m)
    const acCount = Math.min(3, Math.max(1, Math.floor(height / 5)));
    for (let i = 0; i < acCount; i++) {
      const ac = new THREE.Mesh(
        getCachedGeom('wall_ac', () => new THREE.BoxGeometry(0.76, 0.56, 0.44)),
        m.aluminum,
      );
      ac.position.set(-w / 2 + 2.6 + i * 3.8, 5.1 + (i % 2) * 3.4, -d / 2 - 0.22);
      if (Math.abs(ac.position.x) < w / 2 - 1.2) {
        g.add(ac);
      }
    }
  }

  // Module D: Illuminated Vertical Blade Signage on street-facing corners (brick/plaster/office)
  if (style !== 'warehouse' && height >= 11 && w >= 12 && d >= 12 && seed % 3 !== 2) {
    const bladeCatalog: { text: string; bg: string; border: string; txt: string; em: number }[] = [
      { text: 'HOTEL', bg: '#16283e', border: '#38bdf8', txt: '#e0f2fe', em: 0x0ea5e9 },
      { text: 'MARKET', bg: '#3b1515', border: '#f59e0b', txt: '#fef3c7', em: 0xd97706 },
      { text: 'PHARMA', bg: '#12382b', border: '#34d399', txt: '#d1fae5', em: 0x10b981 },
      { text: 'METRO', bg: '#1f2338', border: '#f97316', txt: '#ffedd5', em: 0xea580c },
      { text: 'BANK', bg: '#22262e', border: '#eab308', txt: '#fef08a', em: 0xca8a04 },
    ];
    const spec = bladeCatalog[seed % bladeCatalog.length];
    const bladeMat = getSignMaterial({
      key: `blade_${spec.text}`,
      lines: [spec.text],
      bg: spec.bg,
      border: spec.border,
      textColor: spec.txt,
      accent: spec.border,
      emissive: spec.em,
      emissiveIntensity: 0.72,
      vertical: true,
    });

    const bladeGroup = new THREE.Group();
    const panel = new THREE.Mesh(
      getCachedGeom('blade_panel', () => new THREE.BoxGeometry(0.22, 4.2, 1.05)),
      bladeMat,
    );
    panel.position.set(0, 0, 0.72);
    bladeGroup.add(panel);
    for (const by of [-1.45, 1.45]) {
      const bracket = new THREE.Mesh(
        getCachedGeom('blade_brkt', () => new THREE.BoxGeometry(0.14, 0.14, 0.75)),
        m.darkSteel,
      );
      bracket.position.set(0, by, 0.36);
      bladeGroup.add(bracket);
    }
    const signY = Math.min(height - 3.0, 7.6);
    if (alongX) {
      bladeGroup.position.set(w * 0.32, signY, d / 2);
    } else {
      bladeGroup.rotation.y = Math.PI / 2;
      bladeGroup.position.set(w / 2, signY, d * 0.32);
    }
    g.add(bladeGroup);
  }

  // Module E: Warehouse Corrugated Roll-Up Bay Shutters & Safety Bollard Trim
  if (style === 'warehouse' && w >= 16) {
    const bayMat = m.aluminum;
    for (const bx of [-w * 0.22, w * 0.22]) {
      const shutter = new THREE.Mesh(new THREE.BoxGeometry(4.6, 3.8, 0.16), bayMat);
      shutter.position.set(bx, 1.95, d / 2 + 0.08);
      g.add(shutter);

      const header = new THREE.Mesh(new THREE.BoxGeometry(5.1, 0.35, 0.24), m.hazardYellow);
      header.position.set(bx, 4.02, d / 2 + 0.1);
      g.add(header);
    }
  }

  // 5) Exterior vertical steel drainpipes
  for (const sx of [-1, 1]) {
    if (sx === -1 && variant % 2 === 0) continue;
    const drainPipe = new THREE.Mesh(
      new THREE.CylinderGeometry(0.09, 0.09, height, 6),
      m.gunmetal,
    );
    drainPipe.position.set(sx * (w / 2 + 0.14), height / 2, d / 2 - 1.4);
    g.add(drainPipe);
  }

  // 6) Modular Rooftop Structures (varied per style + building seed!)
  if (w >= 11 && d >= 11) {
    if (style === 'warehouse') {
      // Sawtooth industrial skylight roof monitors + spinning roof turbine vents
      const monitorCount = Math.min(3, Math.max(2, Math.floor(d / 10)));
      const monW = Math.min(w * 0.78, 22);
      for (let i = 0; i < monitorCount; i++) {
        const mz = -d * 0.28 + (d * 0.56 * i) / Math.max(1, monitorCount - 1);
        const monitor = new THREE.Mesh(new THREE.BoxGeometry(monW, 1.8, 3.2), m.gunmetal);
        monitor.position.set(0, height + 0.9, mz);
        monitor.castShadow = true;
        g.add(monitor);

        const skylight = new THREE.Mesh(new THREE.BoxGeometry(monW - 0.6, 1.15, 0.14), m.glassTinted);
        skylight.position.set(0, height + 0.95, mz + 1.62);
        g.add(skylight);
      }
      for (const vx of [-w * 0.26, 0, w * 0.26]) {
        const ventBase = new THREE.Mesh(new THREE.CylinderGeometry(0.38, 0.45, 0.7, 8), m.aluminum);
        ventBase.position.set(vx, height + 0.35, -d * 0.36);
        g.add(ventBase);
        const ventCap = new THREE.Mesh(new THREE.SphereGeometry(0.46, 10, 8), m.aluminum);
        ventCap.position.set(vx, height + 0.95, -d * 0.36);
        g.add(ventCap);
      }
    } else {
      // Penthouse / mechanical stair bulkhead
      const phW = Math.min(w * 0.46, 10.5);
      const phD = Math.min(d * 0.44, 9.5);
      const phH = style === 'office' ? 3.8 : 2.55;
      const phOffX = variant % 2 === 0 ? w * 0.12 : -w * 0.12;
      const phOffZ = variant >= 2 ? d * 0.1 : -d * 0.12;

      const penthouse = new THREE.Mesh(new THREE.BoxGeometry(phW, phH, phD), opts.penthouseMat);
      penthouse.position.set(phOffX, height + phH / 2, phOffZ);
      penthouse.castShadow = true;
      g.add(penthouse);

      const phCap = new THREE.Mesh(new THREE.BoxGeometry(phW + 0.38, 0.26, phD + 0.38), opts.trimMat);
      phCap.position.set(phOffX, height + phH + 0.12, phOffZ);
      g.add(phCap);

      // Twin rooftop HVAC condenser units with circular fan shrouds
      for (let i = 0; i < 2; i++) {
        const hx = -phOffX * 0.9 + (i - 0.5) * 2.55;
        const hz = -phOffZ * 0.85;
        const hvac = new THREE.Mesh(new THREE.BoxGeometry(1.95, 1.25, 1.85), m.gunmetal);
        hvac.position.set(hx, height + 0.62, hz);
        g.add(hvac);
        const fanRing = new THREE.Mesh(new THREE.CylinderGeometry(0.62, 0.62, 0.16, 12), m.darkSteel);
        fanRing.position.set(hx, height + 1.32, hz);
        g.add(fanRing);
      }

      if (style === 'brick' || style === 'plaster') {
        if (variant === 0 || variant === 2) {
          // Variant A: Classic 4-legged wooden rooftop water tower with iron bands & conical cap
          const tx = -phOffX;
          const tz = phOffZ;
          for (const [lx, lz] of [[-0.85, -0.85], [0.85, -0.85], [-0.85, 0.85], [0.85, 0.85]]) {
            const leg = new THREE.Mesh(new THREE.BoxGeometry(0.18, 2.1, 0.18), m.darkSteel);
            leg.position.set(tx + lx, height + 1.05, tz + lz);
            g.add(leg);
          }
          const barrel = new THREE.Mesh(new THREE.CylinderGeometry(1.45, 1.5, 2.5, 12), opts.woodMat);
          barrel.position.set(tx, height + 3.25, tz);
          barrel.castShadow = true;
          g.add(barrel);
          for (const by of [2.6, 3.3, 3.9]) {
            const band = new THREE.Mesh(new THREE.CylinderGeometry(1.52, 1.52, 0.1, 12), m.darkSteel);
            band.position.set(tx, height + by, tz);
            g.add(band);
          }
          const coneRoof = new THREE.Mesh(new THREE.ConeGeometry(1.68, 0.95, 12), m.gunmetal);
          coneRoof.position.set(tx, height + 4.95, tz);
          g.add(coneRoof);
        } else {
          // Variant B: Steel-truss Rooftop Commercial Billboard with overhead floodlights!
          const bbW = Math.min(alongX ? w * 0.62 : d * 0.62, 10.8);
          const bbGroup = new THREE.Group();
          const bbMat = getSignMaterial({
            key: `billboard_${seed % 2}`,
            lines: seed % 2 === 0 ? ['KORSAK TRANSIT', 'PORT TERMINAL • SECTOR 4'] : ['VANGUARD LOGISTICS', 'FREIGHT & MARITIME'],
            bg: seed % 2 === 0 ? '#142338' : '#2e1a14',
            border: seed % 2 === 0 ? '#38bdf8' : '#f59e0b',
            textColor: '#f8fafc',
            accent: seed % 2 === 0 ? '#0284c7' : '#d97706',
            emissive: seed % 2 === 0 ? 0x0ea5e9 : 0xd97706,
            emissiveIntensity: 0.45,
          });

          const board = new THREE.Mesh(new THREE.BoxGeometry(bbW, 3.4, 0.24), bbMat);
          board.position.set(0, 3.2, 0);
          board.castShadow = true;
          bbGroup.add(board);

          for (const sx of [-bbW * 0.36, 0, bbW * 0.36]) {
            const leg = new THREE.Mesh(new THREE.BoxGeometry(0.2, 4.8, 0.2), m.darkSteel);
            leg.position.set(sx, 2.4, -0.18);
            bbGroup.add(leg);
            const brace = new THREE.Mesh(new THREE.BoxGeometry(0.14, 3.6, 0.14), m.darkSteel);
            brace.position.set(sx, 1.5, -1.05);
            brace.rotation.x = 0.56;
            bbGroup.add(brace);
          }

          if (alongX) {
            bbGroup.position.set(0, height, d / 2 - 1.4);
          } else {
            bbGroup.rotation.y = Math.PI / 2;
            bbGroup.position.set(w / 2 - 1.4, height, 0);
          }
          g.add(bbGroup);
        }

        // Brick chimney flue on residential roofs
        const chimney = new THREE.Mesh(new THREE.BoxGeometry(1.15, 2.2, 1.15), opts.trimMat);
        chimney.position.set(w * 0.28, height + 1.1, d * 0.28);
        g.add(chimney);
      } else if (style === 'office') {
        // Stepped modern crown accent + twin microwave relay dishes + communications lattice spire
        const crownBand = new THREE.Mesh(
          new THREE.BoxGeometry(phW + 0.5, 0.22, phD + 0.5),
          variant % 2 === 0 ? m.bladeCyanGlow : m.bladeAmberGlow,
        );
        crownBand.position.set(phOffX, height + phH - 0.35, phOffZ);
        g.add(crownBand);

        const spire = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.22, 6.8, 6), m.gunmetal);
        spire.position.set(phOffX, height + phH + 3.4, phOffZ);
        g.add(spire);

        const beacon = new THREE.Mesh(new THREE.SphereGeometry(0.3, 8, 8), opts.beaconMat);
        beacon.position.set(phOffX, height + phH + 6.95, phOffZ);
        g.add(beacon);

        // Twin rooftop satellite uplink dishes
        for (const dx of [-1.4, 1.4]) {
          const dish = new THREE.Mesh(new THREE.CylinderGeometry(0.95, 0.24, 0.34, 10), m.aluminum);
          dish.position.set(phOffX + dx, height + phH + 0.9, phOffZ + phD * 0.35);
          dish.rotation.x = 0.72;
          g.add(dish);
        }
      }
    }
  }

  return g;
}

export function createSkylineBlockCrown(opts: {
  cx: number;
  cz: number;
  w: number;
  d: number;
  height: number;
  style: 'brick' | 'plaster' | 'office';
  trimMat: THREE.Material;
  beaconMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const g = new THREE.Group();
  g.position.set(opts.cx, opts.height, opts.cz);

  // Stepped setback crown tier for rich metropolis horizon silhouettes
  const tierW = opts.w * 0.68;
  const tierD = opts.d * 0.68;
  const tierH = opts.style === 'office' ? 4.8 : 2.6;
  const tier = new THREE.Mesh(new THREE.BoxGeometry(tierW, tierH, tierD), opts.trimMat);
  tier.position.y = tierH / 2;
  g.add(tier);

  if (opts.height >= 24) {
    const spireH = opts.style === 'office' ? 9.5 : 5.2;
    const spire = new THREE.Mesh(new THREE.CylinderGeometry(0.12, 0.32, spireH, 6), m.gunmetal);
    spire.position.y = tierH + spireH / 2;
    g.add(spire);
    const beacon = new THREE.Mesh(new THREE.SphereGeometry(0.55, 8, 8), opts.beaconMat);
    beacon.position.y = tierH + spireH + 0.4;
    g.add(beacon);
  }
  return g;
}

export function createArcticBunkerDetails(opts: {
  cx: number;
  cz: number;
  w: number;
  d: number;
  height: number;
  style: 'bunker' | 'hangar';
  buttressMat: THREE.Material;
  accentMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const g = new THREE.Group();
  g.position.set(opts.cx, 0, opts.cz);
  const { w, d, height, style } = opts;

  // 1) Heavy snow-capped armored roof cornice lip
  const snowRim = new THREE.Mesh(new THREE.BoxGeometry(w + 0.56, 0.46, d + 0.56), m.snowCap);
  snowRim.position.set(0, height + 0.2, 0);
  g.add(snowRim);

  // 2) Angled blast-resistant concrete buttress ribs along corners & flanks
  const ribH = Math.min(height * 0.85, 7.5);
  for (const sx of [-1, 1]) {
    for (const sz of [-1, 1]) {
      const cornerRib = new THREE.Mesh(new THREE.BoxGeometry(0.72, height, 0.72), opts.buttressMat);
      cornerRib.position.set(sx * (w / 2 + 0.12), height / 2, sz * (d / 2 + 0.12));
      g.add(cornerRib);
    }
  }
  if (w >= 16) {
    for (const rx of [-w * 0.22, w * 0.22]) {
      for (const sz of [-1, 1]) {
        const rib = new THREE.Mesh(new THREE.BoxGeometry(0.65, ribH, 0.55), opts.buttressMat);
        rib.position.set(rx, ribH / 2, sz * (d / 2 + 0.18));
        g.add(rib);
      }
    }
  }

  // 3) Hazard-orange arctic identification stripe along roofline corners
  const idBand = new THREE.Mesh(new THREE.BoxGeometry(w + 0.22, 0.28, d + 0.22), opts.accentMat);
  idBand.position.set(0, height - 0.45, 0);
  g.add(idBand);

  // 4) Rooftop insulated exhaust stacks, hooded vent housing & comms dish
  if (w >= 13 && d >= 13) {
    const ventBox = new THREE.Mesh(new THREE.BoxGeometry(3.4, 1.75, 2.8), m.gunmetal);
    ventBox.position.set(-w * 0.18, height + 1.05, d * 0.14);
    ventBox.castShadow = true;
    g.add(ventBox);

    const ventSnow = new THREE.Mesh(new THREE.BoxGeometry(3.55, 0.22, 2.95), m.snowCap);
    ventSnow.position.set(-w * 0.18, height + 2.02, d * 0.14);
    g.add(ventSnow);

    for (const ex of [-0.6, 0.6]) {
      const stack = new THREE.Mesh(new THREE.CylinderGeometry(0.28, 0.34, 2.6, 8), m.darkSteel);
      stack.position.set(-w * 0.18 + ex, height + 2.4, d * 0.14 - 2.1);
      g.add(stack);
      const cowl = new THREE.Mesh(new THREE.ConeGeometry(0.45, 0.35, 8), m.gunmetal);
      cowl.position.set(-w * 0.18 + ex, height + 3.85, d * 0.14 - 2.1);
      g.add(cowl);
    }

    const mast = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.15, 6.4, 6), m.gunmetal);
    mast.position.set(w * 0.22, height + 3.2, -d * 0.18);
    g.add(mast);

    if (style === 'bunker') {
      const dish = new THREE.Mesh(new THREE.CylinderGeometry(1.15, 0.25, 0.38, 12), m.snowCap);
      dish.position.set(w * 0.22, height + 4.4, -d * 0.18 + 0.45);
      dish.rotation.x = 0.85;
      g.add(dish);
    }
  }

  return g;
}

export function createDesertCitadelDetails(opts: {
  cx: number;
  cz: number;
  w: number;
  d: number;
  height: number;
  style: 'sandstone' | 'plaster' | 'dam';
  masonryMat: THREE.Material;
  trimMat: THREE.Material;
  dishMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const g = new THREE.Group();
  g.position.set(opts.cx, 0, opts.cz);
  const { w, d, height, style } = opts;

  // 1) Stepped parapet cornice rim
  const cornice = new THREE.Mesh(new THREE.BoxGeometry(w + 0.56, 0.52, d + 0.56), opts.trimMat);
  cornice.position.set(0, height + 0.2, 0);
  g.add(cornice);

  // 2) Authentic sandstone citadel crenellated merlons along roof edges
  const merlonStep = 3.8;
  const countX = Math.min(9, Math.max(3, Math.floor(w / merlonStep)));
  const countZ = Math.min(9, Math.max(3, Math.floor(d / merlonStep)));
  for (let i = 0; i < countX; i++) {
    const mx = -w / 2 + 1.2 + ((w - 2.4) * i) / Math.max(1, countX - 1);
    for (const sz of [-d / 2, d / 2]) {
      const merlon = new THREE.Mesh(new THREE.BoxGeometry(1.25, 0.72, 0.48), opts.trimMat);
      merlon.position.set(mx, height + 0.78, sz);
      g.add(merlon);
    }
  }
  for (let i = 1; i < countZ - 1; i++) {
    const mz = -d / 2 + 1.2 + ((d - 2.4) * i) / Math.max(1, countZ - 1);
    for (const sx of [-w / 2, w / 2]) {
      const merlon = new THREE.Mesh(new THREE.BoxGeometry(0.48, 0.72, 1.25), opts.trimMat);
      merlon.position.set(sx, height + 0.78, mz);
      g.add(merlon);
    }
  }

  // 3) Traditional protruding cedar timber roof joists beneath cornice (sandstone/plaster)
  if (style !== 'dam') {
    const beamCount = Math.min(8, Math.max(3, Math.floor(w / 4.2)));
    for (let i = 0; i < beamCount; i++) {
      const bx = -w / 2 + 1.8 + ((w - 3.6) * i) / Math.max(1, beamCount - 1);
      const beam = new THREE.Mesh(new THREE.BoxGeometry(0.22, 0.22, d + 1.05), m.woodPlank);
      beam.position.set(bx, height - 0.65, 0);
      g.add(beam);
    }
  }

  // 4) Corner tapered sandstone pilasters
  for (const sx of [-1, 1]) {
    for (const sz of [-1, 1]) {
      const pilaster = new THREE.Mesh(new THREE.BoxGeometry(0.66, height, 0.66), opts.trimMat);
      pilaster.position.set(sx * (w / 2 + 0.08), height / 2, sz * (d / 2 + 0.08));
      g.add(pilaster);
    }
  }

  // 5) Rooftop domed cupola + satellite uplink dish + thermal solar heater
  if (w >= 13 && d >= 13) {
    const cupW = Math.min(w * 0.36, 7.6);
    const cupD = Math.min(d * 0.36, 7.6);
    const cupola = new THREE.Mesh(new THREE.BoxGeometry(cupW, 2.35, cupD), opts.masonryMat);
    cupola.position.set(w * 0.14, height + 1.35, -d * 0.14);
    cupola.castShadow = true;
    g.add(cupola);

    if (style !== 'dam') {
      const dome = new THREE.Mesh(
        new THREE.SphereGeometry(Math.min(cupW, cupD) * 0.42, 14, 8, 0, Math.PI * 2, 0, Math.PI / 2),
        opts.trimMat,
      );
      dome.position.set(w * 0.14, height + 2.5, -d * 0.14);
      g.add(dome);
    }

    // Satellite dish with tripod mast
    const dishPost = new THREE.Mesh(new THREE.CylinderGeometry(0.14, 0.2, 1.3, 6), m.darkSteel);
    dishPost.position.set(-w * 0.18, height + 0.9, d * 0.16);
    g.add(dishPost);
    const satDish = new THREE.Mesh(new THREE.CylinderGeometry(1.45, 0.28, 0.42, 12), opts.dishMat);
    satDish.rotation.x = 0.68;
    satDish.position.set(-w * 0.18, height + 1.75, d * 0.16);
    g.add(satDish);
  }

  return g;
}

// =============================================================================
// 3. INDUSTRIAL, MILITARY & STREET-LEVEL PROPS
// =============================================================================

export function createDetailedStreetLamp(opts: {
  height: number;
  armDirX: number;
  armDirZ: number;
  poleMat: THREE.Material;
  glowMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const lg = new THREE.Group();
  const { height, armDirX, armDirZ } = opts;
  const angle = Math.atan2(armDirX, armDirZ);

  // Fluted octagonal concrete/steel base pedestal
  const plinth = new THREE.Mesh(
    getCachedGeom('lamp_plinth', () => new THREE.CylinderGeometry(0.24, 0.32, 0.85, 8)),
    m.darkSteel,
  );
  plinth.position.y = 0.42;
  lg.add(plinth);

  // Tapered vertical mast
  const pole = new THREE.Mesh(
    getCachedGeom(`lamp_pole_${height}`, () => new THREE.CylinderGeometry(0.09, 0.15, height, 8)),
    opts.poleMat,
  );
  pole.position.y = height / 2;
  lg.add(pole);

  // Gusseted cantilever arm + diagonal support brace
  const armLen = 1.95;
  const arm = new THREE.Mesh(
    getCachedGeom('lamp_arm', () => new THREE.BoxGeometry(armLen, 0.12, 0.12)),
    opts.poleMat,
  );
  arm.rotation.y = angle + Math.PI / 2;
  arm.position.set(armDirX * (armLen * 0.48), height - 0.08, armDirZ * (armLen * 0.48));
  lg.add(arm);

  const brace = new THREE.Mesh(
    getCachedGeom('lamp_brace', () => new THREE.BoxGeometry(1.05, 0.07, 0.07)),
    opts.poleMat,
  );
  brace.rotation.y = angle + Math.PI / 2;
  brace.rotation.z = 0.65;
  brace.position.set(armDirX * 0.42, height - 0.45, armDirZ * 0.42);
  lg.add(brace);

  // Hooded cobra-head luminaire housing + underside glowing glass diffuser
  const hood = new THREE.Mesh(
    getCachedGeom('lamp_hood', () => new THREE.BoxGeometry(0.84, 0.16, 0.42)),
    m.darkSteel,
  );
  hood.rotation.y = angle + Math.PI / 2;
  hood.position.set(armDirX * (armLen - 0.15), height - 0.06, armDirZ * (armLen - 0.15));
  lg.add(hood);

  const diffuser = new THREE.Mesh(
    getCachedGeom('lamp_diffuser', () => new THREE.BoxGeometry(0.68, 0.08, 0.3)),
    opts.glowMat,
  );
  diffuser.rotation.y = angle + Math.PI / 2;
  diffuser.position.set(armDirX * (armLen - 0.15), height - 0.16, armDirZ * (armLen - 0.15));
  lg.add(diffuser);

  return lg;
}

export function createDetailedStorageTank(opts: {
  radius: number;
  height: number;
  tankMat: THREE.Material;
  domeMat: THREE.Material;
  bandMat?: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const tg = new THREE.Group();
  const { radius, height } = opts;

  // Concrete ring foundation plinth
  const basePad = new THREE.Mesh(
    new THREE.CylinderGeometry(radius + 0.35, radius + 0.5, 0.45, 20),
    m.darkSteel,
  );
  basePad.position.y = 0.22;
  tg.add(basePad);

  // Main cylindrical pressurized vessel
  const cyl = new THREE.Mesh(new THREE.CylinderGeometry(radius, radius, height, 20), opts.tankMat);
  cyl.position.y = height / 2;
  cyl.castShadow = true;
  cyl.receiveShadow = true;
  tg.add(cyl);

  // Horizontal structural stiffening rib bands
  for (const frac of [0.28, 0.62, 0.94]) {
    const ring = new THREE.Mesh(
      new THREE.CylinderGeometry(radius + 0.09, radius + 0.09, 0.22, 20),
      frac === 0.62 && opts.bandMat ? opts.bandMat : m.gunmetal,
    );
    ring.position.y = height * frac;
    tg.add(ring);
  }

  // Hemispherical top dome + pressure relief vent stack
  const dome = new THREE.Mesh(
    new THREE.SphereGeometry(radius, 20, 10, 0, Math.PI * 2, 0, Math.PI / 2),
    opts.domeMat,
  );
  dome.position.y = height;
  tg.add(dome);

  const ventValve = new THREE.Mesh(new THREE.CylinderGeometry(0.32, 0.42, 0.85, 8), m.darkSteel);
  ventValve.position.y = height + radius * 0.92;
  tg.add(ventValve);

  // Top perimeter guardrail ring around dome crown
  const guardRail = new THREE.Mesh(new THREE.TorusGeometry(radius * 0.72, 0.055, 6, 20), m.hazardYellow);
  guardRail.rotation.x = Math.PI / 2;
  guardRail.position.y = height + radius * 0.74;
  tg.add(guardRail);

  // Side vertical steel access ladder with rungs
  const lx = radius + 0.14;
  for (const lz of [-0.26, 0.26]) {
    const rail = new THREE.Mesh(new THREE.BoxGeometry(0.07, height, 0.07), m.darkSteel);
    rail.position.set(lx, height / 2, lz);
    tg.add(rail);
  }
  const rungCount = Math.floor(height / 0.55);
  for (let i = 1; i <= rungCount; i++) {
    const rung = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.05, 0.52), m.hazardYellow);
    rung.position.set(lx, i * 0.55, 0);
    tg.add(rung);
  }

  // Ground-level intake manifold elbow pipe
  const pipe = new THREE.Mesh(new THREE.CylinderGeometry(0.26, 0.26, 1.35, 8).rotateZ(Math.PI / 2), m.gunmetal);
  pipe.position.set(-radius - 0.45, 1.15, 0);
  tg.add(pipe);

  return tg;
}

export function createDetailedWatchtowerFrame(opts: {
  height: number;
  halfSpan: number;
  steelMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const wg = new THREE.Group();
  const { height, halfSpan } = opts;

  // Cross-braced steel X-trusses between the 4 corner support legs
  const diagLen = Math.hypot(halfSpan * 2, height * 0.82);
  const diagAng = Math.atan2(height * 0.82, halfSpan * 2);
  for (const side of [-1, 1]) {
    for (const dir of [-1, 1]) {
      // North/South face X-braces
      const braceZ = new THREE.Mesh(new THREE.BoxGeometry(diagLen, 0.14, 0.14), opts.steelMat);
      braceZ.position.set(0, height * 0.48, side * halfSpan);
      braceZ.rotation.z = dir * diagAng;
      wg.add(braceZ);

      // East/West face X-braces
      const braceX = new THREE.Mesh(new THREE.BoxGeometry(0.14, 0.14, diagLen), opts.steelMat);
      braceX.position.set(side * halfSpan, height * 0.48, 0);
      braceX.rotation.x = dir * diagAng;
      wg.add(braceX);
    }
  }

  // Vertical access ladder up the +X corner post
  const rungCount = Math.floor(height / 0.48);
  for (let i = 1; i <= rungCount; i++) {
    const rung = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.05, 0.65), m.hazardYellow);
    rung.position.set(halfSpan + 0.18, i * 0.48, 0);
    wg.add(rung);
  }

  // Corner roof support struts & floodlight pods under eaves
  for (const dx of [-halfSpan, halfSpan]) {
    for (const dz of [-halfSpan, halfSpan]) {
      const post = new THREE.Mesh(new THREE.BoxGeometry(0.24, 2.35, 0.24), opts.steelMat);
      post.position.set(dx, height + 2.0, dz);
      wg.add(post);

      const pod = new THREE.Mesh(new THREE.BoxGeometry(0.32, 0.18, 0.22), m.headlightGlow);
      pod.position.set(dx * 1.08, height + 3.05, dz * 1.08);
      wg.add(pod);
    }
  }

  return wg;
}

export function createDetailedBazaarStall(opts: {
  awningMat: THREE.Material;
  woodMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const stall = new THREE.Group();

  // 4 timber posts with diagonal knee braces
  for (const [px, pz] of [[-1.6, -0.92], [1.6, -0.92], [-1.6, 0.92], [1.6, 0.92]]) {
    const post = new THREE.Mesh(new THREE.CylinderGeometry(0.065, 0.08, 2.85, 6), opts.woodMat);
    post.position.set(px, 1.42, pz);
    post.castShadow = true;
    stall.add(post);
  }

  // Sloped fabric awning roof + front hanging valance skirt
  const roof = new THREE.Mesh(new THREE.BoxGeometry(3.8, 0.12, 2.38), opts.awningMat);
  roof.position.set(0, 2.88, 0);
  roof.rotation.x = 0.15;
  roof.castShadow = true;
  stall.add(roof);

  const valance = new THREE.Mesh(new THREE.BoxGeometry(3.78, 0.34, 0.06), opts.awningMat);
  valance.position.set(0, 2.58, 1.15);
  stall.add(valance);

  // Wooden merchant counter + stacked goods (terracotta amphora jars, spice crates, rolled carpets)
  const counter = new THREE.Mesh(new THREE.BoxGeometry(3.15, 0.95, 1.12), opts.woodMat);
  counter.position.set(0, 0.48, 0.22);
  counter.castShadow = true;
  stall.add(counter);

  for (const jx of [-1.05, -0.62]) {
    const jar = new THREE.Mesh(new THREE.CylinderGeometry(0.14, 0.2, 0.56, 10), m.terracotta);
    jar.position.set(jx, 1.24, 0.26);
    stall.add(jar);
  }
  for (const rx of [0.35, 0.65, 0.95]) {
    const rug = new THREE.Mesh(new THREE.CylinderGeometry(0.11, 0.11, 0.95, 8).rotateX(Math.PI / 2), opts.awningMat);
    rug.position.set(rx, 1.07, 0.2);
    stall.add(rug);
  }

  // Hanging brass merchant lanterns beneath canopy corners
  for (const lx of [-1.3, 1.3]) {
    const lantern = new THREE.Mesh(new THREE.CylinderGeometry(0.09, 0.12, 0.28, 6), m.amberGlow);
    lantern.position.set(lx, 2.42, 0.92);
    stall.add(lantern);
  }

  return stall;
}

export function createDetailedDumpster(bodyMat: THREE.Material): THREE.Group {
  const m = getSharedMats();
  const dg = new THREE.Group();

  // Main ribbed steel skip body
  const bin = new THREE.Mesh(new THREE.BoxGeometry(2.34, 1.16, 1.44), bodyMat);
  bin.position.set(0, 0.72, 0);
  bin.castShadow = true;
  bin.receiveShadow = true;
  dg.add(bin);

  // Horizontal reinforcement ribs + top collar rim
  const rim = new THREE.Mesh(new THREE.BoxGeometry(2.44, 0.12, 1.54), m.darkSteel);
  rim.position.set(0, 1.28, 0);
  dg.add(rim);

  for (const rx of [-0.68, 0, 0.68]) {
    const rib = new THREE.Mesh(new THREE.BoxGeometry(0.09, 1.12, 1.5), m.darkSteel);
    rib.position.set(rx, 0.72, 0);
    dg.add(rib);
  }

  // Twin sloped polymer lids with grab handles
  for (const lx of [-0.58, 0.58]) {
    const lid = new THREE.Mesh(new THREE.BoxGeometry(1.12, 0.1, 1.52), m.rubber);
    lid.position.set(lx, 1.38, 0);
    lid.rotation.x = 0.08;
    dg.add(lid);
  }

  // Side forklift sleeves & 4 bottom caster wheels
  for (const sx of [-1.22, 1.22]) {
    const pocket = new THREE.Mesh(new THREE.BoxGeometry(0.18, 0.24, 0.62), m.gunmetal);
    pocket.position.set(sx, 0.68, 0);
    dg.add(pocket);
  }
  for (const [cx, cz] of [[-0.9, -0.52], [0.9, -0.52], [-0.9, 0.52], [0.9, 0.52]]) {
    const caster = new THREE.Mesh(new THREE.CylinderGeometry(0.11, 0.11, 0.08, 8).rotateZ(Math.PI / 2), m.rubber);
    caster.position.set(cx, 0.11, cz);
    dg.add(caster);
  }

  // Clustered black garbage bags resting alongside the dumpster
  const bag1 = new THREE.Mesh(new THREE.DodecahedronGeometry(0.32, 1), m.trashBag);
  bag1.scale.set(1.0, 0.82, 1.0);
  bag1.position.set(1.42, 0.26, 0.25);
  dg.add(bag1);

  return dg;
}

export function createDetailedSandbagCrest(w: number, d: number, sandbagMat: THREE.Material): THREE.Group {
  const g = new THREE.Group();
  const alongX = w >= d;
  const span = alongX ? w : d;
  const bagLen = 0.78;
  const count = Math.max(2, Math.floor(span / bagLen));
  const bagGeom = getCachedGeom('sandbag_bolster', () => {
    const c = new THREE.CapsuleGeometry(0.18, 0.42, 4, 8);
    c.rotateZ(Math.PI / 2);
    return c;
  });

  for (let i = 0; i < count; i++) {
    const offset = -span / 2 + bagLen * 0.5 + (i * (span - bagLen)) / Math.max(1, count - 1);
    const bag = new THREE.Mesh(bagGeom, sandbagMat);
    if (alongX) {
      bag.position.set(offset, 0.08, (i % 2 === 0 ? 1 : -1) * 0.06);
    } else {
      bag.rotation.y = Math.PI / 2;
      bag.position.set((i % 2 === 0 ? 1 : -1) * 0.06, 0.08, offset);
    }
    bag.scale.set(1, 0.72, 1.15);
    g.add(bag);
  }
  return g;
}

export function createDetailedBusStop(opts: {
  adMat: THREE.Material;
  woodMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const bs = new THREE.Group();

  // 4 steel structural posts + pitched overhanging canopy
  for (const [px, pz] of [[-2.25, -0.52], [2.25, -0.52], [-2.25, 0.58], [2.25, 0.58]]) {
    const post = new THREE.Mesh(new THREE.BoxGeometry(0.12, 2.52, 0.12), m.darkSteel);
    post.position.set(px, 1.26, pz);
    bs.add(post);
  }
  const roof = new THREE.Mesh(new THREE.BoxGeometry(4.95, 0.14, 1.75), m.gunmetal);
  roof.position.set(0, 2.58, 0.02);
  roof.rotation.x = 0.07;
  roof.castShadow = true;
  bs.add(roof);

  // Back glass wall with 3 vertical mullions
  const backGlass = new THREE.Mesh(new THREE.BoxGeometry(4.35, 2.15, 0.06), m.glassTinted);
  backGlass.position.set(0, 1.32, 0.56);
  bs.add(backGlass);
  for (const mx of [-0.75, 0.75]) {
    const mullion = new THREE.Mesh(new THREE.BoxGeometry(0.08, 2.38, 0.1), m.darkSteel);
    mullion.position.set(mx, 1.26, 0.56);
    bs.add(mullion);
  }

  // Slatted wooden waiting bench with steel legs & backrest
  const seat = new THREE.Mesh(new THREE.BoxGeometry(3.15, 0.09, 0.48), opts.woodMat);
  seat.position.set(-0.2, 0.52, 0.24);
  bs.add(seat);
  const back = new THREE.Mesh(new THREE.BoxGeometry(3.15, 0.34, 0.07), opts.woodMat);
  back.position.set(-0.2, 0.82, 0.44);
  bs.add(back);
  for (const lx of [-1.45, -0.2, 1.05]) {
    const leg = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.52, 0.42), m.darkSteel);
    leg.position.set(lx, 0.26, 0.24);
    bs.add(leg);
  }

  // Framed illuminated transit ad lightbox on East end
  const adFrame = new THREE.Mesh(new THREE.BoxGeometry(0.24, 2.05, 1.18), m.darkSteel);
  adFrame.position.set(2.26, 1.24, 0.04);
  bs.add(adFrame);
  const adPanel = new THREE.Mesh(new THREE.BoxGeometry(0.28, 1.75, 0.96), opts.adMat);
  adPanel.position.set(2.26, 1.24, 0.04);
  bs.add(adPanel);

  return bs;
}

export function createDetailedCafeSet(opts: {
  tableTopMat: THREE.Material;
  canopyMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const set = new THREE.Group();

  // Bistro round table + weighted base
  const base = new THREE.Mesh(new THREE.CylinderGeometry(0.26, 0.32, 0.08, 10), m.darkSteel);
  base.position.y = 0.04;
  set.add(base);
  const ped = new THREE.Mesh(new THREE.CylinderGeometry(0.055, 0.065, 0.76, 8), m.darkSteel);
  ped.position.y = 0.42;
  set.add(ped);
  const top = new THREE.Mesh(new THREE.CylinderGeometry(0.56, 0.56, 0.06, 14), opts.tableTopMat);
  top.position.y = 0.8;
  top.castShadow = true;
  set.add(top);

  // Market umbrella pole & octagonal canopy
  const pole = new THREE.Mesh(new THREE.CylinderGeometry(0.035, 0.035, 2.38, 6), m.gunmetal);
  pole.position.y = 1.24;
  set.add(pole);
  const canopy = new THREE.Mesh(new THREE.ConeGeometry(1.22, 0.46, 8), opts.canopyMat);
  canopy.position.y = 2.44;
  canopy.castShadow = true;
  set.add(canopy);

  // Two opposing cafe bistro chairs tucked neatly beside table
  for (const dir of [-1, 1]) {
    const chair = new THREE.Group();
    chair.position.set(dir * 0.72, 0, 0);
    const cSeat = new THREE.Mesh(new THREE.CylinderGeometry(0.22, 0.22, 0.05, 10), m.woodPlank);
    cSeat.position.y = 0.46;
    chair.add(cSeat);
    const cBack = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.44, 0.38), m.darkSteel);
    cBack.position.set(dir * 0.2, 0.72, 0);
    chair.add(cBack);
    for (const [lx, lz] of [[-0.14, -0.14], [0.14, -0.14], [-0.14, 0.14], [0.14, 0.14]]) {
      const cLeg = new THREE.Mesh(new THREE.CylinderGeometry(0.02, 0.02, 0.46, 5), m.darkSteel);
      cLeg.position.set(lx, 0.23, lz);
      chair.add(cLeg);
    }
    set.add(chair);
  }

  return set;
}

export function createDetailedPortCrane(opts: {
  craneMat: THREE.Material;
  cabMat: THREE.Material;
  beaconMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const pc = new THREE.Group();

  // 4 Portal legs with bogie rail trucks & diagonal X-truss bracing
  for (const [lx, lz] of [[-1.6, -9.2], [1.6, -9.2], [-1.6, 9.2], [1.6, 9.2]]) {
    const leg = new THREE.Mesh(new THREE.BoxGeometry(1.05, 19.6, 1.05), opts.craneMat);
    leg.position.set(lx, 9.8, lz);
    leg.castShadow = true;
    pc.add(leg);

    const bogie = new THREE.Mesh(new THREE.BoxGeometry(1.45, 0.85, 3.2), m.darkSteel);
    bogie.position.set(lx, 0.45, lz);
    pc.add(bogie);
  }

  // Horizontal portal tie beams & diagonal truss cross-braces
  for (const py of [7.5, 14.5, 19.2]) {
    const tie = new THREE.Mesh(new THREE.BoxGeometry(4.2, 1.1, 19.8), opts.craneMat);
    tie.position.set(0, py, 0);
    pc.add(tie);
  }

  // A-frame apex pylon + tension stay cables supporting cantilevered boom
  for (const sz of [-5.2, 5.2]) {
    const apexLeg = new THREE.Mesh(new THREE.BoxGeometry(0.72, 11.2, 0.72), opts.craneMat);
    apexLeg.position.set(0, 24.5, sz * 0.65);
    apexLeg.rotation.x = sz > 0 ? 0.32 : -0.32;
    pc.add(apexLeg);
  }
  const apexCap = new THREE.Mesh(new THREE.BoxGeometry(2.8, 1.1, 4.4), opts.craneMat);
  apexCap.position.set(0, 29.6, 0);
  pc.add(apexCap);

  // Twin parallel boom girders + steel tension stay rods
  for (const bz of [-1.4, 1.4]) {
    const boom = new THREE.Mesh(new THREE.BoxGeometry(38, 1.35, 0.85), opts.craneMat);
    boom.position.set(11, 20.6, bz);
    boom.castShadow = true;
    pc.add(boom);

    // Forward & aft cable stays from apex to boom tips
    const stayFwd = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.08, 28.5, 6), m.darkSteel);
    stayFwd.position.set(13.5, 25.1, bz);
    stayFwd.rotation.z = 1.24;
    pc.add(stayFwd);

    const stayAft = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.08, 12.2, 6), m.darkSteel);
    stayAft.position.set(-4.2, 25.1, bz);
    stayAft.rotation.z = -0.74;
    pc.add(stayAft);
  }

  // Glazed operator cabin + trolley hoist cables + hanging container spreader bar
  const cab = new THREE.Mesh(new THREE.BoxGeometry(3.4, 2.5, 3.0), opts.cabMat);
  cab.position.set(11, 18.0, 0);
  pc.add(cab);
  const cabGlass = new THREE.Mesh(new THREE.BoxGeometry(3.52, 1.15, 2.4), m.glassTinted);
  cabGlass.position.set(11, 17.85, 0);
  pc.add(cabGlass);

  for (const [cx, cz] of [[18.5, -1.1], [21.5, -1.1], [18.5, 1.1], [21.5, 1.1]]) {
    const cable = new THREE.Mesh(new THREE.CylinderGeometry(0.04, 0.04, 7.6, 5), m.darkSteel);
    cable.position.set(cx, 16.2, cz);
    pc.add(cable);
  }
  const spreader = new THREE.Mesh(new THREE.BoxGeometry(3.6, 0.55, 2.8), m.hazardYellow);
  spreader.position.set(20, 12.2, 0);
  pc.add(spreader);

  const beacon = new THREE.Mesh(new THREE.SphereGeometry(0.46, 8, 8), opts.beaconMat);
  beacon.position.set(29.2, 21.7, 0);
  pc.add(beacon);

  return pc;
}

export function createDetailedRadarDome(opts: {
  radius: number;
  plinthMat: THREE.Material;
  radomeMat: THREE.Material;
  beaconMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const rd = new THREE.Group();
  const { radius } = opts;

  // Heavy octagonal reinforced concrete plinth with corner buttresses
  const plinth = new THREE.Mesh(
    new THREE.CylinderGeometry(radius * 0.92, radius * 1.06, 4.4, 16),
    opts.plinthMat,
  );
  plinth.position.y = 2.2;
  plinth.castShadow = true;
  rd.add(plinth);

  for (let i = 0; i < 8; i++) {
    const ang = (i / 8) * Math.PI * 2;
    const buttress = new THREE.Mesh(new THREE.BoxGeometry(0.95, 4.1, 1.35), m.gunmetal);
    buttress.position.set(Math.cos(ang) * radius * 0.98, 2.05, Math.sin(ang) * radius * 0.98);
    buttress.rotation.y = -ang + Math.PI / 2;
    rd.add(buttress);
  }

  // Collar maintenance catwalk ring around base of radome sphere
  const catwalkRing = new THREE.Mesh(new THREE.TorusGeometry(radius * 0.98, 0.24, 8, 24), m.darkSteel);
  catwalkRing.rotation.x = Math.PI / 2;
  catwalkRing.position.y = 4.45;
  rd.add(catwalkRing);

  // Geodesic composite radome sphere + exterior meridian rib bands
  const dome = new THREE.Mesh(new THREE.IcosahedronGeometry(radius, 2), opts.radomeMat);
  dome.position.y = 4.0 + radius * 0.56;
  dome.castShadow = true;
  rd.add(dome);

  for (let r = 0; r < 3; r++) {
    const rib = new THREE.Mesh(new THREE.TorusGeometry(radius + 0.08, 0.14, 6, 28), m.gunmetal);
    rib.position.y = 4.0 + radius * 0.56;
    rib.rotation.y = (r / 3) * Math.PI;
    rd.add(rib);
  }

  // Lightning mast & red aviation beacon
  const spire = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.16, 2.4, 6), m.gunmetal);
  spire.position.y = 4.0 + radius * 1.62;
  rd.add(spire);
  const beacon = new THREE.Mesh(new THREE.SphereGeometry(0.55, 8, 8), opts.beaconMat);
  beacon.position.y = 4.0 + radius * 1.76;
  rd.add(beacon);

  return rd;
}

export function createDetailedSummitDish(opts: {
  dishMat: THREE.Material;
  beaconMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const sd = new THREE.Group();

  // Heavy turntable steel pedestal + yoke forks
  const ped = new THREE.Mesh(new THREE.CylinderGeometry(3.2, 4.6, 5.2, 14), m.darkSteel);
  ped.position.y = 2.6;
  ped.castShadow = true;
  sd.add(ped);

  for (const sx of [-2.4, 2.4]) {
    const yoke = new THREE.Mesh(new THREE.BoxGeometry(0.95, 4.2, 1.8), m.gunmetal);
    yoke.position.set(sx, 6.4, 0);
    sd.add(yoke);
  }

  // Tilted dish assembly (concave parabolic reflector + backing truss + tripod feed horn)
  const dishPivot = new THREE.Group();
  dishPivot.position.set(0, 8.2, 1.2);
  dishPivot.rotation.set(0.65, 0, -0.22);

  // Parabolic concave dish via LatheGeometry
  const dishGeom = getCachedGeom('summit_parabola', () => {
    const pts: THREE.Vector2[] = [];
    for (let i = 0; i <= 10; i++) {
      const r = 0.6 + (i / 10) * 11.2;
      const y = (r * r) / 36;
      pts.push(new THREE.Vector2(r, y));
    }
    const g = new THREE.LatheGeometry(pts, 24);
    g.computeVertexNormals();
    return g;
  });
  const dishSurfaceMat =
    opts.dishMat instanceof THREE.MeshStandardMaterial ? opts.dishMat.clone() : opts.dishMat;
  if (dishSurfaceMat instanceof THREE.MeshStandardMaterial) {
    dishSurfaceMat.side = THREE.DoubleSide;
  }
  const dishSurface = new THREE.Mesh(dishGeom, dishSurfaceMat);
  dishSurface.castShadow = true;
  dishPivot.add(dishSurface);

  // Structural steel rim ring + backing rib hub
  const rimRing = new THREE.Mesh(new THREE.TorusGeometry(11.8, 0.28, 8, 28), m.gunmetal);
  rimRing.rotation.x = Math.PI / 2;
  rimRing.position.y = 3.88;
  dishPivot.add(rimRing);

  // Quad tripod struts converging on the central sub-reflector & feed emitter
  for (let i = 0; i < 4; i++) {
    const ang = (i / 4) * Math.PI * 2 + Math.PI / 4;
    const strut = new THREE.Mesh(new THREE.CylinderGeometry(0.14, 0.18, 9.6, 6), m.darkSteel);
    strut.position.set(Math.cos(ang) * 4.4, 5.2, Math.sin(ang) * 4.4);
    strut.rotation.z = Math.cos(ang) * 0.68;
    strut.rotation.x = -Math.sin(ang) * 0.68;
    dishPivot.add(strut);
  }

  const subReflector = new THREE.Mesh(new THREE.CylinderGeometry(1.4, 0.7, 0.9, 12), m.gunmetal);
  subReflector.position.y = 9.2;
  dishPivot.add(subReflector);

  const beacon = new THREE.Mesh(new THREE.SphereGeometry(0.5, 8, 8), opts.beaconMat);
  beacon.position.y = 10.1;
  dishPivot.add(beacon);

  sd.add(dishPivot);
  return sd;
}

// =============================================================================
// 4. HIGH-FIDELITY URBAN ENVIRONMENTAL PROPS (REPLACING BASIC PLACEHOLDERS)
// =============================================================================

export function createDetailedDownedDrone(): THREE.Group {
  const m = getSharedMats();
  const dg = new THREE.Group();

  // Beveled carbon-fiber quad-rotor UAV body hull
  const body = new THREE.Mesh(
    getCachedGeom('dd_body', () => new THREE.CylinderGeometry(0.46, 0.56, 0.28, 8)),
    m.charredMetal,
  );
  body.castShadow = true;
  dg.add(body);

  // Cracked underbelly optical gimbal sphere
  const gimbal = new THREE.Mesh(
    getCachedGeom('dd_gimbal', () => new THREE.SphereGeometry(0.18, 10, 8)),
    m.darkSteel,
  );
  gimbal.position.set(0.26, -0.14, 0.16);
  dg.add(gimbal);

  const lens = new THREE.Mesh(
    getCachedGeom('dd_lens', () => new THREE.CylinderGeometry(0.08, 0.08, 0.06, 8).rotateX(Math.PI / 2)),
    m.glassTinted,
  );
  lens.position.set(0.32, -0.14, 0.3);
  dg.add(lens);

  // 4 radial rotor booms (2 intact, 2 snapped/bent at crash angles) + shroud ducts & broken blades
  for (let i = 0; i < 4; i++) {
    const ang = (i / 4) * Math.PI * 2 + Math.PI / 4;
    const broken = i === 1 || i === 3;
    const armLen = broken ? 0.52 : 0.85;
    const arm = new THREE.Mesh(
      getCachedGeom(`dd_arm_${broken ? 'b' : 'i'}`, () => new THREE.BoxGeometry(armLen, 0.07, 0.09)),
      m.darkSteel,
    );
    arm.position.set(Math.cos(ang) * (armLen * 0.62), broken ? -0.06 : 0.02, Math.sin(ang) * (armLen * 0.62));
    arm.rotation.y = -ang;
    if (broken) arm.rotation.z = 0.38;
    dg.add(arm);

    const motorX = Math.cos(ang) * (armLen + 0.14);
    const motorZ = Math.sin(ang) * (armLen + 0.14);
    const shroud = new THREE.Mesh(
      getCachedGeom('dd_shroud', () => new THREE.TorusGeometry(0.24, 0.035, 6, 12).rotateX(Math.PI / 2)),
      broken ? m.rust : m.gunmetal,
    );
    shroud.position.set(motorX, broken ? -0.12 : 0.04, motorZ);
    if (broken) shroud.rotation.x = 0.42;
    dg.add(shroud);

    const prop = new THREE.Mesh(
      getCachedGeom('dd_prop', () => new THREE.BoxGeometry(0.42, 0.02, 0.06)),
      m.rubber,
    );
    prop.position.set(motorX, broken ? -0.11 : 0.06, motorZ);
    prop.rotation.y = ang + 0.5;
    dg.add(prop);
  }

  // Smoldering exposed lithium battery cell embers
  const ember = new THREE.Mesh(
    getCachedGeom('dd_ember', () => new THREE.BoxGeometry(0.32, 0.14, 0.24)),
    m.emberGlow,
  );
  ember.position.set(-0.14, 0.16, -0.08);
  dg.add(ember);

  return dg;
}

export function createDetailedStagingCanopy(opts: {
  canvasMat: THREE.Material;
  beaconMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const tent = new THREE.Group();

  // 4 telescoping steel frame legs + cross-eaves + pitched peaked gable roof
  for (const [px, pz] of [[-1.18, -2.18], [1.18, -2.18], [-1.18, 2.18], [1.18, 2.18]]) {
    const leg = new THREE.Mesh(new THREE.CylinderGeometry(0.045, 0.055, 2.55, 6), m.darkSteel);
    leg.position.set(px, 1.275, pz);
    tent.add(leg);
  }

  // Pitched A-frame canvas canopy (2 sloped panels + gable valence)
  for (const sx of [-1, 1]) {
    const roofPanel = new THREE.Mesh(new THREE.BoxGeometry(1.42, 0.08, 4.65), opts.canvasMat);
    roofPanel.position.set(sx * 0.64, 2.78, 0);
    roofPanel.rotation.z = sx * -0.28;
    roofPanel.castShadow = true;
    tent.add(roofPanel);
  }
  const ridgeCap = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.06, 4.7, 6).rotateX(Math.PI / 2), m.darkSteel);
  ridgeCap.position.set(0, 2.98, 0);
  tent.add(ridgeCap);

  // Back wind-screen canvas curtain
  const backWall = new THREE.Mesh(new THREE.BoxGeometry(0.06, 2.35, 4.35), opts.canvasMat);
  backWall.position.set(1.16, 1.35, 0);
  tent.add(backWall);

  // Folding tactical command table + ruggedized glowing field laptop + map cases
  const tableTop = new THREE.Mesh(new THREE.BoxGeometry(0.92, 0.07, 2.05), m.gunmetal);
  tableTop.position.set(0.35, 0.82, 0.25);
  tent.add(tableTop);
  for (const tz of [-0.62, 1.12]) {
    const tLeg = new THREE.Mesh(new THREE.BoxGeometry(0.75, 0.82, 0.06), m.darkSteel);
    tLeg.position.set(0.35, 0.41, tz);
    tent.add(tLeg);
  }
  const laptopBase = new THREE.Mesh(new THREE.BoxGeometry(0.42, 0.04, 0.36), m.darkSteel);
  laptopBase.position.set(0.32, 0.87, 0.1);
  tent.add(laptopBase);
  const laptopScreen = new THREE.Mesh(new THREE.BoxGeometry(0.04, 0.3, 0.34), m.bladeCyanGlow);
  laptopScreen.position.set(0.5, 1.01, 0.1);
  laptopScreen.rotation.z = -0.25;
  tent.add(laptopScreen);

  // Portable military field generator & ammo pelican case under canopy
  const gen = new THREE.Mesh(new THREE.BoxGeometry(0.65, 0.56, 0.82), m.oliveArmor);
  gen.position.set(0.45, 0.28, -1.45);
  tent.add(gen);
  const pelican = new THREE.Mesh(new THREE.BoxGeometry(0.58, 0.32, 0.88), m.hazardYellow);
  pelican.position.set(0.35, 0.16, 1.45);
  tent.add(pelican);

  // Braced telescopic comms radio mast + glowing green status beacon
  const mast = new THREE.Mesh(new THREE.CylinderGeometry(0.035, 0.065, 6.4, 6), m.gunmetal);
  mast.position.set(0.88, 3.2, -1.92);
  tent.add(mast);
  const dipole = new THREE.Mesh(new THREE.BoxGeometry(1.15, 0.04, 0.04), m.aluminum);
  dipole.position.set(0.88, 5.65, -1.92);
  tent.add(dipole);
  const radioTip = new THREE.Mesh(new THREE.SphereGeometry(0.16, 8, 8), opts.beaconMat);
  radioTip.position.set(0.88, 6.48, -1.92);
  tent.add(radioTip);

  return tent;
}

export function createDetailedCoastalRadar(opts: {
  dishMat: THREE.Material;
  beaconMat: THREE.Material;
}): THREE.Group {
  const m = getSharedMats();
  const rg = new THREE.Group();

  // Steel tripod pedestal & azimuth turntable gearbox
  for (let i = 0; i < 3; i++) {
    const ang = (i / 3) * Math.PI * 2;
    const leg = new THREE.Mesh(new THREE.CylinderGeometry(0.11, 0.15, 3.4, 6), m.darkSteel);
    leg.position.set(Math.cos(ang) * 0.72, 1.55, Math.sin(ang) * 0.72);
    leg.rotation.z = Math.cos(ang) * 0.22;
    leg.rotation.x = -Math.sin(ang) * 0.22;
    rg.add(leg);
  }
  const hub = new THREE.Mesh(new THREE.CylinderGeometry(0.68, 0.82, 0.95, 10), m.gunmetal);
  hub.position.y = 3.2;
  rg.add(hub);

  // Tilted parabolic concave radar dish with quad feed struts
  const pivot = new THREE.Group();
  pivot.position.set(0, 4.15, 0.35);
  pivot.rotation.x = 0.72;

  const dishGeom = getCachedGeom('coastal_radar_dish', () => {
    const pts: THREE.Vector2[] = [];
    for (let i = 0; i <= 7; i++) {
      const r = 0.22 + (i / 7) * 2.45;
      pts.push(new THREE.Vector2(r, (r * r) / 7.5));
    }
    const g = new THREE.LatheGeometry(pts, 18);
    g.computeVertexNormals();
    return g;
  });
  const dMat = opts.dishMat instanceof THREE.MeshStandardMaterial ? opts.dishMat.clone() : opts.dishMat;
  if (dMat instanceof THREE.MeshStandardMaterial) dMat.side = THREE.DoubleSide;
  const dish = new THREE.Mesh(dishGeom, dMat);
  dish.castShadow = true;
  pivot.add(dish);

  const rim = new THREE.Mesh(new THREE.TorusGeometry(2.67, 0.08, 6, 20), m.darkSteel);
  rim.rotation.x = Math.PI / 2;
  rim.position.y = 0.96;
  pivot.add(rim);

  for (let i = 0; i < 3; i++) {
    const ang = (i / 3) * Math.PI * 2;
    const strut = new THREE.Mesh(new THREE.CylinderGeometry(0.04, 0.05, 2.3, 5), m.darkSteel);
    strut.position.set(Math.cos(ang) * 1.05, 1.35, Math.sin(ang) * 1.05);
    strut.rotation.z = Math.cos(ang) * 0.65;
    strut.rotation.x = -Math.sin(ang) * 0.65;
    pivot.add(strut);
  }
  const horn = new THREE.Mesh(new THREE.CylinderGeometry(0.22, 0.12, 0.36, 8), m.gunmetal);
  horn.position.y = 2.25;
  pivot.add(horn);

  const beacon = new THREE.Mesh(new THREE.SphereGeometry(0.2, 8, 8), opts.beaconMat);
  beacon.position.y = 2.52;
  pivot.add(beacon);

  rg.add(pivot);
  return rg;
}

export function createDetailedHighwayGantrySign(): THREE.Group {
  const m = getSharedMats();
  const sg = new THREE.Group();

  const signMat = getSignMaterial({
    key: 'highway_korsak_port',
    lines: ['KORSAK PORT  →  HARBOR LZ', 'CIVIC PLAZA   |   FREIGHT TERMINAL 150M'],
    bg: '#124a2b',
    border: '#f1f5f9',
    textColor: '#ffffff',
    accent: '#facc15',
    width: 768,
    height: 192,
  });

  // Back aluminum truss frame + directional highway signboard
  const backing = new THREE.Mesh(new THREE.BoxGeometry(11.8, 2.55, 0.16), m.darkSteel);
  backing.position.z = -0.1;
  sg.add(backing);

  const panel = new THREE.Mesh(new THREE.BoxGeometry(11.4, 2.25, 0.18), signMat);
  panel.castShadow = true;
  sg.add(panel);

  // 3 overhanging sign floodlight arms mounted along the top rim
  for (const lx of [-3.8, 0, 3.8]) {
    const arm = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.08, 0.85), m.gunmetal);
    arm.position.set(lx, 1.32, 0.38);
    sg.add(arm);
    const lamp = new THREE.Mesh(new THREE.BoxGeometry(0.42, 0.1, 0.2), m.headlightGlow);
    lamp.position.set(lx, 1.24, 0.78);
    sg.add(lamp);
  }

  return sg;
}

export function createDetailedTrafficLight(opts: {
  armDirX: number;
  armDirZ: number;
  activeLight?: 'red' | 'amber' | 'green';
}): THREE.Group {
  const m = getSharedMats();
  const tg = new THREE.Group();
  const angle = Math.atan2(opts.armDirX, opts.armDirZ);

  // Base flange + vertical steel mast
  const base = new THREE.Mesh(
    getCachedGeom('tl_base', () => new THREE.CylinderGeometry(0.22, 0.28, 0.55, 8)),
    m.darkSteel,
  );
  base.position.y = 0.275;
  tg.add(base);

  const pole = new THREE.Mesh(
    getCachedGeom('tl_pole', () => new THREE.CylinderGeometry(0.11, 0.14, 6.4, 8)),
    m.gunmetal,
  );
  pole.position.y = 3.2;
  tg.add(pole);

  // Cantilever signal arm reaching over traffic lane
  const armLen = 4.2;
  const arm = new THREE.Mesh(
    getCachedGeom('tl_arm', () => new THREE.CylinderGeometry(0.07, 0.1, armLen, 8).rotateZ(Math.PI / 2)),
    m.gunmetal,
  );
  arm.rotation.y = angle + Math.PI / 2;
  arm.position.set(opts.armDirX * (armLen * 0.48), 6.15, opts.armDirZ * (armLen * 0.48));
  tg.add(arm);

  // Two hanging 3-optic traffic signal heads along cantilever arm
  const active = opts.activeLight ?? 'red';
  for (const dist of [2.1, 3.85]) {
    const head = new THREE.Group();
    head.position.set(opts.armDirX * dist, 5.75, opts.armDirZ * dist);
    head.rotation.y = angle + Math.PI / 2;

    const housing = new THREE.Mesh(
      getCachedGeom('tl_head', () => new THREE.BoxGeometry(0.38, 1.05, 0.32)),
      m.hazardYellow,
    );
    head.add(housing);

    const lenses: { y: number; key: 'red' | 'amber' | 'green'; mat: THREE.Material }[] = [
      { y: 0.31, key: 'red', mat: active === 'red' ? m.navRedGlow : m.darkSteel },
      { y: 0.0, key: 'amber', mat: active === 'amber' ? m.amberGlow : m.darkSteel },
      { y: -0.31, key: 'green', mat: active === 'green' ? m.navGreenGlow : m.darkSteel },
    ];
    for (const l of lenses) {
      for (const faceZ of [-0.17, 0.17]) {
        const bulb = new THREE.Mesh(
          getCachedGeom('tl_bulb', () => new THREE.CylinderGeometry(0.1, 0.1, 0.05, 8).rotateX(Math.PI / 2)),
          l.mat,
        );
        bulb.position.set(0, l.y, faceZ);
        head.add(bulb);
      }
    }
    tg.add(head);
  }

  // Pedestrian crosswalk walk/don't-walk box lower on pole
  const pedBox = new THREE.Mesh(
    getCachedGeom('tl_pedbox', () => new THREE.BoxGeometry(0.32, 0.36, 0.24)),
    m.darkSteel,
  );
  pedBox.position.set(opts.armDirX * 0.24, 2.75, opts.armDirZ * 0.24);
  tg.add(pedBox);

  return tg;
}

export function createDetailedFireHydrant(): THREE.Group {
  const m = getSharedMats();
  const hg = new THREE.Group();

  const base = new THREE.Mesh(
    getCachedGeom('hyd_base', () => new THREE.CylinderGeometry(0.18, 0.22, 0.14, 8)),
    m.hydrantRed,
  );
  base.position.y = 0.07;
  hg.add(base);

  const body = new THREE.Mesh(
    getCachedGeom('hyd_body', () => new THREE.CylinderGeometry(0.14, 0.16, 0.62, 10)),
    m.hydrantRed,
  );
  body.position.y = 0.44;
  body.castShadow = true;
  hg.add(body);

  const bonnet = new THREE.Mesh(
    getCachedGeom('hyd_bonnet', () => new THREE.SphereGeometry(0.15, 10, 8, 0, Math.PI * 2, 0, Math.PI / 2)),
    m.aluminum,
  );
  bonnet.position.y = 0.74;
  hg.add(bonnet);

  const nozzles = new THREE.Mesh(
    getCachedGeom('hyd_nozzle', () => new THREE.CylinderGeometry(0.06, 0.06, 0.42, 8).rotateZ(Math.PI / 2)),
    m.aluminum,
  );
  nozzles.position.y = 0.56;
  hg.add(nozzles);

  return hg;
}

export function createDetailedJerseyBarrier(length: number, height: number, depth: number, mat: THREE.Material): THREE.Group {
  const m = getSharedMats();
  const bg = new THREE.Group();

  // Authentic sloped New Jersey concrete highway barrier profile
  const geom = getCachedGeom(`jb_${length.toFixed(1)}_${height.toFixed(1)}_${depth.toFixed(1)}`, () => {
    const s = new THREE.Shape();
    const hd = depth / 2;
    s.moveTo(-hd, 0);
    s.lineTo(hd, 0);
    s.lineTo(hd, height * 0.2);
    s.lineTo(hd * 0.42, height * 0.48);
    s.lineTo(hd * 0.34, height);
    s.lineTo(-hd * 0.34, height);
    s.lineTo(-hd * 0.42, height * 0.48);
    s.lineTo(-hd, height * 0.2);
    s.closePath();
    const g = new THREE.ExtrudeGeometry(s, {
      depth: length,
      bevelEnabled: true,
      bevelSegments: 1,
      bevelSize: 0.03,
      bevelThickness: 0.03,
    });
    g.translate(0, 0, -length / 2);
    g.rotateY(Math.PI / 2);
    g.computeVertexNormals();
    return g;
  });

  const body = new THREE.Mesh(geom, mat);
  body.castShadow = true;
  body.receiveShadow = true;
  bg.add(body);

  // Reflective amber highway markers along top ridge
  const count = Math.max(2, Math.floor(length / 1.8));
  for (let i = 0; i < count; i++) {
    const rx = -length * 0.38 + (length * 0.76 * i) / Math.max(1, count - 1);
    const reflector = new THREE.Mesh(
      getCachedGeom('jb_refl', () => new THREE.BoxGeometry(0.18, 0.14, 0.06)),
      m.reflectiveYellow,
    );
    reflector.position.set(rx, height + 0.06, 0);
    bg.add(reflector);
  }

  return bg;
}

export function createUrbanStorefrontSign(opts: {
  text: string;
  subtext?: string;
  width: number;
  height: number;
  bg: string;
  border: string;
  textColor: string;
  emissive?: number;
}): THREE.Group {
  const m = getSharedMats();
  const sg = new THREE.Group();
  const lines = opts.subtext ? [opts.text, opts.subtext] : [opts.text];
  const mat = getSignMaterial({
    key: `store_${opts.text}_${opts.width}`,
    lines,
    bg: opts.bg,
    border: opts.border,
    textColor: opts.textColor,
    emissive: opts.emissive,
    emissiveIntensity: opts.emissive !== undefined ? 0.62 : 0,
  });

  const frame = new THREE.Mesh(new THREE.BoxGeometry(opts.width + 0.2, opts.height + 0.18, 0.18), m.darkSteel);
  sg.add(frame);

  const face = new THREE.Mesh(new THREE.BoxGeometry(opts.width, opts.height, 0.22), mat);
  sg.add(face);

  return sg;
}

