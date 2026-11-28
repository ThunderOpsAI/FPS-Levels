import * as THREE from 'three';
import type { PickupType, WeaponId } from './types';

export interface EnemyModelRig {
  root: THREE.Group;
  bodyGroup: THREE.Group;
  aimGroup: THREE.Group;
  eyeMaterial: THREE.MeshStandardMaterial;
  hoverRing?: THREE.Mesh;
  alertBadge: THREE.Group;
  muzzleLocalOffset: THREE.Vector3;
  flashMaterials: THREE.MeshStandardMaterial[];
  shadowPlane: THREE.Mesh;
}

export interface WeaponViewRig {
  root: THREE.Group;
  muzzleTip: THREE.Object3D;
  chargeDisc?: THREE.Mesh;
  emissiveMat: THREE.MeshStandardMaterial;
}

function createAlertBadge(): THREE.Group {
  const group = new THREE.Group();
  const mat = new THREE.MeshBasicMaterial({ color: 0xf97316 });
  const bar = new THREE.Mesh(new THREE.BoxGeometry(0.11, 0.34, 0.11), mat);
  bar.position.y = 0.14;
  const dot = new THREE.Mesh(new THREE.BoxGeometry(0.11, 0.11, 0.11), mat);
  dot.position.y = -0.14;
  group.add(bar, dot);
  group.visible = false;
  return group;
}

export function createHoverBotModel(shadowTex: THREE.CanvasTexture): EnemyModelRig {
  const root = new THREE.Group();
  const bodyGroup = new THREE.Group();
  bodyGroup.position.y = 1.35;
  root.add(bodyGroup);

  const armorMat = new THREE.MeshStandardMaterial({
    color: 0xe2e8f0,
    roughness: 0.36,
    metalness: 0.18,
  });
  const chassisDarkMat = new THREE.MeshStandardMaterial({
    color: 0x1e293b,
    roughness: 0.25,
    metalness: 0.78,
  });
  const accentOrangeMat = new THREE.MeshStandardMaterial({
    color: 0xf97316,
    roughness: 0.42,
    metalness: 0.2,
  });
  const thrusterMat = new THREE.MeshStandardMaterial({
    color: 0x38bdf8,
    emissive: 0x0ea5e9,
    emissiveIntensity: 1.6,
    roughness: 0.2,
    metalness: 0.4,
  });
  const eyeMaterial = new THREE.MeshStandardMaterial({
    color: 0xf59e0b,
    emissive: 0xf59e0b,
    emissiveIntensity: 2.0,
    roughness: 0.15,
    metalness: 0.3,
  });

  // 1. Primary spherical armored hull
  const hull = new THREE.Mesh(new THREE.SphereGeometry(0.56, 20, 16), armorMat);
  hull.scale.set(1.0, 0.92, 1.08);
  hull.castShadow = true;
  hull.receiveShadow = true;
  bodyGroup.add(hull);

  // 2. Equatorial dark metallic band
  const band = new THREE.Mesh(new THREE.CylinderGeometry(0.58, 0.58, 0.18, 20), chassisDarkMat);
  band.castShadow = true;
  bodyGroup.add(band);

  // 3. Visor recess & optic lens (faces +Z)
  const visorFrame = new THREE.Mesh(new THREE.BoxGeometry(0.54, 0.26, 0.24), chassisDarkMat);
  visorFrame.position.set(0, 0.05, 0.48);
  bodyGroup.add(visorFrame);

  const eye = new THREE.Mesh(new THREE.SphereGeometry(0.14, 14, 12), eyeMaterial);
  eye.scale.set(1.35, 0.72, 0.55);
  eye.position.set(0, 0.05, 0.58);
  bodyGroup.add(eye);

  // 4. Top armored crest & antenna fin
  const crest = new THREE.Mesh(new THREE.BoxGeometry(0.24, 0.16, 0.62), accentOrangeMat);
  crest.position.set(0, 0.52, -0.04);
  crest.castShadow = true;
  bodyGroup.add(crest);

  const fin = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.28, 0.22), chassisDarkMat);
  fin.position.set(0, 0.66, -0.2);
  bodyGroup.add(fin);

  // 5. Twin articulated side blaster pods
  const aimGroup = new THREE.Group();
  bodyGroup.add(aimGroup);
  for (const side of [-1, 1]) {
    const arm = new THREE.Mesh(new THREE.BoxGeometry(0.18, 0.12, 0.16), chassisDarkMat);
    arm.position.set(side * 0.62, -0.04, 0.05);
    aimGroup.add(arm);

    const pod = new THREE.Mesh(new THREE.CylinderGeometry(0.11, 0.13, 0.56, 12), armorMat);
    pod.rotation.x = Math.PI / 2;
    pod.position.set(side * 0.74, -0.04, 0.2);
    pod.castShadow = true;
    aimGroup.add(pod);

    const barrel = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.05, 0.22, 10), chassisDarkMat);
    barrel.rotation.x = Math.PI / 2;
    barrel.position.set(side * 0.74, -0.04, 0.54);
    aimGroup.add(barrel);
  }

  // 6. Lower hover skirt & glowing repulsor ring
  const thrusterCone = new THREE.Mesh(new THREE.CylinderGeometry(0.32, 0.2, 0.24, 16), chassisDarkMat);
  thrusterCone.position.y = -0.52;
  bodyGroup.add(thrusterCone);

  const hoverRing = new THREE.Mesh(new THREE.TorusGeometry(0.34, 0.055, 10, 22), thrusterMat);
  hoverRing.rotation.x = Math.PI / 2;
  hoverRing.position.y = -0.62;
  bodyGroup.add(hoverRing);

  // 7. Alert exclamation badge
  const alertBadge = createAlertBadge();
  alertBadge.position.set(0, 1.12, 0);
  bodyGroup.add(alertBadge);

  // 8. Grounded contact shadow blob at y=0.03
  const shadowPlane = new THREE.Mesh(
    new THREE.PlaneGeometry(1.75, 1.75),
    new THREE.MeshBasicMaterial({
      map: shadowTex,
      transparent: true,
      depthWrite: false,
      opacity: 0.5,
    }),
  );
  shadowPlane.rotation.x = -Math.PI / 2;
  shadowPlane.position.y = 0.03;
  root.add(shadowPlane);

  return {
    root,
    bodyGroup,
    aimGroup,
    eyeMaterial,
    hoverRing,
    alertBadge,
    muzzleLocalOffset: new THREE.Vector3(0, 1.32, 0.72),
    flashMaterials: [armorMat, accentOrangeMat],
    shadowPlane,
  };
}

