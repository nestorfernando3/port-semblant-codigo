"""Genera las texturas pintadas a mano del encargo 53 (huellas de uso y atmósfera del Mercado).

Salida: Assets/PortSemblant/Modelos/IntercambioMercado/Texturas/*.png
- M1_Vida_cuentas_tiza.png     (R=trazo tiza, G=borradura; para PortSemblant/Grisalla _TRAZOTEXTO_ON)
- M1_Vida_tabla_cortes.png     (R=cortes oscuros, G=mancha de uso; para _TRAZOTEXTO_ON)
- M1_Vida_charco_agua.png      (RGBA: aguada fría transparente + brillos claros de cielo, suelo claro)
- M1_Vida_vapor.png            (RGBA: voluta suave de vapor/aguada sin círculos duros)
- M1_Vida_franja_amanecer.png  (RGBA: haz oblicuo de luz de amanecer con bordes difuminados y grano)
- M1_Vida_luz_suelo.png        (RGBA: franja luminosa de amanecer sobre el empedrado)
"""

from __future__ import annotations

import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SALIDA = os.path.join(RAIZ, "Assets", "PortSemblant", "Modelos", "IntercambioMercado", "Texturas")


def ruido_suave(h: int, w: int, escala: float, semilla: int) -> np.ndarray:
    rng = np.random.default_rng(semilla)
    gh = max(2, int(h / escala))
    gw = max(2, int(w / escala))
    base = rng.random((gh, gw), dtype=np.float32)
    img = Image.fromarray((base * 255).astype(np.uint8), mode="L").resize((w, h), Image.BICUBIC)
    return np.asarray(img, dtype=np.float32) / 255.0


def generar_cuentas_tiza() -> None:
    """Tarjas de tiza de cinco en cinco (|||| tachados) y cuentas breves de puesto."""
    w, h = 512, 384
    trazo = Image.new("L", (w, h), 0)
    acento = Image.new("L", (w, h), 0)
    d_t = ImageDraw.Draw(trazo)
    d_a = ImageDraw.Draw(acento)
    rng = np.random.default_rng(531)

    def linea_mano(draw: ImageDraw.ImageDraw, x0: float, y0: float, x1: float, y1: float, grosor: int, val: int) -> None:
        pasos = 10
        pts = []
        for i in range(pasos + 1):
            u = i / pasos
            jx = float(rng.uniform(-2.2, 2.2))
            jy = float(rng.uniform(-2.0, 2.0))
            pts.append((x0 + (x1 - x0) * u + jx, y0 + (y1 - y0) * u + jy))
        draw.line(pts, fill=val, width=grosor)

    # Tres filas de cuentas en tarjas (grupos de 5 + restos) y rayas horizontales de suma.
    def grupo_tarja(ox: float, oy: float, cantidad: int) -> None:
        palos = min(4, cantidad)
        for i in range(palos):
            x = ox + i * 16 + float(rng.uniform(-1.5, 1.5))
            linea_mano(d_t, x, oy, x + float(rng.uniform(-3.0, 2.0)), oy + 54, 6, 235)
        if cantidad >= 5:
            linea_mano(d_t, ox - 8, oy + 46, ox + 58, oy + 8, 6, 245)

    # Polvo borrado de tiza en el fondo (canal G)
    for _ in range(18):
        cx = int(rng.uniform(40, w - 40))
        cy = int(rng.uniform(35, h - 35))
        rx = int(rng.uniform(22, 65))
        ry = int(rng.uniform(14, 34))
        d_a.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=int(rng.uniform(45, 95)))

    grupo_tarja(56, 48, 5)
    grupo_tarja(148, 50, 5)
    grupo_tarja(240, 46, 3)

    grupo_tarja(58, 146, 5)
    grupo_tarja(150, 144, 4)

    # Línea de suma y pequeñas marcas a la derecha
    linea_mano(d_t, 44, 224, 326, 228, 5, 220)
    grupo_tarja(64, 254, 5)
    grupo_tarja(158, 256, 5)
    grupo_tarja(252, 254, 2)

    # Pequeña columna vertical de marcas sueltas a la derecha (cuentas del día)
    linea_mano(d_t, 354, 40, 350, 336, 4, 185)
    for row in range(5):
        ry = 62 + row * 54
        linea_mano(d_t, 378, ry, 444 + float(rng.uniform(-14, 12)), ry + float(rng.uniform(-4, 5)), 5, 210)
        d_t.ellipse((456, ry - 4, 468, ry + 8), fill=225)

    trazo = trazo.filter(ImageFilter.GaussianBlur(0.8))
    acento = acento.filter(ImageFilter.GaussianBlur(8.0))

    r_arr = np.asarray(trazo, dtype=np.float32) / 255.0
    g_arr = np.asarray(acento, dtype=np.float32) / 255.0
    grano = ruido_suave(h, w, 6.0, 532)
    r_arr = np.clip(r_arr * (0.72 + 0.45 * grano), 0.0, 1.0)
    g_arr = np.clip(g_arr * (0.65 + 0.50 * grano), 0.0, 1.0)

    rgb = np.zeros((h, w, 3), dtype=np.uint8)
    rgb[:, :, 0] = (r_arr * 255).astype(np.uint8)
    rgb[:, :, 1] = (g_arr * 255).astype(np.uint8)
    Image.fromarray(rgb, mode="RGB").save(os.path.join(SALIDA, "M1_Vida_cuentas_tiza.png"))


