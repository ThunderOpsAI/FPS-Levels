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
  type DefenseRelayRig,
  type ExtractionBeaconRig,
} from './models';
import type { LevelTextures } from './textures';
import type {
  EnemyType,
  LevelTheme,
  MapCalloutZone,
  MinimapLayout,
  MinimapRect,
  MissionId,
  PickupType,
  TacticalMapMarker,
} from './types';

export interface ColliderBox {
  minX: number;
  maxX: number;
  minY: number;
  maxY: number;
  minZ: number;
  maxZ: number;
  active?: boolean;
}

export interface DestructibleBarricade {
  id: string;
  group: THREE.Group;
  hitMesh: THREE.Mesh;
  collider: ColliderBox;
  position: THREE.Vector3;
  health: number;
  maxHealth: number;
  destroyed: boolean;
  material: THREE.MeshStandardMaterial;
  hitFlashTimer: number;
}

export interface SearchlightRig {
  id: string;
  origin: THREE.Vector3;
  pivot: THREE.Group;
  coneMat: THREE.MeshBasicMaterial;
  lensMat: THREE.MeshStandardMaterial;
  baseYaw: number;
  sweepArc: number;
  sweepSpeed: number;
  pitchAngle: number;
  phaseOffset: number;
}

export interface WalkableRamp {
  minX: number;
  maxX: number;
  minZ: number;
  maxZ: number;
  axis: 'x' | 'z';
  lowCoord: number;
  highCoord: number;
  yLow: number;
  yHigh: number;
}

export interface EnemySpawnDef {
  id: string;
  type: EnemyType;
  sector: 1 | 2 | 3;
  position: THREE.Vector3;
  patrolPoints?: THREE.Vector3[];
  yaw?: number;
}

export interface PickupSpawnDef {
  id: string;
  type: PickupType;
  position: THREE.Vector3;
}

export interface CheckpointDef {
  index: number;
  sectorName: string;
  spawnPos: THREE.Vector3;
  spawnYaw: number;
}

export interface EnemyDifficultyConfig {
  hpMult: number;
  damageMult: number;
  detectRangeMult: number;
  reactionDelay: number;
  fireCooldownMult: number;
  burstCount: number;
  spreadMult: number;
  squadAlertRadius: number;
  flankSpeedMult: number;
}

export interface MissionObjectiveCopy {
  title: string;
  detail: string;
  sectorTag: string;
}

export interface MissionObjectivesMeta {
  checkpoint: MissionObjectiveCopy;
  relay: MissionObjectiveCopy;
  depot: MissionObjectiveCopy;
  extract: MissionObjectiveCopy;
}

export interface MissionForceProfile {
  infantryTitle: string;
  infantrySub: string;
  airTitle: string;
  airSub: string;
  fortTitle: string;
  fortSub: string;
}

export interface MissionRadioLines {
  intro: string;
  introToastSub: string;
  checkpointCleared: string;
  checkpointToastSub: string;
  relayDestroyed: string;
  relayToastSub: string;
  depotClearedToastTitle: string;
  depotNeedRelaySub: string;
  extractActive: string;
  extractToastSub: string;
  uavActive: string;
  victorySub: string;
}

export interface StoryLevelData {
  missionId: MissionId;
  missionCode: string;
  missionTitle: string;
  missionLocation: string;
  missionNarrative: string;
  difficultyLabel: string;
  theme: LevelTheme;
  initialTimeOfDay: number;
  relayMaxHp: number;
  enemyConfig: EnemyDifficultyConfig;
  objectivesMeta: MissionObjectivesMeta;
  routeSummary: string;
  forceProfile: MissionForceProfile;
  flyoverWaypoints: [number, number, number][];
  getSectorName: (pos: THREE.Vector3) => string;
  radioLines: MissionRadioLines;
  waypointFallback: {
    s1: THREE.Vector3;
    s1Label: string;
    relayLabel: string;
    s3: THREE.Vector3;
    s3Label: string;
    extractLabel: string;
  };
  enemyNames: {
    mercenary: string;
    drone: string;
    turret: string;
    shield_guard: string;
    elite_sniper: string;
    relay: string;
  };
  group: THREE.Group;
  colliders: ColliderBox[];
  ramps: WalkableRamp[];
  raycastMeshes: THREE.Mesh[];
  grappleMeshes: THREE.Mesh[];
  destructibles: DestructibleBarricade[];
  streetLamps: THREE.Vector3[];
  lampGlowMat: THREE.MeshStandardMaterial;
  searchlights: SearchlightRig[];
  enemySpawns: EnemySpawnDef[];
  pickupSpawns: PickupSpawnDef[];
  playerSpawn: THREE.Vector3;
  playerSpawnYaw: number;
  checkpoints: CheckpointDef[];
  relayPosition: THREE.Vector3;
  relayRig: DefenseRelayRig;
  extractionPosition: THREE.Vector3;
  extractionRadius: number;
  extractionRig: ExtractionBeaconRig;
  bounds: { minX: number; maxX: number; minZ: number; maxZ: number };
  minimapLayout: MinimapLayout;
}

