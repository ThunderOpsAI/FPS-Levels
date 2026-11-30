export type GamePhase = 'intro' | 'playing' | 'paused' | 'won' | 'lost';

export type GameMode = 'story' | 'tdm';

export type BotDifficulty = 'recruit' | 'standard' | 'veteran';

export type MissionId = 'mission_01' | 'mission_02' | 'mission_03';

export type LevelTheme = 'urban' | 'arctic' | 'desert';

export type WeaponId = 'm4a1' | 'm9' | 'mp7' | 'm870' | 'm24' | 'm32';

export type PickupType =
  | 'health'
  | 'ammo'
  | 'jetpack'
  | 'mp7'
  | 'm870'
  | 'm24'
  | 'm32';

export type EnemyType =
  | 'mercenary'
  | 'drone'
  | 'turret'
  | 'shield_guard'
  | 'elite_sniper';

export type PlayerStance = 'stand' | 'crouch' | 'sprint' | 'slide' | 'vault' | 'jetpack' | 'grapple';

export type TacticalGearId = 'frag' | 'flashbang' | 'smoke' | 'emp' | 'sensor';

export type PrimaryTacticalGearId = 'flashbang' | 'smoke';

export type BackpackSwapKeyCode = 'KeyH' | 'Tab' | 'KeyN';

export const BACKPACK_SWAP_KEY_ORDER: BackpackSwapKeyCode[] = ['KeyH', 'Tab', 'KeyN'];

export const BACKPACK_SWAP_KEY_LABELS: Record<BackpackSwapKeyCode, string> = {
  KeyH: 'H',
  Tab: 'TAB',
  KeyN: 'N',
};

export interface TacticalGearSpec {
  id: TacticalGearId;
  name: string;
  shortLabel: string;
  category: 'lethal' | 'tactical' | 'utility';
  maxCharges: number;
  cooldownSec: number;
  accentColor: string;
  hexColor: number;
  description: string;
}

export const PRIMARY_TACTICAL_ORDER: PrimaryTacticalGearId[] = ['flashbang', 'smoke'];

export const UTILITY_BELT_ORDER: TacticalGearId[] = ['frag', 'emp', 'sensor'];

export const TACTICAL_GEAR_ORDER: TacticalGearId[] = ['flashbang', 'smoke', 'frag', 'emp', 'sensor'];

export const TACTICAL_GEAR_SPECS: Record<TacticalGearId, TacticalGearSpec> = {
  flashbang: {
    id: 'flashbang',
    name: 'M84 Flashbang',
    shortLabel: 'FLASH',
    category: 'tactical',
    maxCharges: 2,
    cooldownSec: 11,
    accentColor: '#facc15',
    hexColor: 0xfef08a,
    description: 'Blinds & disorients hostiles within 16m for 5s and breaks enemy fire',
  },
  smoke: {
    id: 'smoke',
    name: 'M18 Smoke Grenade',
    shortLabel: 'SMOKE',
    category: 'tactical',
    maxCharges: 2,
    cooldownSec: 13,
    accentColor: '#cbd5e1',
    hexColor: 0xcbd5e1,
    description: 'Deploys an 11s dense thermal-blocking smoke screen that breaks enemy sightlines',
  },
  frag: {
    id: 'frag',
    name: 'M67 Frag Grenade',
    shortLabel: 'FRAG',
    category: 'lethal',
    maxCharges: 2,
    cooldownSec: 10,
    accentColor: '#f97316',
    hexColor: 0xf97316,
    description: 'High-explosive fragmentation charge with 1.4s timed fuse',
  },
  emp: {
    id: 'emp',
    name: 'EMP Pulse Charge',
    shortLabel: 'EMP',
    category: 'utility',
    maxCharges: 1,
    cooldownSec: 14,
    accentColor: '#38bdf8',
    hexColor: 0x38bdf8,
    description: 'Disables drones & turrets for 7.5s and shocks nearby hostiles',
  },
  sensor: {
    id: 'sensor',
    name: 'Motion Sensor',
    shortLabel: 'SENSOR',
    category: 'utility',
    maxCharges: 1,
    cooldownSec: 16,
    accentColor: '#10b981',
    hexColor: 0x10b981,
    description: 'Deployable radar beacon revealing hostiles within 32m',
  },
};

