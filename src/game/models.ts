import * as THREE from 'three';
import type { PickupType, WeaponAttachmentLoadout, WeaponId } from './types';

export type WeaponInspectPartKind = 'mag' | 'slide' | 'pump' | 'bolt' | 'drum';

export interface WeaponAttachmentMeshes {
  suppressor?: THREE.Object3D;
  compensator?: THREE.Object3D;
  reflex?: THREE.Object3D;
  acog?: THREE.Object3D;
  extendedMag?: THREE.Object3D;
  fastMag?: THREE.Object3D;
  defaultOptic?: THREE.Object3D;
  defaultMuzzle?: THREE.Object3D;
}

export interface WeaponRig {
  root: THREE.Group;
  muzzleTip: THREE.Object3D;
  baseMuzzleZ: number;
  accentMeshes: THREE.Mesh[];
  attachments: WeaponAttachmentMeshes;
  inspectPart?: THREE.Object3D;
  inspectPartKind?: WeaponInspectPartKind;
  inspectPartBasePos?: THREE.Vector3;
  inspectPartBaseRot?: THREE.Euler;
}

export interface SquadAllyRig {
  root: THREE.Group;
  bodyGroup: THREE.Group;
  aimGroup: THREE.Group;
  leftLeg: THREE.Group;
  rightLeg: THREE.Group;
  markerDiamond: THREE.Mesh;
}

export interface TacticalPingBeaconRig {
  root: THREE.Group;
  ringMesh: THREE.Mesh;
  diamondMesh: THREE.Mesh;
  beamMesh: THREE.Mesh;
  materials: THREE.Material[];
}

export interface EnemyRig {
  root: THREE.Group;
  bodyGroup: THREE.Group;
  aimGroup: THREE.Group;
  eyeMaterial: THREE.MeshStandardMaterial;
  flashMaterials: THREE.MeshStandardMaterial[];
  alertBadge: THREE.Mesh;
  leftLeg?: THREE.Group;
  rightLeg?: THREE.Group;
  rotors?: THREE.Mesh[];
  shieldGroup?: THREE.Group;
  sniperLaser?: THREE.Mesh;
  sniperLaserMat?: THREE.MeshBasicMaterial;
  sniperGlint?: THREE.Mesh;
  sniperGlintMat?: THREE.MeshBasicMaterial;
}

export interface DefenseRelayRig {
  root: THREE.Group;
  coreMesh: THREE.Mesh;
  coreMaterial: THREE.MeshStandardMaterial;
  ringsGroup: THREE.Group;
  hitMesh: THREE.Mesh;
}

export interface ExtractionBeaconRig {
  root: THREE.Group;
  beamMesh: THREE.Mesh;
  ringMesh: THREE.Mesh;
  light: THREE.PointLight;
}

