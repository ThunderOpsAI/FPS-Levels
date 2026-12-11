import React from 'react';
import {
  BookOpen,
  Coins,
  Crosshair,
  MapPin,
  Play,
  Shield,
  Users,
  Volume2,
  VolumeX,
} from 'lucide-react';
import type { BotDifficulty, HudSnapshot, MissionId } from '../game/types';
import type { AssetLoadProgress } from '../game/assets/AssetManager';
import { AssetLoadingBar } from './AssetLoadingBar';

interface StartScreenProps {
  hud: HudSnapshot;
  muted: boolean;
  selectedArena: MissionId;
  tdmDifficulty: BotDifficulty;
  assetLoadProgress?: AssetLoadProgress;
  onSelectArena: (arenaId: MissionId) => void;
  onSelectDifficulty: (difficulty: BotDifficulty) => void;
  onEnterStoryMode: () => void;
  onStartTdmMatch: (arenaId: MissionId, difficulty: BotDifficulty) => void;
  onToggleMute: () => void;
}

const ARENA_OPTIONS: {
  id: MissionId;
  code: string;
  title: string;
  environment: string;
}[] = [
  {
    id: 'mission_01',
    code: '01',
    title: 'Korsak City',
    environment: 'Urban Highway & Depot',
  },
  {
    id: 'mission_02',
    code: '02',
    title: 'Siberian Outpost',
    environment: 'Arctic Ridge & Reactor',
  },
  {
    id: 'mission_03',
    code: '03',
    title: 'Sunbreaker Citadel',
    environment: 'Desert Canyon & Bastion',
  },
];

const DIFFICULTY_OPTIONS: {
  id: BotDifficulty;
  label: string;
  detail: string;
}[] = [
  { id: 'recruit', label: 'Recruit', detail: 'Relaxed bot pace' },
  { id: 'standard', label: 'Standard', detail: 'Balanced 4v4 bots' },
  { id: 'veteran', label: 'Veteran', detail: 'Aggressive & high damage' },
];

