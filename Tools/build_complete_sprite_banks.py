import math
import os
import shutil
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

ARTIFACT_DIR = r"C:\Users\dante\.gemini\antigravity\brain\916c6aff-3b76-425d-ae25-6c126dd17cb5"
REPO_ROOT = r"D:\REPOS\SF"
ARTSOURCE = os.path.join(REPO_ROOT, "ArtSource")
UPGRADED_SRC = os.path.join(ARTSOURCE, "Upgraded_HD2D")
UNITY_HD2D = os.path.join(REPO_ROOT, "UnityProject", "Assets", "_Project", "Art", "HD2D_Upgraded")

CELL = 512
FOOT_Y = 480
TARGET_H = 400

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


def chroma_key_clean(img_rgb: Image.Image) -> Image.Image:
    """High-precision neon-#00FF00 green-screen extraction preserving olive/emerald outfits & jade VFX."""
    arr = np.array(img_rgb.convert("RGBA"), dtype=np.float32)
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    max_rb = np.maximum(r, b)
    green_excess = g - max_rb

    # Pure neon chroma background (#00FF00) has very high green_excess (>65) & bright G (>125),
    # whereas olive military fabric has low G (~90-130) and small green_excess (~10-28).
    alpha = np.clip(1.0 - (green_excess - 48.0) / 48.0, 0.0, 1.0)
    neon_green = (g > 135.0) & (green_excess > 62.0) & (r < 140.0) & (b < 140.0)
    alpha[neon_green] = 0.0

    # Flood-fill protection: keep interior dark/olive pixels safely opaque unless strongly neon-green
    bg_seed = ((alpha < 0.35) & (g > 115.0) & (green_excess > 38.0)).astype(np.uint8)
    h, w = bg_seed.shape
    ff_mask = np.zeros((h + 2, w + 2), dtype=np.uint8)
    work = bg_seed.copy()
    for sx, sy in [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1), (w // 2, 0), (w // 2, h - 1)]:
        if work[sy, sx] == 1:
            cv2.floodFill(work, ff_mask, (sx, sy), 2)
    # Also allow enclosed neon gaps between legs/arms where pure neon green is obvious
    is_bg = (work == 2) | ((g > 155.0) & (green_excess > 82.0) & (r < 110.0) & (b < 110.0))
    alpha = np.where(is_bg, 0.0, np.where(alpha < 0.25, 0.0, np.clip((alpha - 0.15) / 0.85, 0.0, 1.0)))

    # Despill ONLY near transparent edge (dilated background rim) so olive shirts stay rich olive!
    edge_zone = cv2.dilate(is_bg.astype(np.uint8), np.ones((7, 7), np.uint8)) > 0
    spill = edge_zone & (green_excess > 14.0)
    arr[:, :, 1] = np.where(spill, np.minimum(g, max_rb + 6.0), g)
    arr[:, :, 3] = np.clip(alpha * 255.0, 0.0, 255.0)
    return Image.fromarray(arr.astype(np.uint8), mode="RGBA")


def reink_comic_sprite(rgba: Image.Image, outline_px: int = 3, ink_col=(12, 14, 24, 255), enhance: bool = False) -> Image.Image:
    """Crisp comic alpha threshold + optional vibrance pop + clean dark ink contour."""
    arr = np.array(rgba, dtype=np.float32)
    alpha = arr[:, :, 3]
    a_clean = np.clip((alpha - 108.0) / 52.0, 0.0, 1.0) * 255.0
    rgb = Image.fromarray(np.clip(arr[:, :, :3], 0, 255).astype(np.uint8), mode="RGB")
    if enhance:
        rgb = ImageEnhance.Color(rgb).enhance(1.14)
        rgb = ImageEnhance.Contrast(rgb).enhance(1.09)
    rgb = ImageEnhance.Sharpness(rgb).enhance(1.15)
    a_img = Image.fromarray(a_clean.astype(np.uint8), mode="L")
    core = Image.merge("RGBA", (*rgb.split(), a_img))

    dilated = a_img.filter(ImageFilter.MaxFilter(outline_px * 2 + 1))
    out = Image.new("RGBA", rgba.size, (0, 0, 0, 0))
    solid_ink = Image.new("RGBA", rgba.size, ink_col)
    out.paste(solid_ink, (0, 0), dilated)
    out.alpha_composite(core)
    return out


def smart_slice_4x2(raw_path: str):
    """Slices a 4x2 sprite sheet along alpha-density valleys so extended limbs NEVER clip."""
    raw = Image.open(raw_path).convert("RGB")
    full_rgba = chroma_key_clean(raw)
    alpha = np.array(full_rgba.split()[3]) > 30
    h, w = alpha.shape

    row_density = alpha.sum(axis=1)
    mid_y = int(h * 0.38) + int(np.argmin(row_density[int(h * 0.38):int(h * 0.62)]))
    row_bounds = [(0, mid_y), (mid_y, h)]

    crops = []
    for r0, r1 in row_bounds:
        col_density = alpha[r0:r1, :].sum(axis=0)
        cuts = [0]
        for k in range(1, 4):
            center = int(w * (k / 4.0))
            win0 = max(10, center - int(w * 0.07))
            win1 = min(w - 10, center + int(w * 0.07))
            best_x = win0 + int(np.argmin(col_density[win0:win1]))
            cuts.append(best_x)
        cuts.append(w)
        for c in range(4):
            crops.append(full_rgba.crop((cuts[c], r0, cuts[c + 1], r1)))
    return crops


def normalize_sprite_cell(rgba: Image.Image, cell_size=CELL, target_h=TARGET_H, foot_y=FOOT_Y) -> Image.Image:
    alpha_ch = np.array(rgba.split()[3])
    ys, xs = np.where(alpha_ch > 24)
    if len(xs) > 0 and len(ys) > 0:
        tight = rgba.crop((int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1))
    else:
        tight = rgba

    tw, th = tight.size
    scale = min(target_h / max(1, th), (cell_size - 48) / max(1, tw))
    nw = max(1, int(round(tw * scale)))
    nh = max(1, int(round(th * scale)))
    resized = tight.resize((nw, nh), Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (cell_size, cell_size), (0, 0, 0, 0))
    px = (cell_size - nw) // 2
    py = max(14, foot_y - nh)
    canvas.alpha_composite(resized, (px, py))
    return reink_comic_sprite(canvas, outline_px=3, enhance=True)


def palette_regrade_sprite(rgba: Image.Image, rgb_mul=(1.0, 1.0, 1.0), sat=1.0, hue_shift=0, tall_scale=1.0) -> Image.Image:
    """Creates distinct tailored costume/aura variants for characters awaiting dedicated AI sheets."""
    arr = np.array(rgba, dtype=np.uint8)
    a = arr[:, :, 3:4]
    bgr = cv2.cvtColor(arr[:, :, :3], cv2.COLOR_RGB2BGR)
    hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV).astype(np.float32)

    # Preserve skin tones (roughly hue 4..26, low-mid sat) while recoloring clothing & aura!
    h_ch, s_ch, v_ch = hsv[:, :, 0], hsv[:, :, 1], hsv[:, :, 2]
    is_skin = (h_ch >= 4) & (h_ch <= 24) & (s_ch >= 35) & (s_ch <= 165) & (v_ch >= 115)
    mask_cloth = (~is_skin).astype(np.float32)

    hsv[:, :, 0] = (h_ch + hue_shift * mask_cloth) % 180.0
    hsv[:, :, 1] = np.clip(s_ch * (1.0 + (sat - 1.0) * mask_cloth), 0, 255)
    rgb_out = cv2.cvtColor(cv2.cvtColor(hsv.astype(np.uint8), cv2.COLOR_HSV2BGR), cv2.COLOR_BGR2RGB).astype(np.float32)

    for ch in range(3):
        rgb_out[:, :, ch] = np.clip(
            rgb_out[:, :, ch] * (1.0 + (rgb_mul[ch] - 1.0) * mask_cloth),
            0, 255
        )
    merged = np.concatenate([rgb_out.astype(np.uint8), a], axis=2)
    pil = Image.fromarray(merged, mode="RGBA")
    if abs(tall_scale - 1.0) > 0.01:
        pil = deform_fullbody(pil, squash_x=1.0 / math.sqrt(tall_scale), stretch_y=tall_scale)
    return pil


