import * as THREE from 'three';
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js';
import { audioEngine } from './audio';
import { buildArenaLevel, type ArenaData, type EnemySpawnDef } from './level';
import {
  createHoverBotModel,
  createPickupModel,
  createTurretModel,
  createWeaponViewModel,
  type EnemyModelRig,
  type WeaponViewRig,
} from './models';
import { createArenaTextures, type ArenaTextures } from './textures';
import {
  WEAPON_SPECS,
  type CombatFeedEntry,
  type CompassBlip,
  type DamageIndicator,
  type EnemyType,
  type GamePhase,
  type GameStats,
  type HudSnapshot,
  type MinimapEnemy,
  type MinimapLayout,
  type MinimapRect,
  type PickupType,
  type PlayerStance,
  type ToastMessage,
  type WeaponHudState,
  type WeaponId,
} from './types';

interface WeaponRuntime {
  id: WeaponId;
  owned: boolean;
  ammo: number;
  lastShotTime: number;
  isCooling: boolean;
  rig: WeaponViewRig;
}

interface EnemyRuntime {
  id: string;
  type: EnemyType;
  alive: boolean;
  health: number;
  maxHealth: number;
  position: THREE.Vector3;
  yaw: number;
  pitch: number;
  rig: EnemyModelRig;
  hitMesh: THREE.Mesh;
  state: 'patrol' | 'idle' | 'follow' | 'attack';
  discovered: boolean;
  alerted: boolean;
  detectTime: number;
  lastFireTime: number;
  patrolPoints: THREE.Vector3[];
  patrolIndex: number;
  strafeSign: number;
  strafeTimer: number;
  hitFlashTimer: number;
  bobSeed: number;
}

interface PickupRuntime {
  id: string;
  type: PickupType;
  position: THREE.Vector3;
  collected: boolean;
  mesh: THREE.Group;
}

interface ProjectileRuntime {
  mesh: THREE.Mesh;
  position: THREE.Vector3;
  velocity: THREE.Vector3;
  fromPlayer: boolean;
  weaponId?: WeaponId;
  sourcePos?: THREE.Vector3;
  damage: number;
  explosionRadius: number;
  life: number;
  color: number;
  isDisc: boolean;
}

interface ParticleRuntime {
  mesh: THREE.Mesh;
  velocity: THREE.Vector3;
  life: number;
  maxLife: number;
  gravity: number;
  spin: number;
}

interface ShockwaveRuntime {
  mesh: THREE.Mesh;
  life: number;
  maxLife: number;
  maxScale: number;
}

// Pre-allocated scratch math helpers (zero GC inside animation loop)
const _v1 = new THREE.Vector3();
const _v2 = new THREE.Vector3();
const _v3 = new THREE.Vector3();
const _forward = new THREE.Vector3();
const _right = new THREE.Vector3();
const _up = new THREE.Vector3(0, 1, 0);
const _rayDir = new THREE.Vector3();
const _quat = new THREE.Quaternion();
const _euler = new THREE.Euler(0, 0, 0, 'YXZ');

const PLAYER_RADIUS = 0.55;
const STAND_EYE_HEIGHT = 1.68;
const CROUCH_EYE_HEIGHT = 1.05;
const WALK_SPEED = 8.4;
const SPRINT_SPEED = 12.6;
const CROUCH_SPEED = 4.8;
const GRAVITY = 24.0;
const JUMP_VELOCITY = 9.4;
const DEFAULT_FOV = 70;
const COMBO_WINDOW_SEC = 6.5;

function detectSoftwareGl(): boolean {
  const canvas = document.createElement('canvas');
  const gl = canvas.getContext('webgl2');
  if (!gl) return true;
  const ext = gl.getExtension('WEBGL_debug_renderer_info');
  const param = ext ? ext.UNMASKED_RENDERER_WEBGL : gl.RENDERER;
  const gpu = String(gl.getParameter(param));
  gl.getExtension('WEBGL_lose_context')?.loseContext();
  return /SwiftShader|llvmpipe|softpipe|Software|Basic Render/i.test(gpu);
}

export class FpsEngine {
  private container: HTMLElement;
  private onHudUpdate: (snapshot: HudSnapshot) => void;
  private onContextLost?: () => void;

  private isSoftwareGl: boolean;
  private renderer: THREE.WebGLRenderer;
  private scene: THREE.Scene;
  private camera: THREE.PerspectiveCamera;
  private textures: ArenaTextures;
  private arena: ArenaData;
  private clock = new THREE.Clock();
  private raycaster = new THREE.Raycaster();

  private frameId = 0;
  private disposed = false;

  // Game phase & settings
  private phase: GamePhase = 'intro';
  private pointerLocked = false;
  private sensitivity = 1.0;
  private simTime = 0;
  private lastHudPush = 0;

  // Player state
  private playerPos = new THREE.Vector3();
  private playerVel = new THREE.Vector3();
  private playerYaw = 0;
  private playerPitch = 0;
  private playerEyeHeight = STAND_EYE_HEIGHT;
  private isGrounded = true;
  private hasJumpedThisFrame = false;
  private health = 100;
  private maxHealth = 100;
  private footstepTimer = 0;

  // Jetpack state (mirrors Jetpack.cs)
  private jetpackUnlocked = false;
  private jetpackCanUse = false;
  private jetpackActive = false;
  private jetpackFuel = 1.0;
  private jetpackLastUse = -10;

  // Weapons state
  private weaponMount = new THREE.Group();
  private muzzleLight = new THREE.PointLight(0x38bdf8, 0, 8);
  private muzzleFlashTimer = 0;
  private weapons: Record<WeaponId, WeaponRuntime>;
  private activeWeapon: WeaponId = 'blaster';
  private weaponRecoilOffset = 0;
  private weaponBobPhase = 0;
  private weaponSwitchDip = 0;
  private isAiming = false;
  private isCharging = false;
  private chargeStartTime = 0;
  private chargeRatio = 0;
  private triggerHeld = false;
  private triggerJustPressed = false;
  private pointingAtEnemy = false;

  // Screen feedback & dynamic crosshair
  private hitMarkerAlpha = 0;
  private damageFlashAlpha = 0;
  private crosshairFireBloom = 0;
  private crosshairSpread = 0;
  private damageIndicators: { id: number; sourceX: number; sourceZ: number; alpha: number }[] = [];
  private nextDamageIndicatorId = 1;

  // Entities
  private enemies: EnemyRuntime[] = [];
  private enemyHitMeshes: THREE.Mesh[] = [];
  private pickups: PickupRuntime[] = [];
  private projectiles: ProjectileRuntime[] = [];
  private particles: ParticleRuntime[] = [];
  private shockwaves: ShockwaveRuntime[] = [];
  private dynamicGroup = new THREE.Group();

  // Shared geometries for projectiles & VFX
  private boltGeom = new THREE.CapsuleGeometry(0.06, 0.42, 4, 8);
  private discGeom = new THREE.CylinderGeometry(0.24, 0.24, 0.06, 16);
  private sparkGeom = new THREE.OctahedronGeometry(0.11, 0);
  private shockwaveGeom = new THREE.RingGeometry(0.4, 0.68, 28);

  // Input tracking
  private keys = new Set<string>();
  private dragLooking = false;
  private lastPointerX = 0;
  private lastPointerY = 0;

  // Stats & Toasts
  private stats: GameStats = {
    elapsedSeconds: 0,
    enemiesKilled: 0,
    totalEnemies: 0,
    shotsFired: 0,
    shotsHit: 0,
    pickupsCollected: 0,
  };
  private toasts: (ToastMessage & { expiresAt: number })[] = [];
  private nextToastId = 1;

  // Minimap & Combat Feed / Combo Streak
  private minimapLayout: MinimapLayout;
  private combatFeed: CombatFeedEntry[] = [];
  private nextFeedId = 1;
  private comboCount = 0;
  private lastKillTime = -100;

  // Bound event listeners for clean unmount
  private handleResizeBound: () => void;
  private handleKeyDownBound: (e: KeyboardEvent) => void;
  private handleKeyUpBound: (e: KeyboardEvent) => void;
  private handleMouseMoveBound: (e: MouseEvent) => void;
  private handleMouseDownBound: (e: MouseEvent) => void;
  private handleMouseUpBound: (e: MouseEvent) => void;
  private handleWheelBound: (e: WheelEvent) => void;
  private handlePointerLockChangeBound: () => void;
  private handleContextMenuBound: (e: MouseEvent) => void;
  private handleContextLostBound: (e: Event) => void;

  constructor(
    container: HTMLElement,
    onHudUpdate: (snapshot: HudSnapshot) => void,
    onContextLost?: () => void,
  ) {
    this.container = container;
    this.onHudUpdate = onHudUpdate;
    this.onContextLost = onContextLost;

    this.isSoftwareGl = detectSoftwareGl();

    // Renderer configured per Three.js studio PBR + software-WebGL guard rules
    this.renderer = new THREE.WebGLRenderer({
      antialias: !this.isSoftwareGl,
      powerPreference: 'high-performance',
    });
    this.renderer.outputColorSpace = THREE.SRGBColorSpace;
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.renderer.toneMappingExposure = 1.08;
    this.renderer.setPixelRatio(this.isSoftwareGl ? 1 : Math.min(window.devicePixelRatio, 2));
    this.renderer.shadowMap.enabled = !this.isSoftwareGl;
    this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    this.renderer.setSize(container.clientWidth || window.innerWidth, container.clientHeight || window.innerHeight);

    this.renderer.domElement.style.display = 'block';
    this.renderer.domElement.style.width = '100%';
    this.renderer.domElement.style.height = '100%';
    container.appendChild(this.renderer.domElement);

    // Scene + Skybox + Fog
    this.scene = new THREE.Scene();
    const maxAniso = this.renderer.capabilities.getMaxAnisotropy();
    this.textures = createArenaTextures(maxAniso);
    this.scene.background = this.textures.skyTexture;
    this.scene.fog = new THREE.FogExp2(0xc9dff2, 0.0075);

    // Mandatory Studio RoomEnvironment for crisp PBR metallic speculars
    const pmrem = new THREE.PMREMGenerator(this.renderer);
    this.scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.04).texture;
    pmrem.dispose();

