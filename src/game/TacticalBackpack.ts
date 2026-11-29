import {
  BACKPACK_SWAP_KEY_LABELS,
  BACKPACK_SWAP_KEY_ORDER,
  type BackpackSwapKeyCode,
  type PrimaryTacticalGearId,
  type TacticalBackpackHudState,
  type TacticalGearId,
} from './types';

const SWAP_KEY_STORAGE = 'fps_levels_backpack_swap_key_v1';
const SWAP_ANIM_DURATION = 0.36;

function loadStoredSwapKey(): BackpackSwapKeyCode {
  if (typeof window === 'undefined' || !window.localStorage) return 'KeyH';
  try {
    const raw = window.localStorage.getItem(SWAP_KEY_STORAGE);
    if (raw && (BACKPACK_SWAP_KEY_ORDER as string[]).includes(raw)) {
      return raw as BackpackSwapKeyCode;
    }
  } catch {
    // ignore storage errors
  }
  return 'KeyH';
}

export class TacticalBackpack {
  private activePrimary: PrimaryTacticalGearId = 'flashbang';
  private reservePrimary: PrimaryTacticalGearId = 'smoke';
  private swapHotkey: BackpackSwapKeyCode = loadStoredSwapKey();
  private swapAnimTimer = 0;

  public getActivePrimary(): PrimaryTacticalGearId {
    return this.activePrimary;
  }

  public getReservePrimary(): PrimaryTacticalGearId {
    return this.reservePrimary;
  }

  public getSwapHotkey(): BackpackSwapKeyCode {
    return this.swapHotkey;
  }

  public getSwapHotkeyLabel(): string {
    return BACKPACK_SWAP_KEY_LABELS[this.swapHotkey];
  }

  public setSwapHotkey(code: BackpackSwapKeyCode): void {
    this.swapHotkey = code;
    if (typeof window !== 'undefined' && window.localStorage) {
      try {
        window.localStorage.setItem(SWAP_KEY_STORAGE, code);
      } catch {
        // ignore storage errors
      }
    }
  }

  public matchesSwapHotkey(code: string): boolean {
    return code === this.swapHotkey;
  }

  public swapPrimary(): { active: PrimaryTacticalGearId; previous: PrimaryTacticalGearId } {
    const previous = this.activePrimary;
    this.activePrimary = this.reservePrimary;
    this.reservePrimary = previous;
    this.swapAnimTimer = SWAP_ANIM_DURATION;
    return { active: this.activePrimary, previous };
  }

  public setActivePrimary(id: PrimaryTacticalGearId): boolean {
    if (this.activePrimary === id) return false;
    this.reservePrimary = this.activePrimary;
    this.activePrimary = id;
    this.swapAnimTimer = SWAP_ANIM_DURATION;
    return true;
  }

  public isPrimaryTactical(id: TacticalGearId): id is PrimaryTacticalGearId {
    return id === 'flashbang' || id === 'smoke';
  }

  public reset(): void {
    this.activePrimary = 'flashbang';
    this.reservePrimary = 'smoke';
    this.swapAnimTimer = 0;
  }

  public update(dt: number): void {
    if (this.swapAnimTimer > 0) {
      this.swapAnimTimer = Math.max(0, this.swapAnimTimer - dt);
    }
  }

  public getHudState(selectedGear: TacticalGearId): TacticalBackpackHudState {
    return {
      activePrimary: this.activePrimary,
      reservePrimary: this.reservePrimary,
      isBackpackEquipped: selectedGear === this.activePrimary,
      swapHotkeyCode: this.swapHotkey,
      swapHotkeyLabel: BACKPACK_SWAP_KEY_LABELS[this.swapHotkey],
      quickThrowKeyLabel: 'Y',
      swapAnimRatio: this.swapAnimTimer > 0 ? this.swapAnimTimer / SWAP_ANIM_DURATION : 0,
    };
  }
}
