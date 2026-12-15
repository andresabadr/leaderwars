import math
import os
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

REPO_ROOT = r"D:\REPOS\SF"
UPGRADED_SRC = os.path.join(REPO_ROOT, "ArtSource", "Upgraded_HD2D")
UNITY_HD2D = os.path.join(REPO_ROOT, "UnityProject", "Assets", "_Project", "Art", "HD2D_Upgraded")

CELL = 640
FOOT_Y = 600


def reink_comic_sprite(rgba: Image.Image, outline_px: int = 3, ink_col=(12, 14, 24, 255)) -> Image.Image:
    """Snaps interpolated alpha to crisp comic edges, sharpens interior detail, and ensures clean 3px ink contour."""
    arr = np.array(rgba, dtype=np.float32)
    alpha = arr[:, :, 3]
    a_clean = np.clip((alpha - 115.0) / 55.0, 0.0, 1.0) * 255.0

    rgb = Image.fromarray(np.clip(arr[:, :, :3], 0, 255).astype(np.uint8), mode="RGB")
    rgb = ImageEnhance.Sharpness(rgb).enhance(1.16)
    a_img = Image.fromarray(a_clean.astype(np.uint8), mode="L")
    core = Image.merge("RGBA", (*rgb.split(), a_img))

    dilated = a_img.filter(ImageFilter.MaxFilter(outline_px * 2 + 1))
    out = Image.new("RGBA", rgba.size, (0, 0, 0, 0))
    solid_ink = Image.new("RGBA", rgba.size, ink_col)
    out.paste(solid_ink, (0, 0), dilated)
    out.alpha_composite(core)
    return out


def deform_anatomical(
    rgba: Image.Image,
    lean_x: float = 0.0,
    knee_bob_y: float = 0.0,
    chest_expand: float = 0.0,
    stride_phase: float = 0.0,
    stride_amp: float = 0.0,
    squash_x: float = 1.0,
    stretch_y: float = 1.0,
    tilt_deg: float = 0.0,
    shift_x: float = 0.0,
    shift_y: float = 0.0,
    upper_shear_x: float = 0.0,
    body_h: float = 480.0,
) -> Image.Image:
    """
    Zero-ghosting anatomical mesh warp via OpenCV cubic remap anchored at FOOT_Y:
    - knee_bob_y: bends lower legs while lowering torso rigidly (realistic knee flexion)
    - lean_x: pivots upper torso smoothly forward/back while keeping feet planted
    - upper_shear_x: adds shoulder/arm wind-up or follow-through twist above the waist
    - chest_expand: subtle breathing expansion around chest height (h in 0.48..0.82)
    - stride_phase / stride_amp: alternating left/right leg scissor + foot lift for fluid walk cycles
    """
    arr = np.array(rgba, dtype=np.uint8)
    h_img, w_img = arr.shape[:2]
    cx = w_img * 0.5

    yy, xx = np.mgrid[0:h_img, 0:w_img].astype(np.float32)

    sx = xx - shift_x
    sy = yy - shift_y

    if abs(tilt_deg) > 0.01:
        rad = math.radians(-tilt_deg)
        cos_a, sin_a = math.cos(rad), math.sin(rad)
        dx = sx - cx
        dy = sy - FOOT_Y
        sx = cx + dx * cos_a - dy * sin_a
        sy = FOOT_Y + dx * sin_a + dy * cos_a

    sx = cx + (sx - cx) / max(0.5, squash_x)
    sy = FOOT_Y + (sy - FOOT_Y) / max(0.5, stretch_y)

    # Normalized anatomical height h in [0..1] (0=feet, 0.45=hips, 0.72=chest, 0.92=head)
    nh = np.clip((FOOT_Y - sy) / body_h, 0.0, 1.25)

    # 1. Realistic knee flexion (upper body drops cleanly without distorting face)
    leg_factor = np.minimum(nh / 0.44, 1.0)
    sy = sy - knee_bob_y * leg_factor

    # 2. Spine/torso lean above ankles
    sx = sx - lean_x * np.power(np.clip(nh, 0.0, 1.15), 1.35)

    # 3. Shoulder/arm thrust or recoil above waist (nh > 0.46)
    if abs(upper_shear_x) > 0.01:
        shoulder_mask = np.exp(-np.square((nh - 0.68) / 0.16))
        sx = sx - upper_shear_x * shoulder_mask

    # 4. Chest breathing expansion & subtle shoulder rise
    if abs(chest_expand) > 0.0001:
        chest_mask = np.exp(-np.square((nh - 0.66) / 0.17))
        sx = cx + (sx - cx) / (1.0 + chest_expand * chest_mask)
        sy = sy + (chest_expand * 42.0) * chest_mask

    # 5. Walk cycle leg scissor & alternating foot lift
    if abs(stride_amp) > 0.01:
        leg_mask = np.clip((0.46 - nh) / 0.30, 0.0, 1.0)
        foot_mask = np.clip((0.26 - nh) / 0.22, 0.0, 1.0)
        side_sign = np.tanh((sx - cx) / 28.0)
        step_sin = math.sin(stride_phase)
        step_cos = math.cos(stride_phase)
        sx = sx - (stride_amp * step_sin * side_sign * leg_mask)
        lift = np.maximum(0.0, side_sign * step_cos) * (stride_amp * 0.44) * foot_mask
        sy = sy + lift
        arm_mask = np.exp(-np.square((nh - 0.68) / 0.14))
        sx = sx + (stride_amp * 0.30 * step_sin * arm_mask)

    warped = cv2.remap(
        arr,
        sx.astype(np.float32),
        sy.astype(np.float32),
        interpolation=cv2.INTER_CUBIC,
        borderMode=cv2.BORDER_CONSTANT,
        borderValue=(0, 0, 0, 0),
    )
    return reink_comic_sprite(Image.fromarray(warped, mode="RGBA"), outline_px=3)