def deform_fullbody(
    rgba: Image.Image,
    lean_x: float = 0.0,
    hip_shift_x: float = 0.0,
    knee_bob_y: float = 0.0,
    chest_expand: float = 0.0,
    chest_lift_y: float = 0.0,
    front_fist_y: float = 0.0,
    front_fist_x: float = 0.0,
    back_fist_y: float = 0.0,
    back_fist_x: float = 0.0,
    head_bob_y: float = 0.0,
    head_nod_x: float = 0.0,
    stride_phase: float = 0.0,
    stride_amp: float = 0.0,
    squash_x: float = 1.0,
    stretch_y: float = 1.0,
    tilt_deg: float = 0.0,
    shift_x: float = 0.0,
    shift_y: float = 0.0,
    upper_shear_x: float = 0.0,
    body_h: float = 385.0,
) -> Image.Image:
    """
    True Multi-Part Articulated 2D Fighting Mesh Deformation (SF2 Ryu / Capcom full-body animation model):
    - Feet lock strictly on ground (nh < 0.08) so idle breathing NEVER slides or floats!
    - Independent Knee Flexion + Hip Weight Transfer (forward/back stance shift)
    - Independent Ribcage Expansion + Shoulder Lift
    - Independent Front-Arm/Fist & Back-Arm/Fist rhythmic pump (overlapping action!)
    - Independent Head Follow-Through bob & chin nod
    - Alternating Left/Right Leg Scissor & Foot Lift for Walk cycles
    """
    arr = np.array(rgba, dtype=np.uint8)
    h_img, w_img = arr.shape[:2]
    cx = w_img * 0.5
    yy, xx = np.mgrid[0:h_img, 0:w_img].astype(np.float32)

    sx = xx - shift_x
    sy = yy - shift_y

    if abs(tilt_deg) > 0.01:
        rad = math.radians(-tilt_deg)
        ca, sa = math.cos(rad), math.sin(rad)
        dx, dy = sx - cx, sy - FOOT_Y
        sx = cx + dx * ca - dy * sa
        sy = FOOT_Y + dx * sa + dy * ca

    sx = cx + (sx - cx) / max(0.5, squash_x)
    sy = FOOT_Y + (sy - FOOT_Y) / max(0.5, stretch_y)

    # Normalized anatomical height nh in [0..1.2] (0=feet, 0.25=knees, 0.45=hips, 0.68=chest/arms, 0.88=head)
    nh = np.clip((FOOT_Y - sy) / body_h, 0.0, 1.25)

    # Smooth ground-pin mask (0 at feet nh<=0.06, ramps smoothly to 1 above ankles nh>=0.16)
    above_feet = np.clip((nh - 0.06) / 0.12, 0.0, 1.0)

    # 1. Knee flexion + hip weight-shift (lower legs compress cleanly while pelvis shifts horizontally)
    leg_factor = np.minimum(nh / 0.44, 1.0)
    sy = sy - knee_bob_y * leg_factor
    hip_mask = np.clip((nh - 0.08) / 0.34, 0.0, 1.0)
    sx = sx - hip_shift_x * hip_mask

    # 2. Spine/torso forward-back lean above hips
    sx = sx - lean_x * np.power(np.clip(nh, 0.0, 1.15), 1.35)

    # 3. Shoulder / upper-body twist shear
    if abs(upper_shear_x) > 0.01:
        sh_mask = np.exp(-np.square((nh - 0.66) / 0.15))
        sx = sx - upper_shear_x * sh_mask

    # 4. Ribcage inhale expansion & shoulder lift (distinct from vertical scaling!)
    if abs(chest_expand) > 0.0001 or abs(chest_lift_y) > 0.01:
        chest_mask = np.exp(-np.square((nh - 0.64) / 0.14))
        sx = cx + (sx - cx) / (1.0 + chest_expand * chest_mask)
        sy = sy + chest_lift_y * chest_mask

    # 5. INDEPENDENT FRONT FIST & BACK FIST GUARD PUMP (classic Ryu/Street Fighter full-body Idle!)
    if abs(front_fist_y) > 0.01 or abs(front_fist_x) > 0.01:
        # Front arm/fist sits right of torso center (facing right) around chest/shoulder height
        ff_h = np.exp(-np.square((nh - 0.64) / 0.15))
        ff_x = np.clip((sx - (cx + 18.0)) / 36.0, 0.0, 1.0)
        ff_mask = ff_h * ff_x
        sy = sy - front_fist_y * ff_mask
        sx = sx - front_fist_x * ff_mask

    if abs(back_fist_y) > 0.01 or abs(back_fist_x) > 0.01:
        # Back arm/elbow sits left/center of torso around chest height
        bf_h = np.exp(-np.square((nh - 0.62) / 0.14))
        bf_x = np.clip(((cx - 12.0) - sx) / 36.0, 0.0, 1.0)
        bf_mask = bf_h * bf_x
        sy = sy - back_fist_y * bf_mask
        sx = sx - back_fist_x * bf_mask

    # 6. INDEPENDENT HEAD OVERLAPPING BOB & CHIN NOD (nh > 0.78)
    if abs(head_bob_y) > 0.01 or abs(head_nod_x) > 0.01:
        head_mask = np.clip((nh - 0.78) / 0.12, 0.0, 1.0)
        sy = sy - head_bob_y * head_mask
        sx = sx - head_nod_x * head_mask

    # 7. Walk cycle alternating leg scissor & foot lift
    if abs(stride_amp) > 0.01:
        leg_mask = np.clip((0.46 - nh) / 0.28, 0.0, 1.0) * above_feet
        foot_mask = np.clip((0.26 - nh) / 0.20, 0.0, 1.0)
        side_sign = np.tanh((sx - cx) / 24.0)
        step_sin = math.sin(stride_phase)
        step_cos = math.cos(stride_phase)
        sx = sx - (stride_amp * step_sin * side_sign * leg_mask)
        lift = np.maximum(0.0, side_sign * step_cos) * (stride_amp * 0.46) * foot_mask
        sy = sy + lift
        # Counter-swing of arms/shoulders in walk
        arm_mask = np.exp(-np.square((nh - 0.66) / 0.14))
        sx = sx + (stride_amp * 0.34 * step_sin * arm_mask)

    warped = cv2.remap(
        arr,
        sx.astype(np.float32),
        sy.astype(np.float32),
        interpolation=cv2.INTER_CUBIC,
        borderMode=cv2.BORDER_CONSTANT,
        borderValue=(0, 0, 0, 0),
    )
    return reink_comic_sprite(Image.fromarray(warped, mode="RGBA"), outline_px=3)


