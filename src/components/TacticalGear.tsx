import React from 'react';
import { Bomb, Radar, Zap } from 'lucide-react';
import type { TacticalGearId, TacticalGearSlotHud } from '../game/types';

interface TacticalGearProps {
  items: TacticalGearSlotHud[];
  selectedId: TacticalGearId;
  onSelectGear: (id: TacticalGearId) => void;
  onDeployGear: () => void;
}

const RING_RADIUS = 14;
const RING_CIRCUMFERENCE = 2 * Math.PI * RING_RADIUS;

function GearIcon({ id, className }: { id: TacticalGearId; className?: string }) {
  if (id === 'frag') return <Bomb className={className} />;
  if (id === 'emp') return <Zap className={className} />;
  return <Radar className={className} />;
}

export const TacticalGear: React.FC<TacticalGearProps> = ({
  items,
  selectedId,
  onSelectGear,
  onDeployGear,
}) => {
  const activeItem = items.find((item) => item.id === selectedId) ?? items[0];

  return (
    <div
      className="pointer-events-auto flex flex-col items-center gap-1.5"
      aria-label="Tactical gear selector"
    >
      <div className="flex items-center gap-1.5 rounded-lg bg-slate-950/90 border border-slate-700/80 p-1.5">
        {items.map((gear) => {
          const isSelected = gear.id === selectedId;
          const isReady = gear.charges > 0;
          const isRecharging = gear.charges < gear.maxCharges && gear.cooldownRemaining > 0;
          const ringOffset = RING_CIRCUMFERENCE * (1 - gear.cooldownRatio);

          return (
            <button
              key={gear.id}
              type="button"
              onClick={() => {
                if (isSelected) onDeployGear();
                else onSelectGear(gear.id);
              }}
              title={`${gear.name} — Click to ${isSelected ? 'deploy' : 'equip'} [G]`}
              className={`relative flex items-center gap-2 rounded-md px-2.5 py-1.5 border transition-colors whitespace-nowrap shrink-0 ${
                isSelected
                  ? 'bg-slate-900/95 border-amber-400/90 text-white'
                  : 'bg-slate-950/75 border-slate-800 text-slate-300 hover:border-slate-600 hover:text-white'
              }`}
            >
              {/* Circular cooldown progress ring around gear icon */}
              <div className="relative w-8 h-8 flex items-center justify-center shrink-0">
                <svg className="w-8 h-8 -rotate-90" viewBox="0 0 34 34" aria-hidden="true">
                  <circle
                    cx="17"
                    cy="17"
                    r={RING_RADIUS}
                    fill="none"
                    stroke="rgba(30, 41, 59, 0.9)"
                    strokeWidth="2.5"
                  />
                  <circle
                    cx="17"
                    cy="17"
                    r={RING_RADIUS}
                    fill="none"
                    stroke={isReady ? gear.accentColor : '#64748b'}
                    strokeWidth="2.5"
                    strokeLinecap="round"
                    strokeDasharray={RING_CIRCUMFERENCE}
                    strokeDashoffset={isRecharging ? ringOffset : isReady ? 0 : RING_CIRCUMFERENCE}
                  />
                </svg>
                <span
                  className="absolute inset-0 flex items-center justify-center"
                  style={{ color: isReady ? gear.accentColor : '#64748b' }}
                >
                  <GearIcon id={gear.id} className="w-3.5 h-3.5" />
                </span>
              </div>

              <div className="flex flex-col items-start text-left leading-tight">
                <div className="flex items-center gap-1.5">
                  <span className="font-display text-xs font-bold tracking-wide">
                    {gear.shortLabel}
                  </span>
                  <span className="font-mono-tabular text-[11px] font-bold text-slate-200">
                    {gear.charges}/{gear.maxCharges}
                  </span>
                </div>
                <div className="font-mono-tabular text-[10px] text-slate-400">
                  {isRecharging
                    ? `${gear.cooldownRemaining.toFixed(1)}s`
                    : gear.activeCount > 0
                      ? `${gear.activeCount} ACTIVE`
                      : gear.category === 'lethal'
                        ? 'Lethal'
                        : 'Utility'}
                </div>
              </div>
            </button>
          );
        })}
      </div>

      {activeItem && (
        <div className="flex items-center gap-2 text-[11px] font-mono-tabular text-slate-300 bg-slate-950/85 border border-slate-800/90 rounded px-2.5 py-0.5 whitespace-nowrap">
          <span className="font-semibold text-white">{activeItem.name}</span>
          <span aria-hidden="true" className="text-slate-600">
            ·
          </span>
          <span className="text-amber-300">[G] Deploy</span>
          <span aria-hidden="true" className="text-slate-600">
            ·
          </span>
          <span className="text-slate-400">[X] Toggle Gear</span>
        </div>
      )}
    </div>
  );
};
