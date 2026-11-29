#!/usr/bin/env python3
"""
Gerador de assets do jogo "Rumo a Formatura".

Gera, a partir dos retratos em characters/ e de desenho procedural, todos os
sprites em pixel art (PNG) e todos os efeitos sonoros / musicas (WAV) usados
pelo jogo, gravando-os em Assets/Resources/ do projeto Unity.

Uso (a partir da raiz do repositorio):
    python3 tools/generate_assets.py

Dependencias: Pillow e numpy.
Os arquivos gerados ja estao versionados; so e preciso rodar o script de novo
se quiser alterar a arte ou os sons.
"""
import math
import os
import random
import shutil
import struct
import uuid
import wave

import sys

import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
RES = os.path.join(ROOT, "Assets", "Resources")
SPR = os.path.join(RES, "Sprites")
BG = os.path.join(RES, "Backgrounds")
AUD = os.path.join(RES, "Audio")
CHAR_SRC = os.path.join(ROOT, "characters")
IMG_SRC = os.path.join(ROOT, "img")

PPU = 48  # pixels por unidade usados por TODOS os sprites pixel art

OUTLINE = (24, 20, 37, 255)
random.seed(7)

# --------------------------------------------------------------------------
# .meta (importacao como Sprite, filtro Point, sem compressao)
# --------------------------------------------------------------------------

META_TEMPLATE = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 12
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMasterTextureLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: {maxsize}
  textureSettings:
    serializedVersion: 2
    filterMode: {filter}
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: {alignment}
  spritePivot: {{x: {px}, y: {py}}}
  spritePixelsToUnits: {ppu}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: {maxsize}
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: 5e97eb03825dee720800000000000000
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {{}}
  spritePackingTag:
  pSDRemoveMatte: 0
  pSDShowRemoveMatteOption: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def write_meta(path, pivot="center", ppu=PPU, filter_mode=0, maxsize=2048):
    if pivot == "bottom":
        alignment, px, py = 7, 0.5, 0
    else:
        alignment, px, py = 0, 0.5, 0.5
    guid = uuid.uuid5(uuid.NAMESPACE_URL, "rumo-formatura/" + os.path.relpath(path, ROOT)).hex
    with open(path + ".meta", "w", encoding="utf-8") as f:
        f.write(META_TEMPLATE.format(guid=guid, alignment=alignment, px=px, py=py,
                                     ppu=ppu, filter=filter_mode, maxsize=maxsize))


# Pastas cujos sprites recebem a mesma iluminacao (luz vinda de cima). Assim
# personagens, inimigos, itens e objetos de cenario ficam com o mesmo volume e
# o mesmo contorno, sem nada destoar. Mosaicos (chao/parede) tem sombreamento
# proprio no desenho.
LIT_PREFIXES = ("Player/", "NPC/", "Enemies/", "Bosses/", "Items/", "Cats/", "Props/", "Projectiles/")


def is_lit(rel):
    if not rel.startswith(LIT_PREFIXES):
        return False
    n = rel.split("/")[-1]
    return not (n.endswith("_top") or n.endswith("_fill") or n.startswith("wall_") or n == "ledge"
                or n == "fence")


def relight(img):
    """Iluminacao unica para todo o pixel art:
      - gradiente vertical (topo um pouco mais claro, base mais escura), medido
        na altura do quadro inteiro para nao piscar entre quadros de animacao;
      - realce na borda de cima (luz) e sombra na borda de baixo;
      - bordas laterais levemente escurecidas (volume arredondado), simetrico
        para nao mudar quando o sprite e espelhado;
      - contorno seletivo: o contorno escuro ganha um pouco da cor vizinha.
    """
    a = np.array(img.convert("RGBA")).astype(np.float32)
    H, W = a.shape[:2]
    opaque = a[:, :, 3] > 0
    is_ol = opaque & (np.abs(a[:, :, 0] - OUTLINE[0]) < 2) & (np.abs(a[:, :, 1] - OUTLINE[1]) < 2) \
        & (np.abs(a[:, :, 2] - OUTLINE[2]) < 2)
    inner = opaque & ~is_ol

    def shifted(m, dy, dx):
        out = np.zeros_like(m)
        ys = slice(max(0, dy), H + min(0, dy))
        yd = slice(max(0, -dy), H + min(0, -dy))
        xs = slice(max(0, dx), W + min(0, dx))
        xd = slice(max(0, -dx), W + min(0, -dx))
        out[yd, xd] = m[ys, xs]
        return out

    up_open = ~shifted(inner, -1, 0)      # pixel de cima nao e interior
    down_open = ~shifted(inner, 1, 0)
    side_open = ~shifted(inner, 0, -1) | ~shifted(inner, 0, 1)
    up2_open = ~shifted(inner, -2, 0)

    yy = np.arange(H, dtype=np.float32)[:, None] / max(1, H - 1)
    f = np.repeat(1.07 - 0.17 * yy, W, axis=1)
    f = np.where(inner & up_open, f * 1.22, f)
    f = np.where(inner & ~up_open & up2_open, f * 1.08, f)
    f = np.where(inner & down_open & ~up_open, f * 0.78, f)
    f = np.where(inner & side_open & ~up_open & ~down_open, f * 0.92, f)
    rgb = a[:, :, :3]
    lit = np.clip(rgb * f[:, :, None], 0, 255)
    # luz levemente quente nos realces
    warm = inner & up_open
    lit[warm, 0] = np.clip(lit[warm, 0] + 6, 0, 255)
    lit[warm, 1] = np.clip(lit[warm, 1] + 3, 0, 255)
    rgb = np.where(inner[:, :, None], lit, rgb)

    # contorno seletivo
    acc = np.zeros((H, W, 3), np.float32)
    cnt = np.zeros((H, W), np.float32)
    for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
        m = shifted(inner, dy, dx)
        c = np.zeros_like(rgb)
        ys = slice(max(0, dy), H + min(0, dy)); yd = slice(max(0, -dy), H + min(0, -dy))
        xs = slice(max(0, dx), W + min(0, dx)); xd = slice(max(0, -dx), W + min(0, -dx))
        c[yd, xd] = rgb[ys, xs]
        acc += c * m[:, :, None]
        cnt += m
    has = is_ol & (cnt > 0)
    mean = acc / np.maximum(cnt, 1)[:, :, None]
    ol = np.array(OUTLINE[:3], np.float32)
    rgb = np.where(has[:, :, None], ol * 0.6 + mean * 0.4 * 0.55, rgb)
    a[:, :, :3] = rgb
    return Image.fromarray(a.astype(np.uint8))


