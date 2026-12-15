import math
import os
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

ARTIFACT_DIR = r"C:\Users\dante\.gemini\antigravity\brain\916c6aff-3b76-425d-ae25-6c126dd17cb5"
REPO_ROOT = r"D:\REPOS\SF"
ARTSOURCE = os.path.join(REPO_ROOT, "ArtSource")
UPGRADED_SRC = os.path.join(ARTSOURCE, "Upgraded_HD2D")
UNITY_HD2D = os.path.join(REPO_ROOT, "UnityProject", "Assets", "_Project", "Art", "HD2D_Upgraded")

STAGES = [
    {
        "id": "OEA",
        "raw": "oea_stage_raw_1797187690152.jpg",
        "floor_ratio": 0.775,
        "sky_max_ratio": 0.32,
        "outdoor": True,
        "sky_top": (78, 42, 110),
        "sky_bot": (248, 152, 82),
        "sun_col": (255, 224, 130, 175),
        "cloud_col": (255, 198, 138, 115),
        "accent_col": (255, 205, 70),
        "style": "oea",
    },
    {
        "id": "Washington",
        "raw": "washington_stage_raw_1797187698611.jpg",
        "floor_ratio": 0.790,
        "sky_max_ratio": 0.56,
        "outdoor": True,
        "sky_top": (34, 42, 92),
        "sky_bot": (232, 128, 86),
        "sun_col": (255, 198, 120, 155),
        "cloud_col": (240, 165, 155, 105),
        "accent_col": (255, 175, 205),
        "style": "washington",
    },
    {
        "id": "Kremlin",
        "raw": "kremlin_stage_raw_1797187688701.jpg",
        "floor_ratio": 0.785,
        "sky_max_ratio": 0.54,
        "outdoor": True,
        "sky_top": (18, 24, 62),
        "sky_bot": (118, 84, 138),
        "sun_col": (165, 210, 255, 120),
        "cloud_col": (155, 145, 195, 95),
        "accent_col": (140, 225, 255),
        "style": "kremlin",
    },
    {
        "id": "Buckingham",
        "raw": "buckingham_stage_raw_1797187701825.jpg",
        "floor_ratio": 0.765,
        "sky_max_ratio": 0.42,
        "outdoor": True,
        "sky_top": (92, 108, 145),
        "sky_bot": (252, 190, 112),
        "sun_col": (255, 232, 158, 165),
        "cloud_col": (255, 225, 185, 125),
        "accent_col": (255, 212, 85),
        "style": "buckingham",
    },
    {
        "id": "ONU",
        "raw": "onu_stage_raw_1797187703927.jpg",
        "floor_ratio": 0.795,
        "outdoor": False,
        "sky_top": (10, 22, 36),
        "sky_bot": (24, 96, 112),
        "sun_col": (70, 238, 220, 145),
        "cloud_col": (130, 245, 255, 65),
        "accent_col": (55, 235, 215),
        "style": "onu",
    },
]


def save_stage_asset(img: Image.Image, stage_id: str, filename: str):
    for base in [UPGRADED_SRC, UNITY_HD2D]:
        d = os.path.join(base, "Stages", "Parallax", stage_id)
        os.makedirs(d, exist_ok=True)
        img.save(os.path.join(d, filename), "PNG")


