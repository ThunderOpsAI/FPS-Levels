import React, { useState } from 'react';
import {
  ArrowRight,
  BarChart3,
  Coins,
  Home,
  LayoutGrid,
  RotateCcw,
  ShieldAlert,
  Trophy,
  Wrench,
  Zap,
} from 'lucide-react';
import type {
  AttachmentId,
  AttachmentSlot,
  EnemyType,
  HudSnapshot,
  SkillId,
  WeaponId,
} from '../game/types';
import { ArmorySkillsPanel } from './ArmorySkillsPanel';

interface MissionSummaryOverlayProps {
  hud: HudSnapshot;
  onRestart: () => void;
  onReturnToBriefing: () => void;
  onBackToStart: () => void;
  onDeployNextMission: () => void;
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
}

function formatMissionTime(seconds: number): string {
  const totalSec = Math.max(0, Math.floor(seconds));
  const m = Math.floor(totalSec / 60);
  const s = totalSec % 60;
  return `${m}:${s.toString().padStart(2, '0')}`;
}

const ARCHETYPE_LABELS: { type: EnemyType; label: string }[] = [
  { type: 'mercenary', label: 'Mercenaries' },
  { type: 'shield_guard', label: 'Shield Guards' },
  { type: 'elite_sniper', label: 'Elite Snipers' },
  { type: 'drone', label: 'Combat Drones' },
  { type: 'turret', label: 'Sentry Turrets' },
];