export function createTurretModel(shadowTex: THREE.CanvasTexture): EnemyModelRig {
  const root = new THREE.Group();

  const armorMat = new THREE.MeshStandardMaterial({
    color: 0xdbe3ec,
    roughness: 0.34,
    metalness: 0.22,
  });
  const metalDarkMat = new THREE.MeshStandardMaterial({
    color: 0x1e293b,
    roughness: 0.24,
    metalness: 0.82,
  });
  const accentRedMat = new THREE.MeshStandardMaterial({
    color: 0xdc2626,
    roughness: 0.44,
    metalness: 0.18,
  });
  const eyeMaterial = new THREE.MeshStandardMaterial({
    color: 0xf59e0b,
    emissive: 0xf59e0b,
    emissiveIntensity: 2.0,
    roughness: 0.15,
    metalness: 0.3,
  });

  // 1. Grounded armored base hub
  const baseHub = new THREE.Mesh(new THREE.CylinderGeometry(0.42, 0.58, 0.32, 12), metalDarkMat);
  baseHub.position.y = 0.16;
  baseHub.castShadow = true;
  baseHub.receiveShadow = true;
  root.add(baseHub);

  // 2. Three splayed tripod legs anchored flush to ground (y=0)
  for (let i = 0; i < 3; i++) {
    const angle = (i * Math.PI * 2) / 3 + Math.PI / 6;
    const legGroup = new THREE.Group();
    legGroup.rotation.y = angle;
    const strut = new THREE.Mesh(new THREE.BoxGeometry(0.18, 0.55, 0.2), armorMat);
    strut.position.set(0, 0.26, 0.52);
    strut.rotation.x = -0.58;
    strut.castShadow = true;
    const foot = new THREE.Mesh(new THREE.BoxGeometry(0.28, 0.1, 0.34), metalDarkMat);
    foot.position.set(0, 0.05, 0.72);
    legGroup.add(strut, foot);
    root.add(legGroup);
  }

  // 3. Central hydraulic neck pedestal
  const column = new THREE.Mesh(new THREE.CylinderGeometry(0.22, 0.28, 0.88, 14), metalDarkMat);
  column.position.y = 0.72;
  column.castShadow = true;
  root.add(column);

  const collar = new THREE.Mesh(new THREE.CylinderGeometry(0.32, 0.32, 0.16, 14), accentRedMat);
  collar.position.y = 1.06;
  root.add(collar);

  // 4. Rotating turret head gimbal
  const aimGroup = new THREE.Group();
  aimGroup.position.y = 1.38;
  root.add(aimGroup);

  const headShell = new THREE.Mesh(new THREE.BoxGeometry(0.76, 0.52, 0.9), armorMat);
  headShell.castShadow = true;
  headShell.receiveShadow = true;
  aimGroup.add(headShell);

  const headCap = new THREE.Mesh(new THREE.BoxGeometry(0.56, 0.14, 0.68), accentRedMat);
  headCap.position.set(0, 0.31, -0.04);
  aimGroup.add(headCap);

  // 5. Front optic scanner visor
  const visor = new THREE.Mesh(new THREE.BoxGeometry(0.46, 0.22, 0.16), metalDarkMat);
  visor.position.set(0, 0.06, 0.44);
  aimGroup.add(visor);

  const eye = new THREE.Mesh(new THREE.CylinderGeometry(0.1, 0.1, 0.12, 14), eyeMaterial);
  eye.rotation.x = Math.PI / 2;
  eye.position.set(0, 0.06, 0.51);
  aimGroup.add(eye);

  // 6. Dual heavy autocannon barrels
  for (const side of [-1, 1]) {
    const mount = new THREE.Mesh(new THREE.BoxGeometry(0.18, 0.24, 0.52), metalDarkMat);
    mount.position.set(side * 0.46, -0.04, 0.16);
    aimGroup.add(mount);

    const barrel = new THREE.Mesh(new THREE.CylinderGeometry(0.065, 0.075, 0.88, 12), metalDarkMat);
    barrel.rotation.x = Math.PI / 2;
    barrel.position.set(side * 0.46, -0.04, 0.68);
    barrel.castShadow = true;
    aimGroup.add(barrel);

    const muzzle = new THREE.Mesh(new THREE.CylinderGeometry(0.09, 0.09, 0.12, 12), accentRedMat);
    muzzle.rotation.x = Math.PI / 2;
    muzzle.position.set(side * 0.46, -0.04, 1.08);
    aimGroup.add(muzzle);
  }

  // 7. Alert badge
  const alertBadge = createAlertBadge();
  alertBadge.position.set(0, 0.78, 0);
  aimGroup.add(alertBadge);

  // 8. Contact shadow
  const shadowPlane = new THREE.Mesh(
    new THREE.PlaneGeometry(2.1, 2.1),
    new THREE.MeshBasicMaterial({
      map: shadowTex,
      transparent: true,
      depthWrite: false,
      opacity: 0.52,
    }),
  );
  shadowPlane.rotation.x = -Math.PI / 2;
  shadowPlane.position.y = 0.03;
  root.add(shadowPlane);

  return {
    root,
    bodyGroup: root,
    aimGroup,
    eyeMaterial,
    alertBadge,
    muzzleLocalOffset: new THREE.Vector3(0, 1.38, 1.15),
    flashMaterials: [armorMat, accentRedMat],
    shadowPlane,
  };
}

