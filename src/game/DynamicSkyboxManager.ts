import * as THREE from 'three';
import type { SearchlightRig } from './level';
import type { LevelTheme } from './types';

export type TimeOfDayPresetId = 'dawn' | 'day' | 'dusk' | 'night';

interface TimePreset {
  id: TimeOfDayPresetId;
  hours: number;
  label: string;
}

const TIME_PRESETS: TimePreset[] = [
  { id: 'dawn', hours: 6.35, label: 'Dawn · 06:21' },
  { id: 'day', hours: 12.5, label: 'Midday · 12:30' },
  { id: 'dusk', hours: 18.2, label: 'Dusk · 18:12' },
  { id: 'night', hours: 22.5, label: 'Night Ops · 22:30' },
];

// Reusable module-scope colors & vectors for zero per-frame GC allocations
const _dayZenith = new THREE.Color(0x2f68a8);
const _dawnZenith = new THREE.Color(0x273b66);
const _duskZenith = new THREE.Color(0x1b2747);
const _nightZenith = new THREE.Color(0x050914);

const _dayHorizon = new THREE.Color(0xc5d2de);
const _dawnHorizon = new THREE.Color(0xe69f6b);
const _duskHorizon = new THREE.Color(0xd96e3b);
const _nightHorizon = new THREE.Color(0x0f1a2e);

const _dayFog = new THREE.Color(0xa3adb8);
const _dawnFog = new THREE.Color(0x9e7a68);
const _duskFog = new THREE.Color(0x785245);
const _nightFog = new THREE.Color(0x0a111f);

const _sunDayColor = new THREE.Color(0xfff4de);
const _sunDawnColor = new THREE.Color(0xffb478);
const _sunDuskColor = new THREE.Color(0xff7f3f);
const _moonColor = new THREE.Color(0x82ace0);

const _hemiDaySky = new THREE.Color(0xdbeafe);
const _hemiTwilightSky = new THREE.Color(0x7c8fb0);
const _hemiNightSky = new THREE.Color(0x1e3a5f);
const _hemiDayGnd = new THREE.Color(0x5c5346);
const _hemiNightGnd = new THREE.Color(0x0d1321);

const _cloudDayColor = new THREE.Color(0xf8fafc);
const _cloudTwilightColor = new THREE.Color(0xfda477);
const _cloudNightColor = new THREE.Color(0x1e293b);

const _desertHorizonTint = new THREE.Color(0xe6ba83);
const _desertFogTint = new THREE.Color(0xcfa06e);
const _desertGndTint = new THREE.Color(0xa67c52);

const _tmpZenith = new THREE.Color();
const _tmpHorizon = new THREE.Color();
const _tmpFog = new THREE.Color();
const _tmpSunCol = new THREE.Color();
const _tmpCloudCol = new THREE.Color();
const _tmpHemiSky = new THREE.Color();
const _tmpHemiGnd = new THREE.Color();
const _forwardZ = new THREE.Vector3(0, 0, 1);
const _beamDir = new THREE.Vector3();

const SKY_VERTEX_SHADER = `
  varying vec3 vWorldDir;
  void main() {
    vWorldDir = normalize(position);
    gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);
  }
`;

