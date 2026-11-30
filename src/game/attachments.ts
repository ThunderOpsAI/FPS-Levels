import {
  WEAPON_ORDER,
  WEAPON_SPECS,
  type AttachmentId,
  type AttachmentSlot,
  type MagazineAttachmentId,
  type MuzzleAttachmentId,
  type OpticAttachmentId,
  type ResolvedWeaponStats,
  type WeaponAttachmentLoadout,
  type WeaponAttachmentMap,
  type WeaponId,
} from './types';

export interface AttachmentSpec {
  id: AttachmentId;
  slot: AttachmentSlot;
  name: string;
  shortTag: string;
  summary: string;
  pros: string[];
  cons: string[];
  accentColor: string;
  isSpecial?: boolean;
  coinCost?: number;
}

export const ATTACHMENT_SLOTS: { slot: AttachmentSlot; label: string }[] = [
  { slot: 'muzzle', label: 'Muzzle' },
  { slot: 'optic', label: 'Optic' },
  { slot: 'magazine', label: 'Magazine' },
];

export const MUZZLE_ATTACHMENTS: Record<MuzzleAttachmentId, AttachmentSpec> = {
  none: {
    id: 'none',
    slot: 'muzzle',
    name: 'Factory Barrel',
    shortTag: '',
    summary: 'Standard issue muzzle profile with balanced handling.',
    pros: ['Baseline velocity & mobility'],
    cons: ['Full acoustic gunshot signature'],
    accentColor: '#94a3b8',
  },
  suppressor: {
    id: 'suppressor',
    slot: 'muzzle',
    name: 'Tactical Suppressor',
    shortTag: 'SUPP',
    summary: 'Baffled sound suppressor eliminating flash and slashing hostile hearing range.',
    pros: ['-62% Gunfire Alert Radius', '-18% Recoil Kick', 'Suppressed Flash & Audio'],
    cons: ['-5% Bullet Damage'],
    accentColor: '#38bdf8',
  },
  compensator: {
    id: 'compensator',
    slot: 'muzzle',
    name: 'Ported Compensator',
    shortTag: 'COMP',
    summary: 'Gas-venting muzzle brake stabilizing sustained bursts and tight groupings.',
    pros: ['-30% Recoil Kick', '-22% Hip & Burst Spread'],
    cons: ['+15% Acoustic Signature'],
    accentColor: '#f59e0b',
  },
  heavy_barrel: {
    id: 'heavy_barrel',
    slot: 'muzzle',
    name: 'Match Heavy Barrel',
    shortTag: 'HEAVY',
    summary: 'Special fluted precision barrel boosting muzzle velocity and ballistic impact.',
    pros: ['+14% Bullet Damage', '-15% ADS Spread'],
    cons: ['+8% Recoil Kick'],
    accentColor: '#f97316',
    isSpecial: true,
    coinCost: 140,
  },
};

export const OPTIC_ATTACHMENTS: Record<OpticAttachmentId, AttachmentSpec> = {
  none: {
    id: 'none',
    slot: 'optic',
    name: 'Standard Sights',
    shortTag: '',
    summary: 'Factory iron sights or default rail mount.',
    pros: ['Unobstructed peripheral view'],
    cons: ['Standard ADS zoom'],
    accentColor: '#94a3b8',
  },
  reflex: {
    id: 'reflex',
    slot: 'optic',
    name: 'Reflex Red-Dot',
    shortTag: 'REFLEX',
    summary: 'Parallax-free holographic reflex sight with crisp red dot acquisition.',
    pros: ['-32% ADS Spread', 'Enhanced 1.35× Target Clarity'],
    cons: ['Slight rail profile'],
    accentColor: '#ef4444',
  },
  acog: {
    id: 'acog',
    slot: 'optic',
    name: '2.2× Tactical Optic',
    shortTag: 'OPTIC 2.2×',
    summary: 'Mid-to-long range magnified prism optic ideal for countersniping.',
    pros: ['Extended ADS Magnification', '-45% ADS Spread'],
    cons: ['Narrower close-quarters FOV'],
    accentColor: '#10b981',
  },
  thermal_holo: {
    id: 'thermal_holo',
    slot: 'optic',
    name: 'Thermal Target Optic',
    shortTag: 'THERMAL',
    summary: 'Special thermal-assisted holographic sight delivering razor-tight ADS tracking.',
    pros: ['-52% ADS Spread', '1.65× Thermal Target Zoom'],
    cons: ['Requires Coin Unlock'],
    accentColor: '#38bdf8',
    isSpecial: true,
    coinCost: 160,
  },
};

