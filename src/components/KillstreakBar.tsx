import React from 'react';
import { Flame, Package, Radar, Zap } from 'lucide-react';
import type { KillstreakHudState, KillstreakId } from '../game/types';

interface KillstreakBarProps {
  killstreak: KillstreakHudState;
  onActivate: (id: KillstreakId) => void;
}

export const KillstreakBar: React.FC<KillstreakBarProps> = ({ killstreak, onActivate }) => {
  return (
    <div className="bg-slate-950/90 border border-slate-700/80 rounded-lg px-3 py-2 w-72">
      <div className="flex items-center justify-between text-[11px] font-mono-tabular mb-1.5">
        <span className="flex items-center gap-1.5 font-display font-bold text-slate-100">
          <Flame className="w-3.5 h-3.5 text-amber-400" />
          <span>STREAK · {killstreak.currentStreak}</span>
        </span>
        <span className="text-slate-400">
          {killstreak.hasReadyReward
            ? '[B] DEPLOY READY'
            : killstreak.nextThreshold !== null
              ? `NEXT AT ${killstreak.nextThreshold}`
              : `BEST ${killstreak.bestStreak}`}
        </span>
      </div>

      <div className="grid grid-cols-3 gap-1.5">
        {killstreak.slots.map((slot) => {
          const Icon =
            slot.id === 'uav' ? Radar : slot.id === 'ammo_restock' ? Package : Zap;
          const isReady = slot.status === 'ready';
          const isActive = slot.status === 'active';

          return (
            <button
              key={slot.id}
              type="button"
              onClick={() => onActivate(slot.id)}
              disabled={!isReady}
              title={`${slot.name} (${slot.requiredKills} kills) [${slot.keyHint}]`}
              className={`pointer-events-auto relative rounded-md border px-2 py-1.5 text-left transition-colors ${
                isActive
                  ? 'bg-slate-900 border-emerald-400/90 text-white'
                  : isReady
                    ? 'bg-slate-900 border-amber-400/90 text-white hover:bg-slate-800 cursor-pointer'
                    : 'bg-slate-950/70 border-slate-800 text-slate-500 cursor-default'
              }`}
            >
              <div className="flex items-center justify-between gap-1 text-[10px] font-mono-tabular">
                <Icon
                  className="w-3 h-3 shrink-0"
                  style={{ color: isActive || isReady ? slot.accentColor : '#64748b' }}
                />
                <span className={isReady ? 'text-amber-300 font-bold' : 'text-slate-400'}>
                  [{slot.keyHint}]
                </span>
              </div>

              <div className="mt-1 flex items-baseline justify-between gap-1">
                <span className="font-display text-[11px] font-bold leading-none truncate">
                  {slot.shortLabel}
                </span>
                <span className="text-[9px] font-mono-tabular">
                  {isActive
                    ? `${Math.ceil(slot.activeRemainingSec)}s`
                    : isReady
                      ? 'RDY'
                      : `${slot.requiredKills}K`}
                </span>
              </div>

              <div className="mt-1.5 h-1 rounded-full bg-slate-800 overflow-hidden">
                <div
                  className="h-full transition-[width] duration-100"
                  style={{
                    width: `${Math.round((isActive ? slot.activeRatio : slot.progressRatio) * 100)}%`,
                    backgroundColor: isActive || isReady ? slot.accentColor : '#475569',
                  }}
                />
              </div>
            </button>
          );
        })}
      </div>
    </div>
  );
};
