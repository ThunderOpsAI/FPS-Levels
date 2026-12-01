import React from 'react';
import type { AssetLoadProgress } from '../game/assets/AssetManager';

interface AssetLoadingBarProps {
  progress?: AssetLoadProgress;
}

export const AssetLoadingBar: React.FC<AssetLoadingBarProps> = ({ progress }) => {
  if (!progress || progress.done) {
    return null;
  }

  const pct = Math.max(0, Math.min(100, Math.round(progress.ratio * 100)));

  return (
    <div className="w-full max-w-md rounded border border-cyan-400/30 bg-slate-900/80 px-3 py-2 text-xs text-slate-200">
      <div className="mb-1 flex items-center justify-between font-mono text-[11px] uppercase tracking-wider text-cyan-300">
        <span>
          {progress.currentId ? `Loading ${progress.currentId}` : 'Preparing Assets'}
        </span>
        <span>
          {progress.total > 0 ? `${progress.loaded}/${progress.total} (${pct}%)` : `${pct}%`}
        </span>
      </div>
      <div className="h-1.5 w-full overflow-hidden rounded-full bg-slate-800">
        <div
          className="h-full bg-cyan-400 transition-all duration-150"
          style={{ width: `${pct}%` }}
        />
      </div>
    </div>
  );
};
