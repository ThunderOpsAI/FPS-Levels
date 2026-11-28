export type GamePhase = 'intro' | 'playing' | 'paused' | 'won' | 'lost';

export type WeaponId = 'blaster' | 'shotgun' | 'launcher';

export type ShootType = 'automatic' | 'manual' | 'charge';

export type PlayerStance = 'stand' | 'sprint' | 'crouch' | 'jetpack';

export type EnemyType = 'hoverbot' | 'turret';

export type PickupType = 'health' | 'jetpack' | 'shotgun' | 'launcher';

export interface WeaponSpec {
  id: WeaponId;
  name: string;
  slot: number;
  shootType: ShootType;
  delayBetweenShots: number;
  bulletsPerShot: number;
  spreadAngleDeg: number;
  damage: number;
  projectileSpeed: number;
  maxAmmo: number;
  ammoReloadRate: number;
  ammoReloadDelay: number;
  recoilForce: number;
  aimZoomRatio: number;
  maxChargeDuration: number;
  explosionRadius: number;
  accentColor: string;
  hexColor: number;
}

export const WEAPON_SPECS: Record<WeaponId, WeaponSpec> = {
  blaster: {
    id: 'blaster',
    name: 'Pulse Blaster',
    slot: 1,
    shootType: 'automatic',
    delayBetweenShots: 0.22,
    bulletsPerShot: 1,
    spreadAngleDeg: 1.0,
    damage: 26,
    projectileSpeed: 54,
    maxAmmo: 10,
    ammoReloadRate: 3.4,
    ammoReloadDelay: 1.15,
    recoilForce: 0.12,
    aimZoomRatio: 0.72,
    maxChargeDuration: 0,
    explosionRadius: 0,
    accentColor: '#38bdf8',
    hexColor: 0x38bdf8,
  },
  shotgun: {
    id: 'shotgun',
    name: 'Scatter Shotgun',
    slot: 2,
    shootType: 'manual',
    delayBetweenShots: 0.72,
    bulletsPerShot: 6,
    spreadAngleDeg: 6.8,
    damage: 18,
    projectileSpeed: 48,
    maxAmmo: 5,
    ammoReloadRate: 1.8,
    ammoReloadDelay: 1.4,
    recoilForce: 0.26,
    aimZoomRatio: 0.82,
    maxChargeDuration: 0,
    explosionRadius: 0,
    accentColor: '#34d399',
    hexColor: 0x34d399,
  },
  launcher: {
    id: 'launcher',
    name: 'Disc Launcher',
    slot: 3,
    shootType: 'charge',
    delayBetweenShots: 0.6,
    bulletsPerShot: 1,
    spreadAngleDeg: 0.4,
    damage: 95,
    projectileSpeed: 30,
    maxAmmo: 4,
    ammoReloadRate: 1.2,
    ammoReloadDelay: 1.6,
    recoilForce: 0.3,
    aimZoomRatio: 0.78,
    maxChargeDuration: 1.35,
    explosionRadius: 5.5,
    accentColor: '#fb923c',
    hexColor: 0xfb923c,
  },
};

export interface CompassBlip {
  id: string;
  angleDeg: number; // Relative to player look yaw (-180 to 180)
  distance: number;
  kind: 'enemy' | 'pickup' | 'objective';
  alerted?: boolean;
}

export interface ToastMessage {
  id: number;
  title: string;
  subtitle?: string;
  accent: 'sky' | 'emerald' | 'amber' | 'rose';
}

export interface WeaponHudState {
  id: WeaponId;
  name: string;
  slot: number;
  owned: boolean;
  ammo: number;
  maxAmmo: number;
  ammoRatio: number;
  isCooling: boolean;
  accentColor: string;
}

export interface GameStats {
  elapsedSeconds: number;
  enemiesKilled: number;
  totalEnemies: number;
  shotsFired: number;
  shotsHit: number;
  pickupsCollected: number;
}

export interface MinimapRect {
  minX: number;
  maxX: number;
  minZ: number;
  maxZ: number;
  kind: 'elevated' | 'cover' | 'wall';
}

export interface MinimapRamp {
  minX: number;
  maxX: number;
  minZ: number;
  maxZ: number;
}

export interface MinimapLayout {
  bounds: { minX: number; maxX: number; minZ: number; maxZ: number };
  rects: MinimapRect[];
  ramps: MinimapRamp[];
}

export interface MinimapEnemy {
  id: string;
  type: EnemyType;
  x: number;
  z: number;
  alerted: boolean;
}

export interface CombatFeedEntry {
  id: number;
  enemyType: EnemyType;
  enemyLabel: string;
  weaponId: WeaponId;
  weaponName: string;
  comboCount: number;
  comboLabel?: string;
  timeSec: number;
}

export interface DamageIndicator {
  id: number;
  angleDeg: number; // Relative to player heading (-180 to 180; 0 = front/top, +90 = right, -90 = left, ±180 = rear/bottom)
  alpha: number;
}

export interface HudSnapshot {
  phase: GamePhase;
  pointerLocked: boolean;
  health: number;
  maxHealth: number;
  stance: PlayerStance;
  jetpackUnlocked: boolean;
  jetpackFuel: number;
  jetpackActive: boolean;
  activeWeapon: WeaponId;
  weapons: WeaponHudState[];
  chargeRatio: number;
  isAiming: boolean;
  pointingAtEnemy: boolean;
  crosshairSpread: number;
  hitMarkerAlpha: number;
  damageFlashAlpha: number;
  damageIndicators: DamageIndicator[];
  playerYawDeg: number;
  playerPos: { x: number; y: number; z: number };
  compassBlips: CompassBlip[];
  minimapLayout: MinimapLayout;
  minimapEnemies: MinimapEnemy[];
  combatFeed: CombatFeedEntry[];
  comboCount: number;
  comboTimerRatio: number;
  enemiesKilled: number;
  totalEnemies: number;
  stats: GameStats;
  toasts: ToastMessage[];
}
