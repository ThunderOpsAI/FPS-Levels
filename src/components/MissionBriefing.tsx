import React, { useCallback, useEffect, useRef, useState } from 'react';
import {
  ArrowLeft,
  CheckCircle2,
  Coins,
  Crosshair,
  FileText,
  Flag,
  Lock,
  MapPin,
  Play,
  Radio,
  RotateCcw,
  Shield,
  Sparkles,
  Square,
  Target,
  Trophy,
  Volume2,
  VolumeX,
  Wrench,
  Zap,
} from 'lucide-react';
import {
  ATTACHMENT_SLOTS,
  createEmptyLoadout,
  getSlotOptions,
  resolveWeaponStats,
} from '../game/attachments';
import { audioEngine, type NarrativeAudioState } from '../game/audio';
import {
  SKILL_CATALOG,
  SKILL_ORDER,
  WEAPON_UNLOCK_REQUIREMENTS,
} from '../game/progression';
import {
  WEAPON_ORDER,
  WEAPON_SPECS,
  type AttachmentId,
  type AttachmentSlot,
  type HudSnapshot,
  type MissionId,
  type SkillId,
  type WeaponId,
} from '../game/types';

interface MissionBriefingProps {
  hud: HudSnapshot;
  muted: boolean;
  onStart: () => void;
  onResumeCheckpoint: () => void;
  onClearProgress: () => void;
  onSelectMission: (id: MissionId) => void;
  onSetWeaponAttachment: (
    weaponId: WeaponId,
    slot: AttachmentSlot,
    attachmentId: AttachmentId,
  ) => void;
  onPurchaseWeapon: (weaponId: WeaponId) => void;
  onPurchaseSpecialAttachment: (
    attachmentId: AttachmentId,
    weaponId: WeaponId,
    slot: AttachmentSlot,
  ) => void;
  onPurchaseSkill: (skillId: SkillId) => void;
  onBackToStart: () => void;
  onToggleMute: () => void;
}

function formatTime(seconds: number): string {
  const m = Math.floor(seconds / 60);
  const s = Math.floor(seconds % 60);
  return `${m}:${s.toString().padStart(2, '0')}`;
}

function useMissionNarrativeAudio(
  missionId: MissionId,
  missionCode: string,
  missionTitle: string,
  missionNarrative: string,
  muted: boolean,
) {
  const [narrativeState, setNarrativeState] = useState<NarrativeAudioState>(() =>
    audioEngine.getNarrativeState(),
  );
  const pendingMissionIdRef = useRef<MissionId | null>(null);

  useEffect(() => {
    const unsubscribe = audioEngine.subscribeNarrativeState(setNarrativeState);
    return () => {
      unsubscribe();
      audioEngine.stopNarrativeTrack(false);
    };
  }, []);

  useEffect(() => {
    if (muted) {
      audioEngine.stopNarrativeTrack(false);
      pendingMissionIdRef.current = null;
      return;
    }

    if (pendingMissionIdRef.current === missionId) {
      pendingMissionIdRef.current = null;
      const script = `${missionCode}: ${missionTitle}. ${missionNarrative}`;
      audioEngine.playNarrativeTrack(`briefing_${missionId}`, script);
    }
  }, [missionId, missionCode, missionTitle, missionNarrative, muted]);

  const triggerOnMissionSelect = useCallback(
    (targetId: MissionId) => {
      if (muted) {
        pendingMissionIdRef.current = null;
        audioEngine.stopNarrativeTrack(false);
        return;
      }

      if (targetId === missionId) {
        pendingMissionIdRef.current = null;
        const script = `${missionCode}: ${missionTitle}. ${missionNarrative}`;
        audioEngine.playNarrativeTrack(`briefing_${targetId}`, script);
      } else {
        // Queue narration to play immediately once HUD updates with the selected mission's dossier
        audioEngine.stopNarrativeTrack(false);
        pendingMissionIdRef.current = targetId;
      }
    },
    [missionId, missionCode, missionTitle, missionNarrative, muted],
  );

  const togglePlayback = useCallback(() => {
    if (narrativeState.active) {
      pendingMissionIdRef.current = null;
      audioEngine.stopNarrativeTrack(true);
    } else if (!muted) {
      const script = `${missionCode}: ${missionTitle}. ${missionNarrative}`;
      audioEngine.playNarrativeTrack(`briefing_${missionId}`, script);
    }
  }, [narrativeState.active, muted, missionCode, missionTitle, missionNarrative, missionId]);

  const stopPlayback = useCallback(() => {
    pendingMissionIdRef.current = null;
    audioEngine.stopNarrativeTrack(false);
  }, []);

  return {
    isPlayingNarrative: narrativeState.active && narrativeState.trackId === `briefing_${missionId}`,
    triggerOnMissionSelect,
    togglePlayback,
    stopPlayback,
  };
}

