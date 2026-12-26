"""Batch-process Freesound CC0 files and curated Kenney CC0 ZIP entries into
Assets/Audio/SFX/sfx_*.wav (one-shots) and sfx_*.ogg (loops).

Run with Blender 5.3 (uses bundled aud/FFmpeg for MP3/OGG/WAV decoding):
  "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" --background --python Tools/process_audio_sfx.py
"""

import json
import os
import tempfile
import zipfile
import wave
import aud
import numpy as np

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
DOWNLOADS = os.path.join(os.environ.get("USERPROFILE", ""), "Downloads")
OUT_DIR = os.path.join(REPO_ROOT, "Assets", "Audio", "SFX")
TARGET_RATE = 44100
TARGET_PEAK = 10 ** (-1.0 / 20.0)  # -1 dBFS (~0.89125)
SILENCE_THRESH = 10 ** (-40.0 / 20.0)  # -40 dBFS for leading silence trim

# Exact Freesound CC0 files staged in Downloads
FREESOUND_FILES = [
    ("363168__samsterbirdies__machine-gun-reload.wav", "sfx_reload_lmg.wav", False, "Freesound 363168 (samsterbirdies)"),
    ("677160__serutonin-deprivd__uzi-submachine-gun-being-reloaded-while-empty-full-sequence.wav", "sfx_reload_smg.wav", False, "Freesound 677160 (serutonin-deprivd)"),
    ("881369__serutonin-deprivd__an-m60-machine-gun-being-fully-reloaded-with-the-chain-being-repla", "sfx_reload_heavy.wav", False, "Freesound 881369 (serutonin-deprivd)"),
    ("486165__ruben_uitenweerde__pistol-reloads.wav", "sfx_reload_pistol.wav", False, "Freesound 486165 (ruben_uitenweerde)"),
    ("399116__fastson__dryfire_01.wav", "sfx_dryfire_01.wav", False, "Freesound 399116 (fastson)"),
    ("486226__ruben_uitenweerde__pistols-dry-firing.wav", "sfx_dryfire_pistol.wav", False, "Freesound 486226 (ruben_uitenweerde)"),
    ("674568__serutonin-deprivd__9mm-handgun-being-dry-fired.wav", "sfx_dryfire_9mm.wav", False, "Freesound 674568 (serutonin-deprivd)"),
    ("589848__noonerbear__taurus-g2c-dry-trigger-pull.wav", "sfx_dryfire_trigger.wav", False, "Freesound 589848 (noonerbear)"),
    ("547201__mrfossy__voice_adultmale_paingrunts_03.wav", "sfx_hurt_male_01.wav", False, "Freesound 547201 (mrfossy)"),
    ("547202__mrfossy__voice_adultmale_paingrunts_02.wav", "sfx_hurt_male_02.wav", False, "Freesound 547202 (mrfossy)"),
    ("368843__skyraevoicing__female-grunts-for-games.mp3", "sfx_hurt_female_01.wav", False, "Freesound 368843 (skyraevoicing)"),
    ("689528__inmotionaudio__mechrtch_ratchet01_inmotionaudio_freesamplesunday.wav", "sfx_tether_ratchet.wav", False, "Freesound 689528 (inmotionaudio)"),
    ("366757__anandthethird__pulley.wav", "sfx_tether_pulley.wav", False, "Freesound 366757 (anandthethird)"),
    ("654329__phila014__zipline.wav", "sfx_zipline_ride.ogg", True, "Freesound 654329 (phila014)"),
    ("552685__andreauomogatto__drone-dji-phantom-4-clone.mp3", "sfx_drone_uav_loop.ogg", True, "Freesound 552685 (andreauomogatto)"),
    ("186930__readeonly__cannon_boom10.wav", "sfx_cannon_boom.wav", False, "Freesound 186930 (readeonly)"),
    ("854350__kkenny101__seamlessly-looping-metallic-snare-drone.wav", "sfx_amb_metallic_drone_loop.ogg", True, "Freesound 854350 (kkenny101)"),
]