export const MissionSummaryOverlay: React.FC<MissionSummaryOverlayProps> = ({
  hud,
  onRestart,
  onReturnToBriefing,
  onBackToStart,
  onDeployNextMission,
  onSetWeaponAttachment,
  onPurchaseWeapon,
  onPurchaseSpecialAttachment,
  onPurchaseSkill,
}) => {
  const [activeTab, setActiveTab] = useState<'summary' | 'armory' | 'skills'>('summary');
  const [selectedWeapon, setSelectedWeapon] = useState<WeaponId>(hud.activeWeapon || 'm4a1');

  const isTdmEnd = hud.gameMode === 'tdm' && (hud.phase === 'won' || hud.phase === 'lost');
  const isStoryWin = hud.gameMode === 'story' && hud.phase === 'won';

  if (!isTdmEnd && !isStoryWin) return null;

  const { stats, progress, killstreak } = hud;
  const accuracyPct =
    stats.shotsFired > 0
      ? Math.min(100, Math.round((stats.shotsHit / stats.shotsFired) * 100))
      : 0;

  const renderDebriefTabs = () => (
    <div className="mt-4 flex flex-wrap items-center justify-between gap-3">
      <div className="flex items-center rounded-lg bg-slate-900 border border-slate-800 p-1 text-xs font-mono-tabular">
        <button
          type="button"
          onClick={() => setActiveTab('summary')}
          className={`px-3 py-1.5 rounded-md font-bold flex items-center gap-1.5 transition-colors whitespace-nowrap ${
            activeTab === 'summary'
              ? 'bg-slate-800 text-white border border-slate-700'
              : 'text-slate-400 hover:text-slate-200 border border-transparent'
          }`}
        >
          <BarChart3 className="w-3.5 h-3.5 text-amber-400" />
          <span>Debrief</span>
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('armory')}
          className={`px-3 py-1.5 rounded-md font-bold flex items-center gap-1.5 transition-colors whitespace-nowrap ${
            activeTab === 'armory'
              ? 'bg-slate-800 text-white border border-sky-500/60'
              : 'text-slate-400 hover:text-slate-200 border border-transparent'
          }`}
        >
          <Wrench className="w-3.5 h-3.5 text-sky-400" />
          <span>Loadout &amp; Armory</span>
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('skills')}
          className={`px-3 py-1.5 rounded-md font-bold flex items-center gap-1.5 transition-colors whitespace-nowrap ${
            activeTab === 'skills'
              ? 'bg-slate-800 text-white border border-emerald-500/60'
              : 'text-slate-400 hover:text-slate-200 border border-transparent'
          }`}
        >
          <Zap className="w-3.5 h-3.5 text-emerald-400" />
          <span>Upgrades &amp; Skills</span>
        </button>
      </div>

      <div className="flex items-center gap-3 text-xs font-mono-tabular">
        <span className="font-bold text-sky-300">LV {hud.economy.level}</span>
        <span className="text-slate-700">·</span>
        <span className="flex items-center gap-1 font-bold text-amber-400">
          <Coins className="w-3.5 h-3.5" />
          <span>{hud.economy.coins.toLocaleString()} Coins</span>
        </span>
      </div>
    </div>
  );

  if (isTdmEnd) {
    const won = hud.tdm.winner === 'alpha';
    const draw = hud.tdm.winner === 'draw';
    const kdRatio =
      hud.tdm.playerDeaths > 0
        ? (hud.tdm.playerKills / hud.tdm.playerDeaths).toFixed(2)
        : hud.tdm.playerKills.toFixed(2);
    const difficultyText =
      hud.tdm.difficulty === 'recruit'
        ? 'Recruit Bots'
        : hud.tdm.difficulty === 'veteran'
          ? 'Veteran Bots'
          : 'Standard Bots';

    return (
      <div
        className="fixed inset-0 z-20 flex items-start sm:items-center justify-center p-3 sm:p-6 bg-slate-950/72 overflow-y-auto"
        role="dialog"
        aria-modal="true"
        aria-labelledby="tdm-summary-heading"
      >
        <div
          className={`w-full ${
            activeTab === 'summary' ? 'max-w-2xl' : 'max-w-5xl'
          } rounded-2xl bg-slate-950/96 border border-slate-700/80 p-5 sm:p-8 shadow-2xl my-2 sm:my-0`}
        >
          <div className="flex items-start gap-4">
            <div
              className={`w-12 h-12 rounded-xl border flex items-center justify-center shrink-0 mt-0.5 ${
                won
                  ? 'bg-sky-500/15 border-sky-400/40 text-sky-400'
                  : draw
                    ? 'bg-amber-500/15 border-amber-400/40 text-amber-400'
                    : 'bg-rose-500/15 border-rose-500/40 text-rose-400'
              }`}
            >
              {won ? <Trophy className="w-6 h-6" /> : <ShieldAlert className="w-6 h-6" />}
            </div>
            <div>
              <div className="flex flex-wrap items-center gap-2 text-xs font-mono-tabular text-slate-400">
                <span className="text-sky-400 font-semibold">Team Deathmatch · Debrief</span>
                <span aria-hidden="true">·</span>
                <span>{hud.missionTitle}</span>
                <span aria-hidden="true">·</span>
                <span>{difficultyText}</span>
              </div>
              <h2
                id="tdm-summary-heading"
                className="mt-1 font-display text-2xl sm:text-3xl font-bold tracking-tight text-white"
              >
                {won ? 'Alpha Squad Victory' : draw ? 'Match Draw' : 'Bravo Bots Victory'}
              </h2>
              <p className="mt-1 text-sm text-slate-300">
                Final Score: Alpha {hud.tdm.alphaScore} — Bravo {hud.tdm.bravoScore} (Target{' '}
                {hud.tdm.scoreLimit})
              </p>
            </div>
          </div>

          {renderDebriefTabs()}

          {activeTab === 'summary' ? (
            <>
              <div className="mt-5 grid grid-cols-2 sm:grid-cols-4 gap-5 border-y border-slate-800 py-5">
                <div>
                  <div className="text-xs font-medium text-slate-400">Team Score</div>
                  <div className="mt-1.5 font-display text-3xl font-bold font-mono-tabular leading-none">
                    <span className="text-sky-400">{hud.tdm.alphaScore}</span>
                    <span className="mx-1.5 text-slate-600">-</span>
                    <span className="text-rose-400">{hud.tdm.bravoScore}</span>
                  </div>
                  <div className="mt-1.5 text-xs font-mono-tabular text-slate-400">
                    Alpha vs Bravo
                  </div>
                </div>

                <div>
                  <div className="text-xs font-medium text-slate-400">Your K / D</div>
                  <div className="mt-1.5 font-display text-3xl font-bold font-mono-tabular text-white leading-none">
                    {hud.tdm.playerKills} / {hud.tdm.playerDeaths}
                  </div>
                  <div className="mt-1.5 text-xs font-mono-tabular text-slate-400">
                    {kdRatio} K/D ratio
                  </div>
                </div>

                <div>
                  <div className="text-xs font-medium text-slate-400">Headshots</div>
                  <div className="mt-1.5 font-display text-3xl font-bold font-mono-tabular text-amber-300 leading-none">
                    {stats.headshots}
                  </div>
                  <div className="mt-1.5 text-xs font-mono-tabular text-slate-400">
                    Best streak {killstreak.bestStreak}
                  </div>
                </div>

                <div>
                  <div className="text-xs font-medium text-slate-400">Accuracy</div>
                  <div className="mt-1.5 font-display text-3xl font-bold font-mono-tabular text-emerald-400 leading-none">
                    {accuracyPct}%
                  </div>
                  <div className="mt-1.5 text-xs font-mono-tabular text-slate-400">
                    Time {formatMissionTime(stats.elapsedSeconds)}
                  </div>
                </div>
              </div>

              <div className="mt-5 pb-5 border-b border-slate-800 flex flex-wrap items-center justify-between gap-4 text-xs font-mono-tabular">
                <div className="flex items-center gap-4">
                  <span className="flex items-center gap-1.5 font-bold text-amber-400">
                    <Coins className="w-4 h-4" />
                    <span>+{hud.economy.matchCoinsEarned} Coins</span>
                  </span>
                  <span className="text-slate-600" aria-hidden="true">
                    ·
                  </span>
                  <span className="font-bold text-sky-300">+{hud.economy.matchXpEarned} XP</span>
                </div>
                <div className="flex items-center gap-2.5 text-slate-300">
                  <span className="font-bold text-white">Level {hud.economy.level}</span>
                  <div className="w-24 h-1.5 rounded-full bg-slate-800 overflow-hidden">
                    <div
                      className="h-full bg-sky-400"
                      style={{ width: `${Math.round(hud.economy.levelProgressRatio * 100)}%` }}
                    />
                  </div>
                  <span className="text-slate-400">
                    {hud.economy.currentLevelXp}/{hud.economy.xpForNextLevel} XP
                  </span>
                </div>
              </div>
            </>
          ) : (
            <ArmorySkillsPanel
              hud={hud}
              mode={activeTab}
              selectedWeapon={selectedWeapon}
              onSelectWeapon={setSelectedWeapon}
              onSetWeaponAttachment={onSetWeaponAttachment}
              onPurchaseWeapon={onPurchaseWeapon}
              onPurchaseSpecialAttachment={onPurchaseSpecialAttachment}
              onPurchaseSkill={onPurchaseSkill}
              allWeaponsUnlocked
            />
          )}

          <div className="mt-6 flex flex-wrap items-center justify-between gap-3">
            <button
              type="button"
              onClick={onBackToStart}
              className="px-4 py-2.5 rounded-lg bg-slate-900 hover:bg-slate-800 border border-slate-700 text-slate-200 hover:text-white font-medium text-sm flex items-center gap-2 transition-colors whitespace-nowrap shrink-0"
            >
              <Home className="w-4 h-4" />
              <span>Main Menu</span>
            </button>

            <button
              type="button"
              onClick={onRestart}
              className="px-6 py-2.5 rounded-lg bg-sky-400 hover:bg-sky-300 text-slate-950 font-display font-bold text-sm flex items-center gap-2 transition-colors whitespace-nowrap shrink-0"
            >
              <RotateCcw className="w-4 h-4" />
              <span>Rematch TDM</span>
            </button>
          </div>
        </div>
      </div>
    );
  }

  const headshotRatePct =
    stats.enemiesKilled > 0
      ? Math.min(100, Math.round((stats.headshots / stats.enemiesKilled) * 100))
      : 0;
  const clearancePct =
    stats.totalEnemies > 0
      ? Math.min(100, Math.round((stats.enemiesKilled / stats.totalEnemies) * 100))
      : 100;

  const showNextMission = hud.missionId === 'mission_01' || hud.missionId === 'mission_02';
  const nextMissionLabel =
    hud.missionId === 'mission_01' ? 'Deploy Mission 02' : 'Deploy Mission 03';
  const isArctic = hud.levelTheme === 'arctic';
  const isDesert = hud.levelTheme === 'desert';

  const eliminatedBreakdown = ARCHETYPE_LABELS.map((item) => ({
    ...item,
    count: stats.killsByType[item.type] ?? 0,
  })).filter((item) => item.count > 0);

  return (
    <div
      className="fixed inset-0 z-20 flex items-start sm:items-center justify-center p-3 sm:p-6 bg-slate-950/72 overflow-y-auto"
      role="dialog"
      aria-modal="true"
      aria-labelledby="mission-summary-heading"
    >
      <div
        className={`w-full ${
          activeTab === 'summary' ? 'max-w-2xl' : 'max-w-5xl'
        } rounded-2xl bg-slate-950/96 border border-slate-700/80 p-5 sm:p-8 shadow-2xl my-2 sm:my-0`}
      >
        {/* Header */}
        <div className="flex items-start justify-between gap-4">
          <div className="flex items-start gap-4">
            <div className="w-12 h-12 rounded-xl bg-emerald-500/15 border border-emerald-500/40 flex items-center justify-center text-emerald-400 shrink-0 mt-0.5">
              <Trophy className="w-6 h-6" />
            </div>
            <div>
              <div className="flex flex-wrap items-center gap-2 text-xs font-mono-tabular text-slate-400">
                <span className="text-amber-400 font-semibold">Story Mode · Debrief</span>
                <span aria-hidden="true">·</span>
                <span>{hud.missionCode}</span>
                <span aria-hidden="true">·</span>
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
                {progress.completions > 0 && (
                  <>
                    <span aria-hidden="true">·</span>
                    <span className="text-emerald-400">
                      Cleared {progress.completions}×
                    </span>
                  </>
                )}
              </div>
              <h2
                id="mission-summary-heading"
                className="mt-1 font-display text-2xl sm:text-3xl font-bold tracking-tight text-white [text-wrap:balance]"
              >
                Mission Complete
              </h2>
              <p className="mt-1 text-sm text-slate-300">
                {hud.missionTitle} secured — extraction confirmed at {hud.missionLocation}.
              </p>
            </div>
          </div>
        </div>

        {renderDebriefTabs()}

        {activeTab === 'summary' ? (
          <>
            {/* Primary 4-Metric Performance Summary */}
            <div className="mt-5 grid grid-cols-2 sm:grid-cols-4 gap-5 border-y border-slate-800 py-5">
              <div>
                <div className="text-xs font-medium text-slate-400">Total Kills</div>
                <div className="mt-1.5 font-display text-3xl font-bold font-mono-tabular text-white leading-none">
                  {stats.enemiesKilled}
                  <span className="text-sm font-normal text-slate-500">/{stats.totalEnemies}</span>
                </div>
                <div className="mt-1.5 text-xs font-mono-tabular text-slate-400">
                  {clearancePct}% hostiles cleared
                </div>
              </div>

              <div>
                <div className="text-xs font-medium text-slate-400">Headshots</div>
                <div className="mt-1.5 font-display text-3xl font-bold font-mono-tabular text-amber-300 leading-none">
                  {stats.headshots}
                </div>
                <div className="mt-1.5 text-xs font-mono-tabular text-slate-400">
                  {headshotRatePct}% precision kills
                </div>
              </div>

              <div>
                <div className="text-xs font-medium text-slate-400">Mission Time</div>
                <div className="mt-1.5 font-display text-3xl font-bold font-mono-tabular text-white leading-none">
                  {formatMissionTime(stats.elapsedSeconds)}
                </div>
                <div className="mt-1.5 text-xs font-mono-tabular text-slate-400">
                  {progress.bestTimeSeconds !== null
                    ? `Best ${formatMissionTime(progress.bestTimeSeconds)}`
                    : 'First completion'}
                </div>
              </div>

              <div>
                <div className="text-xs font-medium text-slate-400">Accuracy</div>
                <div className="mt-1.5 font-display text-3xl font-bold font-mono-tabular text-emerald-400 leading-none">
                  {accuracyPct}%
                </div>
                <div className="mt-1.5 text-xs font-mono-tabular text-slate-400">
                  {stats.shotsHit} / {stats.shotsFired} shots hit
                </div>
              </div>
            </div>

            {/* Secondary Tactical Breakdown */}
            <div className="mt-5 grid grid-cols-1 sm:grid-cols-3 gap-5 pb-6 border-b border-slate-800">
              <div>
                <div className="text-xs text-slate-400">Objectives Secured</div>
                <div className="mt-1 font-mono-tabular text-sm font-semibold text-white">
                  {stats.objectivesCompleted} / {stats.totalObjectives} Primary
                </div>
              </div>

              <div>
                <div className="text-xs text-slate-400">Best Killstreak</div>
                <div className="mt-1 font-mono-tabular text-sm font-semibold text-white">
                  {killstreak.bestStreak} consecutive
                  {progress.bestKillstreak > killstreak.bestStreak
                    ? ` · Record ${progress.bestKillstreak}`
                    : ''}
                </div>
              </div>

              <div>
                <div className="text-xs text-slate-400">Rewards Earned</div>
                <div className="mt-1 font-mono-tabular text-sm font-semibold text-amber-400">
                  +{hud.economy.matchCoinsEarned} Coins{' '}
                  <span className="text-sky-300">· +{hud.economy.matchXpEarned} XP</span>
                </div>
                <div className="mt-0.5 text-[11px] font-mono-tabular text-slate-400">
                  Level {hud.economy.level} ({hud.economy.currentLevelXp}/{hud.economy.xpForNextLevel}{' '}
                  XP)
                </div>
              </div>

              {eliminatedBreakdown.length > 0 && (
                <div className="sm:col-span-3 pt-4 border-t border-slate-800/70">
                  <div className="text-xs text-slate-400">Hostiles Neutralized</div>
                  <div className="mt-1.5 flex flex-wrap items-center gap-x-4 gap-y-1 text-xs font-mono-tabular text-slate-200">
                    {eliminatedBreakdown.map((item, idx) => (
                      <React.Fragment key={item.type}>
                        {idx > 0 && (
                          <span className="text-slate-600" aria-hidden="true">
                            ·
                          </span>
                        )}
                        <span>
                          <span className="font-bold text-white">{item.count}</span>{' '}
                          <span className="text-slate-400">{item.label}</span>
                        </span>
                      </React.Fragment>
                    ))}
                  </div>
                </div>
              )}
            </div>
          </>
        ) : (
          <ArmorySkillsPanel
            hud={hud}
            mode={activeTab}
            selectedWeapon={selectedWeapon}
            onSelectWeapon={setSelectedWeapon}
            onSetWeaponAttachment={onSetWeaponAttachment}
            onPurchaseWeapon={onPurchaseWeapon}
            onPurchaseSpecialAttachment={onPurchaseSpecialAttachment}
            onPurchaseSkill={onPurchaseSkill}
          />
        )}

        {/* Footer Actions */}
        <div className="mt-6 flex flex-wrap items-center justify-between gap-3">
          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={onBackToStart}
              className="px-3.5 py-2.5 rounded-lg bg-slate-900 hover:bg-slate-800 border border-slate-700 text-slate-300 hover:text-white font-medium text-sm flex items-center gap-2 transition-colors whitespace-nowrap shrink-0"
            >
              <Home className="w-4 h-4" />
              <span>Main Menu</span>
            </button>
            <button
              type="button"
              onClick={onReturnToBriefing}
              className="px-4 py-2.5 rounded-lg bg-slate-900 hover:bg-slate-800 border border-slate-700 text-slate-200 hover:text-white font-medium text-sm flex items-center gap-2 transition-colors whitespace-nowrap shrink-0"
            >
              <LayoutGrid className="w-4 h-4" />
              <span>Mission Briefing</span>
            </button>
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            <button
              type="button"
              onClick={onRestart}
              className={`px-5 py-2.5 rounded-lg font-display font-bold text-sm flex items-center gap-2 transition-colors whitespace-nowrap shrink-0 ${
                showNextMission
                  ? 'bg-slate-900 hover:bg-slate-800 border border-slate-700 text-slate-200 hover:text-white'
                  : isArctic
                    ? 'bg-sky-400 hover:bg-sky-300 text-slate-950'
                    : isDesert
                      ? 'bg-orange-500 hover:bg-orange-400 text-slate-950'
                      : 'bg-amber-500 hover:bg-amber-400 text-slate-950'
              }`}
            >
              <RotateCcw className="w-4 h-4" />
              <span>Replay Mission</span>
            </button>

            {showNextMission && (
              <button
                type="button"
                onClick={onDeployNextMission}
                className={`px-6 py-2.5 rounded-lg text-slate-950 font-display font-bold text-sm flex items-center gap-2 transition-colors whitespace-nowrap shrink-0 ${
                  hud.missionId === 'mission_01'
                    ? 'bg-sky-400 hover:bg-sky-300'
                    : 'bg-orange-500 hover:bg-orange-400'
                }`}
              >
                <span>{nextMissionLabel}</span>
                <ArrowRight className="w-4 h-4" />
              </button>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};
