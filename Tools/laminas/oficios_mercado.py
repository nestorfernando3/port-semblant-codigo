#!/usr/bin/env python3
"""Genera las texturas pintadas a mano y el reverso de imprenta del Encargo 63:
- Reverso del tablero (papel tensado con grano y marca de imprenta sin texto traducible):
  Assets/PortSemblant/Texturas/Mercado/M1_Oficio_reverso_tablero.png
- Letreros hechos a mano revelados debajo del afiche al distinguir cada puesto y el umbral,
  en los tres idiomas (fr en Texturas/Mercado/, es y en en Resources/Laminas/{es,en}/)
  para que LaminasDeCiudad los traduzca automáticamente:
  M1_Oficio_letrero_{seco,pesca,vivo,frito,hielo,umbral}.png

Formato de máscara para PortSemblant/Grisalla (_TRAZOTEXTO_ON):
- Canal R: trazo principal de tinta (contorno y letra hecha a mano)
- Canal G: acento pictórico / aguada del dibujo y marco pintado
- Canal B: soporte neutro
"""

from __future__ import annotations

import math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

RAIZ = Path(__file__).resolve().parents[2]
FUENTE = RAIZ / "Assets" / "PortSemblant" / "Resources" / "Fuentes" / "Lato-Regular.ttf"
DIR_FR = RAIZ / "Assets" / "PortSemblant" / "Texturas" / "Mercado"
DIR_ES = RAIZ / "Assets" / "PortSemblant" / "Resources" / "Laminas" / "es"
DIR_EN = RAIZ / "Assets" / "PortSemblant" / "Resources" / "Laminas" / "en"

LETREROS_MANUALES = {
    "seco":   {"fr": "POISSON AU SOLEIL", "es": "PESCADO AL SOL", "en": "SUN-DRIED FISH"},
    "pesca":  {"fr": "PÊCHE DU JOUR",     "es": "RECIÉN PESCADO", "en": "FRESH CATCH"},
    "vivo":   {"fr": "POISSON VIVANT",    "es": "PESCADO VIVO",   "en": "LIVE FISH"},
    "frito":  {"fr": "POISSON FRIT",      "es": "PESCADO FRITO",  "en": "FRIED FISH"},
    "hielo":  {"fr": "GLACE SEULE",       "es": "SOLO HIELO",     "en": "ICE ONLY"},
    "umbral": {"fr": "DE LA MER",         "es": "DEL MAR",        "en": "FROM THE SEA"},
}


def cargar_fuente(tam: int) -> ImageFont.FreeTypeFont:
    return ImageFont.truetype(str(FUENTE), tam)


