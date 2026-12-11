import * as THREE from 'three';
import { CSM } from 'three/addons/csm/CSM.js';
import { MissionEnvironmentManager } from './rendering/MissionEnvironment';
import { PostProcessingPipeline } from './rendering/PostProcessingPipeline';
import {
  AdaptiveResolutionScaler,
  detectQualityTier,
  loadSavedQualityTier,
  QUALITY_PRESETS,
  saveQualityTier,
  type QualityTier,
} from './rendering/QualitySettings';
import { AdaptiveAudioController } from './AdaptiveAudioController';
import { resolveWeaponStats } from './attachments';
import { audioEngine } from './audio';
import { DynamicSkyboxManager } from './DynamicSkyboxManager';
import { GlobalWeatherManager, type DynamicVisibilityProfile } from './GlobalWeatherManager';
import { KillstreakController } from './KillstreakController';
import {
  buildStoryLevel01,
  type DestructibleBarricade,
  type EnemySpawnDef,
  type StoryLevelData,
} from './level';
import { buildStoryLevel02 } from './level02';
import { buildStoryLevel03 } from './level03';
import { missionProgressService, type MissionProgressService } from './MissionProgressService';
import {
  applyWeaponAttachments,
  createCombatDroneModel,
  createEliteSniperModel,
  createMercenaryModel,
  createPickupMesh,
  createShieldGuardModel,
  createSquadAllyModel,
  createTacticalPingBeacon,
  createTurretModel,
  createWeaponViewModel,
  type EnemyRig,
  type SquadAllyRig,
  type TacticalPingBeaconRig,
  type WeaponRig,
} from './models';
import { TacticalBackpack } from './TacticalBackpack';
import { createLevelTextures, type LevelTextures } from './textures';
import {
  KILLSTREAK_SPECS,
  TACTICAL_GEAR_ORDER,
  TACTICAL_GEAR_SPECS,
  WEAPON_ORDER,
  WEAPON_SPECS,
  type AttachmentId,
  type AttachmentSlot,
  type BackpackSwapKeyCode,
  type BotDifficulty,
  type CombatFeedEntry,
  type CompassBlip,
  type DamageIndicator,
  type EnemyType,
  type GameMode,
  type GamePhase,
  type HudSnapshot,
  type HudToast,
  type KillstreakId,
  type MatchStats,
  type MinimapEnemy,
  type MinimapLayout,
  type MissionId,
  type MissionObjectiveHud,
  type PickupType,
  type PlayerStance,
  type PrimaryTacticalGearId,
  type ResolvedWeaponStats,
  type SkillId,
  type SquadMemberHud,
  type TacticalGearId,
  type TacticalGearSlotHud,
  type TacticalPingHud,
  type TacticalPingKind,
  type WeaponAttachmentMap,
  type WeaponHudState,
  type WeaponId,
} from './types';

function detectSoftwareGl(): boolean {
  try {
    const c = document.createElement('canvas');
    const gl = c.getContext('webgl2') || c.getContext('webgl');
    if (!gl) return true;
    const dbg = gl.getExtension('WEBGL_debug_renderer_info');
    const renderer = dbg ? String(gl.getParameter(dbg.UNMASKED_RENDERER_WEBGL)) : '';
    return /SwiftShader|llvmpipe|Software|Mesa OffScreen/i.test(renderer);
  } catch {
    return false;
  }
}

interface WeaponRuntime {
  id: WeaponId;
  owned: boolean;
  ammo: number;
  reserveAmmo: number;
  isReloading: boolean;
  reloadTimer: number;
  lastShotTime: number;
  rig: WeaponRig;
}

interface ProjectileRuntime {
  mesh: THREE.Mesh;
  position: THREE.Vector3;
  velocity: THREE.Vector3;
  gravity: number;
  fromPlayer: boolean;
  fromSquad?: boolean;
  weaponId?: WeaponId;
  sourcePos?: THREE.Vector3;
  damage: number;
  explosionRadius: number;
  life: number;
  color: number;
  isGrenade: boolean;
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

interface EnemyRuntime {
  id: string;
  type: EnemyType;
  sector: 1 | 2 | 3;
  rig: EnemyRig;
  hitMesh: THREE.Mesh;
  position: THREE.Vector3;
  yaw: number;
  health: number;
  maxHealth: number;
  alive: boolean;
  discovered: boolean;
  alerted: boolean;
  state: 'patrol' | 'follow' | 'attack';
  patrolPoints: THREE.Vector3[];
  patrolIndex: number;
  detectTime: number;
  lastFireTime: number;
  burstRemaining: number;
  nextBurstShotTime: number;
  hitFlashTimer: number;
  strafeSign: number;
  strafeTimer: number;
  bobSeed: number;
  walkCycle: number;
  empDisabledTimer: number;
  flashBlindedTimer: number;
  shieldStaggerTimer: number;
  sniperLockTimer: number;
  sniperLockWarned: boolean;
}

interface TacticalGearRuntime {
  id: TacticalGearId;
  charges: number;
  cooldownRemaining: number;
}

interface DeployedGearEntity {
  id: string;
  kind: TacticalGearId;
  mesh: THREE.Group;
  ledMat: THREE.MeshStandardMaterial;
  position: THREE.Vector3;
  velocity: THREE.Vector3;
  grounded: boolean;
  fuseTimer: number;
  lifeTimer: number;
  pingTimer: number;
}

interface SmokeCloudRuntime {
  group: THREE.Group;
  puffs: { mesh: THREE.Mesh; offset: THREE.Vector3; driftSeed: number; baseScale: number }[];
  material: THREE.MeshStandardMaterial;
  position: THREE.Vector3;
  radius: number;
  life: number;
  maxLife: number;
}

interface PickupRuntime {
  id: string;
  type: PickupType;
  position: THREE.Vector3;
  mesh: THREE.Group;
  collected: boolean;
  spinSeed: number;
}

interface SquadMemberRuntime {
  id: string;
  callsign: string;
  role: string;
  accentColor: string;
  accentHex: number;
  rig: SquadAllyRig;
  position: THREE.Vector3;
  yaw: number;
  walkCycle: number;
  formationSide: number;
  formationBack: number;
  lastFireTime: number;
  orderText: string;
  targetEnemyId: string | null;
}

interface TacticalPingRuntime {
  id: number;
  kind: TacticalPingKind;
  position: THREE.Vector3;
  label: string;
  sublabel: string;
  enemyId?: string;
  pickupId?: string;
  objectiveKey?: 'relay' | 'extract';
  beacon: TacticalPingBeaconRig;
  createdAt: number;
  expiresAt: number;
  triggeredAtMs: number;
  minimapExpiresAtMs: number;
  duration: number;
  squadAck: string;
}

interface ToastInternal extends HudToast {
  expiresAt: number;
}

interface DamageIndicatorInternal {
  id: number;
  sourceX: number;
  sourceZ: number;
  alpha: number;
}

const COMBO_WINDOW_SEC = 5.5;
const GRAPPLE_MAX_RANGE = 38;
const GRAPPLE_MIN_RANGE = 3.5;
const GRAPPLE_COOLDOWN_SEC = 3.8;
const GRAPPLE_PULL_SPEED = 28.5;

const _v1 = new THREE.Vector3();
const _v2 = new THREE.Vector3();
const _v3 = new THREE.Vector3();
const _v4 = new THREE.Vector3();
const _rayDir = new THREE.Vector3();
const _quat = new THREE.Quaternion();
const _up = new THREE.Vector3(0, 1, 0);
const _ndcCenter = new THREE.Vector2(0, 0);
const _weatherFogCol = new THREE.Color();

export class FpsEngine {
  private container: HTMLElement;
  private onHudUpdate: (snapshot: HudSnapshot) => void;
  private onWebGlError: () => void;

  private renderer: THREE.WebGLRenderer;
  private scene: THREE.Scene;
  private camera: THREE.PerspectiveCamera;
  private isSoftwareGl: boolean;
  private textures: LevelTextures;
  private level: StoryLevelData;
  private minimapLayout: MinimapLayout;
  private skyboxManager: DynamicSkyboxManager;
  private weatherManager: GlobalWeatherManager;
  private currentVisibilityProfile: DynamicVisibilityProfile;
  private lastAppliedCameraFar = 620;

  private dynamicGroup = new THREE.Group();
  private weaponMount = new THREE.Group();
  private muzzleLight = new THREE.PointLight(0xfacc15, 0, 13);
  private muzzleFlashMesh!: THREE.Mesh;
  private muzzleFlashMat!: THREE.MeshBasicMaterial;
  private activeBarricadeHitMeshes: THREE.Mesh[] = [];

  private grappleCableMesh: THREE.Mesh;
  private grappleClawMesh: THREE.Mesh;

  private boltGeom = new THREE.CylinderGeometry(0.025, 0.025, 0.72, 6);
  private grenadeGeom = new THREE.SphereGeometry(0.11, 10, 8);
  private sparkGeom = new THREE.BoxGeometry(0.11, 0.11, 0.11);
  private shockwaveGeom = new THREE.RingGeometry(0.25, 0.85, 24);
  private smokePuffGeom = new THREE.IcosahedronGeometry(1.15, 1);

  // Player state
  private phase: GamePhase = 'intro';
  private gameMode: GameMode = 'story';
  private tdmDifficulty: BotDifficulty = 'standard';
  private tdmAlphaScore = 0;
  private tdmBravoScore = 0;
  private readonly tdmScoreLimit = 25;
  private tdmRemainingSec = 300;
  private tdmPlayerKills = 0;
  private tdmPlayerDeaths = 0;
  private tdmPlayerRespawnTimer = 0;
  private tdmSpawnProtectionTimer = 0;
  private tdmBotSkirmishTimer = 6;
  private tdmRespawnQueue: { respawnAt: number }[] = [];
  private tdmWinner: 'alpha' | 'bravo' | 'draw' | null = null;
  private tdmBotSpawnCounter = 0;
  private matchCoinsEarned = 0;
  private matchXpEarned = 0;
  private playerPos = new THREE.Vector3(-72, 0, 126);
  private playerVel = new THREE.Vector3();
  private playerYaw = 0;
  private playerPitch = 0;
  private playerEyeHeight = 1.66;
  private grounded = true;
  private health = 100;
  private maxHealth = 100;
  private damageFlashAlpha = 0;
  private hitMarkerAlpha = 0;
  private hitMarkerHeadshot = false;
  private pointingAtEnemy = false;

  private crosshairSpread = 0;
  private crosshairFireBloom = 0;

  private combatFeed: CombatFeedEntry[] = [];
  private nextFeedId = 1;
  private comboCount = 0;
  private lastKillTime = -100;
  private damageIndicators: DamageIndicatorInternal[] = [];
  private nextDamageIndicatorId = 1;

  // Jetpack state
  private jetpackUnlocked = false;
  private jetpackFuel = 1.0;
  private jetpackActive = false;
  private spaceReleasedInAir = false;
  private lastFootstepDist = 0;

  // Grappling hook state
  private grappleActive = false;
  private grappleAnchor = new THREE.Vector3();
  private grappleTimer = 0;
  private grappleCooldownTimer = 0;
  private grappleTargetValid = false;
  private grappleTargetPoint = new THREE.Vector3();
  private grappleTargetDistance = 0;

  // Active Mission progression
  private checkpointIndex = 0;
  private checkpointCleared = false;
  private relayDestroyed = false;
  private relayHealth = 420;
  private relayHitFlashTimer = 0;
  private depotCleared = false;
  private extracted = false;
  private radioSpeaker = '';
  private radioMessage = '';
  private radioTimer = 0;
  private s1TotalCount = 10;
  private s3TotalCount = 14;

  // Weapons & Inspection State
  private weapons!: Record<WeaponId, WeaponRuntime>;
  private activeWeapon: WeaponId = 'm4a1';
  private triggerHeld = false;
  private triggerJustPressed = false;
  private isAiming = false;
  private baseFov = 72;
  private weaponBobTime = 0;
  private weaponRecoilOffset = 0;
  private muzzleFlashTimer = 0;
  private weaponInspectActive = false;
  private weaponInspectTime = 0;
  private readonly weaponInspectDuration = 4.6;
  private weaponInspectCheckPlayed = false;
  private weaponInspectManualYaw = 0;
  private weaponInspectManualPitch = 0;

  // Input
  private keys = new Set<string>();
  private pointerLocked = false;
  private dragLooking = false;
  private lastPointerX = 0;
  private lastPointerY = 0;
  private sensitivity = 1.0;
  private touchMoveF = 0;
  private touchMoveR = 0;
  private touchJumpHeld = false;
  private tdmStartingWeapon: WeaponId = 'm4a1';

  // Tactical Backpack & Utility Gear (Flashbang, Smoke, Frag, EMP Pulse, Motion Sensor)
  private tacticalBackpack = new TacticalBackpack();
  private selectedGear: TacticalGearId = 'flashbang';
  private tacticalGear: Record<TacticalGearId, TacticalGearRuntime> = {
    flashbang: { id: 'flashbang', charges: TACTICAL_GEAR_SPECS.flashbang.maxCharges, cooldownRemaining: 0 },
    smoke: { id: 'smoke', charges: TACTICAL_GEAR_SPECS.smoke.maxCharges, cooldownRemaining: 0 },
    frag: { id: 'frag', charges: TACTICAL_GEAR_SPECS.frag.maxCharges, cooldownRemaining: 0 },
    emp: { id: 'emp', charges: TACTICAL_GEAR_SPECS.emp.maxCharges, cooldownRemaining: 0 },
    sensor: { id: 'sensor', charges: TACTICAL_GEAR_SPECS.sensor.maxCharges, cooldownRemaining: 0 },
  };
  private deployedGear: DeployedGearEntity[] = [];
  private smokeClouds: SmokeCloudRuntime[] = [];
  private flashGlareAlpha = 0;
  private sniperWarningAlpha = 0;
  private shieldBlockedAlpha = 0;
  private shieldBlockHintShown = false;

  // AI Squad Members & Tactical Ping System
  private squadMembers: SquadMemberRuntime[] = [];
  private tacticalPings: TacticalPingRuntime[] = [];
  private nextPingId = 1;

  // Mission Progress Persistence, Modular Weapon Attachments, Killstreaks & Adaptive Audio
  private missionId: MissionId = 'mission_01';
  private progressService: MissionProgressService = missionProgressService;
  private weaponAttachments: WeaponAttachmentMap = missionProgressService.getWeaponAttachments();
  private killstreakController: KillstreakController;
  private adaptiveAudio = new AdaptiveAudioController();
  private lastPlayerFireTime = -100;
  private lastEnemyFireTime = -100;
  private lastPlayerHurtTime = -100;

  // Entities
  private enemies: EnemyRuntime[] = [];
  private enemyHitMeshes: THREE.Mesh[] = [];
  private pickups: PickupRuntime[] = [];
  private projectiles: ProjectileRuntime[] = [];
  private particles: ParticleRuntime[] = [];
  private shockwaves: ShockwaveRuntime[] = [];
  private toasts: ToastInternal[] = [];
  private nextToastId = 1;

  private stats: MatchStats = {
    elapsedSeconds: 0,
    enemiesKilled: 0,
    totalEnemies: 34,
    headshots: 0,
    killsByType: {
      mercenary: 0,
      shield_guard: 0,
      elite_sniper: 0,
      drone: 0,
      turret: 0,
    },
    shotsFired: 0,
    shotsHit: 0,
    pickupsCollected: 0,
    objectivesCompleted: 0,
    totalObjectives: 4,
  };

  private raycaster = new THREE.Raycaster();
  private simTime = 0;
  private lastFrameMs = 0;
  private lastHudPush = 0;
  private frameId = 0;
  private disposed = false;