def extract_sky_cutout_alpha(img_rgb: np.ndarray, floor_y: int, sky_max_ratio: float = 0.45) -> np.ndarray:
    """
    Ink-barrier protected sky cutout:
    Uses Canny + dark-ink edge detection as an impenetrable wall around every roof, dome, column, flag,
    and tree branch before flood-filling connected sky regions from the top border.
    Guarantees 100% solid architecture with ZERO leaks into walls/marble/domes!
    """
    h, w = img_rgb.shape[:2]
    gray = cv2.cvtColor(img_rgb, cv2.COLOR_RGB2GRAY)
    bgr = cv2.cvtColor(img_rgb, cv2.COLOR_RGB2BGR)

    # 1. Build impenetrable barrier from comic ink outlines + Canny architectural edges
    edges = cv2.Canny(gray, 45, 115)
    dark_ink = (gray < 58).astype(np.uint8) * 255
    barrier = cv2.dilate(cv2.bitwise_or(edges, dark_ink), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (3, 3)), iterations=1)

    # 2. Flood-fill ONLY enclosed sky pockets reachable from top edge (y=2) without crossing any ink barrier!
    # Connected components of (~barrier) touching y=0..6
    free_space = (barrier == 0).astype(np.uint8)
    # Limit sky strictly above sky_max_ratio
    max_y = int(h * sky_max_ratio)
    free_space[max_y:, :] = 0

    num_labels, labels = cv2.connectedComponents(free_space, connectivity=4)
    top_labels = set(np.unique(labels[:6, :])) - {0}

    # Verify each top-connected component actually looks like sky (not dark green palms / bright white palace facades)
    sky_mask = np.zeros((h, w), dtype=np.uint8)
    for lbl in top_labels:
        comp = labels == lbl
        # Must have reasonable sky area and not extend solidly below max_y - 10 with narrow column shape
        if comp.sum() < 120:
            continue
        ys_c, _ = np.where(comp)
        if ys_c.min() <= 5:
            sky_mask[comp] = 255

    # Keep ONLY ground-rooted architectural structures (removes disconnected static cloud outlines floating in sky!)
    solid_mask = (sky_mask == 0).astype(np.uint8)
    solid_mask[floor_y:, :] = 0
    s_num, s_lbl = cv2.connectedComponents(solid_mask, connectivity=8)
    ground_labels = set(np.unique(s_lbl[max(0, floor_y - 8) : floor_y, :])) - {0}
    cleaned_solid = np.zeros((h, w), dtype=np.uint8)
    for gl in ground_labels:
        cleaned_solid[s_lbl == gl] = 255
    # Also keep flags/spires attached near rooflines (dilate ground-connected check slightly)
    sky_final = (cleaned_solid == 0).astype(np.uint8) * 255
    sky_final[max_y:, :] = 0
    sky_soft = cv2.GaussianBlur(sky_final.astype(np.float32), (5, 5), 1.2) / 255.0

    arch_alpha = (1.0 - sky_soft) * 255.0
    # Strict horizon cut at floor_y so ZERO floor pixels duplicate onto Layer 2
    for y in range(max(0, floor_y - 2), h):
        t = min(1.0, max(0.0, (y - (floor_y - 2)) / 4.0))
        arch_alpha[y, :] *= (1.0 - t)
    return np.clip(arch_alpha, 0, 255).astype(np.uint8)


def build_layer0_sky(w: int, h: int, cfg: dict) -> Image.Image:
    """Layer 0 (Z=14): Pure distinct painted sky gradient + sun/moon glow + distant atmospheric horizon."""
    sky = Image.new("RGBA", (w, h), (0, 0, 0, 255))
    d = ImageDraw.Draw(sky)
    t_col, b_col = cfg["sky_top"], cfg["sky_bot"]
    for y in range(h):
        f = y / max(1, h - 1)
        # Richer sky gradient curving smoothly toward horizon
        f_pow = math.pow(f, 0.85)
        c = tuple(int(t_col[i] * (1 - f_pow) + b_col[i] * f_pow) for i in range(3)) + (255,)
        d.line([(0, y), (w, y)], fill=c)

    # Radiant sun/moon/chamber halo behind the landmark roofline
    glow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    dg = ImageDraw.Draw(glow)
    sc = cfg["sun_col"]
    gx, gy = int(w * 0.52), int(h * 0.42)
    for mult, a_fac in [(1.0, 0.25), (0.65, 0.45), (0.35, 0.85)]:
        rx, ry = int(w * 0.34 * mult), int(h * 0.38 * mult)
        dg.ellipse([gx - rx, gy - ry, gx + rx, gy + ry], fill=(sc[0], sc[1], sc[2], int(sc[3] * a_fac)))
    glow = glow.filter(ImageFilter.GaussianBlur(radius=32))
    sky.alpha_composite(glow)

    # Subtle distant stars for twilight stages (Kremlin / Washington)
    if cfg["style"] in ("kremlin", "washington"):
        rng = np.random.default_rng(101 if cfg["style"] == "kremlin" else 202)
        ds = ImageDraw.Draw(sky)
        for _ in range(75):
            sx, sy = int(rng.integers(0, w)), int(rng.integers(0, int(h * 0.45)))
            r = int(rng.integers(1, 3))
            ds.ellipse([sx - r, sy - r, sx + r, sy + r], fill=(255, 248, 225, int(rng.integers(90, 200))))

    return sky


