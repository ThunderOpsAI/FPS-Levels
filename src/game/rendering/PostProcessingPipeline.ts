import * as THREE from 'three';
import { EffectComposer } from 'three/addons/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/addons/postprocessing/RenderPass.js';
import { UnrealBloomPass } from 'three/addons/postprocessing/UnrealBloomPass.js';
import { SMAAPass } from 'three/addons/postprocessing/SMAAPass.js';
import { GTAOPass } from 'three/addons/postprocessing/GTAOPass.js';
import { ShaderPass } from 'three/addons/postprocessing/ShaderPass.js';
import { OutputPass } from 'three/addons/postprocessing/OutputPass.js';
import type { MissionId } from '../types';
import type { QualityPreset } from './QualitySettings';

const ColorGradeVignetteChromaticShader = {
  uniforms: {
    tDiffuse: { value: null },
    uTint: { value: new THREE.Vector3(1.0, 1.0, 1.0) },
    uContrast: { value: 1.04 },
    uSaturation: { value: 1.05 },
    uVignette: { value: 0.22 },
    uChromatic: { value: 0.0 },
    uLutEnabled: { value: 1.0 },
  },
  vertexShader: `
    varying vec2 vUv;
    void main() {
      vUv = uv;
      gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);
    }
  `,
  fragmentShader: `
    uniform sampler2D tDiffuse;
    uniform vec3 uTint;
    uniform float uContrast;
    uniform float uSaturation;
    uniform float uVignette;
    uniform float uChromatic;
    uniform float uLutEnabled;
    varying vec2 vUv;

    void main() {
      vec2 dir = vUv - vec2(0.5);
      float dist = length(dir);
      vec2 offset = dir * uChromatic * dist * 0.025;

      float r = texture2D(tDiffuse, vUv + offset).r;
      float g = texture2D(tDiffuse, vUv).g;
      float b = texture2D(tDiffuse, vUv - offset).b;
      vec3 col = vec3(r, g, b);

      if (uLutEnabled > 0.5) {
        col *= uTint;
        col = (col - 0.5) * uContrast + 0.5;
        float luma = dot(col, vec3(0.2126, 0.7152, 0.0722));
        col = mix(vec3(luma), col, uSaturation);
      }

      float vig = smoothstep(0.45, 0.95, dist);
      col *= 1.0 - vig * uVignette;

      gl_FragColor = vec4(clamp(col, 0.0, 1.0), 1.0);
    }
  `,
};

const MISSION_GRADE_PRESETS: Record<
  MissionId,
  { tint: [number, number, number]; contrast: number; saturation: number }
> = {
  mission_01: { tint: [1.03, 0.99, 0.96], contrast: 1.06, saturation: 1.08 },
  mission_02: { tint: [0.95, 1.0, 1.05], contrast: 1.04, saturation: 0.96 },
  mission_03: { tint: [1.05, 1.01, 0.93], contrast: 1.07, saturation: 1.1 },
};

export class PostProcessingPipeline {
  private readonly renderer: THREE.WebGLRenderer;
  private readonly scene: THREE.Scene;
  private readonly camera: THREE.PerspectiveCamera;
  private readonly composer: EffectComposer;
  private readonly renderPass: RenderPass;
  private readonly gtaoPass: GTAOPass;
  private readonly bloomPass: UnrealBloomPass;
  private readonly gradePass: ShaderPass;
  private readonly smaaPass: SMAAPass;
  private readonly outputPass: OutputPass;
  private enabled = false;

  constructor(
    renderer: THREE.WebGLRenderer,
    scene: THREE.Scene,
    camera: THREE.PerspectiveCamera,
    width: number,
    height: number,
  ) {
    this.renderer = renderer;
    this.scene = scene;
    this.camera = camera;

    this.composer = new EffectComposer(renderer);
    this.renderPass = new RenderPass(scene, camera);
    this.composer.addPass(this.renderPass);

    this.gtaoPass = new GTAOPass(scene, camera, width, height);
    this.gtaoPass.output = GTAOPass.OUTPUT.Default;
    this.gtaoPass.enabled = false;
    this.composer.addPass(this.gtaoPass);

    this.bloomPass = new UnrealBloomPass(
      new THREE.Vector2(width, height),
      0.32, // strength
      0.35, // radius
      0.88, // threshold (selective for emissives & muzzle flash)
    );
    this.bloomPass.enabled = false;
    this.composer.addPass(this.bloomPass);

    this.gradePass = new ShaderPass(ColorGradeVignetteChromaticShader);
    this.composer.addPass(this.gradePass);

    this.smaaPass = new SMAAPass(width, height);
    this.smaaPass.enabled = false;
    this.composer.addPass(this.smaaPass);

    this.outputPass = new OutputPass();
    this.composer.addPass(this.outputPass);
  }

  public applyQualityPreset(preset: QualityPreset): void {
    this.enabled = preset.postProcessing;
    this.gtaoPass.enabled = preset.postProcessing && preset.gtao;
    this.bloomPass.enabled = preset.postProcessing && preset.bloom;
    this.smaaPass.enabled = preset.postProcessing && preset.smaa;
    this.gradePass.uniforms.uLutEnabled.value = preset.lut ? 1.0 : 0.0;
  }

  public setMission(missionId: MissionId): void {
    const grade = MISSION_GRADE_PRESETS[missionId];
    this.gradePass.uniforms.uTint.value.set(grade.tint[0], grade.tint[1], grade.tint[2]);
    this.gradePass.uniforms.uContrast.value = grade.contrast;
    this.gradePass.uniforms.uSaturation.value = grade.saturation;
  }

  public setDamageAberration(amount: number): void {
    this.gradePass.uniforms.uChromatic.value = THREE.MathUtils.clamp(amount, 0, 1);
  }

  public setSize(width: number, height: number, pixelRatio: number): void {
    this.composer.setPixelRatio(pixelRatio);
    this.composer.setSize(width, height);
  }

  public render(): void {
    if (!this.enabled) {
      this.renderer.render(this.scene, this.camera);
      return;
    }
    this.composer.render();
  }

  public dispose(): void {
    this.gtaoPass.dispose();
    this.bloomPass.dispose();
    this.smaaPass.dispose();
    this.outputPass.dispose();
    this.composer.dispose();
  }
}