const SKY_FRAGMENT_SHADER = `
  uniform vec3 uZenithColor;
  uniform vec3 uHorizonColor;
  uniform vec3 uSunDir;
  uniform vec3 uSunColor;
  uniform vec3 uCloudColor;
  uniform float uNightFactor;
  uniform float uTime;
  varying vec3 vWorldDir;

  float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
  }

  float hash31(vec3 p) {
    p = fract(p * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return fract((p.x + p.y) * p.z);
  }

  float noise2(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
  }

  float fbmClouds(vec2 uv) {
    float v = 0.0;
    float amp = 0.5;
    for (int i = 0; i < 4; i++) {
      v += amp * noise2(uv);
      uv = uv * 2.08 + vec2(13.7, 7.3);
      amp *= 0.5;
    }
    return v;
  }

  void main() {
    vec3 dir = normalize(vWorldDir);
    float h = clamp(dir.y, 0.0, 1.0);
    vec3 sky = mix(uHorizonColor, uZenithColor, pow(h, 0.54));

    // Sun disc + Mie atmospheric scatter halo
    vec3 sunD = normalize(uSunDir);
    float sunDot = max(dot(dir, sunD), 0.0);
    float sunGlow = pow(sunDot, 8.0) * 0.44 * (1.0 - uNightFactor * 0.92);
    float sunDisc = smoothstep(0.9982, 0.9994, sunDot) * (1.0 - uNightFactor * 0.96);
    sky += uSunColor * (sunGlow + sunDisc * 2.35);

    // Moon disc + subtle halo on opposite hemisphere at night
    vec3 moonDir = normalize(vec3(-sunD.x, max(0.2, -sunD.y), -sunD.z));
    float moonDot = max(dot(dir, moonDir), 0.0);
    float moonHalo = pow(moonDot, 36.0) * 0.28 * uNightFactor;
    float moonDisc = smoothstep(0.9988, 0.9995, moonDot) * uNightFactor;
    sky += vec3(0.78, 0.88, 1.0) * (moonHalo + moonDisc * 1.5);

    // Procedural drifting urban cloud deck above horizon
    if (dir.y > 0.04) {
      vec2 cloudUv = (dir.xz / (dir.y + 0.28)) * 1.45 + vec2(uTime * 0.014, uTime * 0.006);
      float c = fbmClouds(cloudUv);
      float cloudMask = smoothstep(0.48, 0.78, c) * smoothstep(0.04, 0.22, dir.y) * (1.0 - smoothstep(0.75, 1.0, dir.y) * 0.35);
      float sunRim = pow(sunDot, 4.0) * 0.38 * (1.0 - uNightFactor * 0.85);
      vec3 litCloud = uCloudColor + uSunColor * sunRim;
      sky = mix(sky, litCloud, cloudMask * mix(0.68, 0.36, uNightFactor));
    }

    // Crisp starfield twinkling softly at night
    if (uNightFactor > 0.14 && dir.y > 0.06) {
      vec3 grid = floor(dir * 230.0);
      float r = hash31(grid);
      if (r > 0.9964) {
        float twinkle = 0.72 + 0.28 * sin(uTime * 2.4 + r * 80.0);
        float starBright = smoothstep(0.9964, 0.9998, r) * smoothstep(0.06, 0.36, dir.y) * twinkle;
        sky += vec3(0.86, 0.92, 1.0) * starBright * uNightFactor * 0.95;
      }
    }

    gl_FragColor = vec4(sky, 1.0);
  }
`;

export interface SkyboxDynamicSources {
  streetLamps: THREE.Vector3[];
  lampGlowMat: THREE.MeshStandardMaterial;
  searchlights: SearchlightRig[];
}

export class DynamicSkyboxManager {
  private scene: THREE.Scene;
  private renderer: THREE.WebGLRenderer;
  private isSoftwareGl: boolean;

  private sunLight: THREE.DirectionalLight;
  private hemiLight: THREE.HemisphereLight;
  private rimLight: THREE.DirectionalLight;
  private skyDome: THREE.Mesh;
  private skyUniforms: {
    uZenithColor: { value: THREE.Color };
    uHorizonColor: { value: THREE.Color };
    uSunDir: { value: THREE.Vector3 };
    uSunColor: { value: THREE.Color };
    uCloudColor: { value: THREE.Color };
    uNightFactor: { value: number };
    uTime: { value: number };
  };

  private sources: SkyboxDynamicSources | null = null;
  private streetLampPool: THREE.PointLight[] = [];
  private searchlightSpotPool: { light: THREE.SpotLight; target: THREE.Object3D }[] = [];
  private enemyFlashPool: { light: THREE.PointLight; timer: number }[] = [];

  private timeOfDayHours: number;
  private transitionTargetHours: number | null = null;
  private nightFactor = 0.25;
  private theme: LevelTheme = 'urban';
  private sunDirVec = new THREE.Vector3(0.45, 0.72, 0.52).normalize();

