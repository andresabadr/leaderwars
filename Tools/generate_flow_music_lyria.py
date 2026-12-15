"""
Clash of Powers: 3v3 Hyper Edition — Flow Music (Google DeepMind Lyria) Audio Generator
Generates 48 kHz 16-bit Stereo Neural Audio WAV masters (ZERO MIDI!) for every scene,
all 5 parallax stages, and all 12 combat & UI sound effects via Google DeepMind Lyria RealTime
(`models/lyria-realtime-exp` — the live neural music engine behind Google Labs MusicFX / Flow Music).

Outputs directly into:
  UnityProject/Assets/_Project/Audio/FlowMusic/Music/
  UnityProject/Assets/_Project/Audio/FlowMusic/SFX/

Usage:
  $env:GEMINI_API_KEY="YOUR_KEY"
  python -u Tools/generate_flow_music_lyria.py --bgm-only   # Generate all 10 seamless-loop BGM tracks
  python -u Tools/generate_flow_music_lyria.py --sfx-only   # Generate all 12 transient-sliced neural SFX
  python -u Tools/generate_flow_music_lyria.py              # Generate both BGM + SFX
  python -u Tools/generate_flow_music_lyria.py --check      # Inspect present/missing audio files
"""

import argparse
import asyncio
import math
import os
import shutil
import struct
import sys
import time
import wave
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parent.parent
FLOW_ROOT = REPO_ROOT / "UnityProject" / "Assets" / "_Project" / "Audio" / "FlowMusic"
MUSIC_DIR = FLOW_ROOT / "Music"
SFX_DIR = FLOW_ROOT / "SFX"

SAMPLE_RATE = 48000
CHANNELS = 2
SAMPLE_WIDTH = 2
BYTES_PER_SEC = SAMPLE_RATE * CHANNELS * SAMPLE_WIDTH
LYRIA_REALTIME_MODEL = "models/lyria-realtime-exp"

# (prompt_text, bpm, duration_sec, density, brightness)
BGM_TRACKS = {
    "BGM_Intro": (
        "High-energy arcade anime fighting game opening theme, explosive heroic brass fanfare, "
        "soaring overdrive electric guitar lead, dramatic Japanese taiko drums, orchestral string stabs, studio rock mix",
        142, 26.0, 0.82, 0.78,
    ),
    "BGM_Title": (
        "Heroic modern 2.5D fighting game title screen anthem, big cinematic brass horn section, "
        "rhythmic electric guitar riffs, driving rock drums, shimmering analog synth arpeggios, triumphant tournament energy",
        138, 28.0, 0.76, 0.75,
    ),
    "BGM_MainMenu": (
        "Stylish modern fighting game main menu groove inspired by Street Fighter and Marvel vs Capcom, "
        "funky slap bassline, crisp hip-hop breakbeat drums, punchy jazz brass horn stabs, warm electric piano chords",
        122, 28.0, 0.68, 0.72,
    ),
    "BGM_CharSelect": (
        "Adrenaline jazz-fusion fighting game character select theme inspired by Marvel vs Capcom 2 and 3, "
        "fast upbeat brass horn section, funk wah guitar riffs, syncopated slap bass, tight energetic drum fills",
        134, 28.0, 0.80, 0.84,
    ),
    "BGM_Stage_OEA": (
        "Explosive Latin brass-rock fusion fighting game stage battle theme, fiery salsa trumpets, "
        "driving timbales and congas locked with heavy rock drums, shredding distorted electric guitar solo, intense arcade battle",
        148, 30.0, 0.88, 0.82,
    ),
    "BGM_Stage_Washington": (
        "Bombastic American symphonic hard-rock fighting game battle theme, marching military snare drum cadence "
        "colliding with stadium electric guitars, heroic French horn melody, driving rock bass, epic showdown energy",
        150, 30.0, 0.86, 0.80,
    ),
    "BGM_Stage_Kremlin": (
        "Dramatic Russian orchestral synth-metal fighting game stage battle theme, booming dark low brass choir, "
        "fast balalaika-style electric guitar lead melody, heavy double-kick metal drums, cold epic twilight tension",
        146, 30.0, 0.88, 0.62,
    ),
    "BGM_Stage_Buckingham": (
        "Royal baroque symphonic British punk-rock fighting game battle theme, fast virtuosic harpsichord arpeggios "
        "fused with gritty overdrive electric guitars, regal trumpet fanfare, relentless energetic punk drums",
        152, 30.0, 0.86, 0.80,
    ),
    "BGM_Stage_ONU": (
        "Futuristic global drum-and-bass orchestral fighting game final stage theme, breakneck liquid DnB drums, "
        "sweeping dramatic cinematic strings, pulsing analog synth bass, high-tech summit climax energy",
        156, 30.0, 0.90, 0.85,
    ),
    "BGM_Victory": (
        "Triumphant arcade fighting game victory theme, celebratory bright brass fanfare opening into a slick "
        "funky victory groove with jazzy electric guitar chords, crisp upbeat snare groove, uplifting winner energy",
        128, 22.0, 0.72, 0.86,
    ),
}

