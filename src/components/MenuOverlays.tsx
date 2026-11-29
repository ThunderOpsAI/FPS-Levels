import React from 'react';
import {
  ArrowRight,
  Flag,
  LayoutGrid,
  Play,
  RotateCcw,
  ShieldAlert,
  Trophy,
  Volume2,
  VolumeX,
} from 'lucide-react';
import type { HudSnapshot } from '../game/types';

interface MenuOverlaysProps {
  hud: HudSnapshot;
  muted: boolean;
  sensitivity: number;
  onRetryCheckpoint: () => void;
  onResume: () => void;
  onRestart: () => void;
  onReturnToBriefing: () => void;
  onDeployNextMission: () => void;
  onToggleMute: () => void;
  onSensitivityChange: (val: number) => void;
}

function formatTime(seconds: number): string {
  const m = Math.floor(seconds / 60);
  const s = Math.floor(seconds % 60);
  return `${m}:${s.toString().padStart(2, '0')}`;
}

export const MenuOverlays: React.FC<MenuOverlaysProps> = ({
  hud,
  muted,
  sensitivity,
  onRetryCheckpoint,
  onResume,
  onRestart,
  onReturnToBriefing,
  onDeployNextMission,
  onToggleMute,
  onSensitivityChange,
}) => {
  if (hud.phase === 'playing' || hud.phase === 'intro') return null;

  const accuracy =
    hud.stats.shotsFired > 0
      ? Math.min(100, Math.round((hud.stats.shotsHit / hud.stats.shotsFired) * 100))
      : 0;

  if (hud.phase === 'paused') {
    return (
      <div className="fixed inset-0 z-20 flex items-center justify-center p-6 bg-slate-950/68">
        <div className="w-full max-w-md rounded-2xl bg-slate-950/96 border border-slate-700/80 p-7 shadow-2xl">
          <div className="text-xs font-mono-tabular text-amber-400 font-bold">
            FPS LEVELS · {hud.missionCode} · {hud.difficultyLabel}
          </div>
          <h2 className="mt-1 font-display text-2xl font-bold text-white">Mission Paused</h2>
          <p className="mt-1 text-sm text-slate-400">
            {hud.sectorName} · Time{' '}
            <span className="font-mono-tabular text-slate-200">
              {formatTime(hud.stats.elapsedSeconds)}
            </span>{' '}
            · Streak{' '}
            <span className="font-mono-tabular text-amber-300">
              {hud.killstreak.currentStreak}
            </span>
          </p>

          <div className="mt-5 space-y-4 border-y border-slate-800 py-5">
            <div>
              <div className="flex items-center justify-between text-xs text-slate-300">
                <span>Look Sensitivity</span>
                <span className="font-mono-tabular text-white">{sensitivity.toFixed(1)}x</span>
              </div>
              <input
                type="range"
                min={0.4}
                max={2.2}
                step={0.1}
                value={sensitivity}
                onChange={(e) => onSensitivityChange(parseFloat(e.target.value))}
                className="mt-2 w-full accent-amber-400"
              />
            </div>

            <div className="flex items-center justify-between">
              <span className="text-xs text-slate-300">Sound Effects</span>
              <button
                type="button"
                onClick={onToggleMute}
                className="px-3 py-1.5 rounded-md bg-slate-900 border border-slate-700 text-xs font-medium text-slate-200 hover:bg-slate-800 flex items-center gap-1.5"
              >
                {muted ? <VolumeX className="w-3.5 h-3.5" /> : <Volume2 className="w-3.5 h-3.5" />}
                <span>{muted ? 'Muted' : 'Enabled'}</span>
              </button>
            </div>
          </div>

          <div className="mt-6 flex flex-col gap-2.5">
            <div className="flex items-center gap-3">
              <button
                type="button"
                onClick={onResume}
                className="flex-1 py-2.5 px-4 rounded-lg bg-amber-500 hover:bg-amber-400 text-slate-950 font-display font-bold text-sm flex items-center justify-center gap-2 transition-colors"
              >
                <Play className="w-4 h-4 fill-current" />
                <span>Resume</span>
              </button>
              <button
                type="button"
                onClick={onRestart}
                className="py-2.5 px-4 rounded-lg bg-slate-900 hover:bg-slate-800 border border-slate-700 text-slate-200 font-medium text-sm flex items-center justify-center gap-2 transition-colors"
              >
                <RotateCcw className="w-4 h-4" />
                <span>Restart</span>
              </button>
            </div>
            <button
              type="button"
              onClick={onReturnToBriefing}
              className="w-full py-2 px-4 rounded-lg bg-slate-900/70 hover:bg-slate-800 border border-slate-800 text-slate-300 hover:text-white font-medium text-xs flex items-center justify-center gap-2 transition-colors"
            >
              <LayoutGrid className="w-3.5 h-3.5" />
              <span>Mission Briefing & Level Select</span>
            </button>
          </div>
        </div>
      </div>
    );
  }

  const won = hud.phase === 'won';
  const showNextMission = won && hud.missionId === 'mission_01';

  return (
    <div className="fixed inset-0 z-20 flex items-center justify-center p-6 bg-slate-950/68">
      <div className="w-full max-w-lg rounded-2xl bg-slate-950/96 border border-slate-700/80 p-8 shadow-2xl">
        <div className="flex items-center gap-3">
          {won ? (
            <div className="w-11 h-11 rounded-xl bg-emerald-500/15 border border-emerald-500/40 flex items-center justify-center text-emerald-400">
              <Trophy className="w-5 h-5" />
            </div>
          ) : (
            <div className="w-11 h-11 rounded-xl bg-rose-500/15 border border-rose-500/40 flex items-center justify-center text-rose-400">
              <ShieldAlert className="w-5 h-5" />
            </div>
          )}
          <div>
            <div className="text-xs font-mono-tabular text-amber-400 font-bold">
              FPS LEVELS · {hud.missionCode} · {hud.difficultyLabel}
            </div>
            <h2 className="font-display text-3xl font-bold text-white">
              {won ? 'Mission Complete' : 'KIA — Mission Failed'}
            </h2>
            <p className="text-sm text-slate-400">
              {won
                ? `${hud.missionTitle} secured. Extraction successful.`
                : 'Neutralized in action before reaching Extraction LZ.'}
            </p>
          </div>
        </div>

        <div className="mt-6 grid grid-cols-4 gap-3 border-y border-slate-800 py-5">
          <div>
            <div className="text-xs text-slate-400">Time</div>
            <div className="mt-1 font-display text-xl font-bold font-mono-tabular text-white">
              {formatTime(hud.stats.elapsedSeconds)}
            </div>
          </div>
          <div>
            <div className="text-xs text-slate-400">Hostiles</div>
            <div className="mt-1 font-display text-xl font-bold font-mono-tabular text-white">
              {hud.stats.enemiesKilled}/{hud.stats.totalEnemies}
            </div>
          </div>
          <div>
            <div className="text-xs text-slate-400">Accuracy</div>
            <div className="mt-1 font-display text-xl font-bold font-mono-tabular text-white">
              {accuracy}%
            </div>
          </div>
          <div>
            <div className="text-xs text-slate-400">Best Streak</div>
            <div className="mt-1 font-display text-xl font-bold font-mono-tabular text-amber-300">
              {hud.killstreak.bestStreak}
            </div>
          </div>
        </div>

        <div className="mt-6 flex flex-wrap items-center justify-between gap-3">
          <button
            type="button"
            onClick={onReturnToBriefing}
            className="px-4 py-3 rounded-lg bg-slate-900 hover:bg-slate-800 border border-slate-700 text-slate-300 hover:text-white font-medium text-sm flex items-center gap-2 transition-colors"
          >
            <LayoutGrid className="w-4 h-4" />
            <span>Levels</span>
          </button>

          <div className="flex flex-wrap items-center gap-2.5">
            {!won && hud.checkpointReached > 0 && (
              <button
                type="button"
                onClick={onRetryCheckpoint}
                className="px-5 py-3 rounded-lg bg-amber-500 hover:bg-amber-400 text-slate-950 font-display font-bold text-sm flex items-center gap-2 transition-colors"
              >
                <Flag className="w-4 h-4" />
                <span>Retry Checkpoint {hud.checkpointReached}</span>
              </button>
            )}
            <button
              type="button"
              onClick={onRestart}
              className={`px-5 py-3 rounded-lg font-display font-bold text-sm flex items-center gap-2 transition-colors ${
                showNextMission || (!won && hud.checkpointReached > 0)
                  ? 'bg-slate-900 hover:bg-slate-800 border border-slate-700 text-slate-200'
                  : 'bg-amber-500 hover:bg-amber-400 text-slate-950'
              }`}
            >
              <RotateCcw className="w-4 h-4" />
              <span>{won ? `Replay ${hud.missionCode}` : 'Restart Mission'}</span>
            </button>
            {showNextMission && (
              <button
                type="button"
                onClick={onDeployNextMission}
                className="px-5 py-3 rounded-lg bg-sky-400 hover:bg-sky-300 text-slate-950 font-display font-bold text-sm flex items-center gap-2 transition-colors"
              >
                <span>Deploy Mission 02</span>
                <ArrowRight className="w-4 h-4" />
              </button>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};
