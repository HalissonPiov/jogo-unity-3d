"""
Personagens em pixel art de corpo inteiro para "Rumo a Formatura".

A cabeca de cada personagem e recortada da foto original
(characters/originals/*.jpg) por um contorno desenhado a mao, reduzida para
poucas dezenas de pixels e quantizada. O corpo e desenhado por um esqueleto
simples (ombro/cotovelo/mao e quadril/joelho/pe) com angulos por pose, de modo
que todas as animacoes usam as mesmas proporcoes, roupas e cores tiradas da
propria foto.

Este modulo so produz imagens; quem grava os PNG/.meta e o generate_assets.py.
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageEnhance

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ORIG = os.path.join(ROOT, "characters", "originals")

OUTLINE = (24, 20, 37, 255)

# Tamanho do quadro de cada sprite (pivot embaixo, no centro).
W, H = 72, 100
CX = 36            # centro do corpo
FOOT_Y = H - 2     # linha do chao

# --------------------------------------------------------------------------
# Recorte das cabecas (coordenadas na foto reduzida para 600 px de altura)
# --------------------------------------------------------------------------

HEADS = {
    # silhueta: cabelo + rosto + barba, sem o pescoco
    "jogador1": [(215, 58), (282, 66), (318, 100), (336, 150), (336, 240), (348, 292),
                 (336, 336), (318, 398), (276, 446), (215, 462), (156, 446), (116, 398),
                 (98, 340), (86, 296), (94, 248), (72, 196), (66, 140), (92, 88), (150, 62)],
    # cabelo longo cacheado ate os ombros
    "jogador2": [(185, 8), (262, 22), (318, 80), (338, 170), (352, 280), (372, 380),
                 (330, 420), (262, 400), (232, 392), (180, 404), (120, 400), (60, 418),
                 (22, 380), (40, 280), (40, 170), (70, 70), (120, 22)],
    # foto de baixo para cima: o topo do cabelo e completado no desenho
    "louco": [(300, 0), (420, 0), (462, 60), (470, 150), (458, 240), (432, 300),
              (380, 340), (300, 356), (226, 340), (184, 290), (168, 220), (168, 140),
              (176, 50), (200, 0)],
    # oculos, cabelo curto; foto frontal (camiseta listrada bordo)
    "professor": [(200, 10), (240, 16), (262, 42), (270, 80), (276, 114), (270, 150),
                  (256, 184), (232, 208), (200, 216), (168, 208), (144, 184), (130, 150),
                  (122, 114), (128, 78), (140, 40), (164, 16)],
    "professora": [(270, 10), (350, 22), (410, 70), (440, 160), (450, 250), (430, 310),
                   (370, 300), (330, 260), (270, 270), (210, 260), (170, 300), (100, 310),
                   (70, 240), (80, 140), (120, 60), (190, 20)],
}


def head_image(name, width, extra_top=0, top_color=None, saturation=1.0, contrast=1.15,
               colors=14, bright=1.0):
    """Recorta, reduz e quantiza a cabeca da foto."""
    im = Image.open(os.path.join(ORIG, name + ".jpg")).convert("RGB")
    s = im.height / 600.0
    poly = [(x * s, y * s) for (x, y) in HEADS[name]]
    xs = [p[0] for p in poly]
    ys = [p[1] for p in poly]
    box = (int(min(xs)), int(min(ys)), int(max(xs)) + 1, int(max(ys)) + 1)
    mask = Image.new("L", im.size, 0)
    ImageDraw.Draw(mask).polygon(poly, fill=255)
    crop = im.crop(box)
    mcrop = mask.crop(box)
    h = max(1, round(crop.height * width / crop.width))
    small = crop.resize((width, h), Image.LANCZOS)
    small = ImageEnhance.Color(small).enhance(saturation)
    small = ImageEnhance.Contrast(small).enhance(contrast)
    small = ImageEnhance.Brightness(small).enhance(bright)
    msmall = mcrop.resize((width, h), Image.LANCZOS)
    rgb = small.quantize(colors=colors, method=Image.MEDIANCUT).convert("RGB")
    out = rgb.convert("RGBA")
    m = np.array(msmall) > 140
    # erode 1 px: remove a franja com a cor do fundo da foto
    e = m.copy()
    e[1:, :] &= m[:-1, :]
    e[:-1, :] &= m[1:, :]
    e[:, 1:] &= m[:, :-1]
    e[:, :-1] &= m[:, 1:]
    e[0, :] = m[0, :] & e[0, :] if not extra_top else m[0, :]
    out.putalpha(Image.fromarray((e * 255).astype(np.uint8)))
    if extra_top:
        # completa o alto da cabeca (fotos cortadas no topo)
        full = Image.new("RGBA", (width, h + extra_top), (0, 0, 0, 0))
        d = ImageDraw.Draw(full)
        d.ellipse([1, 0, width - 2, extra_top * 2 + 4], fill=top_color)
        full.alpha_composite(out, (0, extra_top))
        out = full
    return out


def face_icon(name, size=64):
    """Retrato quadrado em pixel art para o menu/HUD."""
    head = head_image(name, 40, colors=28)
    if name == "louco":
        head = head_image(name, 40, extra_top=6, top_color=(28, 22, 20, 255), colors=28)
    canvas = Image.new("RGBA", (48, 48), (0, 0, 0, 0))
    hh = min(head.height, 48)
    canvas.alpha_composite(head.crop((0, 0, 40, hh)), (4, max(0, 48 - hh) // 2))
    canvas = outline(canvas)
    return canvas.resize((size * 2, size * 2), Image.NEAREST)


# --------------------------------------------------------------------------
# Desenho
# --------------------------------------------------------------------------

def shade(c, f):
    return tuple(max(0, min(255, int(v * f))) for v in c[:3]) + (255,)


def outline(img, color=OUTLINE):
    a = np.array(img)
    alpha = a[:, :, 3] > 0
    grown = alpha.copy()
    grown[1:, :] |= alpha[:-1, :]
    grown[:-1, :] |= alpha[1:, :]
    grown[:, 1:] |= alpha[:, :-1]
    grown[:, :-1] |= alpha[:, 1:]
    edge = grown & ~alpha
    a[edge] = color
    return Image.fromarray(a)


def vec(angle_deg, length):
    """Angulo medido a partir da vertical para baixo; positivo = para frente (+x)."""
    a = math.radians(angle_deg)
    return math.sin(a) * length, math.cos(a) * length


def limb(d, p0, p1, w, color):
    d.line([p0, p1], fill=color, width=w)
    r = (w - 1) / 2.0
    for (x, y) in (p0, p1):
        d.ellipse([x - r, y - r, x + r, y + r], fill=color)


# Poses: pernas (coxa, joelho) e bracos (ombro, cotovelo) para o lado da
# frente (f) e de tras (b); bob = deslocamento vertical do tronco.
POSES = {
    "idle0":  dict(lf=(4, 2), lb=(-4, 2), af=(6, 12), ab=(-6, 12), bob=0),
    "idle1":  dict(lf=(4, 6), lb=(-4, 6), af=(8, 16), ab=(-8, 16), bob=1),
    "run0":   dict(lf=(34, 18), lb=(-28, 55), af=(-38, 70), ab=(42, 60), bob=0, lean=2),
    "run1":   dict(lf=(8, 45), lb=(-4, 8), af=(-10, 40), ab=(12, 40), bob=-1, lean=2),
    "run2":   dict(lf=(-28, 55), lb=(34, 18), af=(42, 60), ab=(-38, 70), bob=0, lean=2),
    "run3":   dict(lf=(-4, 8), lb=(8, 45), af=(12, 40), ab=(-10, 40), bob=-1, lean=2),
    "jump":   dict(lf=(46, 80), lb=(-12, 40), af=(150, 20), ab=(130, 30), bob=0),
    "fall":   dict(lf=(14, 10), lb=(-16, 20), af=(105, -15), ab=(-100, 15), bob=0),
    "attack": dict(lf=(24, 10), lb=(-22, 10), af=(95, 0), ab=(-30, 40), bob=1, lean=3, book="swing"),
    "shoot":  dict(lf=(26, 14), lb=(-24, 10), af=(88, 6), ab=(-50, 50), bob=1, lean=2),
    "hurt":   dict(lf=(12, 20), lb=(-14, 10), af=(135, 30), ab=(-60, 30), bob=0, lean=-3),
    "dance0": dict(lf=(40, 70), lb=(-6, 4), af=(160, 10), ab=(-35, 60), bob=-1),
    "dance1": dict(lf=(-6, 4), lb=(-40, 70), af=(-35, 60), ab=(165, 10), bob=-1),
    "give":   dict(lf=(4, 2), lb=(-4, 2), af=(80, 10), ab=(-6, 12), bob=0),
    "wave":   dict(lf=(4, 2), lb=(-4, 2), af=(155, 25), ab=(-6, 12), bob=0),
    # agachado: joelhos bem dobrados (drop baixa o quadril), tronco inclinado
    # rebolando: joelhos dobrados, maos nos joelhos, quadril balancando
    "shake0": dict(lf=(40, 54), lb=(30, 48), af=(34, -16), ab=(22, -12), bob=0, lean=6, hipx=-6, drop=4),
    "shake1": dict(lf=(28, 62), lb=(18, 56), af=(30, -18), ab=(20, -14), bob=0, lean=7, hipx=0, drop=6),
    "shake2": dict(lf=(14, 54), lb=(4, 48), af=(26, -16), ab=(14, -12), bob=0, lean=6, hipx=6, drop=4),
    "shake3": dict(lf=(28, 62), lb=(18, 56), af=(30, -18), ab=(20, -14), bob=0, lean=7, hipx=0, drop=6),
    # banca: escrevendo na mesa e comemorando
    "write0": dict(lf=(4, 2), lb=(-4, 2), af=(70, 45), ab=(-6, 12), bob=0),
    "write1": dict(lf=(4, 2), lb=(-4, 2), af=(64, 55), ab=(-6, 12), bob=1),
    "cheer": dict(lf=(4, 2), lb=(-4, 2), af=(165, 20), ab=(150, 25), bob=-1),
    "crouch": dict(lf=(72, 140), lb=(40, 120), af=(55, 70), ab=(-15, 60), bob=0, lean=4,
                   drop=15, tcut=5),
}


class Spec:
    """Descricao visual de um personagem."""

    def __init__(self, head, head_w, skin, shirt, jacket=None, pants=(52, 70, 120, 255),
                 shoes=(40, 34, 44, 255), sleeve="long", girth=0, robe=None, robe_trim=None,
                 extra_top=0, top_color=None, hair_back=None, tall=0, sole=(230, 230, 230, 255),
                 bright=1.0, chin=1.0, stripes=None, stole=None):
        self.head = head
        self.head_w = head_w
        self.skin = skin
        self.shirt = shirt
        self.jacket = jacket
        self.pants = pants
        self.shoes = shoes
        self.sleeve = sleeve
        self.girth = girth
        self.robe = robe
        self.robe_trim = robe_trim
        self.extra_top = extra_top
        self.top_color = top_color
        self.hair_back = hair_back
        self.tall = tall
        self.sole = sole
        self.bright = bright
        self.stripes = stripes  # cor das listras horizontais da camiseta
        self.stole = stole      # faixa de formatura sobre os ombros
        self.chin = chin   # fracao da altura da cabeca acima do queixo
        self._head = None

    def head_img(self):
        if self._head is None:
            self._head = head_image(self.head, self.head_w, self.extra_top, self.top_color,
                                    bright=self.bright)
        return self._head


def draw_character(spec, pose_name, wings=False, wing_frame=0, halo=False, cap=False):
    p = POSES[pose_name]
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    g = spec.girth
    bob = p.get("bob", 0)
    lean = p.get("lean", 0)

    thigh, shin = 13 + spec.tall // 2, 12 + spec.tall - spec.tall // 2
    hip_y = FOOT_Y - thigh - shin - 1 + max(0, bob) + p.get("drop", 0)
    torso_h = 21 + spec.tall // 2 - p.get("tcut", 0)
    sh_y = hip_y - torso_h + bob
    hip_x = CX + p.get("hipx", 0)                 # rebolado: quadril vai de um lado a outro
    sh_x = CX + lean + p.get("hipx", 0) // 3
    upper, fore = 11 + spec.tall // 3, 10 + spec.tall // 3

    def leg(side, color, shoe):
        ta, kb = p["lf"] if side == "f" else p["lb"]
        hx = hip_x + (2 if side == "f" else -2)
        knee = (hx + vec(ta, thigh)[0], hip_y + vec(ta, thigh)[1])
        sa = ta - kb
        foot = (knee[0] + vec(sa, shin)[0], knee[1] + vec(sa, shin)[1])
        limb(d, (hx, hip_y), knee, 6 + g // 3, color)
        limb(d, knee, foot, 5 + g // 4, color)
        fx, fy = round(foot[0]), round(foot[1])
        d.rectangle([fx - 3, fy - 1, fx + 4, fy + 1], fill=shoe)
        d.rectangle([fx - 3, fy + 1, fx + 4, fy + 1], fill=spec.sole if shoe != spec.robe else shoe)

    def arm(side, color, sleeve_col):
        sa, eb = p["af"] if side == "f" else p["ab"]
        sx = sh_x + ((7 + g // 2) if side == "f" else -(7 + g // 2))
        sy = sh_y + 2
        elbow = (sx + vec(sa, upper)[0], sy + vec(sa, upper)[1])
        fa = sa + eb
        hand = (elbow[0] + vec(fa, fore)[0], elbow[1] + vec(fa, fore)[1])
        limb(d, (sx, sy), elbow, 5 + g // 4, color)
        limb(d, elbow, hand, 4 + g // 5, sleeve_col)
        hx, hy = hand
        d.ellipse([hx - 2, hy - 2, hx + 2, hy + 2], fill=spec.skin)
        return hand, fa

    robe = spec.robe
    back_k = 0.78
    top_col = spec.jacket or spec.shirt
    sleeve_upper = robe or top_col
    sleeve_fore = robe or (top_col if spec.sleeve == "long" else spec.skin)

    # asas (atras de tudo)
    if wings:
        flap = -5 if wing_frame == 0 else 3
        for side, k in ((-1, 0.86), (1, 1.0)):
            bx = sh_x + side * 2
            by = sh_y + 4
            pts = [(bx, by), (bx + side * 26, by - 20 + flap), (bx + side * 34, by - 12 + flap),
                   (bx + side * 32, by + 2 + flap), (bx + side * 24, by + 12 + flap // 2),
                   (bx + side * 10, by + 16)]
            d.polygon(pts, fill=shade((248, 248, 255), k))
            for j in range(3):
                yy = by - 8 + j * 7 + flap
                d.line([(bx + side * 6, by + 6 + j * 3), (bx + side * (30 - j * 5), yy)],
                       fill=shade((205, 210, 235), k))

    # cabelo longo atras do corpo
    if spec.hair_back:
        hw = spec.head_w // 2
        d.rectangle([sh_x - hw + 2, sh_y - 6, sh_x + hw - 2, sh_y + 14], fill=spec.hair_back)

    # membros de tras
    arm("b", shade(sleeve_upper, back_k), shade(sleeve_fore, back_k))
    if robe is None:
        leg("b", shade(spec.pants, back_k), shade(spec.shoes, back_k))

    # tronco
    tw_top, tw_bot = 9 + g // 2, 7 + g // 2
    if robe is not None:
        bot = FOOT_Y - 2
        d.polygon([(sh_x - tw_top, sh_y), (sh_x + tw_top, sh_y),
                   (hip_x + tw_bot + 6 + g // 2, bot), (hip_x - tw_bot - 6 - g // 2, bot)], fill=robe)
        d.line([(sh_x + 1, sh_y + 4), (hip_x + 1, bot)], fill=shade(robe, 0.8))
        if spec.robe_trim:
            d.line([(sh_x - 3, sh_y), (hip_x - 4, bot)], fill=spec.robe_trim, width=2)
            d.line([(sh_x + 4, sh_y), (hip_x + 5, bot)], fill=spec.robe_trim, width=2)
        for side in (-1, 1):  # pes aparecendo sob a tunica
            fx = hip_x + side * 4
            d.rectangle([fx - 2, FOOT_Y - 1, fx + 3, FOOT_Y + 1], fill=spec.shoes)
    else:
        if g:
            d.ellipse([hip_x - tw_bot - 3, sh_y + 4, hip_x + tw_bot + 5, hip_y + 3], fill=spec.shirt)
        d.polygon([(sh_x - tw_top, sh_y), (sh_x + tw_top, sh_y),
                   (hip_x + tw_bot, hip_y), (hip_x - tw_bot, hip_y)], fill=spec.shirt)
        if spec.stripes:
            for yy in range(sh_y + 3, hip_y - 1, 3):
                for xx in range(W):
                    if img.getpixel((xx, yy)) == spec.shirt:
                        img.putpixel((xx, yy), spec.stripes)
            # gola em V
            d.polygon([(sh_x - 3, sh_y), (sh_x + 3, sh_y), (sh_x, sh_y + 4)], fill=shade(spec.skin, 0.9))
            d.line([(sh_x - 4, sh_y), (sh_x, sh_y + 5), (sh_x + 4, sh_y)], fill=shade(spec.shirt, 0.75))
        if spec.stole:
            for side in (-1, 1):
                d.line([(sh_x + side * 4, sh_y), (sh_x + side * 5, hip_y - 2)], fill=spec.stole, width=3)
        if spec.jacket:
            # jaqueta aberta mostrando a camiseta
            d.polygon([(sh_x - tw_top, sh_y), (sh_x - 1, sh_y), (hip_x - 2, hip_y),
                       (hip_x - tw_bot, hip_y)], fill=spec.jacket)
            d.polygon([(sh_x + 3, sh_y), (sh_x + tw_top, sh_y), (hip_x + tw_bot, hip_y),
                       (hip_x + 4, hip_y)], fill=shade(spec.jacket, 0.92))
            d.line([(sh_x - 1, sh_y + 1), (hip_x - 2, hip_y)], fill=shade(spec.jacket, 0.7))
        # cintura / calca
        d.rectangle([hip_x - tw_bot, hip_y - 1, hip_x + tw_bot, hip_y + 2], fill=spec.pants)
        d.line([(hip_x - tw_bot, hip_y - 1), (hip_x + tw_bot, hip_y - 1)], fill=shade(spec.pants, 0.6))
        leg("f", spec.pants, spec.shoes)

    # pescoco
    d.rectangle([sh_x - 2, sh_y - 3, sh_x + 2, sh_y + 1], fill=shade(spec.skin, 0.85))

    # braco da frente + objeto na mao
    hand, fa = arm("f", sleeve_upper, sleeve_fore)
    book = p.get("book")
    if book == "swing":
        bx, by = round(hand[0]), round(hand[1])
        d.rectangle([bx - 1, by - 9, bx + 5, by + 3], fill=(178, 42, 42, 255))
        d.rectangle([bx, by - 8, bx + 1, by + 2], fill=(240, 228, 196, 255))
        for k in range(3):
            d.arc([bx - 12 + k, by - 22 + k, bx + 14 - k, by + 10 - k], -80, 60,
                  fill=(255, 255, 255, 210 - k * 60))
    elif book == "diploma":
        bx, by = round(hand[0]), round(hand[1])
        d.rectangle([bx - 1, by - 3, bx + 14, by + 1], fill=(246, 240, 220, 255))
        d.rectangle([bx + 6, by - 3, bx + 7, by + 1], fill=(200, 30, 40, 255))

    # cabeca (colada sobre o pescoco)
    head = spec.head_img()
    hx = round(sh_x - head.width / 2 + 0.5)
    chin = sh_y + 2
    hy = chin - int(head.height * spec.chin)  # cabelo longo desce pelos ombros
    img.alpha_composite(head, (hx, hy))
    head_top = hy + (spec.extra_top if spec.extra_top else 0)

    if halo:
        yy = hy - 6 + wing_frame
        d.ellipse([sh_x - 10, yy, sh_x + 10, yy + 5], outline=(255, 222, 70, 255), width=2)
    if cap:
        top = hy + 1
        d.polygon([(sh_x - 15, top + 3), (sh_x, top - 3), (sh_x + 15, top + 3), (sh_x, top + 8)],
                  fill=(28, 28, 38, 255))
        d.rectangle([sh_x - 8, top + 4, sh_x + 8, top + 8], fill=(28, 28, 38, 255))
        d.line([(sh_x, top + 2), (sh_x + 11, top + 5), (sh_x + 12, top + 13)],
               fill=(242, 200, 52, 255))

    return outline(img)


# --------------------------------------------------------------------------
# Personagens do jogo
# --------------------------------------------------------------------------

SPECS = {
    # jaqueta bege aberta, camiseta preta, jeans
    "jogador1": Spec("jogador1", 22, skin=(196, 140, 108, 255), shirt=(30, 30, 34, 255),
                     jacket=(150, 136, 128, 255), pants=(54, 72, 118, 255)),
    # gola alta bordo, cabelo cacheado longo
    "jogador2": Spec("jogador2", 25, skin=(200, 150, 118, 255), shirt=(112, 22, 42, 255),
                     bright=1.2, chin=0.9,
                     pants=(44, 48, 72, 255), shoes=(60, 40, 36, 255),
                     hair_back=(52, 36, 28, 255)),
    # jaqueta esportiva preta com ziper
    "louco": Spec("louco", 22, skin=(176, 126, 98, 255), shirt=(34, 38, 46, 255),
                  jacket=(40, 44, 54, 255), pants=(66, 66, 74, 255), extra_top=4, bright=0.9,
                  top_color=(26, 20, 18, 255)),
    # professor corpulento que entrega o diploma: camiseta listrada bordo
    # da foto, com a faixa dourada de formatura por cima
    "professor": Spec("professor", 24, skin=(204, 146, 116, 255), shirt=(128, 40, 54, 255),
                      stripes=(214, 190, 196, 255), stole=(226, 182, 60, 255), sleeve="short",
                      girth=8, pants=(44, 50, 70, 255), shoes=(24, 20, 22, 255), tall=4),
    # Adilg: tunica branca de anjo
    "professora": Spec("professora", 27, skin=(206, 150, 120, 255), shirt=(250, 250, 255, 255),
                       robe=(246, 246, 252, 255), robe_trim=(240, 200, 70, 255),
                       shoes=(230, 230, 240, 255), chin=0.88, bright=1.08),
}

PLAYER_POSES = ["idle0", "idle1", "run0", "run1", "run2", "run3", "jump", "fall",
                "attack", "shoot", "hurt", "dance0", "dance1", "crouch",
                "shake0", "shake1", "shake2", "shake3"]


def player_frames(name):
    spec = SPECS[name]
    out = {k: draw_character(spec, k) for k in PLAYER_POSES}
    out["grad0"] = draw_character(spec, "idle0", cap=True)
    out["grad1"] = draw_character(spec, "jump", cap=True)
    return out


def louco_frames():
    spec = SPECS["louco"]
    return [draw_character(spec, "idle0"), draw_character(spec, "wave")]


def dean_frames():
    spec = SPECS["professor"]
    return [draw_character(spec, "idle0"), draw_character(spec, "give")]


def adilg_frames():
    spec = SPECS["professora"]
    return [draw_character(spec, "wave", wings=True, wing_frame=f, halo=True) for f in range(2)]


# --------------------------------------------------------------------------
# Banca examinadora (assiste a luta contra o TCC)
# --------------------------------------------------------------------------

# a professora sem a fantasia de anjo: colete jeans sobre camiseta preta (foto)
BANCA_PROFESSORA = Spec("professora", 27, skin=(206, 150, 120, 255), shirt=(36, 32, 40, 255),
                        jacket=(108, 146, 196, 255), pants=(44, 48, 72, 255), chin=0.88, bright=1.08)


def banca_frame(pose_left, pose_right):
    """Mesa da banca com os dois professores sentados atras dela."""
    W2, H2 = 210, 112
    img = Image.new("RGBA", (W2, H2), (0, 0, 0, 0))
    table_top = 64
    # professores (so o tronco aparece acima da mesa)
    for (spec, pose, x) in ((SPECS["professor"], pose_left, 62), (BANCA_PROFESSORA, pose_right, 148)):
        fig = draw_character(spec, pose)
        hip_y = FOOT_Y - 26 + POSES[pose].get("bob", 0)
        img.alpha_composite(fig, (x - CX, table_top + 6 - hip_y))
    d = ImageDraw.Draw(img)
    # mesa: tampo de madeira + toalha azul na frente
    d.rectangle([4, table_top, W2 - 5, table_top + 6], fill=(150, 104, 62, 255))
    d.rectangle([4, table_top, W2 - 5, table_top + 1], fill=(196, 146, 96, 255))
    d.rectangle([8, table_top + 7, W2 - 9, H2 - 2], fill=(34, 52, 112, 255))
    d.rectangle([8, table_top + 7, W2 - 9, table_top + 9], fill=(52, 76, 150, 255))
    for x in range(20, W2 - 12, 18):     # dobras da toalha
        d.line([(x, table_top + 12), (x, H2 - 4)], fill=(28, 42, 94, 255))
    # objetos na mesa: papeis, garrafinhas de agua e notebook
    d.rectangle([28, table_top - 3, 44, table_top - 1], fill=(246, 244, 236, 255))
    d.rectangle([118, table_top - 3, 132, table_top - 1], fill=(246, 244, 236, 255))
    for bx in (96, 188):
        d.rectangle([bx, table_top - 11, bx + 4, table_top - 1], fill=(170, 210, 240, 220))
        d.rectangle([bx + 1, table_top - 13, bx + 3, table_top - 12], fill=(40, 90, 200, 255))
    d.polygon([(84, table_top - 1), (108, table_top - 1), (104, table_top - 12), (88, table_top - 12)], fill=(60, 64, 76, 255))
    d.rectangle([90, table_top - 11, 102, table_top - 3], fill=(120, 190, 240, 255))
    return outline(img)