def temblor_pincel(arr: np.ndarray, semilla: int, fuerza: float = 2.4, grano: float = 0.16) -> np.ndarray:
    h, w = arr.shape
    rng = np.random.default_rng(semilla)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    dx = np.sin(yy * 0.042 + semilla) * fuerza + np.cos(xx * 0.029 - yy * 0.021 + semilla * 1.5) * (fuerza * 0.52)
    dy = np.cos(xx * 0.039 + semilla * 0.7) * fuerza + np.sin(yy * 0.031 + xx * 0.018) * (fuerza * 0.52)
    ix = np.clip(np.round(xx + dx).astype(np.int32), 0, w - 1)
    iy = np.clip(np.round(yy + dy).astype(np.int32), 0, h - 1)
    mov = arr[iy, ix]

    ruido = rng.normal(0.0, 1.0, (max(4, h // 4), max(4, w // 4))).astype(np.float32)
    im_r = Image.fromarray(np.clip((ruido * 0.25 + 0.5) * 255, 0, 255).astype(np.uint8)).resize((w, h), Image.Resampling.BILINEAR)
    g = np.asarray(im_r, dtype=np.float32) / 255.0
    mod = 1.0 - grano + g * (grano * 1.32)
    return np.clip(mov * mod, 0.0, 1.0)


def escribir_texto_manual(
    w: int,
    h: int,
    texto: str,
    x_centro: int,
    y_centro: int,
    tam_max: int,
    ancho_max: int,
    grosor: int = 5,
    semilla: int = 1,
) -> Image.Image:
    img = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(img)

    def medir(tp: int):
        f_p = cargar_fuente(tp)
        esp = max(3, tp // 24)
        anchos = []
        for ch in texto:
            bb = d.textbbox((0, 0), ch, font=f_p, stroke_width=grosor)
            adv = max(int(d.textlength(ch, font=f_p)), bb[2] - bb[0])
            anchos.append(adv)
        tot = sum(anchos) + esp * max(0, len(texto) - 1)
        return f_p, esp, anchos, tot

    tam = tam_max
    f, esp, anchos, total = medir(tam)
    while tam > 26 and total > ancho_max:
        tam -= 4
        f, esp, anchos, total = medir(tam)

    bb_full = d.textbbox((0, 0), texto, font=f, stroke_width=grosor)
    alto_txt = bb_full[3] - bb_full[1]
    x = x_centro - total // 2
    y_base = y_centro - alto_txt // 2 - bb_full[1]
    for i, ch in enumerate(texto):
        if ch != " ":
            dy = int(math.sin(i * 1.7 + semilla) * max(3, tam * 0.032))
            d.text((x, y_base + dy), ch, fill=255, font=f, stroke_width=grosor, stroke_fill=255)
        x += anchos[i] + esp
    return img


def dibujar_emblema_oficio(dr: ImageDraw.ImageDraw, dg: ImageDraw.ImageDraw, clave: str, cx: int, cy: int, r: int) -> None:
    """Emblema pintado a mano en el flanco izquierdo del letrero revelado (sin flechas)."""
    lw = max(8, r // 14)
    if clave == "seco":
        # Sol radiante + cuerda con dos peces abiertos al sol
        sx, sy, sr = cx - int(r * 0.50), cy - int(r * 0.42), int(r * 0.25)
        dg.ellipse((sx - sr, sy - sr, sx + sr, sy + sr), fill=225)
        dr.ellipse((sx - sr, sy - sr, sx + sr, sy + sr), outline=255, width=lw)
        for k in range(8):
            a = k * math.pi / 4.0
            dr.line(
                (sx + math.cos(a) * (sr + 10), sy + math.sin(a) * (sr + 10),
                 sx + math.cos(a) * (sr + 28), sy + math.sin(a) * (sr + 28)),
                fill=240, width=max(5, lw - 3),
            )
        dr.line((cx - int(r * 0.12), cy - int(r * 0.52), cx + int(r * 0.85), cy - int(r * 0.40)), fill=255, width=lw)
        for px in (cx + int(r * 0.15), cx + int(r * 0.56)):
            dr.line((px, cy - int(r * 0.46), px, cy - int(r * 0.28)), fill=255, width=max(5, lw - 3))
            dg.ellipse((px - 26, cy - int(r * 0.28), px + 26, cy + int(r * 0.24)), fill=215)
            dr.ellipse((px - 26, cy - int(r * 0.28), px + 26, cy + int(r * 0.24)), outline=255, width=lw)
            dr.polygon([(px, cy + int(r * 0.22)), (px - 24, cy + int(r * 0.48)), (px + 24, cy + int(r * 0.48))], outline=255, width=lw)
    elif clave == "pesca":
        # Pez saltando en arco sobre olas
        dg.ellipse((cx - int(r * 0.55), cy - int(r * 0.44), cx + int(r * 0.26), cy + int(r * 0.04)), fill=215)
        dr.ellipse((cx - int(r * 0.55), cy - int(r * 0.44), cx + int(r * 0.26), cy + int(r * 0.04)), outline=255, width=lw)
        dr.polygon([(cx + int(r * 0.22), cy - int(r * 0.20)), (cx + int(r * 0.66), cy - int(r * 0.46)), (cx + int(r * 0.60), cy + int(r * 0.08))], outline=255, width=lw)
        dr.ellipse((cx - int(r * 0.36), cy - int(r * 0.28), cx - int(r * 0.22), cy - int(r * 0.14)), fill=255)
        for ox in (-int(r * 0.55), 0, int(r * 0.55)):
            dg.arc((cx + ox - 45, cy + int(r * 0.18), cx + ox + 45, cy + int(r * 0.64)), 180, 360, fill=240, width=lw + 2)
    elif clave == "vivo":
        # Tina/balde + pez vivo saltando y gotas de salpicadura
        dg.polygon([(cx - int(r * 0.52), cy + int(r * 0.08)), (cx + int(r * 0.52), cy + int(r * 0.08)),
                    (cx + int(r * 0.40), cy + int(r * 0.66)), (cx - int(r * 0.40), cy + int(r * 0.66))], fill=185)
        dr.polygon([(cx - int(r * 0.52), cy + int(r * 0.08)), (cx + int(r * 0.52), cy + int(r * 0.08)),
                    (cx + int(r * 0.40), cy + int(r * 0.66)), (cx - int(r * 0.40), cy + int(r * 0.66))], outline=255, width=lw)
        dg.ellipse((cx - int(r * 0.42), cy - int(r * 0.48), cx + int(r * 0.24), cy - int(r * 0.04)), fill=235)
        dr.ellipse((cx - int(r * 0.42), cy - int(r * 0.48), cx + int(r * 0.24), cy - int(r * 0.04)), outline=255, width=lw)
        dr.polygon([(cx + int(r * 0.20), cy - int(r * 0.26)), (cx + int(r * 0.54), cy - int(r * 0.48)), (cx + int(r * 0.50), cy - int(r * 0.02))], outline=255, width=lw)
        for gx, gy in ((cx - int(r * 0.62), cy - int(r * 0.16)), (cx + int(r * 0.64), cy - int(r * 0.14)), (cx - int(r * 0.48), cy - int(r * 0.54))):
            dg.ellipse((gx - 11, gy - 11, gx + 11, gy + 11), fill=255)
    elif clave == "frito":
        # Sartén grande con mango largo y volutas de humo subiendo
        dg.ellipse((cx - int(r * 0.68), cy + int(r * 0.04), cx + int(r * 0.26), cy + int(r * 0.56)), fill=215)
        dr.ellipse((cx - int(r * 0.68), cy + int(r * 0.04), cx + int(r * 0.26), cy + int(r * 0.56)), outline=255, width=lw)
        dr.line((cx + int(r * 0.24), cy + int(r * 0.28), cx + int(r * 0.84), cy + int(r * 0.12)), fill=255, width=lw + 6)
        for hx in (cx - int(r * 0.44), cx - int(r * 0.16), cx + int(r * 0.08)):
            pts = [
                (hx, cy - int(r * 0.04)),
                (hx - 14, cy - int(r * 0.24)),
                (hx + 14, cy - int(r * 0.44)),
                (hx - 10, cy - int(r * 0.64)),
            ]
            dr.line(pts, fill=245, width=max(6, lw - 2))
    elif clave == "hielo":
        # Tres bloques escarpados de hielo con destellos y gotas descendiendo
        bloques = [
            (cx - int(r * 0.62), cy - int(r * 0.04), cx - int(r * 0.04), cy + int(r * 0.54)),
            (cx + int(r * 0.04), cy - int(r * 0.04), cx + int(r * 0.62), cy + int(r * 0.54)),
            (cx - int(r * 0.30), cy - int(r * 0.58), cx + int(r * 0.30), cy - int(r * 0.02)),
        ]
        for x0, y0, x1, y1 in bloques:
            dg.rectangle((x0, y0, x1, y1), fill=205)
            dr.rectangle((x0, y0, x1, y1), outline=255, width=lw)
            dr.line((x0 + 16, y0 + 16, x0 + 44, y0 + 44), fill=255, width=max(5, lw - 3))
        for gx in (cx - int(r * 0.36), cx, cx + int(r * 0.36)):
            dg.ellipse((gx - 8, cy + int(r * 0.64), gx + 8, cy + int(r * 0.78)), fill=245)
    elif clave == "umbral":
        # Gaviota sobre olas encima de cesta
        dg.arc((cx - int(r * 0.58), cy - int(r * 0.42), cx, cy + int(r * 0.08)), 200, 350, fill=255, width=lw)
        dr.arc((cx - int(r * 0.58), cy - int(r * 0.42), cx, cy + int(r * 0.08)), 200, 350, fill=255, width=lw)
        dr.arc((cx, cy - int(r * 0.42), cx + int(r * 0.58), cy + int(r * 0.08)), 190, 340, fill=255, width=lw)
        for ox in (-int(r * 0.46), int(r * 0.02), int(r * 0.46)):
            dg.arc((cx + ox - 36, cy + int(r * 0.14), cx + ox + 36, cy + int(r * 0.56)), 180, 360, fill=235, width=lw)


def generar_letrero_manual(clave: str, texto: str, destino: Path, semilla: int) -> None:
    es_umbral = clave == "umbral"
    w, h = (1024, 420) if es_umbral else (1536, 480)
    r_img = Image.new("L", (w, h), 0)
    g_img = Image.new("L", (w, h), 0)
    dr = ImageDraw.Draw(r_img)
    dg = ImageDraw.Draw(g_img)

    # Doble borde hecho a pincel sobre tabla de madera clara/papel.
    m = 22
    dg.rectangle((m, m, w - m, h - m), outline=215, width=16)
    dr.rectangle((m + 18, m + 18, w - m - 18, h - m - 18), outline=240, width=7)

    # Emblema a la izquierda y título a mano en el cuerpo principal.
    emb_cx = int(w * (0.21 if es_umbral else 0.17))
    emb_r = int(h * 0.36)
    dibujar_emblema_oficio(dr, dg, clave, emb_cx, h // 2, emb_r)

    # Separador pintado entre emblema y nombre.
    sep_x = int(w * (0.37 if es_umbral else 0.30))
    dg.line((sep_x, 66, sep_x, h - 66), fill=195, width=8)

    txt_cx = int((sep_x + w - 50) * 0.5)
    txt_ancho = (w - 60) - sep_x - 36
    txt_img = escribir_texto_manual(
        w, h, texto,
        x_centro=txt_cx,
        y_centro=h // 2 + 2,
        tam_max=118 if es_umbral else 138,
        ancho_max=txt_ancho,
        grosor=5,
        semilla=semilla,
    )
    # Combina el texto en canal R (tinta).
    r_arr = np.maximum(np.asarray(r_img, dtype=np.float32), np.asarray(txt_img, dtype=np.float32)) / 255.0
    g_arr = np.asarray(g_img, dtype=np.float32) / 255.0

    # Pincelada subrayada en canal G bajo el texto.
    dg_sub = Image.new("L", (w, h), 0)
    ImageDraw.Draw(dg_sub).line((sep_x + 44, int(h * 0.76), w - 74, int(h * 0.75)), fill=215, width=10)
    g_arr = np.maximum(g_arr, np.asarray(dg_sub, dtype=np.float32) / 255.0)

    r_arr = temblor_pincel(r_arr, semilla, fuerza=2.1, grano=0.14)
    g_arr = temblor_pincel(g_arr, semilla + 29, fuerza=2.7, grano=0.20)
    b_arr = np.zeros_like(r_arr)

    rgb = np.stack([r_arr, g_arr, b_arr], axis=-1)
    destino.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.clip(rgb * 255, 0, 255).astype(np.uint8)).save(destino, optimize=True)


def generar_reverso_tablero() -> None:
    """Papel tensado por detrás del tablero con sello de imprenta (sin texto traducible)."""
    w, h = 1536, 480
    r_img = Image.new("L", (w, h), 0)
    g_img = Image.new("L", (w, h), 0)
    dr = ImageDraw.Draw(r_img)
    dg = ImageDraw.Draw(g_img)

    # Pliegues suaves del papel pegado al bastidor y tiras de encolado en las esquinas (canal G).
    dg.rectangle((18, 18, w - 18, h - 18), outline=165, width=20)
    for y in range(60, h - 40, 48):
        dg.line((44, y, w - 44, y + int(math.sin(y) * 4)), fill=52, width=4)

    # Cruces de registro de imprenta en las cuatro esquinas.
    for cx in (88, w - 88):
        for cy in (76, h - 76):
            dr.ellipse((cx - 18, cy - 18, cx + 18, cy + 18), outline=210, width=5)
            dr.line((cx - 32, cy, cx + 32, cy), fill=210, width=4)
            dr.line((cx, cy - 32, cx, cy + 32), fill=210, width=4)

    # Sello ovalado de imprenta en el centro (como sello de tinta en el reverso de un cartel).
    scx, scy = int(w * 0.50), int(h * 0.50)
    dg.ellipse((scx - 320, scy - 126, scx + 320, scy + 126), outline=190, width=10)
    dr.ellipse((scx - 306, scy - 114, scx + 306, scy + 114), outline=235, width=6)
    dr.ellipse((scx - 290, scy - 98, scx + 290, scy + 98), outline=185, width=4)

    # Círculo cerrado (marca de Le Catalogue) flanqueando el texto con aire limpio.
    dr.ellipse((scx - 252, scy - 26, scx - 200, scy + 26), outline=245, width=10)
    dr.ellipse((scx + 200, scy - 26, scx + 252, scy + 26), outline=245, width=10)

    txt1 = escribir_texto_manual(w, h, "LE CATALOGUE", scx, scy - 28, tam_max=46, ancho_max=340, grosor=2, semilla=630)
    txt2 = escribir_texto_manual(w, h, "PORT-SEMBLANT", scx, scy + 32, tam_max=34, ancho_max=320, grosor=1, semilla=631)

    r_arr = np.maximum(
        np.asarray(r_img, dtype=np.float32),
        np.maximum(np.asarray(txt1, dtype=np.float32), np.asarray(txt2, dtype=np.float32)),
    ) / 255.0
    g_arr = np.asarray(g_img, dtype=np.float32) / 255.0

    r_arr = temblor_pincel(r_arr, 632, fuerza=1.1, grano=0.26)
    g_arr = temblor_pincel(g_arr, 633, fuerza=1.4, grano=0.22)
    b_arr = np.zeros_like(r_arr)

    rgb = np.stack([r_arr, g_arr, b_arr], axis=-1)
    DIR_FR.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.clip(rgb * 255, 0, 255).astype(np.uint8)).save(DIR_FR / "M1_Oficio_reverso_tablero.png", optimize=True)


def generar_voluta_humo() -> None:
    """Voluta transparente de humo de sartén con bordes deshechos (RGBA blanca + alfa orgánica para tintar en oscuro)."""
    tam = 256
    y, x = np.mgrid[0:tam, 0:tam].astype(np.float32)
    nx = (x / (tam - 1) - 0.5) * 2.0
    ny = (y / (tam - 1) - 0.5) * 2.0

    # Varios lóbulos irregulares con mechones deshechos en el borde (sin círculo duro).
    lobulos = [
        (0.00,  0.04, 0.54, 0.52, 0.94),
        (-0.26, -0.08, 0.44, 0.38, 0.76),
        (0.28, -0.04, 0.42, 0.40, 0.72),
        (-0.12,  0.28, 0.44, 0.34, 0.68),
        (0.20,  0.26, 0.36, 0.32, 0.62),
        (0.02, -0.32, 0.36, 0.32, 0.60),
    ]
    campo = np.zeros((tam, tam), dtype=np.float32)
    for cx, cy, rx, ry, peso in lobulos:
        d2 = ((nx - cx) / rx) ** 2 + ((ny - cy) / ry) ** 2
        campo = np.maximum(campo, np.exp(-d2 * 1.55) * peso)

    # Ruido pictórico multi-escala para deshacer los bordes como aguada de tinta/humo.
    rng = np.random.default_rng(6301)
    r1 = np.asarray(
        Image.fromarray((rng.random((14, 14)) * 255).astype(np.uint8)).resize((tam, tam), Image.Resampling.BICUBIC),
        dtype=np.float32,
    ) / 255.0
    r2 = np.asarray(
        Image.fromarray((rng.random((40, 40)) * 255).astype(np.uint8)).resize((tam, tam), Image.Resampling.BICUBIC),
        dtype=np.float32,
    ) / 255.0
    borde_suave = np.clip(1.0 - (nx * nx + ny * ny) ** 1.05, 0.0, 1.0)
    ruido = 0.50 * r1 + 0.50 * r2
    alfa = np.clip((campo * (0.72 + 0.88 * ruido) - 0.10) * 1.85, 0.0, 1.0) * borde_suave
    alfa = np.asarray(Image.fromarray((alfa * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(4.2)), dtype=np.float32) / 255.0

    # RGB claro casi uniforme con leve textura de aguada; el material URP/Unlit aplica el tinte oscuro transparente.
    lum = np.clip(0.86 + 0.14 * r2, 0.0, 1.0)
    rgba = np.stack([lum, lum, lum, alfa], axis=-1)
    DIR_FR.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.clip(rgba * 255, 0, 255).astype(np.uint8)).save(
        DIR_FR / "M1_Oficio_humo_voluta.png", optimize=True
    )


def generar_velo_vapor() -> None:
    """Nube redonda y muy difusa de niebla fría (sin franjas ni sesgo diagonal) para fundir capas en un velo continuo."""
    tam = 384
    y, x = np.mgrid[0:tam, 0:tam].astype(np.float32)
    nx = (x / (tam - 1) - 0.5) * 2.0
    ny = (y / (tam - 1) - 0.5) * 2.0

    # Meseta ancha de borde muy suave: al solaparse las capas forman un velo, no una retícula de manchas.
    def suave(d, ini, fin):
        u = np.clip((d - ini) / (fin - ini), 0.0, 1.0)
        return 1.0 - u * u * (3.0 - 2.0 * u)
    campo = suave(np.abs(nx), 0.15, 0.98) * suave(np.abs(ny), 0.05, 0.96)

    rng = np.random.default_rng(6309)
    r1 = np.asarray(
        Image.fromarray((rng.random((12, 12)) * 255).astype(np.uint8)).resize((tam, tam), Image.Resampling.BICUBIC),
        dtype=np.float32,
    ) / 255.0
    r2 = np.asarray(
        Image.fromarray((rng.random((28, 28)) * 255).astype(np.uint8)).resize((tam, tam), Image.Resampling.BICUBIC),
        dtype=np.float32,
    ) / 255.0
    # Hebras verticales tenues, como agua fría que cae.
    hebras = np.asarray(
        Image.fromarray((rng.random((3, 16)) * 255).astype(np.uint8)).resize((tam, tam), Image.Resampling.BICUBIC),
        dtype=np.float32,
    ) / 255.0
    ruido = 0.65 * r1 + 0.35 * r2
    alfa = np.clip(campo * (0.55 + 0.20 * ruido + 0.45 * hebras), 0.0, 1.0)
    alfa = np.asarray(Image.fromarray((alfa * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(12.0)), dtype=np.float32) / 255.0

    lum = np.clip(0.96 + 0.04 * r2, 0.0, 1.0)
    rgba = np.stack([lum, lum, lum, alfa], axis=-1)
    DIR_FR.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.clip(rgba * 255, 0, 255).astype(np.uint8)).save(
        DIR_FR / "M1_Oficio_vapor_velo.png", optimize=True
    )


def generar_brillo_tiza() -> None:
    """Aguada orgánica de tiza/escarcha (canal R ~ 0,58..0,74 con pincelada) para superficies casi blancas a contraluz."""
    tam = 256
    rng = np.random.default_rng(6315)
    r1 = np.asarray(
        Image.fromarray((rng.random((12, 12)) * 255).astype(np.uint8)).resize((tam, tam), Image.Resampling.BICUBIC),
        dtype=np.float32,
    ) / 255.0
    r2 = np.asarray(
        Image.fromarray((rng.random((36, 36)) * 255).astype(np.uint8)).resize((tam, tam), Image.Resampling.BICUBIC),
        dtype=np.float32,
    ) / 255.0
    r = np.clip(0.54 + 0.24 * (0.65 * r1 + 0.35 * r2), 0.42, 0.80)
    g = np.zeros_like(r)
    b = np.zeros_like(r)
    rgb = np.stack([r, g, b], axis=-1)
    DIR_FR.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.clip(rgb * 255, 0, 255).astype(np.uint8)).save(
        DIR_FR / "M1_Oficio_brillo_tiza.png", optimize=True
    )


def main() -> None:
    generar_reverso_tablero()
    print("  M1_Oficio_reverso_tablero.png")
    generar_voluta_humo()
    print("  M1_Oficio_humo_voluta.png")
    generar_velo_vapor()
    print("  M1_Oficio_vapor_velo.png")
    generar_brillo_tiza()
    print("  M1_Oficio_brillo_tiza.png")
    sem = 640
    for clave, idiomas in LETREROS_MANUALES.items():
        nombre = f"M1_Oficio_letrero_{clave}.png"
        generar_letrero_manual(clave, idiomas["fr"], DIR_FR / nombre, sem)
        generar_letrero_manual(clave, idiomas["es"], DIR_ES / nombre, sem + 1)
        generar_letrero_manual(clave, idiomas["en"], DIR_EN / nombre, sem + 2)
        print(f"  {nombre} (fr/es/en)")
        sem += 10


if __name__ == "__main__":
    main()