export interface TacticalGearSlotHud {
  id: TacticalGearId;
  name: string;
  shortLabel: string;
  category: 'lethal' | 'tactical' | 'utility';
  charges: number;
  maxCharges: number;
  cooldownRemaining: number;
  cooldownDuration: number;
  cooldownRatio: number;
  activeCount: number;
  accentColor: string;
}

export interface TacticalBackpackHudState {
  activePrimary: PrimaryTacticalGearId;
  reservePrimary: PrimaryTacticalGearId;
  isBackpackEquipped: boolean;
  swapHotkeyCode: BackpackSwapKeyCode;
  swapHotkeyLabel: string;
  quickThrowKeyLabel: string;
  swapAnimRatio: number;
}

export type WeatherPresetId =
  | 'clear'
  | 'coastal_fog'
  | 'arctic_snow'
  | 'siberian_blizzard'
  | 'desert_haze'
  | 'sandstorm';

export interface WeatherHudState {
  presetId: WeatherPresetId;
  label: string;
  visibilityMeters: number;
  snowIntensity: number;
  fogIntensity: number;
  isDynamicCycle: boolean;
}

export interface WeaponSpec {
  id: WeaponId;
  name: string;
  shortLabel: string;
  caliber: string;
  slot: number;
  fireMode: 'auto' | 'semi';
  fireDelay: number;
  bulletsPerShot: number;
  spreadAngleDeg: number;
  projectileSpeed: number;
  projectileGravity: number;
  damage: number;
  explosionRadius: number;
  magSize: number;
  maxReserve: number;
  startReserve: number;
  reloadTime: number;
  aimFovRatio: number;
  hasScopeOverlay: boolean;
  recoilForce: number;
  accentColor: string;
  hexColor: number;
  tracerColor: number;
}

export const WEAPON_ORDER: WeaponId[] = ['m4a1', 'm9', 'mp7', 'm870', 'm24', 'm32'];

