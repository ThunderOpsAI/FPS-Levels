import * as THREE from 'three';
import type { LevelTheme, WeatherHudState, WeatherPresetId } from './types';

interface WeatherTargetSpec {
  id: WeatherPresetId;
  label: string;
  visibilityMeters: number;
  fogDensity: number;
  cameraFar: number;
  aiDetectVisibilityMult: number;
  aiCullDistance: number;
  snowOpacity: number;
  snowFallSpeed: number;
  snowSize: number;
  fogParticleOpacity: number;
  fogParticleSize: number;
  windX: number;
  windZ: number;
}

const WEATHER_SPECS: Record<WeatherPresetId, WeatherTargetSpec> = {
  clear: {
    id: 'clear',
    label: 'Clear Skies',
    visibilityMeters: 215,
    fogDensity: 0.0029,
    cameraFar: 620,
    aiDetectVisibilityMult: 1.0,
    aiCullDistance: 124,
    snowOpacity: 0.0,
    snowFallSpeed: 0.0,
    snowSize: 0.2,
    fogParticleOpacity: 0.035,
    fogParticleSize: 13.0,
    windX: -0.6,
    windZ: 0.35,
  },
  coastal_fog: {
    id: 'coastal_fog',
    label: 'Coastal Fog',
    visibilityMeters: 132,
    fogDensity: 0.0054,
    cameraFar: 430,
    aiDetectVisibilityMult: 0.88,
    aiCullDistance: 108,
    snowOpacity: 0.0,
    snowFallSpeed: 0.0,
    snowSize: 0.2,
    fogParticleOpacity: 0.11,
    fogParticleSize: 18.5,
    windX: -1.4,
    windZ: 0.8,
  },
  arctic_snow: {
    id: 'arctic_snow',
    label: 'Arctic Snow',
    visibilityMeters: 112,
    fogDensity: 0.0064,
    cameraFar: 360,
    aiDetectVisibilityMult: 0.84,
    aiCullDistance: 112,
    snowOpacity: 0.34,
    snowFallSpeed: 3.4,
    snowSize: 0.28,
    fogParticleOpacity: 0.095,
    fogParticleSize: 17.5,
    windX: -2.3,
    windZ: 1.25,
  },
  siberian_blizzard: {
    id: 'siberian_blizzard',
    label: 'Siberian Squall',
    visibilityMeters: 68,
    fogDensity: 0.0112,
    cameraFar: 255,
    aiDetectVisibilityMult: 0.68,
    aiCullDistance: 92,
    snowOpacity: 0.48,
    snowFallSpeed: 5.4,
    snowSize: 0.34,
    fogParticleOpacity: 0.15,
    fogParticleSize: 22.0,
    windX: -5.4,
    windZ: 2.8,
  },
  desert_haze: {
    id: 'desert_haze',
    label: 'Canyon Heat Haze',
    visibilityMeters: 168,
    fogDensity: 0.0036,
    cameraFar: 560,
    aiDetectVisibilityMult: 0.96,
    aiCullDistance: 126,
    snowOpacity: 0.16,
    snowFallSpeed: 0.85,
    snowSize: 0.22,
    fogParticleOpacity: 0.07,
    fogParticleSize: 18.0,
    windX: 3.1,
    windZ: -1.4,
  },
  sandstorm: {
    id: 'sandstorm',
    label: 'Haboob Sandstorm',
    visibilityMeters: 78,
    fogDensity: 0.0094,
    cameraFar: 280,
    aiDetectVisibilityMult: 0.72,
    aiCullDistance: 96,
    snowOpacity: 0.36,
    snowFallSpeed: 1.4,
    snowSize: 0.29,
    fogParticleOpacity: 0.145,
    fogParticleSize: 24.0,
    windX: 7.4,
    windZ: -3.2,
  },
};

const URBAN_CYCLE: WeatherPresetId[] = ['clear', 'coastal_fog'];
const ARCTIC_CYCLE: WeatherPresetId[] = ['arctic_snow', 'siberian_blizzard', 'coastal_fog'];
const DESERT_CYCLE: WeatherPresetId[] = ['desert_haze', 'sandstorm', 'clear'];

export interface DynamicVisibilityProfile {
  visibilityMeters: number;
  fogDensity: number;
  cameraFar: number;
  aiDetectVisibilityMult: number;
  aiCullDistance: number;
  windX: number;
  windZ: number;
}

const _tintColor = new THREE.Color();
const _snowWhite = new THREE.Color(0xeef6ff);
const _desertDustTint = new THREE.Color(0xe5b982);

