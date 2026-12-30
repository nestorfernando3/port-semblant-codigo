"""Genera los efectos breves del juego del Mercado de Hierro en WAV mono a 48 kHz.

Incluye los 5 sonidos originales del juego (atrapar, colgar, arrugar, contenta, hojas),
los 8 sonidos propios de cada familia tirable y los efectos de búsquedas y sorpresas.
"""

from __future__ import annotations

import os
import sys

import numpy as np

RAIZ_SONIDO = os.path.dirname(os.path.abspath(__file__))
if RAIZ_SONIDO not in sys.path:
    sys.path.insert(0, RAIZ_SONIDO)

from nucleo import FS, guardar_wav, normalizar_sonoridad, pasa_altos, pasa_banda, pasa_bajos

SALIDA = os.path.abspath(os.path.join(RAIZ_SONIDO, "..", "..", "Assets", "PortSemblant", "Sonido", "Mercado"))


def envolvente_exp(t: np.ndarray, ataque: float, decaimiento: float) -> np.ndarray:
    a = np.clip(t / max(ataque, 1e-4), 0.0, 1.0)
    d = np.exp(-np.maximum(t - ataque, 0.0) / max(decaimiento, 1e-4))
    return a * d


def sfx_atrapar(rng: np.random.Generator) -> np.ndarray:
    """Chasquido de papel al atrapar un dibujo con el hilo de tinta."""
    dur = 0.28
    n = int(FS * dur)
    t = np.arange(n) / FS
    ruido = rng.standard_normal(n)
    aire = pasa_banda(ruido, 700.0, 3400.0) * envolvente_exp(t, 0.018, 0.055)
    t_papel = np.maximum(t - 0.045, 0.0)
    papel = pasa_banda(rng.standard_normal(n), 1800.0, 6200.0) * (t >= 0.045) * envolvente_exp(t_papel, 0.004, 0.032)
    cuerda = np.sin(2.0 * np.pi * (290.0 + 380.0 * np.exp(-t * 14.0)) * t) * envolvente_exp(t, 0.005, 0.060) * 0.35
    x = aire * 0.65 + papel * 0.95 + cuerda
    return normalizar_sonoridad(x, objetivo_rms_db=-19.0, pico_max=0.72, usar_activo=True)


def sfx_colgar(rng: np.random.Generator) -> np.ndarray:
    """Golpe seco de madera y tinta al estampar un dibujo sobre un letrero."""
    dur = 0.36
    n = int(FS * dur)
    t = np.arange(n) / FS
    golpe_madera = (
        np.sin(2.0 * np.pi * 165.0 * t) * 0.75
        + np.sin(2.0 * np.pi * 312.0 * t) * 0.45
        + np.sin(2.0 * np.pi * 528.0 * t) * 0.22
    ) * envolvente_exp(t, 0.003, 0.052)
    papel = pasa_banda(rng.standard_normal(n), 950.0, 4200.0) * envolvente_exp(t, 0.006, 0.045) * 0.60
    t_sello = np.maximum(t - 0.035, 0.0)
    tinta = pasa_bajos(rng.standard_normal(n), 1100.0) * (t >= 0.035) * envolvente_exp(t_sello, 0.008, 0.075) * 0.38
    x = golpe_madera + papel + tinta
    return normalizar_sonoridad(x, objetivo_rms_db=-18.5, pico_max=0.76, usar_activo=True)


def sfx_arrugar(rng: np.random.Generator) -> np.ndarray:
    """Crujido breve de papel arrugado al irse una compradora defraudada."""
    dur = 0.44
    n = int(FS * dur)
    t = np.arange(n) / FS
    x = np.zeros(n, dtype=np.float64)
    for inicio, dur_p, peso in [(0.01, 0.055, 0.8), (0.09, 0.070, 1.0), (0.19, 0.065, 0.75), (0.28, 0.050, 0.50)]:
        mascara = t >= inicio
        tp = np.maximum(t - inicio, 0.0)
        cr = pasa_banda(rng.standard_normal(n), 1400.0, 6800.0) * mascara * envolvente_exp(tp, 0.006, dur_p)
        x += cr * peso
    x += pasa_altos(rng.standard_normal(n), 3200.0) * envolvente_exp(t, 0.04, 0.14) * 0.22
    return normalizar_sonoridad(x, objetivo_rms_db=-20.0, pico_max=0.70, usar_activo=True)


