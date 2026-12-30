"""Genera los efectos breves de los intercambios del Mercado en WAV mono a 48 kHz.

Salida: Assets/PortSemblant/Sonido/IntercambioMercado/*.wav
Sintetizados por código (numpy + scipy vía Tools/sonido/nucleo.py).
"""

from __future__ import annotations

import os
import sys

import numpy as np

RAIZ_SONIDO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
if RAIZ_SONIDO not in sys.path:
    sys.path.insert(0, RAIZ_SONIDO)

from nucleo import FS, guardar_wav, normalizar_sonoridad, pasa_altos, pasa_banda, pasa_bajos

SALIDA = os.path.abspath(
    os.path.join(RAIZ_SONIDO, "..", "..", "Assets", "PortSemblant", "Sonido", "IntercambioMercado")
)


def env_exp(t: np.ndarray, ataque: float, decaimiento: float) -> np.ndarray:
    a = np.clip(t / max(ataque, 1e-4), 0.0, 1.0)
    d = np.exp(-np.maximum(t - ataque, 0.0) / max(decaimiento, 1e-4))
    return a * d


def sfx_papel(rng: np.random.Generator) -> np.ndarray:
    """Crujido seco de papel de estraza doblado alrededor del pescado."""
    dur = 0.48
    n = int(FS * dur)
    t = np.arange(n) / FS
    x = np.zeros(n, dtype=np.float64)
    for ini, dec, peso in [(0.01, 0.055, 0.85), (0.11, 0.075, 1.0), (0.24, 0.068, 0.82), (0.35, 0.045, 0.50)]:
        tp = np.maximum(t - ini, 0.0)
        x += pasa_banda(rng.standard_normal(n), 1200.0, 5600.0) * (t >= ini) * env_exp(tp, 0.006, dec) * peso
    x += pasa_banda(rng.standard_normal(n), 320.0, 950.0) * env_exp(t, 0.03, 0.18) * 0.25
    return normalizar_sonoridad(x, objetivo_rms_db=-20.0, pico_max=0.70, usar_activo=True)


def sfx_moneda(rng: np.random.Generator) -> np.ndarray:
    """Tintineo limpio de moneda de latón al pasar de mano a mano."""
    dur = 0.44
    n = int(FS * dur)
    t = np.arange(n) / FS
    x = np.zeros(n, dtype=np.float64)
    for ini, f0, peso in [(0.008, 3120.0, 1.0), (0.095, 3480.0, 0.65)]:
        tp = np.maximum(t - ini, 0.0)
        m = t >= ini
        tono = (
            np.sin(2.0 * np.pi * f0 * tp) * 0.55
            + np.sin(2.0 * np.pi * (f0 * 1.49) * tp) * 0.35
            + np.sin(2.0 * np.pi * (f0 * 2.27) * tp) * 0.20
        )
        x += tono * m * env_exp(tp, 0.002, 0.095) * peso
        x += pasa_altos(rng.standard_normal(n), 4200.0) * m * env_exp(tp, 0.001, 0.014) * 0.32 * peso
    return normalizar_sonoridad(x, objetivo_rms_db=-19.0, pico_max=0.74, usar_activo=True)


def sfx_huevo(rng: np.random.Generator) -> np.ndarray:
    """Toque hueco y delicado de cáscara de huevo depositada en la palma."""
    dur = 0.32
    n = int(FS * dur)
    t = np.arange(n) / FS
    cascara = (
        np.sin(2.0 * np.pi * 1380.0 * t) * 0.60
        + np.sin(2.0 * np.pi * 2460.0 * t) * 0.36
        + np.sin(2.0 * np.pi * 620.0 * t) * 0.22
    ) * env_exp(t, 0.002, 0.022)
    roce = pasa_banda(rng.standard_normal(n), 400.0, 1600.0) * env_exp(t, 0.012, 0.085) * 0.28
    x = cascara + roce
    return normalizar_sonoridad(x, objetivo_rms_db=-21.0, pico_max=0.66, usar_activo=True)


