import { audioEngine } from './audio';
import type { GamePhase, LevelTheme } from './types';

export type AdaptiveMusicState =
  | 'silent'
  | 'briefing'
  | 'exploration'
  | 'alert'
  | 'combat'
  | 'victory'
  | 'defeat';

export interface AdaptiveAudioTelemetry {
  phase: GamePhase;
  theme: LevelTheme;
  alertedEnemyCount: number;
  nearbyAlertedCount: number;
  secondsSincePlayerFire: number;
  secondsSinceEnemyFire: number;
  secondsSincePlayerHurt: number;
  secondsSinceKill: number;
  sniperLocked: boolean;
  overdriveActive: boolean;
  healthRatio: number;
}

// D minor (urban) & C minor (arctic) scale frequencies in Hz
const URBAN_BASS_PATTERN = [
  73.42, 0, 73.42, 73.42, 87.31, 0, 82.41, 73.42,
  65.41, 0, 65.41, 73.42, 87.31, 98.0, 82.41, 0,
];
const ARCTIC_BASS_PATTERN = [
  65.41, 0, 65.41, 65.41, 77.78, 0, 73.42, 65.41,
  58.27, 0, 58.27, 65.41, 77.78, 87.31, 73.42, 0,
];
// E Phrygian Dominant (desert citadel)
const DESERT_BASS_PATTERN = [
  82.41, 0, 82.41, 87.31, 82.41, 0, 103.83, 87.31,
  82.41, 0, 73.42, 82.41, 87.31, 103.83, 87.31, 0,
];

const URBAN_ARP_PATTERN = [
  293.66, 0, 349.23, 0, 440.0, 0, 329.63, 293.66,
  261.63, 0, 349.23, 0, 392.0, 0, 329.63, 0,
];
const ARCTIC_ARP_PATTERN = [
  261.63, 0, 311.13, 0, 392.0, 0, 293.66, 261.63,
  233.08, 0, 311.13, 0, 349.23, 0, 293.66, 0,
];
const DESERT_ARP_PATTERN = [
  329.63, 0, 349.23, 0, 415.3, 0, 440.0, 349.23,
  329.63, 0, 493.88, 0, 440.0, 0, 415.3, 0,
];

const URBAN_LEAD_PATTERN = [
  587.33, 0, 0, 659.25, 0, 0, 698.46, 0,
  587.33, 0, 523.25, 0, 440.0, 0, 523.25, 0,
];
const ARCTIC_LEAD_PATTERN = [
  523.25, 0, 0, 587.33, 0, 0, 622.25, 0,
  523.25, 0, 466.16, 0, 392.0, 0, 466.16, 0,
];
const DESERT_LEAD_PATTERN = [
  659.25, 0, 0, 698.46, 0, 0, 830.61, 0,
  698.46, 0, 659.25, 0, 587.33, 0, 659.25, 0,
];

// 16-step tactical percussion patterns
const KICK_STEPS = [1, 0, 0, 0.7, 0, 0, 0.85, 0, 1, 0, 0.65, 0, 0, 0.75, 0, 0.5];
const SNARE_STEPS = [0, 0, 0, 0, 1, 0, 0, 0.35, 0, 0, 0, 0.3, 1, 0, 0.4, 0];
const HAT_STEPS = [0.6, 0.35, 0.8, 0.35, 0.65, 0.35, 0.85, 0.4, 0.6, 0.35, 0.8, 0.35, 0.65, 0.45, 0.9, 0.5];
const TOM_STEPS = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0.6, 0.8, 1];

export class AdaptiveAudioController {
  private ctx: AudioContext | null = null;
  private noiseBuffer: AudioBuffer | null = null;
  private initialized = false;
  private musicMuted = false;

  // Routing graph
  private musicMasterGain: GainNode | null = null;
  private musicFilter: BiquadFilterNode | null = null;
  private ambientGain: GainNode | null = null;
  private tensionGain: GainNode | null = null;
  private percussionGain: GainNode | null = null;
  private leadGain: GainNode | null = null;

  // Continuous ambient pad oscillators
  private padOsc1: OscillatorNode | null = null;
  private padOsc2: OscillatorNode | null = null;
  private padOsc3: OscillatorNode | null = null;
  private padFilter: BiquadFilterNode | null = null;
  private padLfo: OscillatorNode | null = null;
  private padLfoGain: GainNode | null = null;

