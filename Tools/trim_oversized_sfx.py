"""Trim the 4 oversized P1 Round 3 audio clips in Assets/Audio/SFX/ from untouched originals in Downloads.

Targets (44.1 kHz mono, -1 dBFS peak, leading/trailing silence stripped):
1. sfx_drone_uav_loop.ogg  -> 8.0 s seamless loop with equal-power crossfade (< 150 KB)
2. sfx_reload_pistol.wav   -> cleanest single 1.5-2.5 s reload take
3. sfx_dryfire_pistol.wav  -> cleanest single 0.2-0.5 s dry-fire click
4. sfx_dryfire_trigger.wav -> cleanest single 0.2-0.5 s trigger click

Updates Assets/Audio/SFX/_sfx_manifest.json with before/after durations and byte sizes.

Run with Blender 5.3:
  "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" --background --python Tools/trim_oversized_sfx.py
"""

import json
import os
import wave
import aud
import numpy as np

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
DOWNLOADS = os.path.join(os.environ.get("USERPROFILE", ""), "Downloads")
SFX_DIR = os.path.join(REPO_ROOT, "Assets", "Audio", "SFX")
MANIFEST_PATH = os.path.join(SFX_DIR, "_sfx_manifest.json")

TARGET_RATE = 44100
TARGET_PEAK = 10 ** (-1.0 / 20.0)


def load_mono(src_path):
    snd = aud.Sound(src_path).resample(TARGET_RATE, False)
    data = snd.data()
    if data.ndim == 2:
        mono = data.mean(axis=1).astype(np.float32)
    else:
        mono = data.astype(np.float32)
    return mono


def normalize_peak(mono):
    peak = float(np.max(np.abs(mono)))
    if peak > 1e-6:
        mono = mono * (TARGET_PEAK / peak)
    return np.clip(mono, -1.0, 1.0)


def strip_silence(mono, db_thresh=-42.0):
    peak = float(np.max(np.abs(mono)))
    if peak <= 1e-6:
        return mono
    thresh = min(10 ** (db_thresh / 20.0), peak * 0.04)
    idx = np.where(np.abs(mono) >= thresh)[0]
    if idx.size == 0:
        return mono
    return mono[idx[0] : idx[-1] + 1]


