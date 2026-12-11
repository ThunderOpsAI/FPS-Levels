import React, { useEffect, useRef, useState } from 'react';
import {
  AlertTriangle,
  Anchor,
  CloudFog,
  Crosshair,
  Eye,
  Flame,
  Heart,
  MapPin,
  Moon,
  Pause,
  Radio,
  Shield,
  Snowflake,
  Sun,
  Users,
  Volume2,
  VolumeX,
  Wind,
} from 'lucide-react';
import type {
  HudSnapshot,
  KillstreakId,
  MinimapLayout,
  MinimapPingMarker,
  TacticalGearId,
  TacticalPingHud,
} from '../game/types';
import { CombatFeed } from './CombatFeed';
import { KillstreakBar } from './KillstreakBar';
import { Minimap } from './Minimap';
import { ObjectiveTracker } from './ObjectiveTracker';
import { TacticalGear } from './TacticalGear';
import { TacticalPingOverlay } from './TacticalPingOverlay';
import { TouchControls } from './TouchControls';

interface GameHudProps {
  hud: HudSnapshot;
  muted: boolean;
  onToggleMute: () => void;
  onPause: () => void;
  onRequestLock: () => void;
  onCycleTimeOfDay: () => void;
  onCycleWeather: () => void;
  onSelectGear: (id: TacticalGearId) => void;
  onDeployGear: () => void;
  onSwapBackpack: () => void;
  onDeployBackpack: () => void;
  onToggleInspect: () => void;
  onTriggerPing: () => void;
  onActivateKillstreak: (id: KillstreakId) => void;
  onTouchMove?: (forward: number, right: number) => void;
  onTouchLook?: (dx: number, dy: number) => void;
  onTouchFire?: (active: boolean) => void;
  onTouchAimToggle?: () => void;
  onTouchJump?: (pressed: boolean) => void;
  onTouchReload?: () => void;
  onTouchSwapWeapon?: () => void;
  onTouchGrapple?: () => void;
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
  let d = (((delta + 180) % 360) + 360) % 360 - 180;
  if (d < -180) d += 360;
  return d;
}

const MINIMAP_PING_PERSIST_MS = 5000;
const MINIMAP_PING_FADE_MS = 1000;
const MINIMAP_PING_PULSE_PERIOD_MS = 1200;

function buildActiveMinimapPings(
  tacticalPings: TacticalPingHud[],
  nowMs: number,
  fallbackCreatedMap: Map<number, number>,
): MinimapPingMarker[] {
  const liveIds = new Set<number>();
  const active: MinimapPingMarker[] = [];

  for (const ping of tacticalPings) {
    liveIds.add(ping.id);
    let createdAt = ping.createdAt;
    if (!createdAt) {
      const cached = fallbackCreatedMap.get(ping.id);
      if (cached !== undefined) {
        createdAt = cached;
      } else {
        createdAt = nowMs;
        fallbackCreatedMap.set(ping.id, nowMs);
      }
    }
    const maxExpiresAt = createdAt + MINIMAP_PING_PERSIST_MS;
    const expiresAt = ping.expiresAt ? Math.min(ping.expiresAt, maxExpiresAt) : maxExpiresAt;
    const elapsedMs = Math.max(0, nowMs - createdAt);
    const remainingMs = expiresAt - nowMs;

    if (elapsedMs >= MINIMAP_PING_PERSIST_MS || remainingMs <= 0) {
      continue;
    }

    const remainingRatio = Math.max(0, Math.min(1, remainingMs / MINIMAP_PING_PERSIST_MS));
    const opacity =
      remainingMs < MINIMAP_PING_FADE_MS
        ? Math.max(0, remainingMs / MINIMAP_PING_FADE_MS)
        : 1;
    const pulsePhase = (elapsedMs % MINIMAP_PING_PULSE_PERIOD_MS) / MINIMAP_PING_PULSE_PERIOD_MS;

    active.push({
      id: ping.id,
      kind: ping.kind,
      label: ping.label,
      worldX: ping.worldX,
      worldZ: ping.worldZ,
      distance: ping.distance,
      createdAt,
      expiresAt,
      opacity,
      pulsePhase,
      remainingRatio,
    });
  }

  for (const id of Array.from(fallbackCreatedMap.keys())) {
    if (!liveIds.has(id)) {
      fallbackCreatedMap.delete(id);
    }
  }

  return active;
}

function useMinimapTacticalPings(
  baseLayout: MinimapLayout,
  tacticalPings: TacticalPingHud[],
): MinimapLayout {
  const fallbackPingCreatedRef = useRef<Map<number, number>>(new Map());
  const latestPingsRef = useRef<TacticalPingHud[]>(tacticalPings);
  latestPingsRef.current = tacticalPings;

  const [minimapLayout, setMinimapLayout] = useState<MinimapLayout>(() => ({
    ...baseLayout,
    activePings: buildActiveMinimapPings(
      tacticalPings,
      Date.now(),
      fallbackPingCreatedRef.current,
    ),
  }));

  // Monitor hud.tacticalPings and automatically fade out and remove markers from minimapLayout
  // state once their 5-second duration has elapsed.
  useEffect(() => {
    const now = Date.now();
    const initialPings = buildActiveMinimapPings(
      tacticalPings,
      now,
      fallbackPingCreatedRef.current,
    );
    setMinimapLayout((prev) => {
      const sameLayout =
        prev.bounds === baseLayout.bounds &&
        prev.rects === baseLayout.rects &&
        prev.ramps === baseLayout.ramps &&
        prev.tacticalMarkers === baseLayout.tacticalMarkers;
      if (sameLayout && initialPings.length === 0 && (prev.activePings?.length ?? 0) === 0) {
        return prev;
      }
      return {
        ...baseLayout,
        activePings: initialPings,
      };
    });

    if (initialPings.length === 0) return;

    let rafId = 0;
    let expiryTimer: number | null = null;
    let cancelled = false;

    const scheduleNextExpiryCleanup = (pings: MinimapPingMarker[], currentMs: number) => {
      if (expiryTimer !== null) {
        window.clearTimeout(expiryTimer);
        expiryTimer = null;
      }
      if (pings.length === 0) return;
      const earliestExpiry = pings.reduce(
        (minExp, marker) => Math.min(minExp, marker.expiresAt),
        Number.POSITIVE_INFINITY,
      );
      const delayMs = Math.max(0, earliestExpiry - currentMs + 16);
      expiryTimer = window.setTimeout(() => {
        if (cancelled) return;
        const cleanupNow = Date.now();
        const remaining = buildActiveMinimapPings(
          latestPingsRef.current,
          cleanupNow,
          fallbackPingCreatedRef.current,
        );
        setMinimapLayout((prev) => ({
          ...prev,
          activePings: remaining,
        }));
        scheduleNextExpiryCleanup(remaining, cleanupNow);
      }, delayMs);
    };

    scheduleNextExpiryCleanup(initialPings, now);

    const tick = () => {
      if (cancelled) return;
      const currentMs = Date.now();
      const filteredPings = buildActiveMinimapPings(
        latestPingsRef.current,
        currentMs,
        fallbackPingCreatedRef.current,
      );
      setMinimapLayout((prev) => ({
        ...prev,
        activePings: filteredPings,
      }));
      if (filteredPings.length > 0) {
        rafId = window.requestAnimationFrame(tick);
      }
    };

    rafId = window.requestAnimationFrame(tick);
    return () => {
      cancelled = true;
      window.cancelAnimationFrame(rafId);
      if (expiryTimer !== null) {
        window.clearTimeout(expiryTimer);
      }
    };
  }, [baseLayout, tacticalPings]);

  return minimapLayout;
}