def sfx_contenta(rng: np.random.Generator) -> np.ndarray:
    """Dos notas cálidas de madera y pincel cuando una compradora encuentra su puesto."""
    dur = 0.56
    n = int(FS * dur)
    t = np.arange(n) / FS
    n1 = (np.sin(2.0 * np.pi * 440.0 * t) + 0.28 * np.sin(2.0 * np.pi * 880.0 * t)) * envolvente_exp(t, 0.008, 0.16)
    t2 = np.maximum(t - 0.11, 0.0)
    n2 = (
        (np.sin(2.0 * np.pi * 587.33 * t2) + 0.24 * np.sin(2.0 * np.pi * 1174.66 * t2))
        * (t >= 0.11)
        * envolvente_exp(t2, 0.008, 0.22)
    )
    soplo = pasa_banda(rng.standard_normal(n), 900.0, 2600.0) * envolvente_exp(t, 0.02, 0.12) * 0.08
    x = n1 * 0.65 + n2 * 0.85 + soplo
    return normalizar_sonoridad(x, objetivo_rms_db=-19.0, pico_max=0.72, usar_activo=True)


def sfx_hojas(rng: np.random.Generator) -> np.ndarray:
    """Ráfaga de hojas impresas cayendo cuando se distrae a la Silueta."""
    dur = 0.68
    n = int(FS * dur)
    t = np.arange(n) / FS
    x = np.zeros(n, dtype=np.float64)
    for k, (ini, f_lo, f_hi) in enumerate([
        (0.00, 1200.0, 4800.0),
        (0.08, 1600.0, 5600.0),
        (0.17, 1100.0, 4200.0),
        (0.28, 1800.0, 6100.0),
        (0.40, 1000.0, 3800.0),
    ]):
        mascara = t >= ini
        tp = np.maximum(t - ini, 0.0)
        hoja = pasa_banda(rng.standard_normal(n), f_lo, f_hi) * mascara * envolvente_exp(tp, 0.012, 0.085)
        x += hoja * (1.0 - k * 0.10)
    return normalizar_sonoridad(x, objetivo_rms_db=-19.0, pico_max=0.72, usar_activo=True)


# ---- Ocho sonidos propios de las ocho familias tirables ----


def sfx_tirar_lona(rng: np.random.Generator) -> np.ndarray:
    """Restallido seco de tela pesada al levantar una lona."""
    dur = 0.42
    n = int(FS * dur)
    t = np.arange(n) / FS
    roce = pasa_banda(rng.standard_normal(n), 320.0, 1650.0) * envolvente_exp(t, 0.015, 0.10)
    t2 = np.maximum(t - 0.065, 0.0)
    latigo = pasa_banda(rng.standard_normal(n), 600.0, 3200.0) * (t >= 0.065) * envolvente_exp(t2, 0.006, 0.045)
    grave = np.sin(2.0 * np.pi * (120.0 * np.exp(-t * 8.0) + 55.0) * t) * envolvente_exp(t, 0.01, 0.09) * 0.45
    x = roce * 0.65 + latigo * 1.1 + grave
    return normalizar_sonoridad(x, objetivo_rms_db=-18.5, pico_max=0.76, usar_activo=True)


def sfx_tirar_tapa(rng: np.random.Generator) -> np.ndarray:
    """Clac hueco de tapa de madera sobre balde con un poco de agua."""
    dur = 0.38
    n = int(FS * dur)
    t = np.arange(n) / FS
    clac = (
        np.sin(2.0 * np.pi * 240.0 * t) * 0.65
        + np.sin(2.0 * np.pi * 490.0 * t) * 0.40
        + np.sin(2.0 * np.pi * 810.0 * t) * 0.20
    ) * envolvente_exp(t, 0.003, 0.045)
    t2 = np.maximum(t - 0.06, 0.0)
    rebote = np.sin(2.0 * np.pi * 310.0 * t2) * (t >= 0.06) * envolvente_exp(t2, 0.003, 0.032) * 0.42
    agua = pasa_banda(rng.standard_normal(n), 900.0, 3800.0) * (t >= 0.03) * envolvente_exp(np.maximum(t - 0.03, 0.0), 0.015, 0.085) * 0.45
    return normalizar_sonoridad(clac + rebote + agua, objetivo_rms_db=-18.5, pico_max=0.75, usar_activo=True)