  constructor(
    scene: THREE.Scene,
    renderer: THREE.WebGLRenderer,
    isSoftwareGl: boolean,
    initialHours = 17.25,
  ) {
    this.scene = scene;
    this.renderer = renderer;
    this.isSoftwareGl = isSoftwareGl;
    this.timeOfDayHours = ((initialHours % 24) + 24) % 24;

    this.scene.fog = new THREE.FogExp2(0x7c5848, 0.0038);

    // Three-point outdoor lighting rig
    this.hemiLight = new THREE.HemisphereLight(0xd9e4f0, 0x5c5346, 0.96);
    this.hemiLight.position.set(0, 85, 0);
    this.scene.add(this.hemiLight);

    this.sunLight = new THREE.DirectionalLight(0xffe6c2, 1.9);
    this.sunLight.position.set(-20, 88, 160);
    this.sunLight.target.position.set(-72, 0, 126);
    if (!this.isSoftwareGl) {
      this.sunLight.castShadow = true;
      this.sunLight.shadow.mapSize.set(2048, 2048);
      this.sunLight.shadow.camera.near = 10;
      this.sunLight.shadow.camera.far = 260;
      const d = 78;
      this.sunLight.shadow.camera.left = -d;
      this.sunLight.shadow.camera.right = d;
      this.sunLight.shadow.camera.top = d;
      this.sunLight.shadow.camera.bottom = -d;
      this.sunLight.shadow.bias = -0.00055;
      this.sunLight.shadow.normalBias = 0.02;
    }
    this.scene.add(this.sunLight);
    this.scene.add(this.sunLight.target);

    this.rimLight = new THREE.DirectionalLight(0x94a3b8, 0.45);
    this.rimLight.position.set(-60, 42, -90);
    this.scene.add(this.rimLight);

    // Procedural GPU Sky Dome with clouds, sun, moon, and stars
    this.skyUniforms = {
      uZenithColor: { value: _duskZenith.clone() },
      uHorizonColor: { value: _duskHorizon.clone() },
      uSunDir: { value: this.sunDirVec.clone() },
      uSunColor: { value: _sunDuskColor.clone() },
      uCloudColor: { value: _cloudTwilightColor.clone() },
      uNightFactor: { value: this.nightFactor },
      uTime: { value: 0 },
    };

    const skyGeom = new THREE.SphereGeometry(680, 28, 18);
    const skyMat = new THREE.ShaderMaterial({
      uniforms: this.skyUniforms,
      vertexShader: SKY_VERTEX_SHADER,
      fragmentShader: SKY_FRAGMENT_SHADER,
      side: THREE.BackSide,
      depthWrite: false,
      fog: false,
    });
    this.skyDome = new THREE.Mesh(skyGeom, skyMat);
    this.skyDome.frustumCulled = false;
    this.scene.add(this.skyDome);

    if (!this.isSoftwareGl) {
      for (let i = 0; i < 6; i++) {
        const pt = new THREE.PointLight(0xffaa44, 0, 28, 1.55);
        this.scene.add(pt);
        this.streetLampPool.push(pt);
      }

      for (let i = 0; i < 2; i++) {
        const spot = new THREE.SpotLight(0xfff4d6, 0, 64, 0.34, 0.58, 1.3);
        const target = new THREE.Object3D();
        this.scene.add(spot);
        this.scene.add(target);
        spot.target = target;
        this.searchlightSpotPool.push({ light: spot, target });
      }

      for (let i = 0; i < 3; i++) {
        const flash = new THREE.PointLight(0xff9933, 0, 16, 1.75);
        this.scene.add(flash);
        this.enemyFlashPool.push({ light: flash, timer: 0 });
      }
    }
  }

  public bindWorldSources(sources: SkyboxDynamicSources): void {
    this.sources = sources;
  }

  public setTheme(theme: LevelTheme): void {
    this.theme = theme;
  }

  public getFogColor(target: THREE.Color): THREE.Color {
    if (this.scene.fog instanceof THREE.FogExp2) {
      return target.copy(this.scene.fog.color);
    }
    return target.copy(_tmpFog);
  }

  public syncSkyDomeToCameraFar(cameraFar: number): void {
    // Keep sky dome comfortably inside camera.far so dynamic visibility contractions never clip the sky
    const targetRadius = Math.max(180, Math.min(680, cameraFar * 0.86));
    this.skyDome.scale.setScalar(targetRadius / 680);
  }

  public getNightFactor(): number {
    return this.nightFactor;
  }

  public isNight(): boolean {
    return this.nightFactor > 0.55;
  }

  public getTimeOfDayHours(): number {
    return this.timeOfDayHours;
  }

  public getTimeOfDayLabel(): string {
    const h = Math.floor(this.timeOfDayHours) % 24;
    const m = Math.floor((this.timeOfDayHours - Math.floor(this.timeOfDayHours)) * 60);
    const hh = String(h).padStart(2, '0');
    const mm = String(m).padStart(2, '0');
    const period =
      this.timeOfDayHours >= 5.25 && this.timeOfDayHours < 8.5
        ? 'DAWN'
        : this.timeOfDayHours >= 8.5 && this.timeOfDayHours < 16.5
          ? 'DAY'
          : this.timeOfDayHours >= 16.5 && this.timeOfDayHours < 19.75
            ? 'DUSK'
            : 'NIGHT';
    return `${hh}:${mm} · ${period}`;
  }