def make_tucked_roll_frame(
    rgba: Image.Image,
    angle_deg: float,
    smear_rgb,
    ground_y: float = 370.0,
    tuck_scale: float = 0.72,
    draw_motion_arc: bool = True,
) -> Image.Image:
    """
    Creates an authentic Capcom/SF2/Final Fight Cody-style tucked somersault or evasive barrel-roll frame:
    Compresses the silhouette into a tight athletic ball/tuck, rotates cleanly around the torso core,
    and paints crisp anime motion-spin arcs around the perimeter!
    """
    arr = np.array(rgba, dtype=np.uint8)
    alpha = arr[:, :, 3]
    ys, xs = np.where(alpha > 30)
    if len(xs) == 0:
        return rgba.copy()

    # Tight crop around character, tuck vertically into compact rolling silhouette
    x0, y0, x1, y1 = int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1
    crop = rgba.crop((x0, y0, x1, y1))
    cw, ch = crop.size
    # Athletic tuck compression (knees drawn to chest)
    tw = max(48, int(round(cw * (tuck_scale + 0.08))))
    th = max(48, int(round(ch * tuck_scale * 0.86)))
    tucked = crop.resize((tw, th), Image.Resampling.LANCZOS)

    # Rotate smoothly around body center of mass
    rotated = tucked.rotate(-angle_deg, resample=Image.Resampling.BICUBIC, expand=True)
    rw, rh = rotated.size

    canvas = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    px = (CELL - rw) // 2
    py = int(round(ground_y - rh * 0.5))
    canvas.alpha_composite(rotated, (px, py))
    canvas = reink_comic_sprite(canvas, outline_px=3)

    if draw_motion_arc:
        arc_layer = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
        d = ImageDraw.Draw(arc_layer)
        rad_box = max(rw, rh) * 0.52 + 12
        cx, cy = CELL // 2, int(round(ground_y))
        bbox = [cx - rad_box, cy - rad_box, cx + rad_box, cy + rad_box]
        a0 = int((angle_deg - 125) % 360)
        a1 = int((angle_deg - 15) % 360)
        d.arc(bbox, start=a0, end=a1, fill=(smear_rgb[0], smear_rgb[1], smear_rgb[2], 215), width=14)
        bbox_in = [cx - rad_box + 8, cy - rad_box + 8, cx + rad_box - 8, cy + rad_box - 8]
        d.arc(bbox_in, start=(a0 + 18) % 360, end=a1, fill=(255, 255, 245, 225), width=5)
        canvas.alpha_composite(arc_layer)
    return canvas


def make_knockdown_lying_frame(hit_rgba: Image.Image, angle_deg: float, floor_y: int = FOOT_Y) -> Image.Image:
    """Creates flat knockdown / ground-bounce / fall frames anchored cleanly ON TOP of floor_y (never below carpet)."""
    alpha = np.array(hit_rgba.split()[3])
    ys, xs = np.where(alpha > 30)
    if len(xs) == 0:
        return hit_rgba.copy()
    crop = hit_rgba.crop((int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1))
    rot = crop.rotate(angle_deg, resample=Image.Resampling.BICUBIC, expand=True)
    # Trim rotated tight bounds and rest lowest pixel cleanly on floor_y
    ra = np.array(rot.split()[3])
    rys, rxs = np.where(ra > 30)
    if len(rxs) > 0:
        rot = rot.crop((int(rxs.min()), int(rys.min()), int(rxs.max()) + 1, int(rys.max()) + 1))
    rw, rh = rot.size
    scale = min((CELL - 40) / max(1, rw), (CELL - 40) / max(1, rh), 1.0)
    if scale < 1.0:
        rot = rot.resize((int(rw * scale), int(rh * scale)), Image.Resampling.LANCZOS)
        rw, rh = rot.size
    canvas = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    px = (CELL - rw) // 2
    py = max(12, floor_y - rh)
    canvas.alpha_composite(rot, (px, py))
    return reink_comic_sprite(canvas, outline_px=3)


def synthesize_smear_frame(strike_img: Image.Image, arc_rgb, vertical_arc=False) -> Image.Image:
    w, h = strike_img.size
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))

    ghost = strike_img.copy()
    g_arr = np.array(ghost, dtype=np.float32)
    g_arr[:, :, 0] = np.clip(g_arr[:, :, 0] * 0.4 + arc_rgb[0] * 0.6, 0, 255)
    g_arr[:, :, 1] = np.clip(g_arr[:, :, 1] * 0.4 + arc_rgb[1] * 0.6, 0, 255)
    g_arr[:, :, 2] = np.clip(g_arr[:, :, 2] * 0.4 + arc_rgb[2] * 0.6, 0, 255)
    g_arr[:, :, 3] = g_arr[:, :, 3] * 0.44
    ghost_img = Image.fromarray(g_arr.astype(np.uint8), mode="RGBA")
    dx, dy = (-20, 14) if vertical_arc else (-30, 0)
    out.alpha_composite(ghost_img, (dx, dy))
    out.alpha_composite(strike_img, (6 if not vertical_arc else 0, -8 if vertical_arc else 0))

    arc_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(arc_layer)
    s = w / 640.0
    if vertical_arc:
        d.arc([int(240 * s), int(60 * s), int(580 * s), int(480 * s)], start=250, end=40, fill=(arc_rgb[0], arc_rgb[1], arc_rgb[2], 230), width=int(24 * s))
        d.arc([int(260 * s), int(80 * s), int(560 * s), int(460 * s)], start=260, end=30, fill=(255, 255, 245, 240), width=int(9 * s))
    else:
        pts_o = [(int(x * s), int(y * s)) for x, y in [(365, 215), (622, 248), (632, 286), (575, 342), (375, 315), (435, 275)]]
        pts_i = [(int(x * s), int(y * s)) for x, y in [(412, 246), (608, 266), (614, 285), (566, 312), (416, 294), (465, 272)]]
        d.polygon(pts_o, fill=(arc_rgb[0], arc_rgb[1], arc_rgb[2], 215))
        d.polygon(pts_i, fill=(255, 255, 245, 235))
        d.line([(int(395 * s), int(205 * s)), (int(618 * s), int(224 * s))], fill=(255, 255, 245, 210), width=4)
        d.line([(int(405 * s), int(338 * s)), (int(595 * s), int(355 * s))], fill=(arc_rgb[0], arc_rgb[1], arc_rgb[2], 210), width=4)
    out.alpha_composite(arc_layer)
    return out


