import * as THREE from 'three';
import { GLTFLoader, type GLTF } from 'three/addons/loaders/GLTFLoader.js';
import { DRACOLoader } from 'three/addons/loaders/DRACOLoader.js';
import { KTX2Loader } from 'three/addons/loaders/KTX2Loader.js';
import { MeshoptDecoder } from 'three/addons/libs/meshopt_decoder.module.js';
import * as SkeletonUtils from 'three/addons/utils/SkeletonUtils.js';

export type AssetCategory =
  | 'weapon'
  | 'character'
  | 'vehicle'
  | 'prop'
  | 'building';

export interface AssetManifestEntry {
  id: string;
  category: AssetCategory;
  path: string;
  triangleBudget?: number;
  lodPaths?: string[];
  requiredNodes?: string[];
}

export interface AssetManifest {
  version: number;
  assets: Record<string, Omit<AssetManifestEntry, 'id'>>;
}

export interface AssetLoadProgress {
  loaded: number;
  total: number;
  ratio: number;
  currentId: string | null;
  done: boolean;
}

export interface AssetValidationResult {
  valid: boolean;
  missingNodes: string[];
  triangleCount: number;
}

const DEFAULT_REQUIRED_NODES: Record<AssetCategory, string[]> = {
  weapon: ['muzzle', 'grip'],
  character: ['head', 'torso'],
  vehicle: ['chassis'],
  prop: [],
  building: [],
};

const DRACO_DECODER_PATH = 'https://www.gstatic.com/draco/versioned/decoders/1.5.7/';
const KTX2_TRANSCODER_PATH = 'https://unpkg.com/three@0.172.0/examples/jsm/libs/basis/';

export class AssetManager {
  private readonly gltfLoader: GLTFLoader;
  private readonly dracoLoader: DRACOLoader;
  private readonly ktx2Loader: KTX2Loader;
  private readonly cache = new Map<string, GLTF>();
  private readonly skinnedFlags = new Map<string, boolean>();
  private readonly materialCache = new Map<string, THREE.Material>();
  private readonly failedIds = new Set<string>();
  private manifest: AssetManifest = { version: 1, assets: {} };
  private preloadPromise: Promise<void> | null = null;
  private ktx2Initialized = false;

  constructor() {
    this.dracoLoader = new DRACOLoader();
    this.dracoLoader.setDecoderPath(DRACO_DECODER_PATH);

    this.ktx2Loader = new KTX2Loader();
    this.ktx2Loader.setTranscoderPath(KTX2_TRANSCODER_PATH);

    this.gltfLoader = new GLTFLoader();
    this.gltfLoader.setDRACOLoader(this.dracoLoader);
    this.gltfLoader.setMeshoptDecoder(MeshoptDecoder);
    this.gltfLoader.setKTX2Loader(this.ktx2Loader);
  }

  public initRendererSupport(renderer: THREE.WebGLRenderer): void {
    if (this.ktx2Initialized) return;
    try {
      this.ktx2Loader.detectSupport(renderer);
      this.ktx2Initialized = true;
    } catch (err) {
      console.warn('[AssetManager] KTX2Loader support detection failed:', err);
    }
  }

  public async preload(
    onProgress?: (progress: AssetLoadProgress) => void,
    manifestUrl = '/assets/manifest.json',
  ): Promise<void> {
    if (this.preloadPromise) {
      return this.preloadPromise;
    }

    this.preloadPromise = this.runPreload(onProgress, manifestUrl);
    return this.preloadPromise;
  }

  private async runPreload(
    onProgress: ((progress: AssetLoadProgress) => void) | undefined,
    manifestUrl: string,
  ): Promise<void> {
    try {
      const response = await fetch(manifestUrl);
      if (!response.ok) {
        console.warn(
          `[AssetManager] Failed to fetch manifest (${response.status}); using procedural fallbacks.`,
        );
        onProgress?.({ loaded: 0, total: 0, ratio: 1, currentId: null, done: true });
        return;
      }
      const parsed = (await response.json()) as Partial<AssetManifest>;
      this.manifest = {
        version: parsed.version ?? 1,
        assets: parsed.assets ?? {},
      };
    } catch (err) {
      console.warn('[AssetManager] Error loading manifest.json; using procedural fallbacks:', err);
      onProgress?.({ loaded: 0, total: 0, ratio: 1, currentId: null, done: true });
      return;
    }

    const entries = Object.entries(this.manifest.assets);
    const total = entries.length;
    if (total === 0) {
      onProgress?.({ loaded: 0, total: 0, ratio: 1, currentId: null, done: true });
      return;
    }

    let loaded = 0;
    for (const [id, rawEntry] of entries) {
      onProgress?.({
        loaded,
        total,
        ratio: loaded / total,
        currentId: id,
        done: false,
      });

      const entry: AssetManifestEntry = { id, ...rawEntry };
      await this.loadEntry(entry);
      loaded += 1;
    }

    onProgress?.({
      loaded: total,
      total,
      ratio: 1,
      currentId: null,
      done: true,
    });
  }

