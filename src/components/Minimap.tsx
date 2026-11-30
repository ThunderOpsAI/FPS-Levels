import React from 'react';
import type {
  LevelTheme,
  MinimapEnemy,
  MinimapLayout,
  SquadMemberHud,
  TacticalPingHud,
} from '../game/types';

export interface MinimapPingMarker {
  id: number;
  kind: TacticalPingHud['kind'];
  label: string;
  worldX: number;
  worldZ: number;
  distance: number;
  opacity: number;
  pulsePhase: number;
  remainingRatio: number;
}

interface MinimapProps {
  layout: MinimapLayout;
  playerPos: { x: number; y: number; z: number };
  playerYawDeg: number;
  enemies: MinimapEnemy[];
  squadMembers: SquadMemberHud[];
  tacticalPings: MinimapPingMarker[];
  objective: { x: number; z: number; label: string } | null;
  remainingEnemies: number;
  uavActive: boolean;
  uavSweepAngleDeg: number;
  levelTheme: LevelTheme;
}

export const Minimap: React.FC<MinimapProps> = ({
  layout,
  playerPos,
  playerYawDeg,
  enemies,
  squadMembers,
  tacticalPings,
  objective,
  remainingEnemies,
  uavActive,
  uavSweepAngleDeg,
  levelTheme,
}) => {
  const mapSize = 158;
  const viewSpan = uavActive
    ? levelTheme === 'desert'
      ? 196
      : levelTheme === 'arctic'
        ? 176
        : 132
    : levelTheme === 'desert'
      ? 138
      : levelTheme === 'arctic'
        ? 124
        : 94;
  const halfSpan = viewSpan / 2;
  const centerX = playerPos.x;
  const centerZ = playerPos.z;

  const toMapX = (wx: number) => ((wx - (centerX - halfSpan)) / viewSpan) * mapSize;
  const toMapY = (wz: number) => ((wz - (centerZ - halfSpan)) / viewSpan) * mapSize;
  const toMapScale = (delta: number) => (delta / viewSpan) * mapSize;

  const px = mapSize / 2;
  const py = mapSize / 2;
  const isArctic = levelTheme === 'arctic';
  const isDesert = levelTheme === 'desert';

  return (
    <div
      className={`bg-slate-950/90 border rounded-lg p-2.5 w-[182px] ${
        uavActive ? 'border-sky-400/85' : 'border-slate-700/80'
      }`}
    >
      <div className="flex items-center justify-between text-[11px] mb-1.5 px-0.5">
        <span className="font-display font-bold text-slate-100 tracking-wide">
          {uavActive ? 'UAV Sweep' : 'Tactical Radar'}
        </span>
        <span className={`font-mono-tabular ${uavActive ? 'text-sky-300 font-bold' : 'text-slate-400'}`}>
          {remainingEnemies} hostiles
        </span>
      </div>

      <div className="relative rounded-md overflow-hidden bg-slate-900 border border-slate-800">
        <svg
          width={mapSize}
          height={mapSize}
          viewBox={`0 0 ${mapSize} ${mapSize}`}
          className="block w-full h-auto"
          aria-label="2D Tactical Radar"
        >
          <g stroke={isDesert ? '#32261b' : '#1e293b'} strokeWidth="0.75">
            <line x1={mapSize * 0.25} y1={0} x2={mapSize * 0.25} y2={mapSize} />
            <line x1={mapSize * 0.5} y1={0} x2={mapSize * 0.5} y2={mapSize} />
            <line x1={mapSize * 0.75} y1={0} x2={mapSize * 0.75} y2={mapSize} />
            <line x1={0} y1={mapSize * 0.25} x2={mapSize} y2={mapSize * 0.25} />
            <line x1={0} y1={mapSize * 0.5} x2={mapSize} y2={mapSize * 0.5} />
            <line x1={0} y1={mapSize * 0.75} x2={mapSize} y2={mapSize * 0.75} />
          </g>

          <rect
            x={toMapX(layout.bounds.minX)}
            y={toMapY(layout.bounds.minZ)}
            width={toMapScale(layout.bounds.maxX - layout.bounds.minX)}
            height={toMapScale(layout.bounds.maxZ - layout.bounds.minZ)}
            fill={isDesert ? '#1d150e' : isArctic ? '#122030' : '#0b1220'}
            stroke={isDesert ? '#57412e' : '#334155'}
            strokeWidth="1.2"
          />

          {layout.rects
            .filter((r) => r.kind === 'road' || r.kind === 'lz')
            .map((r, i) => (
              <rect
                key={`rd-${i}`}
                x={toMapX(r.minX)}
                y={toMapY(r.minZ)}
                width={Math.max(1.5, toMapScale(r.maxX - r.minX))}
                height={Math.max(1.5, toMapScale(r.maxZ - r.minZ))}
                fill={
                  r.kind === 'lz'
                    ? '#064e3b'
                    : isDesert
                      ? '#4a3a2a'
                      : isArctic
                        ? '#2c4257'
                        : '#263143'
                }
                stroke={r.kind === 'lz' ? '#10b981' : 'none'}
                strokeWidth={r.kind === 'lz' ? '1' : '0'}
              />
            ))}

          {layout.rects
            .filter((r) => r.kind === 'elevated' || r.kind === 'building')
            .map((r, i) => (
              <rect
                key={`el-${i}`}
                x={toMapX(r.minX)}
                y={toMapY(r.minZ)}
                width={Math.max(1.5, toMapScale(r.maxX - r.minX))}
                height={Math.max(1.5, toMapScale(r.maxZ - r.minZ))}
                fill={
                  r.kind === 'building'
                    ? isDesert
                      ? '#382a1e'
                      : isArctic
                        ? '#1e2f42'
                        : '#1a2332'
                    : isDesert
                      ? '#5c4734'
                      : '#334155'
                }
                stroke={isDesert ? '#785d44' : '#475569'}
                strokeWidth="0.7"
              />
            ))}

          {layout.ramps.map((r, i) => (
            <rect
              key={`rmp-${i}`}
              x={toMapX(r.minX)}
              y={toMapY(r.minZ)}
              width={Math.max(1.5, toMapScale(r.maxX - r.minX))}
              height={Math.max(1.5, toMapScale(r.maxZ - r.minZ))}
              fill="#b45309"
              fillOpacity="0.65"
              stroke="#f59e0b"
              strokeWidth="0.6"
            />
          ))}

          {layout.rects
            .filter((r) => r.kind === 'cover' || r.kind === 'wall')
            .map((r, i) => (
              <rect
                key={`cv-${i}`}
                x={toMapX(r.minX)}
                y={toMapY(r.minZ)}
                width={Math.max(1.5, toMapScale(r.maxX - r.minX))}
                height={Math.max(1.5, toMapScale(r.maxZ - r.minZ))}
                fill={r.kind === 'wall' ? '#64748b' : '#4b5563'}
              />
            ))}

          {uavActive && (
            <g transform={`translate(${px}, ${py})`}>
              <circle r={mapSize * 0.44} fill="none" stroke="#38bdf8" strokeWidth="0.7" strokeOpacity="0.35" />
              <circle r={mapSize * 0.24} fill="none" stroke="#38bdf8" strokeWidth="0.6" strokeOpacity="0.25" />
              <g transform={`rotate(${uavSweepAngleDeg})`}>
                <path
                  d={`M 0,0 L 0,-${mapSize * 0.49} A ${mapSize * 0.49},${mapSize * 0.49} 0 0,1 ${mapSize * 0.29},-${mapSize * 0.39} Z`}
                  fill="#38bdf8"
                  fillOpacity="0.18"
                />
                <line
                  x1={0}
                  y1={0}
                  x2={0}
                  y2={-mapSize * 0.49}
                  stroke="#38bdf8"
                  strokeWidth="1.2"
                  strokeOpacity="0.85"
                />
              </g>
            </g>
          )}

          {objective && (() => {
            const ox = Math.max(8, Math.min(mapSize - 8, toMapX(objective.x)));
            const oy = Math.max(8, Math.min(mapSize - 8, toMapY(objective.z)));
            return (
              <g transform={`translate(${ox}, ${oy})`}>
                <rect
                  x={-4.5}
                  y={-4.5}
                  width={9}
                  height={9}
                  transform="rotate(45)"
                  fill="#f59e0b"
                  stroke="#0f172a"
                  strokeWidth="1.2"
                />
              </g>
            );
          })()}

          {enemies.map((e) => {
            const ex = toMapX(e.x);
            const ey = toMapY(e.z);
            if (ex < -6 || ex > mapSize + 6 || ey < -6 || ey > mapSize + 6) return null;
            const fill = e.alerted ? '#ef4444' : '#f97316';
            if (e.type === 'turret') {
              return (
                <g key={e.id} transform={`translate(${ex}, ${ey})`}>
                  <polygon
                    points="0,-4.5 4.2,3.5 -4.2,3.5"
                    fill={fill}
                    stroke="#0f172a"
                    strokeWidth="0.9"
                  />
                </g>
              );
            }
            if (e.type === 'drone') {
              return (
                <g key={e.id} transform={`translate(${ex}, ${ey})`}>
                  <circle
                    r={3.5}
                    fill={e.alerted ? '#f43f5e' : '#38bdf8'}
                    stroke="#0f172a"
                    strokeWidth="0.9"
                  />
                </g>
              );
            }
            if (e.type === 'shield_guard') {
              return (
                <g key={e.id} transform={`translate(${ex}, ${ey})`}>
                  <rect
                    x={-3.6}
                    y={-3.6}
                    width={7.2}
                    height={7.2}
                    rx={1.2}
                    fill={e.alerted ? '#0284c7' : '#38bdf8'}
                    stroke="#f8fafc"
                    strokeWidth="1"
                  />
                </g>
              );
            }
            if (e.type === 'elite_sniper') {
              return (
                <g key={e.id} transform={`translate(${ex}, ${ey})`}>
                  <circle
                    r={4.2}
                    fill="none"
                    stroke="#f43f5e"
                    strokeWidth="1.2"
                  />
                  <circle r={1.6} fill="#fda4af" />
                </g>
              );
            }
            return (
              <g key={e.id} transform={`translate(${ex}, ${ey})`}>
                <rect
                  x={-3.1}
                  y={-3.1}
                  width={6.2}
                  height={6.2}
                  transform="rotate(45)"
                  fill={fill}
                  stroke="#0f172a"
                  strokeWidth="0.9"
                />
              </g>
            );
          })}

          {tacticalPings.map((ping) => {
            if (ping.opacity <= 0.02) return null;
            const rawX = toMapX(ping.worldX);
            const rawY = toMapY(ping.worldZ);
            const clampedX = Math.max(8, Math.min(mapSize - 8, rawX));
            const clampedY = Math.max(8, Math.min(mapSize - 8, rawY));
            const isClamped = Math.abs(rawX - clampedX) > 0.5 || Math.abs(rawY - clampedY) > 0.5;
            const edgeAngleDeg = (Math.atan2(rawY - py, rawX - px) * 180) / Math.PI + 90;

            const strokeColor =
              ping.kind === 'enemy'
                ? '#ef4444'
                : ping.kind === 'loot'
                  ? '#10b981'
                  : ping.kind === 'objective'
                    ? '#f59e0b'
                    : '#38bdf8';

            const pulseRadius = 4.2 + ping.pulsePhase * 7.8;
            const pulseAlpha = Math.max(0, (1 - ping.pulsePhase) * 0.85) * ping.opacity;
            const ringCircumference = 2 * Math.PI * 5.2;
            const dashOffset = ringCircumference * (1 - Math.max(0, Math.min(1, ping.remainingRatio)));

            return (
              <g
                key={`mping-${ping.id}`}
                transform={`translate(${clampedX}, ${clampedY})`}
                opacity={ping.opacity}
              >
                {/* Expanding sonar pulse ring */}
                <circle
                  r={pulseRadius}
                  fill="none"
                  stroke={strokeColor}
                  strokeWidth="1.25"
                  opacity={pulseAlpha}
                />

                {/* Persistence countdown halo */}
                <circle
                  r={5.2}
                  fill={strokeColor}
                  fillOpacity="0.18"
                  stroke={strokeColor}
                  strokeWidth="1.2"
                  strokeDasharray={`${ringCircumference}`}
                  strokeDashoffset={dashOffset}
                  transform="rotate(-90)"
                />

                {isClamped ? (
                  <g transform={`rotate(${edgeAngleDeg})`}>
                    <polygon
                      points="0,-5.4 3.6,3.4 0,1.4 -3.6,3.4"
                      fill={strokeColor}
                      stroke="#020617"
                      strokeWidth="0.9"
                    />
                  </g>
                ) : ping.kind === 'enemy' ? (
                  <g>
                    <line x1={-3.6} y1={-3.6} x2={3.6} y2={3.6} stroke={strokeColor} strokeWidth="1.4" />
                    <line x1={3.6} y1={-3.6} x2={-3.6} y2={3.6} stroke={strokeColor} strokeWidth="1.4" />
                    <circle r={1.6} fill="#fecaca" />
                  </g>
                ) : ping.kind === 'loot' ? (
                  <rect
                    x={-2.8}
                    y={-2.8}
                    width={5.6}
                    height={5.6}
                    rx={0.9}
                    fill={strokeColor}
                    stroke="#020617"
                    strokeWidth="0.85"
                  />
                ) : ping.kind === 'objective' ? (
                  <rect
                    x={-2.8}
                    y={-2.8}
                    width={5.6}
                    height={5.6}
                    transform="rotate(45)"
                    fill={strokeColor}
                    stroke="#020617"
                    strokeWidth="0.85"
                  />
                ) : (
                  <circle
                    r={2.5}
                    fill={strokeColor}
                    stroke="#020617"
                    strokeWidth="0.85"
                  />
                )}
              </g>
            );
          })}

          {squadMembers.map((ally) => {
            const ax = toMapX(ally.x);
            const ay = toMapY(ally.z);
            if (ax < -6 || ax > mapSize + 6 || ay < -6 || ay > mapSize + 6) return null;
            return (
              <g key={ally.id} transform={`translate(${ax}, ${ay})`}>
                <polygon
                  points="0,-4.5 3.6,3.6 0,1.5 -3.6,3.6"
                  fill={ally.accentColor}
                  stroke="#0f172a"
                  strokeWidth="0.9"
                />
              </g>
            );
          })}

          <text
            x={mapSize / 2}
            y={11}
            textAnchor="middle"
            fill="#94a3b8"
            fontSize="8"
            fontFamily="JetBrains Mono, monospace"
            fontWeight="700"
          >
            N
          </text>

          <g transform={`translate(${px}, ${py}) rotate(${playerYawDeg})`}>
            <path d="M 0,0 L -11,-24 A 26,26 0 0,1 11,-24 Z" fill="#38bdf8" fillOpacity="0.2" />
            <polygon
              points="0,-6.5 4.8,5 0,2.2 -4.8,5"
              fill="#38bdf8"
              stroke="#0f172a"
              strokeWidth="1"
            />
          </g>
        </svg>
      </div>

      <div className="mt-1.5 flex items-center justify-between text-[9px] text-slate-400 px-0.5">
        <span className="flex items-center gap-1">
          <span className="inline-block w-1.5 h-1.5 bg-orange-500 rotate-45" />
          Merc
        </span>
        <span className="flex items-center gap-1">
          <span className="inline-block w-2 h-2 bg-sky-500 border border-slate-100 rounded-[1px]" />
          Shield
        </span>
        <span className="flex items-center gap-1">
          <span className="inline-block w-2 h-2 border border-rose-500 rounded-full" />
          Sniper
        </span>
        <span className="flex items-center gap-1">
          <span className="inline-block w-1.5 h-1.5 bg-sky-400 rounded-full" />
          Drone
        </span>
      </div>
    </div>
  );
};
