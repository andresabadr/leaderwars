import math
import os
import struct
import wave
import numpy as np
from PIL import Image

ARTIFACT_DIR = r"C:\Users\dante\.gemini\antigravity\brain\916c6aff-3b76-425d-ae25-6c126dd17cb5"
REPO_ROOT = r"D:\REPOS\SF"
UNITY_ART = os.path.join(REPO_ROOT, "UnityProject", "Assets", "_Project", "Art")
UNITY_AUDIO = os.path.join(REPO_ROOT, "UnityProject", "Assets", "_Project", "Audio")

POSE_NAMES = [
    "0_Idle",
    "1_AttackLight",
    "2_AttackHeavy",
    "3_Launcher",
    "4_Special",
    "5_Guard",
    "6_Hitstun",
    "7_Victory",
]


def ensure_dirs():
    for rel in [
        os.path.join(UNITY_ART, "Portraits"),
        os.path.join(UNITY_ART, "Sprites", "TheDon"),
        os.path.join(UNITY_ART, "Sprites", "TheTsar"),
        os.path.join(UNITY_ART, "Stages"),
        os.path.join(UNITY_ART, "UI"),
        os.path.join(UNITY_AUDIO, "Music"),
        os.path.join(UNITY_AUDIO, "SFX"),
        os.path.join(REPO_ROOT, "ArtSource", "Characters", "TheDon", "Exports"),
        os.path.join(REPO_ROOT, "ArtSource", "Characters", "TheTsar", "Exports"),
        os.path.join(REPO_ROOT, "ArtSource", "Stages", "GlobalSummit"),
    ]:
        os.makedirs(rel, exist_ok=True)


def chroma_key_green(img_rgb: Image.Image) -> Image.Image:
    """Removes pure #00FF00 green backdrop with smooth edge alpha + green spill suppression."""
    arr = np.array(img_rgb.convert("RGBA"), dtype=np.float32)
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]

    # Measure how strongly green dominates red and blue
    max_rb = np.maximum(r, b)
    green_excess = g - max_rb

    # Full transparency where bright green dominates strongly; soft ramp on antialiased edges
    alpha = np.clip(1.0 - (green_excess - 28.0) / 55.0, 0.0, 1.0)
    # Also nuke near-pure green pixels aggressively
    pure_green = (g > 150.0) & (r < 110.0) & (b < 110.0)
    alpha[pure_green] = 0.0

    # Green despill on remaining edge pixels so zero green halo appears
    spill_mask = green_excess > 10.0
    arr[:, :, 1] = np.where(spill_mask, np.minimum(g, max_rb + 10.0), g)
    arr[:, :, 3] = np.clip(alpha * 255.0, 0.0, 255.0)

    return Image.fromarray(arr.astype(np.uint8), mode="RGBA")


def slice_and_normalize_sheet(raw_path: str, char_name: str):
    img = Image.open(raw_path).convert("RGB")
    w, h = img.size
    cell_w = w // 4
    cell_h = h // 2

    out_dir = os.path.join(UNITY_ART, "Sprites", char_name)
    export_dir = os.path.join(REPO_ROOT, "ArtSource", "Characters", char_name, "Exports")
    cell_size = 640
    target_h = 500
    foot_y = 595

    sheet_out = Image.new("RGBA", (cell_size * 4, cell_size * 2), (0, 0, 0, 0))

    for idx, pose_name in enumerate(POSE_NAMES):
        col = idx % 4
        row = idx // 4
        crop = img.crop((col * cell_w, row * cell_h, (col + 1) * cell_w, (row + 1) * cell_h))
        rgba = chroma_key_green(crop)

        # Find tight bounding box of non-transparent pixels (alpha > 20)
        alpha_ch = np.array(rgba.split()[3])
        ys, xs = np.where(alpha_ch > 24)
        if len(xs) > 0 and len(ys) > 0:
            bbox = (int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1)
            tight = rgba.crop(bbox)
        else:
            tight = rgba

        tw, th = tight.size
        scale = min(target_h / max(1, th), (cell_size - 40) / max(1, tw))
        nw = max(1, int(round(tw * scale)))
        nh = max(1, int(round(th * scale)))
        resized = tight.resize((nw, nh), Image.Resampling.LANCZOS)

        canvas = Image.new("RGBA", (cell_size, cell_size), (0, 0, 0, 0))
        px = (cell_size - nw) // 2
        py = max(10, foot_y - nh)
        canvas.alpha_composite(resized, (px, py))

        out_file = os.path.join(out_dir, f"{char_name}_{pose_name}.png")
        canvas.save(out_file, "PNG")
        sheet_out.alpha_composite(canvas, (col * cell_size, row * cell_size))

    sheet_out.save(os.path.join(export_dir, f"{char_name}_Sheet_Alpha.png"), "PNG")
    print(f"Processed 8 normalized HD-2D sprites for {char_name}")