  private async loadEntry(entry: AssetManifestEntry): Promise<void> {
    try {
      const gltf = await this.gltfLoader.loadAsync(entry.path);
      const validation = this.validateAssetScene(
        entry.id,
        entry.category,
        gltf.scene,
        entry.requiredNodes,
      );

      if (!validation.valid) {
        this.failedIds.add(entry.id);
        return;
      }

      if (
        entry.triangleBudget !== undefined &&
        validation.triangleCount > entry.triangleBudget
      ) {
        console.warn(
          `[AssetManager] Asset "${entry.id}" exceeds triangle budget: ${validation.triangleCount} > ${entry.triangleBudget}`,
        );
      }

      let hasSkinnedMesh = false;
      gltf.scene.traverse((obj) => {
        if ((obj as THREE.SkinnedMesh).isSkinnedMesh) {
          hasSkinnedMesh = true;
        }
        if ((obj as THREE.Mesh).isMesh) {
          const mesh = obj as THREE.Mesh;
          if (Array.isArray(mesh.material)) {
            mesh.material = mesh.material.map((m) => this.cacheMaterial(m));
          } else if (mesh.material) {
            mesh.material = this.cacheMaterial(mesh.material);
          }
        }
      });

      this.skinnedFlags.set(entry.id, hasSkinnedMesh);
      this.cache.set(entry.id, gltf);
    } catch (err) {
      console.error(`[AssetManager] Failed to load "${entry.id}" from "${entry.path}":`, err);
      this.failedIds.add(entry.id);
    }
  }

  private cacheMaterial(material: THREE.Material): THREE.Material {
    const key = material.name ? `named:${material.name}` : `uuid:${material.uuid}`;
    const existing = this.materialCache.get(key);
    if (existing) {
      return existing;
    }
    this.materialCache.set(key, material);
    return material;
  }

  public validateAssetScene(
    id: string,
    category: AssetCategory,
    root: THREE.Object3D,
    customRequiredNodes?: string[],
  ): AssetValidationResult {
    const required = customRequiredNodes ?? DEFAULT_REQUIRED_NODES[category] ?? [];
    const presentNames = new Set<string>();
    let triangleCount = 0;

    root.traverse((obj) => {
      if (obj.name) {
        presentNames.add(obj.name);
      }
      if ((obj as THREE.Mesh).isMesh) {
        const mesh = obj as THREE.Mesh;
        const geo = mesh.geometry;
        if (geo) {
          if (geo.index) {
            triangleCount += Math.floor(geo.index.count / 3);
          } else if (geo.attributes.position) {
            triangleCount += Math.floor(geo.attributes.position.count / 3);
          }
        }
      }
    });

    const missingNodes = required.filter((nodeName) => !presentNames.has(nodeName));
    if (missingNodes.length > 0) {
      console.error(
        `[AssetManager] Validation failed for "${id}" (${category}): missing required node(s): ${missingNodes.join(', ')}`,
      );
      return { valid: false, missingNodes, triangleCount };
    }

    return { valid: true, missingNodes: [], triangleCount };
  }

  public hasAsset(id: string): boolean {
    return this.cache.has(id) && !this.failedIds.has(id);
  }

  public getModelClone(id: string): THREE.Group | null {
    const gltf = this.cache.get(id);
    if (!gltf || this.failedIds.has(id)) {
      return null;
    }

    if (this.skinnedFlags.get(id)) {
      return SkeletonUtils.clone(gltf.scene) as THREE.Group;
    }
    return gltf.scene.clone(true);
  }

  public resolveOrFallback<T>(
    id: string,
    fallbackFactory: () => T,
    adapter?: (scene: THREE.Group) => T,
  ): T {
    if (!this.hasAsset(id) || !adapter) {
      return fallbackFactory();
    }
    const clone = this.getModelClone(id);
    if (!clone) {
      return fallbackFactory();
    }
    try {
      return adapter(clone);
    } catch (err) {
      console.error(`[AssetManager] Adapter failed for "${id}", falling back to procedural:`, err);
      return fallbackFactory();
    }
  }

  public dispose(): void {
    this.dracoLoader.dispose();
    this.ktx2Loader.dispose();
    this.cache.clear();
    this.skinnedFlags.clear();
    this.materialCache.clear();
    this.failedIds.clear();
    this.preloadPromise = null;
  }
}

export const assetManager = new AssetManager();