export const MAGAZINE_ATTACHMENTS: Record<MagazineAttachmentId, AttachmentSpec> = {
  none: {
    id: 'none',
    slot: 'magazine',
    name: 'Standard Mag',
    shortTag: '',
    summary: 'Factory-spec magazine or cylinder feed.',
    pros: ['Standard reload speed'],
    cons: ['Baseline ammo capacity'],
    accentColor: '#94a3b8',
  },
  extended: {
    id: 'extended',
    slot: 'magazine',
    name: 'Extended Magazine',
    shortTag: 'EXT MAG',
    summary: 'High-capacity extended mag / tube / drum with bonus combat reserve.',
    pros: ['+40% Magazine Capacity', '+30% Reserve Ammo'],
    cons: ['+12% Reload Duration'],
    accentColor: '#f59e0b',
  },
  fastmag: {
    id: 'fastmag',
    slot: 'magazine',
    name: 'Quick-Pull Mag',
    shortTag: 'FAST MAG',
    summary: 'Coupled tactical magwell pull tabs enabling rapid combat reloads.',
    pros: ['-26% Reload Duration'],
    cons: ['Standard capacity'],
    accentColor: '#38bdf8',
  },
  ap_rounds: {
    id: 'ap_rounds',
    slot: 'magazine',
    name: 'Armor-Piercing Drum',
    shortTag: 'AP ROUNDS',
    summary: 'Special tungsten-core rounds that punch through ballistic shields and heavy armor.',
    pros: ['+18% Bullet Damage', 'Pierces Ballistic Shields (+25% Mag)'],
    cons: ['+10% Reload Duration'],
    accentColor: '#eab308',
    isSpecial: true,
    coinCost: 180,
  },
};

export const MUZZLE_ORDER: MuzzleAttachmentId[] = [
  'none',
  'suppressor',
  'compensator',
  'heavy_barrel',
];
export const OPTIC_ORDER: OpticAttachmentId[] = ['none', 'reflex', 'acog', 'thermal_holo'];
export const MAGAZINE_ORDER: MagazineAttachmentId[] = ['none', 'extended', 'fastmag', 'ap_rounds'];

export function createEmptyLoadout(): WeaponAttachmentLoadout {
  return { muzzle: 'none', optic: 'none', magazine: 'none' };
}

export function createDefaultWeaponAttachments(): WeaponAttachmentMap {
  const map = {} as WeaponAttachmentMap;
  for (const id of WEAPON_ORDER) {
    map[id] = createEmptyLoadout();
  }
  return map;
}

export function isAttachmentCompatible(
  weaponId: WeaponId,
  slot: AttachmentSlot,
  attachmentId: AttachmentId,
): boolean {
  if (attachmentId === 'none') return true;
  if (weaponId === 'm32') {
    // 40mm grenade launcher supports Compensator, Reflex, Extended Drum & Fast Loader (no suppressor or ACOG)
    if (slot === 'muzzle' && attachmentId === 'suppressor') return false;
    if (slot === 'optic' && attachmentId === 'acog') return false;
  }
  if (weaponId === 'm9' && slot === 'optic' && attachmentId === 'acog') {
    return false;
  }
  if (weaponId === 'm870' && slot === 'optic' && attachmentId === 'acog') {
    return false;
  }
  return true;
}

export function getSlotOptions(weaponId: WeaponId, slot: AttachmentSlot): AttachmentSpec[] {
  if (slot === 'muzzle') {
    return MUZZLE_ORDER.filter((id) => isAttachmentCompatible(weaponId, slot, id)).map(
      (id) => MUZZLE_ATTACHMENTS[id],
    );
  }
  if (slot === 'optic') {
    return OPTIC_ORDER.filter((id) => isAttachmentCompatible(weaponId, slot, id)).map(
      (id) => OPTIC_ATTACHMENTS[id],
    );
  }
  return MAGAZINE_ORDER.filter((id) => isAttachmentCompatible(weaponId, slot, id)).map(
    (id) => MAGAZINE_ATTACHMENTS[id],
  );
}

export function sanitizeWeaponLoadout(
  weaponId: WeaponId,
  raw: unknown,
): WeaponAttachmentLoadout {
  const base = createEmptyLoadout();
  if (!raw || typeof raw !== 'object') return base;
  const obj = raw as Record<string, unknown>;

  if (
    typeof obj.muzzle === 'string' &&
    (MUZZLE_ORDER as string[]).includes(obj.muzzle) &&
    isAttachmentCompatible(weaponId, 'muzzle', obj.muzzle as MuzzleAttachmentId)
  ) {
    base.muzzle = obj.muzzle as MuzzleAttachmentId;
  }
  if (
    typeof obj.optic === 'string' &&
    (OPTIC_ORDER as string[]).includes(obj.optic) &&
    isAttachmentCompatible(weaponId, 'optic', obj.optic as OpticAttachmentId)
  ) {
    base.optic = obj.optic as OpticAttachmentId;
  }
  if (
    typeof obj.magazine === 'string' &&
    (MAGAZINE_ORDER as string[]).includes(obj.magazine) &&
    isAttachmentCompatible(weaponId, 'magazine', obj.magazine as MagazineAttachmentId)
  ) {
    base.magazine = obj.magazine as MagazineAttachmentId;
  }
  return base;
}