def sfx_tirar_cesta(rng: np.random.Generator) -> np.ndarray:
    """Crujido y traqueteo de mimbre seco al volcar una cesta."""
    dur = 0.44
    n = int(FS * dur)
    t = np.arange(n) / FS
    x = np.zeros(n, dtype=np.float64)
    for ini, f0, peso in [(0.00, 620.0, 0.9), (0.055, 790.0, 0.8), (0.12, 540.0, 0.7), (0.20, 710.0, 0.55)]:
        tp = np.maximum(t - ini, 0.0)
        m = t >= ini
        madera = np.sin(2.0 * np.pi * f0 * tp) * envolvente_exp(tp, 0.004, 0.028) * 0.45
        mimbre = pasa_banda(rng.standard_normal(n), 1100.0, 4800.0) * envolvente_exp(tp, 0.005, 0.040)
        x += (madera + mimbre) * m * peso
    return normalizar_sonoridad(x, objetivo_rms_db=-19.0, pico_max=0.74, usar_activo=True)


def sfx_tirar_cajas(rng: np.random.Generator) -> np.ndarray:
    """Golpe y deslizamiento de madera hueca en una pila de cajas."""
    dur = 0.50
    n = int(FS * dur)
    t = np.arange(n) / FS
    x = np.zeros(n, dtype=np.float64)
    for ini, f0, peso in [(0.00, 145.0, 1.0), (0.09, 192.0, 0.78), (0.19, 168.0, 0.58), (0.29, 224.0, 0.42)]:
        tp = np.maximum(t - ini, 0.0)
        m = t >= ini
        golpe = (np.sin(2.0 * np.pi * f0 * tp) + 0.45 * np.sin(2.0 * np.pi * f0 * 1.92 * tp)) * envolvente_exp(tp, 0.004, 0.055)
        roce = pasa_banda(rng.standard_normal(n), 400.0, 1800.0) * envolvente_exp(tp, 0.008, 0.05) * 0.55
        x += (golpe + roce) * m * peso
    return normalizar_sonoridad(x, objetivo_rms_db=-18.0, pico_max=0.76, usar_activo=True)


def sfx_tirar_cuerda(rng: np.random.Generator) -> np.ndarray:
    """Tensión de cuerda de cáñamo tensada que vibra con tono grave elástico."""
    dur = 0.46
    n = int(FS * dur)
    t = np.arange(n) / FS
    f = 132.0 + 48.0 * np.exp(-t * 10.0)
    fase = 2.0 * np.pi * np.cumsum(f) / FS
    twang = (np.sin(fase) + 0.42 * np.sin(2.0 * fase) + 0.18 * np.sin(3.0 * fase)) * envolvente_exp(t, 0.006, 0.14)
    fibra = pasa_banda(rng.standard_normal(n), 800.0, 3400.0) * envolvente_exp(t, 0.005, 0.055) * 0.48
    return normalizar_sonoridad(twang + fibra, objetivo_rms_db=-18.5, pico_max=0.74, usar_activo=True)


def sfx_tirar_toldo(rng: np.random.Generator) -> np.ndarray:
    """Tensado y rebote de lona grande de toldo al soltarla como trampolín."""
    dur = 0.52
    n = int(FS * dur)
    t = np.arange(n) / FS
    tenso = pasa_banda(rng.standard_normal(n), 280.0, 1400.0) * envolvente_exp(t, 0.02, 0.10) * 0.75
    t2 = np.maximum(t - 0.14, 0.0)
    rebote_bajo = np.sin(2.0 * np.pi * (92.0 + 55.0 * np.exp(-t2 * 11.0)) * t2) * (t >= 0.14) * envolvente_exp(t2, 0.008, 0.14) * 0.95
    aire = pasa_banda(rng.standard_normal(n), 500.0, 2900.0) * (t >= 0.14) * envolvente_exp(t2, 0.012, 0.12) * 0.85
    return normalizar_sonoridad(tenso + rebote_bajo + aire, objetivo_rms_db=-18.0, pico_max=0.78, usar_activo=True)