export function createWeaponViewModel(weaponId: WeaponId): WeaponRig {
  const root = new THREE.Group();
  const accentMeshes: THREE.Mesh[] = [];

  const gunmetal = new THREE.MeshStandardMaterial({
    color: 0x262b33,
    roughness: 0.42,
    metalness: 0.72,
  });
  const polymer = new THREE.MeshStandardMaterial({
    color: 0x181b20,
    roughness: 0.74,
    metalness: 0.16,
  });
  const parkerized = new THREE.MeshStandardMaterial({
    color: 0x3b424d,
    roughness: 0.36,
    metalness: 0.82,
  });
  const olivePolymer = new THREE.MeshStandardMaterial({
    color: 0x3c4434,
    roughness: 0.72,
    metalness: 0.15,
  });
  const woodStock = new THREE.MeshStandardMaterial({
    color: 0x4b3828,
    roughness: 0.68,
    metalness: 0.08,
  });
  const opticGlass = new THREE.MeshStandardMaterial({
    color: 0x0f172a,
    emissive: 0x22c55e,
    emissiveIntensity: 0.65,
    roughness: 0.12,
    metalness: 0.9,
  });
  const sightDot = new THREE.MeshStandardMaterial({
    color: 0xfef08a,
    emissive: 0xef4444,
    emissiveIntensity: 1.4,
    roughness: 0.2,
  });

  const muzzleTip = new THREE.Object3D();
  let inspectPart: THREE.Object3D | undefined;
  let inspectPartKind: WeaponInspectPartKind | undefined;

  const brassMat = new THREE.MeshStandardMaterial({
    color: 0xd4a348,
    roughness: 0.28,
    metalness: 0.88,
  });

  if (weaponId === 'm4a1') {
    const receiver = new THREE.Mesh(new THREE.BoxGeometry(0.082, 0.105, 0.36), gunmetal);
    receiver.position.set(0, 0, -0.04);
    root.add(receiver);

    // Ejection port & brass bolt carrier detail visible on right-side inspect
    const boltPort = new THREE.Mesh(new THREE.BoxGeometry(0.01, 0.028, 0.095), brassMat);
    boltPort.position.set(0.041, 0.018, -0.05);
    root.add(boltPort);

    // Side-mounted tactical laser module (AN/PEQ)
    const peqBox = new THREE.Mesh(new THREE.BoxGeometry(0.032, 0.026, 0.095), olivePolymer);
    peqBox.position.set(-0.048, 0.016, -0.42);
    root.add(peqBox);

    const handguard = new THREE.Mesh(new THREE.BoxGeometry(0.072, 0.078, 0.34), polymer);
    handguard.position.set(0, 0.008, -0.37);
    root.add(handguard);

    const rail = new THREE.Mesh(new THREE.BoxGeometry(0.036, 0.018, 0.66), parkerized);
    rail.position.set(0, 0.056, -0.2);
    root.add(rail);

    const barrel = new THREE.Mesh(new THREE.CylinderGeometry(0.014, 0.016, 0.26, 12), parkerized);
    barrel.rotation.x = Math.PI / 2;
    barrel.position.set(0, 0.012, -0.63);
    root.add(barrel);

    const flashHider = new THREE.Mesh(new THREE.CylinderGeometry(0.02, 0.018, 0.07, 10), gunmetal);
    flashHider.rotation.x = Math.PI / 2;
    flashHider.position.set(0, 0.012, -0.78);
    root.add(flashHider);

    const mag = new THREE.Mesh(new THREE.BoxGeometry(0.046, 0.21, 0.085), parkerized);
    mag.position.set(0, -0.14, -0.14);
    mag.rotation.x = 0.14;
    root.add(mag);
    inspectPart = mag;
    inspectPartKind = 'mag';

    const grip = new THREE.Mesh(new THREE.BoxGeometry(0.05, 0.13, 0.06), polymer);
    grip.position.set(0, -0.1, 0.06);
    grip.rotation.x = 0.28;
    root.add(grip);

    const stock = new THREE.Mesh(new THREE.BoxGeometry(0.062, 0.095, 0.24), polymer);
    stock.position.set(0, -0.01, 0.24);
    root.add(stock);

    const holoHousing = new THREE.Mesh(new THREE.BoxGeometry(0.064, 0.064, 0.11), gunmetal);
    holoHousing.position.set(0, 0.092, -0.06);
    root.add(holoHousing);

    const holoLens = new THREE.Mesh(new THREE.BoxGeometry(0.046, 0.042, 0.012), opticGlass);
    holoLens.position.set(0, 0.092, -0.01);
    root.add(holoLens);

    const dot = new THREE.Mesh(new THREE.BoxGeometry(0.008, 0.008, 0.008), sightDot);
    dot.position.set(0, 0.092, -0.05);
    root.add(dot);
    accentMeshes.push(dot);

    muzzleTip.position.set(0, 0.012, -0.83);
  } else if (weaponId === 'm9') {
    const slide = new THREE.Mesh(new THREE.BoxGeometry(0.054, 0.062, 0.3), gunmetal);
    slide.position.set(0, 0.025, -0.12);
    root.add(slide);
    inspectPart = slide;
    inspectPartKind = 'slide';

    const chamber = new THREE.Mesh(new THREE.BoxGeometry(0.036, 0.026, 0.075), brassMat);
    chamber.position.set(0.01, 0.036, -0.1);
    root.add(chamber);

    const frame = new THREE.Mesh(new THREE.BoxGeometry(0.048, 0.04, 0.28), polymer);
    frame.position.set(0, -0.016, -0.1);
    root.add(frame);

    const barrelTip = new THREE.Mesh(new THREE.CylinderGeometry(0.014, 0.014, 0.05, 10), parkerized);
    barrelTip.rotation.x = Math.PI / 2;
    barrelTip.position.set(0, 0.022, -0.29);
    root.add(barrelTip);

    const grip = new THREE.Mesh(new THREE.BoxGeometry(0.046, 0.145, 0.068), polymer);
    grip.position.set(0, -0.09, 0.0);
    grip.rotation.x = 0.24;
    root.add(grip);

    const frontPost = new THREE.Mesh(new THREE.BoxGeometry(0.008, 0.018, 0.012), sightDot);
    frontPost.position.set(0, 0.062, -0.25);
    root.add(frontPost);
    accentMeshes.push(frontPost);

    muzzleTip.position.set(0, 0.022, -0.32);
  } else if (weaponId === 'mp7') {
    const body = new THREE.Mesh(new THREE.BoxGeometry(0.078, 0.115, 0.42), polymer);
    body.position.set(0, 0.0, -0.12);
    root.add(body);

    const upper = new THREE.Mesh(new THREE.BoxGeometry(0.062, 0.03, 0.44), gunmetal);
    upper.position.set(0, 0.068, -0.13);
    root.add(upper);

    const sideRail = new THREE.Mesh(new THREE.BoxGeometry(0.016, 0.024, 0.2), parkerized);
    sideRail.position.set(-0.044, 0.018, -0.2);
    root.add(sideRail);

    const barrel = new THREE.Mesh(new THREE.CylinderGeometry(0.016, 0.018, 0.16, 12), parkerized);
    barrel.rotation.x = Math.PI / 2;
    barrel.position.set(0, 0.015, -0.39);
    root.add(barrel);

    const gripMag = new THREE.Mesh(new THREE.BoxGeometry(0.044, 0.24, 0.058), gunmetal);
    gripMag.position.set(0, -0.14, -0.06);
    gripMag.rotation.x = 0.16;
    root.add(gripMag);
    inspectPart = gripMag;
    inspectPartKind = 'mag';

    const foregrip = new THREE.Mesh(new THREE.BoxGeometry(0.036, 0.11, 0.038), polymer);
    foregrip.position.set(0, -0.095, -0.28);
    root.add(foregrip);

    const reflex = new THREE.Mesh(new THREE.BoxGeometry(0.05, 0.044, 0.075), gunmetal);
    reflex.position.set(0, 0.1, -0.09);
    root.add(reflex);

    const dot = new THREE.Mesh(new THREE.BoxGeometry(0.008, 0.008, 0.008), sightDot);
    dot.position.set(0, 0.1, -0.09);
    root.add(dot);
    accentMeshes.push(dot);

    muzzleTip.position.set(0, 0.015, -0.49);
  } else if (weaponId === 'm870') {
    const receiver = new THREE.Mesh(new THREE.BoxGeometry(0.086, 0.11, 0.34), gunmetal);
    receiver.position.set(0, -0.005, -0.05);
    root.add(receiver);

    const ejectionPort = new THREE.Mesh(new THREE.BoxGeometry(0.012, 0.034, 0.09), parkerized);
    ejectionPort.position.set(0.043, 0.015, -0.08);
    root.add(ejectionPort);

    const barrel = new THREE.Mesh(new THREE.CylinderGeometry(0.022, 0.023, 0.62, 14), parkerized);
    barrel.rotation.x = Math.PI / 2;
    barrel.position.set(0, 0.026, -0.5);
    root.add(barrel);

    const magTube = new THREE.Mesh(new THREE.CylinderGeometry(0.019, 0.019, 0.56, 12), gunmetal);
    magTube.rotation.x = Math.PI / 2;
    magTube.position.set(0, -0.018, -0.47);
    root.add(magTube);

    const pump = new THREE.Mesh(new THREE.CylinderGeometry(0.034, 0.034, 0.24, 12), olivePolymer);
    pump.rotation.x = Math.PI / 2;
    pump.position.set(0, -0.018, -0.42);
    root.add(pump);
    inspectPart = pump;
    inspectPartKind = 'pump';

    const shellMat = new THREE.MeshStandardMaterial({ color: 0xb91c1c, roughness: 0.45, metalness: 0.15 });
    for (let i = 0; i < 4; i++) {
      const shell = new THREE.Mesh(new THREE.CylinderGeometry(0.01, 0.01, 0.055, 8), shellMat);
      shell.position.set(-0.048, -0.002, -0.14 + i * 0.038);
      root.add(shell);
    }

    const stock = new THREE.Mesh(new THREE.BoxGeometry(0.068, 0.11, 0.28), polymer);
    stock.position.set(0, -0.045, 0.22);
    stock.rotation.x = -0.14;
    root.add(stock);

    const bead = new THREE.Mesh(new THREE.SphereGeometry(0.009, 8, 8), sightDot);
    bead.position.set(0, 0.056, -0.78);
    root.add(bead);
    accentMeshes.push(bead);

    muzzleTip.position.set(0, 0.026, -0.84);
  } else if (weaponId === 'm24') {
    const stock = new THREE.Mesh(new THREE.BoxGeometry(0.072, 0.095, 0.62), olivePolymer);
    stock.position.set(0, -0.025, -0.05);
    root.add(stock);

    const cheekRest = new THREE.Mesh(new THREE.BoxGeometry(0.066, 0.04, 0.18), woodStock);
    cheekRest.position.set(0, 0.035, 0.18);
    root.add(cheekRest);

    const receiver = new THREE.Mesh(new THREE.CylinderGeometry(0.03, 0.03, 0.28, 12), gunmetal);
    receiver.rotation.x = Math.PI / 2;
    receiver.position.set(0, 0.028, -0.08);
    root.add(receiver);

    const boltPivot = new THREE.Group();
    boltPivot.position.set(0.025, 0.028, -0.02);
    const bolt = new THREE.Mesh(new THREE.CylinderGeometry(0.008, 0.008, 0.075, 8), parkerized);
    bolt.rotation.z = Math.PI / 2.3;
    bolt.position.set(0.03, -0.008, 0);
    const boltKnob = new THREE.Mesh(new THREE.SphereGeometry(0.014, 8, 8), gunmetal);
    boltKnob.position.set(0.062, -0.02, 0);
    boltPivot.add(bolt, boltKnob);
    root.add(boltPivot);
    inspectPart = boltPivot;
    inspectPartKind = 'bolt';

    const barrel = new THREE.Mesh(new THREE.CylinderGeometry(0.015, 0.021, 0.72, 14), parkerized);
    barrel.rotation.x = Math.PI / 2;
    barrel.position.set(0, 0.028, -0.58);
    root.add(barrel);

    const brake = new THREE.Mesh(new THREE.BoxGeometry(0.044, 0.034, 0.085), gunmetal);
    brake.position.set(0, 0.028, -0.95);
    root.add(brake);

    const scopeTube = new THREE.Mesh(new THREE.CylinderGeometry(0.024, 0.024, 0.34, 14), polymer);
    scopeTube.rotation.x = Math.PI / 2;
    scopeTube.position.set(0, 0.095, -0.14);
    root.add(scopeTube);

    const scopeBell = new THREE.Mesh(new THREE.CylinderGeometry(0.034, 0.024, 0.09, 14), gunmetal);
    scopeBell.rotation.x = Math.PI / 2;
    scopeBell.position.set(0, 0.095, -0.34);
    root.add(scopeBell);

    const lens = new THREE.Mesh(new THREE.CylinderGeometry(0.02, 0.02, 0.01, 12), opticGlass);
    lens.rotation.x = Math.PI / 2;
    lens.position.set(0, 0.095, 0.035);
    root.add(lens);
    accentMeshes.push(lens);

    muzzleTip.position.set(0, 0.028, -1.01);
  } else {
    const frame = new THREE.Mesh(new THREE.BoxGeometry(0.085, 0.085, 0.42), gunmetal);
    frame.position.set(0, 0.02, -0.12);
    root.add(frame);

    const drumGroup = new THREE.Group();
    drumGroup.position.set(0, -0.025, -0.14);
    const drum = new THREE.Mesh(new THREE.CylinderGeometry(0.092, 0.092, 0.17, 16), parkerized);
    drum.rotation.x = Math.PI / 2;
    drumGroup.add(drum);

    const grenadeMat = new THREE.MeshStandardMaterial({
      color: 0xd97706,
      roughness: 0.35,
      metalness: 0.7,
    });
    for (let i = 0; i < 6; i++) {
      const a = (i / 6) * Math.PI * 2;
      const tip = new THREE.Mesh(new THREE.SphereGeometry(0.022, 8, 8), grenadeMat);
      tip.position.set(Math.cos(a) * 0.052, Math.sin(a) * 0.052, -0.08);
      drumGroup.add(tip);
    }
    root.add(drumGroup);
    inspectPart = drumGroup;
    inspectPartKind = 'drum';

    const barrel = new THREE.Mesh(new THREE.CylinderGeometry(0.036, 0.038, 0.36, 14), gunmetal);
    barrel.rotation.x = Math.PI / 2;
    barrel.position.set(0, 0.022, -0.44);
    root.add(barrel);

    const foregrip = new THREE.Mesh(new THREE.BoxGeometry(0.04, 0.12, 0.045), polymer);
    foregrip.position.set(0, -0.085, -0.36);
    root.add(foregrip);

    const grip = new THREE.Mesh(new THREE.BoxGeometry(0.048, 0.13, 0.06), polymer);
    grip.position.set(0, -0.1, 0.04);
    grip.rotation.x = 0.22;
    root.add(grip);

    const stock = new THREE.Mesh(new THREE.BoxGeometry(0.056, 0.09, 0.24), polymer);
    stock.position.set(0, 0.0, 0.22);
    root.add(stock);

    const sight = new THREE.Mesh(new THREE.BoxGeometry(0.052, 0.055, 0.08), gunmetal);
    sight.position.set(0, 0.092, -0.14);
    root.add(sight);

    const dot = new THREE.Mesh(new THREE.BoxGeometry(0.01, 0.01, 0.01), sightDot);
    dot.position.set(0, 0.094, -0.14);
    root.add(dot);
    accentMeshes.push(dot);

    muzzleTip.position.set(0, 0.022, -0.65);
  }

  // =========================================================================
  // MODULAR 3D WEAPON ATTACHMENTS (Suppressor, Compensator, Reflex, 2.2x Optic, Ext/Fast Mag)
  // =========================================================================
  const baseMuzzleZ = muzzleTip.position.z;
  const muzzleY = muzzleTip.position.y;
  const attachments: WeaponAttachmentMeshes = {};

  const suppMat = new THREE.MeshStandardMaterial({
    color: 0x1e242d,
    roughness: 0.34,
    metalness: 0.78,
  });
  const reflexAccentMat = new THREE.MeshStandardMaterial({
    color: 0xff2d2d,
    emissive: 0xef4444,
    emissiveIntensity: 2.1,
    roughness: 0.15,
  });
  const reflexGlassMat = new THREE.MeshBasicMaterial({
    color: 0x38bdf8,
    transparent: true,
    opacity: 0.24,
    side: THREE.DoubleSide,
  });
  const acogAccentMat = new THREE.MeshStandardMaterial({
    color: 0x10b981,
    emissive: 0x10b981,
    emissiveIntensity: 1.4,
    roughness: 0.2,
  });
  const fastBandMat = new THREE.MeshStandardMaterial({
    color: 0x38bdf8,
    emissive: 0x0284c7,
    emissiveIntensity: 0.55,
    roughness: 0.45,
  });

  // 1. Tactical Suppressor (all except M32)
  if (weaponId !== 'm32') {
    const suppGroup = new THREE.Group();
    const suppLen = weaponId === 'm24' ? 0.28 : weaponId === 'm9' ? 0.2 : 0.23;
    const suppRad = weaponId === 'm870' ? 0.032 : weaponId === 'm9' ? 0.022 : 0.026;
    const can = new THREE.Mesh(
      new THREE.CylinderGeometry(suppRad, suppRad, suppLen, 14),
      suppMat,
    );
    can.rotation.x = Math.PI / 2;
    can.position.set(0, muzzleY, baseMuzzleZ - suppLen * 0.48);
    const collar = new THREE.Mesh(
      new THREE.CylinderGeometry(suppRad * 1.12, suppRad * 1.12, 0.028, 12),
      parkerized,
    );
    collar.rotation.x = Math.PI / 2;
    collar.position.set(0, muzzleY, baseMuzzleZ - 0.01);
    suppGroup.add(can, collar);
    suppGroup.visible = false;
    root.add(suppGroup);
    attachments.suppressor = suppGroup;
  }

  // 2. Ported Compensator / Muzzle Brake
  {
    const compGroup = new THREE.Group();
    const bw = weaponId === 'm32' ? 0.088 : 0.048;
    const bh = weaponId === 'm32' ? 0.082 : 0.042;
    const bl = weaponId === 'm32' ? 0.095 : 0.085;
    const body = new THREE.Mesh(new THREE.BoxGeometry(bw, bh, bl), parkerized);
    body.position.set(0, muzzleY, baseMuzzleZ - bl * 0.42);
    const portL = new THREE.Mesh(new THREE.BoxGeometry(bw + 0.008, bh * 0.45, bl * 0.55), polymer);
    portL.position.set(0, muzzleY, baseMuzzleZ - bl * 0.42);
    compGroup.add(body, portL);
    compGroup.visible = false;
    root.add(compGroup);
    attachments.compensator = compGroup;
  }

  // 3. Reflex Red-Dot Sight (positioned per weapon top rail)
  const opticPos: Record<WeaponId, [number, number, number]> = {
    m4a1: [0, 0.102, -0.18],
    m9: [0, 0.072, -0.08],
    mp7: [0, 0.115, -0.14],
    m870: [0, 0.078, -0.12],
    m24: [0, 0.132, -0.14],
    m32: [0, 0.125, -0.14],
  };
  const [ox, oy, oz] = opticPos[weaponId];

  {
    const reflexGroup = new THREE.Group();
    reflexGroup.position.set(ox, oy, oz);
    const basePlate = new THREE.Mesh(new THREE.BoxGeometry(0.046, 0.016, 0.072), gunmetal);
    basePlate.position.y = -0.02;
    const leftPillar = new THREE.Mesh(new THREE.BoxGeometry(0.008, 0.044, 0.022), gunmetal);
    leftPillar.position.set(-0.022, 0.006, 0);
    const rightPillar = new THREE.Mesh(new THREE.BoxGeometry(0.008, 0.044, 0.022), gunmetal);
    rightPillar.position.set(0.022, 0.006, 0);
    const topArch = new THREE.Mesh(new THREE.BoxGeometry(0.052, 0.008, 0.022), gunmetal);
    topArch.position.set(0, 0.028, 0);
    const lensPane = new THREE.Mesh(new THREE.PlaneGeometry(0.036, 0.036), reflexGlassMat);
    lensPane.position.set(0, 0.006, 0);
    const redDot = new THREE.Mesh(new THREE.SphereGeometry(0.0055, 8, 8), reflexAccentMat);
    redDot.position.set(0, 0.006, 0.002);
    reflexGroup.add(basePlate, leftPillar, rightPillar, topArch, lensPane, redDot);
    reflexGroup.visible = false;
    root.add(reflexGroup);
    attachments.reflex = reflexGroup;
  }

  // 4. 2.2x Tactical Prism Optic (M4A1, MP7, M24)
  if (weaponId === 'm4a1' || weaponId === 'mp7' || weaponId === 'm24') {
    const acogGroup = new THREE.Group();
    acogGroup.position.set(ox, oy + 0.012, oz);
    const mount = new THREE.Mesh(new THREE.BoxGeometry(0.042, 0.024, 0.09), parkerized);
    mount.position.y = -0.024;
    const tube = new THREE.Mesh(new THREE.CylinderGeometry(0.022, 0.02, 0.165, 14), suppMat);
    tube.rotation.x = Math.PI / 2;
    const bell = new THREE.Mesh(new THREE.CylinderGeometry(0.029, 0.022, 0.055, 14), gunmetal);
    bell.rotation.x = Math.PI / 2;
    bell.position.z = -0.095;
    const fiber = new THREE.Mesh(new THREE.BoxGeometry(0.01, 0.01, 0.075), acogAccentMat);
    fiber.position.set(0, 0.025, -0.015);
    const rearLens = new THREE.Mesh(new THREE.CircleGeometry(0.017, 12), opticGlass);
    rearLens.position.set(0, 0, 0.084);
    acogGroup.add(mount, tube, bell, fiber, rearLens);
    acogGroup.visible = false;
    root.add(acogGroup);
    attachments.acog = acogGroup;
  }

  // 5. Extended Magazine / Tube / Drum Extension
  {
    const extGroup = new THREE.Group();
    if (weaponId === 'm4a1') {
      const extBox = new THREE.Mesh(new THREE.BoxGeometry(0.052, 0.125, 0.092), olivePolymer);
      extBox.position.set(0, -0.255, -0.155);
      extBox.rotation.x = 0.18;
      const drumL = new THREE.Mesh(new THREE.CylinderGeometry(0.048, 0.048, 0.075, 12), suppMat);
      drumL.rotation.x = Math.PI / 2;
      drumL.position.set(-0.042, -0.21, -0.145);
      const drumR = drumL.clone();
      drumR.position.x = 0.042;
      extGroup.add(extBox, drumL, drumR);
    } else if (weaponId === 'm9') {
      const extStick = new THREE.Mesh(new THREE.BoxGeometry(0.034, 0.12, 0.052), parkerized);
      extStick.position.set(0, -0.19, 0.028);
      extStick.rotation.x = 0.24;
      extGroup.add(extStick);
    } else if (weaponId === 'mp7') {
      const extStick = new THREE.Mesh(new THREE.BoxGeometry(0.046, 0.135, 0.062), suppMat);
      extStick.position.set(0, -0.285, -0.08);
      extStick.rotation.x = 0.16;
      extGroup.add(extStick);
    } else if (weaponId === 'm870') {
      const extTube = new THREE.Mesh(new THREE.CylinderGeometry(0.021, 0.021, 0.22, 12), parkerized);
      extTube.rotation.x = Math.PI / 2;
      extTube.position.set(0, -0.018, -0.82);
      const clamp = new THREE.Mesh(new THREE.BoxGeometry(0.048, 0.065, 0.03), gunmetal);
      clamp.position.set(0, 0.005, -0.74);
      extGroup.add(extTube, clamp);
    } else if (weaponId === 'm24') {
      const extMag = new THREE.Mesh(new THREE.BoxGeometry(0.05, 0.14, 0.105), parkerized);
      extMag.position.set(0, -0.11, -0.12);
      extGroup.add(extMag);
    } else {
      // M32 widened reinforced ammo cylinder band
      const band = new THREE.Mesh(new THREE.CylinderGeometry(0.106, 0.106, 0.19, 16), olivePolymer);
      band.rotation.x = Math.PI / 2;
      band.position.set(0, -0.025, -0.14);
      extGroup.add(band);
    }
    extGroup.visible = false;
    root.add(extGroup);
    attachments.extendedMag = extGroup;
  }

  // 6. Quick-Pull Fast Mag (coupled tactical pull band)
  {
    const fastGroup = new THREE.Group();
    const fastPos: Record<WeaponId, [number, number, number]> = {
      m4a1: [0, -0.22, -0.15],
      m9: [0, -0.155, 0.015],
      mp7: [0, -0.24, -0.07],
      m870: [-0.052, -0.002, -0.08],
      m24: [0, -0.075, -0.12],
      m32: [0, -0.025, -0.14],
    };
    const [fx, fy, fz] = fastPos[weaponId];
    const band = new THREE.Mesh(new THREE.BoxGeometry(0.058, 0.036, 0.095), fastBandMat);
    band.position.set(fx, fy, fz);
    fastGroup.add(band);
    fastGroup.visible = false;
    root.add(fastGroup);
    attachments.fastMag = fastGroup;
  }

  root.add(muzzleTip);
  return {
    root,
    muzzleTip,
    baseMuzzleZ,
    accentMeshes,
    attachments,
    inspectPart,
    inspectPartKind,
    inspectPartBasePos: inspectPart ? inspectPart.position.clone() : undefined,
    inspectPartBaseRot: inspectPart ? inspectPart.rotation.clone() : undefined,
  };
}