export const MissionBriefing: React.FC<MissionBriefingProps> = ({
  hud,
  muted,
  onStart,
  onResumeCheckpoint,
  onClearProgress,
  onSelectMission,
  onSetWeaponAttachment,
  onPurchaseWeapon,
  onPurchaseSpecialAttachment,
  onPurchaseSkill,
  onBackToStart,
  onToggleMute,
}) => {
  const [activeTab, setActiveTab] = useState<'briefing' | 'armory' | 'skills'>('briefing');
  const [selectedWeapon, setSelectedWeapon] = useState<WeaponId>('m4a1');

  const {
    isPlayingNarrative,
    triggerOnMissionSelect,
    togglePlayback,
    stopPlayback,
  } = useMissionNarrativeAudio(
    hud.missionId,
    hud.missionCode,
    hud.missionTitle,
    hud.missionNarrative,
    muted,
  );

  const handleMissionSelection = (id: MissionId) => {
    onSelectMission(id);
    triggerOnMissionSelect(id);
  };

  const handleDeployStart = () => {
    stopPlayback();
    onStart();
  };

  const handleResumeSaved = () => {
    stopPlayback();
    onResumeCheckpoint();
  };

  const handleBackToStart = () => {
    stopPlayback();
    onBackToStart();
  };

  const { bounds, rects, ramps, tacticalMarkers } = hud.minimapLayout;
  const worldW = Math.max(1, bounds.maxX - bounds.minX);
  const worldH = Math.max(1, bounds.maxZ - bounds.minZ);

  const svgW = 320;
  const svgH = 340;
  const padX = 16;
  const padY = 16;
  const innerW = svgW - padX * 2;
  const innerH = svgH - padY * 2;

  const toX = (wx: number) => padX + ((wx - bounds.minX) / worldW) * innerW;
  const toY = (wz: number) => padY + ((wz - bounds.minZ) / worldH) * innerH;
  const toW = (dx: number) => (dx / worldW) * innerW;
  const toH = (dz: number) => (dz / worldH) * innerH;

  const routePoints = tacticalMarkers
    .map((m) => `${toX(m.x).toFixed(1)},${toY(m.z).toFixed(1)}`)
    .join(' ');

  const isArctic = hud.levelTheme === 'arctic';
  const isDesert = hud.levelTheme === 'desert';
  const savedCp = hud.progress.savedCheckpoint;
  const attachmentMap = hud.progress.weaponAttachments;

  const totalEquippedMods = WEAPON_ORDER.reduce((acc, wId) => {
    const cfg = attachmentMap[wId] ?? createEmptyLoadout();
    return (
      acc +
      (cfg.muzzle !== 'none' ? 1 : 0) +
      (cfg.optic !== 'none' ? 1 : 0) +
      (cfg.magazine !== 'none' ? 1 : 0)
    );
  }, 0);

  const hasSavedState =
    savedCp !== null ||
    hud.progress.completed ||
    hud.progress.unlockedWeapons.length > 2 ||
    hud.progress.jetpackUnlocked ||
    totalEquippedMods > 0 ||
    hud.economy.xp > 0 ||
    hud.economy.unlockedSkills.length > 0 ||
    hud.economy.unlockedSpecialAttachments.length > 0;

  const selectedSpec = WEAPON_SPECS[selectedWeapon];
  const selectedUnlockReq = WEAPON_UNLOCK_REQUIREMENTS[selectedWeapon];
  const selectedUnlocked = hud.progress.unlockedWeapons.includes(selectedWeapon);
  const selectedLoadout = attachmentMap[selectedWeapon] ?? createEmptyLoadout();
  const baseStats = resolveWeaponStats(selectedWeapon, createEmptyLoadout());
  const modStats = resolveWeaponStats(selectedWeapon, selectedLoadout);

  const baseZoom = Number((1 / baseStats.aimFovRatio).toFixed(2));
  const modZoom = Number((1 / modStats.aimFovRatio).toFixed(2));
  const baseAdsSpread = Number((baseStats.spreadAngleDeg * baseStats.adsSpreadMult).toFixed(2));
  const modAdsSpread = Number((modStats.spreadAngleDeg * modStats.adsSpreadMult).toFixed(2));

  const openWeaponInArmory = (wId: WeaponId) => {
    setSelectedWeapon(wId);
    setActiveTab('armory');
  };

  const resetSelectedWeaponMods = () => {
    if (!selectedUnlocked) return;
    onSetWeaponAttachment(selectedWeapon, 'muzzle', 'none');
    onSetWeaponAttachment(selectedWeapon, 'optic', 'none');
    onSetWeaponAttachment(selectedWeapon, 'magazine', 'none');
  };

  return (
    <div className="fixed inset-0 z-20 flex items-center justify-center p-4 sm:p-6 bg-slate-950/65 overflow-y-auto">
      <div className="w-full max-w-5xl rounded-2xl bg-slate-950/95 border border-slate-700/80 p-6 sm:p-7 shadow-2xl">
        {/* Top Header Bar & Campaign Mission Selector */}
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-800 pb-4">
          <div className="flex items-center gap-3">
            <button
              type="button"
              onClick={handleBackToStart}
              className="px-2.5 py-2 rounded-lg bg-slate-900 hover:bg-slate-800 border border-slate-700/80 text-slate-300 hover:text-white text-xs font-medium flex items-center gap-1.5 transition-colors whitespace-nowrap"
              title="Back to Mode Select"
            >
              <ArrowLeft className="w-3.5 h-3.5" />
              <span>Main Menu</span>
            </button>
            <div
              className={`w-9 h-9 rounded-lg border flex items-center justify-center ${
                isArctic
                  ? 'bg-sky-500/15 border-sky-400/45 text-sky-300'
                  : isDesert
                    ? 'bg-orange-500/15 border-orange-400/50 text-orange-300'
                    : 'bg-amber-500/15 border-amber-500/40 text-amber-400'
              }`}
            >
              <Crosshair className="w-5 h-5" />
            </div>
            <div>
              <div className="flex items-center gap-2 text-[11px] font-mono-tabular font-bold tracking-wider uppercase text-amber-400">
                <span>FPS Levels</span>
                <span className="text-slate-600">/</span>
                <span>{hud.missionCode}</span>
                <span className="text-slate-600">·</span>
                <span
                  className={
                    hud.difficultyLabel === 'ELITE'
                      ? 'text-orange-400'
                      : hud.difficultyLabel === 'VETERAN'
                        ? 'text-rose-400'
                        : 'text-sky-300'
                  }
                >
                  {hud.difficultyLabel}
                </span>
              </div>
              <h1 className="font-display text-2xl sm:text-3xl font-bold tracking-tight text-white leading-tight">
                {hud.missionTitle}
              </h1>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            {/* Campaign Mission Switcher */}
            <div className="flex items-center rounded-lg bg-slate-900 border border-slate-700/80 p-0.5 text-xs font-mono-tabular">
              <button
                type="button"
                onClick={() => handleMissionSelection('mission_01')}
                className={`px-2.5 py-1.5 rounded-md font-bold transition-colors whitespace-nowrap ${
                  hud.missionId === 'mission_01'
                    ? 'bg-amber-500 text-slate-950'
                    : 'text-slate-300 hover:text-white'
                }`}
              >
                01 · Korsak City
              </button>
              <button
                type="button"
                onClick={() => handleMissionSelection('mission_02')}
                className={`px-2.5 py-1.5 rounded-md font-bold transition-colors whitespace-nowrap ${
                  hud.missionId === 'mission_02'
                    ? 'bg-sky-400 text-slate-950'
                    : 'text-slate-300 hover:text-white'
                }`}
              >
                02 · Siberian Outpost
              </button>
              <button
                type="button"
                onClick={() => handleMissionSelection('mission_03')}
                className={`px-2.5 py-1.5 rounded-md font-bold transition-colors whitespace-nowrap ${
                  hud.missionId === 'mission_03'
                    ? 'bg-orange-500 text-slate-950'
                    : 'text-slate-300 hover:text-white'
                }`}
              >
                03 · Sunbreaker Citadel
              </button>
            </div>

            <button
              type="button"
              onClick={onToggleMute}
              className="px-3 py-1.5 rounded-lg bg-slate-900 border border-slate-700 text-xs font-medium text-slate-300 hover:text-white hover:bg-slate-800 flex items-center gap-1.5 transition-colors"
            >
              {muted ? <VolumeX className="w-3.5 h-3.5" /> : <Volume2 className="w-3.5 h-3.5" />}
              <span>{muted ? 'Muted' : 'Audio On'}</span>
            </button>
          </div>
        </div>

        {/* Sub-Navigation: Mission Dossier, Weapon Armory & Skills + Live Coins / XP Bar */}
        <div className="mt-4 flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-center rounded-lg bg-slate-900 border border-slate-800 p-1 text-xs font-mono-tabular">
            <button
              type="button"
              onClick={() => setActiveTab('briefing')}
              className={`px-3.5 py-1.5 rounded-md font-bold flex items-center gap-1.5 transition-colors whitespace-nowrap ${
                activeTab === 'briefing'
                  ? 'bg-slate-800 text-white border border-slate-700'
                  : 'text-slate-400 hover:text-slate-200 border border-transparent'
              }`}
            >
              <FileText className="w-3.5 h-3.5 text-amber-400" />
              <span>Mission Dossier</span>
            </button>
            <button
              type="button"
              onClick={() => setActiveTab('armory')}
              className={`px-3.5 py-1.5 rounded-md font-bold flex items-center gap-1.5 transition-colors whitespace-nowrap ${
                activeTab === 'armory'
                  ? 'bg-slate-800 text-white border border-sky-500/60'
                  : 'text-slate-400 hover:text-slate-200 border border-transparent'
              }`}
            >
              <Wrench className="w-3.5 h-3.5 text-sky-400" />
              <span>Weapon Armory</span>
              {totalEquippedMods > 0 && (
                <span className="ml-1 text-[10px] text-sky-300">· {totalEquippedMods}</span>
              )}
            </button>
            <button
              type="button"
              onClick={() => setActiveTab('skills')}
              className={`px-3.5 py-1.5 rounded-md font-bold flex items-center gap-1.5 transition-colors whitespace-nowrap ${
                activeTab === 'skills'
                  ? 'bg-slate-800 text-white border border-emerald-500/60'
                  : 'text-slate-400 hover:text-slate-200 border border-transparent'
              }`}
            >
              <Zap className="w-3.5 h-3.5 text-emerald-400" />
              <span>Skills</span>
              {hud.economy.unlockedSkills.length > 0 && (
                <span className="ml-1 text-[10px] text-emerald-300">
                  · {hud.economy.unlockedSkills.length}/{SKILL_ORDER.length}
                </span>
              )}
            </button>
          </div>

          <div className="flex flex-wrap items-center gap-4 text-xs font-mono-tabular">
            <div className="flex items-center gap-2">
              <span className="font-bold text-sky-300">Level {hud.economy.level}</span>
              <div className="w-24 h-1.5 rounded-full bg-slate-800 overflow-hidden">
                <div
                  className="h-full bg-sky-400 transition-all duration-200"
                  style={{ width: `${Math.round(hud.economy.levelProgressRatio * 100)}%` }}
                />
              </div>
              <span className="text-[11px] text-slate-400">
                {hud.economy.currentLevelXp}/{hud.economy.xpForNextLevel} XP
              </span>
            </div>
            <span className="text-slate-700" aria-hidden="true">
              ·
            </span>
            <div className="flex items-center gap-1.5 font-bold text-amber-400">
              <Coins className="w-3.5 h-3.5" />
              <span>{hud.economy.coins.toLocaleString()} Coins</span>
            </div>
          </div>
        </div>

        {activeTab === 'briefing' ? (
          /* Main 2-Column Tactical Briefing Body */
          <div className="mt-4 grid grid-cols-1 lg:grid-cols-[1fr_344px] gap-6 items-start">
            {/* LEFT: Narrative Dossier, Force Profile, Objectives & Persistent Loadout */}
            <div className="flex flex-col gap-4">
              {/* Location + Persisted Completion Record */}
              <div className="flex flex-wrap items-center justify-between gap-2 text-xs font-mono-tabular">
                <span className="flex items-center gap-1.5 text-slate-300">
                  <MapPin
                    className={`w-3.5 h-3.5 ${
                      isArctic ? 'text-sky-400' : isDesert ? 'text-orange-400' : 'text-amber-400'
                    }`}
                  />
                  <span>{hud.missionLocation}</span>
                </span>
                {hud.progress.completed ? (
                  <span className="flex items-center gap-1.5 text-emerald-400 font-bold">
                    <Trophy className="w-3.5 h-3.5" />
                    <span>
                      CLEARED ({hud.progress.completions}x)
                      {hud.progress.bestTimeSeconds !== null
                        ? ` · Best ${formatTime(hud.progress.bestTimeSeconds)}`
                        : ''}
                      {hud.progress.bestKillstreak > 0 ? ` · ${hud.progress.bestKillstreak} Streak` : ''}
                    </span>
                  </span>
                ) : (
                  <span className="text-slate-500">
                    {hud.progress.bestKillstreak > 0
                      ? `Best Streak: ${hud.progress.bestKillstreak}`
                      : 'Status: Uncompleted'}
                  </span>
                )}
              </div>

              {/* Operational Narrative */}
              <div>
                <div className="flex items-center justify-between gap-2">
                  <div className="text-[11px] font-mono-tabular font-bold uppercase tracking-wider text-slate-400">
                    Mission Briefing · Overlord Intel
                  </div>
                  <button
                    type="button"
                    disabled={muted}
                    onClick={togglePlayback}
                    className={`flex items-center gap-1.5 rounded border px-2 py-0.5 text-[10px] font-mono-tabular font-bold transition-colors whitespace-nowrap disabled:opacity-45 disabled:cursor-not-allowed ${
                      isPlayingNarrative
                        ? 'bg-amber-500/20 border-amber-400/80 text-amber-300 hover:bg-amber-500/30'
                        : 'bg-slate-900 border-slate-700 text-slate-300 hover:border-amber-400/70 hover:text-white'
                    }`}
                  >
                    {isPlayingNarrative ? (
                      <>
                        <Square className="w-2.5 h-2.5 fill-current" />
                        <span>Stop Briefing Audio</span>
                      </>
                    ) : (
                      <>
                        <Radio className="w-3 h-3 text-amber-400" />
                        <span>Play Briefing Audio</span>
                      </>
                    )}
                  </button>
                </div>
                <p className="mt-1.5 text-sm text-slate-200 leading-relaxed">
                  {hud.missionNarrative}
                </p>
              </div>

              {/* Hostile Force Profile */}
              <div className="grid grid-cols-3 gap-3">
                <div className="rounded-lg bg-slate-900/90 border border-slate-800 px-3.5 py-2.5">
                  <div className="text-[11px] font-mono-tabular text-slate-400">INFANTRY</div>
                  <div className="mt-0.5 font-display text-sm font-bold text-white">
                    {hud.forceProfile.infantryTitle}
                  </div>
                  <div className="text-[11px] text-rose-400">{hud.forceProfile.infantrySub}</div>
                </div>
                <div className="rounded-lg bg-slate-900/90 border border-slate-800 px-3.5 py-2.5">
                  <div className="text-[11px] font-mono-tabular text-slate-400">AIR SUPPORT</div>
                  <div className="mt-0.5 font-display text-sm font-bold text-white">
                    {hud.forceProfile.airTitle}
                  </div>
                  <div className="text-[11px] text-amber-400">{hud.forceProfile.airSub}</div>
                </div>
                <div className="rounded-lg bg-slate-900/90 border border-slate-800 px-3.5 py-2.5">
                  <div className="text-[11px] font-mono-tabular text-slate-400">FORTIFICATIONS</div>
                  <div className="mt-0.5 font-display text-sm font-bold text-white">
                    {hud.forceProfile.fortTitle}
                  </div>
                  <div className="text-[11px] text-sky-400">{hud.forceProfile.fortSub}</div>
                </div>
              </div>

              {/* Sequential Mission Objectives */}
              <div>
                <div className="flex flex-wrap items-center justify-between gap-2 text-[11px] font-mono-tabular font-bold uppercase tracking-wider text-slate-400">
                  <span className="flex items-center gap-1.5">
                    <Target className="w-3.5 h-3.5 text-amber-400" />
                    Primary Objectives
                  </span>
                  <span>{hud.routeSummary}</span>
                </div>
                <div className="mt-2 grid grid-cols-1 sm:grid-cols-2 gap-2.5">
                  {hud.objectives.map((obj, idx) => (
                    <div
                      key={obj.id}
                      className="rounded-lg bg-slate-900/80 border border-slate-800 px-3.5 py-2.5"
                    >
                      <div className="flex items-center justify-between text-[10px] font-mono-tabular">
                        <span
                          className={`font-bold ${
                            isArctic ? 'text-sky-400' : isDesert ? 'text-orange-400' : 'text-amber-400'
                          }`}
                        >
                          0{idx + 1} · {obj.sectorTag}
                        </span>
                        <span className="text-slate-500">PRIMARY</span>
                      </div>
                      <div className="mt-0.5 font-display text-sm font-bold text-white">
                        {obj.title}
                      </div>
                      <div className="mt-0.5 text-xs text-slate-400">{obj.detail}</div>
                    </div>
                  ))}
                </div>
              </div>

              {/* Persistent Unlocked Loadout Strip (click any weapon to customize in Armory) */}
              <div className="rounded-lg bg-slate-900/80 border border-slate-800 px-3.5 py-2.5">
                <div className="flex items-center justify-between text-[11px] font-mono-tabular mb-2">
                  <span className="font-bold text-slate-300 uppercase tracking-wide">
                    Saved Armory Loadout ({hud.progress.unlockedWeapons.length}/6 Unlocked)
                  </span>
                  <button
                    type="button"
                    onClick={() => setActiveTab('armory')}
                    className="text-sky-400 hover:text-sky-300 font-bold flex items-center gap-1 transition-colors"
                  >
                    <Wrench className="w-3 h-3" />
                    <span>Customize Mods</span>
                  </button>
                </div>
                <div className="flex flex-wrap items-center gap-1.5">
                  {WEAPON_ORDER.map((wId) => {
                    const spec = WEAPON_SPECS[wId];
                    const unlocked = hud.progress.unlockedWeapons.includes(wId);
                    const cfg = attachmentMap[wId] ?? createEmptyLoadout();
                    const modCount =
                      (cfg.muzzle !== 'none' ? 1 : 0) +
                      (cfg.optic !== 'none' ? 1 : 0) +
                      (cfg.magazine !== 'none' ? 1 : 0);
                    return (
                      <button
                        key={wId}
                        type="button"
                        onClick={() => openWeaponInArmory(wId)}
                        className={`inline-flex items-center gap-1 px-2 py-0.5 rounded border text-[11px] font-mono-tabular transition-colors ${
                          unlocked
                            ? 'bg-slate-950 border-emerald-500/50 text-slate-100 hover:border-sky-400'
                            : 'bg-slate-950/50 border-slate-800 text-slate-500 hover:border-slate-700'
                        }`}
                      >
                        {unlocked ? (
                          <CheckCircle2 className="w-3 h-3 text-emerald-400" />
                        ) : (
                          <Lock className="w-2.5 h-2.5 text-slate-600" />
                        )}
                        <span>{spec.shortLabel}</span>
                        {modCount > 0 && (
                          <span className="text-[10px] font-bold text-sky-400">+{modCount}</span>
                        )}
                      </button>
                    );
                  })}
                </div>
              </div>

              {/* Controls Strip */}
              <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 border-t border-slate-800 pt-3.5 text-xs">
                <div>
                  <div className="font-mono-tabular font-bold text-white">W A S D · Shift</div>
                  <div className="mt-0.5 text-slate-400">Move · Sprint · C Crouch</div>
                </div>
                <div>
                  <div className="font-mono-tabular font-bold text-white">E · G · V</div>
                  <div className="mt-0.5 text-slate-400">Grapple · Gear · Squad Ping</div>
                </div>
                <div>
                  <div className="font-mono-tabular font-bold text-white">7 8 9 / B</div>
                  <div className="mt-0.5 text-slate-400">Killstreaks: UAV · Ammo · Surge</div>
                </div>
                <div>
                  <div className="font-mono-tabular font-bold text-white">1–6 · I · Space</div>
                  <div className="mt-0.5 text-slate-400">Weapons · Inspect · Jetpack</div>
                </div>
              </div>
            </div>

            {/* RIGHT: Tactical Satellite Blueprint */}
            <div className="rounded-xl bg-slate-900/90 border border-slate-800 p-3.5 flex flex-col">
              <div className="flex items-center justify-between text-[11px] font-mono-tabular mb-2">
                <span className="font-bold text-slate-100 uppercase tracking-wide flex items-center gap-1.5">
                  <Shield
                    className={`w-3.5 h-3.5 ${
                      isArctic ? 'text-sky-400' : isDesert ? 'text-orange-400' : 'text-amber-400'
                    }`}
                  />
                  {isDesert
                    ? 'Sunbreaker Citadel Map (600m)'
                    : isArctic
                      ? 'Severny-9 Basin Map (480m)'
                      : 'Korsak District Map (248m)'}
                </span>
                <span className="text-slate-400">SW → NE</span>
              </div>

              <div className="rounded-lg overflow-hidden bg-slate-950 border border-slate-800 flex justify-center">
                <svg
                  width={svgW}
                  height={svgH}
                  viewBox={`0 0 ${svgW} ${svgH}`}
                  className="w-full max-w-[320px] h-auto block"
                  aria-label="Mission Tactical Map Preview"
                >
                  <rect
                    x={0}
                    y={0}
                    width={svgW}
                    height={svgH}
                    fill={isDesert ? '#19120b' : isArctic ? '#0b1826' : '#08111f'}
                  />
                  {isDesert ? (
                    <rect
                      x={padX}
                      y={toY(14)}
                      width={toW(74)}
                      height={toH(76)}
                      fill="#134e5e"
                      opacity="0.72"
                    />
                  ) : isArctic ? (
                    <rect x={0} y={0} width={svgW} height={24} fill="#15324a" />
                  ) : (
                    <>
                      <rect x={svgW - 22} y={0} width={22} height={svgH} fill="#0c263d" />
                      <rect x={svgW * 0.5} y={0} width={svgW * 0.5} height={24} fill="#0c263d" />
                    </>
                  )}

                  <g stroke={isDesert ? '#33251a' : '#1e293b'} strokeWidth="0.65">
                    {[0.25, 0.5, 0.75].map((f) => (
                      <line key={`v-${f}`} x1={svgW * f} y1={0} x2={svgW * f} y2={svgH} />
                    ))}
                    {[0.25, 0.5, 0.75].map((f) => (
                      <line key={`h-${f}`} x1={0} y1={svgH * f} x2={svgW} y2={svgH * f} />
                    ))}
                  </g>

                  <rect
                    x={padX}
                    y={padY}
                    width={innerW}
                    height={innerH}
                    fill={isDesert ? '#231910' : isArctic ? '#132234' : '#0f172a'}
                    stroke={isDesert ? '#57412e' : '#334155'}
                    strokeWidth="1"
                  />

                  {isDesert && (
                    <rect
                      x={padX}
                      y={toY(24)}
                      width={toW(138)}
                      height={toH(56)}
                      fill="#0f4c5c"
                      opacity="0.58"
                    />
                  )}

                  {rects
                    .filter((r) => r.kind === 'road' || r.kind === 'lz')
                    .map((r, i) => (
                      <rect
                        key={`rd-${i}`}
                        x={toX(r.minX)}
                        y={toY(r.minZ)}
                        width={Math.max(1.5, toW(r.maxX - r.minX))}
                        height={Math.max(1.5, toH(r.maxZ - r.minZ))}
                        fill={
                          r.kind === 'lz'
                            ? '#064e3b'
                            : isDesert
                              ? '#4a3a2a'
                              : isArctic
                                ? '#2c4257'
                                : '#263143'
                        }
                        stroke={r.kind === 'lz' ? '#10b981' : 'none'}
                        strokeWidth={r.kind === 'lz' ? '1.3' : '0'}
                      />
                    ))}

                  {rects
                    .filter((r) => r.kind === 'building' || r.kind === 'elevated')
                    .map((r, i) => (
                      <rect
                        key={`bl-${i}`}
                        x={toX(r.minX)}
                        y={toY(r.minZ)}
                        width={Math.max(1.5, toW(r.maxX - r.minX))}
                        height={Math.max(1.5, toH(r.maxZ - r.minZ))}
                        fill={
                          r.kind === 'building'
                            ? isDesert
                              ? '#382a1e'
                              : isArctic
                                ? '#1e2f42'
                                : '#1a2332'
                            : isDesert
                              ? '#5c4734'
                              : '#334155'
                        }
                        stroke={isDesert ? '#785d44' : '#475569'}
                        strokeWidth="0.6"
                      />
                    ))}

                  {ramps.map((r, i) => (
                    <rect
                      key={`rm-${i}`}
                      x={toX(r.minX)}
                      y={toY(r.minZ)}
                      width={Math.max(1.5, toW(r.maxX - r.minX))}
                      height={Math.max(1.5, toH(r.maxZ - r.minZ))}
                      fill="#b45309"
                      fillOpacity="0.8"
                    />
                  ))}

                  {rects
                    .filter((r) => r.kind === 'cover' || r.kind === 'wall')
                    .map((r, i) => (
                      <rect
                        key={`cv-${i}`}
                        x={toX(r.minX)}
                        y={toY(r.minZ)}
                        width={Math.max(1.2, toW(r.maxX - r.minX))}
                        height={Math.max(1.2, toH(r.maxZ - r.minZ))}
                        fill={r.kind === 'wall' ? '#64748b' : '#475569'}
                      />
                    ))}

                  {tacticalMarkers.length > 1 && (
                    <polyline
                      points={routePoints}
                      fill="none"
                      stroke={isDesert ? '#fb923c' : isArctic ? '#38bdf8' : '#f59e0b'}
                      strokeWidth="1.7"
                      strokeDasharray="4 3"
                      opacity="0.9"
                    />
                  )}

                  {hud.minimapLayout.alliedSpawn && (
                    <circle
                      cx={toX(hud.minimapLayout.alliedSpawn.x)}
                      cy={toY(hud.minimapLayout.alliedSpawn.z)}
                      r={9}
                      fill="none"
                      stroke="#38bdf8"
                      strokeWidth="1"
                      strokeDasharray="2 2"
                      opacity="0.7"
                    />
                  )}
                  {hud.minimapLayout.hostileSpawn && (
                    <circle
                      cx={toX(hud.minimapLayout.hostileSpawn.x)}
                      cy={toY(hud.minimapLayout.hostileSpawn.z)}
                      r={9}
                      fill="none"
                      stroke="#f43f5e"
                      strokeWidth="1"
                      strokeDasharray="2 2"
                      opacity="0.7"
                    />
                  )}

                  {tacticalMarkers.map((m) => {
                    const mx = toX(m.x);
                    const my = toY(m.z);
                    const color =
                      m.kind === 'insert'
                        ? '#38bdf8'
                        : m.kind === 'extract'
                          ? '#10b981'
                          : m.kind === 'supply'
                            ? '#a78bfa'
                            : '#f59e0b';
                    const flipLeft = mx > svgW * 0.54;
                    const boxW = Math.min(132, m.label.length * 4.2 + 8);
                    const boxX = flipLeft ? -boxW - 7 : 7;
                    return (
                      <g key={m.id} transform={`translate(${mx}, ${my})`}>
                        <rect
                          x={-3.8}
                          y={-3.8}
                          width={7.6}
                          height={7.6}
                          transform="rotate(45)"
                          fill={color}
                          stroke="#020617"
                          strokeWidth="1.2"
                        />
                        <rect
                          x={boxX}
                          y={-6.5}
                          width={boxW}
                          height={12.5}
                          rx={2}
                          fill="rgba(2, 6, 23, 0.88)"
                          stroke="rgba(51, 65, 85, 0.85)"
                          strokeWidth="0.6"
                        />
                        <text
                          x={boxX + 4}
                          y={2.2}
                          fill={color}
                          fontSize="6.5"
                          fontFamily="JetBrains Mono, monospace"
                          fontWeight="700"
                        >
                          {m.label}
                        </text>
                      </g>
                    );
                  })}
                </svg>
              </div>

              <div className="mt-2.5 flex items-center justify-between text-[10px] font-mono-tabular text-slate-400">
                <span className="flex items-center gap-1">
                  <span className="w-2 h-2 bg-sky-400 rotate-45 inline-block" />
                  Insert
                </span>
                <span className="flex items-center gap-1">
                  <span className="w-2 h-2 bg-amber-400 rotate-45 inline-block" />
                  Objective
                </span>
                <span className="flex items-center gap-1">
                  <span className="w-2 h-2 bg-emerald-400 rotate-45 inline-block" />
                  Extract LZ
                </span>
              </div>
            </div>
          </div>
        ) : activeTab === 'armory' ? (
          /* WEAPON ARMORY / MODULAR GUNSMITH VIEW */
          <div className="mt-4 flex flex-col gap-4">
            {/* Weapon Selector Bar */}
            <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-6 gap-2">
              {WEAPON_ORDER.map((wId) => {
                const spec = WEAPON_SPECS[wId];
                const req = WEAPON_UNLOCK_REQUIREMENTS[wId];
                const unlocked = hud.progress.unlockedWeapons.includes(wId);
                const isSelected = selectedWeapon === wId;
                const cfg = attachmentMap[wId] ?? createEmptyLoadout();
                const modCount =
                  (cfg.muzzle !== 'none' ? 1 : 0) +
                  (cfg.optic !== 'none' ? 1 : 0) +
                  (cfg.magazine !== 'none' ? 1 : 0);
                return (
                  <button
                    key={wId}
                    type="button"
                    onClick={() => setSelectedWeapon(wId)}
                    className={`rounded-lg border px-3 py-2 text-left transition-colors ${
                      isSelected
                        ? 'bg-slate-900 border-sky-400 text-white'
                        : unlocked
                          ? 'bg-slate-900/65 border-slate-800 text-slate-300 hover:border-slate-600'
                          : 'bg-slate-950/75 border-slate-800/70 text-slate-400 hover:border-slate-700'
                    }`}
                  >
                    <div className="flex items-center justify-between text-[10px] font-mono-tabular">
                      <span className="text-slate-400">SLOT {spec.slot}</span>
                      {unlocked ? (
                        modCount > 0 ? (
                          <span className="text-sky-400 font-bold">{modCount}/3</span>
                        ) : (
                          <span className="text-emerald-400">READY</span>
                        )
                      ) : (
                        <span className="text-amber-400 font-bold">
                          {req.requiredXpLevel ? `LV ${req.requiredXpLevel}` : `${req.coinCost}c`}
                        </span>
                      )}
                    </div>
                    <div className="mt-0.5 font-display text-sm font-bold truncate">
                      {spec.shortLabel}
                    </div>
                    <div className="text-[10px] font-mono-tabular text-slate-400 truncate">
                      {unlocked ? spec.caliber : `${req.coinCost} Coins`}
                    </div>
                  </button>
                );
              })}
            </div>

            {/* 2-Column Gunsmith Bench: Attachment Slots + Live Ballistic Telemetry */}
            <div className="grid grid-cols-1 lg:grid-cols-[1fr_320px] gap-5 items-start">
              {/* LEFT: Muzzle / Optic / Magazine Slot Cards */}
              <div className="flex flex-col gap-3">
                {!selectedUnlocked && (
                  <div className="rounded-lg bg-amber-500/10 border border-amber-500/40 px-4 py-3 text-xs text-amber-100 flex flex-wrap items-center justify-between gap-3">
                    <div className="flex items-start gap-2.5">
                      <Lock className="w-4 h-4 text-amber-400 shrink-0 mt-0.5" />
                      <div>
                        <div className="font-semibold text-white">
                          {selectedSpec.name} is locked
                        </div>
                        <div className="text-amber-200/85 mt-0.5">
                          {selectedUnlockReq.unlockHint}
                          {selectedUnlockReq.requiredXpLevel !== null && (
                            <span className="text-sky-300">
                              {' '}
                              · Currently Level {hud.economy.level}
                            </span>
                          )}
                        </div>
                      </div>
                    </div>
                    {selectedUnlockReq.coinCost > 0 && (
                      <button
                        type="button"
                        disabled={hud.economy.coins < selectedUnlockReq.coinCost}
                        onClick={() => onPurchaseWeapon(selectedWeapon)}
                        className="px-3.5 py-2 rounded-lg bg-amber-500 hover:bg-amber-400 disabled:bg-slate-800 disabled:text-slate-500 text-slate-950 font-display font-bold text-xs flex items-center gap-1.5 transition-colors whitespace-nowrap"
                      >
                        <Coins className="w-3.5 h-3.5" />
                        <span>Unlock ({selectedUnlockReq.coinCost} Coins)</span>
                      </button>
                    )}
                  </div>
                )}

                {ATTACHMENT_SLOTS.map(({ slot, label }) => {
                  const options = getSlotOptions(selectedWeapon, slot);
                  const currentId = selectedLoadout[slot];
                  return (
                    <div
                      key={slot}
                      className="rounded-xl bg-slate-900/75 border border-slate-800 p-3"
                    >
                      <div className="flex items-center justify-between text-[11px] font-mono-tabular mb-2">
                        <span className="font-bold uppercase tracking-wider text-slate-300">
                          {label} Slot
                        </span>
                        <span className="text-slate-500">
                          {options.length} Compatible Options
                        </span>
                      </div>
                      <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-2">
                        {options.map((opt) => {
                          const equipped = currentId === opt.id;
                          const isSpecial = Boolean(opt.isSpecial && opt.coinCost);
                          const ownedMod =
                            !isSpecial ||
                            hud.economy.unlockedSpecialAttachments.includes(opt.id);
                          const canAffordMod =
                            !opt.coinCost || hud.economy.coins >= opt.coinCost;

                          const handleClickAttachment = () => {
                            if (!selectedUnlocked) return;
                            if (!ownedMod) {
                              onPurchaseSpecialAttachment(opt.id, selectedWeapon, slot);
                            } else {
                              onSetWeaponAttachment(selectedWeapon, slot, opt.id);
                            }
                          };

                          return (
                            <button
                              key={opt.id}
                              type="button"
                              disabled={!selectedUnlocked || (!ownedMod && !canAffordMod)}
                              onClick={handleClickAttachment}
                              className={`rounded-lg border p-2.5 text-left transition-colors disabled:opacity-50 disabled:cursor-not-allowed ${
                                equipped
                                  ? 'bg-slate-950 border-sky-400 text-white'
                                  : isSpecial && !ownedMod
                                    ? 'bg-amber-950/20 border-amber-500/45 text-slate-200 hover:border-amber-400'
                                    : 'bg-slate-950/60 border-slate-800 text-slate-300 hover:border-slate-600'
                              }`}
                            >
                              <div className="flex items-center justify-between gap-1">
                                <span className="font-display text-xs font-bold truncate">
                                  {opt.name}
                                </span>
                                {equipped ? (
                                  <CheckCircle2 className="w-3.5 h-3.5 text-sky-400 shrink-0" />
                                ) : isSpecial && !ownedMod ? (
                                  <span className="text-[10px] font-mono-tabular font-bold text-amber-400 whitespace-nowrap">
                                    {opt.coinCost}c
                                  </span>
                                ) : isSpecial ? (
                                  <Sparkles className="w-3 h-3 text-amber-400 shrink-0" />
                                ) : null}
                              </div>
                              <div className="mt-1 space-y-0.5 text-[10px] font-mono-tabular leading-tight">
                                {opt.pros.slice(0, 2).map((pro) => (
                                  <div key={pro} className="text-emerald-400 truncate">
                                    + {pro}
                                  </div>
                                ))}
                                {opt.cons.slice(0, 1).map((con) => (
                                  <div key={con} className="text-rose-400/90 truncate">
                                    - {con}
                                  </div>
                                ))}
                              </div>
                              {isSpecial && !ownedMod && (
                                <div className="mt-1.5 pt-1 border-t border-amber-500/25 text-[10px] font-mono-tabular font-semibold text-amber-300">
                                  {canAffordMod
                                    ? `Special · Unlock for ${opt.coinCost} Coins`
                                    : `Special · Need ${opt.coinCost} Coins`}
                                </div>
                              )}
                            </button>
                          );
                        })}
                      </div>
                    </div>
                  );
                })}
              </div>

              {/* RIGHT: Live Ballistic Telemetry Card */}
              <div className="rounded-xl bg-slate-900/90 border border-slate-800 p-4 flex flex-col gap-3">
                <div className="flex items-start justify-between gap-2 border-b border-slate-800 pb-3">
                  <div>
                    <div className="text-[10px] font-mono-tabular uppercase tracking-wider text-slate-400">
                      Ballistic Telemetry
                    </div>
                    <div className="font-display text-lg font-bold text-white leading-tight">
                      {selectedSpec.name}
                    </div>
                    <div className="text-xs font-mono-tabular text-slate-400">
                      {selectedSpec.caliber} · {selectedSpec.fireMode === 'auto' ? 'Full-Auto' : 'Precision'}
                    </div>
                  </div>
                  {modStats.suppressed && (
                    <span className="px-2 py-0.5 rounded bg-sky-500/20 border border-sky-400/50 text-[10px] font-mono-tabular font-bold text-sky-300">
                      SUPPRESSED
                    </span>
                  )}
                </div>

                {/* Equipped Attachment Tags */}
                <div className="flex flex-wrap items-center gap-1.5 min-h-[22px]">
                  {modStats.attachmentTags.length > 0 ? (
                    modStats.attachmentTags.map((tag) => (
                      <span
                        key={tag}
                        className="px-2 py-0.5 rounded bg-slate-950 border border-sky-500/45 text-[10px] font-mono-tabular font-bold text-sky-300"
                      >
                        {tag}
                      </span>
                    ))
                  ) : (
                    <span className="text-[11px] font-mono-tabular text-slate-500">
                      Factory Configuration (No Mods)
                    </span>
                  )}
                </div>

                {/* Live Base vs Modified Stat Rows */}
                <div className="space-y-2.5 text-xs font-mono-tabular">
                  <div className="flex items-center justify-between">
                    <span className="text-slate-400">Damage / Shot</span>
                    <span
                      className={
                        modStats.damage < baseStats.damage
                          ? 'text-rose-400 font-bold'
                          : 'text-white font-bold'
                      }
                    >
                      {modStats.damage}
                      {selectedSpec.bulletsPerShot > 1 ? ` ×${selectedSpec.bulletsPerShot}` : ''}
                      {modStats.damage !== baseStats.damage && (
                        <span className="text-slate-500 font-normal ml-1">
                          ({baseStats.damage})
                        </span>
                      )}
                    </span>
                  </div>

                  <div className="flex items-center justify-between">
                    <span className="text-slate-400">Magazine / Reserve</span>
                    <span
                      className={
                        modStats.magSize > baseStats.magSize
                          ? 'text-emerald-400 font-bold'
                          : 'text-white font-bold'
                      }
                    >
                      {modStats.magSize} / {modStats.startReserve}
                      {modStats.magSize !== baseStats.magSize && (
                        <span className="text-slate-500 font-normal ml-1">
                          ({baseStats.magSize}/{baseStats.startReserve})
                        </span>
                      )}
                    </span>
                  </div>

                  <div className="flex items-center justify-between">
                    <span className="text-slate-400">Reload Time</span>
                    <span
                      className={
                        modStats.reloadTime < baseStats.reloadTime
                          ? 'text-emerald-400 font-bold'
                          : modStats.reloadTime > baseStats.reloadTime
                            ? 'text-amber-400 font-bold'
                            : 'text-white font-bold'
                      }
                    >
                      {modStats.reloadTime.toFixed(2)}s
                      {modStats.reloadTime !== baseStats.reloadTime && (
                        <span className="text-slate-500 font-normal ml-1">
                          ({baseStats.reloadTime.toFixed(2)}s)
                        </span>
                      )}
                    </span>
                  </div>

                  <div className="flex items-center justify-between">
                    <span className="text-slate-400">Recoil Kick</span>
                    <span
                      className={
                        modStats.recoilForce < baseStats.recoilForce
                          ? 'text-emerald-400 font-bold'
                          : 'text-white font-bold'
                      }
                    >
                      {Math.round(modStats.recoilForce * 100)}
                      {modStats.recoilForce !== baseStats.recoilForce && (
                        <span className="text-slate-500 font-normal ml-1">
                          ({Math.round(baseStats.recoilForce * 100)})
                        </span>
                      )}
                    </span>
                  </div>

                  <div className="flex items-center justify-between">
                    <span className="text-slate-400">ADS Spread / Zoom</span>
                    <span
                      className={
                        modAdsSpread < baseAdsSpread || modZoom > baseZoom
                          ? 'text-emerald-400 font-bold'
                          : 'text-white font-bold'
                      }
                    >
                      {modAdsSpread.toFixed(2)}° · {modZoom.toFixed(1)}×
                    </span>
                  </div>

                  <div className="flex items-center justify-between pt-2 border-t border-slate-800">
                    <span className="text-slate-400">Gunfire Alert Range</span>
                    <span
                      className={
                        modStats.alertRadius < baseStats.alertRadius
                          ? 'text-sky-400 font-bold'
                          : modStats.alertRadius > baseStats.alertRadius
                            ? 'text-amber-400 font-bold'
                            : 'text-white font-bold'
                      }
                    >
                      {modStats.alertRadius}m
                      {modStats.alertRadius !== baseStats.alertRadius && (
                        <span className="text-slate-500 font-normal ml-1">
                          ({baseStats.alertRadius}m)
                        </span>
                      )}
                    </span>
                  </div>
                </div>

                <div className="pt-2 border-t border-slate-800 flex items-center justify-between gap-2">
                  <span className="text-[10px] text-slate-400 leading-snug">
                    Mounted live on 3D viewmodel & saved to profile.
                  </span>
                  {selectedUnlocked && modStats.attachmentTags.length > 0 && (
                    <button
                      type="button"
                      onClick={resetSelectedWeaponMods}
                      className="px-2.5 py-1 rounded bg-slate-950 border border-slate-700 hover:border-rose-400/70 text-[10px] font-mono-tabular text-slate-300 hover:text-rose-300 whitespace-nowrap transition-colors"
                    >
                      Strip Mods
                    </button>
                  )}
                </div>
              </div>
            </div>
          </div>
        ) : (
          /* OPERATOR SKILLS & XP UNLOCK TRACK */
          <div className="mt-4 flex flex-col gap-4">
            <div className="rounded-xl bg-slate-900/75 border border-slate-800 px-4 py-3 flex flex-wrap items-center justify-between gap-3 text-xs">
              <div>
                <div className="font-display text-sm font-bold text-white">
                  XP Rank &amp; Automatic Weapon Unlocks
                </div>
                <div className="mt-0.5 text-slate-400">
                  Earn XP from kills, headshots, objectives, and matches. Leveling up automatically
                  unlocks field weapons in your arsenal.
                </div>
              </div>
              <div className="flex flex-wrap items-center gap-3 font-mono-tabular text-[11px]">
                <span className={hud.economy.level >= 2 ? 'text-emerald-400 font-bold' : 'text-slate-400'}>
                  LV 2 · MP7-X
                </span>
                <span className="text-slate-700">·</span>
                <span className={hud.economy.level >= 3 ? 'text-emerald-400 font-bold' : 'text-slate-400'}>
                  LV 3 · M24 Sniper
                </span>
                <span className="text-slate-700">·</span>
                <span className={hud.economy.level >= 4 ? 'text-emerald-400 font-bold' : 'text-slate-400'}>
                  LV 4 · M32 Launcher
                </span>
              </div>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
              {SKILL_ORDER.map((skillId) => {
                const skill = SKILL_CATALOG[skillId];
                const unlocked = hud.economy.unlockedSkills.includes(skillId);
                const canAfford = hud.economy.coins >= skill.coinCost;
                return (
                  <div
                    key={skillId}
                    className={`rounded-xl border p-4 flex flex-col justify-between gap-4 ${
                      unlocked
                        ? 'bg-emerald-950/20 border-emerald-500/45'
                        : 'bg-slate-900/75 border-slate-800'
                    }`}
                  >
                    <div>
                      <div className="flex items-center justify-between gap-2">
                        <span className="font-display text-base font-bold text-white">
                          {skill.name}
                        </span>
                        {unlocked ? (
                          <span className="text-xs font-mono-tabular font-bold text-emerald-400 flex items-center gap-1 whitespace-nowrap">
                            <CheckCircle2 className="w-3.5 h-3.5" />
                            <span>Active</span>
                          </span>
                        ) : (
                          <span className="text-xs font-mono-tabular font-bold text-amber-400 whitespace-nowrap">
                            {skill.coinCost} Coins
                          </span>
                        )}
                      </div>
                      <div className="mt-1 text-xs font-mono-tabular text-sky-300">
                        {skill.effectLabel}
                      </div>
                      <p className="mt-2 text-xs text-slate-400 leading-relaxed">
                        {skill.summary}
                      </p>
                    </div>

                    <div className="pt-3 border-t border-slate-800/80 flex items-center justify-between">
                      <span className="text-[11px] font-mono-tabular uppercase text-slate-500">
                        {skill.category}
                      </span>
                      {unlocked ? (
                        <span className="text-xs font-medium text-emerald-300">
                          Equipped in all modes
                        </span>
                      ) : (
                        <button
                          type="button"
                          disabled={!canAfford}
                          onClick={() => onPurchaseSkill(skillId)}
                          className="px-3.5 py-1.5 rounded-lg bg-amber-500 hover:bg-amber-400 disabled:bg-slate-800 disabled:text-slate-500 text-slate-950 font-display font-bold text-xs flex items-center gap-1.5 transition-colors whitespace-nowrap"
                        >
                          <Coins className="w-3.5 h-3.5" />
                          <span>Unlock Skill</span>
                        </button>
                      )}
                    </div>
                  </div>
                );
              })}
            </div>
          </div>
        )}

        {/* Footer Action Bar */}
        <div className="mt-5 pt-4 border-t border-slate-800 flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-center gap-3">
            {hasSavedState && (
              <button
                type="button"
                onClick={onClearProgress}
                className="px-3 py-2 rounded-lg bg-slate-900 hover:bg-slate-800 border border-slate-700 text-xs font-mono-tabular text-slate-400 hover:text-rose-300 flex items-center gap-1.5 transition-colors"
              >
                <RotateCcw className="w-3.5 h-3.5" />
                <span>Reset Save</span>
              </button>
            )}
            <div className="text-xs text-slate-400 hidden sm:block">
              Tactical Intel: <span className="text-sky-300 font-medium">Flank / Flash Shield Guards</span> ·{' '}
              <span className="text-rose-300 font-medium">Smoke / Cover vs Snipers</span>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            {savedCp && (
              <button
                type="button"
                onClick={handleResumeSaved}
                className="px-5 py-3 rounded-lg bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-display text-sm font-bold flex items-center gap-2 transition-colors whitespace-nowrap"
              >
                <Flag className="w-4 h-4" />
                <span>Resume Checkpoint {savedCp.checkpointIndex}</span>
              </button>
            )}
            <button
              type="button"
              onClick={handleDeployStart}
              className={`px-7 py-3 rounded-lg font-display text-base font-bold flex items-center gap-2 transition-colors whitespace-nowrap ${
                isArctic
                  ? 'bg-sky-400 hover:bg-sky-300 text-slate-950'
                  : isDesert
                    ? 'bg-orange-500 hover:bg-orange-400 text-slate-950'
                    : 'bg-amber-500 hover:bg-amber-400 text-slate-950'
              }`}
            >
              <Play className="w-4 h-4 fill-current" />
              <span>Deploy {hud.missionCode}</span>
            </button>
          </div>
        </div>
      </div>
    </div>
  );
};

