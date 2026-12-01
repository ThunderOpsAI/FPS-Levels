import * as THREE from 'three';

export type QualityTier = 'low' | 'medium' | 'high' | 'ultra';

export interface QualityPreset {
  tier: QualityTier;
  label: string;
  pixelRatioCap: number;
  shadows: 'single' | 'csm';
  shadowMapSize: number;
  csmCascades: number;
  postProcessing: boolean;
  gtao: boolean;
  bloom: boolean;
  smaa: boolean;
  lut: boolean;
  envMapIntensityScale: number;
}

export const QUALITY_PRESETS: Record<QualityTier, QualityPreset> = {
  low: {
    tier: 'low',
    label: 'Low',
    pixelRatioCap: 1.0,
    shadows: 'single',
    shadowMapSize: 1024,
    csmCascades: 1,
    postProcessing: false,
    gtao: false,
    bloom: false,
    smaa: false,
    lut: false,
    envMapIntensityScale: 0.75,
  },
  medium: {
    tier: 'medium',
    label: 'Medium',
    pixelRatioCap: 1.25,
    shadows: 'csm',
    shadowMapSize: 1024,
    csmCascades: 3,
    postProcessing: true,
    gtao: false,
    bloom: true,
    smaa: true,
    lut: true,
    envMapIntensityScale: 0.9,
  },
  high: {
    tier: 'high',
    label: 'High',
    pixelRatioCap: 1.5,
    shadows: 'csm',
    shadowMapSize: 2048,
    csmCascades: 3,
    postProcessing: true,
    gtao: true,
    bloom: true,
    smaa: true,
    lut: true,
    envMapIntensityScale: 1.0,
  },
  ultra: {
    tier: 'ultra',
    label: 'Ultra',
    pixelRatioCap: 2.0,
    shadows: 'csm',
    shadowMapSize: 2048,
    csmCascades: 3,
    postProcessing: true,
    gtao: true,
    bloom: true,
    smaa: true,
    lut: true,
    envMapIntensityScale: 1.15,
  },
};

const STORAGE_KEY = 'fps_levels_quality_tier';

export function loadSavedQualityTier(): QualityTier | null {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (raw === 'low' || raw === 'medium' || raw === 'high' || raw === 'ultra') {
      return raw;
    }
  } catch {
    // Ignore storage errors
  }
  return null;
}

export function saveQualityTier(tier: QualityTier): void {
  try {
    window.localStorage.setItem(STORAGE_KEY, tier);
  } catch {
    // Ignore storage errors
  }
}

export function detectQualityTier(
  renderer: THREE.WebGLRenderer,
  isSoftwareGl: boolean,
): QualityTier {
  if (isSoftwareGl || !renderer.capabilities.isWebGL2) {
    return 'low';
  }
  const cores = typeof navigator !== 'undefined' ? navigator.hardwareConcurrency || 4 : 4;
  const dpr = typeof window !== 'undefined' ? window.devicePixelRatio || 1 : 1;
  if (cores >= 8 && dpr >= 1.5) {
    return 'high';
  }
  if (cores >= 4) {
    return 'medium';
  }
  return 'low';
}

export class AdaptiveResolutionScaler {
  private scale = 1.0;
  private avgFrameMs = 16.67;
  private cooldown = 0;

  public get currentScale(): number {
    return this.scale;
  }

  public get averageFrameMs(): number {
    return this.avgFrameMs;
  }

  public reset(): void {
    this.scale = 1.0;
    this.avgFrameMs = 16.67;
    this.cooldown = 0;
  }

  /**
   * Updates rolling frame time and returns a new scale if it changed, or null.
   */
  public update(frameMs: number, dt: number): number | null {
    const clampedMs = Math.min(100, Math.max(1, frameMs));
    this.avgFrameMs = this.avgFrameMs * 0.92 + clampedMs * 0.08;
    this.cooldown = Math.max(0, this.cooldown - dt);
    if (this.cooldown > 0) return null;

    let nextScale = this.scale;
    if (this.avgFrameMs > 19.5 && this.scale > 0.65) {
      nextScale = Math.max(0.65, Math.round((this.scale - 0.1) * 100) / 100);
    } else if (this.avgFrameMs < 13.5 && this.scale < 1.0) {
      nextScale = Math.min(1.0, Math.round((this.scale + 0.05) * 100) / 100);
    }

    if (nextScale !== this.scale) {
      this.scale = nextScale;
      this.cooldown = 1.25;
      return nextScale;
    }
    return null;
  }
}
