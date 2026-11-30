import {
  createDefaultWeaponAttachments,
  sanitizeWeaponLoadout,
} from './attachments';
import {
  SKILL_CATALOG,
  SKILL_ORDER,
  SPECIAL_ATTACHMENT_IDS,
  STARTING_COINS,
  WEAPON_UNLOCK_REQUIREMENTS,
  computeLevelFromXp,
  getAttachmentCoinCost,
  getWeaponsUnlockedByLevel,
  isSpecialAttachment,
} from './progression';
import {
  TACTICAL_GEAR_ORDER,
  WEAPON_ORDER,
  type AttachmentId,
  type AttachmentSlot,
  type MissionCompletionRecord,
  type MissionProgressSummary,
  type PlayerEconomyHud,
  type SavedCheckpointData,
  type SkillId,
  type TacticalGearId,
  type WeaponAttachmentLoadout,
  type WeaponAttachmentMap,
  type WeaponId,
} from './types';

const STORAGE_KEY = 'fps_levels_mission_progress_v1';
const DEFAULT_MISSION_ID = 'mission_01';
const BASE_WEAPONS: WeaponId[] = ['m4a1', 'm9'];

interface PersistedStateV1 {
  version: 1;
  unlockedWeapons: WeaponId[];
  jetpackUnlocked: boolean;
  missions: Record<string, MissionCompletionRecord>;
  checkpoints: Record<string, SavedCheckpointData>;
  weaponAttachments: WeaponAttachmentMap;
  coins: number;
  xp: number;
  unlockedSkills: SkillId[];
  unlockedSpecialAttachments: AttachmentId[];
}

function isWeaponId(val: unknown): val is WeaponId {
  return typeof val === 'string' && (WEAPON_ORDER as string[]).includes(val);
}

function isGearId(val: unknown): val is TacticalGearId {
  return typeof val === 'string' && (TACTICAL_GEAR_ORDER as string[]).includes(val);
}

function createEmptyMissionRecord(missionId: string): MissionCompletionRecord {
  return {
    missionId,
    completed: false,
    completions: 0,
    bestTimeSeconds: null,
    bestAccuracyPct: 0,
    bestKillstreak: 0,
    bestHeadshots: 0,
    lastCompletedAt: null,
  };
}

function createDefaultState(): PersistedStateV1 {
  return {
    version: 1,
    unlockedWeapons: [...BASE_WEAPONS],
    jetpackUnlocked: false,
    missions: {
      [DEFAULT_MISSION_ID]: createEmptyMissionRecord(DEFAULT_MISSION_ID),
    },
    checkpoints: {},
    weaponAttachments: createDefaultWeaponAttachments(),
    coins: STARTING_COINS,
    xp: 0,
    unlockedSkills: [],
    unlockedSpecialAttachments: [],
  };
}

function sanitizeSkills(raw: unknown): SkillId[] {
  const set = new Set<SkillId>();
  if (Array.isArray(raw)) {
    for (const item of raw) {
      if (typeof item === 'string' && (SKILL_ORDER as string[]).includes(item)) {
        set.add(item as SkillId);
      }
    }
  }
  return SKILL_ORDER.filter((id) => set.has(id));
}

function sanitizeSpecialAttachments(raw: unknown): AttachmentId[] {
  const set = new Set<AttachmentId>();
  if (Array.isArray(raw)) {
    for (const item of raw) {
      if (typeof item === 'string' && (SPECIAL_ATTACHMENT_IDS as string[]).includes(item)) {
        set.add(item as AttachmentId);
      }
    }
  }
  return SPECIAL_ATTACHMENT_IDS.filter((id) => set.has(id));
}

function sanitizeWeaponAttachmentsMap(raw: unknown): WeaponAttachmentMap {
  const defaults = createDefaultWeaponAttachments();
  if (!raw || typeof raw !== 'object') return defaults;
  const obj = raw as Record<string, unknown>;
  for (const id of WEAPON_ORDER) {
    if (obj[id]) {
      defaults[id] = sanitizeWeaponLoadout(id, obj[id]);
    }
  }
  return defaults;
}

function sanitizeUnlockedWeapons(raw: unknown): WeaponId[] {
  const set = new Set<WeaponId>(BASE_WEAPONS);
  if (Array.isArray(raw)) {
    for (const item of raw) {
      if (isWeaponId(item)) set.add(item);
    }
  }
  return WEAPON_ORDER.filter((id) => set.has(id));
}