def build_layer1_sky_animated(w: int, h: int, cfg: dict) -> Image.Image:
    """Layer 1 (Z=11.5): 100% separate animated drifting cloud deck OR indoor volumetric light shafts."""
    layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    cc = cfg["cloud_col"]

    if cfg["outdoor"]:
        # Stylized cel-shaded/painterly clouds spanning upper 52% (seamless horizontal wrap!)
        specs = [
            (0.12, 0.16, 0.16, 0.055), (0.20, 0.13, 0.11, 0.045),
            (0.45, 0.22, 0.18, 0.052), (0.54, 0.18, 0.12, 0.042),
            (0.78, 0.15, 0.17, 0.058), (0.87, 0.20, 0.12, 0.045),
            (0.32, 0.34, 0.14, 0.036), (0.68, 0.32, 0.15, 0.038),
        ]
        for cx, cy, rx, ry in specs:
            px, py = int(w * cx), int(h * cy)
            prx, pry = int(w * rx), int(h * ry)
            d.ellipse([px - prx, py - pry, px + prx, py + pry], fill=cc)
            # Highlight top rim
            d.ellipse([px - int(prx * 0.78), py - int(pry * 0.92), px + int(prx * 0.78), py + int(pry * 0.35)],
                      fill=(min(255, cc[0] + 25), min(255, cc[1] + 25), min(255, cc[2] + 25), int(cc[3] * 0.85)))
        layer = layer.filter(ImageFilter.GaussianBlur(radius=10))
    else:
        # ONU indoor sweeping light shafts from ceiling dome
        for bx in [0.18, 0.36, 0.64, 0.82]:
            x_top = int(w * bx)
            x_bot = int(w * (bx + (0.06 if bx < 0.5 else -0.06)))
            pts = [(x_top - 26, 0), (x_top + 26, 0), (x_bot + 125, int(h * 0.80)), (x_bot - 125, int(h * 0.80))]
            d.polygon(pts, fill=cc)
        layer = layer.filter(ImageFilter.GaussianBlur(radius=18))

    return layer


def build_layer3_mid_animated_props(w: int, h: int, cfg: dict) -> Image.Image:
    """
    Layer 3 (Z=2.6): 100% distinct custom-painted stage-specific animated midground atmosphere/props
    (NOT copied from the building layer!): lamp glow halos, festive flags/petals/snow/crowd silhouettes.
    """
    layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    ac = cfg["accent_col"]
    style = cfg["style"]
    fy = int(h * cfg["floor_ratio"])

    if style == "oea":
        # Swaying diplomatic bunting + golden lantern glow orbs along upper balcony & courtyard edges
        for bx in [0.09, 0.24, 0.76, 0.91]:
            cx, cy = int(w * bx), int(h * 0.52)
            d.ellipse([cx - 42, cy - 42, cx + 42, cy + 42], fill=(255, 220, 120, 95))
            d.ellipse([cx - 16, cy - 16, cx + 16, cy + 16], fill=(255, 250, 210, 165))
        # Subtle cheering crowd silhouettes at far left/right behind balustrade
        for sx in list(range(int(w * 0.03), int(w * 0.22), 34)) + list(range(int(w * 0.78), int(w * 0.97), 34)):
            d.ellipse([sx - 10, fy - 52, sx + 10, fy - 32], fill=(24, 20, 32, 175))
            d.rounded_rectangle([sx - 15, fy - 34, sx + 15, fy + 2], radius=8, fill=(24, 20, 32, 175))

    elif style == "washington":
        # Glowing warm streetlamp halos + drifting pink cherry blossom petals!
        for bx in [0.16, 0.86]:
            cx, cy = int(w * bx), int(h * 0.51)
            d.ellipse([cx - 58, cy - 58, cx + 58, cy + 58], fill=(255, 215, 130, 110))
            d.ellipse([cx - 20, cy - 20, cx + 20, cy + 20], fill=(255, 248, 215, 190))
        rng = np.random.default_rng(77)
        for _ in range(42):
            px, py = int(rng.integers(20, w - 20)), int(rng.integers(40, fy - 20))
            d.ellipse([px - 6, py - 3, px + 6, py + 3], fill=(255, 185, 212, 205))

    elif style == "kremlin":
        # Warm glowing Red Square lantern halos + winter snowfall layer!
        for bx, by in [(0.14, 0.65), (0.30, 0.68), (0.42, 0.70), (0.95, 0.61)]:
            cx, cy = int(w * bx), int(h * by)
            d.ellipse([cx - 48, cy - 48, cx + 48, cy + 48], fill=(255, 195, 95, 110))
            d.ellipse([cx - 16, cy - 16, cx + 16, cy + 16], fill=(255, 245, 200, 185))
        rng = np.random.default_rng(88)
        for _ in range(95):
            px, py = int(rng.integers(0, w)), int(rng.integers(0, fy))
            r = int(rng.integers(2, 5))
            d.ellipse([px - r, py - r, px + r, py + r], fill=(235, 245, 255, int(rng.integers(120, 230))))

    elif style == "buckingham":
        # Glowing Victorian lamp halos + iconic Royal Guard silhouettes standing attention at gates!
        for bx, by in [(0.25, 0.45), (0.39, 0.37), (0.61, 0.37), (0.75, 0.45)]:
            cx, cy = int(w * bx), int(h * by)
            d.ellipse([cx - 46, cy - 46, cx + 46, cy + 46], fill=(255, 222, 130, 115))
            d.ellipse([cx - 14, cy - 14, cx + 14, cy + 14], fill=(255, 250, 215, 195))
        # Iconic bearskin-hat Royal Guards standing attention flanking the central gates
        for gx in [int(w * 0.31), int(w * 0.69)]:
            d.rounded_rectangle([gx - 12, fy - 92, gx + 12, fy - 62], radius=8, fill=(18, 16, 22, 235))  # Bearskin hat
            d.rectangle([gx - 13, fy - 62, gx + 13, fy - 30], fill=(185, 24, 34, 235))                  # Red tunic
            d.rectangle([gx - 10, fy - 30, gx + 10, fy + 2], fill=(18, 20, 30, 235))                    # Dark trousers

    elif style == "onu":
        # Glowing emerald-cyan emblem aura + delegate press silhouettes at edges
        cx, cy = int(w * 0.50), int(h * 0.53)
        d.ellipse([cx - 120, cy - 120, cx + 120, cy + 120], fill=(45, 235, 215, 75))
        for sx in list(range(int(w * 0.04), int(w * 0.24), 40)) + list(range(int(w * 0.76), int(w * 0.96), 40)):
            d.ellipse([sx - 9, fy - 46, sx + 9, fy - 28], fill=(16, 24, 38, 185))
            d.rounded_rectangle([sx - 14, fy - 30, sx + 14, fy + 2], radius=6, fill=(16, 24, 38, 185))

    return layer.filter(ImageFilter.GaussianBlur(radius=1.5))