function createSoftParticleTexture(mode: 'snow' | 'fog'): THREE.CanvasTexture {
  const size = mode === 'snow' ? 64 : 128;
  const canvas = document.createElement('canvas');
  canvas.width = size;
  canvas.height = size;
  const ctx = canvas.getContext('2d');
  if (ctx) {
    const half = size / 2;
    ctx.clearRect(0, 0, size, size);
    if (mode === 'snow') {
      const grad = ctx.createRadialGradient(half, half, 0, half, half, half);
      grad.addColorStop(0, 'rgba(255, 255, 255, 0.95)');
      grad.addColorStop(0.45, 'rgba(236, 246, 255, 0.55)');
      grad.addColorStop(1, 'rgba(220, 238, 255, 0.0)');
      ctx.fillStyle = grad;
      ctx.fillRect(0, 0, size, size);
    } else {
      // Soft multi-lobe volumetric mist puff so low-opacity fog particles blend smoothly
      const lobes = [
        { x: half, y: half, r: half * 0.92, a: 0.6 },
        { x: half - size * 0.14, y: half - size * 0.06, r: half * 0.68, a: 0.42 },
        { x: half + size * 0.15, y: half + size * 0.08, r: half * 0.66, a: 0.4 },
      ];
      for (const l of lobes) {
        const grad = ctx.createRadialGradient(l.x, l.y, 0, l.x, l.y, l.r);
        grad.addColorStop(0, `rgba(226, 238, 248, ${l.a})`);
        grad.addColorStop(0.5, `rgba(208, 224, 238, ${l.a * 0.45})`);
        grad.addColorStop(1, 'rgba(195, 214, 232, 0.0)');
        ctx.fillStyle = grad;
        ctx.fillRect(0, 0, size, size);
      }
    }
  }
  const tex = new THREE.CanvasTexture(canvas);
  tex.colorSpace = THREE.SRGBColorSpace;
  tex.needsUpdate = true;
  return tex;
}

export class GlobalWeatherManager {
  private scene: THREE.Scene;
  private isSoftwareGl: boolean;
  private levelTheme: LevelTheme = 'urban';

  private presetId: WeatherPresetId = 'clear';
  private manualOverride = false;
  private weatherPhaseTimer = 0;

  // Smoothly interpolated live visibility & atmospheric parameters
  private currentVisibility = WEATHER_SPECS.clear.visibilityMeters;
  private currentFogDensity = WEATHER_SPECS.clear.fogDensity;
  private currentCameraFar = WEATHER_SPECS.clear.cameraFar;
  private currentAiDetectMult = WEATHER_SPECS.clear.aiDetectVisibilityMult;
  private currentAiCullDist = WEATHER_SPECS.clear.aiCullDistance;
  private currentSnowOpacity = WEATHER_SPECS.clear.snowOpacity;
  private currentSnowSpeed = WEATHER_SPECS.clear.snowFallSpeed;
  private currentSnowSize = WEATHER_SPECS.clear.snowSize;
  private currentFogOpacity = WEATHER_SPECS.clear.fogParticleOpacity;
  private currentFogSize = WEATHER_SPECS.clear.fogParticleSize;
  private currentWindX = WEATHER_SPECS.clear.windX;
  private currentWindZ = WEATHER_SPECS.clear.windZ;

  // Snow low-opacity particle layer
  private snowTexture: THREE.CanvasTexture;
  private snowPoints: THREE.Points;
  private snowMat: THREE.PointsMaterial;
  private snowPositions: Float32Array;
  private snowSeeds: Float32Array;

  // Drifting volumetric fog low-opacity particle layer
  private fogTexture: THREE.CanvasTexture;
  private fogPoints: THREE.Points;
  private fogMat: THREE.PointsMaterial;
  private fogPositions: Float32Array;
  private fogSeeds: Float32Array;