export const WEAPON_SPECS: Record<WeaponId, WeaponSpec> = {
  m4a1: {
    id: 'm4a1',
    name: 'M4A1 Carbine',
    shortLabel: 'M4A1',
    caliber: '5.56mm NATO',
    slot: 1,
    fireMode: 'auto',
    fireDelay: 0.102,
    bulletsPerShot: 1,
    spreadAngleDeg: 1.05,
    projectileSpeed: 165,
    projectileGravity: 0,
    damage: 25,
    explosionRadius: 0,
    magSize: 30,
    maxReserve: 210,
    startReserve: 180,
    reloadTime: 1.6,
    aimFovRatio: 0.68,
    hasScopeOverlay: false,
    recoilForce: 0.11,
    accentColor: '#eab308',
    hexColor: 0xfacc15,
    tracerColor: 0xfde047,
  },
  m9: {
    id: 'm9',
    name: 'M9 Tactical',
    shortLabel: 'M9',
    caliber: '9mm Para',
    slot: 2,
    fireMode: 'semi',
    fireDelay: 0.155,
    bulletsPerShot: 1,
    spreadAngleDeg: 0.85,
    projectileSpeed: 145,
    projectileGravity: 0,
    damage: 30,
    explosionRadius: 0,
    magSize: 15,
    maxReserve: 105,
    startReserve: 90,
    reloadTime: 1.15,
    aimFovRatio: 0.78,
    hasScopeOverlay: false,
    recoilForce: 0.085,
    accentColor: '#94a3b8',
    hexColor: 0xcbd5e1,
    tracerColor: 0xfef08a,
  },
  mp7: {
    id: 'mp7',
    name: 'MP7A1 SMG',
    shortLabel: 'MP7',
    caliber: '4.6×30mm',
    slot: 3,
    fireMode: 'auto',
    fireDelay: 0.066,
    bulletsPerShot: 1,
    spreadAngleDeg: 2.0,
    projectileSpeed: 148,
    projectileGravity: 0,
    damage: 18,
    explosionRadius: 0,
    magSize: 40,
    maxReserve: 240,
    startReserve: 200,
    reloadTime: 1.4,
    aimFovRatio: 0.74,
    hasScopeOverlay: false,
    recoilForce: 0.072,
    accentColor: '#38bdf8',
    hexColor: 0x38bdf8,
    tracerColor: 0xfef08a,
  },
  m870: {
    id: 'm870',
    name: 'M870 Breacher',
    shortLabel: 'M870',
    caliber: '12-Gauge',
    slot: 4,
    fireMode: 'semi',
    fireDelay: 0.76,
    bulletsPerShot: 7,
    spreadAngleDeg: 5.8,
    projectileSpeed: 125,
    projectileGravity: 0,
    damage: 17,
    explosionRadius: 0,
    magSize: 6,
    maxReserve: 42,
    startReserve: 30,
    reloadTime: 2.0,
    aimFovRatio: 0.8,
    hasScopeOverlay: false,
    recoilForce: 0.34,
    accentColor: '#10b981',
    hexColor: 0x34d399,
    tracerColor: 0xfdba74,
  },
  m24: {
    id: 'm24',
    name: 'M24 Marksman',
    shortLabel: 'M24',
    caliber: '7.62mm NATO',
    slot: 5,
    fireMode: 'semi',
    fireDelay: 1.1,
    bulletsPerShot: 1,
    spreadAngleDeg: 0.1,
    projectileSpeed: 245,
    projectileGravity: 0,
    damage: 105,
    explosionRadius: 0,
    magSize: 5,
    maxReserve: 30,
    startReserve: 25,
    reloadTime: 2.25,
    aimFovRatio: 0.28,
    hasScopeOverlay: true,
    recoilForce: 0.42,
    accentColor: '#f59e0b',
    hexColor: 0xf59e0b,
    tracerColor: 0xfffbeb,
  },
  m32: {
    id: 'm32',
    name: 'M32 MGL',
    shortLabel: 'M32',
    caliber: '40mm HE',
    slot: 6,
    fireMode: 'semi',
    fireDelay: 0.82,
    bulletsPerShot: 1,
    spreadAngleDeg: 0.75,
    projectileSpeed: 40,
    projectileGravity: 15.0,
    damage: 125,
    explosionRadius: 6.5,
    magSize: 6,
    maxReserve: 30,
    startReserve: 24,
    reloadTime: 2.4,
    aimFovRatio: 0.78,
    hasScopeOverlay: false,
    recoilForce: 0.38,
    accentColor: '#f97316',
    hexColor: 0xf97316,
    tracerColor: 0xfb923c,
  },
};

export type AttachmentSlot = 'muzzle' | 'optic' | 'magazine';
export type MuzzleAttachmentId = 'none' | 'suppressor' | 'compensator' | 'heavy_barrel';
export type OpticAttachmentId = 'none' | 'reflex' | 'acog' | 'thermal_holo';
export type MagazineAttachmentId = 'none' | 'extended' | 'fastmag' | 'ap_rounds';
export type AttachmentId = MuzzleAttachmentId | OpticAttachmentId | MagazineAttachmentId;

export type SkillId =
  | 'vitality_plates'
  | 'sleight_of_hand'
  | 'sprinter_rig'
  | 'tactical_grapple'
  | 'bounty_hunter';

export interface SkillSpec {
  id: SkillId;
  name: string;
  category: 'survivability' | 'weapons' | 'mobility' | 'tactical' | 'economy';
  coinCost: number;
  summary: string;
  effectLabel: string;
}

export interface WeaponUnlockRequirement {
  weaponId: WeaponId;
  starter: boolean;
  requiredXpLevel: number | null;
  coinCost: number;
  unlockHint: string;
}

export interface PlayerEconomyHud {
  coins: number;
  xp: number;
  level: number;
  currentLevelXp: number;
  xpForNextLevel: number;
  levelProgressRatio: number;
  matchCoinsEarned: number;
  matchXpEarned: number;
  unlockedSkills: SkillId[];
  unlockedSpecialAttachments: AttachmentId[];
}

