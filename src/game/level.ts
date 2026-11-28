import * as THREE from 'three';
import type { ArenaTextures } from './textures';
import type { EnemyType, PickupType } from './types';

export interface SolidBox {
  minX: number;
  maxX: number;
  minY: number;
  maxY: number;
  minZ: number;
  maxZ: number;
}

export interface WalkableRamp {
  minX: number;
  maxX: number;
  minZ: number;
  maxZ: number;
  axis: 'x' | 'z';
  startCoord: number;
  endCoord: number;
  startY: number;
  endY: number;
}

export interface EnemySpawnDef {
  id: string;
  type: EnemyType;
  position: THREE.Vector3;
  yaw: number;
  patrolPoints?: THREE.Vector3[];
}

export interface PickupSpawnDef {
  id: string;
  type: PickupType;
  position: THREE.Vector3;
}

export interface ArenaData {
  group: THREE.Group;
  colliders: SolidBox[];
  ramps: WalkableRamp[];
  raycastMeshes: THREE.Mesh[];
  playerSpawn: { position: THREE.Vector3; yaw: number };
  enemySpawns: EnemySpawnDef[];
  pickupSpawns: PickupSpawnDef[];
  bounds: { minX: number; maxX: number; minZ: number; maxZ: number };
}

export function buildArenaLevel(textures: ArenaTextures): ArenaData {
  const group = new THREE.Group();
  const colliders: SolidBox[] = [];
  const ramps: WalkableRamp[] = [];
  const raycastMeshes: THREE.Mesh[] = [];

  // Materials matching Unity FPS Microgame palette
  const floorLightMat = new THREE.MeshStandardMaterial({
    map: textures.floorLight,
    roughness: 0.72,
    metalness: 0.08,
  });
  const floorDarkMat = new THREE.MeshStandardMaterial({
    map: textures.floorDark,
    roughness: 0.66,
    metalness: 0.16,
  });
  const wallLightMat = new THREE.MeshStandardMaterial({
    map: textures.wallLight,
    roughness: 0.62,
    metalness: 0.12,
  });
  const wallDarkMat = new THREE.MeshStandardMaterial({
    map: textures.wallDark,
    roughness: 0.48,
    metalness: 0.3,
  });
  const rampBlueMat = new THREE.MeshStandardMaterial({
    map: textures.rampBlue,
    roughness: 0.45,
    metalness: 0.25,
  });
  const trimCyanMat = new THREE.MeshStandardMaterial({
    color: 0x38bdf8,
    emissive: 0x0ea5e9,
    emissiveIntensity: 1.25,
    roughness: 0.25,
    metalness: 0.4,
  });
  const signOrangeMat = new THREE.MeshStandardMaterial({
    color: 0xf97316,
    emissive: 0xea580c,
    emissiveIntensity: 1.1,
    roughness: 0.3,
    metalness: 0.2,
  });
  const signGreenMat = new THREE.MeshStandardMaterial({
    color: 0x22c55e,
    emissive: 0x16a34a,
    emissiveIntensity: 1.1,
    roughness: 0.3,
    metalness: 0.2,
  });

  function addBox(
    cx: number,
    cy: number,
    cz: number,
    w: number,
    h: number,
    d: number,
    material: THREE.MeshStandardMaterial,
    collide = true,
    tileScale = 4,
  ): THREE.Mesh {
    // Clone texture repeat when large surfaces need clean tiling
    let mat = material;
    if (material.map && (w > tileScale * 1.5 || d > tileScale * 1.5 || h > tileScale * 1.5)) {
      const clonedTex = material.map.clone();
      clonedTex.needsUpdate = true;
      clonedTex.repeat.set(Math.max(1, Math.round(Math.max(w, d) / tileScale)), Math.max(1, Math.round(Math.max(h, d) / tileScale)));
      mat = material.clone();
      mat.map = clonedTex;
    }

    const mesh = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat);
    mesh.position.set(cx, cy, cz);
    mesh.castShadow = h > 0.6;
    mesh.receiveShadow = true;
    group.add(mesh);

    if (collide) {
      colliders.push({
        minX: cx - w / 2,
        maxX: cx + w / 2,
        minY: cy - h / 2,
        maxY: cy + h / 2,
        minZ: cz - d / 2,
        maxZ: cz + d / 2,
      });
      raycastMeshes.push(mesh);
    }
    return mesh;
  }

  function addRamp(
    minX: number,
    maxX: number,
    minZ: number,
    maxZ: number,
    axis: 'x' | 'z',
    startCoord: number,
    endCoord: number,
    startY: number,
    endY: number,
  ): void {
    const width = maxX - minX;
    const depth = maxZ - minZ;
    const rise = Math.abs(endY - startY);
    const run = Math.abs(endCoord - startCoord);

    // Build solid triangular prism ramp using ExtrudeGeometry
    const shape = new THREE.Shape();
    shape.moveTo(0, 0);
    shape.lineTo(run, 0);
    shape.lineTo(run, rise);
    shape.closePath();

    const extrudeDepth = axis === 'z' ? width : depth;
    const geom = new THREE.ExtrudeGeometry(shape, {
      depth: extrudeDepth,
      bevelEnabled: false,
    });

    const mesh = new THREE.Mesh(geom, rampBlueMat);
    mesh.castShadow = true;
    mesh.receiveShadow = true;

    const baseY = Math.min(startY, endY);
    if (axis === 'z') {
      // Shape X runs along Z, extrude depth along X
      if (endCoord > startCoord) {
        // Rises toward +Z
        mesh.rotation.y = -Math.PI / 2;
        mesh.position.set(maxX, baseY, startCoord);
      } else {
        // Rises toward -Z
        mesh.rotation.y = Math.PI / 2;
        mesh.position.set(minX, baseY, startCoord);
      }
    } else {
      // Axis 'x'
      if (endCoord > startCoord) {
        // Rises toward +X
        mesh.position.set(startCoord, baseY, minZ);
      } else {
        // Rises toward -X
        mesh.rotation.y = Math.PI;
        mesh.position.set(startCoord, baseY, maxZ);
      }
    }

    group.add(mesh);
    raycastMeshes.push(mesh);

    ramps.push({
      minX,
      maxX,
      minZ,
      maxZ,
      axis,
      startCoord,
      endCoord,
      startY,
      endY,
    });
  }

  // =========================================================================
  // 1. BASE TERRAIN / MAIN COURTYARD FLOOR (64m x 64m arena)
  // =========================================================================
  // Main lower courtyard deck at y = 0
  addBox(0, -0.5, 0, 64, 1, 64, floorLightMat, true, 4);

  // Dark slate inset tactical lanes across the central courtyard
  addBox(0, 0.02, 0, 14, 0.04, 48, floorDarkMat, false, 4);
  addBox(0, 0.02, 4, 48, 0.04, 10, floorDarkMat, false, 4);

  // =========================================================================
  // 2. SECTION 1: OBSERVATORY (South Spawn Deck, z = +18 to +30, y = 3.0m)
  // =========================================================================
  addBox(0, 1.5, 24, 24, 3.0, 12, floorDarkMat, true, 4);
  // Wide twin blue ramps descending from Observatory into Entryway
  addRamp(-10, -4, 10, 18, 'z', 10, 18, 0, 3.0);
  addRamp(4, 10, 10, 18, 'z', 10, 18, 0, 3.0);

  // Low chest-high tactical overlook parapet in center of Observatory
  addBox(0, 3.65, 18.4, 7.6, 1.3, 0.8, wallLightMat, true, 4);
  // Glowing cyan sign rail on parapet
  addBox(0, 4.35, 18.4, 6.8, 0.12, 0.9, trimCyanMat, false);

  // Side walls framing the Observatory spawn room
  addBox(-12.5, 4.0, 24, 1.2, 8.0, 13, wallLightMat, true, 4);
  addBox(12.5, 4.0, 24, 1.2, 8.0, 13, wallLightMat, true, 4);
  addBox(0, 4.0, 30.5, 26, 8.0, 1.2, wallDarkMat, true, 4);

  // Overhead Observatory arch beam
  addBox(0, 7.4, 18.5, 25, 1.2, 1.6, wallDarkMat, true, 4);

  // =========================================================================
  // 3. SECTION 2: CENTRAL COURTYARD & TACTICAL COVER (z = -12 to +14)
  // =========================================================================
  // Central raised Altar / Jetpack Display Platform (height 1.2m with steps)
  addBox(0, 0.6, 2, 7.0, 1.2, 7.0, floorDarkMat, true, 3);
  addRamp(-2, 2, 5.5, 8.2, 'z', 8.2, 5.5, 0, 1.2);
  addRamp(-2, 2, -4.2, -1.5, 'z', -4.2, -1.5, 0, 1.2);

  // Four angular cover bunkers around courtyard for FPS firefights
  addBox(-11, 1.35, 6, 4.5, 2.7, 1.4, wallLightMat, true, 3);
  addBox(-12.6, 1.35, 3.2, 1.4, 2.7, 4.5, wallLightMat, true, 3);

  addBox(11, 1.35, 6, 4.5, 2.7, 1.4, wallLightMat, true, 3);
  addBox(12.6, 1.35, 3.2, 1.4, 2.7, 4.5, wallLightMat, true, 3);

  addBox(-10, 1.2, -7, 5.5, 2.4, 1.5, wallDarkMat, true, 3);
  addBox(10, 1.2, -7, 5.5, 2.4, 1.5, wallDarkMat, true, 3);

  // Tall architectural pillars with orange & green holographic sign bands
  const pillarCoords = [
    [-16, -2],
    [16, -2],
    [-16, -14],
    [16, -14],
  ];
  for (const [px, pz] of pillarCoords) {
    addBox(px, 4.5, pz, 2.4, 9.0, 2.4, wallLightMat, true, 4);
    addBox(px, 6.4, pz, 2.6, 0.35, 2.6, px < 0 ? signGreenMat : signOrangeMat, false);
  }

  // =========================================================================
  // 4. SECTION 3: NORTH BALCONY & EAST/WEST CATWALKS (y = 4.0m)
  // =========================================================================
  // North Fortress Balcony (z = -28 to -17, height = 4.0m)
  addBox(0, 2.0, -22.5, 34, 4.0, 11, floorDarkMat, true, 4);
  // Central wide blue ramp ascending to North Balcony
  addRamp(-3.5, 3.5, -17, -8, 'z', -8, -17, 0, 4.0);

  // Balcony chest-high cover shields
  addBox(-10, 4.7, -17.4, 6.5, 1.4, 0.8, wallLightMat, true, 3);
  addBox(10, 4.7, -17.4, 6.5, 1.4, 0.8, wallLightMat, true, 3);
  addBox(0, 5.4, -27.2, 12, 2.8, 1.2, wallDarkMat, true, 4);

  // West Elevated Catwalk (x = -26 to -20, z = -22 to +14, y = 4.0m)
  addBox(-23, 2.0, -4, 6.0, 4.0, 36, floorDarkMat, true, 4);
  // Ramp up to West Catwalk from South-West
  addRamp(-26, -20, 14, 23, 'z', 23, 14, 0, 4.0);
  // Catwalk railing cover blocks
  addBox(-20.3, 4.6, -10, 0.6, 1.2, 8, wallLightMat, true, 3);
  addBox(-20.3, 4.6, 4, 0.6, 1.2, 8, wallLightMat, true, 3);

  // East Elevated Catwalk & Shotgun Sanctuary (x = +20 to +26, z = -22 to +14, y = 4.0m)
  addBox(23, 2.0, -4, 6.0, 4.0, 36, floorDarkMat, true, 4);
  addRamp(20, 26, 14, 23, 'z', 23, 14, 0, 4.0);
  addBox(20.3, 4.6, -10, 0.6, 1.2, 8, wallLightMat, true, 3);
  addBox(20.3, 4.6, 4, 0.6, 1.2, 8, wallLightMat, true, 3);

  // High Jetpack-Accessible Sniper/Launcher Tower Deck (y = 7.5m on North-Center)
  addBox(0, 7.25, -24.5, 10, 0.5, 6.5, floorLightMat, true, 3);
  addBox(-4.6, 5.6, -24.5, 0.8, 3.2, 0.8, wallDarkMat, true, 3);
  addBox(4.6, 5.6, -24.5, 0.8, 3.2, 0.8, wallDarkMat, true, 3);
  addBox(0, 7.8, -21.4, 8, 0.6, 0.5, trimCyanMat, false);

  // =========================================================================
  // 5. PERIMETER ARENA WALLS + DISTANT ARCHITECTURAL SKYLINE (NO FLOATING VOID)
  // =========================================================================
  // Perimeter containment walls with varied stepped heights
  addBox(0, 5.0, -32.5, 66, 10, 1.5, wallLightMat, true, 5);
  addBox(0, 5.0, 32.5, 66, 10, 1.5, wallLightMat, true, 5);
  addBox(-32.5, 5.0, 0, 1.5, 10, 66, wallLightMat, true, 5);
  addBox(32.5, 5.0, 0, 1.5, 10, 66, wallLightMat, true, 5);

  // Glowing horizontal architectural beacon stripe along perimeter
  addBox(0, 8.2, -31.6, 62, 0.28, 0.2, trimCyanMat, false);
  addBox(-31.6, 8.2, 0, 0.2, 0.28, 62, signGreenMat, false);
  addBox(31.6, 8.2, 0, 0.2, 0.28, 62, signOrangeMat, false);

  // Extended exterior ground plane + distant architectural monoliths beyond the walls
  const exteriorFloor = new THREE.Mesh(
    new THREE.PlaneGeometry(360, 360),
    new THREE.MeshStandardMaterial({ color: 0x94a3b8, roughness: 0.9, metalness: 0.05 }),
  );
  exteriorFloor.rotation.x = -Math.PI / 2;
  exteriorFloor.position.y = -1.2;
  group.add(exteriorFloor);

  const skylineMat = new THREE.MeshStandardMaterial({
    color: 0xcbd5e1,
    roughness: 0.78,
    metalness: 0.1,
  });
  const skylineTowers: [number, number, number, number, number][] = [
    [-62, -55, 18, 36, 18],
    [-25, -72, 24, 48, 20],
    [28, -68, 20, 42, 18],
    [66, -48, 22, 34, 22],
    [-70, 12, 18, 30, 26],
    [72, 8, 20, 38, 24],
    [-55, 65, 24, 32, 20],
    [52, 68, 22, 40, 22],
  ];
  for (const [tx, tz, tw, th, td] of skylineTowers) {
    const tower = new THREE.Mesh(new THREE.BoxGeometry(tw, th, td), skylineMat);
    tower.position.set(tx, th / 2 - 1.2, tz);
    group.add(tower);
  }

  // =========================================================================
  // 6. SPAWN POINTS: PLAYER, 8 ENEMIES (5 HOVERBOTS + 3 TURRETS), PICKUPS
  // =========================================================================
  const enemySpawns: EnemySpawnDef[] = [
    // Patrol HoverBot 1 — Courtyard West
    {
      id: 'hoverbot-1',
      type: 'hoverbot',
      position: new THREE.Vector3(-9, 0, 2),
      yaw: 0.4,
      patrolPoints: [
        new THREE.Vector3(-12, 0, 8),
        new THREE.Vector3(-12, 0, -4),
        new THREE.Vector3(-5, 0, -5),
      ],
    },
    // Patrol HoverBot 2 — Courtyard East
    {
      id: 'hoverbot-2',
      type: 'hoverbot',
      position: new THREE.Vector3(9, 0, -2),
      yaw: -0.4,
      patrolPoints: [
        new THREE.Vector3(12, 0, 8),
        new THREE.Vector3(12, 0, -6),
        new THREE.Vector3(5, 0, -8),
      ],
    },
    // Patrol HoverBot 3 — North Courtyard Guard
    {
      id: 'hoverbot-3',
      type: 'hoverbot',
      position: new THREE.Vector3(0, 0, -11),
      yaw: 0,
      patrolPoints: [
        new THREE.Vector3(-8, 0, -12),
        new THREE.Vector3(8, 0, -12),
      ],
    },
    // Patrol HoverBot 4 — West Catwalk Scout
    {
      id: 'hoverbot-4',
      type: 'hoverbot',
      position: new THREE.Vector3(-23, 4.0, -4),
      yaw: Math.PI / 2,
      patrolPoints: [
        new THREE.Vector3(-23, 4.0, 9),
        new THREE.Vector3(-23, 4.0, -15),
      ],
    },
    // Patrol HoverBot 5 — North Balcony Commander
    {
      id: 'hoverbot-5',
      type: 'hoverbot',
      position: new THREE.Vector3(5, 4.0, -22),
      yaw: 0,
      patrolPoints: [
        new THREE.Vector3(-9, 4.0, -22),
        new THREE.Vector3(9, 4.0, -22),
      ],
    },
    // Stationary Turret 1 — North Balcony Left Flank
    {
      id: 'turret-1',
      type: 'turret',
      position: new THREE.Vector3(-13.5, 4.0, -19.5),
      yaw: 0.25,
    },
    // Stationary Turret 2 — North Balcony Right Flank
    {
      id: 'turret-2',
      type: 'turret',
      position: new THREE.Vector3(13.5, 4.0, -19.5),
      yaw: -0.25,
    },
    // Stationary Turret 3 — East Catwalk Overlook
    {
      id: 'turret-3',
      type: 'turret',
      position: new THREE.Vector3(23, 4.0, 0),
      yaw: -Math.PI / 2,
    },
  ];

  const pickupSpawns: PickupSpawnDef[] = [
    // Jetpack prominently placed on the central altar platform right ahead of spawn!
    { id: 'pickup-jetpack', type: 'jetpack', position: new THREE.Vector3(0, 1.2, 2) },
    // Shotgun on West Catwalk
    { id: 'pickup-shotgun', type: 'shotgun', position: new THREE.Vector3(-23, 4.0, 10) },
    // Disc Launcher on East Catwalk / High Deck
    { id: 'pickup-launcher', type: 'launcher', position: new THREE.Vector3(23, 4.0, -12) },
    // Health Kits distributed around arena
    { id: 'pickup-health-1', type: 'health', position: new THREE.Vector3(-15, 0, 12) },
    { id: 'pickup-health-2', type: 'health', position: new THREE.Vector3(15, 0, 12) },
    { id: 'pickup-health-3', type: 'health', position: new THREE.Vector3(0, 4.0, -22.5) },
    { id: 'pickup-health-4', type: 'health', position: new THREE.Vector3(0, 7.5, -24.5) },
  ];

  return {
    group,
    colliders,
    ramps,
    raycastMeshes,
    playerSpawn: {
      position: new THREE.Vector3(0, 3.0, 24.5),
      yaw: 0, // Looking toward -Z (into the courtyard!)
    },
    enemySpawns,
    pickupSpawns,
    bounds: { minX: -31, maxX: 31, minZ: -31, maxZ: 31 },
  };
}
