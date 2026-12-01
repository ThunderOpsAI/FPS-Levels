import * as THREE from 'three';
import type { MissionId } from '../types';

interface MissionEnvProfile {
  zenithColor: number;
  horizonColor: number;
  groundColor: number;
  sunColor: number;
  sunIntensity: number;
  baseEnvIntensity: number;
}

const MISSION_ENV_PROFILES: Record<MissionId, MissionEnvProfile> = {
  // Urban dusk: warm amber horizon, deep indigo zenith
  mission_01: {
    zenithColor: 0x1a2642,
    horizonColor: 0xd97b43,
    groundColor: 0x262930,
    sunColor: 0xffa45b,
    sunIntensity: 3.2,
    baseEnvIntensity: 0.95,
  },
  // Arctic overcast: cool slate zenith, pale cyan-white horizon
  mission_02: {
    zenithColor: 0x5c738c,
    horizonColor: 0xc8d9e6,
    groundColor: 0x9aaec2,
    sunColor: 0xddeeff,
    sunIntensity: 2.0,
    baseEnvIntensity: 1.05,
  },
  // Desert noon: bright azure zenith, warm sand horizon
  mission_03: {
    zenithColor: 0x2868b0,
    horizonColor: 0xf2d19b,
    groundColor: 0xb58952,
    sunColor: 0xfff1d6,
    sunIntensity: 4.0,
    baseEnvIntensity: 1.0,
  },
};

export class MissionEnvironmentManager {
  private readonly renderer: THREE.WebGLRenderer;
  private readonly scene: THREE.Scene;
  private readonly isSoftwareGl: boolean;
  private readonly envCache = new Map<MissionId, THREE.Texture>();
  private currentMission: MissionId = 'mission_01';

  constructor(renderer: THREE.WebGLRenderer, scene: THREE.Scene, isSoftwareGl: boolean) {
    this.renderer = renderer;
    this.scene = scene;
    this.isSoftwareGl = isSoftwareGl;
  }

  public setMission(missionId: MissionId): void {
    this.currentMission = missionId;
    if (this.isSoftwareGl) return;

    let envTex = this.envCache.get(missionId);
    if (!envTex) {
      envTex = this.buildMissionPMREM(missionId);
      this.envCache.set(missionId, envTex);
    }
    this.scene.environment = envTex;
  }

  public updateBlend(
    nightFactor: number,
    weatherId: string,
    qualityEnvScale: number,
  ): void {
    const profile = MISSION_ENV_PROFILES[this.currentMission];
    const weatherFactor =
      weatherId === 'storm' || weatherId === 'blizzard'
        ? 0.72
        : weatherId === 'rain' || weatherId === 'sandstorm'
          ? 0.84
          : 1.0;
    const nightScale = THREE.MathUtils.lerp(1.0, 0.38, THREE.MathUtils.clamp(nightFactor, 0, 1));
    this.scene.environmentIntensity =
      profile.baseEnvIntensity * weatherFactor * nightScale * qualityEnvScale;
  }

  private buildMissionPMREM(missionId: MissionId): THREE.Texture {
    const profile = MISSION_ENV_PROFILES[missionId];
    const envScene = new THREE.Scene();

    const skyGeo = new THREE.SphereGeometry(20, 24, 16);
    const skyMat = new THREE.ShaderMaterial({
      side: THREE.BackSide,
      uniforms: {
        uZenith: { value: new THREE.Color(profile.zenithColor) },
        uHorizon: { value: new THREE.Color(profile.horizonColor) },
        uGround: { value: new THREE.Color(profile.groundColor) },
      },
      vertexShader: `
        varying vec3 vWorldPos;
        void main() {
          vec4 wp = modelMatrix * vec4(position, 1.0);
          vWorldPos = wp.xyz;
          gl_Position = projectionMatrix * viewMatrix * wp;
        }
      `,
      fragmentShader: `
        uniform vec3 uZenith;
        uniform vec3 uHorizon;
        uniform vec3 uGround;
        varying vec3 vWorldPos;
        void main() {
          float h = normalize(vWorldPos).y;
          vec3 col = h >= 0.0
            ? mix(uHorizon, uZenith, pow(h, 0.55))
            : mix(uHorizon, uGround, pow(-h, 0.45));
          gl_FragColor = vec4(col, 1.0);
        }
      `,
    });
    envScene.add(new THREE.Mesh(skyGeo, skyMat));

    const sunDisc = new THREE.Mesh(
      new THREE.SphereGeometry(1.4, 12, 12),
      new THREE.MeshBasicMaterial({
        color: new THREE.Color(profile.sunColor).multiplyScalar(profile.sunIntensity),
      }),
    );
    sunDisc.position.set(10, 7, -10);
    envScene.add(sunDisc);

    const pmrem = new THREE.PMREMGenerator(this.renderer);
    pmrem.compileEquirectangularShader();
    const renderTarget = pmrem.fromScene(envScene, 0.04);
    pmrem.dispose();
    skyGeo.dispose();
    skyMat.dispose();
    (sunDisc.geometry as THREE.BufferGeometry).dispose();
    (sunDisc.material as THREE.Material).dispose();

    return renderTarget.texture;
  }

  public dispose(): void {
    for (const tex of this.envCache.values()) {
      tex.dispose();
    }
    this.envCache.clear();
  }
}