  constructor(scene: THREE.Scene, isSoftwareGl: boolean) {
    this.scene = scene;
    this.isSoftwareGl = isSoftwareGl;

    // 1. Snowfall particle system (low-opacity soft radial snowflakes)
    const snowCount = isSoftwareGl ? 320 : 920;
    this.snowPositions = new Float32Array(snowCount * 3);
    this.snowSeeds = new Float32Array(snowCount);
    for (let i = 0; i < snowCount; i++) {
      this.snowPositions[i * 3] = (Math.random() - 0.5) * 86;
      this.snowPositions[i * 3 + 1] = Math.random() * 32;
      this.snowPositions[i * 3 + 2] = (Math.random() - 0.5) * 86;
      this.snowSeeds[i] = Math.random() * Math.PI * 2;
    }
    const snowGeom = new THREE.BufferGeometry();
    snowGeom.setAttribute('position', new THREE.BufferAttribute(this.snowPositions, 3));
    this.snowTexture = createSoftParticleTexture('snow');
    this.snowMat = new THREE.PointsMaterial({
      color: 0xeaf4ff,
      map: this.snowTexture,
      size: 0.28,
      transparent: true,
      opacity: 0.0,
      depthWrite: false,
      sizeAttenuation: true,
    });
    this.snowPoints = new THREE.Points(snowGeom, this.snowMat);
    this.snowPoints.frustumCulled = false;
    this.snowPoints.renderOrder = 3;
    this.snowPoints.visible = false;
    this.scene.add(this.snowPoints);

    // 2. Drifting low-opacity volumetric fog / spindrift mist particle layer
    const fogCount = isSoftwareGl ? 54 : 135;
    this.fogPositions = new Float32Array(fogCount * 3);
    this.fogSeeds = new Float32Array(fogCount);
    for (let i = 0; i < fogCount; i++) {
      this.fogPositions[i * 3] = (Math.random() - 0.5) * 116;
      this.fogPositions[i * 3 + 1] = 1.2 + Math.random() * 15;
      this.fogPositions[i * 3 + 2] = (Math.random() - 0.5) * 116;
      this.fogSeeds[i] = Math.random() * Math.PI * 2;
    }
    const fogGeom = new THREE.BufferGeometry();
    fogGeom.setAttribute('position', new THREE.BufferAttribute(this.fogPositions, 3));
    this.fogTexture = createSoftParticleTexture('fog');
    this.fogMat = new THREE.PointsMaterial({
      color: 0xd8e4f0,
      map: this.fogTexture,
      size: 16.0,
      transparent: true,
      opacity: 0.04,
      depthWrite: false,
      sizeAttenuation: true,
    });
    this.fogPoints = new THREE.Points(fogGeom, this.fogMat);
    this.fogPoints.frustumCulled = false;
    this.fogPoints.renderOrder = 2;
    this.scene.add(this.fogPoints);
  }

  public configureForTheme(theme: LevelTheme, immediate = true): void {
    this.levelTheme = theme;
    this.manualOverride = false;
    this.weatherPhaseTimer = 0;
    const defaultPreset: WeatherPresetId =
      theme === 'arctic' ? 'arctic_snow' : theme === 'desert' ? 'desert_haze' : 'clear';
    this.setPreset(defaultPreset, immediate);
  }

  public setPreset(presetId: WeatherPresetId, immediate = false): void {
    this.presetId = presetId;
    if (immediate) {
      const target = WEATHER_SPECS[presetId];
      this.currentVisibility = target.visibilityMeters;
      this.currentFogDensity = target.fogDensity;
      this.currentCameraFar = target.cameraFar;
      this.currentAiDetectMult = target.aiDetectVisibilityMult;
      this.currentAiCullDist = target.aiCullDistance;
      this.currentSnowOpacity = target.snowOpacity;
      this.currentSnowSpeed = target.snowFallSpeed;
      this.currentSnowSize = target.snowSize;
      this.currentFogOpacity = target.fogParticleOpacity;
      this.currentFogSize = target.fogParticleSize;
      this.currentWindX = target.windX;
      this.currentWindZ = target.windZ;
      this.applyParticleMaterials();
    }
  }

  public cyclePreset(): WeatherHudState {
    const pool =
      this.levelTheme === 'arctic'
        ? ARCTIC_CYCLE
        : this.levelTheme === 'desert'
          ? DESERT_CYCLE
          : URBAN_CYCLE;
    const idx = pool.indexOf(this.presetId);
    const next = pool[(idx + 1) % pool.length];
    this.manualOverride = true;
    this.setPreset(next, false);
    return this.getHudState();
  }

  public getVisibilityProfile(): DynamicVisibilityProfile {
    return {
      visibilityMeters: this.currentVisibility,
      fogDensity: this.currentFogDensity,
      cameraFar: this.currentCameraFar,
      aiDetectVisibilityMult: this.currentAiDetectMult,
      aiCullDistance: this.currentAiCullDist,
      windX: this.currentWindX,
      windZ: this.currentWindZ,
    };
  }

  public getHudState(): WeatherHudState {
    const spec = WEATHER_SPECS[this.presetId];
    return {
      presetId: this.presetId,
      label: spec.label,
      visibilityMeters: Math.round(this.currentVisibility),
      snowIntensity: Math.min(1, this.currentSnowOpacity / 0.48),
      fogIntensity: Math.min(1, this.currentFogOpacity / 0.15),
      isDynamicCycle: !this.manualOverride,
    };
  }