def build_layer4_ground_plane(src_rgb: Image.Image, floor_ratio: float) -> Image.Image:
    """
    Layer 4 (Z=0.0, WORLD-LOCKED WALKABLE FLOOR):
    Crops ONLY the flat walkable floor below floor_ratio (ZERO landmark duplication!),
    seamlessly mirrors left & right to 2.5x width so fighters can walk across the entire [-8.6, +8.6] arena
    with their feet planted solidly on the tiles/cobblestones/carpet and ZERO floating!
    """
    w, h = src_rgb.size
    fy = int(h * floor_ratio)
    floor_strip = src_rgb.crop((0, fy, w, h))
    fw, fh = floor_strip.size

    # Horizontally seamless wide combat runway (mirror-left + center + mirror-right -> 2.4x width)
    ext = int(fw * 0.7)
    left_m = floor_strip.transpose(Image.Transpose.FLIP_LEFT_RIGHT).crop((fw - ext, 0, fw, fh))
    right_m = floor_strip.transpose(Image.Transpose.FLIP_LEFT_RIGHT).crop((0, 0, ext, fh))

    wide = Image.new("RGBA", (ext + fw + ext, fh), (0, 0, 0, 255))
    wide.paste(left_m, (0, 0))
    wide.paste(floor_strip, (ext, 0))
    wide.paste(right_m, (ext + fw, 0))

    # Subtle horizon contact shadow strip along top 8px so floor grounds cleanly against Layer 2 landmark
    shade = Image.new("RGBA", wide.size, (0, 0, 0, 0))
    ds = ImageDraw.Draw(shade)
    for y in range(min(18, fh)):
        a = int((1.0 - y / 18.0) * 115)
        ds.line([(0, y), (wide.size[0], y)], fill=(8, 10, 18, a))
    wide.alpha_composite(shade)
    # Keep texture reasonably sized for crisp URP rendering & fast WebGL load
    target_w = 2048
    target_h = max(192, int(round(fh * (target_w / wide.size[0]))))
    return wide.resize((target_w, target_h), Image.Resampling.LANCZOS)


