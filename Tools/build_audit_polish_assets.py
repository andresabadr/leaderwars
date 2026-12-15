import math
import os
from PIL import Image, ImageDraw, ImageFont

REPO_ROOT = r"D:\REPOS\SF"
UI_SRC = os.path.join(REPO_ROOT, "ArtSource", "UI_Modern_16x9")
UNITY_UI = os.path.join(REPO_ROOT, "UnityProject", "Assets", "_Project", "Art", "UI")
UNITY_VFX = os.path.join(REPO_ROOT, "UnityProject", "Assets", "_Project", "Art", "VFX")
os.makedirs(UNITY_UI, exist_ok=True)
os.makedirs(UNITY_VFX, exist_ok=True)


def get_font(size):
    for name in ["segoeuib.ttf", "arialbd.ttf", "calibrib.ttf", "DejaVuSans-Bold.ttf"]:
        path = os.path.join(r"C:\Windows\Fonts", name)
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default()


# 1. Regenerate Fightstick Diagram with CRISP BUTTON LABELS inside & around each button!
def make_labeled_fightstick(path, w=820, h=460):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    f_big = get_font(24)
    f_sm = get_font(16)

    # Fightstick body
    d.rounded_rectangle([55, 70, 765, 390], radius=26, fill=(22, 33, 50, 240), outline=(96, 165, 224, 240), width=4)
    d.rounded_rectangle([78, 92, 742, 368], radius=16, fill=(14, 22, 36, 240), outline=(50, 82, 118, 210), width=2)

    # Joystick + direction arrows
    jx, jy = 185, 235
    d.ellipse([jx - 62, jy - 62, jx + 62, jy + 62], fill=(30, 44, 66, 255), outline=(95, 155, 210, 225), width=3)
    d.ellipse([jx - 30, jy - 30, jx + 30, jy + 30], fill=(55, 178, 248, 255), outline=(225, 246, 255, 255), width=4)
    d.text((jx, jy + 78), "WASD / STICK", fill=(180, 220, 255, 255), font=f_sm, anchor="mm")

    # 8 Arcade buttons with crisp text labels
    buttons = [
        (340, 175, (255, 205, 60, 255), "L", "U / Z"),
        (445, 155, (255, 155, 45, 255), "M", "I / X"),
        (550, 155, (245, 78, 72, 255), "H", "O / C"),
        (655, 175, (80, 210, 255, 255), "S", "J / V"),
        (340, 290, (72, 225, 140, 255), "A1", "K / Q"),
        (445, 270, (72, 195, 255, 255), "A2", "L / E"),
        (550, 270, (195, 120, 255, 255), "DSH", "L+M"),
        (655, 290, (255, 70, 130, 255), "VRL", "L+M+H+S"),
    ]
    for cx, cy, col, short_lbl, sub_lbl in buttons:
        d.ellipse([cx - 38, cy - 38, cx + 38, cy + 38], fill=(16, 26, 42, 255), outline=col, width=5)
        d.ellipse([cx - 28, cy - 28, cx + 28, cy + 28], fill=(col[0], col[1], col[2], 65), outline=(255, 255, 255, 180), width=2)
        d.text((cx, cy - 2), short_lbl, fill=(255, 255, 255, 255), font=f_big, anchor="mm")
        sub_y = cy - 54 if cy < 220 else cy + 54
        d.text((cx, sub_y), sub_lbl, fill=col, font=f_sm, anchor="mm")

    img.save(path, "PNG")


# 2. Generate crisp HD-2D Energy Projectiles (Gold Media Blast & Cyan Ice Kodiak Wave)
def make_energy_projectile(path, core_rgb, glow_rgb, w=256, h=128):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # Angular faceted outer plasma trail pointing right
    outer = [(18, 64), (72, 28), (150, 14), (242, 46), (252, 64), (242, 82), (150, 114), (72, 100)]
    mid = [(56, 64), (105, 36), (175, 26), (236, 52), (242, 64), (236, 76), (175, 102), (105, 92)]
    core = [(112, 64), (154, 44), (218, 48), (230, 64), (218, 80), (154, 84)]
    d.polygon(outer, fill=(glow_rgb[0], glow_rgb[1], glow_rgb[2], 145), outline=(255, 255, 255, 200))
    d.polygon(mid, fill=(core_rgb[0], core_rgb[1], core_rgb[2], 230))
    d.polygon(core, fill=(255, 255, 245, 255))
    # Angular lightning spikes
    d.polygon([(8, 42), (62, 50), (34, 62)], fill=(glow_rgb[0], glow_rgb[1], glow_rgb[2], 210))
    d.polygon([(12, 88), (64, 78), (38, 66)], fill=(glow_rgb[0], glow_rgb[1], glow_rgb[2], 210))
    img.save(path, "PNG")


make_labeled_fightstick(os.path.join(UNITY_UI, "UI_Fightstick_Map.png"))
make_energy_projectile(os.path.join(UNITY_VFX, "VFX_Proj_GoldBlast.png"), (255, 200, 40), (255, 115, 18))
make_energy_projectile(os.path.join(UNITY_VFX, "VFX_Proj_IceWave.png"), (75, 225, 255), (25, 120, 245))
print("Labeled fightstick and HD-2D energy projectiles generated.")
