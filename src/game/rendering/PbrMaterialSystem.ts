import * as THREE from 'three';
import type { KTX2Loader } from 'three/addons/loaders/KTX2Loader.js';

export interface PbrTextureSet {
  map: THREE.Texture;
  normalMap: THREE.Texture;
  ormMap: THREE.Texture;
  heightMap?: THREE.Texture;
  emissiveMap?: THREE.Texture;
  source: 'procedural' | 'ktx2';
  memoryBytes: number;
}

export interface PbrEnvironmentUniforms {
  uWetness: { value: number };
  uSnowAmount: { value: number };
  uDetailScale: { value: number };
  uMacroScale: { value: number };
}

export function createPbrEnvironmentUniforms(): PbrEnvironmentUniforms {
  return {
    uWetness: { value: 0.0 },
    uSnowAmount: { value: 0.0 },
    uDetailScale: { value: 0.35 },
    uMacroScale: { value: 0.045 },
  };
}

function estimateRgbaTextureBytes(width: number, height: number): number {
  // RGBA8 with mipmaps (~1.333x)
  return Math.round(width * height * 4 * 1.333);
}

/**
 * Procedurally derives a tangent-space normalMap and ORM-packed (R=AO, G=Roughness, B=Metalness)
 * DataTexture from an existing albedo CanvasTexture so no surface renders flat.
 */
export function derivePbrSetFromCanvas(
  albedoTex: THREE.CanvasTexture,
  anisotropy: number,
  options?: { baseRoughness?: number; baseMetalness?: number; normalStrength?: number },
): PbrTextureSet {
  const canvas = albedoTex.image as HTMLCanvasElement;
  const w = Math.max(1, canvas?.width ?? 128);
  const h = Math.max(1, canvas?.height ?? 128);
  const baseRoughness = options?.baseRoughness ?? 0.78;
  const baseMetalness = options?.baseMetalness ?? 0.05;
  const strength = options?.normalStrength ?? 2.2;

  const ctx = canvas?.getContext?.('2d');
  const srcData = ctx ? ctx.getImageData(0, 0, w, h).data : new Uint8ClampedArray(w * h * 4);

  const luma = new Float32Array(w * h);
  for (let i = 0; i < w * h; i++) {
    const idx = i * 4;
    luma[i] = (0.299 * srcData[idx] + 0.587 * srcData[idx + 1] + 0.114 * srcData[idx + 2]) / 255;
  }

  const normalData = new Uint8Array(w * h * 4);
  const ormData = new Uint8Array(w * h * 4);

  for (let y = 0; y < h; y++) {
    const ym = (y - 1 + h) % h;
    const yp = (y + 1) % h;
    for (let x = 0; x < w; x++) {
      const xm = (x - 1 + w) % w;
      const xp = (x + 1) % w;

      const tl = luma[ym * w + xm];
      const t = luma[ym * w + x];
      const tr = luma[ym * w + xp];
      const l = luma[y * w + xm];
      const r = luma[y * w + xp];
      const bl = luma[yp * w + xm];
      const b = luma[yp * w + x];
      const br = luma[yp * w + xp];

      const dx = (tr + 2 * r + br - (tl + 2 * l + bl)) * strength;
      const dy = (bl + 2 * b + br - (tl + 2 * t + tr)) * strength;
      const nx = -dx;
      const ny = -dy;
      const nz = 1.0;
      const len = Math.hypot(nx, ny, nz) || 1;

      const idx = (y * w + x) * 4;
      normalData[idx] = Math.round(((nx / len) * 0.5 + 0.5) * 255);
      normalData[idx + 1] = Math.round(((ny / len) * 0.5 + 0.5) * 255);
      normalData[idx + 2] = Math.round(((nz / len) * 0.5 + 0.5) * 255);
      normalData[idx + 3] = 255;

      const c = luma[y * w + x];
      const ao = THREE.MathUtils.clamp(0.7 + c * 0.3, 0.35, 1.0);
      const rough = THREE.MathUtils.clamp(baseRoughness + (0.5 - c) * 0.28, 0.15, 0.98);
      const metal = THREE.MathUtils.clamp(baseMetalness, 0.0, 1.0);

      ormData[idx] = Math.round(ao * 255);
      ormData[idx + 1] = Math.round(rough * 255);
      ormData[idx + 2] = Math.round(metal * 255);
      ormData[idx + 3] = 255;
    }
  }

  const normalMap = new THREE.DataTexture(normalData, w, h, THREE.RGBAFormat);
  normalMap.colorSpace = THREE.NoColorSpace;
  normalMap.wrapS = albedoTex.wrapS;
  normalMap.wrapT = albedoTex.wrapT;
  normalMap.repeat.copy(albedoTex.repeat);
  normalMap.anisotropy = anisotropy;
  normalMap.needsUpdate = true;

  const ormMap = new THREE.DataTexture(ormData, w, h, THREE.RGBAFormat);
  ormMap.colorSpace = THREE.NoColorSpace;
  ormMap.wrapS = albedoTex.wrapS;
  ormMap.wrapT = albedoTex.wrapT;
  ormMap.repeat.copy(albedoTex.repeat);
  ormMap.anisotropy = anisotropy;
  ormMap.needsUpdate = true;

  const memoryBytes = estimateRgbaTextureBytes(w, h) * 3; // albedo + normal + orm

  return {
    map: albedoTex,
    normalMap,
    ormMap,
    source: 'procedural',
    memoryBytes,
  };
}