def copy_static_art():
    mapping = [
        ("thedon_portrait_1797025207117.jpg", os.path.join(UNITY_ART, "Portraits", "TheDon_Portrait.png")),
        ("thetsar_portrait_1797025220537.jpg", os.path.join(UNITY_ART, "Portraits", "TheTsar_Portrait.png")),
        ("stage_globalsummit_bg_1797025217045.jpg", os.path.join(UNITY_ART, "Stages", "Stage_GlobalSummit_BG.png")),
        ("title_keyart_1797025225988.jpg", os.path.join(UNITY_ART, "UI", "Title_KeyArt.png")),
        ("thedon_portrait_1797025207117.jpg", os.path.join(REPO_ROOT, "ArtSource", "Characters", "TheDon", "TheDon_Portrait.png")),
        ("thetsar_portrait_1797025220537.jpg", os.path.join(REPO_ROOT, "ArtSource", "Characters", "TheTsar", "TheTsar_Portrait.png")),
        ("stage_globalsummit_bg_1797025217045.jpg", os.path.join(REPO_ROOT, "ArtSource", "Stages", "GlobalSummit", "Stage_GlobalSummit_BG.png")),
        ("title_keyart_1797025225988.jpg", os.path.join(REPO_ROOT, "ArtSource", "Stages", "GlobalSummit", "Title_KeyArt.png")),
    ]
    for src_name, dst in mapping:
        img = Image.open(os.path.join(ARTIFACT_DIR, src_name)).convert("RGB")
        img.save(dst, "PNG")
    print("Converted and copied static portraits, stage, and title key art.")


def write_wav(path: str, samples: np.ndarray, sr: int = 22050):
    clipped = np.clip(samples, -0.95, 0.95)
    pcm = (clipped * 32767.0).astype(np.int16)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        wf.writeframes(pcm.tobytes())


def synth_music_loop(path: str, bpm: float, bass_notes, lead_notes, bars: int = 4, sr: int = 22050):
    beat_dur = 60.0 / bpm
    step_dur = beat_dur / 2.0  # 8th notes
    total_steps = bars * 8
    total_samples = int(total_steps * step_dur * sr)
    t = np.arange(total_samples, dtype=np.float32) / sr
    out = np.zeros(total_samples, dtype=np.float32)

    def midi_to_hz(m):
        return 440.0 * (2.0 ** ((m - 69) / 12.0))

    for step in range(total_steps):
        s0 = int(step * step_dur * sr)
        s1 = min(total_samples, int((step + 1) * step_dur * sr))
        lt = np.arange(s1 - s0, dtype=np.float32) / sr
        env = np.exp(-lt * 6.5)

        # Arcade FM-style bass
        bn = bass_notes[step % len(bass_notes)]
        if bn > 0:
            bf = midi_to_hz(bn)
            bass = np.sign(np.sin(2 * np.pi * bf * lt)) * 0.22 + np.sin(2 * np.pi * bf * lt) * 0.25
            out[s0:s1] += bass * np.exp(-lt * 4.5)

        # Synth lead melody
        ln = lead_notes[step % len(lead_notes)]
        if ln > 0:
            lf = midi_to_hz(ln)
            lead = (np.sin(2 * np.pi * lf * lt) + 0.45 * np.sin(4 * np.pi * lf * lt) + 0.25 * np.sign(np.sin(2 * np.pi * lf * lt))) * 0.16
            out[s0:s1] += lead * env

        # Punchy arcade drums (kick on even beats, snare on 2/6, hihat every 8th)
        if step % 4 == 0:
            kick = np.sin(2 * np.pi * (140.0 * np.exp(-lt * 22.0) + 42.0) * lt) * np.exp(-lt * 14.0) * 0.42
            out[s0:s1] += kick
        if step % 4 == 2:
            rng = np.random.default_rng(step + 13)
            snare = rng.uniform(-1.0, 1.0, len(lt)).astype(np.float32) * np.exp(-lt * 18.0) * 0.22
            out[s0:s1] += snare
        rng_h = np.random.default_rng(step + 99)
        hihat = rng_h.uniform(-1.0, 1.0, len(lt)).astype(np.float32) * np.exp(-lt * 48.0) * 0.08
        out[s0:s1] += hihat

    write_wav(path, out, sr)