  // Dynamic intensity & sequencer state
  private currentTheme: LevelTheme = 'urban';
  private combatIntensity = 0; // 0 = ambient exploration, 0.45 = alert tension, 1 = active firefight
  private musicState: AdaptiveMusicState = 'silent';
  private nextStepTime = 0;
  private currentStep = 0;
  private barIndex = 0;

  public setMusicMuted(muted: boolean): void {
    this.musicMuted = muted;
    if (this.musicMasterGain && this.ctx) {
      const target = muted || audioEngine.isMuted() ? 0 : 0.24;
      this.musicMasterGain.gain.setTargetAtTime(target, this.ctx.currentTime, 0.06);
    }
  }

  public isMusicMuted(): boolean {
    return this.musicMuted;
  }

  public getMusicState(): AdaptiveMusicState {
    return this.musicState;
  }

  public getCombatIntensity(): number {
    return this.combatIntensity;
  }

  private tryInitialize(): boolean {
    if (this.initialized) return true;
    const ctx = audioEngine.getContext();
    const noiseBuffer = audioEngine.getNoiseBuffer();
    if (!ctx || !noiseBuffer || ctx.state === 'suspended') {
      return false;
    }

    this.ctx = ctx;
    this.noiseBuffer = noiseBuffer;

    // Master music bus with gentle lowpass (for pause/menu ducking)
    this.musicFilter = ctx.createBiquadFilter();
    this.musicFilter.type = 'lowpass';
    this.musicFilter.frequency.value = 14000;
    this.musicFilter.Q.value = 0.7;

    this.musicMasterGain = ctx.createGain();
    this.musicMasterGain.gain.value = 0.0001;

    this.musicFilter.connect(this.musicMasterGain);
    this.musicMasterGain.connect(ctx.destination);

    // 4 layered stem buses
    this.ambientGain = ctx.createGain();
    this.ambientGain.gain.value = 0.0001;
    this.ambientGain.connect(this.musicFilter);

    this.tensionGain = ctx.createGain();
    this.tensionGain.gain.value = 0.0001;
    this.tensionGain.connect(this.musicFilter);

    this.percussionGain = ctx.createGain();
    this.percussionGain.gain.value = 0.0001;
    this.percussionGain.connect(this.musicFilter);

    this.leadGain = ctx.createGain();
    this.leadGain.gain.value = 0.0001;
    this.leadGain.connect(this.musicFilter);

    // Layer 1: Continuous dark atmospheric pad (root + fifth + detuned octave)
    this.padFilter = ctx.createBiquadFilter();
    this.padFilter.type = 'lowpass';
    this.padFilter.frequency.value = 540;
    this.padFilter.Q.value = 1.4;
    this.padFilter.connect(this.ambientGain);

    this.padOsc1 = ctx.createOscillator();
    this.padOsc1.type = 'sawtooth';
    this.padOsc1.frequency.value = 73.42; // D2

    this.padOsc2 = ctx.createOscillator();
    this.padOsc2.type = 'triangle';
    this.padOsc2.frequency.value = 110.0; // A2
    this.padOsc2.detune.value = 6;

    this.padOsc3 = ctx.createOscillator();
    this.padOsc3.type = 'sine';
    this.padOsc3.frequency.value = 146.83; // D3
    this.padOsc3.detune.value = -5;

    const osc1Mix = ctx.createGain();
    osc1Mix.gain.value = 0.22;
    const osc2Mix = ctx.createGain();
    osc2Mix.gain.value = 0.28;
    const osc3Mix = ctx.createGain();
    osc3Mix.gain.value = 0.24;

    this.padOsc1.connect(osc1Mix).connect(this.padFilter);
    this.padOsc2.connect(osc2Mix).connect(this.padFilter);
    this.padOsc3.connect(osc3Mix).connect(this.padFilter);

    // Slow breathing LFO modulating ambient pad filter cutoff
    this.padLfo = ctx.createOscillator();
    this.padLfo.type = 'sine';
    this.padLfo.frequency.value = 0.14;
    this.padLfoGain = ctx.createGain();
    this.padLfoGain.gain.value = 190;
    this.padLfo.connect(this.padLfoGain).connect(this.padFilter.frequency);

    const now = ctx.currentTime;
    this.padOsc1.start(now);
    this.padOsc2.start(now);
    this.padOsc3.start(now);
    this.padLfo.start(now);

    this.nextStepTime = now + 0.08;
    this.currentStep = 0;
    this.barIndex = 0;
    this.initialized = true;
    return true;
  }