def sfx_tirar_gaviota(rng: np.random.Generator) -> np.ndarray:
    """Aleteo rápido y graznido breve de gaviota que se espanta."""
    dur = 0.56
    n = int(FS * dur)
    t = np.arange(n) / FS
    # Graznido descendente limpio
    f_voz = 1480.0 - 460.0 * np.clip(t / 0.24, 0.0, 1.0) + 60.0 * np.sin(2.0 * np.pi * 24.0 * t)
    fase = 2.0 * np.pi * np.cumsum(f_voz) / FS
    voz = (np.sin(fase) * 0.65 + np.sin(2.0 * fase) * 0.28) * envolvente_exp(t, 0.018, 0.13)
    voz = pasa_banda(voz, 700.0, 3600.0)
    # Tres aleteos cortos
    alas = np.zeros(n, dtype=np.float64)
    for ini in (0.04, 0.18, 0.33):
        tp = np.maximum(t - ini, 0.0)
        alas += pasa_banda(rng.standard_normal(n), 280.0, 1450.0) * (t >= ini) * envolvente_exp(tp, 0.012, 0.055)
    return normalizar_sonoridad(voz * 0.85 + alas * 0.72, objetivo_rms_db=-18.5, pico_max=0.74, usar_activo=True)


def sfx_tirar_barril(rng: np.random.Generator) -> np.ndarray:
    """Golpe resonante de barril pesado con chapoteo interior."""
    dur = 0.50
    n = int(FS * dur)
    t = np.arange(n) / FS
    tambor = (
        np.sin(2.0 * np.pi * 112.0 * t) * 0.85
        + np.sin(2.0 * np.pi * 198.0 * t) * 0.45
        + np.sin(2.0 * np.pi * 304.0 * t) * 0.22
    ) * envolvente_exp(t, 0.005, 0.13)
    t2 = np.maximum(t - 0.09, 0.0)
    salmuera = pasa_banda(rng.standard_normal(n), 450.0, 2200.0) * (t >= 0.09) * envolvente_exp(t2, 0.03, 0.15) * 0.50
    return normalizar_sonoridad(tambor + salmuera, objetivo_rms_db=-18.0, pico_max=0.76, usar_activo=True)


# ---- Efectos específicos de las cinco búsquedas y sorpresas ----


def sfx_sarten_suena(rng: np.random.Generator) -> np.ndarray:
    """Campanada metálica clara de sartén de hierro golpeada al balancearse."""
    dur = 0.68
    n = int(FS * dur)
    t = np.arange(n) / FS
    parciales = [(522.0, 1.0, 0.26), (1086.0, 0.62, 0.19), (1680.0, 0.36, 0.13), (2490.0, 0.20, 0.08)]
    x = np.zeros(n, dtype=np.float64)
    for freq, amp, dec in parciales:
        x += np.sin(2.0 * np.pi * freq * t) * amp * envolvente_exp(t, 0.002, dec)
    golpe = pasa_banda(rng.standard_normal(n), 1800.0, 6200.0) * envolvente_exp(t, 0.002, 0.018) * 0.45
    return normalizar_sonoridad(x + golpe, objetivo_rms_db=-18.0, pico_max=0.76, usar_activo=True)


def sfx_sarten_muda(rng: np.random.Generator) -> np.ndarray:
    """Susurro apagado de papel cartón: claramente NO metálico al mover la sartén de papel."""
    dur = 0.28
    n = int(FS * dur)
    t = np.arange(n) / FS
    papel = pasa_banda(rng.standard_normal(n), 1300.0, 4600.0) * envolvente_exp(t, 0.010, 0.055)
    t2 = np.maximum(t - 0.08, 0.0)
    pliegue = pasa_banda(rng.standard_normal(n), 900.0, 3200.0) * (t >= 0.08) * envolvente_exp(t2, 0.008, 0.045) * 0.65
    return normalizar_sonoridad(papel + pliegue, objetivo_rms_db=-22.5, pico_max=0.52, usar_activo=True)


