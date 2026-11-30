import type { EnemyType, TacticalPingKind, WeaponId } from './types';

export interface NarrativeAudioState {
  active: boolean;
  trackId: string | null;
}

class AudioEngine {
  private ctx: AudioContext | null = null;
  private masterGain: GainNode | null = null;
  private noiseBuffer: AudioBuffer | null = null;
  private muted = false;

  private jetpackOsc: OscillatorNode | null = null;
  private jetpackNoise: AudioBufferSourceNode | null = null;
  private jetpackGain: GainNode | null = null;

  private narrativeActive = false;
  private activeNarrativeTrackId: string | null = null;
  private narrativeVolume = AudioEngine.loadSavedNarrativeVolume();
  private narrativeRequestToken = 0;
  private narrativeSpeakTimer: number | null = null;
  private narrativeFallbackTimer: number | null = null;
  private lastSpeechCancelAtMs = 0;
  private activeUtterance: SpeechSynthesisUtterance | null = null;
  private narrativeListeners = new Set<(state: NarrativeAudioState) => void>();

  private static readonly NARRATIVE_VOLUME_STORAGE_KEY = 'fps_levels_narrative_volume';

  private static loadSavedNarrativeVolume(): number {
    if (typeof window === 'undefined') return 0.9;
    try {
      const raw = window.localStorage.getItem(AudioEngine.NARRATIVE_VOLUME_STORAGE_KEY);
      if (raw !== null) {
        const parsed = parseFloat(raw);
        if (Number.isFinite(parsed)) {
          return Math.max(0, Math.min(1, parsed));
        }
      }
    } catch {
      // ignore storage errors
    }
    return 0.9;
  }

  public getNarrativeVolume(): number {
    return this.narrativeVolume;
  }

  public setNarrativeVolume(volume: number): void {
    const clamped = Math.max(0, Math.min(1, Number.isFinite(volume) ? volume : 0.9));
    this.narrativeVolume = clamped;
    if (typeof window !== 'undefined') {
      try {
        window.localStorage.setItem(AudioEngine.NARRATIVE_VOLUME_STORAGE_KEY, clamped.toFixed(2));
      } catch {
        // ignore storage errors
      }
    }
    if (clamped <= 0.001) {
      this.stopNarrativeTrack(false);
    }
  }

  public unlock(): void {
    if (!this.ctx) {
      const AudioCtx = window.AudioContext || (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
      if (!AudioCtx) return;
      this.ctx = new AudioCtx();
      this.masterGain = this.ctx.createGain();
      this.masterGain.gain.value = this.muted ? 0 : 0.42;
      this.masterGain.connect(this.ctx.destination);
      this.noiseBuffer = this.createNoiseBuffer(this.ctx);
    }
    if (this.ctx.state === 'suspended') {
      void this.ctx.resume();
    }
  }

  public setMuted(muted: boolean): void {
    this.muted = muted;
    if (this.masterGain && this.ctx) {
      this.masterGain.gain.setTargetAtTime(muted ? 0 : 0.42, this.ctx.currentTime, 0.02);
    }
    if (muted) {
      this.stopNarrativeTrack(false);
    }
  }

  public isMuted(): boolean {
    return this.muted;
  }

  public getContext(): AudioContext | null {
    return this.ctx;
  }

  public getNoiseBuffer(): AudioBuffer | null {
    return this.noiseBuffer;
  }

  private createNoiseBuffer(ctx: AudioContext): AudioBuffer {
    const length = ctx.sampleRate * 1.6;
    const buffer = ctx.createBuffer(1, length, ctx.sampleRate);
    const data = buffer.getChannelData(0);
    for (let i = 0; i < length; i++) {
      data[i] = Math.random() * 2 - 1;
    }
    return buffer;
  }

  public playWeaponShot(weaponId: WeaponId, suppressed = false): void {
    if (suppressed && weaponId !== 'm32') {
      this.playSuppressedShot(weaponId);
      return;
    }
    switch (weaponId) {
      case 'm4a1':
        this.playRifleShot();
        break;
      case 'm9':
        this.playPistolShot();
        break;
      case 'mp7':
        this.playSmgShot();
        break;
      case 'm870':
        this.playShotgunShot();
        break;
      case 'm24':
        this.playSniperShot();
        break;
      case 'm32':
        this.playGrenadeLauncherShot();
        break;
    }
  }

  private playSuppressedShot(weaponId: WeaponId): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;
    const isHeavy = weaponId === 'm24' || weaponId === 'm870';

    // Tight pneumatic muffled baffle puff
    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.setValueAtTime(isHeavy ? 1150 : 1750, now);
    filter.frequency.exponentialRampToValueAtTime(380, now + (isHeavy ? 0.11 : 0.065));
    filter.Q.value = 1.6;

    const nGain = this.ctx.createGain();
    nGain.gain.setValueAtTime(isHeavy ? 0.24 : 0.18, now);
    nGain.gain.exponentialRampToValueAtTime(0.001, now + (isHeavy ? 0.12 : 0.075));
    noise.connect(filter).connect(nGain).connect(this.masterGain);
    noise.start(now);
    noise.stop(now + 0.13);

    // Subtle mechanical action thump
    const osc = this.ctx.createOscillator();
    osc.type = 'triangle';
    osc.frequency.setValueAtTime(isHeavy ? 210 : 320, now);
    osc.frequency.exponentialRampToValueAtTime(75, now + 0.055);
    const oGain = this.ctx.createGain();
    oGain.gain.setValueAtTime(isHeavy ? 0.22 : 0.15, now);
    oGain.gain.exponentialRampToValueAtTime(0.001, now + 0.06);
    osc.connect(oGain).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.065);

