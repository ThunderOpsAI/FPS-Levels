import React from 'react';
import { Crosshair, Flame, Shield } from 'lucide-react';
import {
  TACTICAL_GEAR_SPECS,
  WEAPON_SPECS,
  type CombatFeedEntry,
  type TacticalGearId,
  type WeaponId,
} from '../game/types';

interface CombatFeedProps {
  entries: CombatFeedEntry[];
  comboCount: number;
  comboTimerRatio: number;
}

function getComboTitle(count: number): string {
  if (count === 2) return 'Double Kill';
  if (count === 3) return 'Triple Kill';
  if (count === 4) return 'Quad Kill';
  if (count >= 5) return 'Unstoppable';
  return 'Kill Streak';
}

function formatSec(sec: number): string {
  const m = Math.floor(sec / 60);
  const s = Math.floor(sec % 60);
  return `${m}:${s.toString().padStart(2, '0')}`;
}

export const CombatFeed: React.FC<CombatFeedProps> = ({
  entries,
  comboCount,
  comboTimerRatio,
}) => {
  const showCombo = comboCount >= 2 && comboTimerRatio > 0.01;
  if (!showCombo && entries.length === 0) return null;

  return (
    <div className="flex flex-col gap-2 w-60">
      {showCombo && (
        <div className="bg-slate-950/92 border border-amber-500/80 rounded-lg px-3.5 py-2">
          <div className="flex items-center justify-between gap-2">
            <div className="flex items-center gap-1.5 text-amber-400">
              <Flame className="w-4 h-4 shrink-0" />
              <span className="font-display text-sm font-bold tracking-wide text-amber-300">
                {getComboTitle(comboCount)}
              </span>
            </div>
            <span className="font-display text-lg font-bold font-mono-tabular text-white leading-none">
              {comboCount}x
            </span>
          </div>
          <div className="mt-1.5 h-1.5 rounded-full bg-slate-800 overflow-hidden">
            <div
              className="h-full bg-amber-400 transition-[width] duration-75"
              style={{ width: `${Math.round(comboTimerRatio * 100)}%` }}
            />
          </div>
        </div>
      )}

      {entries.length > 0 && (
        <div
          className="pointer-events-auto max-h-40 overflow-y-auto flex flex-col gap-1.5 pr-0.5"
          aria-label="Combat feed"
        >
          {entries.map((entry) => {
            const accent =
              entry.weaponId in WEAPON_SPECS
                ? WEAPON_SPECS[entry.weaponId as WeaponId].accentColor
                : TACTICAL_GEAR_SPECS[entry.weaponId as TacticalGearId]?.accentColor ?? '#eab308';
            return (
              <div
                key={entry.id}
                className="bg-slate-950/86 border border-slate-700/80 rounded-md px-3 py-1.5 text-xs text-slate-200"
              >
                <div className="flex items-center justify-between gap-2">
                  <div className="flex items-center gap-1.5 min-w-0">
                    {entry.enemyType === 'shield_guard' ? (
                      <Shield className="w-3.5 h-3.5 shrink-0 text-sky-400" />
                    ) : (
                      <Crosshair
                        className={`w-3.5 h-3.5 shrink-0 ${
                          entry.enemyType === 'objective'
                            ? 'text-amber-400'
                            : entry.enemyType === 'elite_sniper'
                              ? 'text-rose-500'
                              : entry.headshot
                                ? 'text-yellow-400'
                                : 'text-rose-400'
                        }`}
                      />
                    )}
                    <span className="font-display font-bold text-white truncate">
                      {entry.enemyLabel}
                    </span>
                  </div>
                  {entry.headshot ? (
                    <span className="font-mono-tabular text-[10px] font-bold text-yellow-400 whitespace-nowrap">
                      HEADSHOT
                    </span>
                  ) : entry.comboCount >= 2 ? (
                    <span className="font-mono-tabular text-[11px] font-bold text-amber-400 whitespace-nowrap">
                      {entry.comboCount}x {entry.comboLabel}
                    </span>
                  ) : (
                    <span className="font-mono-tabular text-[10px] text-slate-400 whitespace-nowrap">
                      {formatSec(entry.timeSec)}
                    </span>
                  )}
                </div>
                <div className="mt-0.5 flex items-center justify-between text-[11px] text-slate-400">
                  <span>{entry.enemyType === 'objective' ? 'Destroyed via' : 'Eliminated via'}</span>
                  <span className="font-medium" style={{ color: accent }}>
                    {entry.weaponName}
                  </span>
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
};