export interface WeaponAttachmentLoadout {
  muzzle: MuzzleAttachmentId;
  optic: OpticAttachmentId;
  magazine: MagazineAttachmentId;
}

export type WeaponAttachmentMap = Record<WeaponId, WeaponAttachmentLoadout>;

export interface ResolvedWeaponStats extends WeaponSpec {
  suppressed: boolean;
  alertRadius: number;
  adsSpreadMult: number;
  muzzleFlashScale: number;
  armorPiercing: boolean;
  thermalOptic: boolean;
  attachmentTags: string[];
}

export interface WeaponHudState {
  id: WeaponId;
  name: string;
  shortLabel: string;
  caliber: string;
  slot: number;
  owned: boolean;
  ammo: number;
  magSize: number;
  reserveAmmo: number;
  isReloading: boolean;
  reloadProgress: number;
  accentColor: string;
  attachments: WeaponAttachmentLoadout;
  attachmentTags: string[];
  suppressed: boolean;
}

export type TacticalPingKind = 'enemy' | 'loot' | 'objective' | 'location';

export interface TacticalPingHud {
  id: number;
  kind: TacticalPingKind;
  label: string;
  sublabel: string;
  worldX: number;
  worldZ: number;
  screenX: number;
  screenY: number;
  offscreen: boolean;
  edgeAngleDeg: number;
  distance: number;
  ttlRatio: number;
  squadAck: string;
  createdAt: number;
  expiresAt: number;
}

export interface MinimapPingMarker {
  id: number;
  kind: TacticalPingKind;
  label: string;
  worldX: number;
  worldZ: number;
  distance: number;
  createdAt: number;
  expiresAt: number;
  opacity: number;
  pulsePhase: number;
  remainingRatio: number;
}

export interface SquadMemberHud {
  id: string;
  callsign: string;
  role: string;
  accentColor: string;
  x: number;
  z: number;
  screenX: number;
  screenY: number;
  visible: boolean;
  distance: number;
  orderText: string;
}

export interface WeaponInspectHud {
  active: boolean;
  progress: number;
  stageLabel: string;
  canInspect: boolean;
  rpm: number;
  damage: number;
  fireModeLabel: string;
}

export interface CompassBlip {
  id: string;
  angleDeg: number;
  distance: number;
  kind: 'enemy' | 'pickup' | 'objective' | 'ping';
  alerted?: boolean;
  pingKind?: TacticalPingKind;
  label?: string;
}

export interface HudToast {
  id: number;
  title: string;
  subtitle: string;
  accent: 'sky' | 'emerald' | 'amber' | 'rose';
}

export interface CombatFeedEntry {
  id: number;
  enemyType: EnemyType | 'objective';
  enemyLabel: string;
  weaponId: WeaponId | TacticalGearId;
  weaponName: string;
  comboCount: number;
  comboLabel?: string;
  headshot?: boolean;
  timeSec: number;
}

export interface DamageIndicator {
  id: number;
  angleDeg: number;
  alpha: number;
}

export interface MinimapRect {
  minX: number;
  maxX: number;
  minZ: number;
  maxZ: number;
  kind: 'elevated' | 'cover' | 'wall' | 'road' | 'lz' | 'building';
}

export interface TacticalMapMarker {
  id: string;
  label: string;
  x: number;
  z: number;
  kind: 'insert' | 'objective' | 'supply' | 'extract';
}

export interface MinimapPickup {
  id: string;
  type: PickupType;
  x: number;
  z: number;
  label: string;
}

export interface MapCalloutZone {
  id: string;
  name: string;
  minX: number;
  maxX: number;
  minZ: number;
  maxZ: number;
  centerX: number;
  centerZ: number;
  tacticalTip: string;
  threatLevel: 'low' | 'medium' | 'high';
}