  public setTimeOfDay(hours: number, smooth = true): void {
    const normalized = ((hours % 24) + 24) % 24;
    if (smooth) {
      this.transitionTargetHours = normalized;
    } else {
      this.transitionTargetHours = null;
      this.timeOfDayHours = normalized;
    }
  }

  public cyclePreset(): { label: string; isNightTarget: boolean } {
    const refHours = this.transitionTargetHours ?? this.timeOfDayHours;
    let next = TIME_PRESETS[0];
    for (const preset of TIME_PRESETS) {
      if (preset.hours > refHours + 0.6) {
        next = preset;
        break;
      }
    }
    this.transitionTargetHours = next.hours;
    return {
      label: next.label,
      isNightTarget: next.id === 'night' || next.id === 'dawn',
    };
  }

  public triggerWorldMuzzleFlash(origin: THREE.Vector3, colorHex: number, cameraPos: THREE.Vector3): void {
    if (this.enemyFlashPool.length === 0) return;
    if (origin.distanceToSquared(cameraPos) > 60 * 60) return;

    let best = this.enemyFlashPool[0];
    for (let i = 1; i < this.enemyFlashPool.length; i++) {
      if (this.enemyFlashPool[i].timer < best.timer) {
        best = this.enemyFlashPool[i];
      }
    }
    best.light.position.copy(origin);
    best.light.color.setHex(colorHex);
    best.timer = 0.08;
    best.light.intensity = 6.8 + this.nightFactor * 8.5;
  }

