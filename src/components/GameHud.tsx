import React from 'react';
import { Flame, Heart, Pause, Volume2, VolumeX, Zap } from 'lucide-react';
import type { HudSnapshot } from '../game/types';
import { CombatFeed } from './CombatFeed';
import { Minimap } from './Minimap';

interface GameHudProps {
  hud: HudSnapshot;
  muted: boolean;
  onToggleMute: () => void;
  onPause: () => void;
  onRequestLock: () => void;
}

const CARDINALS: { label: string; deg: number }[] = [
  { label: 'N', deg: 0 },
  { label: 'NE', deg: 45 },
  { label: 'E', deg: 90 },
  { label: 'SE', deg: 135 },
  { label: 'S', deg: 180 },
  { label: 'SW', deg: 225 },
  { label: 'W', deg: 270 },
  { label: 'NW', deg: 315 },
];

function wrapDeg(delta: number): number {
  let d = ((delta + 180) % 360 + 360) % 360 - 180;
  if (d < -180) d += 360;
  return d;
}

export const GameHud: React.FC<GameHudProps> = ({
  hud,
  muted,
  onToggleMute,
  onPause,
  onRequestLock,
}) => {
  const activeWeaponData = hud.weapons.find((w) => w.id === hud.activeWeapon) ?? hud.weapons[0];
  const healthPct = Math.max(0, Math.min(100, (hud.health / hud.maxHealth) * 100));
  const targetLocked = hud.pointingAtEnemy;
  const reticleColor = targetLocked ? '#f87171' : '#f8fafc';
  const spread = Math.max(0, Math.min(1.4, hud.crosshairSpread));

  // Aggregate directional screen-edge red flash intensities from active incoming hits
  let topEdge = 0;
  let rightEdge = 0;
  let bottomEdge = 0;
  let leftEdge = 0;
  for (const ind of hud.damageIndicators) {
    const rad = (ind.angleDeg * Math.PI) / 180;
    const cosA = Math.cos(rad); // +1 front/top, -1 rear/bottom
    const sinA = Math.sin(rad); // +1 right, -1 left
    if (cosA > 0) topEdge = Math.max(topEdge, cosA * ind.alpha);
    if (cosA < 0) bottomEdge = Math.max(bottomEdge, -cosA * ind.alpha);
    if (sinA > 0) rightEdge = Math.max(rightEdge, sinA * ind.alpha);
    if (sinA < 0) leftEdge = Math.max(leftEdge, -sinA * ind.alpha);
  }

  // Dynamic crosshair geometry metrics
  const blasterGap = 6 + spread * 13;
  const blasterLen = targetLocked ? 9.5 : 8;
  const shotgunRadius = (hud.isAiming ? 12 : 16) + spread * 12;
  const launcherScale = 1 + spread * 0.36;

  return (
    <div className="pointer-events-none fixed inset-0 z-10 select-none overflow-hidden">
      {/* Subtle full-perimeter impact flash */}
      {hud.damageFlashAlpha > 0.01 && (
        <div
          className="fixed inset-0"
          style={{
            opacity: hud.damageFlashAlpha * 0.35,
            boxShadow: 'inset 0 0 90px 18px rgba(239, 68, 68, 0.75)',
          }}
        />
      )}

      {/* Directional red screen-edge damage flashes */}
      {topEdge > 0.02 && (
        <div
          className="fixed top-0 left-0 right-0 h-28"
          style={{
            opacity: topEdge * 0.92,
            background:
              'linear-gradient(to bottom, rgba(239, 68, 68, 0.82) 0%, rgba(220, 38, 38, 0.32) 45%, rgba(220, 38, 38, 0) 100%)',
          }}
        />
      )}
      {bottomEdge > 0.02 && (
        <div
          className="fixed bottom-0 left-0 right-0 h-28"
          style={{
            opacity: bottomEdge * 0.92,
            background:
              'linear-gradient(to top, rgba(239, 68, 68, 0.82) 0%, rgba(220, 38, 38, 0.32) 45%, rgba(220, 38, 38, 0) 100%)',
          }}
        />
      )}
      {leftEdge > 0.02 && (
        <div
          className="fixed top-0 bottom-0 left-0 w-28"
          style={{
            opacity: leftEdge * 0.92,
            background:
              'linear-gradient(to right, rgba(239, 68, 68, 0.82) 0%, rgba(220, 38, 38, 0.32) 45%, rgba(220, 38, 38, 0) 100%)',
          }}
        />
      )}
      {rightEdge > 0.02 && (
        <div
          className="fixed top-0 bottom-0 right-0 w-28"
          style={{
            opacity: rightEdge * 0.92,
            background:
              'linear-gradient(to left, rgba(239, 68, 68, 0.82) 0%, rgba(220, 38, 38, 0.32) 45%, rgba(220, 38, 38, 0) 100%)',
          }}
        />
      )}

      {/* Precision directional threat arcs around center field */}
      {hud.damageIndicators.length > 0 && (
        <div className="fixed top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2">
          <svg width="260" height="260" viewBox="0 0 260 260" className="overflow-visible">
            {hud.damageIndicators.map((ind) => (
              <g
                key={ind.id}
                transform={`rotate(${ind.angleDeg} 130 130)`}
                opacity={ind.alpha}
              >
                <path
                  d="M 88,26 A 110,110 0 0,1 172,26"
                  fill="none"
                  stroke="#ef4444"
                  strokeWidth="6"
                  strokeLinecap="round"
                />
                <polygon points="130,8 139,24 121,24" fill="#fca5a5" />
              </g>
            ))}
          </svg>
        </div>
      )}

      {/* TOP-LEFT: Objective Tracker & Notification Toasts */}
      <div className="fixed top-5 left-5 flex flex-col gap-3 max-w-xs">
        <div className="bg-slate-950/80 border border-slate-700/80 rounded-lg px-4 py-3 text-slate-100">
          <div className="text-xs font-medium text-sky-400 tracking-wide">Primary Objective</div>
          <div className="mt-1 flex items-baseline justify-between gap-4">
            <span className="font-display text-base font-bold text-white">
              Eliminate all enemies
            </span>
            <span className="font-mono-tabular text-sm font-bold text-sky-300 whitespace-nowrap">
              {hud.enemiesKilled} / {hud.totalEnemies}
            </span>
          </div>
          {!hud.jetpackUnlocked && (
            <div className="mt-2 pt-2 border-t border-slate-800 text-xs text-slate-300 flex items-center justify-between gap-2">
              <span>Optional: Collect Jetpack</span>
              <span className="text-sky-400 font-medium">Central Platform</span>
            </div>
          )}
        </div>

        {/* Notification Toasts */}
        {hud.toasts.map((toast) => {
          const borderAccent =
            toast.accent === 'emerald'
              ? 'border-emerald-500/70'
              : toast.accent === 'amber'
                ? 'border-amber-500/70'
                : toast.accent === 'rose'
                  ? 'border-rose-500/70'
                  : 'border-sky-500/70';
          return (
            <div
              key={toast.id}
              className={`bg-slate-950/88 border ${borderAccent} rounded-lg px-3.5 py-2.5 text-slate-100`}
            >
              <div className="font-display text-sm font-bold text-white">{toast.title}</div>
              {toast.subtitle && (
                <div className="mt-0.5 text-xs text-slate-300">{toast.subtitle}</div>
              )}
            </div>
          );
        })}
      </div>

      {/* TOP-CENTER: Tactical Compass Bar */}
      <div className="fixed top-5 left-1/2 -translate-x-1/2 w-[360px] max-w-[52vw]">
        <div className="relative h-10 bg-slate-950/80 border border-slate-700/80 rounded-lg overflow-hidden">
          {/* Center tick */}
          <div className="absolute left-1/2 top-0 bottom-0 w-px bg-sky-400/70 -translate-x-1/2" />

          {/* Cardinal markers */}
          {CARDINALS.map((c) => {
            const rel = wrapDeg(c.deg - hud.playerYawDeg);
            if (Math.abs(rel) > 78) return null;
            const leftPct = 50 + (rel / 78) * 46;
            const major = c.label.length === 1;
            return (
              <div
                key={c.label}
                className="absolute top-1/2 -translate-y-1/2 -translate-x-1/2 font-mono-tabular"
                style={{ left: `${leftPct}%` }}
              >
                <span
                  className={
                    major
                      ? 'text-xs font-bold text-slate-100'
                      : 'text-[10px] font-medium text-slate-400'
                  }
                >
                  {c.label}
                </span>
              </div>
            );
          })}

          {/* Enemy & Pickup blips */}
          {hud.compassBlips.map((blip) => {
            if (Math.abs(blip.angleDeg) > 78) return null;
            const leftPct = 50 + (blip.angleDeg / 78) * 46;
            const isEnemy = blip.kind === 'enemy';
            const size = isEnemy ? (blip.distance < 16 ? 10 : 8) : 7;
            return (
              <div
                key={blip.id}
                className="absolute bottom-1 -translate-x-1/2"
                style={{ left: `${leftPct}%` }}
              >
                <div
                  style={{
                    width: `${size}px`,
                    height: `${size}px`,
                    transform: 'rotate(45deg)',
                    backgroundColor: isEnemy
                      ? blip.alerted
                        ? '#ef4444'
                        : '#f97316'
                      : '#38bdf8',
                  }}
                />
              </div>
            );
          })}
        </div>
      </div>

      {/* TOP-RIGHT: Utility Controls, 2D Arena Mini-Map & Scrolling Combat Feed */}
      <div className="fixed top-5 right-5 flex flex-col items-end gap-2.5">
        <div className="pointer-events-auto flex items-center gap-2">
          <button
            type="button"
            onClick={onToggleMute}
            aria-label={muted ? 'Unmute audio' : 'Mute audio'}
            className="h-9 w-9 flex items-center justify-center rounded-lg bg-slate-950/85 border border-slate-700/80 text-slate-200 hover:bg-slate-800 hover:text-white transition-colors"
          >
            {muted ? <VolumeX className="w-4 h-4" /> : <Volume2 className="w-4 h-4" />}
          </button>
          <button
            type="button"
            onClick={onPause}
            aria-label="Pause game"
            className="h-9 px-3 flex items-center gap-1.5 rounded-lg bg-slate-950/85 border border-slate-700/80 text-slate-200 hover:bg-slate-800 hover:text-white transition-colors text-xs font-medium whitespace-nowrap"
          >
            <Pause className="w-3.5 h-3.5" />
            <span>Pause</span>
          </button>
        </div>

        <Minimap
          layout={hud.minimapLayout}
          playerPos={hud.playerPos}
          playerYawDeg={hud.playerYawDeg}
          enemies={hud.minimapEnemies}
          remainingEnemies={Math.max(0, hud.totalEnemies - hud.enemiesKilled)}
        />

        <CombatFeed
          entries={hud.combatFeed}
          comboCount={hud.comboCount}
          comboTimerRatio={hud.comboTimerRatio}
        />
      </div>

      {/* CENTER: Dynamic Expanding & Target-Morphing Crosshair + Hitmarker */}
      <div className="fixed top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2">
        <svg width="96" height="96" viewBox="0 0 96 96" className="overflow-visible">
          {hud.activeWeapon === 'blaster' && (
            <g stroke={reticleColor} strokeWidth="2.1" strokeLinecap="round">
              {/* 4 dynamic expanding ticks */}
              <line x1="48" y1={48 - blasterGap - blasterLen} x2="48" y2={48 - blasterGap} />
              <line x1="48" y1={48 + blasterGap} x2="48" y2={48 + blasterGap + blasterLen} />
              <line x1={48 - blasterGap - blasterLen} y1="48" x2={48 - blasterGap} y2="48" />
              <line x1={48 + blasterGap} y1="48" x2={48 + blasterGap + blasterLen} y2="48" />

              {/* Morphs shape when hovering an enemy: adds corner lock-on brackets & diamond pip */}
              {targetLocked ? (
                <>
                  <path
                    d="M 35,39 L 35,35 L 39,35 M 57,35 L 61,35 L 61,39 M 61,57 L 61,61 L 57,61 M 39,61 L 35,61 L 35,57"
                    fill="none"
                    stroke="#fca5a5"
                    strokeWidth="1.8"
                  />
                  <polygon points="48,44.5 51.5,48 48,51.5 44.5,48" fill={reticleColor} stroke="none" />
                </>
              ) : (
                <circle cx="48" cy="48" r="2" fill={reticleColor} stroke="none" />
              )}
            </g>
          )}

          {hud.activeWeapon === 'shotgun' && (
            <g stroke={reticleColor} strokeWidth="2" fill="none">
              <circle cx="48" cy="48" r={shotgunRadius} opacity="0.92" />
              {/* Expanding outer cardinal notches */}
              <line x1="48" y1={48 - shotgunRadius - 5} x2="48" y2={48 - shotgunRadius + 2} />
              <line x1="48" y1={48 + shotgunRadius - 2} x2="48" y2={48 + shotgunRadius + 5} />
              <line x1={48 - shotgunRadius - 5} y1="48" x2={48 - shotgunRadius + 2} y2="48" />
              <line x1={48 + shotgunRadius - 2} y1="48" x2={48 + shotgunRadius + 5} y2="48" />

              {/* Shape morph on enemy target: sharp rotated diamond core */}
              {targetLocked ? (
                <polygon
                  points="48,41 55,48 48,55 41,48"
                  stroke="#fca5a5"
                  strokeWidth="1.8"
                  fill="rgba(248, 113, 113, 0.25)"
                />
              ) : (
                <circle cx="48" cy="48" r="2.1" fill={reticleColor} stroke="none" />
              )}
            </g>
          )}

          {hud.activeWeapon === 'launcher' && (
            <g fill="none">
              <g
                transform={`translate(48 48) scale(${launcherScale}) translate(-48 -48)`}
              >
                <polygon
                  points="48,30 63.5,39 63.5,57 48,66 32.5,57 32.5,39"
                  stroke={reticleColor}
                  strokeWidth="1.85"
                  opacity="0.9"
                />
                {targetLocked && (
                  <polygon
                    points="48,36 58,48 48,60 38,48"
                    stroke="#fca5a5"
                    strokeWidth="1.5"
                    opacity="0.95"
                  />
                )}
              </g>
              <circle cx="48" cy="48" r={targetLocked ? '3' : '2.2'} fill={reticleColor} />
              {hud.chargeRatio > 0.02 && (
                <circle
                  cx="48"
                  cy="48"
                  r="26"
                  stroke="#fb923c"
                  strokeWidth="3.2"
                  strokeDasharray={`${hud.chargeRatio * 163.36} 163.36`}
                  transform="rotate(-90 48 48)"
                />
              )}
            </g>
          )}

          {/* Crisp Hitmarker X ticks */}
          {hud.hitMarkerAlpha > 0.05 && (
            <g
              stroke="#fb923c"
              strokeWidth="2.5"
              strokeLinecap="round"
              opacity={hud.hitMarkerAlpha}
            >
              <line x1="36" y1="36" x2="42" y2="42" />
              <line x1="60" y1="36" x2="54" y2="42" />
              <line x1="36" y1="60" x2="42" y2="54" />
              <line x1="60" y1="60" x2="54" y2="54" />
            </g>
          )}
        </svg>
      </div>

      {/* BOTTOM-LEFT: Health, Stance & Jetpack Fuel */}
      <div className="fixed bottom-5 left-5 flex flex-col gap-2.5 w-64">
        {hud.jetpackUnlocked && (
          <div className="bg-slate-950/80 border border-slate-700/80 rounded-lg px-3.5 py-2.5">
            <div className="flex items-center justify-between text-xs">
              <span className="flex items-center gap-1.5 font-medium text-sky-300">
                <Flame className="w-3.5 h-3.5" />
                Jetpack Thrusters
              </span>
              <span className="font-mono-tabular text-slate-300">
                {Math.round(hud.jetpackFuel * 100)}%
              </span>
            </div>
            <div className="mt-1.5 h-2 rounded-full bg-slate-800 overflow-hidden">
              <div
                className="h-full bg-sky-400 transition-[width] duration-75"
                style={{ width: `${Math.round(hud.jetpackFuel * 100)}%` }}
              />
            </div>
          </div>
        )}

        <div className="bg-slate-950/80 border border-slate-700/80 rounded-lg px-4 py-3">
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-2">
              <Heart
                className={`w-4 h-4 ${
                  healthPct <= 30 ? 'text-rose-400' : 'text-emerald-400'
                }`}
              />
              <span className="font-display text-2xl font-bold font-mono-tabular text-white leading-none">
                {hud.health}
              </span>
              <span className="text-xs text-slate-400 font-mono-tabular">/ {hud.maxHealth}</span>
            </div>
            <span className="text-xs font-medium text-slate-300 capitalize">
              {hud.stance}
            </span>
          </div>
          <div className="mt-2 h-2.5 rounded-full bg-slate-800 overflow-hidden">
            <div
              className={`h-full transition-[width] duration-100 ${
                healthPct <= 30
                  ? 'bg-rose-500'
                  : healthPct <= 60
                    ? 'bg-amber-400'
                    : 'bg-emerald-400'
              }`}
              style={{ width: `${healthPct}%` }}
            />
          </div>
        </div>
      </div>

      {/* BOTTOM-CENTER: Subtle pointer-lock click prompt when unlocked */}
      {!hud.pointerLocked && (
        <div className="pointer-events-auto fixed bottom-5 left-1/2 -translate-x-1/2">
          <button
            type="button"
            onClick={onRequestLock}
            className="bg-slate-950/85 border border-slate-700/80 hover:border-sky-400/70 rounded-lg px-4 py-2 text-xs text-slate-200 hover:text-white transition-colors whitespace-nowrap"
          >
            Click arena to lock mouse aim · WASD move · Left Click fire · Space jump
          </button>
        </div>
      )}

      {/* BOTTOM-RIGHT: Weapon Arsenal & Energy Counter */}
      <div className="fixed bottom-5 right-5 flex flex-col items-end gap-2.5 w-68">
        {/* Weapon Slot Selector Indicator */}
        <div className="flex items-center gap-1.5">
          {hud.weapons.map((w) => {
            const isActive = w.id === hud.activeWeapon;
            return (
              <div
                key={w.id}
                className={`px-2.5 py-1.5 rounded-md border text-xs font-medium whitespace-nowrap ${
                  !w.owned
                    ? 'bg-slate-950/45 border-slate-800/70 text-slate-600'
                    : isActive
                      ? 'bg-slate-900/95 border-sky-400 text-white'
                      : 'bg-slate-950/75 border-slate-700/80 text-slate-300'
                }`}
              >
                <span className="font-mono-tabular mr-1.5 opacity-70">{w.slot}</span>
                <span>{w.id === 'blaster' ? 'Blaster' : w.id === 'shotgun' ? 'Shotgun' : 'Launcher'}</span>
              </div>
            );
          })}
        </div>

        {/* Active Weapon Energy Card */}
        <div className="w-full bg-slate-950/80 border border-slate-700/80 rounded-lg px-4 py-3">
          <div className="flex items-center justify-between gap-3">
            <div className="flex items-center gap-2 min-w-0">
              <Zap className="w-4 h-4 shrink-0" style={{ color: activeWeaponData.accentColor }} />
              <span className="font-display text-sm font-bold text-white truncate">
                {activeWeaponData.name}
              </span>
            </div>
            <div className="font-mono-tabular text-sm font-bold text-white whitespace-nowrap">
              {activeWeaponData.ammo}
              <span className="text-xs font-normal text-slate-400">
                {' '}
                / {activeWeaponData.maxAmmo}
              </span>
            </div>
          </div>

          <div className="mt-2 h-2.5 rounded-full bg-slate-800 overflow-hidden">
            <div
              className="h-full transition-[width] duration-75"
              style={{
                width: `${Math.round(activeWeaponData.ammoRatio * 100)}%`,
                backgroundColor: activeWeaponData.accentColor,
              }}
            />
          </div>

          <div className="mt-1.5 flex items-center justify-between text-[11px] text-slate-400">
            <span>
              {activeWeaponData.id === 'launcher'
                ? 'Hold Left Click to charge'
                : activeWeaponData.isCooling
                  ? 'Recharging energy core'
                  : 'Right Click to zoom aim'}
            </span>
            <span className="font-mono-tabular">1–3 / Scroll</span>
          </div>
        </div>
      </div>
    </div>
  );
};