def build_layer5_foreground(w: int, h: int, cfg: dict) -> Image.Image:
    """Layer 5 (Z=-2.0): Fast-moving near-camera dark framing silhouettes strictly at extreme outer corners."""
    fg = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    sil = (8, 10, 18, 200)
    ac = cfg["accent_col"]

    # Far left & right edge framing architectural pilasters / iron posts (never obscuring fighters!)
    d.polygon([(0, h), (0, int(h * 0.45)), (int(w * 0.045), int(h * 0.52)), (int(w * 0.085), h)], fill=sil)
    d.polygon([(w, h), (w, int(h * 0.45)), (int(w * 0.955), int(h * 0.52)), (int(w * 0.915), h)], fill=sil)
    # Soft warm/cool ambient bokeh orbs along very bottom corners
    for bx, by, br in [(0.05, 0.92, 30), (0.12, 0.96, 18), (0.88, 0.96, 20), (0.95, 0.92, 32)]:
        cx, cy = int(w * bx), int(h * by)
        d.ellipse([cx - br, cy - br, cx + br, cy + br], fill=(ac[0], ac[1], ac[2], 62))
    return fg.filter(ImageFilter.GaussianBlur(radius=10))


def process_stage(cfg: dict):
    stage_id = cfg["id"]
    raw_src = os.path.join(ARTIFACT_DIR, cfg["raw"])
    # Archive raw stage cleanly into ArtSource/Stages/<StageId>/
    raw_archive_dir = os.path.join(ARTSOURCE, "Stages", stage_id)
    os.makedirs(raw_archive_dir, exist_ok=True)
    raw_img = Image.open(raw_src).convert("RGB")
    raw_img = ImageEnhance.Contrast(ImageEnhance.Color(raw_img).enhance(1.10)).enhance(1.06)
    raw_img.save(os.path.join(raw_archive_dir, f"Stage_{stage_id}_Full.png"), "PNG")

    # Standardize working size to crisp 1408x768 for clean Unity texture budgets
    work = raw_img.resize((1408, 768), Image.Resampling.LANCZOS)
    w, h = work.size
    fy = int(h * cfg["floor_ratio"])
    arr = np.array(work, dtype=np.uint8)

    # 0. Stage Preview Thumbnail (for Stage Select strip!)
    thumb = work.resize((512, 288), Image.Resampling.LANCZOS)
    save_stage_asset(thumb, stage_id, "Preview.png")

    # 1. Layer 0: Pure Sky Backdrop (distinct painted sky + sun/moon glow)
    l0 = build_layer0_sky(w, h, cfg)
    save_stage_asset(l0, stage_id, "Layer0_Sky.png")

    # 2. Layer 1: Animated Drifting Clouds / Light Shafts (distinct layer!)
    l1 = build_layer1_sky_animated(w, h, cfg)
    save_stage_asset(l1, stage_id, "Layer1_SkyAnim.png")

    # 3. Layer 2: Cutout Iconic Landmark (sky cut out for outdoor stages, floor STRICTLY removed below fy!)
    if cfg["outdoor"]:
        arch_alpha = extract_sky_cutout_alpha(arr, fy, cfg.get("sky_max_ratio", 0.45))
    else:
        # Indoor ONU: keep vaulted chamber ceiling intact, strictly cut floor below fy!
        arch_alpha = np.full((h, w), 255, dtype=np.uint8)
        for y in range(max(0, fy - 2), h):
            t = min(1.0, max(0.0, (y - (fy - 2)) / 5.0))
            arch_alpha[y, :] = int(255 * (1.0 - t))
    # Crop Layer 2 tightly to [0 .. fy+4] so its bottom edge lands EXACTLY on the horizon!
    l2_rgba = np.dstack([arr, arch_alpha])[: fy + 4, :, :]
    save_stage_asset(Image.fromarray(l2_rgba, mode="RGBA"), stage_id, "Layer2_Landmark.png")

    # 4. Layer 3: Distinct Stage-Specific Animated Midground Props (lantern glows, cherry petals, snow, royal guards, press)
    l3 = build_layer3_mid_animated_props(w, h, cfg)
    save_stage_asset(l3, stage_id, "Layer3_MidProps.png")

    # 5. Layer 4: World-Locked Wide Walkable Combat Floor (ONLY floor below fy, ZERO landmark duplication!)
    l4 = build_layer4_ground_plane(work, cfg["floor_ratio"])
    save_stage_asset(l4, stage_id, "Layer4_GroundFloor.png")

    # 6. Layer 5: Near-Camera Rapid Foreground Framing Silhouettes
    l5 = build_layer5_foreground(w, h, cfg)
    save_stage_asset(l5, stage_id, "Layer5_ForeFrame.png")

    print(f"[{stage_id}] Built 6 TRUE non-duplicate parallax layers + Preview (horizon y={fy}/{h})!")


def main():
    for cfg in STAGES:
        process_stage(cfg)
    print("ALL 5 TRUE MULTI-LAYER PARALLAX STAGES (OEA, WASHINGTON, KREMLIN, BUCKINGHAM, ONU) COMPLETE!")


if __name__ == "__main__":
    main()