function sanitizeCheckpoint(missionId: string, raw: unknown): SavedCheckpointData | null {
  if (!raw || typeof raw !== 'object') return null;
  const obj = raw as Record<string, unknown>;
  const checkpointIndex =
    typeof obj.checkpointIndex === 'number' && Number.isFinite(obj.checkpointIndex)
      ? Math.max(0, Math.min(2, Math.floor(obj.checkpointIndex)))
      : 0;

  if (checkpointIndex <= 0 && !obj.checkpointCleared && !obj.relayDestroyed && !obj.depotCleared) {
    return null;
  }

  return {
    missionId,
    checkpointIndex,
    sectorName:
      typeof obj.sectorName === 'string' && obj.sectorName.trim().length > 0
        ? obj.sectorName
        : `Checkpoint ${checkpointIndex}`,
    checkpointCleared: Boolean(obj.checkpointCleared),
    relayDestroyed: Boolean(obj.relayDestroyed),
    depotCleared: Boolean(obj.depotCleared),
    jetpackUnlocked: Boolean(obj.jetpackUnlocked),
    activeWeapon: isWeaponId(obj.activeWeapon) ? obj.activeWeapon : 'm4a1',
    selectedGear: isGearId(obj.selectedGear) ? obj.selectedGear : 'frag',
    elapsedSeconds:
      typeof obj.elapsedSeconds === 'number' && Number.isFinite(obj.elapsedSeconds)
        ? Math.max(0, obj.elapsedSeconds)
        : 0,
    enemiesKilled:
      typeof obj.enemiesKilled === 'number' && Number.isFinite(obj.enemiesKilled)
        ? Math.max(0, Math.floor(obj.enemiesKilled))
        : 0,
    headshots:
      typeof obj.headshots === 'number' && Number.isFinite(obj.headshots)
        ? Math.max(0, Math.floor(obj.headshots))
        : 0,
    shotsFired:
      typeof obj.shotsFired === 'number' && Number.isFinite(obj.shotsFired)
        ? Math.max(0, Math.floor(obj.shotsFired))
        : 0,
    shotsHit:
      typeof obj.shotsHit === 'number' && Number.isFinite(obj.shotsHit)
        ? Math.max(0, Math.floor(obj.shotsHit))
        : 0,
    pickupsCollected:
      typeof obj.pickupsCollected === 'number' && Number.isFinite(obj.pickupsCollected)
        ? Math.max(0, Math.floor(obj.pickupsCollected))
        : 0,
    savedAt: typeof obj.savedAt === 'string' ? obj.savedAt : new Date().toISOString(),
  };
}

function sanitizeMissionRecord(missionId: string, raw: unknown): MissionCompletionRecord {
  const base = createEmptyMissionRecord(missionId);
  if (!raw || typeof raw !== 'object') return base;
  const obj = raw as Record<string, unknown>;
  return {
    missionId,
    completed: Boolean(obj.completed),
    completions:
      typeof obj.completions === 'number' && Number.isFinite(obj.completions)
        ? Math.max(0, Math.floor(obj.completions))
        : 0,
    bestTimeSeconds:
      typeof obj.bestTimeSeconds === 'number' && Number.isFinite(obj.bestTimeSeconds) && obj.bestTimeSeconds > 0
        ? obj.bestTimeSeconds
        : null,
    bestAccuracyPct:
      typeof obj.bestAccuracyPct === 'number' && Number.isFinite(obj.bestAccuracyPct)
        ? Math.max(0, Math.min(100, Math.round(obj.bestAccuracyPct)))
        : 0,
    bestKillstreak:
      typeof obj.bestKillstreak === 'number' && Number.isFinite(obj.bestKillstreak)
        ? Math.max(0, Math.floor(obj.bestKillstreak))
        : 0,
    bestHeadshots:
      typeof obj.bestHeadshots === 'number' && Number.isFinite(obj.bestHeadshots)
        ? Math.max(0, Math.floor(obj.bestHeadshots))
        : 0,
    lastCompletedAt: typeof obj.lastCompletedAt === 'string' ? obj.lastCompletedAt : null,
  };
}

export class MissionProgressService {
  private state: PersistedStateV1;

  constructor() {
    this.state = this.loadFromStorage();
  }