  public update(
    dt: number,
    simTime: number,
    cameraPos: THREE.Vector3,
    ambientFogColor: THREE.Color,
    nightFactor: number,
    allowDynamicCycle: boolean,
  ): DynamicVisibilityProfile {
    // Dynamic weather cycling for Level 2 (Siberian Outpost squall fronts) & subtle coastal mist in Level 1
    if (allowDynamicCycle && !this.manualOverride) {
      this.weatherPhaseTimer += dt;
      if (this.levelTheme === 'arctic') {
        // Alternate smoothly between steady Arctic Snow (~52s) and incoming Siberian Squall (~28s)
        const cyclePos = this.weatherPhaseTimer % 80;
        const desired: WeatherPresetId = cyclePos >= 52 ? 'siberian_blizzard' : 'arctic_snow';
        if (desired !== this.presetId) {
          this.presetId = desired;
        }
      } else if (this.levelTheme === 'desert') {
        // Canyon sun haze punctuated by periodic sweeping Haboob Sandstorm fronts (~26s)
        const cyclePos = this.weatherPhaseTimer % 92;
        const desired: WeatherPresetId = cyclePos >= 66 ? 'sandstorm' : 'desert_haze';
        if (desired !== this.presetId) {
          this.presetId = desired;
        }
      } else {
        // Korsak City occasionally rolls light coastal harbor fog in after 68s
        const cyclePos = this.weatherPhaseTimer % 105;
        const desired: WeatherPresetId = cyclePos >= 68 ? 'coastal_fog' : 'clear';
        if (desired !== this.presetId) {
          this.presetId = desired;
        }
      }
    }

    const target = WEATHER_SPECS[this.presetId];
    // Subtle exposure/sector modulation on open valley / canyon gorge
    const valleyWindBoost =
      this.levelTheme === 'arctic'
        ? 0.08 * Math.sin(simTime * 0.22) + (cameraPos.z < -40 ? 0.09 : 0)
        : this.levelTheme === 'desert'
          ? 0.07 * Math.sin(simTime * 0.2) + (cameraPos.z < -80 ? 0.08 : 0)
          : 0.04 * Math.sin(simTime * 0.16);

    const targetFogDensity = target.fogDensity * (1 + valleyWindBoost + nightFactor * 0.16);
    const targetVisibility = THREE.MathUtils.clamp(
      target.visibilityMeters * (1 - valleyWindBoost * 0.55 - nightFactor * 0.1),
      54,
      230,
    );
    const targetFar = THREE.MathUtils.clamp(
      target.cameraFar * (1 - valleyWindBoost * 0.22),
      230,
      650,
    );

    const rate = 1.15;
    this.currentVisibility = THREE.MathUtils.damp(this.currentVisibility, targetVisibility, rate, dt);
    this.currentFogDensity = THREE.MathUtils.damp(this.currentFogDensity, targetFogDensity, rate, dt);
    this.currentCameraFar = THREE.MathUtils.damp(this.currentCameraFar, targetFar, rate, dt);
    this.currentAiDetectMult = THREE.MathUtils.damp(
      this.currentAiDetectMult,
      target.aiDetectVisibilityMult,
      rate,
      dt,
    );
    this.currentAiCullDist = THREE.MathUtils.damp(this.currentAiCullDist, target.aiCullDistance, rate, dt);
    this.currentSnowOpacity = THREE.MathUtils.damp(this.currentSnowOpacity, target.snowOpacity, rate, dt);
    this.currentSnowSpeed = THREE.MathUtils.damp(this.currentSnowSpeed, target.snowFallSpeed, rate, dt);
    this.currentSnowSize = THREE.MathUtils.damp(this.currentSnowSize, target.snowSize, rate, dt);
    this.currentFogOpacity = THREE.MathUtils.damp(
      this.currentFogOpacity,
      target.fogParticleOpacity * (1 + valleyWindBoost * 0.4),
      rate,
      dt,
    );
    this.currentFogSize = THREE.MathUtils.damp(this.currentFogSize, target.fogParticleSize, rate, dt);
    this.currentWindX = THREE.MathUtils.damp(this.currentWindX, target.windX, rate, dt);
    this.currentWindZ = THREE.MathUtils.damp(this.currentWindZ, target.windZ, rate, dt);

    // Harmonize snow/dust & fog particle tints with current skybox time-of-day fog color
    const particleBaseTint = this.levelTheme === 'desert' ? _desertDustTint : _snowWhite;
    _tintColor.copy(ambientFogColor).lerp(particleBaseTint, 0.58 * (1 - nightFactor * 0.45));
    this.snowMat.color.copy(_tintColor);
    _tintColor.copy(ambientFogColor).lerp(particleBaseTint, this.levelTheme === 'desert' ? 0.42 : 0.25);
    this.fogMat.color.copy(_tintColor);
    this.applyParticleMaterials();

    if (this.snowPoints.visible) {
      this.updateSnowField(dt, simTime, cameraPos);
    }
    if (this.fogPoints.visible) {
      this.updateFogField(dt, simTime, cameraPos);
    }

    return this.getVisibilityProfile();
  }

