import os
from PIL import Image, ImageDraw

REPO_ROOT = r"D:\REPOS\SF"
UI_SRC = os.path.join(REPO_ROOT, "ArtSource", "UI_Modern_16x9")
UNITY_UI = os.path.join(REPO_ROOT, "UnityProject", "Assets", "_Project", "Art", "UI")
os.makedirs(UNITY_UI, exist_ok=True)

# 1. Copy crisp modern Title Screen artwork (keep clean art + branding)
Image.open(os.path.join(UI_SRC, "01_TitleScreen_16x9.jpg")).convert("RGB").save(
    os.path.join(UNITY_UI, "UI_ModernTitle_BG.png"), "PNG"
)

# 2. Generate crisp slanted parallelogram card sprite (white tintable with gold/cyan beveled border)
def make_angled_card(path, w=640, h=120, slant=28, fill=(24, 34, 54, 225), border=(110, 185, 255, 255), border_w=4):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pts = [(slant, 4), (w - 4, 4), (w - slant, h - 4), (4, h - 4)]
    d.polygon(pts, fill=fill)
    # Draw crisp beveled outline
    for i in range(border_w):
        inset = [(slant + i, 4 + i), (w - 4 - i, 4 + i), (w - slant - i, h - 4 - i), (4 + i, h - 4 - i)]
        d.polygon(inset, outline=border)
    img.save(path, "PNG")

make_angled_card(
    os.path.join(UNITY_UI, "UI_Card_Dark.png"),
    fill=(22, 33, 52, 232), border=(85, 135, 185, 230), border_w=3
)
make_angled_card(
    os.path.join(UNITY_UI, "UI_Card_Gold.png"),
    fill=(195, 92, 28, 240), border=(255, 215, 78, 255), border_w=4
)
make_angled_card(
    os.path.join(UNITY_UI, "UI_Tab_Active.png"),
    w=340, h=76, slant=22, fill=(245, 184, 32, 255), border=(255, 240, 165, 255), border_w=3
)
make_angled_card(
    os.path.join(UNITY_UI, "UI_Tab_Idle.png"),
    w=340, h=76, slant=22, fill=(24, 34, 52, 235), border=(72, 112, 152, 220), border_w=2
)

# 3. Generate sleek dark framed esports panel with chamfered corners
def make_chamfer_panel(path, w=860, h=640, cut=24, fill=(14, 21, 36, 238), border=(76, 130, 185, 220)):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pts = [
        (cut, 4), (w - cut, 4), (w - 4, cut), (w - 4, h - cut),
        (w - cut, h - 4), (cut, h - 4), (4, h - cut), (4, cut)
    ]
    d.polygon(pts, fill=fill)
    d.polygon(pts, outline=border, width=3)
    # Subtle top-left gold accent bar
    d.line([(cut, 4), (cut + 150, 4)], fill=(255, 200, 56, 255), width=5)
    img.save(path, "PNG")

make_chamfer_panel(os.path.join(UNITY_UI, "UI_Panel_Esports.png"))

# 4. Generate clean Fightstick & Button Map diagram for the Options screen
def make_fightstick_diagram(path, w=760, h=460):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # Fightstick body
    d.rounded_rectangle([60, 75, 700, 385], radius=24, fill=(24, 35, 52, 235), outline=(100, 165, 220, 230), width=4)
    d.rounded_rectangle([82, 95, 678, 365], radius=16, fill=(16, 24, 38, 235), outline=(52, 82, 115, 200), width=2)
    # Joystick base & balltop
    d.ellipse([142, 182, 258, 298], fill=(32, 46, 68, 255), outline=(95, 155, 210, 220), width=3)
    d.ellipse([172, 212, 228, 268], fill=(60, 175, 245, 255), outline=(220, 245, 255, 255), width=4)

    # 8 Arcade buttons (Top row: L, M, H, S; Bottom row: A1, A2, Dash, Viral)
    buttons = [
        (330, 175, (255, 205, 60, 255)),   # L
        (425, 155, (255, 155, 45, 255)),   # M
        (520, 155, (245, 78, 72, 255)),    # H
        (615, 175, (80, 210, 255, 255)),   # S (Launcher)
        (330, 275, (72, 225, 140, 255)),   # A1
        (425, 255, (72, 195, 255, 255)),   # A2
        (520, 255, (195, 120, 255, 255)),  # Dash (L+M)
        (615, 275, (255, 70, 130, 255)),   # Factor Viral
    ]
    for cx, cy, col in buttons:
        d.ellipse([cx - 34, cy - 34, cx + 34, cy + 34], fill=(18, 28, 44, 255), outline=col, width=5)
        d.ellipse([cx - 22, cy - 22, cx + 22, cy + 22], fill=(col[0], col[1], col[2], 70), outline=(255, 255, 255, 220), width=2)

    img.save(path, "PNG")

make_fightstick_diagram(os.path.join(UNITY_UI, "UI_Fightstick_Map.png"))
print("Modern 16:9 UI sprite assets generated cleanly.")