  private loadFromStorage(): PersistedStateV1 {
    if (typeof window === 'undefined' || !window.localStorage) {
      return createDefaultState();
    }
    try {
      const rawText = window.localStorage.getItem(STORAGE_KEY);
      if (!rawText) return createDefaultState();
      const parsed = JSON.parse(rawText) as Record<string, unknown>;
      if (!parsed || typeof parsed !== 'object') return createDefaultState();

      const missions: Record<string, MissionCompletionRecord> = {
        [DEFAULT_MISSION_ID]: createEmptyMissionRecord(DEFAULT_MISSION_ID),
      };
      if (parsed.missions && typeof parsed.missions === 'object') {
        for (const [mId, rec] of Object.entries(parsed.missions as Record<string, unknown>)) {
          missions[mId] = sanitizeMissionRecord(mId, rec);
        }
      }

      const checkpoints: Record<string, SavedCheckpointData> = {};
      if (parsed.checkpoints && typeof parsed.checkpoints === 'object') {
        for (const [mId, cp] of Object.entries(parsed.checkpoints as Record<string, unknown>)) {
          const clean = sanitizeCheckpoint(mId, cp);
          if (clean) checkpoints[mId] = clean;
        }
      }

      const coins =
        typeof parsed.coins === 'number' && Number.isFinite(parsed.coins)
          ? Math.max(0, Math.floor(parsed.coins))
          : STARTING_COINS;
      const xp =
        typeof parsed.xp === 'number' && Number.isFinite(parsed.xp)
          ? Math.max(0, Math.floor(parsed.xp))
          : 0;
      const levelInfo = computeLevelFromXp(xp);
      const levelWeapons = getWeaponsUnlockedByLevel(levelInfo.level);

      return {
        version: 1,
        unlockedWeapons: sanitizeUnlockedWeapons([
          ...(Array.isArray(parsed.unlockedWeapons) ? parsed.unlockedWeapons : []),
          ...levelWeapons,
        ]),
        jetpackUnlocked: Boolean(parsed.jetpackUnlocked),
        missions,
        checkpoints,
        weaponAttachments: sanitizeWeaponAttachmentsMap(parsed.weaponAttachments),
        coins,
        xp,
        unlockedSkills: sanitizeSkills(parsed.unlockedSkills),
        unlockedSpecialAttachments: sanitizeSpecialAttachments(parsed.unlockedSpecialAttachments),
      };
    } catch {
      return createDefaultState();
    }
  }

  private persist(): void {
    if (typeof window === 'undefined' || !window.localStorage) return;
    try {
      window.localStorage.setItem(STORAGE_KEY, JSON.stringify(this.state));
    } catch {
      // Ignore storage quota or private-mode security errors
    }
  }

  public getUnlockedWeapons(): WeaponId[] {
    return [...this.state.unlockedWeapons];
  }

  public isJetpackUnlocked(): boolean {
    return this.state.jetpackUnlocked;
  }

  public unlockWeapon(weaponId: WeaponId): boolean {
    if (this.state.unlockedWeapons.includes(weaponId)) return false;
    this.state.unlockedWeapons = sanitizeUnlockedWeapons([...this.state.unlockedWeapons, weaponId]);
    this.persist();
    return true;
  }

  public unlockJetpack(): boolean {
    if (this.state.jetpackUnlocked) return false;
    this.state.jetpackUnlocked = true;
    this.persist();
    return true;
  }

  public getWeaponAttachments(): WeaponAttachmentMap {
    const clone = createDefaultWeaponAttachments();
    for (const id of WEAPON_ORDER) {
      clone[id] = { ...this.state.weaponAttachments[id] };
    }
    return clone;
  }

  public getCoins(): number {
    return this.state.coins;
  }

  public getXp(): number {
    return this.state.xp;
  }

  public getUnlockedSkills(): SkillId[] {
    return [...this.state.unlockedSkills];
  }

  public hasSkill(skillId: SkillId): boolean {
    return this.state.unlockedSkills.includes(skillId);
  }

  public getUnlockedSpecialAttachments(): AttachmentId[] {
    return [...this.state.unlockedSpecialAttachments];
  }

  public isAttachmentUnlocked(attachmentId: AttachmentId): boolean {
    if (!isSpecialAttachment(attachmentId)) return true;
    return this.state.unlockedSpecialAttachments.includes(attachmentId);
  }