def sfx_apreton(rng: np.random.Generator) -> np.ndarray:
    """Palmada cálida y seca de apretón de manos (promesa de trato)."""
    dur = 0.36
    n = int(FS * dur)
    t = np.arange(n) / FS
    palma = pasa_banda(rng.standard_normal(n), 180.0, 1200.0) * env_exp(t, 0.004, 0.048) * 1.0
    grave = np.sin(2.0 * np.pi * 145.0 * t) * env_exp(t, 0.003, 0.036) * 0.45
    t2 = np.maximum(t - 0.14, 0.0)
    roce = pasa_banda(rng.standard_normal(n), 300.0, 1400.0) * (t >= 0.14) * env_exp(t2, 0.015, 0.075) * 0.35
    x = palma + grave + roce
    return normalizar_sonoridad(x, objetivo_rms_db=-20.0, pico_max=0.68, usar_activo=True)


def sfx_hielo_peso(rng: np.random.Generator) -> np.ndarray:
    """Crujido frío de bloque de hielo asentado sobre tela."""
    dur = 0.48
    n = int(FS * dur)
    t = np.arange(n) / FS
    cruj = np.zeros(n, dtype=np.float64)
    for ini, fl, fh, p in [(0.01, 2400.0, 7200.0, 0.9), (0.08, 1800.0, 6000.0, 0.7), (0.19, 2800.0, 8200.0, 0.55)]:
        tp = np.maximum(t - ini, 0.0)
        cruj += pasa_banda(rng.standard_normal(n), fl, fh) * (t >= ini) * env_exp(tp, 0.002, 0.030) * p
    golpe = np.sin(2.0 * np.pi * 135.0 * t) * env_exp(t, 0.005, 0.070) * 0.50
    tela = pasa_bajos(rng.standard_normal(n), 900.0) * env_exp(t, 0.04, 0.16) * 0.28
    x = cruj + golpe + tela
    return normalizar_sonoridad(x, objetivo_rms_db=-19.5, pico_max=0.72, usar_activo=True)


def sfx_freir(rng: np.random.Generator) -> np.ndarray:
    """Chisporroteo breve y cálido al sacar pescado frito al cucurucho."""
    dur = 0.52
    n = int(FS * dur)
    t = np.arange(n) / FS
    aceite = pasa_banda(rng.standard_normal(n), 2200.0, 7800.0) * env_exp(t, 0.03, 0.22) * 0.75
    burbujas = np.zeros(n, dtype=np.float64)
    for ini in np.linspace(0.03, 0.38, 12):
        tp = np.maximum(t - ini, 0.0)
        f = float(rng.uniform(1800.0, 4600.0))
        burbujas += np.sin(2.0 * np.pi * f * tp) * (t >= ini) * env_exp(tp, 0.001, 0.010) * 0.22
    x = aceite + burbujas
    return normalizar_sonoridad(x, objetivo_rms_db=-20.5, pico_max=0.68, usar_activo=True)


def sfx_romana(rng: np.random.Generator) -> np.ndarray:
    """Gancho metálico de balanza de mano y chapoteo corto de pescado vivo."""
    dur = 0.54
    n = int(FS * dur)
    t = np.arange(n) / FS
    gancho = (
        np.sin(2.0 * np.pi * 1860.0 * t) * 0.50
        + np.sin(2.0 * np.pi * 2940.0 * t) * 0.35
    ) * env_exp(t, 0.002, 0.075)
    t_agua = np.maximum(t - 0.12, 0.0)
    agua = pasa_banda(rng.standard_normal(n), 450.0, 2200.0) * (t >= 0.12) * env_exp(t_agua, 0.018, 0.14) * 0.65
    gota = np.sin(2.0 * np.pi * (420.0 + 360.0 * t_agua) * t_agua) * (t >= 0.15) * env_exp(np.maximum(t - 0.15, 0.0), 0.004, 0.045) * 0.30
    x = gancho + agua + gota
    return normalizar_sonoridad(x, objetivo_rms_db=-19.5, pico_max=0.72, usar_activo=True)