export interface MinimapLayout {
  bounds: { minX: number; maxX: number; minZ: number; maxZ: number };
  rects: MinimapRect[];
  ramps: { minX: number; maxX: number; minZ: number; maxZ: number }[];
  tacticalMarkers: TacticalMapMarker[];
  activePings?: MinimapPingMarker[];
  callouts?: MapCalloutZone[];
  alliedSpawn?: { x: number; z: number; label: string };
  hostileSpawn?: { x: number; z: number; label: string };
}

export interface MinimapEnemy {
  id: string;
  type: EnemyType;
  x: number;
  z: number;
  alerted: boolean;
}

export interface MissionObjectiveHud {
  id: string;
  title: string;
  detail: string;
  sectorTag: string;
  completed: boolean;
  active: boolean;
  progressText?: string;
  progressRatio?: number;
}

export interface RadioCommsState {
  speaker: string;
  message: string;
  alpha: number;
}

export interface GrappleHudState {
  active: boolean;
  ready: boolean;
  cooldownRatio: number;
  targetValid: boolean;
  targetDistance: number;
}

export interface HighlightEvent {
  id: number;
  title: string;
  detail: string;
  timeSec: number;
  weaponName: string;
  thumbnailDataUrl?: string;
}

export interface MatchStats {
  elapsedSeconds: number;
  enemiesKilled: number;
  totalEnemies: number;
  headshots: number;
  damageDealt?: number;
  damageTaken?: number;
  killsByType: Record<EnemyType, number>;
  shotsFired: number;
  shotsHit: number;
  pickupsCollected: number;
  objectivesCompleted: number;
  totalObjectives: number;
  highlights?: HighlightEvent[];
}

export type KillstreakId = 'uav' | 'ammo_restock' | 'overdrive';

export interface KillstreakSpec {
  id: KillstreakId;
  name: string;
  shortLabel: string;
  requiredKills: number;
  durationSec: number;
  keyHint: string;
  accentColor: string;
  description: string;
}

export const KILLSTREAK_ORDER: KillstreakId[] = ['uav', 'ammo_restock', 'overdrive'];

export const KILLSTREAK_SPECS: Record<KillstreakId, KillstreakSpec> = {
  uav: {
    id: 'uav',
    name: 'UAV Radar Sweep',
    shortLabel: 'UAV',
    requiredKills: 3,
    durationSec: 18,
    keyHint: '7',
    accentColor: '#38bdf8',
    description: 'Reveals all hostiles theater-wide on Tactical Radar & Compass for 18s',
  },
  ammo_restock: {
    id: 'ammo_restock',
    name: 'Tactical Resupply',
    shortLabel: 'AMMO',
    requiredKills: 5,
    durationSec: 12,
    keyHint: '8',
    accentColor: '#f59e0b',
    description: 'Refills all ammo, gear & +35 HP with 12s rapid-reload handling',
  },
  overdrive: {
    id: 'overdrive',
    name: 'Combat Overdrive',
    shortLabel: 'SURGE',
    requiredKills: 7,
    durationSec: 15,
    keyHint: '9',
    accentColor: '#10b981',
    description: '40% damage reduction, +22% speed, +15% fire rate & squad surge for 15s',
  },
};

export interface KillstreakSlotHud {
  id: KillstreakId;
  name: string;
  shortLabel: string;
  requiredKills: number;
  keyHint: string;
  accentColor: string;
  status: 'locked' | 'ready' | 'active';
  progressRatio: number;
  activeRemainingSec: number;
  activeDurationSec: number;
  activeRatio: number;
}

export interface KillstreakHudState {
  currentStreak: number;
  bestStreak: number;
  nextThreshold: number | null;
  uavActive: boolean;
  uavSweepAngleDeg: number;
  ammoBoostActive: boolean;
  overdriveActive: boolean;
  hasReadyReward: boolean;
  slots: KillstreakSlotHud[];
}

export interface SavedCheckpointData {
  missionId: string;
  checkpointIndex: number;
  sectorName: string;
  checkpointCleared: boolean;
  relayDestroyed: boolean;
  depotCleared: boolean;
  jetpackUnlocked: boolean;
  activeWeapon: WeaponId;
  selectedGear: TacticalGearId;
  elapsedSeconds: number;
  enemiesKilled: number;
  headshots: number;
  shotsFired: number;
  shotsHit: number;
  pickupsCollected: number;
  savedAt: string;
}