def add_dash_speed_lines(rgba: Image.Image, smear_rgb) -> Image.Image:
    out = Image.new("RGBA", rgba.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(out)
    s = CELL / 640.0
    for y, x0, x1, w in [(190, 45, 255, 5), (275, 20, 285, 7), (365, 55, 270, 5), (455, 35, 235, 4)]:
        d.line([(int(x0 * s), int(y * s)), (int(x1 * s), int(y * s))], fill=(smear_rgb[0], smear_rgb[1], smear_rgb[2], 195), width=max(2, int(w * s)))
        d.line([(int((x0 + 35) * s), int(y * s)), (int(x1 * s), int(y * s))], fill=(255, 255, 250, 215), width=max(2, int((w - 2) * s)))
    out.alpha_composite(rgba)
    return out


def add_charge_sparks(rgba: Image.Image, smear_rgb) -> Image.Image:
    out = Image.new("RGBA", rgba.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(out)
    cx, cy = CELL // 2, int(CELL * 0.49)
    for ang_deg, r0, r1, w in [(-150, 95, 195, 4), (-115, 102, 185, 3), (-35, 100, 200, 4), (15, 96, 190, 3), (145, 104, 192, 4), (175, 100, 185, 3)]:
        rad = math.radians(ang_deg)
        p0 = (cx + math.cos(rad) * r0, cy + math.sin(rad) * r0)
        p1 = (cx + math.cos(rad) * r1, cy + math.sin(rad) * r1)
        d.line([p0, p1], fill=(smear_rgb[0], smear_rgb[1], smear_rgb[2], 215), width=w)
        p_mid = (cx + math.cos(rad) * (r0 + 20), cy + math.sin(rad) * (r0 + 20))
        d.line([p_mid, p1], fill=(255, 255, 245, 225), width=max(2, w - 1))
    out.alpha_composite(rgba)
    return out


def build_complete_bank(folder_name: str, base_poses: list, smear_rgb):
    """
    Generates the COMPLETE Standardized 82-Frame Fighting Sprite Bank for ANY fighter:
    - 8 Full-Body Multi-Part Keyframe Idle Breathing frames (feet locked, knee flex, hip shift, fist guard pump, chest breath, head follow-through!)
    - 6 Walk Forward + 6 Walk Back frames
    - 3 Crouch + 3 Dash frames
    - 4 Neutral Jump + 6 Forward Diagonal Somersault Jump + 6 Back Diagonal Flip Jump frames
    - 6 Evasive Ground Roll frames (Cody / KOF style tucked barrel roll!)
    - 20 Attack frames (Light/Heavy/Launcher/Special: Start, Smear, Key, Rec1, Rec2)
    - 3 Guard + 4 Hitstun + 4 Knockdown/Wakeup + 3 Victory frames
    """
    src_dir = os.path.join(UPGRADED_SRC, "Sprites", folder_name)
    unity_dir = os.path.join(UNITY_HD2D, "Sprites", folder_name)
    os.makedirs(src_dir, exist_ok=True)
    os.makedirs(unity_dir, exist_ok=True)

    p_idle, p_light, p_heavy, p_launch, p_special, p_guard, p_hit, p_victory = base_poses
    p_crouch = deform_fullbody(p_guard, knee_bob_y=52.0, lean_x=10.0, squash_x=1.07, stretch_y=0.80)
    p_antic = deform_fullbody(p_idle, knee_bob_y=28.0, lean_x=-18.0, upper_shear_x=-18.0, squash_x=1.05, stretch_y=0.92)

    bank = {}

    def save(key: str, img: Image.Image):
        bank[key] = img
        fn = f"{folder_name}_{key}.png"
        img.save(os.path.join(src_dir, fn), "PNG")
        img.save(os.path.join(unity_dir, fn), "PNG")

    # Save 8 base keyframes + Anticipation + Crouch
    for pname, pimg in zip(POSE_NAMES, base_poses):
        save(pname, pimg)
    save("Anticipation", p_antic)
    save("Crouch", p_crouch)

    # 1. TRUE FULL-BODY 8-FRAME IDLE BREATHING & STANCE RHYTHM (Ref: SF2 Ryu / Capcom Idle!)
    # Notice ZERO simple vertical scaling: feet stay locked, knees bend, hips transfer weight,
    # chest expands/lifts, front & back fists pump out-of-phase, and head follows with 1-frame delay!
    for i in range(8):
        ph = (i / 8.0) * 2.0 * math.pi
        ph_lag1 = ((i - 1) / 8.0) * 2.0 * math.pi  # 1-frame overlapping action for fists & head!
        ph_lag2 = ((i - 2) / 8.0) * 2.0 * math.pi

        knee_bob = math.sin(ph) * 14.0 + 4.0                      # Knees bend & rise rhythmically
        hip_shift = math.cos(ph) * 11.0                           # Weight transfers front-foot <-> back-foot
        torso_lean = math.cos(ph) * 8.0 + math.sin(ph) * 4.0
        chest_exp = math.sin(ph - 0.5) * 0.055                    # Ribcage inhales & exhales
        chest_lift = math.sin(ph - 0.5) * 9.0
        front_fy = math.sin(ph_lag1) * 18.0                       # Lead fist bounces visibly up/down!
        front_fx = math.cos(ph_lag1) * 10.0                       # Lead fist jabs subtly forward/back!
        back_fy = -math.sin(ph_lag1) * 13.0                       # Rear guard fist counter-pumps!
        back_fx = -math.cos(ph_lag1) * 7.0
        head_by = math.sin(ph_lag2) * 8.0                         # Head bobs with overlapping lag!
        head_nx = math.cos(ph_lag2) * 6.0

        save(
            f"Idle_{i}",
            deform_fullbody(
                p_idle,
                lean_x=torso_lean,
                hip_shift_x=hip_shift,
                knee_bob_y=knee_bob,
                chest_expand=chest_exp,
                chest_lift_y=chest_lift,
                front_fist_y=front_fy,
                front_fist_x=front_fx,
                back_fist_y=back_fy,
                back_fist_x=back_fx,
                head_bob_y=head_by,
                head_nod_x=head_nx,
            ),
        )

    # 2. WALK FORWARD (6 frames) & WALK BACKWARD (6 frames)
    for i in range(6):
        ph = (i / 6.0) * 2.0 * math.pi
        bob = abs(math.sin(ph)) * 14.0 - 3.0
        save(f"WalkF_{i}", deform_fullbody(p_idle, lean_x=18.0 + math.cos(ph) * 5.0, knee_bob_y=bob, stride_phase=ph, stride_amp=30.0, front_fist_y=math.sin(ph) * 10.0))
        ph_b = -ph
        bob_b = abs(math.sin(ph_b)) * 11.0 - 2.0
        save(f"WalkB_{i}", deform_fullbody(p_idle, lean_x=-16.0 + math.cos(ph_b) * 4.0, knee_bob_y=bob_b, stride_phase=ph_b, stride_amp=25.0, upper_shear_x=-12.0))

    # 3. CROUCH (3 frames) & GROUND DASH (3 frames)
    save("Crouch_0", deform_fullbody(p_guard, knee_bob_y=30.0, lean_x=7.0, squash_x=1.04, stretch_y=0.90))
    save("Crouch_1", p_crouch)
    save("Crouch_2", deform_fullbody(p_crouch, knee_bob_y=8.0, chest_expand=0.04, front_fist_y=7.0))

    save("Dash_0", deform_fullbody(p_antic, lean_x=22.0, knee_bob_y=22.0, squash_x=1.06, stretch_y=0.91))
    save("Dash_1", add_dash_speed_lines(deform_fullbody(p_idle, lean_x=48.0, knee_bob_y=15.0, squash_x=1.09, stretch_y=0.93, stride_phase=1.2, stride_amp=36.0), smear_rgb))
    save("Dash_2", deform_fullbody(p_idle, lean_x=-22.0, knee_bob_y=18.0, squash_x=1.04, stretch_y=0.94))

    # 4. DIRECTIONAL JUMPS (Ref: SF2 Ryu Neutral Jump + Diagonal Forward Flip + Back Flip!)
    # 4a. Neutral Jump (4 frames)
    save("JumpN_0", deform_fullbody(p_launch, lean_x=8.0, squash_x=0.92, stretch_y=1.08, shift_y=-10.0))
    save("JumpN_1", deform_fullbody(p_launch, lean_x=2.0, knee_bob_y=-18.0, squash_x=0.97, stretch_y=0.98))
    save("JumpN_2", deform_fullbody(p_idle, knee_bob_y=-16.0, front_fist_y=12.0, tilt_deg=-4.0))
    save("JumpN_3", deform_fullbody(p_guard, lean_x=10.0, squash_x=0.96, stretch_y=1.05, shift_y=8.0))

    # 4b. Forward Diagonal Jump Somersault (6 frames — classic Ryu forward flip!)
    save("JumpF_0", deform_fullbody(p_launch, lean_x=24.0, squash_x=0.95, stretch_y=1.06, tilt_deg=-10.0))
    for k, ang in enumerate([60, 130, 205, 280], start=1):
        save(f"JumpF_{k}", make_tucked_roll_frame(p_guard, angle_deg=ang, smear_rgb=smear_rgb, ground_y=265.0, tuck_scale=0.76, draw_motion_arc=True))
    save("JumpF_5", deform_fullbody(p_guard, lean_x=16.0, knee_bob_y=14.0, tilt_deg=-8.0))

    # 4c. Backward Diagonal Jump Backflip (6 frames!)
    save("JumpB_0", deform_fullbody(p_guard, lean_x=-22.0, squash_x=0.95, stretch_y=1.05, tilt_deg=12.0))
    for k, ang in enumerate([-60, -135, -210, -285], start=1):
        save(f"JumpB_{k}", make_tucked_roll_frame(p_guard, angle_deg=ang, smear_rgb=smear_rgb, ground_y=265.0, tuck_scale=0.76, draw_motion_arc=True))
    save("JumpB_5", deform_fullbody(p_guard, lean_x=-14.0, knee_bob_y=16.0, tilt_deg=8.0))

    # 5. EVASIVE GROUND ROLL (6 frames — Ref: Cody / KOF / Ninja tucked barrel roll!)
    save("Roll_0", deform_fullbody(p_crouch, lean_x=34.0, knee_bob_y=20.0, tilt_deg=-18.0))
    for k, ang in enumerate([72, 144, 216, 288], start=1):
        save(f"Roll_{k}", make_tucked_roll_frame(p_crouch, angle_deg=ang, smear_rgb=smear_rgb, ground_y=368.0, tuck_scale=0.80, draw_motion_arc=True))
    save("Roll_5", deform_fullbody(p_crouch, lean_x=-16.0, knee_bob_y=18.0, tilt_deg=8.0))

    # 6. COMBAT ATTACKS: Startup + Painted Comic Smear + Follow-Through Rec1 & Rec2
    save("Smear_Light", synthesize_smear_frame(p_light, smear_rgb, vertical_arc=False))
    save("Smear_Heavy", synthesize_smear_frame(p_heavy, smear_rgb, vertical_arc=False))
    save("Smear_Launcher", synthesize_smear_frame(p_launch, smear_rgb, vertical_arc=True))
    save("Smear_Special", synthesize_smear_frame(p_special, smear_rgb, vertical_arc=False))

    save("Light_Start", deform_fullbody(p_idle, lean_x=-12.0, upper_shear_x=-16.0, knee_bob_y=8.0))
    save("Light_Rec1", deform_fullbody(p_light, lean_x=-12.0, upper_shear_x=-14.0, knee_bob_y=6.0))
    save("Light_Rec2", deform_fullbody(p_idle, lean_x=14.0, upper_shear_x=12.0, knee_bob_y=8.0))

    save("Heavy_Start", deform_fullbody(p_antic, lean_x=-26.0, upper_shear_x=-24.0, knee_bob_y=18.0))
    save("Heavy_Rec1", deform_fullbody(p_heavy, lean_x=-15.0, upper_shear_x=-18.0, knee_bob_y=12.0))
    save("Heavy_Rec2", deform_fullbody(p_idle, lean_x=20.0, upper_shear_x=16.0, knee_bob_y=14.0))

    save("Launch_Start", deform_fullbody(p_crouch, lean_x=12.0, knee_bob_y=14.0, squash_x=1.06, stretch_y=0.93))
    save("Launch_Rec1", deform_fullbody(p_launch, lean_x=-10.0, knee_bob_y=12.0, tilt_deg=5.0))
    save("Launch_Rec2", deform_fullbody(p_idle, lean_x=8.0, knee_bob_y=18.0, squash_x=1.04, stretch_y=0.95))

    save("Spec_Start", add_charge_sparks(deform_fullbody(p_antic, lean_x=-20.0, knee_bob_y=16.0, chest_expand=0.07), smear_rgb))
    save("Spec_Rec1", deform_fullbody(p_special, lean_x=-14.0, upper_shear_x=-14.0, knee_bob_y=10.0))
    save("Spec_Rec2", deform_fullbody(p_idle, lean_x=16.0, knee_bob_y=12.0, chest_expand=0.03))

    # 7. GUARD, HITSTUN, KNOCKDOWN & WAKEUP (Ref: SF2 Ryu Fall / K.O. / Recovery!)
    save("Guard_In", deform_fullbody(p_guard, lean_x=10.0, knee_bob_y=-8.0))
    save("Guard_Push", deform_fullbody(p_guard, lean_x=-22.0, knee_bob_y=16.0, squash_x=0.95, stretch_y=1.04))

    save("Hit_0", deform_fullbody(p_hit, lean_x=14.0, tilt_deg=-7.0, squash_x=1.05, stretch_y=0.95))
    save("Hit_2", deform_fullbody(p_hit, lean_x=-22.0, squash_x=0.93, stretch_y=1.07, tilt_deg=8.0))
    save("Hit_3", deform_fullbody(p_idle, lean_x=-24.0, knee_bob_y=22.0, upper_shear_x=-14.0, tilt_deg=5.0))

    save("KD_Fall", make_knockdown_lying_frame(p_hit, angle_deg=48.0, floor_y=FOOT_Y - 12))
    save("KD_Ground", make_knockdown_lying_frame(p_hit, angle_deg=82.0, floor_y=FOOT_Y))
    save("Wakeup_0", deform_fullbody(p_crouch, lean_x=-14.0, knee_bob_y=24.0))
    save("Wakeup_1", deform_fullbody(p_idle, lean_x=10.0, knee_bob_y=18.0, front_fist_y=-10.0))

    # 8. VICTORY SEQUENCE (3 frames)
    save("Vic_0", deform_fullbody(p_idle, lean_x=-8.0, knee_bob_y=-12.0, chest_expand=0.06, chest_lift_y=10.0))
    save("Vic_1", deform_fullbody(p_victory, lean_x=4.0, chest_expand=0.05, squash_x=0.96, stretch_y=1.05, shift_y=-10.0))

    # Build quick verification Contact Sheet (Highlights: Idle_0..7 + JumpF_0..5 + Roll_0..5 + KD/Wakeup + Smears)
    showcase_keys = [
        "Idle_0", "Idle_2", "Idle_4", "Idle_6", "WalkF_1", "WalkF_4", "Dash_1",
        "JumpN_0", "JumpN_2", "JumpF_1", "JumpF_2", "JumpF_3", "JumpF_4", "JumpB_2",
        "Roll_0", "Roll_1", "Roll_2", "Roll_3", "Roll_4", "Roll_5", "Spec_Start",
        "Smear_Light", "Smear_Heavy", "Smear_Launcher", "Smear_Special", "KD_Fall", "KD_Ground", "Wakeup_0",
    ]
    cols, rows, thumb = 7, 4, 220
    sheet = Image.new("RGBA", (cols * thumb, rows * thumb), (18, 22, 34, 255))
    d = ImageDraw.Draw(sheet)
    for idx, k in enumerate(showcase_keys):
        r, c = divmod(idx, cols)
        sheet.alpha_composite(bank[k].resize((thumb, thumb), Image.Resampling.LANCZOS), (c * thumb, r * thumb))
        d.rectangle([c * thumb + 4, r * thumb + 4, c * thumb + 135, r * thumb + 24], fill=(10, 12, 20, 200))
        d.text((c * thumb + 8, r * thumb + 8), k, fill=(255, 225, 90, 255))
    sheet.save(os.path.join(src_dir, f"{folder_name}_UniversalBank_Sheet.png"), "PNG")
    print(f"[{folder_name}] Built FULL Standardized {len(bank)}-frame HD-2D Sprite Bank!")
    return base_poses


def save_portrait(img_rgb: Image.Image, filename: str):
    im = ImageEnhance.Contrast(ImageEnhance.Color(img_rgb.convert("RGB")).enhance(1.12)).enhance(1.08)
    im = im.resize((512, 512), Image.Resampling.LANCZOS)
    for base in [UPGRADED_SRC, UNITY_HD2D]:
        out_dir = os.path.join(base, "Portraits")
        os.makedirs(out_dir, exist_ok=True)
        im.save(os.path.join(out_dir, filename), "PNG")


def copy_raw_to_artsource(src_artifact: str, char_folder: str, out_name: str):
    dst_dir = os.path.join(ARTSOURCE, "Characters", char_folder)
    os.makedirs(dst_dir, exist_ok=True)
    src = os.path.join(ARTIFACT_DIR, src_artifact)
    dst = os.path.join(dst_dir, out_name)
    Image.open(src).convert("RGB").save(dst, "PNG")
    return dst


def make_defender_portrait(base_tsar_portrait: Image.Image) -> Image.Image:
    """Synthesizes a dramatic blue-gold comic portrait for The Defender (olive tactical outfit, natural skin)."""
    arr = np.array(base_tsar_portrait.convert("RGB"), dtype=np.uint8)
    h, w = arr.shape[:2]
    bgr = cv2.cvtColor(arr, cv2.COLOR_RGB2BGR)
    hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV).astype(np.float32)
    yy = np.arange(h)[:, None]
    # Only recolor white/red gi fabric below neck (y > 54%), strictly preserving warm skin tones!
    is_skin = (hsv[:, :, 0] >= 4) & (hsv[:, :, 0] <= 25) & (hsv[:, :, 1] >= 40) & (hsv[:, :, 1] <= 170) & (hsv[:, :, 2] >= 110)
    is_gi = (yy > h * 0.52) & (~is_skin) & (((hsv[:, :, 1] < 55) & (hsv[:, :, 2] > 145)) | (hsv[:, :, 0] < 8) | (hsv[:, :, 0] > 168))
    hsv[:, :, 0] = np.where(is_gi, 42.0, hsv[:, :, 0])
    hsv[:, :, 1] = np.where(is_gi, 115.0, hsv[:, :, 1])
    hsv[:, :, 2] = np.where(is_gi, hsv[:, :, 2] * 0.48, hsv[:, :, 2])
    out = cv2.cvtColor(cv2.cvtColor(hsv.astype(np.uint8), cv2.COLOR_HSV2BGR), cv2.COLOR_BGR2RGB)
    pil = Image.fromarray(out, mode="RGB")
    overlay = Image.new("RGBA", pil.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(overlay)
    d.rectangle([0, 0, w - 1, h - 1], outline=(30, 125, 255, 255), width=20)
    d.rectangle([20, 20, w - 21, h - 21], outline=(255, 212, 40, 235), width=9)
    return Image.alpha_composite(pil.convert("RGBA"), overlay).convert("RGB")


def make_stylized_portrait(base_img: Image.Image, cloth_rgb_mul, cloth_sat, border_outer, border_inner, bg_tint_rgb) -> Image.Image:
    """Skin-preserving comic portrait stylizer for newly added roster leaders awaiting dedicated AI portrait drops."""
    arr = np.array(base_img.convert("RGB"), dtype=np.uint8)
    h, w = arr.shape[:2]
    bgr = cv2.cvtColor(arr, cv2.COLOR_RGB2BGR)
    hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV).astype(np.float32)
    yy = np.arange(h)[:, None]
    is_skin = (hsv[:, :, 0] >= 4) & (hsv[:, :, 0] <= 26) & (hsv[:, :, 1] >= 35) & (hsv[:, :, 1] <= 175) & (hsv[:, :, 2] >= 105)
    is_cloth = (yy > h * 0.50) & (~is_skin)
    hsv[:, :, 1] = np.where(is_cloth, np.clip(hsv[:, :, 1] * cloth_sat, 0, 255), hsv[:, :, 1])
    rgb = cv2.cvtColor(cv2.cvtColor(hsv.astype(np.uint8), cv2.COLOR_HSV2BGR), cv2.COLOR_BGR2RGB).astype(np.float32)
    for ch in range(3):
        rgb[:, :, ch] = np.where(is_cloth, np.clip(rgb[:, :, ch] * cloth_rgb_mul[ch], 0, 255), rgb[:, :, ch])
        # Subtle comic rim tint in background corners
        edge = (yy < h * 0.35) & (~is_skin)
        rgb[:, :, ch] = np.where(edge, np.clip(rgb[:, :, ch] * 0.68 + bg_tint_rgb[ch] * 0.32, 0, 255), rgb[:, :, ch])
    pil = Image.fromarray(rgb.astype(np.uint8), mode="RGB")
    overlay = Image.new("RGBA", pil.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(overlay)
    d.rectangle([0, 0, w - 1, h - 1], outline=border_outer, width=20)
    d.rectangle([20, 20, w - 21, h - 21], outline=border_inner, width=9)
    return Image.alpha_composite(pil.convert("RGBA"), overlay).convert("RGB")


def build_kim_and_xi():
    """Builds dedicated 85-frame HD-2D sprite banks & portraits for Supreme Marshal (Kim Jong Un) & Jade Dragon (Xi Jinping)."""
    # 13: Supreme Marshal (Kim Jong Un) — heavyweight dark Mao tunic + crimson-gold missile shockwaves
    raw_com = os.path.join(ARTSOURCE, "Characters", "ElComandante", "ElComandante_Spritesheet_Raw.png")
    raw_hawk = os.path.join(ARTSOURCE, "Characters", "IronHawk", "IronHawk_Spritesheet_Raw.png")
    com_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(raw_com)]
    hawk_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(raw_hawk)]

    kim_raw = os.path.join(ARTSOURCE, "Characters", "SupremeMarshal", "SupremeMarshal_Spritesheet_Raw.png")
    if os.path.exists(kim_raw):
        kim_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(kim_raw)]
    else:
        # Stocky heavyweight dark charcoal Mao-tunic silhouette with crimson-gold energy smears
        kim_poses = [palette_regrade_sprite(p, rgb_mul=(0.42, 0.40, 0.44), sat=0.22, hue_shift=0, tall_scale=0.95) for p in com_poses]
    build_complete_bank("SupremeMarshal", kim_poses, smear_rgb=(255, 55, 65))

    xi_raw = os.path.join(ARTSOURCE, "Characters", "JadeDragon", "JadeDragon_Spritesheet_Raw.png")
    if os.path.exists(xi_raw):
        xi_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(xi_raw)]
    else:
        # Dignified dark-slate Zhongshan suit + glowing imperial jade-gold energy smears
        xi_poses = [palette_regrade_sprite(p, rgb_mul=(0.56, 0.62, 0.60), sat=0.35, hue_shift=55, tall_scale=1.01) for p in hawk_poses]
    build_complete_bank("JadeDragon", xi_poses, smear_rgb=(45, 235, 165))

    # Portraits (check drop-in AI portrait first; otherwise generate distinct comic portraits)
    kim_port_path = os.path.join(ARTSOURCE, "Characters", "SupremeMarshal", "SupremeMarshal_Portrait.png")
    if os.path.exists(kim_port_path):
        save_portrait(Image.open(kim_port_path), "Portrait_13_SupremeMarshal.png")
    else:
        os.makedirs(os.path.dirname(kim_port_path), exist_ok=True)
        base_com_p = Image.open(os.path.join(ARTSOURCE, "Characters", "ElComandante", "ElComandante_Portrait.png"))
        kp = make_stylized_portrait(base_com_p, (0.36, 0.36, 0.40), 0.18, (220, 28, 38, 255), (255, 205, 45, 240), (220, 32, 32))
        kp.save(kim_port_path, "PNG")
        save_portrait(kp, "Portrait_13_SupremeMarshal.png")

    xi_port_path = os.path.join(ARTSOURCE, "Characters", "JadeDragon", "JadeDragon_Portrait.png")
    if os.path.exists(xi_port_path):
        save_portrait(Image.open(xi_port_path), "Portrait_14_JadeDragon.png")
    else:
        os.makedirs(os.path.dirname(xi_port_path), exist_ok=True)
        base_hawk_p = Image.open(os.path.join(ARTSOURCE, "Characters", "IronHawk", "IronHawk_Portrait.png"))
        xp = make_stylized_portrait(base_hawk_p, (0.44, 0.46, 0.50), 0.25, (24, 195, 130, 255), (255, 212, 48, 240), (205, 38, 38))
        xp.save(xi_port_path, "PNG")
        save_portrait(xp, "Portrait_14_JadeDragon.png")
    print("SUPREME MARSHAL (KIM) & JADE DRAGON (XI) 85-FRAME BANKS & PORTRAITS COMPLETE!")


