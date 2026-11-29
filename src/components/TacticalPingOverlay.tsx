import React from 'react';
import { Crosshair, Flag, MapPin, Package } from 'lucide-react';
import type { SquadMemberHud, TacticalPingHud, TacticalPingKind } from '../game/types';

interface TacticalPingOverlayProps {
  pings: TacticalPingHud[];
  squadMembers: SquadMemberHud[];
}

const PING_STYLE: Record<
  TacticalPingKind,
  { border: string; text: string; bg: string; hex: string; tag: string }
> = {
  enemy: {
    border: 'border-rose-500/90',
    text: 'text-rose-300',
    bg: 'bg-rose-500',
    hex: '#ef4444',
    tag: 'HOSTILE',
  },
  loot: {
    border: 'border-emerald-400/90',
    text: 'text-emerald-300',
    bg: 'bg-emerald-400',
    hex: '#10b981',
    tag: 'SUPPLY',
  },
  objective: {
    border: 'border-amber-400/90',
    text: 'text-amber-300',
    bg: 'bg-amber-400',
    hex: '#f59e0b',
    tag: 'OBJECTIVE',
  },
  location: {
    border: 'border-sky-400/90',
    text: 'text-sky-300',
    bg: 'bg-sky-400',
    hex: '#38bdf8',
    tag: 'MOVE',
  },
};

const PingIcon: React.FC<{ kind: TacticalPingKind; className?: string }> = ({ kind, className }) => {
  if (kind === 'enemy') return <Crosshair className={className} />;
  if (kind === 'loot') return <Package className={className} />;
  if (kind === 'objective') return <Flag className={className} />;
  return <MapPin className={className} />;
};

export const TacticalPingOverlay: React.FC<TacticalPingOverlayProps> = ({
  pings,
  squadMembers,
}) => {
  return (
    <div className="pointer-events-none fixed inset-0 z-0 overflow-hidden">
      {/* Friendly AI Squadmate In-World Callsign Markers */}
      {squadMembers.map((ally) => {
        if (!ally.visible) return null;
        return (
          <div
            key={ally.id}
            className="absolute will-change-transform"
            style={{
              left: `${ally.screenX}%`,
              top: `${ally.screenY}%`,
              transform: 'translate(-50%, -100%)',
            }}
          >
            <div className="flex flex-col items-center">
              <div className="flex items-center gap-1.5 rounded bg-slate-950/82 border border-slate-700/80 px-1.5 py-0.5 text-[10px] font-mono-tabular whitespace-nowrap">
                <span className="font-bold" style={{ color: ally.accentColor }}>
                  {ally.callsign}
                </span>
                <span className="text-slate-400">{ally.distance}m</span>
              </div>
              <div
                className="mt-0.5 w-2 h-2 rotate-45 border border-slate-950"
                style={{ backgroundColor: ally.accentColor }}
              />
            </div>
          </div>
        );
      })}

      {/* 3D-to-2D Projected Tactical Pings (On-Screen & Off-Screen Edge Arrows) */}
      {pings.map((ping) => {
        const style = PING_STYLE[ping.kind];
        return (
          <div
            key={ping.id}
            className="absolute will-change-transform"
            style={{
              left: `${ping.screenX}%`,
              top: `${ping.screenY}%`,
              transform: 'translate(-50%, -50%)',
            }}
          >
            {ping.offscreen ? (
              <div className="flex items-center gap-1.5 rounded-md bg-slate-950/90 border border-slate-700/85 px-2 py-1">
                <svg
                  width="12"
                  height="12"
                  viewBox="0 0 12 12"
                  style={{ transform: `rotate(${ping.edgeAngleDeg}deg)` }}
                >
                  <polygon points="11,6 2,1.5 4.2,6 2,10.5" fill={style.hex} />
                </svg>
                <PingIcon kind={ping.kind} className={`w-3 h-3 shrink-0 ${style.text}`} />
                <span className="text-[10px] font-mono-tabular font-bold text-white whitespace-nowrap">
                  {ping.distance}m
                </span>
              </div>
            ) : (
              <div className="flex flex-col items-center">
                <div
                  className={`rounded-md bg-slate-950/90 border ${style.border} px-2.5 py-1 shadow-md`}
                >
                  <div className="flex items-center gap-1.5 whitespace-nowrap">
                    <PingIcon kind={ping.kind} className={`w-3.5 h-3.5 shrink-0 ${style.text}`} />
                    <span className="font-display text-xs font-bold text-white leading-none">
                      {ping.label}
                    </span>
                    <span className={`text-[10px] font-mono-tabular font-bold ${style.text}`}>
                      {ping.distance}m
                    </span>
                  </div>
                  <div className="mt-0.5 flex items-center justify-between gap-2 text-[9px] font-mono-tabular text-slate-300 whitespace-nowrap">
                    <span>{ping.sublabel}</span>
                    <span className="text-slate-400">·</span>
                    <span className={style.text}>{ping.squadAck}</span>
                  </div>
                  <div className="mt-1 h-0.5 w-full rounded-full bg-slate-800 overflow-hidden">
                    <div
                      className={`h-full ${style.bg}`}
                      style={{ width: `${Math.round(ping.ttlRatio * 100)}%` }}
                    />
                  </div>
                </div>
                {/* Anchoring stem + tactical diamond */}
                <div className="w-px h-2.5" style={{ backgroundColor: style.hex }} />
                <div
                  className="w-2.5 h-2.5 rotate-45 border border-slate-950"
                  style={{ backgroundColor: style.hex }}
                />
              </div>
            )}
          </div>
        );
      })}
    </div>
  );
};