def save(img, rel, pivot="center"):
    path = os.path.join(SPR, rel + ".png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    if is_lit(rel):
        img = relight(img)
    img.save(path)
    write_meta(path, pivot)


def save_soft(img, rel):
    """Sprites suaves (sombras, brilhos, raios de luz, vinheta): filtro bilinear."""
    path = os.path.join(SPR, "Soft", rel + ".png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)
    write_meta(path, "center", filter_mode=1)


# --------------------------------------------------------------------------
# Fonte pixel 3x5 (com acentos)
# --------------------------------------------------------------------------

GLYPHS = {
    "A": "010101111101101", "B": "110101110101110", "C": "011100100100011",
    "D": "110101101101110", "E": "111100110100111", "F": "111100110100100",
    "G": "011100101101011", "H": "101101111101101", "I": "111010010010111",
    "J": "001001001101010", "K": "101101110101101", "L": "100100100100111",
    "M": "101111111101101", "N": "110101101101101", "O": "010101101101010",
    "P": "110101110100100", "Q": "010101101110011", "R": "110101110101101",
    "S": "011100010001110", "T": "111010010010010", "U": "101101101101111",
    "V": "101101101101010", "W": "101101111111101", "X": "101101010101101",
    "Y": "101101010010010", "Z": "111001010100111",
    "0": "111101101101111", "1": "010110010010111", "2": "110001010100111",
    "3": "110001010001110", "4": "101101111001001", "5": "111100110001110",
    "6": "011100111101111", "7": "111001010010010", "8": "111101111101111",
    "9": "111101111001110", " ": "000000000000000", ".": "000000000000010",
    ",": "000000000010100", "!": "010010010000010", "?": "110001010000010",
    "-": "000000111000000", ":": "000010000010000", "'": "010010000000000",
    "/": "001001010100100", "+": "000010111010000", "(": "010100100100010",
    ")": "010001001001010", "=": "000111000111000",
}
ACCENTS = {"´": ["001", "010"], "`": ["100", "010"], "^": ["010", "101"], "~": ["011", "110"]}
ACCENTED = {
    "Á": ("A", "´"), "À": ("A", "`"), "Â": ("A", "^"), "Ã": ("A", "~"),
    "É": ("E", "´"), "Ê": ("E", "^"), "Í": ("I", "´"), "Ó": ("O", "´"),
    "Ô": ("O", "^"), "Õ": ("O", "~"), "Ú": ("U", "´"), "Ç": ("C", ","),
}


def text_size(text, scale=1):
    lines = text.split("\n")
    w = max(len(l) for l in lines) * 4 - 1
    h = len(lines) * 9 - 1
    return w * scale, h * scale


_SKIP_TEXT = [False]   # usado por save_readable para desenhar a mesma arte sem texto


def draw_text(img, x, y, text, color, scale=1, center=False, shadow=None):
    """Desenha texto com a fonte 3x5. (x, y) = canto superior da linha (inclui
    2 linhas reservadas para acentos)."""
    if _SKIP_TEXT[0]:
        return
    d = ImageDraw.Draw(img)
    lines = text.upper().split("\n")
    for li, line in enumerate(lines):
        lw = len(line) * 4 - 1
        lx = x - (lw * scale) // 2 if center else x
        ly = y + li * 9 * scale
        for ci, ch in enumerate(line):
            base, acc = ch, None
            if ch in ACCENTED:
                base, acc = ACCENTED[ch]
            bits = GLYPHS.get(base, GLYPHS["?"])
            cx = lx + ci * 4 * scale
            pts = []
            for r in range(5):
                for c in range(3):
                    if bits[r * 3 + c] == "1":
                        pts.append((c, r + 2))
            if acc == ",":
                pts.append((1, 7))
            elif acc:
                for r, row in enumerate(ACCENTS[acc]):
                    for c in range(3):
                        if row[c] == "1":
                            pts.append((c, r))
            for (c, r) in pts:
                for col, off in ((shadow, 1), (color, 0)):
                    if col is None:
                        continue
                    x0 = cx + c * scale + off * scale
                    y0 = ly + r * scale + off * scale
                    d.rectangle([x0, y0, x0 + scale - 1, y0 + scale - 1], fill=col)


# --------------------------------------------------------------------------
# utilitarios de desenho
# --------------------------------------------------------------------------

def new(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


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


def shade(c, f):
    return tuple(max(0, min(255, int(v * f))) for v in c[:3]) + (255,)


def rect(d, x0, y0, x1, y1, c):
    d.rectangle([min(x0, x1), min(y0, y1), max(x0, x1), max(y0, y1)], fill=c)


def tinted(img, color, amount):
    a = np.array(img).astype(np.float32)
    for i in range(3):
        a[:, :, i] = a[:, :, i] * (1 - amount) + color[i] * amount
    return Image.fromarray(a.astype(np.uint8))


# --------------------------------------------------------------------------
# Personagens de corpo inteiro (rosto pixelizado das fotos em characters/originals)
# --------------------------------------------------------------------------

def gen_characters():
    import characters as C
    for n in ["jogador1", "jogador2"]:
        for key, img in C.player_frames(n).items():
            save(img, f"Player/{n}_{key}", pivot="bottom")
        save(C.face_icon(n), f"UI/face_{n}")
    for f, img in enumerate(C.adilg_frames()):
        save(img, f"NPC/adilg{f}", pivot="bottom")
    for f, img in enumerate(C.louco_frames()):
        save(img, f"NPC/louco{f}", pivot="bottom")
    # quem entrega o diploma e o professor (foto professor.jpg), de beca
    for f, img in enumerate(C.dean_frames()):
        save(img, f"NPC/dean{f}", pivot="bottom")
    # banca examinadora da luta contra o TCC: escrevendo (2 quadros) e comemorando
    for name, (pl, pr) in (("banca0", ("write0", "write1")), ("banca1", ("write1", "write0")),
                           ("banca_cheer", ("cheer", "cheer"))):
        img = C.banca_frame(pl, pr)
        draw_text(img, img.width // 2, 84, "BANCA EXAMINADORA", (242, 204, 90, 255), center=True,
                  shadow=(20, 30, 70, 255))
        save(img, f"NPC/{name}", pivot="bottom")


# --------------------------------------------------------------------------
# Inimigos de papel
# --------------------------------------------------------------------------

COURSES = [
    ("aeds1", "AEDS I", (66, 135, 245)),
    ("calculo1", "CÁLCULO I", (230, 80, 70)),
    ("ftc", "FTC", (150, 90, 210)),
    ("eletromag", "ELETRO-\nMAGNETISMO", (245, 170, 40)),
    ("paa", "PAA", (40, 170, 110)),
    ("discreta", "DISCRETA", (220, 90, 170)),
    ("eletronica", "ELETRÔNICA", (60, 190, 200)),
]


def draw_face(d, cx, cy, mood, scale=1, eye_col=(255, 255, 255, 255)):
    s = scale
    if mood == "hurt":
        for side in (-1, 1):
            ex = cx + side * 6 * s
            d.line([(ex - 2 * s, cy - 2 * s), (ex + 2 * s, cy + 2 * s)], fill=OUTLINE, width=s)
            d.line([(ex - 2 * s, cy + 2 * s), (ex + 2 * s, cy - 2 * s)], fill=OUTLINE, width=s)
        d.ellipse([cx - 3 * s, cy + 5 * s, cx + 3 * s, cy + 9 * s], fill=OUTLINE)
        return
    for side in (-1, 1):
        ex = cx + side * 6 * s
        d.rectangle([ex - 3 * s, cy - 2 * s, ex + 2 * s, cy + 3 * s], fill=eye_col, outline=OUTLINE)
        pdx = 1 * s if side < 0 else 0
        d.rectangle([ex - 1 * s + pdx - s, cy, ex + pdx, cy + 2 * s], fill=OUTLINE)
        # sobrancelhas bravas
        d.line([(ex - 4 * s * side * -1 if False else ex - 4 * s, cy - 4 * s - (2 * s if side < 0 else 0)),
                (ex + 3 * s, cy - 4 * s - (0 if side < 0 else 2 * s))], fill=OUTLINE, width=s)
    if mood == "attack":
        d.rectangle([cx - 4 * s, cy + 5 * s, cx + 4 * s, cy + 10 * s], fill=(120, 20, 30, 255), outline=OUTLINE)
        d.rectangle([cx - 3 * s, cy + 5 * s, cx + 3 * s, cy + 6 * s], fill=(255, 255, 255, 255))
    else:
        d.line([(cx - 4 * s, cy + 7 * s), (cx + 4 * s, cy + 6 * s)], fill=OUTLINE, width=s)


def paper_body(w, h, label, band, pose, frame, big=False, stack=0):
    pad = 6
    W, H = w + pad * 2 + 8, h + pad + 9
    img = new(W, H)
    d = ImageDraw.Draw(img)
    x0, y0 = pad + 4, pad
    bob = 1 if frame == 1 else 0
    tilt = 0
    if pose == "attack":
        tilt = 2
    paper = (246, 242, 228, 255)
    # folhas de tras (pilha)
    for k in range(stack, 0, -1):
        rect(d, x0 + k * 3, y0 - k * 2 + bob, x0 + w - 1 + k * 3, y0 + h - 1 - k * 2 + bob, shade(paper, 0.88 - k * 0.04))
    # pernas e bracos
    leg_y = y0 + h + bob
    lg = [(0, 0), (0, 0)]
    if pose == "walk":
        lg = [(-2, 0), (2, 2)] if frame == 0 else [(2, 2), (-2, 0)]
    for i, (dx, lift) in enumerate(lg):
        lx = x0 + w // 3 + i * (w // 3) + dx
        rect(d, lx, leg_y - 1, lx + 1, leg_y + 6 - lift, OUTLINE)
        rect(d, lx - 1, leg_y + 6 - lift, lx + 3, leg_y + 7 - lift, OUTLINE)
    arm_y = y0 + h // 2 + bob
    if pose == "attack":
        d.line([(x0 - 1, arm_y), (x0 - 5, arm_y - 8)], fill=OUTLINE, width=2)
        d.line([(x0 + w, arm_y), (x0 + w + 5, arm_y - 8)], fill=OUTLINE, width=2)
    else:
        sw = 2 if frame == 1 else 0
        d.line([(x0 - 1, arm_y), (x0 - 5, arm_y + 6 - sw)], fill=OUTLINE, width=2)
        d.line([(x0 + w, arm_y), (x0 + w + 5, arm_y + 6 - sw)], fill=OUTLINE, width=2)
    # folha principal com canto dobrado
    fold = 7 if not big else 10
    pts = [(x0, y0 + bob + tilt), (x0 + w - fold, y0 + bob), (x0 + w - 1, y0 + fold + bob),
           (x0 + w - 1, y0 + h - 1 + bob), (x0, y0 + h - 1 + bob - tilt)]
    d.polygon(pts, fill=paper)
    d.polygon([(x0 + w - fold, y0 + bob), (x0 + w - fold, y0 + fold + bob), (x0 + w - 1, y0 + fold + bob)],
              fill=shade(paper, 0.8))
    # faixa colorida + texto
    lines = label.count("\n") + 1
    band_h = lines * 9 + 2
    by0 = y0 + fold + 1 + bob
    rect(d, x0 + 1, by0, x0 + w - 2, by0 + band_h, band)
    draw_text(img, x0 + w // 2, by0, label, (255, 255, 255, 255), center=True,
              shadow=shade(band, 0.5))
    # linhas do caderno
    face_top = by0 + band_h + 3
    for yy in range(face_top, y0 + h - 2 + bob, 4):
        d.line([(x0 + 2, yy), (x0 + w - 3, yy)], fill=(190, 210, 235, 255))
    d.line([(x0 + 5, face_top - 2), (x0 + 5, y0 + h - 2 + bob)], fill=(235, 160, 160, 255))
    mood = {"attack": "attack", "hurt": "hurt"}.get(pose, "idle")
    draw_face(d, x0 + w // 2, face_top + (h - band_h) // 2 - 8, mood, 2 if big else 1)
    return outline(img)


def readable_mirror(full, bare):
    """Versao espelhada (virada para a esquerda) em que os textos continuam
    legiveis: espelha a arte sem texto e cola cada bloco de texto original,
    sem espelhar, na posicao espelhada."""
    from scipy import ndimage
    a = np.array(full)
    out = np.array(bare)[:, ::-1].copy()
    diff = (a != np.array(bare)).any(axis=2)
    labels, n = ndimage.label(ndimage.binary_dilation(diff, iterations=2))
    W = a.shape[1]
    for sl in ndimage.find_objects(labels):
        ys, xs = sl
        x0, x1 = xs.start, xs.stop
        # so os pixels do texto (e sombra); o fundo continua o espelhado
        m = diff[ys, x0:x1]
        dst = out[ys, W - x1:W - x0]
        dst[m] = a[ys, x0:x1][m]
    return Image.fromarray(out)


def save_readable(make, rel, pivot="bottom"):
    """Grava o sprite e sua versao espelhada com texto legivel (rel + "_m")."""
    state = random.getstate()
    full = make()
    random.setstate(state)
    _SKIP_TEXT[0] = True
    try:
        bare = make()
    finally:
        _SKIP_TEXT[0] = False
    save(full, rel, pivot)
    save(readable_mirror(full, bare), rel + "_m", pivot)


def gen_enemies():
    for key, label, band in COURSES:
        w = 44
        h = 52 if "\n" not in label else 60
        for name, pose, fr in (("walk0", "walk", 0), ("walk1", "walk", 1), ("attack", "attack", 0), ("hurt", "hurt", 0)):
            save_readable(lambda: paper_body(w, h, label, band, pose, fr), f"Enemies/{key}_{name}")

    bosses = [("boss1", "AEDS II", (40, 80, 200)),
              ("boss2", "COMPILADORES", (180, 40, 40)),
              ("boss3", "FUNDAMENTOS\nTEÓRICOS DA\nCOMPUTAÇÃO", (30, 130, 70))]
    for key, label, band in bosses:
        w, h = 58, 76 if label.count("\n") < 2 else 96

        def boss_img(pose, fr):
            img = paper_body(w, h, label, band, pose, fr, big=True, stack=3)
            # nota zero em vermelho
            if pose != "hurt":
                draw_text(img, img.width // 2 + 2, img.height - 19, "0.0", (200, 30, 30, 255), center=True)
            return img

        for i, (pose, fr) in enumerate([("idle", 0), ("idle", 1), ("attack", 0), ("hurt", 0)]):
            name = ["idle0", "idle1", "attack", "hurt"][i]
            save_readable(lambda: boss_img(pose, fr), f"Bosses/{key}_{name}")


def gen_tcc():
    def tcc(pose, frame, ghost=False):
        W, H = 112, 122
        img = new(W, H)
        d = ImageDraw.Draw(img)
        cover = (35, 55, 120, 255) if not ghost else (110, 50, 150, 255)
        x0, y0, w, h = 18, 14, 76, 88
        bob = 2 if frame % 2 else 0
        if ghost:
            for r in range(6, 0, -1):
                d.rounded_rectangle([x0 - r * 2, y0 - r * 2 + bob, x0 + w + r * 2, y0 + h + r * 2 + bob],
                                    radius=8, fill=(190, 90, 255, 18 + (6 - r) * 6))
        # pernas
        ly = y0 + h + bob
        offs = [(0, 0), (0, 0)]
        if pose == "dance":
            offs = [(-6, 4), (6, 0)] if frame % 2 == 0 else [(-6, 0), (6, 4)]
        for i, (dx, lift) in enumerate(offs):
            lx = x0 + 20 + i * 30 + dx
            rect(d, lx, ly - 2, lx + 5, ly + 14 - lift, (30, 30, 40, 255))
            rect(d, lx - 3, ly + 14 - lift, lx + 8, ly + 18 - lift, (20, 20, 25, 255))
        # bracos
        ay = y0 + 44 + bob
        if pose in ("attack", "dance"):
            up = frame % 2 == 0 or pose == "attack"
            d.line([(x0, ay), (x0 - 14, ay - (22 if up else -10))], fill=(30, 30, 40, 255), width=5)
            d.line([(x0 + w, ay), (x0 + w + 14, ay - (22 if not up or pose == "attack" else -10))],
                   fill=(30, 30, 40, 255), width=5)
        else:
            d.line([(x0, ay), (x0 - 10, ay + 18)], fill=(30, 30, 40, 255), width=5)
            d.line([(x0 + w, ay), (x0 + w + 10, ay + 18)], fill=(30, 30, 40, 255), width=5)
        # paginas (lateral) e capa
        rect(d, x0 + 4, y0 + 4 + bob, x0 + w + 4, y0 + h + 4 + bob, (240, 236, 220, 255))
        for k in range(0, h, 3):
            d.line([(x0 + w + 1, y0 + 4 + k + bob), (x0 + w + 4, y0 + 4 + k + bob)], fill=(200, 196, 180, 255))
        d.rounded_rectangle([x0, y0 + bob, x0 + w, y0 + h + bob], radius=4, fill=cover)
        # espiral
        for k in range(8, h - 4, 7):
            d.ellipse([x0 - 4, y0 + k + bob, x0 + 4, y0 + k + 4 + bob], outline=(200, 200, 210, 255), width=2)
        # titulo TCC
        lbl_col = (255, 215, 60, 255)
        rect(d, x0 + 10, y0 + 6 + bob, x0 + w - 6, y0 + 30 + bob, shade(cover, 0.6))
        draw_text(img, x0 + w // 2 + 2, y0 + 5 + bob, "TCC", lbl_col, scale=2, center=True,
                  shadow=(10, 10, 20, 255))
        # rosto
        fy = y0 + 46 + bob
        cx = x0 + w // 2 + 2
        if pose == "dead":
            for side in (-1, 1):
                d.line([(cx + side * 14 - 5, fy), (cx + side * 14 + 5, fy)], fill=(255, 255, 255, 255), width=2)
            d.line([(cx - 8, fy + 16), (cx + 8, fy + 16)], fill=(255, 255, 255, 255), width=2)
        else:
            eye = (255, 60, 40, 255) if not ghost else (255, 120, 255, 255)
            if pose == "hurt":
                eye = (255, 255, 255, 255)
            for side in (-1, 1):
                ex = cx + side * 14
                d.polygon([(ex - 7, fy - 2), (ex + 7, fy - 2 + (4 if side < 0 else -4)), (ex + 6, fy + 6), (ex - 6, fy + 6)],
                          fill=eye)
                rect(d, ex - 1, fy + 1, ex + 2, fy + 4, (20, 0, 0, 255))
            mouth_h = 12 if pose in ("attack",) else 7
            d.rectangle([cx - 14, fy + 12, cx + 14, fy + 12 + mouth_h], fill=(40, 0, 10, 255))
            for k in range(-12, 14, 6):
                d.polygon([(cx + k, fy + 12), (cx + k + 5, fy + 12), (cx + k + 2, fy + 16)], fill=(255, 255, 255, 255))
            if pose == "dance":
                d.rectangle([cx - 14, fy + 12, cx + 14, fy + 19], fill=(255, 255, 255, 255))
                d.line([(cx - 14, fy + 15), (cx + 14, fy + 15)], fill=(40, 0, 10, 255))
        return outline(img)

    save_readable(lambda: tcc("idle", 0), "Bosses/tcc_idle0")
    save_readable(lambda: tcc("idle", 1), "Bosses/tcc_idle1")
    save_readable(lambda: tcc("attack", 0), "Bosses/tcc_attack")
    save_readable(lambda: tcc("hurt", 0), "Bosses/tcc_hurt")
    save_readable(lambda: tcc("dead", 0), "Bosses/tcc_dead")
    for f in range(2):
        save_readable(lambda: tcc("idle", f, ghost=True), f"Bosses/tcc_ghost{f}")
        save_readable(lambda: tcc("dance", f, ghost=True), f"Bosses/tcc_dance{f}")


# --------------------------------------------------------------------------
# Itens, projeteis, cenario, UI
# --------------------------------------------------------------------------

def gen_cats():
    variants = {
        "orange": ((240, 150, 50, 255), (200, 100, 30, 255)),
        "gray": ((150, 150, 160, 255), (100, 100, 115, 255)),
        "black": ((50, 45, 55, 255), (255, 255, 255, 255)),
    }
    for name, (fur, stripe) in variants.items():
        for f, pose in enumerate(["run0", "run1", "scratch"]):
            img = new(36, 28)
            d = ImageDraw.Draw(img)
            by = 12 if pose != "run1" else 11
            d.rounded_rectangle([6, by, 26, by + 9], radius=4, fill=fur)  # corpo
            for k in range(3):
                d.line([(10 + k * 5, by + 1), (11 + k * 5, by + 4)], fill=stripe)
            # rabo
            d.line([(6, by + 3), (2, by - 4 if f != 1 else by - 2), (3, by - 7)], fill=fur, width=3)
            # cabeca
            hx, hy = 24, by - 6
            d.rounded_rectangle([hx, hy, hx + 10, hy + 9], radius=3, fill=fur)
            d.polygon([(hx, hy + 1), (hx + 2, hy - 4), (hx + 4, hy)], fill=fur)
            d.polygon([(hx + 6, hy), (hx + 8, hy - 4), (hx + 10, hy + 1)], fill=fur)
            eye = (90, 220, 90, 255) if name != "orange" else (80, 170, 255, 255)
            rect(d, hx + 3, hy + 3, hx + 4, hy + 4, eye)
            rect(d, hx + 7, hy + 3, hx + 8, hy + 4, eye)
            rect(d, hx + 5, hy + 6, hx + 6, hy + 6, (255, 140, 160, 255))
            # patas
            if pose == "run0":
                legs = [(8, 0), (12, 2), (20, 2), (24, 0)]
            elif pose == "run1":
                legs = [(9, 2), (13, 0), (19, 0), (23, 2)]
            else:
                legs = [(9, 0), (13, 0), (20, 0)]
            for lx, lift in legs:
                rect(d, lx, by + 9, lx + 2, by + 13 - lift, fur)
            if pose == "scratch":
                d.line([(28, by + 4), (34, by - 8)], fill=fur, width=3)
                for k in range(3):
                    d.line([(33 + k, by - 10 + k * 2), (35, by - 11 + k * 2)], fill=(255, 255, 255, 255))
            save(outline(img), f"Cats/cat_{name}_{pose}", "center")
    for f in range(2):
        img = new(28, 28)
        d = ImageDraw.Draw(img)
        for k in range(3):
            off = k * 6 + f * 2
            d.line([(6 + off, 2), (2 + off, 25)], fill=(255, 255, 255, 255), width=2)
            d.line([(7 + off, 2), (3 + off, 25)], fill=(255, 120, 120, 255), width=1)
        save(img, f"Cats/scratch{f}")


def new_mask(w, h):
    m = Image.new("L", (w, h), 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, w - 1, h - 1], radius=5, fill=255)
    return m


def gen_items():
    # ponto na materia: selo verde "+1 PT" com brilho passando (4 frames)
    for f in range(4):
        img = new(26, 22)
        d = ImageDraw.Draw(img)
        d.rounded_rectangle([0, 0, 25, 21], radius=5, fill=(222, 176, 52, 255))   # aro dourado
        d.rounded_rectangle([2, 2, 23, 19], radius=4, fill=(46, 160, 84, 255))
        rect(d, 3, 3, 22, 4, (96, 206, 128, 255))
        draw_text(img, 13, 1, "+1", (255, 255, 255, 255), center=True, shadow=(22, 92, 48, 255))
        draw_text(img, 13, 10, "PT", (236, 255, 236, 255), center=True)
        # brilho diagonal atravessando o selo
        sx = [-6, 6, 18, 40][f]
        shine = new(26, 22)
        ds = ImageDraw.Draw(shine)
        for k in range(3):
            ds.line([(sx + k, 19), (sx + k + 10, 2)], fill=(255, 255, 255, 110))
        sa = np.array(shine)
        sa[:, :, 3] = np.where(np.array(new_mask(26, 22)) > 0, sa[:, :, 3], 0)
        img.alpha_composite(Image.fromarray(sa))
        save(outline(img), f"Items/point{f}")

    # maquina de suco (estados 3,2,1,0 usos)
    for uses in range(4):
        W, H = 64, 96
        img = new(W, H)
        d = ImageDraw.Draw(img)
        body = (210, 50, 60, 255) if uses > 0 else (120, 70, 75, 255)
        d.rounded_rectangle([2, 4, W - 3, H - 3], radius=4, fill=body)
        rect(d, 2, H - 10, W - 3, H - 3, shade(body, 0.6))
        # letreiro
        rect(d, 6, 7, W - 7, 17, (255, 240, 200, 255) if uses else (150, 140, 130, 255))
        draw_text(img, W // 2, 7, "SUCOS" if uses else "VAZIO", (180, 30, 30, 255), center=True)
        # janela com copos
        rect(d, 6, 21, W - 7, 41, (40, 50, 70, 255))
        cols = [(255, 170, 40, 255), (210, 230, 120, 255), (120, 200, 255, 255)]
        for i, c in enumerate(cols):
            x = 12 + i * 16
            d.polygon([(x, 26), (x + 9, 26), (x + 8, 38), (x + 1, 38)], fill=(230, 240, 255, 255))
            if uses > 0:
                d.polygon([(x + 1, 30), (x + 8, 30), (x + 8, 38), (x + 1, 38)], fill=c)
        # botoes com nomes
        labels = ["TROPICAL", "UVA BRANCA", "ÁGUA"]
        for i, (lab, c) in enumerate(zip(labels, cols)):
            y = 45 + i * 11
            rect(d, 5, y, W - 6, y + 9, (250, 245, 235, 255))
            rect(d, 6, y + 2, 11, y + 7, c if uses else (120, 120, 120, 255))
            draw_text(img, 14, y, lab, (40, 30, 30, 255))
        # luzes de usos
        for i in range(3):
            c = (90, 255, 120, 255) if i < uses else (60, 40, 40, 255)
            d.ellipse([20 + i * 9, 80, 25 + i * 9, 85], fill=c)
        rect(d, 44, 79, 56, 86, (30, 30, 30, 255))  # saida
        save(outline(img), f"Items/juice{uses}", "bottom")

    # plataforma (carteira / mesa)
    img = new(96, 18)
    d = ImageDraw.Draw(img)
    rect(d, 0, 0, 95, 6, (180, 125, 70, 255))
    rect(d, 0, 0, 95, 1, (220, 170, 110, 255))
    rect(d, 0, 6, 95, 8, (120, 80, 45, 255))
    for x in (6, 86):
        rect(d, x, 9, x + 3, 17, (90, 90, 100, 255))
    save(outline(img), "Items/platform")

    # diploma
    img = new(30, 16)
    d = ImageDraw.Draw(img)
    rect(d, 2, 3, 27, 12, (245, 240, 220, 255))
    d.ellipse([0, 2, 5, 13], fill=(225, 215, 190, 255))
    d.ellipse([25, 2, 29, 13], fill=(225, 215, 190, 255))
    rect(d, 13, 2, 16, 13, (200, 30, 40, 255))
    save(outline(img), "Items/diploma")

    # particula quadrada e brilho
    img = new(4, 4)
    ImageDraw.Draw(img).rectangle([0, 0, 3, 3], fill=(255, 255, 255, 255))
    save(img, "FX/pixel")
    img = new(11, 11)
    d = ImageDraw.Draw(img)
    d.line([(5, 0), (5, 10)], fill=(255, 255, 255, 255))
    d.line([(0, 5), (10, 5)], fill=(255, 255, 255, 255))
    rect(d, 4, 4, 6, 6, (255, 255, 255, 255))
    save(img, "FX/sparkle")
    img = new(48, 48)
    d = ImageDraw.Draw(img)
    for r in range(24, 0, -2):
        d.ellipse([24 - r, 24 - r, 24 + r, 24 + r], fill=(255, 255, 220, int(10 + (24 - r) * 5)))
    save(img, "FX/glow")
    img = new(40, 12)
    d = ImageDraw.Draw(img)
    d.ellipse([0, 0, 39, 11], fill=(255, 200, 80, 220))
    d.ellipse([6, 3, 33, 9], fill=(255, 255, 200, 255))
    save(img, "FX/shockwave")


def gen_projectiles():
    for f in range(2):
        img = new(16, 14)
        d = ImageDraw.Draw(img)
        if f == 0:
            rect(d, 1, 2, 14, 11, (60, 100, 200, 255))
            rect(d, 2, 3, 13, 4, (240, 230, 200, 255))
            rect(d, 7, 2, 8, 11, (30, 50, 120, 255))
        else:
            d.polygon([(1, 3), (8, 6), (14, 3), (14, 11), (8, 13), (1, 11)], fill=(60, 100, 200, 255))
            d.line([(8, 6), (8, 13)], fill=(240, 230, 200, 255))
        save(outline(img), f"Projectiles/book{f}")
    # bola de papel
    img = new(12, 12)
    d = ImageDraw.Draw(img)
    d.ellipse([1, 1, 10, 10], fill=(240, 240, 230, 255))
    d.line([(3, 4), (7, 6), (5, 9)], fill=(170, 170, 160, 255))
    save(outline(img), "Projectiles/paperball")
    # integral
    img = new(12, 18)
    d = ImageDraw.Draw(img)
    d.line([(8, 1), (6, 3), (6, 14), (4, 16), (2, 15)], fill=(220, 40, 40, 255), width=2)
    d.line([(8, 1), (10, 2)], fill=(220, 40, 40, 255), width=2)
    save(outline(img, (255, 255, 255, 255)), "Projectiles/integral")
    # interrogacao
    img = new(14, 14)
    d = ImageDraw.Draw(img)
    d.ellipse([0, 0, 13, 13], fill=(150, 90, 210, 255))
    draw_text(img, 7, 1, "?", (255, 255, 255, 255), scale=2, center=True)
    save(outline(img), "Projectiles/question")
    # nota zero
    img = new(18, 18)
    d = ImageDraw.Draw(img)
    d.ellipse([0, 0, 17, 17], fill=(200, 20, 30, 255))
    draw_text(img, 9, 1, "0", (255, 255, 255, 255), scale=2, center=True)
    save(outline(img), "Projectiles/zero")
    # raio (eletronica / eletromag)
    img = new(12, 18)
    d = ImageDraw.Draw(img)
    d.polygon([(7, 0), (1, 10), (5, 10), (3, 17), (11, 6), (7, 6), (9, 0)], fill=(255, 230, 60, 255))
    save(outline(img), "Projectiles/bolt")


def gen_vehicle():
    for f in range(2):
        W, H = 132, 60
        img = new(W, H)
        d = ImageDraw.Draw(img)
        # carroceria
        d.polygon([(4, 30), (14, 26), (36, 24), (50, 10), (96, 10), (110, 24), (126, 28), (128, 46), (4, 46)],
                  fill=(245, 245, 245, 255))
        rect(d, 4, 34, 128, 42, (30, 30, 40, 255))
        draw_text(img, 66, 33, "POLÍCIA", (255, 255, 255, 255), center=True)
        # janelas
        d.polygon([(54, 13), (72, 13), (72, 24), (42, 24)], fill=(110, 160, 210, 255))
        d.polygon([(76, 13), (94, 13), (106, 24), (76, 24)], fill=(110, 160, 210, 255))
        # giroflex
        red = (255, 40, 40, 255) if f == 0 else (110, 20, 20, 255)
        blue = (40, 90, 255, 255) if f == 1 else (20, 30, 110, 255)
        rect(d, 60, 5, 71, 9, red)
        rect(d, 72, 5, 83, 9, blue)
        # farol
        rect(d, 122, 30, 127, 33, (255, 240, 150, 255))
        rect(d, 4, 30, 8, 33, (220, 40, 40, 255))
        # rodas
        for wx in (30, 102):
            d.ellipse([wx - 10, 38, wx + 10, 58], fill=(25, 25, 30, 255))
            d.ellipse([wx - 5, 43, wx + 5, 53], fill=(170, 170, 180, 255))
            if f == 0:
                d.line([(wx - 4, 48), (wx + 4, 48)], fill=(60, 60, 60, 255))
            else:
                d.line([(wx, 44), (wx, 52)], fill=(60, 60, 60, 255))
        save(outline(img), f"NPC/police{f}", "bottom")


def gen_ui():
    # coracoes
    for name, fill in (("full", 2), ("half", 1), ("empty", 0)):
        img = new(14, 13)
        d = ImageDraw.Draw(img)
        shape = [(7, 12), (1, 6), (1, 3), (3, 1), (5, 1), (7, 3), (9, 1), (11, 1), (13, 3), (13, 6)]
        d.polygon(shape, fill=(70, 40, 50, 255))
        if fill >= 1:
            d.polygon([(7, 12), (1, 6), (1, 3), (3, 1), (5, 1), (7, 3)], fill=(230, 40, 60, 255))
        if fill == 2:
            d.polygon([(7, 12), (7, 3), (9, 1), (11, 1), (13, 3), (13, 6)], fill=(230, 40, 60, 255))
            rect(d, 3, 3, 4, 4, (255, 180, 190, 255))
        save(outline(img), f"UI/heart_{name}")
    # icone gato
    img = new(16, 14)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([1, 3, 14, 13], radius=3, fill=(240, 150, 50, 255))
    d.polygon([(1, 4), (3, 0), (6, 3)], fill=(240, 150, 50, 255))
    d.polygon([(9, 3), (12, 0), (14, 4)], fill=(240, 150, 50, 255))
    rect(d, 4, 7, 5, 8, OUTLINE)
    rect(d, 10, 7, 11, 8, OUTLINE)
    save(outline(img), "UI/cat_icon")
    # cadeado
    img = new(12, 14)
    d = ImageDraw.Draw(img)
    d.arc([2, 0, 9, 9], 180, 360, fill=(180, 180, 190, 255), width=2)
    rect(d, 2, 4, 9, 4, (180, 180, 190, 255))
    rect(d, 1, 5, 10, 13, (230, 190, 60, 255))
    rect(d, 5, 8, 6, 10, OUTLINE)
    save(outline(img), "UI/lock")
    # setas da batalha de danca
    colors = {"left": (230, 70, 160), "down": (60, 170, 255), "up": (90, 220, 90), "right": (255, 90, 70)}
    for dname, col in colors.items():
        for variant in ("fill", "target"):
            img = new(34, 34)
            d = ImageDraw.Draw(img)
            pts = [(17, 2), (31, 16), (23, 16), (23, 31), (11, 31), (11, 16), (3, 16)]
            if variant == "fill":
                d.polygon(pts, fill=col + (255,))
                d.polygon([(17, 6), (26, 15), (20, 15), (20, 27), (14, 27), (14, 15), (8, 15)],
                          fill=shade(col + (255,), 1.25))
            else:
                d.polygon(pts, outline=(230, 230, 240, 255))
                d.polygon([(17, 4), (29, 16), (22, 16), (22, 30), (12, 30), (12, 16), (5, 16)],
                          outline=(140, 140, 160, 255))
            rot = {"up": 0, "left": 90, "down": 180, "right": -90}[dname]
            img = img.rotate(rot, resample=Image.NEAREST)
            if variant == "fill":
                img = outline(img)
            save(img, f"UI/arrow_{dname}_{variant}")

    # baloes de fala
    def bubble(text, rel, scale=2):
        tw, th = text_size(text, scale)
        W, H = tw + 16, th + 22
        img = new(W, H)
        d = ImageDraw.Draw(img)
        d.rounded_rectangle([1, 1, W - 2, H - 12], radius=6, fill=(255, 255, 255, 255), outline=OUTLINE, width=2)
        d.polygon([(W // 2 - 6, H - 13), (W // 2 + 6, H - 13), (W // 2 - 2, H - 2)], fill=(255, 255, 255, 255))
        d.line([(W // 2 - 6, H - 12), (W // 2 - 2, H - 2), (W // 2 + 6, H - 12)], fill=OUTLINE, width=2)
        draw_text(img, 8, 6, text, (30, 25, 45, 255), scale=scale)
        save(img, rel)

    bubble("SIGA EM FRENTE", "UI/bubble_adilg")
    bubble("ME DA PREJUÍZO\nPRA VER...", "UI/bubble_louco")
    bubble("PARABÉNS,\nFORMANDO(A)!", "UI/bubble_dean")
    bubble("AGORA É NA\nDANÇA!", "UI/bubble_tcc")

    # logotipo: desenhado em 1x (contorno + sombra limpos) e ampliado sem
    # suavizar, para manter o pixel nitido
    t1, t2 = "RUMO À", "FORMATURA"
    w1, _ = text_size(t1)
    w2, _ = text_size(t2)
    W = max(w1, w2) + 6
    base = new(W, 22)
    draw_text(base, W // 2, 1, t1, (255, 214, 70, 255), center=True)
    draw_text(base, W // 2, 11, t2, (255, 255, 255, 255), center=True)
    a = np.array(base)
    # gradiente: topo de cada letra mais claro
    for y in range(a.shape[0]):
        k = 1.12 - 0.05 * (y % 10)
        m = a[y, :, 3] > 0
        a[y, m, :3] = np.clip(a[y, m, :3] * k, 0, 255)
    base = Image.fromarray(a)
    shadow = Image.new("RGBA", base.size, (0, 0, 0, 0))
    sa = np.array(base)
    sa[sa[:, :, 3] > 0] = (34, 22, 70, 255)
    shadow = Image.fromarray(sa)
    logo = new(W + 2, 24)
    logo.alpha_composite(shadow, (1, 2))
    logo.alpha_composite(base, (0, 0))
    logo = outline(logo, (20, 12, 40, 255))
    img = logo.resize((logo.width * 8, logo.height * 8), Image.NEAREST)
    save(img, "UI/logo")


# --------------------------------------------------------------------------
# Cenario: chao, blocos, plataformas e objetos de cada fase (Props/)
# --------------------------------------------------------------------------

def noise_fill(d, x0, y0, x1, y1, base, rng, amount=0.08, density=0.25):
    rect(d, x0, y0, x1, y1, base)
    for _ in range(int((x1 - x0 + 1) * (y1 - y0 + 1) * density)):
        x = rng.randint(x0, x1)
        y = rng.randint(y0, y1)
        d.point((x, y), fill=shade(base, 1 + rng.uniform(-amount, amount)))


def gen_soft():
    """Texturas suaves usadas pela iluminacao em tempo de execucao."""
    def radial(w, h, power=2.0, inner=0.0):
        y, x = np.mgrid[0:h, 0:w].astype(np.float32)
        nx = (x + 0.5) / w * 2 - 1
        ny = (y + 0.5) / h * 2 - 1
        r = np.sqrt(nx ** 2 + ny ** 2)
        v = np.clip((1 - r) / max(1e-3, 1 - inner), 0, 1)
        return v ** power

    # sombra de contato (elipse escura com borda suave)
    v = radial(96, 24, 1.4)
    a = np.zeros((24, 96, 4), np.uint8)
    a[:, :, 3] = (v * 255).astype(np.uint8)
    save_soft(Image.fromarray(a), "shadow")
    # brilho radial (luz de lampada, monitor, pontos)
    v = radial(128, 128, 2.2)
    a = np.zeros((128, 128, 4), np.uint8)
    a[:, :, :3] = 255
    a[:, :, 3] = (v * 255).astype(np.uint8)
    save_soft(Image.fromarray(a), "glow")
    # raio de luz: feixe vertical que abre para baixo e some nas pontas
    h, w = 256, 64
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    t = y / (h - 1)
    half = 0.25 + 0.75 * t                       # mais largo embaixo
    nx = np.abs((x + 0.5) / w * 2 - 1) / half
    across = np.clip(1 - nx, 0, 1) ** 1.6
    along = np.clip(np.sin(np.clip(t, 0, 1) * math.pi), 0, 1) ** 0.8
    a = np.zeros((h, w, 4), np.uint8)
    a[:, :, :3] = 255
    a[:, :, 3] = (across * along * 255).astype(np.uint8)
    save_soft(Image.fromarray(a), "ray")
    # neblina: gradiente vertical (opaco embaixo, transparente em cima)
    h = 256
    a = np.zeros((h, 8, 4), np.uint8)
    a[:, :, :3] = 255
    a[:, :, 3] = (np.linspace(0, 1, h)[:, None] ** 1.8 * 255).astype(np.uint8)
    save_soft(Image.fromarray(a), "haze")
    # vinheta de tela
    w, h = 320, 180
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    nx = (x + 0.5) / w * 2 - 1
    ny = (y + 0.5) / h * 2 - 1
    r = np.sqrt(nx ** 2 * 0.85 + ny ** 2 * 1.1)
    v = np.clip((r - 0.55) / 0.75, 0, 1) ** 1.7
    a = np.zeros((h, w, 4), np.uint8)
    a[:, :, 3] = (v * 255).astype(np.uint8)
    save_soft(Image.fromarray(a), "vignette")
    # particula macia (poeira, polen)
    v = radial(16, 16, 1.5)
    a = np.zeros((16, 16, 4), np.uint8)
    a[:, :, :3] = 255
    a[:, :, 3] = (v * 255).astype(np.uint8)
    save_soft(Image.fromarray(a), "mote")


def bevel(d, x0, y0, x1, y1, base, rng, hi=1.2, lo=0.7, noise=0.06, density=0.35):
    """Peca com volume: preenchimento com ruido, luz em cima/esquerda, sombra embaixo/direita."""
    noise_fill(d, x0, y0, x1, y1, base, rng, noise, density)
    rect(d, x0, y0, x1, y0, shade(base, hi))
    rect(d, x0, y0, x0, y1, shade(base, (hi + 1) / 2))
    rect(d, x0, y1, x1, y1, shade(base, lo))
    rect(d, x1, y0, x1, y1, shade(base, (lo + 1) / 2))


def dither_gradient(img, y0, y1, dark=0.75):
    """Escurece de cima para baixo com pontilhado (oclusao do chao)."""
    a = np.array(img).astype(np.float32)
    for y in range(y0, y1 + 1):
        t = (y - y0) / max(1, y1 - y0)
        for x in range(a.shape[1]):
            k = 1 - (1 - dark) * t
            if ((x + y) % 2) and t > 0.5:
                k *= 0.95
            a[y, x, :3] *= k
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def gen_menu_art():
    """Capa do menu (desfocada), paineis arredondados da interface e estrelas
    da abertura."""
    from PIL import ImageFilter, ImageEnhance
    # capa: foto inteira, laterais completadas como nos outros fundos, ampliada
    # e com desfoque suave (fica atras do menu)
    capa = Image.open(os.path.join(IMG_SRC, "capa.png")).convert("RGB")
    capa = extend_background(capa, min_aspect=16 / 9)
    capa = capa.resize((1920, round(1920 * capa.height / capa.width)), Image.LANCZOS)
    capa = capa.filter(ImageFilter.GaussianBlur(5))
    capa = ImageEnhance.Brightness(capa).enhance(0.85)
    p = os.path.join(BG, "capa_blur.png")
    capa.save(p)
    write_meta(p, "center", ppu=100, filter_mode=1, maxsize=2048)

    def rounded(w, h, r, fill_alpha=255, ring=0, blur=0):
        big = 4
        m = Image.new("L", (w * big, h * big), 0)
        d = ImageDraw.Draw(m)
        d.rounded_rectangle([0, 0, w * big - 1, h * big - 1], radius=r * big, fill=fill_alpha)
        if ring:
            d.rounded_rectangle([ring * big, ring * big, w * big - 1 - ring * big, h * big - 1 - ring * big],
                                radius=max(1, (r - ring)) * big, fill=0)
        m = m.resize((w, h), Image.LANCZOS)
        if blur:
            pad = blur * 3
            mm = Image.new("L", (w + pad * 2, h + pad * 2), 0)
            mm.paste(m, (pad, pad))
            m = mm.filter(ImageFilter.GaussianBlur(blur))
        out = Image.new("RGBA", m.size, (255, 255, 255, 0))
        out.putalpha(m)
        return out

    save_soft(rounded(64, 64, 16), "ui_panel")              # painel (9-slice, borda 20)
    save_soft(rounded(64, 64, 16, ring=3), "ui_frame")      # moldura
    save_soft(rounded(64, 64, 16, blur=8), "ui_shadow")     # sombra difusa (borda 44)
    # brilho do topo dos paineis (vidro): gradiente branco -> transparente
    g = np.zeros((64, 8, 4), np.uint8)
    g[:, :, :3] = 255
    g[:, :, 3] = (np.clip(1 - np.linspace(0, 1, 64), 0, 1)[:, None] ** 2 * 255).astype(np.uint8)
    save_soft(Image.fromarray(g), "ui_sheen")
    # campo de estrelas da abertura
    rng = random.Random(3)
    W, H = 1024, 576
    a = np.zeros((H, W, 4), np.uint8)
    for _ in range(900):
        x, y = rng.randrange(W), rng.randrange(H)
        b = rng.choice([90, 130, 170, 220, 255])
        a[y, x] = (b, b, min(255, b + 20), 255)
        if b == 255 and rng.random() < 0.3:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if 0 <= x + dx < W and 0 <= y + dy < H:
                    a[y + dy, x + dx] = (120, 120, 140, 255)
    save_soft(Image.fromarray(a), "stars")


def gen_tiles():
    rng = random.Random(11)
    T = 48
    # ---- frente: grama + meio-fio + calcada de blocos com volume ----
    img = new(T, T); d = ImageDraw.Draw(img)
    rect(d, 0, 0, T - 1, T - 1, (96, 92, 88, 255))      # rejunte
    for row, y in enumerate(range(12, T, 12)):
        off = 0 if row % 2 == 0 else 12
        for x in range(off - 24, T, 24):
            x0, x1 = max(0, x), min(T - 1, x + 22)
            if x1 > x0:
                bevel(d, x0, y, x1, min(T - 1, y + 10), (162, 156, 148, 255), rng)
    rect(d, 0, 6, T - 1, 10, (204, 198, 188, 255))      # meio-fio
    rect(d, 0, 6, T - 1, 6, (236, 232, 222, 255))
    rect(d, 0, 10, T - 1, 11, (118, 112, 106, 255))
    rect(d, 0, 0, T - 1, 5, (78, 150, 60, 255))          # grama
    for x in range(T):
        hgt = rng.randint(1, 4)
        rect(d, x, 0, x, hgt, (110, 186, 76, 255) if x % 3 else (140, 206, 96, 255))
        if rng.random() < 0.25:
            d.point((x, 5), fill=(56, 112, 44, 255))
    img = dither_gradient(img, 12, T - 1, 0.82)
    save(img, "Props/frente_top")
    img = new(T, T); d = ImageDraw.Draw(img)
    noise_fill(d, 0, 0, T - 1, T - 1, (104, 80, 58, 255), rng, 0.14, 0.5)
    for _ in range(9):                                   # pedrinhas
        x, y = rng.randint(1, T - 4), rng.randint(1, T - 4)
        rect(d, x, y, x + 2, y + 1, (146, 130, 110, 255))
        rect(d, x, y + 2, x + 2, y + 2, (70, 54, 40, 255))
    save(img, "Props/frente_fill")

    # ---- tras: asfalto com guia de concreto, faixa amarela e rachaduras ----
    img = new(T, T); d = ImageDraw.Draw(img)
    noise_fill(d, 0, 0, T - 1, T - 1, (86, 86, 92, 255), rng, 0.18, 0.6)
    rect(d, 0, 0, T - 1, 5, (162, 162, 166, 255))
    rect(d, 0, 0, T - 1, 0, (206, 206, 210, 255))
    rect(d, 0, 6, T - 1, 7, (56, 56, 62, 255))
    rect(d, 4, 20, 30, 23, (226, 190, 44, 255))
    rect(d, 4, 20, 30, 20, (250, 222, 110, 255))
    rect(d, 4, 23, 30, 23, (170, 138, 28, 255))
    d.line([(34, 30), (40, 33), (44, 32), (47, 35)], fill=(52, 52, 58, 255))
    d.line([(10, 38), (16, 41)], fill=(52, 52, 58, 255))
    img = dither_gradient(img, 8, T - 1, 0.8)
    save(img, "Props/tras_top")
    img = new(T, T); d = ImageDraw.Draw(img)
    noise_fill(d, 0, 0, T - 1, T - 1, (62, 60, 66, 255), rng, 0.18, 0.6)
    save(img, "Props/tras_fill")

    # ---- laboratorio: piso vinilico com brilho e rodape ----
    img = new(T, T); d = ImageDraw.Draw(img)
    for yy in range(0, T, 12):
        for xx in range(0, T, 12):
            c = (200, 208, 218, 255) if ((xx + yy) // 12) % 2 == 0 else (112, 128, 152, 255)
            bevel(d, xx, yy, xx + 11, yy + 11, c, rng, 1.1, 0.85, 0.03, 0.2)
    rect(d, 0, 0, T - 1, 3, (84, 104, 134, 255))
    rect(d, 0, 0, T - 1, 0, (130, 150, 180, 255))
    rect(d, 0, 4, T - 1, 4, (52, 62, 82, 255))
    img = dither_gradient(img, 5, T - 1, 0.84)
    save(img, "Props/lab_top")
    img = new(T, T); d = ImageDraw.Draw(img)
    noise_fill(d, 0, 0, T - 1, T - 1, (70, 76, 92, 255), rng, 0.1, 0.4)
    save(img, "Props/lab_fill")

    # ---- cantina: xadrez vitrificado ----
    img = new(T, T); d = ImageDraw.Draw(img)
    for yy in range(0, T, 16):
        for xx in range(0, T, 16):
            c = (238, 230, 212, 255) if ((xx + yy) // 16) % 2 == 0 else (156, 62, 52, 255)
            bevel(d, xx, yy, xx + 15, yy + 15, c, rng, 1.12, 0.82, 0.03, 0.2)
            d.point((xx + 3, yy + 3), fill=(255, 255, 255, 255))
    rect(d, 0, 0, T - 1, 2, (96, 66, 46, 255))
    img = dither_gradient(img, 3, T - 1, 0.84)
    save(img, "Props/cantina_top")
    img = new(T, T); d = ImageDraw.Draw(img)
    noise_fill(d, 0, 0, T - 1, T - 1, (86, 58, 46, 255), rng, 0.12, 0.4)
    save(img, "Props/cantina_fill")

    # ---- paredes (blocos solidos, desenhados em modo Tiled) ----
    img = new(T, T); d = ImageDraw.Draw(img)            # tijolos com volume
    rect(d, 0, 0, T - 1, T - 1, (176, 162, 146, 255))   # argamassa
    for row in range(4):
        y = row * 12
        off = 0 if row % 2 == 0 else 12
        for x in range(off - 24, T, 24):
            x0, x1 = max(0, x), min(T - 1, x + 22)
            if x1 > x0:
                base = (150 + rng.randint(-12, 12), 70 + rng.randint(-8, 8), 50, 255)
                bevel(d, x0, y, x1, y + 10, base, rng, 1.22, 0.7, 0.08, 0.4)
    save(img, "Props/wall_brick")
    img = new(T, T); d = ImageDraw.Draw(img)            # blocos de concreto
    rect(d, 0, 0, T - 1, T - 1, (110, 110, 104, 255))
    for (x0, y0, x1, y1) in ((0, 0, 22, 22), (24, 0, 47, 22), (0, 24, 10, 47), (12, 24, 34, 47), (36, 24, 47, 47)):
        bevel(d, x0, y0, x1, y1, (162, 162, 154, 255), rng, 1.16, 0.72, 0.08, 0.45)
    save(img, "Props/wall_concrete")
    img = new(T, T); d = ImageDraw.Draw(img)            # painel metalico escovado
    for y in range(T):
        c = shade((122, 136, 152), 1.0 + 0.08 * math.sin(y * 0.9))
        rect(d, 0, y, T - 1, y, c)
    rect(d, 0, 0, T - 1, 1, (184, 196, 210, 255))
    rect(d, 0, 0, 1, T - 1, (160, 172, 186, 255))
    rect(d, 0, T - 2, T - 1, T - 1, (76, 86, 100, 255))
    rect(d, T - 2, 0, T - 1, T - 1, (92, 102, 116, 255))
    for (x, y) in ((5, 5), (T - 7, 5), (5, T - 7), (T - 7, T - 7)):
        rect(d, x, y, x + 1, y + 1, (60, 68, 80, 255))
        d.point((x, y), fill=(210, 220, 230, 255))
    save(img, "Props/wall_metal")
    # beirada clara no topo dos blocos
    img = new(T, 6); d = ImageDraw.Draw(img)
    rect(d, 0, 0, T - 1, 5, (214, 206, 190, 255))
    rect(d, 0, 0, T - 1, 1, (250, 244, 232, 255))
    rect(d, 0, 4, T - 1, 4, (160, 150, 136, 255))
    rect(d, 0, 5, T - 1, 5, (96, 88, 78, 255))
    save(img, "Props/ledge")


def platform_sprite(name, top, side, legs=None, w=96, h=18):
    img = new(w, h); d = ImageDraw.Draw(img)
    rect(d, 0, 0, w - 1, 6, top)
    rect(d, 0, 0, w - 1, 1, shade(top, 1.25))
    rect(d, 0, 6, w - 1, 8, side)
    if legs:
        for x in (6, w - 10):
            rect(d, x, 9, x + 3, h - 1, legs)
    save(outline(img), name)


def gen_props():
    rng = random.Random(5)
    # ---------- plataformas (atravessaveis por baixo) ----------
    platform_sprite("Props/plat_concrete", (176, 172, 164, 255), (120, 116, 110, 255), w=96, h=12)
    platform_sprite("Props/plat_metal", (120, 130, 146, 255), (70, 78, 92, 255), w=96, h=12)
    img = new(96, 12); d = ImageDraw.Draw(img)           # grade de andaime
    rect(d, 0, 0, 95, 4, (230, 160, 40, 255))
    rect(d, 0, 0, 95, 0, (255, 210, 110, 255))
    for x in range(0, 96, 8):
        rect(d, x, 5, x + 1, 9, (150, 100, 30, 255))
    rect(d, 0, 9, 95, 11, (150, 100, 30, 255))
    save(outline(img), "Props/plat_scaffold")
    img = new(96, 14); d = ImageDraw.Draw(img)           # prateleira com livros
    for i, x in enumerate(range(4, 90, 6)):
        c = [(200, 60, 60, 255), (60, 120, 200, 255), (230, 190, 60, 255), (80, 170, 100, 255)][i % 4]
        hb = rng.randint(0, 3)
        rect(d, x, hb, x + 4, 8, c)
    rect(d, 0, 9, 95, 13, (150, 104, 62, 255))
    rect(d, 0, 9, 95, 9, (196, 146, 96, 255))
    save(outline(img), "Props/plat_shelf")

    # ---------- frente ----------
    img = new(120, 168); d = ImageDraw.Draw(img)         # arvore
    rect(d, 52, 96, 67, 167, (110, 74, 46, 255))
    rect(d, 52, 96, 55, 167, (140, 98, 62, 255))
    for (cx, cy, r, c) in ((60, 60, 44, (52, 120, 52, 255)), (34, 78, 30, (46, 106, 46, 255)),
                           (88, 76, 30, (46, 106, 46, 255)), (60, 40, 32, (70, 146, 64, 255)),
                           (46, 56, 18, (92, 170, 80, 255))):
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=c)
    for _ in range(90):
        x, y = rng.randint(20, 100), rng.randint(14, 104)
        if img.getpixel((x, y))[3]:
            d.point((x, y), fill=(36, 90, 40, 255))
    save(outline(img), "Props/tree", "bottom")
    img = new(64, 36); d = ImageDraw.Draw(img)            # arbusto
    for (cx, cy, r) in ((16, 22, 14), (32, 16, 16), (48, 22, 14)):
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(60, 132, 58, 255))
    for (x, y) in ((14, 16), (30, 10), (44, 18), (24, 24)):
        rect(d, x, y, x + 2, y + 2, (220, 90, 120, 255))
    rect(d, 0, 30, 63, 35, (60, 132, 58, 255))
    save(outline(img), "Props/bush", "bottom")
    img = new(24, 150); d = ImageDraw.Draw(img)           # poste
    rect(d, 10, 14, 13, 149, (70, 74, 86, 255))
    rect(d, 7, 140, 16, 149, (56, 60, 70, 255))
    rect(d, 2, 4, 21, 14, (56, 60, 70, 255))
    rect(d, 5, 12, 18, 16, (255, 236, 150, 255))
    save(outline(img), "Props/lamp", "bottom")
    img = new(96, 40); d = ImageDraw.Draw(img)            # banco de praca (plataforma)
    rect(d, 2, 0, 93, 4, (160, 104, 58, 255))
    rect(d, 2, 7, 93, 11, (160, 104, 58, 255))
    rect(d, 0, 20, 95, 25, (182, 122, 70, 255))
    rect(d, 0, 20, 95, 20, (214, 160, 104, 255))
    for x in (8, 84):
        rect(d, x, 0, x + 3, 39, (60, 60, 70, 255))
    save(outline(img), "Props/bench", "bottom")
    img = new(96, 54); d = ImageDraw.Draw(img)            # jardineira (solida)
    rect(d, 0, 14, 95, 53, (170, 166, 158, 255))
    rect(d, 0, 14, 95, 17, (206, 200, 192, 255))
    rect(d, 0, 50, 95, 53, (130, 126, 120, 255))
    for (cx, cy, r) in ((14, 12, 12), (36, 8, 12), (60, 10, 13), (82, 12, 12)):
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(66, 142, 60, 255))
    for (x, y) in ((12, 4), (34, 2), (58, 5), (80, 6), (46, 9)):
        rect(d, x, y, x + 2, y + 2, (250, 210, 70, 255))
    save(outline(img), "Props/planter", "bottom")
    img = new(30, 42); d = ImageDraw.Draw(img)            # lixeira
    rect(d, 3, 6, 26, 41, (60, 140, 80, 255))
    rect(d, 1, 2, 28, 7, (44, 110, 62, 255))
    for x in (8, 14, 20):
        rect(d, x, 12, x + 1, 36, (44, 110, 62, 255))
    save(outline(img), "Props/trash", "bottom")
    for letter in "EDH":                                  # placas do ICEA (uma por fase)
        img = new(84, 92); d = ImageDraw.Draw(img)
        rect(d, 10, 40, 15, 91, (80, 80, 90, 255))
        rect(d, 68, 40, 73, 91, (80, 80, 90, 255))
        rect(d, 0, 0, 83, 44, (32, 70, 140, 255))
        rect(d, 2, 2, 81, 42, (44, 96, 180, 255))
        draw_text(img, 42, 6, "ICEA", (255, 255, 255, 255), scale=2, center=True)
        draw_text(img, 42, 28, "BLOCO " + letter, (220, 230, 255, 255), center=True)
        save(outline(img), "Props/sign_" + letter.lower(), "bottom")
    img = new(64, 30); d = ImageDraw.Draw(img)            # bicicletario
    for x in range(4, 64, 14):
        d.arc([x - 6, 2, x + 6, 28], 180, 360, fill=(150, 156, 170, 255), width=2)
    rect(d, 0, 27, 63, 29, (110, 116, 130, 255))
    save(outline(img), "Props/bikerack", "bottom")

    # ---------- tras ----------
    img = new(112, 66); d = ImageDraw.Draw(img)           # cacamba (solida)
    d.polygon([(4, 10), (107, 10), (102, 58), (9, 58)], fill=(46, 120, 90, 255))
    rect(d, 2, 4, 109, 12, (36, 96, 72, 255))
    rect(d, 2, 4, 109, 5, (70, 160, 120, 255))
    for x in range(18, 100, 16):
        rect(d, x, 16, x + 2, 54, (36, 96, 72, 255))
    for wx in (20, 92):
        d.ellipse([wx - 6, 54, wx + 6, 65], fill=(30, 30, 34, 255))
    draw_text(img, 56, 26, "LIXO", (230, 240, 230, 255), center=True)
    save(outline(img), "Props/dumpster", "bottom")
    img = new(48, 48); d = ImageDraw.Draw(img)            # caixote (solido, empilhavel)
    rect(d, 0, 0, 47, 47, (186, 134, 74, 255))
    rect(d, 0, 0, 47, 4, (150, 104, 54, 255)); rect(d, 0, 43, 47, 47, (150, 104, 54, 255))
    rect(d, 0, 0, 4, 47, (150, 104, 54, 255)); rect(d, 43, 0, 47, 47, (150, 104, 54, 255))
    d.line([(5, 5), (42, 42)], fill=(150, 104, 54, 255), width=4)
    for y in (14, 26, 36):
        rect(d, 5, y, 42, y, (164, 116, 62, 255))
    save(img, "Props/crate", "bottom")
    img = new(40, 56); d = ImageDraw.Draw(img)            # barril (solido)
    rect(d, 2, 2, 37, 55, (60, 90, 170, 255))
    rect(d, 2, 2, 8, 55, (90, 124, 210, 255))
    for y in (6, 27, 48):
        rect(d, 0, y, 39, y + 3, (40, 60, 120, 255))
    save(outline(img), "Props/barrel", "bottom")
    img = new(56, 46); d = ImageDraw.Draw(img)            # ar-condicionado
    rect(d, 0, 0, 55, 45, (210, 212, 214, 255))
    rect(d, 0, 0, 55, 2, (240, 240, 242, 255))
    d.ellipse([6, 6, 40, 40], fill=(140, 144, 150, 255))
    for k in range(4):
        d.line([(23, 23), (23 + int(14 * math.cos(k * 1.57 + 0.4)), 23 + int(14 * math.sin(k * 1.57 + 0.4)))],
               fill=(90, 94, 100, 255), width=3)
    for y in range(8, 40, 5):
        rect(d, 44, y, 51, y + 1, (150, 152, 156, 255))
    save(outline(img), "Props/ac", "bottom")
    img = new(48, 48); d = ImageDraw.Draw(img)            # alambrado
    for x in range(-48, 96, 8):
        d.line([(x, 0), (x + 48, 48)], fill=(170, 176, 186, 200))
        d.line([(x + 48, 0), (x, 48)], fill=(170, 176, 186, 200))
    rect(d, 0, 0, 47, 2, (120, 126, 136, 255))
    rect(d, 22, 0, 25, 47, (120, 126, 136, 255))
    save(img, "Props/fence", "bottom")
    img = new(24, 30); d = ImageDraw.Draw(img)            # cone
    d.polygon([(12, 0), (20, 26), (4, 26)], fill=(250, 120, 30, 255))
    rect(d, 7, 12, 17, 15, (250, 250, 250, 255))
    rect(d, 0, 26, 23, 29, (60, 60, 60, 255))
    save(outline(img), "Props/cone", "bottom")
    img = new(16, 120); d = ImageDraw.Draw(img)           # pe do andaime
    rect(d, 6, 0, 9, 119, (200, 140, 40, 255))
    for y in range(10, 120, 26):
        d.line([(0, y), (15, y + 20)], fill=(160, 110, 30, 255), width=2)
    save(img, "Props/scaffold_leg", "bottom")
    img = new(40, 60); d = ImageDraw.Draw(img)            # cano
    rect(d, 14, 0, 25, 59, (130, 136, 146, 255))
    rect(d, 14, 0, 16, 59, (180, 186, 196, 255))
    rect(d, 10, 18, 29, 24, (100, 106, 116, 255))
    rect(d, 10, 44, 29, 50, (100, 106, 116, 255))
    save(outline(img), "Props/pipe", "bottom")

    # ---------- laboratorio ----------
    img = new(144, 56); d = ImageDraw.Draw(img)           # bancada (solida)
    rect(d, 0, 12, 143, 19, (40, 44, 52, 255))
    rect(d, 0, 12, 143, 13, (90, 96, 110, 255))
    rect(d, 4, 20, 139, 55, (200, 204, 210, 255))
    for x in (4, 50, 96):
        rect(d, x + 2, 24, x + 42, 51, (180, 186, 194, 255))
        rect(d, x + 20, 34, x + 25, 36, (90, 96, 110, 255))
    # frascos
    for (x, c) in ((14, (90, 220, 120, 200)), (34, (240, 90, 200, 200)), (100, (90, 160, 250, 200)), (122, (250, 220, 80, 200))):
        d.polygon([(x, 2), (x + 4, 2), (x + 4, 6), (x + 9, 12), (x - 5, 12), (x, 6)], fill=(220, 236, 246, 200))
        d.polygon([(x - 3, 9), (x + 7, 9), (x + 9, 12), (x - 5, 12)], fill=c)
    rect(d, 62, 0, 82, 11, (60, 64, 72, 255))     # microscopio
    rect(d, 70, 0, 74, 8, (200, 200, 210, 255))
    save(outline(img), "Props/labbench", "bottom")
    img = new(96, 62); d = ImageDraw.Draw(img)            # mesa com computador (plataforma)
    rect(d, 30, 0, 66, 22, (36, 38, 44, 255))
    rect(d, 33, 3, 63, 19, (70, 160, 220, 255))
    for y in range(6, 18, 3):
        rect(d, 36, y, 36 + rng.randint(8, 24), y, (180, 240, 255, 255))
    rect(d, 45, 22, 51, 27, (36, 38, 44, 255))
    rect(d, 20, 26, 60, 28, (60, 62, 70, 255))    # teclado
    rect(d, 0, 29, 95, 34, (196, 170, 130, 255))
    rect(d, 0, 29, 95, 29, (230, 206, 166, 255))
    for x in (4, 88):
        rect(d, x, 35, x + 3, 61, (90, 90, 100, 255))
    save(outline(img), "Props/pcdesk", "bottom")
    img = new(48, 112); d = ImageDraw.Draw(img)           # rack de servidores (solido)
    rect(d, 0, 0, 47, 111, (34, 36, 44, 255))
    for y in range(6, 104, 12):
        rect(d, 4, y, 43, y + 9, (60, 64, 76, 255))
        rect(d, 8, y + 3, 9, y + 4, (80, 230, 110, 255) if rng.random() > 0.3 else (240, 80, 70, 255))
        rect(d, 12, y + 3, 13, y + 4, (80, 200, 250, 255))
        rect(d, 20, y + 4, 40, y + 4, (40, 42, 50, 255))
    save(outline(img), "Props/server", "bottom")
    img = new(32, 44); d = ImageDraw.Draw(img)            # cadeira
    rect(d, 6, 0, 26, 18, (50, 60, 90, 255))
    rect(d, 4, 20, 28, 25, (50, 60, 90, 255))
    rect(d, 14, 25, 17, 36, (90, 90, 100, 255))
    rect(d, 4, 37, 28, 39, (90, 90, 100, 255))
    rect(d, 4, 40, 7, 43, (30, 30, 30, 255)); rect(d, 25, 40, 28, 43, (30, 30, 30, 255))
    save(outline(img), "Props/chair", "bottom")
    img = new(168, 100); d = ImageDraw.Draw(img)          # quadro branco
    rect(d, 0, 0, 167, 99, (170, 176, 186, 255))
    rect(d, 4, 4, 163, 95, (246, 248, 250, 255))
    draw_text(img, 12, 10, "T(N) = O(N LOG N)", (30, 60, 160, 255))
    draw_text(img, 12, 26, "DY/DX = 2X", (190, 40, 40, 255))
    draw_text(img, 12, 42, "P = NP ?", (30, 120, 60, 255), scale=2)
    d.line([(110, 70), (130, 50), (150, 76)], fill=(30, 30, 30, 255), width=2)
    rect(d, 60, 92, 110, 97, (120, 126, 136, 255))
    save(outline(img), "Props/whiteboard", "bottom")
    img = new(64, 80); d = ImageDraw.Draw(img)            # armario (solido)
    rect(d, 0, 0, 63, 79, (150, 160, 176, 255))
    rect(d, 0, 0, 63, 2, (196, 204, 216, 255))
    rect(d, 31, 4, 32, 79, (110, 118, 132, 255))
    for x in (24, 38):
        rect(d, x, 34, x + 1, 44, (60, 64, 72, 255))
    for x in (6, 40):
        for y in (8, 12, 16):
            rect(d, x, y, x + 16, y, (110, 118, 132, 255))
    save(outline(img), "Props/cabinet", "bottom")
    img = new(64, 48); d = ImageDraw.Draw(img)            # cartaz tabela periodica
    rect(d, 0, 0, 63, 47, (250, 246, 230, 255))
    cols = [(240, 120, 120, 255), (120, 200, 240, 255), (250, 210, 100, 255), (150, 220, 140, 255)]
    for r in range(6):
        for c in range(9):
            if r < 2 and 1 < c < 7:
                continue
            rect(d, 3 + c * 6 + c // 1, 4 + r * 6 + r // 1, 7 + c * 6 + c // 1, 8 + r * 6 + r // 1, cols[(r + c) % 4])
    save(outline(img), "Props/poster", "bottom")

    # ---------- cantina ----------
    img = new(96, 44); d = ImageDraw.Draw(img)            # mesa com bandeja
    rect(d, 0, 14, 95, 19, (200, 80, 60, 255))
    rect(d, 0, 14, 95, 14, (240, 130, 110, 255))
    for x in (10, 82):
        rect(d, x, 20, x + 3, 43, (90, 90, 100, 255))
    rect(d, 20, 6, 50, 13, (220, 220, 210, 255))
    d.ellipse([24, 2, 34, 12], fill=(240, 200, 90, 255))
    rect(d, 60, 2, 66, 13, (240, 240, 250, 255))
    rect(d, 61, 6, 65, 12, (130, 70, 40, 255))
    save(outline(img), "Props/table", "bottom")


# Proporcao minima dos fundos: 16:9 com 15% de folga (paralaxe). Uma foto mais
# estreita que isso e centralizada inteira, na altura total, e as laterais sao
# completadas com o espelho desfocado e escurecido das bordas da propria foto.
# Assim a imagem nunca e cortada, nunca e esticada e nao sobra borda preta.
BG_MIN_ASPECT = 16 / 9 * 1.15
BG_MAX_HEIGHT = 1440


def enhance_photo(im):
    """Realce das fotos de fundo: contraste automatico suave, cor um pouco mais
    viva e nitidez leve (sem mudar o enquadramento nem a proporcao)."""
    from PIL import ImageFilter, ImageEnhance, ImageOps
    im = ImageOps.autocontrast(im, cutoff=0.6)
    im = ImageEnhance.Color(im).enhance(1.14)
    im = ImageEnhance.Contrast(im).enhance(1.05)
    return im.filter(ImageFilter.UnsharpMask(radius=1.6, percent=55, threshold=3))


def extend_background(im, min_aspect=BG_MIN_ASPECT, max_h=BG_MAX_HEIGHT):
    from PIL import ImageFilter, ImageEnhance
    im = im.convert("RGB")
    if im.height > max_h:
        im = im.resize((round(im.width * max_h / im.height), max_h), Image.LANCZOS)
    im = enhance_photo(im)
    w, h = im.size
    W = max(w, math.ceil(h * min_aspect))
    if W == w:
        return im
    pl = (W - w) // 2
    pr = W - w - pl
    canvas = Image.new("RGB", (W, h))
    canvas.paste(im, (pl, 0))
    # laterais: espelho das bordas (continua cores e linhas da foto)
    canvas.paste(im.crop((0, 0, min(pl, w), h)).transpose(Image.FLIP_LEFT_RIGHT).resize((pl, h)), (0, 0))
    canvas.paste(im.crop((w - min(pr, w), 0, w, h)).transpose(Image.FLIP_LEFT_RIGHT).resize((pr, h)), (pl + w, 0))
    blurred = canvas.filter(ImageFilter.GaussianBlur(max(4, h * 0.035)))
    blurred = ImageEnhance.Brightness(blurred).enhance(0.72)
    # mascara: foto nitida no centro, transicao suave para as laterais
    feather = max(6, int(w * 0.03))
    mask = np.zeros((h, W), np.uint8)
    mask[:, pl:pl + w] = 255
    ramp = np.linspace(0, 255, feather).astype(np.uint8)
    mask[:, pl:pl + feather] = ramp
    mask[:, pl + w - feather:pl + w] = ramp[::-1]
    return Image.composite(canvas, blurred, Image.fromarray(mask))


def copy_backgrounds():
    os.makedirs(BG, exist_ok=True)
    mapping = {"frente.png": "frente", "trás.png": "tras", "laboratorio.png": "laboratorio",
               "suspensao.png": "suspensao", "retorno.png": "retorno", "auditorio.png": "auditorio",
               "cantina.png": "cantina"}
    for src, dst in mapping.items():
        p = os.path.join(BG, dst + ".png")
        extend_background(Image.open(os.path.join(IMG_SRC, src))).save(p)
        # fotos: filtro bilinear para preservar a aparencia original
        write_meta(p, "center", ppu=100, filter_mode=1, maxsize=4096)


# --------------------------------------------------------------------------
# Audio sintetizado
# --------------------------------------------------------------------------

SR = 22050


def write_wav(name, samples):
    os.makedirs(AUD, exist_ok=True)
    s = np.clip(samples, -1, 1)
    data = (s * 32000).astype(np.int16)
    with wave.open(os.path.join(AUD, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


def tone(freq, dur, kind="square", vol=0.5, duty=0.5):
    n = int(SR * dur)
    t = np.arange(n) / SR
    if callable(freq):
        f = freq(t)
        phase = np.cumsum(f) / SR
    else:
        phase = freq * t
    ph = phase % 1.0
    if kind == "square":
        w = np.where(ph < duty, 1.0, -1.0)
    elif kind == "tri":
        w = 4 * np.abs(ph - 0.5) - 1
    elif kind == "saw":
        w = 2 * ph - 1
    elif kind == "sine":
        w = np.sin(2 * np.pi * ph)
    else:
        w = np.random.uniform(-1, 1, n)
    return w * vol


def env(x, a=0.005, r=None):
    n = len(x)
    e = np.ones(n)
    na = max(1, int(SR * a))
    e[:na] = np.linspace(0, 1, na)
    if r is None:
        e *= np.linspace(1, 0, n) ** 1.5
    else:
        nr = min(n, int(SR * r))
        e[-nr:] *= np.linspace(1, 0, nr)
    return x * e


def noise(dur, vol=0.5, lowpass=1.0):
    n = int(SR * dur)
    x = np.random.uniform(-1, 1, n)
    if lowpass < 1.0:
        y = np.zeros(n)
        acc = 0.0
        for i in range(n):
            acc += lowpass * (x[i] - acc)
            y[i] = acc
        x = y / max(1e-6, np.abs(y).max())
    return x * vol


def cat(*parts):
    return np.concatenate(parts)


def note_freq(n):
    names = {"C": -9, "D": -7, "E": -5, "F": -4, "G": -2, "A": 0, "B": 2}
    if n in ("-", "."):
        return 0
    base = names[n[0]]
    i = 1
    if n[i] == "#":
        base += 1
        i += 1
    elif n[i] == "b":
        base -= 1
        i += 1
    octave = int(n[i:])
    return 440.0 * 2 ** ((base + (octave - 4) * 12) / 12)


def sequence(notes, step, kind="square", vol=0.3, duty=0.5, legato=0.9):
    out = []
    for n in notes:
        if isinstance(n, tuple):
            n, length = n
        else:
            length = 1
        dur = step * length
        f = note_freq(n)
        if f == 0:
            out.append(np.zeros(int(SR * dur)))
        else:
            body = tone(f, dur * legato, kind, vol, duty)
            body = env(body, 0.004, 0.04)
            out.append(cat(body, np.zeros(int(SR * dur) - len(body))))
    return cat(*out)


def drums(pattern, step, bars):
    out = []
    for _ in range(bars):
        for ch in pattern:
            n = int(SR * step)
            if ch == "k":
                t = np.arange(n) / SR
                s = np.sin(2 * np.pi * np.cumsum(120 * np.exp(-t * 25) + 45) / SR) * np.exp(-t * 18) * 0.7
            elif ch == "s":
                s = env(noise(step, 0.4), 0.001) * 0.8
            elif ch == "h":
                s = cat(env(noise(0.03, 0.18), 0.001), np.zeros(n - int(SR * 0.03)))
            else:
                s = np.zeros(n)
            out.append(s[:n])
    return cat(*out)


def mix(*tracks):
    n = max(len(t) for t in tracks)
    out = np.zeros(n)
    for t in tracks:
        out[:len(t)] += t
    peak = np.abs(out).max()
    return out / peak * 0.85 if peak > 0.85 else out


def gen_audio():
    # ---- efeitos ----
    write_wav("jump", env(tone(lambda t: 300 + 900 * t / 0.15, 0.15, "square", 0.4, 0.25)))
    write_wav("step", env(noise(0.04, 0.25, 0.3)))
    write_wav("slash", env(noise(0.14, 0.6, 0.5), 0.002))
    write_wav("shoot", env(tone(lambda t: 900 - 600 * t / 0.12, 0.12, "square", 0.35, 0.3)))
    write_wav("hurt", env(tone(lambda t: 320 - 200 * t / 0.3, 0.3, "saw", 0.5)))
    write_wav("hit", env(cat(noise(0.03, 0.6), tone(180, 0.05, "square", 0.4)), 0.001))
    write_wav("enemy_die", mix(env(noise(0.4, 0.5, 0.25)), env(tone(lambda t: 500 - 400 * t / 0.4, 0.4, "square", 0.3, 0.2))))
    write_wav("coin", cat(env(tone(988, 0.07, "square", 0.35, 0.25), r=0.01), env(tone(1319, 0.2, "square", 0.35, 0.25))))
    write_wav("heal", cat(*[env(tone(f, 0.1, "tri", 0.5), r=0.03) for f in (523, 659, 784, 1047)], env(tone(1319, 0.3, "tri", 0.5))))
    shimmer = cat(*[env(tone(f, 0.12, "sine", 0.4), r=0.05) for f in (1047, 1319, 1568, 2093, 1568, 2093, 2637)])
    write_wav("adilg", mix(shimmer, np.concatenate([np.zeros(int(SR * 0.05)), shimmer * 0.4])))
    meow = tone(lambda t: 600 + 500 * np.sin(np.pi * np.clip(t / 0.45, 0, 1)) + 20 * np.sin(t * 60), 0.45, "saw", 0.35)
    write_wav("meow", env(meow, 0.03))
    write_wav("scratch", cat(*[env(noise(0.06, 0.5, 0.6), 0.002) for _ in range(3)]))
    write_wav("boss_roar", env(tone(lambda t: 90 + 30 * np.sin(t * 40), 0.9, "saw", 0.6), 0.05))
    write_wav("boss_hit", env(cat(noise(0.05, 0.7), tone(110, 0.12, "square", 0.5)), 0.001))
    write_wav("dance_hit", env(tone(1568, 0.1, "square", 0.3, 0.25)))
    write_wav("dance_miss", env(tone(110, 0.25, "saw", 0.4)))
    siren = cat(*[tone(f, 0.35, "square", 0.25, 0.5) for f in (740, 587) * 4])
    write_wav("siren", siren)
    write_wav("firework", mix(env(noise(0.6, 0.6, 0.15)), cat(np.zeros(int(SR * 0.15)), env(noise(0.45, 0.25)))))
    write_wav("select", env(tone(880, 0.08, "square", 0.3, 0.25)))
    write_wav("pause", cat(env(tone(660, 0.07, "square", 0.3)), env(tone(440, 0.1, "square", 0.3))))
    write_wav("special", cat(env(tone(lambda t: 400 + 1600 * t / 0.3, 0.3, "square", 0.3, 0.125))))
    write_wav("whoosh", env(noise(0.35, 0.4, 0.08), 0.1))
    write_wav("revive", env(tone(lambda t: 80 + 300 * t, 1.2, "saw", 0.5), 0.3))

    victory = sequence(["C5", "E5", "G5", ("C6", 2), "-", "A5", ("C6", 3), "-", "G5", "A5", "B5", ("C6", 4)], 0.13, "square", 0.35, 0.25)
    vb = sequence([("C3", 4), ("F3", 4), ("G3", 4), ("C3", 4)], 0.13 * 1.0, "tri", 0.4)
    write_wav("victory", mix(victory, vb))
    over = sequence(["G4", "F#4", "F4", ("E4", 3), "-", "D4", "C#4", ("C4", 6)], 0.16, "square", 0.35)
    write_wav("gameover", mix(over, sequence([("C3", 6), ("G2", 6), ("C2", 6)], 0.16, "tri", 0.4)))

    # ---- musicas (loops) ----
    st = 60 / 140 / 2  # colcheias a 140 bpm
    lead = ["E5", "G5", "A5", "-", "A5", "C6", "B5", "A5", "G5", "-", "E5", "-", "D5", "E5", ("G5", 2),
            "E5", "G5", "A5", "-", "A5", "C6", "D6", "C6", "B5", "-", "G5", "-", "A5", "-", ("A5", 2),
            "C6", "-", "B5", "A5", "G5", "-", "E5", "G5", "A5", "-", "G5", "E5", "D5", "-", ("E5", 2),
            "C5", "D5", "E5", "G5", "A5", "-", "G5", "E5", "D5", "-", "C5", "D5", ("E5", 4)]
    bass = []
    for root in ["A2", "A2", "F2", "G2", "A2", "A2", "F2", "E2"]:
        bass += [root, "-", root, root, "-", root, "-", root]
    stage = mix(sequence(lead, st, "square", 0.22, 0.25),
                sequence(bass, st, "tri", 0.35),
                drums("k-h-s-h-k-k-s-h-", st, 4))
    write_wav("music_stage", stage)

    bt = 60 / 160 / 2
    blead = ["A4", "A4", "C5", "A4", "D#5", "-", "D5", "C5", "A4", "A4", "C5", "A4", "G5", "-", "F5", "E5"] * 2
    bbass = (["A2"] * 8 + ["F2"] * 4 + ["G2"] * 4) * 2
    boss = mix(sequence(blead, bt, "saw", 0.18), sequence(bbass, bt, "square", 0.22, 0.5),
               drums("k-hkk-sh", bt, 4))
    write_wav("music_boss", boss)

    dt = 60 / 120 / 2
    dlead = ["C5", "-", "E5", "G5", "-", "E5", "A5", "G5", "F5", "-", "A5", "C6", "-", "A5", "G5", "-",
             "E5", "-", "G5", "C6", "-", "B5", "A5", "G5", "F5", "E5", "D5", "-", ("C5", 4)]
    dbass = []
    for r in ["C3", "C3", "F3", "F3", "A2", "A2", "G2", "G2"]:
        dbass += [r, r + "", "-", r]
    dance = mix(sequence(dlead, dt, "square", 0.2, 0.125), sequence(dbass, dt, "tri", 0.35),
                drums("k-h-s-h-", dt, 4))
    write_wav("music_dance", dance)

    mt = 60 / 100 / 2
    mlead = ["C5", "E5", "G5", "E5", "F5", "A5", "G5", "-", "E5", "G5", "C6", "B5", "A5", "G5", ("G5", 2),
             "A5", "G5", "F5", "E5", "D5", "E5", "F5", "-", "E5", "D5", "C5", "D5", ("C5", 4)]
    mbass = []
    for r in ["C3", "F3", "C3", "G3", "F3", "C3", "G2", "C3"]:
        mbass += [r, "-", r, "-"]
    write_wav("music_menu", mix(sequence(mlead, mt, "tri", 0.3), sequence(mbass, mt, "square", 0.15, 0.25)))

    gt = 60 / 110 / 2
    glead = ["G4", "C5", "E5", "G5", ("E5", 2), ("C5", 2), "D5", "E5", "F5", "A5", ("G5", 4),
             "A5", "G5", "F5", "E5", ("D5", 2), ("G4", 2), "C5", "E5", "D5", "B4", ("C5", 4)]
    gbass = []
    for r in ["C3", "C3", "F3", "G3", "F3", "G3", "C3", "C3"]:
        gbass += [r, "-", r, r]
    write_wav("music_grad", mix(sequence(glead, gt, "square", 0.22, 0.5), sequence(gbass, gt, "tri", 0.35),
                                drums("k-h-k-s-", gt, 4)))


def main():
    os.makedirs(SPR, exist_ok=True)
    copy_backgrounds()
    gen_characters()
    gen_enemies()
    gen_tcc()
    gen_cats()
    gen_items()
    gen_soft()
    gen_menu_art()
    gen_tiles()
    gen_props()
    gen_projectiles()
    gen_vehicle()
    gen_ui()
    gen_audio()
    print("Assets gerados em", RES)


if __name__ == "__main__":
    main()