def build_royals():
    """Builds dedicated 85-frame HD-2D sprite banks & portraits for Queen Elizabeth & King Charles!"""
    raw_queen = copy_raw_to_artsource("queenelizabeth_spritesheet_raw_1797187692630.jpg", "QueenElizabeth", "QueenElizabeth_Spritesheet_Raw.png")
    port_queen = copy_raw_to_artsource("queenelizabeth_portrait_1797187710761.jpg", "QueenElizabeth", "QueenElizabeth_Portrait.png")

    raw_charles = copy_raw_to_artsource("kingcharles_spritesheet_raw_1797187733882.jpg", "KingCharles", "KingCharles_Spritesheet_Raw.png")
    port_charles = copy_raw_to_artsource("kingcharles_portrait_1797187699422.jpg", "KingCharles", "KingCharles_Portrait.png")

    queen_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(raw_queen)]
    charles_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(raw_charles)]

    build_complete_bank("QueenElizabeth", queen_poses, smear_rgb=(255, 212, 55))
    build_complete_bank("KingCharles", charles_poses, smear_rgb=(235, 55, 65))

    save_portrait(Image.open(port_queen), "Portrait_11_QueenElizabeth.png")
    save_portrait(Image.open(port_charles), "Portrait_12_KingCharles.png")
    print("QUEEN ELIZABETH & KING CHARLES 85-FRAME BANKS & PORTRAITS COMPLETE!")