export function createWeaponViewModel(id: WeaponId): WeaponViewRig {
  const root = new THREE.Group();

  const bodyWhite = new THREE.MeshStandardMaterial({
    color: 0xe2e8f0,
    roughness: 0.34,
    metalness: 0.25,
  });
  const gunmetal = new THREE.MeshStandardMaterial({
    color: 0x1e293b,
    roughness: 0.24,
    metalness: 0.82,
  });
  const gripMat = new THREE.MeshStandardMaterial({
    color: 0x0f172a,
    roughness: 0.78,
    metalness: 0.1,
  });

  const muzzleTip = new THREE.Object3D();

  if (id === 'blaster') {
    const emissiveMat = new THREE.MeshStandardMaterial({
      color: 0x38bdf8,
      emissive: 0x0ea5e9,
      emissiveIntensity: 1.8,
      roughness: 0.2,
      metalness: 0.3,
    });

    const receiver = new THREE.Mesh(new THREE.BoxGeometry(0.11, 0.13, 0.5), bodyWhite);
    const lowerRail = new THREE.Mesh(new THREE.BoxGeometry(0.085, 0.06, 0.44), gunmetal);
    lowerRail.position.set(0, -0.07, -0.03);
    const barrel = new THREE.Mesh(new THREE.CylinderGeometry(0.032, 0.038, 0.32, 12), gunmetal);
    barrel.rotation.x = Math.PI / 2;
    barrel.position.set(0, 0.01, -0.34);
    const shroud = new THREE.Mesh(new THREE.BoxGeometry(0.12, 0.05, 0.28), bodyWhite);
    shroud.position.set(0, 0.05, -0.2);

    const railLeft = new THREE.Mesh(new THREE.BoxGeometry(0.016, 0.025, 0.34), emissiveMat);
    railLeft.position.set(-0.06, 0.02, -0.1);
    const railRight = railLeft.clone();
    railRight.position.x = 0.06;

    const sight = new THREE.Mesh(new THREE.BoxGeometry(0.055, 0.045, 0.11), gunmetal);
    sight.position.set(0, 0.09, 0.05);
    const grip = new THREE.Mesh(new THREE.BoxGeometry(0.075, 0.18, 0.095), gripMat);
    grip.position.set(0, -0.14, 0.14);
    grip.rotation.x = 0.25;

    muzzleTip.position.set(0, 0.01, -0.52);
    root.add(receiver, lowerRail, barrel, shroud, railLeft, railRight, sight, grip, muzzleTip);
    return { root, muzzleTip, emissiveMat };
  }

  if (id === 'shotgun') {
    const emissiveMat = new THREE.MeshStandardMaterial({
      color: 0x34d399,
      emissive: 0x10b981,
      emissiveIntensity: 1.8,
      roughness: 0.2,
      metalness: 0.3,
    });

    const chassis = new THREE.Mesh(new THREE.BoxGeometry(0.15, 0.15, 0.56), bodyWhite);
    const twinBarrels = new THREE.Group();
    for (const side of [-0.038, 0.038]) {
      const b = new THREE.Mesh(new THREE.CylinderGeometry(0.028, 0.032, 0.44, 12), gunmetal);
      b.rotation.x = Math.PI / 2;
      b.position.set(side, 0.02, -0.38);
      twinBarrels.add(b);
    }
    const pump = new THREE.Mesh(new THREE.BoxGeometry(0.14, 0.08, 0.24), gripMat);
    pump.position.set(0, -0.07, -0.26);
    const ventL = new THREE.Mesh(new THREE.BoxGeometry(0.018, 0.045, 0.3), emissiveMat);
    ventL.position.set(-0.08, 0.02, -0.08);
    const ventR = ventL.clone();
    ventR.position.x = 0.08;
    const muzzleGuard = new THREE.Mesh(new THREE.BoxGeometry(0.14, 0.1, 0.07), gunmetal);
    muzzleGuard.position.set(0, 0.01, -0.54);
    const stock = new THREE.Mesh(new THREE.BoxGeometry(0.11, 0.13, 0.22), gunmetal);
    stock.position.set(0, -0.04, 0.32);

    muzzleTip.position.set(0, 0.02, -0.62);
    root.add(chassis, twinBarrels, pump, ventL, ventR, muzzleGuard, stock, muzzleTip);
    return { root, muzzleTip, emissiveMat };
  }

  // Disc Launcher (Charge Weapon)
  const emissiveMat = new THREE.MeshStandardMaterial({
    color: 0xfb923c,
    emissive: 0xf97316,
    emissiveIntensity: 1.9,
    roughness: 0.2,
    metalness: 0.35,
  });

  const core = new THREE.Mesh(new THREE.BoxGeometry(0.17, 0.16, 0.46), gunmetal);
  const armorHood = new THREE.Mesh(new THREE.BoxGeometry(0.19, 0.09, 0.38), bodyWhite);
  armorHood.position.set(0, 0.08, 0.02);

  // Twin magnetic rail forks
  const prongL = new THREE.Mesh(new THREE.BoxGeometry(0.04, 0.09, 0.42), bodyWhite);
  prongL.position.set(-0.095, 0.0, -0.34);
  const prongR = prongL.clone();
  prongR.position.x = 0.095;

  const railL = new THREE.Mesh(new THREE.BoxGeometry(0.016, 0.03, 0.38), emissiveMat);
  railL.position.set(-0.068, 0.0, -0.34);
  const railR = railL.clone();
  railR.position.x = 0.068;

  // Spinning plasma disc seated between prongs
  const chargeDisc = new THREE.Mesh(new THREE.CylinderGeometry(0.07, 0.07, 0.022, 18), emissiveMat);
  chargeDisc.position.set(0, 0.0, -0.34);
  chargeDisc.scale.setScalar(0.45);

  const rearDrum = new THREE.Mesh(new THREE.CylinderGeometry(0.09, 0.09, 0.2, 14), gunmetal);
  rearDrum.rotation.z = Math.PI / 2;
  rearDrum.position.set(0, -0.02, 0.22);

  muzzleTip.position.set(0, 0.0, -0.58);
  root.add(core, armorHood, prongL, prongR, railL, railR, chargeDisc, rearDrum, muzzleTip);
  return { root, muzzleTip, chargeDisc, emissiveMat };
}

