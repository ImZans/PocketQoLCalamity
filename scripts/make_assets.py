#!/usr/bin/env python3
"""Generate PocketQoLCalamity textures: 7 HUD action buttons and mod icon."""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "Assets"
ASSETS.mkdir(exist_ok=True)


def base_button(fill, outline):
    s = 4
    size = 44 * s
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle(
        [1 * s, 1 * s, size - 1 * s, size - 1 * s],
        radius=10 * s,
        fill=fill,
        outline=outline,
        width=2 * s,
    )
    return img, d, s


def save_btn(img, name):
    img.resize((44, 44), Image.LANCZOS).save(ASSETS / name)


def rage_button():
    img, d, s = base_button((72, 16, 24, 220), (255, 110, 110, 255))
    # Flame silhouette
    outer = [(22*s, 7*s), (30*s, 17*s), (32*s, 26*s), (28*s, 35*s), (22*s, 37*s),
             (16*s, 35*s), (12*s, 26*s), (15*s, 17*s)]
    d.polygon(outer, fill=(245, 55, 45, 255))
    inner = [(22*s, 15*s), (27*s, 23*s), (26*s, 32*s), (22*s, 34*s), (18*s, 32*s), (17*s, 23*s)]
    d.polygon(inner, fill=(255, 210, 80, 255))
    save_btn(img, "RageButton.png")


def adrenaline_button():
    img, d, s = base_button((18, 36, 78, 220), (110, 235, 255, 255))
    # Lightning bolt
    bolt = [(25*s, 7*s), (14*s, 23*s), (21*s, 23*s), (18*s, 37*s), (31*s, 20*s), (23*s, 20*s)]
    d.polygon(bolt, fill=(95, 240, 255, 255), outline=(225, 252, 255, 255))
    save_btn(img, "AdrenalineButton.png")


def dash_button():
    img, d, s = base_button((22, 52, 74, 220), (150, 240, 220, 255))
    # Triple speed chevrons (>>>)
    for offset, col in [(-7, (110, 200, 220, 220)), (0, (150, 235, 240, 240)), (7, (235, 255, 255, 255))]:
        cx = (22 + offset) * s
        pts = [(cx - 4*s, 12*s), (cx + 4*s, 22*s), (cx - 4*s, 32*s), (cx - 1*s, 32*s), (cx + 7*s, 22*s), (cx - 1*s, 12*s)]
        d.polygon(pts, fill=col)
    save_btn(img, "DashButton.png")


def relocator_button():
    img, d, s = base_button((48, 20, 76, 220), (225, 140, 255, 255))
    # Glowing warp ring + center star
    d.ellipse([9*s, 9*s, 35*s, 35*s], outline=(225, 110, 255, 255), width=3*s)
    d.ellipse([15*s, 15*s, 29*s, 29*s], fill=(160, 65, 235, 220))
    star = [(22*s, 13*s), (24*s, 20*s), (31*s, 22*s), (24*s, 24*s), (22*s, 31*s), (20*s, 24*s), (13*s, 22*s), (20*s, 20*s)]
    d.polygon(star, fill=(255, 230, 255, 255))
    save_btn(img, "RelocatorButton.png")


def set_bonus_button():
    img, d, s = base_button((62, 34, 22, 220), (255, 210, 110, 255))
    # Shield / armor crest
    shield = [(22*s, 8*s), (33*s, 13*s), (31*s, 27*s), (22*s, 36*s), (13*s, 27*s), (11*s, 13*s)]
    d.polygon(shield, fill=(215, 150, 55, 255), outline=(255, 235, 155, 255))
    d.polygon([(22*s, 13*s), (28*s, 16*s), (27*s, 25*s), (22*s, 31*s), (17*s, 25*s), (16*s, 16*s)],
              fill=(180, 45, 65, 255))
    save_btn(img, "SetBonusButton.png")


def accessory_ability_button():
    img, d, s = base_button((24, 38, 82, 220), (255, 215, 100, 255))
    # Radiant amulet gem
    gem = [(22*s, 8*s), (33*s, 22*s), (22*s, 36*s), (11*s, 22*s)]
    d.polygon(gem, fill=(85, 220, 255, 255), outline=(255, 235, 140, 255))
    inner = [(22*s, 14*s), (27*s, 22*s), (22*s, 30*s), (17*s, 22*s)]
    d.polygon(inner, fill=(220, 250, 255, 255))
    save_btn(img, "AccessoryAbilityButton.png")


def weapon_ability_button():
    img, d, s = base_button((68, 22, 42, 220), (255, 180, 110, 255))
    # Glowing sword diagonal + alt-skill spark
    d.line([(12*s, 32*s), (31*s, 13*s)], fill=(235, 245, 255, 255), width=4*s)
    d.line([(13*s, 24*s), (20*s, 31*s)], fill=(255, 200, 80, 255), width=3*s)
    d.line([(10*s, 34*s), (15*s, 29*s)], fill=(170, 95, 45, 255), width=4*s)
    # Skill sparkle top-left
    spark = [(15*s, 9*s), (16.5*s, 13.5*s), (21*s, 15*s), (16.5*s, 16.5*s), (15*s, 21*s), (13.5*s, 16.5*s), (9*s, 15*s), (13.5*s, 13.5*s)]
    d.polygon(spark, fill=(255, 230, 110, 255))
    save_btn(img, "WeaponAbilityButton.png")


def mod_icon():
    s = 4
    size = 80 * s
    img = Image.new("RGBA", (size, size), (32, 12, 22, 255))
    d = ImageDraw.Draw(img)
    # Calamity crimson aura ring
    d.ellipse([10*s, 10*s, 70*s, 70*s], fill=(75, 18, 30, 255), outline=(235, 75, 85, 255), width=3*s)
    # Brimstone flame core
    flame = [(40*s, 16*s), (55*s, 34*s), (58*s, 48*s), (49*s, 61*s), (40*s, 64*s),
             (31*s, 61*s), (22*s, 48*s), (26*s, 34*s)]
    d.polygon(flame, fill=(235, 50, 55, 255))
    inner = [(40*s, 28*s), (49*s, 42*s), (46*s, 55*s), (40*s, 58*s), (34*s, 55*s), (31*s, 42*s)]
    d.polygon(inner, fill=(255, 205, 85, 255))
    # Golden QoL pointer arrow bottom-right
    d.polygon([(52*s, 57*s), (73*s, 65*s), (52*s, 73*s), (58*s, 65*s)], fill=(120, 235, 255, 255))
    d.rectangle([2*s, 2*s, size - 2*s, size - 2*s], outline=(255, 175, 130, 255), width=2*s)
    img.resize((80, 80), Image.LANCZOS).save(ROOT / "icon.png")


if __name__ == "__main__":
    rage_button()
    adrenaline_button()
    dash_button()
    relocator_button()
    set_bonus_button()
    accessory_ability_button()
    weapon_ability_button()
    mod_icon()
    print("calamity addon assets generated")
