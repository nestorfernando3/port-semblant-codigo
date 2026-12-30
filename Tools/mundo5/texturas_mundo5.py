"""Genera las texturas pictóricas propias del Mundo 5 (Barrio Viejo).

Exporta en Assets/PortSemblant/Modelos/Mundo5/Texturas/:
  - M5_CharcoPincel.png (512x512): charco de luz cálida con borde roto de cerdas
    para usar en PortSemblant/Grisalla (_TRAZOTEXTO_ON): R = núcleo luminoso, G = halo exterior.
  - M5_DibujoMesaInterior.png (1024x768): dibujo a pulso sobre papel de la mesa vista desde dentro
    con sillas, platos, lámpara y puerta, para tapar a medias la postal de la fachada en la pared.
    Canal R = trazo de tinta expresivo; canal G = manchas cálidas de aguada/óleo.
"""

from __future__ import annotations

import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SALIDA = os.path.join(RAIZ, "Assets", "PortSemblant", "Modelos", "Mundo5", "Texturas")


def generar_charco_pincel(ruta: str) -> None:
    """Charco de luz pintado con pinceladas irregulares y cerdas visibles (R = núcleo, G = halo)."""
    tam = 512
    yy, xx = np.mgrid[0:tam, 0:tam].astype(np.float32)
    u = (xx / (tam - 1)) * 2.0 - 1.0
    v = (yy / (tam - 1)) * 2.0 - 1.0
    r = np.sqrt(u * u + v * v)
    ang = np.arctan2(v, u)

    # Ondulación orgánica de pincel ancho (sin circunferencia geométrica perfecta).
    borde_ang = (
        0.10 * np.sin(ang * 3.0 + 0.7)
        + 0.08 * np.cos(ang * 5.0 - 1.2)
        + 0.05 * np.sin(ang * 9.0 + 2.3)
        + 0.03 * np.cos(ang * 15.0 + 0.4)
    )
    # Cerdas arrastradas a lo largo de pinceladas ligeramente diagonales.
    p_a = u * 0.86 + v * 0.51
    p_b = -u * 0.51 + v * 0.86
    cerdas = (
        0.55 * np.sin(p_b * 34.0 + np.sin(p_a * 6.0) * 1.6)
        + 0.30 * np.sin(p_b * 78.0 + p_a * 4.0)
        + 0.15 * np.cos(p_a * 22.0)
    ) * 0.055

    r_eff = r + borde_ang + cerdas
    # Núcleo cálido vivo (R) y halo amplio suave con remate de brocha seca (G).
    nucleo = np.clip((0.58 - r_eff) / 0.20, 0.0, 1.0)
    nucleo = nucleo * nucleo * (3.0 - 2.0 * nucleo)
    halo = np.clip((0.88 - r_eff) / 0.26, 0.0, 1.0)
    halo = halo * halo * (3.0 - 2.0 * halo)

    # Pinceladas secas alargadas en la orilla para romper todo aspecto circular (sin remates cuadrados).
    rng = np.random.default_rng(5101)
    img_r = Image.fromarray((nucleo * 255).astype(np.uint8), mode="L")
    img_g = Image.fromarray((halo * 255).astype(np.uint8), mode="L")
    draw_r = ImageDraw.Draw(img_r)
    draw_g = ImageDraw.Draw(img_g)

    def pincelada_oval(draw_obj: ImageDraw.ImageDraw, cx: float, cy: float, largo: float, ancho: float, ang_rad: float, val: int) -> None:
        pts = []
        for k in range(14):
            th = 2.0 * math.pi * k / 14.0
            lx = math.cos(th) * largo * 0.5
            ly = math.sin(th) * ancho * 0.5 * (0.75 + 0.25 * math.cos(th * 2.0))
            px = cx + lx * math.cos(ang_rad) - ly * math.sin(ang_rad)
            py = cy + lx * math.sin(ang_rad) + ly * math.cos(ang_rad)
            pts.append((px, py))
        draw_obj.polygon(pts, fill=val)

    for _ in range(44):
        a = rng.uniform(0.0, 2.0 * math.pi)
        dist = rng.uniform(0.28, 0.72) * (tam * 0.5)
        cx = tam * 0.5 + math.cos(a) * dist
        cy = tam * 0.5 + math.sin(a) * dist
        largo = rng.uniform(42.0, 96.0)
        ancho = rng.uniform(14.0, 32.0)
        ang_trazo = a + rng.uniform(-0.65, 0.65)
        val_g = int(rng.uniform(120, 215))
        pincelada_oval(draw_g, cx, cy, largo, ancho, ang_trazo, val_g)
        if dist < tam * 0.30:
            val_r = int(rng.uniform(165, 240))
            pincelada_oval(draw_r, cx, cy, largo * 0.78, ancho * 0.75, ang_trazo, val_r)

    img_r = img_r.filter(ImageFilter.GaussianBlur(radius=6.0))
    img_g = img_g.filter(ImageFilter.GaussianBlur(radius=8.5))

    # Borde exterior limpio a 0 bien antes del perímetro del polígono UV (sin corte duro visible).
    mascara_borde = np.clip((0.80 - r) / 0.28, 0.0, 1.0)
    mascara_borde = mascara_borde * mascara_borde * (3.0 - 2.0 * mascara_borde)
    arr_r = np.clip(np.asarray(img_r, dtype=np.float32) * mascara_borde, 0, 255).astype(np.uint8)
    arr_g = np.clip(np.asarray(img_g, dtype=np.float32) * mascara_borde, 0, 255).astype(np.uint8)
    arr_b = np.zeros_like(arr_r)

    rgb = np.stack([arr_r, arr_g, arr_b], axis=-1)
    Image.fromarray(rgb).save(ruta)
    print(f"[Tex M5] {ruta}")


