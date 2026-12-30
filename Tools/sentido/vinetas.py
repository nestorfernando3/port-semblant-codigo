"""Dibuja las cuatro viñetas de inicio (1600x900) y las cuatro de «Cómo se juega» (1024x512).

Uso, desde la raíz del proyecto:  python3 Tools/sentido/vinetas.py
Estilo coherente con la grisalla, las veladuras de acuarela y las láminas impresas de Le Catalogue.
Todo se dibuja por código (numpy y Pillow), sin descargar recursos ni modificar Referencias/.
"""
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

RAIZ = Path(__file__).resolve().parents[2]
SALIDA_VINETAS = RAIZ / "Assets/PortSemblant/Resources/Sentido"
SALIDA_AYUDA = RAIZ / "Assets/PortSemblant/Resources/Ayuda"

# La versión francesa es la de base; las que llevan rótulo impreso tienen además español (es) e inglés (en).
IDIOMA = "fr"
ROTULO = {"fr": "POISSON", "es": "PESCADO", "en": "FISH"}
FUENTE = RAIZ / "Assets/PortSemblant/Resources/Fuentes/Lato-Regular.ttf"

# Papel cálido, tinta y cuatro tintas impresas de Le Catalogue (PaletaImpresa.cs).
PAPEL = (242, 238, 229)
TINTA = (20, 20, 25)
TINTA_SUAVE = (62, 61, 66)
SOMBRA = (118, 117, 120)
GRIS_CLARO = (214, 211, 204)
GRIS_MEDIO = (164, 162, 158)
GRIS_OSCURO = (82, 81, 86)

CARMIN = (168, 43, 69)
MOSTAZA = (222, 176, 82)
CREMA = (237, 224, 196)
NEGRO_IMP = (28, 26, 33)

# Paletas de acuarela coherentes con los cinco mundos.
OCRE = (224, 154, 52)
CORAL = (218, 88, 66)
TURQUESA = (48, 156, 158)
AZUL_MAR = (42, 102, 168)
VERDE_MAR = (54, 146, 108)
NARANJA = (228, 122, 44)
HIELO = (112, 178, 214)
TIERRA = (166, 82, 54)
GRANATE = (138, 46, 64)
ORO = (204, 162, 58)
NOCHE = (40, 66, 102)
AMBAR = (232, 174, 72)


def ruido_valor(h, w, escala, semilla):
    """Ruido bicúbico en [0, 1] para grano de papel de acuarela y aguadas."""
    rng = np.random.default_rng(semilla)
    gh = max(4, int(math.ceil(h / escala)) + 2)
    gw = max(4, int(math.ceil(w / escala)) + 2)
    base = (rng.random((gh, gw), dtype=np.float32) * 255).astype(np.uint8)
    img = Image.fromarray(base).resize((w, h), Image.BICUBIC)
    return np.asarray(img, dtype=np.float32) / 255.0


def curva_catmull(puntos, cerrada=False, pasos=12):
    """Curva Catmull-Rom solo para trazos verdaderamente curvos (arcos, olas, hilo)."""
    p = [np.array(q, float) for q in puntos]
    n = len(p)
    if n < 2:
        return [tuple(q) for q in p]
    tramos = n if cerrada else n - 1
    out = []
    for i in range(tramos):
        if cerrada:
            a, b, c, d = (p[(i + k) % n] for k in (-1, 0, 1, 2))
        else:
            a, b, c, d = p[max(i - 1, 0)], p[i], p[i + 1], p[min(i + 2, n - 1)]
        for t in np.linspace(0.0, 1.0, pasos, endpoint=False):
            pt = 0.5 * (
                2 * b
                + (c - a) * t
                + (2 * a - 5 * b + 4 * c - d) * t * t
                + (3 * b - a - 3 * c + d) * t * t * t
            )
            out.append((float(pt[0]), float(pt[1])))
    if not cerrada:
        out.append((float(p[-1][0]), float(p[-1][1])))
    return out