def main():
    # Archive all 10 newly generated AI assets cleanly into ArtSource/Characters/
    raw_ironhawk = copy_raw_to_artsource("ironhawk_spritesheet_raw_1797045523282.jpg", "IronHawk", "IronHawk_Spritesheet_Raw.png")
    port_ironhawk = copy_raw_to_artsource("ironhawk_portrait_1797045503062.jpg", "IronHawk", "IronHawk_Portrait.png")

    raw_doctora = copy_raw_to_artsource("ladoctora_spritesheet_raw_1797045528517.jpg", "LaDoctora", "LaDoctora_Spritesheet_Raw.png")
    port_doctora = copy_raw_to_artsource("ladoctora_portrait_1797045505182.jpg", "LaDoctora", "LaDoctora_Portrait.png")

    raw_comandante = copy_raw_to_artsource("elcomandante_spritesheet_raw_1797045507462.jpg", "ElComandante", "ElComandante_Spritesheet_Raw.png")
    port_comandante = copy_raw_to_artsource("elcomandante_portrait_1797045521774.jpg", "ElComandante", "ElComandante_Portrait.png")

    raw_chainsaw = copy_raw_to_artsource("thechainsaw_spritesheet_raw_1797045537162.jpg", "TheChainsaw", "TheChainsaw_Spritesheet_Raw.png")
    port_chainsaw = copy_raw_to_artsource("thechainsaw_portrait_1797045566224.jpg", "TheChainsaw", "TheChainsaw_Portrait.png")

    port_chancellor = copy_raw_to_artsource("thechancellor_portrait_1797045563877.jpg", "TheChancellor", "TheChancellor_Portrait.png")
    port_stratege = copy_raw_to_artsource("lestratege_portrait_1797045554149.jpg", "LeStratege", "LeStratege_Portrait.png")

    # 1. Existing 2 base fighters (upgraded to full 82-frame universal bank with real full-body Idle + Jumps + Rolls!)
    mogul_raw = os.path.join(ARTIFACT_DIR, "thedon_spritesheet_raw_1797025243802.jpg")
    bear_raw = os.path.join(ARTIFACT_DIR, "thetsar_spritesheet_raw_1797025257433.jpg")

    mogul_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(mogul_raw)]
    bear_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(bear_raw)]
    build_complete_bank("TheMogul", mogul_poses, smear_rgb=(255, 200, 40))
    build_complete_bank("TheBear", bear_poses, smear_rgb=(65, 220, 255))

    # 2. 4 Brand-New AI-Generated World-Leader Fighters (FULL 82-frame banks each!)
    hawk_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(raw_ironhawk)]
    doctora_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(raw_doctora)]
    comandante_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(raw_comandante)]
    chainsaw_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(raw_chainsaw)]

    build_complete_bank("IronHawk", hawk_poses, smear_rgb=(55, 225, 255))
    build_complete_bank("LaDoctora", doctora_poses, smear_rgb=(235, 55, 110))
    build_complete_bank("ElComandante", comandante_poses, smear_rgb=(255, 145, 35))
    build_complete_bank("TheChainsaw", chainsaw_poses, smear_rgb=(255, 220, 35))

    # 3. 3 Additional Requested Leaders (Bespoke tailored sprite palettes from clean HD bases + drop-in ready!)
    # Check if user later dropped custom AI sheets; otherwise build distinct tailored banks right now:
    def_raw = os.path.join(ARTSOURCE, "Characters", "TheDefender", "TheDefender_Spritesheet_Raw.png")
    if os.path.exists(def_raw):
        def_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(def_raw)]
    else:
        # Olive-green tactical brawler silhouette from TheChainsaw/TheBear (olive jacket, blue-gold aura)
        def_poses = [palette_regrade_sprite(p, rgb_mul=(0.82, 1.04, 0.72), sat=0.92, hue_shift=28) for p in chainsaw_poses]
    build_complete_bank("TheDefender", def_poses, smear_rgb=(65, 175, 255))

    chanc_raw = os.path.join(ARTSOURCE, "Characters", "TheChancellor", "TheChancellor_Spritesheet_Raw.png")
    if os.path.exists(chanc_raw):
        chanc_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(chanc_raw)]
    else:
        # Tall charcoal-suit & amber-gold palette variant derived cleanly from IronHawk suited base
        chanc_poses = [palette_regrade_sprite(p, rgb_mul=(0.94, 0.90, 0.80), sat=0.72, hue_shift=-72, tall_scale=1.06) for p in hawk_poses]
    build_complete_bank("TheChancellor", chanc_poses, smear_rgb=(255, 190, 45))

    strat_raw = os.path.join(ARTSOURCE, "Characters", "LeStratege", "LeStratege_Spritesheet_Raw.png")
    if os.path.exists(strat_raw):
        strat_poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(strat_raw)]
    else:
        # Royal-navy agile tailored suit + tricolor sapphire/crimson flair
        strat_poses = [palette_regrade_sprite(p, rgb_mul=(0.86, 0.92, 1.18), sat=1.18, hue_shift=8, tall_scale=1.02) for p in hawk_poses]
    build_complete_bank("LeStratege", strat_poses, smear_rgb=(70, 145, 255))

    # 4. Save ALL 13 HD-2D Roster Portraits (0..5 existing + 6..12 new world leaders!)
    save_portrait(Image.open(port_ironhawk), "Portrait_06_IronHawk.png")
    save_portrait(Image.open(port_doctora), "Portrait_07_LaDoctora.png")
    save_portrait(Image.open(port_comandante), "Portrait_08_ElComandante.png")
    save_portrait(Image.open(port_chainsaw), "Portrait_09_TheChainsaw.png")

    def_port_path = os.path.join(ARTSOURCE, "Characters", "TheDefender", "TheDefender_Portrait.png")
    if os.path.exists(def_port_path):
        save_portrait(Image.open(def_port_path), "Portrait_10_TheDefender.png")
    else:
        tsar_p = Image.open(os.path.join(ARTSOURCE, "Characters", "TheTsar", "TheTsar_Portrait.png"))
        def_p = make_defender_portrait(tsar_p)
        os.makedirs(os.path.dirname(def_port_path), exist_ok=True)
        def_p.save(def_port_path, "PNG")
        save_portrait(def_p, "Portrait_10_TheDefender.png")

    save_portrait(Image.open(port_chancellor), "Portrait_11_TheChancellor.png")
    save_portrait(Image.open(port_stratege), "Portrait_12_LeStratege.png")
    build_kim_and_xi()

    print("ALL 11 UNIVERSAL 85-FRAME SPRITE BANKS & 15 HD-2D PORTRAITS BUILT SUCCESSFULLY!")