export const StartScreen: React.FC<StartScreenProps> = ({
  hud,
  muted,
  selectedArena,
  tdmDifficulty,
  assetLoadProgress,
  onSelectArena,
  onSelectDifficulty,
  onEnterStoryMode,
  onStartTdmMatch,
  onToggleMute,
}) => {
  const activeArena =
    ARENA_OPTIONS.find((arena) => arena.id === selectedArena) ?? ARENA_OPTIONS[0];
  const activeDifficulty =
    DIFFICULTY_OPTIONS.find((diff) => diff.id === tdmDifficulty) ?? DIFFICULTY_OPTIONS[1];

  return (
    <div className="fixed inset-0 z-20 flex flex-col justify-between p-4 sm:p-6 md:p-10 bg-slate-950/60 backdrop-blur-[2px] overflow-y-auto">
      <AssetLoadingBar progress={assetLoadProgress} />
      {/* Top Bar */}
      <header className="w-full max-w-6xl mx-auto flex items-center justify-between gap-4">
        <div>
          <div className="text-xs font-mono-tabular font-semibold tracking-wider uppercase text-amber-400">
            Vanguard Breach · Tactical First-Person Shooter
          </div>
          <h1 className="mt-1 font-display text-3xl md:text-4xl font-bold tracking-tight text-white">
            Select Combat Mode
          </h1>
        </div>

        <div className="flex items-center gap-4 shrink-0">
          <div className="hidden md:flex items-center gap-2.5 text-xs font-mono-tabular text-slate-300">
            <span className="font-bold text-sky-300">Level {hud.economy.level}</span>
            <span className="text-slate-600" aria-hidden="true">
              ·
            </span>
            <span className="flex items-center gap-1 font-bold text-amber-400">
              <Coins className="w-3.5 h-3.5" />
              <span>{hud.economy.coins.toLocaleString()} Coins</span>
            </span>
            <span className="text-slate-600" aria-hidden="true">
              ·
            </span>
            <span className="flex items-center gap-1.5 text-slate-300">
              <MapPin className="w-3.5 h-3.5 text-amber-400" />
              <span>{hud.missionTitle}</span>
            </span>
          </div>
          <button
            type="button"
            onClick={onToggleMute}
            className="px-3.5 py-2 rounded-lg bg-slate-950/85 hover:bg-slate-900 border border-slate-700/80 text-xs font-medium text-slate-200 flex items-center gap-2 transition-colors whitespace-nowrap"
          >
            {muted ? <VolumeX className="w-4 h-4 text-rose-400" /> : <Volume2 className="w-4 h-4 text-emerald-400" />}
            <span>{muted ? 'Audio Muted' : 'Audio On'}</span>
          </button>
        </div>
      </header>

      {/* Main Mode Selection Grid */}
      <main className="w-full max-w-6xl mx-auto my-auto py-8 grid grid-cols-1 lg:grid-cols-2 gap-6">
        {/* Story Mode Card */}
        <section className="rounded-2xl bg-slate-950/88 border border-slate-700/80 p-7 flex flex-col justify-between shadow-2xl">
          <div>
            <div className="flex items-center justify-between gap-3">
              <div className="flex items-center gap-3">
                <div className="w-11 h-11 rounded-xl bg-amber-500/15 border border-amber-500/35 flex items-center justify-center text-amber-400 shrink-0">
                  <BookOpen className="w-5 h-5" />
                </div>
                <div>
                  <div className="text-xs font-mono-tabular font-bold uppercase tracking-wider text-amber-400">
                    Single-Player Campaign
                  </div>
                  <h2 className="font-display text-2xl font-bold text-white">Story Mode</h2>
                </div>
              </div>
              <span className="text-xs font-mono-tabular text-slate-400 whitespace-nowrap">
                3 Missions
              </span>
            </div>

            <p className="mt-4 text-sm text-slate-300 leading-relaxed">
              Lead Alpha Squad through three escalating sectors with voiced Overlord briefings,
              persistent weapon unlocks, Armory attachments, and sector checkpoints.
            </p>

            <div className="mt-5 pt-4 border-t border-slate-800/90 space-y-2.5">
              <div className="text-xs font-mono-tabular font-semibold uppercase tracking-wider text-slate-400">
                Campaign Sectors
              </div>
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5">
                {ARENA_OPTIONS.map((mission) => (
                  <div
                    key={mission.id}
                    className="rounded-lg bg-slate-900/75 border border-slate-800 px-3 py-2.5"
                  >
                    <div className="text-[11px] font-mono-tabular text-amber-400 font-semibold">
                      OP {mission.code}
                    </div>
                    <div className="mt-0.5 text-sm font-semibold text-white truncate">
                      {mission.title}
                    </div>
                    <div className="text-[11px] text-slate-400 truncate">
                      {mission.environment}
                    </div>
                  </div>
                ))}
              </div>
            </div>

            <div className="mt-4 flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-slate-400">
              <span>Objective Progression</span>
              <span>·</span>
              <span>Weapon Armory</span>
              <span>·</span>
              <span>Saved Checkpoints</span>
            </div>
          </div>

          <div className="mt-7 pt-5 border-t border-slate-800/90 flex items-center justify-between gap-4">
            <div className="text-xs text-slate-400">
              {hud.progress.unlockedWeapons.length}/6 weapons unlocked
            </div>
            <button
              type="button"
              onClick={onEnterStoryMode}
              className="px-6 py-3 rounded-lg bg-amber-500 hover:bg-amber-400 text-slate-950 font-display font-bold text-sm flex items-center gap-2 transition-colors whitespace-nowrap"
            >
              <Play className="w-4 h-4 fill-current" />
              <span>Play Story Mode</span>
            </button>
          </div>
        </section>

        {/* Multiplayer TDM vs Computer Bots Card */}
        <section className="rounded-2xl bg-slate-950/88 border border-sky-500/40 p-7 flex flex-col justify-between shadow-2xl">
          <div>
            <div className="flex items-center justify-between gap-3">
              <div className="flex items-center gap-3">
                <div className="w-11 h-11 rounded-xl bg-sky-500/15 border border-sky-400/35 flex items-center justify-center text-sky-400 shrink-0">
                  <Users className="w-5 h-5" />
                </div>
                <div>
                  <div className="text-xs font-mono-tabular font-bold uppercase tracking-wider text-sky-400">
                    Multiplayer · Bot Match
                  </div>
                  <h2 className="font-display text-2xl font-bold text-white">
                    Team Deathmatch
                  </h2>
                </div>
              </div>
              <span className="text-xs font-mono-tabular text-sky-300 whitespace-nowrap">
                4v4 vs Bots
              </span>
            </div>

            <p className="mt-4 text-sm text-slate-300 leading-relaxed">
              Fight alongside three Alpha AI squadmates against computer-controlled Bravo bots.
              All six weapons and jetpack thrusters are unlocked from the start—first team to 25
              eliminations wins.
            </p>

            {/* Arena Selector */}
            <div className="mt-5 pt-4 border-t border-slate-800/90">
              <div className="flex items-center justify-between text-xs font-mono-tabular">
                <span className="font-semibold uppercase tracking-wider text-slate-400">
                  Select Arena
                </span>
                <span className="text-slate-300">{activeArena.environment}</span>
              </div>
              <div className="mt-2 grid grid-cols-3 gap-2">
                {ARENA_OPTIONS.map((arena) => {
                  const selected = selectedArena === arena.id;
                  return (
                    <button
                      key={arena.id}
                      type="button"
                      onClick={() => onSelectArena(arena.id)}
                      className={`px-3 py-2.5 rounded-lg border text-left transition-colors ${
                        selected
                          ? 'bg-sky-500/15 border-sky-400 text-white'
                          : 'bg-slate-900/75 border-slate-800 text-slate-300 hover:border-slate-600 hover:text-white'
                      }`}
                    >
                      <div
                        className={`text-[11px] font-mono-tabular font-bold ${
                          selected ? 'text-sky-300' : 'text-slate-500'
                        }`}
                      >
                        ARENA {arena.code}
                      </div>
                      <div className="mt-0.5 text-xs font-semibold truncate">{arena.title}</div>
                    </button>
                  );
                })}
              </div>
            </div>

            {/* Bot Difficulty Selector */}
            <div className="mt-4">
              <div className="flex items-center justify-between text-xs font-mono-tabular">
                <span className="font-semibold uppercase tracking-wider text-slate-400">
                  Bot Difficulty
                </span>
                <span className="text-slate-300">{activeDifficulty.detail}</span>
              </div>
              <div className="mt-2 grid grid-cols-3 gap-2">
                {DIFFICULTY_OPTIONS.map((diff) => {
                  const selected = tdmDifficulty === diff.id;
                  return (
                    <button
                      key={diff.id}
                      type="button"
                      onClick={() => onSelectDifficulty(diff.id)}
                      className={`px-3 py-2 rounded-lg border text-xs font-semibold transition-colors whitespace-nowrap ${
                        selected
                          ? 'bg-sky-400 border-sky-300 text-slate-950'
                          : 'bg-slate-900/75 border-slate-800 text-slate-300 hover:border-slate-600 hover:text-white'
                      }`}
                    >
                      {diff.label}
                    </button>
                  );
                })}
              </div>
            </div>

            <div className="mt-4 flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-slate-400">
              <span>25 Kill Limit</span>
              <span>·</span>
              <span>5:00 Match Clock</span>
              <span>·</span>
              <span>Auto-Respawn</span>
              <span>·</span>
              <span>Full 6-Weapon Arsenal</span>
            </div>
          </div>

          <div className="mt-7 pt-5 border-t border-slate-800/90 flex items-center justify-between gap-4">
            <div className="flex items-center gap-2 text-xs text-slate-400">
              <Shield className="w-3.5 h-3.5 text-sky-400 shrink-0" />
              <span>Alpha Squad vs Bravo Computer Bots</span>
            </div>
            <button
              type="button"
              onClick={() => onStartTdmMatch(selectedArena, tdmDifficulty)}
              className="px-6 py-3 rounded-lg bg-sky-400 hover:bg-sky-300 text-slate-950 font-display font-bold text-sm flex items-center gap-2 transition-colors whitespace-nowrap"
            >
              <Crosshair className="w-4 h-4" />
              <span>Select Loadout &amp; Play</span>
            </button>
          </div>
        </section>
      </main>

      {/* Bottom Controls Reference */}
      <footer className="w-full max-w-6xl mx-auto flex flex-wrap items-center justify-between gap-3 text-xs text-slate-400">
        <div>WASD Move · Mouse Aim &amp; Fire · 1-6 Weapons · G Gear · E Grapple · Z Ping</div>
        <div>ESC Pause at any time</div>
      </footer>
    </div>
  );
};