def generar_tabla_cortes() -> None:
    """Trazos de cuchillo y manchas de uso sobre tabla de madera."""
    w, h = 512, 384
    trazo = Image.new("L", (w, h), 0)
    acento = Image.new("L", (w, h), 0)
    d_t = ImageDraw.Draw(trazo)
    d_a = ImageDraw.Draw(acento)
    rng = np.random.default_rng(533)

    # Mancha ovalada central de desgaste
    d_a.ellipse((86, 66, 412, 310), fill=150)
    d_a.ellipse((140, 110, 360, 268), fill=210)
    acento = acento.filter(ImageFilter.GaussianBlur(18.0))

    # Cortes de cuchillo concentrados en la zona de trabajo (diagonales y transversales)
    for _ in range(58):
        cx = float(rng.uniform(110, 390))
        cy = float(rng.uniform(86, 294))
        ang = float(rng.uniform(-0.45, 0.55)) + (math.pi * 0.5 if rng.random() < 0.72 else 0.0)
        largo = float(rng.uniform(34, 118))
        x0 = cx - math.cos(ang) * largo * 0.5
        y0 = cy - math.sin(ang) * largo * 0.5
        x1 = cx + math.cos(ang) * largo * 0.5
        y1 = cy + math.sin(ang) * largo * 0.5
        d_t.line([(x0, y0), (x1, y1)], fill=int(rng.uniform(135, 245)), width=int(rng.choice([2, 3, 4])))

    trazo = trazo.filter(ImageFilter.GaussianBlur(0.6))
    rgb = np.zeros((h, w, 3), dtype=np.uint8)
    rgb[:, :, 0] = np.asarray(trazo, dtype=np.uint8)
    rgb[:, :, 1] = np.asarray(acento, dtype=np.uint8)
    Image.fromarray(rgb, mode="RGB").save(os.path.join(SALIDA, "M1_Vida_tabla_cortes.png"))