  public addReward(
    coinsDelta: number,
    xpDelta: number,
  ): {
    coinsAdded: number;
    xpAdded: number;
    leveledUp: boolean;
    previousLevel: number;
    newLevel: number;
    newlyUnlockedWeapons: WeaponId[];
  } {
    const coinsAdded = Math.max(0, Math.round(coinsDelta));
    const xpAdded = Math.max(0, Math.round(xpDelta));
    const prevLevel = computeLevelFromXp(this.state.xp).level;

    this.state.coins += coinsAdded;
    this.state.xp += xpAdded;

    const nextInfo = computeLevelFromXp(this.state.xp);
    const leveledUp = nextInfo.level > prevLevel;
    const newlyUnlockedWeapons: WeaponId[] = [];

    for (const wId of getWeaponsUnlockedByLevel(nextInfo.level)) {
      if (!this.state.unlockedWeapons.includes(wId)) {
        this.state.unlockedWeapons = sanitizeUnlockedWeapons([...this.state.unlockedWeapons, wId]);
        newlyUnlockedWeapons.push(wId);
      }
    }

    if (coinsAdded > 0 || xpAdded > 0 || newlyUnlockedWeapons.length > 0) {
      this.persist();
    }

    return {
      coinsAdded,
      xpAdded,
      leveledUp,
      previousLevel: prevLevel,
      newLevel: nextInfo.level,
      newlyUnlockedWeapons,
    };
  }

  public purchaseWeapon(weaponId: WeaponId): { ok: boolean; reason?: string } {
    if (this.state.unlockedWeapons.includes(weaponId)) {
      return { ok: false, reason: 'Already unlocked' };
    }
    const req = WEAPON_UNLOCK_REQUIREMENTS[weaponId];
    if (!req || req.coinCost <= 0) {
      return { ok: false, reason: 'Cannot purchase' };
    }
    if (this.state.coins < req.coinCost) {
      return { ok: false, reason: 'Not enough coins' };
    }
    this.state.coins -= req.coinCost;
    this.state.unlockedWeapons = sanitizeUnlockedWeapons([...this.state.unlockedWeapons, weaponId]);
    this.persist();
    return { ok: true };
  }

  public purchaseSpecialAttachment(attachmentId: AttachmentId): { ok: boolean; reason?: string } {
    if (!isSpecialAttachment(attachmentId)) {
      return { ok: true };
    }
    if (this.state.unlockedSpecialAttachments.includes(attachmentId)) {
      return { ok: false, reason: 'Already unlocked' };
    }
    const cost = getAttachmentCoinCost(attachmentId);
    if (this.state.coins < cost) {
      return { ok: false, reason: 'Not enough coins' };
    }
    this.state.coins -= cost;
    this.state.unlockedSpecialAttachments = sanitizeSpecialAttachments([
      ...this.state.unlockedSpecialAttachments,
      attachmentId,
    ]);
    this.persist();
    return { ok: true };
  }

  public purchaseSkill(skillId: SkillId): { ok: boolean; reason?: string } {
    if (this.state.unlockedSkills.includes(skillId)) {
      return { ok: false, reason: 'Already unlocked' };
    }
    const spec = SKILL_CATALOG[skillId];
    if (!spec) return { ok: false, reason: 'Unknown skill' };
    if (this.state.coins < spec.coinCost) {
      return { ok: false, reason: 'Not enough coins' };
    }
    this.state.coins -= spec.coinCost;
    this.state.unlockedSkills = sanitizeSkills([...this.state.unlockedSkills, skillId]);
    this.persist();
    return { ok: true };
  }

  public getEconomySnapshot(matchCoinsEarned = 0, matchXpEarned = 0): PlayerEconomyHud {
    const lvl = computeLevelFromXp(this.state.xp);
    return {
      coins: this.state.coins,
      xp: this.state.xp,
      level: lvl.level,
      currentLevelXp: lvl.currentLevelXp,
      xpForNextLevel: lvl.xpForNextLevel,
      levelProgressRatio: lvl.levelProgressRatio,
      matchCoinsEarned,
      matchXpEarned,
      unlockedSkills: [...this.state.unlockedSkills],
      unlockedSpecialAttachments: [...this.state.unlockedSpecialAttachments],
    };
  }

  public setWeaponAttachment(
    weaponId: WeaponId,
    slot: AttachmentSlot,
    attachmentId: AttachmentId,
  ): WeaponAttachmentLoadout {
    const current = this.state.weaponAttachments[weaponId] ?? sanitizeWeaponLoadout(weaponId, null);
    if (isSpecialAttachment(attachmentId) && !this.isAttachmentUnlocked(attachmentId)) {
      return { ...current };
    }
    const updated = sanitizeWeaponLoadout(weaponId, {
      ...current,
      [slot]: attachmentId,
    });
    this.state.weaponAttachments[weaponId] = updated;
    this.persist();
    return { ...updated };
  }

