import React, { useState } from 'react';
import {
  ArrowLeft,
  Check,
  Coins,
  Crosshair,
  Volume2,
  VolumeX,
  Wrench,
  Zap,
} from 'lucide-react';
import {
  WEAPON_SPECS,
  type AttachmentId,
  type AttachmentSlot,
  type BotDifficulty,
  type HudSnapshot,
  type MissionId,
  type SkillId,
  type WeaponId,
} from '../game/types';
import { ArmorySkillsPanel } from './ArmorySkillsPanel';

interface TdmLoadoutOverlayProps {
  hud: HudSnapshot;
  muted: boolean;
  selectedArena: MissionId;
  tdmDifficulty: BotDifficulty;
  onSelectArena: (arenaId: MissionId) => void;
  onSelectDifficulty: (difficulty: BotDifficulty) => void;
  onSetWeaponAttachment: (
    weaponId: WeaponId,
    slot: AttachmentSlot,
    attachmentId: AttachmentId,
  ) => void;
  onPurchaseWeapon: (weaponId: WeaponId) => void;
  onPurchaseSpecialAttachment: (
    attachmentId: AttachmentId,
    weaponId: WeaponId,
    slot: AttachmentSlot,
  ) => void;
  onPurchaseSkill: (skillId: SkillId) => void;
  onBackToStart: () => void;
  onToggleMute: () => void;
  onConfirmDeploy: (
    arenaId: MissionId,
    difficulty: BotDifficulty,
    startingWeapon: WeaponId,
  ) => void;
}

const ARENA_LABELS: { id: MissionId; label: string }[] = [
  { id: 'mission_01', label: '01 · Korsak City' },
  { id: 'mission_02', label: '02 · Siberian Outpost' },
  { id: 'mission_03', label: '03 · Sunbreaker Citadel' },
];

const DIFF_LABELS: { id: BotDifficulty; label: string }[] = [
  { id: 'recruit', label: 'Recruit' },
  { id: 'standard', label: 'Standard' },
  { id: 'veteran', label: 'Veteran' },
];