export function buildStoryLevel01(textures: LevelTextures): StoryLevelData {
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

  // Sprawling real-world Korsak City District: 248m East-West x 264m North-South (~475m winding street route!)
  const bounds = { minX: -104, maxX: 144, minZ: -124, maxZ: 140 };

  const makeMat = (
    tex: THREE.CanvasTexture,
    repX: number,
    repY: number,
    roughness: number,
    metalness: number,
  ) => {
    const cloned = tex.clone();
    cloned.wrapS = THREE.RepeatWrapping;
    cloned.wrapT = THREE.RepeatWrapping;
    cloned.repeat.set(repX, repY);
    cloned.needsUpdate = true;
    return new THREE.MeshStandardMaterial({ map: cloned, roughness, metalness });
  };

  // Ground & Street materials
  const concreteFloorMat = makeMat(textures.concreteFloor, 46, 46, 0.88, 0.05);
  const sidewalkMat = makeMat(textures.sidewalk, 4, 4, 0.86, 0.04);
  const plazaTileMat = makeMat(textures.plazaStone, 12, 13, 0.84, 0.06);
  const cautionMat = makeMat(textures.cautionStripe, 4, 1, 0.78, 0.14);
  const concreteWallMat = makeMat(textures.concreteWall, 2, 1, 0.84, 0.08);
  const bunkerDarkMat = makeMat(textures.bunkerDark, 1, 1, 0.78, 0.16);
  const warehouseMat = makeMat(textures.warehouseSiding, 3, 1, 0.65, 0.38);
  const containerOliveMat = makeMat(textures.containerOlive, 2, 1, 0.62, 0.34);
  const containerRustMat = makeMat(textures.containerRust, 2, 1, 0.68, 0.3);
  const containerNavyMat = makeMat(textures.containerNavy, 2, 1, 0.62, 0.36);
  const containerTanMat = makeMat(textures.containerTan, 2, 1, 0.66, 0.28);
  const sandbagMat = makeMat(textures.sandbag, 2, 1, 0.92, 0.02);
  const crateWoodMat = makeMat(textures.crateWood, 1, 1, 0.85, 0.04);
  const tankMat = makeMat(textures.industrialTank, 2, 1, 0.48, 0.56);
  const catwalkMat = makeMat(textures.catwalkSteel, 3, 2, 0.48, 0.66);
  const canyonRockMat = makeMat(textures.canyonRock, 16, 3, 0.94, 0.03);
  const dirtGroundMat = makeMat(textures.dirtGround, 36, 36, 0.96, 0.02);
  const helipadMat = new THREE.MeshStandardMaterial({
    map: textures.helipad,
    roughness: 0.76,
    metalness: 0.12,
  });

  // Real-world building facade materials
  const brickFacadeMat = makeMat(textures.buildingBrick, 2, 1, 0.86, 0.06);
  const plasterFacadeMat = makeMat(textures.buildingPlaster, 2, 1, 0.88, 0.04);
  const officeFacadeMat = makeMat(textures.buildingOffice, 2, 1, 0.68, 0.28);
  const roofTarMat = new THREE.MeshStandardMaterial({ color: 0x3b3f46, roughness: 0.92, metalness: 0.05 });
  const interiorWallMat = new THREE.MeshStandardMaterial({ color: 0x76746e, roughness: 0.9, metalness: 0.04 });

  // Urban prop materials
  const barrierMat = new THREE.MeshStandardMaterial({ color: 0x7b8187, roughness: 0.88, metalness: 0.08 });
  const truckBodyMat = new THREE.MeshStandardMaterial({ color: 0x454f3d, roughness: 0.72, metalness: 0.28 });
  const wreckedHullMat = new THREE.MeshStandardMaterial({ color: 0x2d2926, roughness: 0.85, metalness: 0.35 });
  const truckDarkMat = new THREE.MeshStandardMaterial({ color: 0x1c2026, roughness: 0.65, metalness: 0.45 });
  const steelTrimMat = new THREE.MeshStandardMaterial({ color: 0x333b45, roughness: 0.44, metalness: 0.72 });
  const craneYellowMat = new THREE.MeshStandardMaterial({ color: 0xb45309, roughness: 0.52, metalness: 0.45 });
  const waterMat = new THREE.MeshStandardMaterial({ color: 0x1d3b52, roughness: 0.22, metalness: 0.65 });
  const glassDarkMat = new THREE.MeshStandardMaterial({ color: 0x0f172a, roughness: 0.15, metalness: 0.85 });
  const awningRedMat = new THREE.MeshStandardMaterial({ color: 0x7f1d1d, roughness: 0.85, metalness: 0.05 });
  const awningGreenMat = new THREE.MeshStandardMaterial({ color: 0x14532d, roughness: 0.85, metalness: 0.05 });
  const lampGlowMat = new THREE.MeshStandardMaterial({
    color: 0xfef3c7,
    emissive: 0xf59e0b,
    emissiveIntensity: 1.9,
    roughness: 0.2,
  });
  const emberGlowMat = new THREE.MeshStandardMaterial({
    color: 0xf97316,
    emissive: 0xea580c,
    emissiveIntensity: 2.2,
    roughness: 0.3,
  });
  const beaconRedMat = new THREE.MeshStandardMaterial({
    color: 0xef4444,
    emissive: 0xdc2626,
    emissiveIntensity: 2.0,
  });

  const carPalette = [
    new THREE.MeshStandardMaterial({ color: 0x2a3b4c, roughness: 0.38, metalness: 0.55 }), // Navy sedan
    new THREE.MeshStandardMaterial({ color: 0x7c828a, roughness: 0.35, metalness: 0.62 }), // Silver sedan
    new THREE.MeshStandardMaterial({ color: 0x6b2c2c, roughness: 0.42, metalness: 0.48 }), // Burgundy sedan
    new THREE.MeshStandardMaterial({ color: 0xb0842c, roughness: 0.48, metalness: 0.35 }), // Taxi yellow
    new THREE.MeshStandardMaterial({ color: 0x353b35, roughness: 0.45, metalness: 0.42 }), // Olive SUV
  ];

  // Shared geometries for repeated props
  const wheelGeom = new THREE.CylinderGeometry(0.42, 0.42, 0.32, 10);
  const truckWheelGeom = new THREE.CylinderGeometry(0.56, 0.56, 0.44, 10);
  const lampPoleGeom = new THREE.CylinderGeometry(0.11, 0.16, 7.6, 8);
  const lampArmGeom = new THREE.BoxGeometry(1.8, 0.14, 0.14);
  const lampHeadGeom = new THREE.BoxGeometry(0.7, 0.18, 0.36);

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

  // Multi-story realistic city building block with cornice, roof trim & rooftop AC units
  const addCityBlock = (
    minX: number,
    maxX: number,
    minZ: number,
    maxZ: number,
    height: number,
    style: 'brick' | 'plaster' | 'office' | 'warehouse',
    opts: { grappleable?: boolean; decorativeOnly?: boolean } = {},
  ) => {
    const w = maxX - minX;
    const d = maxZ - minZ;
    const cx = (minX + maxX) / 2;
    const cz = (minZ + maxZ) / 2;

    const baseTex =
      style === 'brick'
        ? textures.buildingBrick
        : style === 'plaster'
          ? textures.buildingPlaster
          : style === 'office'
            ? textures.buildingOffice
            : textures.warehouseSiding;

    const repX = Math.max(1, Math.round(w / 10));
    const repZ = Math.max(1, Math.round(d / 10));
    const repY = Math.max(1, Math.round(height / 11));

    const sideMatX = makeMat(baseTex, repZ, repY, style === 'office' ? 0.65 : 0.86, style === 'office' ? 0.25 : 0.06);
    const sideMatZ = makeMat(baseTex, repX, repY, style === 'office' ? 0.65 : 0.86, style === 'office' ? 0.25 : 0.06);
    const materials: THREE.Material[] = [
      sideMatX, // +x
      sideMatX, // -x
      roofTarMat, // +y
      roofTarMat, // -y
      sideMatZ, // +z
      sideMatZ, // -z
    ];

    addBox(cx, height / 2, cz, w, height, d, materials, {
      castShadow: !opts.decorativeOnly,
      receiveShadow: !opts.decorativeOnly,
      solid: !opts.decorativeOnly,
      grappleable: opts.grappleable ?? !opts.decorativeOnly,
      mapKind: opts.decorativeOnly ? undefined : 'building',
    });

    // Modular Multi-Story Architectural Details: floor slab ledges, storefront trim, upper setback penthouse, water tower & HVAC
    if (!opts.decorativeOnly) {
      // Concrete roofline parapet cornice
      const cornice = new THREE.Mesh(new THREE.BoxGeometry(w + 0.65, 0.55, d + 0.65), barrierMat);
      cornice.position.set(cx, height + 0.22, cz);
      group.add(cornice);

      // Ground-floor architectural belt course (separating storefronts from upper stories)
      const beltCourse = new THREE.Mesh(new THREE.BoxGeometry(w + 0.45, 0.36, d + 0.45), barrierMat);
      beltCourse.position.set(cx, 3.85, cz);
      group.add(beltCourse);

      // Mid-story projecting concrete ledge / balcony trim on tall buildings
      if (height >= 14) {
        const midLedge = new THREE.Mesh(new THREE.BoxGeometry(w + 0.5, 0.3, d + 0.5), barrierMat);
        midLedge.position.set(cx, height * 0.58, cz);
        group.add(midLedge);
      }

      // Stepped upper mechanical penthouse + rooftop HVAC / water tower / antenna mast
      if (w >= 12 && d >= 12) {
        const phW = Math.min(w * 0.52, 11);
        const phD = Math.min(d * 0.48, 10);
        const phH = style === 'office' ? 3.4 : 2.5;
        const penthouse = new THREE.Mesh(
          new THREE.BoxGeometry(phW, phH, phD),
          style === 'office' ? bunkerDarkMat : concreteWallMat,
        );
        penthouse.position.set(cx + w * 0.1, height + phH / 2, cz - d * 0.1);
        penthouse.castShadow = true;
        group.add(penthouse);

        const hvac = new THREE.Mesh(new THREE.BoxGeometry(2.6, 1.5, 2.2), steelTrimMat);
        hvac.position.set(cx - w * 0.2, height + 0.9, cz + d * 0.16);
        group.add(hvac);

        // Industrial cylindrical water tank or comms mast on select blocks
        if (style === 'brick' || style === 'plaster') {
          const tank = new THREE.Mesh(new THREE.CylinderGeometry(1.4, 1.4, 2.4, 10), crateWoodMat);
          tank.position.set(cx - w * 0.22, height + 2.3, cz - d * 0.18);
          group.add(tank);
          const tankRoof = new THREE.Mesh(new THREE.ConeGeometry(1.55, 0.85, 10), steelTrimMat);
          tankRoof.position.set(cx - w * 0.22, height + 3.9, cz - d * 0.18);
          group.add(tankRoof);
        } else if (style === 'office') {
          const spire = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.14, 5.2, 6), steelTrimMat);
          spire.position.set(cx + w * 0.1, height + phH + 2.6, cz - d * 0.1);
          group.add(spire);
        }
      }
    }
  };

  const addRoadSegment = (
    minX: number,
    maxX: number,
    minZ: number,
    maxZ: number,
    orient: 'NS' | 'EW' | 'INTERSECTION',
  ) => {
    const w = maxX - minX;
    const d = maxZ - minZ;
    const cx = (minX + maxX) / 2;
    const cz = (minZ + maxZ) / 2;

    let mat: THREE.MeshStandardMaterial;
    if (orient === 'INTERSECTION') {
      mat = makeMat(textures.asphaltIntersection, 1, 1, 0.86, 0.06);
    } else if (orient === 'NS') {
      mat = makeMat(textures.asphalt, 1, Math.max(1, Math.round(d / 11)), 0.86, 0.06);
    } else {
      mat = makeMat(textures.asphaltEW, Math.max(1, Math.round(w / 11)), 1, 0.86, 0.06);
    }

    const mesh = new THREE.Mesh(new THREE.PlaneGeometry(w, d), mat);
    mesh.rotation.x = -Math.PI / 2;
    mesh.position.set(cx, 0.03, cz);
    mesh.receiveShadow = true;
    group.add(mesh);

    minimapRects.push({ minX, maxX, minZ, maxZ, kind: 'road' });
  };

  const addSidewalk = (minX: number, maxX: number, minZ: number, maxZ: number) => {
    const w = maxX - minX;
    const d = maxZ - minZ;
    const cx = (minX + maxX) / 2;
    const cz = (minZ + maxZ) / 2;
    // Slightly raised curb (0.16m) — player steps right onto it smoothly
    const mesh = new THREE.Mesh(new THREE.BoxGeometry(w, 0.16, d), sidewalkMat);
    mesh.position.set(cx, 0.08, cz);
    mesh.receiveShadow = true;
    group.add(mesh);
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
    rampTex.repeat.set(1, Math.max(1, Math.round(slopeLen / 2.6)));
    rampTex.needsUpdate = true;

    const geom =
      axis === 'z'
        ? new THREE.BoxGeometry(width, 0.32, slopeLen)
        : new THREE.BoxGeometry(slopeLen, 0.32, depth);

    const mesh = new THREE.Mesh(
      geom,
      new THREE.MeshStandardMaterial({ map: rampTex, roughness: 0.56, metalness: 0.45 }),
    );
    mesh.position.set((minX + maxX) / 2, (yLow + yHigh) / 2 - 0.14, (minZ + maxZ) / 2);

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
      new THREE.BoxGeometry(1.3, 1.15, 1.3),
      new THREE.MeshBasicMaterial({ visible: false }),
    );
    magnet.position.set(x, y + 0.25, z);
    group.add(magnet);
    grappleMeshes.push(magnet);
  };

  const addSandbagEmplacement = (x: number, z: number, w: number, d: number, y = 0) => {
    addBox(x, y + 0.65, z, w, 1.3, d, sandbagMat, { mapKind: 'cover' });
  };

  const addCrateStack = (x: number, y: number, z: number) => {
    addBox(x, y + 0.65, z, 1.4, 1.3, 1.4, crateWoodMat, { mapKind: 'cover' });
    addBox(x + 1.5, y + 0.65, z + 0.2, 1.3, 1.3, 1.3, crateWoodMat);
    addBox(x + 0.7, y + 1.9, z + 0.1, 1.25, 1.25, 1.25, crateWoodMat);
  };

  const dumpsterGreenMat = makeMat(textures.dumpsterSteel, 1, 1, 0.62, 0.45);
  const dumpsterBlueMat = new THREE.MeshStandardMaterial({
    map: textures.dumpsterSteel,
    color: 0x7ba4c7,
    roughness: 0.62,
    metalness: 0.48,
  });

  // Modular commercial alley dumpster (tactical crouch/peek cover + climbable top)
  const addAlleyDumpster = (x: number, z: number, rotY = 0, blueVariant = false) => {
    const dGroup = new THREE.Group();
    dGroup.position.set(x, 0, z);
    dGroup.rotation.y = rotY;
    const bodyMat = blueVariant ? dumpsterBlueMat : dumpsterGreenMat;

    const bin = new THREE.Mesh(new THREE.BoxGeometry(2.35, 1.24, 1.45), bodyMat);
    bin.position.set(0, 0.68, 0);
    bin.castShadow = true;
    bin.receiveShadow = true;
    dGroup.add(bin);

    // Slanted dark rubber twin lids
    const lidL = new THREE.Mesh(new THREE.BoxGeometry(1.12, 0.12, 1.52), truckDarkMat);
    lidL.position.set(-0.58, 1.34, 0);
    lidL.rotation.x = 0.08;
    dGroup.add(lidL);
    const lidR = new THREE.Mesh(new THREE.BoxGeometry(1.12, 0.12, 1.52), truckDarkMat);
    lidR.position.set(0.58, 1.34, 0);
    lidR.rotation.x = 0.08;
    dGroup.add(lidR);

    // Steel side fork pockets
    for (const sx of [-1.22, 1.22]) {
      const pocket = new THREE.Mesh(new THREE.BoxGeometry(0.16, 0.24, 0.62), steelTrimMat);
      pocket.position.set(sx, 0.68, 0);
      dGroup.add(pocket);
    }
    group.add(dGroup);

    const isTurned = Math.abs(Math.sin(rotY)) > 0.5;
    const bw = isTurned ? 1.55 : 2.5;
    const bd = isTurned ? 2.5 : 1.55;
    addBox(x, 0.7, z, bw, 1.4, bd, new THREE.MeshBasicMaterial({ visible: false }), {
      castShadow: false,
      receiveShadow: false,
      mapKind: 'cover',
    }).visible = false;
  };

  // Modular Destructible Timber & Hazard-Stripe Tactical Barricade (can be shot & shattered!)
  const addDestructibleBarricade = (id: string, x: number, z: number, rotY = 0, width = 3.8) => {
    const bGroup = new THREE.Group();
    bGroup.position.set(x, 0, z);
    bGroup.rotation.y = rotY;

    const plankMat = new THREE.MeshStandardMaterial({
      map: textures.barricadeWood,
      roughness: 0.84,
      metalness: 0.08,
    });

    // Main horizontal timber shield
    const shield = new THREE.Mesh(new THREE.BoxGeometry(width, 1.38, 0.28), plankMat);
    shield.position.set(0, 0.82, 0);
    shield.castShadow = true;
    shield.receiveShadow = true;
    bGroup.add(shield);

    // Timber A-frame support legs & steel corner braces
    for (const lx of [-width * 0.36, 0, width * 0.36]) {
      const post = new THREE.Mesh(new THREE.BoxGeometry(0.22, 1.55, 0.22), crateWoodMat);
      post.position.set(lx, 0.78, -0.14);
      post.castShadow = true;
      bGroup.add(post);

      const brace = new THREE.Mesh(new THREE.BoxGeometry(0.16, 1.2, 0.16), steelTrimMat);
      brace.position.set(lx, 0.52, -0.44);
      brace.rotation.x = 0.58;
      bGroup.add(brace);
    }

    // Invisible bullet-impact hitbox
    const hitMesh = new THREE.Mesh(
      new THREE.BoxGeometry(width + 0.15, 1.55, 0.72),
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
      maxY: 1.55,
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
      position: new THREE.Vector3(x, 0.8, z),
      health: 75,
      maxHealth: 75,
      destroyed: false,
      material: plankMat,
      hitFlashTimer: 0,
    });
  };

  // Sweeping Tactical Rooftop / Tower Searchlight Rig (volumetric beam cone + dynamic spotlight target)
  const addSearchlightTower = (
    id: string,
    x: number,
    y: number,
    z: number,
    baseYaw: number,
    sweepArc: number,
    sweepSpeed: number,
    pitchAngle = 0.52,
    phaseOffset = 0,
  ) => {
    const baseMount = new THREE.Mesh(new THREE.CylinderGeometry(0.45, 0.6, 0.9, 8), steelTrimMat);
    baseMount.position.set(x, y + 0.45, z);
    group.add(baseMount);

    const pivot = new THREE.Group();
    pivot.position.set(x, y + 1.05, z);
    group.add(pivot);

    // Steel floodlight drum housing
    const housing = new THREE.Mesh(new THREE.CylinderGeometry(0.42, 0.36, 0.95, 10), bunkerDarkMat);
    housing.rotation.x = Math.PI / 2;
    pivot.add(housing);

    const lensMat = new THREE.MeshStandardMaterial({
      color: 0xfffbeb,
      emissive: 0xffe4b5,
      emissiveIntensity: 2.4,
      roughness: 0.1,
    });
    const lens = new THREE.Mesh(new THREE.CircleGeometry(0.38, 12), lensMat);
    lens.position.set(0, 0, 0.49);
    pivot.add(lens);

    // Translucent additive volumetric searchlight beam cone pointing down +Z
    const beamLen = 36;
    const coneGeom = new THREE.ConeGeometry(6.8, beamLen, 16, 1, true);
    coneGeom.translate(0, -beamLen / 2, 0);
    coneGeom.rotateX(-Math.PI / 2);
    const coneMat = new THREE.MeshBasicMaterial({
      color: 0xffedd5,
      transparent: true,
      opacity: 0.12,
      blending: THREE.AdditiveBlending,
      depthWrite: false,
      side: THREE.DoubleSide,
    });
    const cone = new THREE.Mesh(coneGeom, coneMat);
    cone.position.set(0, 0, 0.5);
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
    pole.position.y = 3.8;
    lampGroup.add(pole);

    const angle = Math.atan2(armDirX, armDirZ);
    const arm = new THREE.Mesh(lampArmGeom, steelTrimMat);
    arm.rotation.y = angle + Math.PI / 2;
    arm.position.set(armDirX * 0.85, 7.5, armDirZ * 0.85);
    lampGroup.add(arm);

    const head = new THREE.Mesh(lampHeadGeom, lampGlowMat);
    head.rotation.y = angle + Math.PI / 2;
    head.position.set(armDirX * 1.65, 7.36, armDirZ * 1.65);
    lampGroup.add(head);

    group.add(lampGroup);
    streetLamps.push(new THREE.Vector3(x + armDirX * 1.65, 7.0, z + armDirZ * 1.65));
  };

  const addCivilianCar = (x: number, z: number, rotY: number, colorIdx: number, wrecked = false) => {
    const car = new THREE.Group();
    car.position.set(x, 0, z);
    car.rotation.y = rotY;
    const mat = wrecked ? wreckedHullMat : carPalette[colorIdx % carPalette.length];

    const body = new THREE.Mesh(new THREE.BoxGeometry(2.05, 0.82, 4.45), mat);
    body.position.set(0, 0.72, 0);
    body.castShadow = true;
    body.receiveShadow = true;
    car.add(body);

    const cabin = new THREE.Mesh(new THREE.BoxGeometry(1.82, 0.66, 2.25), mat);
    cabin.position.set(0, 1.42, 0.15);
    cabin.castShadow = true;
    car.add(cabin);

    const windshield = new THREE.Mesh(new THREE.BoxGeometry(1.74, 0.56, 2.3), glassDarkMat);
    windshield.position.set(0, 1.4, 0.15);
    car.add(windshield);

    if (wrecked) {
      const ember = new THREE.Mesh(new THREE.BoxGeometry(1.1, 0.24, 1.0), emberGlowMat);
      ember.position.set(0, 1.18, -1.4);
      car.add(ember);
    }

    for (const wx of [-1.02, 1.02]) {
      for (const wz of [-1.35, 1.35]) {
        const wheel = new THREE.Mesh(wheelGeom, truckDarkMat);
        wheel.rotation.z = Math.PI / 2;
        wheel.position.set(wx, 0.42, wz);
        car.add(wheel);
      }
    }
    group.add(car);

    const isTurned = Math.abs(Math.sin(rotY)) > 0.5;
    const bw = isTurned ? 4.6 : 2.25;
    const bd = isTurned ? 2.25 : 4.6;
    addBox(x, 0.9, z, bw, 1.8, bd, new THREE.MeshBasicMaterial({ visible: false }), {
      castShadow: false,
      receiveShadow: false,
      mapKind: 'cover',
    }).visible = false;
  };

  const addMilitaryTruck = (x: number, z: number, rotY = 0, wrecked = false) => {
    const truck = new THREE.Group();
    truck.position.set(x, 0, z);
    truck.rotation.y = rotY;
    const mat = wrecked ? wreckedHullMat : truckBodyMat;

    const bed = new THREE.Mesh(new THREE.BoxGeometry(2.7, 1.9, 4.8), mat);
    bed.position.set(0, 1.8, 0.9);
    bed.castShadow = true;
    bed.receiveShadow = true;
    truck.add(bed);

    const cab = new THREE.Mesh(new THREE.BoxGeometry(2.5, 1.55, 2.1), mat);
    cab.position.set(0, 1.55, -2.5);
    cab.castShadow = true;
    truck.add(cab);

    const glass = new THREE.Mesh(new THREE.BoxGeometry(2.2, 0.65, 0.14), glassDarkMat);
    glass.position.set(0, 1.9, -3.55);
    truck.add(glass);

    if (wrecked) {
      const ember = new THREE.Mesh(new THREE.BoxGeometry(1.4, 0.3, 1.2), emberGlowMat);
      ember.position.set(0, 2.38, -2.5);
      truck.add(ember);
    }

    for (const wx of [-1.3, 1.3]) {
      for (const wz of [-2.4, 0.8, 2.3]) {
        const wheel = new THREE.Mesh(truckWheelGeom, truckDarkMat);
        wheel.rotation.z = Math.PI / 2;
        wheel.position.set(wx, 0.56, wz);
        truck.add(wheel);
      }
    }
    group.add(truck);

    const isTurned = Math.abs(Math.sin(rotY)) > 0.5;
    const bw = isTurned ? 7.0 : 3.0;
    const bd = isTurned ? 3.0 : 7.0;
    addBox(x, 1.4, z, bw, 2.8, bd, new THREE.MeshBasicMaterial({ visible: false }), {
      castShadow: false,
      receiveShadow: false,
      mapKind: 'cover',
    }).visible = false;
  };

  const addFuelTank = (x: number, z: number, radius = 3.4, height = 6.6) => {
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

    addBox(x, height / 2, z, radius * 1.78, height, radius * 1.78, new THREE.MeshBasicMaterial({ visible: false }), {
      castShadow: false,
      receiveShadow: false,
      mapKind: 'cover',
    }).visible = false;
    addGrappleAnchor(x, height + 0.1, z + radius * 0.65);
  };

  const addWatchtower = (x: number, z: number) => {
    const h = 6.0;
    for (const dx of [-2.1, 2.1]) {
      for (const dz of [-2.1, 2.1]) {
        addBox(x + dx, h / 2, z + dz, 0.4, h, 0.4, steelTrimMat);
      }
    }
    addBox(x, h, z, 5.2, 0.45, 5.2, catwalkMat, { mapKind: 'elevated' });
    addBox(x, h + 0.75, z + 2.45, 5.2, 1.1, 0.3, bunkerDarkMat);
    addBox(x, h + 0.75, z - 2.45, 5.2, 1.1, 0.3, bunkerDarkMat);
    addBox(x - 2.45, h + 0.75, z, 0.3, 1.1, 4.8, bunkerDarkMat);
    addBox(x + 2.45, h + 0.75, z, 0.3, 1.1, 4.8, bunkerDarkMat);
    addBox(x, h + 3.2, z, 5.6, 0.3, 5.6, steelTrimMat);
    addGrappleAnchor(x, h + 1.35, z + 2.5);
  };

  // =========================================================================
  // 0. CITY TERRAIN, HARBOR BAY WATER & DISTANT METROPOLIS HORIZON
  // =========================================================================
  // Playable urban concrete foundation slab covering entire Korsak City District
  addBox(20, -0.5, 8, 256, 1, 272, concreteFloorMat, {
    castShadow: false,
    receiveShadow: true,
    grappleable: false,
  });

  // Vast surrounding regional terrain (West & South) + Coastal Harbor Bay (East & North-East)
  const outerGround = new THREE.Mesh(new THREE.PlaneGeometry(980, 980), dirtGroundMat);
  outerGround.rotation.x = -Math.PI / 2;
  outerGround.position.set(-140, -0.09, 80);
  group.add(outerGround);

  const harborBay = new THREE.Mesh(new THREE.PlaneGeometry(520, 760), waterMat);
  harborBay.rotation.x = -Math.PI / 2;
  harborBay.position.set(340, -0.35, -80);
  group.add(harborBay);

  const northHarbor = new THREE.Mesh(new THREE.PlaneGeometry(520, 320), waterMat);
  northHarbor.rotation.x = -Math.PI / 2;
  northHarbor.position.set(160, -0.35, -275);
  group.add(northHarbor);

  // Distant Mountain Ridge to the West & South-West
  const distantMountains: [number, number, number, number, number, number][] = [
    [-210, 26, 20, 75, 52, 340],
    [-190, 22, -160, 85, 44, 210],
    [-60, 20, 235, 290, 40, 65],
  ];
  for (const [rx, ry, rz, rw, rh, rd] of distantMountains) {
    const rock = new THREE.Mesh(new THREE.BoxGeometry(rw, rh, rd), canyonRockMat);
    rock.position.set(rx, ry, rz);
    group.add(rock);
  }

  // Exterior City Skyline Blocks surrounding the playable district (visual depth, zero collider cost)
  const skylineSpecs: [number, number, number, number, number, 'brick' | 'plaster' | 'office'][] = [
    [-145, -108, 65, 130, 24, 'office'],
    [-145, -108, 0, 58, 28, 'brick'],
    [-145, -108, -78, -10, 32, 'office'],
    [-98, -42, -32, 12, 26, 'office'],
    [-98, -42, -98, -42, 22, 'plaster'],
    [-80, -34, 144, 178, 20, 'brick'],
    [-24, 34, 118, 162, 25, 'office'],
    [42, 98, 118, 162, 22, 'plaster'],
    [98, 134, 20, 82, 28, 'office'],
    [98, 134, -18, 16, 20, 'brick'],
    [-24, 84, -148, -114, 24, 'office'],
  ];
  for (const [x1, x2, z1, z2, h, st] of skylineSpecs) {
    addCityBlock(x1, x2, z1, z2, h, st, { decorativeOnly: true });
    if (h >= 25) {
      const beacon = new THREE.Mesh(new THREE.SphereGeometry(0.65, 8, 8), beaconRedMat);
      beacon.position.set((x1 + x2) / 2, h + 1.2, (z1 + z2) / 2);
      group.add(beacon);
    }
  }

  // =========================================================================
  // 1. REAL-WORLD URBAN ROAD NETWORK, INTERSECTIONS & SIDEWALKS
  // =========================================================================
  // Road 1: Korsak Boulevard (North-South, x = -79..-65, z = +61..+136)
  addRoadSegment(-79, -65, 61, 136, 'NS');
  addSidewalk(-82, -79, 61, 136);
  addSidewalk(-65, -62, 61, 136);

  // Intersection 1: Korsak Blvd x Market Street (90° Turn East!)
  addRoadSegment(-79, -65, 47, 61, 'INTERSECTION');
  addSidewalk(-82, -79, 44, 61);
  addSidewalk(-82, -65, 44, 47);

  // Road 2: Market Street (East-West, x = -65..+18, z = +47..+61)
  addRoadSegment(-65, 18, 47, 61, 'EW');
  addSidewalk(-65, 18, 44, 47);
  addSidewalk(-65, 18, 61, 64);

  // Central Civic Plaza Paved Square (x = +16..+54, z = +26..+68)
  const plazaMesh = new THREE.Mesh(new THREE.PlaneGeometry(38, 42), plazaTileMat);
  plazaMesh.rotation.x = -Math.PI / 2;
  plazaMesh.position.set(35, 0.04, 47);
  plazaMesh.receiveShadow = true;
  group.add(plazaMesh);
  minimapRects.push({ minX: 16, maxX: 54, minZ: 26, maxZ: 68, kind: 'road' });

  // Road 3: Station Road (North-South, x = +27..+41, z = -63..+26)
  addRoadSegment(27, 41, -63, 26, 'NS');
  addSidewalk(24, 27, -63, 26);
  addSidewalk(41, 44, -63, 26);

  // Intersection 2: Station Road x Harbor Drive (90° Turn East!)
  addRoadSegment(27, 41, -77, -63, 'INTERSECTION');
  addSidewalk(24, 41, -80, -77);
  addSidewalk(24, 27, -77, -63);

  // Road 4: Harbor Drive (East-West, x = +41..+106, z = -77..-63)
  addRoadSegment(41, 106, -77, -63, 'EW');
  addSidewalk(41, 100, -80, -77);
  addSidewalk(41, 100, -63, -60);

  // Alleyways asphalt/concrete strips for clean minimap readability
  minimapRects.push({ minX: -96, maxX: -82, minZ: 79, maxZ: 84, kind: 'road' });
  minimapRects.push({ minX: -62, maxX: -42, minZ: 92, maxZ: 98, kind: 'road' });
  minimapRects.push({ minX: -48, maxX: -42, minZ: 64, maxZ: 98, kind: 'road' });
  minimapRects.push({ minX: -36, maxX: -30, minZ: 26, maxZ: 44, kind: 'road' });
  minimapRects.push({ minX: -36, maxX: 16, minZ: 26, maxZ: 32, kind: 'road' });
  minimapRects.push({ minX: -12, maxX: 24, minZ: -64, maxZ: -56, kind: 'road' });

  // Streetlamps lining the urban avenues
  for (const lz of [122, 104, 84, 68]) {
    addStreetLamp(-80.2, lz, 1, 0);
    addStreetLamp(-63.8, lz, -1, 0);
  }
  for (const lx of [-50, -30, -10, 8]) {
    addStreetLamp(lx, 45.6, 0, 1);
    addStreetLamp(lx, 62.4, 0, -1);
  }
  for (const lz of [14, -24, -44, -60]) {
    addStreetLamp(25.6, lz, 1, 0);
    addStreetLamp(42.4, lz, -1, 0);
  }
  for (const lx of [56, 76, 94]) {
    addStreetLamp(lx, -78.4, 0, 1);
    addStreetLamp(lx, -61.6, 0, -1);
  }

  // =========================================================================
  // 2. SOLID MULTI-STORY CITY BLOCKS FORMING REAL STREETS & 90° TURNS
  // =========================================================================
  // District 1 — Korsak Boulevard Canyons & Old Town Back-Alley
  addCityBlock(-104, -82, 102, 140, 14, 'brick');
  addCityBlock(-104, -96, 79, 102, 13, 'plaster'); // Seals behind Enterable Corner Café & North Alley
  addCityBlock(-104, -82, 44, 79, 16, 'plaster'); // Leaves z=79..84 open for Café North Side-Alley!
  addCityBlock(-104, -36, 18, 44, 18, 'office'); // Municipal Bank blocking North end of Korsak Blvd!
  addCityBlock(-62, -48, 98, 140, 13, 'plaster');
  addCityBlock(-62, -48, 64, 92, 15, 'brick'); // Leaves z=92..98 open for Old Town Back-Alley!
  // South spawn barricade wall sealing Korsak Blvd South end
  addBox(-72, 2.2, 137.5, 22, 4.4, 2.2, bunkerDarkMat, { mapKind: 'wall' });

  // District 2 — Market Street Blocks & Flanking North Alley
  addCityBlock(-42, -24, 64, 114, 14, 'office');
  addCityBlock(-24, -4, 80, 114, 12, 'brick'); // Behind Enterable Auto-Shop Garage
  addCityBlock(-4, 22, 64, 114, 16, 'plaster');
  addCityBlock(22, 62, 68, 114, 15, 'office'); // Seals South side of Civic Plaza
  addCityBlock(-30, 16, 32, 44, 12.5, 'brick'); // Leaves x=-36..-30 & z=26..32 open for North Market Alley!
  addCityBlock(-36, 16, 4, 26, 19, 'office'); // Central Civic Tower separating Market St & Station Rd!

  // District 3 — Station Road & Industrial Quarter Framing Blocks
  addCityBlock(-36, 6, -24, 4, 15, 'brick'); // Leaves x=+6..+24 open for Overpass West ramp & pier
  addCityBlock(-32, -12, -64, -24, 13, 'warehouse'); // Seals West of Transit Warehouse
  addCityBlock(-24, 24, -104, -64, 14, 'warehouse'); // Leaves z=-64..-56 open for Warehouse North exit!
  addCityBlock(54, 90, 14, 68, 17, 'plaster'); // East Civic Plaza Hotel
  addCityBlock(54, 90, -22, 14, 15, 'brick'); // Leaves x=+44..+54 open for East Overpass ramps!
  addCityBlock(82, 102, -60, -22, 12, 'warehouse'); // East edge of Fuel Refinery Yard
  addCityBlock(16, 92, -110, -80, 16, 'office'); // North Railyard Block forcing 90° East Turn onto Harbor Dr!
  addCityBlock(82, 144, -56, -22, 13, 'office'); // Seals South edge of Waterfront Port!

  // =========================================================================
  // 3. ENTERABLE MULTI-ROOM BUILDINGS (Tactical Interiors & Rooftops!)
  // =========================================================================
  // ENTERABLE BUILDING A: Corner Pharmacy / Café on West Korsak Blvd (x: -96..-82, z: 84..102)
  addBox(-89, 4.6, 93, 14.2, 0.5, 18.2, roofTarMat, { mapKind: 'elevated' }); // Walkable Roof!
  addBox(-89, 2.3, 101.6, 14, 4.6, 0.8, brickFacadeMat, { mapKind: 'wall' }); // South wall
  // North wall with 4m alley doorway (x: -91..-87)
  addBox(-93.5, 2.3, 84.4, 5, 4.6, 0.8, brickFacadeMat, { mapKind: 'wall' });
  addBox(-84.5, 2.3, 84.4, 5, 4.6, 0.8, brickFacadeMat, { mapKind: 'wall' });
  // East storefront wall with 5m wide entrance doorway (z: 90.5..95.5)
  addBox(-82.4, 2.3, 87.2, 0.8, 4.6, 6.5, brickFacadeMat, { mapKind: 'wall' });
  addBox(-82.4, 2.3, 98.8, 0.8, 4.6, 6.5, brickFacadeMat, { mapKind: 'wall' });
  // Red café storefront awning & grapple anchor to café roof
  addBox(-81.2, 3.6, 93, 1.8, 0.25, 14, awningRedMat, { solid: false });
  addGrappleAnchor(-82.5, 4.9, 96);
  // Interior shop counter & cover crates
  addBox(-91, 0.65, 95, 1.2, 1.3, 6.0, interiorWallMat, { mapKind: 'cover' });
  addCrateStack(-93, 0, 88);

  // ENTERABLE BUILDING B: Two-Story Auto-Shop Garage on South Market St (x: -24..-4, z: 64..80)
  // Walls (South, West, East solid; North faces Market St with wide open garage bays x=-21..-7)
  addBox(-23.6, 2.2, 72, 0.8, 4.4, 16, concreteWallMat, { mapKind: 'wall' });
  addBox(-4.4, 2.2, 72, 0.8, 4.4, 16, concreteWallMat, { mapKind: 'wall' });
  addBox(-14, 2.2, 79.6, 20, 4.4, 0.8, concreteWallMat, { mapKind: 'wall' });
  // North front pillars framing the 2 open garage bays
  addBox(-22.5, 2.2, 64.4, 3.0, 4.4, 0.8, concreteWallMat, { mapKind: 'wall' });
  addBox(-5.5, 2.2, 64.4, 3.0, 4.4, 0.8, concreteWallMat, { mapKind: 'wall' });
  addBox(-14, 2.2, 64.4, 1.2, 4.4, 0.8, steelTrimMat);
  // Green storefront sign banner
  addBox(-14, 4.0, 63.7, 17, 0.8, 0.25, awningGreenMat, { solid: false });
  // 2nd-floor Overlook Deck / Roof (y=4.4) leaving stairwell slot open at x:-22..-12, z:73..79
  addBox(-14, 4.4, 68.5, 20, 0.45, 9.0, catwalkMat, { mapKind: 'elevated' });
  addBox(-8, 4.4, 76.2, 8.0, 0.45, 6.8, catwalkMat, { mapKind: 'elevated' });
  // Concrete rooftop parapet facing Market St for sniper/rifle cover
  addBox(-19, 5.15, 64.3, 6.5, 1.2, 0.45, barrierMat);
  addBox(-9, 5.15, 64.3, 6.5, 1.2, 0.45, barrierMat);
  // Interior ramp leading from ground floor up to 2nd-floor balcony!
  addRamp(-22.2, -12.0, 73.2, 78.6, 'x', -22.2, -12.0, 0.0, 4.4);
  addGrappleAnchor(-14, 4.7, 64.2);
  addCrateStack(-10, 0, 70);

  // ENTERABLE BUILDING C: Transit Freight Warehouse on West Station Rd (x: -12..+24, z: -56..-24)
  // Roof canopy at y=8.2
  addBox(6, 8.2, -40, 36.4, 0.6, 32.4, steelTrimMat, { mapKind: 'elevated' });
  // West solid wall
  addBox(-11.6, 4.1, -40, 0.8, 8.2, 32, warehouseMat, { mapKind: 'wall' });
  // South solid wall
  addBox(6, 4.1, -24.4, 36, 8.2, 0.8, warehouseMat, { mapKind: 'wall' });
  // North wall with wide exit bay (x: +4..+14) leading to North Warehouse Alley
  addBox(-4, 4.1, -55.6, 16, 8.2, 0.8, warehouseMat, { mapKind: 'wall' });
  addBox(19, 4.1, -55.6, 10, 8.2, 0.8, warehouseMat, { mapKind: 'wall' });
  // East street-facing wall with TWO wide loading bay doorways (z: -50..-42 and z: -36..-28)
  addBox(23.6, 4.1, -53, 0.8, 8.2, 6, warehouseMat, { mapKind: 'wall' });
  addBox(23.6, 4.1, -39, 0.8, 8.2, 6, warehouseMat, { mapKind: 'wall' });
  addBox(23.6, 4.1, -26, 0.8, 8.2, 4, warehouseMat, { mapKind: 'wall' });
  addGrappleAnchor(23.5, 8.55, -45);
  addGrappleAnchor(23.5, 8.55, -31);
  // Interior Elevated Mezzanine Catwalk along West wall (y=4.4) + Ramp
  addBox(-6, 4.2, -40, 10.5, 0.45, 28, catwalkMat, { mapKind: 'elevated' });
  addBox(-1, 5.0, -47, 0.35, 1.1, 12, steelTrimMat); // Railing on north half, open south entry at ramp top!
  addRamp(-0.7, 3.2, -37.5, -27.5, 'z', -27.5, -37.5, 0.0, 4.45);
  addGrappleAnchor(-0.8, 4.6, -48);
  // Warehouse interior containers & supply crates
  addBox(8, 1.6, -46, 3.4, 3.2, 9.0, containerOliveMat, { mapKind: 'cover' });
  addBox(12, 1.6, -32, 3.4, 3.2, 8.5, containerRustMat, { mapKind: 'cover' });
  addCrateStack(3, 0, -35);

  // =========================================================================
  // 4. REAL-WORLD URBAN STREET PROPS, COVER & LANDMARKS BY DISTRICT
  // =========================================================================

  // --- DISTRICT 1: Korsak Boulevard Ambush & Market Junction ---
  addBox(-75, 0.75, 118, 4.2, 1.5, 0.9, barrierMat, { mapKind: 'cover' });
  addDestructibleBarricade('bar-d1-a', -68.5, 114, 0, 4.0);
  addMilitaryTruck(-76.5, 110, 0.14, true); // Burning lead convoy truck
  addCivilianCar(-67.2, 104, -0.1, 0, false);
  addDestructibleBarricade('bar-d1-b', -72.0, 96, 0.12, 3.8);
  addCivilianCar(-77.2, 95, 0.06, 3, true); // Wrecked taxi outside Café
  addSandbagEmplacement(-67.5, 86, 4.6, 1.2);
  addCivilianCar(-74.5, 79, 0.42, 1, false);
  addMilitaryTruck(-68.0, 72, -0.25, false);
  addDestructibleBarricade('bar-d1-c', -75.2, 66.5, -0.08, 4.2);
  // Fortified Intersection Checkpoint Barricade (x=-72..-54, z=48..60)
  addSandbagEmplacement(-72, 57, 6.2, 1.3);
  addSandbagEmplacement(-62, 53, 1.3, 5.8);
  addDestructibleBarricade('bar-d1-chk', -59, 49, Math.PI / 2, 3.6);
  addMilitaryTruck(-58, 59, Math.PI / 2 - 0.12, true);
  addCrateStack(-78, 0, 50);
  // Alley Dumpsters & Destructible Alley Blockades in District 1
  addAlleyDumpster(-84.5, 81.2, 0, false); // Café North Side-Alley
  addAlleyDumpster(-93.5, 81.8, Math.PI / 2, true);
  addDestructibleBarricade('bar-d1-alley', -56, 95, Math.PI / 2, 4.4); // Shoot through to flank Old Town Back-Alley!
  addAlleyDumpster(-43.2, 94.5, Math.PI / 2, false);
  addAlleyDumpster(-46.8, 76.0, Math.PI / 2, true);
  addCrateStack(-46.5, 0, 86);
  addBox(-43.5, 0.75, 72, 2.2, 1.5, 1.2, barrierMat, { mapKind: 'cover' });

  // --- DISTRICT 2: Market Street & Central Civic Plaza ---
  addCivilianCar(-46, 51, Math.PI / 2 + 0.08, 2, false);
  addDestructibleBarricade('bar-d2-a', -39, 55, Math.PI / 2, 4.0);
  addCivilianCar(-34, 58, Math.PI / 2 - 0.22, 4, true);
  addSandbagEmplacement(-28, 52, 1.3, 5.2);
  addMilitaryTruck(-18, 56, Math.PI / 2 + 0.14, false);
  addAlleyDumpster(-21.5, 66.5, 0, true); // Outside Auto-Shop Garage bay
  addCivilianCar(-6, 50.5, Math.PI / 2 - 0.1, 1, false);
  addDestructibleBarricade('bar-d2-b', 4, 56.5, Math.PI / 2, 4.2);
  addSandbagEmplacement(12, 52, 1.3, 5.4);
  // North Market Back-Alley Dumpsters & Destructible Roadblock
  addDestructibleBarricade('bar-d2-alley', -33, 39, 0, 4.2);
  addAlleyDumpster(-26, 27.6, 0, false);
  addAlleyDumpster(-8, 30.4, 0, true);
  addAlleyDumpster(9, 27.6, 0, false);
  addCrateStack(-22, 0, 29);

  // Central Civic Plaza Monument Plinths, Planters & Defense Relay (34, 0, 46)
  addSandbagEmplacement(25, 48, 1.3, 6.2);
  addSandbagEmplacement(43, 48, 1.3, 6.2);
  addDestructibleBarricade('bar-d2-plaza', 34, 56.5, 0, 4.8);
  addBox(34, 0.85, 38, 7.2, 1.7, 1.1, barrierMat, { mapKind: 'cover' });
  addMilitaryTruck(23, 35, 0.45, false);
  addCivilianCar(46, 58, -0.35, 0, true);
  addCrateStack(46, 0, 34);
  addAlleyDumpster(51.5, 46, Math.PI / 2, false);
  for (const [px, pz] of [
    [20, 62],
    [48, 62],
    [20, 30],
    [48, 30],
  ]) {
    addBox(px, 0.65, pz, 3.4, 1.3, 3.4, concreteWallMat, { mapKind: 'cover' });
  }

  const relayPosition = new THREE.Vector3(34, 0, 46);
  const relayRig = createDefenseRelayModel();
  relayRig.root.position.copy(relayPosition);
  group.add(relayRig.root);
  colliders.push({
    minX: 32.1,
    maxX: 35.9,
    minY: 0,
    maxY: 4.5,
    minZ: 44.1,
    maxZ: 47.9,
    active: true,
  });

  // --- DISTRICT 3: Station Road, Highway Overpass, Fuel Yard & Harbor Drive ---
  addCivilianCar(29.5, 16, 0.1, 3, false);
  addDestructibleBarricade('bar-d3-a', 37.5, 8, 0, 4.2);

  // Elevated Concrete Highway Overpass crossing Station Road (z = -18..-6, y = 4.6)
  addBox(34, 4.35, -12, 50, 0.55, 11.5, bunkerDarkMat, { mapKind: 'elevated' });
  addBox(22, 2.15, -12, 2.6, 4.3, 10.5, concreteWallMat, { mapKind: 'wall' });
  addBox(46, 2.15, -12, 2.6, 4.3, 10.5, concreteWallMat, { mapKind: 'wall' });
  addBox(27, 5.25, -6.5, 8.0, 1.3, 0.5, barrierMat);
  addBox(41, 5.25, -6.5, 8.0, 1.3, 0.5, barrierMat);
  addBox(27, 5.25, -17.5, 8.0, 1.3, 0.5, barrierMat);
  addBox(41, 5.25, -17.5, 8.0, 1.3, 0.5, barrierMat);
  addGrappleAnchor(34, 4.7, -6.2);
  addGrappleAnchor(26, 4.7, -6.2);
  addGrappleAnchor(42, 4.7, -6.2);
  addRamp(11.5, 16.5, -6.2, 3.0, 'z', 3.0, -6.2, 0.0, 4.6);
  addRamp(48.5, 53.5, -6.2, 3.0, 'z', 3.0, -6.2, 0.0, 4.6);
  addRamp(48.5, 53.5, -27.0, -17.8, 'z', -27.0, -17.8, 0.0, 4.6);

  // Station Road Northbound cover, Dumpsters & Destructible Barricades
  addMilitaryTruck(38.2, -30, -0.15, true);
  addSandbagEmplacement(30, -40, 4.6, 1.2);
  addDestructibleBarricade('bar-d3-b', 36.5, -51, 0.1, 4.4);
  addCivilianCar(29.5, -58, 0.25, 2, false);
  // Dumpsters outside Transit Warehouse loading bays & North Alley
  addAlleyDumpster(21.5, -58.5, 0, false);
  addAlleyDumpster(6.5, -61.2, 0, true);
  addAlleyDumpster(25.2, -39, Math.PI / 2, false);

  // East Fuel Refinery & Substation Yard (x = 44..82, z = -60..-22)
  addFuelTank(66, -34, 3.6, 6.8);
  addFuelTank(66, -48, 3.6, 6.8);
  addFuelTank(54, -52, 3.2, 6.2);
  addBox(56, 4.5, -34, 16, 0.6, 1.2, steelTrimMat);
  addBox(52, 1.6, -36, 3.4, 3.2, 9.0, containerNavyMat, { mapKind: 'cover' });
  addSandbagEmplacement(56, -28, 5.2, 1.2);
  addAlleyDumpster(47.2, -48, Math.PI / 2, true);
  addWatchtower(74, -29);

  // Station Road x Harbor Drive 90° Turn Blockade
  addSandbagEmplacement(34, -75, 6.8, 1.3);
  addMilitaryTruck(46, -66, Math.PI / 2 - 0.14, false);
  addDestructibleBarricade('bar-d3-harbor1', 53, -72.5, Math.PI / 2, 4.2);
  addCivilianCar(58, -74, Math.PI / 2 + 0.18, 1, true);
  addBox(68, 1.6, -66, 9.2, 3.2, 3.4, containerTanMat, { mapKind: 'cover' });
  addSandbagEmplacement(76, -73, 1.3, 5.4);
  addDestructibleBarricade('bar-d3-harbor2', 84, -73, Math.PI / 2, 4.4);
  addMilitaryTruck(88, -66, Math.PI / 2, true);
  addAlleyDumpster(64, -78.6, 0, false);
  addAlleyDumpster(82, -61.4, 0, true);
  // Harbor Drive Port Gate Overhead Steel Gantry
  addBox(94, 4.2, -79, 1.6, 8.4, 1.6, craneYellowMat);
  addBox(94, 4.2, -61, 1.6, 8.4, 1.6, craneYellowMat);
  addBox(94, 8.2, -70, 2.2, 1.6, 20, craneYellowMat);
  addGrappleAnchor(93, 7.6, -70);

  // =========================================================================
  // 5. DISTRICT 4: WATERFRONT PORT TERMINAL, EXTRACTION LZ & TACTICAL SEARCHLIGHTS
  // =========================================================================
  const extractionPosition = new THREE.Vector3(114, 0.3, -94);
  addBox(114, 0.15, -94, 20, 0.3, 20, helipadMat, {
    castShadow: false,
    receiveShadow: true,
    grappleable: false,
    mapKind: 'lz',
  });

  // Waterfront Quay Sea-Walls (low concrete walls letting player see the coastal harbor bay!)
  addBox(139.5, 1.1, -88, 1.8, 2.2, 66, concreteWallMat, { mapKind: 'wall' });
  addBox(116, 1.1, -119, 48, 2.2, 1.8, concreteWallMat, { mapKind: 'wall' });

  // Port Terminal Shipping Containers, Gantry Crane & Coastal Radar Tower
  addBox(102, 1.6, -104, 3.4, 3.2, 9.5, containerRustMat, { mapKind: 'cover' });
  addBox(102, 4.8, -106, 3.4, 3.2, 6.0, containerOliveMat, { mapKind: 'elevated' });
  addBox(128, 1.6, -76, 3.4, 3.2, 9.5, containerNavyMat, { mapKind: 'cover' });
  addSandbagEmplacement(102, -88, 1.4, 8.5);
  addSandbagEmplacement(126, -94, 1.4, 11.0);
  addBox(98, 3.2, -112, 7.5, 6.4, 7.5, bunkerDarkMat, { mapKind: 'building' });
  const radarMast = new THREE.Mesh(new THREE.CylinderGeometry(0.25, 0.35, 3.8, 8), steelTrimMat);
  radarMast.position.set(98, 8.3, -112);
  group.add(radarMast);
  const radarDish = new THREE.Mesh(new THREE.CylinderGeometry(2.4, 0.5, 0.7, 14), concreteWallMat);
  radarDish.rotation.x = 0.7;
  radarDish.position.set(98, 10.5, -111.5);
  group.add(radarDish);

  const extractionRig = createExtractionBeaconModel();
  extractionRig.root.position.copy(extractionPosition);
  group.add(extractionRig.root);

  // 4 Sweeping Tactical Military Searchlights across Korsak City (come vividly alive at dusk & night!)
  addSearchlightTower('sl-junction', -66, 15.8, 43.5, 0.25, 0.75, 0.55, 0.55, 0.0); // Sweeps Korsak Blvd & Junction
  addSearchlightTower('sl-plaza', 53.5, 17.0, 56, -Math.PI * 0.62, 0.7, 0.48, 0.58, 1.4); // Sweeps Civic Plaza & Relay
  addSearchlightTower('sl-overpass', 34, 5.2, -17.5, Math.PI, 0.85, 0.62, 0.38, 2.8); // Sweeps Station Rd North
  addSearchlightTower('sl-port', 98, 6.6, -108.2, 0.65, 0.85, 0.52, 0.42, 4.1); // Sweeps Extraction Helipad LZ

  // =========================================================================
  // 5B. ENVIRONMENTAL STORYTELLING, LANDMARKS & SURFACE VARIATION
  // =========================================================================
  const friendlyGreenGlowMat = new THREE.MeshStandardMaterial({
    color: 0x34d399,
    emissive: 0x10b981,
    emissiveIntensity: 2.2,
    roughness: 0.2,
  });
  const neonCafeMat = new THREE.MeshStandardMaterial({
    color: 0xfef08a,
    emissive: 0xf59e0b,
    emissiveIntensity: 1.85,
    roughness: 0.25,
  });
  const signGreenMat = new THREE.MeshStandardMaterial({
    color: 0x14532d,
    roughness: 0.55,
    metalness: 0.22,
  });
  const cableMat = new THREE.MeshStandardMaterial({ color: 0x181c22, roughness: 0.85 });
  const scorchMat = new THREE.MeshStandardMaterial({
    color: 0x1b1918,
    roughness: 0.96,
    transparent: true,
    opacity: 0.78,
    polygonOffset: true,
    polygonOffsetFactor: -2,
  });
  const canvasTentMat = new THREE.MeshStandardMaterial({ color: 0x575d47, roughness: 0.9, side: THREE.DoubleSide });
  const forkliftYellowMat = new THREE.MeshStandardMaterial({ color: 0xd97706, roughness: 0.48, metalness: 0.36 });
  const shipHullMat = new THREE.MeshStandardMaterial({ color: 0x263544, roughness: 0.68, metalness: 0.38 });
  const shipRedMat = new THREE.MeshStandardMaterial({ color: 0x7c2d12, roughness: 0.72, metalness: 0.24 });

  // 1) Insertion Forward Staging Canopy, Radio Mast & Glowing Road Flares (Korsak Blvd South)
  const stagingTent = new THREE.Group();
  stagingTent.position.set(-63.4, 0.16, 131.5);
  for (const [px, pz] of [[-1.1, -2.1], [1.1, -2.1], [-1.1, 2.1], [1.1, 2.1]]) {
    const leg = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.05, 2.6, 6), steelTrimMat);
    leg.position.set(px, 1.3, pz);
    stagingTent.add(leg);
  }
  const tentRoof = new THREE.Mesh(new THREE.BoxGeometry(2.5, 0.12, 4.6), canvasTentMat);
  tentRoof.position.set(0, 2.65, 0);
  tentRoof.rotation.z = -0.08;
  stagingTent.add(tentRoof);
  const radioMast = new THREE.Mesh(new THREE.CylinderGeometry(0.04, 0.07, 6.2, 6), steelTrimMat);
  radioMast.position.set(0.8, 3.1, -1.8);
  stagingTent.add(radioMast);
  const radioTip = new THREE.Mesh(new THREE.SphereGeometry(0.18, 8, 8), friendlyGreenGlowMat);
  radioTip.position.set(0.8, 6.3, -1.8);
  stagingTent.add(radioTip);
  group.add(stagingTent);

  // Road flares near insertion convoy & scorch marks beneath wrecked vehicles
  for (const [fx, fz] of [[-76.8, 121.5], [-67.2, 121.5], [-74.5, 117.2], [31.5, -24.5]]) {
    const flareBody = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.05, 0.32, 6), beaconRedMat);
    flareBody.rotation.z = Math.PI / 2;
    flareBody.position.set(fx, 0.07, fz);
    group.add(flareBody);
    const flareTip = new THREE.Mesh(new THREE.SphereGeometry(0.14, 8, 8), emberGlowMat);
    flareTip.position.set(fx + 0.18, 0.1, fz);
    group.add(flareTip);
  }
  const scorchGeom = new THREE.CircleGeometry(3.2, 14);
  for (const [sx, sz] of [[-76.5, 110], [-77.2, 95], [-58, 59], [-34, 58], [46, 58], [38.2, -30], [58, -74], [88, -66]]) {
    const scorch = new THREE.Mesh(scorchGeom, scorchMat);
    scorch.rotation.x = -Math.PI / 2;
    scorch.position.set(sx, 0.055, sz);
    group.add(scorch);
  }

  // 2) Corner Café Sidewalk Seating, Neon Fascia & Market Street Bus Shelter (all non-blocking)
  const cafeSign = new THREE.Mesh(new THREE.BoxGeometry(0.18, 0.65, 5.4), neonCafeMat);
  cafeSign.position.set(-81.9, 4.18, 93);
  group.add(cafeSign);
  for (const tz of [87.4, 98.4]) {
    const cafeTable = new THREE.Group();
    cafeTable.position.set(-80.4, 0.16, tz);
    const pedestal = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.24, 0.78, 8), steelTrimMat);
    pedestal.position.y = 0.39;
    cafeTable.add(pedestal);
    const tabletop = new THREE.Mesh(new THREE.CylinderGeometry(0.55, 0.55, 0.07, 12), plasterFacadeMat);
    tabletop.position.y = 0.8;
    cafeTable.add(tabletop);
    const umbrellaPole = new THREE.Mesh(new THREE.CylinderGeometry(0.035, 0.035, 2.35, 6), steelTrimMat);
    umbrellaPole.position.y = 1.2;
    cafeTable.add(umbrellaPole);
    const canopy = new THREE.Mesh(new THREE.ConeGeometry(1.15, 0.42, 8), awningRedMat);
    canopy.position.y = 2.42;
    cafeTable.add(canopy);
    group.add(cafeTable);
  }

  // Market Street Sidewalk Bus Stop Shelter (tucked flush on south curb, non-blocking)
  const busStop = new THREE.Group();
  busStop.position.set(-46.5, 0.16, 62.7);
  const stopBack = new THREE.Mesh(new THREE.BoxGeometry(4.4, 2.4, 0.12), glassDarkMat);
  stopBack.position.set(0, 1.25, 0.55);
  busStop.add(stopBack);
  const stopRoof = new THREE.Mesh(new THREE.BoxGeometry(4.8, 0.14, 1.5), steelTrimMat);
  stopRoof.position.set(0, 2.52, 0);
  busStop.add(stopRoof);
  const stopBench = new THREE.Mesh(new THREE.BoxGeometry(3.2, 0.12, 0.45), crateWoodMat);
  stopBench.position.set(0, 0.52, 0.22);
  busStop.add(stopBench);
  const stopAd = new THREE.Mesh(new THREE.BoxGeometry(0.16, 1.8, 1.05), neonCafeMat);
  stopAd.position.set(2.2, 1.25, 0.05);
  busStop.add(stopAd);
  group.add(busStop);

  // 3) Overhead Urban Utility Cables spanning streetlamps along Korsak Blvd, Market St & Station Rd
  const addPowerWire = (x1: number, z1: number, x2: number, z2: number, y = 7.35) => {
    const dx = x2 - x1;
    const dz = z2 - z1;
    const len = Math.hypot(dx, dz);
    const wire = new THREE.Mesh(new THREE.CylinderGeometry(0.03, 0.03, len, 5), cableMat);
    wire.position.set((x1 + x2) / 2, y, (z1 + z2) / 2);
    wire.rotation.z = Math.PI / 2;
    wire.rotation.y = -Math.atan2(dz, dx);
    group.add(wire);
  };
  for (const lz of [122, 104, 84, 68]) addPowerWire(-80.2, lz, -63.8, lz);
  for (const lx of [-50, -30, -10, 8]) addPowerWire(lx, 45.6, lx, 62.4);
  for (const lz of [14, -24, -44, -60]) addPowerWire(25.6, lz, 42.4, lz);
  for (const lx of [56, 76, 94]) addPowerWire(lx, -78.4, lx, -61.6);

  // 4) Instanced Urban Bollards along sidewalks & Civic Plaza Trees inside existing 4 planter boxes
  const bollardCoords: [number, number][] = [
    [-79.2, 128], [-79.2, 114], [-79.2, 100], [-79.2, 74],
    [-64.8, 128], [-64.8, 114], [-64.8, 74],
    [-56, 46.6], [-42, 46.6], [-24, 46.6], [-4, 46.6], [12, 46.6],
    [-56, 61.4], [-38, 61.4], [2, 61.4], [14, 61.4],
    [26.6, 20], [26.6, 6], [26.6, -24], [26.6, -48],
    [41.4, 20], [41.4, 6], [41.4, -24], [41.4, -48],
    [48, -77.4], [66, -77.4], [84, -77.4],
    [48, -62.6], [66, -62.6], [84, -62.6],
  ];
  const bollardMesh = new THREE.InstancedMesh(
    new THREE.CylinderGeometry(0.12, 0.14, 0.85, 8),
    steelTrimMat,
    bollardCoords.length,
  );
  const bollardDummy = new THREE.Object3D();
  bollardCoords.forEach(([bx, bz], i) => {
    bollardDummy.position.set(bx, 0.56, bz);
    bollardDummy.rotation.set(0, 0, 0);
    bollardDummy.scale.set(1, 1, 1);
    bollardDummy.updateMatrix();
    bollardMesh.setMatrixAt(i, bollardDummy.matrix);
  });
  bollardMesh.instanceMatrix.needsUpdate = true;
  bollardMesh.computeBoundingSphere();
  group.add(bollardMesh);

  // Urban Civic Plaza Trees emerging cleanly out of the 4 corner concrete planter beds
  const urbanTreeSpots: [number, number, number][] = [
    [20, 62, 1.1],
    [48, 62, 1.05],
    [20, 30, 1.15],
    [48, 30, 1.0],
    [-80.6, 114, 0.82],
    [-63.4, 108, 0.85],
    [18, 46, 0.92],
  ];
  const trunkMat = new THREE.MeshStandardMaterial({ color: 0x4a3a2d, roughness: 0.92 });
  const canopyMat = new THREE.MeshStandardMaterial({ color: 0x3b5836, roughness: 0.86 });
  const treeTrunks = new THREE.InstancedMesh(new THREE.CylinderGeometry(0.22, 0.3, 3.2, 7), trunkMat, urbanTreeSpots.length);
  const treeCrowns = new THREE.InstancedMesh(new THREE.DodecahedronGeometry(2.15, 1), canopyMat, urbanTreeSpots.length);
  const treeColor = new THREE.Color();
  urbanTreeSpots.forEach(([tx, tz, sc], idx) => {
    const baseY = idx < 4 ? 1.25 : 0.16;
    bollardDummy.position.set(tx, baseY + 1.5 * sc, tz);
    bollardDummy.rotation.set(0, idx * 1.1, 0);
    bollardDummy.scale.set(sc, sc, sc);
    bollardDummy.updateMatrix();
    treeTrunks.setMatrixAt(idx, bollardDummy.matrix);

    bollardDummy.position.set(tx, baseY + 3.6 * sc, tz);
    bollardDummy.scale.set(sc * 1.1, sc * 0.86, sc * 1.1);
    bollardDummy.updateMatrix();
    treeCrowns.setMatrixAt(idx, bollardDummy.matrix);
    treeColor.setHSL(0.28 + (idx % 3) * 0.025, 0.28, 0.24 + (idx % 2) * 0.04);
    treeCrowns.setColorAt(idx, treeColor);
  });
  treeTrunks.instanceMatrix.needsUpdate = true;
  treeCrowns.instanceMatrix.needsUpdate = true;
  if (treeCrowns.instanceColor) treeCrowns.instanceColor.needsUpdate = true;
  treeTrunks.computeBoundingSphere();
  treeCrowns.computeBoundingSphere();
  group.add(treeTrunks, treeCrowns);

  // Civic Plaza Memorial Stone Ring & Downed Recon Drone Wreckage (non-blocking storytelling)
  const plazaRing = new THREE.Mesh(
    new THREE.RingGeometry(4.2, 5.1, 24),
    cautionMat,
  );
  plazaRing.rotation.x = -Math.PI / 2;
  plazaRing.position.set(34, 0.06, 46);
  group.add(plazaRing);

  const downedDrone = new THREE.Group();
  downedDrone.position.set(20.5, 0.18, 41.5);
  downedDrone.rotation.set(0.22, 0.65, -0.35);
  const droneChassis = new THREE.Mesh(new THREE.BoxGeometry(1.4, 0.32, 1.1), wreckedHullMat);
  downedDrone.add(droneChassis);
  const droneSpark = new THREE.Mesh(new THREE.SphereGeometry(0.22, 8, 8), emberGlowMat);
  droneSpark.position.set(0.25, 0.18, 0.1);
  downedDrone.add(droneSpark);
  group.add(downedDrone);

  // 5) Station Rd Highway Gantry Signboard, Overhead Pipe Bridge & Warehouse Interior Details
  const highwaySign = new THREE.Group();
  highwaySign.position.set(34, 6.55, -6.15);
  const signPanel = new THREE.Mesh(new THREE.BoxGeometry(11.4, 2.2, 0.22), signGreenMat);
  highwaySign.add(signPanel);
  const signTrim = new THREE.Mesh(new THREE.BoxGeometry(11.6, 2.4, 0.12), steelTrimMat);
  signTrim.position.z = -0.1;
  highwaySign.add(signTrim);
  const signStripe = new THREE.Mesh(new THREE.BoxGeometry(9.2, 0.24, 0.26), lampGlowMat);
  signStripe.position.set(0, -0.58, 0.02);
  highwaySign.add(signStripe);
  group.add(highwaySign);

  // Overhead industrial pipe bridge spanning Station Road between Warehouse & Fuel Refinery
  for (const pz of [-34, -36.4]) {
    const pipeSpan = new THREE.Mesh(new THREE.CylinderGeometry(0.45, 0.45, 32, 10), tankMat);
    pipeSpan.rotation.z = Math.PI / 2;
    pipeSpan.position.set(38, 7.1, pz);
    group.add(pipeSpan);
  }
  const pipeTruss = new THREE.Mesh(new THREE.BoxGeometry(31, 0.35, 3.2), steelTrimMat);
  pipeTruss.position.set(38, 6.5, -35.2);
  group.add(pipeTruss);

  // Caution-striped loading bay aprons outside Freight Warehouse & Port Gate
  for (const lz of [-46, -32]) {
    const apron = new THREE.Mesh(new THREE.PlaneGeometry(3.2, 7.4), cautionMat);
    apron.rotation.x = -Math.PI / 2;
    apron.position.set(25.4, 0.055, lz);
    group.add(apron);
  }
  const portGateApron = new THREE.Mesh(new THREE.PlaneGeometry(3.0, 14.0), cautionMat);
  portGateApron.rotation.x = -Math.PI / 2;
  portGateApron.position.set(94, 0.055, -70);
  group.add(portGateApron);

  // Freight Warehouse interior ceiling sodium bay lamps, forklift prop & extra rooftop grapple link
  for (const [lx, lz] of [[4, -48], [14, -48], [4, -32], [14, -32]]) {
    const lampFixture = new THREE.Mesh(new THREE.BoxGeometry(2.6, 0.16, 0.7), lampGlowMat);
    lampFixture.position.set(lx, 7.75, lz);
    group.add(lampFixture);
  }
  const forklift = new THREE.Group();
  forklift.position.set(-4.5, 0, -27.2);
  forklift.rotation.y = 0.4;
  const flBody = new THREE.Mesh(new THREE.BoxGeometry(1.4, 1.05, 2.2), forkliftYellowMat);
  flBody.position.y = 0.72;
  forklift.add(flBody);
  const flCage = new THREE.Mesh(new THREE.BoxGeometry(1.3, 1.1, 1.3), steelTrimMat);
  flCage.position.set(0, 1.7, -0.2);
  forklift.add(flCage);
  const flMast = new THREE.Mesh(new THREE.BoxGeometry(0.9, 2.4, 0.18), truckDarkMat);
  flMast.position.set(0, 1.25, 1.2);
  forklift.add(flMast);
  group.add(forklift);
  addGrappleAnchor(14, 8.55, -24.5);

  // 6) Waterfront Port Landmark: Ship-to-Shore Gantry Crane, Moored Cargo Barge & LZ Approach Strobes
  const portCrane = new THREE.Group();
  portCrane.position.set(139.2, 0, -96);
  for (const [lx, lz] of [[-1.2, -9], [1.2, -9], [-1.2, 9], [1.2, 9]]) {
    const leg = new THREE.Mesh(new THREE.BoxGeometry(1.1, 19.5, 1.1), craneYellowMat);
    leg.position.set(lx, 9.75, lz);
    leg.castShadow = true;
    portCrane.add(leg);
  }
  const craneCross = new THREE.Mesh(new THREE.BoxGeometry(3.4, 1.6, 20.5), craneYellowMat);
  craneCross.position.set(0, 19.2, 0);
  portCrane.add(craneCross);
  const craneBoom = new THREE.Mesh(new THREE.BoxGeometry(36, 1.4, 3.2), craneYellowMat);
  craneBoom.position.set(10, 20.6, 0);
  portCrane.add(craneBoom);
  const craneCab = new THREE.Mesh(new THREE.BoxGeometry(3.2, 2.4, 2.8), bunkerDarkMat);
  craneCab.position.set(8, 18.0, 0);
  portCrane.add(craneCab);
  const craneBeacon = new THREE.Mesh(new THREE.SphereGeometry(0.45, 8, 8), beaconRedMat);
  craneBeacon.position.set(27, 21.6, 0);
  portCrane.add(craneBeacon);
  group.add(portCrane);

  // Moored Coastal Cargo Barge floating just beyond the East seawall
  const cargoShip = new THREE.Group();
  cargoShip.position.set(158, -0.1, -86);
  const hullLower = new THREE.Mesh(new THREE.BoxGeometry(13.5, 2.4, 46), shipRedMat);
  hullLower.position.y = 0.8;
  cargoShip.add(hullLower);
  const hullUpper = new THREE.Mesh(new THREE.BoxGeometry(14.0, 3.0, 48), shipHullMat);
  hullUpper.position.y = 3.2;
  cargoShip.add(hullUpper);
  const bridgeHouse = new THREE.Mesh(new THREE.BoxGeometry(11.5, 7.6, 10.5), concreteWallMat);
  bridgeHouse.position.set(0, 8.2, -16);
  cargoShip.add(bridgeHouse);
  const bridgeGlow = new THREE.Mesh(new THREE.BoxGeometry(9.6, 1.3, 0.3), neonCafeMat);
  bridgeGlow.position.set(0, 10.6, -10.6);
  cargoShip.add(bridgeGlow);
  const deckStack1 = new THREE.Mesh(new THREE.BoxGeometry(9.6, 3.2, 11.5), containerRustMat);
  deckStack1.position.set(0, 6.2, 2);
  cargoShip.add(deckStack1);
  const deckStack2 = new THREE.Mesh(new THREE.BoxGeometry(9.6, 3.2, 11.5), containerNavyMat);
  deckStack2.position.set(0, 6.2, 15);
  cargoShip.add(deckStack2);
  const shipMast = new THREE.Mesh(new THREE.CylinderGeometry(0.18, 0.26, 7.5, 8), steelTrimMat);
  shipMast.position.set(0, 15.6, -16);
  cargoShip.add(shipMast);
  const shipBeacon = new THREE.Mesh(new THREE.SphereGeometry(0.42, 8, 8), beaconRedMat);
  shipBeacon.position.set(0, 19.5, -16);
  cargoShip.add(shipBeacon);
  group.add(cargoShip);

  // Waterfront Helipad Corner Approach Strobe Posts
  for (const [sx, sz] of [[104.5, -84.5], [123.5, -84.5], [104.5, -103.5], [123.5, -103.5]]) {
    const post = new THREE.Mesh(new THREE.CylinderGeometry(0.1, 0.14, 0.75, 6), steelTrimMat);
    post.position.set(sx, 0.38, sz);
    group.add(post);
    const strobe = new THREE.Mesh(new THREE.SphereGeometry(0.16, 8, 8), friendlyGreenGlowMat);
    strobe.position.set(sx, 0.82, sz);
    group.add(strobe);
  }

  // =========================================================================
  // 5C. HIGH-FIDELITY URBAN NAVIGATION LANDMARKS (RADIO TOWER, STATUE & RUINS)
  // =========================================================================
  // 1) Korsak Central Broadcast Radio Tower crowning Central Civic Tower (-10, 19, 15 -> 59.5m skyline apex)
  const centralRadioTower = createBroadcastRadioTower({
    height: 34,
    baseWidth: 5.0,
    topWidth: 1.2,
    guyWireSpread: 8.5,
  });
  centralRadioTower.position.set(-10, 19, 15);
  group.add(centralRadioTower);

  // 2) Heroic Civic Memorial Statue anchoring Civic Memorial Plaza south-center axis (34, 0, 63.2)
  const civicStatue = createCivicMemorialStatue(concreteWallMat, plasterFacadeMat);
  civicStatue.group.position.set(34, 0, 63.2);
  civicStatue.group.rotation.y = Math.PI; // Faces North toward Plaza Defense Relay & Station Rd
  group.add(civicStatue.group);
  const statueSpan = civicStatue.baseHalfExtent * 2;
  addBox(34, 1.65, 63.2, statueSpan, 3.3, statueSpan, new THREE.MeshBasicMaterial({ visible: false }), {
    castShadow: false,
    receiveShadow: false,
    grappleable: false,
    mapKind: 'cover',
  }).visible = false;

  // 3) War-Torn Collapsed Korsak Clock-Tower & Ruined Arched Colonnade framing Market St Junction
  // Flush against Municipal Bank's south wall (z = 44), facing +Z straight down Korsak Boulevard
  const clockTowerRuins = createUrbanRuinsLandmark({
    masonryMat: concreteWallMat,
    trimMat: plasterFacadeMat,
    brickMat: brickFacadeMat,
    steelMat: steelTrimMat,
    emberMat: emberGlowMat,
  });
  clockTowerRuins.position.set(-73, 0, 44.5);
  group.add(clockTowerRuins);
  addBox(-73, 7.0, 44.3, 14.4, 14.0, 2.5, new THREE.MeshBasicMaterial({ visible: false }), {
    castShadow: false,
    receiveShadow: false,
    grappleable: false,
    mapKind: 'wall',
  }).visible = false;

  // 4) Secondary Ruined Triumphal Arcade Remnant framing the Civic Plaza -> Station Rd transition
  const stationRuins = createUrbanRuinsLandmark({
    masonryMat: concreteWallMat,
    trimMat: plasterFacadeMat,
    brickMat: brickFacadeMat,
    steelMat: steelTrimMat,
    emberMat: emberGlowMat,
  });
  stationRuins.scale.setScalar(0.72);
  stationRuins.position.set(17.8, 0, 14.0);
  stationRuins.rotation.y = Math.PI / 2; // Faces East onto Station Road apron
  group.add(stationRuins);
  addBox(17.6, 5.2, 14.0, 2.1, 10.4, 10.4, new THREE.MeshBasicMaterial({ visible: false }), {
    castShadow: false,
    receiveShadow: false,
    grappleable: false,
    mapKind: 'wall',
  }).visible = false;

  // =========================================================================
  // 6. ENEMY SPAWNS — 34 TOTAL (20 Urban Mercenaries, 8 Combat Drones, 6 Turrets)
  // =========================================================================
  const enemySpawns: EnemySpawnDef[] = [
    // --- SECTOR 1: Korsak Blvd, Corner Café, Back-Alley & Market Junction (10) ---
    {
      id: 's1-merc-1',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-73.5, 0, 100),
      patrolPoints: [new THREE.Vector3(-76, 0, 102), new THREE.Vector3(-68, 0, 98)],
    },
    {
      id: 's1-merc-2',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-68.5, 0, 88),
      patrolPoints: [new THREE.Vector3(-67, 0, 90), new THREE.Vector3(-74, 0, 86)],
    },
    {
      id: 's1-merc-3',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-87.5, 0, 92),
      patrolPoints: [new THREE.Vector3(-87, 0, 96), new THREE.Vector3(-87, 0, 88)],
    },
    {
      id: 's1-merc-4',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-45.0, 0, 80),
      patrolPoints: [new THREE.Vector3(-45, 0, 85), new THREE.Vector3(-45, 0, 68)],
    },
    {
      id: 's1-shield-1',
      type: 'shield_guard',
      sector: 1,
      position: new THREE.Vector3(-72.0, 0, 61),
      patrolPoints: [new THREE.Vector3(-76, 0, 61), new THREE.Vector3(-68, 0, 61)],
    },
    {
      id: 's1-merc-6',
      type: 'mercenary',
      sector: 1,
      position: new THREE.Vector3(-54.0, 0, 54),
      patrolPoints: [new THREE.Vector3(-58, 0, 52), new THREE.Vector3(-48, 0, 55)],
    },
    {
      id: 's1-drone-1',
      type: 'drone',
      sector: 1,
      position: new THREE.Vector3(-72, 0, 82),
      patrolPoints: [new THREE.Vector3(-75, 0, 92), new THREE.Vector3(-72, 0, 70)],
    },
    {
      id: 's1-drone-2',
      type: 'drone',
      sector: 1,
      position: new THREE.Vector3(-58, 0, 54),
      patrolPoints: [new THREE.Vector3(-72, 0, 54), new THREE.Vector3(-46, 0, 54)],
    },
    {
      id: 's1-turret-1',
      type: 'turret',
      sector: 1,
      position: new THREE.Vector3(-78.0, 0, 72),
      yaw: 0.35,
    },
    {
      id: 's1-turret-2',
      type: 'turret',
      sector: 1,
      position: new THREE.Vector3(-64.5, 0, 51),
      yaw: 0.15,
    },

    // --- SECTOR 2: Market Street, Auto-Shop Garage & Central Civic Plaza (10) ---
    {
      id: 's2-merc-1',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(-32, 0, 54),
      patrolPoints: [new THREE.Vector3(-38, 0, 52), new THREE.Vector3(-24, 0, 55)],
    },
    {
      id: 's2-sniper-1',
      type: 'elite_sniper',
      sector: 2,
      position: new THREE.Vector3(-14, 4.65, 67.5),
      patrolPoints: [new THREE.Vector3(-19, 4.65, 67.5), new THREE.Vector3(-9, 4.65, 67.5)],
    },
    {
      id: 's2-merc-3',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(-2, 0, 56),
      patrolPoints: [new THREE.Vector3(-8, 0, 56), new THREE.Vector3(8, 0, 54)],
    },
    {
      id: 's2-merc-4',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(-10, 0, 29),
      patrolPoints: [new THREE.Vector3(-18, 0, 29), new THREE.Vector3(6, 0, 29)],
    },
    {
      id: 's2-shield-1',
      type: 'shield_guard',
      sector: 2,
      position: new THREE.Vector3(24, 0, 52),
      patrolPoints: [new THREE.Vector3(20, 0, 54), new THREE.Vector3(28, 0, 42)],
    },
    {
      id: 's2-merc-6',
      type: 'mercenary',
      sector: 2,
      position: new THREE.Vector3(44, 0, 44),
      patrolPoints: [new THREE.Vector3(46, 0, 52), new THREE.Vector3(42, 0, 36)],
    },
    {
      id: 's2-drone-1',
      type: 'drone',
      sector: 2,
      position: new THREE.Vector3(-16, 0, 54),
      patrolPoints: [new THREE.Vector3(-34, 0, 54), new THREE.Vector3(6, 0, 54)],
    },
    {
      id: 's2-drone-2',
      type: 'drone',
      sector: 2,
      position: new THREE.Vector3(34, 0, 56),
      patrolPoints: [new THREE.Vector3(22, 0, 56), new THREE.Vector3(46, 0, 54)],
    },
    {
      id: 's2-drone-3',
      type: 'drone',
      sector: 2,
      position: new THREE.Vector3(34, 0, 34),
      patrolPoints: [new THREE.Vector3(26, 0, 34), new THREE.Vector3(44, 0, 34)],
    },
    {
      id: 's2-turret-1',
      type: 'turret',
      sector: 2,
      position: new THREE.Vector3(34, 0, 35.5),
      yaw: 0,
    },

    // --- SECTOR 3: Station Rd Overpass, Freight Warehouse, Fuel Yard & Harbor Drive (14) ---
    {
      id: 's3-sniper-1',
      type: 'elite_sniper',
      sector: 3,
      position: new THREE.Vector3(34, 4.65, -12),
      patrolPoints: [new THREE.Vector3(26, 4.65, -12), new THREE.Vector3(42, 4.65, -12)],
    },
    {
      id: 's3-merc-2',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(32, 0, -28),
      patrolPoints: [new THREE.Vector3(28, 0, -24), new THREE.Vector3(37, 0, -34)],
    },
    {
      id: 's3-merc-3',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(14, 0, -40),
      patrolPoints: [new THREE.Vector3(16, 0, -48), new THREE.Vector3(16, 0, -34)],
    },
    {
      id: 's3-sniper-2',
      type: 'elite_sniper',
      sector: 3,
      position: new THREE.Vector3(-5.5, 4.45, -40),
      patrolPoints: [new THREE.Vector3(-5.5, 4.45, -49), new THREE.Vector3(-5.5, 4.45, -34)],
    },
    {
      id: 's3-merc-5',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(58, 0, -42),
      patrolPoints: [new THREE.Vector3(56, 0, -32), new THREE.Vector3(58, 0, -44)],
    },
    {
      id: 's3-shield-1',
      type: 'shield_guard',
      sector: 3,
      position: new THREE.Vector3(34, 0, -64),
      patrolPoints: [new THREE.Vector3(30, 0, -64), new THREE.Vector3(39, 0, -64)],
    },
    {
      id: 's3-merc-7',
      type: 'mercenary',
      sector: 3,
      position: new THREE.Vector3(60, 0, -70),
      patrolPoints: [new THREE.Vector3(54, 0, -70), new THREE.Vector3(68, 0, -72)],
    },
    {
      id: 's3-shield-2',
      type: 'shield_guard',
      sector: 3,
      position: new THREE.Vector3(84, 0, -70),
      patrolPoints: [new THREE.Vector3(80, 0, -72), new THREE.Vector3(90, 0, -72)],
    },
    {
      id: 's3-drone-1',
      type: 'drone',
      sector: 3,
      position: new THREE.Vector3(34, 0, -38),
      patrolPoints: [new THREE.Vector3(34, 0, -26), new THREE.Vector3(34, 0, -54)],
    },
    {
      id: 's3-drone-2',
      type: 'drone',
      sector: 3,
      position: new THREE.Vector3(60, 0, -40),
      patrolPoints: [new THREE.Vector3(54, 0, -28), new THREE.Vector3(60, 0, -44)],
    },
    {
      id: 's3-drone-3',
      type: 'drone',
      sector: 3,
      position: new THREE.Vector3(72, 0, -70),
      patrolPoints: [new THREE.Vector3(52, 0, -70), new THREE.Vector3(86, 0, -70)],
    },
    {
      id: 's3-turret-1',
      type: 'turret',
      sector: 3,
      position: new THREE.Vector3(24.5, 4.65, -9.5),
      yaw: 0.25,
    },
    {
      id: 's3-turret-2',
      type: 'turret',
      sector: 3,
      position: new THREE.Vector3(41.5, 0, -72),
      yaw: -0.6,
    },
    {
      id: 's3-turret-3',
      type: 'turret',
      sector: 3,
      position: new THREE.Vector3(95, 0, -74),
      yaw: -Math.PI / 2,
    },
  ];

  // =========================================================================
  // 7. FIELD PICKUPS (Rewarding Urban Exploration across Streets, Alleys & Interiors)
  // =========================================================================
  const pickupSpawns: PickupSpawnDef[] = [
    // District 1 — Korsak Blvd & Corner Café
    { id: 'pk-ammo-d1a', type: 'ammo', position: new THREE.Vector3(-76, 0, 120) },
    { id: 'pk-health-cafe', type: 'health', position: new THREE.Vector3(-92, 0, 92) },
    { id: 'pk-ammo-cafe', type: 'ammo', position: new THREE.Vector3(-92, 0, 97) },
    { id: 'pk-health-alley1', type: 'health', position: new THREE.Vector3(-45, 0, 94) },
    { id: 'pk-jetpack', type: 'jetpack', position: new THREE.Vector3(-68, 0, 56) },
    { id: 'pk-mp7', type: 'mp7', position: new THREE.Vector3(-58, 0, 51) },

    // District 2 — Market Street, Auto-Shop & Civic Plaza
    { id: 'pk-ammo-d2a', type: 'ammo', position: new THREE.Vector3(-38, 0, 59) },
    { id: 'pk-m870', type: 'm870', position: new THREE.Vector3(-14, 0, 72) }, // Inside Auto-Shop Garage!
    { id: 'pk-health-garage', type: 'health', position: new THREE.Vector3(-18, 4.65, 67) }, // Auto-Shop 2nd Floor!
    { id: 'pk-ammo-alley2', type: 'ammo', position: new THREE.Vector3(-16, 0, 29) },
    { id: 'pk-health-plaza', type: 'health', position: new THREE.Vector3(21, 0, 56) },
    { id: 'pk-ammo-plaza', type: 'ammo', position: new THREE.Vector3(46, 0, 50) },

    // District 3 — Station Road, Overpass, Freight Warehouse & Harbor Drive
    { id: 'pk-m32', type: 'm32', position: new THREE.Vector3(34, 4.65, -12) }, // On Highway Overpass!
    { id: 'pk-ammo-overpass', type: 'ammo', position: new THREE.Vector3(29, 4.65, -12) },
    { id: 'pk-health-overpass', type: 'health', position: new THREE.Vector3(39, 4.65, -12) },
    { id: 'pk-m24', type: 'm24', position: new THREE.Vector3(-5.5, 4.45, -46) }, // Warehouse Mezzanine Sniper!
    { id: 'pk-health-wh', type: 'health', position: new THREE.Vector3(4, 0, -48) },
    { id: 'pk-ammo-wh', type: 'ammo', position: new THREE.Vector3(16, 0, -32) },
    { id: 'pk-health-fuel', type: 'health', position: new THREE.Vector3(56, 0, -38) },
    { id: 'pk-ammo-fuel', type: 'ammo', position: new THREE.Vector3(60, 0, -28) },
    { id: 'pk-health-harbor', type: 'health', position: new THREE.Vector3(48, 0, -74) },
    { id: 'pk-ammo-harbor', type: 'ammo', position: new THREE.Vector3(74, 0, -65) },
  ];

  const checkpoints: CheckpointDef[] = [
    {
      index: 0,
      sectorName: 'District 1 · Korsak Boulevard',
      spawnPos: new THREE.Vector3(-72, 0, 126),
      spawnYaw: 0, // Facing North up Korsak Blvd
    },
    {
      index: 1,
      sectorName: 'District 2 · Market Street',
      spawnPos: new THREE.Vector3(-48, 0, 54),
      spawnYaw: -Math.PI / 2, // Facing East down Market Street!
    },
    {
      index: 2,
      sectorName: 'District 3 · Station Road',
      spawnPos: new THREE.Vector3(34, 0, 20),
      spawnYaw: 0, // Facing North up Station Road toward Overpass!
    },
  ];

  const tacticalMarkers: TacticalMapMarker[] = [
    { id: 'm-insert', label: 'INSERTION · KORSAK BLVD', x: -72, z: 126, kind: 'insert' },
    { id: 'm-jct', label: 'OBJ 1 · JUNCTION (TURN E)', x: -72, z: 54, kind: 'objective' },
    { id: 'm-shop', label: 'AUTO-SHOP (M870)', x: -14, z: 54, kind: 'supply' },
    { id: 'm-relay', label: 'OBJ 2 · PLAZA RELAY (TURN N)', x: 34, z: 46, kind: 'objective' },
    { id: 'm-overpass', label: 'OVERPASS (M32)', x: 34, z: -12, kind: 'supply' },
    { id: 'm-harbor', label: 'OBJ 3 · HARBOR TURN (TURN E)', x: 34, z: -70, kind: 'objective' },
    { id: 'm-lz', label: 'OBJ 4 · WATERFRONT LZ', x: 114, z: -94, kind: 'extract' },
  ];

  const callouts: MapCalloutZone[] = [
    {
      id: 'l1-insert',
      name: 'Korsak South Staging',
      minX: -84,
      maxX: -60,
      minZ: 108,
      maxZ: 140,
      centerX: -72,
      centerZ: 124,
      tacticalTip: 'Advance behind convoy wrecks or peel West into the Corner Café.',
      threatLevel: 'low',
    },
    {
      id: 'l1-cafe',
      name: 'Corner Café & Old Town',
      minX: -102,
      maxX: -40,
      minZ: 64,
      maxZ: 108,
      centerX: -72,
      centerZ: 88,
      tacticalTip: 'Use the Café roof or shatter the East alley barricade to flank.',
      threatLevel: 'medium',
    },
    {
      id: 'l1-junction',
      name: 'Clock-Tower Junction',
      minX: -84,
      maxX: -40,
      minZ: 42,
      maxZ: 64,
      centerX: -66,
      centerZ: 54,
      tacticalTip: 'Push toward the ruined Clock-Tower facade; Shield Guard & turrets anchor the East turn.',
      threatLevel: 'high',
    },
    {
      id: 'l1-autoshop',
      name: 'Broadcast Tower Strip',
      minX: -40,
      maxX: 16,
      minZ: 24,
      maxZ: 82,
      centerX: -14,
      centerZ: 54,
      tacticalTip: 'Orient off the red-and-white Broadcast Tower; North alley bypasses Market St fire.',
      threatLevel: 'medium',
    },
    {
      id: 'l1-plaza',
      name: 'Civic Memorial Plaza',
      minX: 16,
      maxX: 56,
      minZ: 24,
      maxZ: 70,
      centerX: 35,
      centerZ: 47,
      tacticalTip: 'Use the Memorial Statue plinth and corner planters for cover while shattering the Relay.',
      threatLevel: 'high',
    },
    {
      id: 'l1-station',
      name: 'Overpass & Freight Yard',
      minX: -14,
      maxX: 86,
      minZ: -63,
      maxZ: 24,
      centerX: 34,
      centerZ: -28,
      tacticalTip: 'Seize the Overpass M32 or Warehouse M24 to dominate Station Rd.',
      threatLevel: 'high',
    },
    {
      id: 'l1-port',
      name: 'Harbor Drive & Port LZ',
      minX: 24,
      maxX: 144,
      minZ: -124,
      maxZ: -60,
      centerX: 102,
      centerZ: -86,
      tacticalTip: 'Break through the Port Gantry Shield Guard to reach the Helipad.',
      threatLevel: 'high',
    },
  ];

  return {
    missionId: 'mission_01',
    missionCode: 'MISSION 01',
    missionTitle: 'Operation Iron Corridor',
    missionLocation: 'Korsak City Waterfront District · 06:40 Local',
    missionNarrative:
      'Hostile Urban Mercenary squads backed by quad-rotor Combat Drones and automated sentry turrets have locked down downtown Korsak City. Fight North up Korsak Boulevard using the corner café and back-alleys to breach the Market Street Junction, swing East through the Auto-Shop district into Civic Plaza to destroy the Defense Relay, push North up Station Road past the Overpass and Freight Warehouse, then turn East down Harbor Drive to secure extraction at the Waterfront Helipad.',
    difficultyLabel: 'STANDARD',
    theme: 'urban',
    initialTimeOfDay: 17.25,
    relayMaxHp: 420,
    enemyConfig: {
      hpMult: 1.0,
      damageMult: 1.0,
      detectRangeMult: 1.0,
      reactionDelay: 0.55,
      fireCooldownMult: 1.0,
      burstCount: 3,
      spreadMult: 1.0,
      squadAlertRadius: 12,
      flankSpeedMult: 1.0,
    },
    objectivesMeta: {
      checkpoint: {
        title: 'Breach Market Junction',
        detail: 'Fight North up Korsak Blvd & clear Checkpoint',
        sectorTag: 'DISTRICT 1',
      },
      relay: {
        title: 'Destroy Plaza Relay',
        detail: 'Turn East down Market St into Civic Plaza',
        sectorTag: 'DISTRICT 2',
      },
      depot: {
        title: 'Clear Industrial Quarter',
        detail: 'Push North up Station Rd & East down Harbor Dr',
        sectorTag: 'DISTRICT 3',
      },
      extract: {
        title: 'Reach Waterfront LZ',
        detail: 'Hold the Coastal Port Helipad for extraction',
        sectorTag: 'DISTRICT 4',
      },
    },
    routeSummary: '475m Urban Route · 3 Intersections · 2 Checkpoints',
    forceProfile: {
      infantryTitle: '13 Mercs · 4 Shield Guards · 3 Snipers',
      infantrySub: 'Ballistic breachers & laser overwatch',
      airTitle: '8 Combat Drones',
      airSub: 'Quad-rotor street patrols',
      fortTitle: '6 Sentry Turrets',
      fortSub: 'Junction, overpass & port guns',
    },
    flyoverWaypoints: [
      [-72, 22, 128],
      [-72, 20, 56],
      [-14, 19, 54],
      [34, 21, 46],
      [34, 21, -14],
      [34, 20, -70],
      [98, 22, -78],
      [114, 24, -94],
    ],
    getSectorName: (pos: THREE.Vector3) => {
      if (pos.x < -42 && pos.z > 38) return 'District 1 · Korsak Boulevard';
      if (pos.z > 20 && pos.x >= -42) return 'District 2 · Market St & Civic Plaza';
      if (pos.x >= 88 && pos.z <= -54) return 'District 4 · Waterfront Port LZ';
      return 'District 3 · Station Rd & Harbor Dr';
    },
    radioLines: {
      intro:
        'Boots on Korsak Boulevard. Use the corner café and side alleys to flank Mercenary squads and breach the Market Street Junction!',
      introToastSub: 'Breach Market Street Junction',
      checkpointCleared:
        'Market Junction clear! Swing East down Market Street into Civic Plaza and shatter their Defense Relay.',
      checkpointToastSub: 'Junction breached · Turn East down Market Street',
      relayDestroyed:
        'Plaza Defense Relay down! Turn North up Station Road, assault the Overpass & Freight Warehouse, then turn East down Harbor Drive.',
      relayToastSub: 'Plaza Relay destroyed · Checkpoint 2 Saved',
      depotClearedToastTitle: 'Industrial Quarter Cleared',
      depotNeedRelaySub: 'Destroy Civic Plaza Relay to unlock LZ',
      extractActive:
        'Industrial Quarter clear! Extraction chopper inbound over the harbor — sprint to the Waterfront Helipad LZ!',
      extractToastSub: 'Push East down Harbor Drive to the Waterfront Helipad',
      uavActive:
        'Orbital UAV on station — full Korsak City thermal sweep synced to your tactical radar!',
      victorySub: 'Operation Iron Corridor secured. Extraction successful.',
    },
    waypointFallback: {
      s1: new THREE.Vector3(-72, 1.5, 54),
      s1Label: 'JUNCTION',
      relayLabel: 'PLAZA RELAY',
      s3: new THREE.Vector3(34, 1.5, -70),
      s3Label: 'HARBOR TURN',
      extractLabel: 'PORT LZ',
    },
    enemyNames: {
      mercenary: 'Urban Mercenary',
      drone: 'Combat Drone',
      turret: 'Sentry Turret',
      shield_guard: 'Shield Guard',
      elite_sniper: 'Elite Sniper',
      relay: 'Defense Relay Core',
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
    extractionRadius: 5.5,
    extractionRig,
    bounds,
    minimapLayout: {
      bounds,
      rects: minimapRects,
      ramps: minimapRamps,
      tacticalMarkers,
      callouts,
      alliedSpawn: { x: -72, z: 126, label: 'ALLIED INSERTION' },
      hostileSpawn: { x: 114, z: -94, label: 'HOSTILE PORT GARRISON' },
    },
  };
}