  public getSavedCheckpoint(missionId = DEFAULT_MISSION_ID): SavedCheckpointData | null {
    const cp = this.state.checkpoints[missionId];
    return cp ? { ...cp } : null;
  }

  public saveCheckpoint(data: Omit<SavedCheckpointData, 'savedAt'>): SavedCheckpointData {
    const clean = sanitizeCheckpoint(data.missionId, {
      ...data,
      savedAt: new Date().toISOString(),
    });
    if (clean) {
      this.state.checkpoints[data.missionId] = clean;
      if (clean.jetpackUnlocked) {
        this.state.jetpackUnlocked = true;
      }
      this.persist();
      return { ...clean };
    }
    return {
      ...data,
      savedAt: new Date().toISOString(),
    };
  }

  public clearCheckpoint(missionId = DEFAULT_MISSION_ID): void {
    if (this.state.checkpoints[missionId]) {
      delete this.state.checkpoints[missionId];
      this.persist();
    }
  }

  public updateBestKillstreak(missionId: string, streak: number): void {
    const rec = this.state.missions[missionId] ?? createEmptyMissionRecord(missionId);
    if (streak > rec.bestKillstreak) {
      rec.bestKillstreak = Math.floor(streak);
      this.state.missions[missionId] = rec;
      this.persist();
    }
  }

  public recordMissionCompletion(opts: {
    missionId: string;
    elapsedSeconds: number;
    accuracyPct: number;
    bestKillstreak: number;
    headshots?: number;
  }): MissionCompletionRecord {
    const rec = this.state.missions[opts.missionId] ?? createEmptyMissionRecord(opts.missionId);
    rec.completed = true;
    rec.completions += 1;
    if (rec.bestTimeSeconds === null || opts.elapsedSeconds < rec.bestTimeSeconds) {
      rec.bestTimeSeconds = Math.max(1, Math.round(opts.elapsedSeconds));
    }
    if (opts.accuracyPct > rec.bestAccuracyPct) {
      rec.bestAccuracyPct = Math.max(0, Math.min(100, Math.round(opts.accuracyPct)));
    }
    if (opts.bestKillstreak > rec.bestKillstreak) {
      rec.bestKillstreak = Math.floor(opts.bestKillstreak);
    }
    if (typeof opts.headshots === 'number' && opts.headshots > rec.bestHeadshots) {
      rec.bestHeadshots = Math.floor(opts.headshots);
    }
    rec.lastCompletedAt = new Date().toISOString();
    this.state.missions[opts.missionId] = rec;
    // Clear active checkpoint after full mission completion
    delete this.state.checkpoints[opts.missionId];
    this.persist();
    return { ...rec };
  }

  public getMissionSummary(missionId = DEFAULT_MISSION_ID): MissionProgressSummary {
    const rec = this.state.missions[missionId] ?? createEmptyMissionRecord(missionId);
    const cp = this.state.checkpoints[missionId] ?? null;
    const lvl = computeLevelFromXp(this.state.xp);
    return {
      missionId,
      completed: rec.completed,
      completions: rec.completions,
      bestTimeSeconds: rec.bestTimeSeconds,
      bestAccuracyPct: rec.bestAccuracyPct,
      bestKillstreak: rec.bestKillstreak,
      bestHeadshots: rec.bestHeadshots,
      unlockedWeapons: [...this.state.unlockedWeapons],
      jetpackUnlocked: this.state.jetpackUnlocked,
      savedCheckpoint: cp ? { ...cp } : null,
      weaponAttachments: this.getWeaponAttachments(),
      coins: this.state.coins,
      xp: this.state.xp,
      level: lvl.level,
      currentLevelXp: lvl.currentLevelXp,
      xpForNextLevel: lvl.xpForNextLevel,
      unlockedSkills: [...this.state.unlockedSkills],
      unlockedSpecialAttachments: [...this.state.unlockedSpecialAttachments],
    };
  }

  public clearAll(): void {
    this.state = createDefaultState();
    if (typeof window !== 'undefined' && window.localStorage) {
      try {
        window.localStorage.removeItem(STORAGE_KEY);
      } catch {
        // ignore
      }
    }
  }
}

export const missionProgressService = new MissionProgressService();
