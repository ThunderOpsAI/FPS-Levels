import {
  KILLSTREAK_ORDER,
  KILLSTREAK_SPECS,
  type KillstreakHudState,
  type KillstreakId,
  type KillstreakSlotHud,
} from './types';

interface KillstreakSlotRuntime {
  id: KillstreakId;
  ready: boolean;
  activeRemaining: number;
  lastEarnedCycle: number;
}

export interface KillstreakKillResult {
  currentStreak: number;
  bestStreak: number;
  earned: KillstreakId[];
}

export interface KillstreakActivationResult {
  activated: boolean;
  id?: KillstreakId;
  reason?: string;
}

const STREAK_CYCLE_LENGTH = 7;

export class KillstreakController {
  private currentStreak = 0;
  private bestStreak = 0;
  private uavSweepAngleDeg = 0;
  private uavPingAccum = 0;
  private slots: Record<KillstreakId, KillstreakSlotRuntime>;

  constructor(initialBestStreak = 0) {
    this.bestStreak = Math.max(0, Math.floor(initialBestStreak));
    this.slots = this.createInitialSlots();
  }

  private createInitialSlots(): Record<KillstreakId, KillstreakSlotRuntime> {
    return {
      uav: { id: 'uav', ready: false, activeRemaining: 0, lastEarnedCycle: -1 },
      ammo_restock: { id: 'ammo_restock', ready: false, activeRemaining: 0, lastEarnedCycle: -1 },
      overdrive: { id: 'overdrive', ready: false, activeRemaining: 0, lastEarnedCycle: -1 },
    };
  }

  public setBestStreakFloor(best: number): void {
    if (best > this.bestStreak) {
      this.bestStreak = Math.floor(best);
    }
  }

  public getCurrentStreak(): number {
    return this.currentStreak;
  }

  public getBestStreak(): number {
    return this.bestStreak;
  }

  public resetLife(): void {
    this.currentStreak = 0;
    this.uavSweepAngleDeg = 0;
    this.uavPingAccum = 0;
    this.slots = this.createInitialSlots();
  }

  public recordKill(): KillstreakKillResult {
    this.currentStreak += 1;
    if (this.currentStreak > this.bestStreak) {
      this.bestStreak = this.currentStreak;
    }

    const cycleIndex = Math.floor((this.currentStreak - 1) / STREAK_CYCLE_LENGTH);
    const cycleKills = ((this.currentStreak - 1) % STREAK_CYCLE_LENGTH) + 1;
    const earned: KillstreakId[] = [];

    for (const id of KILLSTREAK_ORDER) {
      const spec = KILLSTREAK_SPECS[id];
      const slot = this.slots[id];
      if (cycleKills === spec.requiredKills && slot.lastEarnedCycle < cycleIndex) {
        slot.lastEarnedCycle = cycleIndex;
        slot.ready = true;
        earned.push(id);
      }
    }

    return {
      currentStreak: this.currentStreak,
      bestStreak: this.bestStreak,
      earned,
    };
  }

  public activate(id: KillstreakId): KillstreakActivationResult {
    const slot = this.slots[id];
    const spec = KILLSTREAK_SPECS[id];
    if (!slot.ready) {
      return {
        activated: false,
        reason: slot.activeRemaining > 0 ? `${spec.name} already active` : `Reach ${spec.requiredKills} streak`,
      };
    }

    slot.ready = false;
    slot.activeRemaining = spec.durationSec;
    if (id === 'uav') {
      this.uavPingAccum = 0;
    }
    return { activated: true, id };
  }

  public activateNextReady(): KillstreakActivationResult {
    // Prefer activating the highest-tier ready reward first, or whichever is ready
    for (let i = KILLSTREAK_ORDER.length - 1; i >= 0; i--) {
      const id = KILLSTREAK_ORDER[i];
      if (this.slots[id].ready) {
        return this.activate(id);
      }
    }
    return { activated: false, reason: 'No killstreak reward ready' };
  }