# Neural percussive/stinger prompts recorded via Lyria RealTime and transient-sliced to crisp arcade SFX durations!
# (prompt_text, bpm, slice_sec, fade_out_sec)
SFX_TRACKS = {
    "SFX_HitLight": ("Single sharp dry snare rimshot and crisp woodblock percussion hit, isolated minimal percussion, punchy slap impact", 130, 0.22, 0.08),
    "SFX_HitHeavy": ("Massive deep taiko drum boom and heavy rock kick smash impact, isolated thunderous cinematic percussion hit", 110, 0.38, 0.14),
    "SFX_Block": ("Crisp metallic anvil clang and tight wooden clack percussive hit, isolated dry metallic percussion strike", 125, 0.24, 0.09),
    "SFX_GuardCrush": ("Explosive shattering glass chimes and crash cymbal smash with deep bass drop, dramatic impact percussion", 115, 0.65, 0.22),
    "SFX_Launcher": ("Fast rising energetic synth sweep and sharp upward brass hit with snare pop, arcade fighting game uppercut stinger", 150, 0.42, 0.14),
    "SFX_SuperFlash": ("Dramatic anime fighting game power-up chime, bright tubular bell and shimmering synth chord swell with sub-bass boom", 140, 0.85, 0.28),
    "SFX_Tag": ("Fast bright wind chime sweep and energetic brushed cymbal whoosh stinger, crisp dynamic transition flourish", 155, 0.36, 0.12),
    "SFX_Roll": ("Quick soft brushed snare whoosh and light muted tom tumble, minimal dry percussive movement swoop", 145, 0.28, 0.10),
    "SFX_Projectile": ("High-energy sci-fi analog synthesizer laser blast pulse with punchy electronic sweep, arcade energy shot", 150, 0.45, 0.16),
    "SFX_KO": ("Epic cinematic thunderous gong crash and massive orchestral bass drum boom with long dramatic echo tail", 95, 1.35, 0.45),
    "SFX_UIMove": ("Crisp bright short glockenspiel click and clean electronic marimba tick, minimal UI percussion blip", 140, 0.14, 0.06),
    "SFX_UIConfirm": ("Punchy golden arcade brass chord stab with bright metallic bell chime, triumphant UI confirm stinger", 135, 0.42, 0.16),
}


def pcm_to_samples(pcm: bytes) -> list[int]:
    count = len(pcm) // 2
    return list(struct.unpack(f"<{count}h", pcm[: count * 2]))


def samples_to_pcm(samples: list[int]) -> bytes:
    clamped = [max(-32767, min(32767, int(s))) for s in samples]
    return struct.pack(f"<{len(clamped)}h", *clamped)