  private handleResizeBound: () => void;
  private readonly missionEnv: MissionEnvironmentManager;
  private readonly postProcessing: PostProcessingPipeline;
  private csm: CSM | null = null;
  private qualityTier: QualityTier;
  private readonly resScaler = new AdaptiveResolutionScaler();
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
    onWebGlError: () => void,
  ) {
    this.container = container;
    this.onHudUpdate = onHudUpdate;
    this.onWebGlError = onWebGlError;
    this.isSoftwareGl = detectSoftwareGl();

    this.scene = new THREE.Scene();
    this.camera = new THREE.PerspectiveCamera(
      this.baseFov,
      Math.max(1, container.clientWidth) / Math.max(1, container.clientHeight),
      0.08,
      780,
    );
    this.scene.add(this.camera);

    this.renderer = new THREE.WebGLRenderer({
      antialias: !this.isSoftwareGl,
      powerPreference: 'high-performance',
    });
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, this.isSoftwareGl ? 1 : 2));
    this.renderer.setSize(container.clientWidth, container.clientHeight);
    this.renderer.outputColorSpace = THREE.SRGBColorSpace;
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.renderer.toneMappingExposure = 1.02;
    this.renderer.shadowMap.enabled = !this.isSoftwareGl;
    this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;

    container.appendChild(this.renderer.domElement);

    this.missionEnv = new MissionEnvironmentManager(this.renderer, this.scene, this.isSoftwareGl);
    this.missionEnv.setMission('mission_01');
    this.postProcessing = new PostProcessingPipeline(
      this.renderer,
      this.scene,
      this.camera,
      container.clientWidth,
      container.clientHeight,
    );
    this.qualityTier = loadSavedQualityTier() ?? detectQualityTier(this.renderer, this.isSoftwareGl);
    this.applyQualityTier(this.qualityTier, false);

    const maxAniso = this.isSoftwareGl ? 1 : Math.min(8, this.renderer.capabilities.getMaxAnisotropy());
    this.textures = createLevelTextures(maxAniso);

    this.skyboxManager = new DynamicSkyboxManager(this.scene, this.renderer, this.isSoftwareGl, 17.25);
    this.weatherManager = new GlobalWeatherManager(this.scene, this.isSoftwareGl);

    this.level = buildStoryLevel01(this.textures);
    this.minimapLayout = this.level.minimapLayout;
    this.s1TotalCount = this.level.enemySpawns.filter((e) => e.sector === 1).length;
    this.s3TotalCount = this.level.enemySpawns.filter((e) => e.sector === 3).length;
    this.relayHealth = this.level.relayMaxHp;
    this.scene.add(this.level.group);
    this.scene.add(this.dynamicGroup);
    this.skyboxManager.setTheme(this.level.theme);
    this.skyboxManager.setTimeOfDay(this.level.initialTimeOfDay, false);
    this.skyboxManager.bindWorldSources({
      streetLamps: this.level.streetLamps,
      lampGlowMat: this.level.lampGlowMat,
      searchlights: this.level.searchlights,
    });
    this.weatherManager.configureForTheme(this.level.theme, true);
    this.currentVisibilityProfile = this.weatherManager.getVisibilityProfile();
    this.applyDynamicVisibility(this.currentVisibilityProfile, true);

    const cableGeom = new THREE.CylinderGeometry(0.016, 0.016, 1, 6);
    const cableMat = new THREE.MeshStandardMaterial({
      color: 0xe2e8f0,
      emissive: 0xf59e0b,
      emissiveIntensity: 0.45,
      roughness: 0.3,
      metalness: 0.85,
    });
    this.grappleCableMesh = new THREE.Mesh(cableGeom, cableMat);
    this.grappleCableMesh.visible = false;
    this.scene.add(this.grappleCableMesh);

    this.grappleClawMesh = new THREE.Mesh(
      new THREE.OctahedronGeometry(0.16, 0),
      new THREE.MeshStandardMaterial({
        color: 0xf59e0b,
        emissive: 0xd97706,
        emissiveIntensity: 1.5,
      }),
    );
    this.grappleClawMesh.visible = false;
    this.scene.add(this.grappleClawMesh);

    this.killstreakController = new KillstreakController(
      this.progressService.getMissionSummary(this.missionId).bestKillstreak,
    );
    this.setupWeapons();
    this.resetWorldEntities(true);
    this.skyboxManager.update(
      0,
      0,
      this.playerPos,
      this.camera.position,
      false,
      this.currentVisibilityProfile.fogDensity,
    );
    this.weaponMount.visible = false;

    this.handleResizeBound = this.handleResize.bind(this);
    this.handleKeyDownBound = this.handleKeyDown.bind(this);
    this.handleKeyUpBound = this.handleKeyUp.bind(this);
    this.handleMouseMoveBound = this.handleMouseMove.bind(this);
    this.handleMouseDownBound = this.handleMouseDown.bind(this);
    this.handleMouseUpBound = this.handleMouseUp.bind(this);
    this.handleWheelBound = this.handleWheel.bind(this);
    this.handlePointerLockChangeBound = this.handlePointerLockChange.bind(this);
    this.handleContextMenuBound = (e: MouseEvent) => e.preventDefault();
    this.handleContextLostBound = (e: Event) => {
      e.preventDefault();
      this.onWebGlError();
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
    this.lastFrameMs = performance.now();
    this.tick(this.lastFrameMs);
  }

  private setupWeapons(): void {
    this.camera.add(this.weaponMount);
    this.weaponMount.position.set(0.24, -0.22, -0.44);
    this.muzzleLight.position.set(0.22, -0.1, -1.15);
    this.camera.add(this.muzzleLight);

    this.muzzleFlashMat = new THREE.MeshBasicMaterial({
      color: 0xfde047,
      transparent: true,
      opacity: 0.92,
      blending: THREE.AdditiveBlending,
      depthWrite: false,
      side: THREE.DoubleSide,
    });
    const flashGroup = new THREE.Mesh(new THREE.OctahedronGeometry(0.11, 0), this.muzzleFlashMat);
    flashGroup.scale.set(0.75, 0.75, 2.2);
    flashGroup.position.set(0.02, 0.03, -0.78);
    flashGroup.visible = false;
    this.muzzleFlashMesh = flashGroup;
    this.weaponMount.add(this.muzzleFlashMesh);

    const map = {} as Record<WeaponId, WeaponRuntime>;
    for (const id of WEAPON_ORDER) {
      const spec = this.getWeaponStats(id);
      const rig = createWeaponViewModel(id);
      applyWeaponAttachments(rig, this.weaponAttachments[id]);
      rig.root.visible = id === 'm4a1';
      this.weaponMount.add(rig.root);
      map[id] = {
        id,
        owned: id === 'm4a1' || id === 'm9',
        ammo: spec.magSize,
        reserveAmmo: spec.startReserve,
        isReloading: false,
        reloadTimer: 0,
        lastShotTime: -10,
        rig,
      };
    }
    this.weapons = map;
  }

  private getWeaponStats(id: WeaponId): ResolvedWeaponStats {
    return resolveWeaponStats(id, this.weaponAttachments[id]);
  }

  private getEnemyLabel(type: EnemyType): string {
    if (type === 'mercenary') return this.level.enemyNames.mercenary;
    if (type === 'drone') return this.level.enemyNames.drone;
    if (type === 'shield_guard') return this.level.enemyNames.shield_guard;
    if (type === 'elite_sniper') return this.level.enemyNames.elite_sniper;
    return this.level.enemyNames.turret;
  }

  public setWeaponAttachment(
    weaponId: WeaponId,
    slot: AttachmentSlot,
    attachmentId: AttachmentId,
  ): void {
    const updated = this.progressService.setWeaponAttachment(weaponId, slot, attachmentId);
    this.weaponAttachments[weaponId] = updated;
    const w = this.weapons[weaponId];
    if (w) {
      applyWeaponAttachments(w.rig, updated);
      const resolved = this.getWeaponStats(weaponId);
      w.ammo = resolved.magSize;
      w.reserveAmmo = Math.max(resolved.startReserve, Math.min(w.reserveAmmo, resolved.maxReserve));
      w.isReloading = false;
      w.reloadTimer = 0;
    }
    audioEngine.playAttachmentEquip();
    this.pushHudSnapshot();
  }

  public purchaseWeaponWithCoins(weaponId: WeaponId): boolean {
    const res = this.progressService.purchaseWeapon(weaponId);
    if (!res.ok) {
      audioEngine.playDryFire();
      return false;
    }
    const w = this.weapons[weaponId];
    if (w) {
      const spec = this.getWeaponStats(weaponId);
      w.owned = true;
      w.ammo = spec.magSize;
      w.reserveAmmo = spec.startReserve;
    }
    audioEngine.playPickup('weapon');
    this.pushHudSnapshot();
    return true;
  }

  public purchaseSpecialAttachmentWithCoins(
    attachmentId: AttachmentId,
    equipWeaponId?: WeaponId,
    equipSlot?: AttachmentSlot,
  ): boolean {
    const res = this.progressService.purchaseSpecialAttachment(attachmentId);
    if (!res.ok) {
      audioEngine.playDryFire();
      return false;
    }
    if (equipWeaponId && equipSlot) {
      this.setWeaponAttachment(equipWeaponId, equipSlot, attachmentId);
      return true;
    }
    audioEngine.playAttachmentEquip();
    this.pushHudSnapshot();
    return true;
  }

  public purchaseSkillWithCoins(skillId: SkillId): boolean {
    const res = this.progressService.purchaseSkill(skillId);
    if (!res.ok) {
      audioEngine.playDryFire();
      return false;
    }
    this.syncSkillDerivedStats(true);
    audioEngine.playPickup('weapon');
    this.pushHudSnapshot();
    return true;
  }

  private syncSkillDerivedStats(refillHealth = false): void {
    const newMaxHealth = this.progressService.hasSkill('vitality_plates') ? 130 : 100;
    const prevMax = this.maxHealth;
    this.maxHealth = newMaxHealth;
    if (refillHealth || this.phase === 'intro') {
      this.health = this.maxHealth;
    } else if (newMaxHealth > prevMax) {
      this.health = Math.min(this.maxHealth, this.health + (newMaxHealth - prevMax));
    } else {
      this.health = Math.min(this.maxHealth, this.health);
    }
  }

  private awardCombatProgress(baseCoins: number, baseXp: number): void {
    const bountyMult = this.progressService.hasSkill('bounty_hunter') ? 1.3 : 1.0;
    const coins = Math.round(baseCoins * bountyMult);
    const xp = Math.round(baseXp * bountyMult);
    const res = this.progressService.addReward(coins, xp);
    this.matchCoinsEarned += res.coinsAdded;
    this.matchXpEarned += res.xpAdded;

    if (res.leveledUp) {
      audioEngine.playKillstreakEarned();
      this.addToast(
        `Level ${res.newLevel} Reached`,
        res.newlyUnlockedWeapons.length > 0
          ? `XP Unlock: ${res.newlyUnlockedWeapons.map((id) => WEAPON_SPECS[id].name).join(', ')}`
          : 'Operator rank increased · Bonus XP earned',
        'amber',
      );
    }

    for (const wId of res.newlyUnlockedWeapons) {
      const w = this.weapons[wId];
      if (w && !w.owned) {
        const spec = this.getWeaponStats(wId);
        w.owned = true;
        w.ammo = spec.magSize;
        w.reserveAmmo = spec.startReserve;
      }
      this.triggerRadio(
        'OVERLORD',
        `Rank Level ${res.newLevel} achieved! ${WEAPON_SPECS[wId].name} is now unlocked in your arsenal.`,
      );
    }
  }

  private clearDynamicEntities(): void {
    for (const e of this.enemies) {
      this.dynamicGroup.remove(e.rig.root);
    }
    this.enemies = [];
    this.enemyHitMeshes = [];

    for (const p of this.pickups) {
      this.dynamicGroup.remove(p.mesh);
    }
    this.pickups = [];

    for (const pr of this.projectiles) {
      this.dynamicGroup.remove(pr.mesh);
      (pr.mesh.material as THREE.Material).dispose();
    }
    this.projectiles = [];

    for (const pt of this.particles) {
      this.dynamicGroup.remove(pt.mesh);
      (pt.mesh.material as THREE.Material).dispose();
    }
    this.particles = [];

    for (const sw of this.shockwaves) {
      this.dynamicGroup.remove(sw.mesh);
      (sw.mesh.material as THREE.Material).dispose();
    }
    this.shockwaves = [];

    for (const g of this.deployedGear) {
      this.dynamicGroup.remove(g.mesh);
      g.ledMat.dispose();
    }
    this.deployedGear = [];

    for (const sc of this.smokeClouds) {
      this.dynamicGroup.remove(sc.group);
      sc.material.dispose();
    }
    this.smokeClouds = [];

    for (const s of this.squadMembers) {
      this.dynamicGroup.remove(s.rig.root);
    }
    this.squadMembers = [];

    for (const ping of this.tacticalPings) {
      this.dynamicGroup.remove(ping.beacon.root);
      for (const m of ping.beacon.materials) m.dispose();
    }
    this.tacticalPings = [];
  }

  private resetWorldEntities(fullReset: boolean): void {
    this.clearDynamicEntities();

    const isTdm = this.gameMode === 'tdm';
    const unlockedWeapons = this.progressService.getUnlockedWeapons();
    const persistentJetpack = this.progressService.isJetpackUnlocked();

    if (fullReset) {
      this.checkpointIndex = 0;
      this.checkpointCleared = isTdm;
      this.relayDestroyed = isTdm;
      this.relayHealth = isTdm ? 0 : this.level.relayMaxHp;
      this.depotCleared = isTdm;
      this.extracted = false;
      this.jetpackUnlocked = isTdm ? true : persistentJetpack;

      // Restore all modular destructible barricades on a full mission reset
      for (const b of this.level.destructibles) {
        b.health = b.maxHealth;
        b.destroyed = false;
        b.hitFlashTimer = 0;
        b.group.visible = true;
        b.collider.active = true;
        b.material.color.setHex(0xffffff);
        b.material.emissive.setHex(0x000000);
        b.material.emissiveIntensity = 0;
      }
    } else if (persistentJetpack) {
      this.jetpackUnlocked = true;
    }

    this.weaponAttachments = this.progressService.getWeaponAttachments();

    for (const id of WEAPON_ORDER) {
      const w = this.weapons[id];
      const spec = this.getWeaponStats(id);
      applyWeaponAttachments(w.rig, this.weaponAttachments[id]);
      if (isTdm) {
        w.owned = true;
      } else if (fullReset) {
        w.owned = unlockedWeapons.includes(id);
      } else if (unlockedWeapons.includes(id)) {
        w.owned = true;
      }
      w.ammo = spec.magSize;
      w.reserveAmmo = isTdm
        ? spec.maxReserve
        : Math.min(spec.maxReserve, Math.max(w.reserveAmmo, spec.startReserve));
      w.isReloading = false;
      w.reloadTimer = 0;
      w.lastShotTime = -10;
    }

    this.activeBarricadeHitMeshes = this.level.destructibles
      .filter((b) => !b.destroyed)
      .map((b) => b.hitMesh);

    this.level.relayRig.root.visible = !isTdm && !this.relayDestroyed;
    this.level.relayRig.coreMaterial.color.setHex(0xf97316);
    this.level.relayRig.coreMaterial.emissive.setHex(0xea580c);
    this.level.relayRig.coreMaterial.emissiveIntensity = 1.9;

    const extractActive = !isTdm && this.checkpointCleared && this.relayDestroyed && this.depotCleared;
    this.level.extractionRig.root.visible = extractActive;
    this.level.extractionRig.light.intensity = extractActive ? 3.5 : 0;

    if (isTdm) {
      const diffCfg = this.getTdmDifficultyConfig();
      const mobileDefs = this.level.enemySpawns.filter((d) => d.type !== 'turret');
      const sourcePool = mobileDefs.length > 0 ? mobileDefs : this.level.enemySpawns;
      const stride = Math.max(1, Math.floor(sourcePool.length / diffCfg.maxActiveBots));
      let spawned = 0;
      for (let i = 0; i < sourcePool.length && spawned < diffCfg.maxActiveBots; i += stride) {
        this.spawnSingleEnemyFromDef(sourcePool[i], `tdm-bot-${++this.tdmBotSpawnCounter}`, diffCfg.hpMult, false);
        spawned += 1;
      }
    } else {
      for (const def of this.level.enemySpawns) {
        if (!fullReset) {
          if (def.sector === 1 && this.checkpointCleared) continue;
          if (def.sector === 2 && this.relayDestroyed) continue;
          if (def.sector === 3 && this.depotCleared) continue;
        }
        this.spawnSingleEnemyFromDef(def);
      }
    }

    for (const def of this.level.pickupSpawns) {
      if (def.type === 'jetpack' && this.jetpackUnlocked) continue;
      if (def.type !== 'health' && def.type !== 'ammo' && def.type !== 'jetpack') {
        if (this.weapons[def.type].owned) continue;
      }
      this.spawnPickup(def.id, def.type, def.position);
    }

    const cp = this.level.checkpoints[this.checkpointIndex] ?? this.level.checkpoints[0];
    this.playerPos.copy(cp.spawnPos);
    this.playerVel.set(0, 0, 0);
    this.playerYaw = cp.spawnYaw;
    this.playerPitch = -0.02;
    this.playerEyeHeight = 1.66;
    this.syncSkillDerivedStats(true);
    this.grounded = true;
    this.health = this.maxHealth;
    this.damageFlashAlpha = 0;
    this.hitMarkerAlpha = 0;
    this.hitMarkerHeadshot = false;
    this.crosshairSpread = 0;
    this.crosshairFireBloom = 0;
    this.damageIndicators = [];
    this.jetpackFuel = 1.0;
    this.jetpackActive = false;
    this.spaceReleasedInAir = false;
    this.cancelGrapple(false);
    this.grappleCooldownTimer = 0;

    this.selectWeapon('m4a1');

    this.flashGlareAlpha = 0;
    this.sniperWarningAlpha = 0;
    this.shieldBlockedAlpha = 0;
    if (fullReset) this.shieldBlockHintShown = false;
    for (const gid of TACTICAL_GEAR_ORDER) {
      this.tacticalGear[gid].charges = TACTICAL_GEAR_SPECS[gid].maxCharges;
      this.tacticalGear[gid].cooldownRemaining = 0;
    }
    if (fullReset) {
      this.tacticalBackpack.reset();
      this.selectedGear = this.tacticalBackpack.getActivePrimary();
    }

    this.killstreakController.resetLife();
    this.triggerHeld = false;
    this.triggerJustPressed = false;
    this.isAiming = false;
    this.cancelWeaponInspect(false);
    this.toasts = [];
    this.spawnSquadMembers();

    if (fullReset) {
      this.combatFeed = [];
      this.comboCount = 0;
      this.lastKillTime = -100;
      this.lastPlayerFireTime = -100;
      this.lastEnemyFireTime = -100;
      this.lastPlayerHurtTime = -100;
      this.stats = {
        elapsedSeconds: 0,
        enemiesKilled: 0,
        totalEnemies: this.level.enemySpawns.length,
        headshots: 0,
        killsByType: {
          mercenary: 0,
          shield_guard: 0,
          elite_sniper: 0,
          drone: 0,
          turret: 0,
        },
        shotsFired: 0,
        shotsHit: 0,
        pickupsCollected: 0,
        objectivesCompleted: 0,
        totalObjectives: 4,
      };
    } else {
      this.stats.enemiesKilled = this.level.enemySpawns.length - this.enemies.length;
    }
  }

  private spawnSingleEnemyFromDef(
    def: EnemySpawnDef,
    idOverride?: string,
    hpMultOverride?: number,
    startAlerted = false,
  ): void {
    const enemyId = idOverride ?? def.id;
    const rig =
      def.type === 'mercenary'
        ? createMercenaryModel(this.textures.contactShadow)
        : def.type === 'shield_guard'
          ? createShieldGuardModel(this.textures.contactShadow)
          : def.type === 'elite_sniper'
            ? createEliteSniperModel(this.textures.contactShadow)
            : def.type === 'drone'
              ? createCombatDroneModel(this.textures.contactShadow)
              : createTurretModel(this.textures.contactShadow);

    rig.root.position.copy(def.position);
    rig.root.rotation.y = def.yaw ?? 0;

    let hitMesh: THREE.Mesh;
    if (def.type === 'mercenary' || def.type === 'elite_sniper') {
      hitMesh = new THREE.Mesh(
        new THREE.CylinderGeometry(0.52, 0.56, 1.92, 8),
        new THREE.MeshBasicMaterial({ visible: false }),
      );
      hitMesh.position.y = 0.96;
    } else if (def.type === 'shield_guard') {
      hitMesh = new THREE.Mesh(
        new THREE.CylinderGeometry(0.68, 0.72, 2.0, 8),
        new THREE.MeshBasicMaterial({ visible: false }),
      );
      hitMesh.position.y = 1.0;
    } else if (def.type === 'drone') {
      hitMesh = new THREE.Mesh(
        new THREE.SphereGeometry(0.95, 10, 8),
        new THREE.MeshBasicMaterial({ visible: false }),
      );
      hitMesh.position.y = 3.2;
    } else {
      hitMesh = new THREE.Mesh(
        new THREE.CylinderGeometry(0.85, 0.95, 2.1, 8),
        new THREE.MeshBasicMaterial({ visible: false }),
      );
      hitMesh.position.y = 1.15;
    }
    hitMesh.userData.enemyId = enemyId;
    rig.root.add(hitMesh);

    this.dynamicGroup.add(rig.root);
    this.enemyHitMeshes.push(hitMesh);

    const baseHp =
      def.type === 'shield_guard'
        ? 175
        : def.type === 'turret'
          ? 110
          : def.type === 'mercenary'
            ? 80
            : def.type === 'elite_sniper'
              ? 72
              : 60;
    const hpMult = hpMultOverride ?? this.level.enemyConfig.hpMult;
    const maxHp = Math.round(baseHp * hpMult);

    if (startAlerted) {
      rig.eyeMaterial.color.setHex(0xef4444);
      rig.eyeMaterial.emissive.setHex(0xef4444);
      rig.alertBadge.visible = true;
    }

    this.enemies.push({
      id: enemyId,
      type: def.type,
      sector: def.sector,
      rig,
      hitMesh,
      position: def.position.clone(),
      yaw: def.yaw ?? 0,
      health: maxHp,
      maxHealth: maxHp,
      alive: true,
      discovered: startAlerted,
      alerted: startAlerted,
      state: startAlerted
        ? def.type === 'turret' || def.type === 'elite_sniper'
          ? 'attack'
          : 'follow'
        : 'patrol',
      patrolPoints: def.patrolPoints ? def.patrolPoints.map((v) => v.clone()) : [],
      patrolIndex: 0,
      detectTime: startAlerted ? this.simTime : -10,
      lastFireTime: -10,
      burstRemaining: 0,
      nextBurstShotTime: -10,
      hitFlashTimer: 0,
      strafeSign: Math.random() > 0.5 ? 1 : -1,
      strafeTimer: 1.4 + Math.random() * 1.4,
      bobSeed: Math.random() * Math.PI * 2,
      walkCycle: Math.random() * Math.PI * 2,
      empDisabledTimer: 0,
      flashBlindedTimer: 0,
      shieldStaggerTimer: 0,
      sniperLockTimer: 0,
      sniperLockWarned: false,
    });
  }

  private getTdmDifficultyConfig(): {
    label: string;
    hpMult: number;
    damageMult: number;
    maxActiveBots: number;
    bravoSkirmishMinSec: number;
    bravoSkirmishMaxSec: number;
  } {
    if (this.tdmDifficulty === 'recruit') {
      return {
        label: 'Recruit Bots',
        hpMult: 0.85,
        damageMult: 0.72,
        maxActiveBots: 8,
        bravoSkirmishMinSec: 17,
        bravoSkirmishMaxSec: 25,
      };
    }
    if (this.tdmDifficulty === 'veteran') {
      return {
        label: 'Veteran Bots',
        hpMult: 1.2,
        damageMult: 1.25,
        maxActiveBots: 11,
        bravoSkirmishMinSec: 8,
        bravoSkirmishMaxSec: 13,
      };
    }
    return {
      label: 'Standard Bots',
      hpMult: 1.0,
      damageMult: 1.0,
      maxActiveBots: 10,
      bravoSkirmishMinSec: 11,
      bravoSkirmishMaxSec: 17,
    };
  }

  private spawnPickup(id: string, type: PickupType, pos: THREE.Vector3): void {
    const mesh = createPickupMesh(type);
    mesh.position.copy(pos);
    this.dynamicGroup.add(mesh);
    this.pickups.push({
      id,
      type,
      position: pos.clone(),
      mesh,
      collected: false,
      spinSeed: Math.random() * Math.PI * 2,
    });
  }

  // =========================================================================
  // PUBLIC CONTROLS
  // =========================================================================
  private applyDynamicVisibility(profile: DynamicVisibilityProfile, force = false): void {
    const desiredFar = Math.round(profile.cameraFar);
    if (force || Math.abs(desiredFar - this.lastAppliedCameraFar) >= 2.0) {
      this.lastAppliedCameraFar = desiredFar;
      this.camera.far = desiredFar;
      this.camera.updateProjectionMatrix();
      this.skyboxManager.syncSkyDomeToCameraFar(desiredFar);
    }
  }

  private disposeLevelGroup(levelGroup: THREE.Group): void {
    levelGroup.traverse((obj) => {
      if (obj instanceof THREE.Mesh || obj instanceof THREE.InstancedMesh) {
        obj.geometry?.dispose();
        const mats = Array.isArray(obj.material) ? obj.material : [obj.material];
        for (const m of mats) {
          if (m && typeof m.dispose === 'function') m.dispose();
        }
      }
    });
  }

  public loadMission(id: MissionId, autoStart = false): void {
    if (this.missionId === id && !autoStart && this.phase === 'intro') {
      this.pushHudSnapshot();
      return;
    }

    audioEngine.stopAllLoops();
    this.triggerHeld = false;
    this.isAiming = false;
    this.keys.clear();
    if (document.pointerLockElement === this.renderer.domElement && !autoStart) {
      document.exitPointerLock();
    }

    this.scene.remove(this.level.group);
    this.disposeLevelGroup(this.level.group);

    this.missionId = id;
    this.level =
      id === 'mission_03'
        ? buildStoryLevel03(this.textures)
        : id === 'mission_02'
          ? buildStoryLevel02(this.textures)
          : buildStoryLevel01(this.textures);
    this.minimapLayout = this.level.minimapLayout;
    this.s1TotalCount = this.level.enemySpawns.filter((e) => e.sector === 1).length;
    this.s3TotalCount = this.level.enemySpawns.filter((e) => e.sector === 3).length;
    this.relayHealth = this.level.relayMaxHp;

    this.scene.add(this.level.group);
    this.skyboxManager.setTheme(this.level.theme);
    this.missionEnv.setMission(this.missionId);
    this.postProcessing.setMission(this.missionId);
    this.skyboxManager.setTimeOfDay(this.level.initialTimeOfDay, false);
    this.skyboxManager.bindWorldSources({
      streetLamps: this.level.streetLamps,
      lampGlowMat: this.level.lampGlowMat,
      searchlights: this.level.searchlights,
    });
    this.weatherManager.configureForTheme(this.level.theme, true);
    this.currentVisibilityProfile = this.weatherManager.getVisibilityProfile();
    this.applyDynamicVisibility(this.currentVisibilityProfile, true);

    this.killstreakController = new KillstreakController(
      this.progressService.getMissionSummary(this.missionId).bestKillstreak,
    );

    if (autoStart) {
      this.startNewGame();
    } else {
      this.phase = 'intro';
      this.weaponMount.visible = false;
      this.resetWorldEntities(true);
      this.skyboxManager.update(
        0,
        this.simTime,
        this.playerPos,
        this.camera.position,
        false,
        this.currentVisibilityProfile.fogDensity,
      );
      this.pushHudSnapshot();
    }
  }

  public returnToBriefing(): void {
    audioEngine.stopAllLoops();
    this.triggerHeld = false;
    this.isAiming = false;
    this.keys.clear();
    this.touchMoveF = 0;
    this.touchMoveR = 0;
    this.touchJumpHeld = false;
    this.tdmPlayerRespawnTimer = 0;
    this.tdmSpawnProtectionTimer = 0;
    this.tdmRespawnQueue = [];
    this.tdmWinner = null;
    this.phase = 'intro';
    this.weaponMount.visible = false;
    if (document.pointerLockElement === this.renderer.domElement) {
      document.exitPointerLock();
    }
    this.resetWorldEntities(true);
    this.pushHudSnapshot();
  }

  public startNewGame(): void {
    audioEngine.unlock();
    this.gameMode = 'story';
    this.matchCoinsEarned = 0;
    this.matchXpEarned = 0;
    this.tdmWinner = null;
    this.tdmPlayerRespawnTimer = 0;
    this.tdmSpawnProtectionTimer = 0;
    this.tdmRespawnQueue = [];
    this.progressService.clearCheckpoint(this.missionId);
    this.resetWorldEntities(true);
    this.phase = 'playing';
    this.weaponMount.visible = true;
    const unlockedCount = this.progressService.getUnlockedWeapons().length;
    this.triggerRadio('OVERLORD', this.level.radioLines.intro);
    this.addToast(
      `${this.level.missionCode}: ${this.level.missionTitle}`,
      unlockedCount > 2
        ? `${this.level.radioLines.introToastSub} · ${unlockedCount} unlocked weapons loaded`
        : this.level.radioLines.introToastSub,
      'amber',
    );
    this.requestPointerLock();
    this.pushHudSnapshot();
  }

  public startTdmMatch(
    arenaId: MissionId,
    difficulty: BotDifficulty = 'standard',
    startingWeapon: WeaponId = 'm4a1',
  ): void {
    audioEngine.unlock();
    this.gameMode = 'tdm';
    this.tdmDifficulty = difficulty;
    this.tdmStartingWeapon = startingWeapon;
    this.matchCoinsEarned = 0;
    this.matchXpEarned = 0;
    if (this.missionId !== arenaId) {
      this.loadMission(arenaId, false);
    }

    const diffCfg = this.getTdmDifficultyConfig();
    this.tdmAlphaScore = 0;
    this.tdmBravoScore = 0;
    this.tdmRemainingSec = 300;
    this.tdmPlayerKills = 0;
    this.tdmPlayerDeaths = 0;
    this.tdmPlayerRespawnTimer = 0;
    this.tdmSpawnProtectionTimer = 2.4;
    this.tdmBotSkirmishTimer =
      diffCfg.bravoSkirmishMinSec +
      Math.random() * (diffCfg.bravoSkirmishMaxSec - diffCfg.bravoSkirmishMinSec);
    this.tdmRespawnQueue = [];
    this.tdmWinner = null;
    this.tdmBotSpawnCounter = 0;

    this.resetWorldEntities(true);
    this.selectWeapon(startingWeapon);
    this.phase = 'playing';
    this.weaponMount.visible = true;
    this.triggerRadio(
      'OVERLORD',
      `Team Deathmatch live in ${this.level.missionTitle}. Alpha Squad versus Bravo bots — first team to ${this.tdmScoreLimit} eliminations takes the match.`,
    );
    this.addToast(
      `TDM · ${this.level.missionTitle}`,
      `${diffCfg.label} · First to ${this.tdmScoreLimit} kills · All 6 weapons unlocked`,
      'sky',
    );
    this.requestPointerLock();
    this.pushHudSnapshot();
  }

  public restartCurrentMode(): void {
    if (this.gameMode === 'tdm') {
      this.startTdmMatch(this.missionId, this.tdmDifficulty, this.tdmStartingWeapon);
    } else {
      this.startNewGame();
    }
  }

  public resumeSavedCheckpoint(): void {
    const saved = this.progressService.getSavedCheckpoint(this.missionId);
    if (!saved) {
      this.startNewGame();
      return;
    }

    audioEngine.unlock();
    this.gameMode = 'story';
    this.tdmWinner = null;
    this.tdmPlayerRespawnTimer = 0;
    this.tdmSpawnProtectionTimer = 0;
    this.tdmRespawnQueue = [];
    this.checkpointIndex = saved.checkpointIndex;
    this.checkpointCleared = saved.checkpointCleared;
    this.relayDestroyed = saved.relayDestroyed;
    this.relayHealth = saved.relayDestroyed ? 0 : this.level.relayMaxHp;
    this.depotCleared = saved.depotCleared;
    this.extracted = false;
    this.jetpackUnlocked = saved.jetpackUnlocked || this.progressService.isJetpackUnlocked();

    this.resetWorldEntities(false);
    this.selectedGear = saved.selectedGear;
    if (this.tacticalBackpack.isPrimaryTactical(saved.selectedGear)) {
      this.tacticalBackpack.setActivePrimary(saved.selectedGear);
    }
    if (this.weapons[saved.activeWeapon]?.owned) {
      this.selectWeapon(saved.activeWeapon);
    }

    this.stats.elapsedSeconds = saved.elapsedSeconds;
    this.stats.headshots = saved.headshots ?? 0;
    this.stats.shotsFired = saved.shotsFired;
    this.stats.shotsHit = saved.shotsHit;
    this.stats.pickupsCollected = saved.pickupsCollected;
    this.checkMissionObjectivesImmediate();

    this.phase = 'playing';
    this.weaponMount.visible = true;
    this.triggerRadio(
      'OVERLORD',
      `Saved tactical state restored at ${saved.sectorName}. Squad synced and weapons hot.`,
    );
    this.addToast(
      `Checkpoint ${Math.max(1, saved.checkpointIndex)} Resumed`,
      `${saved.sectorName} · Loadout & progress loaded`,
      'emerald',
    );
    this.requestPointerLock();
    this.pushHudSnapshot();
  }

  public clearSavedProgress(): void {
    this.progressService.clearAll();
    this.weaponAttachments = this.progressService.getWeaponAttachments();
    for (const id of WEAPON_ORDER) {
      applyWeaponAttachments(this.weapons[id].rig, this.weaponAttachments[id]);
    }
    this.killstreakController = new KillstreakController(0);
    if (this.phase === 'intro') {
      this.resetWorldEntities(true);
    }
    this.pushHudSnapshot();
  }

  public activateKillstreak(id?: KillstreakId): void {
    if (this.phase !== 'playing') return;
    const result = id
      ? this.killstreakController.activate(id)
      : this.killstreakController.activateNextReady();

    if (!result.activated || !result.id) {
      audioEngine.playDryFire();
      return;
    }

    const activatedId = result.id;
    audioEngine.playKillstreakActivate(activatedId);

    if (activatedId === 'uav') {
      for (const e of this.enemies) {
        if (e.alive) e.discovered = true;
      }
      this.addToast(
        'UAV Radar Sweep Online',
        'All hostiles revealed sector-wide on radar & compass for 18s',
        'sky',
      );
      this.triggerRadio('OVERLORD', this.level.radioLines.uavActive);
    } else if (activatedId === 'ammo_restock') {
      for (const wId of WEAPON_ORDER) {
        const w = this.weapons[wId];
        if (!w.owned) continue;
        const spec = this.getWeaponStats(wId);
        w.ammo = spec.magSize;
        w.reserveAmmo = spec.maxReserve;
        w.isReloading = false;
        w.reloadTimer = 0;
      }
      for (const gid of TACTICAL_GEAR_ORDER) {
        this.tacticalGear[gid].charges = TACTICAL_GEAR_SPECS[gid].maxCharges;
        this.tacticalGear[gid].cooldownRemaining = 0;
      }
      this.health = Math.min(this.maxHealth, this.health + 35);
      this.addToast(
        'Tactical Resupply Deployed',
        'Full ammo, gear & +35 HP · 12s rapid-reload handling',
        'amber',
      );
      this.triggerRadio(
        'OVERLORD',
        'Resupply drop secured — all magazines, grenades & field optics topped off.',
      );
    } else if (activatedId === 'overdrive') {
      this.grappleCooldownTimer = 0;
      if (this.jetpackUnlocked) this.jetpackFuel = 1.0;
      this.addToast(
        'Combat Overdrive Active',
        '40% armor, +22% speed, +15% fire rate & squad surge for 15s',
        'emerald',
      );
      this.triggerRadio(
        'SGT. VANCE',
        'Overdrive engaged! Fireteam Vanguard pushing at maximum fire tempo!',
      );
    }

    this.pushHudSnapshot();
  }

  private persistCurrentCheckpoint(): void {
    const cp = this.level.checkpoints[this.checkpointIndex] ?? this.level.checkpoints[0];
    this.progressService.saveCheckpoint({
      missionId: this.missionId,
      checkpointIndex: Math.max(1, this.checkpointIndex),
      sectorName: cp?.sectorName ?? this.getCurrentSectorName(),
      checkpointCleared: this.checkpointCleared,
      relayDestroyed: this.relayDestroyed,
      depotCleared: this.depotCleared,
      jetpackUnlocked: this.jetpackUnlocked,
      activeWeapon: this.activeWeapon,
      selectedGear: this.selectedGear,
      elapsedSeconds: this.stats.elapsedSeconds,
      enemiesKilled: this.stats.enemiesKilled,
      headshots: this.stats.headshots,
      shotsFired: this.stats.shotsFired,
      shotsHit: this.stats.shotsHit,
      pickupsCollected: this.stats.pickupsCollected,
    });
  }

  public retryCheckpoint(): void {
    audioEngine.unlock();
    this.resetWorldEntities(false);
    this.phase = 'playing';
    this.weaponMount.visible = true;
    const cp = this.level.checkpoints[this.checkpointIndex] ?? this.level.checkpoints[0];
    this.triggerRadio('OVERLORD', `Resuming at ${cp.sectorName}. Eyes up for drones.`);
    this.requestPointerLock();
    this.pushHudSnapshot();
  }

  public resumeGame(): void {
    if (this.phase !== 'paused') return;
    audioEngine.unlock();
    this.phase = 'playing';
    this.weaponMount.visible = true;
    this.requestPointerLock();
    this.pushHudSnapshot();
  }

  public pauseGame(): void {
    if (this.phase !== 'playing') return;
    this.phase = 'paused';
    this.triggerHeld = false;
    this.isAiming = false;
    this.keys.clear();
    this.touchMoveF = 0;
    this.touchMoveR = 0;
    this.touchJumpHeld = false;
    audioEngine.setJetpackThrust(false);
    if (document.pointerLockElement === this.renderer.domElement) {
      document.exitPointerLock();
    }
    this.pushHudSnapshot();
  }

  public setSensitivity(val: number): void {
    this.sensitivity = THREE.MathUtils.clamp(val, 0.3, 2.5);
  }

  public setMusicMuted(muted: boolean): void {
    this.adaptiveAudio.setMusicMuted(muted);
  }

  public cycleTimeOfDay(): void {
    const res = this.skyboxManager.cyclePreset();
    if (this.phase === 'playing') {
      this.addToast('Time of Day', `Transitioning to ${res.label}`, res.isNightTarget ? 'sky' : 'amber');
    }
    this.pushHudSnapshot();
  }

  public cycleWeatherPreset(): void {
    const next = this.weatherManager.cyclePreset();
    audioEngine.playWeatherShift();
    if (this.phase === 'playing') {
      this.addToast(
        `Weather · ${next.label}`,
        `Dynamic visibility shifting to ~${next.visibilityMeters}m`,
        'sky',
      );
    }
    this.pushHudSnapshot();
  }

  public setBackpackSwapHotkey(code: BackpackSwapKeyCode): void {
    this.tacticalBackpack.setSwapHotkey(code);
    this.pushHudSnapshot();
  }

  public swapBackpackTactical(): void {
    if (this.phase !== 'playing') return;
    const { active } = this.tacticalBackpack.swapPrimary();
    this.selectedGear = active;
    const spec = TACTICAL_GEAR_SPECS[active];
    const slot = this.tacticalGear[active];
    audioEngine.playBackpackSwap();
    this.addToast(
      `Backpack Swapped · ${spec.name}`,
      `${slot.charges}/${spec.maxCharges} ready · Press [G] or [Y] to deploy`,
      active === 'flashbang' ? 'amber' : 'sky',
    );
    this.pushHudSnapshot();
  }

  public selectTacticalGear(id: TacticalGearId): void {
    if (this.tacticalBackpack.isPrimaryTactical(id)) {
      const swapped = this.tacticalBackpack.setActivePrimary(id);
      if (swapped) {
        audioEngine.playBackpackSwap();
      } else if (this.selectedGear !== id) {
        audioEngine.playGearSwitch();
      }
      this.selectedGear = id;
      this.pushHudSnapshot();
      return;
    }
    if (this.selectedGear === id) return;
    this.selectedGear = id;
    audioEngine.playGearSwitch();
    this.pushHudSnapshot();
  }

  public cycleTacticalGear(): void {
    // Cycle between active Tactical Backpack primary and utility/lethal belt (Frag, EMP, Sensor)
    const belt: TacticalGearId[] = [this.tacticalBackpack.getActivePrimary(), 'frag', 'emp', 'sensor'];
    const idx = belt.indexOf(this.selectedGear);
    const next = belt[(idx + 1 + belt.length) % belt.length];
    this.selectTacticalGear(next);
  }

  public deployBackpackTactical(): void {
    if (this.phase !== 'playing') return;
    const activePrimary: PrimaryTacticalGearId = this.tacticalBackpack.getActivePrimary();
    this.selectedGear = activePrimary;
    this.deployGearById(activePrimary);
  }

  public deployActiveTacticalGear(): void {
    if (this.phase !== 'playing') return;
    this.deployGearById(this.selectedGear);
  }

  private deployGearById(id: TacticalGearId): void {
    const slot = this.tacticalGear[id];
    const spec = TACTICAL_GEAR_SPECS[id];

    if (slot.charges <= 0) {
      audioEngine.playDryFire();
      this.addToast(
        `${spec.name} Recharging`,
        `Ready in ${slot.cooldownRemaining.toFixed(1)}s`,
        'rose',
      );
      return;
    }

    slot.charges -= 1;
    if (slot.cooldownRemaining <= 0 && slot.charges < spec.maxCharges) {
      slot.cooldownRemaining = spec.cooldownSec;
    }

    audioEngine.playGearThrow();
    this.cancelWeaponInspect(false);
    this.spawnDeployedGear(id);
    this.pushHudSnapshot();
  }

  public toggleWeaponInspect(): void {
    if (this.phase !== 'playing') return;
    if (this.weaponInspectActive) {
      this.cancelWeaponInspect(true);
      this.pushHudSnapshot();
      return;
    }

    const weapon = this.weapons[this.activeWeapon];
    if (weapon.isReloading || this.isAiming || this.grappleActive) {
      audioEngine.playDryFire();
      return;
    }

    this.weaponInspectActive = true;
    this.weaponInspectTime = 0;
    this.weaponInspectCheckPlayed = false;
    this.weaponInspectManualYaw = 0;
    this.weaponInspectManualPitch = 0;
    audioEngine.playWeaponInspectStart();
    this.pushHudSnapshot();
  }

  private cancelWeaponInspect(playSound: boolean): void {
    if (!this.weaponInspectActive) return;
    this.weaponInspectActive = false;
    this.weaponInspectTime = 0;
    this.weaponInspectManualYaw = 0;
    this.weaponInspectManualPitch = 0;
    this.resetInspectSubPart(this.weapons[this.activeWeapon].rig);
    if (playSound) audioEngine.playWeaponInspectEnd();
  }

  private resetInspectSubPart(rig: WeaponRig): void {
    if (!rig.inspectPart) return;
    if (rig.inspectPartBasePos) rig.inspectPart.position.copy(rig.inspectPartBasePos);
    if (rig.inspectPartBaseRot) rig.inspectPart.rotation.copy(rig.inspectPartBaseRot);
  }

  public triggerTacticalPing(): void {
    if (this.phase !== 'playing') return;
    this.camera.getWorldDirection(_rayDir);
    const camPos = this.camera.position;

    // 1. Toggle/clear an existing ping if aiming right on top of it
    for (let i = this.tacticalPings.length - 1; i >= 0; i--) {
      const existing = this.tacticalPings[i];
      _v1.copy(existing.position).sub(camPos);
      const dist = _v1.length();
      if (dist > 0.5 && dist < 145) {
        _v1.divideScalar(dist);
        if (_v1.dot(_rayDir) > Math.cos(THREE.MathUtils.degToRad(2.5))) {
          this.removeTacticalPing(i);
          audioEngine.playGearSwitch();
          this.addToast('Tactical Ping Cleared', 'Squad returned to formation', 'sky');
          this.pushHudSnapshot();
          return;
        }
      }
    }

    // Wall distance reference for occlusion checks
    this.raycaster.setFromCamera(_ndcCenter, this.camera);
    this.raycaster.far = 165;
    const worldHits = this.raycaster.intersectObjects(
      [...this.level.raycastMeshes, ...this.activeBarricadeHitMeshes],
      false,
    );
    const wallDist = worldHits.length > 0 ? worldHits[0].distance : 165;

    // 2. Priority 1: Enemy target (direct raycast or generous 3.4-degree tactical spot cone)
    let spottedEnemy: EnemyRuntime | null = null;
    const enemyHits = this.raycaster.intersectObjects(this.enemyHitMeshes, false);
    if (enemyHits.length > 0 && enemyHits[0].distance <= wallDist + 0.5) {
      const eId = enemyHits[0].object.userData.enemyId as string;
      spottedEnemy = this.enemies.find((e) => e.id === eId && e.alive) ?? null;
    }
    if (!spottedEnemy) {
      let bestDot = Math.cos(THREE.MathUtils.degToRad(3.4));
      for (const e of this.enemies) {
        if (!e.alive) continue;
        _v1.copy(e.position);
        _v1.y += e.type === 'drone' ? 3.2 : 1.25;
        const d = camPos.distanceTo(_v1);
        if (d > 135 || d > wallDist + 1.2) continue;
        _v2.copy(_v1).sub(camPos).divideScalar(d);
        const dot = _v2.dot(_rayDir);
        if (dot > bestDot && this.hasLineOfSight(camPos, _v1)) {
          bestDot = dot;
          spottedEnemy = e;
        }
      }
    }

    if (spottedEnemy) {
      spottedEnemy.discovered = true;
      const eLabel = this.getEnemyLabel(spottedEnemy.type);
      const pos = spottedEnemy.position.clone();
      this.createOrRefreshPing({
        kind: 'enemy',
        position: pos,
        label: eLabel,
        sublabel: 'FOCUS FIRE',
        enemyId: spottedEnemy.id,
        duration: 15,
        squadAck: 'VANCE: Focusing fire',
      });
      this.triggerRadio('SGT. VANCE', `Hostile ${eLabel} marked — engaging target!`);
      this.addToast(`Marked: ${eLabel}`, 'Squad locking fire on marked hostile', 'rose');
      this.pushHudSnapshot();
      return;
    }

    // 3. Priority 2: Active Objective (Defense Relay or Extraction LZ)
    if (!this.relayDestroyed) {
      const relayCenter = _v1.copy(this.level.relayPosition).add(new THREE.Vector3(0, 2.3, 0));
      const d = camPos.distanceTo(relayCenter);
      _v2.copy(relayCenter).sub(camPos).divideScalar(Math.max(0.1, d));
      const directRelay = this.raycaster.intersectObject(this.level.relayRig.hitMesh, false);
      if (
        (directRelay.length > 0 && directRelay[0].distance <= wallDist + 0.5) ||
        (d < 140 && _v2.dot(_rayDir) > Math.cos(THREE.MathUtils.degToRad(4.5)) && d <= wallDist + 2.5)
      ) {
        this.createOrRefreshPing({
          kind: 'objective',
          position: this.level.relayPosition.clone(),
          label: this.level.enemyNames.relay,
          sublabel: 'DESTROY OBJECTIVE',
          objectiveKey: 'relay',
          duration: 18,
          squadAck: 'SQUAD: Assaulting target',
        });
        this.triggerRadio('SGT. VANCE', `Copy that — shifting squad fire onto ${this.level.enemyNames.relay}!`);
        this.addToast(`Marked: ${this.level.enemyNames.relay}`, 'Squad pushing objective & focusing fire', 'amber');
        this.pushHudSnapshot();
        return;
      }
    }

    if (this.level.extractionRig.root.visible) {
      const lzCenter = _v1.copy(this.level.extractionPosition).add(new THREE.Vector3(0, 1.5, 0));
      const d = camPos.distanceTo(lzCenter);
      _v2.copy(lzCenter).sub(camPos).divideScalar(Math.max(0.1, d));
      if (d < 160 && _v2.dot(_rayDir) > Math.cos(THREE.MathUtils.degToRad(5.2))) {
        this.createOrRefreshPing({
          kind: 'objective',
          position: this.level.extractionPosition.clone(),
          label: this.level.waypointFallback.extractLabel,
          sublabel: 'RALLY FOR EXTRACTION',
          objectiveKey: 'extract',
          duration: 18,
          squadAck: 'SQUAD: Moving to LZ',
        });
        this.triggerRadio('CPL. REYES', `Roger, rallying on ${this.level.waypointFallback.extractLabel}!`);
        this.addToast('Marked: Extraction LZ', `Squad moving to ${this.level.waypointFallback.extractLabel}`, 'amber');
        this.pushHudSnapshot();
        return;
      }
    }

    // 4. Priority 3: Loot / Supply Pickups
    let spottedPickup: PickupRuntime | null = null;
    let bestLootDot = Math.cos(THREE.MathUtils.degToRad(4.4));
    for (const p of this.pickups) {
      if (p.collected) continue;
      _v1.copy(p.position);
      _v1.y += 0.85;
      const d = camPos.distanceTo(_v1);
      if (d > 95 || d > wallDist + 1.5) continue;
      _v2.copy(_v1).sub(camPos).divideScalar(d);
      const dot = _v2.dot(_rayDir);
      if (dot > bestLootDot) {
        bestLootDot = dot;
        spottedPickup = p;
      }
    }

    if (spottedPickup) {
      const lootLabel = this.getPickupDisplayName(spottedPickup.type);
      this.createOrRefreshPing({
        kind: 'loot',
        position: spottedPickup.position.clone(),
        label: lootLabel,
        sublabel: 'SUPPLY MARKED',
        pickupId: spottedPickup.id,
        duration: 16,
        squadAck: 'REYES: Securing loot',
      });
      this.triggerRadio('CPL. REYES', `${lootLabel} spotted — moving to cover the cache!`);
      this.addToast(`Marked Loot: ${lootLabel}`, 'Reyes moving to secure supply point', 'emerald');
      this.pushHudSnapshot();
      return;
    }

    // 5. Fallback: World Position / Overwatch Ping
    const targetPoint =
      worldHits.length > 0
        ? worldHits[0].point.clone()
        : camPos.clone().addScaledVector(_rayDir, 42);
    this.createOrRefreshPing({
      kind: 'location',
      position: targetPoint,
      label: 'Tactical Waypoint',
      sublabel: 'SQUAD OVERWATCH',
      duration: 14,
      squadAck: 'SQUAD: Moving to ping',
    });
    this.triggerRadio('CPL. REYES', 'Oscar Mike — advancing to your marked position!');
    this.addToast('Waypoint Marked', 'Squad advancing to hold overwatch', 'sky');
    this.pushHudSnapshot();
  }

  private getPickupDisplayName(type: PickupType): string {
    if (type === 'health') return 'Field Medkit';
    if (type === 'ammo') return 'Ammo & Gear Crate';
    if (type === 'jetpack') return 'Jetpack Thruster Rig';
    return WEAPON_SPECS[type].name;
  }

  private createOrRefreshPing(opts: {
    kind: TacticalPingKind;
    position: THREE.Vector3;
    label: string;
    sublabel: string;
    enemyId?: string;
    pickupId?: string;
    objectiveKey?: 'relay' | 'extract';
    duration: number;
    squadAck: string;
  }): void {
    audioEngine.playTacticalPing(opts.kind);

    const nowMs = Date.now();
    const minimapDurationMs = 5000;

    // Refresh existing ping if marking the same enemy, pickup, or objective
    const existing = this.tacticalPings.find(
      (p) =>
        (opts.enemyId && p.enemyId === opts.enemyId) ||
        (opts.pickupId && p.pickupId === opts.pickupId) ||
        (opts.objectiveKey && p.objectiveKey === opts.objectiveKey),
    );
    if (existing) {
      existing.position.copy(opts.position);
      existing.createdAt = this.simTime;
      existing.expiresAt = this.simTime + opts.duration;
      existing.triggeredAtMs = nowMs;
      existing.minimapExpiresAtMs = nowMs + minimapDurationMs;
      existing.duration = opts.duration;
      return;
    }

    if (this.tacticalPings.length >= 4) {
      this.removeTacticalPing(0);
    }

    const colorHex =
      opts.kind === 'enemy'
        ? 0xef4444
        : opts.kind === 'loot'
          ? 0x10b981
          : opts.kind === 'objective'
            ? 0xf59e0b
            : 0x38bdf8;
    const beacon = createTacticalPingBeacon(colorHex);
    beacon.root.position.copy(opts.position);
    this.dynamicGroup.add(beacon.root);

    this.tacticalPings.push({
      id: this.nextPingId++,
      kind: opts.kind,
      position: opts.position,
      label: opts.label,
      sublabel: opts.sublabel,
      enemyId: opts.enemyId,
      pickupId: opts.pickupId,
      objectiveKey: opts.objectiveKey,
      beacon,
      createdAt: this.simTime,
      expiresAt: this.simTime + opts.duration,
      triggeredAtMs: nowMs,
      minimapExpiresAtMs: nowMs + minimapDurationMs,
      duration: opts.duration,
      squadAck: opts.squadAck,
    });
  }

  private removeTacticalPing(index: number): void {
    const ping = this.tacticalPings[index];
    this.dynamicGroup.remove(ping.beacon.root);
    for (const m of ping.beacon.materials) m.dispose();
    this.tacticalPings.splice(index, 1);
  }

  private spawnSquadMembers(): void {
    const defs = [
      {
        id: 'squad-vance',
        callsign: 'VANCE',
        role: 'Assault',
        accentColor: '#38bdf8',
        accentHex: 0x38bdf8,
        side: -2.8,
        back: 2.6,
      },
      {
        id: 'squad-reyes',
        callsign: 'REYES',
        role: 'Recon',
        accentColor: '#10b981',
        accentHex: 0x10b981,
        side: 2.8,
        back: 3.1,
      },
    ];

    if (this.gameMode === 'tdm') {
      defs.push({
        id: 'squad-kowalski',
        callsign: 'KOWALSKI',
        role: 'Support',
        accentColor: '#f59e0b',
        accentHex: 0xf59e0b,
        side: 0.4,
        back: 4.8,
      });
    }

    const forwardX = -Math.sin(this.playerYaw);
    const forwardZ = -Math.cos(this.playerYaw);
    const rightX = Math.cos(this.playerYaw);
    const rightZ = -Math.sin(this.playerYaw);

    for (const d of defs) {
      const rig = createSquadAllyModel(this.textures.contactShadow, d.accentHex);
      let sx = this.playerPos.x + rightX * d.side - forwardX * d.back;
      let sz = this.playerPos.z + rightZ * d.side - forwardZ * d.back;
      if (!this.canGroundEnemyStandAt(sx, this.playerPos.y, sz)) {
        sx = this.playerPos.x + rightX * (d.side * 0.45);
        sz = this.playerPos.z + rightZ * (d.side * 0.45);
      }
      const pos = new THREE.Vector3(sx, Math.max(0, this.playerPos.y), sz);
      rig.root.position.copy(pos);
      rig.root.rotation.y = this.playerYaw + Math.PI;
      this.dynamicGroup.add(rig.root);

      this.squadMembers.push({
        id: d.id,
        callsign: d.callsign,
        role: d.role,
        accentColor: d.accentColor,
        accentHex: d.accentHex,
        rig,
        position: pos,
        yaw: this.playerYaw + Math.PI,
        walkCycle: Math.random() * Math.PI * 2,
        formationSide: d.side,
        formationBack: d.back,
        lastFireTime: -10,
        orderText: 'Formation',
        targetEnemyId: null,
      });
    }
  }

  public requestPointerLock(): void {
    try {
      const el = this.renderer.domElement;
      if (document.pointerLockElement !== el && el.requestPointerLock) {
        const res = el.requestPointerLock() as unknown as Promise<void> | undefined;
        if (res && typeof res.catch === 'function') {
          res.catch(() => {});
        }
      }
    } catch {
      // fallback drag look active
    }
  }

  private addToast(title: string, subtitle: string, accent: HudToast['accent']): void {
    this.toasts.push({
      id: this.nextToastId++,
      title,
      subtitle,
      accent,
      expiresAt: this.simTime + 4.4,
    });
    if (this.toasts.length > 3) this.toasts.shift();
  }

  private triggerRadio(speaker: string, message: string): void {
    this.radioSpeaker = speaker;
    this.radioMessage = message;
    this.radioTimer = 6.8;
    audioEngine.playRadioChirp();
  }

  // =========================================================================
  // INPUT HANDLERS
  // =========================================================================
  public setTouchMoveInput(forward: number, right: number): void {
    this.touchMoveF = THREE.MathUtils.clamp(forward, -1, 1);
    this.touchMoveR = THREE.MathUtils.clamp(right, -1, 1);
  }

  public addTouchLookDelta(dx: number, dy: number): void {
    if (this.phase !== 'playing') return;
    const aimScale = this.isAiming
      ? WEAPON_SPECS[this.activeWeapon].hasScopeOverlay
        ? 0.26
        : 0.58
      : 1.0;
    const sens = 0.0032 * this.sensitivity * aimScale;
    this.playerYaw -= dx * sens;
    this.playerPitch = THREE.MathUtils.clamp(
      this.playerPitch - dy * sens,
      -Math.PI * 0.46,
      Math.PI * 0.46,
    );
  }

  public setTouchFire(active: boolean): void {
    if (this.phase !== 'playing') {
      this.triggerHeld = false;
      return;
    }
    audioEngine.unlock();
    if (active) {
      this.cancelWeaponInspect(false);
      if (!this.triggerHeld) {
        this.triggerJustPressed = true;
      }
    }
    this.triggerHeld = active;
  }

  public setTouchAim(active: boolean): void {
    if (this.phase !== 'playing') {
      this.isAiming = false;
      return;
    }
    if (active) this.cancelWeaponInspect(false);
    this.isAiming = active;
  }

  public setTouchJump(pressed: boolean): void {
    if (this.phase !== 'playing') {
      this.touchJumpHeld = false;
      this.jetpackActive = false;
      return;
    }
    audioEngine.unlock();
    if (pressed && !this.touchJumpHeld) {
      if (this.grappleActive) {
        this.cancelGrapple(true);
        this.playerVel.y = 9.6;
        this.grounded = false;
        this.spaceReleasedInAir = false;
        audioEngine.playJump();
      } else if (this.grounded) {
        this.playerVel.y = 8.4;
        this.grounded = false;
        this.spaceReleasedInAir = false;
        audioEngine.playJump();
      } else if (this.jetpackUnlocked && this.jetpackFuel > 0.05) {
        this.jetpackActive = true;
      }
    } else if (!pressed && this.touchJumpHeld) {
      if (!this.grounded) this.spaceReleasedInAir = true;
      this.jetpackActive = false;
      audioEngine.setJetpackThrust(false);
    }
    this.touchJumpHeld = pressed;
  }

  public triggerReload(): void {
    if (this.phase !== 'playing') return;
    this.tryStartReload();
  }

  public cycleNextWeapon(): void {
    if (this.phase !== 'playing') return;
    this.cycleWeapon(1);
  }

  public triggerGrapple(): void {
    if (this.phase !== 'playing') return;
    this.toggleGrapple();
  }

  private handleResize(): void {
    if (this.disposed) return;
    const w = Math.max(1, this.container.clientWidth);
    const h = Math.max(1, this.container.clientHeight);
    this.camera.aspect = w / h;
    this.camera.updateProjectionMatrix();
    this.renderer.setSize(w, h);
    this.postProcessing.setSize(w, h, this.renderer.getPixelRatio());
    this.csm?.updateFrustums();
  }

  public getQualityTier(): QualityTier {
    return this.qualityTier;
  }

  public getAverageFrameMs(): number {
    return this.resScaler.averageFrameMs;
  }

  public setQualityTier(tier: QualityTier): void {
    this.applyQualityTier(tier, true);
  }

  private applyQualityTier(tier: QualityTier, persist: boolean): void {
    this.qualityTier = tier;
    if (persist) {
      saveQualityTier(tier);
    }
    this.resScaler.reset();
    const preset = QUALITY_PRESETS[tier];
    this.postProcessing.applyQualityPreset(preset);

    if (preset.shadows === 'csm' && !this.isSoftwareGl) {
      if (this.csm) {
        this.csm.dispose();
        this.csm = null;
      }
      this.csm = new CSM({
        maxFar: 160,
        cascades: preset.csmCascades,
        mode: 'practical',
        parent: this.scene,
        shadowMapSize: preset.shadowMapSize,
        lightDirection: new THREE.Vector3(-0.6, -1.0, -0.45).normalize(),
        camera: this.camera,
        lightMargin: 80,
      });
      for (const light of this.csm.lights) {
        light.shadow.bias = -0.0005;
        light.shadow.normalBias = 0.02;
      }
    } else if (this.csm) {
      this.csm.dispose();
      this.csm = null;
    }

    this.updateRendererResolution();
  }

  private updateRendererResolution(): void {
    const preset = QUALITY_PRESETS[this.qualityTier];
    const baseDpr = typeof window !== 'undefined' ? window.devicePixelRatio || 1 : 1;
    const effectiveDpr = Math.min(preset.pixelRatioCap, baseDpr) * this.resScaler.currentScale;
    this.renderer.setPixelRatio(effectiveDpr);
    const w = Math.max(1, this.container.clientWidth);
    const h = Math.max(1, this.container.clientHeight);
    this.postProcessing.setSize(w, h, effectiveDpr);
  }

  private handlePointerLockChange(): void {
    this.pointerLocked = document.pointerLockElement === this.renderer.domElement;
    if (!this.pointerLocked && this.phase === 'playing') {
      this.triggerHeld = false;
      this.isAiming = false;
    }
    this.pushHudSnapshot();
  }

  private handleKeyDown(e: KeyboardEvent): void {
    if (
      (['Space', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'].includes(e.code) ||
        (e.code === 'Tab' && this.tacticalBackpack.matchesSwapHotkey('Tab'))) &&
      this.phase === 'playing'
    ) {
      e.preventDefault();
    }

    if (e.code === 'Escape' || e.code === 'KeyP') {
      if (this.phase === 'playing') this.pauseGame();
      else if (this.phase === 'paused') this.resumeGame();
      return;
    }

    if (this.phase !== 'playing') return;

    const alreadyHeld = this.keys.has(e.code);
    this.keys.add(e.code);

    if (e.code === 'Space' && !alreadyHeld) {
      if (this.grappleActive) {
        this.cancelGrapple(true);
        this.playerVel.y = 9.6;
        this.grounded = false;
        this.spaceReleasedInAir = false;
        audioEngine.playJump();
      } else if (this.grounded) {
        this.playerVel.y = 8.4;
        this.grounded = false;
        this.spaceReleasedInAir = false;
        audioEngine.playJump();
      } else if (this.jetpackUnlocked && this.jetpackFuel > 0.05) {
        this.jetpackActive = true;
      }
    }

    if (e.code === 'Digit1') this.selectWeapon('m4a1');
    if (e.code === 'Digit2') this.selectWeapon('m9');
    if (e.code === 'Digit3') this.selectWeapon('mp7');
    if (e.code === 'Digit4') this.selectWeapon('m870');
    if (e.code === 'Digit5') this.selectWeapon('m24');
    if (e.code === 'Digit6') this.selectWeapon('m32');
    if (e.code === 'Digit7' && !alreadyHeld) this.activateKillstreak('uav');
    if (e.code === 'Digit8' && !alreadyHeld) this.activateKillstreak('ammo_restock');
    if (e.code === 'Digit9' && !alreadyHeld) this.activateKillstreak('overdrive');
    if (e.code === 'KeyB' && !alreadyHeld) this.activateKillstreak();
    if (e.code === 'KeyQ' && !alreadyHeld) this.cycleWeapon(1);
    if (e.code === 'KeyR' && !alreadyHeld) this.tryStartReload();
    if (e.code === 'KeyT' && !alreadyHeld) this.cycleTimeOfDay();
    if (e.code === 'KeyU' && !alreadyHeld) this.cycleWeatherPreset();
    if (this.tacticalBackpack.matchesSwapHotkey(e.code) && !alreadyHeld) this.swapBackpackTactical();
    if (e.code === 'KeyY' && !alreadyHeld) this.deployBackpackTactical();
    if (e.code === 'KeyX' && !alreadyHeld) this.cycleTacticalGear();
    if (e.code === 'KeyG' && !alreadyHeld) this.deployActiveTacticalGear();
    if (e.code === 'KeyI' && !alreadyHeld) this.toggleWeaponInspect();
    if ((e.code === 'KeyV' || e.code === 'KeyZ') && !alreadyHeld) this.triggerTacticalPing();
    if ((e.code === 'KeyE' || e.code === 'KeyF') && !alreadyHeld) {
      this.toggleGrapple();
    }
  }

  private handleKeyUp(e: KeyboardEvent): void {
    this.keys.delete(e.code);
    if (e.code === 'Space') {
      if (!this.grounded) this.spaceReleasedInAir = true;
      this.jetpackActive = false;
      audioEngine.setJetpackThrust(false);
    }
  }

  private handleMouseDown(e: MouseEvent): void {
    if (this.phase !== 'playing') return;
    audioEngine.unlock();

    if (!this.pointerLocked) {
      this.requestPointerLock();
      this.dragLooking = true;
      this.lastPointerX = e.clientX;
      this.lastPointerY = e.clientY;
    }

    if (e.button === 0) {
      this.cancelWeaponInspect(false);
      this.triggerHeld = true;
      this.triggerJustPressed = true;
    } else if (e.button === 1) {
      e.preventDefault();
      this.toggleGrapple();
    } else if (e.button === 2) {
      this.cancelWeaponInspect(false);
      this.isAiming = true;
    }
  }

  private handleMouseUp(e: MouseEvent): void {
    if (e.button === 0) this.triggerHeld = false;
    else if (e.button === 2) this.isAiming = false;
    this.dragLooking = false;
  }

  private handleMouseMove(e: MouseEvent): void {
    if (this.phase !== 'playing') return;
    let dx = 0;
    let dy = 0;
    if (this.pointerLocked) {
      dx = e.movementX;
      dy = e.movementY;
    } else if (this.dragLooking) {
      dx = e.clientX - this.lastPointerX;
      dy = e.clientY - this.lastPointerY;
      this.lastPointerX = e.clientX;
      this.lastPointerY = e.clientY;
    } else {
      return;
    }

    if (this.weaponInspectActive) {
      this.weaponInspectManualYaw = THREE.MathUtils.clamp(
        this.weaponInspectManualYaw + dx * 0.0022,
        -0.55,
        0.55,
      );
      this.weaponInspectManualPitch = THREE.MathUtils.clamp(
        this.weaponInspectManualPitch + dy * 0.0018,
        -0.38,
        0.38,
      );
    }

    const aimScale = this.isAiming
      ? WEAPON_SPECS[this.activeWeapon].hasScopeOverlay
        ? 0.26
        : 0.58
      : 1.0;
    const sens = 0.0021 * this.sensitivity * aimScale;
    this.playerYaw -= dx * sens;
    this.playerPitch = THREE.MathUtils.clamp(
      this.playerPitch - dy * sens,
      -Math.PI * 0.46,
      Math.PI * 0.46,
    );
  }

  private handleWheel(e: WheelEvent): void {
    if (this.phase !== 'playing') return;
    if (Math.abs(e.deltaY) < 4) return;
    this.cycleWeapon(e.deltaY > 0 ? 1 : -1);
  }

  private selectWeapon(id: WeaponId): void {
    if (!this.weapons[id]?.owned) return;
    if (this.activeWeapon === id) return;
    this.cancelWeaponInspect(false);
    this.activeWeapon = id;
    for (const k of WEAPON_ORDER) {
      this.weapons[k].rig.root.visible = k === id;
    }
    this.weaponRecoilOffset = 0.09;
  }

  private cycleWeapon(dir: number): void {
    const owned = WEAPON_ORDER.filter((id) => this.weapons[id].owned);
    if (owned.length <= 1) return;
    const idx = owned.indexOf(this.activeWeapon);
    this.selectWeapon(owned[(idx + dir + owned.length) % owned.length]);
  }

  private tryStartReload(): void {
    const w = this.weapons[this.activeWeapon];
    const spec = this.getWeaponStats(this.activeWeapon);
    if (w.isReloading || w.ammo >= spec.magSize) return;
    if (w.reserveAmmo <= 0) {
      audioEngine.playDryFire();
      return;
    }
    this.cancelWeaponInspect(false);
    w.isReloading = true;
    w.reloadTimer = spec.reloadTime;
    audioEngine.playReloadStart();
  }

  // =========================================================================
  // GRAPPLING HOOK
  // =========================================================================
  private updateGrappleTargetScan(): void {
    this.raycaster.setFromCamera(_ndcCenter, this.camera);
    this.raycaster.far = GRAPPLE_MAX_RANGE;
    const hits = this.raycaster.intersectObjects(this.level.grappleMeshes, false);
    if (hits.length > 0 && hits[0].distance >= GRAPPLE_MIN_RANGE) {
      this.grappleTargetValid = true;
      this.grappleTargetPoint.copy(hits[0].point);
      this.grappleTargetDistance = hits[0].distance;
    } else {
      this.grappleTargetValid = false;
      this.grappleTargetDistance = 0;
    }
  }

  private toggleGrapple(): void {
    if (this.grappleActive) {
      this.cancelGrapple(true);
      return;
    }
    if (this.grappleCooldownTimer > 0) return;

    this.updateGrappleTargetScan();
    if (!this.grappleTargetValid) {
      audioEngine.playDryFire();
      return;
    }

    this.cancelWeaponInspect(false);
    this.grappleActive = true;
    this.grappleAnchor.copy(this.grappleTargetPoint);
    this.grappleTimer = 0;
    this.grounded = false;
    this.jetpackActive = false;
    audioEngine.setJetpackThrust(false);
    audioEngine.playGrappleFire();

    this.grappleClawMesh.position.copy(this.grappleAnchor);
    this.grappleClawMesh.visible = true;
    this.grappleCableMesh.visible = true;
    this.updateGrappleCableVisual();
  }

  private cancelGrapple(startCooldown: boolean): void {
    if (!this.grappleActive) return;
    this.grappleActive = false;
    this.grappleCableMesh.visible = false;
    this.grappleClawMesh.visible = false;
    if (startCooldown) {
      this.grappleCooldownTimer = GRAPPLE_COOLDOWN_SEC;
      audioEngine.playGrappleRelease();
    }
  }

  private updateGrappleCableVisual(): void {
    if (!this.grappleActive) return;
    _v1.set(-0.26, -0.22, -0.55).applyMatrix4(this.camera.matrixWorld);
    _v2.copy(this.grappleAnchor);
    _v3.copy(_v2).sub(_v1);
    const len = Math.max(0.05, _v3.length());

    this.grappleCableMesh.position.copy(_v1).addScaledVector(_v3, 0.5);
    this.grappleCableMesh.scale.set(1, len, 1);
    _v3.divideScalar(len);
    _quat.setFromUnitVectors(_up, _v3);
    this.grappleCableMesh.quaternion.copy(_quat);
  }

  // =========================================================================
  // MAIN SIMULATION LOOP
  // =========================================================================
  private scheduleNext(fn: FrameRequestCallback): void {
    if (this.disposed) return;
    if (this.isSoftwareGl) {
      this.frameId = window.setTimeout(() => fn(performance.now()), 36);
    } else {
      this.frameId = requestAnimationFrame(fn);
    }
  }

  private tick = (nowMs: number): void => {
    if (this.disposed) return;
    const dt = Math.min(0.05, Math.max(0.001, (nowMs - this.lastFrameMs) / 1000));
    this.lastFrameMs = nowMs;
    this.simTime += dt;

    if (this.phase === 'intro') {
      this.updateIntroFlyover(dt);
    } else if (this.phase === 'playing') {
      this.stats.elapsedSeconds += dt;
      const ksTick = this.killstreakController.update(dt);
      if (ksTick.uavPingTick) {
        audioEngine.playUavSweepPing();
        for (const e of this.enemies) {
          if (e.alive) e.discovered = true;
        }
      }
      for (const expiredId of ksTick.expiredIds) {
        const spec = KILLSTREAK_SPECS[expiredId];
        this.addToast(`${spec.name} Complete`, 'Tactical boost timer elapsed', 'sky');
      }
      const isRespawning = this.gameMode === 'tdm' && this.tdmPlayerRespawnTimer > 0;
      if (!isRespawning) {
        this.updatePlayer(dt);
        this.updateWeapons(dt);
      }
      this.updateProjectiles(dt);
      this.updateTacticalGear(dt);
      this.updateTacticalPings(dt);
      this.updateSquadMembers(dt);
      this.updateEnemies(dt);
      if (this.gameMode === 'tdm') {
        this.updateTdmMatch(dt);
      } else {
        this.updateMissionObjectives(dt);
      }
      this.updatePickups(dt);
      this.updateParticlesAndShockwaves(dt);
      this.updateGrappleCableVisual();
    }

    this.animateWorldProps(dt);
    this.tacticalBackpack.update(dt);
    this.updateSmokeClouds(dt);

    const skyFocus = this.phase === 'playing' ? this.playerPos : this.camera.position;
    this.skyboxManager.getFogColor(_weatherFogCol);
    this.currentVisibilityProfile = this.weatherManager.update(
      dt,
      this.simTime,
      this.camera.position,
      _weatherFogCol,
      this.skyboxManager.getNightFactor(),
      this.phase === 'playing',
    );
    this.applyDynamicVisibility(this.currentVisibilityProfile, false);
    this.skyboxManager.update(
      dt,
      this.simTime,
      skyFocus,
      this.camera.position,
      this.phase === 'playing' || this.phase === 'intro',
      this.currentVisibilityProfile.fogDensity,
    );

    let alertedEnemyCount = 0;
    let nearbyAlertedCount = 0;
    if (this.phase === 'playing') {
      for (const e of this.enemies) {
        if (!e.alive || !e.alerted) continue;
        alertedEnemyCount += 1;
        const dist = e.position.distanceTo(this.playerPos);
        if (dist <= (e.type === 'elite_sniper' ? 86 : 48)) {
          nearbyAlertedCount += 1;
        }
      }
    }
    this.adaptiveAudio.update(dt, {
      phase: this.phase,
      theme: this.level.theme,
      alertedEnemyCount,
      nearbyAlertedCount,
      secondsSincePlayerFire: this.simTime - this.lastPlayerFireTime,
      secondsSinceEnemyFire: this.simTime - this.lastEnemyFireTime,
      secondsSincePlayerHurt: this.simTime - this.lastPlayerHurtTime,
      secondsSinceKill: this.simTime - this.lastKillTime,
      sniperLocked: this.sniperWarningAlpha > 0.12,
      overdriveActive: this.killstreakController.isOverdriveActive(),
      healthRatio: this.health / Math.max(1, this.maxHealth),
    });

    while (this.toasts.length > 0 && this.toasts[0].expiresAt <= this.simTime) {
      this.toasts.shift();
    }
    if (this.radioTimer > 0) this.radioTimer = Math.max(0, this.radioTimer - dt);
    this.damageFlashAlpha = Math.max(0, this.damageFlashAlpha - dt * 2.4);
    this.flashGlareAlpha = Math.max(0, this.flashGlareAlpha - dt * 0.65);
    this.sniperWarningAlpha = Math.max(0, this.sniperWarningAlpha - dt * 2.1);
    this.shieldBlockedAlpha = Math.max(0, this.shieldBlockedAlpha - dt * 2.6);
    this.hitMarkerAlpha = Math.max(0, this.hitMarkerAlpha - dt * 5.0);
    for (let i = this.damageIndicators.length - 1; i >= 0; i--) {
      this.damageIndicators[i].alpha -= dt * 1.15;
      if (this.damageIndicators[i].alpha <= 0) this.damageIndicators.splice(i, 1);
    }
    if (this.muzzleFlashTimer > 0) {
      this.muzzleFlashTimer -= dt;
      const active = this.muzzleFlashTimer > 0;
      const activeScale = this.getWeaponStats(this.activeWeapon).muzzleFlashScale;
      this.muzzleLight.intensity = active
        ? (4.8 + this.skyboxManager.getNightFactor() * 5.4) * activeScale
        : 0;
      if (!active) this.muzzleFlashMesh.visible = false;
    }

    const weatherSnapshot = this.weatherManager.getHudState();
    const isWetWeather =
      weatherSnapshot.presetId === 'coastal_fog' ||
      weatherSnapshot.presetId === 'siberian_blizzard';
    this.textures.pbrUniforms.uWetness.value = isWetWeather ? 0.85 : 0.0;
    this.textures.pbrUniforms.uSnowAmount.value = this.missionId === 'mission_02' ? 1.0 : 0.0;

    this.missionEnv.updateBlend(
      this.skyboxManager.getNightFactor(),
      weatherSnapshot.presetId,
      QUALITY_PRESETS[this.qualityTier].envMapIntensityScale,
    );
    this.postProcessing.setDamageAberration(this.damageFlashAlpha);
    this.csm?.update();
    this.postProcessing.render();

    const scaled = this.resScaler.update(dt * 1000, dt);
    if (scaled !== null) {
      this.updateRendererResolution();
    }

    if (this.simTime - this.lastHudPush >= 0.05) {
      this.lastHudPush = this.simTime;
      this.pushHudSnapshot();
    }

    this.scheduleNext(this.tick);
  };

  // =========================================================================
  // TACTICAL GEAR SIMULATION (Flashbang, Smoke, Frag, EMP Pulse, Motion Sensor)
  // =========================================================================
  private spawnDeployedGear(kind: TacticalGearId): void {
    const group = new THREE.Group();
    const spec = TACTICAL_GEAR_SPECS[kind];
    const bodyMat = new THREE.MeshStandardMaterial({
      color:
        kind === 'frag'
          ? 0x365314
          : kind === 'flashbang'
            ? 0x4b5563
            : kind === 'smoke'
              ? 0x64748b
              : kind === 'emp'
                ? 0x1e293b
                : 0x334155,
      roughness: 0.45,
      metalness: 0.62,
    });
    const trimMat = new THREE.MeshStandardMaterial({
      color: 0x0f172a,
      roughness: 0.35,
      metalness: 0.8,
    });
    const ledMat = new THREE.MeshStandardMaterial({
      color: spec.hexColor,
      emissive: spec.hexColor,
      emissiveIntensity: 2.2,
      roughness: 0.2,
    });

    if (kind === 'frag') {
      const hull = new THREE.Mesh(new THREE.SphereGeometry(0.11, 10, 8), bodyMat);
      hull.scale.set(1, 1.18, 1);
      const collar = new THREE.Mesh(new THREE.CylinderGeometry(0.045, 0.055, 0.08, 8), trimMat);
      collar.position.y = 0.13;
      const led = new THREE.Mesh(new THREE.BoxGeometry(0.05, 0.04, 0.05), ledMat);
      led.position.y = 0.17;
      group.add(hull, collar, led);
    } else if (kind === 'flashbang') {
      // M84 hexagonal-vented magnesium stun canister
      const body = new THREE.Mesh(new THREE.CylinderGeometry(0.068, 0.068, 0.24, 8), bodyMat);
      const topCap = new THREE.Mesh(new THREE.CylinderGeometry(0.052, 0.072, 0.05, 8), trimMat);
      topCap.position.y = 0.14;
      const spoon = new THREE.Mesh(new THREE.BoxGeometry(0.025, 0.19, 0.045), trimMat);
      spoon.position.set(0.072, 0.04, 0);
      const strobeBand = new THREE.Mesh(new THREE.CylinderGeometry(0.072, 0.072, 0.048, 8), ledMat);
      strobeBand.position.y = 0.02;
      group.add(body, topCap, spoon, strobeBand);
    } else if (kind === 'smoke') {
      // M18 tactical smoke canister with vented green emitter cap
      const body = new THREE.Mesh(new THREE.CylinderGeometry(0.078, 0.078, 0.26, 10), bodyMat);
      const topVent = new THREE.Mesh(new THREE.CylinderGeometry(0.064, 0.078, 0.04, 10), trimMat);
      topVent.position.y = 0.15;
      const band = new THREE.Mesh(new THREE.CylinderGeometry(0.081, 0.081, 0.06, 10), ledMat);
      band.position.y = 0.05;
      const lever = new THREE.Mesh(new THREE.BoxGeometry(0.026, 0.2, 0.04), trimMat);
      lever.position.set(0.082, 0.04, 0);
      group.add(body, topVent, band, lever);
    } else if (kind === 'emp') {
      const core = new THREE.Mesh(new THREE.CylinderGeometry(0.085, 0.085, 0.26, 10), bodyMat);
      const ringA = new THREE.Mesh(new THREE.TorusGeometry(0.095, 0.018, 6, 14), ledMat);
      ringA.rotation.x = Math.PI / 2;
      ringA.position.y = 0.06;
      const ringB = ringA.clone();
      ringB.position.y = -0.06;
      const cap = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.08, 0.05, 8), trimMat);
      cap.position.y = 0.15;
      group.add(core, ringA, ringB, cap);
    } else {
      // Deployable T-UGS Motion Sensor tripod + rotating radar head
      const mast = new THREE.Mesh(new THREE.CylinderGeometry(0.045, 0.065, 0.34, 8), bodyMat);
      mast.position.y = 0.18;
      const head = new THREE.Mesh(new THREE.BoxGeometry(0.16, 0.1, 0.14), trimMat);
      head.position.y = 0.38;
      head.name = 'sensorHead';
      const beacon = new THREE.Mesh(new THREE.SphereGeometry(0.05, 8, 6), ledMat);
      beacon.position.y = 0.46;
      group.add(mast, head, beacon);
      for (let i = 0; i < 3; i++) {
        const ang = (i / 3) * Math.PI * 2;
        const leg = new THREE.Mesh(new THREE.BoxGeometry(0.035, 0.24, 0.035), trimMat);
        leg.position.set(Math.cos(ang) * 0.11, 0.09, Math.sin(ang) * 0.11);
        leg.rotation.z = -Math.cos(ang) * 0.55;
        leg.rotation.x = Math.sin(ang) * 0.55;
        group.add(leg);
      }
    }

    this.camera.getWorldDirection(_v1);
    const origin = this.camera.position.clone().addScaledVector(_v1, 0.72);
    origin.y -= 0.12;
    group.position.copy(origin);
    this.dynamicGroup.add(group);

    const throwSpeed = kind === 'sensor' ? 12.5 : kind === 'smoke' ? 19.5 : 22.0;
    const vel = _v1.clone().multiplyScalar(throwSpeed);
    vel.y += kind === 'sensor' ? 2.6 : 4.1;

    this.deployedGear.push({
      id: `${kind}-${this.simTime.toFixed(3)}`,
      kind,
      mesh: group,
      ledMat,
      position: origin,
      velocity: vel,
      grounded: false,
      fuseTimer:
        kind === 'frag'
          ? 1.45
          : kind === 'flashbang'
            ? 1.05
            : kind === 'smoke'
              ? 1.15
              : kind === 'emp'
                ? 0.95
                : 0,
      lifeTimer: kind === 'sensor' ? 18.0 : 5.0,
      pingTimer: 0.25,
    });
  }

  private updateTacticalGear(dt: number): void {
    // Recharge cooldowns for all tactical gear slots
    const gearRechargeMult = this.progressService.hasSkill('tactical_grapple') ? 1.3 : 1.0;
    for (const id of TACTICAL_GEAR_ORDER) {
      const slot = this.tacticalGear[id];
      const spec = TACTICAL_GEAR_SPECS[id];
      if (slot.charges < spec.maxCharges) {
        slot.cooldownRemaining = Math.max(0, slot.cooldownRemaining - dt * gearRechargeMult);
        if (slot.cooldownRemaining <= 0) {
          slot.charges += 1;
          slot.cooldownRemaining = slot.charges < spec.maxCharges ? spec.cooldownSec : 0;
        }
      } else {
        slot.cooldownRemaining = 0;
      }
    }

    // Simulate active grenades, flashbangs, smoke canisters, EMP charges, and deployed motion sensors
    for (let i = this.deployedGear.length - 1; i >= 0; i--) {
      const g = this.deployedGear[i];
      g.lifeTimer -= dt;

      if (!g.grounded) {
        g.velocity.y -= 18.5 * dt;
        const speed = g.velocity.length();
        const step = speed * dt;
        if (step > 0.001) {
          _rayDir.copy(g.velocity).divideScalar(speed);
          this.raycaster.set(g.position, _rayDir);
          this.raycaster.far = step + 0.18;
          const hits = this.raycaster.intersectObjects(this.level.raycastMeshes, false);
          if (hits.length > 0) {
            const hit = hits[0];
            g.position.copy(hit.point).addScaledVector(_rayDir, -0.14);
            const normal = hit.face ? hit.face.normal : _up;
            if (g.kind === 'emp') {
              this.detonateEmpPulse(g.position);
              this.removeDeployedGear(i);
              continue;
            } else if (g.kind === 'sensor' && normal.y > 0.6) {
              g.grounded = true;
              g.velocity.set(0, 0, 0);
              g.mesh.rotation.set(0, 0, 0);
              this.addToast('Motion Sensor Deployed', 'Scanning 32m radius for hostiles', 'emerald');
            } else {
              g.velocity.reflect(normal).multiplyScalar(0.44);
              if (g.velocity.lengthSq() < 0.8 && normal.y > 0.6) {
                g.grounded = true;
                g.velocity.set(0, 0, 0);
              }
            }
          } else {
            g.position.addScaledVector(g.velocity, dt);
          }
        }

        if (g.position.y <= 0.14) {
          g.position.y = 0.14;
          if (g.kind === 'emp') {
            this.detonateEmpPulse(g.position);
            this.removeDeployedGear(i);
            continue;
          } else if (g.kind === 'sensor') {
            g.grounded = true;
            g.velocity.set(0, 0, 0);
            g.mesh.rotation.set(0, 0, 0);
            this.addToast('Motion Sensor Deployed', 'Scanning 32m radius for hostiles', 'emerald');
          } else {
            g.velocity.y = Math.abs(g.velocity.y) * 0.42;
            g.velocity.x *= 0.65;
            g.velocity.z *= 0.65;
            if (g.velocity.lengthSq() < 0.7) {
              g.grounded = true;
              g.velocity.set(0, 0, 0);
            }
          }
        }

        if (g.kind !== 'sensor') {
          g.mesh.rotation.x += dt * 7.5;
          g.mesh.rotation.z += dt * 5.2;
        }
        g.mesh.position.copy(g.position);
      }

      if (g.kind === 'frag') {
        g.fuseTimer -= dt;
        g.ledMat.emissiveIntensity = Math.sin(this.simTime * 26) > 0 ? 3.2 : 0.4;
        if (g.fuseTimer <= 0) {
          this.triggerExplosion(g.position, 7.6, 138, 0xf97316, 'frag');
          this.removeDeployedGear(i);
          continue;
        }
      } else if (g.kind === 'flashbang') {
        g.fuseTimer -= dt;
        g.ledMat.emissiveIntensity = Math.sin(this.simTime * 32) > 0 ? 3.6 : 0.35;
        if (g.fuseTimer <= 0) {
          this.detonateFlashbang(g.position);
          this.removeDeployedGear(i);
          continue;
        }
      } else if (g.kind === 'smoke') {
        g.fuseTimer -= dt;
        g.ledMat.emissiveIntensity = 1.4 + Math.sin(this.simTime * 16) * 0.8;
        if (g.fuseTimer <= 0 || g.grounded) {
          this.deploySmokeScreen(g.position);
          this.removeDeployedGear(i);
          continue;
        }
      } else if (g.kind === 'emp') {
        g.fuseTimer -= dt;
        g.ledMat.emissiveIntensity = 1.6 + Math.sin(this.simTime * 20) * 1.2;
        if (g.fuseTimer <= 0) {
          this.detonateEmpPulse(g.position);
          this.removeDeployedGear(i);
          continue;
        }
      } else if (g.kind === 'sensor') {
        const head = g.mesh.getObjectByName('sensorHead');
        if (head) head.rotation.y += dt * 2.8;
        if (g.grounded) {
          g.pingTimer -= dt;
          if (g.pingTimer <= 0) {
            g.pingTimer = 1.8;
            this.pulseMotionSensor(g.position);
          }
        }
        if (g.lifeTimer <= 0) {
          this.removeDeployedGear(i);
          continue;
        }
      }
    }
  }

  private detonateFlashbang(center: THREE.Vector3): void {
    const radius = 16.5;
    audioEngine.playFlashbangDetonate(center.distanceTo(this.playerPos));
    this.spawnImpactSparks(center, 0xfef9c3, 30);
    this.spawnShockwave(center, radius * 0.9, 0xfef08a);
    this.skyboxManager.triggerWorldMuzzleFlash(center, 0xffffff, this.camera.position);

    // Subtle self-glare only if player is close and looking toward the flash
    const playerDist = center.distanceTo(this.camera.position);
    if (playerDist < 11.5 && this.hasLineOfSight(this.camera.position, center, false)) {
      this.camera.getWorldDirection(_v1);
      _v2.copy(center).sub(this.camera.position).normalize();
      const facing = _v1.dot(_v2);
      if (facing > 0.25) {
        const glare = THREE.MathUtils.clamp((1 - playerDist / 11.5) * facing * 0.72, 0.14, 0.56);
        this.flashGlareAlpha = Math.max(this.flashGlareAlpha, glare);
      }
    }

    let blindedCount = 0;
    for (const enemy of this.enemies) {
      if (!enemy.alive) continue;
      _v1.copy(enemy.position);
      _v1.y += enemy.type === 'drone' ? 3.2 : 1.5;
      const d = center.distanceTo(_v1);
      if (d <= radius && (d <= 6.5 || this.hasLineOfSight(center, _v1, false))) {
        const blindDur = enemy.type === 'turret' ? 3.4 : 5.2;
        enemy.flashBlindedTimer = Math.max(enemy.flashBlindedTimer, blindDur);
        if (enemy.type === 'shield_guard') {
          enemy.shieldStaggerTimer = Math.max(enemy.shieldStaggerTimer, 5.2);
        }
        if (enemy.type === 'elite_sniper') {
          enemy.sniperLockTimer = 0;
          enemy.sniperLockWarned = false;
          if (enemy.rig.sniperLaser) enemy.rig.sniperLaser.visible = false;
          if (enemy.rig.sniperGlint) enemy.rig.sniperGlint.visible = false;
        }
        enemy.discovered = true;
        enemy.burstRemaining = 0;
        blindedCount += 1;
      }
    }

    if (blindedCount > 0) {
      this.hitMarkerAlpha = 1.0;
      this.hitMarkerHeadshot = false;
      audioEngine.playHitMarker(false);
      this.addToast(
        'M84 Flashbang Detonated',
        `${blindedCount} hostile${blindedCount > 1 ? 's' : ''} blinded & disoriented`,
        'amber',
      );
    } else {
      this.addToast('M84 Flashbang Detonated', 'High-intensity flash burst cleared sector', 'amber');
    }
  }

  private deploySmokeScreen(center: THREE.Vector3): void {
    audioEngine.playSmokeDeploy(center.distanceTo(this.playerPos));
    const group = new THREE.Group();
    group.position.set(center.x, Math.max(0.2, center.y), center.z);

    const mat = new THREE.MeshStandardMaterial({
      color:
        this.level.theme === 'desert'
          ? 0xd9c7ad
          : this.level.theme === 'arctic'
            ? 0xdbe6f2
            : 0xcbd5e1,
      roughness: 0.96,
      metalness: 0.0,
      transparent: true,
      opacity: 0.42,
      depthWrite: false,
    });

    const puffs: SmokeCloudRuntime['puffs'] = [];
    const puffCount = this.isSoftwareGl ? 9 : 14;
    for (let i = 0; i < puffCount; i++) {
      const ang = (i / puffCount) * Math.PI * 2 + (i % 2) * 0.45;
      const ringR = i === 0 ? 0 : i < 6 ? 2.1 + (i % 3) * 0.45 : 3.9 + (i % 4) * 0.55;
      const h = i === 0 ? 2.3 : 1.35 + (i % 3) * 0.95;
      const offset = new THREE.Vector3(Math.cos(ang) * ringR, h, Math.sin(ang) * ringR);
      const baseScale = i === 0 ? 2.55 : 1.75 + (i % 3) * 0.48;
      const mesh = new THREE.Mesh(this.smokePuffGeom, mat);
      mesh.position.copy(offset).multiplyScalar(0.35);
      mesh.scale.setScalar(0.3);
      mesh.rotation.set(i * 0.7, i * 1.1, i * 0.4);
      group.add(mesh);
      puffs.push({ mesh, offset, driftSeed: Math.random() * Math.PI * 2, baseScale });
    }

    this.dynamicGroup.add(group);
    this.smokeClouds.push({
      group,
      puffs,
      material: mat,
      position: group.position.clone(),
      radius: 7.8,
      life: 11.5,
      maxLife: 11.5,
    });

    this.addToast(
      'M18 Smoke Screen Deployed',
      'Thermal-blocking cloud concealing sightlines for 11s',
      'sky',
    );
  }

  private updateSmokeClouds(dt: number): void {
    const windX = this.currentVisibilityProfile.windX * 0.18;
    const windZ = this.currentVisibilityProfile.windZ * 0.18;

    for (let i = this.smokeClouds.length - 1; i >= 0; i--) {
      const sc = this.smokeClouds[i];
      sc.life -= dt;
      if (sc.life <= 0) {
        this.dynamicGroup.remove(sc.group);
        sc.material.dispose();
        this.smokeClouds.splice(i, 1);
        continue;
      }

      const age = sc.maxLife - sc.life;
      const growT = Math.min(1, age / 1.35);
      const fadeT = sc.life < 2.4 ? sc.life / 2.4 : 1.0;
      sc.material.opacity = 0.44 * growT * fadeT;

      // Gentle wind drift of the smoke volume
      sc.group.position.x += windX * dt;
      sc.group.position.z += windZ * dt;
      sc.position.copy(sc.group.position);

      for (const p of sc.puffs) {
        const swell = (0.35 + 0.65 * growT) * p.baseScale * (1 + Math.sin(this.simTime * 1.2 + p.driftSeed) * 0.08);
        p.mesh.scale.setScalar(swell);
        p.mesh.position.set(
          p.offset.x * growT + Math.sin(this.simTime * 0.75 + p.driftSeed) * 0.35,
          p.offset.y * growT + Math.cos(this.simTime * 0.6 + p.driftSeed) * 0.18,
          p.offset.z * growT + Math.cos(this.simTime * 0.7 + p.driftSeed) * 0.35,
        );
        p.mesh.rotation.y += dt * 0.25;
      }
    }
  }

  private isSegmentBlockedBySmoke(from: THREE.Vector3, to: THREE.Vector3): boolean {
    if (this.smokeClouds.length === 0) return false;
    const dx = to.x - from.x;
    const dz = to.z - from.z;
    const segLenSq = dx * dx + dz * dz;
    if (segLenSq < 6.25) return false; // Point-blank (< 2.5m) still visible inside smoke

    for (const sc of this.smokeClouds) {
      if (sc.life < 0.8) continue;
      const cx = sc.position.x;
      const cz = sc.position.z;
      const t = THREE.MathUtils.clamp(((cx - from.x) * dx + (cz - from.z) * dz) / segLenSq, 0, 1);
      const closestX = from.x + dx * t;
      const closestZ = from.z + dz * t;
      const distSq = (cx - closestX) * (cx - closestX) + (cz - closestZ) * (cz - closestZ);
      const effR = sc.radius * 0.92;
      if (distSq <= effR * effR) {
        return true;
      }
    }
    return false;
  }

  private isPlayerInSmoke(): boolean {
    for (const sc of this.smokeClouds) {
      if (sc.life < 0.8) continue;
      const dx = this.playerPos.x - sc.position.x;
      const dz = this.playerPos.z - sc.position.z;
      if (dx * dx + dz * dz <= sc.radius * sc.radius) return true;
    }
    return false;
  }

  private removeDeployedGear(index: number): void {
    const g = this.deployedGear[index];
    this.dynamicGroup.remove(g.mesh);
    g.ledMat.dispose();
    this.deployedGear.splice(index, 1);
  }

  private detonateEmpPulse(center: THREE.Vector3): void {
    const radius = 14.5;
    audioEngine.playEmpPulse(center.distanceTo(this.playerPos));
    this.spawnImpactSparks(center, 0x38bdf8, 28);
    this.spawnShockwave(center, radius, 0x38bdf8);
    this.skyboxManager.triggerWorldMuzzleFlash(center, 0x38bdf8, this.camera.position);

    let affectedCount = 0;
    for (const enemy of this.enemies) {
      if (!enemy.alive) continue;
      _v1.copy(enemy.position);
      _v1.y += enemy.type === 'drone' ? 3.2 : 1.15;
      const d = center.distanceTo(_v1);
      if (d <= radius) {
        const isHuman =
          enemy.type === 'mercenary' ||
          enemy.type === 'shield_guard' ||
          enemy.type === 'elite_sniper';
        const stunDur = isHuman ? 3.8 : 7.5;
        enemy.empDisabledTimer = Math.max(enemy.empDisabledTimer, stunDur);
        if (enemy.type === 'shield_guard') {
          enemy.shieldStaggerTimer = Math.max(enemy.shieldStaggerTimer, 4.4);
        }
        if (enemy.type === 'elite_sniper') {
          enemy.sniperLockTimer = 0;
          enemy.sniperLockWarned = false;
          if (enemy.rig.sniperLaser) enemy.rig.sniperLaser.visible = false;
          if (enemy.rig.sniperGlint) enemy.rig.sniperGlint.visible = false;
        }
        enemy.discovered = true;
        const empDmg = isHuman ? 28 : 68;
        this.damageEnemy(enemy, empDmg, 'emp', false, { bypassShield: true });
        affectedCount += 1;
      }
    }

    if (!this.relayDestroyed) {
      const rd = center.distanceTo(this.level.relayPosition);
      if (rd <= radius + 2.0) {
        this.damageRelay(110, 'emp');
        affectedCount += 1;
      }
    }

    if (affectedCount > 0) {
      this.hitMarkerAlpha = 1.0;
      this.hitMarkerHeadshot = false;
      audioEngine.playHitMarker(false);
      this.addToast(
        'EMP Pulse Hit',
        `${affectedCount} hostile${affectedCount > 1 ? 's' : ''} disrupted`,
        'sky',
      );
    } else {
      this.addToast('EMP Discharged', 'Electromagnetic wave cleared 14m radius', 'sky');
    }
  }

  private pulseMotionSensor(center: THREE.Vector3): void {
    const scanRadius = 32;
    this.spawnShockwave(center, 9.5, 0x10b981);
    audioEngine.playSensorPing(center.distanceTo(this.playerPos));

    for (const enemy of this.enemies) {
      if (!enemy.alive) continue;
      const dist = Math.hypot(enemy.position.x - center.x, enemy.position.z - center.z);
      if (dist <= scanRadius) {
        enemy.discovered = true;
      }
    }
  }

  private animateWorldProps(dt: number): void {
    if (!this.relayDestroyed) {
      this.level.relayRig.coreMesh.rotation.y += dt * 1.4;
      this.level.relayRig.coreMesh.rotation.x += dt * 0.7;
      this.level.relayRig.ringsGroup.rotation.y -= dt * 1.9;
      this.level.relayRig.ringsGroup.rotation.z += dt * 0.8;

      if (this.relayHitFlashTimer > 0) {
        this.relayHitFlashTimer -= dt;
        const flash = this.relayHitFlashTimer > 0;
        this.level.relayRig.coreMaterial.emissive.setHex(flash ? 0xffffff : 0xea580c);
        this.level.relayRig.coreMaterial.emissiveIntensity = flash ? 3.2 : 1.9;
      }
    }

    for (const b of this.level.destructibles) {
      if (!b.destroyed && b.hitFlashTimer > 0) {
        b.hitFlashTimer -= dt;
        const flash = b.hitFlashTimer > 0;
        b.material.emissive.setHex(flash ? 0xf59e0b : 0x000000);
        b.material.emissiveIntensity = flash ? 0.85 : 0;
      }
    }

    if (this.level.extractionRig.root.visible) {
      const pulse = 0.85 + Math.sin(this.simTime * 4.2) * 0.15;
      this.level.extractionRig.ringMesh.scale.setScalar(pulse);
      this.level.extractionRig.beamMesh.rotation.y += dt * 0.6;
    }
  }

  private updateIntroFlyover(dt: number): void {
    const waypoints = this.level.flyoverWaypoints;
    const segCount = Math.max(1, waypoints.length - 1);
    const totalCycle = segCount;
    const raw = (this.simTime * 0.2) % totalCycle;
    const segIdx = Math.floor(raw);
    const localT = raw - segIdx;
    const smoothT = localT * localT * (3 - 2 * localT);

    const a = waypoints[segIdx];
    const b = waypoints[Math.min(segCount, segIdx + 1)];
    const c = waypoints[Math.min(segCount, segIdx + 2)];

    const camX = THREE.MathUtils.lerp(a[0], b[0], smoothT);
    const camY = THREE.MathUtils.lerp(a[1], b[1], smoothT);
    const camZ = THREE.MathUtils.lerp(a[2], b[2], smoothT);
    const lookX = THREE.MathUtils.lerp(b[0], c[0], smoothT * 0.55);
    const lookZ = THREE.MathUtils.lerp(b[2], c[2], smoothT * 0.55);

    this.camera.position.set(camX, camY, camZ);
    this.camera.lookAt(lookX, 3.5, lookZ);

    this.updatePickupsVisualOnly(dt);
    for (const e of this.enemies) {
      if (e.type === 'drone' && e.rig.rotors) {
        for (const r of e.rig.rotors) r.rotation.y += dt * 32;
      }
    }
  }

  private updatePickupsVisualOnly(dt: number): void {
    for (const p of this.pickups) {
      if (p.collected) continue;
      const floater = p.mesh.getObjectByName('pickupFloat');
      if (floater) {
        floater.rotation.y += dt * 1.6;
        floater.position.y = 0.88 + Math.sin(this.simTime * 2.8 + p.spinSeed) * 0.12;
      }
    }
  }

  // =========================================================================
  // PLAYER MOVEMENT, JETPACK, GRAPPLING HOOK & COLLISIONS
  // =========================================================================
  private updatePlayer(dt: number): void {
    const keyTurnSpeed = 2.0;
    if (this.keys.has('ArrowLeft')) this.playerYaw += keyTurnSpeed * dt;
    if (this.keys.has('ArrowRight')) this.playerYaw -= keyTurnSpeed * dt;
    if (this.keys.has('ArrowUp')) {
      this.playerPitch = THREE.MathUtils.clamp(this.playerPitch + keyTurnSpeed * 0.7 * dt, -1.45, 1.45);
    }
    if (this.keys.has('ArrowDown')) {
      this.playerPitch = THREE.MathUtils.clamp(this.playerPitch - keyTurnSpeed * 0.7 * dt, -1.45, 1.45);
    }

    if (this.grappleCooldownTimer > 0) {
      const skillMult = this.progressService.hasSkill('tactical_grapple') ? 1.3 : 1.0;
      const rechargeMult = (this.killstreakController.isOverdriveActive() ? 2.0 : 1.0) * skillMult;
      this.grappleCooldownTimer = Math.max(0, this.grappleCooldownTimer - dt * rechargeMult);
    }

    const crouchHeld = this.keys.has('KeyC') || this.keys.has('ControlLeft');
    const sprintHeld =
      (this.keys.has('ShiftLeft') || this.keys.has('ShiftRight')) && !crouchHeld && !this.isAiming;
    if (sprintHeld && this.keys.has('KeyW') && this.weaponInspectActive) {
      this.cancelWeaponInspect(false);
    }

    const targetEye = crouchHeld ? 1.05 : 1.66;
    this.playerEyeHeight = THREE.MathUtils.damp(this.playerEyeHeight, targetEye, 12, dt);

    const forwardX = -Math.sin(this.playerYaw);
    const forwardZ = -Math.cos(this.playerYaw);
    const rightX = Math.cos(this.playerYaw);
    const rightZ = -Math.sin(this.playerYaw);

    let inputF = this.touchMoveF;
    let inputR = this.touchMoveR;
    if (this.keys.has('KeyW')) inputF += 1;
    if (this.keys.has('KeyS')) inputF -= 1;
    if (this.keys.has('KeyD')) inputR += 1;
    if (this.keys.has('KeyA')) inputR -= 1;

    if (this.grappleActive) {
      this.grappleTimer += dt;
      _v1.set(this.playerPos.x, this.playerPos.y + 1.1, this.playerPos.z);
      _v2.copy(this.grappleAnchor).sub(_v1);
      const dist = _v2.length();

      if (dist < 2.25 || this.grappleTimer > 2.3) {
        this.playerVel.y = Math.max(this.playerVel.y, 4.8);
        this.cancelGrapple(true);
      } else {
        _v2.divideScalar(dist);
        this.playerVel.copy(_v2).multiplyScalar(GRAPPLE_PULL_SPEED);
        this.playerVel.y += 2.6;
      }
    } else {
      const len = Math.hypot(inputF, inputR);
      let wishX = 0;
      let wishZ = 0;
      if (len > 0) {
        const nf = inputF / len;
        const nr = inputR / len;
        wishX = forwardX * nf + rightX * nr;
        wishZ = forwardZ * nf + rightZ * nr;
      }

      const baseSpeed = crouchHeld ? 4.8 : sprintHeld ? 12.0 : this.isAiming ? 5.6 : 8.6;
      const mobilitySkillMult = this.progressService.hasSkill('sprinter_rig') ? 1.18 : 1.0;
      const maxSpeed =
        baseSpeed * mobilitySkillMult * this.killstreakController.getMoveSpeedMultiplier();
      const accel = this.grounded ? 14.0 : 5.2;
      this.playerVel.x = THREE.MathUtils.damp(this.playerVel.x, wishX * maxSpeed, accel, dt);
      this.playerVel.z = THREE.MathUtils.damp(this.playerVel.z, wishZ * maxSpeed, accel, dt);

      if (
        this.jetpackUnlocked &&
        !this.grounded &&
        (this.keys.has('Space') || this.touchJumpHeld) &&
        (this.spaceReleasedInAir || this.jetpackActive) &&
        this.jetpackFuel > 0.01
      ) {
        this.jetpackActive = true;
        this.jetpackFuel = Math.max(0, this.jetpackFuel - dt * 0.42);
        this.playerVel.y = Math.min(9.0, this.playerVel.y + 34 * dt);
        audioEngine.setJetpackThrust(true);
      } else {
        if (this.jetpackActive) {
          this.jetpackActive = false;
          audioEngine.setJetpackThrust(false);
        }
        this.playerVel.y -= 23.0 * dt;
        if (this.jetpackUnlocked && this.grounded && this.jetpackFuel < 1.0) {
          const fuelSkillMult = this.progressService.hasSkill('sprinter_rig') ? 1.3 : 1.0;
          const fuelRecharge =
            (this.killstreakController.isOverdriveActive() ? 1.0 : 0.58) * fuelSkillMult;
          this.jetpackFuel = Math.min(1.0, this.jetpackFuel + dt * fuelRecharge);
        }
      }
    }

    const wasGrounded = this.grounded;
    const prevX = this.playerPos.x;
    const prevZ = this.playerPos.z;
    this.movePlayerWithCollisions(dt);

    if (this.grappleActive && this.grappleTimer > 0.35) {
      const moved = Math.hypot(this.playerPos.x - prevX, this.playerPos.z - prevZ);
      if (moved < 0.015 && Math.abs(this.playerVel.y) < 0.5) {
        this.cancelGrapple(true);
      }
    }

    if (!wasGrounded && this.grounded) {
      audioEngine.playLand();
      this.spaceReleasedInAir = false;
    }

    const horizSpeed = Math.hypot(this.playerVel.x, this.playerVel.z);
    if (this.grounded && horizSpeed > 1.2) {
      this.lastFootstepDist += horizSpeed * dt;
      const stride = sprintHeld ? 2.55 : 2.1;
      if (this.lastFootstepDist >= stride) {
        this.lastFootstepDist = 0;
        audioEngine.playFootstep(sprintHeld);
      }
      this.weaponBobTime += dt * (sprintHeld ? 12.2 : 8.5);
    } else {
      this.weaponBobTime += dt * 1.4;
    }

    this.camera.position.set(
      this.playerPos.x,
      this.playerPos.y + this.playerEyeHeight,
      this.playerPos.z,
    );
    this.camera.rotation.order = 'YXZ';
    this.camera.rotation.y = this.playerYaw;
    this.camera.rotation.x = this.playerPitch;
    this.camera.rotation.z = 0;

    const spec = this.getWeaponStats(this.activeWeapon);
    const targetFov = this.isAiming ? this.baseFov * spec.aimFovRatio : this.baseFov;
    if (Math.abs(this.camera.fov - targetFov) > 0.05) {
      this.camera.fov = THREE.MathUtils.damp(this.camera.fov, targetFov, 14, dt);
      this.camera.updateProjectionMatrix();
    }

    this.crosshairFireBloom = Math.max(0, this.crosshairFireBloom - dt * 3.1);
    const moveFactor = Math.min(1, horizSpeed / 9.2);
    const moveSpread = !this.grounded ? 0.55 : moveFactor * (sprintHeld ? 0.55 : crouchHeld ? 0.1 : 0.28);
    const targetSpread = (this.isAiming ? moveSpread * 0.25 : moveSpread) + this.crosshairFireBloom;
    this.crosshairSpread = THREE.MathUtils.damp(this.crosshairSpread, targetSpread, 15, dt);

    this.raycaster.setFromCamera(_ndcCenter, this.camera);
    this.raycaster.far = 145;
    const combatTargets: THREE.Object3D[] = [...this.enemyHitMeshes];
    if (!this.relayDestroyed) combatTargets.push(this.level.relayRig.hitMesh);
    const targetHits = this.raycaster.intersectObjects(combatTargets, false);
    if (targetHits.length > 0) {
      const wallHits = this.raycaster.intersectObjects(this.level.raycastMeshes, false);
      this.pointingAtEnemy =
        wallHits.length === 0 || targetHits[0].distance < wallHits[0].distance;
    } else {
      this.pointingAtEnemy = false;
    }

    this.updateGrappleTargetScan();
  }

  private getRampHeightAt(x: number, z: number): number | null {
    for (const r of this.level.ramps) {
      if (x >= r.minX - 0.35 && x <= r.maxX + 0.35 && z >= r.minZ - 0.35 && z <= r.maxZ + 0.35) {
        const coord = r.axis === 'z' ? z : x;
        const t = THREE.MathUtils.clamp(
          (coord - r.lowCoord) / (r.highCoord - r.lowCoord),
          0,
          1,
        );
        return THREE.MathUtils.lerp(r.yLow, r.yHigh, t);
      }
    }
    return null;
  }

  private movePlayerWithCollisions(dt: number): void {
    const radius = 0.45;
    const playerHeight = this.playerEyeHeight + 0.22;
    const stepAllowance = 0.58;

    this.playerPos.x += this.playerVel.x * dt;
    this.playerPos.x = THREE.MathUtils.clamp(
      this.playerPos.x,
      this.level.bounds.minX + radius,
      this.level.bounds.maxX - radius,
    );
    for (const box of this.level.colliders) {
      if (box.active === false) continue;
      if (this.playerPos.y + playerHeight <= box.minY || this.playerPos.y >= box.maxY - stepAllowance) {
        continue;
      }
      if (
        this.playerPos.x + radius > box.minX &&
        this.playerPos.x - radius < box.maxX &&
        this.playerPos.z + radius > box.minZ &&
        this.playerPos.z - radius < box.maxZ
      ) {
        if (this.playerVel.x > 0) this.playerPos.x = box.minX - radius;
        else if (this.playerVel.x < 0) this.playerPos.x = box.maxX + radius;
        this.playerVel.x = 0;
      }
    }

    this.playerPos.z += this.playerVel.z * dt;
    this.playerPos.z = THREE.MathUtils.clamp(
      this.playerPos.z,
      this.level.bounds.minZ + radius,
      this.level.bounds.maxZ - radius,
    );
    for (const box of this.level.colliders) {
      if (box.active === false) continue;
      if (this.playerPos.y + playerHeight <= box.minY || this.playerPos.y >= box.maxY - stepAllowance) {
        continue;
      }
      if (
        this.playerPos.x + radius > box.minX &&
        this.playerPos.x - radius < box.maxX &&
        this.playerPos.z + radius > box.minZ &&
        this.playerPos.z - radius < box.maxZ
      ) {
        if (this.playerVel.z > 0) this.playerPos.z = box.minZ - radius;
        else if (this.playerVel.z < 0) this.playerPos.z = box.maxZ + radius;
        this.playerVel.z = 0;
      }
    }

    this.playerPos.y += this.playerVel.y * dt;
    let supportY = -Infinity;

    for (const box of this.level.colliders) {
      if (box.active === false) continue;
      if (
        this.playerPos.x + radius > box.minX &&
        this.playerPos.x - radius < box.maxX &&
        this.playerPos.z + radius > box.minZ &&
        this.playerPos.z - radius < box.maxZ
      ) {
        if (box.maxY <= this.playerPos.y + stepAllowance && box.maxY > supportY) {
          supportY = box.maxY;
        }
        if (
          this.playerVel.y > 0 &&
          this.playerPos.y + playerHeight > box.minY &&
          this.playerPos.y < box.minY
        ) {
          this.playerPos.y = box.minY - playerHeight;
          this.playerVel.y = 0;
        }
      }
    }

    const rampY = this.getRampHeightAt(this.playerPos.x, this.playerPos.z);
    if (rampY !== null && rampY <= this.playerPos.y + 0.9 && rampY > supportY) {
      supportY = rampY;
    }

    if (this.playerPos.y <= supportY + 0.04 && this.playerVel.y <= 0 && !this.grappleActive) {
      this.playerPos.y = Math.max(0, supportY);
      this.playerVel.y = 0;
      this.grounded = true;
    } else if (this.playerPos.y < 0) {
      this.playerPos.y = 0;
      this.playerVel.y = 0;
      this.grounded = true;
    } else {
      this.grounded = false;
    }

    if (this.playerPos.y > 28) {
      this.playerPos.y = 28;
      this.playerVel.y = Math.min(0, this.playerVel.y);
    }
  }

  // =========================================================================
  // WEAPON RELOAD, VIEWMODEL & FIRING
  // =========================================================================
  private updateWeapons(dt: number): void {
    const weapon = this.weapons[this.activeWeapon];
    const spec = this.getWeaponStats(this.activeWeapon);

    if (weapon.isReloading) {
      const reloadSkillMult = this.progressService.hasSkill('sleight_of_hand') ? 1.25 : 1.0;
      weapon.reloadTimer -=
        dt * reloadSkillMult * this.killstreakController.getReloadSpeedMultiplier();
      if (weapon.reloadTimer <= 0) {
        const needed = spec.magSize - weapon.ammo;
        const load = Math.min(needed, weapon.reserveAmmo);
        weapon.ammo += load;
        weapon.reserveAmmo -= load;
        weapon.isReloading = false;
        weapon.reloadTimer = 0;
        audioEngine.playReloadComplete();
      }
    }

    const sniperScoped = this.isAiming && spec.hasScopeOverlay && !weapon.isReloading;
    this.weaponMount.visible = !sniperScoped;

    this.weaponRecoilOffset = THREE.MathUtils.damp(this.weaponRecoilOffset, 0, 14, dt);
    const reloadDip = weapon.isReloading
      ? Math.sin((1 - weapon.reloadTimer / spec.reloadTime) * Math.PI) * 0.24
      : 0;
    const bobAmp = this.isAiming ? 0.0025 : this.grounded ? 0.011 : 0.004;

    let targetX = this.isAiming ? 0.0 : 0.24 + Math.cos(this.weaponBobTime * 0.5) * bobAmp;
    let targetY =
      (this.isAiming ? -0.145 : -0.22) +
      Math.abs(Math.sin(this.weaponBobTime)) * bobAmp -
      reloadDip;
    let targetZ = (this.isAiming ? -0.34 : -0.44) + this.weaponRecoilOffset;
    let targetRotX = this.weaponRecoilOffset * 1.45 - reloadDip * 1.4;
    let targetRotY = 0;
    let targetRotZ = reloadDip * 0.9;

    if (this.weaponInspectActive) {
      this.weaponInspectTime += dt;
      const t = Math.min(1, this.weaponInspectTime / this.weaponInspectDuration);
      this.weaponInspectManualYaw = THREE.MathUtils.damp(this.weaponInspectManualYaw, 0, 2.2, dt);
      this.weaponInspectManualPitch = THREE.MathUtils.damp(this.weaponInspectManualPitch, 0, 2.2, dt);

      const breathe = Math.sin(this.simTime * 2.4) * 0.006;

      if (t < 0.24) {
        // Stage 1: Smooth profile lift — left receiver, rail & optic showcase
        const k = t / 0.24;
        const s = k * k * (3 - 2 * k);
        targetX = THREE.MathUtils.lerp(0.24, 0.055, s);
        targetY = THREE.MathUtils.lerp(-0.22, -0.095, s) + breathe;
        targetZ = THREE.MathUtils.lerp(-0.44, -0.33, s);
        targetRotX = THREE.MathUtils.lerp(0, 0.16, s) + this.weaponInspectManualPitch;
        targetRotY = THREE.MathUtils.lerp(0, 0.78, s) + this.weaponInspectManualYaw;
        targetRotZ = THREE.MathUtils.lerp(0, -0.44, s);
        this.resetInspectSubPart(weapon.rig);
      } else if (t < 0.6) {
        // Stage 2: Roll over to right-side action & mechanical feed/chamber check
        const k = (t - 0.24) / 0.36;
        const s = k * k * (3 - 2 * k);
        targetX = THREE.MathUtils.lerp(0.055, -0.025, s);
        targetY = THREE.MathUtils.lerp(-0.095, -0.08, s) + breathe;
        targetZ = THREE.MathUtils.lerp(-0.33, -0.31, s);
        targetRotX = THREE.MathUtils.lerp(0.16, 0.26, s) + this.weaponInspectManualPitch;
        targetRotY = THREE.MathUtils.lerp(0.78, -0.84, s) + this.weaponInspectManualYaw;
        targetRotZ = THREE.MathUtils.lerp(-0.44, 0.42, s);

        if (t >= 0.34 && !this.weaponInspectCheckPlayed) {
          this.weaponInspectCheckPlayed = true;
          audioEngine.playWeaponInspectCheck();
        }
        this.animateInspectSubPart(weapon.rig, THREE.MathUtils.clamp((t - 0.31) / 0.25, 0, 1));
      } else if (t < 0.84) {
        // Stage 3: Elevated three-quarter optic, barrel & muzzle showcase
        const k = (t - 0.6) / 0.24;
        const s = k * k * (3 - 2 * k);
        targetX = THREE.MathUtils.lerp(-0.025, 0.06, s);
        targetY = THREE.MathUtils.lerp(-0.08, -0.105, s) + breathe;
        targetZ = THREE.MathUtils.lerp(-0.31, -0.36, s);
        targetRotX = THREE.MathUtils.lerp(0.26, -0.19, s) + this.weaponInspectManualPitch;
        targetRotY = THREE.MathUtils.lerp(-0.84, 0.46, s) + this.weaponInspectManualYaw;
        targetRotZ = THREE.MathUtils.lerp(0.42, 0.16, s);
        this.resetInspectSubPart(weapon.rig);
      } else {
        // Stage 4: Smooth return to combat ready
        const k = (t - 0.84) / 0.16;
        const s = k * k * (3 - 2 * k);
        targetX = THREE.MathUtils.lerp(0.06, 0.24, s);
        targetY = THREE.MathUtils.lerp(-0.105, -0.22, s);
        targetZ = THREE.MathUtils.lerp(-0.36, -0.44, s);
        targetRotX = THREE.MathUtils.lerp(-0.19, 0, s);
        targetRotY = THREE.MathUtils.lerp(0.46, 0, s);
        targetRotZ = THREE.MathUtils.lerp(0.16, 0, s);
        this.resetInspectSubPart(weapon.rig);
      }

      if (t >= 1) {
        this.cancelWeaponInspect(true);
      }
    }

    const posLambda = this.weaponInspectActive ? 9.5 : 16;
    const rotLambda = this.weaponInspectActive ? 8.5 : 18;
    this.weaponMount.position.x = THREE.MathUtils.damp(this.weaponMount.position.x, targetX, posLambda, dt);
    this.weaponMount.position.y = THREE.MathUtils.damp(this.weaponMount.position.y, targetY, posLambda, dt);
    this.weaponMount.position.z = THREE.MathUtils.damp(this.weaponMount.position.z, targetZ, posLambda + 2, dt);
    this.weaponMount.rotation.x = THREE.MathUtils.damp(this.weaponMount.rotation.x, targetRotX, rotLambda, dt);
    this.weaponMount.rotation.y = THREE.MathUtils.damp(this.weaponMount.rotation.y, targetRotY, rotLambda, dt);
    this.weaponMount.rotation.z = THREE.MathUtils.damp(this.weaponMount.rotation.z, targetRotZ, rotLambda, dt);

    const wantsFire = spec.fireMode === 'auto' ? this.triggerHeld : this.triggerJustPressed;
    const effectiveFireDelay = spec.fireDelay / this.killstreakController.getFireRateMultiplier();
    const canFire = this.simTime - weapon.lastShotTime >= effectiveFireDelay && !weapon.isReloading;

    if (wantsFire && canFire) {
      this.cancelWeaponInspect(false);
      if (weapon.ammo > 0) {
        this.fireWeapon(weapon, spec);
        if (weapon.ammo === 0 && weapon.reserveAmmo > 0) {
          this.tryStartReload();
        }
      } else if (weapon.reserveAmmo > 0) {
        this.tryStartReload();
      } else if (this.triggerJustPressed) {
        audioEngine.playDryFire();
      }
    }

    this.triggerJustPressed = false;
  }

  private animateInspectSubPart(rig: WeaponRig, phase: number): void {
    if (!rig.inspectPart || !rig.inspectPartBasePos || !rig.inspectPartBaseRot) return;
    const wave = Math.sin(phase * Math.PI);
    rig.inspectPart.position.copy(rig.inspectPartBasePos);
    rig.inspectPart.rotation.copy(rig.inspectPartBaseRot);

    if (rig.inspectPartKind === 'mag') {
      rig.inspectPart.position.y -= wave * 0.058;
      rig.inspectPart.rotation.x += wave * 0.16;
    } else if (rig.inspectPartKind === 'slide') {
      rig.inspectPart.position.z += wave * 0.068;
    } else if (rig.inspectPartKind === 'pump') {
      rig.inspectPart.position.z += wave * 0.09;
    } else if (rig.inspectPartKind === 'bolt') {
      rig.inspectPart.rotation.z += wave * 0.82;
      rig.inspectPart.position.z += wave * 0.055;
    } else if (rig.inspectPartKind === 'drum') {
      const spin = phase * phase * (3 - 2 * phase);
      rig.inspectPart.rotation.z += spin * ((Math.PI * 2) / 3);
    }
  }

  private fireWeapon(weapon: WeaponRuntime, spec: ResolvedWeaponStats): void {
    weapon.ammo = Math.max(0, weapon.ammo - 1);
    weapon.lastShotTime = this.simTime;
    this.weaponRecoilOffset = Math.min(0.18, this.weaponRecoilOffset + spec.recoilForce * 0.42);
    this.crosshairFireBloom = Math.min(1.25, this.crosshairFireBloom + 0.28 + spec.recoilForce * 1.9);
    this.playerPitch = Math.min(
      Math.PI * 0.46,
      this.playerPitch + spec.recoilForce * (this.isAiming ? 0.03 : 0.052),
    );
    this.stats.shotsFired += 1;
    this.lastPlayerFireTime = this.simTime;

    this.muzzleLight.color.setHex(spec.hexColor);
    this.muzzleFlashTimer = spec.suppressed ? 0.025 : 0.055;
    this.muzzleFlashMat.color.setHex(spec.hexColor);
    if (!(this.isAiming && spec.hasScopeOverlay)) {
      this.muzzleFlashMesh.visible = true;
      this.muzzleFlashMesh.rotation.z = Math.random() * Math.PI * 2;
      const fScale = (0.8 + Math.random() * 0.45) * spec.muzzleFlashScale;
      this.muzzleFlashMesh.scale.set(0.75 * fScale, 0.75 * fScale, 2.2 * fScale);
    }
    audioEngine.playWeaponShot(spec.id, spec.suppressed);

    // Gunfire acoustic alert radius (dramatically reduced when Tactical Suppressor is equipped!)
    const hearSq = spec.alertRadius * spec.alertRadius;
    for (const enemy of this.enemies) {
      if (!enemy.alive || enemy.alerted) continue;
      if (enemy.position.distanceToSquared(this.playerPos) <= hearSq) {
        enemy.discovered = true;
        enemy.alerted = true;
        enemy.detectTime = this.simTime;
        enemy.rig.eyeMaterial.color.setHex(0xef4444);
        enemy.rig.eyeMaterial.emissive.setHex(0xef4444);
        enemy.rig.alertBadge.visible = true;
        enemy.state = enemy.type === 'turret' ? 'attack' : 'follow';
      }
    }

    if (this.isAiming && spec.hasScopeOverlay) {
      _v1.copy(this.camera.position);
      this.camera.getWorldDirection(_v4);
      _v1.addScaledVector(_v4, 0.45);
    } else {
      weapon.rig.muzzleTip.getWorldPosition(_v1);
    }

    this.raycaster.setFromCamera(_ndcCenter, this.camera);
    this.raycaster.far = 210;
    const targets: THREE.Object3D[] = [
      ...this.enemyHitMeshes,
      ...this.activeBarricadeHitMeshes,
      ...this.level.raycastMeshes,
    ];
    if (!this.relayDestroyed) targets.push(this.level.relayRig.hitMesh);
    const hits = this.raycaster.intersectObjects(targets, false);
    if (hits.length > 0) {
      _v2.copy(hits[0].point);
    } else {
      this.camera.getWorldDirection(_v3);
      _v2.copy(this.camera.position).addScaledVector(_v3, 150);
    }

    const baseDir = _v2.sub(_v1).normalize();
    const isGrenade = spec.id === 'm32';

    for (let i = 0; i < spec.bulletsPerShot; i++) {
      const dir = baseDir.clone();
      const spreadRad = THREE.MathUtils.degToRad(
        spec.spreadAngleDeg *
          (this.isAiming ? spec.adsSpreadMult : 1.0) *
          this.killstreakController.getSpreadMultiplier(),
      );
      if (spreadRad > 0) {
        dir.x += (Math.random() - 0.5) * spreadRad;
        dir.y += (Math.random() - 0.5) * spreadRad;
        dir.z += (Math.random() - 0.5) * spreadRad;
        dir.normalize();
      }
      if (isGrenade) {
        dir.y += 0.1;
        dir.normalize();
      }

      this.spawnProjectile({
        origin: _v1,
        direction: dir,
        speed: spec.projectileSpeed,
        gravity: spec.projectileGravity,
        damage: spec.damage,
        explosionRadius: spec.explosionRadius,
        fromPlayer: true,
        weaponId: spec.id,
        color: spec.tracerColor,
        isGrenade,
      });
    }
  }

  private spawnProjectile(opts: {
    origin: THREE.Vector3;
    direction: THREE.Vector3;
    speed: number;
    gravity: number;
    damage: number;
    explosionRadius: number;
    fromPlayer: boolean;
    fromSquad?: boolean;
    weaponId?: WeaponId;
    sourcePos?: THREE.Vector3;
    color: number;
    isGrenade: boolean;
  }): void {
    const mat = new THREE.MeshBasicMaterial({ color: opts.color });
    const mesh = new THREE.Mesh(opts.isGrenade ? this.grenadeGeom : this.boltGeom, mat);
    mesh.position.copy(opts.origin);
    if (!opts.isGrenade) {
      _quat.setFromUnitVectors(_up, opts.direction);
      mesh.quaternion.copy(_quat);
    }
    this.dynamicGroup.add(mesh);

    this.projectiles.push({
      mesh,
      position: opts.origin.clone(),
      velocity: opts.direction.clone().multiplyScalar(opts.speed),
      gravity: opts.gravity,
      fromPlayer: opts.fromPlayer,
      fromSquad: opts.fromSquad,
      weaponId: opts.weaponId,
      sourcePos: opts.sourcePos?.clone(),
      damage: opts.damage,
      explosionRadius: opts.explosionRadius,
      life: opts.isGrenade ? 4.2 : 2.8,
      color: opts.color,
      isGrenade: opts.isGrenade,
    });
  }

  // =========================================================================
  // PROJECTILE SIMULATION & HEADSHOTS
  // =========================================================================
  private updateProjectiles(dt: number): void {
    for (let i = this.projectiles.length - 1; i >= 0; i--) {
      const p = this.projectiles[i];
      p.life -= dt;
      if (p.life <= 0) {
        this.removeProjectile(i);
        continue;
      }

      if (p.gravity > 0) p.velocity.y -= p.gravity * dt;

      const speed = p.velocity.length();
      const stepDist = speed * dt;
      _rayDir.copy(p.velocity).divideScalar(Math.max(0.001, speed));
      this.raycaster.set(p.position, _rayDir);
      this.raycaster.far = stepDist + 0.3;

      const wallHits = this.raycaster.intersectObjects(this.level.raycastMeshes, false);
      let hitPoint: THREE.Vector3 | null = wallHits.length > 0 ? wallHits[0].point.clone() : null;
      let hitDist = wallHits.length > 0 ? wallHits[0].distance : Infinity;
      let directEnemyHit: EnemyRuntime | null = null;
      let hitBarricade: DestructibleBarricade | null = null;
      let hitRelay = false;
      let hitPlayer = false;

      if (this.activeBarricadeHitMeshes.length > 0) {
        const bHits = this.raycaster.intersectObjects(this.activeBarricadeHitMeshes, false);
        if (bHits.length > 0 && bHits[0].distance < hitDist) {
          hitDist = bHits[0].distance;
          hitPoint = bHits[0].point.clone();
          const bId = bHits[0].object.userData.barricadeId as string;
          hitBarricade = this.level.destructibles.find((b) => b.id === bId && !b.destroyed) ?? null;
        }
      }

      if (p.fromPlayer || p.fromSquad) {
        const eHits = this.raycaster.intersectObjects(this.enemyHitMeshes, false);
        if (eHits.length > 0 && eHits[0].distance < hitDist) {
          hitDist = eHits[0].distance;
          hitPoint = eHits[0].point.clone();
          const eId = eHits[0].object.userData.enemyId as string;
          directEnemyHit = this.enemies.find((e) => e.id === eId && e.alive) ?? null;
          hitBarricade = null;
        }
        if (!this.relayDestroyed) {
          const rHits = this.raycaster.intersectObject(this.level.relayRig.hitMesh, false);
          if (rHits.length > 0 && rHits[0].distance < hitDist) {
            hitDist = rHits[0].distance;
            hitPoint = rHits[0].point.clone();
            directEnemyHit = null;
            hitBarricade = null;
            hitRelay = true;
          }
        }
      } else {
        _v1.set(this.playerPos.x, this.playerPos.y + this.playerEyeHeight * 0.65, this.playerPos.z);
        const distToPlayer = _v1.distanceTo(p.position);
        if (distToPlayer < 0.92 && distToPlayer < hitDist) {
          hitPlayer = true;
          hitBarricade = null;
          hitPoint = p.position.clone();
        }
      }

      if (hitPoint) {
        if (p.explosionRadius > 0) {
          this.triggerExplosion(hitPoint, p.explosionRadius, p.damage, p.color, p.weaponId);
        } else {
          this.spawnImpactSparks(
            hitPoint,
            hitBarricade ? 0xb47b43 : p.color,
            directEnemyHit || hitRelay || hitBarricade ? 7 : 4,
          );
          if (directEnemyHit) {
            const isHuman =
              directEnemyHit.type === 'mercenary' ||
              directEnemyHit.type === 'elite_sniper' ||
              directEnemyHit.type === 'shield_guard';
            const headThresh = directEnemyHit.type === 'shield_guard' ? 1.58 : 1.48;
            const isHeadshot =
              p.fromPlayer && isHuman && hitPoint.y >= directEnemyHit.position.y + headThresh;
            const finalDmg = isHeadshot ? p.damage * 1.85 : p.damage;
            const blocked = this.damageEnemy(directEnemyHit, finalDmg, p.weaponId, isHeadshot, {
              bypassShield: false,
              hitOrigin: p.fromPlayer ? this.playerPos : p.position,
              impactPoint: hitPoint,
              fromPlayer: p.fromPlayer,
            });
            if (p.fromPlayer) {
              this.stats.shotsHit += 1;
              if (!blocked) {
                this.hitMarkerAlpha = 1.0;
                this.hitMarkerHeadshot = isHeadshot;
                audioEngine.playHitMarker(isHeadshot);
              }
            }
          } else if (hitRelay) {
            this.damageRelay(p.damage, p.weaponId);
            if (p.fromPlayer) {
              this.stats.shotsHit += 1;
              this.hitMarkerAlpha = 1.0;
              this.hitMarkerHeadshot = false;
              audioEngine.playHitMarker(false);
            }
          } else if (hitBarricade) {
            this.damageBarricade(
              hitBarricade,
              p.fromPlayer ? p.damage : p.damage * 0.45,
              p.fromPlayer,
            );
          } else if (hitPlayer) {
            this.damagePlayer(p.damage, p.sourcePos ?? p.position);
          }
        }
        this.removeProjectile(i);
        continue;
      }

      p.position.addScaledVector(p.velocity, dt);
      p.mesh.position.copy(p.position);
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
    weaponId?: WeaponId | TacticalGearId,
  ): void {
    audioEngine.playExplosion(center.distanceTo(this.playerPos));
    this.spawnImpactSparks(center, color, 20);
    this.spawnShockwave(center, radius, color);

    let hitAny = false;
    for (const enemy of this.enemies) {
      if (!enemy.alive) continue;
      _v1.copy(enemy.position);
      _v1.y += enemy.type === 'drone' ? 3.2 : 1.15;
      const d = center.distanceTo(_v1);
      if (d <= radius) {
        const falloff = 1 - (d / radius) * 0.52;
        if (enemy.type === 'shield_guard') {
          enemy.shieldStaggerTimer = Math.max(enemy.shieldStaggerTimer, 2.8);
        }
        this.damageEnemy(enemy, maxDamage * falloff, weaponId, false, { bypassShield: true });
        hitAny = true;
      }
    }

    if (!this.relayDestroyed) {
      _v1.copy(this.level.relayPosition);
      _v1.y += 2.2;
      const rd = center.distanceTo(_v1);
      if (rd <= radius + 1.6) {
        this.damageRelay(maxDamage * 0.9, weaponId);
        hitAny = true;
      }
    }

    for (const b of this.level.destructibles) {
      if (b.destroyed) continue;
      const bd = center.distanceTo(b.position);
      if (bd <= radius + 1.8) {
        this.damageBarricade(b, maxDamage * 1.45, true);
        hitAny = true;
      }
    }

    if (hitAny) {
      this.stats.shotsHit += 1;
      this.hitMarkerAlpha = 1.0;
      this.hitMarkerHeadshot = false;
      audioEngine.playHitMarker(false);
    }
  }

  private damageBarricade(
    barricade: DestructibleBarricade,
    amount: number,
    fromPlayer: boolean,
  ): void {
    if (barricade.destroyed) return;
    barricade.health = Math.max(0, barricade.health - amount);
    barricade.hitFlashTimer = 0.09;

    const hpRatio = barricade.health / barricade.maxHealth;
    const shade = 0.55 + hpRatio * 0.45;
    barricade.material.color.setRGB(shade, shade, shade);

    if (fromPlayer) {
      this.hitMarkerAlpha = Math.max(this.hitMarkerAlpha, 0.72);
      this.hitMarkerHeadshot = false;
      audioEngine.playHitMarker(false);
    }

    if (barricade.health <= 0) {
      barricade.destroyed = true;
      barricade.group.visible = false;
      barricade.collider.active = false;
      const idx = this.activeBarricadeHitMeshes.indexOf(barricade.hitMesh);
      if (idx >= 0) this.activeBarricadeHitMeshes.splice(idx, 1);

      this.spawnImpactSparks(barricade.position, 0xb47b43, 18);
      this.spawnImpactSparks(barricade.position, 0xf59e0b, 6);
      audioEngine.playWoodShatter(barricade.position.distanceTo(this.playerPos));
      if (fromPlayer) {
        this.addToast('Barricade Breached', 'Timber cover shattered', 'amber');
      }
    }
  }

  private spawnShockwave(center: THREE.Vector3, maxScale: number, color: number): void {
    const mat = new THREE.MeshBasicMaterial({
      color,
      transparent: true,
      opacity: 0.82,
      side: THREE.DoubleSide,
      depthWrite: false,
    });
    const mesh = new THREE.Mesh(this.shockwaveGeom, mat);
    mesh.position.copy(center);
    mesh.position.y += 0.15;
    mesh.rotation.x = -Math.PI / 2;
    this.dynamicGroup.add(mesh);
    this.shockwaves.push({ mesh, life: 0.38, maxLife: 0.38, maxScale: maxScale * 1.28 });
  }

  private spawnImpactSparks(origin: THREE.Vector3, color: number, count: number): void {
    for (let i = 0; i < count; i++) {
      const mat = new THREE.MeshBasicMaterial({ color });
      const mesh = new THREE.Mesh(this.sparkGeom, mat);
      mesh.position.copy(origin);
      this.dynamicGroup.add(mesh);

      const speed = 3.2 + Math.random() * 7.8;
      const theta = Math.random() * Math.PI * 2;
      const phi = (Math.random() - 0.2) * Math.PI * 0.7;
      const vel = new THREE.Vector3(
        Math.cos(theta) * Math.cos(phi) * speed,
        Math.abs(Math.sin(phi)) * speed + 2.2,
        Math.sin(theta) * Math.cos(phi) * speed,
      );
      const maxLife = 0.26 + Math.random() * 0.32;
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
      pt.mesh.scale.setScalar(Math.max(0.05, pt.life / pt.maxLife));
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
  // MISSION 01 STORY OBJECTIVES & CHECKPOINTS
  // =========================================================================
  private damageRelay(amount: number, weaponId?: WeaponId | TacticalGearId): void {
    if (this.relayDestroyed) return;
    this.relayHealth = Math.max(0, this.relayHealth - amount);
    this.relayHitFlashTimer = 0.12;

    if (this.relayHealth <= 0) {
      this.relayDestroyed = true;
      this.level.relayRig.root.visible = false;
      const blastCenter = this.level.relayPosition.clone().add(new THREE.Vector3(0, 2.4, 0));
      this.spawnImpactSparks(blastCenter, 0xf97316, 36);
      this.spawnShockwave(this.level.relayPosition, 7.2, 0xf97316);
      audioEngine.playExplosion(blastCenter.distanceTo(this.playerPos));
      audioEngine.playObjectiveComplete();

      const usedWeapon = weaponId ?? this.activeWeapon;
      const usedName =
        usedWeapon in WEAPON_SPECS
          ? WEAPON_SPECS[usedWeapon as WeaponId].name
          : TACTICAL_GEAR_SPECS[usedWeapon as TacticalGearId].name;
      this.combatFeed.unshift({
        id: this.nextFeedId++,
        enemyType: 'objective',
        enemyLabel: this.level.enemyNames.relay,
        weaponId: usedWeapon,
        weaponName: usedName,
        comboCount: 1,
        timeSec: this.stats.elapsedSeconds,
      });

      this.checkpointIndex = Math.max(this.checkpointIndex, 2);
      this.addToast('Objective Complete', this.level.radioLines.relayToastSub, 'emerald');
      this.triggerRadio('OVERLORD', this.level.radioLines.relayDestroyed);
      this.checkMissionObjectivesImmediate();
      this.persistCurrentCheckpoint();
    }
  }

  private checkMissionObjectivesImmediate(): void {
    if (!this.checkpointCleared) {
      const s1Alive = this.enemies.some((e) => e.alive && e.sector === 1);
      if (!s1Alive) {
        this.checkpointCleared = true;
        this.checkpointIndex = Math.max(this.checkpointIndex, 1);
        this.awardCombatProgress(100, 150);
        audioEngine.playObjectiveComplete();
        this.addToast('Checkpoint 1 Saved', `${this.level.radioLines.checkpointToastSub} · +100 Coins · +150 XP`, 'emerald');
        this.triggerRadio('OVERLORD', this.level.radioLines.checkpointCleared);
        this.persistCurrentCheckpoint();
      }
    }

    if (!this.depotCleared) {
      const s3Alive = this.enemies.some((e) => e.alive && e.sector === 3);
      if (!s3Alive) {
        this.depotCleared = true;
        this.awardCombatProgress(100, 150);
        audioEngine.playObjectiveComplete();
        this.persistCurrentCheckpoint();
        if (this.checkpointCleared && this.relayDestroyed) {
          this.activateExtractionZone();
        } else {
          this.addToast(
            this.level.radioLines.depotClearedToastTitle,
            this.level.radioLines.depotNeedRelaySub,
            'sky',
          );
        }
      }
    }

    if (this.checkpointCleared && this.relayDestroyed && this.depotCleared && !this.level.extractionRig.root.visible) {
      this.activateExtractionZone();
    }

    let completed = 0;
    if (this.checkpointCleared) completed++;
    if (this.relayDestroyed) completed++;
    if (this.depotCleared) completed++;
    if (this.extracted) completed++;
    this.stats.objectivesCompleted = completed;
  }

  private activateExtractionZone(): void {
    this.level.extractionRig.root.visible = true;
    this.level.extractionRig.light.intensity = 3.8;
    this.addToast('Extraction LZ Active', this.level.radioLines.extractToastSub, 'emerald');
    this.triggerRadio('OVERLORD', this.level.radioLines.extractActive);
  }

  private updateMissionObjectives(_dt: number): void {
    this.checkMissionObjectivesImmediate();

    if (this.checkpointCleared && this.relayDestroyed && this.depotCleared && !this.extracted) {
      const distToLz = Math.hypot(
        this.playerPos.x - this.level.extractionPosition.x,
        this.playerPos.z - this.level.extractionPosition.z,
      );
      if (distToLz <= this.level.extractionRadius && this.playerPos.y < 3.5) {
        this.extracted = true;
        this.stats.objectivesCompleted = 4;
        this.triggerVictory();
      }
    }
  }

  private getCurrentSectorName(): string {
    return this.level.getSectorName(this.playerPos);
  }

  private getCurrentCalloutName(): string | undefined {
    const callouts = this.level.minimapLayout.callouts;
    if (!callouts || callouts.length === 0) return undefined;
    const px = this.playerPos.x;
    const pz = this.playerPos.z;
    for (const zone of callouts) {
      if (px >= zone.minX && px <= zone.maxX && pz >= zone.minZ && pz <= zone.maxZ) {
        return zone.name;
      }
    }
    return undefined;
  }

  private updateTdmMatch(dt: number): void {
    if (this.phase !== 'playing') return;

    if (this.tdmSpawnProtectionTimer > 0) {
      this.tdmSpawnProtectionTimer = Math.max(0, this.tdmSpawnProtectionTimer - dt);
    }

    if (this.tdmPlayerRespawnTimer > 0) {
      this.tdmPlayerRespawnTimer = Math.max(0, this.tdmPlayerRespawnTimer - dt);
      if (this.tdmPlayerRespawnTimer <= 0) {
        this.respawnPlayerForTdm();
      }
    }

    this.tdmRemainingSec = Math.max(0, this.tdmRemainingSec - dt);
    if (this.tdmRemainingSec <= 0) {
      const winner =
        this.tdmAlphaScore > this.tdmBravoScore
          ? 'alpha'
          : this.tdmBravoScore > this.tdmAlphaScore
            ? 'bravo'
            : 'draw';
      this.triggerTdmEnd(winner);
      return;
    }

    // Process scheduled Bravo bot respawns at safe distances away from the player
    const diffCfg = this.getTdmDifficultyConfig();
    const aliveBots = this.enemies.filter((e) => e.alive).length;
    for (let i = this.tdmRespawnQueue.length - 1; i >= 0; i--) {
      if (this.simTime < this.tdmRespawnQueue[i].respawnAt) continue;
      this.tdmRespawnQueue.splice(i, 1);
      if (aliveBots >= diffCfg.maxActiveBots) continue;

      const mobileDefs = this.level.enemySpawns.filter((d) => d.type !== 'turret');
      const pool = mobileDefs.length > 0 ? mobileDefs : this.level.enemySpawns;
      const farSpawns = pool.filter(
        (d) => Math.hypot(d.position.x - this.playerPos.x, d.position.z - this.playerPos.z) >= 24,
      );
      const candidates = farSpawns.length > 0 ? farSpawns : pool;
      const picked = candidates[Math.floor(Math.random() * candidates.length)];
      if (picked) {
        this.spawnSingleEnemyFromDef(picked, `tdm-bot-${++this.tdmBotSpawnCounter}`, diffCfg.hpMult, true);
      }
    }

    // Periodic Bravo vs Alpha allied bot skirmish exchange so both teams actively compete
    this.tdmBotSkirmishTimer -= dt;
    if (this.tdmBotSkirmishTimer <= 0) {
      this.tdmBotSkirmishTimer =
        diffCfg.bravoSkirmishMinSec +
        Math.random() * (diffCfg.bravoSkirmishMaxSec - diffCfg.bravoSkirmishMinSec);
      const activeHostiles = this.enemies.filter((e) => e.alive);
      if (activeHostiles.length > 0 && this.squadMembers.length > 0) {
        const fallenAlly = this.squadMembers[Math.floor(Math.random() * this.squadMembers.length)];
        this.tdmBravoScore += 1;
        this.addToast(
          `Bravo Eliminated ${fallenAlly.callsign}`,
          `Score: Alpha ${this.tdmAlphaScore} · Bravo ${this.tdmBravoScore}`,
          'rose',
        );
        if (this.tdmBravoScore >= this.tdmScoreLimit) {
          this.triggerTdmEnd('bravo');
        }
      }
    }
  }

  private respawnPlayerForTdm(): void {
    let bestSpawn = this.level.checkpoints[0];
    let bestMinDist = -1;
    for (const cp of this.level.checkpoints) {
      let minEnemyDist = 999;
      for (const e of this.enemies) {
        if (!e.alive) continue;
        const d = Math.hypot(e.position.x - cp.spawnPos.x, e.position.z - cp.spawnPos.z);
        if (d < minEnemyDist) minEnemyDist = d;
      }
      if (minEnemyDist > bestMinDist) {
        bestMinDist = minEnemyDist;
        bestSpawn = cp;
      }
    }

    this.playerPos.copy(bestSpawn.spawnPos);
    this.playerVel.set(0, 0, 0);
    this.playerYaw = bestSpawn.spawnYaw;
    this.playerPitch = -0.02;
    this.grounded = true;
    this.health = this.maxHealth;
    this.damageFlashAlpha = 0;
    this.flashGlareAlpha = 0;
    this.damageIndicators = [];
    this.jetpackFuel = 1.0;
    this.jetpackActive = false;
    this.cancelGrapple(false);

    const activeSpec = this.getWeaponStats(this.activeWeapon);
    const activeWep = this.weapons[this.activeWeapon];
    activeWep.ammo = activeSpec.magSize;
    activeWep.isReloading = false;
    activeWep.reloadTimer = 0;

    this.tdmSpawnProtectionTimer = 2.4;
    this.weaponMount.visible = true;
    this.addToast('Respawned', 'Alpha spawn protection active for 2.4s', 'sky');
    this.pushHudSnapshot();
  }

  private triggerTdmEnd(winner: 'alpha' | 'bravo' | 'draw'): void {
    this.tdmWinner = winner;
    this.awardCombatProgress(winner === 'alpha' ? 200 : 75, winner === 'alpha' ? 250 : 100);
    this.phase = winner === 'bravo' ? 'lost' : 'won';
    this.triggerHeld = false;
    this.isAiming = false;
    this.weaponMount.visible = false;
    this.cancelGrapple(false);
    audioEngine.stopAllLoops();
    if (winner === 'alpha') {
      audioEngine.playVictory();
    }
    if (document.pointerLockElement === this.renderer.domElement) {
      document.exitPointerLock();
    }
    this.pushHudSnapshot();
  }

  private getActiveObjectiveWaypoint(): { pos: THREE.Vector3; label: string } | null {
    if (this.gameMode === 'tdm') return null;
    const fb = this.level.waypointFallback;
    if (!this.checkpointCleared) {
      const target = this.enemies.find((e) => e.alive && e.sector === 1);
      return { pos: target ? target.position : fb.s1, label: fb.s1Label };
    }
    if (!this.relayDestroyed) {
      return { pos: this.level.relayPosition, label: fb.relayLabel };
    }
    if (!this.depotCleared) {
      const target = this.enemies.find((e) => e.alive && e.sector === 3);
      return { pos: target ? target.position : fb.s3, label: fb.s3Label };
    }
    return { pos: this.level.extractionPosition, label: fb.extractLabel };
  }

  // =========================================================================
  // TACTICAL PING LIFECYCLE & FRIENDLY AI SQUAD SIMULATION
  // =========================================================================
  private updateTacticalPings(dt: number): void {
    for (let i = this.tacticalPings.length - 1; i >= 0; i--) {
      const ping = this.tacticalPings[i];
      if (this.simTime >= ping.expiresAt) {
        this.removeTacticalPing(i);
        continue;
      }

      if (ping.enemyId) {
        const enemy = this.enemies.find((e) => e.id === ping.enemyId && e.alive);
        if (!enemy) {
          this.removeTacticalPing(i);
          continue;
        }
        ping.position.copy(enemy.position);
        if (enemy.type === 'drone') {
          ping.position.y = enemy.position.y + enemy.rig.bodyGroup.position.y - 0.8;
        }
      } else if (ping.pickupId) {
        const pickup = this.pickups.find((p) => p.id === ping.pickupId && !p.collected);
        if (!pickup) {
          this.removeTacticalPing(i);
          continue;
        }
      } else if (ping.objectiveKey === 'relay' && this.relayDestroyed) {
        this.removeTacticalPing(i);
        continue;
      }

      ping.beacon.root.position.copy(ping.position);
      ping.beacon.diamondMesh.rotation.y += dt * 2.6;
      ping.beacon.diamondMesh.position.y = 1.2 + Math.sin(this.simTime * 4.5 + ping.id) * 0.16;
      const ringPulse = 0.85 + Math.sin(this.simTime * 5.2 + ping.id) * 0.22;
      ping.beacon.ringMesh.scale.setScalar(ringPulse);
    }
  }

  private updateSquadMembers(dt: number): void {
    if (this.squadMembers.length === 0) return;

    const latestPing =
      this.tacticalPings.length > 0 ? this.tacticalPings[this.tacticalPings.length - 1] : null;
    const forwardX = -Math.sin(this.playerYaw);
    const forwardZ = -Math.cos(this.playerYaw);
    const rightX = Math.cos(this.playerYaw);
    const rightZ = -Math.sin(this.playerYaw);

    for (let idx = 0; idx < this.squadMembers.length; idx++) {
      const ally = this.squadMembers[idx];
      ally.rig.markerDiamond.rotation.y += dt * 2.2;

      // Determine desired anchor point and priority combat target
      let goalX = this.playerPos.x + rightX * ally.formationSide - forwardX * ally.formationBack;
      let goalZ = this.playerPos.z + rightZ * ally.formationSide - forwardZ * ally.formationBack;
      let focusEnemy: EnemyRuntime | null = null;
      let focusRelay = false;
      ally.orderText = 'Formation';

      if (latestPing) {
        if (latestPing.kind === 'enemy' && latestPing.enemyId) {
          const marked = this.enemies.find((e) => e.id === latestPing.enemyId && e.alive) ?? null;
          if (marked) {
            focusEnemy = marked;
            ally.orderText = 'Focus Marked Hostile';
            // Advance toward a flanking firing position ~14m away from the marked hostile
            const dxE = ally.position.x - marked.position.x;
            const dzE = ally.position.z - marked.position.z;
            const distE = Math.max(0.1, Math.hypot(dxE, dzE));
            if (distE > 17) {
              const flankOffset = idx === 0 ? -3.0 : 3.0;
              goalX = marked.position.x + (dxE / distE) * 14 + (-dzE / distE) * flankOffset;
              goalZ = marked.position.z + (dzE / distE) * 14 + (dxE / distE) * flankOffset;
            } else {
              goalX = ally.position.x;
              goalZ = ally.position.z;
            }
          }
        } else if (latestPing.kind === 'location') {
          const spread = idx === 0 ? -2.2 : 2.2;
          goalX = latestPing.position.x + rightX * spread;
          goalZ = latestPing.position.z + rightZ * spread;
          ally.orderText = 'Holding Ping';
        } else if (latestPing.kind === 'objective') {
          const spread = idx === 0 ? -3.2 : 3.2;
          goalX = latestPing.position.x + spread;
          goalZ = latestPing.position.z + 5.5;
          ally.orderText =
            latestPing.objectiveKey === 'relay' ? 'Assaulting Relay' : 'Rallying to LZ';
          if (latestPing.objectiveKey === 'relay' && !this.relayDestroyed) {
            focusRelay = true;
          }
        } else if (latestPing.kind === 'loot') {
          if (idx === 1) {
            goalX = latestPing.position.x + 2.4;
            goalZ = latestPing.position.z + 2.0;
            ally.orderText = 'Covering Supply';
          } else {
            ally.orderText = 'Escort';
          }
        }
      }

      // Smart leash if squadmate gets far behind player during grapple/jetpack traversal
      const distToPlayer = Math.hypot(
        ally.position.x - this.playerPos.x,
        ally.position.z - this.playerPos.z,
      );
      if (!latestPing && distToPlayer > 44) {
        const snapX = this.playerPos.x + rightX * ally.formationSide - forwardX * 4.5;
        const snapZ = this.playerPos.z + rightZ * ally.formationSide - forwardZ * 4.5;
        if (this.canGroundEnemyStandAt(snapX, Math.max(0, this.playerPos.y), snapZ)) {
          ally.position.set(snapX, Math.max(0, this.playerPos.y), snapZ);
        }
      }

      // Acquire nearest visible enemy if no marked target
      if (!focusEnemy) {
        let bestDist = 36;
        for (const e of this.enemies) {
          if (!e.alive) continue;
          const d = Math.hypot(e.position.x - ally.position.x, e.position.z - ally.position.z);
          if (d < bestDist && (e.alerted || e.discovered || d < 22)) {
            _v1.set(ally.position.x, ally.position.y + 1.55, ally.position.z);
            _v2.set(e.position.x, e.position.y + (e.type === 'drone' ? 3.2 : 1.35), e.position.z);
            if (this.hasLineOfSight(_v1, _v2)) {
              bestDist = d;
              focusEnemy = e;
            }
          }
        }
      }

      // Move smoothly toward goal point
      const dx = goalX - ally.position.x;
      const dz = goalZ - ally.position.z;
      const goalDist = Math.hypot(dx, dz);
      let moveSpeed = 0;
      if (goalDist > 1.35) {
        const desiredSpeed = goalDist > 12 ? 7.6 : 5.2;
        const stepX = (dx / goalDist) * desiredSpeed * dt;
        const stepZ = (dz / goalDist) * desiredSpeed * dt;
        if (this.canGroundEnemyStandAt(ally.position.x + stepX, ally.position.y, ally.position.z + stepZ)) {
          ally.position.x += stepX;
          ally.position.z += stepZ;
          moveSpeed = desiredSpeed;
        } else if (this.canGroundEnemyStandAt(ally.position.x + stepX, ally.position.y, ally.position.z)) {
          ally.position.x += stepX;
          moveSpeed = desiredSpeed * 0.7;
        } else if (this.canGroundEnemyStandAt(ally.position.x, ally.position.y, ally.position.z + stepZ)) {
          ally.position.z += stepZ;
          moveSpeed = desiredSpeed * 0.7;
        }
      }

      // Facing & Supportive Combat Fire
      if (focusEnemy) {
        if (ally.orderText === 'Formation') ally.orderText = 'Engaging Hostile';
        const tx = focusEnemy.position.x - ally.position.x;
        const tz = focusEnemy.position.z - ally.position.z;
        ally.yaw = this.lerpAngle(ally.yaw, Math.atan2(tx, tz), dt * 8.5);

        const eyePos = _v1.set(ally.position.x, ally.position.y + 1.5, ally.position.z);
        const enemyAim = _v2.set(
          focusEnemy.position.x,
          focusEnemy.position.y + (focusEnemy.type === 'drone' ? 3.2 : 1.25),
          focusEnemy.position.z,
        );
        const baseCooldown = latestPing?.enemyId === focusEnemy.id ? 0.62 : 1.05;
        const fireCooldown = this.killstreakController.isOverdriveActive()
          ? baseCooldown / 1.6
          : baseCooldown;
        if (
          eyePos.distanceTo(enemyAim) < 42 &&
          this.simTime - ally.lastFireTime >= fireCooldown &&
          this.hasLineOfSight(eyePos, enemyAim)
        ) {
          ally.lastFireTime = this.simTime;
          const dir = _v3.copy(enemyAim).sub(eyePos).normalize();
          dir.x += (Math.random() - 0.5) * 0.045;
          dir.y += (Math.random() - 0.5) * 0.035;
          dir.z += (Math.random() - 0.5) * 0.045;
          dir.normalize();

          const muzzle = eyePos.clone().addScaledVector(dir, 0.85);
          this.spawnProjectile({
            origin: muzzle,
            direction: dir,
            speed: 118,
            gravity: 0,
            damage: latestPing?.enemyId === focusEnemy.id ? 14 : 9,
            explosionRadius: 0,
            fromPlayer: false,
            fromSquad: true,
            weaponId: 'm4a1',
            color: ally.accentHex,
            isGrenade: false,
          });
          this.skyboxManager.triggerWorldMuzzleFlash(muzzle, ally.accentHex, this.camera.position);
          audioEngine.playEnemyShot(muzzle.distanceTo(this.playerPos), 'mercenary');
        }
      } else if (focusRelay && !this.relayDestroyed) {
        const tx = this.level.relayPosition.x - ally.position.x;
        const tz = this.level.relayPosition.z - ally.position.z;
        ally.yaw = this.lerpAngle(ally.yaw, Math.atan2(tx, tz), dt * 7.5);
        const eyePos = _v1.set(ally.position.x, ally.position.y + 1.5, ally.position.z);
        const relayAim = _v2.copy(this.level.relayPosition).add(new THREE.Vector3(0, 2.3, 0));
        if (
          eyePos.distanceTo(relayAim) < 44 &&
          this.simTime - ally.lastFireTime >= 0.72 &&
          this.hasLineOfSight(eyePos, relayAim)
        ) {
          ally.lastFireTime = this.simTime;
          const dir = _v3.copy(relayAim).sub(eyePos).normalize();
          const muzzle = eyePos.clone().addScaledVector(dir, 0.85);
          this.spawnProjectile({
            origin: muzzle,
            direction: dir,
            speed: 118,
            gravity: 0,
            damage: 14,
            explosionRadius: 0,
            fromPlayer: false,
            fromSquad: true,
            weaponId: 'm4a1',
            color: ally.accentHex,
            isGrenade: false,
          });
          this.skyboxManager.triggerWorldMuzzleFlash(muzzle, ally.accentHex, this.camera.position);
        }
      } else if (moveSpeed > 0.35) {
        ally.yaw = this.lerpAngle(ally.yaw, Math.atan2(dx, dz), dt * 7.0);
      } else {
        ally.yaw = this.lerpAngle(ally.yaw, this.playerYaw + Math.PI, dt * 3.0);
      }

      if (moveSpeed > 0.35) {
        ally.walkCycle += dt * moveSpeed * 2.4;
        const swing = Math.sin(ally.walkCycle) * 0.54;
        ally.rig.leftLeg.rotation.x = swing;
        ally.rig.rightLeg.rotation.x = -swing;
        ally.rig.bodyGroup.position.y = Math.abs(Math.cos(ally.walkCycle)) * 0.04;
      } else {
        ally.rig.leftLeg.rotation.x = THREE.MathUtils.damp(ally.rig.leftLeg.rotation.x, 0, 10, dt);
        ally.rig.rightLeg.rotation.x = THREE.MathUtils.damp(ally.rig.rightLeg.rotation.x, 0, 10, dt);
        ally.rig.bodyGroup.position.y = THREE.MathUtils.damp(ally.rig.bodyGroup.position.y, 0, 10, dt);
      }

      ally.rig.root.position.copy(ally.position);
      ally.rig.root.rotation.y = ally.yaw;
    }
  }

  // =========================================================================
  // ENEMY AI (Urban Mercenary Human Operators, Quad-Rotor Combat Drones, Turrets)
  // =========================================================================
  private hasLineOfSight(from: THREE.Vector3, to: THREE.Vector3, checkSmoke = false): boolean {
    if (checkSmoke && this.isSegmentBlockedBySmoke(from, to)) return false;
    _rayDir.copy(to).sub(from);
    const dist = _rayDir.length();
    if (dist < 0.1) return true;
    _rayDir.divideScalar(dist);
    this.raycaster.set(from, _rayDir);
    this.raycaster.far = dist - 0.3;
    return this.raycaster.intersectObjects(this.level.raycastMeshes, false).length === 0;
  }

  private alertNearbyEnemies(origin: THREE.Vector3, sourceId: string): void {
    const radius = this.level.enemyConfig.squadAlertRadius;
    const radiusSq = radius * radius;
    for (const ally of this.enemies) {
      if (!ally.alive || ally.alerted || ally.id === sourceId) continue;
      if (ally.position.distanceToSquared(origin) <= radiusSq) {
        ally.discovered = true;
        ally.alerted = true;
        ally.detectTime = this.simTime;
        ally.rig.eyeMaterial.color.setHex(0xef4444);
        ally.rig.eyeMaterial.emissive.setHex(0xef4444);
        ally.rig.alertBadge.visible = true;
        ally.state = ally.type === 'turret' ? 'attack' : 'follow';
      }
    }
  }

  private updateEnemies(dt: number): void {
    const cfg = this.level.enemyConfig;
    const visProfile = this.currentVisibilityProfile;
    const playerTarget = _v3.set(
      this.playerPos.x,
      this.playerPos.y + this.playerEyeHeight * 0.75,
      this.playerPos.z,
    );

    for (const enemy of this.enemies) {
      if (!enemy.alive) continue;

      if (enemy.hitFlashTimer > 0) {
        enemy.hitFlashTimer -= dt;
        const flashIntensity = enemy.hitFlashTimer > 0 ? 1.35 : 0;
        for (const m of enemy.rig.flashMaterials) {
          m.emissive.setHex(flashIntensity > 0 ? 0xff4422 : 0x000000);
          m.emissiveIntensity = flashIntensity;
        }
      }

      if (enemy.shieldStaggerTimer > 0) {
        enemy.shieldStaggerTimer = Math.max(0, enemy.shieldStaggerTimer - dt);
      }

      if (enemy.empDisabledTimer > 0) {
        enemy.empDisabledTimer = Math.max(0, enemy.empDisabledTimer - dt);
        const flicker = Math.sin(this.simTime * 34 + enemy.bobSeed) > 0;
        enemy.rig.eyeMaterial.color.setHex(flicker ? 0x38bdf8 : 0x0f172a);
        enemy.rig.eyeMaterial.emissive.setHex(flicker ? 0x38bdf8 : 0x000000);
        if (enemy.type === 'drone') {
          enemy.rig.bodyGroup.position.y = THREE.MathUtils.damp(enemy.rig.bodyGroup.position.y, 1.5, 4, dt);
          enemy.hitMesh.position.y = enemy.rig.bodyGroup.position.y;
          enemy.rig.bodyGroup.rotation.z = Math.sin(this.simTime * 18) * 0.25;
        } else if (enemy.type === 'turret') {
          enemy.rig.aimGroup.rotation.x = THREE.MathUtils.damp(enemy.rig.aimGroup.rotation.x, 0.45, 5, dt);
        } else if (enemy.type === 'shield_guard' && enemy.rig.shieldGroup) {
          enemy.rig.shieldGroup.rotation.y = THREE.MathUtils.damp(enemy.rig.shieldGroup.rotation.y, -1.18, 7, dt);
        }
        if (enemy.empDisabledTimer <= 0) {
          const restored = enemy.alerted ? 0xef4444 : 0xf59e0b;
          enemy.rig.eyeMaterial.color.setHex(restored);
          enemy.rig.eyeMaterial.emissive.setHex(restored);
        }
        continue;
      }

      if (enemy.flashBlindedTimer > 0) {
        enemy.flashBlindedTimer = Math.max(0, enemy.flashBlindedTimer - dt);
        const strobe = Math.sin(this.simTime * 26 + enemy.bobSeed) > 0;
        enemy.rig.eyeMaterial.color.setHex(strobe ? 0xfef08a : 0xffffff);
        enemy.rig.eyeMaterial.emissive.setHex(strobe ? 0xfef08a : 0xffffff);
        if (enemy.type === 'mercenary' || enemy.type === 'elite_sniper') {
          enemy.yaw += Math.sin(this.simTime * 6 + enemy.bobSeed) * dt * 2.2;
          enemy.rig.root.rotation.y = enemy.yaw;
        } else if (enemy.type === 'shield_guard') {
          enemy.yaw += Math.sin(this.simTime * 4 + enemy.bobSeed) * dt * 1.4;
          enemy.rig.root.rotation.y = enemy.yaw;
          if (enemy.rig.shieldGroup) {
            enemy.rig.shieldGroup.rotation.y = THREE.MathUtils.damp(enemy.rig.shieldGroup.rotation.y, -1.22, 8, dt);
          }
        } else if (enemy.type === 'drone') {
          if (enemy.rig.rotors) {
            for (const r of enemy.rig.rotors) r.rotation.y += dt * 32;
          }
          enemy.rig.bodyGroup.rotation.z = Math.sin(this.simTime * 9 + enemy.bobSeed) * 0.34;
          enemy.rig.bodyGroup.rotation.x = Math.cos(this.simTime * 7 + enemy.bobSeed) * 0.22;
        } else if (enemy.type === 'turret') {
          enemy.rig.aimGroup.rotation.y += Math.sin(this.simTime * 7 + enemy.bobSeed) * dt * 2.4;
        }
        if (enemy.flashBlindedTimer <= 0) {
          const restored = enemy.alerted ? 0xef4444 : 0xf59e0b;
          enemy.rig.eyeMaterial.color.setHex(restored);
          enemy.rig.eyeMaterial.emissive.setHex(restored);
        }
        continue;
      }

      // Spin quad-drone rotors continuously even at medium range
      if (enemy.type === 'drone' && enemy.rig.rotors) {
        for (const r of enemy.rig.rotors) {
          r.rotation.y += dt * 38;
        }
      }

      const eyeY =
        enemy.type === 'drone'
          ? 3.2
          : enemy.type === 'turret'
            ? 1.45
            : 1.62;
      const eyeOrigin = _v1.set(enemy.position.x, enemy.position.y + eyeY, enemy.position.z);
      const distToPlayer = eyeOrigin.distanceTo(playerTarget);

      // Dynamically cull distant AI based on live weather visibility distance (Snipers stay awake farther!)
      const cullDist = enemy.type === 'elite_sniper' ? Math.max(visProfile.aiCullDistance, 118) : visProfile.aiCullDistance;
      if (distToPlayer > cullDist) {
        if (enemy.type === 'drone') {
          enemy.rig.bodyGroup.position.y = 3.2 + Math.sin(this.simTime * 3.1 + enemy.bobSeed) * 0.25;
        } else if (enemy.type === 'elite_sniper') {
          enemy.sniperLockTimer = 0;
          if (enemy.rig.sniperLaser) enemy.rig.sniperLaser.visible = false;
          if (enemy.rig.sniperGlint) enemy.rig.sniperGlint.visible = false;
        }
        continue;
      }

      const baseDetect =
        enemy.type === 'elite_sniper'
          ? 88
          : enemy.type === 'turret'
            ? 46
            : enemy.type === 'drone'
              ? 44
              : enemy.type === 'shield_guard'
                ? 36
                : 38;
      const baseAttack =
        enemy.type === 'elite_sniper'
          ? 84
          : enemy.type === 'turret'
            ? 42
            : enemy.type === 'drone'
              ? 34
              : enemy.type === 'shield_guard'
                ? 22
                : 32;

      const detectRange = baseDetect * cfg.detectRangeMult * visProfile.aiDetectVisibilityMult;
      const attackRange =
        baseAttack *
        Math.min(1.22, cfg.detectRangeMult) *
        Math.max(0.76, visProfile.aiDetectVisibilityMult);
      const maxVisualRange =
        enemy.type === 'elite_sniper'
          ? Math.min(115, visProfile.visibilityMeters * 0.94)
          : Math.min(92, visProfile.visibilityMeters * 0.85);
      const hasLos = distToPlayer <= maxVisualRange && this.hasLineOfSight(eyeOrigin, playerTarget, true);
      const canSee = distToPlayer <= detectRange && hasLos;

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
        enemy.state = enemy.type === 'turret' || enemy.type === 'elite_sniper' ? 'attack' : 'follow';
        this.alertNearbyEnemies(enemy.position, enemy.id);
      }

      if (enemy.alerted && this.simTime - enemy.detectTime > 1.6) {
        enemy.rig.alertBadge.visible = false;
      }

      if (enemy.type === 'mercenary') {
        this.updateMercenary(enemy, dt, playerTarget, distToPlayer, attackRange, canSee);
      } else if (enemy.type === 'shield_guard') {
        this.updateShieldGuard(enemy, dt, playerTarget, distToPlayer, attackRange, canSee);
      } else if (enemy.type === 'elite_sniper') {
        this.updateEliteSniper(enemy, dt, playerTarget, distToPlayer, attackRange, canSee);
      } else if (enemy.type === 'drone') {
        this.updateCombatDrone(enemy, dt, playerTarget, distToPlayer, attackRange, canSee);
      } else {
        this.updateTurret(enemy, dt, playerTarget, distToPlayer, canSee);
      }
    }
  }

  private updateShieldGuard(
    enemy: EnemyRuntime,
    dt: number,
    playerTarget: THREE.Vector3,
    distToPlayer: number,
    attackRange: number,
    canSee: boolean,
  ): void {
    const cfg = this.level.enemyConfig;
    let moveSpeed = 0;

    // Smoothly raise/close ballistic shield when not staggered
    if (enemy.rig.shieldGroup) {
      const targetShieldYaw = enemy.shieldStaggerTimer > 0 ? -1.1 : 0;
      enemy.rig.shieldGroup.rotation.y = THREE.MathUtils.damp(
        enemy.rig.shieldGroup.rotation.y,
        targetShieldYaw,
        7.5,
        dt,
      );
    }

    if (enemy.state === 'patrol' && enemy.patrolPoints.length > 0) {
      const target = enemy.patrolPoints[enemy.patrolIndex];
      const dx = target.x - enemy.position.x;
      const dz = target.z - enemy.position.z;
      const dist = Math.hypot(dx, dz);
      if (dist < 0.75) {
        enemy.patrolIndex = (enemy.patrolIndex + 1) % enemy.patrolPoints.length;
      } else {
        const speed = 1.8 * cfg.flankSpeedMult;
        const nx = enemy.position.x + (dx / dist) * speed * dt;
        const nz = enemy.position.z + (dz / dist) * speed * dt;
        if (this.canGroundEnemyStandAt(nx, enemy.position.y, nz)) {
          enemy.position.x = nx;
          enemy.position.z = nz;
          moveSpeed = speed;
        } else {
          enemy.patrolIndex = (enemy.patrolIndex + 1) % enemy.patrolPoints.length;
        }
        enemy.yaw = this.lerpAngle(enemy.yaw, Math.atan2(dx, dz), dt * 4.2);
      }
    } else if (enemy.alerted) {
      const dx = playerTarget.x - enemy.position.x;
      const dz = playerTarget.z - enemy.position.z;
      const horizDist = Math.max(0.01, Math.hypot(dx, dz));
      // Deliberate heavy turning rate allows agile players to grapple/sprint flank!
      const turnRate = enemy.shieldStaggerTimer > 0 ? 1.8 : 4.2;
      enemy.yaw = this.lerpAngle(enemy.yaw, Math.atan2(dx, dz), dt * turnRate);

      if (enemy.shieldStaggerTimer <= 0 && distToPlayer > 5.2) {
        const advanceSpeed = 2.25 * cfg.flankSpeedMult;
        const moveX = (dx / horizDist) * advanceSpeed;
        const moveZ = (dz / horizDist) * advanceSpeed;
        const nextX = enemy.position.x + moveX * dt;
        const nextZ = enemy.position.z + moveZ * dt;
        if (this.canGroundEnemyStandAt(nextX, enemy.position.y, nextZ)) {
          enemy.position.x = nextX;
          enemy.position.z = nextZ;
          moveSpeed = advanceSpeed;
        } else if (this.canGroundEnemyStandAt(nextX, enemy.position.y, enemy.position.z)) {
          enemy.position.x = nextX;
          moveSpeed = Math.abs(moveX);
        } else if (this.canGroundEnemyStandAt(enemy.position.x, enemy.position.y, nextZ)) {
          enemy.position.z = nextZ;
          moveSpeed = Math.abs(moveZ);
        }
      }

      // Close-quarters compact SMG burst around shield edge
      if (
        enemy.shieldStaggerTimer <= 0 &&
        canSee &&
        distToPlayer <= attackRange &&
        this.simTime - enemy.detectTime > cfg.reactionDelay
      ) {
        if (enemy.burstRemaining <= 0 && this.simTime - enemy.lastFireTime >= 1.85 * cfg.fireCooldownMult) {
          enemy.burstRemaining = 3;
          enemy.nextBurstShotTime = this.simTime;
        }
        if (enemy.burstRemaining > 0 && this.simTime >= enemy.nextBurstShotTime) {
          enemy.burstRemaining -= 1;
          enemy.nextBurstShotTime = this.simTime + 0.14;
          if (enemy.burstRemaining === 0) enemy.lastFireTime = this.simTime;
          this.fireEnemyProjectile(enemy, playerTarget, 44, Math.round(5.5 * cfg.damageMult), 'shield_guard');
        }
      }
    }

    if (enemy.rig.leftLeg && enemy.rig.rightLeg) {
      if (moveSpeed > 0.25) {
        enemy.walkCycle += dt * moveSpeed * 2.3;
        const swing = Math.sin(enemy.walkCycle) * 0.42;
        enemy.rig.leftLeg.rotation.x = swing;
        enemy.rig.rightLeg.rotation.x = -swing;
        enemy.rig.bodyGroup.position.y = Math.abs(Math.cos(enemy.walkCycle)) * 0.032;
      } else {
        enemy.rig.leftLeg.rotation.x = THREE.MathUtils.damp(enemy.rig.leftLeg.rotation.x, 0, 10, dt);
        enemy.rig.rightLeg.rotation.x = THREE.MathUtils.damp(enemy.rig.rightLeg.rotation.x, 0, 10, dt);
        enemy.rig.bodyGroup.position.y = THREE.MathUtils.damp(enemy.rig.bodyGroup.position.y, 0, 10, dt);
      }
    }

    enemy.rig.root.position.copy(enemy.position);
    enemy.rig.root.rotation.y = enemy.yaw;
  }

  private updateEliteSniper(
    enemy: EnemyRuntime,
    dt: number,
    playerTarget: THREE.Vector3,
    distToPlayer: number,
    attackRange: number,
    canSee: boolean,
  ): void {
    const cfg = this.level.enemyConfig;
    let moveSpeed = 0;
    const lockDuration = 1.38 * Math.max(0.75, cfg.fireCooldownMult);
    const shotCooldown = 2.6 * cfg.fireCooldownMult;

    if (!enemy.alerted && enemy.patrolPoints.length > 0) {
      const target = enemy.patrolPoints[enemy.patrolIndex];
      const dx = target.x - enemy.position.x;
      const dz = target.z - enemy.position.z;
      const dist = Math.hypot(dx, dz);
      if (dist < 0.7) {
        enemy.patrolIndex = (enemy.patrolIndex + 1) % enemy.patrolPoints.length;
      } else {
        const speed = 1.85;
        const nx = enemy.position.x + (dx / dist) * speed * dt;
        const nz = enemy.position.z + (dz / dist) * speed * dt;
        if (this.canGroundEnemyStandAt(nx, enemy.position.y, nz)) {
          enemy.position.x = nx;
          enemy.position.z = nz;
          moveSpeed = speed;
        } else {
          enemy.patrolIndex = (enemy.patrolIndex + 1) % enemy.patrolPoints.length;
        }
        enemy.yaw = this.lerpAngle(enemy.yaw, Math.atan2(dx, dz), dt * 4.5);
      }
      if (enemy.rig.sniperLaser) enemy.rig.sniperLaser.visible = false;
      if (enemy.rig.sniperGlint) enemy.rig.sniperGlint.visible = false;
    } else if (enemy.alerted) {
      const dx = playerTarget.x - enemy.position.x;
      const dy = playerTarget.y - (enemy.position.y + 1.44);
      const dz = playerTarget.z - enemy.position.z;
      const horizDist = Math.max(0.01, Math.hypot(dx, dz));
      enemy.yaw = this.lerpAngle(enemy.yaw, Math.atan2(dx, dz), dt * 7.5);
      const desiredPitch = -Math.atan2(dy, horizDist);
      enemy.rig.aimGroup.rotation.x = THREE.MathUtils.damp(
        enemy.rig.aimGroup.rotation.x,
        THREE.MathUtils.clamp(desiredPitch, -0.65, 0.65),
        8.5,
        dt,
      );

      // Retreat to maintain overwatch distance if player rushes close (< 18m)
      if (distToPlayer < 18) {
        const retreatSpeed = 3.2 * cfg.flankSpeedMult;
        const nx = enemy.position.x - (dx / horizDist) * retreatSpeed * dt;
        const nz = enemy.position.z - (dz / horizDist) * retreatSpeed * dt;
        if (this.canGroundEnemyStandAt(nx, enemy.position.y, nz)) {
          enemy.position.x = nx;
          enemy.position.z = nz;
          moveSpeed = retreatSpeed;
        }
      }

      const readyToLock =
        canSee &&
        distToPlayer <= attackRange &&
        this.simTime - enemy.detectTime > cfg.reactionDelay &&
        this.simTime - enemy.lastFireTime >= shotCooldown;

      if (readyToLock) {
        enemy.sniperLockTimer += dt;
        const lockRatio = THREE.MathUtils.clamp(enemy.sniperLockTimer / lockDuration, 0, 1);

        if (lockRatio >= 0.42 && !enemy.sniperLockWarned) {
          enemy.sniperLockWarned = true;
          audioEngine.playSniperLockWarning();
        }
        if (lockRatio >= 0.3) {
          this.sniperWarningAlpha = Math.max(this.sniperWarningAlpha, 0.35 + lockRatio * 0.65);
        }

        // Update glowing crimson targeting laser & intensifying scope glint
        if (enemy.rig.sniperLaser && enemy.rig.sniperLaserMat) {
          enemy.rig.sniperLaser.visible = true;
          enemy.rig.sniperLaser.scale.set(1 + lockRatio * 0.7, 1 + lockRatio * 0.7, Math.max(1, distToPlayer - 1.5));
          enemy.rig.sniperLaserMat.opacity = 0.28 + lockRatio * 0.68;
        }
        if (enemy.rig.sniperGlint && enemy.rig.sniperGlintMat) {
          enemy.rig.sniperGlint.visible = true;
          const flareScale = 0.65 + lockRatio * 1.9 + Math.sin(this.simTime * 28) * 0.14;
          enemy.rig.sniperGlint.scale.setScalar(flareScale);
          enemy.rig.sniperGlint.rotation.z = this.simTime * 5.0;
          enemy.rig.sniperGlintMat.opacity = 0.35 + lockRatio * 0.65;
        }

        if (enemy.sniperLockTimer >= lockDuration) {
          enemy.sniperLockTimer = 0;
          enemy.sniperLockWarned = false;
          enemy.lastFireTime = this.simTime;
          this.fireEnemyProjectile(
            enemy,
            playerTarget,
            112,
            Math.round(24 * cfg.damageMult),
            'elite_sniper',
          );
          if (enemy.rig.sniperLaser) enemy.rig.sniperLaser.visible = false;
          if (enemy.rig.sniperGlint) enemy.rig.sniperGlint.visible = false;
        }
      } else {
        enemy.sniperLockTimer = Math.max(0, enemy.sniperLockTimer - dt * 2.5);
        if (enemy.sniperLockTimer <= 0.05) {
          enemy.sniperLockWarned = false;
          if (enemy.rig.sniperLaser) enemy.rig.sniperLaser.visible = false;
          if (enemy.rig.sniperGlint) enemy.rig.sniperGlint.visible = false;
        }
      }
    }

    if (enemy.rig.leftLeg && enemy.rig.rightLeg) {
      if (moveSpeed > 0.25) {
        enemy.walkCycle += dt * moveSpeed * 2.5;
        const swing = Math.sin(enemy.walkCycle) * 0.48;
        enemy.rig.leftLeg.rotation.x = swing;
        enemy.rig.rightLeg.rotation.x = -swing;
      } else {
        enemy.rig.leftLeg.rotation.x = THREE.MathUtils.damp(enemy.rig.leftLeg.rotation.x, 0, 10, dt);
        enemy.rig.rightLeg.rotation.x = THREE.MathUtils.damp(enemy.rig.rightLeg.rotation.x, 0, 10, dt);
      }
    }

    enemy.rig.root.position.copy(enemy.position);
    enemy.rig.root.rotation.y = enemy.yaw;
  }

  private updateMercenary(
    enemy: EnemyRuntime,
    dt: number,
    playerTarget: THREE.Vector3,
    distToPlayer: number,
    attackRange: number,
    canSee: boolean,
  ): void {
    const cfg = this.level.enemyConfig;
    let moveSpeed = 0;

    if (enemy.state === 'patrol' && enemy.patrolPoints.length > 0) {
      const target = enemy.patrolPoints[enemy.patrolIndex];
      const dx = target.x - enemy.position.x;
      const dz = target.z - enemy.position.z;
      const dist = Math.hypot(dx, dz);
      if (dist < 0.75) {
        enemy.patrolIndex = (enemy.patrolIndex + 1) % enemy.patrolPoints.length;
      } else {
        const speed = 2.6 * cfg.flankSpeedMult;
        const nx = enemy.position.x + (dx / dist) * speed * dt;
        const nz = enemy.position.z + (dz / dist) * speed * dt;
        if (this.canGroundEnemyStandAt(nx, enemy.position.y, nz)) {
          enemy.position.x = nx;
          enemy.position.z = nz;
          moveSpeed = speed;
        } else {
          enemy.patrolIndex = (enemy.patrolIndex + 1) % enemy.patrolPoints.length;
        }
        enemy.yaw = this.lerpAngle(enemy.yaw, Math.atan2(dx, dz), dt * 5.5);
      }
    } else if (enemy.alerted) {
      const dx = playerTarget.x - enemy.position.x;
      const dz = playerTarget.z - enemy.position.z;
      const horizDist = Math.max(0.01, Math.hypot(dx, dz));
      enemy.yaw = this.lerpAngle(enemy.yaw, Math.atan2(dx, dz), dt * 8.5);

      enemy.strafeTimer -= dt;
      if (enemy.strafeTimer <= 0) {
        enemy.strafeSign *= -1;
        enemy.strafeTimer = (1.1 + Math.random() * 1.4) / cfg.flankSpeedMult;
      }

      let moveX = 0;
      let moveZ = 0;
      if (distToPlayer > attackRange * 0.56 || !canSee) {
        moveX += (dx / horizDist) * 4.2 * cfg.flankSpeedMult;
        moveZ += (dz / horizDist) * 4.2 * cfg.flankSpeedMult;
      } else if (distToPlayer < 10.0) {
        // Smart tactical backpedal while strafing at CQB
        moveX -= (dx / horizDist) * 2.2 * cfg.flankSpeedMult;
        moveZ -= (dz / horizDist) * 2.2 * cfg.flankSpeedMult;
      }
      if (canSee && distToPlayer < attackRange) {
        moveX += (-dz / horizDist) * enemy.strafeSign * 2.8 * cfg.flankSpeedMult;
        moveZ += (dx / horizDist) * enemy.strafeSign * 2.8 * cfg.flankSpeedMult;
      }

      const nextX = enemy.position.x + moveX * dt;
      const nextZ = enemy.position.z + moveZ * dt;
      if (this.canGroundEnemyStandAt(nextX, enemy.position.y, nextZ)) {
        enemy.position.x = nextX;
        enemy.position.z = nextZ;
        moveSpeed = Math.hypot(moveX, moveZ);
      } else if (this.canGroundEnemyStandAt(nextX, enemy.position.y, enemy.position.z)) {
        enemy.position.x = nextX;
        moveSpeed = Math.abs(moveX);
      } else if (this.canGroundEnemyStandAt(enemy.position.x, enemy.position.y, nextZ)) {
        enemy.position.z = nextZ;
        moveSpeed = Math.abs(moveZ);
      }

      // Tactical burst fire (3-round standard, 4-round veteran in Siberian Outpost)
      if (canSee && distToPlayer <= attackRange && this.simTime - enemy.detectTime > cfg.reactionDelay) {
        if (enemy.burstRemaining <= 0 && this.simTime - enemy.lastFireTime >= 1.55 * cfg.fireCooldownMult) {
          enemy.burstRemaining = cfg.burstCount;
          enemy.nextBurstShotTime = this.simTime;
        }
        if (enemy.burstRemaining > 0 && this.simTime >= enemy.nextBurstShotTime) {
          enemy.burstRemaining -= 1;
          enemy.nextBurstShotTime = this.simTime + 0.125;
          if (enemy.burstRemaining === 0) enemy.lastFireTime = this.simTime;
          this.fireEnemyProjectile(enemy, playerTarget, 48, Math.round(6 * cfg.damageMult), 'mercenary');
        }
      }
    }

    // Articulated human walking/running leg stride animation
    if (enemy.rig.leftLeg && enemy.rig.rightLeg) {
      if (moveSpeed > 0.35) {
        enemy.walkCycle += dt * moveSpeed * 2.6;
        const swing = Math.sin(enemy.walkCycle) * 0.58;
        enemy.rig.leftLeg.rotation.x = swing;
        enemy.rig.rightLeg.rotation.x = -swing;
        enemy.rig.bodyGroup.position.y = Math.abs(Math.cos(enemy.walkCycle)) * 0.045;
      } else {
        enemy.rig.leftLeg.rotation.x = THREE.MathUtils.damp(enemy.rig.leftLeg.rotation.x, 0, 10, dt);
        enemy.rig.rightLeg.rotation.x = THREE.MathUtils.damp(enemy.rig.rightLeg.rotation.x, 0, 10, dt);
        enemy.rig.bodyGroup.position.y = THREE.MathUtils.damp(enemy.rig.bodyGroup.position.y, 0, 10, dt);
      }
    }

    enemy.rig.root.position.copy(enemy.position);
    enemy.rig.root.rotation.y = enemy.yaw;
  }

  private updateCombatDrone(
    enemy: EnemyRuntime,
    dt: number,
    playerTarget: THREE.Vector3,
    distToPlayer: number,
    attackRange: number,
    canSee: boolean,
  ): void {
    const cfg = this.level.enemyConfig;
    const hoverY = 3.25 + Math.sin(this.simTime * 3.2 + enemy.bobSeed) * 0.34;
    enemy.rig.bodyGroup.position.y = hoverY;
    enemy.hitMesh.position.y = hoverY;

    let bankRoll = 0;
    let pitchTilt = 0;

    if (enemy.state === 'patrol' && enemy.patrolPoints.length > 0) {
      const target = enemy.patrolPoints[enemy.patrolIndex];
      const dx = target.x - enemy.position.x;
      const dz = target.z - enemy.position.z;
      const dist = Math.hypot(dx, dz);
      if (dist < 1.0) {
        enemy.patrolIndex = (enemy.patrolIndex + 1) % enemy.patrolPoints.length;
      } else {
        const speed = 4.6 * cfg.flankSpeedMult;
        enemy.position.x += (dx / dist) * speed * dt;
        enemy.position.z += (dz / dist) * speed * dt;
        enemy.yaw = this.lerpAngle(enemy.yaw, Math.atan2(dx, dz), dt * 4.5);
        pitchTilt = 0.14;
      }
    } else if (enemy.alerted) {
      const dx = playerTarget.x - enemy.position.x;
      const dz = playerTarget.z - enemy.position.z;
      const horizDist = Math.max(0.01, Math.hypot(dx, dz));
      enemy.yaw = this.lerpAngle(enemy.yaw, Math.atan2(dx, dz), dt * 6.5);

      enemy.strafeTimer -= dt;
      if (enemy.strafeTimer <= 0) {
        enemy.strafeSign *= -1;
        enemy.strafeTimer = 1.3 + Math.random() * 1.3;
      }

      let moveX = 0;
      let moveZ = 0;
      if (distToPlayer > attackRange * 0.6 || !canSee) {
        moveX += (dx / horizDist) * 5.6 * cfg.flankSpeedMult;
        moveZ += (dz / horizDist) * 5.6 * cfg.flankSpeedMult;
        pitchTilt = 0.18;
      }
      if (canSee && distToPlayer < attackRange) {
        moveX += (-dz / horizDist) * enemy.strafeSign * 4.4 * cfg.flankSpeedMult;
        moveZ += (dx / horizDist) * enemy.strafeSign * 4.4 * cfg.flankSpeedMult;
        bankRoll = -enemy.strafeSign * 0.22;
      }

      const nextX = THREE.MathUtils.clamp(
        enemy.position.x + moveX * dt,
        this.level.bounds.minX + 3,
        this.level.bounds.maxX - 3,
      );
      const nextZ = THREE.MathUtils.clamp(
        enemy.position.z + moveZ * dt,
        this.level.bounds.minZ + 3,
        this.level.bounds.maxZ - 3,
      );
      if (this.canDroneFlyAt(nextX, hoverY, nextZ)) {
        enemy.position.x = nextX;
        enemy.position.z = nextZ;
      } else {
        enemy.strafeSign *= -1;
      }

      if (canSee && distToPlayer <= attackRange && this.simTime - enemy.detectTime > cfg.reactionDelay + 0.05) {
        if (this.simTime - enemy.lastFireTime >= 1.05 * cfg.fireCooldownMult) {
          enemy.lastFireTime = this.simTime;
          this.fireEnemyProjectile(enemy, playerTarget, 37, Math.round(7 * cfg.damageMult), 'drone');
        }
      }
    }

    enemy.rig.bodyGroup.rotation.z = THREE.MathUtils.damp(enemy.rig.bodyGroup.rotation.z, bankRoll, 6, dt);
    enemy.rig.bodyGroup.rotation.x = THREE.MathUtils.damp(enemy.rig.bodyGroup.rotation.x, pitchTilt, 6, dt);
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
    const cfg = this.level.enemyConfig;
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

      enemy.rig.aimGroup.rotation.y = this.lerpAngle(enemy.rig.aimGroup.rotation.y, desiredYaw, dt * 6.0);
      enemy.rig.aimGroup.rotation.x = THREE.MathUtils.damp(
        enemy.rig.aimGroup.rotation.x,
        THREE.MathUtils.clamp(desiredPitch, -0.55, 0.55),
        6.0,
        dt,
      );

      if (
        this.simTime - enemy.detectTime >= cfg.reactionDelay + 0.25 &&
        this.simTime - enemy.lastFireTime >= 0.78 * cfg.fireCooldownMult
      ) {
        enemy.lastFireTime = this.simTime;
        this.fireEnemyProjectile(enemy, playerTarget, 40, Math.round(8 * cfg.damageMult), 'turret');
      }
    } else if (distToPlayer > 62) {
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
    kind: EnemyType,
  ): void {
    const muzzleY = kind === 'drone' ? enemy.rig.bodyGroup.position.y - 0.35 : 1.42;
    const origin = _v2.set(enemy.position.x, enemy.position.y + muzzleY, enemy.position.z);
    const dir = _v1.copy(playerTarget).sub(origin).normalize();
    const baseSpread =
      kind === 'elite_sniper'
        ? 0.012
        : kind === 'shield_guard'
          ? 0.072
          : kind === 'mercenary'
            ? 0.062
            : 0.052;
    const spread = baseSpread * this.level.enemyConfig.spreadMult;
    dir.x += (Math.random() - 0.5) * spread;
    dir.y += (Math.random() - 0.5) * (spread * 0.75);
    dir.z += (Math.random() - 0.5) * spread;
    dir.normalize();

    origin.addScaledVector(dir, 0.9);
    const boltColor =
      kind === 'elite_sniper'
        ? 0xff1e42
        : kind === 'mercenary' || kind === 'shield_guard'
          ? 0xfb923c
          : 0xef4444;
    this.spawnProjectile({
      origin,
      direction: dir,
      speed,
      gravity: 0,
      damage,
      explosionRadius: 0,
      fromPlayer: false,
      sourcePos: enemy.position,
      color: boltColor,
      isGrenade: false,
    });
    this.skyboxManager.triggerWorldMuzzleFlash(
      origin,
      kind === 'elite_sniper' ? 0xff2244 : kind === 'mercenary' ? 0xffa63d : 0xff4433,
      this.camera.position,
    );
    this.lastEnemyFireTime = this.simTime;
    audioEngine.playEnemyShot(origin.distanceTo(this.playerPos), kind);
  }

  private canGroundEnemyStandAt(x: number, y: number, z: number): boolean {
    if (x < this.level.bounds.minX + 1.5 || x > this.level.bounds.maxX - 1.5) return false;
    if (z < this.level.bounds.minZ + 1.5 || z > this.level.bounds.maxZ - 1.5) return false;

    const r = 0.68;
    let hasFloor = y <= 0.35;
    for (const box of this.level.colliders) {
      if (box.active === false) continue;
      // Elevated roof / balcony / overpass mercenaries must stay on solid floor support
      if (!hasFloor && box.maxY >= y - 0.55 && box.maxY <= y + 0.35) {
        if (x >= box.minX + 0.35 && x <= box.maxX - 0.35 && z >= box.minZ + 0.35 && z <= box.maxZ - 0.35) {
          hasFloor = true;
        }
      }
      if (box.maxY <= y + 0.5 || box.minY >= y + 2.0) continue;
      if (x + r > box.minX && x - r < box.maxX && z + r > box.minZ && z - r < box.maxZ) {
        return false;
      }
    }
    return hasFloor;
  }

  private canDroneFlyAt(x: number, y: number, z: number): boolean {
    const r = 1.05;
    for (const box of this.level.colliders) {
      if (box.active === false) continue;
      if (box.maxY <= y - 0.6 || box.minY >= y + 0.9) continue;
      if (x + r > box.minX && x - r < box.maxX && z + r > box.minZ && z - r < box.maxZ) {
        return false;
      }
    }
    return true;
  }

  private damageEnemy(
    enemy: EnemyRuntime,
    amount: number,
    weaponId?: WeaponId | TacticalGearId,
    headshot = false,
    options?: {
      bypassShield?: boolean;
      hitOrigin?: THREE.Vector3;
      impactPoint?: THREE.Vector3;
      fromPlayer?: boolean;
    },
  ): boolean {
    if (!enemy.alive) return false;

    // Shield Guard frontal ballistic blocking check!
    if (
      enemy.type === 'shield_guard' &&
      !options?.bypassShield &&
      !headshot &&
      enemy.shieldStaggerTimer <= 0 &&
      enemy.flashBlindedTimer <= 0 &&
      enemy.empDisabledTimer <= 0 &&
      options?.hitOrigin
    ) {
      const fwdX = Math.sin(enemy.yaw);
      const fwdZ = Math.cos(enemy.yaw);
      const toX = options.hitOrigin.x - enemy.position.x;
      const toZ = options.hitOrigin.z - enemy.position.z;
      const len = Math.max(0.001, Math.hypot(toX, toZ));
      const facingDot = (fwdX * toX + fwdZ * toZ) / len;
      if (facingDot > 0.34) {
        // Blocked by frontal ballistic steel plate!
        enemy.discovered = true;
        if (!enemy.alerted) {
          enemy.alerted = true;
          enemy.detectTime = this.simTime;
          enemy.rig.eyeMaterial.color.setHex(0xef4444);
          enemy.rig.eyeMaterial.emissive.setHex(0xef4444);
          enemy.rig.alertBadge.visible = true;
          enemy.state = 'follow';
          this.alertNearbyEnemies(enemy.position, enemy.id);
        }
        const sparkPos = options.impactPoint ?? enemy.position;
        this.spawnImpactSparks(sparkPos, 0x38bdf8, 10);
        audioEngine.playShieldRicochet(enemy.position.distanceTo(this.playerPos));
        const activeArmorPiercing =
          options.fromPlayer &&
          weaponId &&
          weaponId in WEAPON_SPECS &&
          this.getWeaponStats(weaponId as WeaponId).armorPiercing;
        if (!activeArmorPiercing && options.fromPlayer) {
          this.shieldBlockedAlpha = 1.0;
          if (!this.shieldBlockHintShown) {
            this.shieldBlockHintShown = true;
            this.addToast(
              'Ballistic Shield Blocked',
              'Flank behind, aim for head, equip AP Rounds, or stagger with Flashbang / EMP',
              'sky',
            );
          }
        }
        // AP Rounds punch through shields for 40% damage; standard ammo chips 8%
        enemy.health -= Math.max(1, Math.round(amount * (activeArmorPiercing ? 0.4 : 0.08)));
        if (enemy.health > 0) return !activeArmorPiercing;
      }
    }

    enemy.health -= amount;
    enemy.hitFlashTimer = 0.14;
    enemy.discovered = true;

    if (!enemy.alerted) {
      enemy.alerted = true;
      enemy.detectTime = this.simTime;
      enemy.rig.eyeMaterial.color.setHex(0xef4444);
      enemy.rig.eyeMaterial.emissive.setHex(0xef4444);
      enemy.rig.alertBadge.visible = true;
      enemy.state = enemy.type === 'turret' || enemy.type === 'elite_sniper' ? 'attack' : 'follow';
      this.alertNearbyEnemies(enemy.position, enemy.id);
    }

    if (enemy.health <= 0) {
      enemy.alive = false;
      if (enemy.rig.sniperLaser) enemy.rig.sniperLaser.visible = false;
      if (enemy.rig.sniperGlint) enemy.rig.sniperGlint.visible = false;
      this.dynamicGroup.remove(enemy.rig.root);
      const hitIdx = this.enemyHitMeshes.indexOf(enemy.hitMesh);
      if (hitIdx >= 0) this.enemyHitMeshes.splice(hitIdx, 1);

      const deathPos = enemy.position.clone();
      deathPos.y += enemy.type === 'drone' ? 3.2 : 1.15;

      if (
        enemy.type === 'mercenary' ||
        enemy.type === 'shield_guard' ||
        enemy.type === 'elite_sniper'
      ) {
        this.spawnImpactSparks(deathPos, headshot ? 0xfacc15 : 0xef4444, 12);
      } else {
        this.spawnImpactSparks(deathPos, 0xf97316, 20);
        this.spawnShockwave(deathPos, 2.7, 0xf97316);
        audioEngine.playExplosion(deathPos.distanceTo(this.playerPos));
      }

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

      const enemyLabel = this.getEnemyLabel(enemy.type);

      const usedName =
        usedWeapon in WEAPON_SPECS
          ? WEAPON_SPECS[usedWeapon as WeaponId].name
          : TACTICAL_GEAR_SPECS[usedWeapon as TacticalGearId].name;

      this.combatFeed.unshift({
        id: this.nextFeedId++,
        enemyType: enemy.type,
        enemyLabel,
        weaponId: usedWeapon,
        weaponName: usedName,
        comboCount: this.comboCount,
        comboLabel,
        headshot,
        timeSec: this.stats.elapsedSeconds,
      });
      if (this.combatFeed.length > 8) this.combatFeed.length = 8;

      if (this.health < 76 && Math.random() < 0.35) {
        this.spawnPickup(`loot-health-${this.simTime.toFixed(2)}`, 'health', enemy.position);
      }

      this.stats.enemiesKilled += 1;
      if (headshot) {
        this.stats.headshots += 1;
        if (this.progressService.hasSkill('bounty_hunter')) {
          this.health = Math.min(this.maxHealth, this.health + 15);
        }
      }
      this.stats.killsByType[enemy.type] = (this.stats.killsByType[enemy.type] ?? 0) + 1;

      if (options?.fromPlayer !== false) {
        const isElite = enemy.type === 'shield_guard' || enemy.type === 'elite_sniper';
        const killCoins = (isElite ? 40 : 25) + (headshot ? 15 : 0) + (this.comboCount >= 2 ? 15 : 0);
        const killXp = (isElite ? 65 : 40) + (headshot ? 20 : 0) + (this.comboCount >= 2 ? 15 : 0);
        this.awardCombatProgress(killCoins, killXp);
      }

      const streakRes = this.killstreakController.recordKill();
      if (streakRes.bestStreak > 0) {
        this.progressService.updateBestKillstreak(this.missionId, streakRes.bestStreak);
      }
      for (const earnedId of streakRes.earned) {
        const spec = KILLSTREAK_SPECS[earnedId];
        audioEngine.playKillstreakEarned();
        const accent =
          earnedId === 'uav' ? 'sky' : earnedId === 'ammo_restock' ? 'amber' : 'emerald';
        this.addToast(
          `Killstreak Ready: ${spec.name}`,
          `${streakRes.currentStreak}-Kill Streak · Press [${spec.keyHint}] or [B] to deploy`,
          accent,
        );
        this.triggerRadio(
          'OVERLORD',
          `${streakRes.currentStreak} hostiles down without a scratch! ${spec.name} standing by — press [${spec.keyHint}] or [B] to activate.`,
        );
      }

      if (this.gameMode === 'tdm') {
        this.tdmAlphaScore += 1;
        if (options?.fromPlayer !== false) {
          this.tdmPlayerKills += 1;
        }
        this.tdmRespawnQueue.push({ respawnAt: this.simTime + 3.0 });
        if (this.tdmAlphaScore >= this.tdmScoreLimit) {
          this.triggerTdmEnd('alpha');
        }
      } else {
        this.checkMissionObjectivesImmediate();
      }
    }
    return false;
  }

  private damagePlayer(amount: number, sourcePos?: THREE.Vector3): void {
    if (this.phase !== 'playing') return;
    if (this.gameMode === 'tdm' && (this.tdmPlayerRespawnTimer > 0 || this.tdmSpawnProtectionTimer > 0)) {
      return;
    }
    const modeMult = this.gameMode === 'tdm' ? this.getTdmDifficultyConfig().damageMult : 1.0;
    const scaledDamage = amount * modeMult * this.killstreakController.getIncomingDamageMultiplier();
    this.health = Math.max(0, this.health - scaledDamage);
    this.damageFlashAlpha = 0.72;
    this.lastPlayerHurtTime = this.simTime;
    audioEngine.playPlayerHurt();

    if (this.grappleActive) this.cancelGrapple(true);

    if (sourcePos) {
      this.damageIndicators.push({
        id: this.nextDamageIndicatorId++,
        sourceX: sourcePos.x,
        sourceZ: sourcePos.z,
        alpha: 1.0,
      });
      if (this.damageIndicators.length > 5) this.damageIndicators.shift();
    }

    if (this.health <= 0) {
      this.killstreakController.resetLife();
      this.triggerHeld = false;
      this.isAiming = false;
      this.weaponMount.visible = false;

      if (this.gameMode === 'tdm') {
        this.tdmPlayerDeaths += 1;
        this.tdmBravoScore += 1;
        audioEngine.setJetpackThrust(false);
        if (this.tdmBravoScore >= this.tdmScoreLimit) {
          this.triggerTdmEnd('bravo');
        } else {
          this.tdmPlayerRespawnTimer = 2.8;
          this.addToast(
            'Eliminated by Bravo',
            `Respawning in 2.8s · Score Alpha ${this.tdmAlphaScore} — Bravo ${this.tdmBravoScore}`,
            'rose',
          );
        }
      } else {
        this.phase = 'lost';
        audioEngine.stopAllLoops();
        if (document.pointerLockElement === this.renderer.domElement) {
          document.exitPointerLock();
        }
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
    this.cancelGrapple(false);
    audioEngine.stopAllLoops();
    audioEngine.playVictory();
    const accuracyPct =
      this.stats.shotsFired > 0
        ? Math.min(100, Math.round((this.stats.shotsHit / this.stats.shotsFired) * 100))
        : 0;
    this.awardCombatProgress(200, 250);
    this.progressService.recordMissionCompletion({
      missionId: this.missionId,
      elapsedSeconds: this.stats.elapsedSeconds,
      accuracyPct,
      bestKillstreak: this.killstreakController.getBestStreak(),
      headshots: this.stats.headshots,
    });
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
      if (dist < 1.85 && dy < 2.2) {
        if (p.type === 'health') {
          if (this.health >= this.maxHealth) continue;
          this.health = Math.min(this.maxHealth, this.health + 45);
          audioEngine.playPickup('health');
          this.addToast('Medkit Applied', '+45 Health Restored', 'emerald');
        } else if (p.type === 'ammo') {
          for (const id of WEAPON_ORDER) {
            const w = this.weapons[id];
            if (w.owned) w.reserveAmmo = this.getWeaponStats(id).maxReserve;
          }
          for (const gid of TACTICAL_GEAR_ORDER) {
            const gSlot = this.tacticalGear[gid];
            const gSpec = TACTICAL_GEAR_SPECS[gid];
            gSlot.charges = Math.min(gSpec.maxCharges, gSlot.charges + 1);
            if (gSlot.charges >= gSpec.maxCharges) gSlot.cooldownRemaining = 0;
          }
          audioEngine.playPickup('ammo');
          this.addToast('Ammo & Gear Resupplied', 'Magazines & tactical charges topped up', 'amber');
        } else if (p.type === 'jetpack') {
          this.jetpackUnlocked = true;
          this.jetpackFuel = 1.0;
          const newlySaved = this.progressService.unlockJetpack();
          audioEngine.playPickup('jetpack');
          this.addToast(
            'Jetpack Rig Equipped',
            newlySaved
              ? 'Double-tap Space in mid-air · Saved to persistent loadout'
              : 'Double-tap and hold Space in mid-air to thrust',
            'sky',
          );
        } else {
          const wId = p.type;
          const spec = this.getWeaponStats(wId);
          this.weapons[wId].owned = true;
          this.weapons[wId].ammo = spec.magSize;
          this.weapons[wId].reserveAmmo = spec.startReserve;
          const newlyUnlocked = this.progressService.unlockWeapon(wId);
          this.selectWeapon(wId);
          audioEngine.playPickup('weapon');
          this.addToast(
            `${spec.name} Acquired`,
            `Slot ${spec.slot} · ${spec.caliber}${newlyUnlocked ? ' · Unlocked Permanently' : ''}`,
            'amber',
          );
        }

        p.collected = true;
        this.dynamicGroup.remove(p.mesh);
        this.stats.pickupsCollected += 1;
        this.awardCombatProgress(15, 15);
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
    const forwardX = -Math.sin(this.playerYaw);
    const forwardZ = -Math.cos(this.playerYaw);
    const playerHeading = Math.atan2(forwardX, -forwardZ);

    const addBlip = (
      id: string,
      pos: THREE.Vector3,
      kind: CompassBlip['kind'],
      alerted?: boolean,
      label?: string,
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
        label,
      });
    };

    const waypoint = this.getActiveObjectiveWaypoint();
    if (waypoint) addBlip('active-obj', waypoint.pos, 'objective', false, waypoint.label);

    for (const ping of this.tacticalPings) {
      const dx = ping.position.x - this.playerPos.x;
      const dz = ping.position.z - this.playerPos.z;
      const targetAngle = Math.atan2(dx, -dz);
      let rel = targetAngle - playerHeading;
      while (rel > Math.PI) rel -= Math.PI * 2;
      while (rel < -Math.PI) rel += Math.PI * 2;
      compassBlips.push({
        id: `ping-${ping.id}`,
        angleDeg: THREE.MathUtils.radToDeg(rel),
        distance: Math.hypot(dx, dz),
        kind: 'ping',
        pingKind: ping.kind,
        label: ping.label,
      });
    }

    const uavActive = this.killstreakController.isUavActive();
    const enemyCompassRange = uavActive ? 280 : 68;
    for (const e of this.enemies) {
      if (e.alive && e.position.distanceTo(this.playerPos) < enemyCompassRange) {
        addBlip(e.id, e.position, 'enemy', e.alerted);
      }
    }
    for (const p of this.pickups) {
      if (!p.collected && p.type !== 'health' && p.type !== 'ammo' && p.position.distanceTo(this.playerPos) < 48) {
        addBlip(p.id, p.position, 'pickup');
      }
    }

    let stance: PlayerStance = 'stand';
    if (this.grappleActive) stance = 'grapple';
    else if (this.jetpackActive) stance = 'jetpack';
    else if (this.keys.has('KeyC') || this.keys.has('ControlLeft')) stance = 'crouch';
    else if ((this.keys.has('ShiftLeft') || this.keys.has('ShiftRight')) && this.keys.has('KeyW')) {
      stance = 'sprint';
    }

    const weaponList: WeaponHudState[] = WEAPON_ORDER.map((id) => {
      const w = this.weapons[id];
      const spec = this.getWeaponStats(id);
      return {
        id,
        name: spec.name,
        shortLabel: spec.shortLabel,
        caliber: spec.caliber,
        slot: spec.slot,
        owned: w.owned,
        ammo: w.ammo,
        magSize: spec.magSize,
        reserveAmmo: w.reserveAmmo,
        isReloading: w.isReloading,
        reloadProgress: w.isReloading ? Math.max(0, 1 - w.reloadTimer / spec.reloadTime) : 0,
        accentColor: spec.accentColor,
        attachments: { ...this.weaponAttachments[id] },
        attachmentTags: [...spec.attachmentTags],
        suppressed: spec.suppressed,
      };
    });

    const yawDeg = ((THREE.MathUtils.radToDeg(playerHeading) % 360) + 360) % 360;

    const minimapEnemies: MinimapEnemy[] = [];
    for (const e of this.enemies) {
      if (e.alive && (uavActive || e.discovered || e.position.distanceTo(this.playerPos) < 34)) {
        minimapEnemies.push({
          id: e.id,
          type: e.type,
          x: e.position.x,
          z: e.position.z,
          alerted: e.alerted,
        });
      }
    }

    const s1Rem = this.enemies.filter((e) => e.alive && e.sector === 1).length;
    const s3Rem = this.enemies.filter((e) => e.alive && e.sector === 3).length;
    const s1Done = this.s1TotalCount - s1Rem;
    const s3Done = this.s3TotalCount - s3Rem;
    const relayMaxHp = Math.max(1, this.level.relayMaxHp);
    const relayDamageRatio = 1 - this.relayHealth / relayMaxHp;
    const om = this.level.objectivesMeta;

    const objectives: MissionObjectiveHud[] = [
      {
        id: 'obj_checkpoint',
        title: om.checkpoint.title,
        detail: om.checkpoint.detail,
        sectorTag: om.checkpoint.sectorTag,
        completed: this.checkpointCleared,
        active: !this.checkpointCleared,
        progressText: this.checkpointCleared ? 'CLEARED' : `${s1Done}/${this.s1TotalCount}`,
        progressRatio: this.checkpointCleared ? 1 : s1Done / Math.max(1, this.s1TotalCount),
      },
      {
        id: 'obj_relay',
        title: om.relay.title,
        detail: om.relay.detail,
        sectorTag: om.relay.sectorTag,
        completed: this.relayDestroyed,
        active: this.checkpointCleared && !this.relayDestroyed,
        progressText: this.relayDestroyed
          ? 'DESTROYED'
          : `${Math.ceil((this.relayHealth / relayMaxHp) * 100)}% HP`,
        progressRatio: this.relayDestroyed ? 1 : relayDamageRatio,
      },
      {
        id: 'obj_depot',
        title: om.depot.title,
        detail: om.depot.detail,
        sectorTag: om.depot.sectorTag,
        completed: this.depotCleared,
        active: this.checkpointCleared && this.relayDestroyed && !this.depotCleared,
        progressText: this.depotCleared ? 'CLEARED' : `${s3Done}/${this.s3TotalCount}`,
        progressRatio: this.depotCleared ? 1 : s3Done / Math.max(1, this.s3TotalCount),
      },
      {
        id: 'obj_extract',
        title: om.extract.title,
        detail: om.extract.detail,
        sectorTag: om.extract.sectorTag,
        completed: this.extracted,
        active: this.checkpointCleared && this.relayDestroyed && this.depotCleared && !this.extracted,
        progressText: this.extracted
          ? 'EXTRACTED'
          : `${Math.round(this.playerPos.distanceTo(this.level.extractionPosition))}m`,
        progressRatio: this.extracted ? 1 : 0,
      },
    ];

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

    const activeSpec = this.getWeaponStats(this.activeWeapon);
    const activeWep = this.weapons[this.activeWeapon];
    const sniperScopeActive = this.isAiming && activeSpec.hasScopeOverlay && !activeWep.isReloading;

    const tacticalGearList: TacticalGearSlotHud[] = TACTICAL_GEAR_ORDER.map((id) => {
      const slot = this.tacticalGear[id];
      const spec = TACTICAL_GEAR_SPECS[id];
      const activeCount =
        id === 'smoke'
          ? this.smokeClouds.length + this.deployedGear.filter((g) => g.kind === 'smoke').length
          : this.deployedGear.filter((g) => g.kind === id).length;
      const ratio =
        slot.charges >= spec.maxCharges
          ? 1
          : Math.max(0, Math.min(1, 1 - slot.cooldownRemaining / spec.cooldownSec));
      return {
        id,
        name: spec.name,
        shortLabel: spec.shortLabel,
        category: spec.category,
        charges: slot.charges,
        maxCharges: spec.maxCharges,
        cooldownRemaining: slot.cooldownRemaining,
        cooldownDuration: spec.cooldownSec,
        cooldownRatio: ratio,
        activeCount,
        accentColor: spec.accentColor,
      };
    });

    const inspectProgress = this.weaponInspectActive
      ? Math.min(1, this.weaponInspectTime / this.weaponInspectDuration)
      : 0;
    const inspectStageLabel =
      inspectProgress < 0.24
        ? 'Receiver & Rail Profile'
        : inspectProgress < 0.6
          ? activeWep.rig.inspectPartKind === 'mag'
            ? 'Magazine Seating Check'
            : activeWep.rig.inspectPartKind === 'slide'
              ? 'Chamber & Slide Check'
              : activeWep.rig.inspectPartKind === 'pump'
                ? 'Forend Action Check'
                : activeWep.rig.inspectPartKind === 'bolt'
                  ? 'Bolt Lockup Check'
                  : 'Rotary Drum Check'
          : inspectProgress < 0.84
            ? 'Optics & Barrel Sweep'
            : 'Returning to Ready';

    // Project active 3D tactical pings into viewport screen space (with offscreen edge arrows)
    const projectedPings: TacticalPingHud[] = this.tacticalPings.map((ping) => {
      const yOffset =
        ping.kind === 'enemy' ? 2.15 : ping.kind === 'objective' ? 3.2 : ping.kind === 'loot' ? 1.4 : 1.45;
      _v1.set(ping.position.x, ping.position.y + yOffset, ping.position.z);
      const dist = _v1.distanceTo(this.camera.position);
      _v1.project(this.camera);

      const behind = _v1.z > 1.0;
      let ndcX = behind ? -_v1.x : _v1.x;
      let ndcY = behind ? -_v1.y : _v1.y;
      const offscreen = behind || Math.abs(ndcX) > 0.9 || Math.abs(ndcY) > 0.84;

      if (offscreen) {
        const len = Math.max(0.001, Math.hypot(ndcX, ndcY));
        const scale = Math.min(0.88 / Math.max(0.001, Math.abs(ndcX)), 0.8 / Math.max(0.001, Math.abs(ndcY)));
        ndcX = (ndcX / len) * Math.min(len * scale, 0.88);
        ndcY = (ndcY / len) * Math.min(len * scale, 0.8);
      }

      const screenX = THREE.MathUtils.clamp((ndcX * 0.5 + 0.5) * 100, 5, 95);
      const screenY = THREE.MathUtils.clamp((-ndcY * 0.5 + 0.5) * 100, 9, 90);
      const edgeAngleDeg = (Math.atan2(-ndcY, ndcX) * 180) / Math.PI;

      return {
        id: ping.id,
        kind: ping.kind,
        label: ping.label,
        sublabel: ping.sublabel,
        worldX: ping.position.x,
        worldZ: ping.position.z,
        screenX,
        screenY,
        offscreen,
        edgeAngleDeg,
        distance: Math.round(dist),
        ttlRatio: Math.max(0, Math.min(1, (ping.expiresAt - this.simTime) / ping.duration)),
        squadAck: ping.squadAck,
        createdAt: ping.triggeredAtMs,
        expiresAt: ping.minimapExpiresAtMs,
      };
    });

    // Project friendly AI squadmate callsign tags into viewport screen space
    const projectedSquad: SquadMemberHud[] = this.squadMembers.map((ally) => {
      _v1.set(ally.position.x, ally.position.y + 2.45, ally.position.z);
      const dist = _v1.distanceTo(this.camera.position);
      _v1.project(this.camera);
      const inView = _v1.z <= 1.0 && Math.abs(_v1.x) <= 0.94 && Math.abs(_v1.y) <= 0.88 && dist < 78;
      return {
        id: ally.id,
        callsign: ally.callsign,
        role: ally.role,
        accentColor: ally.accentColor,
        x: ally.position.x,
        z: ally.position.z,
        screenX: (_v1.x * 0.5 + 0.5) * 100,
        screenY: (-_v1.y * 0.5 + 0.5) * 100,
        visible: inView,
        distance: Math.round(dist),
        orderText: ally.orderText,
      };
    });

    this.onHudUpdate({
      phase: this.phase,
      gameMode: this.gameMode,
      tdm: {
        active: this.gameMode === 'tdm',
        alphaScore: this.tdmAlphaScore,
        bravoScore: this.tdmBravoScore,
        scoreLimit: this.tdmScoreLimit,
        remainingSeconds: Math.ceil(this.tdmRemainingSec),
        playerKills: this.tdmPlayerKills,
        playerDeaths: this.tdmPlayerDeaths,
        respawnRemainingSec: this.tdmPlayerRespawnTimer,
        spawnProtectionActive: this.tdmSpawnProtectionTimer > 0,
        difficulty: this.tdmDifficulty,
        winner: this.tdmWinner,
      },
      economy: this.progressService.getEconomySnapshot(this.matchCoinsEarned, this.matchXpEarned),
      pointerLocked: this.pointerLocked,
      health: Math.ceil(this.health),
      maxHealth: this.maxHealth,
      stance,
      jetpackUnlocked: this.jetpackUnlocked,
      jetpackFuel: this.jetpackFuel,
      jetpackActive: this.jetpackActive,
      grapple: {
        active: this.grappleActive,
        ready: !this.grappleActive && this.grappleCooldownTimer <= 0,
        cooldownRatio: Math.max(0, Math.min(1, 1 - this.grappleCooldownTimer / GRAPPLE_COOLDOWN_SEC)),
        targetValid: this.grappleTargetValid,
        targetDistance: Math.round(this.grappleTargetDistance),
      },
      selectedGear: this.selectedGear,
      tacticalGear: tacticalGearList,
      backpack: this.tacticalBackpack.getHudState(this.selectedGear),
      weather: this.weatherManager.getHudState(),
      flashGlareAlpha: this.flashGlareAlpha,
      inSmokeScreen: this.isPlayerInSmoke(),
      sniperWarningAlpha: this.sniperWarningAlpha,
      shieldBlockedAlpha: this.shieldBlockedAlpha,
      activeWeapon: this.activeWeapon,
      weapons: weaponList,
      weaponInspect: {
        active: this.weaponInspectActive,
        progress: inspectProgress,
        stageLabel: inspectStageLabel,
        canInspect: !activeWep.isReloading && !this.isAiming && !this.grappleActive,
        rpm: Math.round(60 / activeSpec.fireDelay),
        damage: activeSpec.damage * activeSpec.bulletsPerShot,
        fireModeLabel: activeSpec.fireMode === 'auto' ? 'Full-Auto' : 'Semi-Auto',
      },
      tacticalPings: projectedPings,
      squadMembers: projectedSquad,
      killstreak: this.killstreakController.getHudSnapshot(),
      progress: this.progressService.getMissionSummary(this.missionId),
      isAiming: this.isAiming,
      sniperScopeActive,
      pointingAtEnemy: this.pointingAtEnemy,
      crosshairSpread: this.crosshairSpread,
      hitMarkerAlpha: this.hitMarkerAlpha,
      hitMarkerHeadshot: this.hitMarkerHeadshot,
      damageFlashAlpha: this.damageFlashAlpha,
      damageIndicators,
      playerYawDeg: yawDeg,
      playerPos: { x: this.playerPos.x, y: this.playerPos.y, z: this.playerPos.z },
      compassBlips,
      minimapLayout: this.minimapLayout,
      minimapEnemies,
      minimapObjective: waypoint ? { x: waypoint.pos.x, z: waypoint.pos.z, label: waypoint.label } : null,
      combatFeed: [...this.combatFeed],
      comboCount: this.comboCount,
      comboTimerRatio,
      missionId: this.level.missionId,
      missionCode: this.level.missionCode,
      missionTitle: this.level.missionTitle,
      missionLocation: this.level.missionLocation,
      missionNarrative: this.level.missionNarrative,
      difficultyLabel: this.level.difficultyLabel,
      levelTheme: this.level.theme,
      routeSummary: this.level.routeSummary,
      forceProfile: this.level.forceProfile,
      sectorName: this.getCurrentSectorName(),
      currentCallout: this.getCurrentCalloutName(),
      checkpointReached: this.checkpointIndex,
      objectives,
      relayHealthRatio:
        !this.relayDestroyed && this.playerPos.distanceTo(this.level.relayPosition) < 90
          ? this.relayHealth / relayMaxHp
          : null,
      radioComms:
        this.radioTimer > 0
          ? {
              speaker: this.radioSpeaker,
              message: this.radioMessage,
              alpha: Math.min(1, this.radioTimer * 1.4),
            }
          : null,
      enemiesKilled: this.stats.enemiesKilled,
      totalEnemies: this.stats.totalEnemies,
      timeOfDayLabel: this.skyboxManager.getTimeOfDayLabel(),
      isNight: this.skyboxManager.isNight(),
      stats: {
        ...this.stats,
        killsByType: { ...this.stats.killsByType },
      },
      toasts: this.toasts.map(({ id, title, subtitle, accent }) => ({ id, title, subtitle, accent })),
    });
  }

  public dispose(): void {
    this.missionEnv.dispose();
    this.postProcessing.dispose();
    this.csm?.dispose();
    this.disposed = true;
    cancelAnimationFrame(this.frameId);
    clearTimeout(this.frameId);
    audioEngine.stopAllLoops();
    this.adaptiveAudio.dispose();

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
    this.grenadeGeom.dispose();
    this.sparkGeom.dispose();
    this.shockwaveGeom.dispose();
    this.smokePuffGeom.dispose();
    this.grappleCableMesh.geometry.dispose();
    (this.grappleCableMesh.material as THREE.Material).dispose();
    this.grappleClawMesh.geometry.dispose();
    (this.grappleClawMesh.material as THREE.Material).dispose();
    for (const sc of this.smokeClouds) {
      this.dynamicGroup.remove(sc.group);
      sc.material.dispose();
    }
    this.smokeClouds = [];
    this.weatherManager.dispose();
    this.disposeLevelGroup(this.level.group);
    this.skyboxManager.dispose();
    this.muzzleFlashMesh.geometry.dispose();
    this.muzzleFlashMat.dispose();
    this.renderer.dispose();
    if (this.renderer.domElement.parentNode === this.container) {
      this.container.removeChild(this.renderer.domElement);
    }
  }
}