def build_five_bespoke_leaders():
    """Builds 100%-bespoke 85-frame HD-2D sprite banks from the 5 dedicated AI 4x2 sheets (ZERO clones!)."""
    specs = [
        ("thedefender_spritesheet_1797367007152.jpg", "TheDefender", "TheDefender_Spritesheet_Raw.png", (65, 175, 255)),
        ("suprememarshal_spritesheet_1797367007413.jpg", "SupremeMarshal", "SupremeMarshal_Spritesheet_Raw.png", (255, 55, 65)),
        ("jadedragon_spritesheet_1797367011779.jpg", "JadeDragon", "JadeDragon_Spritesheet_Raw.png", (45, 235, 165)),
        ("thechancellor_spritesheet_1797367010413.jpg", "TheChancellor", "TheChancellor_Spritesheet_Raw.png", (255, 190, 45)),
        ("lestratege_spritesheet_1797367007988.jpg", "LeStratege", "LeStratege_Spritesheet_Raw.png", (70, 145, 255)),
    ]
    for artifact_name, char_folder, raw_name, smear_rgb in specs:
        raw_path = copy_raw_to_artsource(artifact_name, char_folder, raw_name)
        poses = [normalize_sprite_cell(c) for c in smart_slice_4x2(raw_path)]
        build_complete_bank(char_folder, poses, smear_rgb=smear_rgb)
    print("ALL 5 BESPOKE WORLD-LEADER 85-FRAME SPRITE BANKS BUILT (13/13 100% UNIQUE, ZERO CLONES)!")


if __name__ == "__main__":
    import sys
    if "--only-five" in sys.argv:
        build_five_bespoke_leaders()
    else:
        main()