    if (weaponId === 'm870') {
      this.scheduleClick(now + 0.24, 680, 0.07);
      this.scheduleClick(now + 0.34, 920, 0.07);
    } else if (weaponId === 'm24') {
      this.scheduleClick(now + 0.38, 1080, 0.065);
      this.scheduleClick(now + 0.52, 820, 0.07);
    }
  }

  private playRifleShot(): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;

    // Punchy 5.56 supersonic crack
    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.setValueAtTime(1650, now);
    filter.frequency.exponentialRampToValueAtTime(340, now + 0.14);
    filter.Q.value = 0.85;

    const nGain = this.ctx.createGain();
    nGain.gain.setValueAtTime(0.46, now);
    nGain.gain.exponentialRampToValueAtTime(0.001, now + 0.16);
    noise.connect(filter).connect(nGain).connect(this.masterGain);
    noise.start(now);
    noise.stop(now + 0.17);

    // Low bolt/chamber thump
    const osc = this.ctx.createOscillator();
    osc.type = 'triangle';
    osc.frequency.setValueAtTime(190, now);
    osc.frequency.exponentialRampToValueAtTime(52, now + 0.085);
    const oGain = this.ctx.createGain();
    oGain.gain.setValueAtTime(0.32, now);
    oGain.gain.exponentialRampToValueAtTime(0.001, now + 0.09);
    osc.connect(oGain).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.1);
  }

  private playPistolShot(): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;

    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'highpass';
    filter.frequency.setValueAtTime(950, now);
    const nGain = this.ctx.createGain();
    nGain.gain.setValueAtTime(0.32, now);
    nGain.gain.exponentialRampToValueAtTime(0.001, now + 0.11);
    noise.connect(filter).connect(nGain).connect(this.masterGain);
    noise.start(now);
    noise.stop(now + 0.12);

    const osc = this.ctx.createOscillator();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(260, now);
    osc.frequency.exponentialRampToValueAtTime(80, now + 0.065);
    const oGain = this.ctx.createGain();
    oGain.gain.setValueAtTime(0.24, now);
    oGain.gain.exponentialRampToValueAtTime(0.001, now + 0.07);
    osc.connect(oGain).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.075);
  }

  private playSmgShot(): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;

    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.setValueAtTime(2200, now);
    filter.frequency.exponentialRampToValueAtTime(620, now + 0.08);
    const nGain = this.ctx.createGain();
    nGain.gain.setValueAtTime(0.34, now);
    nGain.gain.exponentialRampToValueAtTime(0.001, now + 0.085);
    noise.connect(filter).connect(nGain).connect(this.masterGain);
    noise.start(now);
    noise.stop(now + 0.09);

    const osc = this.ctx.createOscillator();
    osc.type = 'square';
    osc.frequency.setValueAtTime(240, now);
    osc.frequency.exponentialRampToValueAtTime(85, now + 0.05);
    const oGain = this.ctx.createGain();
    oGain.gain.setValueAtTime(0.14, now);
    oGain.gain.exponentialRampToValueAtTime(0.001, now + 0.055);
    osc.connect(oGain).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.06);
  }

  private playShotgunShot(): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;

    // Heavy 12-gauge blast
    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(2100, now);
    filter.frequency.exponentialRampToValueAtTime(170, now + 0.34);

    const nGain = this.ctx.createGain();
    nGain.gain.setValueAtTime(0.65, now);
    nGain.gain.exponentialRampToValueAtTime(0.001, now + 0.36);

    noise.connect(filter).connect(nGain).connect(this.masterGain);
    noise.start(now);
    noise.stop(now + 0.38);

    const sub = this.ctx.createOscillator();
    sub.type = 'triangle';
    sub.frequency.setValueAtTime(135, now);
    sub.frequency.exponentialRampToValueAtTime(34, now + 0.24);
    const subGain = this.ctx.createGain();
    subGain.gain.setValueAtTime(0.52, now);
    subGain.gain.exponentialRampToValueAtTime(0.001, now + 0.26);
    sub.connect(subGain).connect(this.masterGain);
    sub.start(now);
    sub.stop(now + 0.27);

    // Crisp pump-action rack sound 0.28s after blast
    this.scheduleClick(now + 0.28, 720, 0.09);
    this.scheduleClick(now + 0.39, 980, 0.1);
  }

  private playSniperShot(): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;

    // Sharp booming 7.62 crack + echoing tail
    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(3400, now);
    filter.frequency.exponentialRampToValueAtTime(190, now + 0.45);
    const nGain = this.ctx.createGain();
    nGain.gain.setValueAtTime(0.68, now);
    nGain.gain.exponentialRampToValueAtTime(0.001, now + 0.48);
    noise.connect(filter).connect(nGain).connect(this.masterGain);
    noise.start(now);
    noise.stop(now + 0.5);

    const osc = this.ctx.createOscillator();
    osc.type = 'sawtooth';
    osc.frequency.setValueAtTime(160, now);
    osc.frequency.exponentialRampToValueAtTime(36, now + 0.25);
    const oGain = this.ctx.createGain();
    oGain.gain.setValueAtTime(0.45, now);
    oGain.gain.exponentialRampToValueAtTime(0.001, now + 0.27);
    osc.connect(oGain).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.28);

    // Bolt cycle clicks
    this.scheduleClick(now + 0.46, 1180, 0.08);
    this.scheduleClick(now + 0.62, 860, 0.09);
  }

  private playGrenadeLauncherShot(): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;

    // Characteristic hollow 40mm "thoomp"
    const osc = this.ctx.createOscillator();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(180, now);
    osc.frequency.exponentialRampToValueAtTime(48, now + 0.22);
    const oGain = this.ctx.createGain();
    oGain.gain.setValueAtTime(0.58, now);
    oGain.gain.exponentialRampToValueAtTime(0.001, now + 0.24);
    osc.connect(oGain).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.25);

    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.setValueAtTime(520, now);
    const nGain = this.ctx.createGain();
    nGain.gain.setValueAtTime(0.32, now);
    nGain.gain.exponentialRampToValueAtTime(0.001, now + 0.18);
    noise.connect(filter).connect(nGain).connect(this.masterGain);
    noise.start(now);
    noise.stop(now + 0.2);
  }

  private scheduleClick(time: number, freq: number, volume: number): void {
    if (!this.ctx || !this.masterGain) return;
    const osc = this.ctx.createOscillator();
    osc.type = 'triangle';
    osc.frequency.setValueAtTime(freq, time);
    osc.frequency.exponentialRampToValueAtTime(freq * 0.45, time + 0.045);
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(volume, time);
    g.gain.exponentialRampToValueAtTime(0.001, time + 0.05);
    osc.connect(g).connect(this.masterGain);
    osc.start(time);
    osc.stop(time + 0.055);
  }

  public playReloadStart(): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    this.scheduleClick(now, 640, 0.14);
    this.scheduleClick(now + 0.14, 480, 0.12);
  }

  public playReloadComplete(): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    this.scheduleClick(now, 880, 0.16);
    this.scheduleClick(now + 0.09, 1280, 0.16);
  }

  public playDryFire(): void {
    if (!this.ctx || !this.masterGain) return;
    this.scheduleClick(this.ctx.currentTime, 1550, 0.14);
  }

  public playGrappleFire(): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;

    // Pneumatic launch zip
    const osc = this.ctx.createOscillator();
    osc.type = 'sawtooth';
    osc.frequency.setValueAtTime(420, now);
    osc.frequency.exponentialRampToValueAtTime(1450, now + 0.14);
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.22, now);
    g.gain.exponentialRampToValueAtTime(0.001, now + 0.16);
    osc.connect(g).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.17);

    // Metallic cable latch clang
    this.scheduleClick(now + 0.09, 1850, 0.22);
    this.scheduleClick(now + 0.13, 1220, 0.18);
  }

  public playGrappleRelease(): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    osc.type = 'triangle';
    osc.frequency.setValueAtTime(740, now);
    osc.frequency.exponentialRampToValueAtTime(260, now + 0.1);
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.14, now);
    g.gain.exponentialRampToValueAtTime(0.001, now + 0.11);
    osc.connect(g).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.12);
  }

  public playRadioChirp(volumeScale = 1): void {
    if (!this.ctx || !this.masterGain || volumeScale <= 0.001) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(1320, now);
    osc.frequency.setValueAtTime(1760, now + 0.045);
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.09 * volumeScale, now);
    g.gain.exponentialRampToValueAtTime(0.001, now + 0.11);
    osc.connect(g).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.12);
  }

  public playObjectiveComplete(): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    [523.25, 659.25, 987.77].forEach((freq, i) => {
      const osc = this.ctx!.createOscillator();
      osc.type = 'triangle';
      osc.frequency.setValueAtTime(freq, now + i * 0.085);
      const g = this.ctx!.createGain();
      g.gain.setValueAtTime(0.18, now + i * 0.085);
      g.gain.exponentialRampToValueAtTime(0.001, now + i * 0.085 + 0.28);
      osc.connect(g).connect(this.masterGain!);
      osc.start(now + i * 0.085);
      osc.stop(now + i * 0.085 + 0.3);
    });
  }

  public playEnemyShot(distance: number, kind: EnemyType): void {
    if (!this.ctx || !this.masterGain) return;
    const maxRange = kind === 'elite_sniper' ? 120 : 75;
    const atten = Math.max(0.08, 1 - distance / maxRange);
    const now = this.ctx.currentTime;

    if (kind === 'elite_sniper' && this.noiseBuffer) {
      // Sharp high-velocity .338 sniper crack + resonant shock
      const noise = this.ctx.createBufferSource();
      noise.buffer = this.noiseBuffer;
      const filter = this.ctx.createBiquadFilter();
      filter.type = 'lowpass';
      filter.frequency.setValueAtTime(3800, now);
      filter.frequency.exponentialRampToValueAtTime(220, now + 0.34);
      const gain = this.ctx.createGain();
      gain.gain.setValueAtTime(0.56 * atten, now);
      gain.gain.exponentialRampToValueAtTime(0.001, now + 0.36);
      noise.connect(filter).connect(gain).connect(this.masterGain);
      noise.start(now);
      noise.stop(now + 0.38);

      const osc = this.ctx.createOscillator();
      osc.type = 'sawtooth';
      osc.frequency.setValueAtTime(195, now);
      osc.frequency.exponentialRampToValueAtTime(42, now + 0.22);
      const oGain = this.ctx.createGain();
      oGain.gain.setValueAtTime(0.36 * atten, now);
      oGain.gain.exponentialRampToValueAtTime(0.001, now + 0.24);
      osc.connect(oGain).connect(this.masterGain);
      osc.start(now);
      osc.stop(now + 0.25);
      return;
    }

    if ((kind === 'mercenary' || kind === 'shield_guard') && this.noiseBuffer) {
      // Realistic enemy AK/rifle or Shield Guard compact SMG crack
      const noise = this.ctx.createBufferSource();
      noise.buffer = this.noiseBuffer;
      const filter = this.ctx.createBiquadFilter();
      filter.type = 'bandpass';
      filter.frequency.setValueAtTime(kind === 'shield_guard' ? 1850 : 1400, now);
      filter.frequency.exponentialRampToValueAtTime(340, now + 0.11);
      const gain = this.ctx.createGain();
      gain.gain.setValueAtTime((kind === 'shield_guard' ? 0.28 : 0.32) * atten, now);
      gain.gain.exponentialRampToValueAtTime(0.001, now + 0.13);
      noise.connect(filter).connect(gain).connect(this.masterGain);
      noise.start(now);
      noise.stop(now + 0.14);
      return;
    }

    const osc = this.ctx.createOscillator();
    osc.type = kind === 'turret' ? 'sawtooth' : 'square';
    osc.frequency.setValueAtTime(kind === 'turret' ? 320 : 620, now);
    osc.frequency.exponentialRampToValueAtTime(kind === 'turret' ? 88 : 190, now + 0.1);

    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime((kind === 'turret' ? 0.26 : 0.18) * atten, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.11);

    osc.connect(gain).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.12);
  }

  public playShieldRicochet(distance: number): void {
    if (!this.ctx || !this.masterGain) return;
    const atten = Math.max(0.18, 1 - distance / 55);
    const now = this.ctx.currentTime;

    // Metallic steel armor plate ping + whiz ricochet
    const ping = this.ctx.createOscillator();
    ping.type = 'triangle';
    const startFreq = 1850 + Math.random() * 650;
    ping.frequency.setValueAtTime(startFreq, now);
    ping.frequency.exponentialRampToValueAtTime(startFreq * 0.42, now + 0.13);
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.3 * atten, now);
    g.gain.exponentialRampToValueAtTime(0.001, now + 0.15);
    ping.connect(g).connect(this.masterGain);
    ping.start(now);
    ping.stop(now + 0.16);

    // Secondary clang overtone
    const clang = this.ctx.createOscillator();
    clang.type = 'sine';
    clang.frequency.setValueAtTime(640, now);
    clang.frequency.exponentialRampToValueAtTime(290, now + 0.09);
    const g2 = this.ctx.createGain();
    g2.gain.setValueAtTime(0.24 * atten, now);
    g2.gain.exponentialRampToValueAtTime(0.001, now + 0.1);
    clang.connect(g2).connect(this.masterGain);
    clang.start(now);
    clang.stop(now + 0.11);
  }

  public playSniperLockWarning(): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(1680, now);
    osc.frequency.setValueAtTime(2120, now + 0.07);
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.11, now);
    g.gain.exponentialRampToValueAtTime(0.001, now + 0.15);
    osc.connect(g).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.16);
  }

  public playAttachmentEquip(): void {
    this.unlock();
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    this.scheduleClick(now, 920, 0.14);
    this.scheduleClick(now + 0.065, 1480, 0.17);
  }

  public playEnemyAlert(distance: number): void {
    if (!this.ctx || !this.masterGain) return;
    const atten = Math.max(0.08, 1 - distance / 65);
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    osc.type = 'triangle';
    osc.frequency.setValueAtTime(520, now);
    osc.frequency.setValueAtTime(780, now + 0.08);
    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(0.2 * atten, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.19);
    osc.connect(gain).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.2);
  }

  public playHitMarker(headshot = false): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    osc.type = headshot ? 'sine' : 'triangle';
    osc.frequency.setValueAtTime(headshot ? 2350 : 1650, now);
    osc.frequency.exponentialRampToValueAtTime(headshot ? 1480 : 920, now + (headshot ? 0.085 : 0.045));
    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(headshot ? 0.28 : 0.22, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + (headshot ? 0.095 : 0.05));
    osc.connect(gain).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + (headshot ? 0.1 : 0.055));
  }

  public playExplosion(distance: number): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const atten = Math.max(0.18, 1 - distance / 75);
    const now = this.ctx.currentTime;

    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(980, now);
    filter.frequency.exponentialRampToValueAtTime(80, now + 0.65);

    const nGain = this.ctx.createGain();
    nGain.gain.setValueAtTime(0.68 * atten, now);
    nGain.gain.exponentialRampToValueAtTime(0.001, now + 0.68);
    noise.connect(filter).connect(nGain).connect(this.masterGain);
    noise.start(now);
    noise.stop(now + 0.7);

    const sub = this.ctx.createOscillator();
    sub.type = 'sine';
    sub.frequency.setValueAtTime(105, now);
    sub.frequency.exponentialRampToValueAtTime(26, now + 0.48);
    const sGain = this.ctx.createGain();
    sGain.gain.setValueAtTime(0.58 * atten, now);
    sGain.gain.exponentialRampToValueAtTime(0.001, now + 0.5);
    sub.connect(sGain).connect(this.masterGain);
    sub.start(now);
    sub.stop(now + 0.52);
  }

  public playWoodShatter(distance: number): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const atten = Math.max(0.15, 1 - distance / 55);
    const now = this.ctx.currentTime;

    // Crunchy timber crack burst
    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.setValueAtTime(1100, now);
    filter.frequency.exponentialRampToValueAtTime(240, now + 0.28);
    filter.Q.value = 1.2;

    const nGain = this.ctx.createGain();
    nGain.gain.setValueAtTime(0.55 * atten, now);
    nGain.gain.exponentialRampToValueAtTime(0.001, now + 0.3);
    noise.connect(filter).connect(nGain).connect(this.masterGain);
    noise.start(now);
    noise.stop(now + 0.32);

    // Secondary splinter snaps
    this.scheduleClick(now + 0.04, 520, 0.22 * atten);
    this.scheduleClick(now + 0.11, 390, 0.18 * atten);
    this.scheduleClick(now + 0.17, 680, 0.12 * atten);
  }

  public playGearSwitch(): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    this.scheduleClick(now, 1420, 0.12);
    this.scheduleClick(now + 0.035, 1980, 0.09);
  }

  public playGearThrow(): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;
    // Pin pull metallic ping
    this.scheduleClick(now, 2400, 0.16);
    // Air toss whoosh
    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.setValueAtTime(620, now + 0.02);
    filter.frequency.exponentialRampToValueAtTime(1600, now + 0.16);
    filter.Q.value = 1.5;
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.001, now);
    g.gain.linearRampToValueAtTime(0.2, now + 0.05);
    g.gain.exponentialRampToValueAtTime(0.001, now + 0.19);
    noise.connect(filter).connect(g).connect(this.masterGain);
    noise.start(now + 0.02);
    noise.stop(now + 0.2);
  }

  public playEmpPulse(distance: number): void {
    if (!this.ctx || !this.masterGain) return;
    const atten = Math.max(0.22, 1 - distance / 70);
    const now = this.ctx.currentTime;

    // Deep electromagnetic capacitor discharge sweep
    const bass = this.ctx.createOscillator();
    bass.type = 'sawtooth';
    bass.frequency.setValueAtTime(280, now);
    bass.frequency.exponentialRampToValueAtTime(34, now + 0.55);
    const bFilter = this.ctx.createBiquadFilter();
    bFilter.type = 'lowpass';
    bFilter.frequency.setValueAtTime(1400, now);
    bFilter.frequency.exponentialRampToValueAtTime(120, now + 0.55);
    const bGain = this.ctx.createGain();
    bGain.gain.setValueAtTime(0.45 * atten, now);
    bGain.gain.exponentialRampToValueAtTime(0.001, now + 0.6);
    bass.connect(bFilter).connect(bGain).connect(this.masterGain);
    bass.start(now);
    bass.stop(now + 0.62);

    // High-voltage arc whine
    const zap = this.ctx.createOscillator();
    zap.type = 'triangle';
    zap.frequency.setValueAtTime(1850, now);
    zap.frequency.exponentialRampToValueAtTime(320, now + 0.34);
    const zGain = this.ctx.createGain();
    zGain.gain.setValueAtTime(0.24 * atten, now);
    zGain.gain.exponentialRampToValueAtTime(0.001, now + 0.36);
    zap.connect(zGain).connect(this.masterGain);
    zap.start(now);
    zap.stop(now + 0.38);
  }

  public playSensorPing(distance: number): void {
    if (!this.ctx || !this.masterGain) return;
    const atten = Math.max(0.08, 1 - distance / 48);
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(1580, now);
    osc.frequency.setValueAtTime(2120, now + 0.045);
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.11 * atten, now);
    g.gain.exponentialRampToValueAtTime(0.001, now + 0.22);
    osc.connect(g).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.24);
  }

  public playBackpackSwap(): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;
    // Crisp tactical pouch velcro/zip slide + dual latch clicks
    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.setValueAtTime(1150, now);
    filter.frequency.exponentialRampToValueAtTime(2350, now + 0.09);
    filter.Q.value = 1.9;
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.001, now);
    g.gain.linearRampToValueAtTime(0.16, now + 0.025);
    g.gain.exponentialRampToValueAtTime(0.001, now + 0.11);
    noise.connect(filter).connect(g).connect(this.masterGain);
    noise.start(now);
    noise.stop(now + 0.12);

    this.scheduleClick(now + 0.03, 1620, 0.14);
    this.scheduleClick(now + 0.09, 2140, 0.12);
  }

  public playFlashbangDetonate(distance: number): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const atten = Math.max(0.24, 1 - distance / 68);
    const now = this.ctx.currentTime;

    // Sharp concussive high-SPL magnesium flash crack
    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'highpass';
    filter.frequency.setValueAtTime(1450, now);
    filter.frequency.exponentialRampToValueAtTime(420, now + 0.22);
    const nGain = this.ctx.createGain();
    nGain.gain.setValueAtTime(0.7 * atten, now);
    nGain.gain.exponentialRampToValueAtTime(0.001, now + 0.28);
    noise.connect(filter).connect(nGain).connect(this.masterGain);
    noise.start(now);
    noise.stop(now + 0.3);

    // Subtle metallic stun overtone ping (pleasant & tactical, never ear-piercing)
    const ring = this.ctx.createOscillator();
    ring.type = 'sine';
    ring.frequency.setValueAtTime(2680, now);
    ring.frequency.exponentialRampToValueAtTime(2220, now + 0.52);
    const rGain = this.ctx.createGain();
    rGain.gain.setValueAtTime(0.14 * atten, now);
    rGain.gain.exponentialRampToValueAtTime(0.001, now + 0.56);
    ring.connect(rGain).connect(this.masterGain);
    ring.start(now);
    ring.stop(now + 0.58);
  }

  public playSmokeDeploy(distance: number): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const atten = Math.max(0.2, 1 - distance / 62);
    const now = this.ctx.currentTime;

    // Canister igniter pop
    this.scheduleClick(now, 840, 0.22 * atten);

    // Pressurized billowing thermal smoke hiss
    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.setValueAtTime(1400, now + 0.03);
    filter.frequency.exponentialRampToValueAtTime(620, now + 0.95);
    filter.Q.value = 0.7;
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.001, now);
    g.gain.linearRampToValueAtTime(0.32 * atten, now + 0.09);
    g.gain.exponentialRampToValueAtTime(0.001, now + 1.05);
    noise.connect(filter).connect(g).connect(this.masterGain);
    noise.start(now + 0.02);
    noise.stop(now + 1.1);
  }

  public playWeatherShift(): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;
    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(520, now);
    filter.frequency.exponentialRampToValueAtTime(190, now + 0.45);
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.001, now);
    g.gain.linearRampToValueAtTime(0.14, now + 0.12);
    g.gain.exponentialRampToValueAtTime(0.001, now + 0.48);
    noise.connect(filter).connect(g).connect(this.masterGain);
    noise.start(now);
    noise.stop(now + 0.5);
  }

  public playWeaponInspectStart(): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;
    // Soft cloth/sling lift rustle
    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.setValueAtTime(540, now);
    filter.frequency.exponentialRampToValueAtTime(1150, now + 0.16);
    filter.Q.value = 1.6;
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.001, now);
    g.gain.linearRampToValueAtTime(0.11, now + 0.05);
    g.gain.exponentialRampToValueAtTime(0.001, now + 0.18);
    noise.connect(filter).connect(g).connect(this.masterGain);
    noise.start(now);
    noise.stop(now + 0.19);

    this.scheduleClick(now + 0.06, 1340, 0.09);
  }

  public playWeaponInspectCheck(): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    // Crisp metallic chamber / mag / drum check clicks
    this.scheduleClick(now, 1120, 0.12);
    this.scheduleClick(now + 0.09, 1680, 0.1);
  }

  public playWeaponInspectEnd(): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    this.scheduleClick(now, 680, 0.11);
    this.scheduleClick(now + 0.055, 920, 0.08);
  }

  public playTacticalPing(kind: TacticalPingKind): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;

    if (kind === 'enemy') {
      // Urgent dual-tone hostile spot ping
      [1480, 1980].forEach((freq, idx) => {
        const osc = this.ctx!.createOscillator();
        osc.type = 'triangle';
        osc.frequency.setValueAtTime(freq, now + idx * 0.055);
        const g = this.ctx!.createGain();
        g.gain.setValueAtTime(0.18, now + idx * 0.055);
        g.gain.exponentialRampToValueAtTime(0.001, now + idx * 0.055 + 0.13);
        osc.connect(g).connect(this.masterGain!);
        osc.start(now + idx * 0.055);
        osc.stop(now + idx * 0.055 + 0.14);
      });
    } else if (kind === 'loot') {
      // Crisp ascending supply mark chime
      [920, 1380].forEach((freq, idx) => {
        const osc = this.ctx!.createOscillator();
        osc.type = 'sine';
        osc.frequency.setValueAtTime(freq, now + idx * 0.05);
        const g = this.ctx!.createGain();
        g.gain.setValueAtTime(0.15, now + idx * 0.05);
        g.gain.exponentialRampToValueAtTime(0.001, now + idx * 0.05 + 0.14);
        osc.connect(g).connect(this.masterGain!);
        osc.start(now + idx * 0.05);
        osc.stop(now + idx * 0.05 + 0.15);
      });
    } else if (kind === 'objective') {
      // Authoritative amber tactical directive chord
      [784, 1174.66, 1568].forEach((freq, idx) => {
        const osc = this.ctx!.createOscillator();
        osc.type = 'triangle';
        osc.frequency.setValueAtTime(freq, now + idx * 0.04);
        const g = this.ctx!.createGain();
        g.gain.setValueAtTime(0.13, now + idx * 0.04);
        g.gain.exponentialRampToValueAtTime(0.001, now + idx * 0.04 + 0.18);
        osc.connect(g).connect(this.masterGain!);
        osc.start(now + idx * 0.04);
        osc.stop(now + idx * 0.04 + 0.19);
      });
    } else {
      // Clean location / overwatch waypoint blip
      const osc = this.ctx.createOscillator();
      osc.type = 'sine';
      osc.frequency.setValueAtTime(1180, now);
      osc.frequency.exponentialRampToValueAtTime(1540, now + 0.08);
      const g = this.ctx.createGain();
      g.gain.setValueAtTime(0.14, now);
      g.gain.exponentialRampToValueAtTime(0.001, now + 0.12);
      osc.connect(g).connect(this.masterGain);
      osc.start(now);
      osc.stop(now + 0.13);
    }
  }

  public playKillstreakEarned(): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    [587.33, 880, 1174.66].forEach((freq, idx) => {
      const osc = this.ctx!.createOscillator();
      osc.type = 'triangle';
      osc.frequency.setValueAtTime(freq, now + idx * 0.065);
      const g = this.ctx!.createGain();
      g.gain.setValueAtTime(0.18, now + idx * 0.065);
      g.gain.exponentialRampToValueAtTime(0.001, now + idx * 0.065 + 0.24);
      osc.connect(g).connect(this.masterGain!);
      osc.start(now + idx * 0.065);
      osc.stop(now + idx * 0.065 + 0.26);
    });
  }

  public playKillstreakActivate(kind: 'uav' | 'ammo_restock' | 'overdrive'): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;

    if (kind === 'uav') {
      // Orbital UAV satellite lock + ascending sonar sweep
      [980, 1480, 2240].forEach((freq, idx) => {
        const osc = this.ctx!.createOscillator();
        osc.type = 'sine';
        osc.frequency.setValueAtTime(freq, now + idx * 0.055);
        const g = this.ctx!.createGain();
        g.gain.setValueAtTime(0.16, now + idx * 0.055);
        g.gain.exponentialRampToValueAtTime(0.001, now + idx * 0.055 + 0.22);
        osc.connect(g).connect(this.masterGain!);
        osc.start(now + idx * 0.055);
        osc.stop(now + idx * 0.055 + 0.24);
      });
    } else if (kind === 'ammo_restock') {
      // Tactical supply drop latch + metallic reload chime
      this.scheduleClick(now, 760, 0.2);
      this.scheduleClick(now + 0.08, 1180, 0.18);
      [523.25, 783.99, 1046.5].forEach((freq, idx) => {
        const osc = this.ctx!.createOscillator();
        osc.type = 'triangle';
        osc.frequency.setValueAtTime(freq, now + 0.1 + idx * 0.055);
        const g = this.ctx!.createGain();
        g.gain.setValueAtTime(0.15, now + 0.1 + idx * 0.055);
        g.gain.exponentialRampToValueAtTime(0.001, now + 0.1 + idx * 0.055 + 0.22);
        osc.connect(g).connect(this.masterGain!);
        osc.start(now + 0.1 + idx * 0.055);
        osc.stop(now + 0.1 + idx * 0.055 + 0.24);
      });
    } else {
      // Combat Overdrive turbine surge
      const osc = this.ctx.createOscillator();
      osc.type = 'sawtooth';
      osc.frequency.setValueAtTime(160, now);
      osc.frequency.exponentialRampToValueAtTime(640, now + 0.28);
      const filter = this.ctx.createBiquadFilter();
      filter.type = 'lowpass';
      filter.frequency.setValueAtTime(1800, now);
      const g = this.ctx.createGain();
      g.gain.setValueAtTime(0.2, now);
      g.gain.exponentialRampToValueAtTime(0.001, now + 0.34);
      osc.connect(filter).connect(g).connect(this.masterGain);
      osc.start(now);
      osc.stop(now + 0.36);

      [659.25, 987.77, 1318.5].forEach((freq, idx) => {
        const chime = this.ctx!.createOscillator();
        chime.type = 'triangle';
        chime.frequency.setValueAtTime(freq, now + 0.06 + idx * 0.05);
        const cg = this.ctx!.createGain();
        cg.gain.setValueAtTime(0.14, now + 0.06 + idx * 0.05);
        cg.gain.exponentialRampToValueAtTime(0.001, now + 0.06 + idx * 0.05 + 0.26);
        chime.connect(cg).connect(this.masterGain!);
        chime.start(now + 0.06 + idx * 0.05);
        chime.stop(now + 0.06 + idx * 0.05 + 0.28);
      });
    }
  }

  public playUavSweepPing(): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(1920, now);
    osc.frequency.exponentialRampToValueAtTime(1560, now + 0.09);
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.065, now);
    g.gain.exponentialRampToValueAtTime(0.001, now + 0.14);
    osc.connect(g).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.15);
  }

  public playPlayerHurt(): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    osc.type = 'sawtooth';
    osc.frequency.setValueAtTime(145, now);
    osc.frequency.exponentialRampToValueAtTime(50, now + 0.16);
    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(0.36, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.18);
    osc.connect(gain).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.2);
  }

  public playFootstep(sprinting: boolean): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    const now = this.ctx.currentTime;
    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.value = sprinting ? 380 : 280;
    filter.Q.value = 1.4;
    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(sprinting ? 0.12 : 0.075, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.065);
    noise.connect(filter).connect(gain).connect(this.masterGain);
    noise.start(now);
    noise.stop(now + 0.07);
  }

  public playJump(): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(150, now);
    osc.frequency.exponentialRampToValueAtTime(310, now + 0.11);
    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(0.14, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.12);
    osc.connect(gain).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.13);
  }

  public playLand(): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    osc.type = 'triangle';
    osc.frequency.setValueAtTime(100, now);
    osc.frequency.exponentialRampToValueAtTime(42, now + 0.09);
    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(0.19, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.1);
    osc.connect(gain).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.11);
  }

  public playPickup(kind: 'health' | 'ammo' | 'weapon' | 'jetpack'): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    const notes =
      kind === 'health'
        ? [520, 680, 880]
        : kind === 'ammo'
          ? [440, 580]
          : kind === 'jetpack'
            ? [440, 660, 880, 1170]
            : [390, 520, 780];
    notes.forEach((freq, idx) => {
      const osc = this.ctx!.createOscillator();
      osc.type = 'triangle';
      osc.frequency.setValueAtTime(freq, now + idx * 0.06);
      const gain = this.ctx!.createGain();
      gain.gain.setValueAtTime(0.17, now + idx * 0.06);
      gain.gain.exponentialRampToValueAtTime(0.001, now + idx * 0.06 + 0.16);
      osc.connect(gain).connect(this.masterGain!);
      osc.start(now + idx * 0.06);
      osc.stop(now + idx * 0.06 + 0.17);
    });
  }

  public playVictory(): void {
    if (!this.ctx || !this.masterGain) return;
    const now = this.ctx.currentTime;
    const chord = [440, 554.37, 659.25, 880];
    chord.forEach((freq, idx) => {
      const osc = this.ctx!.createOscillator();
      osc.type = 'triangle';
      osc.frequency.setValueAtTime(freq, now + idx * 0.09);
      const gain = this.ctx!.createGain();
      gain.gain.setValueAtTime(0.2, now + idx * 0.09);
      gain.gain.exponentialRampToValueAtTime(0.001, now + idx * 0.09 + 0.55);
      osc.connect(gain).connect(this.masterGain!);
      osc.start(now + idx * 0.09);
      osc.stop(now + idx * 0.09 + 0.58);
    });
  }

  public setJetpackThrust(active: boolean): void {
    if (!this.ctx || !this.masterGain || !this.noiseBuffer) return;
    if (active) {
      if (!this.jetpackGain) {
        const gain = this.ctx.createGain();
        gain.gain.value = 0.001;
        gain.connect(this.masterGain);

        const osc = this.ctx.createOscillator();
        osc.type = 'sawtooth';
        osc.frequency.value = 96;
        const oscFilter = this.ctx.createBiquadFilter();
        oscFilter.type = 'lowpass';
        oscFilter.frequency.value = 280;
        osc.connect(oscFilter).connect(gain);
        osc.start();

        const noise = this.ctx.createBufferSource();
        noise.buffer = this.noiseBuffer;
        noise.loop = true;
        const nFilter = this.ctx.createBiquadFilter();
        nFilter.type = 'bandpass';
        nFilter.frequency.value = 650;
        nFilter.Q.value = 0.8;
        noise.connect(nFilter).connect(gain);
        noise.start();

        this.jetpackOsc = osc;
        this.jetpackNoise = noise;
        this.jetpackGain = gain;
      }
      this.jetpackGain.gain.setTargetAtTime(0.22, this.ctx.currentTime, 0.04);
    } else if (this.jetpackGain) {
      this.jetpackGain.gain.setTargetAtTime(0.0001, this.ctx.currentTime, 0.05);
    }
  }

  public stopAllLoops(): void {
    if (this.jetpackOsc) {
      try {
        this.jetpackOsc.stop();
        this.jetpackOsc.disconnect();
      } catch {
        // ignore
      }
      this.jetpackOsc = null;
    }
    if (this.jetpackNoise) {
      try {
        this.jetpackNoise.stop();
        this.jetpackNoise.disconnect();
      } catch {
        // ignore
      }
      this.jetpackNoise = null;
    }
    if (this.jetpackGain) {
      this.jetpackGain.disconnect();
      this.jetpackGain = null;
    }
    this.stopNarrativeTrack(false);
  }

  public getNarrativeState(): NarrativeAudioState {
    return {
      active: this.narrativeActive,
      trackId: this.activeNarrativeTrackId,
    };
  }

  public subscribeNarrativeState(listener: (state: NarrativeAudioState) => void): () => void {
    this.narrativeListeners.add(listener);
    listener(this.getNarrativeState());
    return () => {
      this.narrativeListeners.delete(listener);
    };
  }

  private emitNarrativeState(): void {
    const snapshot = this.getNarrativeState();
    for (const listener of this.narrativeListeners) {
      listener(snapshot);
    }
  }

  private selectTacticalVoice(synth: SpeechSynthesis): SpeechSynthesisVoice | null {
    const voices = synth.getVoices();
    if (!voices || voices.length === 0) return null;
    const preferred =
      voices.find((v) => /en[-_](US|GB)/i.test(v.lang) && /(google|samantha|daniel|david|alex|aria|guy)/i.test(v.name)) ??
      voices.find((v) => /^en/i.test(v.lang)) ??
      voices[0];
    return preferred ?? null;
  }

  private static readonly VOICEOVER_TRACKS: Record<string, string> = {
    vo_briefing_mission_01:
      'Operation Korsak Spear. Syndicate forces have locked down Korsak City from the Boulevard through the waterfront terminal. Clear the ambush checkpoint, neutralize the Civic Plaza Defense Relay, and push through the freight depot to the harbor extraction pad.',
    vo_briefing_mission_02:
      'Operation Whiteout Breach. Heavy infantry and armored patrols hold the Severny-9 Siberian listening complex. Fight across the ice ridge, dismantle the central jamming relay, and secure the mountain summit extraction landing zone.',
    vo_briefing_mission_03:
      'Operation Sunbreaker Gambit. Elite Syndicate garrisons have fortified the ancient desert citadel overlooking the valley. Breach the bazaar choke points, destroy the command relay inside the inner fortress, and hold the courtyard helipad for extraction.',
  };

  public playVoiceover(
    trackKey: string,
    overrideScript?: string,
    options?: { rate?: number; pitch?: number },
  ): void {
    const resolvedScript = (overrideScript ?? AudioEngine.VOICEOVER_TRACKS[trackKey] ?? '').trim();
    if (!resolvedScript) {
      this.stopVoiceover(false);
      return;
    }
    this.playNarrativeTrack(trackKey, resolvedScript, options);
  }

  public stopVoiceover(playCloseTone = false): void {
    this.stopNarrativeTrack(playCloseTone);
  }

  public playNarrativeTrack(
    trackId: string,
    text: string,
    options?: { rate?: number; pitch?: number },
  ): void {
    const cleanedText = text.trim();
    if (!cleanedText) return;

    const synth =
      typeof window !== 'undefined' && 'speechSynthesis' in window
        ? window.speechSynthesis
        : null;
    const wasSpeaking = Boolean(synth && (synth.speaking || synth.pending));
    const recentlyCancelled =
      typeof performance !== 'undefined' && performance.now() - this.lastSpeechCancelAtMs < 140;

    this.unlock();
    this.stopNarrativeTrack(false);
    if (this.muted || this.narrativeVolume <= 0.001) return;

    const token = ++this.narrativeRequestToken;
    this.narrativeActive = true;
    this.activeNarrativeTrackId = trackId;
    this.emitNarrativeState();

    // Subtle Overlord comms open squelch via Web Audio scaled by narrative volume
    this.playRadioChirp(this.narrativeVolume);

    if (synth && typeof SpeechSynthesisUtterance !== 'undefined') {
      const startSpeech = () => {
        if (this.narrativeRequestToken !== token || this.muted || this.narrativeVolume <= 0.001) {
          return;
        }
        try {
          const utterance = new SpeechSynthesisUtterance(cleanedText);
          utterance.rate = options?.rate ?? 0.98;
          utterance.pitch = options?.pitch ?? 0.92;
          utterance.volume = this.narrativeVolume;

          const voice = this.selectTacticalVoice(synth);
          if (voice) {
            utterance.voice = voice;
            utterance.lang = voice.lang;
          } else {
            utterance.lang = 'en-US';
          }

          const finish = (playCloseTone: boolean) => {
            if (this.narrativeRequestToken !== token) return;
            this.activeUtterance = null;
            this.narrativeActive = false;
            this.activeNarrativeTrackId = null;
            if (playCloseTone && !this.muted) {
              this.playRadioSignoff();
            }
            this.emitNarrativeState();
          };

          utterance.onend = () => finish(true);
          utterance.onerror = () => finish(false);

          this.activeUtterance = utterance;
          synth.speak(utterance);
        } catch {
          this.startNarrativeFallbackTimer(token, cleanedText);
        }
      };

      if (wasSpeaking || recentlyCancelled) {
        // Brief handoff delay prevents Chromium from silently dropping speak() right after cancel()
        this.narrativeSpeakTimer = window.setTimeout(() => {
          this.narrativeSpeakTimer = null;
          startSpeech();
        }, 60);
      } else {
        startSpeech();
      }
      return;
    }

    this.startNarrativeFallbackTimer(token, cleanedText);
  }

  private startNarrativeFallbackTimer(token: number, cleanedText: string): void {
    const estimatedMs = Math.max(2400, Math.min(9000, cleanedText.length * 42));
    this.narrativeFallbackTimer = window.setTimeout(() => {
      if (this.narrativeRequestToken !== token) return;
      this.narrativeFallbackTimer = null;
      this.narrativeActive = false;
      this.activeNarrativeTrackId = null;
      if (!this.muted) this.playRadioSignoff();
      this.emitNarrativeState();
    }, estimatedMs);
  }

  public stopNarrativeTrack(playCloseTone = false): void {
    this.narrativeRequestToken++;
    if (this.narrativeSpeakTimer !== null) {
      window.clearTimeout(this.narrativeSpeakTimer);
      this.narrativeSpeakTimer = null;
    }
    if (this.narrativeFallbackTimer !== null) {
      window.clearTimeout(this.narrativeFallbackTimer);
      this.narrativeFallbackTimer = null;
    }
    if (this.activeUtterance) {
      this.activeUtterance.onend = null;
      this.activeUtterance.onerror = null;
      this.activeUtterance = null;
    }

    if (typeof window !== 'undefined' && 'speechSynthesis' in window) {
      try {
        const synth = window.speechSynthesis;
        if (synth.speaking || synth.pending || this.narrativeActive) {
          synth.cancel();
          if (typeof performance !== 'undefined') {
            this.lastSpeechCancelAtMs = performance.now();
          }
        }
      } catch {
        // ignore
      }
    }

    const wasActive = this.narrativeActive;
    this.narrativeActive = false;
    this.activeNarrativeTrackId = null;

    if (wasActive && playCloseTone && !this.muted) {
      this.playRadioSignoff();
    }
    if (wasActive) {
      this.emitNarrativeState();
    }
  }

  private playRadioSignoff(): void {
    if (!this.ctx || !this.masterGain || this.narrativeVolume <= 0.001) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(980, now);
    osc.frequency.exponentialRampToValueAtTime(620, now + 0.065);
    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(0.08 * this.narrativeVolume, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + 0.075);
    osc.connect(gain).connect(this.masterGain);
    osc.start(now);
    osc.stop(now + 0.08);
  }
}

export const audioEngine = new AudioEngine();