def add_dash_speed_lines(rgba: Image.Image, smear_rgb) -> Image.Image:
    out = Image.new("RGBA", rgba.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(out)
    for y, x0, x1, w in [(190, 50, 260, 5), (275, 25, 290, 7), (365, 60, 275, 5), (455, 40, 240, 4)]:
        d.line([(x0, y), (x1, y)], fill=(smear_rgb[0], smear_rgb[1], smear_rgb[2], 195), width=w)
        d.line([(x0 + 35, y), (x1, y)], fill=(255, 255, 250, 215), width=max(2, w - 3))
    out.alpha_composite(rgba)
    return out


def add_charge_sparks(rgba: Image.Image, smear_rgb) -> Image.Image:
    """Adds crisp comic energy buildup lines behind a Special startup anticipation frame."""
    out = Image.new("RGBA", rgba.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(out)
    cx, cy = 320, 315
    for ang_deg, r0, r1, w in [
        (-150, 120, 245, 5), (-115, 130, 230, 4), (-35, 125, 250, 5),
        (15, 120, 235, 4), (145, 130, 240, 5), (175, 125, 230, 4),
    ]:
        rad = math.radians(ang_deg)
        p0 = (cx + math.cos(rad) * r0, cy + math.sin(rad) * r0)
        p1 = (cx + math.cos(rad) * r1, cy + math.sin(rad) * r1)
        d.line([p0, p1], fill=(smear_rgb[0], smear_rgb[1], smear_rgb[2], 215), width=w)
        p_mid = (cx + math.cos(rad) * (r0 + 25), cy + math.sin(rad) * (r0 + 25))
        d.line([p_mid, p1], fill=(255, 255, 245, 225), width=max(2, w - 2))
    out.alpha_composite(rgba)
    return out


def generate_fighter_inbetweens(folder_name: str, smear_rgb):
    src_dir = os.path.join(UPGRADED_SRC, "Sprites", folder_name)
    unity_dir = os.path.join(UNITY_HD2D, "Sprites", folder_name)
    os.makedirs(src_dir, exist_ok=True)
    os.makedirs(unity_dir, exist_ok=True)

    def load_pose(name):
        return Image.open(os.path.join(src_dir, f"{folder_name}_{name}.png")).convert("RGBA")

    p_idle = load_pose("0_Idle")
    p_light = load_pose("1_AttackLight")
    p_heavy = load_pose("2_AttackHeavy")
    p_launch = load_pose("3_Launcher")
    p_special = load_pose("4_Special")
    p_guard = load_pose("5_Guard")
    p_hit = load_pose("6_Hitstun")
    p_victory = load_pose("7_Victory")
    p_crouch = load_pose("Crouch")
    p_antic = load_pose("Anticipation")

    generated = {}

    def save_frame(key_name: str, img: Image.Image):
        generated[key_name] = img
        fn = f"{folder_name}_{key_name}.png"
        img.save(os.path.join(src_dir, fn), "PNG")
        img.save(os.path.join(unity_dir, fn), "PNG")

    # 1. IDLE 6-FRAME FLUID BREATHING & WEIGHT-SHIFT CYCLE
    idle_params = [
        ("Idle_0", 0.0, 0.0, 0.00, 1.000, 1.000),
        ("Idle_1", 5.0, 6.0, 0.035, 1.012, 0.990),
        ("Idle_2", 9.0, 12.0, 0.060, 1.022, 0.978),
        ("Idle_3", 4.0, 7.0, 0.030, 1.010, 0.992),
        ("Idle_4", -5.0, -5.0, -0.025, 0.990, 1.015),
        ("Idle_5", -2.0, -2.0, -0.010, 0.996, 1.006),
    ]
    for k, lean, bob, chest, sx, sy in idle_params:
        save_frame(k, deform_anatomical(p_idle, lean_x=lean, knee_bob_y=bob, chest_expand=chest, squash_x=sx, stretch_y=sy))

    # 2. WALK FORWARD 6-FRAME ANATOMICAL STRIDE CYCLE
    for i in range(6):
        ph = (i / 6.0) * 2.0 * math.pi
        bob = abs(math.sin(ph)) * 16.0 - 4.0
        lean = 22.0 + math.cos(ph) * 6.0
        save_frame(
            f"WalkF_{i}",
            deform_anatomical(p_idle, lean_x=lean, knee_bob_y=bob, stride_phase=ph, stride_amp=36.0, chest_expand=0.015),
        )

    # 3. WALK BACKWARD 6-FRAME DEFENSIVE RETREAT CYCLE (100% crisp single-head defensive stance)
    for i in range(6):
        ph = -(i / 6.0) * 2.0 * math.pi
        bob = abs(math.sin(ph)) * 14.0 - 2.0
        lean = -20.0 + math.cos(ph) * 5.0
        save_frame(
            f"WalkB_{i}",
            deform_anatomical(p_idle, lean_x=lean, knee_bob_y=bob, stride_phase=ph, stride_amp=30.0, upper_shear_x=-14.0),
        )

    # 4. CROUCH TRANSITION + CROUCH BREATH (3 frames, 100% crisp)
    save_frame("Crouch_0", deform_anatomical(p_guard, knee_bob_y=36.0, lean_x=8.0, squash_x=1.04, stretch_y=0.88))
    save_frame("Crouch_1", p_crouch)
    save_frame("Crouch_2", deform_anatomical(p_crouch, knee_bob_y=9.0, chest_expand=0.04, squash_x=1.025, stretch_y=0.975))

    # 5. DASH FORWARD / BACK (3 frames: Launch Coil -> Sprint with Speed Lines -> Braking Slide)
    save_frame("Dash_0", deform_anatomical(p_antic, lean_x=24.0, knee_bob_y=26.0, squash_x=1.07, stretch_y=0.90))
    save_frame(
        "Dash_1",
        add_dash_speed_lines(
            deform_anatomical(p_idle, lean_x=58.0, knee_bob_y=18.0, squash_x=1.10, stretch_y=0.92, stride_phase=1.2, stride_amp=42.0),
            smear_rgb,
        ),
    )
    save_frame("Dash_2", deform_anatomical(p_idle, lean_x=-26.0, knee_bob_y=20.0, squash_x=1.05, stretch_y=0.93))

    # 6. AIRBORNE JUMP / APEX / FALL (4 frames, 100% crisp)
    save_frame("Air_0", deform_anatomical(p_launch, lean_x=12.0, squash_x=0.92, stretch_y=1.09, shift_y=-14.0))
    save_frame("Air_1", deform_anatomical(p_launch, lean_x=4.0, knee_bob_y=-22.0, squash_x=0.97, stretch_y=0.97, tilt_deg=-4.0))
    save_frame("Air_2", deform_anatomical(p_idle, knee_bob_y=-18.0, squash_x=1.02, stretch_y=0.98, tilt_deg=-6.0))
    save_frame("Air_3", deform_anatomical(p_guard, lean_x=12.0, squash_x=0.95, stretch_y=1.06, shift_y=10.0))

    # 7. ATTACK LIGHT INBETWEENS (Coil Start -> Follow-through Rec1 -> Stance Settle Rec2)
    save_frame("Light_Start", deform_anatomical(p_idle, lean_x=-14.0, upper_shear_x=-20.0, knee_bob_y=10.0, squash_x=0.97, stretch_y=0.98))
    save_frame("Light_Rec1", deform_anatomical(p_light, lean_x=-14.0, upper_shear_x=-18.0, knee_bob_y=8.0, squash_x=0.98, stretch_y=1.01))
    save_frame("Light_Rec2", deform_anatomical(p_idle, lean_x=16.0, upper_shear_x=14.0, knee_bob_y=10.0, squash_x=1.02, stretch_y=0.99))

    # 8. ATTACK HEAVY INBETWEENS (Deep Wind-up Start -> Heavy Follow-through Rec1 -> Momentum Settle Rec2)
    save_frame("Heavy_Start", deform_anatomical(p_antic, lean_x=-30.0, upper_shear_x=-28.0, knee_bob_y=22.0, squash_x=1.04, stretch_y=0.93))
    save_frame("Heavy_Rec1", deform_anatomical(p_heavy, lean_x=-18.0, upper_shear_x=-22.0, knee_bob_y=14.0, squash_x=0.98, stretch_y=1.01))
    save_frame("Heavy_Rec2", deform_anatomical(p_idle, lean_x=24.0, upper_shear_x=18.0, knee_bob_y=16.0, squash_x=1.04, stretch_y=0.96))

    # 9. LAUNCHER INBETWEENS (Deep Low Coil Start -> High Follow-through Rec1 -> Landing Settle Rec2)
    save_frame("Launch_Start", deform_anatomical(p_crouch, lean_x=14.0, knee_bob_y=16.0, squash_x=1.08, stretch_y=0.92))
    save_frame("Launch_Rec1", deform_anatomical(p_launch, lean_x=-12.0, knee_bob_y=14.0, squash_x=0.98, stretch_y=0.97, tilt_deg=5.0))
    save_frame("Launch_Rec2", deform_anatomical(p_idle, lean_x=10.0, knee_bob_y=22.0, squash_x=1.04, stretch_y=0.94))

    # 10. SPECIAL / HYPER INBETWEENS (Energy Charge Start -> Release Follow-through Rec1 -> Settle Rec2)
    save_frame(
        "Spec_Start",
        add_charge_sparks(
            deform_anatomical(p_antic, lean_x=-24.0, knee_bob_y=20.0, chest_expand=0.07, squash_x=1.05, stretch_y=0.93),
            smear_rgb,
        ),
    )
    save_frame("Spec_Rec1", deform_anatomical(p_special, lean_x=-16.0, upper_shear_x=-16.0, knee_bob_y=12.0, squash_x=0.98, stretch_y=1.02))
    save_frame("Spec_Rec2", deform_anatomical(p_idle, lean_x=18.0, knee_bob_y=14.0, chest_expand=0.03, squash_x=1.03, stretch_y=0.97))

    # 11. GUARD INBETWEENS (Raise Guard In -> Blockstun Recoil Push)
    save_frame("Guard_In", deform_anatomical(p_guard, lean_x=12.0, knee_bob_y=-10.0, squash_x=1.02, stretch_y=1.03))
    save_frame("Guard_Push", deform_anatomical(p_guard, lean_x=-26.0, knee_bob_y=20.0, squash_x=0.94, stretch_y=1.04))

    # 12. HITSTUN / LAUNCH RECOIL INBETWEENS (Impact Snap-In -> Deep Recoil -> Recovery Stagger)
    save_frame("Hit_0", deform_anatomical(p_hit, lean_x=18.0, tilt_deg=-8.0, squash_x=1.06, stretch_y=0.95))
    save_frame("Hit_2", deform_anatomical(p_hit, lean_x=-26.0, squash_x=0.92, stretch_y=1.08, tilt_deg=9.0))
    save_frame("Hit_3", deform_anatomical(p_idle, lean_x=-28.0, knee_bob_y=26.0, upper_shear_x=-16.0, tilt_deg=6.0))

    # 13. VICTORY INBETWEENS (Stance Rise -> Triumphant Overshoot Pop)
    save_frame("Vic_0", deform_anatomical(p_idle, lean_x=-10.0, knee_bob_y=-14.0, chest_expand=0.07, squash_x=0.97, stretch_y=1.05))
    save_frame("Vic_1", deform_anatomical(p_victory, lean_x=4.0, chest_expand=0.05, squash_x=0.95, stretch_y=1.07, shift_y=-12.0))

    # Build Visual Contact Sheet (7 columns x 7 rows = 47 crisp inbetweens)
    keys = list(generated.keys())
    cols = 7
    rows = math.ceil(len(keys) / cols)
    thumb = 256
    sheet = Image.new("RGBA", (cols * thumb, rows * thumb), (18, 22, 34, 255))
    draw = ImageDraw.Draw(sheet)
    for idx, k in enumerate(keys):
        r, c = divmod(idx, cols)
        im_t = generated[k].resize((thumb, thumb), Image.Resampling.LANCZOS)
        sheet.alpha_composite(im_t, (c * thumb, r * thumb))
        draw.rectangle([c * thumb + 4, r * thumb + 4, c * thumb + 150, r * thumb + 26], fill=(10, 12, 20, 200))
        draw.text((c * thumb + 10, r * thumb + 9), k, fill=(255, 225, 90, 255))

    sheet_path = os.path.join(src_dir, f"{folder_name}_Inbetweens_Sheet.png")
    sheet.save(sheet_path, "PNG")
    print(f"[{folder_name}] Generated {len(keys)} ZERO-GHOSTING crisp anatomical inbetweens! Sheet: {sheet_path}")


if __name__ == "__main__":
    generate_fighter_inbetweens("TheMogul", smear_rgb=(255, 200, 40))
    generate_fighter_inbetweens("TheBear", smear_rgb=(65, 220, 255))
    print("ALL ZERO-GHOSTING CHARACTER INBETWEENS COMPLETE!")