def generate_all_audio():
    sr = 22050
    # 4 distinct arcade BGM loops
    synth_music_loop(
        os.path.join(UNITY_AUDIO, "Music", "BGM_Title.wav"),
        132, [40, 40, 43, 45, 40, 40, 47, 45], [64, 67, 71, 72, 71, 67, 64, 0], bars=4, sr=sr
    )
    synth_music_loop(
        os.path.join(UNITY_AUDIO, "Music", "BGM_CharSelect.wav"),
        126, [45, 45, 48, 50, 52, 50, 48, 43], [69, 0, 72, 74, 76, 74, 72, 71], bars=4, sr=sr
    )
    synth_music_loop(
        os.path.join(UNITY_AUDIO, "Music", "BGM_Stage_GlobalSummit.wav"),
        150, [38, 38, 41, 43, 45, 43, 41, 36], [62, 65, 69, 72, 74, 72, 69, 67, 65, 69, 72, 77, 76, 74, 72, 69], bars=4, sr=sr
    )
    synth_music_loop(
        os.path.join(UNITY_AUDIO, "Music", "BGM_Victory.wav"),
        136, [48, 52, 55, 60, 55, 52, 48, 55], [72, 76, 79, 84, 79, 76, 79, 84], bars=2, sr=sr
    )

    # Arcade fighting SFX
    def make_sfx(name, dur, fn):
        t = np.arange(int(dur * sr), dtype=np.float32) / sr
        write_wav(os.path.join(UNITY_AUDIO, "SFX", name), fn(t), sr)

    rng = np.random.default_rng(42)
    make_sfx("SFX_HitLight.wav", 0.14, lambda t: (np.sin(2 * np.pi * 240 * np.exp(-t * 16) * t) + 0.6 * rng.uniform(-1, 1, len(t))) * np.exp(-t * 28) * 0.7)
    make_sfx("SFX_HitHeavy.wav", 0.28, lambda t: (np.sin(2 * np.pi * 130 * np.exp(-t * 10) * t) + 0.8 * rng.uniform(-1, 1, len(t))) * np.exp(-t * 14) * 0.9)
    make_sfx("SFX_Block.wav", 0.14, lambda t: (np.sin(2 * np.pi * 520 * t) + 0.4 * np.sin(2 * np.pi * 880 * t)) * np.exp(-t * 32) * 0.65)
    make_sfx("SFX_GuardCrush.wav", 0.42, lambda t: (np.sign(np.sin(2 * np.pi * (420 * np.exp(-t * 4)) * t)) + 0.7 * rng.uniform(-1, 1, len(t))) * np.exp(-t * 7) * 0.85)
    make_sfx("SFX_Launcher.wav", 0.26, lambda t: np.sin(2 * np.pi * (220 + 950 * t) * t) * np.exp(-t * 10) * 0.75)
    make_sfx("SFX_SuperFlash.wav", 0.55, lambda t: (np.sin(2 * np.pi * (660 + 660 * np.sin(2 * np.pi * 14 * t)) * t) + 0.5 * np.sin(2 * np.pi * 1320 * t)) * np.exp(-t * 4.5) * 0.8)
    make_sfx("SFX_Tag.wav", 0.22, lambda t: (np.sin(2 * np.pi * (440 + 880 * t) * t) * np.exp(-t * 14)) * 0.7)
    make_sfx("SFX_KO.wav", 0.75, lambda t: (np.sin(2 * np.pi * (160 * np.exp(-t * 3.5)) * t) + 0.9 * rng.uniform(-1, 1, len(t))) * np.exp(-t * 4.2) * 0.95)
    make_sfx("SFX_UIMove.wav", 0.07, lambda t: np.sin(2 * np.pi * 740 * t) * np.exp(-t * 45) * 0.5)
    make_sfx("SFX_UIConfirm.wav", 0.16, lambda t: (np.sin(2 * np.pi * 880 * t) + np.sin(2 * np.pi * 1320 * t)) * np.exp(-t * 18) * 0.55)
    print("Generated 4 arcade music loops and 10 combat/UI SFX WAVs.")


if __name__ == "__main__":
    ensure_dirs()
    copy_static_art()
    slice_and_normalize_sheet(os.path.join(ARTIFACT_DIR, "thedon_spritesheet_raw_1797025243802.jpg"), "TheDon")
    slice_and_normalize_sheet(os.path.join(ARTIFACT_DIR, "thetsar_spritesheet_raw_1797025257433.jpg"), "TheTsar")
    generate_all_audio()
    print("ALL ART AND AUDIO ASSETS READY.")