def generar_charco_agua() -> None:
    """Aguada de charco sobre piedra clara: borde de agua suave + brillos claros de cielo."""
    n = 512
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    u = (xx / (n - 1)) * 2.0 - 1.0
    v = (yy / (n - 1)) * 2.0 - 1.0
    r = np.sqrt((u * 0.96) ** 2 + (v * 1.12) ** 2)
    ang = np.arctan2(v, u)

    ond = (
        0.13 * np.sin(ang * 3.0 + 0.7)
        + 0.08 * np.cos(ang * 5.0 - 1.2)
        + 0.05 * np.sin(ang * 7.0 + 2.1)
    )
    ruido = (ruido_suave(n, n, 28.0, 534) - 0.5) * 0.16
    dist = r + ond + ruido

    cuerpo = 1.0 - np.clip((dist - 0.56) / 0.24, 0.0, 1.0)
    cuerpo = cuerpo * cuerpo * (3.0 - 2.0 * cuerpo)
    # Orilla húmeda fina de acuarela
    orilla = np.clip((dist - 0.50) / 0.12, 0.0, 1.0) * (1.0 - np.clip((dist - 0.66) / 0.14, 0.0, 1.0))

    # Brillos claros de reflejo del cielo de amanecer (dos bandas suaves pintadas dentro del charco)
    brillo1 = np.exp(-((u + 0.18) ** 2 / 0.16 + (v - 0.12) ** 2 / 0.022)) * cuerpo
    brillo2 = np.exp(-((u - 0.20) ** 2 / 0.12 + (v + 0.18) ** 2 / 0.018)) * cuerpo
    brillo = np.clip((brillo1 + brillo2 * 0.85) * 1.15, 0.0, 1.0)

    grano = 0.88 + 0.20 * ruido_suave(n, n, 10.0, 535)
    # Paleta muy clara para mantener «Suelo claro»: azul-gris lavado con destello de papel brillante.
    col_agua = np.array([0.64, 0.72, 0.77], dtype=np.float32)
    col_orilla = np.array([0.46, 0.52, 0.58], dtype=np.float32)
    col_brillo = np.array([0.99, 0.98, 0.95], dtype=np.float32)

    rgb = col_agua[None, None, :] * (1.0 - orilla[:, :, None] * 0.55) + col_orilla[None, None, :] * (orilla[:, :, None] * 0.55)
    rgb = rgb * (1.0 - brillo[:, :, None] * 0.85) + col_brillo[None, None, :] * (brillo[:, :, None] * 0.85)
    rgb = np.clip(rgb * grano[:, :, None], 0.0, 1.0)

    alfa = np.clip((cuerpo * 0.44 + orilla * 0.26 + brillo * 0.34) * grano, 0.0, 0.72)

    rgba = np.zeros((n, n, 4), dtype=np.uint8)
    rgba[:, :, :3] = (rgb * 255).astype(np.uint8)
    rgba[:, :, 3] = (alfa * 255).astype(np.uint8)
    Image.fromarray(rgba, mode="RGBA").save(os.path.join(SALIDA, "M1_Vida_charco_agua.png"))


def generar_vapor() -> None:
    """Voluta orgánica de vapor pintado a aguada (sin círculos duros)."""
    n = 256
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    u = (xx / (n - 1)) * 2.0 - 1.0
    v = (yy / (n - 1)) * 2.0 - 1.0

    # Tres lóbulos en S suave como trazo de pincel húmedo
    l1 = np.exp(-((u + 0.16) ** 2 / 0.28 + (v + 0.28) ** 2 / 0.24))
    l2 = np.exp(-((u - 0.14) ** 2 / 0.30 + (v - 0.02) ** 2 / 0.26))
    l3 = np.exp(-((u + 0.08) ** 2 / 0.24 + (v - 0.34) ** 2 / 0.22))
    forma = np.clip(l1 * 0.82 + l2 * 0.95 + l3 * 0.72, 0.0, 1.0)

    r_borde = np.sqrt(u * u + v * v)
    ventana = 1.0 - np.clip((r_borde - 0.55) / 0.42, 0.0, 1.0)
    ventana = ventana * ventana * (3.0 - 2.0 * ventana)

    nube = ruido_suave(n, n, 20.0, 536) * 0.65 + ruido_suave(n, n, 8.0, 537) * 0.35
    alfa = np.clip(forma * ventana * (0.55 + 0.65 * nube), 0.0, 1.0)
    # Tono papel-niebla luminoso con sutil variación tonal para que se lea también sobre suelo claro
    val = np.clip(0.92 + 0.08 * nube, 0.0, 1.0)

    rgba = np.zeros((n, n, 4), dtype=np.uint8)
    rgba[:, :, 0] = (val * 255).astype(np.uint8)
    rgba[:, :, 1] = (val * 253).astype(np.uint8)
    rgba[:, :, 2] = (val * 248).astype(np.uint8)
    rgba[:, :, 3] = (alfa * 210).astype(np.uint8)
    Image.fromarray(rgba, mode="RGBA").save(os.path.join(SALIDA, "M1_Vida_vapor.png"))