export function applyWeaponAttachments(
  rig: WeaponRig,
  loadout: WeaponAttachmentLoadout,
): void {
  const a = rig.attachments;
  if (a.suppressor) a.suppressor.visible = loadout.muzzle === 'suppressor';
  if (a.compensator) {
    a.compensator.visible = loadout.muzzle === 'compensator' || loadout.muzzle === 'heavy_barrel';
  }
  if (a.reflex) a.reflex.visible = loadout.optic === 'reflex' || loadout.optic === 'thermal_holo';
  if (a.acog) a.acog.visible = loadout.optic === 'acog';
  if (a.extendedMag) {
    a.extendedMag.visible = loadout.magazine === 'extended' || loadout.magazine === 'ap_rounds';
  }
  if (a.fastMag) a.fastMag.visible = loadout.magazine === 'fastmag';

  const muzzleShift =
    loadout.muzzle === 'suppressor'
      ? -0.22
      : loadout.muzzle === 'compensator' || loadout.muzzle === 'heavy_barrel'
        ? -0.09
        : 0;
  rig.muzzleTip.position.z = rig.baseMuzzleZ + muzzleShift;
}

/**
 * Human Operator Enemy: Urban Mercenary (tactical FAST helmet, ballistic vest,
 * crimson enemy-faction pauldrons, articulated legs/arms, and assault rifle).
 */
