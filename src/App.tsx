import React, { useCallback, useEffect, useRef, useState } from 'react';
import { GameHud } from './components/GameHud';
import { MenuOverlays } from './components/MenuOverlays';
import { MissionBriefing } from './components/MissionBriefing';
import { MissionSummaryOverlay } from './components/MissionSummaryOverlay';
import { StartScreen } from './components/StartScreen';
import { TdmLoadoutOverlay } from './components/TdmLoadoutOverlay';
import { createDefaultWeaponAttachments, createEmptyLoadout } from './game/attachments';
import { audioEngine } from './game/audio';
import { FpsEngine } from './game/FpsEngine';
import { assetManager, type AssetLoadProgress } from './game/assets/AssetManager';
import { loadSavedQualityTier, type QualityTier } from './game/rendering/QualitySettings';
import { STARTING_COINS } from './game/progression';
import {
  KILLSTREAK_ORDER,
  KILLSTREAK_SPECS,
  TACTICAL_GEAR_ORDER,
  TACTICAL_GEAR_SPECS,
  WEAPON_ORDER,
  WEAPON_SPECS,
  type AttachmentId,
  type AttachmentSlot,
  type BackpackSwapKeyCode,
  type BotDifficulty,
  type HudSnapshot,
  type KillstreakId,
  type MissionId,
  type SkillId,
  type TacticalGearId,
  type WeaponId,
} from './game/types';