  private applyParticleMaterials(): void {
    this.snowMat.opacity = this.currentSnowOpacity;
    this.snowMat.size = this.currentSnowSize;
    this.snowPoints.visible = this.currentSnowOpacity > 0.012;

    // Keep fog particles subtle and low-opacity so world architecture stays sharp
    const swFactor = this.isSoftwareGl ? 0.85 : 1.0;
    this.fogMat.opacity = this.currentFogOpacity * swFactor;
    this.fogMat.size = this.currentFogSize;
    this.fogPoints.visible = this.currentFogOpacity > 0.01;
  }

  private updateSnowField(dt: number, simTime: number, cameraPos: THREE.Vector3): void {
    const spanXZ = 86;
    const halfXZ = spanXZ * 0.5;
    const spanY = 32;
    const focusX = cameraPos.x;
    const focusY = cameraPos.y;
    const focusZ = cameraPos.z;
    const count = this.snowSeeds.length;
    const fallBase = Math.max(1.2, this.currentSnowSpeed);

    for (let i = 0; i < count; i++) {
      const idx = i * 3;
      const seed = this.snowSeeds[i];
      let x =
        this.snowPositions[idx] +
        (this.currentWindX + Math.sin(simTime * 0.9 + seed) * 1.35) * dt;
      let y = this.snowPositions[idx + 1] - (fallBase + (seed % 1.3)) * dt;
      let z =
        this.snowPositions[idx + 2] +
        (this.currentWindZ + Math.cos(simTime * 0.72 + seed) * 1.1) * dt;

      if (y < Math.max(0.15, focusY - 11)) y += spanY;
      while (x < focusX - halfXZ) x += spanXZ;
      while (x > focusX + halfXZ) x -= spanXZ;
      while (z < focusZ - halfXZ) z += spanXZ;
      while (z > focusZ + halfXZ) z -= spanXZ;

      this.snowPositions[idx] = x;
      this.snowPositions[idx + 1] = y;
      this.snowPositions[idx + 2] = z;
    }

    const attr = this.snowPoints.geometry.getAttribute('position') as THREE.BufferAttribute;
    attr.needsUpdate = true;
  }

  private updateFogField(dt: number, simTime: number, cameraPos: THREE.Vector3): void {
    const spanXZ = 116;
    const halfXZ = spanXZ * 0.5;
    const focusX = cameraPos.x;
    const focusZ = cameraPos.z;
    const count = this.fogSeeds.length;

    for (let i = 0; i < count; i++) {
      const idx = i * 3;
      const seed = this.fogSeeds[i];
      let x =
        this.fogPositions[idx] +
        (this.currentWindX * 0.58 + Math.sin(simTime * 0.25 + seed) * 0.5) * dt;
      let y = this.fogPositions[idx + 1] + Math.sin(simTime * 0.4 + seed) * 0.14 * dt;
      let z =
        this.fogPositions[idx + 2] +
        (this.currentWindZ * 0.58 + Math.cos(simTime * 0.22 + seed) * 0.45) * dt;

      if (y < 1.0) y = 1.0;
      if (y > 16.5) y = 16.5;
      while (x < focusX - halfXZ) x += spanXZ;
      while (x > focusX + halfXZ) x -= spanXZ;
      while (z < focusZ - halfXZ) z += spanXZ;
      while (z > focusZ + halfXZ) z -= spanXZ;

      this.fogPositions[idx] = x;
      this.fogPositions[idx + 1] = y;
      this.fogPositions[idx + 2] = z;
    }

    const attr = this.fogPoints.geometry.getAttribute('position') as THREE.BufferAttribute;
    attr.needsUpdate = true;
  }

  public dispose(): void {
    this.snowPoints.geometry.dispose();
    this.snowMat.dispose();
    this.snowTexture.dispose();
    this.scene.remove(this.snowPoints);

    this.fogPoints.geometry.dispose();
    this.fogMat.dispose();
    this.fogTexture.dispose();
    this.scene.remove(this.fogPoints);
  }
}