  public update(
    dt: number,
    simTime: number,
    focusPos: THREE.Vector3,
    cameraPos: THREE.Vector3,
    advanceClock: boolean,
    weatherFogDensity?: number,
  ): void {
    if (this.transitionTargetHours !== null && dt > 0) {
      // Shortest forward wrap-around interpolation along the 24h clock
      let diff = this.transitionTargetHours - this.timeOfDayHours;
      if (diff < -12) diff += 24;
      if (diff > 12) diff -= 24;
      if (Math.abs(diff) < 0.04) {
        this.timeOfDayHours = this.transitionTargetHours;
        this.transitionTargetHours = null;
      } else {
        const step = diff * (1 - Math.exp(-3.4 * dt));
        this.timeOfDayHours = (((this.timeOfDayHours + step) % 24) + 24) % 24;
      }
    } else if (advanceClock) {
      // Smooth continuous mission cycle (~6 minutes for a full 24h loop)
      this.timeOfDayHours = (this.timeOfDayHours + dt * 0.065) % 24;
    }

    const sunAngle = ((this.timeOfDayHours - 6) / 24) * Math.PI * 2;
    const sunElev = Math.sin(sunAngle);
    const sunHoriz = Math.cos(sunAngle);
    this.sunDirVec.set(sunHoriz * 0.85, sunElev, 0.44).normalize();

    const isMorning = this.timeOfDayHours < 12;
    const dayWeight = THREE.MathUtils.clamp((sunElev + 0.06) / 0.44, 0, 1);
    const nightFactor = THREE.MathUtils.clamp((-sunElev + 0.06) / 0.32, 0, 1);
    const twilightWeight =
      Math.max(0, 1 - Math.abs(sunElev - 0.03) / 0.3) * (1 - nightFactor * 0.62);
    this.nightFactor = nightFactor;

    const twZenith = isMorning ? _dawnZenith : _duskZenith;
    const twHorizon = isMorning ? _dawnHorizon : _duskHorizon;
    const twFog = isMorning ? _dawnFog : _duskFog;
    const twSun = isMorning ? _sunDawnColor : _sunDuskColor;

    // Update sky shader uniforms
    _tmpZenith.copy(_dayZenith).lerp(twZenith, twilightWeight).lerp(_nightZenith, nightFactor);
    _tmpHorizon.copy(_dayHorizon).lerp(twHorizon, twilightWeight).lerp(_nightHorizon, nightFactor);
    if (this.theme === 'desert') {
      _tmpHorizon.lerp(_desertHorizonTint, 0.42 * (1 - nightFactor * 0.75));
    }
    _tmpSunCol.copy(_sunDayColor).lerp(twSun, twilightWeight);
    _tmpCloudCol
      .copy(_cloudDayColor)
      .lerp(_cloudTwilightColor, twilightWeight)
      .lerp(_cloudNightColor, nightFactor);

    this.skyUniforms.uZenithColor.value.copy(_tmpZenith);
    this.skyUniforms.uHorizonColor.value.copy(_tmpHorizon);
    this.skyUniforms.uSunDir.value.copy(this.sunDirVec);
    this.skyUniforms.uSunColor.value.copy(_tmpSunCol);
    this.skyUniforms.uCloudColor.value.copy(_tmpCloudCol);
    this.skyUniforms.uNightFactor.value = nightFactor;
    this.skyUniforms.uTime.value = simTime;
    this.skyDome.position.copy(cameraPos);

    // Horizon-matched atmospheric distance fog
    _tmpFog.copy(_dayFog).lerp(twFog, twilightWeight).lerp(_nightFog, nightFactor);
    if (this.theme === 'arctic') {
      _tmpFog.lerp(nightFactor > 0.5 ? _nightHorizon : _hemiDaySky, 0.34);
    } else if (this.theme === 'desert') {
      _tmpFog.lerp(nightFactor > 0.5 ? _nightFog : _desertFogTint, 0.48 * (1 - nightFactor * 0.65));
    }
    if (this.scene.fog instanceof THREE.FogExp2) {
      this.scene.fog.color.copy(_tmpFog);
      if (typeof weatherFogDensity === 'number' && Number.isFinite(weatherFogDensity)) {
        this.scene.fog.density = weatherFogDensity;
      } else {
        const baseDensity = this.theme === 'arctic' ? 0.0029 : this.theme === 'desert' ? 0.0026 : 0.0032;
        this.scene.fog.density = baseDensity + twilightWeight * 0.001 + nightFactor * 0.0016;
      }
    }

    // Subtle auto-exposure compensation between bright midday and dramatic night ops
    this.renderer.toneMappingExposure = THREE.MathUtils.lerp(1.02, 1.16, nightFactor);

    // Ambient hemisphere & rim lighting
    _tmpHemiSky.copy(_hemiDaySky).lerp(_hemiTwilightSky, twilightWeight).lerp(_hemiNightSky, nightFactor);
    _tmpHemiGnd.copy(_hemiDayGnd).lerp(_hemiNightGnd, nightFactor);
    if (this.theme === 'arctic') {
      _tmpHemiGnd.lerp(_hemiDaySky, 0.45 * (1 - nightFactor * 0.6));
    } else if (this.theme === 'desert') {
      _tmpHemiGnd.lerp(_desertGndTint, 0.55 * (1 - nightFactor * 0.7));
    }
    this.hemiLight.color.copy(_tmpHemiSky);
    this.hemiLight.groundColor.copy(_tmpHemiGnd);
    this.hemiLight.intensity = THREE.MathUtils.lerp(this.theme === 'desert' ? 1.12 : 1.04, 0.44, nightFactor);
    this.rimLight.intensity = THREE.MathUtils.lerp(0.46, 0.24, nightFactor);

    // Directional Sun / Moon light with shadow frustum anchored around player/camera focus
    if (nightFactor > 0.55) {
      this.sunLight.color.copy(_moonColor);
      this.sunLight.intensity = 0.6 * nightFactor;
      const moonY = Math.max(36, -sunElev * 96);
      this.sunLight.target.position.set(focusPos.x, 0, focusPos.z);
      this.sunLight.position.set(focusPos.x - sunHoriz * 68, moonY, focusPos.z - 40);
    } else {
      this.sunLight.color.copy(_tmpSunCol);
      this.sunLight.intensity = 2.0 * dayWeight + 0.55 * twilightWeight;
      const sunY = Math.max(28, sunElev * 96);
      this.sunLight.target.position.set(focusPos.x, 0, focusPos.z);
      this.sunLight.position.set(focusPos.x + sunHoriz * 68, sunY, focusPos.z + 40);
    }
    this.sunLight.target.updateMatrixWorld();

    // Update Korsak City streetlamps & sweeping searchlights
    if (this.sources) {
      this.updateStreetLamps(cameraPos, nightFactor);
      this.updateSearchlights(simTime, cameraPos, nightFactor);
    }

    // Decay dynamic enemy muzzle-flash lights
    for (const slot of this.enemyFlashPool) {
      if (slot.timer > 0) {
        slot.timer = Math.max(0, slot.timer - dt);
        slot.light.intensity =
          slot.timer > 0 ? (slot.timer / 0.08) * (6.8 + nightFactor * 8.5) : 0;
      }
    }
  }