export const TdmLoadoutOverlay: React.FC<TdmLoadoutOverlayProps> = ({
  hud,
  muted,
  selectedArena,
  tdmDifficulty,
  onSelectArena,
  onSelectDifficulty,
  onSetWeaponAttachment,
  onPurchaseWeapon,
  onPurchaseSpecialAttachment,
  onPurchaseSkill,
  onBackToStart,
  onToggleMute,
  onConfirmDeploy,
}) => {
  const [activeTab, setActiveTab] = useState<'armory' | 'skills'>('armory');
  const [selectedWeapon, setSelectedWeapon] = useState<WeaponId>('m4a1');
  const [startingWeapon, setStartingWeapon] = useState<WeaponId>('m4a1');

  const startingSpec = WEAPON_SPECS[startingWeapon];

  return (
    <div
      className="fixed inset-0 z-20 flex items-start sm:items-center justify-center p-3 sm:p-6 bg-slate-950/72 overflow-y-auto"
      role="dialog"
      aria-modal="true"
      aria-labelledby="tdm-loadout-heading"
    >
      <div className="w-full max-w-5xl rounded-2xl bg-slate-950/96 border border-sky-500/45 p-4 sm:p-7 shadow-2xl my-2 sm:my-0">
        {/* Top Header */}
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-800 pb-4">
          <div className="flex items-center gap-3">
            <button
              type="button"
              onClick={onBackToStart}
              className="px-2.5 py-2 rounded-lg bg-slate-900 hover:bg-slate-800 border border-slate-700/80 text-slate-300 hover:text-white text-xs font-medium flex items-center gap-1.5 transition-colors whitespace-nowrap"
            >
              <ArrowLeft className="w-3.5 h-3.5" />
              <span>Main Menu</span>
            </button>
            <div className="w-9 h-9 rounded-lg bg-sky-500/15 border border-sky-400/45 flex items-center justify-center text-sky-300 shrink-0">
              <Crosshair className="w-5 h-5" />
            </div>
            <div>
              <div className="text-[11px] font-mono-tabular font-bold uppercase tracking-wider text-sky-400">
                Team Deathmatch · Pre-Match Loadout
              </div>
              <h1
                id="tdm-loadout-heading"
                className="font-display text-xl sm:text-2xl font-bold text-white leading-tight"
              >
                Select Loadout &amp; Confirm Deploy
              </h1>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2.5 text-xs font-mono-tabular">
            <span className="font-bold text-sky-300">LV {hud.economy.level}</span>
            <span className="text-slate-700">·</span>
            <span className="flex items-center gap-1 font-bold text-amber-400">
              <Coins className="w-3.5 h-3.5" />
              <span>{hud.economy.coins.toLocaleString()}</span>
            </span>
            <button
              type="button"
              onClick={onToggleMute}
              className="px-3 py-1.5 rounded-lg bg-slate-900 border border-slate-700 text-xs font-medium text-slate-300 hover:text-white hover:bg-slate-800 flex items-center gap-1.5 transition-colors"
            >
              {muted ? <VolumeX className="w-3.5 h-3.5" /> : <Volume2 className="w-3.5 h-3.5" />}
              <span className="hidden sm:inline">{muted ? 'Muted' : 'Audio On'}</span>
            </button>
          </div>
        </div>

        {/* Arena & Bot Difficulty Quick Bar */}
        <div className="mt-3 flex flex-wrap items-center justify-between gap-2 rounded-xl bg-slate-900/70 border border-slate-800 p-2.5 text-xs font-mono-tabular">
          <div className="flex flex-wrap items-center gap-1.5">
            <span className="text-[10px] uppercase tracking-wider text-slate-400 mr-1">
              Arena:
            </span>
            {ARENA_LABELS.map((a) => (
              <button
                key={a.id}
                type="button"
                onClick={() => onSelectArena(a.id)}
                className={`px-2.5 py-1 rounded-md font-bold transition-colors ${
                  selectedArena === a.id
                    ? 'bg-sky-400 text-slate-950'
                    : 'bg-slate-950/70 text-slate-300 hover:text-white border border-slate-800'
                }`}
              >
                {a.label}
              </button>
            ))}
          </div>

          <div className="flex flex-wrap items-center gap-1.5">
            <span className="text-[10px] uppercase tracking-wider text-slate-400 mr-1">
              Bots:
            </span>
            {DIFF_LABELS.map((d) => (
              <button
                key={d.id}
                type="button"
                onClick={() => onSelectDifficulty(d.id)}
                className={`px-2.5 py-1 rounded-md font-bold transition-colors ${
                  tdmDifficulty === d.id
                    ? 'bg-amber-400 text-slate-950'
                    : 'bg-slate-950/70 text-slate-300 hover:text-white border border-slate-800'
                }`}
              >
                {d.label}
              </button>
            ))}
          </div>
        </div>

        {/* Sub-Navigation: Armory & Skills */}
        <div className="mt-3 flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-center rounded-lg bg-slate-900 border border-slate-800 p-1 text-xs font-mono-tabular">
            <button
              type="button"
              onClick={() => setActiveTab('armory')}
              className={`px-3.5 py-1.5 rounded-md font-bold flex items-center gap-1.5 transition-colors ${
                activeTab === 'armory'
                  ? 'bg-slate-800 text-white border border-sky-500/60'
                  : 'text-slate-400 hover:text-slate-200 border border-transparent'
              }`}
            >
              <Wrench className="w-3.5 h-3.5 text-sky-400" />
              <span>Loadout &amp; Armory</span>
            </button>
            <button
              type="button"
              onClick={() => setActiveTab('skills')}
              className={`px-3.5 py-1.5 rounded-md font-bold flex items-center gap-1.5 transition-colors ${
                activeTab === 'skills'
                  ? 'bg-slate-800 text-white border border-emerald-500/60'
                  : 'text-slate-400 hover:text-slate-200 border border-transparent'
              }`}
            >
              <Zap className="w-3.5 h-3.5 text-emerald-400" />
              <span>Upgrades &amp; Skills</span>
            </button>
          </div>

          <div className="text-xs font-mono-tabular text-slate-300">
            Spawn Weapon:{' '}
            <span className="font-bold text-sky-300">{startingSpec.name}</span>
          </div>
        </div>

        <ArmorySkillsPanel
          hud={hud}
          mode={activeTab}
          selectedWeapon={selectedWeapon}
          onSelectWeapon={setSelectedWeapon}
          onSetWeaponAttachment={onSetWeaponAttachment}
          onPurchaseWeapon={onPurchaseWeapon}
          onPurchaseSpecialAttachment={onPurchaseSpecialAttachment}
          onPurchaseSkill={onPurchaseSkill}
          allWeaponsUnlocked
          startingWeapon={startingWeapon}
          onSelectStartingWeapon={setStartingWeapon}
        />

        {/* Sticky Confirm Loadout & Deploy Footer */}
        <div className="sticky bottom-0 -mx-4 sm:mx-0 mt-5 px-4 sm:px-0 py-3 sm:py-0 sm:pt-4 bg-slate-950/98 sm:bg-transparent border-t border-slate-800 flex flex-wrap items-center justify-between gap-3">
          <div className="text-xs text-slate-400">
            All 6 weapons &amp; jetpack unlocked · Tap any weapon slot above to set spawn primary
          </div>
          <button
            type="button"
            onClick={() => onConfirmDeploy(selectedArena, tdmDifficulty, startingWeapon)}
            className="w-full sm:w-auto px-7 py-3 rounded-lg bg-sky-400 hover:bg-sky-300 text-slate-950 font-display text-base font-bold flex items-center justify-center gap-2 transition-colors whitespace-nowrap shadow-lg shadow-sky-500/20"
          >
            <Check className="w-4 h-4 stroke-[3]" />
            <span>Confirm Loadout &amp; Deploy</span>
          </button>
        </div>
      </div>
    </div>
  );
};