export function createMercenaryModel(shadowTex: THREE.CanvasTexture): EnemyRig {
  const root = new THREE.Group();

  const bduMat = new THREE.MeshStandardMaterial({
    color: 0x2c3138,
    roughness: 0.78,
    metalness: 0.1,
  });
  const vestMat = new THREE.MeshStandardMaterial({
    color: 0x3b4236,
    roughness: 0.66,
    metalness: 0.18,
  });
  const gearDarkMat = new THREE.MeshStandardMaterial({
    color: 0x171a1f,
    roughness: 0.56,
    metalness: 0.35,
  });
  const factionCrimsonMat = new THREE.MeshStandardMaterial({
    color: 0xb91c1c,
    roughness: 0.48,
    metalness: 0.22,
  });
  const skinMaskMat = new THREE.MeshStandardMaterial({
    color: 0x22252b,
    roughness: 0.72,
    metalness: 0.05,
  });
  const eyeMaterial = new THREE.MeshStandardMaterial({
    color: 0xf59e0b,
    emissive: 0xf59e0b,
    emissiveIntensity: 1.5,
    roughness: 0.18,
    metalness: 0.65,
  });

  const bodyGroup = new THREE.Group();
  root.add(bodyGroup);

  // Articulated Legs (hip pivot at y = 0.88)
  const makeLeg = (xOff: number): THREE.Group => {
    const legPivot = new THREE.Group();
    legPivot.position.set(xOff, 0.88, 0);

    const thigh = new THREE.Mesh(new THREE.BoxGeometry(0.19, 0.44, 0.21), bduMat);
    thigh.position.y = -0.22;
    thigh.castShadow = true;
    legPivot.add(thigh);

    const kneePad = new THREE.Mesh(new THREE.BoxGeometry(0.16, 0.13, 0.08), gearDarkMat);
    kneePad.position.set(0, -0.44, 0.1);
    legPivot.add(kneePad);

    const shin = new THREE.Mesh(new THREE.BoxGeometry(0.16, 0.36, 0.18), bduMat);
    shin.position.y = -0.62;
    shin.castShadow = true;
    legPivot.add(shin);

    const boot = new THREE.Mesh(new THREE.BoxGeometry(0.17, 0.14, 0.28), gearDarkMat);
    boot.position.set(0, -0.81, 0.04);
    boot.castShadow = true;
    legPivot.add(boot);

    return legPivot;
  };

  const leftLeg = makeLeg(-0.14);
  const rightLeg = makeLeg(0.14);
  bodyGroup.add(leftLeg, rightLeg);

  // Pelvis & Utility Belt
  const pelvis = new THREE.Mesh(new THREE.BoxGeometry(0.46, 0.18, 0.26), gearDarkMat);
  pelvis.position.y = 0.92;
  bodyGroup.add(pelvis);

  // Upper Body + Ballistic Plate Carrier
  const torso = new THREE.Mesh(new THREE.BoxGeometry(0.48, 0.56, 0.28), vestMat);
  torso.position.y = 1.28;
  torso.castShadow = true;
  bodyGroup.add(torso);

  // Magazine pouches across chest
  for (const px of [-0.14, 0, 0.14]) {
    const pouch = new THREE.Mesh(new THREE.BoxGeometry(0.1, 0.15, 0.07), gearDarkMat);
    pouch.position.set(px, 1.18, 0.16);
    bodyGroup.add(pouch);
  }

  // Crimson Urban Mercenary faction shoulder pads & collar stripe
  for (const sx of [-0.3, 0.3]) {
    const pauldron = new THREE.Mesh(new THREE.BoxGeometry(0.15, 0.2, 0.24), factionCrimsonMat);
    pauldron.position.set(sx, 1.46, 0);
    pauldron.castShadow = true;
    bodyGroup.add(pauldron);
  }

  // Tactical backpack
  const pack = new THREE.Mesh(new THREE.BoxGeometry(0.34, 0.42, 0.18), gearDarkMat);
  pack.position.set(0, 1.32, -0.2);
  pack.castShadow = true;
  bodyGroup.add(pack);

  // Head + Balaclava + FAST Ballistic Helmet + Goggles
  const head = new THREE.Mesh(new THREE.SphereGeometry(0.145, 12, 10), skinMaskMat);
  head.position.set(0, 1.7, 0);
  head.castShadow = true;
  bodyGroup.add(head);

  const helmet = new THREE.Mesh(
    new THREE.SphereGeometry(0.165, 12, 8, 0, Math.PI * 2, 0, Math.PI * 0.58),
    gearDarkMat,
  );
  helmet.position.set(0, 1.72, -0.01);
  helmet.castShadow = true;
  bodyGroup.add(helmet);

  const visor = new THREE.Mesh(new THREE.BoxGeometry(0.22, 0.075, 0.07), eyeMaterial);
  visor.position.set(0, 1.71, 0.13);
  bodyGroup.add(visor);

  // Aiming Arms + Tactical Assault Rifle
  const aimGroup = new THREE.Group();
  aimGroup.position.set(0, 1.4, 0);
  bodyGroup.add(aimGroup);

  // Right arm (trigger arm)
  const rightArm = new THREE.Mesh(new THREE.BoxGeometry(0.14, 0.14, 0.44), bduMat);
  rightArm.position.set(0.26, -0.06, 0.18);
  rightArm.rotation.y = -0.18;
  rightArm.castShadow = true;
  aimGroup.add(rightArm);

  // Left arm (support handguard)
  const leftArm = new THREE.Mesh(new THREE.BoxGeometry(0.14, 0.14, 0.48), bduMat);
  leftArm.position.set(-0.2, -0.08, 0.28);
  leftArm.rotation.y = 0.48;
  leftArm.castShadow = true;
  aimGroup.add(leftArm);

  // Mercenary Assault Rifle (receiver + barrel + magazine)
  const rifleBody = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.11, 0.62), gearDarkMat);
  rifleBody.position.set(0.12, -0.06, 0.42);
  rifleBody.castShadow = true;
  aimGroup.add(rifleBody);

  const rifleBarrel = new THREE.Mesh(new THREE.CylinderGeometry(0.022, 0.024, 0.36, 8), gearDarkMat);
  rifleBarrel.rotation.x = Math.PI / 2;
  rifleBarrel.position.set(0.12, -0.04, 0.86);
  aimGroup.add(rifleBarrel);

  const rifleMag = new THREE.Mesh(new THREE.BoxGeometry(0.048, 0.18, 0.075), vestMat);
  rifleMag.position.set(0.12, -0.17, 0.46);
  rifleMag.rotation.x = 0.2;
  aimGroup.add(rifleMag);

  const alertBadge = new THREE.Mesh(
    new THREE.OctahedronGeometry(0.13, 0),
    new THREE.MeshBasicMaterial({ color: 0xef4444 }),
  );
  alertBadge.position.set(0, 2.15, 0);
  alertBadge.visible = false;
  bodyGroup.add(alertBadge);

  const shadow = new THREE.Mesh(
    new THREE.PlaneGeometry(1.2, 1.2),
    new THREE.MeshBasicMaterial({ map: shadowTex, transparent: true, depthWrite: false }),
  );
  shadow.rotation.x = -Math.PI / 2;
  shadow.position.y = 0.03;
  root.add(shadow);

  return {
    root,
    bodyGroup,
    aimGroup,
    eyeMaterial,
    flashMaterials: [bduMat, vestMat, factionCrimsonMat],
    alertBadge,
    leftLeg,
    rightLeg,
  };
}

/**
 * Tactical Military Quad-Rotor Combat Drone (UCAV): carbon-fiber chassis,
 * 4 angled rotor arms with spinning high-RPM rotor discs, optical sensor gimbal,
 * and belly-mounted sub-gun barrel.
 */