export const GameHud: React.FC<GameHudProps> = ({
  hud,
  muted,
  onToggleMute,
  onPause,
  onRequestLock,
  onCycleTimeOfDay,
  onCycleWeather,
  onSelectGear,
  onDeployGear,
  onSwapBackpack,
  onDeployBackpack,
  onToggleInspect,
  onTriggerPing,
  onActivateKillstreak,
  onTouchMove,
  onTouchLook,
  onTouchFire,
  onTouchAimToggle,
  onTouchJump,
  onTouchReload,
  onTouchSwapWeapon,
  onTouchGrapple,
}) => {
  const minimapLayout = useMinimapTacticalPings(hud.minimapLayout, hud.tacticalPings);

  const activeWeaponData = hud.weapons.find((w) => w.id === hud.activeWeapon) ?? hud.weapons[0];
  const healthPct = Math.max(0, Math.min(100, (hud.health / hud.maxHealth) * 100));
  const targetLocked = hud.pointingAtEnemy;
  const reticleColor = targetLocked ? '#f87171' : '#f8fafc';
  const spread = Math.max(0, Math.min(1.4, hud.crosshairSpread));

  let topEdge = 0;
  let rightEdge = 0;
  let bottomEdge = 0;
  let leftEdge = 0;
  for (const ind of hud.damageIndicators) {
    const rad = (ind.angleDeg * Math.PI) / 180;
    const cosA = Math.cos(rad);
    const sinA = Math.sin(rad);
    if (cosA > 0) topEdge = Math.max(topEdge, cosA * ind.alpha);
    if (cosA < 0) bottomEdge = Math.max(bottomEdge, -cosA * ind.alpha);
    if (sinA > 0) rightEdge = Math.max(rightEdge, sinA * ind.alpha);
    if (sinA < 0) leftEdge = Math.max(leftEdge, -sinA * ind.alpha);
  }

  const rifleGap = 5.5 + spread * 12.5;
  const rifleLen = targetLocked ? 9.5 : 8;
  const shotgunRadius = (hud.isAiming ? 12 : 16) + spread * 12;
  const isLowAmmo = activeWeaponData.ammo <= Math.max(1, Math.floor(activeWeaponData.magSize * 0.25));
  const hitColor = hud.hitMarkerHeadshot ? '#facc15' : '#fb923c';
  const tdmMinutes = Math.floor(Math.max(0, hud.tdm.remainingSeconds) / 60);
  const tdmSeconds = Math.max(0, hud.tdm.remainingSeconds) % 60;
  const tdmClockLabel = `${tdmMinutes}:${tdmSeconds.toString().padStart(2, '0')}`;
  const tdmDifficultyLabel =
    hud.tdm.difficulty === 'recruit'
      ? 'Recruit Bots'
      : hud.tdm.difficulty === 'veteran'
        ? 'Veteran Bots'
        : 'Standard Bots';

  return (
    <div className="pointer-events-none fixed inset-0 z-10 select-none overflow-hidden">
      {/* 3D-to-2D Projected Tactical Ping & Friendly Squad Indicators */}
      <TacticalPingOverlay pings={hud.tacticalPings} squadMembers={hud.squadMembers} />

      {/* M24 Marksman 3.4x Tactical Sniper Scope Overlay */}
      {hud.sniperScopeActive && (
        <div className="fixed inset-0 z-0 flex items-center justify-center">
          <div
            className="w-full h-full"
            style={{
              background:
                'radial-gradient(circle at center, transparent 0%, transparent 33%, rgba(5, 8, 13, 0.96) 35.5%, rgba(5, 8, 13, 0.99) 100%)',
            }}
          />
          <svg
            className="fixed inset-0 w-full h-full"
            viewBox="0 0 1000 1000"
            preserveAspectRatio="xMidYMid slice"
          >
            <line x1="0" y1="500" x2="1000" y2="500" stroke="rgba(15,23,42,0.85)" strokeWidth="2" />
            <line x1="500" y1="0" x2="500" y2="1000" stroke="rgba(15,23,42,0.85)" strokeWidth="2" />
            <line x1="360" y1="500" x2="640" y2="500" stroke="rgba(226,232,240,0.75)" strokeWidth="1.2" />
            <line x1="500" y1="360" x2="500" y2="640" stroke="rgba(226,232,240,0.75)" strokeWidth="1.2" />
            {[-90, -60, -30, 30, 60, 90].map((off) => (
              <g key={off} stroke="rgba(226,232,240,0.8)" strokeWidth="1.2">
                <line x1={500 + off} y1="494" x2={500 + off} y2="506" />
                <line x1="494" y1={500 + off} x2="506" y2={500 + off} />
              </g>
            ))}
            <circle cx="500" cy="500" r="3.2" fill={targetLocked ? '#ef4444' : '#f59e0b'} />
            <circle cx="500" cy="500" r="245" fill="none" stroke="rgba(148,163,184,0.3)" strokeWidth="2" />
          </svg>
        </div>
      )}

      {/* TDM Respawn Countdown Overlay & Spawn Protection Notice */}
      {hud.gameMode === 'tdm' && hud.tdm.respawnRemainingSec > 0 && (
        <div className="fixed inset-0 z-20 flex items-center justify-center bg-slate-950/65">
          <div className="rounded-xl bg-slate-950/95 border border-rose-500/50 px-7 py-5 text-center shadow-2xl">
            <div className="text-xs font-mono-tabular font-bold uppercase tracking-wider text-rose-400">
              Eliminated by Bravo
            </div>
            <div className="mt-1 font-display text-2xl font-bold text-white">
              Respawning in{' '}
              <span className="font-mono-tabular text-sky-400">
                {hud.tdm.respawnRemainingSec.toFixed(1)}s
              </span>
            </div>
            <div className="mt-1.5 text-xs font-mono-tabular text-slate-400">
              Alpha {hud.tdm.alphaScore} · Bravo {hud.tdm.bravoScore}
            </div>
          </div>
        </div>
      )}

      {hud.gameMode === 'tdm' &&
        hud.tdm.respawnRemainingSec <= 0 &&
        hud.tdm.spawnProtectionActive && (
          <div className="fixed top-20 left-1/2 -translate-x-1/2 z-10 px-3 py-1 rounded bg-slate-950/88 border border-sky-400/50 text-[11px] font-mono-tabular font-semibold text-sky-300">
            Spawn Protection Active
          </div>
        )}

      {/* Damage flashes & subtle Flashbang glare */}
      {hud.flashGlareAlpha > 0.01 && (
        <div
          className="fixed inset-0 bg-amber-50"
          style={{ opacity: Math.min(0.62, hud.flashGlareAlpha) }}
        />
      )}
      {hud.damageFlashAlpha > 0.01 && (
        <div
          className="fixed inset-0"
          style={{
            opacity: hud.damageFlashAlpha * 0.35,
            boxShadow: 'inset 0 0 90px 18px rgba(239, 68, 68, 0.78)',
          }}
        />
      )}
      {topEdge > 0.02 && (
        <div
          className="fixed top-0 left-0 right-0 h-28"
          style={{
            opacity: topEdge * 0.9,
            background:
              'linear-gradient(to bottom, rgba(239, 68, 68, 0.82) 0%, rgba(220, 38, 38, 0.3) 45%, rgba(220, 38, 38, 0) 100%)',
          }}
        />
      )}
      {bottomEdge > 0.02 && (
        <div
          className="fixed bottom-0 left-0 right-0 h-28"
          style={{
            opacity: bottomEdge * 0.9,
            background:
              'linear-gradient(to top, rgba(239, 68, 68, 0.82) 0%, rgba(220, 38, 38, 0.3) 45%, rgba(220, 38, 38, 0) 100%)',
          }}
        />
      )}
      {leftEdge > 0.02 && (
        <div
          className="fixed top-0 bottom-0 left-0 w-28"
          style={{
            opacity: leftEdge * 0.9,
            background:
              'linear-gradient(to right, rgba(239, 68, 68, 0.82) 0%, rgba(220, 38, 38, 0.3) 45%, rgba(220, 38, 38, 0) 100%)',
          }}
        />
      )}
      {rightEdge > 0.02 && (
        <div
          className="fixed top-0 bottom-0 right-0 w-28"
          style={{
            opacity: rightEdge * 0.9,
            background:
              'linear-gradient(to left, rgba(239, 68, 68, 0.82) 0%, rgba(220, 38, 38, 0.3) 45%, rgba(220, 38, 38, 0) 100%)',
          }}
        />
      )}

      {hud.damageIndicators.length > 0 && (
        <div className="fixed top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2">
          <svg width="260" height="260" viewBox="0 0 260 260" className="overflow-visible">
            {hud.damageIndicators.map((ind) => (
              <g key={ind.id} transform={`rotate(${ind.angleDeg} 130 130)`} opacity={ind.alpha}>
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

      {/* MOBILE COMPACT TOP BAR (< md) */}
      <div className="md:hidden fixed top-2.5 left-2.5 right-2.5 z-20 flex items-center justify-between gap-2">
        {hud.gameMode === 'tdm' ? (
          <div className="bg-slate-950/90 border border-sky-500/45 rounded-lg px-2.5 py-1.5 flex items-center gap-2 text-xs font-mono-tabular">
            <span className="font-bold text-sky-400">A {hud.tdm.alphaScore}</span>
            <span className="text-slate-600">-</span>
            <span className="font-bold text-rose-400">B {hud.tdm.bravoScore}</span>
            <span className="text-slate-600">·</span>
            <span className="text-white font-bold">{tdmClockLabel}</span>
            <span className="text-slate-600">·</span>
            <span className="text-slate-300">
              {hud.tdm.playerKills}/{hud.tdm.playerDeaths}
            </span>
          </div>
        ) : (
          <div className="bg-slate-950/90 border border-amber-500/45 rounded-lg px-2.5 py-1.5 text-xs font-mono-tabular truncate max-w-[65vw]">
            <span className="font-bold text-amber-400">{hud.missionCode}</span>
            <span className="text-slate-600 mx-1.5">·</span>
            <span className="text-slate-200">
              {hud.objectives.find((o) => o.active)?.title ?? hud.sectorName}
            </span>
          </div>
        )}

        <div className="pointer-events-auto flex items-center gap-1.5 shrink-0">
          <button
            type="button"
            onClick={onToggleMute}
            aria-label={muted ? 'Unmute audio' : 'Mute audio'}
            className="h-8 w-8 flex items-center justify-center rounded-lg bg-slate-950/90 border border-slate-700/80 text-slate-200"
          >
            {muted ? <VolumeX className="w-3.5 h-3.5" /> : <Volume2 className="w-3.5 h-3.5" />}
          </button>
          <button
            type="button"
            onClick={onPause}
            aria-label="Pause game"
            className="h-8 px-2.5 flex items-center gap-1 rounded-lg bg-slate-950/90 border border-slate-700/80 text-slate-200 text-xs font-medium"
          >
            <Pause className="w-3.5 h-3.5" />
            <span>Pause</span>
          </button>
        </div>
      </div>

      {/* MOBILE COMPACT BOTTOM STATUS (< md) */}
      <div className="md:hidden fixed bottom-2.5 left-1/2 -translate-x-1/2 z-10 bg-slate-950/88 border border-slate-700/80 rounded-lg px-3 py-1.5 flex items-center gap-2.5 text-[11px] font-mono-tabular whitespace-nowrap">
        <span className={healthPct <= 30 ? 'text-rose-400 font-bold' : 'text-emerald-400 font-bold'}>
          HP {hud.health}
        </span>
        <span className="text-slate-600">·</span>
        <span className="text-white font-bold">{activeWeaponData.shortLabel}</span>
        <span className={isLowAmmo ? 'text-rose-400 font-bold' : 'text-sky-300 font-bold'}>
          {activeWeaponData.ammo}/{activeWeaponData.reserveAmmo}
        </span>
      </div>

      {/* MOBILE TOUCH CONTROLS (< md) */}
      {onTouchMove &&
        onTouchLook &&
        onTouchFire &&
        onTouchAimToggle &&
        onTouchJump &&
        onTouchReload &&
        onTouchSwapWeapon &&
        onTouchGrapple && (
          <TouchControls
            jetpackUnlocked={hud.jetpackUnlocked}
            grappleReady={hud.grapple.ready}
            isAiming={hud.isAiming}
            onMoveInput={onTouchMove}
            onLookDelta={onTouchLook}
            onFireChange={onTouchFire}
            onAimToggle={onTouchAimToggle}
            onJumpChange={onTouchJump}
            onReload={onTouchReload}
            onSwapWeapon={onTouchSwapWeapon}
            onDeployGear={onDeployGear}
            onGrapple={onTouchGrapple}
          />
        )}

      {/* TOP-LEFT: Story ObjectiveTracker or TDM Scoreboard, Killstreaks + Notification Toasts */}
      <div className="hidden md:flex fixed top-4 left-4 flex-col gap-2.5 w-72">
        {hud.gameMode === 'tdm' ? (
          <div className="bg-slate-950/92 border border-sky-500/40 rounded-lg px-3.5 py-3 text-slate-100 shadow-lg">
            <div className="flex items-center justify-between text-[11px] font-mono-tabular">
              <span className="font-bold uppercase tracking-wider text-sky-400">
                TDM · {tdmDifficultyLabel}
              </span>
              <span className="font-bold text-white">{tdmClockLabel}</span>
            </div>

            <div className="mt-2 grid grid-cols-3 items-center gap-2 border-y border-slate-800/90 py-2">
              <div>
                <div className="text-[10px] font-mono-tabular uppercase text-sky-300">Alpha</div>
                <div className="font-display text-2xl font-bold font-mono-tabular text-sky-400 leading-none">
                  {hud.tdm.alphaScore}
                </div>
              </div>
              <div className="text-center">
                <div className="text-[10px] font-mono-tabular text-slate-400">FIRST TO</div>
                <div className="font-mono-tabular text-sm font-bold text-amber-300">
                  {hud.tdm.scoreLimit}
                </div>
              </div>
              <div className="text-right">
                <div className="text-[10px] font-mono-tabular uppercase text-rose-300">Bravo</div>
                <div className="font-display text-2xl font-bold font-mono-tabular text-rose-400 leading-none">
                  {hud.tdm.bravoScore}
                </div>
              </div>
            </div>

            <div className="mt-2 flex items-center justify-between text-[11px] font-mono-tabular text-slate-300">
              <span className="truncate">{hud.currentCallout ?? hud.sectorName}</span>
              <span className="whitespace-nowrap text-slate-200">
                K {hud.tdm.playerKills} · D {hud.tdm.playerDeaths}
              </span>
            </div>
          </div>
        ) : (
          <ObjectiveTracker
            missionCode={hud.missionCode}
            missionTitle={hud.missionTitle}
            sectorName={hud.sectorName}
            currentCallout={hud.currentCallout}
            objectives={hud.objectives}
            relayHealthRatio={hud.relayHealthRatio}
          />
        )}

        <KillstreakBar
          killstreak={hud.killstreak}
          onActivate={onActivateKillstreak}
        />

        {hud.toasts.map((toast) => {
          const borderAccent =
            toast.accent === 'emerald'
              ? 'border-emerald-500/75'
              : toast.accent === 'amber'
                ? 'border-amber-500/75'
                : toast.accent === 'rose'
                  ? 'border-rose-500/75'
                  : 'border-sky-500/75';
          return (
            <div
              key={toast.id}
              className={`bg-slate-950/92 border ${borderAccent} rounded-lg px-3.5 py-2.5 text-slate-100`}
            >
              <div className="font-display text-sm font-bold text-white">{toast.title}</div>
              {toast.subtitle && (
                <div className="mt-0.5 text-xs text-slate-300">{toast.subtitle}</div>
              )}
            </div>
          );
        })}
      </div>

      {/* TOP-CENTER: Tactical Compass + Commander Radio Comms */}
      <div className="hidden md:flex fixed top-4 left-1/2 -translate-x-1/2 flex-col items-center gap-2 w-[390px] max-w-[54vw]">
        <div className="relative w-full h-10 bg-slate-950/88 border border-slate-700/80 rounded-lg overflow-hidden">
          <div className="absolute left-1/2 top-0 bottom-0 w-px bg-amber-400/75 -translate-x-1/2" />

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

          {hud.compassBlips.map((blip) => {
            if (Math.abs(blip.angleDeg) > 78) return null;
            const leftPct = 50 + (blip.angleDeg / 78) * 46;
            if (blip.kind === 'objective') {
              return (
                <div
                  key={blip.id}
                  className="absolute top-1 -translate-x-1/2 flex flex-col items-center"
                  style={{ left: `${leftPct}%` }}
                >
                  <div className="w-2.5 h-2.5 rotate-45 bg-amber-400 border border-slate-950" />
                  <span className="mt-0.5 text-[9px] font-mono-tabular font-bold text-amber-300 leading-none">
                    {Math.round(blip.distance)}m
                  </span>
                </div>
              );
            }
            if (blip.kind === 'ping') {
              const pingColor =
                blip.pingKind === 'enemy'
                  ? '#ef4444'
                  : blip.pingKind === 'loot'
                    ? '#10b981'
                    : blip.pingKind === 'objective'
                      ? '#f59e0b'
                      : '#38bdf8';
              return (
                <div
                  key={blip.id}
                  className="absolute top-1 -translate-x-1/2 flex flex-col items-center"
                  style={{ left: `${leftPct}%` }}
                >
                  <div
                    className="w-2.5 h-2.5 rounded-full border border-slate-950"
                    style={{ backgroundColor: pingColor }}
                  />
                  <span
                    className="mt-0.5 text-[9px] font-mono-tabular font-bold leading-none"
                    style={{ color: pingColor }}
                  >
                    {Math.round(blip.distance)}m
                  </span>
                </div>
              );
            }
            const isEnemy = blip.kind === 'enemy';
            const size = isEnemy ? (blip.distance < 20 ? 9 : 7) : 7;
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

        {hud.sniperWarningAlpha > 0.08 && (
          <div
            className="w-full bg-rose-950/92 border border-rose-500 rounded-lg px-3.5 py-2 flex items-center justify-center gap-2 text-xs font-mono-tabular font-bold text-rose-200 tracking-wide"
            style={{ opacity: Math.min(1, hud.sniperWarningAlpha) }}
          >
            <AlertTriangle className="w-4 h-4 text-rose-400 shrink-0" />
            <span>SNIPER LASER LOCK — TAKE COVER OR DEPLOY SMOKE</span>
          </div>
        )}

        {hud.radioComms && (
          <div
            className="w-full bg-slate-950/90 border border-amber-500/60 rounded-lg px-3.5 py-2 text-xs text-slate-100"
            style={{ opacity: hud.radioComms.alpha }}
          >
            <div className="flex items-center gap-1.5 text-[11px] font-mono-tabular font-bold text-amber-400">
              <Radio className="w-3.5 h-3.5" />
              <span>{hud.radioComms.speaker}</span>
            </div>
            <div className="mt-0.5 text-slate-200 leading-snug">{hud.radioComms.message}</div>
          </div>
        )}
      </div>

      {/* TOP-RIGHT: Controls, Radar & Combat Feed */}
      <div className="hidden md:flex fixed top-4 right-4 flex-col items-end gap-2.5">
        <div className="pointer-events-auto flex items-center gap-2">
          <button
            type="button"
            onClick={onCycleWeather}
            title="Cycle Global Weather & Visibility [U]"
            aria-label="Cycle weather condition"
            className="h-9 px-2.5 flex items-center gap-1.5 rounded-lg bg-slate-950/88 border border-slate-700/80 text-slate-200 hover:border-sky-400/75 hover:text-white transition-colors text-[11px] font-mono-tabular whitespace-nowrap"
          >
            {hud.weather.presetId === 'siberian_blizzard' ? (
              <Wind className="w-3.5 h-3.5 text-sky-300" />
            ) : hud.weather.presetId === 'sandstorm' ? (
              <Wind className="w-3.5 h-3.5 text-orange-400" />
            ) : hud.weather.presetId === 'arctic_snow' ? (
              <Snowflake className="w-3.5 h-3.5 text-sky-300" />
            ) : hud.weather.presetId === 'desert_haze' ? (
              <Sun className="w-3.5 h-3.5 text-orange-300" />
            ) : hud.weather.presetId === 'coastal_fog' ? (
              <CloudFog className="w-3.5 h-3.5 text-slate-300" />
            ) : (
              <Sun className="w-3.5 h-3.5 text-amber-300" />
            )}
            <span>{hud.weather.label}</span>
            <span className="text-slate-500">·</span>
            <span
              className={
                hud.weather.presetId === 'sandstorm' || hud.weather.presetId === 'desert_haze'
                  ? 'text-orange-300'
                  : 'text-sky-300'
              }
            >
              {hud.weather.visibilityMeters}m
            </span>
            <span className="text-[10px] text-slate-400">[U]</span>
          </button>
          <button
            type="button"
            onClick={onCycleTimeOfDay}
            title="Cycle Time of Day [T]"
            aria-label="Cycle time of day"
            className="h-9 px-2.5 flex items-center gap-1.5 rounded-lg bg-slate-950/88 border border-slate-700/80 text-slate-200 hover:border-amber-400/75 hover:text-white transition-colors text-[11px] font-mono-tabular whitespace-nowrap"
          >
            {hud.isNight ? (
              <Moon className="w-3.5 h-3.5 text-sky-400" />
            ) : (
              <Sun className="w-3.5 h-3.5 text-amber-400" />
            )}
            <span>{hud.timeOfDayLabel}</span>
            <span className="text-[10px] text-slate-400">[T]</span>
          </button>
          <button
            type="button"
            onClick={onToggleMute}
            aria-label={muted ? 'Unmute audio' : 'Mute audio'}
            className="h-9 w-9 flex items-center justify-center rounded-lg bg-slate-950/88 border border-slate-700/80 text-slate-200 hover:bg-slate-800 hover:text-white transition-colors"
          >
            {muted ? <VolumeX className="w-4 h-4" /> : <Volume2 className="w-4 h-4" />}
          </button>
          <button
            type="button"
            onClick={onPause}
            aria-label="Pause game"
            className="h-9 px-3 flex items-center gap-1.5 rounded-lg bg-slate-950/88 border border-slate-700/80 text-slate-200 hover:bg-slate-800 hover:text-white transition-colors text-xs font-medium whitespace-nowrap"
          >
            <Pause className="w-3.5 h-3.5" />
            <span>Pause</span>
          </button>
        </div>

        <Minimap
          layout={minimapLayout}
          playerPos={hud.playerPos}
          playerYawDeg={hud.playerYawDeg}
          enemies={hud.minimapEnemies}
          squadMembers={hud.squadMembers}
          tacticalPings={minimapLayout.activePings ?? []}
          objective={hud.minimapObjective}
          remainingEnemies={Math.max(0, hud.totalEnemies - hud.enemiesKilled)}
          uavActive={hud.killstreak.uavActive}
          uavSweepAngleDeg={hud.killstreak.uavSweepAngleDeg}
          levelTheme={hud.levelTheme}
        />

        {/* Compact Live Operator Coins & XP Level Bar */}
        <div className="w-[186px] bg-slate-950/88 border border-slate-700/80 rounded-lg px-2.5 py-1.5 text-[11px] font-mono-tabular">
          <div className="flex items-center justify-between">
            <span className="font-bold text-amber-400">
              {hud.economy.coins.toLocaleString()} Coins
            </span>
            <span className="font-bold text-sky-300">LV {hud.economy.level}</span>
          </div>
          <div className="mt-1 h-1 w-full rounded-full bg-slate-800 overflow-hidden">
            <div
              className="h-full bg-sky-400 transition-all duration-200"
              style={{ width: `${Math.round(hud.economy.levelProgressRatio * 100)}%` }}
            />
          </div>
          <div className="mt-1 flex items-center justify-between text-[10px] text-slate-400">
            <span>
              {hud.economy.currentLevelXp}/{hud.economy.xpForNextLevel} XP
            </span>
            {hud.economy.matchCoinsEarned > 0 && (
              <span className="text-emerald-400">+{hud.economy.matchCoinsEarned}</span>
            )}
          </div>
        </div>

        <CombatFeed
          entries={hud.combatFeed}
          comboCount={hud.comboCount}
          comboTimerRatio={hud.comboTimerRatio}
        />
      </div>

      {/* CENTER: Weapon Reticle, Headshot Hitmarker & Grapple Lock */}
      <div
        className={`fixed top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 flex flex-col items-center transition-opacity duration-150 ${
          hud.weaponInspect.active ? 'opacity-20' : 'opacity-100'
        }`}
      >
        {!hud.sniperScopeActive && (
          <svg width="96" height="96" viewBox="0 0 96 96" className="overflow-visible">
            {hud.activeWeapon === 'm870' ? (
              <g stroke={reticleColor} strokeWidth="2" fill="none">
                <circle cx="48" cy="48" r={shotgunRadius} opacity="0.9" />
                <line x1="48" y1={48 - shotgunRadius - 5} x2="48" y2={48 - shotgunRadius + 2} />
                <line x1="48" y1={48 + shotgunRadius - 2} x2="48" y2={48 + shotgunRadius + 5} />
                <line x1={48 - shotgunRadius - 5} y1="48" x2={48 - shotgunRadius + 2} y2="48" />
                <line x1={48 + shotgunRadius - 2} y1="48" x2={48 + shotgunRadius + 5} y2="48" />
                <circle cx="48" cy="48" r="2" fill={reticleColor} stroke="none" />
              </g>
            ) : hud.activeWeapon === 'm32' ? (
              <g stroke={reticleColor} strokeWidth="1.9" fill="none">
                <path d="M 34,42 L 34,54 M 62,42 L 62,54" />
                <line x1="40" y1="48" x2="56" y2="48" />
                <line x1="44" y1="56" x2="52" y2="56" opacity="0.7" />
                <line x1="46" y1="63" x2="50" y2="63" opacity="0.5" />
                <circle cx="48" cy="48" r="2.2" fill="#f97316" stroke="none" />
              </g>
            ) : (
              <g stroke={reticleColor} strokeWidth="2" strokeLinecap="round">
                <line x1="48" y1={48 - rifleGap - rifleLen} x2="48" y2={48 - rifleGap} />
                <line x1="48" y1={48 + rifleGap} x2="48" y2={48 + rifleGap + rifleLen} />
                <line x1={48 - rifleGap - rifleLen} y1="48" x2={48 - rifleGap} y2="48" />
                <line x1={48 + rifleGap} y1="48" x2={48 + rifleGap + rifleLen} y2="48" />
                <circle cx="48" cy="48" r={targetLocked ? '2.6' : '1.8'} fill={reticleColor} stroke="none" />
              </g>
            )}

            {hud.grapple.ready && hud.grapple.targetValid && (
              <circle
                cx="48"
                cy="48"
                r="23"
                fill="none"
                stroke="#f59e0b"
                strokeWidth="1.4"
                strokeDasharray="6 10"
                opacity="0.75"
              />
            )}

            {hud.hitMarkerAlpha > 0.05 && (
              <g
                stroke={hitColor}
                strokeWidth={hud.hitMarkerHeadshot ? '3.2' : '2.4'}
                strokeLinecap="round"
                opacity={hud.hitMarkerAlpha}
              >
                <line x1="35" y1="35" x2="42" y2="42" />
                <line x1="61" y1="35" x2="54" y2="42" />
                <line x1="35" y1="61" x2="42" y2="54" />
                <line x1="61" y1="61" x2="54" y2="54" />
              </g>
            )}
          </svg>
        )}

        <div className="mt-1 flex flex-col items-center gap-1">
          {hud.shieldBlockedAlpha > 0.08 && (
            <div
              className="px-2.5 py-0.5 rounded bg-slate-950/92 border border-sky-400/80 text-[11px] font-mono-tabular font-bold text-sky-300 flex items-center gap-1.5"
              style={{ opacity: Math.min(1, hud.shieldBlockedAlpha) }}
            >
              <Shield className="w-3 h-3 text-sky-400" />
              <span>SHIELD BLOCKED · FLANK OR FLASH / FRAG</span>
            </div>
          )}
          {hud.inSmokeScreen && (
            <div className="px-2.5 py-0.5 rounded bg-slate-950/88 border border-slate-500/70 text-[11px] font-mono-tabular font-bold text-slate-200">
              CONCEALED IN SMOKE · ENEMY LOS BLOCKED
            </div>
          )}
          {hud.grapple.active ? (
            <div className="px-2.5 py-0.5 rounded bg-slate-950/85 border border-amber-500/70 text-[11px] font-mono-tabular font-bold text-amber-300">
              GRAPPLE ACTIVE · SPACE TO VAULT
            </div>
          ) : hud.grapple.ready && hud.grapple.targetValid && !hud.sniperScopeActive ? (
            <div className="px-2 py-0.5 rounded bg-slate-950/80 border border-amber-500/50 text-[11px] font-mono-tabular text-amber-300">
              [E] GRAPPLE · {hud.grapple.targetDistance}m
            </div>
          ) : null}

          {activeWeaponData.isReloading ? (
            <div className="px-2.5 py-0.5 rounded bg-slate-950/85 border border-slate-700 text-[11px] font-mono-tabular text-slate-200">
              RELOADING {Math.round(activeWeaponData.reloadProgress * 100)}%
            </div>
          ) : isLowAmmo && activeWeaponData.reserveAmmo > 0 ? (
            <div className="px-2 py-0.5 rounded bg-slate-950/85 border border-rose-500/60 text-[11px] font-mono-tabular text-rose-300">
              LOW AMMO · [R] RELOAD
            </div>
          ) : null}
        </div>
      </div>

      {/* BOTTOM-LEFT: AI Squad Orders, Grappling Hook, Jetpack & Health */}
      <div className="hidden md:flex fixed bottom-4 left-4 flex-col gap-2 w-64">
        {hud.squadMembers.length > 0 && (
          <div className="bg-slate-950/88 border border-slate-700/80 rounded-lg px-3.5 py-2">
            <div className="flex items-center justify-between text-xs">
              <span className="flex items-center gap-1.5 font-medium text-slate-200">
                <Users className="w-3.5 h-3.5 text-sky-400" />
                Fireteam Vanguard
              </span>
              <button
                type="button"
                onClick={onTriggerPing}
                title="Mark Enemy, Loot, Objective or Position [V]"
                className="pointer-events-auto flex items-center gap-1 rounded bg-slate-900 border border-slate-700 hover:border-sky-400/80 px-1.5 py-0.5 text-[10px] font-mono-tabular text-sky-300 hover:text-white transition-colors whitespace-nowrap"
              >
                <MapPin className="w-2.5 h-2.5" />
                <span>[V] Ping</span>
              </button>
            </div>
            <div className="mt-1.5 space-y-1">
              {hud.squadMembers.map((ally) => (
                <div
                  key={ally.id}
                  className="flex items-center justify-between gap-2 text-[11px] font-mono-tabular"
                >
                  <span className="font-bold whitespace-nowrap" style={{ color: ally.accentColor }}>
                    {ally.callsign}
                  </span>
                  <span className="text-slate-300 truncate text-right">{ally.orderText}</span>
                </div>
              ))}
            </div>
          </div>
        )}

        <div className="bg-slate-950/88 border border-slate-700/80 rounded-lg px-3.5 py-2">
          <div className="flex items-center justify-between text-xs">
            <span className="flex items-center gap-1.5 font-medium text-amber-300">
              <Anchor className="w-3.5 h-3.5" />
              Grappling Hook [E]
            </span>
            <span className="font-mono-tabular text-[11px] text-slate-300">
              {hud.grapple.active
                ? 'ENGAGED'
                : hud.grapple.ready
                  ? 'READY'
                  : `${Math.round(hud.grapple.cooldownRatio * 100)}%`}
            </span>
          </div>
          <div className="mt-1.5 h-1.5 rounded-full bg-slate-800 overflow-hidden">
            <div
              className={`h-full transition-[width] duration-75 ${
                hud.grapple.active ? 'bg-emerald-400' : 'bg-amber-400'
              }`}
              style={{ width: `${Math.round(hud.grapple.cooldownRatio * 100)}%` }}
            />
          </div>
        </div>

        {hud.jetpackUnlocked && (
          <div className="bg-slate-950/88 border border-slate-700/80 rounded-lg px-3.5 py-2">
            <div className="flex items-center justify-between text-xs">
              <span className="flex items-center gap-1.5 font-medium text-sky-300">
                <Flame className="w-3.5 h-3.5" />
                Jetpack Thrusters
              </span>
              <span className="font-mono-tabular text-[11px] text-slate-300">
                {Math.round(hud.jetpackFuel * 100)}%
              </span>
            </div>
            <div className="mt-1.5 h-1.5 rounded-full bg-slate-800 overflow-hidden">
              <div
                className="h-full bg-sky-400 transition-[width] duration-75"
                style={{ width: `${Math.round(hud.jetpackFuel * 100)}%` }}
              />
            </div>
          </div>
        )}

        <div className="bg-slate-950/88 border border-slate-700/80 rounded-lg px-4 py-3">
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-2">
              <Heart
                className={`w-4 h-4 ${healthPct <= 30 ? 'text-rose-400' : 'text-emerald-400'}`}
              />
              <span className="font-display text-2xl font-bold font-mono-tabular text-white leading-none">
                {hud.health}
              </span>
              <span className="text-xs text-slate-400 font-mono-tabular">/ {hud.maxHealth}</span>
            </div>
            <span className="text-xs font-medium text-slate-300 capitalize">{hud.stance}</span>
          </div>
          <div className="mt-2 h-2 rounded-full bg-slate-800 overflow-hidden">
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

      {/* BOTTOM-CENTER: Tactical Backpack, Utility Belt & Pointer-Lock Prompt */}
      <div className="hidden md:flex fixed bottom-4 left-1/2 -translate-x-1/2 flex-col items-center gap-2">
        {!hud.pointerLocked && (
          <button
            type="button"
            onClick={onRequestLock}
            className="pointer-events-auto bg-slate-950/90 border border-slate-700/80 hover:border-amber-400/75 rounded-lg px-4 py-1.5 text-xs text-slate-200 hover:text-white transition-colors whitespace-nowrap"
          >
            Click to lock mouse aim · WASD Move · E Grapple · G Gear · {hud.backpack.swapHotkeyLabel} Swap Pack · U Weather · V Ping · B Streak
          </button>
        )}

        <TacticalGear
          items={hud.tacticalGear}
          selectedId={hud.selectedGear}
          backpack={hud.backpack}
          onSelectGear={onSelectGear}
          onDeployGear={onDeployGear}
          onSwapBackpack={onSwapBackpack}
          onDeployBackpack={onDeployBackpack}
        />
      </div>

      {/* BOTTOM-RIGHT: Weapon Inspection Detail Card & 6-Slot Realistic Arsenal */}
      <div className="hidden md:flex fixed bottom-4 right-4 flex-col items-end gap-2 w-80">
        {hud.weaponInspect.active && (
          <div className="w-full bg-slate-950/92 border border-amber-500/65 rounded-lg px-3.5 py-2.5">
            <div className="flex items-center justify-between gap-2">
              <div className="flex items-center gap-1.5 text-xs font-display font-bold text-amber-300">
                <Eye className="w-3.5 h-3.5" />
                <span>Inspecting · {activeWeaponData.shortLabel}</span>
              </div>
              <span className="text-[10px] font-mono-tabular text-slate-400">
                {hud.weaponInspect.stageLabel}
              </span>
            </div>
            <div className="mt-1.5 flex items-center justify-between text-[11px] font-mono-tabular text-slate-300">
              <span>{hud.weaponInspect.damage} DMG</span>
              <span className="text-slate-600">·</span>
              <span>{hud.weaponInspect.rpm} RPM</span>
              <span className="text-slate-600">·</span>
              <span>{hud.weaponInspect.fireModeLabel}</span>
            </div>
            <div className="mt-1.5 h-1 rounded-full bg-slate-800 overflow-hidden">
              <div
                className="h-full bg-amber-400 transition-[width] duration-75"
                style={{ width: `${Math.round(hud.weaponInspect.progress * 100)}%` }}
              />
            </div>
            <div className="mt-1 text-[10px] text-slate-400">
              Move mouse to angle · [I] or Fire to exit
            </div>
          </div>
        )}

        <div className="flex items-center gap-1 flex-wrap justify-end">
          {hud.weapons.map((w) => {
            const isActive = w.id === hud.activeWeapon;
            return (
              <div
                key={w.id}
                className={`px-2 py-1 rounded border text-[11px] font-mono-tabular whitespace-nowrap ${
                  !w.owned
                    ? 'bg-slate-950/45 border-slate-800/70 text-slate-600'
                    : isActive
                      ? 'bg-slate-900/95 border-amber-400 text-white font-bold'
                      : 'bg-slate-950/80 border-slate-700/80 text-slate-300'
                }`}
              >
                <span className="mr-1 opacity-65">{w.slot}</span>
                <span>{w.shortLabel}</span>
              </div>
            );
          })}
        </div>

        <div className="w-full bg-slate-950/88 border border-slate-700/80 rounded-lg px-4 py-3">
          <div className="flex items-baseline justify-between gap-3">
            <div className="min-w-0">
              <div className="flex items-center gap-1.5">
                <Crosshair
                  className="w-3.5 h-3.5 shrink-0"
                  style={{ color: activeWeaponData.accentColor }}
                />
                <span className="font-display text-sm font-bold text-white truncate">
                  {activeWeaponData.name}
                </span>
              </div>
              <div className="flex items-center gap-1.5 flex-wrap text-[11px] text-slate-400 font-mono-tabular mt-0.5">
                <span>{activeWeaponData.caliber}</span>
                {activeWeaponData.attachmentTags.length > 0 && (
                  <>
                    <span className="text-slate-600">·</span>
                    <span className="text-sky-300 font-bold">
                      {activeWeaponData.attachmentTags.join(' · ')}
                    </span>
                  </>
                )}
              </div>
            </div>

            <div className="font-mono-tabular text-right whitespace-nowrap">
              <span
                className={`font-display text-2xl font-bold leading-none ${
                  isLowAmmo ? 'text-rose-400' : 'text-white'
                }`}
              >
                {activeWeaponData.ammo}
              </span>
              <span className="text-xs text-slate-400"> / {activeWeaponData.reserveAmmo}</span>
            </div>
          </div>

          <div className="mt-2 h-2 rounded-full bg-slate-800 overflow-hidden">
            <div
              className="h-full transition-[width] duration-75"
              style={{
                width: `${
                  activeWeaponData.isReloading
                    ? Math.round(activeWeaponData.reloadProgress * 100)
                    : Math.round((activeWeaponData.ammo / activeWeaponData.magSize) * 100)
                }%`,
                backgroundColor: activeWeaponData.isReloading
                  ? '#38bdf8'
                  : activeWeaponData.accentColor,
              }}
            />
          </div>

          <div className="mt-1.5 flex items-center justify-between gap-2 text-[11px] text-slate-400">
            <span className="truncate">
              {activeWeaponData.isReloading
                ? 'Reloading magazine...'
                : activeWeaponData.id === 'm24'
                  ? 'Right Click 3.4x Scope'
                  : activeWeaponData.id === 'm32'
                    ? 'Arcing 40mm HE'
                    : '[R] Reload · RMB ADS'}
            </span>
            <div className="flex items-center gap-2 shrink-0">
              <button
                type="button"
                onClick={onToggleInspect}
                disabled={!hud.weaponInspect.canInspect && !hud.weaponInspect.active}
                title="Inspect Weapon [I]"
                className={`pointer-events-auto flex items-center gap-1 rounded border px-1.5 py-0.5 text-[10px] font-mono-tabular transition-colors whitespace-nowrap ${
                  hud.weaponInspect.active
                    ? 'bg-amber-500/20 border-amber-400 text-amber-300'
                    : 'bg-slate-900 border-slate-700 text-slate-300 hover:border-amber-400/75 hover:text-white disabled:opacity-40'
                }`}
              >
                <Eye className="w-2.5 h-2.5" />
                <span>[I] Inspect</span>
              </button>
              <span className="font-mono-tabular">1–6 / Q</span>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};
