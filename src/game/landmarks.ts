import * as THREE from 'three';

export interface BroadcastTowerOptions {
  height?: number;
  baseWidth?: number;
  topWidth?: number;
  primaryColor?: number;
  secondaryColor?: number;
  includeGuyWires?: boolean;
  guyWireSpread?: number;
}

/**
 * High-fidelity tapered red-and-white lattice communications broadcast tower
 * with cross-bracing, elevated maintenance platform, parabolic microwave dishes,
 * tensioned guy wires, lightning spires, and apex aviation obstruction beacon.
 * Bottom-center pivoted at y = 0.
 */
export function createBroadcastRadioTower(options: BroadcastTowerOptions = {}): THREE.Group {
  const height = options.height ?? 34;
  const baseHalf = (options.baseWidth ?? 4.8) / 2;
  const topHalf = (options.topWidth ?? 1.1) / 2;
  const tiers = 6;
  const tierH = height / tiers;

  const group = new THREE.Group();

  const redSteelMat = new THREE.MeshStandardMaterial({
    color: options.primaryColor ?? 0xb91c1c,
    roughness: 0.46,
    metalness: 0.54,
  });
  const whiteSteelMat = new THREE.MeshStandardMaterial({
    color: options.secondaryColor ?? 0xe2e8f0,
    roughness: 0.48,
    metalness: 0.48,
  });
  const darkSteelMat = new THREE.MeshStandardMaterial({
    color: 0x334155,
    roughness: 0.42,
    metalness: 0.72,
  });
  const dishMat = new THREE.MeshStandardMaterial({
    color: 0xdbeafe,
    roughness: 0.36,
    metalness: 0.32,
    side: THREE.DoubleSide,
  });
  const beaconMat = new THREE.MeshStandardMaterial({
    color: 0xff3b3b,
    emissive: 0xef4444,
    emissiveIntensity: 2.8,
    roughness: 0.18,
  });
  const statusGlowMat = new THREE.MeshStandardMaterial({
    color: 0xfde047,
    emissive: 0xf59e0b,
    emissiveIntensity: 1.8,
    roughness: 0.25,
  });
  const guyWireMat = new THREE.MeshStandardMaterial({
    color: 0x1e293b,
    roughness: 0.7,
    metalness: 0.6,
  });

  // 1) Reinforced concrete & steel base plinth + transmitter equipment cabinet
  const plinth = new THREE.Mesh(
    new THREE.BoxGeometry(baseHalf * 2.45, 0.9, baseHalf * 2.45),
    darkSteelMat,
  );
  plinth.position.y = 0.45;
  plinth.castShadow = true;
  plinth.receiveShadow = true;
  group.add(plinth);

  const txCabinet = new THREE.Mesh(new THREE.BoxGeometry(1.8, 1.9, 1.4), whiteSteelMat);
  txCabinet.position.set(0, 1.85, 0);
  group.add(txCabinet);

  const txIndicator = new THREE.Mesh(new THREE.BoxGeometry(0.9, 0.24, 1.44), statusGlowMat);
  txIndicator.position.set(0, 2.35, 0);
  group.add(txIndicator);

  // Helper to place a cylindrical strut between two 3D points
  const addStrut = (
    p1: THREE.Vector3,
    p2: THREE.Vector3,
    radius: number,
    mat: THREE.Material,
    radialSegs = 6,
  ) => {
    const dir = new THREE.Vector3().subVectors(p2, p1);
    const len = dir.length();
    if (len < 0.01) return;
    const mesh = new THREE.Mesh(
      new THREE.CylinderGeometry(radius, radius, len, radialSegs),
      mat,
    );
    mesh.position.copy(p1).add(p2).multiplyScalar(0.5);
    mesh.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), dir.normalize());
    group.add(mesh);
  };

  const cornersForY = (y: number): THREE.Vector3[] => {
    const t = Math.max(0, Math.min(1, y / height));
    const h = THREE.MathUtils.lerp(baseHalf, topHalf, t);
    return [
      new THREE.Vector3(-h, y, -h),
      new THREE.Vector3(h, y, -h),
      new THREE.Vector3(h, y, h),
      new THREE.Vector3(-h, y, h),
    ];
  };

  // 2) Tapered 4-corner lattice frame with alternating red/white paint tiers & X-bracing
  for (let i = 0; i < tiers; i++) {
    const y0 = 0.9 + i * ((height - 0.9) / tiers);
    const y1 = 0.9 + (i + 1) * ((height - 0.9) / tiers);
    const tierMat = i % 2 === 0 ? redSteelMat : whiteSteelMat;
    const c0 = cornersForY(y0);
    const c1 = cornersForY(y1);
    const legR = THREE.MathUtils.lerp(0.18, 0.09, i / tiers);
    const braceR = THREE.MathUtils.lerp(0.085, 0.05, i / tiers);

    for (let k = 0; k < 4; k++) {
      const next = (k + 1) % 4;
      // Vertical canted corner leg
      addStrut(c0[k], c1[k], legR, tierMat, 6);
      // Horizontal perimeter ring at tier top
      addStrut(c1[k], c1[next], braceR * 1.15, tierMat, 5);
      // Diagonal X-braces on outer face
      addStrut(c0[k], c1[next], braceR, tierMat, 5);
      addStrut(c0[next], c1[k], braceR, tierMat, 5);
    }
  }

  // 3) Mid-height octagonal maintenance deck with safety railing (at ~58% height)
  const deckY = height * 0.58;
  const deckRadius = THREE.MathUtils.lerp(baseHalf, topHalf, 0.58) * 1.85;
  const deckFloor = new THREE.Mesh(
    new THREE.CylinderGeometry(deckRadius, deckRadius * 0.95, 0.34, 8),
    darkSteelMat,
  );
  deckFloor.position.y = deckY;
  group.add(deckFloor);

  const deckRail = new THREE.Mesh(
    new THREE.TorusGeometry(deckRadius * 0.94, 0.07, 6, 8),
    whiteSteelMat,
  );
  deckRail.rotation.x = Math.PI / 2;
  deckRail.position.y = deckY + 1.05;
  group.add(deckRail);

  for (let p = 0; p < 8; p++) {
    const ang = (p / 8) * Math.PI * 2;
    const post = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.05, 1.05, 5), darkSteelMat);
    post.position.set(
      Math.cos(ang) * deckRadius * 0.94,
      deckY + 0.55,
      Math.sin(ang) * deckRadius * 0.94,
    );
    group.add(post);
  }

  // 4) Three Parabolic Microwave Relay Dishes (LatheGeometry curved dishes + feedhorns)
  const dishPoints: THREE.Vector2[] = [
    new THREE.Vector2(0.01, 0),
    new THREE.Vector2(0.42, 0.08),
    new THREE.Vector2(0.86, 0.28),
    new THREE.Vector2(1.22, 0.58),
  ];
  const dishGeom = new THREE.LatheGeometry(dishPoints, 14);
  const dishConfigs: { y: number; yaw: number; scale: number }[] = [
    { y: deckY + 1.2, yaw: 0.45, scale: 1.05 },
    { y: deckY + 2.4, yaw: 2.55, scale: 0.92 },
    { y: height * 0.82, yaw: -1.35, scale: 0.85 },
  ];
  for (const cfg of dishConfigs) {
    const dishRig = new THREE.Group();
    const mountR = THREE.MathUtils.lerp(baseHalf, topHalf, cfg.y / height) + 0.55;
    dishRig.position.set(Math.cos(cfg.yaw) * mountR, cfg.y, Math.sin(cfg.yaw) * mountR);
    dishRig.rotation.y = -cfg.yaw + Math.PI / 2;

    const dish = new THREE.Mesh(dishGeom, dishMat);
    dish.rotation.x = Math.PI / 2;
    dish.scale.setScalar(cfg.scale);
    dishRig.add(dish);

    const rim = new THREE.Mesh(
      new THREE.TorusGeometry(1.2 * cfg.scale, 0.06, 6, 14),
      redSteelMat,
    );
    rim.position.z = 0.56 * cfg.scale;
    dishRig.add(rim);

    const feedhorn = new THREE.Mesh(
      new THREE.CylinderGeometry(0.06, 0.14, 0.95 * cfg.scale, 8),
      darkSteelMat,
    );
    feedhorn.rotation.x = Math.PI / 2;
    feedhorn.position.z = 0.48 * cfg.scale;
    dishRig.add(feedhorn);
    group.add(dishRig);
  }

  // 5) Upper antenna spire, cross-dipoles & crimson aviation warning beacon
  const topCap = new THREE.Mesh(
    new THREE.BoxGeometry(topHalf * 2.5, 0.36, topHalf * 2.5),
    darkSteelMat,
  );
  topCap.position.y = height;
  group.add(topCap);

  const spireH = 6.2;
  const spire = new THREE.Mesh(
    new THREE.CylinderGeometry(0.06, 0.18, spireH, 8),
    whiteSteelMat,
  );
  spire.position.y = height + spireH / 2;
  group.add(spire);

  // Horizontal broadcast dipole arrays near summit
  for (const dy of [1.8, 3.3, 4.6]) {
    const dipoleA = new THREE.Mesh(new THREE.BoxGeometry(2.6 - dy * 0.25, 0.09, 0.09), redSteelMat);
    dipoleA.position.y = height + dy;
    group.add(dipoleA);
    const dipoleB = new THREE.Mesh(new THREE.BoxGeometry(0.09, 0.09, 2.6 - dy * 0.25), redSteelMat);
    dipoleB.position.y = height + dy;
    group.add(dipoleB);
  }

  const apexBeacon = new THREE.Mesh(new THREE.SphereGeometry(0.46, 10, 10), beaconMat);
  apexBeacon.position.y = height + spireH + 0.35;
  group.add(apexBeacon);

  const midBeacon = new THREE.Mesh(new THREE.SphereGeometry(0.28, 8, 8), beaconMat);
  midBeacon.position.set(0, deckY + 1.4, deckRadius * 0.94);
  group.add(midBeacon);

  // 6) Tensioned rooftop guy wires anchoring upper frame to 4 corner bollards
  if (options.includeGuyWires !== false) {
    const spread = options.guyWireSpread ?? baseHalf * 3.1;
    const upperCorners = cornersForY(height * 0.84);
    const anchorOffsets: [number, number][] = [
      [-spread, -spread],
      [spread, -spread],
      [spread, spread],
      [-spread, spread],
    ];
    for (let k = 0; k < 4; k++) {
      const [ax, az] = anchorOffsets[k];
      const anchorPos = new THREE.Vector3(ax, 0.35, az);
      addStrut(upperCorners[k], anchorPos, 0.035, guyWireMat, 4);
      const bollard = new THREE.Mesh(new THREE.CylinderGeometry(0.18, 0.24, 0.7, 6), darkSteelMat);
      bollard.position.set(ax, 0.35, az);
      group.add(bollard);
    }
  }

  // Keep reference to tierH used for maintainability
  void tierH;
  return group;
}