const INITIAL_HUD: HudSnapshot = {
  phase: 'intro',
  gameMode: 'story',
  tdm: {
    active: false,
    alphaScore: 0,
    bravoScore: 0,
    scoreLimit: 25,
    remainingSeconds: 300,
    playerKills: 0,
    playerDeaths: 0,
    respawnRemainingSec: 0,
    spawnProtectionActive: false,
    difficulty: 'standard',
    winner: null,
  },
  economy: {
    coins: STARTING_COINS,
    xp: 0,
    level: 1,
    currentLevelXp: 0,
    xpForNextLevel: 200,
    levelProgressRatio: 0,
    matchCoinsEarned: 0,
    matchXpEarned: 0,
    unlockedSkills: [],
    unlockedSpecialAttachments: [],
  },
  pointerLocked: false,
  health: 100,
  maxHealth: 100,
  stance: 'stand',
  jetpackUnlocked: false,
  jetpackFuel: 1,
  jetpackActive: false,
  grapple: {
    active: false,
    ready: true,
    cooldownRatio: 1,
    targetValid: false,
    targetDistance: 0,
  },
  selectedGear: 'flashbang',
  tacticalGear: TACTICAL_GEAR_ORDER.map((id) => {
    const spec = TACTICAL_GEAR_SPECS[id];
    return {
      id,
      name: spec.name,
      shortLabel: spec.shortLabel,
      category: spec.category,
      charges: spec.maxCharges,
      maxCharges: spec.maxCharges,
      cooldownRemaining: 0,
      cooldownDuration: spec.cooldownSec,
      cooldownRatio: 1,
      activeCount: 0,
      accentColor: spec.accentColor,
    };
  }),
  backpack: {
    activePrimary: 'flashbang',
    reservePrimary: 'smoke',
    isBackpackEquipped: true,
    swapHotkeyCode: 'KeyH',
    swapHotkeyLabel: 'H',
    quickThrowKeyLabel: 'Y',
    swapAnimRatio: 0,
  },
  weather: {
    presetId: 'clear',
    label: 'Clear Skies',
    visibilityMeters: 215,
    snowIntensity: 0,
    fogIntensity: 0.2,
    isDynamicCycle: true,
  },
  flashGlareAlpha: 0,
  inSmokeScreen: false,
  activeWeapon: 'm4a1',
  weapons: WEAPON_ORDER.map((id) => {
    const spec = WEAPON_SPECS[id];
    return {
      id,
      name: spec.name,
      shortLabel: spec.shortLabel,
      caliber: spec.caliber,
      slot: spec.slot,
      owned: id === 'm4a1' || id === 'm9',
      ammo: spec.magSize,
      magSize: spec.magSize,
      reserveAmmo: spec.startReserve,
      isReloading: false,
      reloadProgress: 0,
      accentColor: spec.accentColor,
      attachments: createEmptyLoadout(),
      attachmentTags: [],
      suppressed: false,
    };
  }),
  weaponInspect: {
    active: false,
    progress: 0,
    stageLabel: '',
    canInspect: true,
    rpm: 588,
    damage: 25,
    fireModeLabel: 'Full-Auto',
  },
  tacticalPings: [],
  squadMembers: [],
  killstreak: {
    currentStreak: 0,
    bestStreak: 0,
    nextThreshold: 3,
    uavActive: false,
    uavSweepAngleDeg: 0,
    ammoBoostActive: false,
    overdriveActive: false,
    hasReadyReward: false,
    slots: KILLSTREAK_ORDER.map((id) => {
      const spec = KILLSTREAK_SPECS[id];
      return {
        id,
        name: spec.name,
        shortLabel: spec.shortLabel,
        requiredKills: spec.requiredKills,
        keyHint: spec.keyHint,
        accentColor: spec.accentColor,
        status: 'locked',
        progressRatio: 0,
        activeRemainingSec: 0,
        activeDurationSec: spec.durationSec,
        activeRatio: 0,
      };
    }),
  },
  progress: {
    missionId: 'mission_01',
    completed: false,
    completions: 0,
    bestTimeSeconds: null,
    bestAccuracyPct: 0,
    bestKillstreak: 0,
    bestHeadshots: 0,
    unlockedWeapons: ['m4a1', 'm9'],
    jetpackUnlocked: false,
    savedCheckpoint: null,
    weaponAttachments: createDefaultWeaponAttachments(),
    coins: STARTING_COINS,
    xp: 0,
    level: 1,
    currentLevelXp: 0,
    xpForNextLevel: 200,
    unlockedSkills: [],
    unlockedSpecialAttachments: [],
  },
  isAiming: false,
  sniperScopeActive: false,
  pointingAtEnemy: false,
  crosshairSpread: 0,
  hitMarkerAlpha: 0,
  hitMarkerHeadshot: false,
  damageFlashAlpha: 0,
  sniperWarningAlpha: 0,
  shieldBlockedAlpha: 0,
  damageIndicators: [],
  playerYawDeg: 0,
  playerPos: { x: -72, y: 0, z: 126 },
  compassBlips: [],
  minimapLayout: {
    bounds: { minX: -104, maxX: 144, minZ: -124, maxZ: 140 },
    rects: [],
    ramps: [],
    tacticalMarkers: [],
  },
  minimapEnemies: [],
  minimapObjective: null,
  combatFeed: [],
  comboCount: 0,
  comboTimerRatio: 0,
  missionId: 'mission_01',
  missionCode: 'MISSION 01',
  missionTitle: 'Operation Iron Corridor',
  missionLocation: 'Korsak City Waterfront District · 06:40 Local',
  missionNarrative:
    'Hostile Urban Mercenary squads backed by quad-rotor Combat Drones and automated sentry turrets have locked down downtown Korsak City. Fight North up Korsak Boulevard using the corner café and back-alleys to breach the Market Street Junction, swing East through the Auto-Shop district into Civic Plaza to destroy the Defense Relay, push North up Station Road past the Overpass and Freight Warehouse, then turn East down Harbor Drive to secure extraction at the Waterfront Helipad.',
  difficultyLabel: 'STANDARD',
  levelTheme: 'urban',
  routeSummary: '475m Urban Route · 3 Intersections · 2 Checkpoints',
  forceProfile: {
    infantryTitle: '13 Mercs · 4 Shield Guards · 3 Snipers',
    infantrySub: 'Ballistic breachers & laser overwatch',
    airTitle: '8 Combat Drones',
    airSub: 'Quad-rotor street patrols',
    fortTitle: '6 Sentry Turrets',
    fortSub: 'Junction, overpass & port guns',
  },
  sectorName: 'District 1 · Korsak Boulevard',
  checkpointReached: 0,
  objectives: [
    {
      id: 'obj_checkpoint',
      title: 'Breach Market Junction',
      detail: 'Fight North up Korsak Blvd & clear Checkpoint',
      sectorTag: 'DISTRICT 1',
      completed: false,
      active: true,
      progressText: '0/10',
      progressRatio: 0,
    },
    {
      id: 'obj_relay',
      title: 'Destroy Plaza Relay',
      detail: 'Turn East down Market St into Civic Plaza',
      sectorTag: 'DISTRICT 2',
      completed: false,
      active: false,
      progressText: '100% HP',
      progressRatio: 0,
    },
    {
      id: 'obj_depot',
      title: 'Clear Industrial Quarter',
      detail: 'Push North up Station Rd & East down Harbor Dr',
      sectorTag: 'DISTRICT 3',
      completed: false,
      active: false,
      progressText: '0/14',
      progressRatio: 0,
    },
    {
      id: 'obj_extract',
      title: 'Reach Waterfront LZ',
      detail: 'Hold the Coastal Port Helipad for extraction',
      sectorTag: 'DISTRICT 4',
      completed: false,
      active: false,
      progressText: '288m',
      progressRatio: 0,
    },
  ],
  relayHealthRatio: null,
  radioComms: null,
  enemiesKilled: 0,
  totalEnemies: 34,
  timeOfDayLabel: '17:15 · DUSK',
  isNight: false,
  stats: {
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
  },
  toasts: [],
};