# Curated Kenney CC0 sounds (gunshots explicitly marked TEMP until real firearm SFX are sourced)
KENNEY_MAP = [
    ("kenney_sci-fi-sounds.zip", "Audio/laserSmall_000.ogg", "sfx_fire_temp_smg.wav", False, "Kenney Sci-Fi Sounds (TEMP gunshot)"),
    ("kenney_sci-fi-sounds.zip", "Audio/laserLarge_000.ogg", "sfx_fire_temp_rifle.wav", False, "Kenney Sci-Fi Sounds (TEMP gunshot)"),
    ("kenney_sci-fi-sounds.zip", "Audio/laserRetro_000.ogg", "sfx_fire_temp_energy.wav", False, "Kenney Sci-Fi Sounds (TEMP gunshot)"),
    ("kenney_sci-fi-sounds.zip", "Audio/explosionCrunch_000.ogg", "sfx_explosion_crunch.wav", False, "Kenney Sci-Fi Sounds"),
    ("kenney_sci-fi-sounds.zip", "Audio/doorOpen_000.ogg", "sfx_door_open.wav", False, "Kenney Sci-Fi Sounds"),
    ("kenney_sci-fi-sounds.zip", "Audio/doorClose_000.ogg", "sfx_door_close.wav", False, "Kenney Sci-Fi Sounds"),
    ("kenney_sci-fi-sounds.zip", "Audio/forceField_000.ogg", "sfx_shield_forcefield_loop.ogg", True, "Kenney Sci-Fi Sounds"),
    ("kenney_sci-fi-sounds.zip", "Audio/thrusterFire_000.ogg", "sfx_jetpack_thruster_loop.ogg", True, "Kenney Sci-Fi Sounds"),
    ("kenney_impact-sounds.zip", "Audio/footstep_concrete_000.ogg", "sfx_footstep_concrete_01.wav", False, "Kenney Impact Sounds"),
    ("kenney_impact-sounds.zip", "Audio/footstep_concrete_001.ogg", "sfx_footstep_concrete_02.wav", False, "Kenney Impact Sounds"),
    ("kenney_impact-sounds.zip", "Audio/footstep_concrete_002.ogg", "sfx_footstep_concrete_03.wav", False, "Kenney Impact Sounds"),
    ("kenney_impact-sounds.zip", "Audio/footstep_wood_000.ogg", "sfx_footstep_wood_01.wav", False, "Kenney Impact Sounds"),
    ("kenney_impact-sounds.zip", "Audio/impactMetal_medium_000.ogg", "sfx_impact_metal.wav", False, "Kenney Impact Sounds"),
    ("kenney_impact-sounds.zip", "Audio/impactGlass_medium_000.ogg", "sfx_impact_glass.wav", False, "Kenney Impact Sounds"),
    ("kenney_impact-sounds.zip", "Audio/impactPunch_heavy_000.ogg", "sfx_impact_melee.wav", False, "Kenney Impact Sounds"),
    ("kenney_digital-audio.zip", "Audio/phaseJump1.ogg", "sfx_dash_vector.wav", False, "Kenney Digital Audio"),
    ("kenney_digital-audio.zip", "Audio/powerUp2.ogg", "sfx_pickup_powerup.wav", False, "Kenney Digital Audio"),
    ("kenney_digital-audio.zip", "Audio/zap1.ogg", "sfx_emp_zap.wav", False, "Kenney Digital Audio"),
    ("kenney_interface-sounds.zip", "Audio/click_001.ogg", "sfx_ui_click.wav", False, "Kenney Interface Sounds"),
    ("kenney_interface-sounds.zip", "Audio/confirmation_001.ogg", "sfx_ui_confirm.wav", False, "Kenney Interface Sounds"),
    ("kenney_interface-sounds.zip", "Audio/error_001.ogg", "sfx_ui_error.wav", False, "Kenney Interface Sounds"),
    ("kenney_interface-sounds.zip", "Audio/select_001.ogg", "sfx_ui_select.wav", False, "Kenney Interface Sounds"),
]


def find_downloads_file(prefix):
    exact = os.path.join(DOWNLOADS, prefix)
    if os.path.isfile(exact):
        return exact
    for name in os.listdir(DOWNLOADS):
        if name.startswith(prefix):
            return os.path.join(DOWNLOADS, name)
    return None