def sfx_regateo(rng: np.random.Generator) -> np.ndarray:
    """Dos golpecitos de nudillo en mostrador de madera y roce de cordel al atar."""
    dur = 0.48
    n = int(FS * dur)
    t = np.arange(n) / FS
    x = np.zeros(n, dtype=np.float64)
    for ini, f0, p in [(0.015, 220.0, 0.90), (0.145, 255.0, 0.72)]:
        tp = np.maximum(t - ini, 0.0)
        m = t >= ini
        x += (np.sin(2.0 * np.pi * f0 * tp) + 0.38 * np.sin(2.0 * np.pi * (f0 * 2.15) * tp)) * m * env_exp(tp, 0.002, 0.036) * p
    t_c = np.maximum(t - 0.24, 0.0)
    cuerda = pasa_banda(rng.standard_normal(n), 900.0, 3600.0) * (t >= 0.24) * env_exp(t_c, 0.010, 0.095) * 0.42
    x += cuerda
    return normalizar_sonoridad(x, objetivo_rms_db=-20.0, pico_max=0.70, usar_activo=True)


def sfx_reparto(rng: np.random.Generator) -> np.ndarray:
    """Roce húmedo de red y apoyo franco del pescado fresco repartido."""
    dur = 0.44
    n = int(FS * dur)
    t = np.arange(n) / FS
    red = pasa_banda(rng.standard_normal(n), 500.0, 2600.0) * env_exp(t, 0.025, 0.15) * 0.65
    t_ap = np.maximum(t - 0.16, 0.0)
    apoyo = pasa_bajos(rng.standard_normal(n), 750.0) * (t >= 0.16) * env_exp(t_ap, 0.008, 0.065) * 0.55
    x = red + apoyo
    return normalizar_sonoridad(x, objetivo_rms_db=-20.5, pico_max=0.68, usar_activo=True)


def sfx_lona(rng: np.random.Generator) -> np.ndarray:
    """Sacudida seca y doblez de lona gruesa de toldo."""
    dur = 0.46
    n = int(FS * dur)
    t = np.arange(n) / FS
    golpe = pasa_banda(rng.standard_normal(n), 180.0, 1400.0) * env_exp(t, 0.014, 0.095) * 0.95
    t2 = np.maximum(t - 0.17, 0.0)
    doblez = pasa_banda(rng.standard_normal(n), 600.0, 2800.0) * (t >= 0.17) * env_exp(t2, 0.012, 0.11) * 0.65
    x = golpe + doblez
    return normalizar_sonoridad(x, objetivo_rms_db=-20.0, pico_max=0.70, usar_activo=True)


def main() -> None:
    os.makedirs(SALIDA, exist_ok=True)
    rng = np.random.default_rng(5301)
    especs = [
        ("intercambio_papel.wav", sfx_papel),
        ("intercambio_moneda.wav", sfx_moneda),
        ("intercambio_huevo.wav", sfx_huevo),
        ("intercambio_apreton.wav", sfx_apreton),
        ("intercambio_hielo_peso.wav", sfx_hielo_peso),
        ("intercambio_freir.wav", sfx_freir),
        ("intercambio_romana.wav", sfx_romana),
        ("intercambio_regateo.wav", sfx_regateo),
        ("intercambio_reparto.wav", sfx_reparto),
        ("intercambio_lona.wav", sfx_lona),
    ]
    for nombre, fn in especs:
        ruta = os.path.join(SALIDA, nombre)
        guardar_wav(ruta, fn(rng))
        print(f"Generado: {ruta}")


if __name__ == "__main__":
    main()