def process_seamless_bgm(pcm: bytes, target_sec: float) -> bytes:
    """Trim lead-in silence, normalize loudness cleanly, and apply a 0.65s seamless loop crossfade."""
    samples = pcm_to_samples(pcm)
    frames = len(samples) // 2
    # Skip initial 0.8s warm-up from real-time stream so track starts right in the groove
    start_frame = min(int(0.8 * SAMPLE_RATE), max(0, frames // 10))
    xfade_frames = int(0.65 * SAMPLE_RATE)
    target_frames = int(target_sec * SAMPLE_RATE)

    if frames - start_frame < target_frames + xfade_frames:
        body_frames = max(SAMPLE_RATE, frames - start_frame - xfade_frames)
    else:
        body_frames = target_frames

    s0 = start_frame * 2
    tail_start = (start_frame + body_frames) * 2
    body = samples[s0 : s0 + body_frames * 2]
    tail = samples[tail_start : tail_start + xfade_frames * 2]

    # Blend tail smoothly into opening frames so looping in Unity has zero clicks!
    if len(tail) == xfade_frames * 2 and len(body) >= xfade_frames * 2:
        for f in range(xfade_frames):
            t = f / float(xfade_frames)
            w_in = math.sin(t * math.pi * 0.5)
            w_out = math.cos(t * math.pi * 0.5)
            i = f * 2
            body[i] = body[i] * w_in + tail[i] * w_out
            body[i + 1] = body[i + 1] * w_in + tail[i + 1] * w_out

    # Normalize peak to ~-1.2 dBFS (28500 / 32767)
    peak = max((abs(v) for v in body), default=1)
    if peak > 100:
        gain = 28500.0 / peak
        body = [v * gain for v in body]

    return samples_to_pcm(body)


def extract_crisp_sfx(pcm: bytes, slice_sec: float, fade_out_sec: float) -> bytes:
    """Find the sharpest energy onset transient in the recorded Lyria audio and slice a tight zero-latency SFX."""
    samples = pcm_to_samples(pcm)
    total_frames = len(samples) // 2
    win = int(0.015 * SAMPLE_RATE)  # 15ms RMS window
    slice_frames = int(slice_sec * SAMPLE_RATE)
    min_start = int(0.4 * SAMPLE_RATE)
    max_start = max(min_start + 1, total_frames - slice_frames - 1)

    best_frame = min_start
    best_jump = -1.0
    prev_energy = 1.0
    step = win // 2
    for f in range(min_start, max_start, step):
        idx0 = f * 2
        idx1 = min(len(samples), (f + win) * 2)
        energy = sum(abs(samples[k]) for k in range(idx0, idx1)) / max(1, idx1 - idx0)
        jump = energy - prev_energy * 0.65
        if jump > best_jump and energy > 1500:
            best_jump = jump
            best_frame = max(min_start, f - int(0.008 * SAMPLE_RATE))
        prev_energy = energy

    # Walk slightly backward to the nearest low-crossing / onset lead-in (5ms)
    s0 = best_frame * 2
    out = samples[s0 : s0 + slice_frames * 2]
    if not out:
        return pcm[: slice_frames * 4]

    # Tiny 4ms fade-in + smooth exponential fade-out so SFX punches hard and decays cleanly
    fi_frames = min(int(0.004 * SAMPLE_RATE), len(out) // 4)
    fo_frames = min(int(fade_out_sec * SAMPLE_RATE), len(out) // 2)
    out_frames = len(out) // 2

    for f in range(fi_frames):
        w = f / float(max(1, fi_frames))
        out[f * 2] *= w
        out[f * 2 + 1] *= w

    for f in range(fo_frames):
        idx = (out_frames - fo_frames + f) * 2
        t = 1.0 - (f / float(max(1, fo_frames)))
        w = t * t
        out[idx] *= w
        out[idx + 1] *= w

    peak = max((abs(v) for v in out), default=1)
    if peak > 50:
        gain = 30000.0 / peak
        out = [v * gain for v in out]

    return samples_to_pcm(out)


def write_wav(path: Path, pcm: bytes) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(CHANNELS)
        wf.setsampwidth(SAMPLE_WIDTH)
        wf.setframerate(SAMPLE_RATE)
        wf.writeframes(pcm)


async def record_lyria_stream(client, prompt: str, bpm: int, capture_sec: float, density: float = 0.8, brightness: float = 0.78) -> bytes:
    from google.genai import types

    target_bytes = int(capture_sec * BYTES_PER_SEC)
    pcm = bytearray()
    async with client.aio.live.music.connect(model=LYRIA_REALTIME_MODEL) as session:
        await session.set_weighted_prompts(prompts=[types.WeightedPrompt(text=prompt, weight=1.0)])
        await session.set_music_generation_config(
            config=types.LiveMusicGenerationConfig(
                bpm=bpm,
                temperature=1.0,
                density=density,
                brightness=brightness,
            )
        )
        await session.play()
        async for msg in session.receive():
            sc = getattr(msg, "server_content", None)
            chunks = getattr(sc, "audio_chunks", None) if sc else None
            if chunks:
                for ch in chunks:
                    if ch.data:
                        pcm.extend(ch.data)
            if len(pcm) >= target_bytes:
                break
    return bytes(pcm)


async def generate_async(api_key: str, bgm_only: bool, sfx_only: bool, force: bool, only_names: list[str] | None, concurrency: int) -> None:
    from google import genai

    MUSIC_DIR.mkdir(parents=True, exist_ok=True)
    SFX_DIR.mkdir(parents=True, exist_ok=True)
    client = genai.Client(api_key=api_key, http_options={"api_version": "v1alpha"})
    sem = asyncio.Semaphore(max(1, concurrency))

    tasks = []

    if not sfx_only:
        for name, (prompt, bpm, dur, dens, bright) in BGM_TRACKS.items():
            if only_names and name not in only_names:
                continue
            target = MUSIC_DIR / f"{name}.wav"
            if target.exists() and not force:
                print(f"  [SKIP] {target.name} already exists", flush=True)
                continue

            async def run_bgm(n=name, p=prompt, b=bpm, d=dur, dn=dens, br=bright, out=target):
                async with sem:
                    t0 = time.time()
                    print(f"  [LYRIA REALTIME BGM] Recording {n} ({d:.0f}s @ {b} BPM)...", flush=True)
                    raw = await record_lyria_stream(client, p, b, d + 2.2, dn, br)
                    final_pcm = process_seamless_bgm(raw, d)
                    write_wav(out, final_pcm)
                    sec = len(final_pcm) / BYTES_PER_SEC
                    print(f"  [SAVED] {out.name} ({len(final_pcm)/1024:.0f} KB, {sec:.1f}s stereo 48kHz, took {time.time()-t0:.1f}s)", flush=True)

            tasks.append(run_bgm())

    if not bgm_only:
        for name, (prompt, bpm, slice_sec, fade_sec) in SFX_TRACKS.items():
            if only_names and name not in only_names:
                continue
            target = SFX_DIR / f"{name}.wav"
            if target.exists() and not force:
                print(f"  [SKIP] {target.name} already exists", flush=True)
                continue

            async def run_sfx(n=name, p=prompt, b=bpm, sl=slice_sec, fd=fade_sec, out=target):
                async with sem:
                    t0 = time.time()
                    print(f"  [LYRIA REALTIME SFX] Recording {n}...", flush=True)
                    raw = await record_lyria_stream(client, p, b, max(4.2, sl + 3.0), 0.55, 0.80)
                    final_pcm = extract_crisp_sfx(raw, sl, fd)
                    write_wav(out, final_pcm)
                    sec = len(final_pcm) / BYTES_PER_SEC
                    print(f"  [SAVED] {out.name} ({len(final_pcm)/1024:.0f} KB, {sec:.2f}s stereo 48kHz, took {time.time()-t0:.1f}s)", flush=True)

            tasks.append(run_sfx())

    if tasks:
        await asyncio.gather(*tasks)
    print("Flow Music / Lyria RealTime generation complete (ZERO MIDI)!", flush=True)


def check_status() -> None:
    print("=== FLOW MUSIC / LYRIA AUDIO ASSET STATUS (ZERO MIDI) ===")
    for folder, table, label in [(MUSIC_DIR, BGM_TRACKS, "BGM"), (SFX_DIR, SFX_TRACKS, "SFX")]:
        present = 0
        for name in table:
            found = next((folder / f"{name}{ext}" for ext in (".wav", ".mp3", ".ogg") if (folder / f"{name}{ext}").exists()), None)
            mark = f"OK ({found.name}, {found.stat().st_size // 1024} KB)" if found else "MISSING"
            if found:
                present += 1
            print(f"  [{label}] {name:24s} -> {mark}")
        print(f"  --> {label} Ready: {present}/{len(table)}\n")


def import_downloaded_tracks(src_dir: Path) -> None:
    if not src_dir.exists():
        print(f"[ERROR] Import directory not found: {src_dir}")
        sys.exit(1)
    MUSIC_DIR.mkdir(parents=True, exist_ok=True)
    SFX_DIR.mkdir(parents=True, exist_ok=True)
    copied = 0
    for f in src_dir.iterdir():
        if f.suffix.lower() not in (".mp3", ".wav", ".ogg"):
            continue
        if f.stem in BGM_TRACKS:
            shutil.copy2(f, MUSIC_DIR / f.name)
            copied += 1
        elif f.stem in SFX_TRACKS:
            shutil.copy2(f, SFX_DIR / f.name)
            copied += 1
    print(f"Imported {copied} Flow Music file(s).")


def main() -> None:
    parser = argparse.ArgumentParser(description="Generate non-MIDI Flow Music (Lyria RealTime) BGM & SFX for Clash of Powers 3v3.")
    parser.add_argument("--check", action="store_true")
    parser.add_argument("--bgm-only", action="store_true")
    parser.add_argument("--sfx-only", action="store_true")
    parser.add_argument("--force", action="store_true")
    parser.add_argument("--only", nargs="+", default=None)
    parser.add_argument("--concurrency", type=int, default=3)
    parser.add_argument("--api-key", default=None)
    parser.add_argument("--import-dir", type=Path)
    args = parser.parse_args()

    if args.check:
        check_status()
        return
    if args.import_dir:
        import_downloaded_tracks(args.import_dir)
        return

    api_key = args.api_key or os.environ.get("GEMINI_API_KEY") or os.environ.get("GOOGLE_API_KEY")
    if not api_key:
        print("[BLOCKED] Set GEMINI_API_KEY or pass --api-key.")
        sys.exit(2)

    asyncio.run(generate_async(api_key, args.bgm_only, args.sfx_only, args.force, args.only, args.concurrency))


if __name__ == "__main__":
    main()
