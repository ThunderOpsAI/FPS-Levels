import React from 'react';
import { Crosshair, Play, RotateCcw, ShieldAlert, Trophy, Volume2, VolumeX } from 'lucide-react';
import type { HudSnapshot } from '../game/types';

interface MenuOverlaysProps {
  hud: HudSnapshot;
  muted: boolean;
  sensitivity: number;
  onStart: () => void;
  onResume: () => void;
  onRestart: () => void;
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
  onStart,
  onResume,
  onRestart,
  onToggleMute,
  onSensitivityChange,
}) => {
  if (hud.phase === 'playing') return null;

  const accuracy =
    hud.stats.shotsFired > 0
      ? Math.min(100, Math.round((hud.stats.shotsHit / hud.stats.shotsFired) * 100))
      : 0;

  if (hud.phase === 'intro') {
    return (
      <div className="fixed inset-0 z-20 flex items-center justify-center p-6 bg-slate-950/55">
        <div className="w-full max-w-2xl rounded-2xl bg-slate-950/92 border border-slate-700/80 p-8 shadow-2xl">
          <div className="flex items-center justify-between gap-4">
            <div className="flex items-center gap-2.5 text-sky-400">
              <Crosshair className="w-5 h-5" />
              <span className="text-xs font-semibold tracking-wider uppercase">
                Arena Combat Simulation
              </span>
            </div>
            <button
              type="button"
              onClick={onToggleMute}
              className="flex items-center gap-1.5 text-xs font-medium text-slate-300 hover:text-white transition-colors"
            >
              {muted ? <VolumeX className="w-4 h-4" /> : <Volume2 className="w-4 h-4" />}
              <span>{muted ? 'Audio Muted' : 'Audio On'}</span>
            </button>
          </div>

          <h1 className="mt-3 font-display text-4xl sm:text-5xl font-bold tracking-tight text-white">
            FPS Microgame
          </h1>
          <p className="mt-3 text-sm sm:text-base text-slate-300 leading-relaxed max-w-xl">
            Clear the modular sci-fi training arena of patrolling HoverBots and defense Turrets.
            Acquire the Jetpack, Scatter Shotgun, and Charged Disc Launcher across the courtyard and
            elevated catwalks.
          </p>

          <div className="mt-6 grid grid-cols-2 sm:grid-cols-4 gap-3 border-y border-slate-800 py-5 text-xs">
            <div>
              <div className="font-mono-tabular font-bold text-white">W A S D</div>
              <div className="mt-0.5 text-slate-400">Move · Shift Sprint</div>
            </div>
            <div>
              <div className="font-mono-tabular font-bold text-white">Space / C</div>
              <div className="mt-0.5 text-slate-400">Jump · Double-Space Jetpack</div>
            </div>
            <div>
              <div className="font-mono-tabular font-bold text-white">Left / Right Click</div>
              <div className="mt-0.5 text-slate-400">Fire or Charge · Zoom Aim</div>
            </div>
            <div>
              <div className="font-mono-tabular font-bold text-white">1 / 2 / 3 · Scroll</div>
              <div className="mt-0.5 text-slate-400">Switch Weapons · Esc Pause</div>
            </div>
          </div>

          <div className="mt-6 flex flex-wrap items-center justify-between gap-4">
            <div className="text-xs text-slate-400">
              Objective: Eliminate all {hud.totalEnemies} targets · 3 Weapons · Jetpack Flight
            </div>
            <button
              type="button"
              onClick={onStart}
              className="px-7 py-3 rounded-lg bg-sky-500 hover:bg-sky-400 text-slate-950 font-display text-base font-bold flex items-center gap-2 transition-colors whitespace-nowrap"
            >
              <Play className="w-4 h-4 fill-current" />
              <span>Play Mission</span>
            </button>
          </div>
        </div>
      </div>
    );
  }

  if (hud.phase === 'paused') {
    return (
      <div className="fixed inset-0 z-20 flex items-center justify-center p-6 bg-slate-950/65">
        <div className="w-full max-w-md rounded-2xl bg-slate-950/95 border border-slate-700/80 p-7 shadow-2xl">
          <h2 className="font-display text-2xl font-bold text-white">Mission Paused</h2>
          <p className="mt-1 text-sm text-slate-400">
            {hud.enemiesKilled} of {hud.totalEnemies} enemies eliminated · Time{' '}
            <span className="font-mono-tabular text-slate-200">
              {formatTime(hud.stats.elapsedSeconds)}
            </span>
          </p>

          <div className="mt-6 space-y-4 border-y border-slate-800 py-5">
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
                className="mt-2 w-full accent-sky-400"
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

          <div className="mt-6 flex items-center gap-3">
            <button
              type="button"
              onClick={onResume}
              className="flex-1 py-2.5 px-4 rounded-lg bg-sky-500 hover:bg-sky-400 text-slate-950 font-display font-bold text-sm flex items-center justify-center gap-2 transition-colors"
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
        </div>
      </div>
    );
  }

  const won = hud.phase === 'won';
  return (
    <div className="fixed inset-0 z-20 flex items-center justify-center p-6 bg-slate-950/65">
      <div className="w-full max-w-lg rounded-2xl bg-slate-950/95 border border-slate-700/80 p-8 shadow-2xl">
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
            <h2 className="font-display text-3xl font-bold text-white">
              {won ? 'Mission Complete' : 'Mission Failed'}
            </h2>
            <p className="text-sm text-slate-400">
              {won
                ? 'All hostile HoverBots and Turrets neutralized.'
                : 'Your suit integrity dropped to zero.'}
            </p>
          </div>
        </div>

        <div className="mt-6 grid grid-cols-3 gap-4 border-y border-slate-800 py-5">
          <div>
            <div className="text-xs text-slate-400">Mission Time</div>
            <div className="mt-1 font-display text-2xl font-bold font-mono-tabular text-white">
              {formatTime(hud.stats.elapsedSeconds)}
            </div>
          </div>
          <div>
            <div className="text-xs text-slate-400">Targets Cleared</div>
            <div className="mt-1 font-display text-2xl font-bold font-mono-tabular text-white">
              {hud.stats.enemiesKilled} / {hud.stats.totalEnemies}
            </div>
          </div>
          <div>
            <div className="text-xs text-slate-400">Hit Accuracy</div>
            <div className="mt-1 font-display text-2xl font-bold font-mono-tabular text-white">
              {accuracy}%
            </div>
          </div>
        </div>

        <div className="mt-6 flex justify-end">
          <button
            type="button"
            onClick={onRestart}
            className="px-6 py-3 rounded-lg bg-sky-500 hover:bg-sky-400 text-slate-950 font-display font-bold text-sm flex items-center gap-2 transition-colors"
          >
            <RotateCcw className="w-4 h-4" />
            <span>Play Again</span>
          </button>
        </div>
      </div>
    </div>
  );
};