export function resolveWeaponStats(
  weaponId: WeaponId,
  loadout?: WeaponAttachmentLoadout,
): ResolvedWeaponStats {
  const base = WEAPON_SPECS[weaponId];
  const cfg = loadout ?? createEmptyLoadout();

  let damage = base.damage;
  let spreadAngleDeg = base.spreadAngleDeg;
  let recoilForce = base.recoilForce;
  let magSize = base.magSize;
  let maxReserve = base.maxReserve;
  let startReserve = base.startReserve;
  let reloadTime = base.reloadTime;
  let aimFovRatio = base.aimFovRatio;
  let adsSpreadMult = 0.3;
  let suppressed = false;
  let alertRadius = weaponId === 'm24' || weaponId === 'm32' ? 54 : weaponId === 'm870' ? 46 : 40;
  let muzzleFlashScale = 1.0;
  let armorPiercing = false;
  let thermalOptic = false;

  const tags: string[] = [];

  // Muzzle modifiers
  if (cfg.muzzle === 'suppressor' && isAttachmentCompatible(weaponId, 'muzzle', 'suppressor')) {
    suppressed = true;
    damage = Math.max(1, Math.round(damage * 0.95));
    recoilForce *= 0.82;
    spreadAngleDeg *= 0.92;
    alertRadius = Math.round(alertRadius * 0.36);
    muzzleFlashScale = 0.28;
    tags.push('SUPP');
  } else if (cfg.muzzle === 'compensator') {
    recoilForce *= 0.7;
    spreadAngleDeg *= 0.78;
    alertRadius = Math.round(alertRadius * 1.15);
    muzzleFlashScale = 1.15;
    tags.push('COMP');
  } else if (cfg.muzzle === 'heavy_barrel') {
    damage = Math.round(damage * 1.14);
    adsSpreadMult *= 0.85;
    recoilForce *= 1.08;
    alertRadius = Math.round(alertRadius * 1.1);
    tags.push('HEAVY');
  }

  // Optic modifiers
  if (cfg.optic === 'reflex') {
    adsSpreadMult *= 0.68;
    if (!base.hasScopeOverlay) {
      aimFovRatio = Math.min(aimFovRatio, Math.max(0.54, base.aimFovRatio - 0.08));
    } else {
      aimFovRatio = 0.34;
    }
    tags.push('REFLEX');
  } else if (cfg.optic === 'acog' && isAttachmentCompatible(weaponId, 'optic', 'acog')) {
    adsSpreadMult *= 0.55;
    if (!base.hasScopeOverlay) {
      aimFovRatio = Math.max(0.42, base.aimFovRatio - 0.22);
    } else {
      aimFovRatio = 0.21;
    }
    tags.push('2.2×');
  } else if (cfg.optic === 'thermal_holo') {
    thermalOptic = true;
    adsSpreadMult *= 0.48;
    if (!base.hasScopeOverlay) {
      aimFovRatio = Math.max(0.48, base.aimFovRatio - 0.14);
    } else {
      aimFovRatio = 0.25;
    }
    tags.push('THERMAL');
  }

  // Magazine modifiers
  if (cfg.magazine === 'extended') {
    const bonusMag =
      weaponId === 'm870'
        ? 3
        : weaponId === 'm24'
          ? 3
          : weaponId === 'm32'
            ? 2
            : Math.max(4, Math.round(base.magSize * 0.42));
    magSize = base.magSize + bonusMag;
    maxReserve = Math.round(base.maxReserve * 1.3);
    startReserve = Math.round(base.startReserve * 1.3);
    reloadTime = Number((base.reloadTime * 1.12).toFixed(2));
    tags.push('EXT MAG');
  } else if (cfg.magazine === 'fastmag') {
    reloadTime = Number((base.reloadTime * 0.74).toFixed(2));
    tags.push('FAST MAG');
  } else if (cfg.magazine === 'ap_rounds') {
    armorPiercing = true;
    damage = Math.round(damage * 1.18);
    const bonusMag =
      weaponId === 'm870' || weaponId === 'm24' || weaponId === 'm32'
        ? 2
        : Math.max(3, Math.round(base.magSize * 0.25));
    magSize = base.magSize + bonusMag;
    maxReserve = Math.round(base.maxReserve * 1.15);
    startReserve = Math.round(base.startReserve * 1.15);
    reloadTime = Number((base.reloadTime * 1.1).toFixed(2));
    tags.push('AP ROUNDS');
  }

  return {
    ...base,
    damage,
    spreadAngleDeg: Number(spreadAngleDeg.toFixed(2)),
    recoilForce: Number(recoilForce.toFixed(3)),
    magSize,
    maxReserve,
    startReserve,
    reloadTime,
    aimFovRatio: Number(aimFovRatio.toFixed(2)),
    suppressed,
    alertRadius,
    adsSpreadMult: Number(adsSpreadMult.toFixed(2)),
    muzzleFlashScale,
    armorPiercing,
    thermalOptic,
    attachmentTags: tags,
  };
}
