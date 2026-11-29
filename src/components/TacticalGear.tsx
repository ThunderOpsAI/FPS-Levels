import React from 'react';
import { ArrowLeftRight, Backpack, Bomb, CloudFog, Radar, Sun, Zap } from 'lucide-react';
import {
  UTILITY_BELT_ORDER,
  type TacticalBackpackHudState,
  type TacticalGearId,
  type TacticalGearSlotHud,
} from '../game/types';

interface TacticalGearProps {
  items: TacticalGearSlotHud[];
  selectedId: TacticalGearId;
  backpack: TacticalBackpackHudState;
  onSelectGear: (id: TacticalGearId) => void;
  onDeployGear: () => void;
  onSwapBackpack: () => void;
  onDeployBackpack: () => void;
}

const RING_RADIUS = 13;
const RING_CIRCUMFERENCE = 2 * Math.PI * RING_RADIUS;

function GearIcon({ id, className }: { id: TacticalGearId; className?: string }) {
  if (id === 'flashbang') return <Sun className={className} />;
  if (id === 'smoke') return <CloudFog className={className} />;
  if (id === 'frag') return <Bomb className={className} />;
  if (id === 'emp') return <Zap className={className} />;
  return <Radar className={className} />;
}

export const TacticalGear: React.FC<TacticalGearProps> = ({
  items,
  selectedId,
  backpack,
  onSelectGear,
  onDeployGear,
  onSwapBackpack,
  onDeployBackpack,
}) => {
  const byId = new Map<TacticalGearId, TacticalGearSlotHud>();
  for (const item of items) byId.set(item.id, item);

  const activePrimary = byId.get(backpack.activePrimary);
  const reservePrimary = byId.get(backpack.reservePrimary);
  const utilityItems = UTILITY_BELT_ORDER.map((id) => byId.get(id)).filter(
    (item): item is TacticalGearSlotHud => Boolean(item),
  );
  const activeItem = byId.get(selectedId) ?? activePrimary ?? items[0];
  const swapping = backpack.swapAnimRatio > 0.05;

  const renderSlotButton = (
    gear: TacticalGearSlotHud,
    opts: { isSelected: boolean; isReserve?: boolean; onClick: () => void; title: string },
  ) => {
    const isReady = gear.charges > 0;
    const isRecharging = gear.charges < gear.maxCharges && gear.cooldownRemaining > 0;
    const ringOffset = RING_CIRCUMFERENCE * (1 - gear.cooldownRatio);

    return (
      <button
        key={gear.id}
        type="button"
        onClick={opts.onClick}
        title={opts.title}
        className={`relative flex items-center gap-1.5 rounded-md px-2 py-1 border transition-colors whitespace-nowrap shrink-0 ${
          opts.isSelected
            ? 'bg-slate-900/95 border-amber-400/90 text-white'
            : opts.isReserve
              ? 'bg-slate-950/60 border-slate-800/80 text-slate-400 hover:border-slate-600 hover:text-slate-200'
              : 'bg-slate-950/75 border-slate-800 text-slate-300 hover:border-slate-600 hover:text-white'
        }`}
      >
        <div className="relative w-7 h-7 flex items-center justify-center shrink-0">
          <svg className="w-7 h-7 -rotate-90" viewBox="0 0 32 32" aria-hidden="true">
            <circle
              cx="16"
              cy="16"
              r={RING_RADIUS}
              fill="none"
              stroke="rgba(30, 41, 59, 0.9)"
              strokeWidth="2.4"
            />
            <circle
              cx="16"
              cy="16"
              r={RING_RADIUS}
              fill="none"
              stroke={isReady ? gear.accentColor : '#64748b'}
              strokeWidth="2.4"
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
          <div className="flex items-center gap-1">
            <span className="font-display text-[11px] font-bold tracking-wide">
              {gear.shortLabel}
            </span>
            <span className="font-mono-tabular text-[10px] font-bold text-slate-200">
              {gear.charges}/{gear.maxCharges}
            </span>
          </div>
          <div className="font-mono-tabular text-[9.5px] text-slate-400">
            {isRecharging
              ? `${gear.cooldownRemaining.toFixed(1)}s`
              : gear.activeCount > 0
                ? `${gear.activeCount} ACTIVE`
                : opts.isReserve
                  ? 'Stowed'
                  : gear.category === 'tactical'
                    ? 'Primary'
                    : gear.category === 'lethal'
                      ? 'Lethal'
                      : 'Utility'}
          </div>
        </div>
      </button>
    );
  };

  return (
    <div
      className="pointer-events-auto flex flex-col items-center gap-1.5"
      aria-label="Tactical backpack and utility gear"
    >
      <div className="flex items-center gap-1.5 rounded-lg bg-slate-950/92 border border-slate-700/80 p-1.5">
        {/* Tactical Backpack Dual-Primary Swap Module (Flashbang <-> Smoke) */}
        <div
          className={`flex items-center gap-1 rounded-md px-1.5 py-0.5 border transition-colors ${
            swapping
              ? 'bg-amber-500/15 border-amber-400/80'
              : 'bg-slate-900/55 border-slate-800/90'
          }`}
        >
          <div
            className="flex flex-col items-center justify-center pr-1 text-slate-400"
            title="Tactical Backpack — Two primary tactical gear slots"
          >
            <Backpack className="w-3.5 h-3.5 text-amber-300" />
            <span className="text-[8.5px] font-mono-tabular font-bold tracking-wider text-slate-400 mt-0.5">
              PACK
            </span>
          </div>

          {activePrimary &&
            renderSlotButton(activePrimary, {
              isSelected: selectedId === activePrimary.id,
              onClick: () => {
                if (selectedId === activePrimary.id) onDeployBackpack();
                else onSelectGear(activePrimary.id);
              },
              title: `${activePrimary.name} (Active Primary) — Click to ${selectedId === activePrimary.id ? 'throw' : 'equip'} [G / Y]`,
            })}

          <button
            type="button"
            onClick={onSwapBackpack}
            title={`Swap Backpack Primary Tactical [${backpack.swapHotkeyLabel}]`}
            className={`flex flex-col items-center justify-center rounded px-1.5 py-1 border transition-colors whitespace-nowrap shrink-0 ${
              swapping
                ? 'bg-amber-400 text-slate-950 border-amber-300'
                : 'bg-slate-900 border-slate-700 text-amber-300 hover:border-amber-400/80 hover:text-white'
            }`}
          >
            <ArrowLeftRight className="w-3 h-3" />
            <span className="font-mono-tabular text-[9px] font-bold leading-none mt-0.5">
              {backpack.swapHotkeyLabel}
            </span>
          </button>

          {reservePrimary &&
            renderSlotButton(reservePrimary, {
              isSelected: false,
              isReserve: true,
              onClick: onSwapBackpack,
              title: `${reservePrimary.name} (Stowed in Backpack) — Press [${backpack.swapHotkeyLabel}] or click to swap active`,
            })}
        </div>

        <div className="w-px h-8 bg-slate-700/80 shrink-0" aria-hidden="true" />

        {/* Utility & Lethal Belt (Frag, EMP, Motion Sensor) */}
        <div className="flex items-center gap-1">
          {utilityItems.map((gear) =>
            renderSlotButton(gear, {
              isSelected: selectedId === gear.id,
              onClick: () => {
                if (selectedId === gear.id) onDeployGear();
                else onSelectGear(gear.id);
              },
              title: `${gear.name} — Click to ${selectedId === gear.id ? 'deploy' : 'equip'} [G]`,
            }),
          )}
        </div>
      </div>

      {activeItem && (
        <div className="flex items-center gap-2 text-[10.5px] font-mono-tabular text-slate-300 bg-slate-950/88 border border-slate-800/90 rounded px-2.5 py-0.5 whitespace-nowrap">
          <span className="font-semibold text-white">{activeItem.name}</span>
          <span aria-hidden="true" className="text-slate-600">
            ·
          </span>
          <span className="text-amber-300">[G] Deploy</span>
          <span aria-hidden="true" className="text-slate-600">
            ·
          </span>
          <span className="text-sky-300">[{backpack.swapHotkeyLabel}] Swap Pack</span>
          <span aria-hidden="true" className="text-slate-600">
            ·
          </span>
          <span className="text-slate-300">[{backpack.quickThrowKeyLabel}] Quick Tactical</span>
          <span aria-hidden="true" className="text-slate-600">
            ·
          </span>
          <span className="text-slate-400">[X] Belt</span>
        </div>
      )}
    </div>
  );
};