export interface CivicStatueResult {
  group: THREE.Group;
  baseHalfExtent: number;
}

/**
 * High-fidelity Heroic Civic Memorial Statue & Stepped Granite Monument.
 * Combines stepped octagonal stonework, engraved bronze plaques, oxidized verdigris
 * bronze figure with beveled cloak, kite shield, raised torch spire, and corner uplights.
 * Bottom-center pivoted at y = 0.
 */
export function createCivicMemorialStatue(
  stoneMat: THREE.Material,
  plazaTrimMat?: THREE.Material,
): CivicStatueResult {
  const group = new THREE.Group();

  const graniteMat = plazaTrimMat ?? new THREE.MeshStandardMaterial({
    color: 0x646b73,
    roughness: 0.86,
    metalness: 0.08,
  });
  const patinaBronzeMat = new THREE.MeshStandardMaterial({
    color: 0x456b5e,
    roughness: 0.36,
    metalness: 0.78,
  });
  const gildedBronzeMat = new THREE.MeshStandardMaterial({
    color: 0xb68b4c,
    roughness: 0.24,
    metalness: 0.86,
  });
  const uplightMat = new THREE.MeshStandardMaterial({
    color: 0xfef3c7,
    emissive: 0xf59e0b,
    emissiveIntensity: 2.2,
    roughness: 0.18,
  });
  const darkIronMat = new THREE.MeshStandardMaterial({
    color: 0x262c34,
    roughness: 0.55,
    metalness: 0.65,
  });

  // 1) Three-tier stepped granite base & octagonal memorial column plinth
  const step1 = new THREE.Mesh(new THREE.CylinderGeometry(2.55, 2.75, 0.42, 8), graniteMat);
  step1.position.y = 0.21;
  step1.castShadow = true;
  step1.receiveShadow = true;
  group.add(step1);

  const step2 = new THREE.Mesh(new THREE.CylinderGeometry(2.05, 2.2, 0.45, 8), stoneMat);
  step2.position.y = 0.64;
  step2.castShadow = true;
  step2.receiveShadow = true;
  group.add(step2);

  const plinthBody = new THREE.Mesh(new THREE.BoxGeometry(2.45, 2.1, 2.45), graniteMat);
  plinthBody.position.y = 1.9;
  plinthBody.castShadow = true;
  plinthBody.receiveShadow = true;
  group.add(plinthBody);

  // Fluted corner pilasters on the pedestal
  for (const [px, pz] of [[-1.18, -1.18], [1.18, -1.18], [-1.18, 1.18], [1.18, 1.18]]) {
    const pilaster = new THREE.Mesh(new THREE.CylinderGeometry(0.18, 0.22, 2.15, 8), stoneMat);
    pilaster.position.set(px, 1.9, pz);
    group.add(pilaster);
  }

  // Engraved gilded-bronze plaques on all 4 cardinal faces
  for (let i = 0; i < 4; i++) {
    const ang = (i * Math.PI) / 2;
    const plaque = new THREE.Mesh(new THREE.BoxGeometry(1.45, 0.92, 0.08), gildedBronzeMat);
    plaque.position.set(Math.sin(ang) * 1.24, 1.95, Math.cos(ang) * 1.24);
    plaque.rotation.y = ang;
    group.add(plaque);
  }

  // Cantilevered cornice cap beneath statue feet
  const cornice = new THREE.Mesh(new THREE.BoxGeometry(2.95, 0.36, 2.95), stoneMat);
  cornice.position.y = 3.12;
  cornice.castShadow = true;
  group.add(cornice);

  const bronzeBase = new THREE.Mesh(new THREE.CylinderGeometry(1.05, 1.22, 0.28, 12), patinaBronzeMat);
  bronzeBase.position.y = 3.44;
  group.add(bronzeBase);

  // 2) Sculpted Heroic Vanguard Guardian Figure (y = 3.58 .. 8.85m)
  const figure = new THREE.Group();
  figure.position.y = 3.58;

  // Armored boots & heroic wide stance legs
  for (const [lx, lz, rx] of [[-0.36, 0.14, 0.08], [0.36, -0.1, -0.06]]) {
    const leg = new THREE.Mesh(new THREE.CylinderGeometry(0.2, 0.24, 1.65, 9), patinaBronzeMat);
    leg.position.set(lx, 0.82, lz);
    leg.rotation.x = rx;
    leg.castShadow = true;
    figure.add(leg);
  }

  // Sculpted cuirass torso & belt
  const torso = new THREE.Mesh(new THREE.CylinderGeometry(0.62, 0.44, 1.55, 10), patinaBronzeMat);
  torso.position.set(0, 2.32, 0);
  torso.castShadow = true;
  figure.add(torso);

  const sash = new THREE.Mesh(new THREE.TorusGeometry(0.5, 0.1, 6, 12), gildedBronzeMat);
  sash.rotation.x = Math.PI / 2;
  sash.position.set(0, 1.62, 0);
  figure.add(sash);

  // Sculpted shoulder pauldrons
  for (const sx of [-0.72, 0.72]) {
    const pauldron = new THREE.Mesh(new THREE.SphereGeometry(0.32, 10, 8), gildedBronzeMat);
    pauldron.scale.set(1.1, 0.78, 1.15);
    pauldron.position.set(sx, 2.95, 0);
    figure.add(pauldron);
  }

  // Sweeping beveled bronze cloak (ExtrudeGeometry) billowing behind the statue
  const cloakShape = new THREE.Shape();
  cloakShape.moveTo(-0.78, 3.0);
  cloakShape.lineTo(0.78, 3.0);
  cloakShape.lineTo(1.18, 0.35);
  cloakShape.lineTo(0.35, 0.1);
  cloakShape.lineTo(-0.42, 0.28);
  cloakShape.lineTo(-1.12, 0.15);
  cloakShape.closePath();
  const cloakGeom = new THREE.ExtrudeGeometry(cloakShape, {
    depth: 0.16,
    bevelEnabled: true,
    bevelThickness: 0.06,
    bevelSize: 0.05,
    bevelSegments: 2,
  });
  const cloak = new THREE.Mesh(cloakGeom, patinaBronzeMat);
  cloak.position.set(0, 0.08, -0.52);
  cloak.rotation.x = 0.16;
  cloak.castShadow = true;
  figure.add(cloak);

  // Crested guardian helm & head
  const head = new THREE.Mesh(new THREE.SphereGeometry(0.36, 10, 10), patinaBronzeMat);
  head.position.set(0, 3.45, 0.04);
  figure.add(head);

  const crest = new THREE.Mesh(new THREE.BoxGeometry(0.14, 0.56, 0.68), gildedBronzeMat);
  crest.position.set(0, 3.84, -0.04);
  figure.add(crest);

  // Left arm resting on grounded ceremonial kite shield
  const leftArm = new THREE.Mesh(new THREE.CylinderGeometry(0.14, 0.16, 1.35, 8), patinaBronzeMat);
  leftArm.position.set(-0.78, 2.25, 0.16);
  leftArm.rotation.z = 0.2;
  figure.add(leftArm);

  const shieldShape = new THREE.Shape();
  shieldShape.moveTo(0, 0);
  shieldShape.lineTo(0.56, 0.85);
  shieldShape.lineTo(0.52, 1.75);
  shieldShape.lineTo(-0.52, 1.75);
  shieldShape.lineTo(-0.56, 0.85);
  shieldShape.closePath();
  const shieldGeom = new THREE.ExtrudeGeometry(shieldShape, {
    depth: 0.12,
    bevelEnabled: true,
    bevelThickness: 0.04,
    bevelSize: 0.04,
    bevelSegments: 2,
  });
  const shield = new THREE.Mesh(shieldGeom, patinaBronzeMat);
  shield.position.set(-0.92, 0.15, 0.25);
  shield.rotation.y = 0.32;
  shield.castShadow = true;
  figure.add(shield);

  const shieldEmblem = new THREE.Mesh(new THREE.OctahedronGeometry(0.24, 0), gildedBronzeMat);
  shieldEmblem.scale.set(0.9, 1.4, 0.35);
  shieldEmblem.position.set(-0.88, 1.15, 0.42);
  shieldEmblem.rotation.y = 0.32;
  figure.add(shieldEmblem);

  // Right arm raised aloft holding a gilded laurel/sunburst standard beacon
  const rightArm = new THREE.Mesh(new THREE.CylinderGeometry(0.13, 0.16, 1.45, 8), patinaBronzeMat);
  rightArm.position.set(0.86, 3.42, 0.22);
  rightArm.rotation.z = -0.35;
  rightArm.rotation.x = -0.24;
  figure.add(rightArm);

  const staff = new THREE.Mesh(new THREE.CylinderGeometry(0.065, 0.075, 4.6, 8), gildedBronzeMat);
  staff.position.set(1.08, 3.0, 0.34);
  figure.add(staff);

  const laurelRing = new THREE.Mesh(new THREE.TorusGeometry(0.46, 0.08, 8, 14), gildedBronzeMat);
  laurelRing.position.set(1.08, 5.25, 0.34);
  figure.add(laurelRing);

  const torchFlame = new THREE.Mesh(new THREE.OctahedronGeometry(0.28, 0), uplightMat);
  torchFlame.scale.set(0.9, 1.45, 0.9);
  torchFlame.position.set(1.08, 5.25, 0.34);
  figure.add(torchFlame);

  group.add(figure);

  // 3) Four architectural ground uplight fixtures framing the monument
  for (const [ux, uz] of [[-2.05, -2.05], [2.05, -2.05], [-2.05, 2.05], [2.05, 2.05]]) {
    const housing = new THREE.Mesh(new THREE.CylinderGeometry(0.22, 0.26, 0.2, 8), darkIronMat);
    housing.position.set(ux, 0.1, uz);
    group.add(housing);
    const lens = new THREE.Mesh(new THREE.CylinderGeometry(0.15, 0.15, 0.06, 8), uplightMat);
    lens.position.set(ux, 0.21, uz);
    group.add(lens);
  }

  return { group, baseHalfExtent: 1.85 };
}

