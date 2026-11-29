#!/usr/bin/env python3
"""
Gera as artes de divulgacao usadas no README (docs/img/), no mesmo padrao
visual do jogo: sprites em pixel art ampliados sem suavizar, a fonte pixel
3x5 do jogo e a paleta roxo/dourado da interface.

Uso (na raiz do projeto, depois de tools/generate_assets.py):
    python3 tools/readme_art.py [pasta_com_capturas_de_tela]
"""
import glob
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import generate_assets as G  # noqa: E402  (fonte pixel e contorno)

ROOT = G.ROOT
SPR = G.SPR
OUT = os.path.join(ROOT, "docs", "img")
GOLD = (255, 214, 70, 255)
PURPLE = (30, 18, 58, 255)
DARK = (14, 8, 30, 255)
SHADOW = (20, 10, 40, 255)


def spr(name, k=1, flip=False):
    im = Image.open(os.path.join(SPR, name + ".png")).convert("RGBA")
    if flip:
        im = im.transpose(Image.FLIP_LEFT_RIGHT)
    return im.resize((im.width * k, im.height * k), Image.NEAREST) if k != 1 else im


def text(img, x, y, s, color, scale, center=True, shadow=SHADOW):
    G.draw_text(img, x, y, s, color, scale=scale, center=center, shadow=shadow)


def text_img(s, color, scale, shadow=SHADOW):
    w, h = G.text_size(s, scale)
    im = Image.new("RGBA", (w + scale * 2, h + scale * 2), (0, 0, 0, 0))
    G.draw_text(im, 0, 0, s, color, scale=scale, shadow=shadow)
    return im