def _trazo_pulso(draw: ImageDraw.ImageDraw, pts: list[tuple[float, float]], grosor: int, valor: int, rng: random.Random) -> None:
    """Traza una polilínea con temblor sutil a mano alzada y variación de presión."""
    sub = []
    for i in range(len(pts) - 1):
        x0, y0 = pts[i]
        x1, y1 = pts[i + 1]
        pasos = max(3, int(math.hypot(x1 - x0, y1 - y0) / 14))
        for s in range(pasos):
            t = s / pasos
            jx = rng.uniform(-2.6, 2.6)
            jy = rng.uniform(-2.6, 2.6)
            sub.append((x0 + (x1 - x0) * t + jx, y0 + (y1 - y0) * t + jy))
    sub.append(pts[-1])

    for i in range(len(sub) - 1):
        w = max(2, int(grosor * rng.uniform(0.78, 1.22)))
        draw.line((sub[i][0], sub[i][1], sub[i + 1][0], sub[i + 1][1]), fill=valor, width=w)


def _elipse_pulso(draw: ImageDraw.ImageDraw, cx: float, cy: float, rx: float, ry: float, grosor: int, valor: int, rng: random.Random, relleno: int | None = None) -> None:
    pts = []
    n = 24
    for i in range(n + 1):
        a = 2.0 * math.pi * i / n
        r_j = rng.uniform(0.94, 1.06)
        pts.append((cx + math.cos(a) * rx * r_j, cy + math.sin(a) * ry * r_j))
    if relleno is not None:
        draw.polygon(pts[:-1], fill=relleno)
    _trazo_pulso(draw, pts, grosor, valor, rng)