export function createCombatDroneModel(shadowTex: THREE.CanvasTexture): EnemyRig {
  const root = new THREE.Group();

  const carbonMat = new THREE.MeshStandardMaterial({
    color: 0x1e2229,
    roughness: 0.42,
    metalness: 0.72,
  });
  const slateHullMat = new THREE.MeshStandardMaterial({
    color: 0x3b434f,
    roughness: 0.48,
    metalness: 0.58,
  });
  const hazardMat = new THREE.MeshStandardMaterial({
    color: 0xd97706,
    roughness: 0.4,
    metalness: 0.32,
  });
  const rotorDiscMat = new THREE.MeshBasicMaterial({
    color: 0xcbd5e1,
    transparent: true,
    opacity: 0.34,
    side: THREE.DoubleSide,
    depthWrite: false,
  });
  const eyeMaterial = new THREE.MeshStandardMaterial({
    color: 0xf59e0b,
    emissive: 0xf59e0b,
    emissiveIntensity: 1.9,
    roughness: 0.15,
  });

  const bodyGroup = new THREE.Group();
  bodyGroup.position.y = 3.2;
  root.add(bodyGroup);

  // Sleek low-profile UCAV central body
  const chassis = new THREE.Mesh(new THREE.BoxGeometry(0.68, 0.24, 0.92), slateHullMat);
  chassis.castShadow = true;
  bodyGroup.add(chassis);

  const canopy = new THREE.Mesh(new THREE.BoxGeometry(0.46, 0.14, 0.56), carbonMat);
  canopy.position.set(0, 0.16, -0.05);
  bodyGroup.add(canopy);

  const stripe = new THREE.Mesh(new THREE.BoxGeometry(0.7, 0.06, 0.18), hazardMat);
  stripe.position.set(0, 0.04, 0.28);
  bodyGroup.add(stripe);

  // 4 Quad-Rotor Booms + Motor Hubs + Spinning Rotor Discs + Shrouds
  const rotors: THREE.Mesh[] = [];
  const armOffsets: [number, number][] = [
    [-0.78, -0.68],
    [0.78, -0.68],
    [-0.78, 0.68],
    [0.78, 0.68],
  ];
  for (const [ax, az] of armOffsets) {
    const boomLen = Math.hypot(ax, az);
    const boom = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.065, boomLen), carbonMat);
    boom.position.set(ax * 0.5, 0.02, az * 0.5);
    boom.rotation.y = Math.atan2(ax, az);
    bodyGroup.add(boom);

    const motor = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.09, 0.16, 10), carbonMat);
    motor.position.set(ax, 0.06, az);
    bodyGroup.add(motor);

    const shroud = new THREE.Mesh(new THREE.TorusGeometry(0.36, 0.028, 6, 18), carbonMat);
    shroud.rotation.x = Math.PI / 2;
    shroud.position.set(ax, 0.11, az);
    bodyGroup.add(shroud);

    // Spinning rotor blade bar + blur disc
    const rotorMesh = new THREE.Mesh(new THREE.CylinderGeometry(0.34, 0.34, 0.014, 16), rotorDiscMat);
    rotorMesh.position.set(ax, 0.14, az);
    const blade = new THREE.Mesh(new THREE.BoxGeometry(0.66, 0.016, 0.055), carbonMat);
    rotorMesh.add(blade);
    bodyGroup.add(rotorMesh);
    rotors.push(rotorMesh);
  }

  // Underside Optical Gimbal + Belly Micro-Autocannon
  const aimGroup = new THREE.Group();
  aimGroup.position.set(0, -0.22, 0.14);
  bodyGroup.add(aimGroup);

  const gimbalSphere = new THREE.Mesh(new THREE.SphereGeometry(0.18, 12, 10), carbonMat);
  aimGroup.add(gimbalSphere);

  const lens = new THREE.Mesh(new THREE.CylinderGeometry(0.085, 0.085, 0.08, 12), eyeMaterial);
  lens.rotation.x = Math.PI / 2;
  lens.position.set(0, 0, 0.15);
  aimGroup.add(lens);

  const gunBarrel = new THREE.Mesh(new THREE.CylinderGeometry(0.03, 0.036, 0.52, 8), carbonMat);
  gunBarrel.rotation.x = Math.PI / 2;
  gunBarrel.position.set(0, -0.14, 0.24);
  aimGroup.add(gunBarrel);

  const alertBadge = new THREE.Mesh(
    new THREE.OctahedronGeometry(0.16, 0),
    new THREE.MeshBasicMaterial({ color: 0xef4444 }),
  );
  alertBadge.position.set(0, 0.72, 0);
  alertBadge.visible = false;
  bodyGroup.add(alertBadge);

  const shadow = new THREE.Mesh(
    new THREE.PlaneGeometry(1.7, 1.7),
    new THREE.MeshBasicMaterial({ map: shadowTex, transparent: true, opacity: 0.55, depthWrite: false }),
  );
  shadow.rotation.x = -Math.PI / 2;
  shadow.position.y = 0.04;
  root.add(shadow);

  return {
    root,
    bodyGroup,
    aimGroup,
    eyeMaterial,
    flashMaterials: [carbonMat, slateHullMat, hazardMat],
    alertBadge,
    rotors,
  };
}

export function createTurretModel(shadowTex: THREE.CanvasTexture): EnemyRig {
  const root = new THREE.Group();

  const baseMat = new THREE.MeshStandardMaterial({
    color: 0x2d333b,
    roughness: 0.55,
    metalness: 0.68,
  });
  const shieldMat = new THREE.MeshStandardMaterial({
    color: 0x4b5563,
    roughness: 0.44,
    metalness: 0.62,
  });
  const hazardMat = new THREE.MeshStandardMaterial({
    color: 0xb91c1c,
    roughness: 0.4,
    metalness: 0.35,
  });
  const eyeMaterial = new THREE.MeshStandardMaterial({
    color: 0xf59e0b,
    emissive: 0xf59e0b,
    emissiveIntensity: 1.8,
    roughness: 0.2,
  });

  const bodyGroup = new THREE.Group();
  root.add(bodyGroup);

  const pedestal = new THREE.Mesh(new THREE.CylinderGeometry(0.68, 0.92, 0.85, 8), baseMat);
  pedestal.position.y = 0.425;
  pedestal.castShadow = true;
  pedestal.receiveShadow = true;
  bodyGroup.add(pedestal);

  const collar = new THREE.Mesh(new THREE.CylinderGeometry(0.48, 0.58, 0.32, 10), hazardMat);
  collar.position.y = 0.96;
  bodyGroup.add(collar);

  const aimGroup = new THREE.Group();
  aimGroup.position.y = 1.38;
  bodyGroup.add(aimGroup);

  const head = new THREE.Mesh(new THREE.BoxGeometry(0.92, 0.62, 0.96), shieldMat);
  head.castShadow = true;
  aimGroup.add(head);

  const sensor = new THREE.Mesh(new THREE.SphereGeometry(0.18, 12, 12), eyeMaterial);
  sensor.position.set(0, 0.08, 0.46);
  aimGroup.add(sensor);

  for (const side of [-0.28, 0.28]) {
    const barrel = new THREE.Mesh(new THREE.CylinderGeometry(0.065, 0.078, 0.95, 10), baseMat);
    barrel.rotation.x = Math.PI / 2;
    barrel.position.set(side, -0.05, 0.72);
    barrel.castShadow = true;
    aimGroup.add(barrel);
  }

  const alertBadge = new THREE.Mesh(
    new THREE.OctahedronGeometry(0.18, 0),
    new THREE.MeshBasicMaterial({ color: 0xef4444 }),
  );
  alertBadge.position.set(0, 0.75, 0);
  alertBadge.visible = false;
  aimGroup.add(alertBadge);

  const shadow = new THREE.Mesh(
    new THREE.PlaneGeometry(2.2, 2.2),
    new THREE.MeshBasicMaterial({ map: shadowTex, transparent: true, depthWrite: false }),
  );
  shadow.rotation.x = -Math.PI / 2;
  shadow.position.y = 0.03;
  root.add(shadow);

  return {
    root,
    bodyGroup,
    aimGroup,
    eyeMaterial,
    flashMaterials: [baseMat, shieldMat, hazardMat],
    alertBadge,
  };
}

export function createDefenseRelayModel(): DefenseRelayRig {
  const root = new THREE.Group();

  const frameMat = new THREE.MeshStandardMaterial({
    color: 0x2a3038,
    roughness: 0.45,
    metalness: 0.72,
  });
  const hazardMat = new THREE.MeshStandardMaterial({
    color: 0xd97706,
    roughness: 0.42,
    metalness: 0.35,
  });
  const coreMaterial = new THREE.MeshStandardMaterial({
    color: 0xf97316,
    emissive: 0xea580c,
    emissiveIntensity: 1.9,
    roughness: 0.2,
    metalness: 0.2,
  });

  const base = new THREE.Mesh(new THREE.CylinderGeometry(1.7, 2.1, 0.72, 8), frameMat);
  base.position.y = 0.36;
  base.castShadow = true;
  base.receiveShadow = true;
  root.add(base);

  for (let i = 0; i < 4; i++) {
    const a = (i / 4) * Math.PI * 2 + Math.PI / 4;
    const strut = new THREE.Mesh(new THREE.BoxGeometry(0.32, 3.6, 0.32), frameMat);
    strut.position.set(Math.cos(a) * 1.3, 2.4, Math.sin(a) * 1.3);
    strut.castShadow = true;
    root.add(strut);
  }

  const cap = new THREE.Mesh(new THREE.CylinderGeometry(1.35, 1.6, 0.5, 8), hazardMat);
  cap.position.y = 4.35;
  cap.castShadow = true;
  root.add(cap);

  const mast = new THREE.Mesh(new THREE.CylinderGeometry(0.12, 0.2, 3.4, 8), frameMat);
  mast.position.y = 6.2;
  root.add(mast);

  const coreMesh = new THREE.Mesh(new THREE.OctahedronGeometry(0.95, 1), coreMaterial);
  coreMesh.position.y = 2.45;
  root.add(coreMesh);

  const ringsGroup = new THREE.Group();
  ringsGroup.position.y = 2.45;
  const ring1 = new THREE.Mesh(new THREE.TorusGeometry(1.22, 0.065, 8, 24), hazardMat);
  const ring2 = new THREE.Mesh(new THREE.TorusGeometry(1.22, 0.065, 8, 24), frameMat);
  ring2.rotation.x = Math.PI / 2;
  ringsGroup.add(ring1, ring2);
  root.add(ringsGroup);

  const hitMesh = new THREE.Mesh(
    new THREE.CylinderGeometry(1.65, 1.65, 4.4, 10),
    new THREE.MeshBasicMaterial({ visible: false }),
  );
  hitMesh.position.y = 2.3;
  hitMesh.userData.objectiveTarget = 'relay';
  root.add(hitMesh);

  return { root, coreMesh, coreMaterial, ringsGroup, hitMesh };
}