class PapelPintado:
    """Lienzo de papel frío con aguadas con charco en borde y líneas a pincel con esquinas firmes."""

    def __init__(self, w, h, semilla=11):
        self.w = w
        self.h = h
        self.semilla = semilla
        g1 = ruido_valor(h, w, 26, semilla + 1)
        g2 = ruido_valor(h, w, 5, semilla + 2)
        self.grano = 0.62 * g1 + 0.38 * g2
        base = np.zeros((h, w, 3), dtype=np.float32)
        for c in range(3):
            base[:, :, c] = PAPEL[c] + (self.grano - 0.5) * 14.0
        self.buf = np.clip(base, 0, 255)
        self.n_capa = 0

    def _mezclar(self, mascara_f, color, alfa, borde_charco=True, con_grano=True, multiplicar=0.52):
        self.n_capa += 1
        m = np.clip(mascara_f, 0.0, 1.0)
        if con_grano:
            r = ruido_valor(self.h, self.w, 42, self.semilla + 100 + self.n_capa)
            m = m * (0.76 + 0.44 * r)
            if borde_charco:
                charco = np.clip((m > 0.08) & (m < 0.62), 0.0, 1.0).astype(np.float32)
                m = np.clip(m + charco * 0.14, 0.0, 1.0)
            m *= 0.85 + 0.25 * self.grano
        a = np.clip(m * alfa, 0.0, 1.0)[:, :, None]
        col = np.array(color, dtype=np.float32)[None, None, :]
        mult = self.buf * (0.16 + 0.84 * (col / 255.0))
        mezcla = self.buf * (1.0 - a) + (mult * multiplicar + col * (1.0 - multiplicar)) * a
        self.buf = np.clip(mezcla, 0, 255)

    def aguada_poli(self, pts, color, alfa=0.58, difuminar=3, borde_charco=True, multiplicar=0.50):
        m = Image.new("L", (self.w, self.h), 0)
        ImageDraw.Draw(m).polygon([(round(x), round(y)) for x, y in pts], fill=255)
        if difuminar > 0:
            m = m.filter(ImageFilter.GaussianBlur(radius=difuminar))
        self._mezclar(np.asarray(m, dtype=np.float32) / 255.0, color, alfa, borde_charco, True, multiplicar)

    def aguada_rect(self, x0, y0, x1, y1, color, alfa=0.55, difuminar=3, borde_charco=True, multiplicar=0.50):
        self.aguada_poli([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], color, alfa, difuminar, borde_charco, multiplicar)

    def aguada_elipse(self, cx, cy, rx, ry, color, alfa=0.42, difuminar=18, borde_charco=True, multiplicar=0.45):
        m = Image.new("L", (self.w, self.h), 0)
        ImageDraw.Draw(m).ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=255)
        if difuminar > 0:
            m = m.filter(ImageFilter.GaussianBlur(radius=difuminar))
        self._mezclar(np.asarray(m, dtype=np.float32) / 255.0, color, alfa, borde_charco, True, multiplicar)

    def velo_papel_inferior(self, y_inicio, y_pleno):
        """Fundido orgánico hacia papel limpio en la franja inferior donde va la frase."""
        ys = np.linspace(0, self.h - 1, self.h, dtype=np.float32)[:, None]
        t = np.clip((ys - y_inicio) / max(1.0, y_pleno - y_inicio), 0.0, 1.0)
        t = t * t * (3.0 - 2.0 * t)
        onda = (ruido_valor(self.h, self.w, 64, self.semilla + 777) - 0.5) * 0.14
        a = np.clip(t + onda * np.sin(t * math.pi), 0.0, 1.0)[:, :, None]
        papel = np.zeros((self.h, self.w, 3), dtype=np.float32)
        for c in range(3):
            papel[:, :, c] = PAPEL[c] + (self.grano - 0.5) * 10.0
        self.buf = np.clip(self.buf * (1.0 - a) + papel * a, 0, 255)

    def _estampar_trazo_puntos(self, puntos, grosor, color, alfa, temblor, variacion_punta=True):
        """Dibuja una secuencia densa de puntos con pincel de tinta y grano seco."""
        if len(puntos) < 2:
            return
        self.n_capa += 1
        rng = np.random.default_rng(self.semilla + 500 + self.n_capa)
        capa = Image.new("L", (self.w, self.h), 0)
        d = ImageDraw.Draw(capa)
        n = len(puntos)
        for i in range(n - 1):
            u = i / max(1, n - 1)
            x0, y0 = puntos[i]
            x1, y1 = puntos[i + 1]
            if temblor > 0:
                x0 += float(rng.normal(0, temblor * 0.30))
                y0 += float(rng.normal(0, temblor * 0.30))
                x1 += float(rng.normal(0, temblor * 0.30))
                y1 += float(rng.normal(0, temblor * 0.30))
            presion = (0.78 + 0.28 * math.sin(u * math.pi)) if variacion_punta else 1.0
            g = max(1, round(grosor * presion))
            d.line([(x0, y0), (x1, y1)], fill=255, width=g)
            r = g * 0.46
            d.ellipse([x0 - r, y0 - r, x0 + r, y0 + r], fill=255)
        m = np.asarray(capa, dtype=np.float32) / 255.0
        seco = np.clip((self.grano - 0.12) * 1.28, 0.62, 1.0)
        a = np.clip(m * seco * alfa, 0.0, 1.0)[:, :, None]
        col = np.array(color, dtype=np.float32)[None, None, :]
        self.buf = np.clip(self.buf * (1.0 - a) + col * a, 0, 255)

    def linea(self, p0, p1, grosor=2.8, color=TINTA, alfa=0.92, temblor=0.9):
        """Trazo recto a mano alzada con ligerísimo pulso orgánico (esquinas siempre firmes)."""
        dist = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
        pasos = max(3, min(28, int(dist / 16) + 2))
        self.n_capa += 1
        rng = np.random.default_rng(self.semilla + 900 + self.n_capa)
        pts = []
        nx = -(p1[1] - p0[1]) / max(1.0, dist)
        ny = (p1[0] - p0[0]) / max(1.0, dist)
        arco = float(rng.normal(0, temblor * 0.7))
        for k in range(pasos + 1):
            t = k / pasos
            desv = math.sin(t * math.pi) * arco
            pts.append((p0[0] + (p1[0] - p0[0]) * t + nx * desv, p0[1] + (p1[1] - p0[1]) * t + ny * desv))
        self._estampar_trazo_puntos(pts, grosor, color, alfa, temblor * 0.6, variacion_punta=True)

    def polilinea(self, pts, grosor=2.8, color=TINTA, alfa=0.92, cerrada=False, temblor=0.8):
        """Contorno poligonal con esquinas limpias (nunca convierte rectángulos en óvalos)."""
        n = len(pts)
        if n < 2:
            return
        limite = n if cerrada else n - 1
        for i in range(limite):
            self.linea(pts[i], pts[(i + 1) % n], grosor, color, alfa, temblor)

    def curva(self, pts, grosor=3.2, color=TINTA, alfa=0.94, cerrada=False, temblor=0.8):
        """Curva orgánica continua (arcos, telas, hilo, olas)."""
        suave = curva_catmull(pts, cerrada=cerrada, pasos=12)
        if cerrada:
            suave.append(suave[0])
        self._estampar_trazo_puntos(suave, grosor, color, alfa, temblor, variacion_punta=not cerrada)

    def rect(self, x0, y0, x1, y1, grosor=2.8, color=TINTA, alfa=0.92, temblor=0.8):
        self.polilinea([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], grosor, color, alfa, cerrada=True, temblor=temblor)

    def achurado(self, x0, y0, x1, y1, paso=11, grosor=1.4, color=TINTA_SUAVE, alfa=0.35):
        """Rayado sutil de tinta para sombras de madera o hierro."""
        x = x0
        while x < x1:
            self.linea((x, y0), (x - 8, y1), grosor, color, alfa, temblor=0.5)
            x += paso

    def capa_dibujo(self):
        return Image.fromarray(self.buf.astype(np.uint8))

    def aplicar_dibujo(self, img):
        self.buf = np.asarray(img, dtype=np.float32)

    def impreso_poisson(self, x, y, w, h, texto="POISSON", inclinacion=0.0):
        """Cartel plano de Le Catalogue en cuatro tintas puras, sin grano ni aguada."""
        texto = ROTULO[IDIOMA] if texto == "POISSON" else texto
        sx, sy = max(60, round(w * 2)), max(36, round(h * 2))
        carta = Image.new("RGBA", (sx, sy), (*CREMA, 255))
        d = ImageDraw.Draw(carta)
        u = max(5, round(min(sx, sy) * 0.095))
        d.rectangle([0, 0, sx - 1, u], fill=CARMIN)
        d.rectangle([0, sy - u, sx - 1, sy - 1], fill=CARMIN)
        d.rectangle([0, 0, u, sy - 1], fill=CARMIN)
        d.rectangle([sx - u, 0, sx - 1, sy - 1], fill=CARMIN)
        d.rectangle([0, 0, sx - 1, sy - 1], outline=NEGRO_IMP, width=max(2, u // 4))
        d.rectangle([u, u, sx - u - 1, sy - u - 1], outline=NEGRO_IMP, width=max(2, u // 5))
        # Pequeños rombos mostaza en las esquinas (orla de Le Catalogue).
        for cx in (u // 2, sx - u // 2):
            for cy in (u // 2, sy - u // 2):
                r = max(2, u // 3)
                d.polygon([(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)], fill=MOSTAZA)
        # Trama mecánica de imprenta.
        paso = max(8, sx // 28)
        for yy in range(u + 4, sy - u - 4, paso):
            for xx in range(u + 4, sx - u - 4, paso):
                d.ellipse([xx - 1, yy - 1, xx + 1, yy + 1], fill=(224, 192, 118, 130))
        # Pez impreso en mostaza y carmín.
        px, py = round(sx * 0.24), round(sy * 0.50)
        prx, pry = round(sx * 0.125), round(sy * 0.19)
        d.polygon(
            [(px - prx * 0.7, py), (px - prx * 1.45, py - pry * 0.92), (px - prx * 1.45, py + pry * 0.92)],
            fill=CARMIN,
            outline=NEGRO_IMP,
        )
        d.ellipse([px - prx, py - pry, px + prx, py + pry], fill=MOSTAZA, outline=NEGRO_IMP, width=2)
        d.ellipse([px + prx * 0.34, py - pry * 0.30, px + prx * 0.56, py - pry * 0.04], fill=NEGRO_IMP)
        tam = max(14, round(sy * 0.30))
        try:
            f = ImageFont.truetype(str(FUENTE), tam)
            f_sub = ImageFont.truetype(str(FUENTE), max(9, round(sy * 0.125)))
        except OSError:
            f = ImageFont.load_default()
            f_sub = f
        # Una palabra más larga que la francesa baja de cuerpo para no pisar el pez.
        tope = f.getlength(ROTULO["fr"])
        while f.getlength(texto) > tope and tam > 10:
            tam -= 1
            f = ImageFont.truetype(str(FUENTE), tam)
        tx = round(sx * 0.62)
        d.text((tx, round(sy * 0.42)), texto, font=f, fill=NEGRO_IMP, anchor="mm", stroke_width=1, stroke_fill=NEGRO_IMP)
        d.line([(round(sx * 0.43), round(sy * 0.60)), (round(sx * 0.81), round(sy * 0.60))], fill=CARMIN, width=max(1, u // 4))
        d.text((tx, round(sy * 0.74)), "LE CATALOGUE", font=f_sub, fill=CARMIN, anchor="mm")
        carta = carta.resize((max(18, round(w)), max(12, round(h))), Image.LANCZOS)
        if abs(inclinacion) > 0.1:
            carta = carta.rotate(inclinacion, expand=True, resample=Image.BICUBIC)
        base = self.capa_dibujo().convert("RGBA")
        base.alpha_composite(carta, (round(x - carta.width / 2), round(y - carta.height / 2)))
        self.aplicar_dibujo(base.convert("RGB"))

    def guardar(self, ruta):
        if IDIOMA != "fr":
            ruta = ruta.parent / IDIOMA / ruta.name
        ruta.parent.mkdir(parents=True, exist_ok=True)
        Image.fromarray(self.buf.astype(np.uint8)).save(ruta, optimize=True)


# ---- Iconos nítidos a tinta sobre letreros y hojas sueltas ----

def dibujar_icono(l, cx, cy, w, h, motivo, color_tinta=TINTA, color_acento=None):
    g = max(2.2, min(w, h) * 0.052)
    X = lambda u: cx + (u - 0.5) * w
    Y = lambda v: cy + (0.5 - v) * h

    if motivo == "pescado-tendido":
        l.curva([(X(0.08), Y(0.79)), (X(0.50), Y(0.73)), (X(0.92), Y(0.80))], g * 0.9, color_tinta)
        for k in range(3):
            px = 0.24 + k * 0.26
            l.linea((X(px), Y(0.75)), (X(px), Y(0.65)), g * 0.6, color_tinta)
            cuerpo = [(X(px), Y(0.66)), (X(px - 0.044), Y(0.49)), (X(px), Y(0.24)), (X(px + 0.044), Y(0.49))]
            cola = [(X(px), Y(0.25)), (X(px - 0.048), Y(0.13)), (X(px + 0.048), Y(0.13))]
            if color_acento:
                l.aguada_poli(cuerpo, color_acento, 0.78, difuminar=1, borde_charco=False, multiplicar=0.25)
                l.aguada_poli(cola, color_acento, 0.72, difuminar=1, borde_charco=False, multiplicar=0.25)
            l.curva(cuerpo, g * 0.85, color_tinta, cerrada=True)
            l.polilinea(cola, g * 0.75, color_tinta, cerrada=True)
            l.aguada_elipse(X(px - 0.010), Y(0.55), max(1.8, g * 0.45), max(1.8, g * 0.45), color_tinta, 0.95, difuminar=0, borde_charco=False, multiplicar=0.0)
    elif motivo in ("pescado-en-agua", "pez-salto"):
        l.curva([(X(0.08), Y(0.24)), (X(0.28), Y(0.32)), (X(0.50), Y(0.20)), (X(0.72), Y(0.32)), (X(0.92), Y(0.23))],
                g * 0.9, AZUL_MAR if color_acento else TINTA_SUAVE, alfa=0.88)
        l.curva([(X(0.15), Y(0.14)), (X(0.45), Y(0.20)), (X(0.84), Y(0.15))],
                g * 0.7, AZUL_MAR if color_acento else TINTA_SUAVE, alfa=0.68)
        cuerpo = [(X(0.20), Y(0.58)), (X(0.44), Y(0.78)), (X(0.68), Y(0.58)), (X(0.44), Y(0.40))]
        cola = [(X(0.66), Y(0.58)), (X(0.86), Y(0.73)), (X(0.80), Y(0.58)), (X(0.86), Y(0.43))]
        if color_acento:
            l.aguada_poli(cuerpo, color_acento, 0.84, difuminar=2, borde_charco=False, multiplicar=0.22)
            l.aguada_poli(cola, color_acento, 0.78, difuminar=1, borde_charco=False, multiplicar=0.22)
        l.curva(cuerpo, g, color_tinta, cerrada=True)
        l.polilinea(cola, g * 0.85, color_tinta, cerrada=True)
        l.aguada_elipse(X(0.32), Y(0.60), max(3, g * 1.1), max(3, g * 1.1), PAPEL, 0.95, difuminar=0, borde_charco=False, multiplicar=0.0)
        l.aguada_elipse(X(0.32), Y(0.60), max(2, g * 0.6), max(2, g * 0.6), color_tinta, 0.98, difuminar=0, borde_charco=False, multiplicar=0.0)
    elif motivo == "sarten":
        cazo = [(X(0.14), Y(0.44)), (X(0.64), Y(0.44)), (X(0.58), Y(0.22)), (X(0.20), Y(0.22))]
        if color_acento:
            l.aguada_poli(cazo, color_acento, 0.78, difuminar=2, borde_charco=False, multiplicar=0.25)
        l.polilinea(cazo, g * 1.05, color_tinta, cerrada=True, temblor=0.5)
        l.linea((X(0.63), Y(0.41)), (X(0.84), Y(0.54)), g * 1.30, color_tinta)
        for k in range(3):
            sx = 0.26 + k * 0.13
            l.curva([(X(sx), Y(0.52)), (X(sx - 0.045), Y(0.67)), (X(sx + 0.045), Y(0.84))], g * 0.72, color_acento or TINTA_SUAVE, alfa=0.85)
    elif motivo == "bloque":
        # Cubo de hielo en perspectiva isométrica con aristas rectas nítidas.
        arriba = [(X(0.50), Y(0.84)), (X(0.80), Y(0.67)), (X(0.50), Y(0.50)), (X(0.20), Y(0.67))]
        izq = [(X(0.20), Y(0.67)), (X(0.50), Y(0.50)), (X(0.50), Y(0.15)), (X(0.20), Y(0.32))]
        der = [(X(0.80), Y(0.67)), (X(0.50), Y(0.50)), (X(0.50), Y(0.15)), (X(0.80), Y(0.32))]
        if color_acento:
            l.aguada_poli(arriba, (186, 224, 240), 0.78, difuminar=1, borde_charco=False, multiplicar=0.18)
            l.aguada_poli(izq, color_acento, 0.80, difuminar=1, borde_charco=False, multiplicar=0.22)
            l.aguada_poli(der, AZUL_MAR, 0.56, difuminar=1, borde_charco=False, multiplicar=0.28)
        else:
            l.aguada_poli(arriba, GRIS_CLARO, 0.65, difuminar=1, borde_charco=False)
            l.aguada_poli(izq, GRIS_MEDIO, 0.65, difuminar=1, borde_charco=False)
            l.aguada_poli(der, GRIS_OSCURO, 0.45, difuminar=1, borde_charco=False)
        l.polilinea(arriba, g * 0.9, color_tinta, cerrada=True, temblor=0.45)
        l.polilinea(izq, g * 0.9, color_tinta, cerrada=True, temblor=0.45)
        l.polilinea(der, g * 0.9, color_tinta, cerrada=True, temblor=0.45)
        l.linea((X(0.30), Y(0.52)), (X(0.41), Y(0.38)), g * 0.6, PAPEL if color_acento else TINTA_SUAVE, alfa=0.75)
        l.linea((X(0.60), Y(0.48)), (X(0.70), Y(0.35)), g * 0.6, PAPEL if color_acento else TINTA_SUAVE, alfa=0.65)


def cartel_pintado(l, cx, cy, w, h, motivo, fondo_color, acento_color):
    """Letrero de madera/lienzo pintado a mano con bordes ligeramente irregulares y esquinas claras."""
    x0, y0, x1, y1 = cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2
    pts = [(x0, y0 + 2), (x1, y0), (x1 - 1, y1), (x0 + 1, y1 - 1)]
    l.aguada_poli([(p[0] + 4, p[1] + 5) for p in pts], SOMBRA, 0.25, difuminar=4, borde_charco=False)
    l.aguada_poli(pts, PAPEL, 0.98, difuminar=1, borde_charco=False, multiplicar=0.05)
    l.aguada_poli(pts, fondo_color, 0.34, difuminar=3, borde_charco=True, multiplicar=0.35)
    l.polilinea(pts, max(2.6, h * 0.036), TINTA, cerrada=True, temblor=0.8)
    dibujar_icono(l, cx, cy, w * 0.84, h * 0.82, motivo, TINTA, acento_color)


def hoja_suelta(l, cx, cy, w, h, motivo, color_tinta=TINTA, color_acento=None, giro=0.0):
    """Hoja de papel rectangular con ligera inclinación (dibujo suelto o papel de lo que busca la gente)."""
    rad = math.radians(giro)
    co, se = math.cos(rad), math.sin(rad)
    hw, hh = w / 2, h / 2
    esquinas = [(-hw, -hh), (hw, -hh), (hw, hh), (-hw, hh)]
    pts = [(cx + ex * co - ey * se, cy + ex * se + ey * co) for ex, ey in esquinas]
    l.aguada_poli([(p[0] + 5, p[1] + 6) for p in pts], SOMBRA, 0.28, difuminar=4, borde_charco=False)
    l.aguada_poli(pts, PAPEL, 0.98, difuminar=1, borde_charco=False, multiplicar=0.04)
    l.polilinea(pts, max(2.2, h * 0.032), TINTA, cerrada=True, temblor=0.7)
    dibujar_icono(l, cx, cy, w * 0.78, h * 0.78, motivo, color_tinta, color_acento)


# ---- Personajes expresivos, Figura de aguada (círculo abierto) y Silueta impresa ----

def nube_pensada(l, cx, cy, w, h, motivo, color_tinta=TINTA, color_acento=None):
    """Lo que alguien busca: una nube con burbujas hacia la cabeza, para no confundirla con el papel que se atrapa."""
    n = 9
    pts = []
    for i in range(n * 4):
        a = 2 * math.pi * i / (n * 4)
        onda = 1.0 + 0.10 * abs(math.sin(a * n / 2))
        pts.append((cx + math.cos(a) * w * 0.60 * onda, cy + math.sin(a) * h * 0.66 * onda))
    l.aguada_poli(pts, PAPEL, 0.96, difuminar=1, borde_charco=False, multiplicar=0.0)
    l.curva(pts, 2.6, TINTA, cerrada=True, temblor=0.4)
    for k, r in ((0.92, 5.5), (1.10, 3.4)):
        c = [(cx + math.cos(a) * r, cy + h * k + math.sin(a) * r) for a in np.linspace(0, 2 * math.pi, 10, endpoint=False)]
        l.curva(c, 2.0, TINTA, cerrada=True, temblor=0.2)
    dibujar_icono(l, cx, cy, w * 0.72, h * 0.72, motivo, color_tinta, color_acento)


def persona_pintada(l, x, y_pies, altura, color_ropa=GRIS_OSCURO, color_detalle=GRIS_MEDIO,
                    gesto="quieto", sombrero="ala", mira=1):
    """Persona pintada con hombros, chaqueta/falda, sombrero y gesto claro (sin ojos caricaturescos)."""
    h = altura
    w = h * 0.26
    cab_y = y_pies - h * 0.86
    r_cab = h * 0.082
    hombro_y = y_pies - h * 0.73
    cintura_y = y_pies - h * 0.43
    rodilla_y = y_pies - h * 0.20

    # Sombra en el suelo.
    l.aguada_elipse(x, y_pies + 2, w * 1.15, h * 0.042, SOMBRA, 0.34, difuminar=5, borde_charco=False)

    # Piernas y zapatos.
    g_p = max(3.2, h * 0.032)
    l.linea((x - w * 0.20, cintura_y + h * 0.14), (x - w * 0.26, y_pies - 3), g_p, TINTA)
    l.linea((x + w * 0.20, cintura_y + h * 0.14), (x + w * 0.28, y_pies - 3), g_p, TINTA)
    l.linea((x - w * 0.30, y_pies - 2), (x - w * 0.10, y_pies - 2), g_p * 0.9, TINTA)
    l.linea((x + w * 0.20, y_pies - 2), (x + w * 0.42, y_pies - 2), g_p * 0.9, TINTA)

    # Prenda principal (chaqueta + falda o abrigo) con silueta humana, no óvalo.
    abrigo = [
        (x - w * 0.44, hombro_y + h * 0.03),
        (x - w * 0.16, hombro_y - h * 0.02),
        (x + w * 0.16, hombro_y - h * 0.02),
        (x + w * 0.44, hombro_y + h * 0.03),
        (x + w * 0.56, rodilla_y),
        (x - w * 0.56, rodilla_y),
    ]
    l.aguada_poli(abrigo, color_ropa, 0.82, difuminar=2, borde_charco=True, multiplicar=0.35)
    l.polilinea(abrigo, max(2.2, h * 0.016), TINTA, cerrada=True, temblor=0.7)

    # Delantal / chaleco / bufanda contrastada.
    delantal = [
        (x - w * 0.24, hombro_y + h * 0.08),
        (x + w * 0.24, hombro_y + h * 0.08),
        (x + w * 0.34, rodilla_y - h * 0.04),
        (x - w * 0.34, rodilla_y - h * 0.04),
    ]
    l.aguada_poli(delantal, color_detalle, 0.72, difuminar=2, borde_charco=False, multiplicar=0.28)
    l.linea((x - w * 0.28, cintura_y), (x + w * 0.28, cintura_y), max(1.8, h * 0.012), TINTA, alfa=0.7)

    # Brazos según gesto.
    g_b = max(2.8, h * 0.022)
    if gesto == "saluda":
        l.polilinea([(x + mira * w * 0.40, hombro_y + h * 0.04),
                     (x + mira * w * 0.82, hombro_y + h * 0.02),
                     (x + mira * w * 1.08, hombro_y - h * 0.06)], g_b, TINTA)
        l.polilinea([(x - mira * w * 0.40, hombro_y + h * 0.04),
                     (x - mira * w * 0.56, cintura_y + h * 0.04)], g_b, TINTA)
    elif gesto == "perdido":
        # Una mano al sombrero/sien y otra abierta hacia los lados.
        l.polilinea([(x + mira * w * 0.40, hombro_y + h * 0.04),
                     (x + mira * w * 0.86, hombro_y - h * 0.06),
                     (x + mira * w * 0.32, cab_y - r_cab * 0.1)], g_b, TINTA)
        l.polilinea([(x - mira * w * 0.40, hombro_y + h * 0.04),
                     (x - mira * w * 0.88, hombro_y + h * 0.16),
                     (x - mira * w * 1.05, hombro_y + h * 0.08)], g_b, TINTA)
    elif gesto == "cesta":
        l.polilinea([(x + mira * w * 0.40, hombro_y + h * 0.04),
                     (x + mira * w * 0.70, cintura_y + h * 0.06)], g_b, TINTA)
        l.polilinea([(x - mira * w * 0.40, hombro_y + h * 0.04),
                     (x - mira * w * 0.52, cintura_y + h * 0.04)], g_b, TINTA)
        cx_c = x + mira * w * 0.80
        cy_c = cintura_y + h * 0.14
        cesta = [(cx_c - w * 0.38, cy_c - h * 0.05), (cx_c + w * 0.38, cy_c - h * 0.05),
                 (cx_c + w * 0.28, cy_c + h * 0.09), (cx_c - w * 0.28, cy_c + h * 0.09)]
        l.aguada_poli(cesta, OCRE if color_ropa != GRIS_OSCURO else GRIS_MEDIO, 0.85, difuminar=1, borde_charco=False, multiplicar=0.25)
        l.polilinea(cesta, max(2.0, h * 0.014), TINTA, cerrada=True)
        l.curva([(cx_c - w * 0.28, cy_c - h * 0.05), (cx_c, cy_c - h * 0.13), (cx_c + w * 0.28, cy_c - h * 0.05)], max(1.8, h * 0.012), TINTA)
    else:
        l.polilinea([(x + mira * w * 0.40, hombro_y + h * 0.04), (x + mira * w * 0.62, cintura_y + h * 0.06)], g_b, TINTA)
        l.polilinea([(x - mira * w * 0.40, hombro_y + h * 0.04), (x - mira * w * 0.60, cintura_y + h * 0.06)], g_b, TINTA)

    # Cuello y cabeza pintada (tono suave, sin rasgos caricaturescos).
    # Un pigmento de la escena, distinto de la ropa: ni cara casi blanca ni color de piel.
    if color_ropa == GRIS_OSCURO:
        tono_cab = GRIS_MEDIO
    else:
        tono_cab = next(c for c in (AMBAR, TURQUESA, CORAL) if c not in (color_ropa, color_detalle) and not (c == AMBAR and OCRE in (color_ropa, color_detalle)))
    l.aguada_elipse(x, cab_y, r_cab * 0.95, r_cab * 1.05, tono_cab, 0.94, difuminar=1, borde_charco=False, multiplicar=0.10)
    pts_cab = [(x + math.cos(a) * r_cab * 0.95, cab_y + math.sin(a) * r_cab * 1.05) for a in np.linspace(0, 2 * math.pi, 18, endpoint=False)]
    l.curva(pts_cab, max(2.0, h * 0.015), TINTA, cerrada=True, temblor=0.45)

    # Sombrero.
    if sombrero == "ala":
        copa = [(x - r_cab * 1.05, cab_y - r_cab * 0.35), (x - r_cab * 0.80, cab_y - r_cab * 1.32),
                (x + r_cab * 0.80, cab_y - r_cab * 1.32), (x + r_cab * 1.05, cab_y - r_cab * 0.35)]
        l.aguada_poli(copa, color_detalle, 0.92, difuminar=1, borde_charco=False, multiplicar=0.25)
        l.polilinea(copa, max(2.0, h * 0.015), TINTA, cerrada=True, temblor=0.5)
        l.linea((x - r_cab * 1.95, cab_y - r_cab * 0.34), (x + r_cab * 1.95, cab_y - r_cab * 0.34), max(2.8, h * 0.022), TINTA)
    elif sombrero == "panuelo":
        pan = [(x - r_cab * 1.10, cab_y - r_cab * 0.15), (x - r_cab * 0.55, cab_y - r_cab * 1.35),
               (x + r_cab * 0.65, cab_y - r_cab * 1.25), (x + r_cab * 1.10, cab_y - r_cab * 0.15)]
        l.aguada_poli(pan, color_detalle, 0.92, difuminar=1, borde_charco=False, multiplicar=0.22)
        l.polilinea(pan, max(2.0, h * 0.015), TINTA, cerrada=True, temblor=0.5)
    elif sombrero == "gorra":
        gor = [(x - r_cab * 1.05, cab_y - r_cab * 0.28), (x - r_cab * 0.78, cab_y - r_cab * 1.08),
               (x + r_cab * 0.78, cab_y - r_cab * 1.05), (x + r_cab * 1.08, cab_y - r_cab * 0.28)]
        l.aguada_poli(gor, color_ropa, 0.92, difuminar=1, borde_charco=False, multiplicar=0.25)
        l.polilinea(gor, max(2.0, h * 0.015), TINTA, cerrada=True, temblor=0.5)
        l.linea((x - r_cab * 1.0, cab_y - r_cab * 0.28), (x + mira * r_cab * 1.75, cab_y - r_cab * 0.20), max(2.6, h * 0.02), TINTA)


def figura_eterea(l, x, y_pies, altura, mira=1, mano_destino=None):
    """La protagonista tal como vive en el juego: velo de aguada suave, halo luminoso y círculo ABIERTO."""
    h = altura
    cab_y = y_pies - h * 0.85
    r_cab = h * 0.105
    hombro_y = y_pies - h * 0.72

    # Sombra tenue.
    l.aguada_elipse(x - mira * h * 0.03, y_pies + 2, h * 0.15, h * 0.032, SOMBRA, 0.24, difuminar=8, borde_charco=False)

    # Velo traslúcido en tres capas (cuerpo de aguada + pliegues suaves de tinta).
    velo_ext = [
        (x - h * 0.048, hombro_y),
        (x + h * 0.048, hombro_y),
        (x + h * 0.165 - mira * h * 0.03, y_pies - h * 0.02),
        (x - h * 0.175 - mira * h * 0.05, y_pies - h * 0.01),
    ]
    l.aguada_poli(velo_ext, (166, 165, 162), 0.56, difuminar=9, borde_charco=True, multiplicar=0.35)
    velo_luz = [
        (x - h * 0.030, hombro_y + h * 0.02),
        (x + h * 0.030, hombro_y + h * 0.02),
        (x + h * 0.085 - mira * h * 0.02, y_pies - h * 0.06),
        (x - h * 0.090 - mira * h * 0.03, y_pies - h * 0.06),
    ]
    l.aguada_poli(velo_luz, PAPEL, 0.65, difuminar=6, borde_charco=False, multiplicar=0.05)

    # Pliegues curvos suaves del manto (sin líneas rígidas).
    l.curva([(x - h * 0.042, hombro_y + 2), (x - h * 0.11 - mira * h * 0.02, y_pies - h * 0.35),
             (x - h * 0.165 - mira * h * 0.05, y_pies - h * 0.06)], max(2.4, h * 0.014), TINTA, alfa=0.76)
    l.curva([(x + h * 0.042, hombro_y + 2), (x + h * 0.09 - mira * h * 0.01, y_pies - h * 0.36),
             (x + h * 0.145 - mira * h * 0.03, y_pies - h * 0.09)], max(2.4, h * 0.014), TINTA, alfa=0.72)
    l.curva([(x, hombro_y + h * 0.06), (x - mira * h * 0.02, y_pies - h * 0.32),
             (x - mira * h * 0.05, y_pies - h * 0.10)], max(1.6, h * 0.009), TINTA_SUAVE, alfa=0.45)

    # Halo claro y cabeza con CÍRCULO ABIERTO (abierto hacia delante/abajo, nunca cerrado).
    l.aguada_elipse(x, cab_y, r_cab * 1.18, r_cab * 1.18, PAPEL, 0.90, difuminar=7, borde_charco=False, multiplicar=0.0)
    # Arco con grosor variable de pincel, claramente abierto.
    inicio = math.radians(48 if mira > 0 else 132)
    fin = math.radians(325 if mira > 0 else 412)
    arco = [(x + math.cos(a) * r_cab, cab_y + math.sin(a) * r_cab) for a in np.linspace(inicio, fin, 30)]
    l.curva(arco, max(4.8, h * 0.028), TINTA, alfa=0.96, cerrada=False, temblor=0.5)
    # Sombra aguada exterior al arco (como en el shader de la figura).
    arco_halo = [(x + math.cos(a) * (r_cab * 1.10), cab_y + math.sin(a) * (r_cab * 1.10)) for a in np.linspace(inicio + 0.15, fin - 0.15, 22)]
    l.curva(arco_halo, max(3.2, h * 0.018), TINTA_SUAVE, alfa=0.35, cerrada=False, temblor=0.8)

    # Brazo único grácil extendido.
    mano = mano_destino or (x + mira * h * 0.28, hombro_y + h * 0.14)
    codo = (x + mira * h * 0.14, hombro_y + h * 0.09)
    l.curva([(x + mira * h * 0.035, hombro_y + h * 0.03), codo, mano], max(3.2, h * 0.018), TINTA, alfa=0.92)
    return mano


def silueta_impresa(l, x, y_pies, altura, mira=-1):
    """La Silueta rival: plana, de perfil, en las cuatro tintas de Le Catalogue y círculo CERRADO."""
    h = altura
    img = l.capa_dibujo().convert("RGBA")
    d = ImageDraw.Draw(img)
    r_cab = h * 0.112
    cab_y = y_pies - h * 0.84
    hom_y = y_pies - h * 0.68

    # Cuerpo negro plano recortado.
    cuerpo = [(x - h * 0.08, hom_y), (x + h * 0.09, hom_y), (x + h * 0.12, y_pies - h * 0.32), (x - h * 0.10, y_pies - h * 0.32)]
    d.polygon(cuerpo, fill=(*NEGRO_IMP, 255))
    # Delantal carmín con rayas crema verticales (eco directo de La Marchande).
    falda = [(x - h * 0.10, y_pies - h * 0.34), (x + h * 0.12, y_pies - h * 0.34),
             (x + h * 0.14, y_pies - h * 0.15), (x - h * 0.12, y_pies - h * 0.15)]
    d.polygon(falda, fill=(*CARMIN, 255), outline=NEGRO_IMP)
    for k in range(-2, 3):
        rx = x + k * h * 0.042
        d.line([(rx, y_pies - h * 0.33), (rx, y_pies - h * 0.16)], fill=CREMA, width=max(2, round(h * 0.010)))
    # Piernas rígidas caminando de perfil.
    gp = max(4, round(h * 0.034))
    d.line([(x - h * 0.02, y_pies - h * 0.15), (x - h * 0.08, y_pies)], fill=NEGRO_IMP, width=gp)
    d.line([(x + h * 0.04, y_pies - h * 0.15), (x + h * 0.10, y_pies)], fill=NEGRO_IMP, width=gp)
    # Brazo estirado.
    mano_x = x + mira * h * 0.27
    mano_y = hom_y + h * 0.10
    d.line([(x + mira * h * 0.04, hom_y + h * 0.06), (mano_x, mano_y)], fill=NEGRO_IMP, width=max(4, round(h * 0.028)))
    # Cabeza con CÍRCULO CERRADO carmín y mostaza.
    g_aro = max(4, round(r_cab * 0.34))
    d.ellipse([x - r_cab, cab_y - r_cab, x + r_cab, cab_y + r_cab], fill=CARMIN, outline=NEGRO_IMP, width=2)
    d.ellipse([x - r_cab + g_aro, cab_y - r_cab + g_aro, x + r_cab - g_aro, cab_y + r_cab - g_aro], fill=MOSTAZA, outline=NEGRO_IMP, width=2)
    l.aplicar_dibujo(img.convert("RGB"))
    return (mano_x, mano_y)


# ---- Arquitectura del Mercado de Hierro (arcos con celosía, columnas, luz y puestos) ----

def arco_celosia(l, x0, x1, y_base_col, y_arranque, y_cima, grosor, color, alfa=0.92):
    """Un arco de hierro del mercado con columnas y celosía metálica en cruz."""
    xm = (x0 + x1) * 0.5
    # Columnas con basa y capitel.
    l.linea((x0, y_arranque), (x0, y_base_col), grosor * 1.45, color, alfa)
    l.linea((x1, y_arranque), (x1, y_base_col), grosor * 1.45, color, alfa)
    bw = grosor * 3.0
    l.aguada_poli([(x0 - bw, y_base_col), (x0 + bw, y_base_col), (x0 + bw * 0.65, y_base_col - bw * 2.2), (x0 - bw * 0.65, y_base_col - bw * 2.2)], color, alfa * 0.85, difuminar=0, borde_charco=False)
    l.aguada_poli([(x1 - bw, y_base_col), (x1 + bw, y_base_col), (x1 + bw * 0.65, y_base_col - bw * 2.2), (x1 - bw * 0.65, y_base_col - bw * 2.2)], color, alfa * 0.85, difuminar=0, borde_charco=False)

    # Doble cordón del arco (superior e inferior) + celosía de barras diagonales.
    h_cel = max(14.0, (x1 - x0) * 0.032)
    sup = curva_catmull([(x0, y_arranque), (xm, y_cima), (x1, y_arranque)], False, 14)
    inf = curva_catmull([(x0, y_arranque + h_cel), (xm, y_cima + h_cel), (x1, y_arranque + h_cel)], False, 14)
    l._estampar_trazo_puntos(sup, grosor, color, alfa, 0.5, variacion_punta=False)
    l._estampar_trazo_puntos(inf, grosor * 0.8, color, alfa, 0.5, variacion_punta=False)
    pasos_cel = 12
    for k in range(pasos_cel):
        i0 = int(k * (len(sup) - 1) / pasos_cel)
        i1 = int((k + 1) * (len(sup) - 1) / pasos_cel)
        l.linea(sup[i0], inf[i1], max(1.2, grosor * 0.42), color, alfa * 0.78, temblor=0.3)
        l.linea(inf[i0], sup[i1], max(1.2, grosor * 0.42), color, alfa * 0.78, temblor=0.3)


def fondo_mercado(l, con_color, puerta_abierta=False):
    w, h = l.w, l.h
    hor = h * 0.48

    # Cielo y suelo con bandas diagonales de luz matinal (como en el juego real).
    if con_color:
        l.aguada_rect(0, 0, w, hor, (176, 208, 226), 0.36, difuminar=16, borde_charco=False, multiplicar=0.20)
        l.aguada_elipse(w * 0.50, hor * 0.75, w * 0.36, h * 0.24, (248, 220, 158), 0.42, difuminar=28, borde_charco=False, multiplicar=0.15)
        l.aguada_rect(0, hor, w, h, (216, 208, 192), 0.36, difuminar=10, borde_charco=False)
    else:
        l.aguada_rect(0, 0, w, hor, GRIS_CLARO, 0.40, difuminar=14, borde_charco=False)
        l.aguada_rect(0, hor, w, h, GRIS_MEDIO, 0.34, difuminar=8, borde_charco=False)

    # Franjas diagonales de luz y sombra sobre el pavimento (eco directo de ayuda_1.png).
    l.aguada_poli([(w * 0.24, hor + 18), (w * 0.76, hor + 18), (w * 0.90, hor + h * 0.14), (w * 0.10, hor + h * 0.14)],
                  PAPEL, 0.52, difuminar=6, borde_charco=False, multiplicar=0.0)
    l.aguada_poli([(w * 0.06, hor + h * 0.16), (w * 0.94, hor + h * 0.16), (w * 0.98, hor + h * 0.26), (w * 0.02, hor + h * 0.26)],
                  SOMBRA, 0.24, difuminar=8, borde_charco=False)

    # Puerta de hierro al fondo (con dintel recto y barrotes verticales nítidos).
    px0, px1 = w * 0.41, w * 0.59
    py0, py1 = hor - h * 0.15, hor + h * 0.025
    l.aguada_rect(px0 - 6, py0 - 18, px1 + 6, py0, TINTA_SUAVE, 0.75, difuminar=1, borde_charco=False)
    l.rect(px0, py0, px1, py1, 3.0, TINTA_SUAVE)
    if puerta_abierta:
        # Hojas abiertas hacia afuera dejando ver luz cálida.
        l.aguada_rect(px0 + 6, py0 + 4, px1 - 6, py1, (246, 224, 174), 0.65, difuminar=8, borde_charco=False, multiplicar=0.10)
        l.rect(px0 - 24, py0 + 2, px0, py1, 2.4, TINTA_SUAVE)
        l.rect(px1, py0 + 2, px1 + 24, py1, 2.4, TINTA_SUAVE)
    else:
        for k in range(1, 9):
            bx = px0 + (px1 - px0) * k / 9
            l.linea((bx, py0), (bx, py1), 1.8, TINTA_SUAVE)
        l.linea((px0, (py0 + py1) * 0.52), (px1, (py0 + py1) * 0.52), 2.2, TINTA_SUAVE)

    # Tres arcos metálicos en perspectiva.
    arco_celosia(l, w * 0.30, w * 0.70, hor + h * 0.06, h * 0.26, h * 0.18, 2.2, TINTA_SUAVE, 0.72)
    arco_celosia(l, w * 0.17, w * 0.83, hor + h * 0.15, h * 0.18, h * 0.08, 3.2, TINTA, 0.85)
    arco_celosia(l, w * 0.04, w * 0.96, hor + h * 0.27, h * 0.10, h * 0.01, 4.4, TINTA, 0.95)

    # Líneas de fuga del suelo.
    for dx in (-0.36, -0.18, 0.0, 0.18, 0.36):
        l.linea((w * (0.5 + dx * 0.20), hor + 10), (w * (0.5 + dx * 1.28), h * 0.82), 1.4, TINTA_SUAVE, alfa=0.32)


def puesto_mercado(l, cx, y_base, w, h_puesto, con_color, motivo, fondo_c, acento_c, con_impreso=False):
    """Un puesto de madera del mercado con mostrador recto, mercancía, toldo y letrero."""
    x0, x1 = cx - w / 2, cx + w / 2
    y_most = y_base - h_puesto * 0.36
    y_toldo = y_base - h_puesto * 0.96

    if con_color:
        l.aguada_elipse(cx, y_base - h_puesto * 0.32, w * 0.82, h_puesto * 0.68, fondo_c, 0.30, difuminar=24, multiplicar=0.30)

    # Sombra bajo el mostrador.
    l.aguada_poli([(x0 - 8, y_base), (x1 + 8, y_base), (x1 + 14, y_base + 14), (x0 - 14, y_base + 14)],
                  SOMBRA, 0.36, difuminar=6, borde_charco=False)

    # Mostrador de madera con tablas y patas.
    mostr = [(x0 + 4, y_most), (x1 - 4, y_most), (x1, y_base), (x0, y_base)]
    l.aguada_poli(mostr, fondo_c if con_color else GRIS_MEDIO, 0.72 if con_color else 0.65, difuminar=2, multiplicar=0.38)
    l.aguada_rect(x0 - 2, y_most - 8, x1 + 2, y_most + 6, acento_c if con_color else GRIS_OSCURO, 0.55, difuminar=1, borde_charco=False)
    l.polilinea(mostr, 2.8, TINTA, cerrada=True, temblor=0.7)
    l.rect(x0 - 2, y_most - 8, x1 + 2, y_most + 6, 2.4, TINTA)
    l.linea((x0 + 8, (y_most + y_base) * 0.5), (x1 - 8, (y_most + y_base) * 0.5), 1.6, TINTA_SUAVE, alfa=0.55)
    l.achurado(x0 + 18, y_most + 10, x1 - 14, y_base - 6, paso=28, grosor=1.3, alfa=0.30)

    # Pequeña mercancía sobre el mostrador según el oficio.
    ym = y_most - 12
    for k in range(3):
        mx = x0 + w * (0.24 + k * 0.25)
        l.aguada_rect(mx - 16, ym - 14, mx + 16, ym + 4, acento_c if con_color else GRIS_OSCURO, 0.65, difuminar=1, borde_charco=False)
        l.rect(mx - 16, ym - 14, mx + 16, ym + 4, 1.8, TINTA)

    # Postes metálicos del puesto.
    l.linea((x0 + 10, y_toldo + 14), (x0 + 10, y_most - 6), 3.0, TINTA)
    l.linea((x1 - 10, y_toldo + 14), (x1 - 10, y_most - 6), 3.0, TINTA)

    # Toldo inclinado con franjas.
    toldo = [(x0 - 12, y_toldo + 22), (x0 + 10, y_toldo), (x1 - 10, y_toldo), (x1 + 12, y_toldo + 22)]
    l.aguada_poli(toldo, acento_c if con_color else GRIS_OSCURO, 0.66, difuminar=2, multiplicar=0.32)
    l.polilinea(toldo, 2.6, TINTA, cerrada=True, temblor=0.7)

    # Letrero principal colgado bajo el toldo.
    ly = y_toldo + h_puesto * 0.27
    lw, lh = w * 0.86, h_puesto * 0.34
    if con_impreso:
        l.impreso_poisson(cx, ly, lw, lh, "POISSON")
    else:
        cartel_pintado(l, cx, ly, lw, lh, motivo, fondo_c, acento_c)


# ---- Las cuatro viñetas de inicio (1600 x 900) ----

def generar_vineta_1():
    l = PapelPintado(1600, 900, semilla=101)
    fondo_mercado(l, con_color=True)

    # Cuatro puestos bien separados y con identidad cromática y gráfica propia.
    puesto_mercado(l, 455, 535, 228, 212, True, "pescado-en-agua", AZUL_MAR, VERDE_MAR)
    puesto_mercado(l, 1145, 535, 228, 212, True, "sarten", NARANJA, CORAL)
    puesto_mercado(l, 235, 650, 320, 290, True, "pescado-tendido", OCRE, CORAL)
    puesto_mercado(l, 1365, 650, 320, 290, True, "bloque", HIELO, TURQUESA)

    # Gente conversando y comprando en cada puesto.
    persona_pintada(l, 565, 560, 146, AZUL_MAR, TURQUESA, gesto="saluda", sombrero="gorra", mira=-1)
    persona_pintada(l, 1030, 560, 144, CORAL, OCRE, gesto="cesta", sombrero="panuelo", mira=1)
    persona_pintada(l, 445, 668, 184, VERDE_MAR, OCRE, gesto="saluda", sombrero="ala", mira=-1)
    persona_pintada(l, 1155, 668, 180, TURQUESA, HIELO, gesto="cesta", sombrero="panuelo", mira=1)
    persona_pintada(l, 792, 622, 160, OCRE, CORAL, gesto="saluda", sombrero="ala", mira=1)

    l.velo_papel_inferior(674, 730)
    l.guardar(SALIDA_VINETAS / "vineta_1.png")


def generar_vineta_2():
    l = PapelPintado(1600, 900, semilla=202)
    fondo_mercado(l, con_color=False)

    # Los mismos cuatro puestos, ahora en gris y con la misma etiqueta plana POISSON.
    puesto_mercado(l, 455, 535, 228, 212, False, "pescado-en-agua", GRIS_MEDIO, GRIS_OSCURO, con_impreso=True)
    puesto_mercado(l, 1145, 535, 228, 212, False, "sarten", GRIS_MEDIO, GRIS_OSCURO, con_impreso=True)
    puesto_mercado(l, 235, 650, 320, 290, False, "pescado-tendido", GRIS_MEDIO, GRIS_OSCURO, con_impreso=True)
    puesto_mercado(l, 1365, 650, 320, 290, False, "bloque", GRIS_MEDIO, GRIS_OSCURO, con_impreso=True)

    # Gente gris perdida, cada persona con el papel del dibujo que busca.
    perdidos = [
        (560, 632, 168, "pescado-tendido", "ala", -1, -4.0),
        (748, 652, 178, "sarten", "panuelo", 1, 3.0),
        (945, 636, 172, "bloque", "gorra", -1, -3.0),
        (665, 550, 134, "pescado-en-agua", "panuelo", 1, 2.0),
    ]
    for px, py, alt, mot, somb, mira, giro in perdidos:
        persona_pintada(l, px, py, alt, GRIS_OSCURO, GRIS_CLARO, gesto="perdido", sombrero=somb, mira=mira)
        nube_pensada(l, px, py - alt - 48, 86, 62, mot, TINTA, GRIS_OSCURO)

    # La Silueta impresa al frente derecho con una etiqueta POISSON en la mano.
    mano_sil = silueta_impresa(l, 1140, 668, 192, mira=-1)
    l.impreso_poisson(mano_sil[0] - 26, mano_sil[1] + 4, 88, 46, "POISSON", inclinacion=-10)

    l.velo_papel_inferior(674, 730)
    l.guardar(SALIDA_VINETAS / "vineta_2.png")


def generar_vineta_3():
    l = PapelPintado(1600, 900, semilla=303)
    # Nave en grisalla con luz diagonal y arcos de hierro al fondo.
    l.aguada_rect(0, 0, 1600, 440, GRIS_CLARO, 0.34, difuminar=16, borde_charco=False)
    l.aguada_rect(0, 440, 1600, 900, GRIS_MEDIO, 0.30, difuminar=10, borde_charco=False)
    l.aguada_poli([(200, 440), (1380, 440), (1540, 635), (80, 635)], PAPEL, 0.44, difuminar=10, borde_charco=False, multiplicar=0.0)
    arco_celosia(l, 60, 1540, 635, 110, 22, 3.6, TINTA_SUAVE, 0.58)
    l.linea((530, 65), (530, 520), 2.4, TINTA_SUAVE, 0.45)
    l.linea((1060, 65), (1060, 520), 2.4, TINTA_SUAVE, 0.45)

    # Puesto a la derecha con etiqueta impresa POISSON esperando su dibujo.
    puesto_mercado(l, 1325, 642, 350, 325, False, "sarten", GRIS_MEDIO, GRIS_OSCURO, con_impreso=True)

    # Caja de madera en el suelo con otro dibujo suelto esperando.
    l.aguada_rect(635, 558, 758, 638, GRIS_MEDIO, 0.65, difuminar=2)
    l.rect(635, 558, 758, 638, 2.8, TINTA)
    l.linea((635, 598), (758, 598), 1.8, TINTA_SUAVE)
    hoja_suelta(l, 696, 536, 108, 80, "bloque", TINTA, HIELO, giro=5.0)

    # La figura a la izquierda lanzando su línea de tinta en arco dinámico.
    mano = figura_eterea(l, 345, 668, 355, mira=1, mano_destino=(458, 456))

    # Latigazo de la línea de tinta atrapando el dibujo de la sartén en vuelo.
    l.curva([mano, (585, 442), (735, 376), (865, 310), (940, 316)], 6.4, TINTA, alfa=0.97)
    # Ráfagas suaves de viento.
    l.curva([(640, 232), (770, 210), (885, 224)], 2.2, TINTA_SUAVE, alfa=0.45)
    l.curva([(685, 424), (825, 405), (945, 412)], 2.0, TINTA_SUAVE, alfa=0.38)
    # Dibujo atrapado rodeado por la lazada de tinta.
    hoja_suelta(l, 975, 312, 182, 134, "sarten", TINTA, NARANJA, giro=-7.0)
    l.curva([(884, 344), (915, 238), (1068, 248), (1062, 372), (924, 382)], 4.2, TINTA, alfa=0.86)

    l.velo_papel_inferior(674, 730)
    l.guardar(SALIDA_VINETAS / "vineta_3.png")


def generar_vineta_4():
    l = PapelPintado(1600, 900, semilla=404)

    # Cielo abierto del puerto sobre los cinco barrios.
    l.aguada_rect(0, 0, 1600, 368, (186, 212, 228), 0.36, difuminar=18, borde_charco=False, multiplicar=0.18)
    l.aguada_elipse(800, 245, 580, 160, (246, 220, 174), 0.34, difuminar=32, borde_charco=False, multiplicar=0.12)

    hor = 368
    # 1. Mercado de Hierro (bóveda con celosía y columnas).
    l.aguada_poli([(72, hor), (72, 274), (205, 232), (338, 274), (338, hor)], OCRE, 0.30, difuminar=8)
    arco_celosia(l, 80, 330, hor, 278, 236, 2.2, TINTA_SUAVE, 0.78)

    # 2. Almacenes del muelle (tejado a dos aguas, cajas y grúa de celosía).
    l.aguada_poli([(362, hor), (362, 286), (470, 244), (578, 286), (578, hor)], TIERRA, 0.28, difuminar=8)
    l.polilinea([(366, hor), (366, 288), (470, 246), (574, 288), (574, hor)], 2.4, TINTA_SUAVE, 0.80)
    l.rect(412, 316, 456, hor, 1.8, TINTA_SUAVE, 0.70)
    l.rect(486, 316, 530, hor, 1.8, TINTA_SUAVE, 0.70)
    # Grúa portuaria.
    l.linea((552, 288), (598, 176), 3.0, TINTA_SUAVE, 0.85)
    l.linea((564, 288), (602, 184), 2.0, TINTA_SUAVE, 0.75)
    l.linea((598, 176), (656, 200), 2.6, TINTA_SUAVE, 0.85)
    l.linea((640, 194), (640, 268), 1.6, TINTA_SUAVE, 0.80)

    # 3. El Pasaje (galería acristalada con arco alto y ventanales).
    l.aguada_poli([(664, hor), (664, 258), (795, 204), (926, 258), (926, hor)], CORAL, 0.26, difuminar=8)
    l.linea((668, hor), (668, 260), 2.4, TINTA_SUAVE, 0.80)
    l.linea((922, hor), (922, 260), 2.4, TINTA_SUAVE, 0.80)
    l.curva([(668, 260), (795, 206), (922, 260)], 2.6, TINTA_SUAVE, 0.82)
    for gx in (718, 768, 822, 872):
        l.linea((gx, 248), (gx, hor), 1.5, TINTA_SUAVE, 0.55)

    # 4. Ciudad Alta (fachada en terraza con cúpula de la Biblioteca).
    l.aguada_poli([(954, hor), (954, 264), (1055, 264), (1110, 194), (1165, 264), (1266, 264), (1266, hor)], ORO, 0.30, difuminar=8)
    l.polilinea([(958, hor), (958, 268), (1058, 268), (1058, 246), (1162, 246), (1162, 268), (1262, 268), (1262, hor)], 2.4, TINTA_SUAVE, 0.82)
    l.curva([(1062, 246), (1110, 192), (1158, 246)], 2.6, TINTA_SUAVE, 0.85)
    for colx in (990, 1024, 1196, 1230):
        l.linea((colx, 268), (colx, hor), 1.8, TINTA_SUAVE, 0.65)

    # 5. Barrio Viejo (casas con tejados a dos aguas, guirnalda y media luna nocturna).
    l.aguada_rect(1284, 212, 1538, hor, NOCHE, 0.32, difuminar=10)
    casas = [(1292, hor), (1292, 262), (1345, 224), (1398, 262), (1398, 246), (1458, 212), (1522, 250), (1522, hor)]
    l.polilinea(casas, 2.5, TINTA_SUAVE, 0.86)
    l.rect(1324, 294, 1364, 336, 1.8, TINTA_SUAVE, 0.72)
    l.rect(1436, 280, 1480, 326, 1.8, TINTA_SUAVE, 0.72)
    l.aguada_rect(1326, 296, 1362, 334, AMBAR, 0.70, difuminar=2, borde_charco=False, multiplicar=0.15)
    l.aguada_rect(1438, 282, 1478, 324, AMBAR, 0.72, difuminar=2, borde_charco=False, multiplicar=0.15)
    # Media luna luminosa.
    l.aguada_elipse(1476, 154, 24, 24, (248, 238, 186), 0.78, difuminar=4, borde_charco=False, multiplicar=0.05)
    l.curva([(1486, 134), (1462, 148), (1462, 162), (1486, 174)], 2.2, TINTA_SUAVE, 0.65)
    # Línea del muelle/horizonte.
    l.linea((40, hor), (1560, hor), 2.4, TINTA_SUAVE, 0.70)

    # Suelo y gran floración de acuarela que se extiende desde el puesto y las dos personas.
    l.aguada_rect(0, hor, 1600, 900, GRIS_CLARO, 0.34, difuminar=8, borde_charco=False)
    l.aguada_elipse(785, 558, 490, 220, TURQUESA, 0.34, difuminar=30, multiplicar=0.25)
    l.aguada_elipse(665, 536, 350, 188, OCRE, 0.38, difuminar=26, multiplicar=0.24)
    l.aguada_elipse(930, 548, 320, 178, CORAL, 0.30, difuminar=26, multiplicar=0.25)
    l.aguada_elipse(790, 622, 410, 110, AZUL_MAR, 0.26, difuminar=24, multiplicar=0.28)

    # Puesto pintado en primer plano central.
    puesto_mercado(l, 790, 646, 430, 298, True, "pez-salto", TURQUESA, NARANJA)

    # Dos personas entendiéndose frente al letrero pintado.
    persona_pintada(l, 618, 668, 206, AZUL_MAR, OCRE, gesto="saluda", sombrero="panuelo", mira=1)
    persona_pintada(l, 962, 668, 204, CORAL, TURQUESA, gesto="cesta", sombrero="ala", mira=-1)

    # La figura mirando a un costado, dejando que el color corra por la ciudad.
    figura_eterea(l, 268, 662, 245, mira=1)

    l.velo_papel_inferior(674, 730)
    l.guardar(SALIDA_VINETAS / "vineta_4.png")


# ---- Las cuatro viñetas de «Cómo se juega» (1024 x 512) ----

def generar_ayuda_1():
    l = PapelPintado(1024, 512, semilla=501)
    fondo_mercado(l, con_color=False)
    puesto_mercado(l, 228, 456, 296, 276, False, "bloque", GRIS_MEDIO, GRIS_OSCURO, con_impreso=True)
    puesto_mercado(l, 796, 456, 296, 276, False, "sarten", GRIS_MEDIO, GRIS_OSCURO, con_impreso=True)
    persona_pintada(l, 512, 468, 204, GRIS_OSCURO, GRIS_CLARO, gesto="perdido", sombrero="ala", mira=-1)
    nube_pensada(l, 512, 178, 116, 86, "bloque", TINTA, GRIS_OSCURO)
    l.guardar(SALIDA_AYUDA / "ayuda_1.png")


def generar_ayuda_2():
    l = PapelPintado(1024, 512, semilla=502)
    l.aguada_rect(0, 0, 1024, 256, GRIS_CLARO, 0.34, difuminar=14, borde_charco=False)
    l.aguada_rect(0, 256, 1024, 512, GRIS_MEDIO, 0.30, difuminar=8, borde_charco=False)
    arco_celosia(l, 36, 988, 430, 82, 16, 3.0, TINTA_SUAVE, 0.56)
    mano = figura_eterea(l, 252, 472, 316, mira=1, mano_destino=(355, 290))
    l.curva([mano, (480, 272), (602, 218), (696, 204)], 5.6, TINTA, alfa=0.97)
    hoja_suelta(l, 756, 204, 174, 128, "sarten", TINTA, NARANJA, giro=-7.0)
    l.curva([(668, 238), (698, 134), (842, 146), (836, 260), (702, 268)], 4.0, TINTA, alfa=0.86)
    l.curva([(495, 136), (608, 120), (682, 134)], 2.2, TINTA_SUAVE, alfa=0.45)
    l.guardar(SALIDA_AYUDA / "ayuda_2.png")


def generar_ayuda_3():
    l = PapelPintado(1024, 512, semilla=503)
    l.aguada_rect(0, 0, 1024, 255, (186, 212, 226), 0.34, difuminar=14, borde_charco=False, multiplicar=0.20)
    l.aguada_rect(0, 255, 1024, 512, GRIS_CLARO, 0.30, difuminar=8, borde_charco=False)
    l.aguada_elipse(615, 315, 320, 190, OCRE, 0.38, difuminar=26, multiplicar=0.25)
    l.aguada_elipse(720, 345, 250, 155, TURQUESA, 0.32, difuminar=24, multiplicar=0.25)
    puesto_mercado(l, 632, 456, 344, 296, True, "pescado-tendido", OCRE, CORAL)
    mano = figura_eterea(l, 232, 466, 286, mira=1, mano_destino=(332, 292))
    l.curva([mano, (424, 256), (484, 228)], 4.8, TINTA, alfa=0.94)
    persona_pintada(l, 888, 468, 192, AZUL_MAR, OCRE, gesto="saluda", sombrero="panuelo", mira=-1)
    nube_pensada(l, 888, 200, 90, 66, "pescado-tendido", TINTA, CORAL)
    l.guardar(SALIDA_AYUDA / "ayuda_3.png")


def generar_ayuda_4():
    l = PapelPintado(1024, 512, semilla=504)
    fondo_mercado(l, con_color=False, puerta_abierta=True)
    puesto_mercado(l, 832, 458, 272, 266, False, "bloque", GRIS_MEDIO, GRIS_OSCURO, con_impreso=True)
    mano_fig = figura_eterea(l, 224, 472, 296, mira=1, mano_destino=(326, 298))
    mano_sil = silueta_impresa(l, 616, 468, 252, mira=-1)
    # La línea tira de las hojas impresas que lleva la Silueta.
    l.curva([mano_fig, (426, 300), (512, 278), (546, 256)], 5.2, TINTA, alfa=0.96)
    l.impreso_poisson(524, 234, 82, 44, "POISSON", inclinacion=-24)
    l.impreso_poisson(462, 168, 76, 40, "POISSON", inclinacion=18)
    l.impreso_poisson(mano_sil[0] + 6, mano_sil[1] + 22, 80, 42, "POISSON", inclinacion=-6)
    l.guardar(SALIDA_AYUDA / "ayuda_4.png")


def main():
    global IDIOMA
    for IDIOMA in ("es", "en"):
        for generar in (generar_vineta_2, generar_vineta_3, generar_ayuda_1, generar_ayuda_4):
            generar()
    IDIOMA = "fr"
    generar_vineta_1()
    generar_vineta_2()
    generar_vineta_3()
    generar_vineta_4()
    generar_ayuda_1()
    generar_ayuda_2()
    generar_ayuda_3()
    generar_ayuda_4()
    print("Viñetas generadas en:", SALIDA_VINETAS, "y", SALIDA_AYUDA)


if __name__ == "__main__":
    main()
