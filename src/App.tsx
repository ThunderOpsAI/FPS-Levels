import React, { useCallback, useEffect, useRef, useState } from 'react';
import { GameHud } from './components/GameHud';
import { MenuOverlays } from './components/MenuOverlays';
import { audioEngine } from './game/audio';
import { FpsEngine } from './game/FpsEngine';
import { WEAPON_SPECS, type HudSnapshot } from './game/types';

const INITIAL_HUD: HudSnapshot = {
  phase: 'intro',
  pointerLocked: false,
  health: 100,
  maxHealth: 100,
  stance: 'stand',
  jetpackUnlocked: false,
  jetpackFuel: 1,
  jetpackActive: false,
  activeWeapon: 'blaster',
  weapons: [
    {
      id: 'blaster',
      name: WEAPON_SPECS.blaster.name,
      slot: 1,
      owned: true,
      ammo: WEAPON_SPECS.blaster.maxAmmo,
      maxAmmo: WEAPON_SPECS.blaster.maxAmmo,
      ammoRatio: 1,
      isCooling: false,
      accentColor: WEAPON_SPECS.blaster.accentColor,
    },
    {
      id: 'shotgun',
      name: WEAPON_SPECS.shotgun.name,
      slot: 2,
      owned: false,
      ammo: WEAPON_SPECS.shotgun.maxAmmo,
      maxAmmo: WEAPON_SPECS.shotgun.maxAmmo,
      ammoRatio: 1,
      isCooling: false,
      accentColor: WEAPON_SPECS.shotgun.accentColor,
    },
    {
      id: 'launcher',
      name: WEAPON_SPECS.launcher.name,
      slot: 3,
      owned: false,
      ammo: WEAPON_SPECS.launcher.maxAmmo,
      maxAmmo: WEAPON_SPECS.launcher.maxAmmo,
      ammoRatio: 1,
      isCooling: false,
      accentColor: WEAPON_SPECS.launcher.accentColor,
    },
  ],
  chargeRatio: 0,
  isAiming: false,
  pointingAtEnemy: false,
  crosshairSpread: 0,
  hitMarkerAlpha: 0,
  damageFlashAlpha: 0,
  damageIndicators: [],
  playerYawDeg: 0,
  playerPos: { x: 0, y: 3, z: 24.5 },
  compassBlips: [],
  minimapLayout: {
    bounds: { minX: -31, maxX: 31, minZ: -31, maxZ: 31 },
    rects: [],
    ramps: [],
  },
  minimapEnemies: [],
  combatFeed: [],
  comboCount: 0,
  comboTimerRatio: 0,
  enemiesKilled: 0,
  totalEnemies: 8,
  stats: {
    elapsedSeconds: 0,
    enemiesKilled: 0,
    totalEnemies: 8,
    shotsFired: 0,
    shotsHit: 0,
    pickupsCollected: 0,
  },
  toasts: [],
};

export function App() {
  const canvasMountRef = useRef<HTMLDivElement | null>(null);
  const engineRef = useRef<FpsEngine | null>(null);

  const [hud, setHud] = useState<HudSnapshot>(INITIAL_HUD);
  const [muted, setMuted] = useState(false);
  const [sensitivity, setSensitivity] = useState(1.0);
  const [webglError, setWebglError] = useState(false);

  useEffect(() => {
    const mount = canvasMountRef.current;
    if (!mount) return;

    try {
      const engine = new FpsEngine(
        mount,
        (snapshot) => setHud(snapshot),
        () => setWebglError(true),
      );
      engineRef.current = engine;
    } catch {
      setWebglError(true);
    }

    return () => {
      engineRef.current?.dispose();
      engineRef.current = null;
    };
  }, []);

  const handleStart = useCallback(() => {
    engineRef.current?.startNewGame();
  }, []);

  const handleResume = useCallback(() => {
    engineRef.current?.resumeGame();
  }, []);

  const handlePause = useCallback(() => {
    engineRef.current?.pauseGame();
  }, []);

  const handleRequestLock = useCallback(() => {
    engineRef.current?.requestPointerLock();
  }, []);

  const handleToggleMute = useCallback(() => {
    setMuted((prev) => {
      const next = !prev;
      audioEngine.setMuted(next);
      return next;
    });
  }, []);

  const handleSensitivityChange = useCallback((val: number) => {
    setSensitivity(val);
    engineRef.current?.setSensitivity(val);
  }, []);

  return (
    <main className="relative w-full h-full overflow-hidden bg-slate-950">
      {/* Isolated WebGL canvas container — never torn down on React HUD updates */}
      <div ref={canvasMountRef} className="w-full h-full" />

      {webglError && (
        <div className="fixed inset-0 z-30 flex items-center justify-center bg-slate-950 p-6">
          <div className="max-w-md rounded-xl border border-slate-800 bg-slate-900 p-6 text-center">
            <h2 className="font-display text-xl font-bold text-white">
              WebGL Graphics Unavailable
            </h2>
            <p className="mt-2 text-sm text-slate-300">
              Your browser context lost WebGL support. Reload the page to restart the 3D arena.
            </p>
          </div>
        </div>
      )}

      {!webglError && hud.phase === 'playing' && (
        <GameHud
          hud={hud}
          muted={muted}
          onToggleMute={handleToggleMute}
          onPause={handlePause}
          onRequestLock={handleRequestLock}
        />
      )}

      {!webglError && (
        <MenuOverlays
          hud={hud}
          muted={muted}
          sensitivity={sensitivity}
          onStart={handleStart}
          onResume={handleResume}
          onRestart={handleStart}
          onToggleMute={handleToggleMute}
          onSensitivityChange={handleSensitivityChange}
        />
      )}
    </main>
  );
}

export default App;
