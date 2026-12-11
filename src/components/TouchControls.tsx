import React, { useRef, useState } from 'react';
import { Anchor, Crosshair, Flame, RefreshCw, Shield, Target } from 'lucide-react';

interface TouchControlsProps {
  jetpackUnlocked: boolean;
  grappleReady: boolean;
  isAiming: boolean;
  onMoveInput: (forward: number, right: number) => void;
  onLookDelta: (dx: number, dy: number) => void;
  onFireChange: (active: boolean) => void;
  onAimToggle: () => void;
  onJumpChange: (pressed: boolean) => void;
  onReload: () => void;
  onSwapWeapon: () => void;
  onDeployGear: () => void;
  onGrapple: () => void;
}

const STICK_RADIUS = 42;

export const TouchControls: React.FC<TouchControlsProps> = ({
  jetpackUnlocked,
  grappleReady,
  isAiming,
  onMoveInput,
  onLookDelta,
  onFireChange,
  onAimToggle,
  onJumpChange,
  onReload,
  onSwapWeapon,
  onDeployGear,
  onGrapple,
}) => {
  const moveTouchIdRef = useRef<number | null>(null);
  const moveOriginRef = useRef<{ x: number; y: number }>({ x: 0, y: 0 });
  const lookTouchIdRef = useRef<number | null>(null);
  const lastLookPosRef = useRef<{ x: number; y: number }>({ x: 0, y: 0 });

  const [stickOffset, setStickOffset] = useState<{ x: number; y: number }>({ x: 0, y: 0 });

  const handleMoveStart = (e: React.TouchEvent<HTMLDivElement>) => {
    e.stopPropagation();
    if (moveTouchIdRef.current !== null) return;
    const t = e.changedTouches[0];
    if (!t) return;
    const rect = e.currentTarget.getBoundingClientRect();
    moveTouchIdRef.current = t.identifier;
    moveOriginRef.current = {
      x: rect.left + rect.width / 2,
      y: rect.top + rect.height / 2,
    };
  };

  const handleMoveMove = (e: React.TouchEvent<HTMLDivElement>) => {
    e.stopPropagation();
    if (moveTouchIdRef.current === null) return;
    for (let i = 0; i < e.changedTouches.length; i++) {
      const t = e.changedTouches[i];
      if (t.identifier !== moveTouchIdRef.current) continue;
      const dx = t.clientX - moveOriginRef.current.x;
      const dy = t.clientY - moveOriginRef.current.y;
      const dist = Math.hypot(dx, dy);
      const clamped = Math.min(STICK_RADIUS, dist);
      const angle = Math.atan2(dy, dx);
      const ox = dist > 0 ? Math.cos(angle) * clamped : 0;
      const oy = dist > 0 ? Math.sin(angle) * clamped : 0;
      setStickOffset({ x: ox, y: oy });
      onMoveInput(-oy / STICK_RADIUS, ox / STICK_RADIUS);
      break;
    }
  };

  const handleMoveEnd = (e: React.TouchEvent<HTMLDivElement>) => {
    e.stopPropagation();
    if (moveTouchIdRef.current === null) return;
    for (let i = 0; i < e.changedTouches.length; i++) {
      if (e.changedTouches[i].identifier === moveTouchIdRef.current) {
        moveTouchIdRef.current = null;
        setStickOffset({ x: 0, y: 0 });
        onMoveInput(0, 0);
        break;
      }
    }
  };

  const handleLookStart = (e: React.TouchEvent<HTMLDivElement>) => {
    if (lookTouchIdRef.current !== null) return;
    const t = e.changedTouches[0];
    if (!t) return;
    lookTouchIdRef.current = t.identifier;
    lastLookPosRef.current = { x: t.clientX, y: t.clientY };
  };

  const handleLookMove = (e: React.TouchEvent<HTMLDivElement>) => {
    if (lookTouchIdRef.current === null) return;
    for (let i = 0; i < e.changedTouches.length; i++) {
      const t = e.changedTouches[i];
      if (t.identifier !== lookTouchIdRef.current) continue;
      const dx = t.clientX - lastLookPosRef.current.x;
      const dy = t.clientY - lastLookPosRef.current.y;
      lastLookPosRef.current = { x: t.clientX, y: t.clientY };
      onLookDelta(dx, dy);
      break;
    }
  };

  const handleLookEnd = (e: React.TouchEvent<HTMLDivElement>) => {
    if (lookTouchIdRef.current === null) return;
    for (let i = 0; i < e.changedTouches.length; i++) {
      if (e.changedTouches[i].identifier === lookTouchIdRef.current) {
        lookTouchIdRef.current = null;
        break;
      }
    }
  };

  return (
    <div className="md:hidden pointer-events-none fixed inset-0 z-10 select-none touch-none">
      {/* Right-half touch drag area for camera aim */}
      <div
        className="pointer-events-auto fixed top-16 right-0 bottom-0 left-1/3"
        onTouchStart={handleLookStart}
        onTouchMove={handleLookMove}
        onTouchEnd={handleLookEnd}
        onTouchCancel={handleLookEnd}
      />

      {/* Left Virtual Movement Joystick */}
      <div
        className="pointer-events-auto fixed bottom-6 left-5 w-28 h-28 rounded-full bg-slate-950/55 border border-slate-600/60 flex items-center justify-center backdrop-blur-[1px]"
        onTouchStart={handleMoveStart}
        onTouchMove={handleMoveMove}
        onTouchEnd={handleMoveEnd}
        onTouchCancel={handleMoveEnd}
        aria-label="Virtual movement stick"
      >
        <div
          className="w-11 h-11 rounded-full bg-sky-400/75 border border-sky-200/80 shadow-lg"
          style={{
            transform: `translate(${stickOffset.x}px, ${stickOffset.y}px)`,
          }}
        />
      </div>

      {/* Right Action Cluster */}
      <div className="pointer-events-auto fixed bottom-5 right-4 flex flex-col items-end gap-2.5">
        <div className="flex items-center gap-2">
          <button
            type="button"
            onTouchStart={(e) => {
              e.stopPropagation();
              onGrapple();
            }}
            onClick={onGrapple}
            className={`w-11 h-11 rounded-full border flex items-center justify-center text-xs font-bold active:scale-95 transition-transform ${
              grappleReady
                ? 'bg-slate-950/80 border-amber-400/70 text-amber-300'
                : 'bg-slate-950/55 border-slate-700/60 text-slate-500'
            }`}
            aria-label="Grapple"
          >
            <Anchor className="w-4 h-4" />
          </button>
          <button
            type="button"
            onTouchStart={(e) => {
              e.stopPropagation();
              onDeployGear();
            }}
            onClick={onDeployGear}
            className="w-11 h-11 rounded-full bg-slate-950/80 border border-slate-600/70 text-slate-200 flex items-center justify-center active:scale-95 transition-transform"
            aria-label="Deploy Tactical Gear"
          >
            <Shield className="w-4 h-4" />
          </button>
          <button
            type="button"
            onTouchStart={(e) => {
              e.stopPropagation();
              onSwapWeapon();
            }}
            onClick={onSwapWeapon}
            className="px-3 h-11 rounded-full bg-slate-950/80 border border-slate-600/70 text-slate-200 text-[11px] font-mono-tabular font-bold active:scale-95 transition-transform"
            aria-label="Swap Weapon"
          >
            SWAP
          </button>
        </div>

        <div className="flex items-center gap-2.5">
          <button
            type="button"
            onTouchStart={(e) => {
              e.stopPropagation();
              onReload();
            }}
            onClick={onReload}
            className="w-12 h-12 rounded-full bg-slate-950/80 border border-slate-600/70 text-slate-200 flex items-center justify-center active:scale-95 transition-transform"
            aria-label="Reload"
          >
            <RefreshCw className="w-4 h-4" />
          </button>
          <button
            type="button"
            onTouchStart={(e) => {
              e.stopPropagation();
              onAimToggle();
            }}
            onClick={onAimToggle}
            className={`w-12 h-12 rounded-full border flex items-center justify-center active:scale-95 transition-transform ${
              isAiming
                ? 'bg-sky-500/85 border-sky-300 text-slate-950'
                : 'bg-slate-950/80 border-slate-600/70 text-slate-200'
            }`}
            aria-label="Aim Down Sights"
          >
            <Target className="w-5 h-5" />
          </button>
          <button
            type="button"
            onTouchStart={(e) => {
              e.stopPropagation();
              onJumpChange(true);
            }}
            onTouchEnd={(e) => {
              e.stopPropagation();
              onJumpChange(false);
            }}
            onTouchCancel={(e) => {
              e.stopPropagation();
              onJumpChange(false);
            }}
            className="w-12 h-12 rounded-full bg-slate-950/80 border border-sky-400/70 text-sky-300 flex items-center justify-center active:scale-95 transition-transform"
            aria-label={jetpackUnlocked ? 'Jump or Jetpack' : 'Jump'}
          >
            <Flame className="w-5 h-5" />
          </button>
          <button
            type="button"
            onTouchStart={(e) => {
              e.stopPropagation();
              onFireChange(true);
            }}
            onTouchEnd={(e) => {
              e.stopPropagation();
              onFireChange(false);
            }}
            onTouchCancel={(e) => {
              e.stopPropagation();
              onFireChange(false);
            }}
            className="w-16 h-16 rounded-full bg-rose-500/85 border-2 border-rose-300 text-white flex items-center justify-center shadow-lg shadow-rose-500/30 active:scale-95 transition-transform"
            aria-label="Fire Weapon"
          >
            <Crosshair className="w-7 h-7" />
          </button>
        </div>
      </div>
    </div>
  );
};
