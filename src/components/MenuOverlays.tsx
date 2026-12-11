import React from 'react';
import {
  Flag,
  Home,
  LayoutGrid,
  Music,
  Play,
  RotateCcw,
  ShieldAlert,
  Volume2,
  VolumeX,
} from 'lucide-react';
import {
  BACKPACK_SWAP_KEY_LABELS,
  BACKPACK_SWAP_KEY_ORDER,
  type BackpackSwapKeyCode,
  type HudSnapshot,
} from '../game/types';
import type { QualityTier } from '../game/rendering/QualitySettings';

interface MenuOverlaysProps {
  hud: HudSnapshot;
  muted: boolean;
  musicMuted: boolean;
  narrativeVolume: number;
  sensitivity: number;
  qualityTier: QualityTier;
  onQualityTierChange: (tier: QualityTier) => void;
  onRetryCheckpoint: () => void;
  onResume: () => void;
  onRestart: () => void;
  onReturnToBriefing: () => void;
  onBackToStart: () => void;
  onToggleMute: () => void;
  onToggleMusicMute: () => void;
  onNarrativeVolumeChange: (val: number) => void;
  onSensitivityChange: (val: number) => void;
  onChangeBackpackHotkey: (code: BackpackSwapKeyCode) => void;
}

function formatTime(seconds: number): string {
  const m = Math.floor(seconds / 60);
  const s = Math.floor(seconds % 60);
  return `${m}:${s.toString().padStart(2, '0')}`;
}

