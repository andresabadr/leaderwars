import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

REPO_ROOT = r"D:\REPOS\SF"
UPGRADED_SRC = os.path.join(REPO_ROOT, "ArtSource", "Upgraded_HD2D")
UNITY_HD2D = os.path.join(REPO_ROOT, "UnityProject", "Assets", "_Project", "Art", "HD2D_Upgraded")


def save_layer(img: Image.Image, stage_sub: str, filename: str):
    for base in [UPGRADED_SRC, UNITY_HD2D]:
        d = os.path.join(base, "Stages", "Layers", stage_sub)
        os.makedirs(d, exist_ok=True)
        img.save(os.path.join(d, filename), "PNG")


def decompose_stage_parallax(stage_img_path: str, stage_sub: str, cyber_night: bool):
    """
    Splits a high-detail 2D stage illustration into 6 true depth-separated RGBA Parallax Layers
    with smooth alpha feathering + painted animated overlay elements (clouds, flags, scanlines, bokeh):
      Layer0_SkyFar      (Z=9.0, parallax 0.08) — Deep sky / exterior towers + drifting clouds
      Layer1_HallMid     (Z=5.8, parallax 0.24) — Grand summit architecture, marble pillars, screens
      Layer2_FlagsTop    (Z=4.7, parallax 0.32) — Overhead international flags strip (sways gently!)
      Layer3_PressCrowd  (Z=3.2, parallax 0.48) — Midground cheering press silhouettes & velvet rope (bobs!)
      Layer4_StageFloor  (Z=1.4, parallax 0.80) — Polished reflective hardwood & red carpet foreground
      Layer5_ForeBokeh   (Z=-1.2, parallax 1.22) — Near-camera dark press lenses / ambient bokeh framing
    """
    src = Image.open(stage_img_path).convert("RGB")
    w, h = src.size
    arr = np.array(src, dtype=np.uint8)
    yy = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]

    # Helper to create smooth vertical band mask
    def band_alpha(y0, y1, f_top=0.05, f_bot=0.05):
        top = np.clip((yy - (y0 - f_top)) / max(0.001, f_top), 0.0, 1.0)
        bot = np.clip(((y1 + f_bot) - yy) / max(0.001, f_bot), 0.0, 1.0)
        return np.broadcast_to(top * bot, (h, w))

    # --- LAYER 0: Far Exterior Skyline + Atmospheric Gradient + Drifting Volumetric Clouds ---
    sky = Image.new("RGBA", (w, h), (0, 0, 0, 255))
    d0 = ImageDraw.Draw(sky)
    top_col = (8, 16, 42) if cyber_night else (24, 34, 68)
    bot_col = (24, 58, 96) if cyber_night else (92, 68, 52)
    for row in range(h):
        t = row / max(1, h - 1)
        c = tuple(int(top_col[i] * (1 - t) + bot_col[i] * t) for i in range(3)) + (255,)
        d0.line([(0, row), (w, row)], fill=c)
    # Paint subtle city skyline silhouettes & glowing window dots across upper background
    rng = np.random.default_rng(42 if not cyber_night else 99)
    for bx in range(0, w, 68):
        bw = int(rng.integers(44, 78))
        bh = int(rng.integers(int(h * 0.28), int(h * 0.56)))
        bcol = (10, 22, 48, 235) if cyber_night else (28, 34, 58, 220)
        d0.rectangle([bx, h - bh - int(h * 0.25), bx + bw, h], fill=bcol)
        win_col = (70, 225, 255, 190) if cyber_night else (255, 220, 140, 180)
        for wy in range(h - bh - int(h * 0.23), h - int(h * 0.28), 16):
            for wx in range(bx + 8, bx + bw - 8, 14):
                if rng.random() > 0.45:
                    d0.rectangle([wx, wy, wx + 6, wy + 8], fill=win_col)
    # Soft drifting clouds layer (seamless horizontal tiling image!)
    clouds = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    dc = ImageDraw.Draw(clouds)
    ccol = (50, 145, 210, 48) if cyber_night else (255, 225, 195, 44)
    for cx, cy, rx, ry in [(180, 140, 240, 55), (620, 110, 300, 65), (1080, 165, 260, 52), (1460, 120, 280, 62)]:
        sx, sy = int(cx * w / 1600), int(cy * h / 900)
        srx, sry = int(rx * w / 1600), int(ry * h / 900)
        dc.ellipse([sx - srx, sy - sry, sx + srx, sy + sry], fill=ccol)
    clouds = clouds.filter(ImageFilter.GaussianBlur(radius=22))
    save_layer(sky, stage_sub, "Layer0_SkyFar.png")
    save_layer(clouds, stage_sub, "Layer0b_DriftingClouds.png")

    # --- LAYER 1: Grand Hall Architecture, Columns & Giant Jumbotrons (0.0 .. 0.72) ---
    # Slightly lift brightness and keep transparent below floor line so foreground floor slides independently!
    a1 = band_alpha(0.0, 0.76, f_top=0.001, f_bot=0.06)
    l1 = np.dstack([arr, (a1 * 255.0).astype(np.uint8)])
    save_layer(Image.fromarray(l1, mode="RGBA"), stage_sub, "Layer1_HallAndScreens.png")

    # --- LAYER 2: Overhead International Flags Banner Strip (top 0.0 .. 0.30, sways subtly!) ---
    a2 = band_alpha(0.0, 0.28, f_top=0.001, f_bot=0.07)
    # Boost saturation slightly on the overhead flags so they pop cleanly against the hall
    arr_flags = np.array(ImageEnhance.Color(src).enhance(1.18), dtype=np.uint8)
    l2 = np.dstack([arr_flags, (a2 * 255.0).astype(np.uint8)])
    save_layer(Image.fromarray(l2, mode="RGBA"), stage_sub, "Layer2_FlagsTop.png")

    # --- LAYER 3: Midground Press Crowd Silhouettes & Velvet Rope Band (0.44 .. 0.78) ---
    # Extract the crowd & rope strip with soft vertical feathering + slight contrast boost for parallax bobbing!
    a3 = band_alpha(0.45, 0.76, f_top=0.07, f_bot=0.04)
    # Emphasize darker silhouette pixels in the crowd band so background walls show behind!
    lum = (0.299 * arr[:, :, 0] + 0.587 * arr[:, :, 1] + 0.114 * arr[:, :, 2]) / 255.0
    crowd_density = np.clip((0.72 - lum) / 0.42, 0.18, 1.0)
    # Keep stanchions/velvet ropes opaque near bottom of band (0.64..0.76)
    rope_solid = np.clip((yy - 0.62) / 0.08, 0.0, 1.0)
    a3_final = a3 * np.maximum(crowd_density, rope_solid)
    l3 = np.dstack([arr, np.clip(a3_final * 255.0, 0, 255).astype(np.uint8)])
    save_layer(Image.fromarray(l3, mode="RGBA"), stage_sub, "Layer3_PressCrowd.png")

    # --- LAYER 4: Foreground Combat Runway Floor & Red Carpet (0.73 .. 1.00) ---
    a4 = band_alpha(0.74, 1.00, f_top=0.035, f_bot=0.001)
    arr_floor = np.array(ImageEnhance.Contrast(src).enhance(1.08), dtype=np.uint8)
    l4 = np.dstack([arr_floor, (a4 * 255.0).astype(np.uint8)])
    save_layer(Image.fromarray(l4, mode="RGBA"), stage_sub, "Layer4_StageFloor.png")

    # --- LAYER 5: Near-Camera Blurred Foreground Framing Silhouettes & Lens Bokeh ---
    fg = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    dfg = ImageDraw.Draw(fg)
    sil_col = (6, 10, 20, 185)
    # Far-left and far-right foreground TV camera / boom mic silhouette silhouettes at extreme corners
    dfg.polygon([(0, h), (0, int(h * 0.76)), (int(w * 0.07), int(h * 0.80)), (int(w * 0.13), h)], fill=sil_col)
    dfg.ellipse([int(w * 0.04), int(h * 0.74), int(w * 0.11), int(h * 0.86)], fill=sil_col)
    dfg.polygon([(w, h), (w, int(h * 0.75)), (int(w * 0.92), int(h * 0.80)), (int(w * 0.86), h)], fill=sil_col)
    dfg.ellipse([int(w * 0.89), int(h * 0.73), int(w * 0.96), int(h * 0.85)], fill=sil_col)
    # Subtle soft bokeh orbs along very bottom edge
    b_col = (65, 220, 255, 55) if cyber_night else (255, 210, 95, 55)
    for bx, by, br in [(0.08, 0.93, 28), (0.16, 0.96, 18), (0.84, 0.95, 22), (0.93, 0.92, 32)]:
        cx, cy = int(w * bx), int(h * by)
        dfg.ellipse([cx - br, cy - br, cx + br, cy + br], fill=b_col)
    fg = fg.filter(ImageFilter.GaussianBlur(radius=9))
    save_layer(fg, stage_sub, "Layer5_ForeBokeh.png")

    print(f"[{stage_sub}] Generated 6 depth-separated animated RGBA parallax layers!")


def main():
    summit_path = os.path.join(UPGRADED_SRC, "Stages", "Stage_GlobalSummit_HD.png")
    night_path = os.path.join(UPGRADED_SRC, "Stages", "Stage_CyberNight_HD.png")
    decompose_stage_parallax(summit_path, "GlobalSummit", cyber_night=False)
    decompose_stage_parallax(night_path, "CyberNight", cyber_night=True)
    print("ALL MULTI-LAYER PARALLAX STAGES GENERATED SUCCESSFULLY!")


if __name__ == "__main__":
    main()
