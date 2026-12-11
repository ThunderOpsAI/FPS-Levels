import React from 'react';
import { CheckCircle2, Coins, Lock, Sparkles } from 'lucide-react';
import {
  ATTACHMENT_SLOTS,
  createEmptyLoadout,
  getSlotOptions,
  resolveWeaponStats,
} from '../game/attachments';
import {
  SKILL_CATALOG,
  SKILL_ORDER,
  WEAPON_UNLOCK_REQUIREMENTS,
} from '../game/progression';
import {
  WEAPON_ORDER,
  WEAPON_SPECS,
  type AttachmentId,
  type AttachmentSlot,
  type HudSnapshot,
  type SkillId,
  type WeaponId,
} from '../game/types';

interface ArmorySkillsPanelProps {
  hud: HudSnapshot;
  mode: 'armory' | 'skills';
  selectedWeapon: WeaponId;
  onSelectWeapon: (weaponId: WeaponId) => void;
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
  /** In TDM, all 6 weapons are unlocked for the match from the start. */
  allWeaponsUnlocked?: boolean;
  /** Optional starting primary weapon selector for pre-match loadout confirm. */
  startingWeapon?: WeaponId;
  onSelectStartingWeapon?: (weaponId: WeaponId) => void;
}

export const ArmorySkillsPanel: React.FC<ArmorySkillsPanelProps> = ({
  hud,
  mode,
  selectedWeapon,
  onSelectWeapon,
  onSetWeaponAttachment,
  onPurchaseWeapon,
  onPurchaseSpecialAttachment,
  onPurchaseSkill,
  allWeaponsUnlocked = false,
  startingWeapon,
  onSelectStartingWeapon,
}) => {
  const attachmentMap = hud.progress.weaponAttachments;
  const selectedSpec = WEAPON_SPECS[selectedWeapon];
  const selectedUnlockReq = WEAPON_UNLOCK_REQUIREMENTS[selectedWeapon];
  const selectedUnlocked =
    allWeaponsUnlocked || hud.progress.unlockedWeapons.includes(selectedWeapon);
  const selectedLoadout = attachmentMap[selectedWeapon] ?? createEmptyLoadout();
  const baseStats = resolveWeaponStats(selectedWeapon, createEmptyLoadout());
  const modStats = resolveWeaponStats(selectedWeapon, selectedLoadout);

  const baseZoom = Number((1 / baseStats.aimFovRatio).toFixed(2));
  const modZoom = Number((1 / modStats.aimFovRatio).toFixed(2));
  const baseAdsSpread = Number((baseStats.spreadAngleDeg * baseStats.adsSpreadMult).toFixed(2));
  const modAdsSpread = Number((modStats.spreadAngleDeg * modStats.adsSpreadMult).toFixed(2));

  const resetSelectedWeaponMods = () => {
    if (!selectedUnlocked) return;
    onSetWeaponAttachment(selectedWeapon, 'muzzle', 'none');
    onSetWeaponAttachment(selectedWeapon, 'optic', 'none');
    onSetWeaponAttachment(selectedWeapon, 'magazine', 'none');
  };

  if (mode === 'skills') {
    return (
      <div className="mt-4 flex flex-col gap-4">
        <div className="rounded-xl bg-slate-900/75 border border-slate-800 px-4 py-3 flex flex-wrap items-center justify-between gap-3 text-xs">
          <div>
            <div className="font-display text-sm font-bold text-white">
              XP Rank &amp; Automatic Weapon Unlocks
            </div>
            <div className="mt-0.5 text-slate-400">
              Earn XP from kills, headshots, objectives, and matches. Leveling up automatically
              unlocks field weapons in your arsenal.
            </div>
          </div>
          <div className="flex flex-wrap items-center gap-3 font-mono-tabular text-[11px]">
            <span className={hud.economy.level >= 2 ? 'text-emerald-400 font-bold' : 'text-slate-400'}>
              LV 2 · MP7-X
            </span>
            <span className="text-slate-700">·</span>
            <span className={hud.economy.level >= 3 ? 'text-emerald-400 font-bold' : 'text-slate-400'}>
              LV 3 · M24 Sniper
            </span>
            <span className="text-slate-700">·</span>
            <span className={hud.economy.level >= 4 ? 'text-emerald-400 font-bold' : 'text-slate-400'}>
              LV 4 · M32 Launcher
            </span>
          </div>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
          {SKILL_ORDER.map((skillId) => {
            const skill = SKILL_CATALOG[skillId];
            const unlocked = hud.economy.unlockedSkills.includes(skillId);
            const canAfford = hud.economy.coins >= skill.coinCost;
            return (
              <div
                key={skillId}
                className={`rounded-xl border p-4 flex flex-col justify-between gap-4 ${
                  unlocked
                    ? 'bg-emerald-950/20 border-emerald-500/45'
                    : 'bg-slate-900/75 border-slate-800'
                }`}
              >
                <div>
                  <div className="flex items-center justify-between gap-2">
                    <span className="font-display text-base font-bold text-white">
                      {skill.name}
                    </span>
                    {unlocked ? (
                      <span className="text-xs font-mono-tabular font-bold text-emerald-400 flex items-center gap-1 whitespace-nowrap">
                        <CheckCircle2 className="w-3.5 h-3.5" />
                        <span>Active</span>
                      </span>
                    ) : (
                      <span className="text-xs font-mono-tabular font-bold text-amber-400 whitespace-nowrap">
                        {skill.coinCost} Coins
                      </span>
                    )}
                  </div>
                  <div className="mt-1 text-xs font-mono-tabular text-sky-300">
                    {skill.effectLabel}
                  </div>
                  <p className="mt-2 text-xs text-slate-400 leading-relaxed">
                    {skill.summary}
                  </p>
                </div>

                <div className="pt-3 border-t border-slate-800/80 flex items-center justify-between">
                  <span className="text-[11px] font-mono-tabular uppercase text-slate-500">
                    {skill.category}
                  </span>
                  {unlocked ? (
                    <span className="text-xs font-medium text-emerald-300">
                      Equipped in all modes
                    </span>
                  ) : (
                    <button
                      type="button"
                      disabled={!canAfford}
                      onClick={() => onPurchaseSkill(skillId)}
                      className="px-3.5 py-1.5 rounded-lg bg-amber-500 hover:bg-amber-400 disabled:bg-slate-800 disabled:text-slate-500 text-slate-950 font-display font-bold text-xs flex items-center gap-1.5 transition-colors whitespace-nowrap"
                    >
                      <Coins className="w-3.5 h-3.5" />
                      <span>Unlock Skill</span>
                    </button>
                  )}
                </div>
              </div>
            );
          })}
        </div>
      </div>
    );
  }

  return (
    <div className="mt-4 flex flex-col gap-4">
      {/* Weapon Selector Bar */}
      <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-6 gap-2">
        {WEAPON_ORDER.map((wId) => {
          const spec = WEAPON_SPECS[wId];
          const req = WEAPON_UNLOCK_REQUIREMENTS[wId];
          const unlocked = allWeaponsUnlocked || hud.progress.unlockedWeapons.includes(wId);
          const isSelected = selectedWeapon === wId;
          const isStarting = startingWeapon === wId;
          const cfg = attachmentMap[wId] ?? createEmptyLoadout();
          const modCount =
            (cfg.muzzle !== 'none' ? 1 : 0) +
            (cfg.optic !== 'none' ? 1 : 0) +
            (cfg.magazine !== 'none' ? 1 : 0);
          return (
            <button
              key={wId}
              type="button"
              onClick={() => {
                onSelectWeapon(wId);
                if (unlocked && onSelectStartingWeapon) {
                  onSelectStartingWeapon(wId);
                }
              }}
              className={`rounded-lg border px-3 py-2 text-left transition-colors ${
                isSelected
                  ? 'bg-slate-900 border-sky-400 text-white'
                  : unlocked
                    ? 'bg-slate-900/65 border-slate-800 text-slate-300 hover:border-slate-600'
                    : 'bg-slate-950/75 border-slate-800/70 text-slate-400 hover:border-slate-700'
              }`}
            >
              <div className="flex items-center justify-between text-[10px] font-mono-tabular">
                <span className="text-slate-400">SLOT {spec.slot}</span>
                {isStarting ? (
                  <span className="text-sky-300 font-bold">SPAWN</span>
                ) : unlocked ? (
                  modCount > 0 ? (
                    <span className="text-sky-400 font-bold">{modCount}/3</span>
                  ) : (
                    <span className="text-emerald-400">READY</span>
                  )
                ) : (
                  <span className="text-amber-400 font-bold">
                    {req.requiredXpLevel ? `LV ${req.requiredXpLevel}` : `${req.coinCost}c`}
                  </span>
                )}
              </div>
              <div className="mt-0.5 font-display text-sm font-bold truncate">
                {spec.shortLabel}
              </div>
              <div className="text-[10px] font-mono-tabular text-slate-400 truncate">
                {unlocked ? spec.caliber : `${req.coinCost} Coins`}
              </div>
            </button>
          );
        })}
      </div>

      {/* 2-Column Gunsmith Bench: Attachment Slots + Live Ballistic Telemetry */}
      <div className="grid grid-cols-1 lg:grid-cols-[1fr_320px] gap-5 items-start">
        {/* LEFT: Muzzle / Optic / Magazine Slot Cards */}
        <div className="flex flex-col gap-3">
          {!selectedUnlocked && (
            <div className="rounded-lg bg-amber-500/10 border border-amber-500/40 px-4 py-3 text-xs text-amber-100 flex flex-wrap items-center justify-between gap-3">
              <div className="flex items-start gap-2.5">
                <Lock className="w-4 h-4 text-amber-400 shrink-0 mt-0.5" />
                <div>
                  <div className="font-semibold text-white">
                    {selectedSpec.name} is locked
                  </div>
                  <div className="text-amber-200/85 mt-0.5">
                    {selectedUnlockReq.unlockHint}
                    {selectedUnlockReq.requiredXpLevel !== null && (
                      <span className="text-sky-300">
                        {' '}
                        · Currently Level {hud.economy.level}
                      </span>
                    )}
                  </div>
                </div>
              </div>
              {selectedUnlockReq.coinCost > 0 && (
                <button
                  type="button"
                  disabled={hud.economy.coins < selectedUnlockReq.coinCost}
                  onClick={() => onPurchaseWeapon(selectedWeapon)}
                  className="px-3.5 py-2 rounded-lg bg-amber-500 hover:bg-amber-400 disabled:bg-slate-800 disabled:text-slate-500 text-slate-950 font-display font-bold text-xs flex items-center gap-1.5 transition-colors whitespace-nowrap"
                >
                  <Coins className="w-3.5 h-3.5" />
                  <span>Unlock ({selectedUnlockReq.coinCost} Coins)</span>
                </button>
              )}
            </div>
          )}

          {ATTACHMENT_SLOTS.map(({ slot, label }) => {
            const options = getSlotOptions(selectedWeapon, slot);
            const currentId = selectedLoadout[slot];
            return (
              <div
                key={slot}
                className="rounded-xl bg-slate-900/75 border border-slate-800 p-3"
              >
                <div className="flex items-center justify-between text-[11px] font-mono-tabular mb-2">
                  <span className="font-bold uppercase tracking-wider text-slate-300">
                    {label} Slot
                  </span>
                  <span className="text-slate-500">
                    {options.length} Compatible Options
                  </span>
                </div>
                <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-2">
                  {options.map((opt) => {
                    const equipped = currentId === opt.id;
                    const isSpecial = Boolean(opt.isSpecial && opt.coinCost);
                    const ownedMod =
                      !isSpecial ||
                      hud.economy.unlockedSpecialAttachments.includes(opt.id);
                    const canAffordMod =
                      !opt.coinCost || hud.economy.coins >= opt.coinCost;

                    const handleClickAttachment = () => {
                      if (!selectedUnlocked) return;
                      if (!ownedMod) {
                        onPurchaseSpecialAttachment(opt.id, selectedWeapon, slot);
                      } else {
                        onSetWeaponAttachment(selectedWeapon, slot, opt.id);
                      }
                    };

                    return (
                      <button
                        key={opt.id}
                        type="button"
                        disabled={!selectedUnlocked || (!ownedMod && !canAffordMod)}
                        onClick={handleClickAttachment}
                        className={`rounded-lg border p-2.5 text-left transition-colors disabled:opacity-50 disabled:cursor-not-allowed ${
                          equipped
                            ? 'bg-slate-950 border-sky-400 text-white'
                            : isSpecial && !ownedMod
                              ? 'bg-amber-950/20 border-amber-500/45 text-slate-200 hover:border-amber-400'
                              : 'bg-slate-950/60 border-slate-800 text-slate-300 hover:border-slate-600'
                        }`}
                      >
                        <div className="flex items-center justify-between gap-1">
                          <span className="font-display text-xs font-bold truncate">
                            {opt.name}
                          </span>
                          {equipped ? (
                            <CheckCircle2 className="w-3.5 h-3.5 text-sky-400 shrink-0" />
                          ) : isSpecial && !ownedMod ? (
                            <span className="text-[10px] font-mono-tabular font-bold text-amber-400 whitespace-nowrap">
                              {opt.coinCost}c
                            </span>
                          ) : isSpecial ? (
                            <Sparkles className="w-3 h-3 text-amber-400 shrink-0" />
                          ) : null}
                        </div>
                        <div className="mt-1 space-y-0.5 text-[10px] font-mono-tabular leading-tight">
                          {opt.pros.slice(0, 2).map((pro) => (
                            <div key={pro} className="text-emerald-400 truncate">
                              + {pro}
                            </div>
                          ))}
                          {opt.cons.slice(0, 1).map((con) => (
                            <div key={con} className="text-rose-400/90 truncate">
                              - {con}
                            </div>
                          ))}
                        </div>
                        {isSpecial && !ownedMod && (
                          <div className="mt-1.5 pt-1 border-t border-amber-500/25 text-[10px] font-mono-tabular font-semibold text-amber-300">
                            {canAffordMod
                              ? `Special · Unlock for ${opt.coinCost} Coins`
                              : `Special · Need ${opt.coinCost} Coins`}
                          </div>
                        )}
                      </button>
                    );
                  })}
                </div>
              </div>
            );
          })}
        </div>

        {/* RIGHT: Live Ballistic Telemetry Card */}
        <div className="rounded-xl bg-slate-900/90 border border-slate-800 p-4 flex flex-col gap-3">
          <div className="flex items-start justify-between gap-2 border-b border-slate-800 pb-3">
            <div>
              <div className="text-[10px] font-mono-tabular uppercase tracking-wider text-slate-400">
                Ballistic Telemetry
              </div>
              <div className="font-display text-lg font-bold text-white leading-tight">
                {selectedSpec.name}
              </div>
              <div className="text-xs font-mono-tabular text-slate-400">
                {selectedSpec.caliber} · {selectedSpec.fireMode === 'auto' ? 'Full-Auto' : 'Precision'}
              </div>
            </div>
            {modStats.suppressed && (
              <span className="px-2 py-0.5 rounded bg-sky-500/20 border border-sky-400/50 text-[10px] font-mono-tabular font-bold text-sky-300">
                SUPPRESSED
              </span>
            )}
          </div>

          <div className="flex flex-wrap items-center gap-1.5 min-h-[22px]">
            {modStats.attachmentTags.length > 0 ? (
              modStats.attachmentTags.map((tag) => (
                <span
                  key={tag}
                  className="px-2 py-0.5 rounded bg-slate-950 border border-sky-500/45 text-[10px] font-mono-tabular font-bold text-sky-300"
                >
                  {tag}
                </span>
              ))
            ) : (
              <span className="text-[11px] font-mono-tabular text-slate-500">
                Factory Configuration (No Mods)
              </span>
            )}
          </div>

          <div className="space-y-2.5 text-xs font-mono-tabular">
            <div className="flex items-center justify-between">
              <span className="text-slate-400">Damage / Shot</span>
              <span
                className={
                  modStats.damage < baseStats.damage
                    ? 'text-rose-400 font-bold'
                    : 'text-white font-bold'
                }
              >
                {modStats.damage}
                {selectedSpec.bulletsPerShot > 1 ? ` ×${selectedSpec.bulletsPerShot}` : ''}
                {modStats.damage !== baseStats.damage && (
                  <span className="text-slate-500 font-normal ml-1">
                    ({baseStats.damage})
                  </span>
                )}
              </span>
            </div>

            <div className="flex items-center justify-between">
              <span className="text-slate-400">Magazine / Reserve</span>
              <span
                className={
                  modStats.magSize > baseStats.magSize
                    ? 'text-emerald-400 font-bold'
                    : 'text-white font-bold'
                }
              >
                {modStats.magSize} / {modStats.startReserve}
                {modStats.magSize !== baseStats.magSize && (
                  <span className="text-slate-500 font-normal ml-1">
                    ({baseStats.magSize}/{baseStats.startReserve})
                  </span>
                )}
              </span>
            </div>

            <div className="flex items-center justify-between">
              <span className="text-slate-400">Reload Time</span>
              <span
                className={
                  modStats.reloadTime < baseStats.reloadTime
                    ? 'text-emerald-400 font-bold'
                    : modStats.reloadTime > baseStats.reloadTime
                      ? 'text-amber-400 font-bold'
                      : 'text-white font-bold'
                }
              >
                {modStats.reloadTime.toFixed(2)}s
                {modStats.reloadTime !== baseStats.reloadTime && (
                  <span className="text-slate-500 font-normal ml-1">
                    ({baseStats.reloadTime.toFixed(2)}s)
                  </span>
                )}
              </span>
            </div>

            <div className="flex items-center justify-between">
              <span className="text-slate-400">Recoil Kick</span>
              <span
                className={
                  modStats.recoilForce < baseStats.recoilForce
                    ? 'text-emerald-400 font-bold'
                    : 'text-white font-bold'
                }
              >
                {Math.round(modStats.recoilForce * 100)}
                {modStats.recoilForce !== baseStats.recoilForce && (
                  <span className="text-slate-500 font-normal ml-1">
                    ({Math.round(baseStats.recoilForce * 100)})
                  </span>
                )}
              </span>
            </div>

            <div className="flex items-center justify-between">
              <span className="text-slate-400">ADS Spread / Zoom</span>
              <span
                className={
                  modAdsSpread < baseAdsSpread || modZoom > baseZoom
                    ? 'text-emerald-400 font-bold'
                    : 'text-white font-bold'
                }
              >
                {modAdsSpread.toFixed(2)}° · {modZoom.toFixed(1)}×
              </span>
            </div>

            <div className="flex items-center justify-between pt-2 border-t border-slate-800">
              <span className="text-slate-400">Gunfire Alert Range</span>
              <span
                className={
                  modStats.alertRadius < baseStats.alertRadius
                    ? 'text-sky-400 font-bold'
                    : modStats.alertRadius > baseStats.alertRadius
                      ? 'text-amber-400 font-bold'
                      : 'text-white font-bold'
                }
              >
                {modStats.alertRadius}m
                {modStats.alertRadius !== baseStats.alertRadius && (
                  <span className="text-slate-500 font-normal ml-1">
                    ({baseStats.alertRadius}m)
                  </span>
                )}
              </span>
            </div>
          </div>

          <div className="pt-2 border-t border-slate-800 flex items-center justify-between gap-2">
            <span className="text-[10px] text-slate-400 leading-snug">
              Mounted live on 3D viewmodel &amp; saved to profile.
            </span>
            {selectedUnlocked && modStats.attachmentTags.length > 0 && (
              <button
                type="button"
                onClick={resetSelectedWeaponMods}
                className="px-2.5 py-1 rounded bg-slate-950 border border-slate-700 hover:border-rose-400/70 text-[10px] font-mono-tabular text-slate-300 hover:text-rose-300 whitespace-nowrap transition-colors"
              >
                Strip Mods
              </button>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};