  private applyThemeHarmony(theme: LevelTheme): void {
    if (!this.ctx || !this.padOsc1 || !this.padOsc2 || !this.padOsc3) return;
    if (this.currentTheme === theme) return;
    this.currentTheme = theme;
    const now = this.ctx.currentTime;
    if (theme === 'arctic') {
      // C minor cold open fifths
      this.padOsc1.frequency.setTargetAtTime(65.41, now, 0.8);
      this.padOsc2.frequency.setTargetAtTime(98.0, now, 0.8);
      this.padOsc3.frequency.setTargetAtTime(155.56, now, 0.8);
    } else if (theme === 'desert') {
      // E Phrygian Dominant canyon drone (E2 + B2 + F3)
      this.padOsc1.frequency.setTargetAtTime(82.41, now, 0.8);
      this.padOsc2.frequency.setTargetAtTime(123.47, now, 0.8);
      this.padOsc3.frequency.setTargetAtTime(174.61, now, 0.8);
    } else {
      // D minor urban tactical drone
      this.padOsc1.frequency.setTargetAtTime(73.42, now, 0.8);
      this.padOsc2.frequency.setTargetAtTime(110.0, now, 0.8);
      this.padOsc3.frequency.setTargetAtTime(146.83, now, 0.8);
    }
  }

  public update(dt: number, telemetry: AdaptiveAudioTelemetry): void {
    if (!this.tryInitialize() || !this.ctx || !this.musicMasterGain || !this.musicFilter) {
      return;
    }

    this.applyThemeHarmony(telemetry.theme);

    const now = this.ctx.currentTime;
    const muted = this.musicMuted || audioEngine.isMuted();

    // Compute target combat intensity [0..1]
    let targetIntensity = 0;
    if (telemetry.phase === 'playing') {
      const recentPlayerFire = telemetry.secondsSincePlayerFire < 3.6;
      const recentEnemyFire = telemetry.secondsSinceEnemyFire < 4.0;
      const recentHurt = telemetry.secondsSincePlayerHurt < 5.0;
      const recentKill = telemetry.secondsSinceKill < 4.5;

      // Alert/tension baseline from nearby alerted hostiles
      const alertContribution = Math.min(0.46, telemetry.nearbyAlertedCount * 0.17 + telemetry.alertedEnemyCount * 0.04);
      targetIntensity = alertContribution;

      // Active firefight escalation
      if (recentPlayerFire || recentEnemyFire) {
        targetIntensity = Math.max(targetIntensity, 0.68);
        if (recentPlayerFire && recentEnemyFire) {
          targetIntensity = Math.max(targetIntensity, 0.86);
        }
      }
      if (recentHurt) {
        targetIntensity = Math.max(targetIntensity, 0.92);
      }
      if (recentKill && telemetry.nearbyAlertedCount > 0) {
        targetIntensity = Math.max(targetIntensity, 0.82);
      }
      if (telemetry.sniperLocked) {
        targetIntensity = Math.max(targetIntensity, 0.76);
      }
      if (telemetry.overdriveActive) {
        targetIntensity = 1.0;
      }
      if (telemetry.healthRatio < 0.35 && telemetry.nearbyAlertedCount > 0) {
        targetIntensity = Math.max(targetIntensity, 0.94);
      }
    }

    // Asymmetric smoothing: rapid rise when bullets fly, graceful decay back to exploration
    const rate = targetIntensity > this.combatIntensity ? 1.75 : 0.28;
    const alpha = Math.min(1, dt * rate);
    this.combatIntensity += (targetIntensity - this.combatIntensity) * alpha;
    if (this.combatIntensity < 0.005) this.combatIntensity = 0;

    // Determine high-level music state & stem target gains
    let masterVol = muted ? 0 : 0.24;
    let filterHz = 14000;
    let ambientTarget = 0.42;
    let tensionTarget = 0.0001;
    let percussionTarget = 0.0001;
    let leadTarget = 0.0001;

    if (telemetry.phase === 'intro') {
      this.musicState = 'briefing';
      masterVol = muted ? 0 : 0.14;
      filterHz = 1800;
      ambientTarget = 0.45;
    } else if (telemetry.phase === 'paused') {
      masterVol = muted ? 0 : 0.08;
      filterHz = 520;
      ambientTarget = 0.38;
      tensionTarget = Math.max(0.0001, this.combatIntensity * 0.25);
      percussionTarget = 0.0001;
    } else if (telemetry.phase === 'won') {
      this.musicState = 'victory';
      masterVol = muted ? 0 : 0.16;
      filterHz = 2600;
      ambientTarget = 0.5;
    } else if (telemetry.phase === 'lost') {
      this.musicState = 'defeat';
      masterVol = muted ? 0 : 0.13;
      filterHz = 780;
      ambientTarget = 0.42;
    } else {
      // Active gameplay dynamic layering
      const ci = this.combatIntensity;
      if (ci >= 0.58) {
        this.musicState = 'combat';
      } else if (ci >= 0.22) {
        this.musicState = 'alert';
      } else {
        this.musicState = 'exploration';
      }

      // Layer 1 (Ambient): strong in exploration, softly ducked under heavy combat
      ambientTarget = 0.46 - ci * 0.14;

      // Layer 2 (Tension bass/arp): smooth ramp starting around 0.14 -> full by 0.65
      const tensionNorm = Math.max(0, Math.min(1, (ci - 0.12) / 0.52));
      tensionTarget = 0.0001 + tensionNorm * 0.52;

      // Layer 3 (High-intensity percussion): light pulse in alert, full driving drums in combat
      const percNorm = Math.max(0, Math.min(1, (ci - 0.34) / 0.44));
      percussionTarget = 0.0001 + percNorm * 0.82;

      // Layer 4 (Heroic/intense synth lead stabs): kicks in during heavy firefight peaks
      const leadNorm = Math.max(0, Math.min(1, (ci - 0.68) / 0.28));
      leadTarget = 0.0001 + leadNorm * 0.34;

      if (this.padFilter) {
        this.padFilter.frequency.setTargetAtTime(420 + ci * 560, now, 0.25);
      }
    }

    this.musicMasterGain.gain.setTargetAtTime(masterVol, now, 0.09);
    this.musicFilter.frequency.setTargetAtTime(filterHz, now, 0.14);
    this.ambientGain?.gain.setTargetAtTime(ambientTarget, now, 0.2);
    this.tensionGain?.gain.setTargetAtTime(tensionTarget, now, 0.18);
    this.percussionGain?.gain.setTargetAtTime(percussionTarget, now, 0.12);
    this.leadGain?.gain.setTargetAtTime(leadTarget, now, 0.18);

    // Advance lookahead step sequencer only when not muted and playing/paused
    if (!muted && (telemetry.phase === 'playing' || telemetry.phase === 'intro' || telemetry.phase === 'won')) {
      this.scheduleAhead(telemetry.phase);
    } else if (this.nextStepTime < now) {
      this.nextStepTime = now + 0.08;
    }
  }