export function App() {
  const canvasMountRef = useRef<HTMLDivElement | null>(null);
  const engineRef = useRef<FpsEngine | null>(null);

  const [hud, setHud] = useState<HudSnapshot>(INITIAL_HUD);
  const [menuView, setMenuView] = useState<'start' | 'briefing' | 'tdm_loadout'>('start');
  const [tdmDifficulty, setTdmDifficulty] = useState<BotDifficulty>('standard');
  const [qualityTier, setQualityTier] = useState<QualityTier>(
    () => loadSavedQualityTier() ?? 'medium',
  );
  const [assetLoadProgress, setAssetLoadProgress] = useState<AssetLoadProgress>({
    loaded: 0,
    total: 0,
    ratio: 0,
    currentId: null,
    done: false,
  });

  useEffect(() => {
    void assetManager.preload((progress) => {
      setAssetLoadProgress(progress);
    });
  }, []);
  const [muted, setMuted] = useState(false);
  const [musicMuted, setMusicMuted] = useState(false);
  const [narrativeVolume, setNarrativeVolume] = useState(() => audioEngine.getNarrativeVolume());
  const [sensitivity, setSensitivity] = useState(1.0);
  const [webglError, setWebglError] = useState(false);

  useEffect(() => {
    const mount = canvasMountRef.current;
    if (!mount) return;

    try {
      const engine = new FpsEngine(
        mount,
        (snapshot) => setHud(snapshot),
        () => setWebglError(true),
      );
      engineRef.current = engine;
    } catch {
      setWebglError(true);
    }

    return () => {
      engineRef.current?.dispose();
      engineRef.current = null;
    };
  }, []);

  const handleStart = useCallback(() => {
    engineRef.current?.startNewGame();
  }, []);

  const handleEnterTdmLoadout = useCallback((arenaId: MissionId, difficulty: BotDifficulty) => {
    setTdmDifficulty(difficulty);
    engineRef.current?.loadMission(arenaId, false);
    setMenuView('tdm_loadout');
  }, []);

  const handleConfirmTdmDeploy = useCallback(
    (arenaId: MissionId, difficulty: BotDifficulty, startingWeapon: WeaponId) => {
      setTdmDifficulty(difficulty);
      engineRef.current?.startTdmMatch(arenaId, difficulty, startingWeapon);
    },
    [],
  );

  const handleRestartCurrentMode = useCallback(() => {
    engineRef.current?.restartCurrentMode();
  }, []);

  const handleResumeSavedCheckpoint = useCallback(() => {
    engineRef.current?.resumeSavedCheckpoint();
  }, []);

  const handleClearSavedProgress = useCallback(() => {
    engineRef.current?.clearSavedProgress();
  }, []);

  const handleSelectMission = useCallback((id: MissionId) => {
    engineRef.current?.loadMission(id, false);
  }, []);

  const handleDeployNextMission = useCallback(() => {
    const nextMission: MissionId =
      hud.missionId === 'mission_01' ? 'mission_02' : 'mission_03';
    engineRef.current?.loadMission(nextMission, true);
  }, [hud.missionId]);

  const handleReturnToBriefing = useCallback(() => {
    setMenuView('briefing');
    engineRef.current?.returnToBriefing();
  }, []);

  const handleBackToStart = useCallback(() => {
    setMenuView('start');
    engineRef.current?.returnToBriefing();
  }, []);

  const handleEnterStoryMode = useCallback(() => {
    setMenuView('briefing');
  }, []);

  const handleRetryCheckpoint = useCallback(() => {
    engineRef.current?.retryCheckpoint();
  }, []);

  const handleResume = useCallback(() => {
    engineRef.current?.resumeGame();
  }, []);

  const handlePause = useCallback(() => {
    engineRef.current?.pauseGame();
  }, []);

  const handleRequestLock = useCallback(() => {
    engineRef.current?.requestPointerLock();
  }, []);

  const handleCycleTimeOfDay = useCallback(() => {
    engineRef.current?.cycleTimeOfDay();
  }, []);

  const handleCycleWeather = useCallback(() => {
    engineRef.current?.cycleWeatherPreset();
  }, []);

  const handleSelectGear = useCallback((id: TacticalGearId) => {
    engineRef.current?.selectTacticalGear(id);
  }, []);

  const handleDeployGear = useCallback(() => {
    engineRef.current?.deployActiveTacticalGear();
  }, []);

  const handleSwapBackpack = useCallback(() => {
    engineRef.current?.swapBackpackTactical();
  }, []);

  const handleDeployBackpack = useCallback(() => {
    engineRef.current?.deployBackpackTactical();
  }, []);

  const handleChangeBackpackHotkey = useCallback((code: BackpackSwapKeyCode) => {
    engineRef.current?.setBackpackSwapHotkey(code);
  }, []);

  const handleToggleInspect = useCallback(() => {
    engineRef.current?.toggleWeaponInspect();
  }, []);

  const handleTriggerPing = useCallback(() => {
    engineRef.current?.triggerTacticalPing();
  }, []);

  const handleActivateKillstreak = useCallback((id: KillstreakId) => {
    engineRef.current?.activateKillstreak(id);
  }, []);

  const handleTouchMove = useCallback((forward: number, right: number) => {
    engineRef.current?.setTouchMoveInput(forward, right);
  }, []);

  const handleTouchLook = useCallback((dx: number, dy: number) => {
    engineRef.current?.addTouchLookDelta(dx, dy);
  }, []);

  const handleTouchFire = useCallback((active: boolean) => {
    engineRef.current?.setTouchFire(active);
  }, []);

  const handleTouchAimToggle = useCallback(() => {
    engineRef.current?.setTouchAim(!hud.isAiming);
  }, [hud.isAiming]);

  const handleTouchJump = useCallback((pressed: boolean) => {
    engineRef.current?.setTouchJump(pressed);
  }, []);

  const handleTouchReload = useCallback(() => {
    engineRef.current?.triggerReload();
  }, []);

  const handleTouchSwapWeapon = useCallback(() => {
    engineRef.current?.cycleNextWeapon();
  }, []);

  const handleTouchGrapple = useCallback(() => {
    engineRef.current?.triggerGrapple();
  }, []);

  const handleSetWeaponAttachment = useCallback(
    (weaponId: WeaponId, slot: AttachmentSlot, attachmentId: AttachmentId) => {
      engineRef.current?.setWeaponAttachment(weaponId, slot, attachmentId);
    },
    [],
  );

  const handlePurchaseWeapon = useCallback((weaponId: WeaponId) => {
    engineRef.current?.purchaseWeaponWithCoins(weaponId);
  }, []);

  const handlePurchaseSpecialAttachment = useCallback(
    (attachmentId: AttachmentId, weaponId: WeaponId, slot: AttachmentSlot) => {
      engineRef.current?.purchaseSpecialAttachmentWithCoins(attachmentId, weaponId, slot);
    },
    [],
  );

  const handlePurchaseSkill = useCallback((skillId: SkillId) => {
    engineRef.current?.purchaseSkillWithCoins(skillId);
  }, []);

  const handleToggleMute = useCallback(() => {
    setMuted((prev) => {
      const next = !prev;
      audioEngine.setMuted(next);
      return next;
    });
  }, []);

  const handleToggleMusicMute = useCallback(() => {
    setMusicMuted((prev) => {
      const next = !prev;
      engineRef.current?.setMusicMuted(next);
      return next;
    });
  }, []);

  const handleSensitivityChange = useCallback((val: number) => {
    setSensitivity(val);
    engineRef.current?.setSensitivity(val);
  }, []);

  const handleNarrativeVolumeChange = useCallback((val: number) => {
    const clamped = Math.max(0, Math.min(1, val));
    setNarrativeVolume(clamped);
    audioEngine.setNarrativeVolume(clamped);
  }, []);

  return (
    <main className="relative w-full h-full overflow-hidden bg-slate-950">
      <div ref={canvasMountRef} className="w-full h-full" />

      {webglError && (
        <div className="fixed inset-0 z-30 flex items-center justify-center bg-slate-950 p-6">
          <div className="max-w-md rounded-xl border border-slate-800 bg-slate-900 p-6 text-center">
            <h2 className="font-display text-xl font-bold text-white">
              WebGL Graphics Unavailable
            </h2>
            <p className="mt-2 text-sm text-slate-300">
              Your browser context lost WebGL support. Reload the page to restart FPS Levels.
            </p>
          </div>
        </div>
      )}

      {!webglError && hud.phase === 'intro' && menuView === 'start' && (
        <StartScreen
          hud={hud}
          muted={muted}
          selectedArena={hud.missionId}
          tdmDifficulty={tdmDifficulty}
          assetLoadProgress={assetLoadProgress}
          onSelectArena={handleSelectMission}
          onSelectDifficulty={setTdmDifficulty}
          onEnterStoryMode={handleEnterStoryMode}
          onStartTdmMatch={handleEnterTdmLoadout}
          onToggleMute={handleToggleMute}
        />
      )}

      {!webglError && hud.phase === 'intro' && menuView === 'tdm_loadout' && (
        <TdmLoadoutOverlay
          hud={hud}
          muted={muted}
          selectedArena={hud.missionId}
          tdmDifficulty={tdmDifficulty}
          onSelectArena={handleSelectMission}
          onSelectDifficulty={setTdmDifficulty}
          onSetWeaponAttachment={handleSetWeaponAttachment}
          onPurchaseWeapon={handlePurchaseWeapon}
          onPurchaseSpecialAttachment={handlePurchaseSpecialAttachment}
          onPurchaseSkill={handlePurchaseSkill}
          onBackToStart={handleBackToStart}
          onToggleMute={handleToggleMute}
          onConfirmDeploy={handleConfirmTdmDeploy}
        />
      )}

      {!webglError && hud.phase === 'intro' && menuView === 'briefing' && (
        <MissionBriefing
          hud={hud}
          muted={muted}
          assetLoadProgress={assetLoadProgress}
          onStart={handleStart}
          onResumeCheckpoint={handleResumeSavedCheckpoint}
          onClearProgress={handleClearSavedProgress}
          onSelectMission={handleSelectMission}
          onSetWeaponAttachment={handleSetWeaponAttachment}
          onPurchaseWeapon={handlePurchaseWeapon}
          onPurchaseSpecialAttachment={handlePurchaseSpecialAttachment}
          onPurchaseSkill={handlePurchaseSkill}
          onBackToStart={handleBackToStart}
          onToggleMute={handleToggleMute}
        />
      )}

      {!webglError && hud.phase === 'playing' && (
        <GameHud
          hud={hud}
          muted={muted}
          onToggleMute={handleToggleMute}
          onPause={handlePause}
          onRequestLock={handleRequestLock}
          onCycleTimeOfDay={handleCycleTimeOfDay}
          onCycleWeather={handleCycleWeather}
          onSelectGear={handleSelectGear}
          onDeployGear={handleDeployGear}
          onSwapBackpack={handleSwapBackpack}
          onDeployBackpack={handleDeployBackpack}
          onToggleInspect={handleToggleInspect}
          onTriggerPing={handleTriggerPing}
          onActivateKillstreak={handleActivateKillstreak}
          onTouchMove={handleTouchMove}
          onTouchLook={handleTouchLook}
          onTouchFire={handleTouchFire}
          onTouchAimToggle={handleTouchAimToggle}
          onTouchJump={handleTouchJump}
          onTouchReload={handleTouchReload}
          onTouchSwapWeapon={handleTouchSwapWeapon}
          onTouchGrapple={handleTouchGrapple}
        />
      )}

      {!webglError &&
        (hud.phase === 'won' || (hud.phase === 'lost' && hud.gameMode === 'tdm')) && (
          <MissionSummaryOverlay
            hud={hud}
            onRestart={handleRestartCurrentMode}
            onReturnToBriefing={handleReturnToBriefing}
            onBackToStart={handleBackToStart}
            onDeployNextMission={handleDeployNextMission}
            onSetWeaponAttachment={handleSetWeaponAttachment}
            onPurchaseWeapon={handlePurchaseWeapon}
            onPurchaseSpecialAttachment={handlePurchaseSpecialAttachment}
            onPurchaseSkill={handlePurchaseSkill}
          />
        )}

      {!webglError &&
        (hud.phase === 'paused' || (hud.phase === 'lost' && hud.gameMode === 'story')) && (
          <MenuOverlays
            hud={hud}
            muted={muted}
            musicMuted={musicMuted}
            narrativeVolume={narrativeVolume}
            sensitivity={sensitivity}
            qualityTier={qualityTier}
            onQualityTierChange={(tier) => {
              setQualityTier(tier);
              engineRef.current?.setQualityTier(tier);
            }}
            onRetryCheckpoint={handleRetryCheckpoint}
            onResume={handleResume}
            onRestart={handleRestartCurrentMode}
            onReturnToBriefing={handleReturnToBriefing}
            onBackToStart={handleBackToStart}
            onToggleMute={handleToggleMute}
            onToggleMusicMute={handleToggleMusicMute}
            onNarrativeVolumeChange={handleNarrativeVolumeChange}
            onSensitivityChange={handleSensitivityChange}
            onChangeBackpackHotkey={handleChangeBackpackHotkey}
          />
        )}
    </main>
  );
}

export default App;
