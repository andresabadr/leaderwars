import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

ARTIFACT_DIR = r"C:\Users\dante\.gemini\antigravity\brain\916c6aff-3b76-425d-ae25-6c126dd17cb5"
REPO_ROOT = r"D:\REPOS\SF"
ARTSOURCE = os.path.join(REPO_ROOT, "ArtSource")
UPGRADED_SRC = os.path.join(ARTSOURCE, "Upgraded_HD2D")
UNITY_HD2D = os.path.join(REPO_ROOT, "UnityProject", "Assets", "_Project", "Art", "HD2D_Upgraded")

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
    for base in [UPGRADED_SRC, UNITY_HD2D]:
        for sub in ["Sprites/TheMogul", "Sprites/TheBear", "Portraits", "Stages", "UI"]:
            os.makedirs(os.path.join(base, sub), exist_ok=True)


def chroma_key_clean(img_rgb: Image.Image) -> Image.Image:
    """High-precision green-screen extraction + aggressive green despill + crisp alpha edge."""
    arr = np.array(img_rgb.convert("RGBA"), dtype=np.float32)
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    max_rb = np.maximum(r, b)
    green_excess = g - max_rb

    alpha = np.clip(1.0 - (green_excess - 24.0) / 48.0, 0.0, 1.0)
    pure_green = (g > 140.0) & (r < 115.0) & (b < 115.0)
    alpha[pure_green] = 0.0
    # Crisp comic cut (eliminates faint wispy green haze)
    alpha = np.where(alpha < 0.18, 0.0, np.clip((alpha - 0.18) / 0.82, 0.0, 1.0))

    # Full green despill on remaining pixels
    spill = green_excess > 6.0
    arr[:, :, 1] = np.where(spill, np.minimum(g, max_rb + 4.0), g)
    arr[:, :, 3] = np.clip(alpha * 255.0, 0.0, 255.0)
    return Image.fromarray(arr.astype(np.uint8), mode="RGBA")


def add_comic_ink_outline(rgba: Image.Image, outline_px: int = 3, color=(12, 14, 24, 255)) -> Image.Image:
    """Adds a crisp Street Fighter Alpha / Guilty Gear dark comic-ink silhouette contour + vibrance pop."""
    # Boost color & contrast slightly for comic-book pop
    rgb = rgba.convert("RGB")
    rgb = ImageEnhance.Color(rgb).enhance(1.16)
    rgb = ImageEnhance.Contrast(rgb).enhance(1.10)
    rgb = ImageEnhance.Sharpness(rgb).enhance(1.25)
    a = rgba.split()[3]
    enhanced = Image.merge("RGBA", (*rgb.split(), a))

    # Dilate alpha mask for clean dark ink outline
    dilated = a.filter(ImageFilter.MaxFilter(outline_px * 2 + 1))
    outline_layer = Image.new("RGBA", rgba.size, (0, 0, 0, 0))
    solid_ink = Image.new("RGBA", rgba.size, color)
    outline_layer.paste(solid_ink, (0, 0), dilated)
    outline_layer.alpha_composite(enhanced)
    return outline_layer


def smart_slice_4x2(raw_path: str):
    """Slices a 4x2 sprite sheet using alpha-density valleys instead of rigid w//4 so limbs/fingers NEVER clip."""
    raw = Image.open(raw_path).convert("RGB")
    full_rgba = chroma_key_clean(raw)
    alpha = np.array(full_rgba.split()[3]) > 30
    h, w = alpha.shape

    # Find horizontal split between row 0 and row 1 near middle (40%..60%)
    row_density = alpha.sum(axis=1)
    mid_y = int(h * 0.40) + int(np.argmin(row_density[int(h * 0.40):int(h * 0.60)]))
    row_bounds = [(0, mid_y), (mid_y, h)]

    crops = []
    for r0, r1 in row_bounds:
        col_density = alpha[r0:r1, :].sum(axis=0)
        cuts = [0]
        for k in range(1, 4):
            center = int(w * (k / 4.0))
            win0 = max(10, center - int(w * 0.06))
            win1 = min(w - 10, center + int(w * 0.06))
            best_x = win0 + int(np.argmin(col_density[win0:win1]))
            cuts.append(best_x)
        cuts.append(w)
        for c in range(4):
            crops.append(full_rgba.crop((cuts[c], r0, cuts[c + 1], r1)))
    return crops


