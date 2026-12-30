#!/usr/bin/env python3
"""Genera las texturas pintadas a mano del Mercado de Hierro:
- 5 pizarras de tiza (fr en Texturas/Mercado/, es y en en Resources/Laminas/{es,en}/)
- 6 bandas de palabra pintada para los letreros rehechos (legibles a 14 m)
- 6 obras de arte únicas de los recovecos (en Texturas/Mercado/, sin texto traducible)

Formato de máscara para PortSemblant/Grisalla (_TRAZOTEXTO_ON):
- Canal R: trazo principal (tiza blanca en pizarras, tinta oscura en letreros rehechos y obras)
- Canal G: acento pictórico (dibujo de tiza secundario, cenefa o aguada de acento)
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

PIZARRAS = {
    "seco": {"es": "AL SOL", "en": "SUN-DRIED", "fr": "AU SOLEIL"},
    "vivo": {"es": "VIVO", "en": "ALIVE", "fr": "VIVANT"},
    "frito": {"es": "FRITO", "en": "FRIED", "fr": "FRIT"},
    "hielo": {"es": "HIELO", "en": "ICE", "fr": "GLACE"},
    "toldos": {"es": "SOMBRA", "en": "SHADE", "fr": "OMBRE"},
}

REHECHOS = {
    "seco": {"es": "PESCADO SECO", "en": "DRIED FISH", "fr": "POISSON SÉCHÉ"},
    "pesca": {"es": "RECIÉN PESCADO", "en": "FRESH CATCH", "fr": "PÊCHE DU JOUR"},
    "vivo": {"es": "PESCADO VIVO", "en": "LIVE FISH", "fr": "POISSON VIVANT"},
    "frito": {"es": "PESCADO FRITO", "en": "FRIED FISH", "fr": "POISSON FRIT"},
    "hielo": {"es": "HIELO", "en": "ICE", "fr": "GLACE"},
    "toldos": {"es": "SOMBRA", "en": "SHADE", "fr": "OMBRE"},
}


def cargar_fuente(tam: int) -> ImageFont.FreeTypeFont:
    return ImageFont.truetype(str(FUENTE), tam)


def temblor_pincel(arr: np.ndarray, semilla: int, fuerza: float = 2.6, grano_tiza: float = 0.20) -> np.ndarray:
    """Añade irregularidad de pulso y grano de tiza o pincel a una máscara en [0, 1]."""
    h, w = arr.shape
    rng = np.random.default_rng(semilla)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    dx = np.sin(yy * 0.045 + semilla) * fuerza + np.cos(xx * 0.031 - yy * 0.022 + semilla * 1.7) * (fuerza * 0.55)
    dy = np.cos(xx * 0.042 + semilla * 0.6) * fuerza + np.sin(yy * 0.033 + xx * 0.019) * (fuerza * 0.55)
    ix = np.clip(np.round(xx + dx).astype(np.int32), 0, w - 1)
    iy = np.clip(np.round(yy + dy).astype(np.int32), 0, h - 1)
    movido = arr[iy, ix]

    # Textura sutil de grano seco (tiza o cerda)
    ruido_bajo = rng.normal(0.0, 1.0, (max(4, h // 4), max(4, w // 4))).astype(np.float32)
    im_r = Image.fromarray(np.clip((ruido_bajo * 0.25 + 0.5) * 255, 0, 255).astype(np.uint8)).resize((w, h), Image.Resampling.BILINEAR)
    grano = np.asarray(im_r, dtype=np.float32) / 255.0
    modulacion = 1.0 - grano_tiza + grano * (grano_tiza * 1.35)
    return np.clip(movido * modulacion, 0.0, 1.0)


def escribir_texto_a_mano(
    w: int,
    h: int,
    texto: str,
    y_centro: int,
    tam_max: int,
    ancho_max: int,
    grosor_extra: int = 3,
    semilla: int = 1,
) -> Image.Image:
    """Dibuja letras audaces ligeramente ladeadas a mano con grosor legible desde lejos."""
    img = Image.new("L", (w, h), 0)
    d_tmp = ImageDraw.Draw(img)

    def medir_espaciado(tam_p: int):
        f_p = cargar_fuente(tam_p)
        esp = max(2, tam_p // 28)
        anch = []
        for ch in texto:
            bb = d_tmp.textbbox((0, 0), ch, font=f_p, stroke_width=grosor_extra)
            adv = max(int(d_tmp.textlength(ch, font=f_p)), bb[2] - bb[0])
            anch.append(adv)
        tot = sum(anch) + esp * max(0, len(texto) - 1)
        return f_p, esp, anch, tot

    tam = tam_max
    f, espacio, anchos, total_w = medir_espaciado(tam)
    while tam > 24 and total_w > ancho_max:
        tam -= 4
        f, espacio, anchos, total_w = medir_espaciado(tam)

    bb_full = d_tmp.textbbox((0, 0), texto, font=f, stroke_width=grosor_extra)
    alto_txt = bb_full[3] - bb_full[1]

    x = (w - total_w) // 2
    y_base = y_centro - alto_txt // 2 - bb_full[1]
    for i, ch in enumerate(texto):
        if ch != " ":
            dy = int(math.sin(i * 1.8 + semilla) * max(2, tam * 0.025))
            d_tmp.text(
                (x, y_base + dy),
                ch,
                fill=255,
                font=f,
                stroke_width=grosor_extra,
                stroke_fill=255,
            )
        x += anchos[i] + espacio
    return img


def dibujar_icono_pizarra(draw: ImageDraw.ImageDraw, tipo: str, w: int, h: int) -> None:
    """Dibujo de tiza claro en la mitad superior de la pizarra."""
    cx, cy = w // 2, int(h * 0.36)
    lw = 12
    if tipo == "seco":
        # Sol con rayos + dos pescados tendidos en cuerda
        sx, sy, sr = int(w * 0.24), int(h * 0.27), 44
        draw.ellipse((sx - sr, sy - sr, sx + sr, sy + sr), outline=255, width=lw)
        for k in range(8):
            ang = k * math.pi / 4.0
            draw.line(
                (sx + math.cos(ang) * (sr + 14), sy + math.sin(ang) * (sr + 14),
                 sx + math.cos(ang) * (sr + 42), sy + math.sin(ang) * (sr + 42)),
                fill=255, width=9,
            )
        draw.line((int(w * 0.40), int(h * 0.20), int(w * 0.84), int(h * 0.24)), fill=255, width=8)
        for px in (int(w * 0.52), int(w * 0.70)):
            draw.line((px, int(h * 0.22), px, int(h * 0.29)), fill=255, width=6)
            draw.ellipse((px - 26, int(h * 0.29), px + 26, int(h * 0.48)), outline=255, width=lw)
            draw.polygon([(px, int(h * 0.47)), (px - 24, int(h * 0.56)), (px + 24, int(h * 0.56))], outline=255, width=8)
    elif tipo == "vivo":
        # Pez saltando sobre olas con gotas
        draw.arc((cx - 190, cy - 85, cx + 190, cy + 125), 200, 340, fill=255, width=lw)
        draw.ellipse((cx - 105, cy - 95, cx + 85, cy - 5), outline=255, width=lw)
        draw.polygon([(cx + 75, cy - 50), (cx + 155, cy - 95), (cx + 145, cy + 2)], outline=255, width=10)
        draw.ellipse((cx - 72, cy - 64, cx - 52, cy - 44), fill=255)
        for gx, gy in ((cx - 140, cy - 105), (cx - 168, cy - 68), (cx + 175, cy - 85)):
            draw.ellipse((gx - 10, gy - 10, gx + 10, gy + 10), fill=255)
        for ox in range(-220, 221, 110):
            draw.arc((cx + ox - 55, cy + 45, cx + ox + 55, cy + 105), 180, 360, fill=255, width=10)
    elif tipo == "frito":
        # Sartén con mango, pez dentro y tres rizos de humo
        draw.ellipse((cx - 170, cy + 10, cx + 55, cy + 115), outline=255, width=lw)
        draw.line((cx + 50, cy + 58, cx + 235, cy + 28), fill=255, width=18)
        draw.ellipse((cx - 120, cy + 35, cx + 5, cy + 88), outline=255, width=9)
        for hx in (cx - 105, cx - 45, cx + 12):
            pts = [
                (hx, cy - 8),
                (hx - 18, cy - 46),
                (hx + 16, cy - 84),
                (hx - 12, cy - 122),
            ]
            draw.line(pts, fill=255, width=9)
    elif tipo == "hielo":
        # Tres bloques de hielo apilados con brillos diagonales
        cajas = [
            (cx - 145, cy - 10, cx - 10, cy + 105),
            (cx + 10, cy - 10, cx + 145, cy + 105),
            (cx - 68, cy - 115, cx + 68, cy - 12),
        ]
        for x0, y0, x1, y1 in cajas:
            draw.rectangle((x0, y0, x1, y1), outline=255, width=lw)
            draw.line((x0 + 22, y0 + 20, x0 + 58, y0 + 56), fill=255, width=7)
            draw.line((x0 + 48, y0 + 20, x0 + 74, y0 + 46), fill=255, width=6)
    elif tipo == "toldos":
        # Toldo a rayas con rayos de sombra debajo
        pts = [(cx - 210, cy - 75), (cx + 210, cy - 75), (cx + 250, cy + 35), (cx - 250, cy + 35)]
        draw.polygon(pts, outline=255, width=lw)
        for i in range(1, 5):
            t = i / 5.0
            x_top = int(cx - 210 + 420 * t)
            x_bot = int(cx - 250 + 500 * t)
            draw.line((x_top, cy - 75, x_bot, cy + 35), fill=255, width=9)
        for sx in range(-180, 181, 60):
            draw.line((cx + sx, cy + 58, cx + sx - 28, cy + 112), fill=255, width=8)


def generar_pizarra(clave: str, texto: str, destino: Path, semilla: int) -> None:
    w, h = 1024, 640
    # Marco de tiza + texto en canal R; dibujo de tiza en canal G (ambos claros sobre pizarra oscura)
    r_img = escribir_texto_a_mano(w, h, texto, y_centro=int(h * 0.77), tam_max=136, ancho_max=w - 120, grosor_extra=4, semilla=semilla)
    dr = ImageDraw.Draw(r_img)
    dr.rectangle((30, 26, w - 30, h - 26), outline=220, width=9)
    dr.line((90, int(h * 0.60), w - 90, int(h * 0.60)), fill=200, width=6)

    g_img = Image.new("L", (w, h), 0)
    dg = ImageDraw.Draw(g_img)
    dibujar_icono_pizarra(dg, clave, w, h)

    r_arr = temblor_pincel(np.asarray(r_img, dtype=np.float32) / 255.0, semilla, fuerza=2.2, grano_tiza=0.22)
    g_arr = temblor_pincel(np.asarray(g_img, dtype=np.float32) / 255.0, semilla + 31, fuerza=2.5, grano_tiza=0.25)
    b_arr = np.zeros_like(r_arr)

    rgb = np.stack([r_arr, g_arr, b_arr], axis=-1)
    destino.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.clip(rgb * 255, 0, 255).astype(np.uint8)).save(destino, optimize=True)


def generar_rehecho(clave: str, texto: str, destino: Path, semilla: int) -> None:
    """Banda de palabra pintada a pincel para letrero rehecho (1024x320, legible a 14 m)."""
    w, h = 1024, 320
    r_img = escribir_texto_a_mano(w, h, texto, y_centro=h // 2 + 4, tam_max=148, ancho_max=w - 92, grosor_extra=6, semilla=semilla)
    g_img = Image.new("L", (w, h), 0)
    dg = ImageDraw.Draw(g_img)
    # Borde superior e inferior de pincelada acuarela
    dg.line((42, 24, w - 42, 24), fill=230, width=10)
    dg.line((42, h - 24, w - 42, h - 24), fill=230, width=10)

    r_arr = temblor_pincel(np.asarray(r_img, dtype=np.float32) / 255.0, semilla + 11, fuerza=2.0, grano_tiza=0.12)
    g_arr = temblor_pincel(np.asarray(g_img, dtype=np.float32) / 255.0, semilla + 47, fuerza=2.8, grano_tiza=0.18)
    b_arr = np.zeros_like(r_arr)

    rgb = np.stack([r_arr, g_arr, b_arr], axis=-1)
    destino.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.clip(rgb * 255, 0, 255).astype(np.uint8)).save(destino, optimize=True)


def guardar_arte(nombre: str, r_img: Image.Image, g_img: Image.Image, semilla: int) -> None:
    r_arr = temblor_pincel(np.asarray(r_img, dtype=np.float32) / 255.0, semilla, fuerza=2.4, grano_tiza=0.16)
    g_arr = temblor_pincel(np.asarray(g_img, dtype=np.float32) / 255.0, semilla + 19, fuerza=3.0, grano_tiza=0.22)
    b_arr = np.zeros_like(r_arr)
    rgb = np.stack([r_arr, g_arr, b_arr], axis=-1)
    DIR_FR.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.clip(rgb * 255, 0, 255).astype(np.uint8)).save(DIR_FR / f"{nombre}.png", optimize=True)


def generar_artes_recovecos() -> None:
    # 1. Pez a medio pintar (caballete de charla.pez_pintado): izquierda acabada con aguada, derecha solo boceto
    w, h = 768, 512
    r = Image.new("L", (w, h), 0)
    g = Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    # Mitad izquierda pintada con aguada y escamas
    dg.pieslice((120, 120, 560, 390), 90, 270, fill=215)
    for sx in range(180, 355, 38):
        for sy in range(185, 330, 38):
            dg.arc((sx - 18, sy - 18, sx + 18, sy + 18), 290, 70, fill=255, width=7)
    # Contorno completo del pez (izquierda firme, derecha punteada a carboncillo)
    dr.arc((120, 120, 560, 390), 90, 270, fill=255, width=12)
    for ang in range(-85, 85, 16):
        dr.arc((120, 120, 560, 390), ang, ang + 8, fill=190, width=7)
    dr.polygon([(535, 255), (675, 165), (655, 345)], outline=190, width=7)
    dr.ellipse((190, 210, 224, 244), fill=255)
    dr.line((250, 270, 340, 270), fill=240, width=8)
    guardar_arte("M1_Arte_pez_pintado", r, g, 101)

    # 2. Plano enorme del mercado (charla.plano): nave, arcos, 4 puestos, callejón oeste, orilla este, muelle
    w, h = 1024, 768
    r = Image.new("L", (w, h), 0)
    g = Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dr.rectangle((36, 36, w - 36, h - 36), outline=245, width=10)
    dr.rectangle((56, 56, w - 56, h - 56), outline=180, width=4)
    # Nave central y arcos
    dr.rectangle((350, 120, 674, 620), outline=255, width=9)
    for y in range(160, 610, 72):
        dr.line((350, y, 674, y), fill=165, width=4)
    # Cuatro puestos destacados en acento
    for px0, py0, px1, py1 in (
        (368, 225, 452, 330), (572, 225, 656, 330),
        (368, 395, 452, 500), (572, 395, 656, 500),
    ):
        dg.rectangle((px0, py0, px1, py1), fill=210)
        dr.rectangle((px0, py0, px1, py1), outline=255, width=7)
    # Callejón oeste (casas y recovecos)
    for cy in range(135, 600, 95):
        dr.rectangle((100, cy, 290, cy + 72), outline=220, width=7)
        dr.line((290, cy + 36, 350, cy + 36), fill=185, width=5)
    # Orilla este (agua rayada y muelle corto)
    for wy in range(135, 620, 26):
        dg.line((735, wy, 935, wy), fill=175, width=5)
    dr.rectangle((690, 355, 860, 425), outline=245, width=8)
    # Embarcadero al sur y rosa de los vientos pequeña
    dr.rectangle((476, 620, 548, 720), outline=245, width=8)
    cx, cy = 855, 650
    dr.ellipse((cx - 46, cy - 46, cx + 46, cy + 46), outline=235, width=6)
    dr.line((cx, cy - 60, cx, cy + 60), fill=255, width=6)
    dr.line((cx - 56, cy, cx + 56, cy), fill=255, width=6)
    guardar_arte("M1_Arte_plano_mercado", r, g, 102)

    # 3. Retrato de la abuela con su mano expresiva en primer plano (charla.retrato)
    w, h = 512, 640
    r = Image.new("L", (w, h), 0)
    g = Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dr.rectangle((26, 26, w - 26, h - 26), outline=240, width=10)
    # Silueta suave de hombros y moño en acento gris
    dg.ellipse((175, 92, 335, 255), fill=170)
    dg.ellipse((212, 66, 298, 132), fill=210)
    dg.pieslice((90, 275, 422, 625), 180, 360, fill=195)
    # Rasgos sutiles y la MANO muy marcada, ladeada sin saber dónde posarse
    dr.ellipse((188, 108, 322, 262), outline=220, width=7)
    dr.arc((195, 258, 315, 345), 10, 170, fill=210, width=6)
    # Mano protagonista en la zona media-baja derecha
    hx, hy = 295, 415
    dr.rounded_rectangle((hx - 54, hy - 34, hx + 46, hy + 56), radius=24, fill=40, outline=255, width=10)
    dedos = [(-44, -92), (-16, -110), (14, -104), (40, -78), (-78, -28)]
    for dx, dy in dedos:
        dr.line((hx + dx * 0.55, hy - 14, hx + dx, hy + dy), fill=255, width=16)
        dr.ellipse((hx + dx - 8, hy + dy - 8, hx + dx + 8, hy + dy + 8), fill=255)
    guardar_arte("M1_Arte_retrato_abuela", r, g, 103)

    # 4. Cuadro «muy fino» (charla.gusto): casi vacío con una sola raya austera y un punto
    w, h = 512, 640
    r = Image.new("L", (w, h), 0)
    g = Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dr.line((315, 165, 360, 440), fill=240, width=9)
    dg.ellipse((150, 455, 204, 505), fill=165)
    guardar_arte("M1_Arte_cuadro_fino", r, g, 104)

    # 5. Calendario con paisaje (charla.gusto): sol, velero, mar y cuadrícula de días sin texto
    w, h = 512, 640
    r = Image.new("L", (w, h), 0)
    g = Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    # Imagen superior: paisaje costero alegre
    dr.rectangle((36, 36, w - 36, 360), outline=245, width=8)
    dg.ellipse((325, 76, 425, 176), fill=245)  # sol
    dg.polygon([(55, 275), (165, 145), (275, 275)], fill=185)  # monte
    dr.line((40, 275, w - 40, 275), fill=245, width=7)
    # Velero
    dr.polygon([(220, 265), (278, 150), (318, 265)], fill=235)
    dr.polygon([(205, 272), (332, 272), (310, 304), (225, 304)], fill=255)
    for wy in (318, 340):
        dg.line((55, wy, w - 55, wy), fill=200, width=6)
    # Cuadrícula de calendario abajo (7 x 5 casillas)
    gx0, gy0, gx1, gy1 = 48, 396, w - 48, h - 38
    dr.rectangle((gx0, gy0, gx1, gy1), outline=235, width=6)
    for c in range(1, 7):
        x = gx0 + (gx1 - gx0) * c // 7
        dr.line((x, gy0, x, gy1), fill=200, width=4)
    for f in range(1, 5):
        y = gy0 + (gy1 - gy0) * f // 5
        dr.line((gx0, y, gx1, y), fill=200, width=4)
    # Un día rodeado con un círculo de acento
    dg.ellipse((gx0 + 180, gy0 + 82, gx0 + 236, gy0 + 132), outline=255, width=8)
    guardar_arte("M1_Arte_calendario_paisaje", r, g, 105)

    # 6. Carta abierta sin firma (charla.firma): líneas manuscritas y espacio vacío abajo
    w, h = 512, 640
    r = Image.new("L", (w, h), 0)
    g = Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dr.rectangle((28, 28, w - 28, h - 28), outline=185, width=5)
    # Doblez horizontal en medio de la carta
    dg.line((32, h // 2, w - 32, h // 2), fill=140, width=8)
    # Renglones manuscritos ondulados en los dos tercios superiores
    for row in range(8):
        y = 95 + row * 44
        x_end = w - 75 if row not in (3, 7) else w - 180
        pts = [(70 + i * 18, y + int(math.sin(i * 1.1 + row * 2.1) * 6)) for i in range((x_end - 70) // 18)]
        if len(pts) > 1:
            dr.line(pts, fill=240, width=7)
    # Línea punteada vacía al pie donde faltaría la firma
    for sx in range(250, w - 75, 28):
        dg.line((sx, h - 98, sx + 14, h - 98), fill=220, width=6)
    guardar_arte("M1_Arte_carta_sin_firma", r, g, 106)

    generar_artes_recovecos_vida()


def generar_artes_recovecos_vida() -> None:
    """Obras adicionales de los recovecos (encargo 47): bocetos de peces, tablas de nombres,
    croquis de plano, retratos variados, cuadros caros/baratos, siluetas de manos, cartel rasgado y girasol."""

    # --- W1: 4 bocetos progresivos de pez (de esquema mínimo a estudio acabado) ---
    for nivel in range(1, 5):
        w, h = 512, 384
        r = Image.new("L", (w, h), 0)
        g = Image.new("L", (w, h), 0)
        dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
        dr.rectangle((18, 18, w - 18, h - 18), outline=150, width=4)
        if nivel == 1:
            # Solo un óvalo tembloroso y triángulo de cola
            dr.ellipse((90, 115, 340, 265), outline=215, width=7)
            dr.line((340, 190, 435, 130, 435, 250, 340, 190), fill=215, width=7)
        elif nivel == 2:
            # Contorno con ojo, aleta dorsal y línea de agalla
            dr.ellipse((85, 105, 355, 275), outline=235, width=9)
            dr.polygon([(350, 190), (445, 115), (430, 265)], outline=235, width=8)
            dr.polygon([(195, 106), (255, 58), (290, 110)], outline=210, width=7)
            dr.arc((150, 128, 215, 250), 270, 90, fill=215, width=7)
            dr.ellipse((125, 165, 152, 192), outline=245, width=7)
        elif nivel == 3:
            # Aguada interior + escamas + aletas completas
            dg.ellipse((85, 105, 360, 275), fill=185)
            dg.polygon([(350, 190), (448, 112), (432, 268)], fill=160)
            dr.ellipse((85, 105, 360, 275), outline=250, width=10)
            dr.polygon([(350, 190), (448, 112), (432, 268)], outline=245, width=9)
            dr.polygon([(185, 108), (250, 52), (300, 112)], fill=120, outline=240, width=8)
            dr.polygon([(200, 270), (245, 322), (280, 268)], outline=230, width=7)
            for sx in range(190, 325, 32):
                for sy in range(145, 240, 30):
                    dr.arc((sx - 14, sy - 14, sx + 14, sy + 14), 290, 70, fill=220, width=5)
            dr.ellipse((122, 162, 154, 194), fill=255)
        else:
            # Estudio realista con volumen, sombras rayadas, boca y radios en cola
            dg.ellipse((78, 96, 368, 282), fill=230)
            dg.polygon([(356, 190), (462, 104), (446, 276)], fill=210)
            dg.polygon([(176, 100), (248, 42), (312, 108)], fill=215)
            dr.ellipse((78, 96, 368, 282), outline=255, width=12)
            dr.polygon([(356, 190), (462, 104), (446, 276)], outline=255, width=10)
            dr.polygon([(176, 100), (248, 42), (312, 108)], outline=255, width=9)
            dr.polygon([(195, 278), (246, 336), (294, 274)], outline=250, width=8)
            dr.line((80, 196, 122, 206), fill=255, width=9)
            dr.arc((154, 112, 218, 266), 275, 85, fill=255, width=9)
            for sx in range(194, 340, 28):
                for sy in range(132, 248, 26):
                    dr.arc((sx - 13, sy - 13, sx + 13, sy + 13), 285, 75, fill=235, width=5)
            for ry in (135, 162, 190, 218, 245):
                dr.line((364, 190, 444, ry), fill=230, width=5)
            dr.ellipse((116, 152, 154, 190), fill=255)
            dr.ellipse((126, 162, 140, 176), fill=40)
        guardar_arte(f"M1_Arte_boceto_pez_{nivel}", r, g, 210 + nivel * 7)

    # --- W2: 4 tablas con el MISMO pez dibujado y nombres distintos (lenguas y hablas) ---
    etiquetas_pez = ["PEZ", "POISSON", "PESCADO", "PEIXE"]
    for idx, palabra in enumerate(etiquetas_pez, start=1):
        w, h = 640, 420
        r = escribir_texto_a_mano(w, h, palabra, y_centro=int(h * 0.76), tam_max=104, ancho_max=w - 90, grosor_extra=4, semilla=240 + idx)
        dr = ImageDraw.Draw(r)
        dr.rectangle((22, 22, w - 22, h - 22), outline=220, width=8)
        dr.line((68, int(h * 0.56), w - 68, int(h * 0.56)), fill=190, width=5)
        g = Image.new("L", (w, h), 0)
        dg = ImageDraw.Draw(g)
        # Mismo dibujo de pez arriba en las 4 tablas
        dg.ellipse((175, 62, 395, 206), fill=220)
        dg.polygon([(385, 134), (470, 74), (460, 194)], fill=215)
        dr.ellipse((175, 62, 395, 206), outline=250, width=9)
        dr.polygon([(385, 134), (470, 74), (460, 194)], outline=250, width=8)
        dr.ellipse((212, 108, 236, 132), fill=255)
        guardar_arte(f"M1_Arte_tabla_palabra_{idx}", r, g, 240 + idx * 9)

    # --- W3 / tabiques: cartel rasgado y manchado de taller ---
    w, h = 512, 640
    r = Image.new("L", (w, h), 0)
    g = Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dr.rectangle((26, 26, w - 26, h - 26), outline=205, width=7)
    dg.polygon([(34, 34), (w - 34, 34), (w - 34, 210), (310, 260), (190, 215), (34, 280)], fill=175)
    for row in range(6):
        y = 320 + row * 42
        dr.line((66, y, w - 70 - (row % 3) * 45, y), fill=215, width=8)
    # Desgarro diagonal en esquina inferior derecha
    dr.polygon([(330, 490), (w - 20, 410), (w - 20, h - 20), (260, h - 20)], fill=245)
    guardar_arte("M1_Arte_cartel_rasgado", r, g, 261)

    # --- W4: 2 croquis técnicos de arquitectura (arco de hierro y muelle en alzado) ---
    w, h = 640, 480
    r, g = Image.new("L", (w, h), 0), Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dr.rectangle((24, 24, w - 24, h - 24), outline=235, width=7)
    dr.arc((110, 70, 530, 430), 180, 360, fill=250, width=10)
    dr.arc((150, 110, 490, 410), 180, 360, fill=215, width=6)
    for ang in range(195, 350, 22):
        rad = math.radians(ang)
        dr.line((320 + math.cos(rad) * 165, 250 + math.sin(rad) * 145, 320 + math.cos(rad) * 205, 250 + math.sin(rad) * 175), fill=210, width=5)
    dr.line((90, 260, 90, 420), fill=250, width=10)
    dr.line((550, 260, 550, 420), fill=250, width=10)
    dg.line((65, 420, 575, 420), fill=220, width=7)
    dg.line((320, 45, 320, 440), fill=175, width=4)
    guardar_arte("M1_Arte_croquis_arco", r, g, 271)

    r, g = Image.new("L", (w, h), 0), Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dr.rectangle((24, 24, w - 24, h - 24), outline=235, width=7)
    for gx in range(70, w - 50, 58):
        dg.line((gx, 52, gx, h - 52), fill=150, width=3)
    for gy in range(60, h - 50, 58):
        dg.line((52, gy, w - 52, gy), fill=150, width=3)
    dr.rectangle((95, 190, 545, 255), outline=255, width=9)
    for px in range(125, 530, 82):
        dr.rectangle((px - 10, 255, px + 10, 395), outline=240, width=7)
    dg.line((50, 330, 590, 330), fill=230, width=7)
    guardar_arte("M1_Arte_croquis_muelle", r, g, 272)

    # --- W5: 4 retratos distintos de la misma persona (ninguno igual al otro) ---
    # v1: perfil clásico con moño y mano en la barbilla
    w, h = 512, 640
    r, g = Image.new("L", (w, h), 0), Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dr.rectangle((24, 24, w - 24, h - 24), outline=235, width=9)
    dg.ellipse((150, 120, 330, 330), fill=205)
    dg.ellipse((100, 145, 182, 235), fill=235)  # moño atrás
    dr.arc((155, 122, 345, 332), 270, 95, fill=255, width=10)
    dr.line((320, 210, 355, 248, 326, 265), fill=255, width=9)  # perfil nariz
    dr.pieslice((90, 340, 420, 620), 180, 360, fill=190)
    dr.ellipse((240, 345, 320, 415), outline=255, width=9)  # mano en mentón
    guardar_arte("M1_Arte_retrato_v1", r, g, 281)

    # v2: mancha expresiva en aguada muy oscura con trazos rotos
    r, g = Image.new("L", (w, h), 0), Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dg.ellipse((125, 85, 388, 365), fill=235)
    dg.rectangle((105, 345, 405, 595), fill=215)
    dr.ellipse((192, 185, 232, 212), fill=255)
    dr.ellipse((282, 185, 322, 212), fill=255)
    dr.line((254, 195, 244, 262, 274, 268), fill=255, width=9)
    dr.arc((208, 276, 304, 330), 15, 165, fill=255, width=8)
    for k in range(5):
        dr.line((135 + k * 55, 420, 165 + k * 48, 560), fill=235, width=8)
    guardar_arte("M1_Arte_retrato_v2", r, g, 282)

    # v3: busto rígido en marco ovalado antiguo
    r, g = Image.new("L", (w, h), 0), Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dr.ellipse((46, 36, w - 46, h - 36), outline=245, width=12)
    dr.ellipse((64, 54, w - 64, h - 54), outline=185, width=5)
    dg.ellipse((190, 130, 322, 290), fill=165)
    dr.ellipse((190, 130, 322, 290), outline=245, width=8)
    dr.polygon([(145, 535), (205, 315), (307, 315), (367, 535)], fill=150, outline=250, width=9)
    dr.line((212, 318, 256, 378, 300, 318), fill=255, width=8)
    guardar_arte("M1_Arte_retrato_v3", r, g, 283)

    # v4: estudio de la mano sola (gesto inconfundible)
    r, g = Image.new("L", (w, h), 0), Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dr.rectangle((26, 26, w - 26, h - 26), outline=190, width=6)
    cx, cy = 265, 365
    dg.rounded_rectangle((cx - 88, cy - 62, cx + 82, cy + 92), radius=34, fill=180)
    dr.rounded_rectangle((cx - 88, cy - 62, cx + 82, cy + 92), radius=34, outline=255, width=12)
    for dx, dy in ((-74, -172), (-26, -206), (26, -196), (76, -148), (-136, -42)):
        dr.line((cx + dx * 0.45, cy - 26, cx + dx, cy + dy), fill=255, width=22)
        dr.ellipse((cx + dx - 11, cy + dy - 11, cx + dx + 11, cy + dy + 11), fill=255)
    dr.line((cx - 48, cy + 92, cx - 54, 590), fill=245, width=12)
    dr.line((cx + 48, cy + 92, cx + 54, 590), fill=245, width=12)
    guardar_arte("M1_Arte_retrato_v4", r, g, 284)

    # --- E1 (gusto): cuadros caros y cuadros baratos colgados juntos ---
    # fino_2: «obra de galería» casi vacía con un punto diminuto y un horizonte sutil
    w, h = 512, 640
    r, g = Image.new("L", (w, h), 0), Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dg.line((76, 445, w - 76, 445), fill=150, width=5)
    dr.ellipse((242, 232, 274, 264), fill=250)
    guardar_arte("M1_Arte_fino_2", r, g, 291)

    # barato_marina: marina popular con faro, sol grande, gaviotas y olas
    r, g = Image.new("L", (w, h), 0), Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dr.rectangle((28, 28, w - 28, h - 28), outline=245, width=9)
    dg.ellipse((320, 72, 436, 188), fill=250)  # sol grande
    # Faro a rayas
    dr.polygon([(115, 390), (140, 145), (190, 145), (215, 390)], fill=235, outline=255, width=8)
    dg.rectangle((132, 210, 198, 255), fill=250)
    dg.rectangle((124, 305, 206, 348), fill=250)
    dr.polygon([(130, 145), (165, 95), (200, 145)], fill=255)
    # Gaviotas en V
    for gx, gy in ((265, 165), (315, 215), (235, 225)):
        dr.arc((gx - 28, gy - 14, gx, gy + 14), 190, 350, fill=250, width=6)
        dr.arc((gx, gy - 14, gx + 28, gy + 14), 190, 350, fill=250, width=6)
    # Olas abundantes
    for wy in (410, 455, 505, 555):
        dg.line((34, wy, w - 34, wy), fill=225, width=10)
        for ox in range(55, w - 65, 78):
            dr.arc((ox, wy - 24, ox + 78, wy + 24), 180, 360, fill=245, width=7)
    guardar_arte("M1_Arte_barato_marina", r, g, 292)

    # barato_frutas: bodegón popular con frutero, peras y racimo
    r, g = Image.new("L", (w, h), 0), Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dr.rectangle((28, 28, w - 28, h - 28), outline=245, width=9)
    dg.pieslice((96, 305, 416, 545), 0, 180, fill=230)
    dr.pieslice((96, 305, 416, 545), 0, 180, outline=255, width=10)
    dr.line((96, 425, 416, 425), fill=255, width=10)
    dr.rectangle((196, 535, 316, 566), fill=245)
    for fx, fy, fr in ((175, 365, 58), (260, 330, 68), (345, 368, 56), (218, 275, 48), (312, 282, 46)):
        dg.ellipse((fx - fr, fy - fr, fx + fr, fy + fr), fill=245)
        dr.ellipse((fx - fr, fy - fr, fx + fr, fy + fr), outline=255, width=9)
    dr.line((260, 260, 272, 210), fill=255, width=8)
    guardar_arte("M1_Arte_barato_frutas", r, g, 293)

    # --- E3 (gesto): 3 siluetas de manos recortadas (adiós / ven / palma abierta) ---
    for tipo_m in range(1, 4):
        w, h = 512, 512
        r, g = Image.new("L", (w, h), 0), Image.new("L", (w, h), 0)
        dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
        cx, cy = 256, 315
        dg.rounded_rectangle((cx - 78, cy - 54, cx + 78, cy + 84), radius=34, fill=235)
        dr.rounded_rectangle((cx - 78, cy - 54, cx + 78, cy + 84), radius=34, outline=255, width=12)
        if tipo_m == 1:
            dedos = [(-68, -172), (-22, -198), (24, -192), (70, -150), (-128, -42)]
        elif tipo_m == 2:
            dedos = [(-44, -138), (-8, -162), (28, -156), (62, -124), (-118, -28)]
        else:
            dedos = [(-80, -148), (-34, -194), (16, -200), (68, -162), (124, -46)]
        for dx, dy in dedos:
            dr.line((cx + dx * 0.42, cy - 22, cx + dx, cy + dy), fill=255, width=26)
            dr.ellipse((cx + dx - 13, cy + dy - 13, cx + dx + 13, cy + dy + 13), fill=255)
        dr.rectangle((cx - 42, cy + 78, cx + 42, cy + 165), fill=240)
        guardar_arte(f"M1_Arte_mano_{tipo_m}", r, g, 300 + tipo_m * 7)

    # --- E5 (girasol): boceto botánico de girasol y trayectorias del sol (sin cara) ---
    w, h = 512, 640
    r, g = Image.new("L", (w, h), 0), Image.new("L", (w, h), 0)
    dr, dg = ImageDraw.Draw(r), ImageDraw.Draw(g)
    dr.rectangle((26, 26, w - 26, h - 26), outline=210, width=6)
    cx, cy = 256, 255
    # Arco punteado solar arriba
    for ang in range(195, 348, 16):
        dr.arc((56, 56, 456, 456), ang, ang + 8, fill=190, width=5)
    # Pétalos alrededor del disco sin cara
    for k in range(14):
        ang = k * (2 * math.pi / 14)
        px = cx + math.cos(ang) * 96
        py = cy + math.sin(ang) * 96
        dg.ellipse((px - 24, py - 24, px + 24, py + 24), fill=235)
        dr.ellipse((px - 24, py - 24, px + 24, py + 24), outline=250, width=6)
    dr.ellipse((cx - 64, cy - 64, cx + 64, cy + 64), fill=240, outline=255, width=10)
    # Tallo, hojas y maceta
    dr.line((cx, cy + 64, cx, 500), fill=255, width=12)
    dg.polygon([(cx, 415), (cx - 88, 375), (cx - 42, 442)], fill=210)
    dg.polygon([(cx, 442), (cx + 88, 405), (cx + 42, 470)], fill=210)
    dr.polygon([(cx - 66, 500), (cx + 66, 500), (cx + 48, 590), (cx - 48, 590)], outline=255, width=10)
    guardar_arte("M1_Arte_boceto_girasol", r, g, 315)


def main() -> None:
    if not FUENTE.exists():
        raise FileNotFoundError(f"Falta la fuente Lato: {FUENTE}")

    for idx, (clave, trads) in enumerate(PIZARRAS.items()):
        generar_pizarra(clave, trads["fr"], DIR_FR / f"M1_Pint_pizarra_{clave}.png", 10 + idx * 7)
        generar_pizarra(clave, trads["es"], DIR_ES / f"M1_Pint_pizarra_{clave}.png", 11 + idx * 7)
        generar_pizarra(clave, trads["en"], DIR_EN / f"M1_Pint_pizarra_{clave}.png", 12 + idx * 7)
        print(f"OK pizarra {clave} (fr/es/en)")

    for idx, (clave, trads) in enumerate(REHECHOS.items()):
        generar_rehecho(clave, trads["fr"], DIR_FR / f"M1_Pint_rehecho_{clave}.png", 50 + idx * 7)
        generar_rehecho(clave, trads["es"], DIR_ES / f"M1_Pint_rehecho_{clave}.png", 51 + idx * 7)
        generar_rehecho(clave, trads["en"], DIR_EN / f"M1_Pint_rehecho_{clave}.png", 52 + idx * 7)
        print(f"OK rehecho {clave} (fr/es/en)")

    generar_artes_recovecos()
    print("OK 6 artes únicas de los recovecos")


if __name__ == "__main__":
    main()