def sfx_gaviota_papel(rng: np.random.Generator) -> np.ndarray:
    """Despliegue limpio de hoja doblada al tirar de la gaviota de papel."""
    dur = 0.40
    n = int(FS * dur)
    t = np.arange(n) / FS
    pliegue1 = pasa_banda(rng.standard_normal(n), 1500.0, 6200.0) * envolvente_exp(t, 0.008, 0.075)
    t2 = np.maximum(t - 0.11, 0.0)
    pliegue2 = pasa_banda(rng.standard_normal(n), 2000.0, 7200.0) * (t >= 0.11) * envolvente_exp(t2, 0.006, 0.090) * 0.90
    nota = np.sin(2.0 * np.pi * 660.0 * t2) * (t >= 0.11) * envolvente_exp(t2, 0.01, 0.10) * 0.16
    return normalizar_sonoridad(pliegue1 + pliegue2 + nota, objetivo_rms_db=-19.0, pico_max=0.72, usar_activo=True)


def sfx_frio(rng: np.random.Generator) -> np.ndarray:
    """Soplo helado y ligero chasquido de escarcha al acercarse a la lona del hielo."""
    dur = 0.55
    n = int(FS * dur)
    t = np.arange(n) / FS
    vaho = pasa_banda(rng.standard_normal(n), 1200.0, 3800.0) * envolvente_exp(t, 0.08, 0.22) * 0.55
    cristal = (
        np.sin(2.0 * np.pi * 2420.0 * t) * 0.30
        + np.sin(2.0 * np.pi * 3180.0 * t) * 0.22
    ) * envolvente_exp(t, 0.004, 0.08)
    return normalizar_sonoridad(vaho + cristal, objetivo_rms_db=-22.0, pico_max=0.58, usar_activo=True)


def sfx_sorpresa_chapoteo(rng: np.random.Generator) -> np.ndarray:
    """Chapoteo alegre de pez saltando en agua de balde."""
    dur = 0.48
    n = int(FS * dur)
    t = np.arange(n) / FS
    gota = np.sin(2.0 * np.pi * (380.0 + 520.0 * np.clip(t / 0.11, 0.0, 1.0)) * t) * envolvente_exp(t, 0.006, 0.075) * 0.55
    agua = pasa_banda(rng.standard_normal(n), 650.0, 4200.0) * envolvente_exp(t, 0.015, 0.14) * 0.95
    t2 = np.maximum(t - 0.16, 0.0)
    caida = pasa_banda(rng.standard_normal(n), 900.0, 4800.0) * (t >= 0.16) * envolvente_exp(t2, 0.008, 0.11) * 0.65
    return normalizar_sonoridad(gota + agua + caida, objetivo_rms_db=-18.5, pico_max=0.75, usar_activo=True)


def sfx_sorpresa_gato(rng: np.random.Generator) -> np.ndarray:
    """Maullido corto sorprendido de gato que sale corriendo."""
    dur = 0.42
    n = int(FS * dur)
    t = np.arange(n) / FS
    f = 620.0 + 360.0 * np.sin(np.pi * np.clip(t / 0.28, 0.0, 1.0))
    fase = 2.0 * np.pi * np.cumsum(f) / FS
    voz = (np.sin(fase) * 0.65 + np.sin(2.0 * fase) * 0.30 + np.sin(3.0 * fase) * 0.12) * envolvente_exp(t, 0.02, 0.13)
    voz = pasa_banda(voz, 450.0, 2800.0)
    carrerilla = pasa_banda(rng.standard_normal(n), 1100.0, 4000.0) * (t >= 0.18) * envolvente_exp(np.maximum(t - 0.18, 0.0), 0.01, 0.08) * 0.35
    return normalizar_sonoridad(voz + carrerilla, objetivo_rms_db=-19.0, pico_max=0.72, usar_activo=True)