def process_audio(src_path, dst_path, is_loop):
    snd = aud.Sound(src_path)
    # Resample to 44.1 kHz mono float32 via buffer
    snd_mono = snd.resample(TARGET_RATE, False)
    data = snd_mono.data()  # shape (frames, channels) float32
    if data.ndim == 2:
        mono = data.mean(axis=1).astype(np.float32)
    else:
        mono = data.astype(np.float32)

    if mono.size == 0:
        raise RuntimeError(f"Empty audio data from {src_path}")

    # Trim leading silence for one-shots (preserve loops intact)
    if not is_loop:
        peak_raw = float(np.max(np.abs(mono)))
        if peak_raw > 0:
            thresh = min(SILENCE_THRESH, peak_raw * 0.05)
            idx = np.argmax(np.abs(mono) >= thresh)
            if np.abs(mono[idx]) >= thresh and idx > 0:
                mono = mono[idx:]

    # Normalize peak to -1 dBFS
    peak = float(np.max(np.abs(mono)))
    if peak > 1e-6:
        mono = mono * (TARGET_PEAK / peak)
    mono = np.clip(mono, -1.0, 1.0)

    duration_s = round(mono.size / float(TARGET_RATE), 3)

    if is_loop and dst_path.lower().endswith(".ogg"):
        # Write via aud buffer -> OGG Vorbis
        buf = aud.Sound.buffer(mono.reshape(-1, 1), TARGET_RATE)
        buf.write(
            dst_path,
            rate=TARGET_RATE,
            channels=aud.CHANNELS_MONO,
            format=aud.FORMAT_FLOAT32,
            container=aud.CONTAINER_OGG,
            codec=aud.CODEC_VORBIS,
        )
    else:
        pcm = (mono * 32767.0).astype(np.int16)
        with wave.open(dst_path, "wb") as wf:
            wf.setnchannels(1)
            wf.setsampwidth(2)
            wf.setframerate(TARGET_RATE)
            wf.writeframes(pcm.tobytes())

    return duration_s, os.path.getsize(dst_path)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    report = []

    for prefix, out_name, is_loop, source in FREESOUND_FILES:
        src = find_downloads_file(prefix)
        dst = os.path.join(OUT_DIR, out_name)
        if not src:
            print(f"MISSING  {prefix}")
            report.append({"out": out_name, "source": source, "status": "MISSING"})
            continue
        dur, size = process_audio(src, dst, is_loop)
        print(f"OK  {out_name}  ({dur:.3f}s, {size} bytes)  <- {os.path.basename(src)}")
        report.append({"out": out_name, "src": os.path.basename(src), "source": source, "loop": is_loop, "duration_s": dur, "bytes": size, "status": "OK"})

    with tempfile.TemporaryDirectory() as tmp:
        zips = {}
        for zname, inner, out_name, is_loop, source in KENNEY_MAP:
            zpath = os.path.join(DOWNLOADS, zname)
            if not os.path.isfile(zpath):
                print(f"MISSING ZIP  {zname}")
                report.append({"out": out_name, "source": source, "status": "MISSING_ZIP"})
                continue
            if zname not in zips:
                zips[zname] = zipfile.ZipFile(zpath, "r")
            zf = zips[zname]
            if inner not in zf.namelist():
                print(f"MISSING ENTRY  {zname}:{inner}")
                report.append({"out": out_name, "source": source, "status": "MISSING_ENTRY"})
                continue
            extracted = zf.extract(inner, path=tmp)
            dst = os.path.join(OUT_DIR, out_name)
            dur, size = process_audio(extracted, dst, is_loop)
            print(f"OK  {out_name}  ({dur:.3f}s, {size} bytes)  <- {zname}:{inner}")
            report.append({"out": out_name, "src": f"{zname}:{inner}", "source": source, "loop": is_loop, "duration_s": dur, "bytes": size, "status": "OK"})
        for zf in zips.values():
            zf.close()

    report_path = os.path.join(OUT_DIR, "_sfx_manifest.json")
    with open(report_path, "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2)
    print(f"WROTE manifest: {report_path} ({len(report)} entries)")


if __name__ == "__main__":
    main()