export function createExtractionBeaconModel(): ExtractionBeaconRig {
  const root = new THREE.Group();

  const ringMat = new THREE.MeshBasicMaterial({
    color: 0x10b981,
    transparent: true,
    opacity: 0.75,
    side: THREE.DoubleSide,
    depthWrite: false,
  });
  const ringMesh = new THREE.Mesh(new THREE.RingGeometry(2.9, 3.7, 32), ringMat);
  ringMesh.rotation.x = -Math.PI / 2;
  ringMesh.position.y = 0.08;
  root.add(ringMesh);

  const beamMat = new THREE.MeshBasicMaterial({
    color: 0x34d399,
    transparent: true,
    opacity: 0.22,
    side: THREE.DoubleSide,
    depthWrite: false,
  });
  const beamMesh = new THREE.Mesh(new THREE.CylinderGeometry(2.4, 3.1, 24, 20, 1, true), beamMat);
  beamMesh.position.y = 12.0;
  root.add(beamMesh);

  const light = new THREE.PointLight(0x10b981, 0, 24);
  light.position.set(0, 2.5, 0);
  root.add(light);

  root.visible = false;
  return { root, beamMesh, ringMesh, light };
}

export function createGrappleAnchorPylon(): THREE.Group {
  const g = new THREE.Group();
  const steelMat = new THREE.MeshStandardMaterial({
    color: 0x1f242c,
    roughness: 0.4,
    metalness: 0.8,
  });
  const amberMat = new THREE.MeshStandardMaterial({
    color: 0xf59e0b,
    emissive: 0xd97706,
    emissiveIntensity: 1.25,
    roughness: 0.25,
  });

  const bracket = new THREE.Mesh(new THREE.BoxGeometry(0.65, 0.26, 0.65), steelMat);
  g.add(bracket);

  const ring = new THREE.Mesh(new THREE.TorusGeometry(0.3, 0.058, 8, 16), amberMat);
  ring.position.y = 0.32;
  g.add(ring);

  return g;
}

export function createPickupMesh(type: PickupType): THREE.Group {
  const group = new THREE.Group();

  const ringColor =
    type === 'health'
      ? 0x10b981
      : type === 'ammo'
        ? 0xeab308
        : type === 'jetpack'
          ? 0x38bdf8
          : type === 'm32'
            ? 0xf97316
            : 0xf59e0b;

  const ring = new THREE.Mesh(
    new THREE.RingGeometry(0.62, 0.78, 24),
    new THREE.MeshBasicMaterial({
      color: ringColor,
      side: THREE.DoubleSide,
      transparent: true,
      opacity: 0.62,
    }),
  );
  ring.rotation.x = -Math.PI / 2;
  ring.position.y = 0.05;
  group.add(ring);

  const itemGroup = new THREE.Group();
  itemGroup.name = 'pickupFloat';
  itemGroup.position.y = 0.88;
  group.add(itemGroup);

  if (type === 'health') {
    const box = new THREE.Mesh(
      new THREE.BoxGeometry(0.56, 0.42, 0.34),
      new THREE.MeshStandardMaterial({ color: 0xf1f5f9, roughness: 0.45 }),
    );
    const crossMat = new THREE.MeshStandardMaterial({
      color: 0x10b981,
      emissive: 0x059669,
      emissiveIntensity: 0.7,
    });
    const crossV = new THREE.Mesh(new THREE.BoxGeometry(0.11, 0.28, 0.38), crossMat);
    const crossH = new THREE.Mesh(new THREE.BoxGeometry(0.28, 0.11, 0.38), crossMat);
    itemGroup.add(box, crossV, crossH);
  } else if (type === 'ammo') {
    const crate = new THREE.Mesh(
      new THREE.BoxGeometry(0.68, 0.38, 0.42),
      new THREE.MeshStandardMaterial({ color: 0x3f4c36, roughness: 0.65, metalness: 0.25 }),
    );
    const band = new THREE.Mesh(
      new THREE.BoxGeometry(0.7, 0.08, 0.44),
      new THREE.MeshStandardMaterial({ color: 0xeab308, emissive: 0xca8a04, emissiveIntensity: 0.6 }),
    );
    itemGroup.add(crate, band);
  } else if (type === 'jetpack') {
    const tankMat = new THREE.MeshStandardMaterial({
      color: 0x334155,
      roughness: 0.35,
      metalness: 0.72,
    });
    const glowMat = new THREE.MeshStandardMaterial({
      color: 0x38bdf8,
      emissive: 0x0284c7,
      emissiveIntensity: 1.5,
    });
    const leftTank = new THREE.Mesh(new THREE.CylinderGeometry(0.14, 0.16, 0.64, 12), tankMat);
    leftTank.position.x = -0.18;
    const rightTank = new THREE.Mesh(new THREE.CylinderGeometry(0.14, 0.16, 0.64, 12), tankMat);
    rightTank.position.x = 0.18;
    const core = new THREE.Mesh(new THREE.BoxGeometry(0.32, 0.36, 0.2), glowMat);
    itemGroup.add(leftTank, rightTank, core);
  } else {
    const weaponRig = createWeaponViewModel(type);
    weaponRig.root.scale.setScalar(1.15);
    weaponRig.root.position.set(0, 0.04, 0.25);
    itemGroup.add(weaponRig.root);
  }

  return group;
}

/**
 * Friendly Task Force Vanguard AI Squad Operator (distinct navy/slate armor,
 * high-contrast friendly shoulder patches, glowing tactical visor, and carbine).
 */
export function createSquadAllyModel(
  shadowTex: THREE.CanvasTexture,
  accentHex: number,
): SquadAllyRig {
  const root = new THREE.Group();

  const bduMat = new THREE.MeshStandardMaterial({
    color: 0x243042,
    roughness: 0.74,
    metalness: 0.14,
  });
  const plateMat = new THREE.MeshStandardMaterial({
    color: 0x334155,
    roughness: 0.58,
    metalness: 0.28,
  });
  const gearMat = new THREE.MeshStandardMaterial({
    color: 0x111827,
    roughness: 0.52,
    metalness: 0.42,
  });
  const allyAccentMat = new THREE.MeshStandardMaterial({
    color: accentHex,
    emissive: accentHex,
    emissiveIntensity: 0.55,
    roughness: 0.35,
    metalness: 0.3,
  });
  const visorMat = new THREE.MeshStandardMaterial({
    color: accentHex,
    emissive: accentHex,
    emissiveIntensity: 1.75,
    roughness: 0.14,
    metalness: 0.7,
  });

  const bodyGroup = new THREE.Group();
  root.add(bodyGroup);

  const makeLeg = (xOff: number): THREE.Group => {
    const legPivot = new THREE.Group();
    legPivot.position.set(xOff, 0.88, 0);

    const thigh = new THREE.Mesh(new THREE.BoxGeometry(0.19, 0.44, 0.21), bduMat);
    thigh.position.y = -0.22;
    thigh.castShadow = true;
    legPivot.add(thigh);

    const kneePad = new THREE.Mesh(new THREE.BoxGeometry(0.16, 0.13, 0.08), gearMat);
    kneePad.position.set(0, -0.44, 0.1);
    legPivot.add(kneePad);

    const shin = new THREE.Mesh(new THREE.BoxGeometry(0.16, 0.36, 0.18), bduMat);
    shin.position.y = -0.62;
    shin.castShadow = true;
    legPivot.add(shin);

    const boot = new THREE.Mesh(new THREE.BoxGeometry(0.17, 0.14, 0.28), gearMat);
    boot.position.set(0, -0.81, 0.04);
    boot.castShadow = true;
    legPivot.add(boot);

    return legPivot;
  };

  const leftLeg = makeLeg(-0.14);
  const rightLeg = makeLeg(0.14);
  bodyGroup.add(leftLeg, rightLeg);

  const pelvis = new THREE.Mesh(new THREE.BoxGeometry(0.46, 0.18, 0.26), gearMat);
  pelvis.position.y = 0.92;
  bodyGroup.add(pelvis);

  const torso = new THREE.Mesh(new THREE.BoxGeometry(0.48, 0.56, 0.28), plateMat);
  torso.position.y = 1.28;
  torso.castShadow = true;
  bodyGroup.add(torso);

  // Friendly shoulder ID pauldrons & back radio antenna
  for (const sx of [-0.3, 0.3]) {
    const pauldron = new THREE.Mesh(new THREE.BoxGeometry(0.15, 0.2, 0.24), allyAccentMat);
    pauldron.position.set(sx, 1.46, 0);
    pauldron.castShadow = true;
    bodyGroup.add(pauldron);
  }

  const pack = new THREE.Mesh(new THREE.BoxGeometry(0.32, 0.4, 0.18), gearMat);
  pack.position.set(0, 1.32, -0.2);
  bodyGroup.add(pack);

  const antenna = new THREE.Mesh(new THREE.CylinderGeometry(0.012, 0.015, 0.52, 6), gearMat);
  antenna.position.set(0.12, 1.72, -0.22);
  bodyGroup.add(antenna);

  const head = new THREE.Mesh(new THREE.SphereGeometry(0.145, 12, 10), gearMat);
  head.position.set(0, 1.7, 0);
  bodyGroup.add(head);

  const helmet = new THREE.Mesh(
    new THREE.SphereGeometry(0.168, 12, 8, 0, Math.PI * 2, 0, Math.PI * 0.58),
    plateMat,
  );
  helmet.position.set(0, 1.72, -0.01);
  bodyGroup.add(helmet);

  const visor = new THREE.Mesh(new THREE.BoxGeometry(0.22, 0.075, 0.07), visorMat);
  visor.position.set(0, 1.71, 0.13);
  bodyGroup.add(visor);

  const aimGroup = new THREE.Group();
  aimGroup.position.set(0, 1.4, 0);
  bodyGroup.add(aimGroup);

  const rightArm = new THREE.Mesh(new THREE.BoxGeometry(0.14, 0.14, 0.44), bduMat);
  rightArm.position.set(0.26, -0.06, 0.18);
  rightArm.rotation.y = -0.18;
  aimGroup.add(rightArm);

  const leftArm = new THREE.Mesh(new THREE.BoxGeometry(0.14, 0.14, 0.48), bduMat);
  leftArm.position.set(-0.2, -0.08, 0.28);
  leftArm.rotation.y = 0.48;
  aimGroup.add(leftArm);

  const rifleBody = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.11, 0.62), gearMat);
  rifleBody.position.set(0.12, -0.06, 0.42);
  aimGroup.add(rifleBody);

  const rifleBarrel = new THREE.Mesh(new THREE.CylinderGeometry(0.02, 0.022, 0.36, 8), gearMat);
  rifleBarrel.rotation.x = Math.PI / 2;
  rifleBarrel.position.set(0.12, -0.04, 0.86);
  aimGroup.add(rifleBarrel);

  const markerDiamond = new THREE.Mesh(
    new THREE.OctahedronGeometry(0.11, 0),
    new THREE.MeshBasicMaterial({ color: accentHex }),
  );
  markerDiamond.position.set(0, 2.22, 0);
  bodyGroup.add(markerDiamond);

  const shadow = new THREE.Mesh(
    new THREE.PlaneGeometry(1.2, 1.2),
    new THREE.MeshBasicMaterial({ map: shadowTex, transparent: true, depthWrite: false }),
  );
  shadow.rotation.x = -Math.PI / 2;
  shadow.position.y = 0.03;
  root.add(shadow);

  return { root, bodyGroup, aimGroup, leftLeg, rightLeg, markerDiamond };
}