def generar_dibujo_mesa_interior(ruta: str) -> None:
    """Dibujo a mano alzada de la mesa vista desde dentro (R = tinta negra, G = aguada cálida).

    Inspirado en la tercera viñeta de docs/diseno/inmersion.png y en el trazo suelto de Néstor:
    lámpara colgante cálida sobre la mesa, tres platos y taza humeante, dos personas sentadas/arrimando
    y una silla vacía esperando a alguien, más el borde de la puerta abierta a la derecha.
    """
    w, h = 1024, 768
    rng = random.Random(5102)
    capa_tinta = Image.new("L", (w, h), 0)
    capa_acento = Image.new("L", (w, h), 0)
    dt = ImageDraw.Draw(capa_tinta)
    da = ImageDraw.Draw(capa_acento)

    # 1. Aguadas cálidas de fondo (canal G): halo de lámpara, tablero de mesa, sillas y vestidos.
    # Halo cálido bajo la lámpara colgante.
    da.ellipse((310, 68, 705, 365), fill=150)
    # Pantalla de la lámpara.
    da.polygon([(450, 125), (565, 125), (620, 198), (395, 198)], fill=235)
    # Tablero de la mesa vista desde dentro (perspectiva casera ligeramente inclinada).
    mesa_poly = [(220, 442), (792, 434), (848, 535), (176, 542)]
    da.polygon(mesa_poly, fill=195)
    # Silla izquierda, silla trasera y tercera silla vacía a la derecha (esperando a alguien).
    da.rectangle((112, 370, 210, 560), fill=165)
    da.rectangle((425, 316, 568, 438), fill=145)
    da.rectangle((775, 368, 888, 575), fill=215)  # Tercera silla destacada!
    # Siluetas cálidas de dos habitantes (izquierda sirviendo y fondo esperando) — la tercera silla queda vacía!
    da.polygon([(245, 290), (355, 295), (378, 445), (220, 445)], fill=215)
    da.polygon([(552, 300), (656, 305), (674, 438), (534, 438)], fill=175)
    # Tres platos sobre la mesa + jarra + taza humeante.
    da.ellipse((278, 466, 392, 514), fill=120)
    da.ellipse((460, 456, 568, 502), fill=120)
    da.ellipse((642, 468, 760, 518), fill=235)  # Tercer plato frente a la silla vacía!
    # Marco de puerta abierta al costado derecho.
    da.rectangle((892, 96, 982, 680), fill=135)

    capa_acento = capa_acento.filter(ImageFilter.GaussianBlur(radius=4.5))

    # 2. Trazos expresivos de tinta negra a mano alzada (canal R): alta legibilidad incluso a 320 px en grises.
    # Marco suave a mano rodeando la hoja (sin aspecto de caja impresa).
    _trazo_pulso(dt, [(34, 42), (986, 34), (992, 728), (38, 734), (34, 42)], 8, 225, rng)

    # Lámpara colgante desde arriba (cable, pantalla y rayos cortos cálidos).
    _trazo_pulso(dt, [(508, 36), (506, 128)], 9, 255, rng)
    _trazo_pulso(dt, [(450, 128), (566, 126), (622, 198), (394, 200), (450, 128)], 11, 255, rng)
    _elipse_pulso(dt, 508, 214, 24, 24, 9, 255, rng, relleno=0)
    for ang_deg in (-150, -120, -60, -30, 180, 0):
        rad = math.radians(ang_deg)
        x0 = 508 + math.cos(rad) * 46
        y0 = 214 + math.sin(rad) * 40
        x1 = 508 + math.cos(rad) * 92
        y1 = 214 + math.sin(rad) * 72
        _trazo_pulso(dt, [(x0, y0), (x1, y1)], 7, 220, rng)

    # Persona izquierda (quien sirve/arrima) — cabeza de círculo suelto, brazo tendido hacia el tercer plato.
    _elipse_pulso(dt, 298, 242, 44, 48, 11, 255, rng)
    _trazo_pulso(dt, [(248, 295), (218, 444)], 11, 255, rng)
    _trazo_pulso(dt, [(348, 295), (376, 442)], 11, 255, rng)
    _trazo_pulso(dt, [(344, 336), (438, 386), (488, 434)], 10, 255, rng)  # Brazo sirviendo hacia la mesa

    # Persona al fondo mirando hacia la silla vacía.
    _elipse_pulso(dt, 602, 250, 40, 44, 11, 255, rng)
    _trazo_pulso(dt, [(556, 302), (534, 436)], 10, 255, rng)
    _trazo_pulso(dt, [(648, 304), (674, 434)], 10, 255, rng)

    # Mesa con 4 patas firmes y tablero bien dibujado.
    _trazo_pulso(dt, mesa_poly + [mesa_poly[0]], 14, 255, rng)
    _trazo_pulso(dt, [(212, 540), (204, 694)], 13, 255, rng)
    _trazo_pulso(dt, [(810, 535), (818, 694)], 13, 255, rng)
    _trazo_pulso(dt, [(288, 540), (284, 658)], 10, 235, rng)
    _trazo_pulso(dt, [(732, 536), (738, 658)], 10, 235, rng)
    _trazo_pulso(dt, [(208, 634), (814, 630)], 9, 220, rng)

    # Tres platos sobre la mesa + jarra + taza humeante (el tercer plato a la derecha destaca).
    _elipse_pulso(dt, 334, 490, 54, 22, 9, 255, rng)
    _elipse_pulso(dt, 514, 478, 52, 21, 9, 255, rng)
    _elipse_pulso(dt, 700, 492, 58, 24, 11, 255, rng)
    # Taza humeante en el centro.
    _trazo_pulso(dt, [(466, 396), (468, 444), (512, 444), (514, 396), (466, 396)], 9, 255, rng)
    _trazo_pulso(dt, [(514, 404), (532, 412), (530, 434), (512, 436)], 7, 255, rng)
    _trazo_pulso(dt, [(484, 382), (474, 352), (492, 322), (482, 294)], 7, 230, rng)
    # Jarra junto a la persona izquierda.
    _trazo_pulso(dt, [(386, 386), (370, 438), (416, 440), (404, 386), (386, 386)], 9, 255, rng)

    # Silla izquierda (respaldo + patas).
    _trazo_pulso(dt, [(112, 362), (118, 678)], 12, 255, rng)
    _trazo_pulso(dt, [(114, 370), (206, 376), (202, 528), (118, 524)], 10, 255, rng)
    _trazo_pulso(dt, [(116, 438), (204, 442)], 8, 235, rng)
    _trazo_pulso(dt, [(196, 528), (194, 662)], 10, 255, rng)

    # TERCERA SILLA VACÍA A LA DERECHA (arrimada a la mesa, sin nadie sentado — «se espera a alguien»).
    _trazo_pulso(dt, [(884, 352), (878, 692)], 14, 255, rng)
    _trazo_pulso(dt, [(780, 366), (884, 354)], 12, 255, rng)
    _trazo_pulso(dt, [(782, 430), (882, 422)], 10, 255, rng)
    _trazo_pulso(dt, [(776, 526), (880, 522)], 13, 255, rng)
    _trazo_pulso(dt, [(780, 364), (776, 682)], 12, 255, rng)

    # Puerta abierta al borde derecho y pequeño detalle de ventana/alacena al fondo izquierdo.
    _trazo_pulso(dt, [(898, 92), (898, 696)], 10, 230, rng)
    _trazo_pulso(dt, [(898, 94), (984, 120)], 10, 230, rng)
    _elipse_pulso(dt, 928, 412, 14, 18, 8, 240, rng)  # Argolla de la puerta

    # Alacena esquemática a la izquierda.
    _trazo_pulso(dt, [(64, 140), (204, 144), (200, 344), (66, 342), (64, 140)], 8, 210, rng)
    _trazo_pulso(dt, [(66, 224), (202, 226)], 7, 200, rng)

    capa_tinta = capa_tinta.filter(ImageFilter.GaussianBlur(radius=0.8))

    # G con _ValorAcento = 0,92 activa esTiza en Grisalla.shader para que la hoja de papel
    # conserve su tono claro incluso en sombra nocturna interior, con tinta nítida en R.
    arr_r = np.clip(np.asarray(capa_tinta, dtype=np.float32) * 1.15, 0, 255).astype(np.uint8)
    sombra = np.asarray(capa_acento, dtype=np.float32) / 255.0
    arr_g = np.clip((0.96 - sombra * 0.34) * 255.0, 110, 252).astype(np.uint8)
    arr_b = np.zeros_like(arr_r)
    rgb = np.stack([arr_r, arr_g, arr_b], axis=-1)
    Image.fromarray(rgb).save(ruta)
    print(f"[Tex M5] {ruta}")


def main() -> None:
    os.makedirs(SALIDA, exist_ok=True)
    generar_charco_pincel(os.path.join(SALIDA, "M5_CharcoPincel.png"))
    generar_dibujo_mesa_interior(os.path.join(SALIDA, "M5_DibujoMesaInterior.png"))


if __name__ == "__main__":
    main()