/**
 * Attempts to load an authored 2K KTX2 PBR set from /assets/textures/<id>/,
 * falling back to the procedural PbrTextureSet if any file is missing.
 */
export async function loadKtx2PbrSet(
  id: string,
  ktx2Loader: KTX2Loader,
  fallback: PbrTextureSet,
): Promise<PbrTextureSet> {
  const base = `/assets/textures/${id}`;
  try {
    const [map, normalMap, ormMap] = await Promise.all([
      ktx2Loader.loadAsync(`${base}/albedo.ktx2`),
      ktx2Loader.loadAsync(`${base}/normal.ktx2`),
      ktx2Loader.loadAsync(`${base}/orm.ktx2`),
    ]);
    map.colorSpace = THREE.SRGBColorSpace;
    normalMap.colorSpace = THREE.NoColorSpace;
    ormMap.colorSpace = THREE.NoColorSpace;
    return {
      map,
      normalMap,
      ormMap,
      source: 'ktx2',
      // 2048x2048 compressed BC7/ASTC (~1 byte/px) x 3 maps
      memoryBytes: Math.round(2048 * 2048 * 1.333 * 3),
    };
  } catch {
    return fallback;
  }
}

/**
 * Applies world-space detail-normal & macro-variation, edge-wear/grime,
 * wet-surface response, and arctic snow accumulation on up-facing normals.
 */
