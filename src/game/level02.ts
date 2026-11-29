import * as THREE from 'three';
import {
  createDefenseRelayModel,
  createExtractionBeaconModel,
  createGrappleAnchorPylon,
} from './models';
import type { LevelTextures } from './textures';
import type {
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

export function buildStoryLevel02(textures: LevelTextures): StoryLevelData {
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

  // Massive Siberian Arctic Outpost: 480m East-West x 480m North-South (~950m winding assault route — 2x Level 1!)
  const bounds = { minX: -220, maxX: 260, minZ: -240, maxZ: 240 };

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

  // Arctic Terrain, Bunker & Military Materials
  const snowGroundMat = makeMat(textures.snowGround, 76, 76, 0.92, 0.03);
  const outerSnowMat = makeMat(textures.snowGround, 140, 140, 0.94, 0.02);
  const frozenIceMat = makeMat(textures.frozenIce, 10, 44, 0.24, 0.18);
  const fjordIceMat = makeMat(textures.frozenIce, 42, 18, 0.22, 0.22);
  const concretePadMat = makeMat(textures.concreteFloor, 14, 14, 0.86, 0.06, 0xd8e4ef);
  const arcticBunkerMat = makeMat(textures.arcticBunker, 2, 1, 0.82, 0.1);
  const arcticHangarMat = makeMat(textures.arcticHangar, 3, 1, 0.58, 0.42);
  const bunkerDarkMat = makeMat(textures.bunkerDark, 1, 1, 0.78, 0.18, 0x9eb2c6);
  const containerNavyMat = makeMat(textures.containerNavy, 2, 1, 0.6, 0.36);
  const containerRustMat = makeMat(textures.containerRust, 2, 1, 0.66, 0.32);
  const containerOliveMat = makeMat(textures.containerOlive, 2, 1, 0.62, 0.34);
  const containerWhiteMat = makeMat(textures.containerTan, 2, 1, 0.64, 0.24, 0xdbe6f0);
  const sandbagMat = makeMat(textures.sandbag, 2, 1, 0.92, 0.02, 0xd9e1e8);
  const crateWoodMat = makeMat(textures.crateWood, 1, 1, 0.86, 0.04);
  const cryoTankMat = makeMat(textures.industrialTank, 2, 1, 0.44, 0.52, 0xcbe0f2);
  const catwalkMat = makeMat(textures.catwalkSteel, 3, 2, 0.48, 0.64, 0xb8cadb);
  const mountainRockMat = makeMat(textures.canyonRock, 18, 4, 0.94, 0.04, 0x8ea3b8);
  const snowCapMat = new THREE.MeshStandardMaterial({ color: 0xe6eff8, roughness: 0.88, metalness: 0.04 });
  const helipadMat = new THREE.MeshStandardMaterial({
    map: textures.helipad,
    color: 0xdce8f4,
    roughness: 0.76,
    metalness: 0.14,
  });

  const steelTrimMat = new THREE.MeshStandardMaterial({ color: 0x3b4958, roughness: 0.46, metalness: 0.68 });
  const armorHullMat = new THREE.MeshStandardMaterial({ color: 0x52616e, roughness: 0.62, metalness: 0.42 });
  const barrierMat = new THREE.MeshStandardMaterial({ color: 0x8e9eab, roughness: 0.86, metalness: 0.1 });
  const truckBodyMat = new THREE.MeshStandardMaterial({ color: 0x536157, roughness: 0.72, metalness: 0.28 });
  const wreckedHullMat = new THREE.MeshStandardMaterial({ color: 0x2c3035, roughness: 0.84, metalness: 0.36 });
  const truckDarkMat = new THREE.MeshStandardMaterial({ color: 0x1a2029, roughness: 0.66, metalness: 0.45 });
  const glassDarkMat = new THREE.MeshStandardMaterial({ color: 0x0f1c2e, roughness: 0.15, metalness: 0.85 });
  const radomeMat = new THREE.MeshStandardMaterial({ color: 0xd9e5f0, roughness: 0.48, metalness: 0.15 });
  const hazardOrangeMat = new THREE.MeshStandardMaterial({ color: 0xc2410c, roughness: 0.56, metalness: 0.35 });
  const pipeCyanMat = new THREE.MeshStandardMaterial({ color: 0x2c5c75, roughness: 0.42, metalness: 0.62 });
  const lampGlowMat = new THREE.MeshStandardMaterial({
    color: 0xe0f2fe,
    emissive: 0x7dd3fc,
    emissiveIntensity: 2.1,
    roughness: 0.18,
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

  // Shared geometries
  const truckWheelGeom = new THREE.CylinderGeometry(0.58, 0.58, 0.46, 10);
  const lampPoleGeom = new THREE.CylinderGeometry(0.12, 0.17, 8.2, 8);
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

  const addSnowRoad = (
    minX: number,
    maxX: number,
    minZ: number,
    maxZ: number,
    orient: 'NS' | 'EW' | 'PAD',
  ) => {
    const w = maxX - minX;
    const d = maxZ - minZ;
    const cx = (minX + maxX) / 2;
    const cz = (minZ + maxZ) / 2;
    const mat =
      orient === 'PAD'
        ? makeMat(textures.concreteFloor, Math.max(1, Math.round(w / 10)), Math.max(1, Math.round(d / 10)), 0.86, 0.06, 0xd8e4ef)
        : orient === 'NS'
          ? makeMat(textures.snowRoad, 1, Math.max(1, Math.round(d / 14)), 0.84, 0.05)
          : makeMat(textures.snowRoadEW, Math.max(1, Math.round(w / 14)), 1, 0.84, 0.05);
    const mesh = new THREE.Mesh(new THREE.PlaneGeometry(w, d), mat);
    mesh.rotation.x = -Math.PI / 2;
    mesh.position.set(cx, 0.04, cz);
    mesh.receiveShadow = true;
    group.add(mesh);
    minimapRects.push({ minX, maxX, minZ, maxZ, kind: 'road' });
  };

  const addBunkerBlock = (
    minX: number,
    maxX: number,
    minZ: number,
    maxZ: number,
    height: number,
    style: 'bunker' | 'hangar',
    opts: { decorativeOnly?: boolean } = {},
  ) => {
    const w = maxX - minX;
    const d = maxZ - minZ;
    const cx = (minX + maxX) / 2;
    const cz = (minZ + maxZ) / 2;
    const tex = style === 'bunker' ? textures.arcticBunker : textures.arcticHangar;
    const repX = Math.max(1, Math.round(w / 12));
    const repZ = Math.max(1, Math.round(d / 12));
    const repY = Math.max(1, Math.round(height / 8));
    const sideX = makeMat(tex, repZ, repY, style === 'hangar' ? 0.58 : 0.84, style === 'hangar' ? 0.42 : 0.1);
    const sideZ = makeMat(tex, repX, repY, style === 'hangar' ? 0.58 : 0.84, style === 'hangar' ? 0.42 : 0.1);
    const mats: THREE.Material[] = [sideX, sideX, snowCapMat, bunkerDarkMat, sideZ, sideZ];

    addBox(cx, height / 2, cz, w, height, d, mats, {
      castShadow: !opts.decorativeOnly,
      receiveShadow: !opts.decorativeOnly,
      solid: !opts.decorativeOnly,
      grappleable: !opts.decorativeOnly,
      mapKind: opts.decorativeOnly ? undefined : 'building',
    });

    // Snowdrift roof cap & steel antenna / exhaust vents
    if (!opts.decorativeOnly) {
      const snowTrim = new THREE.Mesh(new THREE.BoxGeometry(w + 0.5, 0.45, d + 0.5), snowCapMat);
      snowTrim.position.set(cx, height + 0.18, cz);
      group.add(snowTrim);
      if (w >= 14 && d >= 14) {
        const vent = new THREE.Mesh(new THREE.BoxGeometry(3.2, 1.8, 2.8), steelTrimMat);
        vent.position.set(cx - w * 0.18, height + 1.1, cz + d * 0.12);
        group.add(vent);
        const mast = new THREE.Mesh(new THREE.CylinderGeometry(0.09, 0.14, 6.2, 6), steelTrimMat);
        mast.position.set(cx + w * 0.2, height + 3.1, cz - d * 0.15);
        group.add(mast);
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
        ? new THREE.BoxGeometry(width, 0.34, slopeLen)
        : new THREE.BoxGeometry(slopeLen, 0.34, depth);

    const mesh = new THREE.Mesh(
      geom,
      new THREE.MeshStandardMaterial({ map: rampTex, color: 0xcbd5e1, roughness: 0.56, metalness: 0.45 }),
    );
    mesh.position.set((minX + maxX) / 2, (yLow + yHigh) / 2 - 0.15, (minZ + maxZ) / 2);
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

  const addDestructibleBarricade = (id: string, x: number, z: number, rotY = 0, width = 4.2) => {
    const bGroup = new THREE.Group();
    bGroup.position.set(x, 0, z);
    bGroup.rotation.y = rotY;

    const plankMat = new THREE.MeshStandardMaterial({
      map: textures.barricadeWood,
      color: 0xe6eff7,
      roughness: 0.84,
      metalness: 0.1,
    });

    const shield = new THREE.Mesh(new THREE.BoxGeometry(width, 1.42, 0.3), plankMat);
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
      health: 95,
      maxHealth: 95,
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
      color: 0xe0f2fe,
      emissive: 0xbae6fd,
      emissiveIntensity: 2.5,
      roughness: 0.1,
    });
    const lens = new THREE.Mesh(new THREE.CircleGeometry(0.4, 12), lensMat);
    lens.position.set(0, 0, 0.5);
    pivot.add(lens);

    const beamLen = 44;
    const coneGeom = new THREE.ConeGeometry(7.8, beamLen, 16, 1, true);
    coneGeom.translate(0, -beamLen / 2, 0);
    coneGeom.rotateX(-Math.PI / 2);
    const coneMat = new THREE.MeshBasicMaterial({
      color: 0xdbeafe,
      transparent: true,
      opacity: 0.13,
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

  const addMilitaryTruck = (x: number, z: number, rotY = 0, wrecked = false) => {
    const truck = new THREE.Group();
    truck.position.set(x, 0, z);
    truck.rotation.y = rotY;
    const mat = wrecked ? wreckedHullMat : truckBodyMat;

    const bed = new THREE.Mesh(new THREE.BoxGeometry(2.8, 1.95, 5.0), mat);
    bed.position.set(0, 1.82, 0.9);
    bed.castShadow = true;
    bed.receiveShadow = true;
    truck.add(bed);

    const snowRoof = new THREE.Mesh(new THREE.BoxGeometry(2.6, 0.16, 4.7), snowCapMat);
    snowRoof.position.set(0, 2.84, 0.9);
    truck.add(snowRoof);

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

  // Tracked Siberian Armored APC / Tank prop (iconic heavy military cover!)
  const addArmoredVehicle = (x: number, z: number, rotY = 0) => {
    const apc = new THREE.Group();
    apc.position.set(x, 0, z);
    apc.rotation.y = rotY;

    const hull = new THREE.Mesh(new THREE.BoxGeometry(3.4, 1.55, 6.8), armorHullMat);
    hull.position.set(0, 1.15, 0);
    hull.castShadow = true;
    hull.receiveShadow = true;
    apc.add(hull);

    const treadL = new THREE.Mesh(new THREE.BoxGeometry(0.65, 0.95, 6.6), truckDarkMat);
    treadL.position.set(-1.6, 0.52, 0);
    apc.add(treadL);
    const treadR = treadL.clone();
    treadR.position.x = 1.6;
    apc.add(treadR);

    const turret = new THREE.Mesh(new THREE.CylinderGeometry(1.15, 1.35, 0.85, 8), armorHullMat);
    turret.position.set(0, 2.28, -0.35);
    turret.castShadow = true;
    apc.add(turret);

    const barrel = new THREE.Mesh(new THREE.CylinderGeometry(0.14, 0.17, 3.8, 8), steelTrimMat);
    barrel.rotation.x = Math.PI / 2;
    barrel.position.set(0, 2.34, -2.6);
    apc.add(barrel);

    const snowDeck = new THREE.Mesh(new THREE.BoxGeometry(3.1, 0.14, 5.8), snowCapMat);
    snowDeck.position.set(0, 1.98, 0.25);
    apc.add(snowDeck);

    group.add(apc);

    const isTurned = Math.abs(Math.sin(rotY)) > 0.5;
    const bw = isTurned ? 7.2 : 3.8;
    const bd = isTurned ? 3.8 : 7.2;
    addBox(x, 1.3, z, bw, 2.6, bd, new THREE.MeshBasicMaterial({ visible: false }), {
      castShadow: false,
      receiveShadow: false,
      mapKind: 'cover',
    }).visible = false;
  };

  const addCryoTank = (x: number, z: number, radius = 4.0, height = 8.4) => {
    const cyl = new THREE.Mesh(new THREE.CylinderGeometry(radius, radius, height, 18), cryoTankMat);
    cyl.position.set(x, height / 2, z);
    cyl.castShadow = true;
    cyl.receiveShadow = true;
    group.add(cyl);

    const dome = new THREE.Mesh(
      new THREE.SphereGeometry(radius, 18, 10, 0, Math.PI * 2, 0, Math.PI / 2),
      snowCapMat,
    );
    dome.position.set(x, height, z);
    group.add(dome);

    const band = new THREE.Mesh(
      new THREE.CylinderGeometry(radius + 0.08, radius + 0.08, 0.55, 18),
      hazardOrangeMat,
    );
    band.position.set(x, height * 0.68, z);
    group.add(band);

    addBox(x, height / 2, z, radius * 1.78, height, radius * 1.78, new THREE.MeshBasicMaterial({ visible: false }), {
      castShadow: false,
      receiveShadow: false,
      mapKind: 'cover',
    }).visible = false;
    addGrappleAnchor(x, height + 0.2, z + radius * 0.62);
  };

  const addWatchtower = (x: number, z: number) => {
    const h = 6.6;
    for (const dx of [-2.2, 2.2]) {
      for (const dz of [-2.2, 2.2]) {
        addBox(x + dx, h / 2, z + dz, 0.42, h, 0.42, steelTrimMat);
      }
    }
    addBox(x, h, z, 5.6, 0.48, 5.6, catwalkMat, { mapKind: 'elevated' });
    addBox(x, h + 0.78, z + 2.65, 5.6, 1.15, 0.34, bunkerDarkMat);
    addBox(x, h + 0.78, z - 2.65, 5.6, 1.15, 0.34, bunkerDarkMat);
    addBox(x - 2.65, h + 0.78, z, 0.34, 1.15, 5.1, bunkerDarkMat);
    addBox(x + 2.65, h + 0.78, z, 0.34, 1.15, 5.1, bunkerDarkMat);
    addBox(x, h + 3.4, z, 6.2, 0.38, 6.2, snowCapMat);
    addGrappleAnchor(x, h + 1.45, z + 2.7);
  };

  const addRadarDome = (x: number, y: number, z: number, radius = 9.2) => {
    const plinth = new THREE.Mesh(
      new THREE.CylinderGeometry(radius * 0.92, radius * 1.05, 4.2, 16),
      arcticBunkerMat,
    );
    plinth.position.set(x, y + 2.1, z);
    plinth.castShadow = true;
    group.add(plinth);

    const dome = new THREE.Mesh(
      new THREE.IcosahedronGeometry(radius, 2),
      radomeMat,
    );
    dome.position.set(x, y + 4.0 + radius * 0.55, z);
    dome.castShadow = true;
    group.add(dome);

    const beacon = new THREE.Mesh(new THREE.SphereGeometry(0.65, 8, 8), beaconRedMat);
    beacon.position.set(x, y + 4.0 + radius * 1.56, z);
    group.add(beacon);
  };

  // =========================================================================
  // 0. SIBERIAN SNOW VALLEY TERRAIN, FROZEN YENISEI RIVER & MOUNTAIN BASIN
  // =========================================================================
  // Playable snow ground foundation covering the entire 480m x 480m Siberian basin
  addBox(20, -0.5, 0, 500, 1, 500, snowGroundMat, {
    castShadow: false,
    receiveShadow: true,
    grappleable: false,
  });

  // Expansive outer tundra basin so the horizon is seamless snow & mountains
  const outerTundra = new THREE.Mesh(new THREE.PlaneGeometry(1550, 1550), outerSnowMat);
  outerTundra.rotation.x = -Math.PI / 2;
  outerTundra.position.set(20, -0.14, 0);
  group.add(outerTundra);

  // Frozen Yenisei River cutting North-South through the West-Central valley (x = -98..-52)
  const riverIce = new THREE.Mesh(new THREE.PlaneGeometry(46, 520), frozenIceMat);
  riverIce.rotation.x = -Math.PI / 2;
  riverIce.position.set(-75, 0.03, 0);
  riverIce.receiveShadow = true;
  group.add(riverIce);
  minimapRects.push({ minX: -98, maxX: -52, minZ: -240, maxZ: 240, kind: 'road' });

  // Frozen Arctic Fjord to the North of the Glacier Airfield
  const northFjord = new THREE.Mesh(new THREE.PlaneGeometry(920, 320), fjordIceMat);
  northFjord.rotation.x = -Math.PI / 2;
  northFjord.position.set(90, -0.05, -400);
  group.add(northFjord);

  // Towering Snow-Capped Siberian Mountain Ranges ringing the valley perimeter
  const mountainSpecs: [number, number, number, number, number][] = [
    [-290, 62, 140, 115, 220],
    [-295, 76, -80, 125, 240],
    [-255, 58, -280, 140, 120],
    [-120, 68, 305, 240, 110],
    [120, 74, 305, 260, 110],
    [330, 82, 120, 125, 240],
    [335, 72, -110, 130, 220],
    [-10, 64, -320, 240, 115],
  ];
  for (const [mx, mh, mz, mw, md] of mountainSpecs) {
    const peak = new THREE.Mesh(new THREE.ConeGeometry(Math.max(mw, md) * 0.62, mh, 6), mountainRockMat);
    peak.position.set(mx, mh * 0.45, mz);
    peak.rotation.y = (mx * 0.03) % Math.PI;
    group.add(peak);

    const cap = new THREE.Mesh(new THREE.ConeGeometry(Math.max(mw, md) * 0.34, mh * 0.48, 6), snowCapMat);
    cap.position.set(mx, mh * 0.72, mz);
    cap.rotation.y = peak.rotation.y;
    group.add(cap);
  }

  // Perimeter valley cliffs / security fencing sealing the 480m x 480m bounds cleanly
  addBox(-220, 5, 0, 3, 10, 480, mountainRockMat, { grappleable: false });
  addBox(260, 5, 0, 3, 10, 480, mountainRockMat, { grappleable: false });
  addBox(20, 5, 240, 480, 10, 3, mountainRockMat, { grappleable: false });
  addBox(20, 5, -240, 480, 10, 3, mountainRockMat, { grappleable: false });

  // =========================================================================
  // 1. PLOWED SNOW MILITARY ROAD NETWORK, BRIDGE & COMPOUND PADS
  // =========================================================================
  // Road 1: Tundra Approach Highway (North-South, x = -170..-150, z = +80..+224)
  addSnowRoad(-170, -150, 80, 224, 'NS');
  // Intersection 1: Timber Gate Checkpoint (90° Turn East!)
  addSnowRoad(-170, -150, 60, 80, 'PAD');
  // Road 2: Frozen River Highway (East-West, x = -150..+36, z = 60..80)
  addSnowRoad(-150, 36, 60, 80, 'EW');
  // Sector 2: Severny-9 Radar Dome Compound Concrete Apron
  addSnowRoad(36, 108, 16, 96, 'PAD');
  // Road 3: Cryo-Refinery Corridor (North-South, x = +60..+80, z = -140..+16)
  addSnowRoad(60, 80, -140, 16, 'NS');
  // Intersection 2: Missile Silo Courtyard (90° Turn East!)
  addSnowRoad(34, 104, -188, -138, 'PAD');
  // Road 4: Airfield Access Road (East-West, x = +104..+184, z = -162..-140)
  addSnowRoad(104, 184, -162, -140, 'EW');
  // Sector 4: Glacier Airfield Tarmac Apron
  addSnowRoad(184, 242, -214, -126, 'PAD');

  // Snow Pine Flanking Trail (West of Road 1)
  minimapRects.push({ minX: -196, maxX: -182, minZ: 108, maxZ: 192, kind: 'road' });

  // Arctic Floodlight Street Lamps along plowed roads
  for (const lz of [204, 174, 142, 110, 88]) {
    addStreetLamp(-172, lz, 1, 0);
    addStreetLamp(-148, lz, -1, 0);
  }
  for (const lx of [-132, -110, -34, -10, 16]) {
    addStreetLamp(lx, 58, 0, 1);
    addStreetLamp(lx, 82, 0, -1);
  }
  for (const lz of [2, -22, -62, -96, -124]) {
    addStreetLamp(58, lz, 1, 0);
    addStreetLamp(82, lz, -1, 0);
  }
  for (const lx of [118, 144, 170]) {
    addStreetLamp(lx, -164, 0, 1);
    addStreetLamp(lx, -138, 0, -1);
  }

  // =========================================================================
  // 2. FORTIFIED SIBERIAN OUTPOST ARCHITECTURE & TACTICAL STRUCTURES
  // =========================================================================

  // --- SECTOR 1: Tundra Approach Highway, Guardhouse Bunker & Timber Gate ---
  // Rock & bunker formations shaping the southern snow pass (leaving West pine trail open!)
  addBunkerBlock(-216, -198, 92, 224, 13, 'bunker');
  addBunkerBlock(-182, -172, 124, 174, 9, 'bunker'); // Separates Highway from West Pine Trail!
  addBunkerBlock(-196, -148, 226, 238, 10, 'bunker'); // Seals south spawn
  addBunkerBlock(-146, -110, 174, 220, 11, 'hangar');
  addBunkerBlock(-146, -110, 90, 140, 11, 'bunker');
  addBunkerBlock(-188, -118, 22, 54, 12, 'bunker'); // North ridge at Timber Gate forcing 90° Turn East!

  // ENTERABLE GUARDHOUSE BUNKER A (East of Road 1: x: -146..-124, z: 146..170)
  addBox(-135, 4.5, 158, 22.4, 0.5, 24.4, snowCapMat, { mapKind: 'elevated' }); // Walkable roof!
  addBox(-135, 2.25, 169.6, 22, 4.5, 0.8, arcticBunkerMat, { mapKind: 'wall' }); // South wall
  addBox(-124.4, 2.25, 158, 0.8, 4.5, 24, arcticBunkerMat, { mapKind: 'wall' }); // East wall
  // North wall with 6m doorway (x: -138..-132)
  addBox(-142, 2.25, 146.4, 8, 4.5, 0.8, arcticBunkerMat, { mapKind: 'wall' });
  addBox(-128, 2.25, 146.4, 8, 4.5, 0.8, arcticBunkerMat, { mapKind: 'wall' });
  // West highway-facing wall with 8m entrance (z: 154..162)
  addBox(-145.6, 2.25, 150, 0.8, 4.5, 8, arcticBunkerMat, { mapKind: 'wall' });
  addBox(-145.6, 2.25, 166, 0.8, 4.5, 8, arcticBunkerMat, { mapKind: 'wall' });
  addGrappleAnchor(-145.5, 4.85, 162);
  addCrateStack(-132, 0, 160);
  addSandbagEmplacement(-138, 154, 1.3, 4.5);

  // Road 1 Convoy Ambush, Barricades, Watchtower & Timber Gate Checkpoint
  addMilitaryTruck(-165, 192, 0.12, true);
  addDestructibleBarricade('s2-bar-r1a', -156, 186, 0, 4.6);
  addArmoredVehicle(-156, 168, -0.18);
  addSandbagEmplacement(-165, 152, 5.2, 1.3);
  addDestructibleBarricade('s2-bar-r1b', -160, 138, 0.08, 4.8);
  addMilitaryTruck(-164, 126, -0.2, false);
  addBox(-154, 1.6, 120, 3.2, 3.2, 8.2, containerNavyMat, { mapKind: 'cover' });
  addWatchtower(-144, 108);
  addSearchlightTower('sl-s2-gate', -144, 10.1, 108, Math.PI * 0.9, 0.85, 0.44, 0.52, 0.2);

  // Timber Gate Archway & Fortified Checkpoint Barricades (z = 82)
  addBox(-170, 3.4, 82, 2.2, 6.8, 2.2, steelTrimMat);
  addBox(-150, 3.4, 82, 2.2, 6.8, 2.2, steelTrimMat);
  addBox(-160, 6.5, 82, 22.5, 1.4, 2.2, hazardOrangeMat, { solid: false });
  addSandbagEmplacement(-164, 74, 5.8, 1.35);
  addDestructibleBarricade('s2-bar-gate', -155, 74, 0, 4.4);
  addMilitaryTruck(-154, 65, Math.PI / 2 - 0.14, true);
  addCrateStack(-168, 0, 66);
  // West Pine Trail cover crates & blockade
  addDestructibleBarricade('s2-bar-trail', -189, 148, 0, 4.5);
  addCrateStack(-191, 0, 174);
  addSandbagEmplacement(-188, 126, 4.8, 1.25);

  // --- FROZEN YENISEI RIVER FORTIFIED STEEL BRIDGE (x: -102..-48, z: 61..79) ---
  // Raised steel deck (y = 2.8) with West & East vehicle approach ramps
  addBox(-75, 2.55, 70, 54, 0.5, 18.0, catwalkMat, { mapKind: 'elevated' });
  addRamp(-116, -102, 61.5, 78.5, 'x', -116, -102, 0.0, 2.8);
  addRamp(-48, -34, 61.5, 78.5, 'x', -34, -48, 0.0, 2.8);
  // Bridge concrete piers sitting in the frozen river
  for (const px of [-96, -75, -54]) {
    addBox(px, 1.2, 62.5, 2.6, 2.4, 2.6, arcticBunkerMat);
    addBox(px, 1.2, 77.5, 2.6, 2.4, 2.6, arcticBunkerMat);
  }
  // Low armored side rails + steel truss arches overhead
  addBox(-75, 3.35, 61.3, 54, 1.1, 0.45, barrierMat);
  addBox(-75, 3.35, 78.7, 54, 1.1, 0.45, barrierMat);
  for (const ax of [-96, -75, -54]) {
    addBox(ax, 6.2, 61.3, 0.7, 6.6, 0.7, steelTrimMat);
    addBox(ax, 6.2, 78.7, 0.7, 6.6, 0.7, steelTrimMat);
    addBox(ax, 9.3, 70, 0.7, 0.7, 18.2, steelTrimMat, { solid: false });
    addGrappleAnchor(ax, 9.65, 70);
  }
  // Tactical cover on the bridge deck + frozen river flanking routes North & South of bridge!
  addSandbagEmplacement(-86, 67, 1.35, 5.2, 2.8);
  addBox(-72, 2.8 + 1.5, 73.5, 6.4, 3.0, 2.8, containerWhiteMat, { mapKind: 'cover' });
  addSandbagEmplacement(-60, 67, 1.35, 5.2, 2.8);
  // Frozen river ice-floe flanking cover (z = 44 & z = 96)
  addCrateStack(-82, 0, 46);
  addBox(-66, 1.4, 42, 6.2, 2.8, 3.0, containerRustMat, { mapKind: 'cover' });
  addCrateStack(-78, 0, 96);
  addMilitaryTruck(-62, 98, 0.35, true);

  // Road 2 East Bridgehead Defenses leading into Severny-9 Radar Compound
  addArmoredVehicle(-22, 66, Math.PI / 2 + 0.15);
  addDestructibleBarricade('s2-bar-r2a', -8, 72, Math.PI / 2, 4.6);
  addBox(8, 1.6, 65, 7.2, 3.2, 3.2, containerOliveMat, { mapKind: 'cover' });
  addSandbagEmplacement(22, 73, 1.4, 5.8);
  addDestructibleBarricade('s2-bar-r2b', 28, 65, Math.PI / 2, 4.4);
  // Flanking bunkers along Road 2
  addBunkerBlock(-42, 30, 88, 128, 12, 'bunker');
  addBunkerBlock(-42, 28, 18, 52, 13, 'hangar');

  // --- SECTOR 2: SEVERNY-9 RADAR DOME COMPOUND (x: +36..+108, z: +16..+96) ---
  // Iconic East Radar Dome Complex sealing East side of compound
  addBunkerBlock(110, 146, 20, 94, 14, 'bunker');
  addRadarDome(126, 14, 56, 11.0);
  addSearchlightTower('sl-s2-radome', 112, 14.3, 56, -Math.PI / 2, 0.95, 0.42, 0.52, 1.4);

  // Enterable Command Barracks on South edge of Radar Compound (x: 42..86, z: 98..118)
  addBox(64, 4.6, 108, 44.4, 0.5, 20.4, catwalkMat, { mapKind: 'elevated' }); // Walkable 2nd-floor balcony roof!
  addBox(64, 2.3, 117.6, 44, 4.6, 0.8, arcticBunkerMat, { mapKind: 'wall' }); // South wall
  addBox(42.4, 2.3, 108, 0.8, 4.6, 20, arcticBunkerMat, { mapKind: 'wall' }); // West wall
  addBox(85.6, 2.3, 108, 0.8, 4.6, 20, arcticBunkerMat, { mapKind: 'wall' }); // East wall
  // North wall facing Radar Plaza with two wide doorways (x: 50..58 and x: 70..78)
  addBox(46, 2.3, 98.4, 8, 4.6, 0.8, arcticBunkerMat, { mapKind: 'wall' });
  addBox(64, 2.3, 98.4, 12, 4.6, 0.8, arcticBunkerMat, { mapKind: 'wall' });
  addBox(82, 2.3, 98.4, 8, 4.6, 0.8, arcticBunkerMat, { mapKind: 'wall' });
  // Parapet cover on barracks roof overlooking Radar Core!
  addBox(54, 5.4, 98.5, 14, 1.15, 0.45, barrierMat);
  addBox(76, 5.4, 98.5, 14, 1.15, 0.45, barrierMat);
  // Exterior ramp on East side of barracks up to roof balcony
  addRamp(86.2, 92.2, 99, 114, 'z', 114, 99, 0.0, 4.6);
  addGrappleAnchor(64, 5.0, 98.6);
  addCrateStack(64, 0, 108);

  // Elevated West Perimeter Catwalk inside Radar Compound (y = 4.4)
  addBox(44, 4.2, 34, 8.5, 0.45, 26, catwalkMat, { mapKind: 'elevated' });
  addRamp(40.5, 47.5, 47, 58, 'z', 58, 47, 0.0, 4.4);
  addGrappleAnchor(48, 4.6, 28);

  // North compound perimeter walls leaving Road 3 exit corridor open (x = 58..82)
  addBunkerBlock(12, 56, -12, 16, 12, 'bunker');
  addBunkerBlock(84, 134, -12, 16, 12, 'bunker');

  // Severny-9 Radar Core Objective (72, 0, 56) & Plaza Fortifications
  const relayPosition = new THREE.Vector3(72, 0, 56);
  const relayRig = createDefenseRelayModel();
  relayRig.root.position.copy(relayPosition);
  group.add(relayRig.root);
  addBox(72, 1.4, 56, 3.0, 2.8, 3.0, new THREE.MeshBasicMaterial({ visible: false }), {
    castShadow: false,
    receiveShadow: false,
    grappleable: false,
    mapKind: 'cover',
  }).visible = false;

  addSandbagEmplacement(60, 56, 1.4, 7.2);
  addSandbagEmplacement(84, 56, 1.4, 7.2);
  addDestructibleBarricade('s2-bar-plaza-s', 72, 68, 0, 5.2);
  addDestructibleBarricade('s2-bar-plaza-n', 72, 42, 0, 5.2);
  addArmoredVehicle(92, 74, -0.5);
  addMilitaryTruck(54, 80, 0.4, false);
  addWatchtower(96, 30);

  // --- SECTOR 3: CRYO-REFINERY CORRIDOR, PIPELINE OVERPASS, TANK HANGAR & SILO YARD ---
  // Elevated Cryo-Pipeline Overpass crossing Road 3 at z = -44 (y = 4.8)
  addBox(70, 4.6, -44, 68, 0.55, 11.5, catwalkMat, { mapKind: 'elevated' });
  addBox(70, 5.45, -38.4, 68, 1.15, 0.42, barrierMat);
  addBox(70, 5.45, -49.6, 68, 1.15, 0.42, barrierMat);
  // Overpass concrete support piers flanking Road 3
  addBox(56, 2.3, -44, 3.2, 4.6, 9.0, arcticBunkerMat);
  addBox(84, 2.3, -44, 3.2, 4.6, 9.0, arcticBunkerMat);
  // Giant insulated cryo-pipeline conduits running parallel overhead
  const pipeGeom = new THREE.CylinderGeometry(1.05, 1.05, 86, 12);
  const pipe1 = new THREE.Mesh(pipeGeom, pipeCyanMat);
  pipe1.rotation.z = Math.PI / 2;
  pipe1.position.set(70, 7.6, -48.2);
  group.add(pipe1);
  const pipe2 = pipe1.clone();
  pipe2.position.set(70, 7.6, -39.8);
  group.add(pipe2);
  // West & East ramps up to Pipeline Overpass
  addRamp(38, 46, -38, -22, 'z', -22, -38, 0.0, 4.8);
  addRamp(94, 102, -38, -22, 'z', -22, -38, 0.0, 4.8);
  addGrappleAnchor(70, 5.15, -38.2);
  addGrappleAnchor(56, 5.15, -49.5);
  addSearchlightTower('sl-s2-overpass', 70, 5.9, -38.5, 0, 1.05, 0.48, 0.5, 2.8);

  // ENTERABLE ARMORED TANK HANGAR (West of Road 3: x: -6..+54, z: -124..-68)
  addBox(24, 9.2, -96, 60.4, 0.7, 56.4, arcticHangarMat, { mapKind: 'elevated' }); // Roof
  addBox(-5.6, 4.6, -96, 0.8, 9.2, 56, arcticHangarMat, { mapKind: 'wall' }); // West solid wall
  addBox(24, 4.6, -68.4, 60, 9.2, 0.8, arcticHangarMat, { mapKind: 'wall' }); // South solid wall
  // North wall with wide tank bay exit (x: 16..34) leading toward Silo Yard!
  addBox(5, 4.6, -123.6, 22, 9.2, 0.8, arcticHangarMat, { mapKind: 'wall' });
  addBox(44, 4.6, -123.6, 20, 9.2, 0.8, arcticHangarMat, { mapKind: 'wall' });
  // East wall facing Road 3 with TWO wide armored bay entrances (z: -114..-100 and z: -88..-76)
  addBox(53.6, 4.6, -119, 0.8, 9.2, 10, arcticHangarMat, { mapKind: 'wall' });
  addBox(53.6, 4.6, -94, 0.8, 9.2, 12, arcticHangarMat, { mapKind: 'wall' });
  addBox(53.6, 4.6, -72, 0.8, 9.2, 8, arcticHangarMat, { mapKind: 'wall' });
  addGrappleAnchor(53.5, 9.6, -108);
  addGrappleAnchor(53.5, 9.6, -82);
  // Hangar interior elevated West mezzanine (y = 4.6) + Ramp
  addBox(3, 4.4, -96, 15, 0.48, 46, catwalkMat, { mapKind: 'elevated' });
  addBox(10.3, 5.2, -104, 0.38, 1.15, 22, steelTrimMat);
  addRamp(10.6, 16.0, -90, -76, 'z', -76, -90, 0.0, 4.6);
  addGrappleAnchor(10.4, 4.9, -108);
  // Hangar interior armored APCs & shipping containers
  addArmoredVehicle(26, -104, Math.PI / 2);
  addArmoredVehicle(32, -82, Math.PI / 2 - 0.15);
  addBox(20, 1.6, -92, 3.6, 3.2, 9.2, containerNavyMat, { mapKind: 'cover' });
  addCrateStack(38, 0, -96);

  // CRYO-FUEL STORAGE FARM (East of Road 3: x: +86..+142, z: -124..-60)
  addCryoTank(104, -76, 4.2, 8.6);
  addCryoTank(126, -76, 4.2, 8.6);
  addCryoTank(104, -104, 4.2, 8.6);
  addCryoTank(126, -104, 4.2, 8.6);
  addBox(94, 1.6, -90, 3.4, 3.2, 8.5, containerWhiteMat, { mapKind: 'cover' });
  addDestructibleBarricade('s2-bar-cryo', 88, -80, Math.PI / 2, 4.6);
  addBunkerBlock(144, 178, -124, -46, 14, 'bunker'); // East refinery wall

  // Road 3 Street Cover & Fortifications
  addMilitaryTruck(66, -18, 0.12, false);
  addDestructibleBarricade('s2-bar-r3a', 73, -24, 0, 4.6);
  addArmoredVehicle(74, -70, -0.2);
  addSandbagEmplacement(64, -84, 5.2, 1.35);
  addDestructibleBarricade('s2-bar-r3b', 72, -102, 0.08, 4.8);
  addBox(64, 1.6, -118, 3.4, 3.2, 8.0, containerRustMat, { mapKind: 'cover' });

  // MISSILE SILO COURTYARD (Intersection 2: x: 34..104, z: -188..-138 — 90° Turn East!)
  // Armored Missile Silo Blast Hatch Deck in center of courtyard
  const siloRing = new THREE.Mesh(
    new THREE.CylinderGeometry(9.2, 10.2, 0.9, 18),
    arcticBunkerMat,
  );
  siloRing.position.set(68, 0.45, -166);
  group.add(siloRing);
  const siloHatch = new THREE.Mesh(
    new THREE.CylinderGeometry(7.2, 7.2, 1.15, 16),
    hazardOrangeMat,
  );
  siloHatch.position.set(68, 0.58, -166);
  group.add(siloHatch);
  addSandbagEmplacement(54, -154, 1.4, 6.4);
  addSandbagEmplacement(84, -154, 1.4, 6.4);
  addDestructibleBarricade('s2-bar-silo', 96, -150, Math.PI / 2, 4.8);
  addWatchtower(44, -176);
  addBunkerBlock(12, 128, -228, -194, 14, 'bunker'); // North Silo Wall forcing East turn!
  addBunkerBlock(-36, 26, -192, -134, 12, 'bunker'); // West Silo Wall

  // ROAD 4: AIRFIELD ACCESS ROAD (x: 104..184, z: -162..-140)
  addBunkerBlock(112, 174, -214, -168, 12, 'hangar');
  addBunkerBlock(112, 174, -134, -92, 11, 'bunker');
  addMilitaryTruck(118, -154, Math.PI / 2 + 0.14, true);
  addDestructibleBarricade('s2-bar-r4a', 132, -148, Math.PI / 2, 4.8);
  addArmoredVehicle(146, -154, Math.PI / 2 - 0.12);
  addBox(160, 1.6, -146, 7.5, 3.2, 3.4, containerNavyMat, { mapKind: 'cover' });
  addSandbagEmplacement(172, -154, 1.4, 6.2);
  addDestructibleBarricade('s2-bar-r4b', 178, -146, Math.PI / 2, 4.6);
  addSearchlightTower('sl-s2-airfield', 168, 12.2, -174, Math.PI * 0.2, 1.0, 0.46, 0.48, 0.9);

  // --- SECTOR 4: GLACIER AIRFIELD HELIPAD LZ (x: 184..242, z: -214..-126) ---
  // Airfield Control Tower on South-East corner of tarmac
  addBunkerBlock(228, 252, -134, -96, 17, 'bunker');
  addRadarDome(240, 17, -115, 6.5);
  addSearchlightTower('sl-s2-lz', 228, 17.3, -124, -Math.PI * 0.75, 0.9, 0.4, 0.5, 2.2);

  // Extraction Helipad centered at (214, 0, -172)
  const extractionPosition = new THREE.Vector3(214, 0, -172);
  const helipad = new THREE.Mesh(new THREE.PlaneGeometry(24, 24), helipadMat);
  helipad.rotation.x = -Math.PI / 2;
  helipad.position.set(214, 0.07, -172);
  helipad.receiveShadow = true;
  group.add(helipad);
  minimapRects.push({ minX: 202, maxX: 226, minZ: -184, maxZ: -160, kind: 'lz' });

  const extractionRig = createExtractionBeaconModel();
  extractionRig.root.position.copy(extractionPosition);
  extractionRig.root.visible = false;
  group.add(extractionRig.root);

  addBox(194, 1.6, -186, 8.2, 3.2, 3.4, containerWhiteMat, { mapKind: 'cover' });
  addBox(194, 1.6, -156, 8.2, 3.2, 3.4, containerOliveMat, { mapKind: 'cover' });
  addCrateStack(232, 0, -174);
  addSandbagEmplacement(202, -172, 1.3, 6.0);

  // =========================================================================
  // 3. INSTANCED SIBERIAN PINE FOREST (170+ Snow-Frosted Conifers in 3 Draw Calls!)
  // =========================================================================
  const treeCoords: [number, number, number][] = [];
  const isClearForTree = (tx: number, tz: number): boolean => {
    // Keep away from roads, pads, river center, and buildings
    if (tx > -178 && tx < -140 && tz > 50 && tz < 230) return false; // Road 1
    if (tx > -176 && tx < 118 && tz > 46 && tz < 92) return false; // Road 2 + Bridge
    if (tx > 28 && tx < 152 && tz > -20 && tz < 126) return false; // Radar Compound + Barracks
    if (tx > -14 && tx < 182 && tz > -134 && tz < -10) return false; // Hangar + Road 3 + Cryo
    if (tx > 20 && tx < 254 && tz > -226 && tz < -120) return false; // Silo + Road 4 + Airfield
    if (tx > -102 && tx < -48) return false; // Frozen River
    if (tx > -200 && tx < -180 && tz > 104 && tz < 196) return false; // West Pine Trail
    return true;
  };

  // Deterministic pseudo-random pine placement across the Siberian valley
  let seed = 4219;
  const rand = () => {
    seed = (seed * 16807) % 2147483647;
    return (seed - 1) / 2147483646;
  };
  for (let i = 0; i < 420 && treeCoords.length < 176; i++) {
    const tx = -212 + rand() * 460;
    const tz = -230 + rand() * 458;
    if (!isClearForTree(tx, tz)) continue;
    const scale = 0.8 + rand() * 0.72;
    treeCoords.push([tx, tz, scale]);
  }

  if (treeCoords.length > 0) {
    const trunkGeom = new THREE.CylinderGeometry(0.24, 0.38, 2.8, 6);
    const trunkMat = new THREE.MeshStandardMaterial({ color: 0x3b2c20, roughness: 0.92 });
    const lowerConeGeom = new THREE.ConeGeometry(2.35, 5.4, 7);
    const lowerConeMat = new THREE.MeshStandardMaterial({ color: 0x1e3a2f, roughness: 0.88 });
    const upperConeGeom = new THREE.ConeGeometry(1.75, 4.4, 7);
    const upperConeMat = new THREE.MeshStandardMaterial({ color: 0xcfe2ee, roughness: 0.84 });

    const trunks = new THREE.InstancedMesh(trunkGeom, trunkMat, treeCoords.length);
    const lowers = new THREE.InstancedMesh(lowerConeGeom, lowerConeMat, treeCoords.length);
    const uppers = new THREE.InstancedMesh(upperConeGeom, upperConeMat, treeCoords.length);

    const dummy = new THREE.Object3D();
    const color = new THREE.Color();
    treeCoords.forEach(([tx, tz, sc], idx) => {
      const rotY = rand() * Math.PI * 2;
      dummy.position.set(tx, 1.4 * sc, tz);
      dummy.rotation.set(0, rotY, 0);
      dummy.scale.set(sc, sc, sc);
      dummy.updateMatrix();
      trunks.setMatrixAt(idx, dummy.matrix);

      dummy.position.set(tx, 4.2 * sc, tz);
      dummy.updateMatrix();
      lowers.setMatrixAt(idx, dummy.matrix);
      color.setHSL(0.42 + rand() * 0.04, 0.32, 0.16 + rand() * 0.06);
      lowers.setColorAt(idx, color);

      dummy.position.set(tx, 6.8 * sc, tz);
      dummy.updateMatrix();
      uppers.setMatrixAt(idx, dummy.matrix);
    });

    trunks.instanceMatrix.needsUpdate = true;
    lowers.instanceMatrix.needsUpdate = true;
    uppers.instanceMatrix.needsUpdate = true;
    if (lowers.instanceColor) lowers.instanceColor.needsUpdate = true;
    trunks.computeBoundingSphere();
    lowers.computeBoundingSphere();
    uppers.computeBoundingSphere();
    group.add(trunks, lowers, uppers);
  }

  // =========================================================================
  // 4. HARDER VETERAN ENEMY ROSTER (48 HOSTILES: 28 Mercs, 12 Drones, 8 Turrets)
  // =========================================================================
  const enemySpawns: EnemySpawnDef[] = [
    // --- SECTOR 1: Tundra Approach Highway, Guardhouse Bunker, Pine Trail & Timber Gate (15) ---
    {
      id: 'l2-s1-merc-1',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-156, 0, 178),
      patrolPoints: [new THREE.Vector3(-164, 0, 178), new THREE.Vector3(-154, 0, 172)],
    },
    {
      id: 'l2-s1-merc-2',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-165, 0, 158),
      patrolPoints: [new THREE.Vector3(-166, 0, 162), new THREE.Vector3(-160, 0, 148)],
    },
    {
      id: 'l2-s1-merc-3',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-135, 0, 156), // Inside Guardhouse Bunker A
      patrolPoints: [new THREE.Vector3(-139, 0, 152), new THREE.Vector3(-130, 0, 162)],
    },
    {
      id: 'l2-s1-merc-4',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-135, 4.75, 156), // Guardhouse Roof Marksman!
      patrolPoints: [new THREE.Vector3(-140, 4.75, 154), new THREE.Vector3(-130, 4.75, 162)],
    },
    {
      id: 'l2-s1-merc-5',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-189, 0, 154), // West Pine Trail ambusher
      patrolPoints: [new THREE.Vector3(-189, 0, 166), new THREE.Vector3(-189, 0, 134)],
    },
    {
      id: 'l2-s1-merc-6',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-157, 0, 132),
      patrolPoints: [new THREE.Vector3(-163, 0, 134), new THREE.Vector3(-154, 0, 114)],
    },
    {
      id: 'l2-s1-merc-7',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-164, 0, 96),
      patrolPoints: [new THREE.Vector3(-166, 0, 102), new THREE.Vector3(-156, 0, 88)],
    },
    {
      id: 'l2-s1-merc-8',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-144, 6.85, 108), // Timber Gate Watchtower Sniper!
      patrolPoints: [new THREE.Vector3(-145, 6.85, 108), new THREE.Vector3(-143, 6.85, 108)],
    },
    {
      id: 'l2-s1-merc-9',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-158, 0, 70),
      patrolPoints: [new THREE.Vector3(-165, 0, 70), new THREE.Vector3(-146, 0, 70)],
    },
    {
      id: 'l2-s1-drone-1',
      type: 'drone',
      sector: 1,
      position: new THREE.Vector3(-160, 0, 162),
      patrolPoints: [new THREE.Vector3(-166, 0, 174), new THREE.Vector3(-154, 0, 146)],
    },
    {
      id: 'l2-s1-drone-2',
      type: 'drone',
      sector: 1,
      position: new THREE.Vector3(-188, 0, 128),
      patrolPoints: [new THREE.Vector3(-189, 0, 144), new THREE.Vector3(-188, 0, 114)],
    },
    {
      id: 'l2-s1-drone-3',
      type: 'drone',
      sector: 1,
      position: new THREE.Vector3(-160, 0, 106),
      patrolPoints: [new THREE.Vector3(-166, 0, 116), new THREE.Vector3(-154, 0, 90)],
    },
    {
      id: 'l2-s1-drone-4',
      type: 'drone',
      sector: 1,
      position: new THREE.Vector3(-146, 0, 70),
      patrolPoints: [new THREE.Vector3(-162, 0, 68), new THREE.Vector3(-132, 0, 72)],
    },
    {
      id: 'l2-s1-turret-1',
      type: 'turret',
      sector: 1,
      position: new THREE.Vector3(-154, 0, 102),
      yaw: 0,
    },
    {
      id: 'l2-s1-turret-2',
      type: 'turret',
      sector: 1,
      position: new THREE.Vector3(-165, 0, 68),
      yaw: 0.25,
    },

    // --- SECTOR 2: Frozen Yenisei River Bridge & Severny-9 Radar Dome Compound (13) ---
    {
      id: 'l2-s2-merc-1',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(-82, 2.8, 70), // Bridge Deck West
      patrolPoints: [new THREE.Vector3(-90, 2.8, 72), new THREE.Vector3(-76, 2.8, 66)],
    },
    {
      id: 'l2-s2-merc-2',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(-56, 2.8, 70), // Bridge Deck East
      patrolPoints: [new THREE.Vector3(-64, 2.8, 68), new THREE.Vector3(-52, 2.8, 73)],
    },
    {
      id: 'l2-s2-merc-3',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(-72, 0, 48), // Frozen River North Flank Patrol
      patrolPoints: [new THREE.Vector3(-86, 0, 48), new THREE.Vector3(-60, 0, 46)],
    },
    {
      id: 'l2-s2-merc-4',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(-4, 0, 72), // East Bridgehead
      patrolPoints: [new THREE.Vector3(-16, 0, 72), new THREE.Vector3(14, 0, 70)],
    },
    {
      id: 'l2-s2-merc-5',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(56, 0, 62), // Radar Compound West
      patrolPoints: [new THREE.Vector3(52, 0, 74), new THREE.Vector3(58, 0, 44)],
    },
    {
      id: 'l2-s2-merc-6',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(88, 0, 52), // Radar Compound East
      patrolPoints: [new THREE.Vector3(88, 0, 66), new THREE.Vector3(88, 0, 36)],
    },
    {
      id: 'l2-s2-merc-7',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(64, 4.85, 104), // Command Barracks Roof!
      patrolPoints: [new THREE.Vector3(50, 4.85, 104), new THREE.Vector3(78, 4.85, 104)],
    },
    {
      id: 'l2-s2-merc-8',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(44, 4.45, 34), // Elevated West Catwalk
      patrolPoints: [new THREE.Vector3(44, 4.45, 24), new THREE.Vector3(44, 4.45, 44)],
    },
    {
      id: 'l2-s2-drone-1',
      type: 'drone',
      sector: 2,
      position: new THREE.Vector3(-74, 0, 70),
      patrolPoints: [new THREE.Vector3(-96, 0, 68), new THREE.Vector3(-52, 0, 72)],
    },
    {
      id: 'l2-s2-drone-2',
      type: 'drone',
      sector: 2,
      position: new THREE.Vector3(64, 0, 56),
      patrolPoints: [new THREE.Vector3(52, 0, 40), new THREE.Vector3(88, 0, 72)],
    },
    {
      id: 'l2-s2-drone-3',
      type: 'drone',
      sector: 2,
      position: new THREE.Vector3(80, 0, 30),
      patrolPoints: [new THREE.Vector3(58, 0, 26), new THREE.Vector3(96, 0, 46)],
    },
    {
      id: 'l2-s2-turret-1',
      type: 'turret',
      sector: 2,
      position: new THREE.Vector3(-50, 2.8, 65),
      yaw: -Math.PI / 2,
    },
    {
      id: 'l2-s2-turret-2',
      type: 'turret',
      sector: 2,
      position: new THREE.Vector3(96, 6.85, 30),
      yaw: -0.7,
    },

    // --- SECTOR 3: Cryo-Refinery Overpass, Armored Tank Hangar, Silo Yard & Airfield Road (20) ---
    {
      id: 'l2-s3-merc-1',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(70, 4.9, -44), // Pipeline Overpass Center
      patrolPoints: [new THREE.Vector3(52, 4.9, -44), new THREE.Vector3(88, 4.9, -44)],
    },
    {
      id: 'l2-s3-merc-2',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(68, 0, -28),
      patrolPoints: [new THREE.Vector3(64, 0, -20), new THREE.Vector3(76, 0, -34)],
    },
    {
      id: 'l2-s3-merc-3',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(40, 0, -86), // Inside Armored Tank Hangar
      patrolPoints: [new THREE.Vector3(34, 0, -76), new THREE.Vector3(44, 0, -104)],
    },
    {
      id: 'l2-s3-merc-4',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(4, 4.65, -96), // Tank Hangar Mezzanine Marksman!
      patrolPoints: [new THREE.Vector3(4, 4.65, -112), new THREE.Vector3(4, 4.65, -80)],
    },
    {
      id: 'l2-s3-merc-5',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(96, 0, -90), // Cryo-Fuel Tank Yard
      patrolPoints: [new THREE.Vector3(90, 0, -72), new THREE.Vector3(114, 0, -92)],
    },
    {
      id: 'l2-s3-merc-6',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(70, 0, -96),
      patrolPoints: [new THREE.Vector3(64, 0, -86), new THREE.Vector3(76, 0, -110)],
    },
    {
      id: 'l2-s3-merc-7',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(58, 0, -148), // Missile Silo Courtyard West
      patrolPoints: [new THREE.Vector3(46, 0, -148), new THREE.Vector3(62, 0, -142)],
    },
    {
      id: 'l2-s3-merc-8',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(88, 0, -158), // Missile Silo Courtyard East
      patrolPoints: [new THREE.Vector3(82, 0, -146), new THREE.Vector3(94, 0, -166)],
    },
    {
      id: 'l2-s3-merc-9',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(128, 0, -152), // Airfield Access Road West
      patrolPoints: [new THREE.Vector3(116, 0, -152), new THREE.Vector3(138, 0, -148)],
    },
    {
      id: 'l2-s3-merc-10',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(164, 0, -152), // Airfield Access Road East
      patrolPoints: [new THREE.Vector3(154, 0, -154), new THREE.Vector3(174, 0, -148)],
    },
    {
      id: 'l2-s3-merc-11',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(198, 0, -172), // Airfield LZ Perimeter Guard
      patrolPoints: [new THREE.Vector3(194, 0, -164), new THREE.Vector3(204, 0, -182)],
    },
    {
      id: 'l2-s3-drone-1',
      type: 'drone',
      sector: 3,
      position: new THREE.Vector3(70, 0, -64),
      patrolPoints: [new THREE.Vector3(64, 0, -52), new THREE.Vector3(76, 0, -86)],
    },
    {
      id: 'l2-s3-drone-2',
      type: 'drone',
      sector: 3,
      position: new THREE.Vector3(114, 0, -90),
      patrolPoints: [new THREE.Vector3(94, 0, -76), new THREE.Vector3(122, 0, -104)],
    },
    {
      id: 'l2-s3-drone-3',
      type: 'drone',
      sector: 3,
      position: new THREE.Vector3(68, 0, -156),
      patrolPoints: [new THREE.Vector3(50, 0, -154), new THREE.Vector3(90, 0, -156)],
    },
    {
      id: 'l2-s3-drone-4',
      type: 'drone',
      sector: 3,
      position: new THREE.Vector3(148, 0, -150),
      patrolPoints: [new THREE.Vector3(122, 0, -150), new THREE.Vector3(176, 0, -152)],
    },
    {
      id: 'l2-s3-drone-5',
      type: 'drone',
      sector: 3,
      position: new THREE.Vector3(208, 0, -168),
      patrolPoints: [new THREE.Vector3(192, 0, -156), new THREE.Vector3(222, 0, -186)],
    },
    {
      id: 'l2-s3-turret-1',
      type: 'turret',
      sector: 3,
      position: new THREE.Vector3(58, 4.9, -40),
      yaw: 0.2,
    },
    {
      id: 'l2-s3-turret-2',
      type: 'turret',
      sector: 3,
      position: new THREE.Vector3(44, 6.85, -176),
      yaw: 0.75,
    },
    {
      id: 'l2-s3-turret-3',
      type: 'turret',
      sector: 3,
      position: new THREE.Vector3(138, 0, -158),
      yaw: -Math.PI / 2,
    },
    {
      id: 'l2-s3-turret-4',
      type: 'turret',
      sector: 3,
      position: new THREE.Vector3(186, 0, -160),
      yaw: -Math.PI / 2,
    },
  ];

  // =========================================================================
  // 5. FIELD PICKUPS & ARSENAL STASHES ACROSS THE 480m OUTPOST
  // =========================================================================
  const pickupSpawns: PickupSpawnDef[] = [
    // Sector 1 — Tundra Highway, Guardhouse & Timber Gate
    { id: 'l2-pk-ammo-1', type: 'ammo', position: new THREE.Vector3(-164, 0, 198) },
    { id: 'l2-pk-health-1', type: 'health', position: new THREE.Vector3(-134, 0, 154) },
    { id: 'l2-pk-mp7', type: 'mp7', position: new THREE.Vector3(-135, 4.75, 162) }, // Guardhouse Roof!
    { id: 'l2-pk-health-trail', type: 'health', position: new THREE.Vector3(-189, 0, 166) },
    { id: 'l2-pk-jetpack', type: 'jetpack', position: new THREE.Vector3(-156, 0, 74) },
    { id: 'l2-pk-ammo-gate', type: 'ammo', position: new THREE.Vector3(-166, 0, 62) },

    // Sector 2 — Frozen River, Bridge & Severny-9 Radar Compound
    { id: 'l2-pk-health-river', type: 'health', position: new THREE.Vector3(-76, 0, 44) },
    { id: 'l2-pk-ammo-bridge', type: 'ammo', position: new THREE.Vector3(-75, 2.8, 66) },
    { id: 'l2-pk-m870', type: 'm870', position: new THREE.Vector3(64, 0, 108) }, // Command Barracks Interior!
    { id: 'l2-pk-health-barracks', type: 'health', position: new THREE.Vector3(64, 4.85, 102) },
    { id: 'l2-pk-ammo-plaza', type: 'ammo', position: new THREE.Vector3(44, 4.45, 30) },
    { id: 'l2-pk-health-plaza', type: 'health', position: new THREE.Vector3(96, 0, 64) },

    // Sector 3 — Pipeline Overpass, Armored Tank Hangar, Cryo Yard, Silo & Airfield
    { id: 'l2-pk-m32', type: 'm32', position: new THREE.Vector3(70, 4.9, -44) }, // Pipeline Overpass!
    { id: 'l2-pk-ammo-op', type: 'ammo', position: new THREE.Vector3(62, 4.9, -44) },
    { id: 'l2-pk-health-op', type: 'health', position: new THREE.Vector3(78, 4.9, -44) },
    { id: 'l2-pk-m24', type: 'm24', position: new THREE.Vector3(4, 4.65, -106) }, // Tank Hangar Mezzanine!
    { id: 'l2-pk-health-hangar', type: 'health', position: new THREE.Vector3(38, 0, -90) },
    { id: 'l2-pk-ammo-hangar', type: 'ammo', position: new THREE.Vector3(24, 0, -112) },
    { id: 'l2-pk-health-cryo', type: 'health', position: new THREE.Vector3(114, 0, -90) },
    { id: 'l2-pk-ammo-silo', type: 'ammo', position: new THREE.Vector3(56, 0, -162) },
    { id: 'l2-pk-health-silo', type: 'health', position: new THREE.Vector3(88, 0, -148) },
    { id: 'l2-pk-health-r4', type: 'health', position: new THREE.Vector3(144, 0, -146) },
    { id: 'l2-pk-ammo-r4', type: 'ammo', position: new THREE.Vector3(174, 0, -156) },
  ];

  const checkpoints: CheckpointDef[] = [
    {
      index: 0,
      sectorName: 'Sector 1 · Tundra Approach Highway',
      spawnPos: new THREE.Vector3(-160, 0, 212),
      spawnYaw: 0, // Facing North up Tundra Approach
    },
    {
      index: 1,
      sectorName: 'Sector 2 · Frozen Yenisei Bridge',
      spawnPos: new THREE.Vector3(-128, 0, 70),
      spawnYaw: -Math.PI / 2, // Facing East across the Frozen River Bridge!
    },
    {
      index: 2,
      sectorName: 'Sector 3 · Cryo-Refinery Corridor',
      spawnPos: new THREE.Vector3(70, 0, 8),
      spawnYaw: 0, // Facing North toward Pipeline Overpass & Tank Hangar!
    },
  ];

  const tacticalMarkers: TacticalMapMarker[] = [
    { id: 'l2-m-insert', label: 'INSERT · TUNDRA PASS', x: -160, z: 212, kind: 'insert' },
    { id: 'l2-m-gate', label: 'OBJ 1 · TIMBER GATE (TURN E)', x: -160, z: 70, kind: 'objective' },
    { id: 'l2-m-bridge', label: 'FROZEN RIVER BRIDGE', x: -75, z: 70, kind: 'supply' },
    { id: 'l2-m-radar', label: 'OBJ 2 · SEVERNY-9 RADAR (N)', x: 72, z: 56, kind: 'objective' },
    { id: 'l2-m-hangar', label: 'TANK HANGAR (M24)', x: 24, z: -96, kind: 'supply' },
    { id: 'l2-m-silo', label: 'OBJ 3 · SILO YARD (TURN E)', x: 70, z: -154, kind: 'objective' },
    { id: 'l2-m-lz', label: 'OBJ 4 · GLACIER AIRFIELD LZ', x: 214, z: -172, kind: 'extract' },
  ];

  return {
    missionId: 'mission_02',
    missionCode: 'MISSION 02',
    missionTitle: 'Operation Frostline',
    missionLocation: 'Severny-9 Siberian Outpost · 06:15 Local · -24°C',
    missionNarrative:
      'Veteran Arctic Mercenary divisions have fortified the sprawling Severny-9 Siberian radar base across a 480-meter glacial basin. Expect heavier armor, faster squad coordination, and tight crossfire. Push North through the pine pass and guardhouse to breach Timber Gate, cross or flank the Frozen Yenisei Bridge to shatter the reinforced Severny-9 Radar Core, fight North past the Cryo-Pipeline Overpass, Tank Hangar and Missile Silo Yard, then break East to the Glacier Airfield LZ.',
    difficultyLabel: 'VETERAN',
    theme: 'arctic',
    initialTimeOfDay: 6.25,
    relayMaxHp: 720,
    enemyConfig: {
      hpMult: 1.45,
      damageMult: 1.28,
      detectRangeMult: 1.24,
      reactionDelay: 0.32,
      fireCooldownMult: 0.76,
      burstCount: 4,
      spreadMult: 0.72,
      squadAlertRadius: 30,
      flankSpeedMult: 1.25,
    },
    objectivesMeta: {
      checkpoint: {
        title: 'Breach Timber Gate',
        detail: 'Push North up Tundra Highway & clear Gate garrison',
        sectorTag: 'SECTOR 1',
      },
      relay: {
        title: 'Destroy Severny-9 Radar',
        detail: 'Cross Frozen River Bridge & shatter the 720 HP Radar Core',
        sectorTag: 'SECTOR 2',
      },
      depot: {
        title: 'Neutralize Hangar & Silos',
        detail: 'Clear Cryo-Refinery, Tank Hangar, Silo Yard & Airfield Rd',
        sectorTag: 'SECTOR 3',
      },
      extract: {
        title: 'Reach Glacier Airfield LZ',
        detail: 'Break East onto the Arctic Tarmac Helipad for extraction',
        sectorTag: 'SECTOR 4',
      },
    },
    routeSummary: '950m Arctic Basin · 2x Map Scale · Veteran AI · 2 Checkpoints',
    forceProfile: {
      infantryTitle: '28 Arctic Mercenaries',
      infantrySub: 'Armored veteran squads · 30m comms',
      airTitle: '12 Combat Drones',
      airSub: 'Fast glacier & bridge interceptors',
      fortTitle: '8 Armored Turrets',
      fortSub: 'Bridge, silo & airfield killzones',
    },
    flyoverWaypoints: [
      [-160, 32, 214],
      [-160, 28, 72],
      [-75, 26, 70],
      [72, 30, 56],
      [70, 29, -44],
      [48, 28, -104],
      [70, 30, -158],
      [152, 29, -152],
      [214, 34, -172],
    ],
    getSectorName: (pos: THREE.Vector3) => {
      if (pos.x < -108 && pos.z > 44) return 'Sector 1 · Tundra Pass & Timber Gate';
      if (pos.x >= -108 && pos.z > 12) return 'Sector 2 · Frozen Bridge & Severny-9 Radar';
      if (pos.x >= 180 && pos.z < -120) return 'Sector 4 · Glacier Airfield LZ';
      return 'Sector 3 · Cryo-Refinery, Tank Hangar & Silos';
    },
    radioLines: {
      intro:
        'Touchdown in Severny-9 Valley. Temperature minus 24. Hostile Arctic units are armored and coordinate over radio — breach Timber Gate!',
      introToastSub: 'Breach Timber Gate Checkpoint · Veteran Difficulty',
      checkpointCleared:
        'Timber Gate breached! Advance East across the Frozen Yenisei Bridge — or flank over the river ice — and destroy the Severny-9 Radar Core!',
      checkpointToastSub: 'Timber Gate breached · Cross the Frozen River Bridge',
      relayDestroyed:
        'Severny-9 Radar Core shattered! Turn North up Cryo-Refinery Road, seize the Pipeline Overpass and Tank Hangar, then turn East at the Silo Yard.',
      relayToastSub: 'Severny-9 Radar destroyed · Checkpoint 2 Saved',
      depotClearedToastTitle: 'Refinery & Silo Yard Cleared',
      depotNeedRelaySub: 'Destroy Severny-9 Radar Core to unlock Airfield LZ',
      extractActive:
        'Outpost defenses neutralized! Heavy Arctic Chinook inbound to Glacier Airfield — sprint East to the helipad LZ!',
      extractToastSub: 'Break East down Airfield Road to the Glacier Helipad',
      uavActive:
        'High-altitude Arctic UAV on station — thermal sweep revealing all 480m Siberian sectors on radar!',
      victorySub: 'Operation Frostline complete. Severny-9 Outpost neutralized.',
    },
    waypointFallback: {
      s1: new THREE.Vector3(-160, 1.5, 70),
      s1Label: 'TIMBER GATE',
      relayLabel: 'RADAR CORE',
      s3: new THREE.Vector3(70, 1.5, -154),
      s3Label: 'SILO YARD',
      extractLabel: 'AIRFIELD LZ',
    },
    enemyNames: {
      mercenary: 'Arctic Mercenary',
      drone: 'Arctic Drone',
      turret: 'Armored Turret',
      relay: 'Severny-9 Radar Core',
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
    extractionRadius: 6.5,
    extractionRig,
    bounds,
    minimapLayout: {
      bounds,
      rects: minimapRects,
      ramps: minimapRamps,
      tacticalMarkers,
    },
  };
}
