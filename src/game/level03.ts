import * as THREE from 'three';
import {
  createBroadcastRadioTower,
  createCivicMemorialStatue,
  createUrbanRuinsLandmark,
} from './landmarks';
import {
  createDefenseRelayModel,
  createExtractionBeaconModel,
  createGrappleAnchorPylon,
} from './models';
import type { LevelTextures } from './textures';
import type {
  MapCalloutZone,
  MinimapRect,
  TacticalMapMarker,
} from './types';
import type {
  CheckpointDef,
  ColliderBox,
  DestructibleBarricade,
  EnemySpawnDef,
  PickupSpawnDef,
  SearchlightRig,
  StoryLevelData,
  WalkableRamp,
} from './level';

export function buildStoryLevel03(textures: LevelTextures): StoryLevelData {
  const group = new THREE.Group();
  const colliders: ColliderBox[] = [];
  const ramps: WalkableRamp[] = [];
  const raycastMeshes: THREE.Mesh[] = [];
  const grappleMeshes: THREE.Mesh[] = [];
  const destructibles: DestructibleBarricade[] = [];
  const streetLamps: THREE.Vector3[] = [];
  const searchlights: SearchlightRig[] = [];
  const minimapRects: MinimapRect[] = [];
  const minimapRamps: { minX: number; maxX: number; minZ: number; maxZ: number }[] = [];

  // Massive Arid Canyon Citadel & Hydroelectric Dam: 600m x 600m (~1,260m multi-route tactical assault!)
  const bounds = { minX: -280, maxX: 320, minZ: -300, maxZ: 300 };

  const makeMat = (
    tex: THREE.CanvasTexture,
    repX: number,
    repY: number,
    roughness: number,
    metalness: number,
    tint?: number,
  ) => {
    const cloned = tex.clone();
    cloned.wrapS = THREE.RepeatWrapping;
    cloned.wrapT = THREE.RepeatWrapping;
    cloned.repeat.set(repX, repY);
    cloned.needsUpdate = true;
    return new THREE.MeshStandardMaterial({
      map: cloned,
      color: tint ?? 0xffffff,
      roughness,
      metalness,
    });
  };

  // Desert Canyon, Sandstone Citadel & Hydroelectric Dam Materials
  const desertSandMat = makeMat(textures.desertSand, 88, 88, 0.94, 0.02);
  const outerSandMat = makeMat(textures.desertSand, 160, 160, 0.96, 0.02);
  const canyonCliffMat = makeMat(textures.canyonCliff, 14, 4, 0.93, 0.03);
  const sandstoneMat = makeMat(textures.sandstoneWall, 3, 2, 0.88, 0.04);
  const ochrePlasterMat = makeMat(textures.ochrePlaster, 2, 1, 0.86, 0.06);
  const damConcreteMat = makeMat(textures.damConcrete, 4, 2, 0.84, 0.08);
  const citadelTileMat = makeMat(textures.citadelTile, 12, 12, 0.84, 0.06);
  const solarPanelMat = makeMat(textures.solarPanel, 2, 1, 0.22, 0.68);
  const cautionMat = makeMat(textures.cautionStripe, 4, 1, 0.78, 0.14);
  const bunkerDarkMat = makeMat(textures.bunkerDark, 1, 1, 0.78, 0.16, 0xb8a48c);
  const containerTanMat = makeMat(textures.containerTan, 2, 1, 0.66, 0.28);
  const containerRustMat = makeMat(textures.containerRust, 2, 1, 0.68, 0.3);
  const containerOliveMat = makeMat(textures.containerOlive, 2, 1, 0.64, 0.32);
  const containerNavyMat = makeMat(textures.containerNavy, 2, 1, 0.62, 0.34);
  const sandbagMat = makeMat(textures.sandbag, 2, 1, 0.92, 0.02, 0xd8c3a5);
  const crateWoodMat = makeMat(textures.crateWood, 1, 1, 0.86, 0.04);
  const tankMat = makeMat(textures.industrialTank, 2, 1, 0.48, 0.54, 0xd4c0a4);
  const catwalkMat = makeMat(textures.catwalkSteel, 3, 2, 0.48, 0.65, 0xc7b8a1);
  const helipadMat = new THREE.MeshStandardMaterial({
    map: textures.helipad,
    color: 0xe8d9c0,
    roughness: 0.78,
    metalness: 0.12,
  });

  const steelTrimMat = new THREE.MeshStandardMaterial({ color: 0x3b3834, roughness: 0.48, metalness: 0.66 });
  const rustSteelMat = new THREE.MeshStandardMaterial({ color: 0x6b3e26, roughness: 0.72, metalness: 0.42 });
  const armorSandMat = new THREE.MeshStandardMaterial({ color: 0x9c8664, roughness: 0.68, metalness: 0.32 });
  const barrierMat = new THREE.MeshStandardMaterial({ color: 0xa89882, roughness: 0.88, metalness: 0.08 });
  const truckBodyMat = new THREE.MeshStandardMaterial({ color: 0x877455, roughness: 0.74, metalness: 0.24 });
  const wreckedHullMat = new THREE.MeshStandardMaterial({ color: 0x2f2822, roughness: 0.88, metalness: 0.34 });
  const truckDarkMat = new THREE.MeshStandardMaterial({ color: 0x1d1b19, roughness: 0.68, metalness: 0.42 });
  const glassDarkMat = new THREE.MeshStandardMaterial({ color: 0x101c28, roughness: 0.14, metalness: 0.86 });
  const reservoirWaterMat = new THREE.MeshStandardMaterial({
    color: 0x136275,
    roughness: 0.18,
    metalness: 0.58,
  });
  const awningTerracottaMat = new THREE.MeshStandardMaterial({ color: 0x9a3412, roughness: 0.88, side: THREE.DoubleSide });
  const awningOchreMat = new THREE.MeshStandardMaterial({ color: 0xb45309, roughness: 0.88, side: THREE.DoubleSide });
  const awningTealMat = new THREE.MeshStandardMaterial({ color: 0x115e59, roughness: 0.88, side: THREE.DoubleSide });
  const bronzeTurbineMat = new THREE.MeshStandardMaterial({ color: 0x926332, roughness: 0.36, metalness: 0.74 });
  const dishWhiteMat = new THREE.MeshStandardMaterial({ color: 0xe7dfd1, roughness: 0.45, metalness: 0.22 });
  const craneYellowMat = new THREE.MeshStandardMaterial({ color: 0xd97706, roughness: 0.5, metalness: 0.42 });

  const lampGlowMat = new THREE.MeshStandardMaterial({
    color: 0xfef3c7,
    emissive: 0xf59e0b,
    emissiveIntensity: 2.0,
    roughness: 0.2,
  });
  const emberGlowMat = new THREE.MeshStandardMaterial({
    color: 0xf97316,
    emissive: 0xea580c,
    emissiveIntensity: 2.3,
    roughness: 0.3,
  });
  const beaconRedMat = new THREE.MeshStandardMaterial({
    color: 0xef4444,
    emissive: 0xdc2626,
    emissiveIntensity: 2.2,
  });
  const friendlyGreenMat = new THREE.MeshStandardMaterial({
    color: 0x34d399,
    emissive: 0x10b981,
    emissiveIntensity: 2.3,
  });

  // Shared geometries
  const truckWheelGeom = new THREE.CylinderGeometry(0.58, 0.58, 0.46, 10);
  const lampPoleGeom = new THREE.CylinderGeometry(0.11, 0.17, 8.2, 8);
  const lampArmGeom = new THREE.BoxGeometry(2.0, 0.15, 0.15);
  const lampHeadGeom = new THREE.BoxGeometry(0.75, 0.2, 0.38);

  // =========================================================================
  // LEVEL BUILDING HELPERS
  // =========================================================================
  const addBox = (
    cx: number,
    cy: number,
    cz: number,
    w: number,
    h: number,
    d: number,
    material: THREE.Material | THREE.Material[],
    opts: {
      castShadow?: boolean;
      receiveShadow?: boolean;
      solid?: boolean;
      grappleable?: boolean;
      mapKind?: MinimapRect['kind'];
    } = {},
  ): THREE.Mesh => {
    const mesh = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), material);
    mesh.position.set(cx, cy, cz);
    mesh.castShadow = opts.castShadow ?? true;
    mesh.receiveShadow = opts.receiveShadow ?? true;
    group.add(mesh);

    if (opts.solid !== false) {
      colliders.push({
        minX: cx - w / 2,
        maxX: cx + w / 2,
        minY: cy - h / 2,
        maxY: cy + h / 2,
        minZ: cz - d / 2,
        maxZ: cz + d / 2,
      });
      raycastMeshes.push(mesh);
      if (opts.grappleable !== false) {
        grappleMeshes.push(mesh);
      }
    }

    if (opts.mapKind) {
      minimapRects.push({
        minX: cx - w / 2,
        maxX: cx + w / 2,
        minZ: cz - d / 2,
        maxZ: cz + d / 2,
        kind: opts.mapKind,
      });
    }
    return mesh;
  };

  const addDesertRoad = (
    minX: number,
    maxX: number,
    minZ: number,
    maxZ: number,
    orient: 'NS' | 'EW' | 'PLAZA',
  ) => {
    const w = maxX - minX;
    const d = maxZ - minZ;
    const cx = (minX + maxX) / 2;
    const cz = (minZ + maxZ) / 2;
    const mat =
      orient === 'PLAZA'
        ? makeMat(textures.citadelTile, Math.max(1, Math.round(w / 10)), Math.max(1, Math.round(d / 10)), 0.84, 0.06)
        : orient === 'NS'
          ? makeMat(textures.desertRoad, 1, Math.max(1, Math.round(d / 14)), 0.86, 0.05)
          : makeMat(textures.desertRoadEW, Math.max(1, Math.round(w / 14)), 1, 0.86, 0.05);
    const mesh = new THREE.Mesh(new THREE.PlaneGeometry(w, d), mat);
    mesh.rotation.x = -Math.PI / 2;
    mesh.position.set(cx, 0.04, cz);
    mesh.receiveShadow = true;
    group.add(mesh);
    minimapRects.push({ minX, maxX, minZ, maxZ, kind: 'road' });
  };

  const addCitadelBlock = (
    minX: number,
    maxX: number,
    minZ: number,
    maxZ: number,
    height: number,
    style: 'sandstone' | 'plaster' | 'dam' | 'cliff',
    opts: { decorativeOnly?: boolean } = {},
  ) => {
    const w = maxX - minX;
    const d = maxZ - minZ;
    const cx = (minX + maxX) / 2;
    const cz = (minZ + maxZ) / 2;
    const tex =
      style === 'sandstone'
        ? textures.sandstoneWall
        : style === 'plaster'
          ? textures.ochrePlaster
          : style === 'dam'
            ? textures.damConcrete
            : textures.canyonCliff;
    const repX = Math.max(1, Math.round(w / 12));
    const repZ = Math.max(1, Math.round(d / 12));
    const repY = Math.max(1, Math.round(height / 9));
    const sideX = makeMat(tex, repZ, repY, 0.88, 0.06);
    const sideZ = makeMat(tex, repX, repY, 0.88, 0.06);
    const topMat = style === 'cliff' ? canyonCliffMat : citadelTileMat;
    const mats: THREE.Material[] = [sideX, sideX, topMat, bunkerDarkMat, sideZ, sideZ];

    addBox(cx, height / 2, cz, w, height, d, mats, {
      castShadow: !opts.decorativeOnly,
      receiveShadow: !opts.decorativeOnly,
      solid: !opts.decorativeOnly,
      grappleable: !opts.decorativeOnly && style !== 'cliff',
      mapKind: opts.decorativeOnly ? undefined : 'building',
    });

    if (!opts.decorativeOnly && style !== 'cliff') {
      // Sun-bleached sandstone roof parapet merlons / cornice rim
      const cornice = new THREE.Mesh(new THREE.BoxGeometry(w + 0.55, 0.55, d + 0.55), barrierMat);
      cornice.position.set(cx, height + 0.22, cz);
      group.add(cornice);
      if (w >= 14 && d >= 14) {
        const cupola = new THREE.Mesh(new THREE.BoxGeometry(Math.min(w * 0.4, 8), 2.4, Math.min(d * 0.4, 8)), sandstoneMat);
        cupola.position.set(cx + w * 0.12, height + 1.4, cz - d * 0.12);
        group.add(cupola);
        const satDish = new THREE.Mesh(new THREE.CylinderGeometry(1.4, 0.3, 0.45, 10), dishWhiteMat);
        satDish.rotation.x = 0.65;
        satDish.position.set(cx - w * 0.18, height + 1.5, cz + d * 0.15);
        group.add(satDish);
      }
    }
  };

  const addRamp = (
    minX: number,
    maxX: number,
    minZ: number,
    maxZ: number,
    axis: 'x' | 'z',
    lowCoord: number,
    highCoord: number,
    yLow: number,
    yHigh: number,
  ) => {
    ramps.push({ minX, maxX, minZ, maxZ, axis, lowCoord, highCoord, yLow, yHigh });
    minimapRamps.push({ minX, maxX, minZ, maxZ });

    const width = maxX - minX;
    const depth = maxZ - minZ;
    const span = Math.abs(highCoord - lowCoord);
    const rise = yHigh - yLow;
    const slopeLen = Math.hypot(span, rise);
    const angle = Math.atan2(rise, span);

    const rampTex = textures.rampSteel.clone();
    rampTex.wrapS = THREE.RepeatWrapping;
    rampTex.wrapT = THREE.RepeatWrapping;
    rampTex.repeat.set(1, Math.max(1, Math.round(slopeLen / 2.8)));
    rampTex.needsUpdate = true;

    const geom =
      axis === 'z'
        ? new THREE.BoxGeometry(width, 0.36, slopeLen)
        : new THREE.BoxGeometry(slopeLen, 0.36, depth);

    const mesh = new THREE.Mesh(
      geom,
      new THREE.MeshStandardMaterial({ map: rampTex, color: 0xd8c3a5, roughness: 0.62, metalness: 0.36 }),
    );
    mesh.position.set((minX + maxX) / 2, (yLow + yHigh) / 2 - 0.16, (minZ + maxZ) / 2);
    if (axis === 'z') {
      mesh.rotation.x = highCoord > lowCoord ? -angle : angle;
    } else {
      mesh.rotation.z = highCoord > lowCoord ? angle : -angle;
    }
    mesh.receiveShadow = true;
    mesh.castShadow = true;
    group.add(mesh);
    raycastMeshes.push(mesh);
  };

  const addGrappleAnchor = (x: number, y: number, z: number) => {
    const pylon = createGrappleAnchorPylon();
    pylon.position.set(x, y, z);
    group.add(pylon);
    const magnet = new THREE.Mesh(
      new THREE.BoxGeometry(1.35, 1.2, 1.35),
      new THREE.MeshBasicMaterial({ visible: false }),
    );
    magnet.position.set(x, y + 0.25, z);
    group.add(magnet);
    grappleMeshes.push(magnet);
  };

  const addSandbagEmplacement = (x: number, z: number, w: number, d: number, y = 0) => {
    addBox(x, y + 0.68, z, w, 1.36, d, sandbagMat, { mapKind: 'cover' });
  };

  const addCrateStack = (x: number, y: number, z: number) => {
    addBox(x, y + 0.65, z, 1.45, 1.3, 1.45, crateWoodMat, { mapKind: 'cover' });
    addBox(x + 1.55, y + 0.65, z + 0.2, 1.35, 1.3, 1.35, crateWoodMat);
    addBox(x + 0.75, y + 1.92, z + 0.1, 1.25, 1.25, 1.25, crateWoodMat);
  };

  const addDestructibleBarricade = (id: string, x: number, z: number, rotY = 0, width = 4.4) => {
    const bGroup = new THREE.Group();
    bGroup.position.set(x, 0, z);
    bGroup.rotation.y = rotY;

    const plankMat = new THREE.MeshStandardMaterial({
      map: textures.barricadeWood,
      color: 0xe6d2b8,
      roughness: 0.85,
      metalness: 0.1,
    });

    const shield = new THREE.Mesh(new THREE.BoxGeometry(width, 1.44, 0.3), plankMat);
    shield.position.set(0, 0.82, 0);
    shield.castShadow = true;
    shield.receiveShadow = true;
    bGroup.add(shield);

    for (const lx of [-width * 0.36, 0, width * 0.36]) {
      const post = new THREE.Mesh(new THREE.BoxGeometry(0.22, 1.58, 0.22), crateWoodMat);
      post.position.set(lx, 0.79, -0.14);
      post.castShadow = true;
      bGroup.add(post);
      const brace = new THREE.Mesh(new THREE.BoxGeometry(0.16, 1.22, 0.16), steelTrimMat);
      brace.position.set(lx, 0.52, -0.44);
      brace.rotation.x = 0.58;
      bGroup.add(brace);
    }

    const hitMesh = new THREE.Mesh(
      new THREE.BoxGeometry(width + 0.15, 1.58, 0.72),
      new THREE.MeshBasicMaterial({ visible: false }),
    );
    hitMesh.position.set(0, 0.8, -0.1);
    hitMesh.userData.barricadeId = id;
    bGroup.add(hitMesh);
    group.add(bGroup);

    const isTurned = Math.abs(Math.sin(rotY)) > 0.5;
    const bw = isTurned ? 0.85 : width;
    const bd = isTurned ? width : 0.85;
    const collider: ColliderBox = {
      minX: x - bw / 2,
      maxX: x + bw / 2,
      minY: 0,
      maxY: 1.58,
      minZ: z - bd / 2,
      maxZ: z + bd / 2,
      active: true,
    };
    colliders.push(collider);
    minimapRects.push({
      minX: collider.minX,
      maxX: collider.maxX,
      minZ: collider.minZ,
      maxZ: collider.maxZ,
      kind: 'cover',
    });

    destructibles.push({
      id,
      group: bGroup,
      hitMesh,
      collider,
      position: new THREE.Vector3(x, 0.82, z),
      health: 110,
      maxHealth: 110,
      destroyed: false,
      material: plankMat,
      hitFlashTimer: 0,
    });
  };

  const addSearchlightTower = (
    id: string,
    x: number,
    y: number,
    z: number,
    baseYaw: number,
    sweepArc: number,
    sweepSpeed: number,
    pitchAngle = 0.5,
    phaseOffset = 0,
  ) => {
    const baseMount = new THREE.Mesh(new THREE.CylinderGeometry(0.45, 0.62, 0.9, 8), steelTrimMat);
    baseMount.position.set(x, y + 0.45, z);
    group.add(baseMount);

    const pivot = new THREE.Group();
    pivot.position.set(x, y + 1.05, z);
    group.add(pivot);

    const housing = new THREE.Mesh(new THREE.CylinderGeometry(0.44, 0.38, 0.98, 10), bunkerDarkMat);
    housing.rotation.x = Math.PI / 2;
    pivot.add(housing);

    const lensMat = new THREE.MeshStandardMaterial({
      color: 0xfffbeb,
      emissive: 0xfde68a,
      emissiveIntensity: 2.5,
      roughness: 0.1,
    });
    const lens = new THREE.Mesh(new THREE.CircleGeometry(0.4, 12), lensMat);
    lens.position.set(0, 0, 0.5);
    pivot.add(lens);

    const beamLen = 46;
    const coneGeom = new THREE.ConeGeometry(8.0, beamLen, 16, 1, true);
    coneGeom.translate(0, -beamLen / 2, 0);
    coneGeom.rotateX(-Math.PI / 2);
    const coneMat = new THREE.MeshBasicMaterial({
      color: 0xfef3c7,
      transparent: true,
      opacity: 0.12,
      blending: THREE.AdditiveBlending,
      depthWrite: false,
      side: THREE.DoubleSide,
    });
    const cone = new THREE.Mesh(coneGeom, coneMat);
    cone.position.set(0, 0, 0.52);
    pivot.add(cone);

    searchlights.push({
      id,
      origin: new THREE.Vector3(x, y + 1.05, z),
      pivot,
      coneMat,
      lensMat,
      baseYaw,
      sweepArc,
      sweepSpeed,
      pitchAngle,
      phaseOffset,
    });
  };

  const addStreetLamp = (x: number, z: number, armDirX: number, armDirZ: number) => {
    const lampGroup = new THREE.Group();
    lampGroup.position.set(x, 0, z);
    const pole = new THREE.Mesh(lampPoleGeom, steelTrimMat);
    pole.position.y = 4.1;
    lampGroup.add(pole);

    const angle = Math.atan2(armDirX, armDirZ);
    const arm = new THREE.Mesh(lampArmGeom, steelTrimMat);
    arm.rotation.y = angle + Math.PI / 2;
    arm.position.set(armDirX * 0.95, 8.1, armDirZ * 0.95);
    lampGroup.add(arm);

    const head = new THREE.Mesh(lampHeadGeom, lampGlowMat);
    head.rotation.y = angle + Math.PI / 2;
    head.position.set(armDirX * 1.85, 7.96, armDirZ * 1.85);
    lampGroup.add(head);

    group.add(lampGroup);
    streetLamps.push(new THREE.Vector3(x + armDirX * 1.85, 7.6, z + armDirZ * 1.85));
  };

  const addDesertTruck = (x: number, z: number, rotY = 0, wrecked = false) => {
    const truck = new THREE.Group();
    truck.position.set(x, 0, z);
    truck.rotation.y = rotY;
    const mat = wrecked ? wreckedHullMat : truckBodyMat;

    const bed = new THREE.Mesh(new THREE.BoxGeometry(2.8, 1.95, 5.0), mat);
    bed.position.set(0, 1.82, 0.9);
    bed.castShadow = true;
    bed.receiveShadow = true;
    truck.add(bed);

    const canopy = new THREE.Mesh(new THREE.BoxGeometry(2.65, 0.72, 4.7), awningOchreMat);
    canopy.position.set(0, 3.05, 0.9);
    truck.add(canopy);

    const cab = new THREE.Mesh(new THREE.BoxGeometry(2.6, 1.6, 2.2), mat);
    cab.position.set(0, 1.6, -2.6);
    cab.castShadow = true;
    truck.add(cab);

    const glass = new THREE.Mesh(new THREE.BoxGeometry(2.25, 0.65, 0.14), glassDarkMat);
    glass.position.set(0, 1.95, -3.7);
    truck.add(glass);

    if (wrecked) {
      const ember = new THREE.Mesh(new THREE.BoxGeometry(1.5, 0.34, 1.3), emberGlowMat);
      ember.position.set(0, 2.45, -2.55);
      truck.add(ember);
    }

    for (const wx of [-1.35, 1.35]) {
      for (const wz of [-2.5, 0.85, 2.4]) {
        const wheel = new THREE.Mesh(truckWheelGeom, truckDarkMat);
        wheel.rotation.z = Math.PI / 2;
        wheel.position.set(wx, 0.58, wz);
        truck.add(wheel);
      }
    }
    group.add(truck);

    const isTurned = Math.abs(Math.sin(rotY)) > 0.5;
    const bw = isTurned ? 7.2 : 3.1;
    const bd = isTurned ? 3.1 : 7.2;
    addBox(x, 1.45, z, bw, 2.9, bd, new THREE.MeshBasicMaterial({ visible: false }), {
      castShadow: false,
      receiveShadow: false,
      mapKind: 'cover',
    }).visible = false;
  };

  const addDesertMrap = (x: number, z: number, rotY = 0) => {
    const apc = new THREE.Group();
    apc.position.set(x, 0, z);
    apc.rotation.y = rotY;

    const hull = new THREE.Mesh(new THREE.BoxGeometry(3.4, 1.65, 6.8), armorSandMat);
    hull.position.set(0, 1.22, 0);
    hull.castShadow = true;
    hull.receiveShadow = true;
    apc.add(hull);

    const cab = new THREE.Mesh(new THREE.BoxGeometry(3.0, 0.85, 3.6), armorSandMat);
    cab.position.set(0, 2.38, -0.4);
    apc.add(cab);

    const turret = new THREE.Mesh(new THREE.CylinderGeometry(0.95, 1.15, 0.72, 8), steelTrimMat);
    turret.position.set(0, 3.05, -0.35);
    apc.add(turret);

    const barrel = new THREE.Mesh(new THREE.CylinderGeometry(0.12, 0.15, 3.2, 8), steelTrimMat);
    barrel.rotation.x = Math.PI / 2;
    barrel.position.set(0, 3.1, -2.35);
    apc.add(barrel);

    for (const wx of [-1.62, 1.62]) {
      for (const wz of [-2.2, 0.2, 2.2]) {
        const wheel = new THREE.Mesh(truckWheelGeom, truckDarkMat);
        wheel.rotation.z = Math.PI / 2;
        wheel.position.set(wx, 0.62, wz);
        apc.add(wheel);
      }
    }
    group.add(apc);

    const isTurned = Math.abs(Math.sin(rotY)) > 0.5;
    const bw = isTurned ? 7.2 : 3.8;
    const bd = isTurned ? 3.8 : 7.2;
    addBox(x, 1.4, z, bw, 2.8, bd, new THREE.MeshBasicMaterial({ visible: false }), {
      castShadow: false,
      receiveShadow: false,
      mapKind: 'cover',
    }).visible = false;
  };

  const addSolarArray = (x: number, z: number, rotY = 0) => {
    const arr = new THREE.Group();
    arr.position.set(x, 0, z);
    arr.rotation.y = rotY;
    const base = new THREE.Mesh(new THREE.CylinderGeometry(0.32, 0.45, 1.5, 8), steelTrimMat);
    base.position.y = 0.75;
    arr.add(base);
    const frame = new THREE.Mesh(new THREE.BoxGeometry(5.6, 0.18, 2.8), steelTrimMat);
    frame.position.set(0, 1.65, 0);
    frame.rotation.x = 0.42;
    arr.add(frame);
    const panel = new THREE.Mesh(new THREE.BoxGeometry(5.3, 0.12, 2.55), solarPanelMat);
    panel.position.set(0, 1.72, 0.04);
    panel.rotation.x = 0.42;
    panel.castShadow = true;
    panel.receiveShadow = true;
    arr.add(panel);
    group.add(arr);

    const isTurned = Math.abs(Math.sin(rotY)) > 0.5;
    addBox(x, 1.0, z, isTurned ? 2.4 : 5.6, 2.0, isTurned ? 5.6 : 2.4, new THREE.MeshBasicMaterial({ visible: false }), {
      castShadow: false,
      receiveShadow: false,
      mapKind: 'cover',
    }).visible = false;
  };

  const addBazaarStall = (x: number, z: number, rotY = 0, awningIdx = 0) => {
    const stall = new THREE.Group();
    stall.position.set(x, 0, z);
    stall.rotation.y = rotY;
    const awningMat = awningIdx % 3 === 0 ? awningTerracottaMat : awningIdx % 3 === 1 ? awningOchreMat : awningTealMat;
    for (const [px, pz] of [[-1.6, -0.9], [1.6, -0.9], [-1.6, 0.9], [1.6, 0.9]]) {
      const post = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.07, 2.8, 6), crateWoodMat);
      post.position.set(px, 1.4, pz);
      stall.add(post);
    }
    const roof = new THREE.Mesh(new THREE.BoxGeometry(3.7, 0.14, 2.3), awningMat);
    roof.position.set(0, 2.85, 0);
    roof.rotation.x = 0.14;
    stall.add(roof);
    const counter = new THREE.Mesh(new THREE.BoxGeometry(3.1, 0.95, 1.1), crateWoodMat);
    counter.position.set(0, 0.48, 0.25);
    stall.add(counter);
    group.add(stall);
  };

  const addWatchtower = (x: number, z: number) => {
    const h = 6.8;
    for (const dx of [-2.2, 2.2]) {
      for (const dz of [-2.2, 2.2]) {
        addBox(x + dx, h / 2, z + dz, 0.48, h, 0.48, sandstoneMat);
      }
    }
    addBox(x, h, z, 5.8, 0.48, 5.8, catwalkMat, { mapKind: 'elevated' });
    addBox(x, h + 0.8, z + 2.7, 5.8, 1.15, 0.36, sandstoneMat);
    addBox(x, h + 0.8, z - 2.7, 5.8, 1.15, 0.36, sandstoneMat);
    addBox(x - 2.7, h + 0.8, z, 0.36, 1.15, 5.1, sandstoneMat);
    addBox(x + 2.7, h + 0.8, z, 0.36, 1.15, 5.1, sandstoneMat);
    addBox(x, h + 3.5, z, 6.4, 0.32, 6.4, awningOchreMat);
    addGrappleAnchor(x, h + 1.45, z + 2.75);
  };

  const addFuelTank = (x: number, z: number, radius = 3.8, height = 7.8) => {
    const cyl = new THREE.Mesh(new THREE.CylinderGeometry(radius, radius, height, 18), tankMat);
    cyl.position.set(x, height / 2, z);
    cyl.castShadow = true;
    cyl.receiveShadow = true;
    group.add(cyl);

    const dome = new THREE.Mesh(
      new THREE.SphereGeometry(radius, 18, 10, 0, Math.PI * 2, 0, Math.PI / 2),
      steelTrimMat,
    );
    dome.position.set(x, height, z);
    group.add(dome);

    addBox(x, height / 2, z, radius * 1.76, height, radius * 1.76, new THREE.MeshBasicMaterial({ visible: false }), {
      castShadow: false,
      receiveShadow: false,
      mapKind: 'cover',
    }).visible = false;
    addGrappleAnchor(x, height + 0.2, z + radius * 0.62);
  };

  // =========================================================================
  // 0. ARID CANYON FLOOR, TURQUOISE DAM RESERVOIR & SANDSTONE MESAS
  // =========================================================================
  // Playable 600m x 600m Desert Basin Floor
  addBox(20, -0.5, 0, 610, 1, 610, desertSandMat, {
    castShadow: false,
    receiveShadow: true,
    grappleable: false,
  });

  // Expansive outer desert canyon floor to horizon
  const outerDesert = new THREE.Mesh(new THREE.PlaneGeometry(1850, 1850), outerSandMat);
  outerDesert.rotation.x = -Math.PI / 2;
  outerDesert.position.set(20, -0.15, 0);
  group.add(outerDesert);

  // Towering Layered Red-Sandstone Canyon Mesas & Buttes surrounding the 600m valley
  const mesaSpecs: [number, number, number, number, number][] = [
    [-365, 76, 175, 130, 260],
    [-370, 92, -110, 140, 280],
    [-190, 82, 375, 290, 125],
    [130, 88, 375, 310, 125],
    [400, 96, 120, 140, 280],
    [405, 86, -150, 145, 270],
    [-110, 78, -380, 280, 125],
    [180, 94, -385, 290, 130],
  ];
  for (const [mx, mh, mz, mw, md] of mesaSpecs) {
    const baseMesa = new THREE.Mesh(
      new THREE.CylinderGeometry(Math.max(mw, md) * 0.42, Math.max(mw, md) * 0.64, mh, 7),
      canyonCliffMat,
    );
    baseMesa.position.set(mx, mh * 0.48, mz);
    baseMesa.rotation.y = (mx * 0.025) % Math.PI;
    group.add(baseMesa);

    const upperCap = new THREE.Mesh(
      new THREE.CylinderGeometry(Math.max(mw, md) * 0.34, Math.max(mw, md) * 0.41, mh * 0.24, 7),
      sandstoneMat,
    );
    upperCap.position.set(mx, mh * 0.96, mz);
    upperCap.rotation.y = baseMesa.rotation.y;
    group.add(upperCap);
  }

  // Perimeter canyon cliff walls sealing the 600m x 600m bounds cleanly
  addBox(-280, 7, 0, 4, 14, 600, canyonCliffMat, { grappleable: false });
  addBox(320, 7, 0, 4, 14, 600, canyonCliffMat, { grappleable: false });
  addBox(20, 7, 300, 600, 14, 4, canyonCliffMat, { grappleable: false });
  addBox(20, 7, -300, 600, 14, 4, canyonCliffMat, { grappleable: false });

  // Al-Qasr Hydroelectric Reservoir Lake (North-West of the Dam Wall: x: -158..-18, z: -26..+82)
  const reservoirWater = new THREE.Mesh(new THREE.PlaneGeometry(142, 108), reservoirWaterMat);
  reservoirWater.rotation.x = -Math.PI / 2;
  reservoirWater.position.set(-88, 1.45, 28);
  reservoirWater.receiveShadow = true;
  group.add(reservoirWater);
  // Retaining embankment walls sealing the reservoir edges so players stay on dry routes
  addBox(-158, 2.2, 28, 3.2, 4.4, 110, damConcreteMat, { mapKind: 'wall' });
  addBox(-88, 2.2, -26, 142, 4.4, 3.2, damConcreteMat, { mapKind: 'wall' });
  addBox(-18, 2.2, 28, 3.2, 4.4, 110, damConcreteMat, { mapKind: 'wall' });

  // =========================================================================
  // 1. DESERT HIGHWAY, DAM CREST, CITADEL COURTYARDS & ROADWAY LIGHTING
  // =========================================================================
  // Road 1: Oasis Canyon Highway (NS, x = -222..-198, z = 104..284)
  addDesertRoad(-222, -198, 104, 284, 'NS');
  // Intersection 1: Bazaar Checkpoint (90° Turn East!)
  addDesertRoad(-222, -198, 84, 104, 'PLAZA');
  // Road 2: Dam Approach & Spillway Road (EW, x = -198..+24, z = 84..106)
  addDesertRoad(-198, 24, 84, 106, 'EW');
  // Sector 2: Solar Concentrator & Power Substation Courtyard
  addDesertRoad(24, 114, 26, 112, 'PLAZA');
  // Road 3: Citadel Ridge Road (NS, x = +64..+88, z = -196..+26)
  addDesertRoad(64, 88, -196, 26, 'NS');
  // Intersection 2: Citadel Gatehouse Courtyard (90° Turn East!)
  addDesertRoad(44, 116, -234, -196, 'PLAZA');
  // Road 4: Citadel Causeway (EW, x = +116..+224, z = -222..-198)
  addDesertRoad(116, 224, -222, -198, 'EW');
  // Sector 4: Sunbreaker Summit Citadel Apron
  addDesertRoad(224, 304, -268, -162, 'PLAZA');

  // Minimap visual hints for major flanking routes (West Cliff Trail, Spillway Basin, East Trench)
  minimapRects.push({ minX: -258, maxX: -236, minZ: 132, maxZ: 244, kind: 'road' });
  minimapRects.push({ minX: -120, maxX: -14, minZ: 112, maxZ: 128, kind: 'road' });
  minimapRects.push({ minX: 98, maxX: 146, minZ: -160, maxZ: -64, kind: 'road' });

  // Warm desert sodium streetlamps lining the main assault routes
  for (const lz of [258, 226, 192, 158, 124]) {
    addStreetLamp(-224, lz, 1, 0);
    addStreetLamp(-196, lz, -1, 0);
  }
  for (const lx of [-182, -154, -134, -2, 16]) {
    addStreetLamp(lx, 82, 0, 1);
    addStreetLamp(lx, 108, 0, -1);
  }
  for (const lz of [10, -20, -76, -114, -152, -182]) {
    addStreetLamp(62, lz, 1, 0);
    addStreetLamp(90, lz, -1, 0);
  }
  for (const lx of [134, 164, 194, 214]) {
    addStreetLamp(lx, -224, 0, 1);
    addStreetLamp(lx, -196, 0, -1);
  }

  // =========================================================================
  // 2. SECTOR 1 — OASIS CANYON PASS, TWIN ARCH, CLIFF TRAIL & CARAVANSERAI
  // =========================================================================
  // Canyon framing cliff ridges & bazaar blocks (keeping West Cliff Trail & East Caravanserai open!)
  addCitadelBlock(-276, -260, 118, 284, 18, 'cliff');
  addCitadelBlock(-236, -224, 154, 214, 10, 'sandstone'); // Separates Highway from West Cliff Trail
  addCitadelBlock(-248, -180, 284, 296, 12, 'cliff'); // Seals south insertion canyon mouth
  addCitadelBlock(-194, -148, 222, 274, 11, 'plaster');
  addCitadelBlock(-194, -148, 114, 152, 12, 'sandstone');
  addCitadelBlock(-250, -162, 42, 78, 15, 'cliff'); // North canyon wall at Bazaar Checkpoint forcing East turn!

  // ICONIC LANDMARK: Twin Natural Sandstone Rock Arch spanning Oasis Canyon Highway at z = 212
  addBox(-225.5, 6.2, 212, 5.2, 12.4, 8.2, canyonCliffMat, { mapKind: 'wall' });
  addBox(-194.5, 6.2, 212, 5.2, 12.4, 8.2, canyonCliffMat, { mapKind: 'wall' });
  addBox(-210, 12.6, 212, 36.2, 3.6, 7.6, canyonCliffMat, { solid: false });
  addBox(-210, 14.5, 212, 26.0, 1.8, 5.4, sandstoneMat, { solid: false });

  // WEST FLANKING ROUTE: Elevated Sandstone Cliff Trail (x: -256..-238, z: 154..214, y = 3.6m)
  addBox(-247, 1.8, 184, 18, 3.6, 60, sandstoneMat, { mapKind: 'elevated' });
  addRamp(-255, -239, 214, 234, 'z', 234, 214, 0.0, 3.6);
  addRamp(-255, -239, 134, 154, 'z', 134, 154, 0.0, 3.6);
  addSandbagEmplacement(-243, 194, 1.4, 5.6, 3.6);
  addSandbagEmplacement(-243, 170, 1.4, 5.6, 3.6);
  addGrappleAnchor(-238.2, 3.9, 184);

  // EAST FLANKING ROUTE: Enterable Two-Story Sandstone Caravanserai / Bazaar (x: -192..-156, z: 160..208)
  addBox(-174, 4.6, 184, 36.4, 0.52, 48.4, citadelTileMat, { mapKind: 'elevated' }); // Walkable rooftop parapet!
  addBox(-174, 2.3, 207.6, 36, 4.6, 0.8, sandstoneMat, { mapKind: 'wall' }); // South wall
  addBox(-156.4, 2.3, 184, 0.8, 4.6, 48, sandstoneMat, { mapKind: 'wall' }); // East wall
  // North wall with 12m wide courtyard exit (x: -180..-168)
  addBox(-186, 2.3, 160.4, 12, 4.6, 0.8, sandstoneMat, { mapKind: 'wall' });
  addBox(-162, 2.3, 160.4, 12, 4.6, 0.8, sandstoneMat, { mapKind: 'wall' });
  // West highway-facing wall with 12m main bazaar entrance (z: 178..190)
  addBox(-191.6, 2.3, 169, 0.8, 4.6, 18, ochrePlasterMat, { mapKind: 'wall' });
  addBox(-191.6, 2.3, 199, 0.8, 4.6, 18, ochrePlasterMat, { mapKind: 'wall' });
  // Rooftop crenellated sniper parapet facing Canyon Highway
  addBox(-191.5, 5.4, 172, 0.5, 1.2, 16, sandstoneMat);
  addBox(-191.5, 5.4, 196, 0.5, 1.2, 16, sandstoneMat);
  // Interior ramp on East side leading cleanly up to Caravanserai rooftop!
  addRamp(-164, -158, 174, 194, 'z', 194, 174, 0.0, 4.6);
  addGrappleAnchor(-191.4, 5.0, 184);
  addCrateStack(-178, 0, 194);
  addSandbagEmplacement(-174, 176, 5.4, 1.3);
  // Colorful bazaar market stalls lining outer highway sidewalk (non-blocking)
  addBazaarStall(-194.2, 196, Math.PI / 2, 0);
  addBazaarStall(-194.2, 172, Math.PI / 2, 1);
  addBazaarStall(-224.2, 146, -Math.PI / 2, 2);

  // Allied Forward Staging Tent & Comms Mast behind Insertion Spawn (-210, 0, 268)
  const insertTent = new THREE.Group();
  insertTent.position.set(-201.5, 0, 275);
  for (const [tx, tz] of [[-2.2, -2.5], [2.2, -2.5], [-2.2, 2.5], [2.2, 2.5]]) {
    const leg = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.07, 2.9, 6), steelTrimMat);
    leg.position.set(tx, 1.45, tz);
    insertTent.add(leg);
  }
  const tentCanopy = new THREE.Mesh(new THREE.BoxGeometry(5.0, 0.14, 5.6), awningOchreMat);
  tentCanopy.position.y = 2.95;
  insertTent.add(tentCanopy);
  const insertMast = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.08, 6.8, 6), steelTrimMat);
  insertMast.position.set(2.0, 3.4, -2.2);
  insertTent.add(insertMast);
  const insertBeacon = new THREE.Mesh(new THREE.SphereGeometry(0.22, 8, 8), friendlyGreenMat);
  insertBeacon.position.set(2.0, 6.9, -2.2);
  insertTent.add(insertBeacon);
  group.add(insertTent);

  // Sector 1 Highway Convoy Wrecks, Barricades & Bazaar Checkpoint
  addDesertTruck(-216, 244, 0.12, true);
  addDestructibleBarricade('l3-bar-r1a', -205, 236, 0, 4.6);
  addDesertMrap(-206, 218, -0.15);
  addSandbagEmplacement(-216, 196, 5.6, 1.35);
  addDestructibleBarricade('l3-bar-r1b', -208, 178, 0.08, 4.8);
  addDesertTruck(-215, 162, -0.18, false);
  addBox(-204, 1.6, 146, 3.4, 3.2, 8.6, containerTanMat, { mapKind: 'cover' });
  addWatchtower(-188, 128);
  addSearchlightTower('sl-l3-bazaar', -188, 10.4, 128, Math.PI * 0.85, 0.9, 0.45, 0.5, 0.2);

  // Bazaar Checkpoint Gate Archway (z = 110) & 90° East Turn Fortifications
  addBox(-222, 3.6, 110, 2.4, 7.2, 2.4, sandstoneMat);
  addBox(-198, 3.6, 110, 2.4, 7.2, 2.4, sandstoneMat);
  addBox(-210, 7.2, 110, 26.5, 1.8, 2.6, sandstoneMat, { solid: false });
  addSandbagEmplacement(-215, 98, 6.0, 1.35);
  addDestructibleBarricade('l3-bar-gate', -204, 98, 0, 4.6);
  addDesertTruck(-204, 88, Math.PI / 2 - 0.15, true);
  addCrateStack(-218, 0, 88);

  // =========================================================================
  // 3. SECTOR 2 — AL-QASR HYDROELECTRIC DAM, SPILLWAY BASIN & SOLAR SUBSTATION
  // =========================================================================
  // Dam Approach defenses (x: -190..-134)
  addDesertMrap(-174, 91, Math.PI / 2 + 0.12);
  addDestructibleBarricade('l3-bar-damw', -144, 97, Math.PI / 2, 4.8);
  addCitadelBlock(-186, -126, 114, 148, 13, 'plaster');

  // ICONIC LANDMARK: AL-QASR HYDROELECTRIC DAM CREST (x: -110..-26, z: 85..105, y = 4.2m)
  addBox(-68, 2.1, 95, 84, 4.2, 20.0, damConcreteMat, { mapKind: 'elevated' });
  addRamp(-132, -110, 86, 104, 'x', -132, -110, 0.0, 4.2);
  addRamp(-26, -4, 86, 104, 'x', -4, -26, 0.0, 4.2);
  // Armored dam crest parapets with tactical firing gaps
  addBox(-96, 4.85, 85.4, 22, 1.25, 0.5, barrierMat);
  addBox(-68, 4.85, 85.4, 22, 1.25, 0.5, barrierMat);
  addBox(-40, 4.85, 85.4, 22, 1.25, 0.5, barrierMat);
  addBox(-96, 4.85, 104.6, 22, 1.25, 0.5, barrierMat);
  addBox(-68, 4.85, 104.6, 22, 1.25, 0.5, barrierMat);
  addBox(-40, 4.85, 104.6, 22, 1.25, 0.5, barrierMat);
  // Towering Concrete Spillway Intake Pylons & Overhead Dam Service Gantry
  for (const dx of [-102, -68, -34]) {
    addBox(dx, 7.6, 84.5, 3.2, 7.0, 2.6, damConcreteMat);
    addBox(dx, 7.6, 105.5, 3.2, 7.0, 2.6, damConcreteMat);
    const gantryBeam = new THREE.Mesh(new THREE.BoxGeometry(2.6, 1.2, 23.0), craneYellowMat);
    gantryBeam.position.set(dx, 10.6, 95);
    group.add(gantryBeam);
    const damBeacon = new THREE.Mesh(new THREE.SphereGeometry(0.32, 8, 8), beaconRedMat);
    damBeacon.position.set(dx, 11.5, 95);
    group.add(damBeacon);
    addGrappleAnchor(dx, 11.1, 95);
  }
  // Dam crest cover emplacements
  addSandbagEmplacement(-86, 92, 1.4, 5.8, 4.2);
  addBox(-68, 4.2 + 1.5, 98.2, 6.8, 3.0, 3.0, containerOliveMat, { mapKind: 'cover' });
  addSandbagEmplacement(-50, 92, 1.4, 5.8, 4.2);

  // LOWER DRY SPILLWAY BASIN FLANK ROUTE (South of Dam: x: -120..-14, z: 112..128, y = 0m)
  addCitadelBlock(-124, -12, 134, 166, 14, 'cliff'); // South cliff framing the spillway trench
  addSandbagEmplacement(-92, 120, 1.4, 5.2);
  addBox(-68, 1.5, 118, 6.4, 3.0, 3.0, containerRustMat, { mapKind: 'cover' });
  addCrateStack(-46, 0, 122);
  addDestructibleBarricade('l3-bar-spill', -26, 120, Math.PI / 2, 4.6);

  // East Dam Bridgehead into Solar Substation Courtyard
  addDesertTruck(6, 90, Math.PI / 2 + 0.14, false);
  addDestructibleBarricade('l3-bar-dame', 18, 96, Math.PI / 2, 4.8);

  // SOLAR CONCENTRATOR ARRAY & CITADEL POWER RELAY COURTYARD (x: 24..114, z: 26..112)
  // East Substation Tower & Giant Solar Receiver Pylon sealing East flank
  addCitadelBlock(116, 154, 24, 118, 16, 'dam');
  const receiverTower = new THREE.Mesh(new THREE.CylinderGeometry(3.2, 4.4, 26, 12), damConcreteMat);
  receiverTower.position.set(135, 29, 72);
  group.add(receiverTower);
  const receiverGlow = new THREE.Mesh(new THREE.CylinderGeometry(3.6, 3.6, 4.4, 12), lampGlowMat);
  receiverGlow.position.set(135, 43, 72);
  group.add(receiverGlow);
  addSearchlightTower('sl-l3-solar', 117, 16.3, 72, -Math.PI / 2, 0.95, 0.44, 0.52, 1.3);

  // North Substation framing blocks leaving Road 3 exit open (x: 62..90)
  addCitadelBlock(4, 60, -8, 24, 13, 'sandstone');
  addCitadelBlock(92, 152, -8, 24, 13, 'sandstone');

  // Elevated West Solar Control Catwalk (x: 26..36, z: 36..72, y = 4.6m)
  addBox(31, 4.4, 54, 10, 0.48, 36, catwalkMat, { mapKind: 'elevated' });
  addRamp(26.5, 35.5, 72, 86, 'z', 86, 72, 0.0, 4.6);
  addGrappleAnchor(35.8, 4.8, 46);

  // ENTERABLE TWO-STORY HYDRO TURBINE HALL (South edge of Courtyard: x: 34..98, z: 112..138)
  addBox(66, 4.8, 125, 64.4, 0.55, 26.4, damConcreteMat, { mapKind: 'elevated' }); // Walkable roof parapet!
  addBox(66, 2.4, 137.6, 64, 4.8, 0.8, damConcreteMat, { mapKind: 'wall' }); // South wall
  addBox(34.4, 2.4, 125, 0.8, 4.8, 26, damConcreteMat, { mapKind: 'wall' }); // West wall
  addBox(97.6, 2.4, 125, 0.8, 4.8, 26, damConcreteMat, { mapKind: 'wall' }); // East wall
  // North wall facing Relay Courtyard with TWO wide turbine bay doors (x: 44..56 and x: 76..88)
  addBox(39, 2.4, 112.4, 10, 4.8, 0.8, damConcreteMat, { mapKind: 'wall' });
  addBox(66, 2.4, 112.4, 20, 4.8, 0.8, damConcreteMat, { mapKind: 'wall' });
  addBox(93, 2.4, 112.4, 10, 4.8, 0.8, damConcreteMat, { mapKind: 'wall' });
  // Rooftop parapet cover overlooking Relay Courtyard
  addBox(50, 5.65, 112.5, 18, 1.2, 0.45, barrierMat);
  addBox(82, 5.65, 112.5, 18, 1.2, 0.45, barrierMat);
  // Exterior ramp on East side up to Turbine Hall roof
  addRamp(98.5, 105.5, 113, 131, 'z', 131, 113, 0.0, 4.8);
  addGrappleAnchor(66, 5.2, 112.6);
  // Three composite bronze-and-steel Hydro Turbine Generators inside the hall!
  for (const gx of [48, 66, 84]) {
    const gen = new THREE.Mesh(new THREE.CylinderGeometry(2.1, 2.4, 3.6, 14), bronzeTurbineMat);
    gen.position.set(gx, 1.8, 126);
    gen.castShadow = true;
    group.add(gen);
    const genRing = new THREE.Mesh(new THREE.CylinderGeometry(2.55, 2.55, 0.4, 14), cautionMat);
    genRing.position.set(gx, 0.25, 126);
    group.add(genRing);
    addBox(gx, 1.8, 126, 4.2, 3.6, 4.2, new THREE.MeshBasicMaterial({ visible: false }), {
      castShadow: false,
      receiveShadow: false,
      mapKind: 'cover',
    }).visible = false;
  }

  // Citadel Power Relay Core Objective (68, 0, 74) + Solar Panel Cover Arrays
  const relayPosition = new THREE.Vector3(68, 0, 74);
  const relayRig = createDefenseRelayModel();
  relayRig.root.position.copy(relayPosition);
  group.add(relayRig.root);
  addBox(68, 1.4, 74, 3.0, 2.8, 3.0, new THREE.MeshBasicMaterial({ visible: false }), {
    castShadow: false,
    receiveShadow: false,
    grappleable: false,
    mapKind: 'cover',
  }).visible = false;
  const relayHazardRing = new THREE.Mesh(new THREE.RingGeometry(4.4, 5.4, 24), cautionMat);
  relayHazardRing.rotation.x = -Math.PI / 2;
  relayHazardRing.position.set(68, 0.06, 74);
  group.add(relayHazardRing);

  addSolarArray(52, 86, 0);
  addSolarArray(86, 86, 0);
  addSolarArray(52, 58, 0);
  addSolarArray(86, 58, 0);
  addDestructibleBarricade('l3-bar-relay-s', 68, 92, 0, 5.4);
  addDestructibleBarricade('l3-bar-relay-n', 68, 52, 0, 5.4);
  addDesertMrap(100, 94, -0.45);
  addWatchtower(102, 40);

  // =========================================================================
  // 4. SECTOR 3 — RAIL VIADUCT GORGE, ARMORED FOUNDRY, TRENCHES & GATEHOUSE
  // =========================================================================
  // ICONIC LANDMARK: ELEVATED STEEL RAIL VIADUCT (x: 26..126, z: -58..-44, y = 5.6m)
  addBox(76, 5.35, -51, 100, 0.6, 14.0, catwalkMat, { mapKind: 'elevated' });
  addBox(76, 6.2, -44.2, 100, 1.15, 0.45, rustSteelMat);
  addBox(76, 6.2, -57.8, 100, 1.15, 0.45, rustSteelMat);
  // Heavy poured-concrete viaduct piers straddling Citadel Ridge Road
  for (const px of [44, 60, 92, 108]) {
    addBox(px, 2.6, -51, 3.4, 5.2, 11.5, damConcreteMat);
  }
  // Dual steel railway tracks & two armored cargo railcars sitting on the Viaduct deck!
  for (const rz of [-54.5, -47.5]) {
    const rail = new THREE.Mesh(new THREE.BoxGeometry(98, 0.14, 0.28), steelTrimMat);
    rail.position.set(76, 5.72, rz);
    group.add(rail);
  }
  addBox(56, 5.6 + 1.65, -51, 12.5, 3.3, 3.6, containerRustMat, { mapKind: 'cover' });
  addBox(96, 5.6 + 1.65, -51, 12.5, 3.3, 3.6, containerNavyMat, { mapKind: 'cover' });
  // West & East wide approach ramps up to the Rail Viaduct
  addRamp(28, 38, -44, -22, 'z', -22, -44, 0.0, 5.6);
  addRamp(114, 124, -44, -22, 'z', -22, -44, 0.0, 5.6);
  addGrappleAnchor(76, 6.0, -44.0);
  addGrappleAnchor(60, 6.0, -58.0);
  addGrappleAnchor(92, 6.0, -58.0);
  addSearchlightTower('sl-l3-viaduct', 76, 6.8, -44.4, 0, 1.05, 0.5, 0.48, 2.5);

  // WEST FLANK: ENTERABLE ARMORED VEHICLE FOUNDRY (x: 6..58, z: -162..-92)
  addBox(32, 9.6, -127, 52.4, 0.72, 70.4, sandstoneMat, { mapKind: 'elevated' }); // Roof
  addBox(6.4, 4.8, -127, 0.8, 9.6, 70, sandstoneMat, { mapKind: 'wall' }); // West wall
  addBox(32, 4.8, -92.4, 52, 9.6, 0.8, sandstoneMat, { mapKind: 'wall' }); // South wall
  // North wall with wide 18m exit bay (x: 24..42) leading into Citadel Gatehouse!
  addBox(15, 4.8, -161.6, 18, 9.6, 0.8, sandstoneMat, { mapKind: 'wall' });
  addBox(50, 4.8, -161.6, 16, 9.6, 0.8, sandstoneMat, { mapKind: 'wall' });
  // East wall facing Citadel Ridge Road with TWO wide 14m bay entrances (z: -148..-134 & z: -116..-102)
  addBox(57.6, 4.8, -155, 0.8, 9.6, 14, sandstoneMat, { mapKind: 'wall' });
  addBox(57.6, 4.8, -125, 0.8, 9.6, 18, sandstoneMat, { mapKind: 'wall' });
  addBox(57.6, 4.8, -97, 0.8, 9.6, 10, sandstoneMat, { mapKind: 'wall' });
  addGrappleAnchor(57.5, 10.0, -142);
  addGrappleAnchor(57.5, 10.0, -110);
  // Foundry Interior Mezzanine Catwalk along West wall (y = 4.6m) + Ramp
  addBox(14, 4.4, -127, 14, 0.48, 56, catwalkMat, { mapKind: 'elevated' });
  addBox(20.8, 5.2, -138, 0.38, 1.15, 28, steelTrimMat);
  addRamp(21.2, 26.8, -122, -104, 'z', -104, -122, 0.0, 4.6);
  addGrappleAnchor(21.0, 4.9, -142);
  // Foundry Interior Props: Overhead yellow gantry crane, warm bay lights, MRAP hulls & crates
  const foundryCrane = new THREE.Mesh(new THREE.BoxGeometry(48, 0.9, 1.6), craneYellowMat);
  foundryCrane.position.set(32, 8.1, -126);
  group.add(foundryCrane);
  for (const [lx, lz] of [[24, -146], [44, -146], [24, -126], [44, -126], [24, -106], [44, -106]]) {
    const lamp = new THREE.Mesh(new THREE.BoxGeometry(3.4, 0.18, 0.8), lampGlowMat);
    lamp.position.set(lx, 9.15, lz);
    group.add(lamp);
  }
  addDesertMrap(36, -138, Math.PI / 2);
  addDesertMrap(38, -108, Math.PI / 2 - 0.16);
  addBox(28, 1.6, -122, 3.6, 3.2, 9.2, containerTanMat, { mapKind: 'cover' });
  addCrateStack(46, 0, -124);

  // EAST FLANK: SANDSTONE CLIFF TERRACE, FUEL FARM & TRENCH NETWORK (x: 96..162, z: -162..-72)
  addFuelTank(118, -94, 4.0, 8.2);
  addFuelTank(140, -94, 4.0, 8.2);
  addFuelTank(118, -128, 4.0, 8.2);
  addFuelTank(140, -128, 4.0, 8.2);
  addSandbagEmplacement(102, -110, 1.4, 8.6);
  addSandbagEmplacement(106, -144, 6.2, 1.4);
  addDestructibleBarricade('l3-bar-eastflank', 104, -84, 0, 4.8);
  addCitadelBlock(162, 198, -166, -60, 16, 'cliff'); // East canyon cliff wall

  // Citadel Ridge Road Street Cover & Fortifications (z: -190..+10)
  addDesertTruck(71, -16, 0.14, false);
  addDestructibleBarricade('l3-bar-r3a', 80, -24, 0, 4.8);
  addDesertMrap(80, -82, -0.18);
  addSandbagEmplacement(69, -104, 5.6, 1.35);
  addDestructibleBarricade('l3-bar-r3b', 78, -126, 0.08, 5.0);
  addBox(69, 1.6, -152, 3.6, 3.2, 8.8, containerRustMat, { mapKind: 'cover' });
  addSandbagEmplacement(82, -174, 5.8, 1.35);

  // CITADEL GATEHOUSE FORTRESS (x: 44..116, z: -234..-196 — 90° Turn East!)
  // Monumental Sandstone Citadel Archway facing South onto Citadel Ridge Road (z = -194)
  addBox(61, 5.2, -194, 5.2, 10.4, 5.2, sandstoneMat);
  addBox(91, 5.2, -194, 5.2, 10.4, 5.2, sandstoneMat);
  addBox(76, 9.6, -194, 36, 2.4, 5.6, sandstoneMat, { solid: false });
  addGrappleAnchor(76, 10.8, -192);
  addSandbagEmplacement(62, -212, 1.4, 7.2);
  addSandbagEmplacement(92, -212, 1.4, 7.2);
  addDestructibleBarricade('l3-bar-gatehouse', 112, -210, Math.PI / 2, 5.0);
  addWatchtower(52, -226);
  addSearchlightTower('sl-l3-gatehouse', 52, 10.4, -226, 0.65, 0.95, 0.46, 0.48, 1.9);
  addCitadelBlock(12, 144, -278, -240, 16, 'sandstone'); // North Citadel Wall forcing East turn!
  addCitadelBlock(-26, 38, -238, -176, 15, 'cliff'); // West Citadel Cliff

  // =========================================================================
  // 5. SECTOR 4 — CITADEL CAUSEWAY, SATELLITE ARRAY & SUNBREAKER SUMMIT LZ
  // =========================================================================
  // Citadel Causeway framing bastions & armored roadblocks (x: 116..224, z: -222..-198)
  addCitadelBlock(136, 214, -272, -228, 15, 'sandstone');
  addCitadelBlock(136, 214, -192, -148, 14, 'plaster');
  addDesertTruck(134, -214, Math.PI / 2 + 0.14, true);
  addDestructibleBarricade('l3-bar-r4a', 152, -206, Math.PI / 2, 4.8);
  addDesertMrap(170, -214, Math.PI / 2 - 0.12);
  addBox(188, 1.6, -204, 8.2, 3.2, 3.4, containerTanMat, { mapKind: 'cover' });
  addSandbagEmplacement(204, -214, 1.4, 6.6);
  addDestructibleBarricade('l3-bar-r4b', 216, -206, Math.PI / 2, 4.8);
  addSearchlightTower('sl-l3-causeway', 208, 15.2, -234, Math.PI * 0.25, 1.0, 0.48, 0.48, 0.8);

  // SUNBREAKER SUMMIT CITADEL APRON & EXTRACTION HELIPAD LZ (x: 224..304, z: -268..-162)
  const extractionPosition = new THREE.Vector3(264, 0, -212);
  const helipad = new THREE.Mesh(new THREE.PlaneGeometry(26, 26), helipadMat);
  helipad.rotation.x = -Math.PI / 2;
  helipad.position.set(264, 0.08, -212);
  helipad.receiveShadow = true;
  group.add(helipad);
  minimapRects.push({ minX: 251, maxX: 277, minZ: -225, maxZ: -199, kind: 'lz' });

  const extractionRig = createExtractionBeaconModel();
  extractionRig.root.position.copy(extractionPosition);
  extractionRig.root.visible = false;
  group.add(extractionRig.root);

  // Summit LZ tactical cover containers, sandbags & approach strobes
  addBox(238, 1.6, -230, 8.6, 3.2, 3.4, containerOliveMat, { mapKind: 'cover' });
  addBox(238, 1.6, -194, 8.6, 3.2, 3.4, containerRustMat, { mapKind: 'cover' });
  addSandbagEmplacement(246, -212, 1.4, 6.8);
  addCrateStack(286, 0, -214);
  for (const [sx, sz] of [[251, -199], [277, -199], [251, -225], [277, -225]]) {
    const post = new THREE.Mesh(new THREE.CylinderGeometry(0.1, 0.14, 0.85, 6), steelTrimMat);
    post.position.set(sx, 0.42, sz);
    group.add(post);
    const strobe = new THREE.Mesh(new THREE.SphereGeometry(0.2, 8, 8), friendlyGreenMat);
    strobe.position.set(sx, 0.92, sz);
    group.add(strobe);
  }

  // ICONIC SUMMIT LANDMARK: Colossal Parabolic Satellite Uplink Array & Command Obelisk Tower (NE Summit)
  addCitadelBlock(274, 308, -288, -246, 18, 'dam');
  const dishBase = new THREE.Mesh(new THREE.CylinderGeometry(3.5, 4.8, 5.2, 12), steelTrimMat);
  dishBase.position.set(290, 20.6, -266);
  group.add(dishBase);
  const giantDish = new THREE.Mesh(new THREE.CylinderGeometry(11.5, 2.2, 3.2, 18), dishWhiteMat);
  giantDish.position.set(290, 26.2, -264);
  giantDish.rotation.x = 0.65;
  giantDish.rotation.z = -0.25;
  group.add(giantDish);
  const dishFeed = new THREE.Mesh(new THREE.CylinderGeometry(0.24, 0.36, 7.5, 8), steelTrimMat);
  dishFeed.position.set(288.5, 29.8, -260);
  dishFeed.rotation.x = 0.65;
  group.add(dishFeed);
  const dishBeacon = new THREE.Mesh(new THREE.SphereGeometry(0.55, 8, 8), beaconRedMat);
  dishBeacon.position.set(287.5, 33.2, -257.5);
  group.add(dishBeacon);
  addSearchlightTower('sl-l3-summit', 275, 18.3, -248, -Math.PI * 0.72, 0.95, 0.42, 0.48, 3.4);

  // Parked Desert Heavy Assault Rotorcraft Silhouette on South Summit Pad (non-blocking landmark)
  const parkedHeli = new THREE.Group();
  parkedHeli.position.set(276, 0, -172);
  parkedHeli.rotation.y = -0.65;
  const hBody = new THREE.Mesh(new THREE.BoxGeometry(3.4, 2.6, 12.2), armorSandMat);
  hBody.position.y = 2.0;
  parkedHeli.add(hBody);
  const hCockpit = new THREE.Mesh(new THREE.BoxGeometry(2.8, 1.5, 3.2), glassDarkMat);
  hCockpit.position.set(0, 2.35, 6.2);
  parkedHeli.add(hCockpit);
  const hTail = new THREE.Mesh(new THREE.BoxGeometry(1.1, 1.3, 8.6), armorSandMat);
  hTail.position.set(0, 2.6, -9.2);
  parkedHeli.add(hTail);
  const hRotorHub = new THREE.Mesh(new THREE.CylinderGeometry(0.45, 0.55, 1.2, 8), steelTrimMat);
  hRotorHub.position.set(0, 3.8, 0.5);
  parkedHeli.add(hRotorHub);
  const hBlade1 = new THREE.Mesh(new THREE.BoxGeometry(15.5, 0.12, 0.52), truckDarkMat);
  hBlade1.position.set(0, 4.35, 0.5);
  parkedHeli.add(hBlade1);
  const hBlade2 = new THREE.Mesh(new THREE.BoxGeometry(0.52, 0.12, 15.5), truckDarkMat);
  hBlade2.position.set(0, 4.35, 0.5);
  parkedHeli.add(hBlade2);
  group.add(parkedHeli);

  // =========================================================================
  // 5B. HIGH-FIDELITY CITADEL & BAZAAR NAVIGATION LANDMARKS
  // =========================================================================
  // 1) Sunbreaker Citadel Broadcast Relay Tower atop North Causeway Bastion (175, 15, -250 -> 53m apex)
  const citadelRadioTower = createBroadcastRadioTower({
    height: 32,
    baseWidth: 4.8,
    topWidth: 1.15,
    primaryColor: 0xc2410c, // Weathered terracotta-orange steel
    secondaryColor: 0xe7dfd1, // Bleached desert sandstone-white
    guyWireSpread: 8.5,
  });
  citadelRadioTower.position.set(175, 15, -250);
  group.add(citadelRadioTower);

  // 2) Ancient Ruined Sandstone Colonnade & Broken Clock-Arch framing Bazaar Checkpoint (z = 79.2)
  const bazaarRuins = createUrbanRuinsLandmark({
    masonryMat: sandstoneMat,
    trimMat: ochrePlasterMat,
    brickMat: canyonCliffMat,
    steelMat: rustSteelMat,
    emberMat: emberGlowMat,
  });
  bazaarRuins.position.set(-210, 0, 79.2);
  group.add(bazaarRuins);
  addBox(-210, 7.0, 79.0, 14.4, 14.0, 2.5, new THREE.MeshBasicMaterial({ visible: false }), {
    castShadow: false,
    receiveShadow: false,
    grappleable: false,
    mapKind: 'wall',
  }).visible = false;

  // 3) Heroic Citadel Guardian Statue anchoring Citadel Gatehouse Courtyard axis (76, 0, -231.5)
  const gatehouseStatue = createCivicMemorialStatue(sandstoneMat, ochrePlasterMat);
  gatehouseStatue.group.position.set(76, 0, -231.5);
  group.add(gatehouseStatue.group);
  const gateStatueSpan = gatehouseStatue.baseHalfExtent * 2;
  addBox(76, 1.65, -231.5, gateStatueSpan, 3.3, gateStatueSpan, new THREE.MeshBasicMaterial({ visible: false }), {
    castShadow: false,
    receiveShadow: false,
    grappleable: false,
    mapKind: 'cover',
  }).visible = false;

  // =========================================================================
  // 6. INSTANCED DESERT OASIS PALMS & SANDSTONE CANYON BOULDERS (LOW DRAW CALLS!)
  // =========================================================================
  let seed = 9317;
  const rand = () => {
    seed = (seed * 16807) % 2147483647;
    return (seed - 1) / 2147483646;
  };

  const isClearForDesertProp = (px: number, pz: number): boolean => {
    if (px > -264 && px < -144 && pz > 76 && pz < 290) return false; // Sector 1 highway, trail & caravanserai
    if (px > -204 && px < 156 && pz > 20 && pz < 150) return false; // Dam, Spillway, Reservoir & Substation
    if (px > -164 && px < -12 && pz > -34 && pz < 86) return false; // Reservoir Lake
    if (px > 0 && px < 166 && pz > -170 && pz < 28) return false; // Viaduct, Foundry, Road 3 & East Trench
    if (px > 32 && px < 312 && pz > -290 && pz < -144) return false; // Gatehouse, Causeway & Summit LZ
    return true;
  };

  // 110 Instanced Desert Date Palms clustering near the Oasis Pass & Reservoir shoreline
  const palmCoords: [number, number, number][] = [];
  for (let i = 0; i < 360 && palmCoords.length < 112; i++) {
    const px = -268 + rand() * 572;
    const pz = -286 + rand() * 572;
    if (!isClearForDesertProp(px, pz)) continue;
    palmCoords.push([px, pz, 0.85 + rand() * 0.65]);
  }
  if (palmCoords.length > 0) {
    const palmTrunkMat = new THREE.MeshStandardMaterial({ color: 0x6b4f35, roughness: 0.94 });
    const palmLeafMat = new THREE.MeshStandardMaterial({ color: 0x4b6a37, roughness: 0.85 });
    const trunks = new THREE.InstancedMesh(new THREE.CylinderGeometry(0.2, 0.36, 6.2, 7), palmTrunkMat, palmCoords.length);
    const frondA = new THREE.InstancedMesh(new THREE.BoxGeometry(4.8, 0.18, 0.95), palmLeafMat, palmCoords.length);
    const frondB = new THREE.InstancedMesh(new THREE.BoxGeometry(0.95, 0.18, 4.8), palmLeafMat, palmCoords.length);
    const dummy = new THREE.Object3D();
    const leafCol = new THREE.Color();

    palmCoords.forEach(([px, pz, sc], idx) => {
      const rotY = rand() * Math.PI * 2;
      const lean = (rand() - 0.5) * 0.14;
      dummy.position.set(px, 3.0 * sc, pz);
      dummy.rotation.set(lean, rotY, lean * 0.6);
      dummy.scale.set(sc, sc, sc);
      dummy.updateMatrix();
      trunks.setMatrixAt(idx, dummy.matrix);

      dummy.position.set(px + lean * 2.2, 6.1 * sc, pz);
      dummy.rotation.set(0.18, rotY, -0.14);
      dummy.updateMatrix();
      frondA.setMatrixAt(idx, dummy.matrix);

      dummy.rotation.set(-0.16, rotY + 0.35, 0.18);
      dummy.updateMatrix();
      frondB.setMatrixAt(idx, dummy.matrix);

      leafCol.setHSL(0.24 + rand() * 0.04, 0.34, 0.25 + rand() * 0.07);
      frondA.setColorAt(idx, leafCol);
      frondB.setColorAt(idx, leafCol);
    });
    trunks.instanceMatrix.needsUpdate = true;
    frondA.instanceMatrix.needsUpdate = true;
    frondB.instanceMatrix.needsUpdate = true;
    if (frondA.instanceColor) frondA.instanceColor.needsUpdate = true;
    if (frondB.instanceColor) frondB.instanceColor.needsUpdate = true;
    trunks.computeBoundingSphere();
    frondA.computeBoundingSphere();
    frondB.computeBoundingSphere();
    group.add(trunks, frondA, frondB);
  }

  // 85 Instanced Eroded Sandstone Canyon Boulders across open desert slopes
  const rockCoords: [number, number, number][] = [];
  for (let i = 0; i < 280 && rockCoords.length < 85; i++) {
    const rx = -270 + rand() * 576;
    const rz = -288 + rand() * 576;
    if (!isClearForDesertProp(rx, rz)) continue;
    rockCoords.push([rx, rz, 1.0 + rand() * 2.1]);
  }
  if (rockCoords.length > 0) {
    const rockInst = new THREE.InstancedMesh(new THREE.DodecahedronGeometry(1.5, 0), canyonCliffMat, rockCoords.length);
    const rDummy = new THREE.Object3D();
    rockCoords.forEach(([rx, rz, sc], idx) => {
      rDummy.position.set(rx, 0.55 * sc, rz);
      rDummy.rotation.set(rand() * 1.4, rand() * Math.PI * 2, rand() * 0.9);
      rDummy.scale.set(sc * 1.35, sc * 0.72, sc);
      rDummy.updateMatrix();
      rockInst.setMatrixAt(idx, rDummy.matrix);
    });
    rockInst.instanceMatrix.needsUpdate = true;
    rockInst.computeBoundingSphere();
    group.add(rockInst);
  }

  // =========================================================================
  // 7. ELITE ENEMY ROSTER — 64 HOSTILES (25 Mercs, 10 Shield Guards, 9 Elite Snipers, 12 Drones, 8 Turrets)
  // =========================================================================
  const enemySpawns: EnemySpawnDef[] = [
    // --- SECTOR 1: Oasis Canyon Pass, Cliff Trail, Caravanserai & Bazaar Checkpoint (18) ---
    {
      id: 'l3-s1-merc-1',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-212, 0, 232),
      patrolPoints: [new THREE.Vector3(-217, 0, 232), new THREE.Vector3(-203, 0, 228)],
    },
    {
      id: 'l3-s1-merc-2',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-204, 0, 206),
      patrolPoints: [new THREE.Vector3(-216, 0, 206), new THREE.Vector3(-202, 0, 198)],
    },
    {
      id: 'l3-s1-shield-1',
      type: 'shield_guard',
      sector: 1,
      position: new THREE.Vector3(-210, 0, 188),
      patrolPoints: [new THREE.Vector3(-216, 0, 188), new THREE.Vector3(-204, 0, 188)],
    },
    {
      id: 'l3-s1-merc-3',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-247, 3.6, 196), // West Cliff Trail patrol
      patrolPoints: [new THREE.Vector3(-247, 3.6, 206), new THREE.Vector3(-247, 3.6, 178)],
    },
    {
      id: 'l3-s1-shield-2',
      type: 'shield_guard',
      sector: 1,
      position: new THREE.Vector3(-247, 3.6, 166), // West Cliff Trail blocker
      patrolPoints: [new THREE.Vector3(-251, 3.6, 166), new THREE.Vector3(-243, 3.6, 166)],
    },
    {
      id: 'l3-s1-merc-4',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-174, 0, 184), // Inside Caravanserai Courtyard
      patrolPoints: [new THREE.Vector3(-182, 0, 184), new THREE.Vector3(-168, 0, 170)],
    },
    {
      id: 'l3-s1-sniper-1',
      type: 'elite_sniper',
      sector: 1,
      position: new THREE.Vector3(-186, 4.9, 184), // Caravanserai Rooftop Sniper!
      patrolPoints: [new THREE.Vector3(-186, 4.9, 174), new THREE.Vector3(-186, 4.9, 194)],
    },
    {
      id: 'l3-s1-merc-5',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-214, 0, 152),
      patrolPoints: [new THREE.Vector3(-216, 0, 156), new THREE.Vector3(-208, 0, 138)],
    },
    {
      id: 'l3-s1-merc-6',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-206, 0, 132),
      patrolPoints: [new THREE.Vector3(-216, 0, 132), new THREE.Vector3(-204, 0, 122)],
    },
    {
      id: 'l3-s1-sniper-2',
      type: 'elite_sniper',
      sector: 1,
      position: new THREE.Vector3(-188, 12.0, 128), // Bazaar Ridge Rooftop Sniper!
      patrolPoints: [new THREE.Vector3(-189, 12.0, 128), new THREE.Vector3(-187, 12.0, 128)],
    },
    {
      id: 'l3-s1-shield-3',
      type: 'shield_guard',
      sector: 1,
      position: new THREE.Vector3(-210, 0, 102), // Bazaar Checkpoint Gate
      patrolPoints: [new THREE.Vector3(-216, 0, 102), new THREE.Vector3(-204, 0, 102)],
    },
    {
      id: 'l3-s1-merc-7',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-192, 0, 95),
      patrolPoints: [new THREE.Vector3(-198, 0, 94), new THREE.Vector3(-184, 0, 96)],
    },
    {
      id: 'l3-s1-merc-8',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-170, 0, 100),
      patrolPoints: [new THREE.Vector3(-182, 0, 100), new THREE.Vector3(-164, 0, 98)],
    },
    {
      id: 'l3-s1-drone-1',
      type: 'drone',
      sector: 1,
      position: new THREE.Vector3(-210, 0, 210),
      patrolPoints: [new THREE.Vector3(-216, 0, 224), new THREE.Vector3(-204, 0, 194)],
    },
    {
      id: 'l3-s1-drone-2',
      type: 'drone',
      sector: 1,
      position: new THREE.Vector3(-246, 3.6, 182),
      patrolPoints: [new THREE.Vector3(-248, 3.6, 200), new THREE.Vector3(-244, 3.6, 162)],
    },
    {
      id: 'l3-s1-drone-3',
      type: 'drone',
      sector: 1,
      position: new THREE.Vector3(-208, 0, 120),
      patrolPoints: [new THREE.Vector3(-216, 0, 134), new THREE.Vector3(-200, 0, 104)],
    },
    {
      id: 'l3-s1-turret-1',
      type: 'turret',
      sector: 1,
      position: new THREE.Vector3(-203, 0, 126),
      yaw: 0,
    },
    {
      id: 'l3-s1-turret-2',
      type: 'turret',
      sector: 1,
      position: new THREE.Vector3(-216, 0, 92),
      yaw: 0.3,
    },

    // --- SECTOR 2: Al-Qasr Hydroelectric Dam, Spillway Basin, Turbine Hall & Solar Relay (20) ---
    {
      id: 'l3-s2-merc-1',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(-94, 4.2, 95), // Dam Crest West
      patrolPoints: [new THREE.Vector3(-102, 4.2, 95), new THREE.Vector3(-82, 4.2, 92)],
    },
    {
      id: 'l3-s2-shield-1',
      type: 'shield_guard',
      sector: 2,
      position: new THREE.Vector3(-76, 4.2, 95), // Dam Crest Center Shield Guard
      patrolPoints: [new THREE.Vector3(-82, 4.2, 94), new THREE.Vector3(-60, 4.2, 94)],
    },
    {
      id: 'l3-s2-sniper-1',
      type: 'elite_sniper',
      sector: 2,
      position: new THREE.Vector3(-42, 4.2, 94), // Dam Crest East Sniper!
      patrolPoints: [new THREE.Vector3(-46, 4.2, 98), new THREE.Vector3(-36, 4.2, 90)],
    },
    {
      id: 'l3-s2-merc-2',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(-84, 0, 122), // Lower Spillway Basin Flank
      patrolPoints: [new THREE.Vector3(-102, 0, 120), new THREE.Vector3(-76, 0, 124)],
    },
    {
      id: 'l3-s2-merc-3',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(-36, 0, 118), // Lower Spillway East Exit
      patrolPoints: [new THREE.Vector3(-56, 0, 118), new THREE.Vector3(-32, 0, 120)],
    },
    {
      id: 'l3-s2-merc-4',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(10, 0, 100), // East Dam Bridgehead
      patrolPoints: [new THREE.Vector3(-2, 0, 98), new THREE.Vector3(14, 0, 98)],
    },
    {
      id: 'l3-s2-shield-2',
      type: 'shield_guard',
      sector: 2,
      position: new THREE.Vector3(48, 0, 74), // Relay Courtyard West Shield Guard
      patrolPoints: [new THREE.Vector3(44, 0, 82), new THREE.Vector3(52, 0, 66)],
    },
    {
      id: 'l3-s2-shield-3',
      type: 'shield_guard',
      sector: 2,
      position: new THREE.Vector3(88, 0, 74), // Relay Courtyard East Shield Guard
      patrolPoints: [new THREE.Vector3(84, 0, 82), new THREE.Vector3(92, 0, 66)],
    },
    {
      id: 'l3-s2-merc-5',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(68, 0, 98), // Courtyard South
      patrolPoints: [new THREE.Vector3(56, 0, 98), new THREE.Vector3(80, 0, 98)],
    },
    {
      id: 'l3-s2-merc-6',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(68, 0, 44), // Courtyard North
      patrolPoints: [new THREE.Vector3(54, 0, 44), new THREE.Vector3(82, 0, 44)],
    },
    {
      id: 'l3-s2-merc-7',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(56, 0, 120), // Inside Hydro Turbine Hall
      patrolPoints: [new THREE.Vector3(42, 0, 120), new THREE.Vector3(74, 0, 120)],
    },
    {
      id: 'l3-s2-merc-8',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(78, 0, 132), // Turbine Hall South Aisle
      patrolPoints: [new THREE.Vector3(54, 0, 132), new THREE.Vector3(88, 0, 132)],
    },
    {
      id: 'l3-s2-sniper-2',
      type: 'elite_sniper',
      sector: 2,
      position: new THREE.Vector3(66, 5.1, 118), // Turbine Hall Rooftop Sniper!
      patrolPoints: [new THREE.Vector3(50, 5.1, 118), new THREE.Vector3(82, 5.1, 118)],
    },
    {
      id: 'l3-s2-sniper-3',
      type: 'elite_sniper',
      sector: 2,
      position: new THREE.Vector3(31, 4.7, 54), // Solar Control Catwalk Sniper!
      patrolPoints: [new THREE.Vector3(31, 4.7, 42), new THREE.Vector3(31, 4.7, 66)],
    },
    {
      id: 'l3-s2-drone-1',
      type: 'drone',
      sector: 2,
      position: new THREE.Vector3(-68, 4.2, 95),
      patrolPoints: [new THREE.Vector3(-96, 4.2, 95), new THREE.Vector3(-40, 4.2, 95)],
    },
    {
      id: 'l3-s2-drone-2',
      type: 'drone',
      sector: 2,
      position: new THREE.Vector3(56, 0, 74),
      patrolPoints: [new THREE.Vector3(44, 0, 62), new THREE.Vector3(62, 0, 88)],
    },
    {
      id: 'l3-s2-drone-3',
      type: 'drone',
      sector: 2,
      position: new THREE.Vector3(84, 0, 72),
      patrolPoints: [new THREE.Vector3(76, 0, 56), new THREE.Vector3(96, 0, 86)],
    },
    {
      id: 'l3-s2-drone-4',
      type: 'drone',
      sector: 2,
      position: new THREE.Vector3(68, 0, 34),
      patrolPoints: [new THREE.Vector3(48, 0, 34), new THREE.Vector3(90, 0, 34)],
    },
    {
      id: 'l3-s2-turret-1',
      type: 'turret',
      sector: 2,
      position: new THREE.Vector3(-34, 4.2, 90),
      yaw: -Math.PI / 2,
    },
    {
      id: 'l3-s2-turret-2',
      type: 'turret',
      sector: 2,
      position: new THREE.Vector3(102, 7.1, 40),
      yaw: -0.75,
    },

    // --- SECTOR 3: Rail Viaduct Gorge, Armored Foundry, Cliff Trench, Gatehouse & Causeway (26) ---
    {
      id: 'l3-s3-sniper-1',
      type: 'elite_sniper',
      sector: 3,
      position: new THREE.Vector3(76, 5.7, -51), // Rail Viaduct Center Overwatch!
      patrolPoints: [new THREE.Vector3(68, 5.7, -51), new THREE.Vector3(84, 5.7, -51)],
    },
    {
      id: 'l3-s3-merc-1',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(72, 0, -30),
      patrolPoints: [new THREE.Vector3(68, 0, -24), new THREE.Vector3(82, 0, -38)],
    },
    {
      id: 'l3-s3-merc-2',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(74, 0, -70),
      patrolPoints: [new THREE.Vector3(68, 0, -64), new THREE.Vector3(82, 0, -74)],
    },
    {
      id: 'l3-s3-shield-1',
      type: 'shield_guard',
      sector: 3,
      position: new THREE.Vector3(46, 0, -114), // Armored Foundry Bay Shield Guard
      patrolPoints: [new THREE.Vector3(42, 0, -104), new THREE.Vector3(48, 0, -134)],
    },
    {
      id: 'l3-s3-merc-3',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(34, 0, -150), // Foundry North Bay
      patrolPoints: [new THREE.Vector3(24, 0, -150), new THREE.Vector3(46, 0, -150)],
    },
    {
      id: 'l3-s3-sniper-2',
      type: 'elite_sniper',
      sector: 3,
      position: new THREE.Vector3(14, 4.7, -134), // Foundry Mezzanine Elite Sniper!
      patrolPoints: [new THREE.Vector3(14, 4.7, -148), new THREE.Vector3(14, 4.7, -118)],
    },
    {
      id: 'l3-s3-merc-4',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(106, 0, -98), // East Cliff Trench South
      patrolPoints: [new THREE.Vector3(104, 0, -90), new THREE.Vector3(108, 0, -118)],
    },
    {
      id: 'l3-s3-merc-5',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(128, 0, -112), // East Fuel Tank Yard
      patrolPoints: [new THREE.Vector3(114, 0, -112), new THREE.Vector3(146, 0, -112)],
    },
    {
      id: 'l3-s3-shield-2',
      type: 'shield_guard',
      sector: 3,
      position: new THREE.Vector3(76, 0, -140), // Citadel Ridge Road Mid Blockade
      patrolPoints: [new THREE.Vector3(68, 0, -140), new THREE.Vector3(84, 0, -140)],
    },
    {
      id: 'l3-s3-merc-6',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(76, 0, -182), // Approach to Citadel Gatehouse
      patrolPoints: [new THREE.Vector3(68, 0, -182), new THREE.Vector3(84, 0, -182)],
    },
    {
      id: 'l3-s3-shield-3',
      type: 'shield_guard',
      sector: 3,
      position: new THREE.Vector3(76, 0, -210), // Citadel Gatehouse Courtyard
      patrolPoints: [new THREE.Vector3(68, 0, -210), new THREE.Vector3(86, 0, -210)],
    },
    {
      id: 'l3-s3-sniper-3',
      type: 'elite_sniper',
      sector: 3,
      position: new THREE.Vector3(52, 7.1, -226), // Gatehouse Watchtower Sniper!
      patrolPoints: [new THREE.Vector3(51, 7.1, -226), new THREE.Vector3(53, 7.1, -226)],
    },
    {
      id: 'l3-s3-merc-7',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(102, 0, -214), // Gatehouse East Exit
      patrolPoints: [new THREE.Vector3(96, 0, -206), new THREE.Vector3(106, 0, -220)],
    },
    {
      id: 'l3-s3-merc-8',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(144, 0, -210), // Citadel Causeway West
      patrolPoints: [new THREE.Vector3(138, 0, -206), new THREE.Vector3(150, 0, -216)],
    },
    {
      id: 'l3-s3-shield-4',
      type: 'shield_guard',
      sector: 3,
      position: new THREE.Vector3(198, 0, -210), // Citadel Causeway East Shield Guard
      patrolPoints: [new THREE.Vector3(194, 0, -208), new THREE.Vector3(202, 0, -214)],
    },
    {
      id: 'l3-s3-sniper-4',
      type: 'elite_sniper',
      sector: 3,
      position: new THREE.Vector3(238, 3.25, -230), // Summit Container Sniper!
      patrolPoints: [new THREE.Vector3(235, 3.25, -230), new THREE.Vector3(241, 3.25, -230)],
    },
    {
      id: 'l3-s3-merc-9',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(252, 0, -212), // Summit LZ Perimeter Guard
      patrolPoints: [new THREE.Vector3(250, 0, -202), new THREE.Vector3(254, 0, -222)],
    },
    {
      id: 'l3-s3-drone-1',
      type: 'drone',
      sector: 3,
      position: new THREE.Vector3(76, 0, -88),
      patrolPoints: [new THREE.Vector3(68, 0, -68), new THREE.Vector3(84, 0, -112)],
    },
    {
      id: 'l3-s3-drone-2',
      type: 'drone',
      sector: 3,
      position: new THREE.Vector3(128, 0, -110),
      patrolPoints: [new THREE.Vector3(106, 0, -96), new THREE.Vector3(148, 0, -138)],
    },
    {
      id: 'l3-s3-drone-3',
      type: 'drone',
      sector: 3,
      position: new THREE.Vector3(76, 0, -208),
      patrolPoints: [new THREE.Vector3(58, 0, -208), new THREE.Vector3(98, 0, -208)],
    },
    {
      id: 'l3-s3-drone-4',
      type: 'drone',
      sector: 3,
      position: new THREE.Vector3(174, 0, -210),
      patrolPoints: [new THREE.Vector3(144, 0, -208), new THREE.Vector3(206, 0, -212)],
    },
    {
      id: 'l3-s3-drone-5',
      type: 'drone',
      sector: 3,
      position: new THREE.Vector3(260, 0, -212),
      patrolPoints: [new THREE.Vector3(244, 0, -196), new THREE.Vector3(276, 0, -226)],
    },
    {
      id: 'l3-s3-turret-1',
      type: 'turret',
      sector: 3,
      position: new THREE.Vector3(66, 5.7, -46),
      yaw: 0.25,
    },
    {
      id: 'l3-s3-turret-2',
      type: 'turret',
      sector: 3,
      position: new THREE.Vector3(86, 5.7, -46),
      yaw: -0.25,
    },
    {
      id: 'l3-s3-turret-3',
      type: 'turret',
      sector: 3,
      position: new THREE.Vector3(160, 0, -216),
      yaw: -Math.PI / 2,
    },
    {
      id: 'l3-s3-turret-4',
      type: 'turret',
      sector: 3,
      position: new THREE.Vector3(228, 0, -218),
      yaw: -Math.PI / 2,
    },
  ];

  // =========================================================================
  // 8. FIELD PICKUPS & ARSENAL STASHES ACROSS THE 600m CANYON CITADEL
  // =========================================================================
  const pickupSpawns: PickupSpawnDef[] = [
    // Sector 1 — Oasis Pass, Cliff Trail & Caravanserai
    { id: 'l3-pk-ammo-1', type: 'ammo', position: new THREE.Vector3(-214, 0, 254) },
    { id: 'l3-pk-health-cliff', type: 'health', position: new THREE.Vector3(-247, 3.6, 184) },
    { id: 'l3-pk-ammo-cliff', type: 'ammo', position: new THREE.Vector3(-247, 3.6, 158) },
    { id: 'l3-pk-mp7', type: 'mp7', position: new THREE.Vector3(-174, 4.9, 184) }, // Caravanserai Roof!
    { id: 'l3-pk-health-carav', type: 'health', position: new THREE.Vector3(-170, 0, 184) },
    { id: 'l3-pk-jetpack', type: 'jetpack', position: new THREE.Vector3(-210, 0, 104) },
    { id: 'l3-pk-ammo-gate', type: 'ammo', position: new THREE.Vector3(-214, 0, 88) },

    // Sector 2 — Al-Qasr Dam, Spillway Basin, Turbine Hall & Substation
    { id: 'l3-pk-health-spill', type: 'health', position: new THREE.Vector3(-68, 0, 124) },
    { id: 'l3-pk-ammo-dam', type: 'ammo', position: new THREE.Vector3(-68, 4.2, 91) },
    { id: 'l3-pk-m870', type: 'm870', position: new THREE.Vector3(66, 0, 118) }, // Hydro Turbine Hall!
    { id: 'l3-pk-health-turb', type: 'health', position: new THREE.Vector3(66, 5.1, 124) }, // Turbine Roof!
    { id: 'l3-pk-ammo-catwalk', type: 'ammo', position: new THREE.Vector3(31, 4.7, 46) },
    { id: 'l3-pk-health-solar', type: 'health', position: new THREE.Vector3(102, 0, 74) },

    // Sector 3 — Rail Viaduct, Armored Foundry, Cliff Trench, Gatehouse & Causeway
    { id: 'l3-pk-m32', type: 'm32', position: new THREE.Vector3(76, 5.7, -51) }, // Rail Viaduct Crest!
    { id: 'l3-pk-ammo-via', type: 'ammo', position: new THREE.Vector3(70, 5.7, -51) },
    { id: 'l3-pk-health-via', type: 'health', position: new THREE.Vector3(82, 5.7, -51) },
    { id: 'l3-pk-m24', type: 'm24', position: new THREE.Vector3(14, 4.7, -142) }, // Foundry Mezzanine!
    { id: 'l3-pk-health-foundry', type: 'health', position: new THREE.Vector3(44, 0, -130) },
    { id: 'l3-pk-ammo-foundry', type: 'ammo', position: new THREE.Vector3(32, 0, -144) },
    { id: 'l3-pk-health-trench', type: 'health', position: new THREE.Vector3(128, 0, -112) },
    { id: 'l3-pk-ammo-gate2', type: 'ammo', position: new THREE.Vector3(66, 0, -222) },
    { id: 'l3-pk-health-gate2', type: 'health', position: new THREE.Vector3(96, 0, -204) },
    { id: 'l3-pk-health-causeway', type: 'health', position: new THREE.Vector3(162, 0, -204) },
    { id: 'l3-pk-ammo-causeway', type: 'ammo', position: new THREE.Vector3(198, 0, -216) },
    { id: 'l3-pk-health-lz', type: 'health', position: new THREE.Vector3(248, 0, -224) },
  ];

  const checkpoints: CheckpointDef[] = [
    {
      index: 0,
      sectorName: 'Sector 1 · Oasis Canyon Pass',
      spawnPos: new THREE.Vector3(-210, 0, 268),
      spawnYaw: 0, // Facing North toward the Twin Sandstone Arch
    },
    {
      index: 1,
      sectorName: 'Sector 2 · Al-Qasr Hydroelectric Dam',
      spawnPos: new THREE.Vector3(-160, 0, 95),
      spawnYaw: -Math.PI / 2, // Facing East across the Dam Crest!
    },
    {
      index: 2,
      sectorName: 'Sector 3 · Rail Viaduct Gorge',
      spawnPos: new THREE.Vector3(76, 0, 18),
      spawnYaw: 0, // Facing North into the Rail Viaduct & Foundry!
    },
  ];

  const tacticalMarkers: TacticalMapMarker[] = [
    { id: 'l3-m-insert', label: 'INSERT · OASIS PASS', x: -210, z: 268, kind: 'insert' },
    { id: 'l3-m-bazaar', label: 'OBJ 1 · BAZAAR GATE (TURN E)', x: -210, z: 98, kind: 'objective' },
    { id: 'l3-m-dam', label: 'AL-QASR DAM CREST', x: -68, z: 95, kind: 'supply' },
    { id: 'l3-m-relay', label: 'OBJ 2 · SOLAR RELAY (N)', x: 68, z: 74, kind: 'objective' },
    { id: 'l3-m-viaduct', label: 'RAIL VIADUCT (M32)', x: 76, z: -51, kind: 'supply' },
    { id: 'l3-m-foundry', label: 'FOUNDRY (M24)', x: 32, z: -127, kind: 'supply' },
    { id: 'l3-m-gate', label: 'OBJ 3 · CITADEL GATE (TURN E)', x: 76, z: -210, kind: 'objective' },
    { id: 'l3-m-lz', label: 'OBJ 4 · SUNBREAKER SUMMIT LZ', x: 264, z: -212, kind: 'extract' },
  ];

  const callouts: MapCalloutZone[] = [
    {
      id: 'l3-oasis',
      name: 'Oasis Insertion & Twin Arch',
      minX: -264,
      maxX: -186,
      minZ: 204,
      maxZ: 288,
      centerX: -210,
      centerZ: 244,
      tacticalTip: 'Take the West Cliff Trail or East Caravanserai to bypass highway killzones.',
      threatLevel: 'low',
    },
    {
      id: 'l3-bazaar',
      name: 'Cliff Trail & Caravanserai Bazaar',
      minX: -264,
      maxX: -148,
      minZ: 82,
      maxZ: 204,
      centerX: -206,
      centerZ: 146,
      tacticalTip: 'Clear the Caravanserai roof sniper and grab the MP7 before hitting Bazaar Gate.',
      threatLevel: 'high',
    },
    {
      id: 'l3-dam',
      name: 'Al-Qasr Hydroelectric Dam',
      minX: -144,
      maxX: 20,
      minZ: 74,
      maxZ: 136,
      centerX: -68,
      centerZ: 98,
      tacticalTip: 'Assault the elevated Dam Crest or slip beneath via the Dry Spillway Basin.',
      threatLevel: 'high',
    },
    {
      id: 'l3-solar',
      name: 'Solar Substation & Turbine Hall',
      minX: 20,
      maxX: 120,
      minZ: 20,
      maxZ: 142,
      centerX: 68,
      centerZ: 82,
      tacticalTip: 'Use the Turbine Hall roof or Solar Catwalk to shatter the 980 HP Power Relay.',
      threatLevel: 'high',
    },
    {
      id: 'l3-viaduct',
      name: 'Steel Rail Viaduct Gorge',
      minX: 18,
      maxX: 136,
      minZ: -84,
      maxZ: 20,
      centerX: 76,
      centerZ: -44,
      tacticalTip: 'Climb the viaduct ramps or grapple to claim the M32 and clear twin deck turrets.',
      threatLevel: 'high',
    },
    {
      id: 'l3-foundry',
      name: 'Armored Foundry & Cliff Trench',
      minX: 2,
      maxX: 162,
      minZ: -176,
      maxZ: -84,
      centerX: 76,
      centerZ: -128,
      tacticalTip: 'Foundry mezzanine holds the M24 Marksman; East Fuel Trench flanks Ridge Road.',
      threatLevel: 'high',
    },
    {
      id: 'l3-gatehouse',
      name: 'Citadel Gatehouse & Causeway',
      minX: 36,
      maxX: 224,
      minZ: -242,
      maxZ: -176,
      centerX: 130,
      centerZ: -210,
      tacticalTip: 'Flashbang the Gatehouse Shield Guards before pushing East up the Causeway.',
      threatLevel: 'high',
    },
    {
      id: 'l3-summit',
      name: 'Sunbreaker Summit LZ',
      minX: 224,
      maxX: 312,
      minZ: -278,
      maxZ: -154,
      centerX: 264,
      centerZ: -212,
      tacticalTip: 'Neutralize the container sniper and hold the Summit Helipad beneath the Dish Array.',
      threatLevel: 'high',
    },
  ];

  return {
    missionId: 'mission_03',
    missionCode: 'MISSION 03',
    missionTitle: 'Operation Sunbreaker',
    missionLocation: 'Al-Qasr Dam & Canyon Citadel · 16:25 Local · 41°C',
    missionNarrative:
      'Elite Syndicate shock divisions have fortified the massive 600-meter Al-Qasr Hydroelectric Dam and Canyon Citadel beneath a sweeping desert haboob. Fight North through the Twin Sandstone Arch using the West Cliff Trail and enterable Caravanserai to breach Bazaar Gate, storm the Hydroelectric Dam Crest or flank through the Dry Spillway Basin to shatter the 980 HP Solar Power Relay, push North under the Steel Rail Viaduct through the Armored Foundry and Cliff Trenches, then break East across the Citadel Causeway to seize extraction at Sunbreaker Summit.',
    difficultyLabel: 'ELITE',
    theme: 'desert',
    initialTimeOfDay: 16.4,
    relayMaxHp: 980,
    enemyConfig: {
      hpMult: 1.75,
      damageMult: 1.42,
      detectRangeMult: 1.32,
      reactionDelay: 0.26,
      fireCooldownMult: 0.68,
      burstCount: 5,
      spreadMult: 0.64,
      squadAlertRadius: 36,
      flankSpeedMult: 1.32,
    },
    objectivesMeta: {
      checkpoint: {
        title: 'Breach Bazaar Checkpoint',
        detail: 'Push North through Oasis Pass, Cliff Trail & Caravanserai',
        sectorTag: 'SECTOR 1',
      },
      relay: {
        title: 'Shatter Solar Power Relay',
        detail: 'Storm Al-Qasr Dam Crest & destroy the 980 HP Substation Core',
        sectorTag: 'SECTOR 2',
      },
      depot: {
        title: 'Break Citadel Garrison',
        detail: 'Seize Rail Viaduct, Armored Foundry, Gatehouse & Causeway',
        sectorTag: 'SECTOR 3',
      },
      extract: {
        title: 'Reach Sunbreaker Summit LZ',
        detail: 'Hold the Canyon Summit Helipad beneath the Satellite Array',
        sectorTag: 'SECTOR 4',
      },
    },
    routeSummary: '1,260m Desert Citadel · 600m Scale · Elite AI · Multi-Route',
    forceProfile: {
      infantryTitle: '25 Mercs · 10 Shield Guards · 9 Snipers',
      infantrySub: 'Elite shock squads & multi-tier crossfire',
      airTitle: '12 Desert Drones',
      airSub: 'High-speed canyon & dam interceptors',
      fortTitle: '8 Heavy Turrets',
      fortSub: 'Dam crest, viaduct & summit emplacements',
    },
    flyoverWaypoints: [
      [-210, 36, 272],
      [-210, 32, 110],
      [-68, 34, 96],
      [68, 34, 74],
      [76, 36, -51],
      [54, 34, -132],
      [76, 35, -210],
      [178, 34, -210],
      [264, 40, -212],
    ],
    getSectorName: (pos: THREE.Vector3) => {
      if (pos.x < -144 && pos.z > 74) return 'Sector 1 · Oasis Canyon & Bazaar';
      if (pos.x >= -144 && pos.z > 20) return 'Sector 2 · Al-Qasr Dam & Solar Substation';
      if (pos.x >= 220 && pos.z < -150) return 'Sector 4 · Sunbreaker Summit LZ';
      return 'Sector 3 · Rail Viaduct, Foundry & Citadel';
    },
    radioLines: {
      intro:
        'Touchdown in Al-Qasr Canyon. Haboob dust fronts inbound and Elite Syndicate shock troops hold every ridge — breach Bazaar Gate!',
      introToastSub: 'Breach Bazaar Checkpoint · Elite Difficulty',
      checkpointCleared:
        'Bazaar Gate secured! Advance East across the Al-Qasr Hydroelectric Dam — or flank through the Dry Spillway below — and shatter the Solar Power Relay!',
      checkpointToastSub: 'Bazaar Gate breached · Storm Al-Qasr Dam',
      relayDestroyed:
        'Solar Power Relay shattered! Turn North under the Steel Rail Viaduct, sweep the Armored Foundry and Cliff Trenches, then storm Citadel Gatehouse.',
      relayToastSub: 'Solar Power Relay destroyed · Checkpoint 2 Saved',
      depotClearedToastTitle: 'Citadel Garrison Neutralized',
      depotNeedRelaySub: 'Destroy Solar Power Relay to unlock Summit LZ',
      extractActive:
        'Citadel defenses broken! Heavy Evac Osprey inbound to Sunbreaker Summit — push East down the Causeway to the Helipad LZ!',
      extractToastSub: 'Push East down Citadel Causeway to Sunbreaker Summit LZ',
      uavActive:
        'Orbital Desert Recon UAV online — thermal lock synced across all 600m Al-Qasr Canyon sectors!',
      victorySub: 'Operation Sunbreaker complete. Al-Qasr Dam & Citadel liberated.',
    },
    waypointFallback: {
      s1: new THREE.Vector3(-210, 1.5, 98),
      s1Label: 'BAZAAR GATE',
      relayLabel: 'SOLAR RELAY',
      s3: new THREE.Vector3(76, 1.5, -210),
      s3Label: 'CITADEL GATE',
      extractLabel: 'SUMMIT LZ',
    },
    enemyNames: {
      mercenary: 'Syndicate Shock Trooper',
      drone: 'Canyon Recon Drone',
      turret: 'Heavy Citadel Turret',
      shield_guard: 'Citadel Shield Guard',
      elite_sniper: 'Desert Elite Sniper',
      relay: 'Solar Power Relay Core',
    },
    group,
    colliders,
    ramps,
    raycastMeshes,
    grappleMeshes,
    destructibles,
    streetLamps,
    lampGlowMat,
    searchlights,
    enemySpawns,
    pickupSpawns,
    playerSpawn: checkpoints[0].spawnPos.clone(),
    playerSpawnYaw: checkpoints[0].spawnYaw,
    checkpoints,
    relayPosition,
    relayRig,
    extractionPosition,
    extractionRadius: 7.0,
    extractionRig,
    bounds,
    minimapLayout: {
      bounds,
      rects: minimapRects,
      ramps: minimapRamps,
      tacticalMarkers,
      callouts,
      alliedSpawn: { x: -210, z: 268, label: 'ALLIED OASIS INSERTION' },
      hostileSpawn: { x: 264, z: -212, label: 'HOSTILE SUMMIT CITADEL' },
    },
  };
}