/**
 * 3D World Tactical Ping Beacon (grounded pulse ring + spinning octahedron + subtle light column).
 */
export function createTacticalPingBeacon(colorHex: number): TacticalPingBeaconRig {
  const root = new THREE.Group();

  const ringMat = new THREE.MeshBasicMaterial({
    color: colorHex,
    transparent: true,
    opacity: 0.78,
    side: THREE.DoubleSide,
    depthWrite: false,
  });
  const ringMesh = new THREE.Mesh(new THREE.RingGeometry(0.42, 0.56, 24), ringMat);
  ringMesh.rotation.x = -Math.PI / 2;
  ringMesh.position.y = 0.06;
  root.add(ringMesh);

  const diamondMat = new THREE.MeshBasicMaterial({
    color: colorHex,
    transparent: true,
    opacity: 0.92,
  });
  const diamondMesh = new THREE.Mesh(new THREE.OctahedronGeometry(0.22, 0), diamondMat);
  diamondMesh.position.y = 1.15;
  root.add(diamondMesh);

  const beamMat = new THREE.MeshBasicMaterial({
    color: colorHex,
    transparent: true,
    opacity: 0.2,
    side: THREE.DoubleSide,
    depthWrite: false,
  });
  const beamMesh = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.14, 3.6, 10, 1, true), beamMat);
  beamMesh.position.y = 1.8;
  root.add(beamMesh);

  return {
    root,
    ringMesh,
    diamondMesh,
    beamMesh,
    materials: [ringMat, diamondMat, beamMat],
  };
}

/**
 * Heavy Ballistic Shield Guard — armored breaching operator wielding a reinforced
 * steel riot shield with polycarbonate viewport slit & hazard markings.
 * Forces players to flank, target exposed head/legs, or stun open with Flashbang/EMP/Frag.
 */
export function createShieldGuardModel(shadowTex: THREE.CanvasTexture): EnemyRig {
  const root = new THREE.Group();
  const flashMaterials: THREE.MeshStandardMaterial[] = [];

  const heavyArmorMat = new THREE.MeshStandardMaterial({
    color: 0x1e293b,
    roughness: 0.45,
    metalness: 0.62,
  });
  const ballisticPlateMat = new THREE.MeshStandardMaterial({
    color: 0x0f172a,
    roughness: 0.34,
    metalness: 0.76,
  });
  const hazardAccentMat = new THREE.MeshStandardMaterial({
    color: 0xeab308,
    roughness: 0.48,
    metalness: 0.25,
  });
  const viewportGlassMat = new THREE.MeshStandardMaterial({
    color: 0x38bdf8,
    emissive: 0x0ea5e9,
    emissiveIntensity: 0.55,
    roughness: 0.14,
    metalness: 0.85,
  });
  const eyeMaterial = new THREE.MeshStandardMaterial({
    color: 0xf59e0b,
    emissive: 0xf59e0b,
    emissiveIntensity: 1.7,
    roughness: 0.15,
  });
  flashMaterials.push(heavyArmorMat, ballisticPlateMat);

  const bodyGroup = new THREE.Group();
  root.add(bodyGroup);

  const makeHeavyLeg = (xOff: number): THREE.Group => {
    const legPivot = new THREE.Group();
    legPivot.position.set(xOff, 0.88, 0);

    const thigh = new THREE.Mesh(new THREE.BoxGeometry(0.24, 0.44, 0.26), heavyArmorMat);
    thigh.position.y = -0.22;
    thigh.castShadow = true;
    legPivot.add(thigh);

    const kneeGuard = new THREE.Mesh(new THREE.BoxGeometry(0.2, 0.16, 0.1), ballisticPlateMat);
    kneeGuard.position.set(0, -0.44, 0.12);
    legPivot.add(kneeGuard);

    const shin = new THREE.Mesh(new THREE.BoxGeometry(0.2, 0.36, 0.22), ballisticPlateMat);
    shin.position.y = -0.62;
    shin.castShadow = true;
    legPivot.add(shin);

    const boot = new THREE.Mesh(new THREE.BoxGeometry(0.22, 0.15, 0.32), ballisticPlateMat);
    boot.position.set(0, -0.81, 0.04);
    legPivot.add(boot);

    return legPivot;
  };

  const leftLeg = makeHeavyLeg(-0.16);
  const rightLeg = makeHeavyLeg(0.16);
  bodyGroup.add(leftLeg, rightLeg);

  const torso = new THREE.Mesh(new THREE.BoxGeometry(0.58, 0.64, 0.36), heavyArmorMat);
  torso.position.y = 1.28;
  torso.castShadow = true;
  bodyGroup.add(torso);

  // Heavy blast collar & oversized shoulder pauldrons
  const collar = new THREE.Mesh(new THREE.BoxGeometry(0.42, 0.16, 0.32), ballisticPlateMat);
  collar.position.set(0, 1.61, -0.02);
  bodyGroup.add(collar);

  for (const sx of [-0.36, 0.36]) {
    const pauldron = new THREE.Mesh(new THREE.BoxGeometry(0.2, 0.28, 0.32), ballisticPlateMat);
    pauldron.position.set(sx, 1.48, 0);
    pauldron.castShadow = true;
    bodyGroup.add(pauldron);
    const stripe = new THREE.Mesh(new THREE.BoxGeometry(0.21, 0.045, 0.33), hazardAccentMat);
    stripe.position.set(sx, 1.42, 0);
    bodyGroup.add(stripe);
  }

  // Heavy juggernaut dome helmet + glowing visor
  const helmet = new THREE.Mesh(new THREE.SphereGeometry(0.19, 12, 10), ballisticPlateMat);
  helmet.position.set(0, 1.76, 0);
  helmet.castShadow = true;
  bodyGroup.add(helmet);

  const visor = new THREE.Mesh(new THREE.BoxGeometry(0.24, 0.08, 0.09), eyeMaterial);
  visor.position.set(0, 1.76, 0.15);
  bodyGroup.add(visor);

  // Aim group (right-hand compact SMG poking around shield edge)
  const aimGroup = new THREE.Group();
  aimGroup.position.set(0, 1.38, 0);
  bodyGroup.add(aimGroup);

  const rightArm = new THREE.Mesh(new THREE.BoxGeometry(0.16, 0.16, 0.44), heavyArmorMat);
  rightArm.position.set(0.34, -0.06, 0.22);
  aimGroup.add(rightArm);

  const smg = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.12, 0.48), ballisticPlateMat);
  smg.position.set(0.4, -0.04, 0.56);
  aimGroup.add(smg);

  // Pivoting Frontal Ballistic Riot Shield (swings open when staggered by Flashbang/EMP!)
  const shieldGroup = new THREE.Group();
  shieldGroup.position.set(-0.22, 1.08, 0.38);
  bodyGroup.add(shieldGroup);

  const shieldMain = new THREE.Mesh(new THREE.BoxGeometry(0.96, 1.54, 0.09), ballisticPlateMat);
  shieldMain.position.set(0.2, 0.0, 0.22);
  shieldMain.castShadow = true;
  shieldMain.receiveShadow = true;
  shieldGroup.add(shieldMain);

  // Top & bottom beveled steel armor bumpers
  const topRim = new THREE.Mesh(new THREE.BoxGeometry(0.98, 0.11, 0.12), heavyArmorMat);
  topRim.position.set(0.2, 0.74, 0.23);
  const botRim = new THREE.Mesh(new THREE.BoxGeometry(0.98, 0.11, 0.12), heavyArmorMat);
  botRim.position.set(0.2, -0.74, 0.23);
  shieldGroup.add(topRim, botRim);

  // High-contrast tactical yellow breach chevrons
  const chevronTop = new THREE.Mesh(new THREE.BoxGeometry(0.84, 0.065, 0.105), hazardAccentMat);
  chevronTop.position.set(0.2, 0.16, 0.225);
  const chevronBot = new THREE.Mesh(new THREE.BoxGeometry(0.84, 0.065, 0.105), hazardAccentMat);
  chevronBot.position.set(0.2, -0.42, 0.225);
  shieldGroup.add(chevronTop, chevronBot);

  // Armored ballistic glass viewport slit
  const slitFrame = new THREE.Mesh(new THREE.BoxGeometry(0.56, 0.22, 0.115), heavyArmorMat);
  slitFrame.position.set(0.2, 0.46, 0.225);
  const slitGlass = new THREE.Mesh(new THREE.BoxGeometry(0.46, 0.13, 0.122), viewportGlassMat);
  slitGlass.position.set(0.2, 0.46, 0.228);
  shieldGroup.add(slitFrame, slitGlass);

  const alertBadge = new THREE.Mesh(
    new THREE.OctahedronGeometry(0.14, 0),
    new THREE.MeshBasicMaterial({ color: 0x38bdf8 }),
  );
  alertBadge.position.set(0, 2.28, 0);
  alertBadge.visible = false;
  bodyGroup.add(alertBadge);

  const shadow = new THREE.Mesh(
    new THREE.PlaneGeometry(1.5, 1.5),
    new THREE.MeshBasicMaterial({ map: shadowTex, transparent: true, depthWrite: false }),
  );
  shadow.rotation.x = -Math.PI / 2;
  shadow.position.y = 0.03;
  root.add(shadow);

  return {
    root,
    bodyGroup,
    aimGroup,
    eyeMaterial,
    flashMaterials,
    alertBadge,
    leftLeg,
    rightLeg,
    shieldGroup,
  };
}