def normalize_sprite_cell(rgba: Image.Image, cell_size=640, target_h=500, foot_y=600) -> Image.Image:
    alpha_ch = np.array(rgba.split()[3])
    ys, xs = np.where(alpha_ch > 24)
    if len(xs) > 0 and len(ys) > 0:
        tight = rgba.crop((int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1))
    else:
        tight = rgba

    tw, th = tight.size
    scale = min(target_h / max(1, th), (cell_size - 56) / max(1, tw))
    nw = max(1, int(round(tw * scale)))
    nh = max(1, int(round(th * scale)))
    resized = tight.resize((nw, nh), Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (cell_size, cell_size), (0, 0, 0, 0))
    px = (cell_size - nw) // 2
    py = max(16, foot_y - nh)
    canvas.alpha_composite(resized, (px, py))
    return add_comic_ink_outline(canvas, outline_px=3)


def synthesize_smear_frame(strike_img: Image.Image, arc_rgb=(255, 200, 45), vertical_arc=False) -> Image.Image:
    """
    Applies Dan Root's 2D fighting game 'Smear Frame' principle:
    Combines an offset motion-ghost trail + bold painted comic-book impact arc directly on the active strike frame!
    """
    w, h = strike_img.size
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))

    # Motion-stretched trailing ghost behind the strike
    ghost = strike_img.copy()
    g_arr = np.array(ghost, dtype=np.float32)
    g_arr[:, :, 0] = np.clip(g_arr[:, :, 0] * 0.4 + arc_rgb[0] * 0.6, 0, 255)
    g_arr[:, :, 1] = np.clip(g_arr[:, :, 1] * 0.4 + arc_rgb[1] * 0.6, 0, 255)
    g_arr[:, :, 2] = np.clip(g_arr[:, :, 2] * 0.4 + arc_rgb[2] * 0.6, 0, 255)
    g_arr[:, :, 3] = g_arr[:, :, 3] * 0.45
    ghost_img = Image.fromarray(g_arr.astype(np.uint8), mode="RGBA")
    dx, dy = (-26, 18) if vertical_arc else (-38, 0)
    out.alpha_composite(ghost_img, (dx, dy))
    out.alpha_composite(strike_img, (8 if not vertical_arc else 0, -10 if vertical_arc else 0))

    # Bold painted comic slash / motion smear arc
    arc_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(arc_layer)
    if vertical_arc:
        # Rising uppercut crescent smear
        d.arc([240, 60, 580, 480], start=250, end=40, fill=(arc_rgb[0], arc_rgb[1], arc_rgb[2], 235), width=28)
        d.arc([260, 80, 560, 460], start=260, end=30, fill=(255, 255, 245, 240), width=10)
    else:
        # Horizontal punch/kick comic speed-swipe smear (anchored at extended limb, never covering face/chest)
        pts_outer = [(360, 215), (622, 248), (632, 286), (575, 342), (370, 315), (435, 275)]
        pts_inner = [(410, 246), (608, 266), (614, 285), (566, 312), (415, 294), (465, 272)]
        d.polygon(pts_outer, fill=(arc_rgb[0], arc_rgb[1], arc_rgb[2], 215))
        d.polygon(pts_inner, fill=(255, 255, 245, 235))
        # Dynamic speed lines shooting off the strike tip
        d.line([(395, 205), (618, 224)], fill=(255, 255, 245, 210), width=5)
        d.line([(405, 338), (595, 355)], fill=(arc_rgb[0], arc_rgb[1], arc_rgb[2], 210), width=5)
    out.alpha_composite(arc_layer)
    return out