def logo(scale=12):
    """Logotipo do jogo redesenhado na escala pedida (pixel nitido)."""
    big = spr("UI/logo")
    base = big.resize((big.width // 8, big.height // 8), Image.NEAREST)
    return base.resize((base.width * scale, base.height * scale), Image.NEAREST)


def cover(path, w, h):
    im = Image.open(path).convert("RGB")
    s = max(w / im.width, h / im.height)
    im = im.resize((math.ceil(im.width * s), math.ceil(im.height * s)), Image.LANCZOS)
    x = (im.width - w) // 2
    y = (im.height - h) // 2
    return im.crop((x, y, x + w, y + h)).convert("RGBA")


def gradient(w, h, top, bottom):
    a = np.zeros((h, w, 4), np.float32)
    t = np.linspace(0, 1, h)[:, None]
    for i in range(4):
        a[:, :, i] = top[i] * (1 - t) + bottom[i] * t
    return Image.fromarray(a.astype(np.uint8))


def vignette(w, h, strength=200):
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    r = np.sqrt(((x / w) * 2 - 1) ** 2 * 0.9 + ((y / h) * 2 - 1) ** 2 * 1.1)
    a = np.zeros((h, w, 4), np.uint8)
    a[:, :, 3] = (np.clip((r - 0.6) / 0.8, 0, 1) ** 1.6 * strength).astype(np.uint8)
    return Image.fromarray(a)


def ground(w, k=2, tile="frente"):
    top = spr(f"Props/{tile}_top", k)
    fill = spr(f"Props/{tile}_fill", k)
    g = Image.new("RGBA", (w, top.height + fill.height), (0, 0, 0, 0))
    for x in range(0, w, top.width):
        g.alpha_composite(top, (x, 0))
        g.alpha_composite(fill, (x, top.height))
    return g


def glow(img, cx, cy, r, color, alpha=120):
    y, x = np.mgrid[0:r * 2, 0:r * 2].astype(np.float32)
    d = np.sqrt((x - r) ** 2 + (y - r) ** 2) / r
    a = np.zeros((r * 2, r * 2, 4), np.uint8)
    a[:, :, :3] = color[:3]
    a[:, :, 3] = (np.clip(1 - d, 0, 1) ** 2 * alpha).astype(np.uint8)
    img.alpha_composite(Image.fromarray(a), (cx - r, cy - r))


def shadow_under(img, cx, y, w):
    sh = Image.new("RGBA", (w, w // 4), (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse([0, 0, w - 1, w // 4 - 1], fill=(0, 0, 0, 110))
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(3)), (cx - w // 2, y - w // 8))


def place(img, sprite, cx, ground_y, shadow=True):
    if shadow:
        shadow_under(img, cx, ground_y, int(sprite.width * 0.7))
    img.alpha_composite(sprite, (cx - sprite.width // 2, ground_y - sprite.height))


# ---------------------------------------------------------------------------

def banner():
    W, H = 1280, 640
    img = cover(os.path.join(ROOT, "Assets", "Resources", "Backgrounds", "capa_blur.png"), W, H)
    img.alpha_composite(gradient(W, H, (40, 20, 80, 110), (14, 8, 30, 235)))
    # raios de luz
    rays = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(rays)
    for x0, wdt in ((300, 110), (620, 70), (960, 130)):
        d.polygon([(x0, 0), (x0 + wdt, 0), (x0 + wdt * 2 - 60, H), (x0 - 40, H)], fill=(255, 240, 200, 24))
    img.alpha_composite(rays.filter(ImageFilter.GaussianBlur(18)))

    # titulo no centro
    lg = logo(11)
    glow(img, W // 2, 30 + lg.height // 2, 320, (255, 200, 90), 70)
    img.alpha_composite(lg, (W // 2 - lg.width // 2, 26))
    tag = text_img("15 MINUTOS. 4 FASES. 1 DIPLOMA.", GOLD, 4)
    img.alpha_composite(tag, (W // 2 - tag.width // 2, 26 + lg.height + 16))
    sub = text_img("UMA JORNADA ACADÊMICA EM PIXEL ART", (235, 230, 255, 255), 2)
    img.alpha_composite(sub, (W // 2 - sub.width // 2, 26 + lg.height + 66))

    # chao e personagens nas laterais
    gl = ground(W, 2)
    gy = H - 130
    img.alpha_composite(gl, (0, gy))
    feet = gy + 8
    adilg = spr("NPC/adilg0", 2)
    glow(img, 110, 170, 110, (255, 240, 180), 90)
    img.alpha_composite(adilg, (110 - adilg.width // 2, 70))
    place(img, spr("Player/jogador2_shoot", 3), 150, feet)
    place(img, spr("Player/jogador1_attack", 3), 320, feet)
    book = spr("Projectiles/book0", 3)
    img.alpha_composite(book, (470, feet - 120))
    place(img, spr("Enemies/aeds1_attack_m", 3), 870, feet)
    tcc = spr("Bosses/tcc_idle0_m", 3)
    glow(img, 1130, feet - tcc.height // 2, 220, (255, 60, 80), 60)
    place(img, tcc, 1110, feet)
    for (px, py) in ((660, 430), (760, 470), (1000, 120)):
        p = spr("Items/point0", 3)
        glow(img, px + p.width // 2, py + p.height // 2, 46, (90, 255, 140), 110)
        img.alpha_composite(p, (px, py))
    img.alpha_composite(vignette(W, H, 170))
    cred = text_img("POR HÁLISSON PIOVEZANA E LUANA FERREIRA", (230, 226, 250, 255), 2)
    img.alpha_composite(cred, (W // 2 - cred.width // 2, H - 34))
    img.convert("RGB").save(os.path.join(OUT, "banner.png"), optimize=True)


def play_button():
    S = 2
    W, H = 340 * S, 76 * S
    img = Image.new("RGBA", (W + 16, H + 20), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # sombra, corpo dourado com degrade, borda clara
    d.rounded_rectangle([8, 14, W + 8, H + 14], radius=26, fill=(60, 30, 10, 160))
    body = gradient(W, H, (255, 226, 110, 255), (240, 160, 40, 255))
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, W - 1, H - 1], radius=26, fill=255)
    img.paste(body, (8, 6), mask)
    d.rounded_rectangle([8, 6, W + 7, H + 5], radius=26, outline=(255, 246, 200, 255), width=4)
    sheen = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(sheen).rounded_rectangle([16, 12, W, H // 2], radius=20, fill=(255, 255, 255, 46))
    img.alpha_composite(sheen)
    # icone de play
    cx, cy = 8 + 70, 6 + H // 2
    d.ellipse([cx - 40, cy - 40, cx + 40, cy + 40], fill=PURPLE)
    d.polygon([(cx - 13, cy - 22), (cx - 13, cy + 22), (cx + 24, cy)], fill=GOLD)
    t1 = text_img("JOGAR AGORA", PURPLE, 6, shadow=(255, 240, 180, 255))
    img.alpha_composite(t1, (150, 6 + 22))
    t2 = text_img("NO NAVEGADOR - GRÁTIS", (90, 50, 30, 255), 2, shadow=None)
    img.alpha_composite(t2, (154, 6 + 22 + t1.height + 6))
    img.save(os.path.join(OUT, "botao-jogar.png"), optimize=True)


def gameplay_gif():
    W, H = 720, 240
    k = 2
    bg = cover(os.path.join(ROOT, "Assets", "Resources", "Backgrounds", "frente.png"), W + 400, H)
    gl = ground(W + 200, k)
    gy = H - 60
    run = [spr(f"Player/jogador1_run{i}", k) for i in range(4)]
    attack = spr("Player/jogador1_attack", k)
    shake = [spr(f"Player/jogador1_shake{i}", k) for i in range(4)]
    enemy = [spr(f"Enemies/aeds1_walk{i}_m", k) for i in range(2)]
    frames = []
    for f in range(44):
        img = Image.new("RGBA", (W, H))
        scroll = min(f, 22)
        img.alpha_composite(bg.crop((scroll * 6, 0, scroll * 6 + W, H)))
        img.alpha_composite(gradient(W, H, (30, 16, 60, 40), (14, 8, 30, 120)))
        img.alpha_composite(gl.crop(((scroll * 14) % 96, 0, (scroll * 14) % 96 + W, H - gy)), (0, gy))
        feet = gy + 6
        px = 190
        if f < 22:
            hero = attack if 16 <= f <= 18 else run[f % 4]
            ex = 600 - f * 20
            if f < 18:
                place(img, enemy[f % 2], ex, feet)
            elif f < 22:   # papel amassado + particulas
                for i in range(10):
                    a = i * 0.63 + f
                    r = (f - 17) * 14
                    x = int(ex + math.cos(a) * r)
                    y = int(feet - 60 + math.sin(a) * r)
                    ImageDraw.Draw(img).rectangle([x, y, x + 6, y + 6], fill=(245, 240, 225, 255))
            place(img, hero, px, feet)
        else:
            place(img, shake[(f // 2) % 4], px, feet)
            if f >= 24:
                t = text_img("APROVADO!", GOLD, 6)
                bob = int(math.sin(f * 0.7) * 4)
                img.alpha_composite(t, (W // 2 - t.width // 2 + 100, 50 + bob))
                for (fx, fy, c) in ((470, 60, (255, 120, 120)), (650, 40, (120, 200, 255)), (380, 36, (255, 230, 120))):
                    r = ((f - 24) % 10) * 7
                    for i in range(12):
                        a = i * math.pi / 6
                        x = int(fx + math.cos(a) * r)
                        y = int(fy + math.sin(a) * r)
                        ImageDraw.Draw(img).rectangle([x, y, x + 4, y + 4], fill=c + (255,))
        img.alpha_composite(vignette(W, H, 140))
        frames.append(img.convert("RGB").quantize(colors=64, method=Image.MEDIANCUT, dither=Image.NONE))
    frames[0].save(os.path.join(OUT, "gameplay.gif"), save_all=True, append_images=frames[1:],
                   duration=90, loop=0, optimize=True, disposal=1)


def lineup(title, entries, W=1280, H=420, k=3):
    img = gradient(W, H, (34, 20, 66, 255), (14, 8, 30, 255))
    img.alpha_composite(vignette(W, H, 120))
    t = text_img(title, GOLD, 5)
    img.alpha_composite(t, (W // 2 - t.width // 2, 22))
    gy = H - 70
    gl = ground(W, 2, "cantina" if "VIL" in title else "frente")
    img.alpha_composite(gl.crop((0, 0, W, 60)), (0, gy))
    sprites = [spr(name, kk or k) for (name, _, kk) in entries]
    gap = (W - sum(sp.width for sp in sprites)) / (len(sprites) + 1)
    x = gap
    for (name, label, kk), s in zip(entries, sprites):
        cx = int(x + s.width / 2)
        x += s.width + gap
        if label.startswith("ADILG"):
            glow(img, cx, gy - s.height // 2, 90, (255, 240, 180), 80)
            img.alpha_composite(s, (cx - s.width // 2, gy - s.height - 10))
        else:
            place(img, s, cx, gy + 6)
        lab = text_img(label, (255, 236, 160, 255), 2)
        plate = Image.new("RGBA", (lab.width + 24, lab.height + 12), (0, 0, 0, 0))
        ImageDraw.Draw(plate).rounded_rectangle([0, 0, plate.width - 1, plate.height - 1], radius=8,
                                                fill=(14, 8, 30, 220), outline=(255, 214, 70, 160))
        img.alpha_composite(plate, (cx - plate.width // 2, gy + 18))
        img.alpha_composite(lab, (cx - lab.width // 2, gy + 24))
    return img


def cast():
    herois = lineup("HERÓIS", [
        ("Player/jogador1_idle0", "HÁLISSON", 3),
        ("Player/jogador2_idle0", "LUANA", 3),
        ("NPC/adilg0", "ADILG", 3),
        ("NPC/dean0", "O PROFESSOR", 3),
        ("Cats/cat_orange_run0", "GATINHOS", 3),
    ])
    herois.convert("RGB").save(os.path.join(OUT, "herois.png"), optimize=True)
    viloes = lineup("VILÕES DA GRADE", [
        ("Enemies/aeds1_walk0", "AEDS I", 2),
        ("Enemies/calculo1_walk0", "CÁLCULO I", 2),
        ("Enemies/ftc_walk0", "FTC", 2),
        ("Bosses/boss1_idle0", "AEDS II", 2),
        ("Bosses/boss2_idle0", "COMPILADORES", 2),
        ("Bosses/boss3_idle0", "FUND. TEÓRICOS", 2),
        ("Bosses/tcc_idle0", "TCC", 2),
    ], H=460)
    viloes.convert("RGB").save(os.path.join(OUT, "viloes.png"), optimize=True)


def screenshots(src):
    picks = {"intro": "0_intro_letreiro", "menu": "0_menu", "fase1": "fase1_1", "fase2": "fase2_2",
             "fase3": "fase3_1", "tcc": "fase4_0", "pausa": "fase1_pausa", "gameover": "fase1_gameover"}
    os.makedirs(os.path.join(OUT, "telas"), exist_ok=True)
    for name, f in picks.items():
        p = os.path.join(src, f + ".png")
        if not os.path.exists(p):
            continue
        im = Image.open(p).convert("RGB")
        im = im.resize((960, round(960 * im.height / im.width)), Image.LANCZOS)
        im.save(os.path.join(OUT, "telas", name + ".jpg"), quality=86, optimize=True)


def main():
    os.makedirs(OUT, exist_ok=True)
    banner()
    play_button()
    gameplay_gif()
    cast()
    if len(sys.argv) > 1:
        screenshots(sys.argv[1])
    print("Artes geradas em", OUT)


if __name__ == "__main__":
    main()