    // Camera + First-person weapon mount
    this.camera = new THREE.PerspectiveCamera(
      DEFAULT_FOV,
      (container.clientWidth || window.innerWidth) / (container.clientHeight || window.innerHeight),
      0.1,
      260,
    );
    this.scene.add(this.camera);

    // 3-point warm/cool outdoor lighting rig (<= 1 shadow caster)
    const hemi = new THREE.HemisphereLight(0xdbeafe, 0x475569, 0.95);
    this.scene.add(hemi);

    const sunLight = new THREE.DirectionalLight(0xfff6e5, 2.05);
    sunLight.position.set(28, 46, 22);
    if (!this.isSoftwareGl) {
      sunLight.castShadow = true;
      sunLight.shadow.mapSize.set(2048, 2048);
      sunLight.shadow.camera.near = 5;
      sunLight.shadow.camera.far = 130;
      sunLight.shadow.camera.left = -40;
      sunLight.shadow.camera.right = 40;
      sunLight.shadow.camera.top = 40;
      sunLight.shadow.camera.bottom = -40;
      sunLight.shadow.bias = -0.0005;
      sunLight.shadow.normalBias = 0.03;
    }
    this.scene.add(sunLight);

    const rimLight = new THREE.DirectionalLight(0x93c5fd, 0.55);
    rimLight.position.set(-30, 18, -28);
    this.scene.add(rimLight);

    // Build Arena geometry & precompute 2D top-down minimap schematic
    this.arena = buildArenaLevel(this.textures);
    this.minimapLayout = this.buildMinimapLayout(this.arena);
    this.scene.add(this.arena.group);
    this.scene.add(this.dynamicGroup);

    // Mount first-person weapon viewmodels onto camera
    this.weaponMount.position.set(0.24, -0.22, -0.42);
    this.camera.add(this.weaponMount);
    this.muzzleLight.position.set(0, 0.04, -0.65);
    this.weaponMount.add(this.muzzleLight);

    this.weapons = {
      blaster: this.makeWeaponRuntime('blaster', true),
      shotgun: this.makeWeaponRuntime('shotgun', false),
      launcher: this.makeWeaponRuntime('launcher', false),
    };
    this.selectWeapon('blaster', true);
    this.weaponMount.visible = false; // hidden during intro flyover

    // Spawn initial arena entities for the live intro flyover
    this.resetWorldEntities();

    // Pre-warm shaders on GPU
    if (!this.isSoftwareGl) {
      this.renderer.compile(this.scene, this.camera);
    }

    // Bind events
    this.handleResizeBound = this.onResize.bind(this);
    this.handleKeyDownBound = this.onKeyDown.bind(this);
    this.handleKeyUpBound = this.onKeyUp.bind(this);
    this.handleMouseMoveBound = this.onMouseMove.bind(this);
    this.handleMouseDownBound = this.onMouseDown.bind(this);
    this.handleMouseUpBound = this.onMouseUp.bind(this);
    this.handleWheelBound = this.onWheel.bind(this);
    this.handlePointerLockChangeBound = this.onPointerLockChange.bind(this);
    this.handleContextMenuBound = (e: MouseEvent) => e.preventDefault();
    this.handleContextLostBound = (e: Event) => {
      e.preventDefault();
      this.onContextLost?.();
    };

    window.addEventListener('resize', this.handleResizeBound);
    window.addEventListener('keydown', this.handleKeyDownBound);
    window.addEventListener('keyup', this.handleKeyUpBound);
    window.addEventListener('mousemove', this.handleMouseMoveBound);
    this.renderer.domElement.addEventListener('mousedown', this.handleMouseDownBound);
    window.addEventListener('mouseup', this.handleMouseUpBound);
    window.addEventListener('wheel', this.handleWheelBound, { passive: true });
    document.addEventListener('pointerlockchange', this.handlePointerLockChangeBound);
    this.renderer.domElement.addEventListener('contextmenu', this.handleContextMenuBound);
    this.renderer.domElement.addEventListener('webglcontextlost', this.handleContextLostBound);