  private scheduleAhead(phase: GamePhase): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    const bpm = this.currentTheme === 'desert' ? 128 : this.currentTheme === 'arctic' ? 124 : 118;
    const sixteenthDur = 60 / bpm / 4;

    // Catch up cleanly if frame stalled (e.g. tab unfocused)
    if (this.nextStepTime < now - 0.15) {
      this.nextStepTime = now + 0.04;
    }

    const lookahead = 0.14;
    while (this.nextStepTime < now + lookahead) {
      this.scheduleStep(this.currentStep, this.nextStepTime, sixteenthDur, phase);
      this.nextStepTime += sixteenthDur;
      this.currentStep = (this.currentStep + 1) % 16;
      if (this.currentStep === 0) {
        this.barIndex = (this.barIndex + 1) % 4;
      }
    }
  }

  private scheduleStep(step: number, time: number, stepDur: number, phase: GamePhase): void {
    if (!this.ctx) return;

    // Subtle exploration harmonic sonar pulse on beat 1 & 9 even when calm
    if (step === 0 || step === 8) {
      this.triggerAmbientPulse(time, step === 0);
    }

    if (phase !== 'playing') return;

    const bassFreq = (
      this.currentTheme === 'desert'
        ? DESERT_BASS_PATTERN
        : this.currentTheme === 'arctic'
          ? ARCTIC_BASS_PATTERN
          : URBAN_BASS_PATTERN
    )[step];
    const arpFreq = (
      this.currentTheme === 'desert'
        ? DESERT_ARP_PATTERN
        : this.currentTheme === 'arctic'
          ? ARCTIC_ARP_PATTERN
          : URBAN_ARP_PATTERN
    )[step];
    const leadFreq = (
      this.currentTheme === 'desert'
        ? DESERT_LEAD_PATTERN
        : this.currentTheme === 'arctic'
          ? ARCTIC_LEAD_PATTERN
          : URBAN_LEAD_PATTERN
    )[step];

    // Layer 2: Driving bass ostinato & arpeggio
    if (this.combatIntensity > 0.1 && this.tensionGain) {
      if (bassFreq > 0) {
        this.triggerBassNote(time, bassFreq, stepDur * 1.45);
      }
      if (arpFreq > 0 && (step % 2 === 0 || this.combatIntensity > 0.5)) {
        this.triggerArpNote(time, arpFreq, stepDur * 0.9);
      }
    }

    // Layer 3: High-intensity tactical percussion
    if (this.combatIntensity > 0.3 && this.percussionGain) {
      const kickVel = KICK_STEPS[step];
      if (kickVel > 0) {
        this.triggerKick(time, kickVel);
      }
      const snareVel = SNARE_STEPS[step];
      if (snareVel > 0 && (snareVel >= 0.9 || this.combatIntensity > 0.6)) {
        this.triggerSnare(time, snareVel);
      }
      const hatVel = HAT_STEPS[step];
      if (hatVel > 0 && (step % 2 === 0 || this.combatIntensity > 0.55)) {
        this.triggerHiHat(time, hatVel, step === 14);
      }
      // Dramatic tom fill at the end of every 4th bar during peak combat
      const tomVel = TOM_STEPS[step];
      if (tomVel > 0 && this.barIndex === 3 && this.combatIntensity > 0.65) {
        this.triggerTom(time, tomVel, step);
      }
    }

    // Layer 4: Peak firefight brassy synth stab
    if (this.combatIntensity > 0.66 && leadFreq > 0 && this.leadGain) {
      this.triggerLeadStab(time, leadFreq, stepDur * 1.8);
    }
  }

  private triggerAmbientPulse(time: number, downbeat: boolean): void {
    if (!this.ctx || !this.ambientGain) return;
    const freq =
      this.currentTheme === 'desert'
        ? downbeat
          ? 659.25
          : 493.88
        : this.currentTheme === 'arctic'
          ? downbeat
            ? 523.25
            : 392.0
          : downbeat
            ? 440.0
            : 293.66;
    const osc = this.ctx.createOscillator();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(freq, time);
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.0001, time);
    g.gain.linearRampToValueAtTime(downbeat ? 0.085 : 0.055, time + 0.03);
    g.gain.exponentialRampToValueAtTime(0.0001, time + 0.85);
    osc.connect(g).connect(this.ambientGain);
    osc.start(time);
    osc.stop(time + 0.9);
  }

  private triggerBassNote(time: number, freq: number, dur: number): void {
    if (!this.ctx || !this.tensionGain) return;
    const osc = this.ctx.createOscillator();
    osc.type = 'sawtooth';
    osc.frequency.setValueAtTime(freq, time);

    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(220 + this.combatIntensity * 520, time);
    filter.frequency.exponentialRampToValueAtTime(110, time + dur);
    filter.Q.value = 2.2;

    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.001, time);
    g.gain.linearRampToValueAtTime(0.42, time + 0.012);
    g.gain.exponentialRampToValueAtTime(0.001, time + dur);

    osc.connect(filter).connect(g).connect(this.tensionGain);
    osc.start(time);
    osc.stop(time + dur + 0.02);
  }

  private triggerArpNote(time: number, freq: number, dur: number): void {
    if (!this.ctx || !this.tensionGain) return;
    const osc = this.ctx.createOscillator();
    osc.type = 'triangle';
    osc.frequency.setValueAtTime(freq, time);

    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.setValueAtTime(freq * 2.2, time);
    filter.Q.value = 1.6;

    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.001, time);
    g.gain.linearRampToValueAtTime(0.18, time + 0.008);
    g.gain.exponentialRampToValueAtTime(0.001, time + dur);

    osc.connect(filter).connect(g).connect(this.tensionGain);
    osc.start(time);
    osc.stop(time + dur + 0.02);
  }

  private triggerKick(time: number, velocity: number): void {
    if (!this.ctx || !this.percussionGain) return;
    const osc = this.ctx.createOscillator();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(145, time);
    osc.frequency.exponentialRampToValueAtTime(42, time + 0.09);

    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.75 * velocity, time);
    g.gain.exponentialRampToValueAtTime(0.001, time + 0.22);

    osc.connect(g).connect(this.percussionGain);
    osc.start(time);
    osc.stop(time + 0.24);
  }

  private triggerSnare(time: number, velocity: number): void {
    if (!this.ctx || !this.percussionGain || !this.noiseBuffer) return;

    // Crisp filtered noise burst
    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const hp = this.ctx.createBiquadFilter();
    hp.type = 'bandpass';
    hp.frequency.setValueAtTime(1850, time);
    hp.Q.value = 0.85;

    const nGain = this.ctx.createGain();
    nGain.gain.setValueAtTime(0.46 * velocity, time);
    nGain.gain.exponentialRampToValueAtTime(0.001, time + 0.14);

    noise.connect(hp).connect(nGain).connect(this.percussionGain);
    noise.start(time);
    noise.stop(time + 0.16);

    // Pitched snare snap body
    const body = this.ctx.createOscillator();
    body.type = 'triangle';
    body.frequency.setValueAtTime(215, time);
    body.frequency.exponentialRampToValueAtTime(115, time + 0.07);
    const bGain = this.ctx.createGain();
    bGain.gain.setValueAtTime(0.32 * velocity, time);
    bGain.gain.exponentialRampToValueAtTime(0.001, time + 0.085);
    body.connect(bGain).connect(this.percussionGain);
    body.start(time);
    body.stop(time + 0.095);
  }

  private triggerHiHat(time: number, velocity: number, open: boolean): void {
    if (!this.ctx || !this.percussionGain || !this.noiseBuffer) return;
    const noise = this.ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    const hp = this.ctx.createBiquadFilter();
    hp.type = 'highpass';
    hp.frequency.setValueAtTime(open ? 6800 : 8400, time);

    const dur = open ? 0.14 : 0.045;
    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.16 * velocity, time);
    g.gain.exponentialRampToValueAtTime(0.001, time + dur);

    noise.connect(hp).connect(g).connect(this.percussionGain);
    noise.start(time);
    noise.stop(time + dur + 0.015);
  }

  private triggerTom(time: number, velocity: number, step: number): void {
    if (!this.ctx || !this.percussionGain) return;
    const pitch = step === 13 ? 130 : step === 14 ? 105 : 82;
    const osc = this.ctx.createOscillator();
    osc.type = 'triangle';
    osc.frequency.setValueAtTime(pitch * 1.35, time);
    osc.frequency.exponentialRampToValueAtTime(pitch * 0.65, time + 0.16);

    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.45 * velocity, time);
    g.gain.exponentialRampToValueAtTime(0.001, time + 0.19);
    osc.connect(g).connect(this.percussionGain);
    osc.start(time);
    osc.stop(time + 0.21);
  }

  private triggerLeadStab(time: number, freq: number, dur: number): void {
    if (!this.ctx || !this.leadGain) return;
    const osc = this.ctx.createOscillator();
    osc.type = 'sawtooth';
    osc.frequency.setValueAtTime(freq, time);

    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(2200, time);
    filter.frequency.exponentialRampToValueAtTime(620, time + dur);
    filter.Q.value = 1.8;

    const g = this.ctx.createGain();
    g.gain.setValueAtTime(0.001, time);
    g.gain.linearRampToValueAtTime(0.24, time + 0.015);
    g.gain.exponentialRampToValueAtTime(0.001, time + dur);

    osc.connect(filter).connect(g).connect(this.leadGain);
    osc.start(time);
    osc.stop(time + dur + 0.02);
  }

  public dispose(): void {
    const nodes: (AudioNode | null)[] = [
      this.padOsc1,
      this.padOsc2,
      this.padOsc3,
      this.padLfo,
      this.padLfoGain,
      this.padFilter,
      this.ambientGain,
      this.tensionGain,
      this.percussionGain,
      this.leadGain,
      this.musicFilter,
      this.musicMasterGain,
    ];
    for (const n of nodes) {
      if (!n) continue;
      try {
        if ('stop' in n && typeof (n as OscillatorNode).stop === 'function') {
          (n as OscillatorNode).stop();
        }
        n.disconnect();
      } catch {
        // ignore already stopped nodes
      }
    }
    this.padOsc1 = null;
    this.padOsc2 = null;
    this.padOsc3 = null;
    this.padLfo = null;
    this.padLfoGain = null;
    this.padFilter = null;
    this.ambientGain = null;
    this.tensionGain = null;
    this.percussionGain = null;
    this.leadGain = null;
    this.musicFilter = null;
    this.musicMasterGain = null;
    this.initialized = false;
  }
}