export interface MissionCompletionRecord {
  missionId: string;
  completed: boolean;
  completions: number;
  bestTimeSeconds: number | null;
  bestAccuracyPct: number;
  bestKillstreak: number;
  bestHeadshots: number;
  lastCompletedAt: string | null;
}

export interface MissionProgressSummary {
  missionId: string;
  completed: boolean;
  completions: number;
  bestTimeSeconds: number | null;
  bestAccuracyPct: number;
  bestKillstreak: number;
  bestHeadshots: number;
  unlockedWeapons: WeaponId[];
  jetpackUnlocked: boolean;
  savedCheckpoint: SavedCheckpointData | null;
  weaponAttachments: WeaponAttachmentMap;
  coins: number;
  xp: number;
  level: number;
  currentLevelXp: number;
  xpForNextLevel: number;
  unlockedSkills: SkillId[];
  unlockedSpecialAttachments: AttachmentId[];
}

export interface TdmMatchHudState {
  active: boolean;
  alphaScore: number;
  bravoScore: number;
  scoreLimit: number;
  remainingSeconds: number;
  playerKills: number;
  playerDeaths: number;
  respawnRemainingSec: number;
  spawnProtectionActive: boolean;
  difficulty: BotDifficulty;
  winner: 'alpha' | 'bravo' | 'draw' | null;
}

export interface HudSnapshot {
  phase: GamePhase;
  gameMode: GameMode;
  tdm: TdmMatchHudState;
  economy: PlayerEconomyHud;
  pointerLocked: boolean;
  health: number;
  maxHealth: number;
  stance: PlayerStance;
  slideCooldownRatio?: number;
  canVault?: boolean;
  jetpackUnlocked: boolean;
  jetpackFuel: number;
  jetpackActive: boolean;
  grapple: GrappleHudState;
  selectedGear: TacticalGearId;
  tacticalGear: TacticalGearSlotHud[];
  backpack: TacticalBackpackHudState;
  weather: WeatherHudState;
  flashGlareAlpha: number;
  inSmokeScreen: boolean;
  sniperWarningAlpha: number;
  shieldBlockedAlpha: number;
  activeWeapon: WeaponId;
  weapons: WeaponHudState[];
  weaponInspect: WeaponInspectHud;
  tacticalPings: TacticalPingHud[];
  squadMembers: SquadMemberHud[];
  killstreak: KillstreakHudState;
  progress: MissionProgressSummary;
  isAiming: boolean;
  sniperScopeActive: boolean;
  pointingAtEnemy: boolean;
  crosshairSpread: number;
  hitMarkerAlpha: number;
  hitMarkerHeadshot: boolean;
  damageFlashAlpha: number;
  damageIndicators: DamageIndicator[];
  playerYawDeg: number;
  playerPos: { x: number; y: number; z: number };
  currentCallout?: string;
  compassBlips: CompassBlip[];
  minimapLayout: MinimapLayout;
  minimapEnemies: MinimapEnemy[];
  minimapPickups?: MinimapPickup[];
  minimapObjective: { x: number; z: number; label: string } | null;
  combatFeed: CombatFeedEntry[];
  comboCount: number;
  comboTimerRatio: number;
  missionId: MissionId;
  missionCode: string;
  missionTitle: string;
  missionLocation: string;
  missionNarrative: string;
  difficultyLabel: string;
  levelTheme: LevelTheme;
  routeSummary: string;
  forceProfile: {
    infantryTitle: string;
    infantrySub: string;
    airTitle: string;
    airSub: string;
    fortTitle: string;
    fortSub: string;
  };
  sectorName: string;
  checkpointReached: number;
  objectives: MissionObjectiveHud[];
  relayHealthRatio: number | null;
  radioComms: RadioCommsState | null;
  enemiesKilled: number;
  totalEnemies: number;
  timeOfDayLabel: string;
  isNight: boolean;
  stats: MatchStats;
  toasts: HudToast[];
}
