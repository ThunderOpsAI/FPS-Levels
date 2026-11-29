import React from 'react';
import { CheckCircle2, Circle, Target } from 'lucide-react';
import type { MissionObjectiveHud } from '../game/types';

interface ObjectiveTrackerProps {
  missionCode: string;
  missionTitle: string;
  sectorName: string;
  currentCallout?: string;
  objectives: MissionObjectiveHud[];
  relayHealthRatio: number | null;
}

export const ObjectiveTracker: React.FC<ObjectiveTrackerProps> = ({
  missionCode,
  missionTitle,
  sectorName,
  currentCallout,
  objectives,
  relayHealthRatio,
}) => {
  const completedCount = objectives.filter((o) => o.completed).length;

  return (
    <div
      className="bg-slate-950/88 border border-slate-700/80 rounded-lg px-3.5 py-3 text-slate-100"
      aria-label="Mission Objective Tracker"
    >
      <div className="flex items-center justify-between gap-2 text-[11px] font-mono-tabular">
        <span className="font-bold text-amber-400 tracking-wider">{missionCode}</span>
        <span className="text-slate-400 truncate">{currentCallout || sectorName}</span>
      </div>

      <div className="mt-0.5 flex items-baseline justify-between gap-2">
        <div className="font-display text-sm font-bold text-white truncate">{missionTitle}</div>
        <span className="font-mono-tabular text-[11px] text-slate-300 shrink-0">
          {completedCount}/{objectives.length}
        </span>
      </div>

      <div className="mt-2.5 space-y-2 border-t border-slate-800 pt-2.5">
        {objectives.map((obj) => {
          const pct = Math.round(Math.max(0, Math.min(1, obj.progressRatio ?? 0)) * 100);
          return (
            <div
              key={obj.id}
              className={`rounded-md transition-colors ${
                obj.active
                  ? 'bg-slate-900/90 border border-amber-500/45 px-2.5 py-2'
                  : 'px-0.5 py-0.5'
              }`}
            >
              <div
                className={`flex items-center justify-between gap-2 text-xs ${
                  obj.completed
                    ? 'text-emerald-400/80 line-through'
                    : obj.active
                      ? 'text-white font-semibold'
                      : 'text-slate-500'
                }`}
              >
                <div className="flex items-center gap-1.5 min-w-0">
                  {obj.completed ? (
                    <CheckCircle2 className="w-3.5 h-3.5 shrink-0 text-emerald-400" />
                  ) : obj.active ? (
                    <Target className="w-3.5 h-3.5 shrink-0 text-amber-400" />
                  ) : (
                    <Circle className="w-3.5 h-3.5 shrink-0 text-slate-600" />
                  )}
                  <span className="truncate">{obj.title}</span>
                </div>
                {obj.progressText && (
                  <span
                    className={`font-mono-tabular text-[11px] shrink-0 ${
                      obj.completed
                        ? 'text-emerald-400/80'
                        : obj.active
                          ? 'text-amber-300 font-bold'
                          : 'text-slate-600'
                    }`}
                  >
                    {obj.progressText}
                  </span>
                )}
              </div>

              {obj.active && (
                <>
                  <div className="mt-1 text-[11px] text-slate-300 leading-snug">{obj.detail}</div>
                  {obj.progressRatio !== undefined && obj.id !== 'obj_extract' && (
                    <div className="mt-1.5 h-1.5 rounded-full bg-slate-800 overflow-hidden">
                      <div
                        className="h-full bg-amber-400 transition-[width] duration-150"
                        style={{ width: `${pct}%` }}
                      />
                    </div>
                  )}
                </>
              )}
            </div>
          );
        })}
      </div>

      {/* Live Defense Relay Structural Bar when engaged in Freight Yard */}
      {relayHealthRatio !== null && (
        <div className="mt-2.5 pt-2 border-t border-slate-800">
          <div className="flex items-center justify-between text-[11px]">
            <span className="text-orange-400 font-semibold">Defense Relay Integrity</span>
            <span className="font-mono-tabular text-slate-200">
              {Math.ceil(relayHealthRatio * 100)}%
            </span>
          </div>
          <div className="mt-1 h-1.5 rounded-full bg-slate-800 overflow-hidden">
            <div
              className="h-full bg-orange-500 transition-[width] duration-75"
              style={{ width: `${Math.round(relayHealthRatio * 100)}%` }}
            />
          </div>
        </div>
      )}
    </div>
  );
};