def synthesize_breath_frame(idle_img: Image.Image, scale_x: float, scale_y: float, foot_y=600) -> Image.Image:
    """Generates subtle stepped 2D idle breathing/squash-stretch frames anchored strictly at the feet."""
    w, h = idle_img.size
    nw = max(1, int(round(w * scale_x)))
    nh = max(1, int(round(h * scale_y)))
    scaled = idle_img.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = (w - nw) // 2
    py = int(round(foot_y - foot_y * scale_y))
    canvas.alpha_composite(scaled, (px, py))
    return canvas


def process_fighter(raw_filename: str, folder_name: str, smear_rgb):
    raw_path = os.path.join(ARTIFACT_DIR, raw_filename)
    crops = smart_slice_4x2(raw_path)
    norm_poses = [normalize_sprite_cell(c) for c in crops]

    def save_both(rel_name, pil_img):
        pil_img.save(os.path.join(UPGRADED_SRC, "Sprites", folder_name, rel_name), "PNG")
        pil_img.save(os.path.join(UNITY_HD2D, "Sprites", folder_name, rel_name), "PNG")

    # Save all 8 upgraded crisp ink-outlined base poses + contact sheet
    sheet = Image.new("RGBA", (640 * 4, 640 * 2), (0, 0, 0, 0))
    for i, (pose_name, img) in enumerate(zip(POSE_NAMES, norm_poses)):
        save_both(f"{folder_name}_{pose_name}.png", img)
        sheet.alpha_composite(img, ((i % 4) * 640, (i // 4) * 640))
    sheet.save(os.path.join(UPGRADED_SRC, "Sprites", folder_name, f"{folder_name}_UpgradedSheet.png"), "PNG")

    # Dan Root 2D Fighter Animation Sub-Frames:
    # 1) Stepped 4-frame Idle Breathing cycle (Idle_0..3)
    save_both(f"{folder_name}_Idle_B1.png", synthesize_breath_frame(norm_poses[0], 1.025, 0.965))
    save_both(f"{folder_name}_Idle_B2.png", synthesize_breath_frame(norm_poses[0], 0.985, 1.025))
    # 2) Anticipation Wind-up + Exaggerated Comic Smear Frames for Light, Heavy, Launcher, Special!
    save_both(f"{folder_name}_Anticipation.png", synthesize_breath_frame(norm_poses[0], 1.07, 0.90))
    save_both(f"{folder_name}_Smear_Light.png", synthesize_smear_frame(norm_poses[1], smear_rgb, vertical_arc=False))
    save_both(f"{folder_name}_Smear_Heavy.png", synthesize_smear_frame(norm_poses[2], smear_rgb, vertical_arc=False))
    save_both(f"{folder_name}_Smear_Launcher.png", synthesize_smear_frame(norm_poses[3], smear_rgb, vertical_arc=True))
    save_both(f"{folder_name}_Smear_Special.png", synthesize_smear_frame(norm_poses[4], smear_rgb, vertical_arc=False))
    # 3) Crouch squash pose from Guard
    save_both(f"{folder_name}_Crouch.png", synthesize_breath_frame(norm_poses[5], 1.08, 0.76))
    print(f"Upgraded {folder_name}: 8 crisp ink-outlined poses + 8 Dan Root smear/breath/anticipation frames!")


def upgrade_stages_and_portraits():
    # 1. Upgrade Global Summit Stage -> Crisp HDR-boosted Main + Cyber-Night Orbital Variant
    stage_src = Image.open(os.path.join(ARTSOURCE, "Stages", "GlobalSummit", "Stage_GlobalSummit_BG.png")).convert("RGB")
    stage_day = ImageEnhance.Contrast(ImageEnhance.Color(stage_src).enhance(1.14)).enhance(1.08)

    # Create Cyber-Night / Orbital Summit variant (deep neon indigo/cyan grading!)
    arr = np.array(stage_src, dtype=np.float32)
    arr[:, :, 0] *= 0.52
    arr[:, :, 1] *= 0.88
    arr[:, :, 2] = np.clip(arr[:, :, 2] * 1.32 + 18.0, 0, 255)
    stage_night = Image.fromarray(arr.astype(np.uint8), mode="RGB")
    stage_night = ImageEnhance.Contrast(stage_night).enhance(1.22)

    for base in [UPGRADED_SRC, UNITY_HD2D]:
        stage_day.save(os.path.join(base, "Stages", "Stage_GlobalSummit_HD.png"), "PNG")
        stage_night.save(os.path.join(base, "Stages", "Stage_CyberNight_HD.png"), "PNG")

    # 2. Upgrade Portraits for all 6 roster slots (crisp enhanced The Mogul & The Bear + 4 stylized color-graded archetype variants)
    don_p = Image.open(os.path.join(ARTSOURCE, "Characters", "TheDon", "TheDon_Portrait.png")).convert("RGB")
    tsar_p = Image.open(os.path.join(ARTSOURCE, "Characters", "TheTsar", "TheTsar_Portrait.png")).convert("RGB")

    def color_grade_portrait(img, mul_rgb, contrast=1.12, sat=1.18):
        a = np.array(img, dtype=np.float32)
        a[:, :, 0] = np.clip(a[:, :, 0] * mul_rgb[0], 0, 255)
        a[:, :, 1] = np.clip(a[:, :, 1] * mul_rgb[1], 0, 255)
        a[:, :, 2] = np.clip(a[:, :, 2] * mul_rgb[2], 0, 255)
        out = Image.fromarray(a.astype(np.uint8), mode="RGB")
        return ImageEnhance.Contrast(ImageEnhance.Color(out).enhance(sat)).enhance(contrast)

    portraits = [
        ("Portrait_00_TheMogul.png", color_grade_portrait(don_p, (1.04, 1.02, 0.98), 1.12, 1.16)),
        ("Portrait_01_TheBear.png", color_grade_portrait(tsar_p, (0.98, 1.02, 1.06), 1.12, 1.16)),
        ("Portrait_02_RocketTycoon.png", color_grade_portrait(don_p, (0.72, 1.06, 1.28), 1.18, 1.20)),
        ("Portrait_03_PopEmpress.png", color_grade_portrait(tsar_p, (1.28, 0.78, 1.24), 1.18, 1.32)),
        ("Portrait_04_CrownSovereign.png", color_grade_portrait(don_p, (1.22, 0.88, 0.76), 1.16, 1.20)),
        ("Portrait_05_NeonRonin.png", color_grade_portrait(tsar_p, (0.68, 1.18, 1.24), 1.24, 1.25)),
    ]
    for name, im in portraits:
        for base in [UPGRADED_SRC, UNITY_HD2D]:
            im.save(os.path.join(base, "Portraits", name), "PNG")

    # 3. Copy enhanced UI artworks into Upgraded_HD2D/UI
    for fn, out_fn in [
        ("01_TitleScreen_16x9.jpg", "UI_Title_HD.png"),
        ("02_MainMenu_16x9.jpg", "UI_MainMenu_Ref.png"),
        ("03_CharacterSelect_3v3_16x9.jpg", "UI_CharSelect_Ref.png"),
        ("04_OptionsMenu_16x9.jpg", "UI_Options_Ref.png"),
    ]:
        im = Image.open(os.path.join(ARTSOURCE, "UI_Modern_16x9", fn)).convert("RGB")
        im = ImageEnhance.Sharpness(ImageEnhance.Contrast(im).enhance(1.06)).enhance(1.15)
        for base in [UPGRADED_SRC, UNITY_HD2D]:
            im.save(os.path.join(base, "UI", out_fn), "PNG")

    print("Upgraded 2 HD-2D stages, 6 fighter portraits, and 4 UI artworks.")


if __name__ == "__main__":
    ensure_dirs()
    process_fighter("thedon_spritesheet_raw_1797025243802.jpg", "TheMogul", smear_rgb=(255, 200, 40))
    process_fighter("thetsar_spritesheet_raw_1797025257433.jpg", "TheBear", smear_rgb=(65, 220, 255))
    upgrade_stages_and_portraits()
    print("ALL ARTSOURCE HD-2D UPGRADES COMPLETE!")
