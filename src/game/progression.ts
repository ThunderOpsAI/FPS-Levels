import type {
  AttachmentId,
  SkillId,
  SkillSpec,
  WeaponId,
  WeaponUnlockRequirement,
} from './types';

export const STARTING_COINS = 250;

export const SKILL_ORDER: SkillId[] = [
  'vitality_plates',
  'sleight_of_hand',
  'sprinter_rig',
  'tactical_grapple',
  'bounty_hunter',
];

export const SKILL_CATALOG: Record<SkillId, SkillSpec> = {
  vitality_plates: {
    id: 'vitality_plates',
    name: 'Ballistic Armor Plates',
    category: 'survivability',
    coinCost: 150,
    summary: 'Reinforced ceramic trauma plates increase your maximum health across all modes.',
    effectLabel: '+30 Max Health (130 HP)',
  },
  sleight_of_hand: {
    id: 'sleight_of_hand',
    name: 'Sleight of Hand',
    category: 'weapons',
    coinCost: 175,
    summary: 'Streamlined magazine drills cut reload downtime across every primary and secondary weapon.',
    effectLabel: '25% Faster Weapon Reloads',
  },
  sprinter_rig: {
    id: 'sprinter_rig',
    name: 'Kinetic Mobility Rig',
    category: 'mobility',
    coinCost: 200,
    summary: 'Lightweight servo harness accelerates ground movement speed and jetpack fuel recovery.',
    effectLabel: '+18% Move Speed · +30% Jetpack Recharge',
  },
  tactical_grapple: {
    id: 'tactical_grapple',
    name: 'Overclocked Tactical Rig',
    category: 'tactical',
    coinCost: 225,
    summary: 'High-output capacitor bank speeds up grappling hook and tactical gear recharge cycles.',
    effectLabel: '30% Faster Grapple & Gear Cooldowns',
  },
  bounty_hunter: {
    id: 'bounty_hunter',
    name: 'Combat Scavenger',
    category: 'economy',
    coinCost: 250,
    summary: 'Boosts Coin and XP payouts from every elimination and restores health on precision headshots.',
    effectLabel: '+30% Coins & XP · +15 HP on Headshots',
  },
};

export const WEAPON_UNLOCK_REQUIREMENTS: Record<WeaponId, WeaponUnlockRequirement> = {
  m4a1: {
    weaponId: 'm4a1',
    starter: true,
    requiredXpLevel: 1,
    coinCost: 0,
    unlockHint: 'Starter Rifle',
  },
  m9: {
    weaponId: 'm9',
    starter: true,
    requiredXpLevel: 1,
    coinCost: 0,
    unlockHint: 'Starter Sidearm',
  },
  mp7: {
    weaponId: 'mp7',
    starter: false,
    requiredXpLevel: 2,
    coinCost: 200,
    unlockHint: 'Unlocks at XP Level 2 or 200 Coins',
  },
  m870: {
    weaponId: 'm870',
    starter: false,
    requiredXpLevel: null,
    coinCost: 300,
    unlockHint: 'Unlock for 300 Coins or find in field',
  },
  m24: {
    weaponId: 'm24',
    starter: false,
    requiredXpLevel: 3,
    coinCost: 450,
    unlockHint: 'Unlocks at XP Level 3 or 450 Coins',
  },
  m32: {
    weaponId: 'm32',
    starter: false,
    requiredXpLevel: 4,
    coinCost: 650,
    unlockHint: 'Unlocks at XP Level 4 or 650 Coins',
  },
};

export const SPECIAL_ATTACHMENT_COSTS: Partial<Record<AttachmentId, number>> = {
  heavy_barrel: 140,
  thermal_holo: 160,
  ap_rounds: 180,
};

export const SPECIAL_ATTACHMENT_IDS: AttachmentId[] = [
  'heavy_barrel',
  'thermal_holo',
  'ap_rounds',
];

export function isSpecialAttachment(id: AttachmentId): boolean {
  return typeof SPECIAL_ATTACHMENT_COSTS[id] === 'number';
}

export function getAttachmentCoinCost(id: AttachmentId): number {
  return SPECIAL_ATTACHMENT_COSTS[id] ?? 0;
}

const LEVEL_XP_THRESHOLDS = [0, 200, 500, 900, 1400, 2000];

export function getXpThresholdForLevel(level: number): number {
  if (level <= 1) return 0;
  if (level <= LEVEL_XP_THRESHOLDS.length) {
    return LEVEL_XP_THRESHOLDS[level - 1];
  }
  const extraLevels = level - LEVEL_XP_THRESHOLDS.length;
  return LEVEL_XP_THRESHOLDS[LEVEL_XP_THRESHOLDS.length - 1] + extraLevels * 700;
}

export function computeLevelFromXp(totalXp: number): {
  level: number;
  currentLevelXp: number;
  xpForNextLevel: number;
  levelProgressRatio: number;
} {
  const safeXp = Math.max(0, Math.floor(totalXp));
  let level = 1;
  while (safeXp >= getXpThresholdForLevel(level + 1)) {
    level += 1;
  }
  const levelFloor = getXpThresholdForLevel(level);
  const nextCeiling = getXpThresholdForLevel(level + 1);
  const currentLevelXp = safeXp - levelFloor;
  const xpForNextLevel = Math.max(1, nextCeiling - levelFloor);
  return {
    level,
    currentLevelXp,
    xpForNextLevel,
    levelProgressRatio: Math.max(0, Math.min(1, currentLevelXp / xpForNextLevel)),
  };
}

export function getWeaponsUnlockedByLevel(level: number): WeaponId[] {
  const unlocked: WeaponId[] = [];
  for (const req of Object.values(WEAPON_UNLOCK_REQUIREMENTS)) {
    if (req.requiredXpLevel !== null && level >= req.requiredXpLevel) {
      unlocked.push(req.weaponId);
    }
  }
  return unlocked;
}