  private updateStreetLamps(cameraPos: THREE.Vector3, nightFactor: number): void {
    if (!this.sources) return;
    this.sources.lampGlowMat.emissiveIntensity = 0.22 + nightFactor * 2.8;

    if (this.streetLampPool.length === 0) return;
    if (nightFactor < 0.05) {
      for (const pt of this.streetLampPool) pt.intensity = 0;
      return;
    }

    const poolCount = this.streetLampPool.length;
    const lamps = this.sources.streetLamps;
    const nearestIdx: number[] = [];
    const nearestDistSq: number[] = [];

    for (let i = 0; i < lamps.length; i++) {
      const lp = lamps[i];
      const dx = lp.x - cameraPos.x;
      const dz = lp.z - cameraPos.z;
      const dSq = dx * dx + dz * dz;
      if (nearestIdx.length < poolCount) {
        nearestIdx.push(i);
        nearestDistSq.push(dSq);
      } else {
        let maxSlot = 0;
        for (let k = 1; k < poolCount; k++) {
          if (nearestDistSq[k] > nearestDistSq[maxSlot]) maxSlot = k;
        }
        if (dSq < nearestDistSq[maxSlot]) {
          nearestIdx[maxSlot] = i;
          nearestDistSq[maxSlot] = dSq;
        }
      }
    }

    const baseIntensity = nightFactor * 24;
    for (let k = 0; k < poolCount; k++) {
      const pt = this.streetLampPool[k];
      if (k < nearestIdx.length && nearestDistSq[k] < 65 * 65) {
        const lp = lamps[nearestIdx[k]];
        pt.position.set(lp.x, lp.y - 0.15, lp.z);
        pt.intensity = baseIntensity;
      } else {
        pt.intensity = 0;
      }
    }
  }

  private updateSearchlights(simTime: number, cameraPos: THREE.Vector3, nightFactor: number): void {
    if (!this.sources) return;
    const rigs = this.sources.searchlights;
    const scores: { idx: number; dSq: number }[] = [];

    for (let i = 0; i < rigs.length; i++) {
      const rig = rigs[i];
      const sweepYaw =
        rig.baseYaw + Math.sin(simTime * rig.sweepSpeed + rig.phaseOffset) * rig.sweepArc;
      rig.pivot.rotation.order = 'YXZ';
      rig.pivot.rotation.y = sweepYaw;
      rig.pivot.rotation.x = rig.pitchAngle;
      rig.coneMat.opacity = 0.035 + nightFactor * 0.22;
      rig.lensMat.emissiveIntensity = 0.8 + nightFactor * 2.7;

      const dx = rig.origin.x - cameraPos.x;
      const dz = rig.origin.z - cameraPos.z;
      scores.push({ idx: i, dSq: dx * dx + dz * dz });
    }

    if (this.searchlightSpotPool.length === 0) return;
    scores.sort((a, b) => a.dSq - b.dSq);
    for (let k = 0; k < this.searchlightSpotPool.length; k++) {
      const slot = this.searchlightSpotPool[k];
      if (nightFactor < 0.06 || k >= scores.length) {
        slot.light.intensity = 0;
        continue;
      }
      const rig = rigs[scores[k].idx];
      slot.light.position.copy(rig.origin);
      _beamDir.copy(_forwardZ).applyQuaternion(rig.pivot.quaternion);
      slot.target.position.copy(rig.origin).addScaledVector(_beamDir, 28);
      slot.target.updateMatrixWorld();
      slot.light.intensity = nightFactor * 74;
    }
  }

  public dispose(): void {
    this.skyDome.geometry.dispose();
    (this.skyDome.material as THREE.Material).dispose();
    this.scene.remove(this.skyDome);
    this.scene.remove(this.sunLight);
    this.scene.remove(this.sunLight.target);
    this.scene.remove(this.hemiLight);
    this.scene.remove(this.rimLight);
    for (const pt of this.streetLampPool) this.scene.remove(pt);
    for (const slot of this.searchlightSpotPool) {
      this.scene.remove(slot.light);
      this.scene.remove(slot.target);
    }
    for (const slot of this.enemyFlashPool) this.scene.remove(slot.light);
  }
}