def generar_franjas_amanecer() -> None:
    """Texturas suaves para haces oblicuos de amanecer bajo la cubierta y franjas en el suelo."""
    # 1. Haz oblicuo aéreo (desvanecido arriba, abajo y en ambos bordes laterales, con vetas suaves de luz)
    w, h = 256, 512
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / (w - 1)
    v = yy / (h - 1)  # 0 arriba, 1 abajo

    borde_x = np.maximum(0.0, np.sin(np.clip(u, 0.0, 1.0) * math.pi)) ** 1.45
    borde_y = (np.clip(v / 0.14, 0.0, 1.0)) * (np.maximum(0.0, 1.0 - np.clip((v - 0.68) / 0.32, 0.0, 1.0)) ** 1.25)
    vetas = (
        0.58
        + 0.24 * np.sin(u * math.pi * 5.0 + 0.6)
        + 0.18 * np.cos(u * math.pi * 9.0 - 0.9)
    )
    grano = 0.85 + 0.25 * ruido_suave(h, w, 14.0, 538)
    alfa = np.clip(borde_x * borde_y * vetas * grano, 0.0, 1.0)

    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    rgba[:, :, 0] = 255
    rgba[:, :, 1] = 246
    rgba[:, :, 2] = 224
    rgba[:, :, 3] = (alfa * 255).astype(np.uint8)
    Image.fromarray(rgba, mode="RGBA").save(os.path.join(SALIDA, "M1_Vida_franja_amanecer.png"))

    # 2. Franja de luz de amanecer sobre el suelo claro (borde difuminado, nunca recorte geométrico duro)
    ws, hs = 512, 256
    ys, xs = np.mgrid[0:hs, 0:ws].astype(np.float32)
    us = xs / (ws - 1)
    vs = ys / (hs - 1)

    bx = np.maximum(0.0, np.sin(us * math.pi)) ** 1.2
    by = np.maximum(0.0, np.sin(vs * math.pi)) ** 1.6
    grano_s = 0.82 + 0.28 * ruido_suave(hs, ws, 16.0, 539)
    bandas = 0.76 + 0.24 * np.sin(vs * math.pi * 3.0)
    alfa_s = np.clip(bx * by * grano_s * bandas, 0.0, 1.0)

    rgba_s = np.zeros((hs, ws, 4), dtype=np.uint8)
    rgba_s[:, :, 0] = 255
    rgba_s[:, :, 1] = 248
    rgba_s[:, :, 2] = 228
    rgba_s[:, :, 3] = (alfa_s * 255).astype(np.uint8)
    Image.fromarray(rgba_s, mode="RGBA").save(os.path.join(SALIDA, "M1_Vida_luz_suelo.png"))


def main() -> None:
    os.makedirs(SALIDA, exist_ok=True)
    generar_cuentas_tiza()
    generar_tabla_cortes()
    generar_charco_agua()
    generar_vapor()
    generar_franjas_amanecer()
    print(f"Texturas del encargo 53 generadas en {SALIDA}")


if __name__ == "__main__":
    main()