/**
 * Elite Marksman Sniper — long-range hooded recon operator with draped ghillie mantle,
 * high-powered sniper rifle, dynamic crimson targeting laser beam, and glowing scope glint.
 */
export function createEliteSniperModel(shadowTex: THREE.CanvasTexture): EnemyRig {
  const root = new THREE.Group();
  const flashMaterials: THREE.MeshStandardMaterial[] = [];

  const cloakMat = new THREE.MeshStandardMaterial({
    color: 0x2c382c,
    roughness: 0.88,
    metalness: 0.08,
  });
  const gearMat = new THREE.MeshStandardMaterial({
    color: 0x161b22,
    roughness: 0.52,
    metalness: 0.45,
  });
  const rifleMat = new THREE.MeshStandardMaterial({
    color: 0x222831,
    roughness: 0.36,
    metalness: 0.78,
  });
  const eyeMaterial = new THREE.MeshStandardMaterial({
    color: 0xf43f5e,
    emissive: 0xe11d48,
    emissiveIntensity: 1.85,
    roughness: 0.14,
  });
  flashMaterials.push(cloakMat, gearMat);

  const bodyGroup = new THREE.Group();
  root.add(bodyGroup);

  const makeLeg = (xOff: number): THREE.Group => {
    const legPivot = new THREE.Group();
    legPivot.position.set(xOff, 0.88, 0);
    const thigh = new THREE.Mesh(new THREE.BoxGeometry(0.17, 0.44, 0.19), cloakMat);
    thigh.position.y = -0.22;
    thigh.castShadow = true;
    const shin = new THREE.Mesh(new THREE.BoxGeometry(0.15, 0.36, 0.17), gearMat);
    shin.position.y = -0.62;
    const boot = new THREE.Mesh(new THREE.BoxGeometry(0.16, 0.14, 0.27), gearMat);
    boot.position.set(0, -0.81, 0.04);
    legPivot.add(thigh, shin, boot);
    return legPivot;
  };

  const leftLeg = makeLeg(-0.14);
  const rightLeg = makeLeg(0.14);
  bodyGroup.add(leftLeg, rightLeg);

  const torso = new THREE.Mesh(new THREE.BoxGeometry(0.46, 0.56, 0.28), cloakMat);
  torso.position.y = 1.26;
  torso.castShadow = true;
  bodyGroup.add(torso);

  // Draped recon cape & ghillie shoulder mantle
  const cape = new THREE.Mesh(new THREE.ConeGeometry(0.42, 0.72, 6), cloakMat);
  cape.position.set(0, 1.3, -0.1);
  cape.castShadow = true;
  bodyGroup.add(cape);

  const hood = new THREE.Mesh(new THREE.ConeGeometry(0.24, 0.34, 6), cloakMat);
  hood.position.set(0, 1.84, -0.02);
  bodyGroup.add(hood);

  const head = new THREE.Mesh(new THREE.SphereGeometry(0.14, 10, 8), gearMat);
  head.position.set(0, 1.72, 0);
  bodyGroup.add(head);

  // Night-vision red recon monocle
  const visor = new THREE.Mesh(new THREE.BoxGeometry(0.2, 0.075, 0.08), eyeMaterial);
  visor.position.set(0, 1.72, 0.13);
  bodyGroup.add(visor);

  const aimGroup = new THREE.Group();
  aimGroup.position.set(0, 1.44, 0);
  bodyGroup.add(aimGroup);

  const rightArm = new THREE.Mesh(new THREE.BoxGeometry(0.13, 0.13, 0.44), cloakMat);
  rightArm.position.set(0.22, -0.05, 0.2);
  aimGroup.add(rightArm);

  const leftArm = new THREE.Mesh(new THREE.BoxGeometry(0.13, 0.13, 0.48), cloakMat);
  leftArm.position.set(-0.18, -0.06, 0.3);
  leftArm.rotation.y = 0.42;
  aimGroup.add(leftArm);

  // Long anti-materiel sniper rifle
  const rifleStock = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.12, 0.68), gearMat);
  rifleStock.position.set(0.12, -0.02, 0.42);
  aimGroup.add(rifleStock);

  const longBarrel = new THREE.Mesh(new THREE.CylinderGeometry(0.018, 0.024, 0.88, 10), rifleMat);
  longBarrel.rotation.x = Math.PI / 2;
  longBarrel.position.set(0.12, 0.0, 1.15);
  aimGroup.add(longBarrel);

  const scope = new THREE.Mesh(new THREE.CylinderGeometry(0.032, 0.026, 0.34, 10), rifleMat);
  scope.rotation.x = Math.PI / 2;
  scope.position.set(0.12, 0.09, 0.56);
  aimGroup.add(scope);

  // High-visibility Scope Lens Glint (flares bright white/crimson when locking on)
  const sniperGlintMat = new THREE.MeshBasicMaterial({
    color: 0xffd6d6,
    transparent: true,
    opacity: 0,
    blending: THREE.AdditiveBlending,
    depthWrite: false,
  });
  const sniperGlint = new THREE.Mesh(new THREE.OctahedronGeometry(0.19, 0), sniperGlintMat);
  sniperGlint.position.set(0.12, 0.09, 0.78);
  sniperGlint.visible = false;
  aimGroup.add(sniperGlint);

  // Dynamic Crimson Targeting Laser Beam (unit length along +Z, scaled to target distance)
  const laserGeom = new THREE.CylinderGeometry(0.014, 0.014, 1, 6, 1, true);
  laserGeom.rotateX(Math.PI / 2);
  laserGeom.translate(0, 0, 0.5);
  const sniperLaserMat = new THREE.MeshBasicMaterial({
    color: 0xff1e42,
    transparent: true,
    opacity: 0.0,
    blending: THREE.AdditiveBlending,
    depthWrite: false,
  });
  const sniperLaser = new THREE.Mesh(laserGeom, sniperLaserMat);
  sniperLaser.position.set(0.12, 0.0, 1.56);
  sniperLaser.visible = false;
  aimGroup.add(sniperLaser);

  const alertBadge = new THREE.Mesh(
    new THREE.OctahedronGeometry(0.14, 0),
    new THREE.MeshBasicMaterial({ color: 0xf43f5e }),
  );
  alertBadge.position.set(0, 2.34, 0);
  alertBadge.visible = false;
  bodyGroup.add(alertBadge);

  const shadow = new THREE.Mesh(
    new THREE.PlaneGeometry(1.2, 1.2),
    new THREE.MeshBasicMaterial({ map: shadowTex, transparent: true, depthWrite: false }),
  );
  shadow.rotation.x = -Math.PI / 2;
  shadow.position.y = 0.03;
  root.add(shadow);

  return {
    root,
    bodyGroup,
    aimGroup,
    eyeMaterial,
    flashMaterials,
    alertBadge,
    leftLeg,
    rightLeg,
    sniperLaser,
    sniperLaserMat,
    sniperGlint,
    sniperGlintMat,
  };
}