export function createPickupModel(type: PickupType): THREE.Group {
  const root = new THREE.Group();

  const colorMap: Record<PickupType, number> = {
    health: 0x22c55e,
    jetpack: 0x38bdf8,
    shotgun: 0x10b981,
    launcher: 0xf97316,
  };
  const accentHex = colorMap[type];

  const glowMat = new THREE.MeshStandardMaterial({
    color: accentHex,
    emissive: accentHex,
    emissiveIntensity: 1.6,
    roughness: 0.25,
    metalness: 0.3,
  });
  const baseMat = new THREE.MeshStandardMaterial({
    color: 0x1e293b,
    roughness: 0.35,
    metalness: 0.78,
  });
  const whiteMat = new THREE.MeshStandardMaterial({
    color: 0xf1f5f9,
    roughness: 0.35,
    metalness: 0.15,
  });

  // Grounded holographic base pad
  const pad = new THREE.Mesh(new THREE.CylinderGeometry(0.65, 0.75, 0.12, 20), baseMat);
  pad.position.y = 0.06;
  pad.receiveShadow = true;
  root.add(pad);

  const ring = new THREE.Mesh(new THREE.TorusGeometry(0.58, 0.04, 8, 24), glowMat);
  ring.rotation.x = Math.PI / 2;
  ring.position.y = 0.14;
  root.add(ring);

  // Floating rotating icon group
  const floater = new THREE.Group();
  floater.name = 'floater';
  floater.position.y = 0.95;
  root.add(floater);

  if (type === 'health') {
    const cube = new THREE.Mesh(new THREE.BoxGeometry(0.54, 0.54, 0.54), whiteMat);
    cube.castShadow = true;
    const crossH = new THREE.Mesh(new THREE.BoxGeometry(0.36, 0.12, 0.58), glowMat);
    const crossV = new THREE.Mesh(new THREE.BoxGeometry(0.12, 0.36, 0.58), glowMat);
    const crossH2 = new THREE.Mesh(new THREE.BoxGeometry(0.58, 0.12, 0.36), glowMat);
    const crossV2 = new THREE.Mesh(new THREE.BoxGeometry(0.58, 0.36, 0.12), glowMat);
    floater.add(cube, crossH, crossV, crossH2, crossV2);
  } else if (type === 'jetpack') {
    // Twin thruster backpack
    const harness = new THREE.Mesh(new THREE.BoxGeometry(0.56, 0.62, 0.24), baseMat);
    const wing = new THREE.Mesh(new THREE.BoxGeometry(0.92, 0.14, 0.16), whiteMat);
    wing.position.set(0, 0.12, -0.04);
    floater.add(harness, wing);
    for (const side of [-0.24, 0.24]) {
      const tank = new THREE.Mesh(new THREE.CylinderGeometry(0.14, 0.14, 0.68, 14), whiteMat);
      tank.position.set(side, 0, 0.08);
      tank.castShadow = true;
      const nozzle = new THREE.Mesh(new THREE.ConeGeometry(0.13, 0.22, 12), glowMat);
      nozzle.position.set(side, -0.4, 0.08);
      floater.add(tank, nozzle);
    }
  } else {
    // Floating weapon model scaled up for easy pickup recognition
    const weaponRig = createWeaponViewModel(type === 'shotgun' ? 'shotgun' : 'launcher');
    weaponRig.root.scale.setScalar(1.45);
    floater.add(weaponRig.root);
  }

  return root;
}