    this.pushHudSnapshot();
    this.clock.start();
    this.tick();
  }

  private buildMinimapLayout(arena: ArenaData): MinimapLayout {
    const rects: MinimapRect[] = [];
    for (const box of arena.colliders) {
      const w = box.maxX - box.minX;
      const d = box.maxZ - box.minZ;
      const h = box.maxY - box.minY;
      // Exclude base ground slab and outer boundary walls (drawn as minimap perimeter)
      if (box.maxY <= 0.05) continue;
      if (w >= 60 || d >= 60) continue;
      // Exclude high overhead arch beams so decks remain clear
      if (box.minY >= 6.5) continue;

      if (w >= 5.5 && d >= 5.5 && box.maxY <= 4.5) {
        rects.push({ minX: box.minX, maxX: box.maxX, minZ: box.minZ, maxZ: box.maxZ, kind: 'elevated' });
      } else if (h >= 6.0) {
        rects.push({ minX: box.minX, maxX: box.maxX, minZ: box.minZ, maxZ: box.maxZ, kind: 'wall' });
      } else {
        rects.push({ minX: box.minX, maxX: box.maxX, minZ: box.minZ, maxZ: box.maxZ, kind: 'cover' });
      }
    }

    return {
      bounds: { ...arena.bounds },
      rects,
      ramps: arena.ramps.map((r) => ({
        minX: r.minX,
        maxX: r.maxX,
        minZ: r.minZ,
        maxZ: r.maxZ,
      })),
    };
  }

  private makeWeaponRuntime(id: WeaponId, owned: boolean): WeaponRuntime {
    const spec = WEAPON_SPECS[id];
    const rig = createWeaponViewModel(id);
    rig.root.visible = false;
    this.weaponMount.add(rig.root);
    return {
      id,
      owned,
      ammo: spec.maxAmmo,
      lastShotTime: -10,
      isCooling: false,
      rig,
    };
  }

  public startNewGame(): void {
    audioEngine.unlock();
    audioEngine.stopAllLoops();
    this.resetWorldEntities();
    this.phase = 'playing';
    this.weaponMount.visible = true;
    this.requestPointerLock();
    this.addToast('Mission Started', 'Eliminate all 8 robotic enemies in the arena', 'sky');
    this.pushHudSnapshot();
  }

  public resumeGame(): void {
    if (this.phase !== 'paused') return;
    audioEngine.unlock();
    this.phase = 'playing';
    this.requestPointerLock();
    this.pushHudSnapshot();
  }

  public pauseGame(): void {
    if (this.phase !== 'playing') return;
    this.phase = 'paused';
    this.triggerHeld = false;
    this.isAiming = false;
    this.isCharging = false;
    this.chargeRatio = 0;
    audioEngine.stopAllLoops();
    if (document.pointerLockElement === this.renderer.domElement) {
      document.exitPointerLock();
    }
    this.pushHudSnapshot();
  }

  public setSensitivity(val: number): void {
    this.sensitivity = THREE.MathUtils.clamp(val, 0.3, 2.5);
  }

  public requestPointerLock(): void {
    try {
      const el = this.renderer.domElement;
      if (document.pointerLockElement !== el && el.requestPointerLock) {
        const res = el.requestPointerLock() as unknown as Promise<void> | undefined;
        if (res && typeof res.catch === 'function') {
          res.catch(() => {
            // Pointer lock may be unavailable in restricted sandboxes; drag-look fallback stays active
          });
        }
      }
    } catch {
      // ignore
    }
  }

  private resetWorldEntities(): void {
    // Clear dynamic meshes
    while (this.dynamicGroup.children.length > 0) {
      this.dynamicGroup.remove(this.dynamicGroup.children[0]);
    }
    this.enemies = [];
    this.enemyHitMeshes = [];
    this.pickups = [];
    this.projectiles = [];
    this.particles = [];
    this.shockwaves = [];
    this.toasts = [];
    this.combatFeed = [];
    this.comboCount = 0;
    this.lastKillTime = -100;

    // Reset player
    this.playerPos.copy(this.arena.playerSpawn.position);
    this.playerVel.set(0, 0, 0);
    this.playerYaw = this.arena.playerSpawn.yaw;
    this.playerPitch = -0.06;
    this.playerEyeHeight = STAND_EYE_HEIGHT;
    this.isGrounded = true;
    this.health = this.maxHealth;
    this.damageFlashAlpha = 0;
    this.hitMarkerAlpha = 0;
    this.crosshairFireBloom = 0;
    this.crosshairSpread = 0;
    this.damageIndicators = [];

    // Reset jetpack
    this.jetpackUnlocked = false;
    this.jetpackCanUse = false;
    this.jetpackActive = false;
    this.jetpackFuel = 1.0;
    this.jetpackLastUse = -10;

    // Reset weapons
    (Object.keys(this.weapons) as WeaponId[]).forEach((id) => {
      const w = this.weapons[id];
      w.owned = id === 'blaster';
      w.ammo = WEAPON_SPECS[id].maxAmmo;
      w.lastShotTime = -10;
      w.isCooling = false;
    });
    this.isAiming = false;
    this.isCharging = false;
    this.chargeRatio = 0;
    this.triggerHeld = false;
    this.selectWeapon('blaster', true);

    // Spawn enemies
    for (const def of this.arena.enemySpawns) {
      this.spawnEnemy(def);
    }

    // Spawn pickups
    for (const pDef of this.arena.pickupSpawns) {
      this.spawnPickup(pDef.id, pDef.type, pDef.position);
    }

    // Reset stats
    this.stats = {
      elapsedSeconds: 0,
      enemiesKilled: 0,
      totalEnemies: this.enemies.length,
      shotsFired: 0,
      shotsHit: 0,
      pickupsCollected: 0,
    };
  }

  private spawnEnemy(def: EnemySpawnDef): void {
    const rig =
      def.type === 'hoverbot'
        ? createHoverBotModel(this.textures.contactShadow)
        : createTurretModel(this.textures.contactShadow);

    rig.root.position.copy(def.position);
    rig.root.rotation.y = def.yaw;
    this.dynamicGroup.add(rig.root);

    // Invisible simplified hitbox cylinder for fast raycasting & projectile hit checks
    const hitMesh = new THREE.Mesh(
      new THREE.CylinderGeometry(0.82, 0.82, 1.9, 10),
      new THREE.MeshBasicMaterial({ visible: false }),
    );
    hitMesh.position.set(0, 1.15, 0);
    hitMesh.userData.enemyId = def.id;
    rig.root.add(hitMesh);
    this.enemyHitMeshes.push(hitMesh);

    const maxHp = def.type === 'hoverbot' ? 95 : 120;
    this.enemies.push({
      id: def.id,
      type: def.type,
      alive: true,
      health: maxHp,
      maxHealth: maxHp,
      position: def.position.clone(),
      yaw: def.yaw,
      pitch: 0,
      rig,
      hitMesh,
      state: def.type === 'hoverbot' ? 'patrol' : 'idle',
      discovered: false,
      alerted: false,
      detectTime: -10,
      lastFireTime: -10,
      patrolPoints: def.patrolPoints ? def.patrolPoints.map((p) => p.clone()) : [],
      patrolIndex: 0,
      strafeSign: Math.random() > 0.5 ? 1 : -1,
      strafeTimer: 1.5 + Math.random() * 2,
      hitFlashTimer: 0,
      bobSeed: Math.random() * Math.PI * 2,
    });
  }

  private spawnPickup(id: string, type: PickupType, position: THREE.Vector3): void {
    const mesh = createPickupModel(type);
    mesh.position.copy(position);
    this.dynamicGroup.add(mesh);
    this.pickups.push({
      id,
      type,
      position: position.clone(),
      collected: false,
      mesh,
    });
  }

  private addToast(title: string, subtitle: string | undefined, accent: ToastMessage['accent']): void {
    this.toasts.push({
      id: this.nextToastId++,
      title,
      subtitle,
      accent,
      expiresAt: this.simTime + 3.6,
    });
    if (this.toasts.length > 3) {
      this.toasts.shift();
    }
  }

  private selectWeapon(id: WeaponId, silent = false): void {
    if (!this.weapons[id].owned) return;
    if (this.activeWeapon === id && !silent) return;

    // Cancel active charge when switching
    if (this.isCharging) {
      this.isCharging = false;
      this.chargeRatio = 0;
      audioEngine.updateLauncherCharge(false, 0);
    }

    (Object.keys(this.weapons) as WeaponId[]).forEach((k) => {
      this.weapons[k].rig.root.visible = k === id;
    });
    this.activeWeapon = id;
    this.weaponSwitchDip = silent ? 0 : 0.24;
    if (!silent) {
      audioEngine.playWeaponSwitch();
    }
  }

  private cycleWeapon(delta: number): void {
    const order: WeaponId[] = ['blaster', 'shotgun', 'launcher'].filter(
      (id) => this.weapons[id as WeaponId].owned,
    ) as WeaponId[];
    if (order.length <= 1) return;
    const idx = order.indexOf(this.activeWeapon);
    const next = order[(idx + delta + order.length) % order.length];
    this.selectWeapon(next);
  }

  // =========================================================================
  // EVENT HANDLERS
  // =========================================================================
  private onResize(): void {
    const w = this.container.clientWidth || window.innerWidth;
    const h = this.container.clientHeight || window.innerHeight;
    this.camera.aspect = w / h;
    this.camera.updateProjectionMatrix();
    this.renderer.setSize(w, h);
  }

  private onPointerLockChange(): void {
    const locked = document.pointerLockElement === this.renderer.domElement;
    this.pointerLocked = locked;
    if (!locked && this.phase === 'playing') {
      // Do not force-pause immediately if user clicked inside an iframe that declined lock,
      // only pause if pointer was previously locked and ESC released it.
      this.pushHudSnapshot();
    } else {
      this.pushHudSnapshot();
    }
  }

  private onKeyDown(e: KeyboardEvent): void {
    if (e.code === 'Escape' || e.code === 'KeyP') {
      if (this.phase === 'playing') {
        this.pauseGame();
      } else if (this.phase === 'paused') {
        this.resumeGame();
      }
      return;
    }

    if (this.phase !== 'playing') return;

    if (
      ['Space', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'].includes(e.code)
    ) {
      e.preventDefault();
    }

    const wasDown = this.keys.has(e.code);
    this.keys.add(e.code);

    if (e.code === 'Space' && !wasDown) {
      if (this.isGrounded) {
        this.playerVel.y = JUMP_VELOCITY;
        this.isGrounded = false;
        this.hasJumpedThisFrame = true;
        this.crosshairFireBloom = Math.min(1.3, this.crosshairFireBloom + 0.42);
        audioEngine.playJump();
      } else if (this.jetpackUnlocked && !this.hasJumpedThisFrame) {
        this.jetpackCanUse = true;
      }
    }

    if (e.code === 'Digit1') this.selectWeapon('blaster');
    if (e.code === 'Digit2') this.selectWeapon('shotgun');
    if (e.code === 'Digit3') this.selectWeapon('launcher');
    if (e.code === 'KeyQ' && !wasDown) this.cycleWeapon(1);
    if ((e.code === 'KeyF' || e.code === 'Enter') && !wasDown) {
      this.triggerHeld = true;
      this.triggerJustPressed = true;
    }
  }

  private onKeyUp(e: KeyboardEvent): void {
    this.keys.delete(e.code);
    if (e.code === 'KeyF' || e.code === 'Enter') {
      this.triggerHeld = false;
    }
  }

  private onMouseDown(e: MouseEvent): void {
    if (this.phase !== 'playing') return;
    audioEngine.unlock();

    if (!this.pointerLocked) {
      this.requestPointerLock();
      this.dragLooking = true;
      this.lastPointerX = e.clientX;
      this.lastPointerY = e.clientY;
    }

    if (e.button === 0) {
      this.triggerHeld = true;
      this.triggerJustPressed = true;
    } else if (e.button === 2) {
      this.isAiming = true;
    }
  }

  private onMouseUp(e: MouseEvent): void {
    this.dragLooking = false;
    if (e.button === 0) {
      this.triggerHeld = false;
    } else if (e.button === 2) {
      this.isAiming = false;
    }
  }

  private onMouseMove(e: MouseEvent): void {
    if (this.phase !== 'playing') return;

    const sens = 0.0022 * this.sensitivity * (this.isAiming ? 0.6 : 1.0);
    if (this.pointerLocked) {
      this.playerYaw -= e.movementX * sens;
      this.playerPitch = THREE.MathUtils.clamp(
        this.playerPitch - e.movementY * sens,
        -Math.PI * 0.46,
        Math.PI * 0.46,
      );
    } else if (this.dragLooking) {
      const dx = e.clientX - this.lastPointerX;
      const dy = e.clientY - this.lastPointerY;
      this.lastPointerX = e.clientX;
      this.lastPointerY = e.clientY;
      this.playerYaw -= dx * sens * 1.4;
      this.playerPitch = THREE.MathUtils.clamp(
        this.playerPitch - dy * sens * 1.4,
        -Math.PI * 0.46,
        Math.PI * 0.46,
      );
    }
  }

  private onWheel(e: WheelEvent): void {
    if (this.phase !== 'playing') return;
    if (Math.abs(e.deltaY) > 4) {
      this.cycleWeapon(e.deltaY > 0 ? 1 : -1);
    }
  }

  // =========================================================================
  // MAIN SIMULATION LOOP (GPU rAF / Software-WebGL afterDraw Pacing)
  // =========================================================================
  private afterDraw(cb: () => void): void {
    const gl = this.renderer.getContext() as WebGL2RenderingContext;
    const sync = gl.fenceSync(gl.SYNC_GPU_COMMANDS_COMPLETE, 0);
    gl.flush();
    const poll = () => {
      if (this.disposed) {
        if (sync) gl.deleteSync(sync);
        return;
      }
      const state = sync && gl.getSyncParameter(sync, gl.SYNC_STATUS);
      if (state === gl.UNSIGNALED) {
        this.frameId = window.setTimeout(poll, 5);
      } else {
        if (sync) gl.deleteSync(sync);
        this.frameId = window.setTimeout(cb, 80);
      }
    };
    this.frameId = window.setTimeout(poll, 5);
  }

  private tick = (): void => {
    if (this.disposed) return;

    const dt = Math.min(this.clock.getDelta(), 0.05);
    this.simTime += dt;

    if (this.phase === 'intro' || this.phase === 'won' || this.phase === 'lost') {
      this.updateIntroFlyover(dt);
      this.updatePickupsVisualOnly(dt);
      this.updateParticlesAndShockwaves(dt);
    } else if (this.phase === 'playing') {
      this.stats.elapsedSeconds += dt;
      this.updatePlayer(dt);
      this.updateWeapons(dt);
      this.updateEnemies(dt);
      this.updateProjectiles(dt);
      this.updatePickups(dt);
      this.updateParticlesAndShockwaves(dt);

      // Decay screen markers & directional damage flashes
      this.hitMarkerAlpha = Math.max(0, this.hitMarkerAlpha - dt * 3.8);
      this.damageFlashAlpha = Math.max(0, this.damageFlashAlpha - dt * 2.4);
      if (this.damageIndicators.length > 0) {
        for (let i = this.damageIndicators.length - 1; i >= 0; i--) {
          this.damageIndicators[i].alpha -= dt * 0.92;
          if (this.damageIndicators[i].alpha <= 0.01) {
            this.damageIndicators.splice(i, 1);
          }
        }
      }
      this.triggerJustPressed = false;
      this.hasJumpedThisFrame = false;
    }

    // Expire old toasts and rapid-kill combo window
    if (this.toasts.length > 0) {
      this.toasts = this.toasts.filter((t) => t.expiresAt > this.simTime);
    }
    if (this.comboCount > 0 && this.simTime - this.lastKillTime > COMBO_WINDOW_SEC) {
      this.comboCount = 0;
    }

    this.renderer.render(this.scene, this.camera);

    // Push React HUD updates at ~20Hz
    if (this.simTime - this.lastHudPush >= 0.05) {
      this.lastHudPush = this.simTime;
      this.pushHudSnapshot();
    }

    if (this.isSoftwareGl) {
      this.afterDraw(this.tick);
    } else {
      this.frameId = requestAnimationFrame(this.tick);
    }
  };

  private updateIntroFlyover(dt: number): void {
    const angle = this.simTime * 0.16;
    const radius = 25;
    this.camera.position.set(Math.sin(angle) * radius, 12.5 + Math.sin(angle * 1.5) * 1.6, Math.cos(angle) * radius);
    this.camera.lookAt(0, 2.5, -4);

    // Gently animate hovering bots in intro flyover
    for (const enemy of this.enemies) {
      if (!enemy.alive) continue;
      if (enemy.type === 'hoverbot') {
        enemy.rig.bodyGroup.position.y = 1.35 + Math.sin(this.simTime * 3.2 + enemy.bobSeed) * 0.14;
        if (enemy.rig.hoverRing) enemy.rig.hoverRing.rotation.z += dt * 3.5;
      } else {
        enemy.rig.aimGroup.rotation.y = Math.sin(this.simTime * 0.9 + enemy.bobSeed) * 0.6;
      }
    }
  }

  private updatePickupsVisualOnly(dt: number): void {
    for (const p of this.pickups) {
      if (p.collected) continue;
      const floater = p.mesh.getObjectByName('floater');
      if (floater) {
        floater.rotation.y += dt * 1.7;
        floater.position.y = 0.96 + Math.sin(this.simTime * 2.8 + p.position.x) * 0.12;
      }
    }
  }

  // =========================================================================
  // PLAYER MOVEMENT, RAMPS, COLLISION & JETPACK
  // =========================================================================
  private updatePlayer(dt: number): void {
    // Arrow-key look fallback for accessibility / non-pointerlock play
    const keyTurnSpeed = 2.1;
    if (this.keys.has('ArrowLeft')) this.playerYaw += keyTurnSpeed * dt;
    if (this.keys.has('ArrowRight')) this.playerYaw -= keyTurnSpeed * dt;
    if (this.keys.has('ArrowUp')) {
      this.playerPitch = THREE.MathUtils.clamp(this.playerPitch + keyTurnSpeed * 0.7 * dt, -Math.PI * 0.46, Math.PI * 0.46);
    }
    if (this.keys.has('ArrowDown')) {
      this.playerPitch = THREE.MathUtils.clamp(this.playerPitch - keyTurnSpeed * 0.7 * dt, -Math.PI * 0.46, Math.PI * 0.46);
    }

    // Stance
    const isCrouching = this.keys.has('KeyC') || this.keys.has('ControlLeft');
    const isSprinting =
      !isCrouching &&
      !this.isAiming &&
      (this.keys.has('ShiftLeft') || this.keys.has('ShiftRight')) &&
      this.keys.has('KeyW');

    const targetEye = isCrouching ? CROUCH_EYE_HEIGHT : STAND_EYE_HEIGHT;
    this.playerEyeHeight = THREE.MathUtils.damp(this.playerEyeHeight, targetEye, 12, dt);

    // Horizontal wish direction
    const forwardInput = (this.keys.has('KeyW') ? 1 : 0) - (this.keys.has('KeyS') ? 1 : 0);
    const strafeInput = (this.keys.has('KeyD') ? 1 : 0) - (this.keys.has('KeyA') ? 1 : 0);

    _forward.set(-Math.sin(this.playerYaw), 0, -Math.cos(this.playerYaw));
    _right.set(Math.cos(this.playerYaw), 0, -Math.sin(this.playerYaw));

    _v1.set(0, 0, 0);
    _v1.addScaledVector(_forward, forwardInput);
    _v1.addScaledVector(_right, strafeInput);
    if (_v1.lengthSq() > 0.001) _v1.normalize();

    const moveSpeed = isCrouching ? CROUCH_SPEED : isSprinting ? SPRINT_SPEED : WALK_SPEED;
    const accel = this.isGrounded ? 14 : 5.5;
    this.playerVel.x = THREE.MathUtils.damp(this.playerVel.x, _v1.x * moveSpeed, accel, dt);
    this.playerVel.z = THREE.MathUtils.damp(this.playerVel.z, _v1.z * moveSpeed, accel, dt);

    // Jetpack logic (faithful to Jetpack.cs)
    if (this.isGrounded) {
      this.jetpackCanUse = false;
    }
    const wantJetpack =
      this.jetpackUnlocked &&
      this.jetpackCanUse &&
      this.jetpackFuel > 0.01 &&
      this.keys.has('Space');

    if (wantJetpack) {
      this.jetpackActive = true;
      this.jetpackLastUse = this.simTime;
      let upAccel = 11.5 + GRAVITY;
      if (this.playerVel.y < 0) {
        upAccel += -this.playerVel.y / Math.max(dt, 0.016);
      }
      this.playerVel.y = Math.min(this.playerVel.y + upAccel * dt, 9.2);
      this.jetpackFuel = Math.max(0, this.jetpackFuel - dt / 1.5);
      audioEngine.updateJetpackLoop(true);
    } else {
      this.jetpackActive = false;
      audioEngine.updateJetpackLoop(false);
      if (this.jetpackUnlocked && this.simTime - this.jetpackLastUse >= 1.0) {
        const refillDuration = this.isGrounded ? 2.0 : 5.0;
        this.jetpackFuel = Math.min(1, this.jetpackFuel + dt / refillDuration);
      }
    }

    // Gravity
    this.playerVel.y -= GRAVITY * dt;

    // Move & resolve collisions
    const prevGrounded = this.isGrounded;
    this.movePlayerWithCollisions(dt);

    if (!prevGrounded && this.isGrounded) {
      audioEngine.playLand();
    }

    // Footstep cadence
    const horizSpeed = Math.hypot(this.playerVel.x, this.playerVel.z);
    if (this.isGrounded && horizSpeed > 1.8) {
      this.footstepTimer -= dt * (isSprinting ? 1.45 : 1.0);
      if (this.footstepTimer <= 0) {
        audioEngine.playFootstep(isSprinting);
        this.footstepTimer = 0.42;
      }
    } else {
      this.footstepTimer = 0.1;
    }

    // Camera transform & smooth FOV zoom/sprint widening
    this.camera.position.set(
      this.playerPos.x,
      this.playerPos.y + this.playerEyeHeight,
      this.playerPos.z,
    );
    _euler.set(this.playerPitch, this.playerYaw, 0, 'YXZ');
    this.camera.quaternion.setFromEuler(_euler);

    const spec = WEAPON_SPECS[this.activeWeapon];
    const targetFov = this.isAiming
      ? DEFAULT_FOV * spec.aimZoomRatio
      : isSprinting
        ? DEFAULT_FOV + 6
        : DEFAULT_FOV;
    if (Math.abs(this.camera.fov - targetFov) > 0.05) {
      this.camera.fov = THREE.MathUtils.damp(this.camera.fov, targetFov, 11, dt);
      this.camera.updateProjectionMatrix();
    }
  }

  private sampleRampHeight(x: number, z: number): number | null {
    for (const r of this.arena.ramps) {
      if (x >= r.minX - 0.15 && x <= r.maxX + 0.15 && z >= r.minZ - 0.15 && z <= r.maxZ + 0.15) {
        const coord = r.axis === 'z' ? z : x;
        const t = THREE.MathUtils.clamp(
          (coord - r.startCoord) / (r.endCoord - r.startCoord),
          0,
          1,
        );
        return THREE.MathUtils.lerp(r.startY, r.endY, t);
      }
    }
    return null;
  }

  private movePlayerWithCollisions(dt: number): void {
    const playerH = this.playerEyeHeight + 0.25;
    const stepUpMax = 0.65;

    // 1. Apply horizontal movement
    this.playerPos.x += this.playerVel.x * dt;
    this.playerPos.z += this.playerVel.z * dt;

    // Clamp to arena outer bounds
    this.playerPos.x = THREE.MathUtils.clamp(this.playerPos.x, this.arena.bounds.minX, this.arena.bounds.maxX);
    this.playerPos.z = THREE.MathUtils.clamp(this.playerPos.z, this.arena.bounds.minZ, this.arena.bounds.maxZ);

    // Resolve horizontal overlap against solid AABBs
    for (const box of this.arena.colliders) {
      // Skip boxes well below our feet (floor/step-up) or above our head
      if (box.maxY <= this.playerPos.y + stepUpMax) continue;
      if (box.minY >= this.playerPos.y + playerH) continue;

      const closestX = THREE.MathUtils.clamp(this.playerPos.x, box.minX, box.maxX);
      const closestZ = THREE.MathUtils.clamp(this.playerPos.z, box.minZ, box.maxZ);
      const dx = this.playerPos.x - closestX;
      const dz = this.playerPos.z - closestZ;
      const distSq = dx * dx + dz * dz;

      if (distSq < PLAYER_RADIUS * PLAYER_RADIUS) {
        const dist = Math.sqrt(distSq);
        if (dist > 0.0001) {
          const push = PLAYER_RADIUS - dist;
          this.playerPos.x += (dx / dist) * push;
          this.playerPos.z += (dz / dist) * push;
        } else {
          // Center inside box — push out along shallowest axis
          const penL = Math.abs(this.playerPos.x - box.minX);
          const penR = Math.abs(box.maxX - this.playerPos.x);
          const penT = Math.abs(this.playerPos.z - box.minZ);
          const penB = Math.abs(box.maxZ - this.playerPos.z);
          const minPen = Math.min(penL, penR, penT, penB);
          if (minPen === penL) this.playerPos.x = box.minX - PLAYER_RADIUS;
          else if (minPen === penR) this.playerPos.x = box.maxX + PLAYER_RADIUS;
          else if (minPen === penT) this.playerPos.z = box.minZ - PLAYER_RADIUS;
          else this.playerPos.z = box.maxZ + PLAYER_RADIUS;
        }
      }
    }

    // 2. Apply vertical movement & ground/ramp support detection
    const nextY = this.playerPos.y + this.playerVel.y * dt;
    let supportY = -100;

    // Check boxes underneath player footprint
    for (const box of this.arena.colliders) {
      if (
        this.playerPos.x + PLAYER_RADIUS * 0.85 > box.minX &&
        this.playerPos.x - PLAYER_RADIUS * 0.85 < box.maxX &&
        this.playerPos.z + PLAYER_RADIUS * 0.85 > box.minZ &&
        this.playerPos.z - PLAYER_RADIUS * 0.85 < box.maxZ
      ) {
        if (box.maxY <= this.playerPos.y + stepUpMax + 0.15) {
          if (box.maxY > supportY) supportY = box.maxY;
        } else if (
          this.playerVel.y > 0 &&
          nextY + playerH > box.minY &&
          this.playerPos.y + playerH <= box.minY + 0.25
        ) {
          // Head ceiling bump
          this.playerVel.y = 0;
        }
      }
    }

    // Check smooth walkable ramps
    const rampY = this.sampleRampHeight(this.playerPos.x, this.playerPos.z);
    if (rampY !== null && rampY <= this.playerPos.y + 0.85) {
      if (rampY > supportY) supportY = rampY;
    }

    if (nextY <= supportY + 0.04 && this.playerVel.y <= 0.5) {
      this.playerPos.y = supportY;
      this.playerVel.y = 0;
      this.isGrounded = true;
    } else {
      this.playerPos.y = nextY;
      this.isGrounded = false;
    }

    // Safety floor recovery
    if (this.playerPos.y < -8) {
      this.playerPos.copy(this.arena.playerSpawn.position);
      this.playerVel.set(0, 0, 0);
    }
  }

  // =========================================================================
  // WEAPON SYSTEM (Blaster, Shotgun, Charged Disc Launcher)
  // =========================================================================
  private updateWeapons(dt: number): void {
    // Auto-recharge all owned weapons after their reload delay
    (Object.keys(this.weapons) as WeaponId[]).forEach((id) => {
      const w = this.weapons[id];
      const spec = WEAPON_SPECS[id];
      if (!w.owned) return;
      const sinceShot = this.simTime - w.lastShotTime;
      if (w.ammo < spec.maxAmmo && sinceShot >= spec.ammoReloadDelay && !(id === this.activeWeapon && this.isCharging)) {
        w.ammo = Math.min(spec.maxAmmo, w.ammo + spec.ammoReloadRate * dt);
        w.isCooling = true;
      } else {
        w.isCooling = false;
      }
    });

    const active = this.weapons[this.activeWeapon];
    const spec = WEAPON_SPECS[this.activeWeapon];

    // Check crosshair target-in-sight for red reticle feedback
    this.raycaster.setFromCamera(new THREE.Vector2(0, 0), this.camera);
    this.raycaster.far = 70;
    const enemyHits = this.raycaster.intersectObjects(this.enemyHitMeshes, false);
    this.pointingAtEnemy = false;
    if (enemyHits.length > 0) {
      const eDist = enemyHits[0].distance;
      const wallHits = this.raycaster.intersectObjects(this.arena.raycastMeshes, false);
      if (wallHits.length === 0 || wallHits[0].distance > eDist) {
        this.pointingAtEnemy = true;
      }
    }

    // Handle firing per weapon shootType
    const canFireTime = this.simTime - active.lastShotTime >= spec.delayBetweenShots;
    if (spec.shootType === 'automatic') {
      if (this.triggerHeld && canFireTime && active.ammo >= 1) {
        this.fireWeapon(active, spec, 0);
      }
    } else if (spec.shootType === 'manual') {
      if (this.triggerJustPressed && canFireTime && active.ammo >= 1) {
        this.fireWeapon(active, spec, 0);
      }
    } else if (spec.shootType === 'charge') {
      if (this.triggerHeld && !this.isCharging && canFireTime && active.ammo >= 1) {
        this.isCharging = true;
        this.chargeStartTime = this.simTime;
      }
      if (this.isCharging) {
        this.chargeRatio = THREE.MathUtils.clamp(
          (this.simTime - this.chargeStartTime) / spec.maxChargeDuration,
          0,
          1,
        );
        audioEngine.updateLauncherCharge(true, this.chargeRatio);

        // Animate spinning charged plasma disc inside weapon prongs
        if (active.rig.chargeDisc) {
          active.rig.chargeDisc.rotation.y += dt * (6 + this.chargeRatio * 24);
          const s = 0.45 + this.chargeRatio * 0.85;
          active.rig.chargeDisc.scale.set(s, 1, s);
        }

        if (!this.triggerHeld || this.chargeRatio >= 1.0) {
          this.isCharging = false;
          this.fireWeapon(active, spec, this.chargeRatio);
          this.chargeRatio = 0;
          if (active.rig.chargeDisc) active.rig.chargeDisc.scale.setScalar(0.45);
        }
      }
    }

    // Weapon viewmodel bobbing, aiming, switch dip, and recoil restitution
    const horizSpeed = this.isGrounded ? Math.hypot(this.playerVel.x, this.playerVel.z) : 0;
    if (horizSpeed > 0.5) {
      this.weaponBobPhase += dt * (6.5 + horizSpeed * 0.45);
    }
    const bobAmp = this.isAiming ? 0.004 : Math.min(horizSpeed / WALK_SPEED, 1.3) * 0.014;
    const bobX = Math.cos(this.weaponBobPhase) * bobAmp;
    const bobY = Math.abs(Math.sin(this.weaponBobPhase)) * bobAmp * 1.1;

    this.weaponRecoilOffset = THREE.MathUtils.damp(this.weaponRecoilOffset, 0, 14, dt);
    this.weaponSwitchDip = THREE.MathUtils.damp(this.weaponSwitchDip, 0, 10, dt);

    const targetX = this.isAiming ? 0.0 : 0.24;
    const targetY = (this.isAiming ? -0.15 : -0.22) - this.weaponSwitchDip;
    const targetZ = (this.isAiming ? -0.35 : -0.44) + this.weaponRecoilOffset;

    this.weaponMount.position.x = THREE.MathUtils.damp(this.weaponMount.position.x, targetX + bobX, 14, dt);
    this.weaponMount.position.y = THREE.MathUtils.damp(this.weaponMount.position.y, targetY - bobY, 14, dt);
    this.weaponMount.position.z = THREE.MathUtils.damp(this.weaponMount.position.z, targetZ, 22, dt);
    this.weaponMount.rotation.x = THREE.MathUtils.damp(this.weaponMount.rotation.x, this.weaponRecoilOffset * 0.7, 16, dt);

    // Dynamic crosshair spread (expands on firing, jumping/airborne, and sprinting; tightens when aiming)
    this.crosshairFireBloom = THREE.MathUtils.damp(this.crosshairFireBloom, 0, 9.5, dt);
    const airborneBloom = !this.isGrounded ? (this.jetpackActive ? 0.72 : 0.56) : 0;
    const moveBloom = this.isGrounded ? Math.min(horizSpeed / SPRINT_SPEED, 1) * 0.22 : 0;
    const aimTighten = this.isAiming ? -0.22 : 0;
    const targetSpread = THREE.MathUtils.clamp(
      airborneBloom + moveBloom + this.crosshairFireBloom + aimTighten,
      0,
      1.35,
    );
    this.crosshairSpread = THREE.MathUtils.damp(this.crosshairSpread, targetSpread, 15, dt);

    // Muzzle flash light decay
    if (this.muzzleFlashTimer > 0) {
      this.muzzleFlashTimer -= dt;
      this.muzzleLight.intensity = Math.max(0, (this.muzzleFlashTimer / 0.06) * 5.0);
    } else {
      this.muzzleLight.intensity = 0;
    }
  }

  private fireWeapon(weapon: WeaponRuntime, spec: (typeof WEAPON_SPECS)[WeaponId], chargeRatio: number): void {
    weapon.ammo = Math.max(0, weapon.ammo - 1);
    weapon.lastShotTime = this.simTime;
    this.weaponRecoilOffset = Math.min(0.16, this.weaponRecoilOffset + spec.recoilForce * 0.45);
    this.crosshairFireBloom = Math.min(1.25, this.crosshairFireBloom + 0.34 + spec.recoilForce * 2.1);
    this.stats.shotsFired += 1;

    // Muzzle flash light
    this.muzzleLight.color.setHex(spec.hexColor);
    this.muzzleFlashTimer = 0.06;

    // Audio
    if (spec.id === 'blaster') audioEngine.playBlasterShot();
    else if (spec.id === 'shotgun') audioEngine.playShotgunShot();
    else audioEngine.playLauncherRelease(chargeRatio);

    // Compute world muzzle position and exact center-screen aim target point
    weapon.rig.muzzleTip.getWorldPosition(_v1);
    this.raycaster.setFromCamera(new THREE.Vector2(0, 0), this.camera);
    this.raycaster.far = 120;
    const targets = [...this.enemyHitMeshes, ...this.arena.raycastMeshes];
    const hits = this.raycaster.intersectObjects(targets, false);
    if (hits.length > 0) {
      _v2.copy(hits[0].point);
    } else {
      this.camera.getWorldDirection(_v3);
      _v2.copy(this.camera.position).addScaledVector(_v3, 90);
    }

    const baseDir = _v2.sub(_v1).normalize();
    const speedMult = spec.id === 'launcher' ? 0.7 + chargeRatio * 0.65 : 1.0;
    const dmgMult = spec.id === 'launcher' ? 0.65 + chargeRatio * 0.6 : 1.0;

    for (let i = 0; i < spec.bulletsPerShot; i++) {
      const dir = baseDir.clone();
      const spreadRad = THREE.MathUtils.degToRad(spec.spreadAngleDeg * (this.isAiming ? 0.45 : 1.0));
      if (spreadRad > 0) {
        dir.x += (Math.random() - 0.5) * spreadRad;
        dir.y += (Math.random() - 0.5) * spreadRad;
        dir.z += (Math.random() - 0.5) * spreadRad;
        dir.normalize();
      }
      this.spawnProjectile({
        origin: _v1,
        direction: dir,
        speed: spec.projectileSpeed * speedMult,
        damage: spec.damage * dmgMult,
        explosionRadius: spec.explosionRadius,
        fromPlayer: true,
        weaponId: spec.id,
        color: spec.hexColor,
        isDisc: spec.id === 'launcher',
      });
    }
  }

  private spawnProjectile(opts: {
    origin: THREE.Vector3;
    direction: THREE.Vector3;
    speed: number;
    damage: number;
    explosionRadius: number;
    fromPlayer: boolean;
    weaponId?: WeaponId;
    sourcePos?: THREE.Vector3;
    color: number;
    isDisc: boolean;
  }): void {
    const mat = new THREE.MeshBasicMaterial({ color: opts.color });
    const mesh = new THREE.Mesh(opts.isDisc ? this.discGeom : this.boltGeom, mat);
    mesh.position.copy(opts.origin);
    if (!opts.isDisc) {
      _quat.setFromUnitVectors(_up, opts.direction);
      mesh.quaternion.copy(_quat);
    }
    this.dynamicGroup.add(mesh);

    this.projectiles.push({
      mesh,
      position: opts.origin.clone(),
      velocity: opts.direction.clone().multiplyScalar(opts.speed),
      fromPlayer: opts.fromPlayer,
      weaponId: opts.weaponId,
      sourcePos: opts.sourcePos?.clone(),
      damage: opts.damage,
      explosionRadius: opts.explosionRadius,
      life: 3.2,
      color: opts.color,
      isDisc: opts.isDisc,
    });
  }

  // =========================================================================
  // PROJECTILE SIMULATION & EXPLOSIONS
  // =========================================================================
  private updateProjectiles(dt: number): void {
    for (let i = this.projectiles.length - 1; i >= 0; i--) {
      const p = this.projectiles[i];
      p.life -= dt;
      if (p.life <= 0) {
        this.removeProjectile(i);
        continue;
      }

      const stepDist = p.velocity.length() * dt;
      _rayDir.copy(p.velocity).normalize();
      this.raycaster.set(p.position, _rayDir);
      this.raycaster.far = stepDist + 0.25;

      // 1. Check wall/level hit
      const wallHits = this.raycaster.intersectObjects(this.arena.raycastMeshes, false);
      let hitPoint: THREE.Vector3 | null = wallHits.length > 0 ? wallHits[0].point.clone() : null;
      let hitDist = wallHits.length > 0 ? wallHits[0].distance : Infinity;
      let directEnemyHit: EnemyRuntime | null = null;
      let hitPlayer = false;

      if (p.fromPlayer) {
        const eHits = this.raycaster.intersectObjects(this.enemyHitMeshes, false);
        if (eHits.length > 0 && eHits[0].distance < hitDist) {
          hitDist = eHits[0].distance;
          hitPoint = eHits[0].point.clone();
          const eId = eHits[0].object.userData.enemyId as string;
          directEnemyHit = this.enemies.find((e) => e.id === eId && e.alive) ?? null;
        }
      } else {
        // Enemy projectile vs Player capsule
        _v1.set(this.playerPos.x, this.playerPos.y + this.playerEyeHeight * 0.65, this.playerPos.z);
        const distToPlayer = _v1.distanceTo(p.position);
        if (distToPlayer < 0.95) {
          hitPlayer = true;
          hitPoint = p.position.clone();
        }
      }

      if (hitPoint) {
        if (p.explosionRadius > 0) {
          this.triggerExplosion(hitPoint, p.explosionRadius, p.damage, p.color, p.weaponId);
        } else {
          this.spawnImpactSparks(hitPoint, p.color, directEnemyHit ? 8 : 5);
          if (directEnemyHit) {
            this.damageEnemy(directEnemyHit, p.damage, p.weaponId);
            this.stats.shotsHit += 1;
            this.hitMarkerAlpha = 1.0;
            audioEngine.playHitMarker();
          } else if (hitPlayer) {
            this.damagePlayer(p.damage, p.sourcePos ?? p.position);
          }
        }
        this.removeProjectile(i);
        continue;
      }

      p.position.addScaledVector(p.velocity, dt);
      p.mesh.position.copy(p.position);
      if (p.isDisc) {
        p.mesh.rotation.y += dt * 18;
      }
    }
  }

  private removeProjectile(index: number): void {
    const p = this.projectiles[index];
    this.dynamicGroup.remove(p.mesh);
    (p.mesh.material as THREE.Material).dispose();
    this.projectiles.splice(index, 1);
  }

  private triggerExplosion(
    center: THREE.Vector3,
    radius: number,
    maxDamage: number,
    color: number,
    weaponId?: WeaponId,
  ): void {
    const distToPlayer = center.distanceTo(this.playerPos);
    audioEngine.playExplosion(distToPlayer);
    this.spawnImpactSparks(center, color, 18);
    this.spawnShockwave(center, radius, color);

    let hitAny = false;
    for (const enemy of this.enemies) {
      if (!enemy.alive) continue;
      _v1.copy(enemy.position);
      _v1.y += 1.2;
      const d = center.distanceTo(_v1);
      if (d <= radius) {
        const falloff = 1 - (d / radius) * 0.55;
        this.damageEnemy(enemy, maxDamage * falloff, weaponId);
        hitAny = true;
      }
    }
    if (hitAny) {
      this.stats.shotsHit += 1;
      this.hitMarkerAlpha = 1.0;
      audioEngine.playHitMarker();
    }
  }

  private spawnShockwave(center: THREE.Vector3, maxScale: number, color: number): void {
    const mat = new THREE.MeshBasicMaterial({
      color,
      transparent: true,
      opacity: 0.85,
      side: THREE.DoubleSide,
      depthWrite: false,
    });
    const mesh = new THREE.Mesh(this.shockwaveGeom, mat);
    mesh.position.copy(center);
    mesh.position.y += 0.15;
    mesh.rotation.x = -Math.PI / 2;
    this.dynamicGroup.add(mesh);
    this.shockwaves.push({
      mesh,
      life: 0.36,
      maxLife: 0.36,
      maxScale: maxScale * 1.35,
    });
  }

  private spawnImpactSparks(origin: THREE.Vector3, color: number, count: number): void {
    for (let i = 0; i < count; i++) {
      const mat = new THREE.MeshBasicMaterial({ color });
      const mesh = new THREE.Mesh(this.sparkGeom, mat);
      mesh.position.copy(origin);
      this.dynamicGroup.add(mesh);

      const speed = 3.5 + Math.random() * 7.5;
      const theta = Math.random() * Math.PI * 2;
      const phi = (Math.random() - 0.2) * Math.PI * 0.7;
      const vel = new THREE.Vector3(
        Math.cos(theta) * Math.cos(phi) * speed,
        Math.abs(Math.sin(phi)) * speed + 2.0,
        Math.sin(theta) * Math.cos(phi) * speed,
      );
      const maxLife = 0.28 + Math.random() * 0.34;
      this.particles.push({
        mesh,
        velocity: vel,
        life: maxLife,
        maxLife,
        gravity: 16,
        spin: (Math.random() - 0.5) * 14,
      });
    }
  }

  private updateParticlesAndShockwaves(dt: number): void {
    for (let i = this.particles.length - 1; i >= 0; i--) {
      const pt = this.particles[i];
      pt.life -= dt;
      if (pt.life <= 0) {
        this.dynamicGroup.remove(pt.mesh);
        (pt.mesh.material as THREE.Material).dispose();
        this.particles.splice(i, 1);
        continue;
      }
      pt.velocity.y -= pt.gravity * dt;
      pt.mesh.position.addScaledVector(pt.velocity, dt);
      pt.mesh.rotation.x += pt.spin * dt;
      pt.mesh.rotation.y += pt.spin * dt;
      const s = Math.max(0.05, pt.life / pt.maxLife);
      pt.mesh.scale.setScalar(s);
    }

    for (let i = this.shockwaves.length - 1; i >= 0; i--) {
      const sw = this.shockwaves[i];
      sw.life -= dt;
      if (sw.life <= 0) {
        this.dynamicGroup.remove(sw.mesh);
        (sw.mesh.material as THREE.Material).dispose();
        this.shockwaves.splice(i, 1);
        continue;
      }
      const progress = 1 - sw.life / sw.maxLife;
      sw.mesh.scale.setScalar(0.3 + progress * sw.maxScale);
      (sw.mesh.material as THREE.MeshBasicMaterial).opacity = (1 - progress) * 0.8;
    }
  }

  // =========================================================================
  // ENEMY AI (HoverBot & Turret)
  // =========================================================================
  private hasLineOfSight(from: THREE.Vector3, to: THREE.Vector3): boolean {
    _rayDir.copy(to).sub(from);
    const dist = _rayDir.length();
    if (dist < 0.1) return true;
    _rayDir.divideScalar(dist);
    this.raycaster.set(from, _rayDir);
    this.raycaster.far = dist - 0.3;
    const hits = this.raycaster.intersectObjects(this.arena.raycastMeshes, false);
    return hits.length === 0;
  }

  private updateEnemies(dt: number): void {
    const playerTarget = _v3.set(
      this.playerPos.x,
      this.playerPos.y + this.playerEyeHeight * 0.75,
      this.playerPos.z,
    );

    for (const enemy of this.enemies) {
      if (!enemy.alive) continue;

      // Damage hit flash fade
      if (enemy.hitFlashTimer > 0) {
        enemy.hitFlashTimer -= dt;
        const flashIntensity = enemy.hitFlashTimer > 0 ? 1.4 : 0;
        for (const m of enemy.rig.flashMaterials) {
          m.emissive.setHex(flashIntensity > 0 ? 0xff4422 : 0x000000);
          m.emissiveIntensity = flashIntensity;
        }
      }

      const eyeOrigin = _v1.set(enemy.position.x, enemy.position.y + 1.45, enemy.position.z);
      const distToPlayer = eyeOrigin.distanceTo(playerTarget);
      const detectRange = enemy.type === 'turret' ? 32 : 26;
      const attackRange = enemy.type === 'turret' ? 30 : 20;
      const hasLos = distToPlayer <= 44 && this.hasLineOfSight(eyeOrigin, playerTarget);
      const canSee = distToPlayer <= detectRange && hasLos;

      // Mark enemy as discovered for 2D minimap radar when player gains line-of-sight
      if (hasLos && !enemy.discovered) {
        enemy.discovered = true;
      }

      if (canSee && !enemy.alerted) {
        enemy.discovered = true;
        enemy.alerted = true;
        enemy.detectTime = this.simTime;
        enemy.rig.eyeMaterial.color.setHex(0xef4444);
        enemy.rig.eyeMaterial.emissive.setHex(0xef4444);
        enemy.rig.alertBadge.visible = true;
        audioEngine.playEnemyAlert(distToPlayer);
        if (enemy.type === 'hoverbot') enemy.state = 'follow';
        else enemy.state = 'attack';
      }

      // Hide alert badge after 1.6s
      if (enemy.alerted && this.simTime - enemy.detectTime > 1.6) {
        enemy.rig.alertBadge.visible = false;
      }

      if (enemy.type === 'hoverbot') {
        this.updateHoverBot(enemy, dt, playerTarget, distToPlayer, attackRange, canSee);
      } else {
        this.updateTurret(enemy, dt, playerTarget, distToPlayer, canSee);
      }
    }
  }

  private updateHoverBot(
    enemy: EnemyRuntime,
    dt: number,
    playerTarget: THREE.Vector3,
    distToPlayer: number,
    attackRange: number,
    canSee: boolean,
  ): void {
    // Hover animation
    enemy.rig.bodyGroup.position.y = 1.35 + Math.sin(this.simTime * 3.8 + enemy.bobSeed) * 0.14;
    if (enemy.rig.hoverRing) enemy.rig.hoverRing.rotation.z += dt * 5.0;

    if (enemy.state === 'patrol' && enemy.patrolPoints.length > 0) {
      const target = enemy.patrolPoints[enemy.patrolIndex];
      const dx = target.x - enemy.position.x;
      const dz = target.z - enemy.position.z;
      const dist = Math.hypot(dx, dz);
      if (dist < 0.7) {
        enemy.patrolIndex = (enemy.patrolIndex + 1) % enemy.patrolPoints.length;
      } else {
        const speed = 3.2;
        enemy.position.x += (dx / dist) * speed * dt;
        enemy.position.z += (dz / dist) * speed * dt;
        const desiredYaw = Math.atan2(dx, dz);
        enemy.yaw = this.lerpAngle(enemy.yaw, desiredYaw, dt * 5.0);
      }
    } else if (enemy.alerted) {
      const dx = playerTarget.x - enemy.position.x;
      const dz = playerTarget.z - enemy.position.z;
      const horizDist = Math.max(0.01, Math.hypot(dx, dz));
      const desiredYaw = Math.atan2(dx, dz);
      enemy.yaw = this.lerpAngle(enemy.yaw, desiredYaw, dt * 6.5);

      enemy.strafeTimer -= dt;
      if (enemy.strafeTimer <= 0) {
        enemy.strafeSign *= -1;
        enemy.strafeTimer = 1.6 + Math.random() * 1.8;
      }

      // Move toward player if outside ideal combat distance, or strafe laterally
      let moveX = 0;
      let moveZ = 0;
      if (distToPlayer > attackRange * 0.55 || !canSee) {
        moveX += (dx / horizDist) * 4.4;
        moveZ += (dz / horizDist) * 4.4;
      }
      if (canSee && distToPlayer < attackRange) {
        // Lateral strafe
        moveX += (-dz / horizDist) * enemy.strafeSign * 2.6;
        moveZ += (dx / horizDist) * enemy.strafeSign * 2.6;
      }

      const nextX = enemy.position.x + moveX * dt;
      const nextZ = enemy.position.z + moveZ * dt;
      if (this.canEnemyStandAt(nextX, enemy.position.y, nextZ)) {
        enemy.position.x = nextX;
        enemy.position.z = nextZ;
      }

      // Attack if line-of-sight and delay satisfied
      if (canSee && distToPlayer <= attackRange && this.simTime - enemy.detectTime > 0.65) {
        if (this.simTime - enemy.lastFireTime >= 1.15) {
          enemy.lastFireTime = this.simTime;
          this.fireEnemyProjectile(enemy, playerTarget, 26, 9, false);
        }
      }
    }

    enemy.rig.root.position.copy(enemy.position);
    enemy.rig.root.rotation.y = enemy.yaw;
  }

  private updateTurret(
    enemy: EnemyRuntime,
    dt: number,
    playerTarget: THREE.Vector3,
    distToPlayer: number,
    canSee: boolean,
  ): void {
    if (!enemy.alerted) {
      enemy.rig.aimGroup.rotation.y = Math.sin(this.simTime * 0.8 + enemy.bobSeed) * 0.55;
      return;
    }

    if (canSee) {
      const dx = playerTarget.x - enemy.position.x;
      const dy = playerTarget.y - (enemy.position.y + 1.38);
      const dz = playerTarget.z - enemy.position.z;
      const desiredYaw = Math.atan2(dx, dz) - enemy.yaw;
      const desiredPitch = -Math.atan2(dy, Math.hypot(dx, dz));

      enemy.rig.aimGroup.rotation.y = this.lerpAngle(enemy.rig.aimGroup.rotation.y, desiredYaw, dt * 5.0);
      enemy.rig.aimGroup.rotation.x = THREE.MathUtils.damp(
        enemy.rig.aimGroup.rotation.x,
        THREE.MathUtils.clamp(desiredPitch, -0.55, 0.55),
        5.0,
        dt,
      );

      // Respect DetectionFireDelay (0.85s) from EnemyTurret.cs
      if (this.simTime - enemy.detectTime >= 0.85 && this.simTime - enemy.lastFireTime >= 0.82) {
        enemy.lastFireTime = this.simTime;
        this.fireEnemyProjectile(enemy, playerTarget, 31, 8, true);
      }
    } else if (distToPlayer > 36) {
      // Lost target at long range
      enemy.alerted = false;
      enemy.rig.eyeMaterial.color.setHex(0xf59e0b);
      enemy.rig.eyeMaterial.emissive.setHex(0xf59e0b);
    }
  }

  private fireEnemyProjectile(
    enemy: EnemyRuntime,
    playerTarget: THREE.Vector3,
    speed: number,
    damage: number,
    isTurret: boolean,
  ): void {
    const origin = _v2.set(enemy.position.x, enemy.position.y + 1.38, enemy.position.z);
    const dir = _v1.copy(playerTarget).sub(origin).normalize();
    // Slight fair inaccuracy so strafing/jumping dodges enemy shots
    dir.x += (Math.random() - 0.5) * 0.055;
    dir.y += (Math.random() - 0.5) * 0.04;
    dir.z += (Math.random() - 0.5) * 0.055;
    dir.normalize();

    origin.addScaledVector(dir, 0.9);
    this.spawnProjectile({
      origin,
      direction: dir,
      speed,
      damage,
      explosionRadius: 0,
      fromPlayer: false,
      sourcePos: enemy.position,
      color: 0xef4444,
      isDisc: false,
    });
    audioEngine.playEnemyShot(origin.distanceTo(this.playerPos), isTurret);
  }

  private canEnemyStandAt(x: number, y: number, z: number): boolean {
    if (x < this.arena.bounds.minX + 1.5 || x > this.arena.bounds.maxX - 1.5) return false;
    if (z < this.arena.bounds.minZ + 1.5 || z > this.arena.bounds.maxZ - 1.5) return false;

    const r = 0.85;
    // Check solid wall obstacles at enemy elevation
    for (const box of this.arena.colliders) {
      if (box.maxY <= y + 0.5 || box.minY >= y + 2.2) continue;
      if (x + r > box.minX && x - r < box.maxX && z + r > box.minZ && z - r < box.maxZ) {
        return false;
      }
    }

    // Ensure there's floor support at this elevation so HoverBots stay on their deck
    for (const box of this.arena.colliders) {
      if (Math.abs(box.maxY - y) < 0.35 && x > box.minX + 0.5 && x < box.maxX - 0.5 && z > box.minZ + 0.5 && z < box.maxZ - 0.5) {
        return true;
      }
    }
    return false;
  }

  private damageEnemy(enemy: EnemyRuntime, amount: number, weaponId?: WeaponId): void {
    if (!enemy.alive) return;
    enemy.health -= amount;
    enemy.hitFlashTimer = 0.14;
    enemy.discovered = true;

    if (!enemy.alerted) {
      enemy.alerted = true;
      enemy.detectTime = this.simTime;
      enemy.rig.eyeMaterial.color.setHex(0xef4444);
      enemy.rig.eyeMaterial.emissive.setHex(0xef4444);
      enemy.rig.alertBadge.visible = true;
      enemy.state = enemy.type === 'hoverbot' ? 'follow' : 'attack';
    }

    if (enemy.health <= 0) {
      enemy.alive = false;
      this.dynamicGroup.remove(enemy.rig.root);
      const hitIdx = this.enemyHitMeshes.indexOf(enemy.hitMesh);
      if (hitIdx >= 0) this.enemyHitMeshes.splice(hitIdx, 1);

      // Explosion VFX + sound
      const deathPos = enemy.position.clone();
      deathPos.y += 1.25;
      this.spawnImpactSparks(deathPos, 0xf97316, 20);
      this.spawnShockwave(enemy.position, 2.8, 0xf97316);
      audioEngine.playExplosion(deathPos.distanceTo(this.playerPos));

      // Update rapid-kill combo counter & combat feed entry
      if (this.simTime - this.lastKillTime <= COMBO_WINDOW_SEC) {
        this.comboCount += 1;
      } else {
        this.comboCount = 1;
      }
      this.lastKillTime = this.simTime;

      const usedWeapon = weaponId ?? this.activeWeapon;
      const comboLabel =
        this.comboCount === 2
          ? 'Double Kill'
          : this.comboCount === 3
            ? 'Triple Kill'
            : this.comboCount === 4
              ? 'Quad Kill'
              : this.comboCount >= 5
                ? 'Unstoppable'
                : undefined;

      this.combatFeed.unshift({
        id: this.nextFeedId++,
        enemyType: enemy.type,
        enemyLabel: enemy.type === 'hoverbot' ? 'HoverBot' : 'Defense Turret',
        weaponId: usedWeapon,
        weaponName: WEAPON_SPECS[usedWeapon].name,
        comboCount: this.comboCount,
        comboLabel,
        timeSec: this.stats.elapsedSeconds,
      });
      if (this.combatFeed.length > 8) {
        this.combatFeed.length = 8;
      }

      // Drop a health pickup if player is hurt
      if (this.health < 82) {
        this.spawnPickup(`loot-health-${this.simTime.toFixed(2)}`, 'health', enemy.position);
      }

      // Objective progress (mirrors ObjectiveKillEnemies.cs)
      this.stats.enemiesKilled += 1;
      const remaining = this.stats.totalEnemies - this.stats.enemiesKilled;
      if (remaining === 0) {
        this.triggerVictory();
      } else if (remaining === 1) {
        this.addToast('One Enemy Left', 'Finish the final target to complete the mission', 'amber');
      } else if (remaining <= 3) {
        this.addToast(`${remaining} Enemies Remaining`, `${this.stats.enemiesKilled} / ${this.stats.totalEnemies} eliminated`, 'sky');
      }
    }
  }

  private damagePlayer(amount: number, sourcePos?: THREE.Vector3): void {
    if (this.phase !== 'playing') return;
    this.health = Math.max(0, this.health - amount);
    this.damageFlashAlpha = 0.72;
    audioEngine.playPlayerHurt();

    if (sourcePos) {
      this.damageIndicators.push({
        id: this.nextDamageIndicatorId++,
        sourceX: sourcePos.x,
        sourceZ: sourcePos.z,
        alpha: 1.0,
      });
      if (this.damageIndicators.length > 5) {
        this.damageIndicators.shift();
      }
    }

    if (this.health <= 0) {
      this.phase = 'lost';
      this.triggerHeld = false;
      this.isAiming = false;
      this.weaponMount.visible = false;
      audioEngine.stopAllLoops();
      if (document.pointerLockElement === this.renderer.domElement) {
        document.exitPointerLock();
      }
    }
    this.lastHudPush = this.simTime;
    this.pushHudSnapshot();
  }

  private triggerVictory(): void {
    this.phase = 'won';
    this.triggerHeld = false;
    this.isAiming = false;
    this.weaponMount.visible = false;
    audioEngine.stopAllLoops();
    audioEngine.playVictory();
    if (document.pointerLockElement === this.renderer.domElement) {
      document.exitPointerLock();
    }
    this.pushHudSnapshot();
  }

  // =========================================================================
  // PICKUPS
  // =========================================================================
  private updatePickups(dt: number): void {
    this.updatePickupsVisualOnly(dt);

    for (const p of this.pickups) {
      if (p.collected) continue;
      const dist = Math.hypot(this.playerPos.x - p.position.x, this.playerPos.z - p.position.z);
      const dy = Math.abs(this.playerPos.y - p.position.y);
      if (dist < 1.7 && dy < 2.2) {
        if (p.type === 'health') {
          if (this.health >= this.maxHealth) continue;
          this.health = Math.min(this.maxHealth, this.health + 40);
          audioEngine.playPickup('health');
          this.addToast('Health Restored', '+40 Integrity', 'emerald');
        } else if (p.type === 'jetpack') {
          this.jetpackUnlocked = true;
          this.jetpackFuel = 1.0;
          audioEngine.playPickup('jetpack');
          this.addToast('Jetpack Unlocked', 'Press and hold Space in mid-air to thrust', 'sky');
        } else if (p.type === 'shotgun') {
          this.weapons.shotgun.owned = true;
          this.weapons.shotgun.ammo = WEAPON_SPECS.shotgun.maxAmmo;
          this.selectWeapon('shotgun');
          audioEngine.playPickup('weapon');
          this.addToast('Scatter Shotgun Acquired', 'Press 2 to equip close-range spread blast', 'emerald');
        } else if (p.type === 'launcher') {
          this.weapons.launcher.owned = true;
          this.weapons.launcher.ammo = WEAPON_SPECS.launcher.maxAmmo;
          this.selectWeapon('launcher');
          audioEngine.playPickup('weapon');
          this.addToast('Disc Launcher Acquired', 'Hold Left Click to charge explosive plasma discs', 'amber');
        }

        p.collected = true;
        this.dynamicGroup.remove(p.mesh);
        this.stats.pickupsCollected += 1;
      }
    }
  }

  private lerpAngle(a: number, b: number, t: number): number {
    let diff = ((b - a + Math.PI) % (Math.PI * 2)) - Math.PI;
    if (diff < -Math.PI) diff += Math.PI * 2;
    return a + diff * Math.min(1, t);
  }

  // =========================================================================
  // HUD SNAPSHOT GENERATION
  // =========================================================================
  private pushHudSnapshot(): void {
    const compassBlips: CompassBlip[] = [];

    // Compute player forward yaw in degrees where 0 = North (-Z)
    const forwardX = -Math.sin(this.playerYaw);
    const forwardZ = -Math.cos(this.playerYaw);
    const playerHeading = Math.atan2(forwardX, -forwardZ); // 0 when looking -Z

    const addBlip = (
      id: string,
      pos: THREE.Vector3,
      kind: CompassBlip['kind'],
      alerted?: boolean,
    ) => {
      const dx = pos.x - this.playerPos.x;
      const dz = pos.z - this.playerPos.z;
      const targetAngle = Math.atan2(dx, -dz);
      let rel = targetAngle - playerHeading;
      while (rel > Math.PI) rel -= Math.PI * 2;
      while (rel < -Math.PI) rel += Math.PI * 2;
      compassBlips.push({
        id,
        angleDeg: THREE.MathUtils.radToDeg(rel),
        distance: Math.hypot(dx, dz),
        kind,
        alerted,
      });
    };

    for (const e of this.enemies) {
      if (e.alive) addBlip(e.id, e.position, 'enemy', e.alerted);
    }
    for (const p of this.pickups) {
      if (!p.collected && p.type !== 'health') {
        addBlip(p.id, p.position, 'pickup');
      }
    }

    let stance: PlayerStance = 'stand';
    if (this.jetpackActive) stance = 'jetpack';
    else if (this.keys.has('KeyC') || this.keys.has('ControlLeft')) stance = 'crouch';
    else if ((this.keys.has('ShiftLeft') || this.keys.has('ShiftRight')) && this.keys.has('KeyW')) {
      stance = 'sprint';
    }

    const weaponList: WeaponHudState[] = (['blaster', 'shotgun', 'launcher'] as WeaponId[]).map((id) => {
      const w = this.weapons[id];
      const spec = WEAPON_SPECS[id];
      return {
        id,
        name: spec.name,
        slot: spec.slot,
        owned: w.owned,
        ammo: Math.floor(w.ammo),
        maxAmmo: spec.maxAmmo,
        ammoRatio: w.ammo / spec.maxAmmo,
        isCooling: w.isCooling,
        accentColor: spec.accentColor,
      };
    });

    const yawDeg = ((THREE.MathUtils.radToDeg(playerHeading) % 360) + 360) % 360;

    const minimapEnemies: MinimapEnemy[] = [];
    for (const e of this.enemies) {
      if (e.alive && e.discovered) {
        minimapEnemies.push({
          id: e.id,
          type: e.type,
          x: e.position.x,
          z: e.position.z,
          alerted: e.alerted,
        });
      }
    }

    const comboElapsed = this.simTime - this.lastKillTime;
    const comboTimerRatio =
      this.comboCount > 0 && comboElapsed < COMBO_WINDOW_SEC
        ? Math.max(0, 1 - comboElapsed / COMBO_WINDOW_SEC)
        : 0;

    const damageIndicators: DamageIndicator[] = this.damageIndicators.map((ind) => {
      const dx = ind.sourceX - this.playerPos.x;
      const dz = ind.sourceZ - this.playerPos.z;
      const targetAngle = Math.atan2(dx, -dz);
      let rel = targetAngle - playerHeading;
      while (rel > Math.PI) rel -= Math.PI * 2;
      while (rel < -Math.PI) rel += Math.PI * 2;
      return {
        id: ind.id,
        angleDeg: THREE.MathUtils.radToDeg(rel),
        alpha: Math.max(0, Math.min(1, ind.alpha)),
      };
    });

    this.onHudUpdate({
      phase: this.phase,
      pointerLocked: this.pointerLocked,
      health: Math.ceil(this.health),
      maxHealth: this.maxHealth,
      stance,
      jetpackUnlocked: this.jetpackUnlocked,
      jetpackFuel: this.jetpackFuel,
      jetpackActive: this.jetpackActive,
      activeWeapon: this.activeWeapon,
      weapons: weaponList,
      chargeRatio: this.chargeRatio,
      isAiming: this.isAiming,
      pointingAtEnemy: this.pointingAtEnemy,
      crosshairSpread: this.crosshairSpread,
      hitMarkerAlpha: this.hitMarkerAlpha,
      damageFlashAlpha: this.damageFlashAlpha,
      damageIndicators,
      playerYawDeg: yawDeg,
      playerPos: { x: this.playerPos.x, y: this.playerPos.y, z: this.playerPos.z },
      compassBlips,
      minimapLayout: this.minimapLayout,
      minimapEnemies,
      combatFeed: [...this.combatFeed],
      comboCount: this.comboCount,
      comboTimerRatio,
      enemiesKilled: this.stats.enemiesKilled,
      totalEnemies: this.stats.totalEnemies,
      stats: { ...this.stats },
      toasts: this.toasts.map(({ id, title, subtitle, accent }) => ({ id, title, subtitle, accent })),
    });
  }

  public dispose(): void {
    this.disposed = true;
    cancelAnimationFrame(this.frameId);
    clearTimeout(this.frameId);
    audioEngine.stopAllLoops();

    window.removeEventListener('resize', this.handleResizeBound);
    window.removeEventListener('keydown', this.handleKeyDownBound);
    window.removeEventListener('keyup', this.handleKeyUpBound);
    window.removeEventListener('mousemove', this.handleMouseMoveBound);
    this.renderer.domElement.removeEventListener('mousedown', this.handleMouseDownBound);
    window.removeEventListener('mouseup', this.handleMouseUpBound);
    window.removeEventListener('wheel', this.handleWheelBound);
    document.removeEventListener('pointerlockchange', this.handlePointerLockChangeBound);
    this.renderer.domElement.removeEventListener('contextmenu', this.handleContextMenuBound);
    this.renderer.domElement.removeEventListener('webglcontextlost', this.handleContextLostBound);

    if (document.pointerLockElement === this.renderer.domElement) {
      document.exitPointerLock();
    }

    this.boltGeom.dispose();
    this.discGeom.dispose();
    this.sparkGeom.dispose();
    this.shockwaveGeom.dispose();
    this.renderer.dispose();
    if (this.renderer.domElement.parentNode === this.container) {
      this.container.removeChild(this.renderer.domElement);
    }
  }
}