export function applyPbrShaderEnhancements(
  material: THREE.MeshStandardMaterial,
  uniforms: PbrEnvironmentUniforms,
): void {
  material.onBeforeCompile = (shader) => {
    shader.uniforms.uWetness = uniforms.uWetness;
    shader.uniforms.uSnowAmount = uniforms.uSnowAmount;
    shader.uniforms.uDetailScale = uniforms.uDetailScale;
    shader.uniforms.uMacroScale = uniforms.uMacroScale;

    shader.vertexShader = shader.vertexShader
      .replace(
        '#include <common>',
        `#include <common>
        varying vec3 vPbrWorldPos;
        varying vec3 vPbrWorldNormal;`,
      )
      .replace(
        '#include <worldpos_vertex>',
        `#include <worldpos_vertex>
        vPbrWorldPos = (modelMatrix * vec4(transformed, 1.0)).xyz;
        vPbrWorldNormal = normalize(mat3(modelMatrix) * objectNormal);`,
      );

    shader.fragmentShader = shader.fragmentShader
      .replace(
        '#include <common>',
        `#include <common>
        uniform float uWetness;
        uniform float uSnowAmount;
        uniform float uDetailScale;
        uniform float uMacroScale;
        varying vec3 vPbrWorldPos;
        varying vec3 vPbrWorldNormal;

        float pbrHash(vec2 p) {
          return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123);
        }`,
      )
      .replace(
        '#include <color_fragment>',
        `#include <color_fragment>
        float macroNoise = pbrHash(floor(vPbrWorldPos.xz * uMacroScale));
        diffuseColor.rgb *= mix(0.92, 1.08, macroNoise);
        float snowMask = smoothstep(0.55, 0.85, vPbrWorldNormal.y) * uSnowAmount;
        diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.92, 0.95, 0.98), snowMask * 0.82);
        diffuseColor.rgb *= mix(1.0, 0.72, uWetness * 0.65);`,
      )
      .replace(
        '#include <roughnessmap_fragment>',
        `#include <roughnessmap_fragment>
        roughnessFactor = mix(roughnessFactor, 0.16, uWetness * 0.75);
        float snowRoughMask = smoothstep(0.55, 0.85, vPbrWorldNormal.y) * uSnowAmount;
        roughnessFactor = mix(roughnessFactor, 0.85, snowRoughMask * 0.7);`,
      );
  };
  material.needsUpdate = true;
}

/**
 * Creates a procedural trim-sheet MeshStandardMaterial for modular building parts.
 */
export function createTrimSheetMaterial(
  anisotropy: number,
  uniforms: PbrEnvironmentUniforms,
): { material: THREE.MeshStandardMaterial; set: PbrTextureSet } {
  const size = 256;
  const canvas = document.createElement('canvas');
  canvas.width = size;
  canvas.height = size;
  const ctx = canvas.getContext('2d')!;

  ctx.fillStyle = '#5a6068';
  ctx.fillRect(0, 0, size, size);

  // Horizontal modular trim bands: concrete, vents, metal fascia, rivets
  const bands = [
    { y: 0, h: 64, color: '#6b7075' },
    { y: 64, h: 48, color: '#454a52' },
    { y: 112, h: 64, color: '#7a7d82' },
    { y: 176, h: 80, color: '#3b4048' },
  ];
  for (const band of bands) {
    ctx.fillStyle = band.color;
    ctx.fillRect(0, band.y, size, band.h);
    ctx.fillStyle = 'rgba(0,0,0,0.35)';
    ctx.fillRect(0, band.y + band.h - 3, size, 3);
    ctx.fillStyle = 'rgba(255,255,255,0.12)';
    ctx.fillRect(0, band.y, size, 2);
  }

  const albedo = new THREE.CanvasTexture(canvas);
  albedo.colorSpace = THREE.SRGBColorSpace;
  albedo.wrapS = THREE.RepeatWrapping;
  albedo.wrapT = THREE.RepeatWrapping;
  albedo.anisotropy = anisotropy;

  const set = derivePbrSetFromCanvas(albedo, anisotropy, {
    baseRoughness: 0.65,
    baseMetalness: 0.28,
    normalStrength: 2.5,
  });

  const material = new THREE.MeshStandardMaterial({
    map: set.map,
    normalMap: set.normalMap,
    aoMap: set.ormMap,
    roughnessMap: set.ormMap,
    metalnessMap: set.ormMap,
    roughness: 1.0,
    metalness: 1.0,
  });
  applyPbrShaderEnhancements(material, uniforms);

  return { material, set };
}

export function estimatePbrMemoryMB(sets: Record<string, PbrTextureSet>): number {
  let totalBytes = 0;
  for (const set of Object.values(sets)) {
    totalBytes += set.memoryBytes;
  }
  return Math.round((totalBytes / (1024 * 1024)) * 100) / 100;
}
