import React from 'react';
import {
  CheckCircle2,
  Crosshair,
  Flag,
  MapPin,
  Play,
  RotateCcw,
  Shield,
  Target,
  Trophy,
  Volume2,
  VolumeX,
} from 'lucide-react';
import {
  WEAPON_ORDER,
  WEAPON_SPECS,
  type HudSnapshot,
  type MissionId,
} from '../game/types';

interface MissionBriefingProps {
  hud: HudSnapshot;
  muted: boolean;
  onStart: () => void;
  onResumeCheckpoint: () => void;
  onClearProgress: () => void;
  onSelectMission: (id: MissionId) => void;
  onToggleMute: () => void;
}

function formatTime(seconds: number): string {
  const m = Math.floor(seconds / 60);
  const s = Math.floor(seconds % 60);
  return `${m}:${s.toString().padStart(2, '0')}`;
}

export const MissionBriefing: React.FC<MissionBriefingProps> = ({
  hud,
  muted,
  onStart,
  onResumeCheckpoint,
  onClearProgress,
  onSelectMission,
  onToggleMute,
}) => {
  const { bounds, rects, ramps, tacticalMarkers } = hud.minimapLayout;
  const worldW = Math.max(1, bounds.maxX - bounds.minX);
  const worldH = Math.max(1, bounds.maxZ - bounds.minZ);

  const svgW = 320;
  const svgH = 340;
  const padX = 16;
  const padY = 16;
  const innerW = svgW - padX * 2;
  const innerH = svgH - padY * 2;

  const toX = (wx: number) => padX + ((wx - bounds.minX) / worldW) * innerW;
  const toY = (wz: number) => padY + ((wz - bounds.minZ) / worldH) * innerH;
  const toW = (dx: number) => (dx / worldW) * innerW;
  const toH = (dz: number) => (dz / worldH) * innerH;

  const routePoints = tacticalMarkers
    .map((m) => `${toX(m.x).toFixed(1)},${toY(m.z).toFixed(1)}`)
    .join(' ');

  const isArctic = hud.levelTheme === 'arctic';
  const savedCp = hud.progress.savedCheckpoint;
  const hasSavedState =
    savedCp !== null ||
    hud.progress.completed ||
    hud.progress.unlockedWeapons.length > 2 ||
    hud.progress.jetpackUnlocked;

  return (
    <div className="fixed inset-0 z-20 flex items-center justify-center p-4 sm:p-6 bg-slate-950/65 overflow-y-auto">
      <div className="w-full max-w-5xl rounded-2xl bg-slate-950/95 border border-slate-700/80 p-6 sm:p-7 shadow-2xl">
        {/* Top Header Bar & Campaign Mission Selector */}
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-800 pb-4">
          <div className="flex items-center gap-3">
            <div
              className={`w-9 h-9 rounded-lg border flex items-center justify-center ${
                isArctic
                  ? 'bg-sky-500/15 border-sky-400/45 text-sky-300'
                  : 'bg-amber-500/15 border-amber-500/40 text-amber-400'
              }`}
            >
              <Crosshair className="w-5 h-5" />
            </div>
            <div>
              <div className="flex items-center gap-2 text-[11px] font-mono-tabular font-bold tracking-wider uppercase text-amber-400">
                <span>FPS Levels</span>
                <span className="text-slate-600">/</span>
                <span>{hud.missionCode}</span>
                <span className="text-slate-600">·</span>
                <span className={hud.difficultyLabel === 'VETERAN' ? 'text-rose-400' : 'text-sky-300'}>
                  {hud.difficultyLabel}
                </span>
              </div>
              <h1 className="font-display text-2xl sm:text-3xl font-bold tracking-tight text-white leading-tight">
                {hud.missionTitle}
              </h1>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            {/* Campaign Mission Switcher */}
            <div className="flex items-center rounded-lg bg-slate-900 border border-slate-700/80 p-0.5 text-xs font-mono-tabular">
              <button
                type="button"
                onClick={() => onSelectMission('mission_01')}
                className={`px-3 py-1.5 rounded-md font-bold transition-colors whitespace-nowrap ${
                  hud.missionId === 'mission_01'
                    ? 'bg-amber-500 text-slate-950'
                    : 'text-slate-300 hover:text-white'
                }`}
              >
                01 · Korsak City
              </button>
              <button
                type="button"
                onClick={() => onSelectMission('mission_02')}
                className={`px-3 py-1.5 rounded-md font-bold transition-colors whitespace-nowrap ${
                  hud.missionId === 'mission_02'
                    ? 'bg-sky-400 text-slate-950'
                    : 'text-slate-300 hover:text-white'
                }`}
              >
                02 · Siberian Outpost
              </button>
            </div>

            <button
              type="button"
              onClick={onToggleMute}
              className="px-3 py-1.5 rounded-lg bg-slate-900 border border-slate-700 text-xs font-medium text-slate-300 hover:text-white hover:bg-slate-800 flex items-center gap-1.5 transition-colors"
            >
              {muted ? <VolumeX className="w-3.5 h-3.5" /> : <Volume2 className="w-3.5 h-3.5" />}
              <span>{muted ? 'Muted' : 'Audio On'}</span>
            </button>
          </div>
        </div>

        {/* Main 2-Column Tactical Briefing Body */}
        <div className="mt-5 grid grid-cols-1 lg:grid-cols-[1fr_344px] gap-6 items-start">
          {/* LEFT: Narrative Dossier, Force Profile, Objectives & Persistent Loadout */}
          <div className="flex flex-col gap-4">
            {/* Location + Persisted Completion Record */}
            <div className="flex flex-wrap items-center justify-between gap-2 text-xs font-mono-tabular">
              <span className="flex items-center gap-1.5 text-slate-300">
                <MapPin className={`w-3.5 h-3.5 ${isArctic ? 'text-sky-400' : 'text-amber-400'}`} />
                <span>{hud.missionLocation}</span>
              </span>
              {hud.progress.completed ? (
                <span className="flex items-center gap-1.5 text-emerald-400 font-bold">
                  <Trophy className="w-3.5 h-3.5" />
                  <span>
                    CLEARED ({hud.progress.completions}x)
                    {hud.progress.bestTimeSeconds !== null
                      ? ` · Best ${formatTime(hud.progress.bestTimeSeconds)}`
                      : ''}
                    {hud.progress.bestKillstreak > 0 ? ` · ${hud.progress.bestKillstreak} Streak` : ''}
                  </span>
                </span>
              ) : (
                <span className="text-slate-500">
                  {hud.progress.bestKillstreak > 0
                    ? `Best Streak: ${hud.progress.bestKillstreak}`
                    : 'Status: Uncompleted'}
                </span>
              )}
            </div>

            {/* Operational Narrative */}
            <div>
              <div className="text-[11px] font-mono-tabular font-bold uppercase tracking-wider text-slate-400">
                Mission Briefing · Overlord Intel
              </div>
              <p className="mt-1.5 text-sm text-slate-200 leading-relaxed">
                {hud.missionNarrative}
              </p>
            </div>

            {/* Hostile Force Profile */}
            <div className="grid grid-cols-3 gap-3">
              <div className="rounded-lg bg-slate-900/90 border border-slate-800 px-3.5 py-2.5">
                <div className="text-[11px] font-mono-tabular text-slate-400">INFANTRY</div>
                <div className="mt-0.5 font-display text-sm font-bold text-white">
                  {hud.forceProfile.infantryTitle}
                </div>
                <div className="text-[11px] text-rose-400">{hud.forceProfile.infantrySub}</div>
              </div>
              <div className="rounded-lg bg-slate-900/90 border border-slate-800 px-3.5 py-2.5">
                <div className="text-[11px] font-mono-tabular text-slate-400">AIR SUPPORT</div>
                <div className="mt-0.5 font-display text-sm font-bold text-white">
                  {hud.forceProfile.airTitle}
                </div>
                <div className="text-[11px] text-amber-400">{hud.forceProfile.airSub}</div>
              </div>
              <div className="rounded-lg bg-slate-900/90 border border-slate-800 px-3.5 py-2.5">
                <div className="text-[11px] font-mono-tabular text-slate-400">FORTIFICATIONS</div>
                <div className="mt-0.5 font-display text-sm font-bold text-white">
                  {hud.forceProfile.fortTitle}
                </div>
                <div className="text-[11px] text-sky-400">{hud.forceProfile.fortSub}</div>
              </div>
            </div>

            {/* Sequential Mission Objectives */}
            <div>
              <div className="flex flex-wrap items-center justify-between gap-2 text-[11px] font-mono-tabular font-bold uppercase tracking-wider text-slate-400">
                <span className="flex items-center gap-1.5">
                  <Target className="w-3.5 h-3.5 text-amber-400" />
                  Primary Objectives
                </span>
                <span>{hud.routeSummary}</span>
              </div>
              <div className="mt-2 grid grid-cols-1 sm:grid-cols-2 gap-2.5">
                {hud.objectives.map((obj, idx) => (
                  <div
                    key={obj.id}
                    className="rounded-lg bg-slate-900/80 border border-slate-800 px-3.5 py-2.5"
                  >
                    <div className="flex items-center justify-between text-[10px] font-mono-tabular">
                      <span className={`font-bold ${isArctic ? 'text-sky-400' : 'text-amber-400'}`}>
                        0{idx + 1} · {obj.sectorTag}
                      </span>
                      <span className="text-slate-500">PRIMARY</span>
                    </div>
                    <div className="mt-0.5 font-display text-sm font-bold text-white">
                      {obj.title}
                    </div>
                    <div className="mt-0.5 text-xs text-slate-400">{obj.detail}</div>
                  </div>
                ))}
              </div>
            </div>

            {/* Persistent Unlocked Loadout Strip */}
            <div className="rounded-lg bg-slate-900/80 border border-slate-800 px-3.5 py-2.5">
              <div className="flex items-center justify-between text-[11px] font-mono-tabular mb-2">
                <span className="font-bold text-slate-300 uppercase tracking-wide">
                  Saved Armory Loadout ({hud.progress.unlockedWeapons.length}/6 Unlocked)
                </span>
                <span className="text-slate-400">
                  {hud.progress.jetpackUnlocked ? 'Jetpack Unlocked' : 'Jetpack: Field Pickup'}
                </span>
              </div>
              <div className="flex flex-wrap items-center gap-1.5">
                {WEAPON_ORDER.map((wId) => {
                  const spec = WEAPON_SPECS[wId];
                  const unlocked = hud.progress.unlockedWeapons.includes(wId);
                  return (
                    <span
                      key={wId}
                      className={`inline-flex items-center gap-1 px-2 py-0.5 rounded border text-[11px] font-mono-tabular ${
                        unlocked
                          ? 'bg-slate-950 border-emerald-500/50 text-slate-100'
                          : 'bg-slate-950/50 border-slate-800 text-slate-600'
                      }`}
                    >
                      {unlocked && <CheckCircle2 className="w-3 h-3 text-emerald-400" />}
                      <span>{spec.shortLabel}</span>
                    </span>
                  );
                })}
              </div>
            </div>

            {/* Controls Strip */}
            <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 border-t border-slate-800 pt-3.5 text-xs">
              <div>
                <div className="font-mono-tabular font-bold text-white">W A S D · Shift</div>
                <div className="mt-0.5 text-slate-400">Move · Sprint · C Crouch</div>
              </div>
              <div>
                <div className="font-mono-tabular font-bold text-white">E · G · V</div>
                <div className="mt-0.5 text-slate-400">Grapple · Gear · Squad Ping</div>
              </div>
              <div>
                <div className="font-mono-tabular font-bold text-white">7 8 9 / B</div>
                <div className="mt-0.5 text-slate-400">Killstreaks: UAV · Ammo · Surge</div>
              </div>
              <div>
                <div className="font-mono-tabular font-bold text-white">1–6 · I · Space</div>
                <div className="mt-0.5 text-slate-400">Weapons · Inspect · Jetpack</div>
              </div>
            </div>
          </div>

          {/* RIGHT: Tactical Satellite Blueprint */}
          <div className="rounded-xl bg-slate-900/90 border border-slate-800 p-3.5 flex flex-col">
            <div className="flex items-center justify-between text-[11px] font-mono-tabular mb-2">
              <span className="font-bold text-slate-100 uppercase tracking-wide flex items-center gap-1.5">
                <Shield className={`w-3.5 h-3.5 ${isArctic ? 'text-sky-400' : 'text-amber-400'}`} />
                {isArctic ? 'Severny-9 Basin Map (480m)' : 'Korsak District Map (248m)'}
              </span>
              <span className="text-slate-400">SW → NE</span>
            </div>

            <div className="rounded-lg overflow-hidden bg-slate-950 border border-slate-800 flex justify-center">
              <svg
                width={svgW}
                height={svgH}
                viewBox={`0 0 ${svgW} ${svgH}`}
                className="w-full max-w-[320px] h-auto block"
                aria-label="Mission Tactical Map Preview"
              >
                <rect x={0} y={0} width={svgW} height={svgH} fill={isArctic ? '#0b1826' : '#08111f'} />
                {isArctic ? (
                  <rect x={0} y={0} width={svgW} height={24} fill="#15324a" />
                ) : (
                  <>
                    <rect x={svgW - 22} y={0} width={22} height={svgH} fill="#0c263d" />
                    <rect x={svgW * 0.5} y={0} width={svgW * 0.5} height={24} fill="#0c263d" />
                  </>
                )}

                <g stroke="#1e293b" strokeWidth="0.65">
                  {[0.25, 0.5, 0.75].map((f) => (
                    <line key={`v-${f}`} x1={svgW * f} y1={0} x2={svgW * f} y2={svgH} />
                  ))}
                  {[0.25, 0.5, 0.75].map((f) => (
                    <line key={`h-${f}`} x1={0} y1={svgH * f} x2={svgW} y2={svgH * f} />
                  ))}
                </g>

                <rect
                  x={padX}
                  y={padY}
                  width={innerW}
                  height={innerH}
                  fill={isArctic ? '#132234' : '#0f172a'}
                  stroke="#334155"
                  strokeWidth="1"
                />

                {rects
                  .filter((r) => r.kind === 'road' || r.kind === 'lz')
                  .map((r, i) => (
                    <rect
                      key={`rd-${i}`}
                      x={toX(r.minX)}
                      y={toY(r.minZ)}
                      width={Math.max(1.5, toW(r.maxX - r.minX))}
                      height={Math.max(1.5, toH(r.maxZ - r.minZ))}
                      fill={r.kind === 'lz' ? '#064e3b' : isArctic ? '#2c4257' : '#263143'}
                      stroke={r.kind === 'lz' ? '#10b981' : 'none'}
                      strokeWidth={r.kind === 'lz' ? '1.3' : '0'}
                    />
                  ))}

                {rects
                  .filter((r) => r.kind === 'building' || r.kind === 'elevated')
                  .map((r, i) => (
                    <rect
                      key={`bl-${i}`}
                      x={toX(r.minX)}
                      y={toY(r.minZ)}
                      width={Math.max(1.5, toW(r.maxX - r.minX))}
                      height={Math.max(1.5, toH(r.maxZ - r.minZ))}
                      fill={r.kind === 'building' ? (isArctic ? '#1e2f42' : '#1a2332') : '#334155'}
                      stroke="#475569"
                      strokeWidth="0.6"
                    />
                  ))}

                {ramps.map((r, i) => (
                  <rect
                    key={`rm-${i}`}
                    x={toX(r.minX)}
                    y={toY(r.minZ)}
                    width={Math.max(1.5, toW(r.maxX - r.minX))}
                    height={Math.max(1.5, toH(r.maxZ - r.minZ))}
                    fill="#b45309"
                    fillOpacity="0.8"
                  />
                ))}

                {rects
                  .filter((r) => r.kind === 'cover' || r.kind === 'wall')
                  .map((r, i) => (
                    <rect
                      key={`cv-${i}`}
                      x={toX(r.minX)}
                      y={toY(r.minZ)}
                      width={Math.max(1.2, toW(r.maxX - r.minX))}
                      height={Math.max(1.2, toH(r.maxZ - r.minZ))}
                      fill={r.kind === 'wall' ? '#64748b' : '#475569'}
                    />
                  ))}

                {tacticalMarkers.length > 1 && (
                  <polyline
                    points={routePoints}
                    fill="none"
                    stroke={isArctic ? '#38bdf8' : '#f59e0b'}
                    strokeWidth="1.7"
                    strokeDasharray="4 3"
                    opacity="0.9"
                  />
                )}

                {tacticalMarkers.map((m) => {
                  const mx = toX(m.x);
                  const my = toY(m.z);
                  const color =
                    m.kind === 'insert'
                      ? '#38bdf8'
                      : m.kind === 'extract'
                        ? '#10b981'
                        : m.kind === 'supply'
                          ? '#a78bfa'
                          : '#f59e0b';
                  const flipLeft = mx > svgW * 0.54;
                  const boxW = Math.min(132, m.label.length * 4.2 + 8);
                  const boxX = flipLeft ? -boxW - 7 : 7;
                  return (
                    <g key={m.id} transform={`translate(${mx}, ${my})`}>
                      <rect
                        x={-3.8}
                        y={-3.8}
                        width={7.6}
                        height={7.6}
                        transform="rotate(45)"
                        fill={color}
                        stroke="#020617"
                        strokeWidth="1.2"
                      />
                      <rect
                        x={boxX}
                        y={-6.5}
                        width={boxW}
                        height={12.5}
                        rx={2}
                        fill="rgba(2, 6, 23, 0.88)"
                        stroke="rgba(51, 65, 85, 0.85)"
                        strokeWidth="0.6"
                      />
                      <text
                        x={boxX + 4}
                        y={2.2}
                        fill={color}
                        fontSize="6.5"
                        fontFamily="JetBrains Mono, monospace"
                        fontWeight="700"
                      >
                        {m.label}
                      </text>
                    </g>
                  );
                })}
              </svg>
            </div>

            <div className="mt-2.5 flex items-center justify-between text-[10px] font-mono-tabular text-slate-400">
              <span className="flex items-center gap-1">
                <span className="w-2 h-2 bg-sky-400 rotate-45 inline-block" />
                Insert
              </span>
              <span className="flex items-center gap-1">
                <span className="w-2 h-2 bg-amber-400 rotate-45 inline-block" />
                Objective
              </span>
              <span className="flex items-center gap-1">
                <span className="w-2 h-2 bg-emerald-400 rotate-45 inline-block" />
                Extract LZ
              </span>
            </div>
          </div>
        </div>

        {/* Footer Action Bar */}
        <div className="mt-5 pt-4 border-t border-slate-800 flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-center gap-3">
            {hasSavedState && (
              <button
                type="button"
                onClick={onClearProgress}
                className="px-3 py-2 rounded-lg bg-slate-900 hover:bg-slate-800 border border-slate-700 text-xs font-mono-tabular text-slate-400 hover:text-rose-300 flex items-center gap-1.5 transition-colors"
              >
                <RotateCcw className="w-3.5 h-3.5" />
                <span>Reset Save</span>
              </button>
            )}
            <div className="text-xs text-slate-400 hidden sm:block">
              Killstreaks: <span className="text-sky-300 font-medium">3K UAV</span> ·{' '}
              <span className="text-amber-300 font-medium">5K Resupply</span> ·{' '}
              <span className="text-emerald-300 font-medium">7K Overdrive</span>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            {savedCp && (
              <button
                type="button"
                onClick={onResumeCheckpoint}
                className="px-5 py-3 rounded-lg bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-display text-sm font-bold flex items-center gap-2 transition-colors whitespace-nowrap"
              >
                <Flag className="w-4 h-4" />
                <span>Resume Checkpoint {savedCp.checkpointIndex}</span>
              </button>
            )}
            <button
              type="button"
              onClick={onStart}
              className={`px-7 py-3 rounded-lg font-display text-base font-bold flex items-center gap-2 transition-colors whitespace-nowrap ${
                isArctic
                  ? 'bg-sky-400 hover:bg-sky-300 text-slate-950'
                  : 'bg-amber-500 hover:bg-amber-400 text-slate-950'
              }`}
            >
              <Play className="w-4 h-4 fill-current" />
              <span>Deploy {hud.missionCode}</span>
            </button>
          </div>
        </div>
      </div>
    </div>
  );
};