export const MenuOverlays: React.FC<MenuOverlaysProps> = ({
  hud,
  muted,
  musicMuted,
  narrativeVolume,
  sensitivity,
  qualityTier,
  onQualityTierChange,
  onRetryCheckpoint,
  onResume,
  onRestart,
  onReturnToBriefing,
  onBackToStart,
  onToggleMute,
  onToggleMusicMute,
  onNarrativeVolumeChange,
  onSensitivityChange,
  onChangeBackpackHotkey,
}) => {
  if (hud.phase === 'playing' || hud.phase === 'intro' || hud.phase === 'won') return null;
  if (hud.phase === 'lost' && hud.gameMode === 'tdm') return null;

  const isTdm = hud.gameMode === 'tdm';
  const accuracy =
    hud.stats.shotsFired > 0
      ? Math.min(100, Math.round((hud.stats.shotsHit / hud.stats.shotsFired) * 100))
      : 0;

  if (hud.phase === 'paused') {
    return (
      <div className="fixed inset-0 z-20 flex items-start sm:items-center justify-center p-4 sm:p-6 bg-slate-950/68 overflow-y-auto">
        <div className="w-full max-w-md rounded-2xl bg-slate-950/96 border border-slate-700/80 p-5 sm:p-7 shadow-2xl my-2 sm:my-0">
          <div className="text-xs font-mono-tabular text-amber-400 font-bold">
            {isTdm
              ? `TEAM DEATHMATCH · ${hud.missionTitle}`
              : `STORY MODE · ${hud.missionCode} · ${hud.difficultyLabel}`}
          </div>
          <h2 className="mt-1 font-display text-2xl font-bold text-white">
            {isTdm ? 'Match Paused' : 'Mission Paused'}
          </h2>
          <p className="mt-1 text-sm text-slate-400">
            {isTdm ? (
              <>
                Alpha{' '}
                <span className="font-mono-tabular text-sky-400 font-bold">
                  {hud.tdm.alphaScore}
                </span>{' '}
                — Bravo{' '}
                <span className="font-mono-tabular text-rose-400 font-bold">
                  {hud.tdm.bravoScore}
                </span>{' '}
                · K/D{' '}
                <span className="font-mono-tabular text-slate-200">
                  {hud.tdm.playerKills}/{hud.tdm.playerDeaths}
                </span>
              </>
            ) : (
              <>
                {hud.sectorName} · Time{' '}
                <span className="font-mono-tabular text-slate-200">
                  {formatTime(hud.stats.elapsedSeconds)}
                </span>{' '}
                · Streak{' '}
                <span className="font-mono-tabular text-amber-300">
                  {hud.killstreak.currentStreak}
                </span>
              </>
            )}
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

            <div className="space-y-1.5">
              <div className="flex justify-between text-xs text-slate-300">
                <span>Graphics Quality</span>
                <span className="font-mono uppercase text-amber-300">{qualityTier}</span>
              </div>
              <div className="grid grid-cols-4 gap-1.5">
                {(['low', 'medium', 'high', 'ultra'] as QualityTier[]).map((tier) => (
                  <button
                    key={tier}
                    type="button"
                    onClick={() => onQualityTierChange(tier)}
                    className={`rounded border px-2 py-1 text-xs font-medium capitalize transition-colors ${
                      qualityTier === tier
                        ? 'border-amber-400 bg-amber-400/20 text-amber-200'
                        : 'border-slate-700 bg-slate-900/70 text-slate-300 hover:border-slate-500'
                    }`}
                  >
                    {tier}
                  </button>
                ))}
              </div>
            </div>

            <div className="flex items-center justify-between">
              <span className="text-xs text-slate-300">Master Audio</span>
              <button
                type="button"
                onClick={onToggleMute}
                className="px-3 py-1.5 rounded-md bg-slate-900 border border-slate-700 text-xs font-medium text-slate-200 hover:bg-slate-800 flex items-center gap-1.5 whitespace-nowrap"
              >
                {muted ? <VolumeX className="w-3.5 h-3.5" /> : <Volume2 className="w-3.5 h-3.5" />}
                <span>{muted ? 'Muted' : 'Enabled'}</span>
              </button>
            </div>

            <div className="flex items-center justify-between">
              <div>
                <div className="text-xs text-slate-300">Adaptive Music</div>
                <div className="text-[11px] text-slate-500">Dynamic combat soundtrack</div>
              </div>
              <button
                type="button"
                onClick={onToggleMusicMute}
                disabled={muted}
                className="px-3 py-1.5 rounded-md bg-slate-900 border border-slate-700 text-xs font-medium text-slate-200 hover:bg-slate-800 disabled:opacity-45 flex items-center gap-1.5 whitespace-nowrap"
              >
                <Music className="w-3.5 h-3.5" />
                <span>{muted || musicMuted ? 'Off' : 'On'}</span>
              </button>
            </div>

            <div>
              <div className="flex items-center justify-between text-xs text-slate-300">
                <div>
                  <div>Narrative Volume</div>
                  <div className="text-[11px] text-slate-500">Briefing voice-over audio</div>
                </div>
                <span className="font-mono-tabular text-white">
                  {muted || narrativeVolume <= 0.001
                    ? 'Off'
                    : `${Math.round(narrativeVolume * 100)}%`}
                </span>
              </div>
              <input
                type="range"
                aria-label="Narrative Volume"
                min={0}
                max={1}
                step={0.05}
                value={narrativeVolume}
                disabled={muted}
                onChange={(e) => onNarrativeVolumeChange(parseFloat(e.target.value))}
                className="mt-2 w-full accent-amber-400 disabled:opacity-45"
              />
            </div>

            <div className="flex items-center justify-between gap-3">
              <div>
                <div className="text-xs text-slate-300">Backpack Swap Hotkey</div>
                <div className="text-[11px] text-slate-500">Swaps Flashbang &amp; Smoke</div>
              </div>
              <div className="flex items-center gap-1 p-0.5 rounded-md bg-slate-900 border border-slate-800">
                {BACKPACK_SWAP_KEY_ORDER.map((code) => {
                  const active = hud.backpack.swapHotkeyCode === code;
                  return (
                    <button
                      key={code}
                      type="button"
                      onClick={() => onChangeBackpackHotkey(code)}
                      className={`px-2.5 py-1 rounded text-[11px] font-mono-tabular font-bold transition-colors whitespace-nowrap ${
                        active
                          ? 'bg-amber-400 text-slate-950'
                          : 'text-slate-400 hover:text-white'
                      }`}
                    >
                      {BACKPACK_SWAP_KEY_LABELS[code]}
                    </button>
                  );
                })}
              </div>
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
            <div className="flex items-center gap-2.5">
              {!isTdm && (
                <button
                  type="button"
                  onClick={onReturnToBriefing}
                  className="flex-1 py-2 px-3 rounded-lg bg-slate-900/70 hover:bg-slate-800 border border-slate-800 text-slate-300 hover:text-white font-medium text-xs flex items-center justify-center gap-1.5 transition-colors whitespace-nowrap"
                >
                  <LayoutGrid className="w-3.5 h-3.5" />
                  <span>Mission Briefing</span>
                </button>
              )}
              <button
                type="button"
                onClick={onBackToStart}
                className="flex-1 py-2 px-3 rounded-lg bg-slate-900/70 hover:bg-slate-800 border border-slate-800 text-slate-300 hover:text-white font-medium text-xs flex items-center justify-center gap-1.5 transition-colors whitespace-nowrap"
              >
                <Home className="w-3.5 h-3.5" />
                <span>Main Menu</span>
              </button>
            </div>
          </div>
        </div>
      </div>
    );
  }

  // Mission Failed (KIA) overlay
  return (
    <div className="fixed inset-0 z-20 flex items-center justify-center p-6 bg-slate-950/68">
      <div className="w-full max-w-lg rounded-2xl bg-slate-950/96 border border-slate-700/80 p-8 shadow-2xl">
        <div className="flex items-center gap-3">
          <div className="w-11 h-11 rounded-xl bg-rose-500/15 border border-rose-500/40 flex items-center justify-center text-rose-400">
            <ShieldAlert className="w-5 h-5" />
          </div>
          <div>
            <div className="text-xs font-mono-tabular text-amber-400 font-bold">
              FPS LEVELS · {hud.missionCode} · {hud.difficultyLabel}
            </div>
            <h2 className="font-display text-3xl font-bold text-white">
              KIA — Mission Failed
            </h2>
            <p className="text-sm text-slate-400">
              Neutralized in action before reaching Extraction LZ.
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
            <div className="text-xs text-slate-400">Kills</div>
            <div className="mt-1 font-display text-xl font-bold font-mono-tabular text-white">
              {hud.stats.enemiesKilled}/{hud.stats.totalEnemies}
            </div>
          </div>
          <div>
            <div className="text-xs text-slate-400">Headshots</div>
            <div className="mt-1 font-display text-xl font-bold font-mono-tabular text-amber-300">
              {hud.stats.headshots}
            </div>
          </div>
          <div>
            <div className="text-xs text-slate-400">Accuracy</div>
            <div className="mt-1 font-display text-xl font-bold font-mono-tabular text-white">
              {accuracy}%
            </div>
          </div>
        </div>

        <div className="mt-6 flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-center gap-2">
            <button
              type="button"
              onClick={onBackToStart}
              className="px-3.5 py-3 rounded-lg bg-slate-900 hover:bg-slate-800 border border-slate-700 text-slate-300 hover:text-white font-medium text-sm flex items-center gap-2 transition-colors"
            >
              <Home className="w-4 h-4" />
              <span>Main Menu</span>
            </button>
            <button
              type="button"
              onClick={onReturnToBriefing}
              className="px-4 py-3 rounded-lg bg-slate-900 hover:bg-slate-800 border border-slate-700 text-slate-300 hover:text-white font-medium text-sm flex items-center gap-2 transition-colors"
            >
              <LayoutGrid className="w-4 h-4" />
              <span>Briefing</span>
            </button>
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            {hud.checkpointReached > 0 && (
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
                hud.checkpointReached > 0
                  ? 'bg-slate-900 hover:bg-slate-800 border border-slate-700 text-slate-200'
                  : 'bg-amber-500 hover:bg-amber-400 text-slate-950'
              }`}
            >
              <RotateCcw className="w-4 h-4" />
              <span>Restart Mission</span>
            </button>
          </div>
        </div>
      </div>
    </div>
  );
};