def sfx_sorpresa_bostezo(rng: np.random.Generator) -> np.ndarray:
    """Suspiro lento y grave de alguien despertando bajo una lona."""
    dur = 0.62
    n = int(FS * dur)
    t = np.arange(n) / FS
    f = 240.0 - 78.0 * np.clip(t / 0.55, 0.0, 1.0)
    fase = 2.0 * np.pi * np.cumsum(f) / FS
    voz = (np.sin(fase) * 0.70 + np.sin(2.0 * fase) * 0.22) * envolvente_exp(t, 0.09, 0.22)
    aire = pasa_banda(rng.standard_normal(n), 450.0, 1500.0) * envolvente_exp(t, 0.08, 0.24) * 0.42
    return normalizar_sonoridad(voz + aire, objetivo_rms_db=-20.0, pico_max=0.68, usar_activo=True)


def sfx_sorpresa_rodar(rng: np.random.Generator) -> np.ndarray:
    """Rebotes y rodadura rápida de naranjas, botellas o cacharros por las losas."""
    dur = 0.56
    n = int(FS * dur)
    t = np.arange(n) / FS
    x = np.zeros(n, dtype=np.float64)
    for ini, f0, peso in [(0.00, 260.0, 0.95), (0.11, 310.0, 0.80), (0.20, 285.0, 0.65), (0.28, 340.0, 0.50), (0.37, 295.0, 0.38)]:
        tp = np.maximum(t - ini, 0.0)
        m = t >= ini
        reb = (np.sin(2.0 * np.pi * f0 * tp) + 0.35 * np.sin(2.0 * np.pi * f0 * 1.7 * tp)) * envolvente_exp(tp, 0.003, 0.032)
        roce = pasa_banda(rng.standard_normal(n), 600.0, 2600.0) * envolvente_exp(tp, 0.005, 0.036) * 0.42
        x += (reb + roce) * m * peso
    return normalizar_sonoridad(x, objetivo_rms_db=-19.0, pico_max=0.74, usar_activo=True)


def main() -> None:
    rng = np.random.default_rng(402026)
    piezas = [
        ("mercado_atrapar.wav", sfx_atrapar(rng)),
        ("mercado_colgar.wav", sfx_colgar(rng)),
        ("mercado_arrugar.wav", sfx_arrugar(rng)),
        ("mercado_contenta.wav", sfx_contenta(rng)),
        ("mercado_hojas.wav", sfx_hojas(rng)),
        ("mercado_tirar_lona.wav", sfx_tirar_lona(rng)),
        ("mercado_tirar_tapa.wav", sfx_tirar_tapa(rng)),
        ("mercado_tirar_cesta.wav", sfx_tirar_cesta(rng)),
        ("mercado_tirar_cajas.wav", sfx_tirar_cajas(rng)),
        ("mercado_tirar_cuerda.wav", sfx_tirar_cuerda(rng)),
        ("mercado_tirar_toldo.wav", sfx_tirar_toldo(rng)),
        ("mercado_tirar_gaviota.wav", sfx_tirar_gaviota(rng)),
        ("mercado_tirar_barril.wav", sfx_tirar_barril(rng)),
        ("mercado_sarten_suena.wav", sfx_sarten_suena(rng)),
        ("mercado_sarten_muda.wav", sfx_sarten_muda(rng)),
        ("mercado_gaviota_papel.wav", sfx_gaviota_papel(rng)),
        ("mercado_frio.wav", sfx_frio(rng)),
        ("mercado_sorpresa_chapoteo.wav", sfx_sorpresa_chapoteo(rng)),
        ("mercado_sorpresa_gato.wav", sfx_sorpresa_gato(rng)),
        ("mercado_sorpresa_bostezo.wav", sfx_sorpresa_bostezo(rng)),
        ("mercado_sorpresa_rodar.wav", sfx_sorpresa_rodar(rng)),
    ]
    os.makedirs(SALIDA, exist_ok=True)
    for nombre, senal in piezas:
        ruta = os.path.join(SALIDA, nombre)
        m = guardar_wav(ruta, senal, es_bucle=False)
        print(f"{m.nombre}: {m.duracion_s:.2f}s  pico={m.pico:.3f}  rms={m.rms_activo_db:.1f}dB  dc={m.dc:+.5f}")


if __name__ == "__main__":
    main()
