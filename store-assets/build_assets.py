#!/usr/bin/env python3
"""Build PDFPack by GrafiGrow Store visual assets (v1.0.0) and app.ico."""
import os
import shutil
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "store-assets")
ASSETS = os.path.join(ROOT, "assets")
MSIX_ASSETS = os.path.join(ROOT, "store", "msix", "Assets")

SS = 2048

BODY = (0x0E, 0x14, 0x1B, 255)
BORDER = (0x22, 0xD3, 0xEE, 255)
CYAN = (0x00, 0xE5, 0xFF, 255)
GREEN = (0x34, 0xD3, 0x99, 255)
CORAL = (0xF8, 0x71, 0x71, 255)
AMBER = (0xFF, 0x91, 0x00, 255)
WHITE = (255, 255, 255, 255)
BG = (0x0A, 0x0F, 0x14, 255)
SUB = (0xC7, 0xD0, 0xD8, 255)
SHEET_BACK = (0x24, 0x30, 0x42, 255)

FONT_BOLD = r"C:\Windows\Fonts\segoeuib.ttf"
FONT_REG = r"C:\Windows\Fonts\segoeui.ttf"

TITLE = "PDFPack by GrafiGrow"
TAGLINE = "Offline PDF Merger, Splitter & Image-to-PDF"


def draw_pdfpack(size=SS):
    im = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    pad = size * 0.03
    r = size * 0.22
    bw = int(size * 0.045)
    d.rounded_rectangle([pad, pad, size - pad, size - pad], radius=r, fill=BODY, outline=BORDER, width=bw)

    # Back stacked page (subtle slate)
    d.rounded_rectangle([size * 0.30, size * 0.19, size * 0.76, size * 0.75], radius=size * 0.05, fill=SHEET_BACK, outline=CYAN, width=int(size * 0.018))

    # Front main crisp white page
    x0, y0, x1, y1 = size * 0.23, size * 0.25, size * 0.69, size * 0.81
    d.rounded_rectangle([x0, y0, x1, y1], radius=size * 0.05, fill=WHITE)

    # Red/Coral top header stripe inside page ("PDF" accent feel without tiny text)
    d.rounded_rectangle([x0 + size * 0.05, y0 + size * 0.06, x1 - size * 0.05, y0 + size * 0.15], radius=size * 0.02, fill=CORAL)
    # Clean horizontal content lines
    d.rounded_rectangle([x0 + size * 0.05, y0 + size * 0.21, x1 - size * 0.08, y0 + size * 0.25], radius=size * 0.015, fill=SHEET_BACK)
    d.rounded_rectangle([x0 + size * 0.05, y0 + size * 0.29, x1 - size * 0.14, y0 + size * 0.33], radius=size * 0.015, fill=SHEET_BACK)
    d.rounded_rectangle([x0 + size * 0.05, y0 + size * 0.37, x1 - size * 0.10, y0 + size * 0.41], radius=size * 0.015, fill=CYAN)

    # Emerald circular "pack/plus" badge on bottom-right corner
    cx, cy, br = size * 0.71, size * 0.71, size * 0.13
    d.ellipse([cx - br, cy - br, cx + br, cy + br], fill=GREEN, outline=BODY, width=int(size * 0.025))
    arm = size * 0.065
    thick = int(size * 0.028)
    d.line([(cx - arm, cy), (cx + arm, cy)], fill=BODY, width=thick)
    d.line([(cx, cy - arm), (cx, cy + arm)], fill=BODY, width=thick)
    return im


def main():
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(ASSETS, exist_ok=True)
    os.makedirs(MSIX_ASSETS, exist_ok=True)

    master = draw_pdfpack(SS)
    master.resize((512, 512), Image.LANCZOS).save(os.path.join(ASSETS, "icon-512.png"))
    ico_sizes = [(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)]
    master.resize((256, 256), Image.LANCZOS).save(os.path.join(ASSETS, "app.ico"), format="ICO", sizes=ico_sizes)

    for name, s in [("icon-512", 512), ("icon-300", 300), ("tile-310", 310), ("tile-150", 150), ("tile-71", 71), ("tile-44", 44), ("logo-50", 50)]:
        master.resize((s, s), Image.LANCZOS).save(os.path.join(OUT, f"{name}.png"))

    wide = Image.new("RGBA", (310, 150), BG)
    wd = ImageDraw.Draw(wide)
    icon_small = master.resize((80, 80), Image.LANCZOS)
    wide.paste(icon_small, (16, 35), icon_small)
    f1 = ImageFont.truetype(FONT_BOLD, 21)
    f2 = ImageFont.truetype(FONT_REG, 18)
    wd.text((112, 47), "PDFPack", font=f1, fill=WHITE)
    wd.text((112, 76), "by GrafiGrow", font=f2, fill=SUB)
    wide.save(os.path.join(OUT, "tile-wide-310x150.png"))

    splash = Image.new("RGBA", (620, 300), BG)
    sd = ImageDraw.Draw(splash)
    icon_mid = master.resize((136, 136), Image.LANCZOS)
    splash.paste(icon_mid, (242, 30), icon_mid)
    f_title = ImageFont.truetype(FONT_BOLD, 30)
    tw = sd.textlength(TITLE, font=f_title)
    sd.text(((620 - tw) / 2, 186), TITLE, font=f_title, fill=WHITE)
    f_sub = ImageFont.truetype(FONT_REG, 19)
    tw3 = sd.textlength(TAGLINE, font=f_sub)
    sd.text(((620 - tw3) / 2, 232), TAGLINE, font=f_sub, fill=SUB)
    splash.save(os.path.join(OUT, "splash-620x300.png"))

    banner = Image.new("RGBA", (1280, 640), BG)
    bd = ImageDraw.Draw(banner)
    icon_big = master.resize((220, 220), Image.LANCZOS)
    banner.paste(icon_big, (530, 120), icon_big)
    f_b1 = ImageFont.truetype(FONT_BOLD, 50)
    bw1 = bd.textlength(TITLE, font=f_b1)
    bd.text(((1280 - bw1) / 2, 375), TITLE, font=f_b1, fill=WHITE)
    f_b2 = ImageFont.truetype(FONT_REG, 26)
    bw2 = bd.textlength(TAGLINE + " | 100% Free & Offline", font=f_b2)
    bd.text(((1280 - bw2) / 2, 448), TAGLINE + " | 100% Free & Offline", font=f_b2, fill=SUB)
    banner.save(os.path.join(OUT, "banner-1280x640.png"))

    msix_map = {
        "logo-50.png": "StoreLogo.png",
        "tile-150.png": "Square150x150Logo.png",
        "tile-44.png": "Square44x44Logo.png",
        "tile-wide-310x150.png": "Wide310x150Logo.png",
        "tile-310.png": "Square310x310Logo.png",
        "tile-71.png": "Square71x71Logo.png",
        "splash-620x300.png": "SplashScreen.png",
    }
    for src_n, dst_n in msix_map.items():
        shutil.copy2(os.path.join(OUT, src_n), os.path.join(MSIX_ASSETS, dst_n))

    print("Generated all PDFPack icons, tiles, and MSIX assets successfully.")


if __name__ == "__main__":
    main()