export interface UrbanRuinsOptions {
  masonryMat: THREE.Material;
  trimMat: THREE.Material;
  brickMat: THREE.Material;
  steelMat: THREE.Material;
  emberMat: THREE.Material;
}

/**
 * Large-scale War-Torn Neoclassical Clock-Tower & Ruined Arched Colonnade.
 * Features broken Romanesque arches, jagged masonry rupture silhouette, exposed rebar,
 * shattered brass clock face frozen at 06:40, fallen column drums, and smoldering rubble.
 * Bottom-center pivoted at y = 0; faces +Z (rotate group as needed).
 */
export function createUrbanRuinsLandmark(opts: UrbanRuinsOptions): THREE.Group {
  const group = new THREE.Group();
  const { masonryMat, trimMat, brickMat, steelMat, emberMat } = opts;

  const brassMat = new THREE.MeshStandardMaterial({
    color: 0xb48a4e,
    roughness: 0.34,
    metalness: 0.82,
  });
  const clockFaceMat = new THREE.MeshStandardMaterial({
    color: 0xe7e2d5,
    roughness: 0.72,
    metalness: 0.08,
  });
  const charredMat = new THREE.MeshStandardMaterial({
    color: 0x262422,
    roughness: 0.94,
    metalness: 0.12,
  });
  const beaconAmberMat = new THREE.MeshStandardMaterial({
    color: 0xfbbf24,
    emissive: 0xf59e0b,
    emissiveIntensity: 2.3,
    roughness: 0.2,
  });

  // 1) Central Partially Collapsed Clock-Tower Shaft (w = 6.2, d = 3.2, broken h = 14.5m)
  const leftShaft = new THREE.Mesh(new THREE.BoxGeometry(1.7, 13.8, 3.0), masonryMat);
  leftShaft.position.set(-2.25, 6.9, 0);
  leftShaft.castShadow = true;
  leftShaft.receiveShadow = true;
  group.add(leftShaft);

  const rightShaft = new THREE.Mesh(new THREE.BoxGeometry(1.7, 11.4, 3.0), masonryMat);
  rightShaft.position.set(2.25, 5.7, 0);
  rightShaft.castShadow = true;
  rightShaft.receiveShadow = true;
  group.add(rightShaft);

  // Upper header bridging the shattered central clock-tower opening
  const towerUpper = new THREE.Mesh(new THREE.BoxGeometry(6.4, 4.4, 3.1), brickMat);
  towerUpper.position.set(0, 10.6, 0);
  towerUpper.castShadow = true;
  group.add(towerUpper);

  // Jagged stepped parapet rupture at the top of the tower
  const jaggedBlocks: [number, number, number, number, number][] = [
    [-2.4, 14.1, 1.5, 1.3, 2.8],
    [-1.1, 13.5, 1.4, 1.5, 2.6],
    [0.5, 13.1, 1.6, 0.9, 2.5],
    [2.1, 12.1, 1.5, 1.2, 2.6],
  ];
  for (const [jx, jy, jw, jh, jd] of jaggedBlocks) {
    const chunk = new THREE.Mesh(new THREE.BoxGeometry(jw, jh, jd), masonryMat);
    chunk.position.set(jx, jy, 0);
    chunk.rotation.z = (jx * 0.04) % 0.14;
    group.add(chunk);
  }

  // Ornamental cornice molding below the clock chamber
  const cornice = new THREE.Mesh(new THREE.BoxGeometry(7.0, 0.55, 3.55), trimMat);
  cornice.position.set(0, 8.35, 0);
  group.add(cornice);

  // 2) Shattered Brass & Marble Clock Face frozen at 06:40 (Korsak City op start!)
  const clockFrame = new THREE.Mesh(new THREE.TorusGeometry(1.48, 0.18, 8, 20), brassMat);
  clockFrame.position.set(0, 10.7, 1.6);
  group.add(clockFrame);

  const clockDisc = new THREE.Mesh(
    new THREE.CircleGeometry(1.42, 20, 0, Math.PI * 1.62), // Chipped missing lower-right wedge!
    clockFaceMat,
  );
  clockDisc.position.set(0, 10.7, 1.58);
  clockDisc.rotation.z = 0.35;
  group.add(clockDisc);

  // Clock hands frozen at ~06:40
  const hourHand = new THREE.Mesh(new THREE.BoxGeometry(0.14, 0.85, 0.08), charredMat);
  hourHand.position.set(-0.08, 10.32, 1.66);
  hourHand.rotation.z = 0.18;
  group.add(hourHand);

  const minuteHand = new THREE.Mesh(new THREE.BoxGeometry(0.1, 1.18, 0.08), charredMat);
  minuteHand.position.set(-0.42, 10.48, 1.68);
  minuteHand.rotation.z = 1.08;
  group.add(minuteHand);

  // 3) Flanking Ruined Arched Colonnade Wings (West & East wings extending to x = ±8.2)
  for (const side of [-1, 1]) {
    // Outer fluted masonry column & ruined entablature
    const outerCol = new THREE.Mesh(
      new THREE.CylinderGeometry(0.56, 0.64, side < 0 ? 7.6 : 6.1, 10),
      trimMat,
    );
    outerCol.position.set(side * 6.8, (side < 0 ? 7.6 : 6.1) / 2, 0.2);
    outerCol.castShadow = true;
    group.add(outerCol);

    const midCol = new THREE.Mesh(new THREE.CylinderGeometry(0.54, 0.62, 7.6, 10), trimMat);
    midCol.position.set(side * 4.4, 3.8, 0.2);
    midCol.castShadow = true;
    group.add(midCol);

    // Broken stone archway spanning between central shaft and wing columns
    const archCurve = new THREE.TorusGeometry(1.18, 0.36, 6, 12, Math.PI);
    const arch = new THREE.Mesh(archCurve, masonryMat);
    arch.position.set(side * 3.3, 6.2, 0.18);
    group.add(arch);

    // Tilted collapsed beam & jagged wing wall remnant
    const wingWall = new THREE.Mesh(
      new THREE.BoxGeometry(4.4, side < 0 ? 2.1 : 1.5, 2.2),
      brickMat,
    );
    wingWall.position.set(side * 5.6, side < 0 ? 7.8 : 6.6, 0);
    wingWall.rotation.z = side * -0.11;
    group.add(wingWall);
  }

  // 4) Exposed Steel I-Beams & Bent Rebar jutting out of the collapsed breach
  for (const [bx, by, rotZ, rotY] of [
    [-1.4, 13.4, 0.38, 0.2],
    [0.6, 12.8, -0.52, -0.3],
    [2.6, 11.5, -0.68, 0.15],
    [-4.8, 8.6, 0.44, -0.25],
    [5.1, 7.2, -0.35, 0.35],
  ]) {
    const beam = new THREE.Mesh(new THREE.BoxGeometry(0.14, 2.8, 0.14), steelMat);
    beam.position.set(bx, by, 0.45);
    beam.rotation.set(0.28, rotY, rotZ);
    group.add(beam);
  }

  // 5) Fallen Fluted Column Drums, Shattered Masonry Slabs & Smoldering Rubble at Base
  const drum1 = new THREE.Mesh(new THREE.CylinderGeometry(0.54, 0.54, 1.85, 10), trimMat);
  drum1.rotation.set(0.12, 0.45, Math.PI / 2);
  drum1.position.set(5.4, 0.52, 1.55);
  group.add(drum1);

  const drum2 = new THREE.Mesh(new THREE.CylinderGeometry(0.52, 0.52, 1.4, 10), trimMat);
  drum2.rotation.set(-0.08, -0.65, Math.PI / 2);
  drum2.position.set(-5.8, 0.48, 1.35);
  group.add(drum2);

  for (const [rx, ry, rz, sx, sy, sz, ryRot] of [
    [-1.6, 0.42, 1.3, 1.8, 0.84, 1.2, 0.3],
    [0.4, 0.32, 1.45, 2.1, 0.64, 1.1, -0.22],
    [2.2, 0.38, 1.25, 1.4, 0.76, 1.0, 0.52],
    [-3.6, 0.28, 1.15, 1.3, 0.56, 0.9, -0.4],
  ]) {
    const slab = new THREE.Mesh(new THREE.BoxGeometry(sx, sy, sz), charredMat);
    slab.position.set(rx, ry, rz);
    slab.rotation.set(0.1, ryRot, 0.08);
    group.add(slab);
  }

  // Smoldering ember core nestled inside the central ruined arch + amber navigation strobe
  const emberBed = new THREE.Mesh(new THREE.DodecahedronGeometry(0.45, 0), emberMat);
  emberBed.scale.set(1.6, 0.45, 1.1);
  emberBed.position.set(0, 0.25, 0.75);
  group.add(emberBed);

  const ruinBeacon = new THREE.Mesh(new THREE.SphereGeometry(0.28, 8, 8), beaconAmberMat);
  ruinBeacon.position.set(-2.4, 15.1, 0);
  group.add(ruinBeacon);

  return group;
}