def write_wav(dst_path, mono):
    pcm = (mono * 32767.0).astype(np.int16)
    with wave.open(dst_path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(TARGET_RATE)
        wf.writeframes(pcm.tobytes())


def write_ogg(dst_path, mono):
    buf = aud.Sound.buffer(mono.reshape(-1, 1), TARGET_RATE)
    buf.write(
        dst_path,
        rate=TARGET_RATE,
        channels=aud.CHANNELS_MONO,
        format=aud.FORMAT_FLOAT32,
        container=aud.CONTAINER_OGG,
        codec=aud.CODEC_VORBIS,
    )


def make_seamless_loop(mono, target_sec=8.0, xfade_sec=0.75):
    """Find a steady high-energy middle window and apply an equal-power tail->head crossfade."""
    xfade_n = int(xfade_sec * TARGET_RATE)
    seg_n = int(target_sec * TARGET_RATE)
    needed = seg_n + xfade_n

    if mono.size <= needed:
        seg = mono.copy()
        xfade_n = min(xfade_n, max(1, seg.size // 6))
    else:
        # Search middle 60% of the recording in 1-second steps for the steadiest RMS window
        lo = int(mono.size * 0.2)
        hi = int(mono.size * 0.8) - needed
        if hi <= lo:
            start = max(0, (mono.size - needed) // 2)
        else:
            best_score = -1.0
            start = lo
            step = max(TARGET_RATE, (hi - lo) // 24)
            for s in range(lo, hi, step):
                w = mono[s : s + needed]
                rms = float(np.sqrt(np.mean(w * w)))
                # Penalize sudden spikes (prefer steady drone hover)
                peak = float(np.max(np.abs(w))) + 1e-6
                crest = peak / (rms + 1e-6)
                score = rms / max(1.0, crest * 0.35)
                if score > best_score:
                    best_score = score
                    start = s
        seg = mono[start : start + needed].copy()

    # Equal-power crossfade tail into head to produce seamless loop of length seg_n
    body = seg[: seg.size - xfade_n].copy()
    tail = seg[seg.size - xfade_n :]
    t = np.linspace(0.0, np.pi * 0.5, xfade_n, dtype=np.float32)
    fade_in = np.sin(t)
    fade_out = np.cos(t)
    body[:xfade_n] = body[:xfade_n] * fade_in + tail * fade_out
    return normalize_peak(body)


def extract_best_window(mono, win_sec, min_sec, max_sec, is_reload=False):
    """Find the strongest single take in a multi-take recording and trim edges cleanly."""
    win_n = int(win_sec * TARGET_RATE)
    if mono.size <= win_n:
        return normalize_peak(strip_silence(mono))

    # Compute envelope in 20 ms hops
    hop = int(0.02 * TARGET_RATE)
    n_hops = max(1, (mono.size - hop) // hop)
    frames = mono[: n_hops * hop].reshape(n_hops, hop)
    rms = np.sqrt(np.mean(frames * frames, axis=1))
    peak = np.max(np.abs(frames), axis=1)

    if is_reload:
        # Find the densest active cluster spanning ~win_sec (reload foley has several close clicks)
        win_hops = max(1, win_n // hop)
        kernel = np.ones(win_hops, dtype=np.float32)
        scores = np.convolve(rms, kernel, mode="valid")
        best_h = int(np.argmax(scores))
        start = max(0, best_h * hop - int(0.08 * TARGET_RATE))
        end = min(mono.size, start + win_n)
        clip = strip_silence(mono[start:end], db_thresh=-40.0)
    else:
        # Find the cleanest sharp transient peak for dry-fire / trigger click
        best_h = int(np.argmax(peak))
        # Center short window slightly after onset so attack + click body are preserved
        start = max(0, best_h * hop - int(0.03 * TARGET_RATE))
        end = min(mono.size, start + win_n)
        clip = strip_silence(mono[start:end], db_thresh=-38.0)

    # Enforce hard duration bounds
    min_n = int(min_sec * TARGET_RATE)
    max_n = int(max_sec * TARGET_RATE)
    if clip.size > max_n:
        clip = clip[:max_n]
    elif clip.size < min_n:
        pad = np.zeros(min_n - clip.size, dtype=np.float32)
        clip = np.concatenate([clip, pad])

    # Tiny 5 ms linear fade-out to avoid click discontinuity at clip end
    fade_n = min(int(0.005 * TARGET_RATE), clip.size // 4)
    if fade_n > 1:
        clip[-fade_n:] *= np.linspace(1.0, 0.0, fade_n, dtype=np.float32)

    return normalize_peak(clip)


def main():
    manifest = json.load(open(MANIFEST_PATH, "r", encoding="utf-8"))
    by_out = {m["out"]: m for m in manifest}

    jobs = [
        {
            "out": "sfx_drone_uav_loop.ogg",
            "src": "552685__andreauomogatto__drone-dji-phantom-4-clone.mp3",
            "kind": "loop",
        },
        {
            "out": "sfx_reload_pistol.wav",
            "src": "486165__ruben_uitenweerde__pistol-reloads.wav",
            "kind": "reload",
        },
        {
            "out": "sfx_dryfire_pistol.wav",
            "src": "486226__ruben_uitenweerde__pistols-dry-firing.wav",
            "kind": "click",
        },
        {
            "out": "sfx_dryfire_trigger.wav",
            "src": "589848__noonerbear__taurus-g2c-dry-trigger-pull.wav",
            "kind": "click",
        },
    ]

    for j in jobs:
        out_name = j["out"]
        dst_path = os.path.join(SFX_DIR, out_name)
        src_path = os.path.join(DOWNLOADS, j["src"])
        if not os.path.isfile(src_path):
            print(f"MISSING_SRC  {src_path}")
            continue

        before_bytes = os.path.getsize(dst_path) if os.path.isfile(dst_path) else 0
        before_dur = by_out.get(out_name, {}).get("duration_s", None)

        mono = load_mono(src_path)
        if j["kind"] == "loop":
            trimmed = make_seamless_loop(mono, target_sec=8.0, xfade_sec=0.75)
            write_ogg(dst_path, trimmed)
        elif j["kind"] == "reload":
            trimmed = extract_best_window(mono, win_sec=2.1, min_sec=1.5, max_sec=2.5, is_reload=True)
            write_wav(dst_path, trimmed)
        else:
            trimmed = extract_best_window(mono, win_sec=0.35, min_sec=0.2, max_sec=0.5, is_reload=False)
            write_wav(dst_path, trimmed)

        after_dur = round(trimmed.size / float(TARGET_RATE), 3)
        after_bytes = os.path.getsize(dst_path)
        print(f"TRIMMED  {out_name}: {before_dur}s ({before_bytes} B) -> {after_dur}s ({after_bytes} B)")

        if out_name in by_out:
            by_out[out_name]["before_duration_s"] = before_dur
            by_out[out_name]["before_bytes"] = before_bytes
            by_out[out_name]["duration_s"] = after_dur
            by_out[out_name]["bytes"] = after_bytes
            by_out[out_name]["trimmed"] = True

    with open(MANIFEST_PATH, "w", encoding="utf-8") as f:
        json.dump(manifest, f, indent=2)
    print("MANIFEST_UPDATED:", MANIFEST_PATH)


if __name__ == "__main__":
    main()
