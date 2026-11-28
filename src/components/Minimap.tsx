import React from 'react';
import type { MinimapEnemy, MinimapLayout } from '../game/types';

interface MinimapProps {
  layout: MinimapLayout;
  playerPos: { x: number; y: number; z: number };
  playerYawDeg: number;
  enemies: MinimapEnemy[];
  remainingEnemies: number;
}

export const Minimap: React.FC<MinimapProps> = ({
  layout,
  playerPos,
  playerYawDeg,
  enemies,
  remainingEnemies,
}) => {
  const { minX, maxX, minZ, maxZ } = layout.bounds;
  const worldW = Math.max(1, maxX - minX);
  const worldH = Math.max(1, maxZ - minZ);
  const pad = 6;
  const mapSize = 160;
  const inner = mapSize - pad * 2;

  const toMapX = (wx: number) => pad + ((wx - minX) / worldW) * inner;
  const toMapY = (wz: number) => pad + ((wz - minZ) / worldH) * inner;
  const toMapW = (dx: number) => (dx / worldW) * inner;
  const toMapH = (dz: number) => (dz / worldH) * inner;

  const px = toMapX(playerPos.x);
  const py = toMapY(playerPos.z);

  return (
    <div className="bg-slate-950/88 border border-slate-700/80 rounded-lg p-2.5 w-[184px]">
      <div className="flex items-center justify-between text-[11px] mb-1.5 px-0.5">
        <span className="font-display font-bold text-slate-100 tracking-wide">Arena Radar</span>
        <span className="font-mono-tabular text-slate-400">
          {enemies.length}/{remainingEnemies} spotted
        </span>
      </div>

      <div className="relative rounded-md overflow-hidden bg-slate-900 border border-slate-800">
        <svg
          width={mapSize}
          height={mapSize}
          viewBox={`0 0 ${mapSize} ${mapSize}`}
          className="block w-full h-auto"
          aria-label="2D Arena Minimap"
        >
          {/* Subtle tactical grid lines */}
          <g stroke="#1e293b" strokeWidth="0.75">
            <line x1={mapSize * 0.25} y1={0} x2={mapSize * 0.25} y2={mapSize} />
            <line x1={mapSize * 0.5} y1={0} x2={mapSize * 0.5} y2={mapSize} />
            <line x1={mapSize * 0.75} y1={0} x2={mapSize * 0.75} y2={mapSize} />
            <line x1={0} y1={mapSize * 0.25} x2={mapSize} y2={mapSize * 0.25} />
            <line x1={0} y1={mapSize * 0.5} x2={mapSize} y2={mapSize * 0.5} />
            <line x1={0} y1={mapSize * 0.75} x2={mapSize} y2={mapSize * 0.75} />
          </g>

          {/* Arena perimeter frame */}
          <rect
            x={pad}
            y={pad}
            width={inner}
            height={inner}
            fill="#0f172a"
            stroke="#334155"
            strokeWidth="1.2"
          />

          {/* Elevated decks (Observatory, Catwalks, Balcony, Altar) */}
          {layout.rects
            .filter((r) => r.kind === 'elevated')
            .map((r, i) => (
              <rect
                key={`el-${i}`}
                x={toMapX(r.minX)}
                y={toMapY(r.minZ)}
                width={Math.max(1, toMapW(r.maxX - r.minX))}
                height={Math.max(1, toMapH(r.maxZ - r.minZ))}
                fill="#1e293b"
                stroke="#475569"
                strokeWidth="0.7"
              />
            ))}

          {/* Walkable blue ramps */}
          {layout.ramps.map((r, i) => (
            <rect
              key={`rmp-${i}`}
              x={toMapX(r.minX)}
              y={toMapY(r.minZ)}
              width={Math.max(1.5, toMapW(r.maxX - r.minX))}
              height={Math.max(1.5, toMapH(r.maxZ - r.minZ))}
              fill="#1d4ed8"
              fillOpacity="0.65"
              stroke="#60a5fa"
              strokeWidth="0.6"
            />
          ))}

          {/* Cover blocks & architectural pillars */}
          {layout.rects
            .filter((r) => r.kind === 'cover' || r.kind === 'wall')
            .map((r, i) => (
              <rect
                key={`cv-${i}`}
                x={toMapX(r.minX)}
                y={toMapY(r.minZ)}
                width={Math.max(1.5, toMapW(r.maxX - r.minX))}
                height={Math.max(1.5, toMapH(r.maxZ - r.minZ))}
                fill={r.kind === 'wall' ? '#64748b' : '#475569'}
              />
            ))}

          {/* Cardinal N indicator */}
          <text
            x={mapSize / 2}
            y={pad + 8}
            textAnchor="middle"
            fill="#94a3b8"
            fontSize="8"
            fontFamily="JetBrains Mono, monospace"
            fontWeight="700"
          >
            N
          </text>

          {/* Discovered Enemies */}
          {enemies.map((e) => {
            const ex = toMapX(e.x);
            const ey = toMapY(e.z);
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
            return (
              <g key={e.id} transform={`translate(${ex}, ${ey})`}>
                <rect
                  x={-3.2}
                  y={-3.2}
                  width={6.4}
                  height={6.4}
                  transform="rotate(45)"
                  fill={fill}
                  stroke="#0f172a"
                  strokeWidth="0.9"
                />
              </g>
            );
          })}

          {/* Player Vision Cone + Position Arrow */}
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

      <div className="mt-1.5 flex items-center justify-between text-[10px] text-slate-400 px-0.5">
        <span className="flex items-center gap-1">
          <span className="inline-block w-2 h-2 bg-sky-400 rounded-xs" />
          You
        </span>
        <span className="flex items-center gap-1">
          <span className="inline-block w-2 h-2 bg-orange-500 rotate-45" />
          Bot
        </span>
        <span className="flex items-center gap-1">
          <span className="inline-block w-0 h-0 border-l-[4px] border-r-[4px] border-b-[7px] border-l-transparent border-r-transparent border-b-red-500" />
          Turret
        </span>
      </div>
    </div>
  );
};