  /**
   * Advances active killstreak timers. Returns { uavPingTick, expiredIds }.
   */
  public update(dt: number): { uavPingTick: boolean; expiredIds: KillstreakId[] } {
    let uavPingTick = false;
    const expiredIds: KillstreakId[] = [];

    for (const id of KILLSTREAK_ORDER) {
      const slot = this.slots[id];
      if (slot.activeRemaining > 0) {
        slot.activeRemaining = Math.max(0, slot.activeRemaining - dt);
        if (slot.activeRemaining <= 0) {
          expiredIds.push(id);
        }
      }
    }

    if (this.isUavActive()) {
      this.uavSweepAngleDeg = (this.uavSweepAngleDeg + dt * 135) % 360;
      this.uavPingAccum += dt;
      if (this.uavPingAccum >= 2.6) {
        this.uavPingAccum = 0;
        uavPingTick = true;
      }
    }

    return { uavPingTick, expiredIds };
  }

  public isUavActive(): boolean {
    return this.slots.uav.activeRemaining > 0;
  }

  public isAmmoBoostActive(): boolean {
    return this.slots.ammo_restock.activeRemaining > 0;
  }

  public isOverdriveActive(): boolean {
    return this.slots.overdrive.activeRemaining > 0;
  }

  public getReloadSpeedMultiplier(): number {
    return this.isAmmoBoostActive() ? 1.45 : 1.0;
  }

  public getSpreadMultiplier(): number {
    return this.isAmmoBoostActive() ? 0.68 : 1.0;
  }

  public getIncomingDamageMultiplier(): number {
    return this.isOverdriveActive() ? 0.6 : 1.0;
  }

  public getMoveSpeedMultiplier(): number {
    return this.isOverdriveActive() ? 1.22 : 1.0;
  }

  public getFireRateMultiplier(): number {
    return this.isOverdriveActive() ? 1.15 : 1.0;
  }

  public getHudSnapshot(): KillstreakHudState {
    const cycleKills =
      this.currentStreak === 0
        ? 0
        : ((this.currentStreak - 1) % STREAK_CYCLE_LENGTH) + 1;

    let nextThreshold: number | null = null;
    for (const id of KILLSTREAK_ORDER) {
      const req = KILLSTREAK_SPECS[id].requiredKills;
      if (cycleKills < req) {
        nextThreshold = req;
        break;
      }
    }
    if (nextThreshold === null) {
      nextThreshold = KILLSTREAK_SPECS.uav.requiredKills;
    }

    const slots: KillstreakSlotHud[] = KILLSTREAK_ORDER.map((id) => {
      const spec = KILLSTREAK_SPECS[id];
      const runtime = this.slots[id];
      const status: KillstreakSlotHud['status'] =
        runtime.activeRemaining > 0 ? 'active' : runtime.ready ? 'ready' : 'locked';
      const progressRatio =
        status !== 'locked'
          ? 1
          : Math.max(0, Math.min(1, cycleKills / spec.requiredKills));
      const activeRatio =
        spec.durationSec > 0
          ? Math.max(0, Math.min(1, runtime.activeRemaining / spec.durationSec))
          : 0;

      return {
        id,
        name: spec.name,
        shortLabel: spec.shortLabel,
        requiredKills: spec.requiredKills,
        keyHint: spec.keyHint,
        accentColor: spec.accentColor,
        status,
        progressRatio,
        activeRemainingSec: runtime.activeRemaining,
        activeDurationSec: spec.durationSec,
        activeRatio,
      };
    });

    return {
      currentStreak: this.currentStreak,
      bestStreak: this.bestStreak,
      nextThreshold,
      uavActive: this.isUavActive(),
      uavSweepAngleDeg: this.uavSweepAngleDeg,
      ammoBoostActive: this.isAmmoBoostActive(),
      overdriveActive: this.isOverdriveActive(),
      hasReadyReward: slots.some((s) => s.status === 'ready'),
      slots,
    };
  }
}
