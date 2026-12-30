#!/usr/bin/env python3
"""Genera los sonidos localizados de oficio para los cuatro puestos y el umbral del Mercado (Encargo 63).

Todos son WAV mono a 48 kHz sin clics ni desplazamiento continuo:
- oficio_seco_01..03.wav: crujido lento de cuerda tensada, madera y red al sol
- oficio_vivo_01..03.wav: chapoteo irregular, burbujas físicas y salpicadura de baldes
- oficio_frito_01..03.wav: chisporroteo de aceite caliente en sartén grande
- oficio_hielo_01..03.wav: goteo frío y crujido cristalino de bloques de hielo
- oficio_umbral_01..02.wav: brisa marina, mimbre y graznido suave de gaviota
- oficio_afiche_despegar.wav: despegue de esquina encolada y caída suave de afiche impreso
"""

from __future__ import annotations

import math
import os
import sys

import numpy as np

RAIZ_SONIDO = os.path.dirname(os.path.abspath(__file__))
if RAIZ_SONIDO not in sys.path:
    sys.path.insert(0, RAIZ_SONIDO)

from nucleo import (
    FS,
    envolvente_ar,
    fundido_bordes,
    guardar_wav,
    normalizar_sonoridad,
    pasa_altos,
    pasa_bajos,
    pasa_banda,
    resonador_biquad,
    ruido_rosa,
)

SALIDA = os.path.abspath(os.path.join(RAIZ_SONIDO, "..", "..", "Assets", "PortSemblant", "Sonido", "Mercado"))


def _modos(n: int, exc: np.ndarray, modos: list[tuple[float, float, float]]) -> np.ndarray:
    out = np.zeros(n, dtype=np.float64)
    for f0, q, peso in modos:
        if 30.0 < f0 < 0.45 * FS:
            out += peso * resonador_biquad(exc, f0, q)
    return out


def _burbuja(f0: float, tau: float, chirp: float, dur_s: float) -> np.ndarray:
    n = max(16, int(round(dur_s * FS)))
    t = np.arange(n, dtype=np.float64) / FS
    fase = 2.0 * math.pi * f0 * (t + 0.5 * chirp * t * t)
    env = (1.0 - np.exp(-t / 0.0012)) * np.exp(-t / max(tau, 0.004))
    return env * np.sin(fase)


def generar_seco(idx: int) -> np.ndarray:
    """Crujido lento de cuerda de cáñamo tensada con vaivén y roce seco de red."""
    rng = np.random.default_rng(6310 + idx * 43)
    dur = [0.92, 1.18, 1.05][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Cadencia lenta de fricción stick-slip en cuerda que se mece.
    f_ini = [15.0, 22.0, 13.0][idx]
    f_fin = [28.0, 12.0, 24.0][idx]
    tasa = f_ini + (f_fin - f_ini) * (t / dur) + 3.5 * np.sin(2.0 * math.pi * (1.1 + 0.25 * idx) * t)
    tasa = np.clip(tasa, 6.0, 42.0)

    fase = np.cumsum(tasa / FS)
    cruces = np.where(np.floor(fase[1:]) > np.floor(fase[:-1]))[0] + 1
    imp = np.zeros(n, dtype=np.float64)
    lg = max(12, int(round(0.0024 * FS)))
    forma = np.hanning(lg)
    for c in cruces:
        pos = min(max(c + int(rng.integers(-5, 6)), 0), n - lg)
        imp[pos : pos + lg] += rng.uniform(0.55, 1.15) * rng.choice([-1.0, 1.0]) * forma

    base = [215.0, 252.0, 192.0][idx]
    cuerda = pasa_bajos(
        _modos(n, imp, [
            (base, 14.0, 1.0),
            (base * 1.82, 16.0, 0.72),
            (base * 3.05, 16.0, 0.48),
            (base * 4.75, 12.0, 0.24),
        ]),
        3000.0,
        orden=2,
    )

    # Roce suave de cuerda y red mecida por la brisa.
    brisa = pasa_banda(ruido_rosa(n, rng), 320.0, 2100.0, orden=2) * 0.26
    env_b = envolvente_ar(n, 0.14, 0.34, curva=1.5)
    sig = envolvente_ar(n, 0.06, 0.20, curva=1.4) * cuerda + brisa * env_b
    return normalizar_sonoridad(fundido_bordes(sig, 8.0, 22.0), objetivo_rms_db=-20.5, pico_max=0.72, usar_activo=True)


def generar_vivo(idx: int) -> np.ndarray:
    """Chapoteo irregular de peces vivos en tina y salpicaduras en los baldes."""
    rng = np.random.default_rng(6320 + idx * 53)
    dur = [0.86, 1.24, 1.02][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    sig = np.zeros(n, dtype=np.float64)

    # Dos o tres coletazos / chapoteos desiguales.
    golpes = [
        [(0.05, 1.0), (0.34, 0.65)],
        [(0.04, 0.75), (0.28, 1.0), (0.72, 0.58)],
        [(0.06, 0.95), (0.48, 0.80)],
    ][idx]
    for t0, peso in golpes:
        i0 = int(round(t0 * FS))
        lg = min(n - i0, int(round(0.32 * FS)))
        if lg <= 32:
            continue
        r = rng.standard_normal(lg)
        ola = pasa_banda(r, 150.0, 720.0, orden=3) * envolvente_ar(lg, 0.014, 0.16, curva=1.8)
        spray = pasa_banda(r, 1800.0, 5600.0, orden=2) * envolvente_ar(lg, 0.008, 0.12, curva=2.2) * 0.42
        sig[i0 : i0 + lg] += peso * (ola + spray)

    # Racimo irregular de burbujas físicas y gotas cayendo al suelo mojado.
    n_burb = [18, 28, 22][idx]
    for _ in range(n_burb):
        t0 = float(rng.uniform(0.02, dur * 0.78))
        f0 = float(np.exp(rng.uniform(math.log(440.0), math.log(2350.0))))
        b = _burbuja(f0, float(rng.uniform(0.010, 0.036)), float(rng.uniform(2.0, 5.5)), 0.09)
        i0 = int(round(t0 * FS))
        m = min(len(b), n - i0)
        if m > 0:
            sig[i0 : i0 + m] += rng.uniform(0.22, 0.65) * b[:m]

    return normalizar_sonoridad(fundido_bordes(sig, 5.0, 18.0), objetivo_rms_db=-19.5, pico_max=0.76, usar_activo=True)


def generar_frito(idx: int) -> np.ndarray:
    """Chisporroteo continuo de aceite caliente con estallidos secos de fritura."""
    rng = np.random.default_rng(6330 + idx * 61)
    dur = [1.35, 1.62, 1.48][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Cama de fritura: ruido granular en agudos-medios modulado por borboteo irregular.
    blanco = rng.standard_normal(n)
    base_aceite = pasa_banda(blanco, 1800.0, 7400.0, orden=3)
    mod_lenta = 0.70 + 0.30 * pasa_bajos(rng.standard_normal(n), 7.5, orden=2)
    mod_lenta = np.clip(mod_lenta, 0.35, 1.35)
    sig = base_aceite * mod_lenta * 0.45

    # Vapor cálido del fogón en banda media-baja.
    vapor = pasa_banda(ruido_rosa(n, rng), 320.0, 1250.0, orden=2) * 0.24
    sig += vapor

    # Micro-estallidos secos de gotas de agua en aceite hirviendo (crackles).
    n_pops = [65, 84, 72][idx]
    for _ in range(n_pops):
        i0 = int(rng.integers(int(0.03 * FS), n - int(0.03 * FS)))
        lg = int(rng.integers(24, 96))
        pop = pasa_banda(rng.standard_normal(lg), 2200.0, 8200.0, orden=2)
        pop *= np.exp(-np.arange(lg) / (0.00055 * FS))
        amp = float(rng.uniform(0.35, 1.15))
        sig[i0 : i0 + lg] += amp * pop

    env = envolvente_ar(n, 0.10, 0.22, curva=1.3)
    return normalizar_sonoridad(fundido_bordes(sig * env, 8.0, 24.0), objetivo_rms_db=-19.5, pico_max=0.74, usar_activo=True)


def generar_hielo(idx: int) -> np.ndarray:
    """Goteo frío de agua helada y crujido seco cristalino de bloques de hielo."""
    rng = np.random.default_rng(6340 + idx * 71)
    dur = [1.05, 1.32, 1.16][idx]
    n = int(round(dur * FS))
    sig = np.zeros(n, dtype=np.float64)

    # 1. Crujido cristalino interno del bloque de hielo (transientes agudos + resonancias vítreas).
    n_cruj = [2, 3, 2][idx]
    for k in range(n_cruj):
        t0 = float(rng.uniform(0.06 + k * 0.28, min(dur - 0.18, 0.26 + k * 0.34)))
        i0 = int(round(t0 * FS))
        lg = min(n - i0, int(round(0.14 * FS)))
        if lg <= 32:
            continue
        exc = np.zeros(lg, dtype=np.float64)
        for m_k in range(3):
            p = min(lg - 10, int(round(m_k * rng.uniform(0.004, 0.015) * FS)))
            exc[p : p + 8] += rng.uniform(0.5, 1.0) * np.hanning(8)
        f_base = float(rng.uniform(1350.0, 2150.0))
        cristal = _modos(lg, exc, [
            (f_base, 26.0, 1.0),
            (f_base * 1.49, 28.0, 0.72),
            (f_base * 2.18, 24.0, 0.48),
            (f_base * 3.04, 18.0, 0.26),
        ])
        chas = pasa_altos(rng.standard_normal(lg), 3200.0) * np.exp(-np.arange(lg) / (0.005 * FS)) * 0.22
        sig[i0 : i0 + lg] += (cristal + chas) * rng.uniform(0.7, 1.0)

    # 2. Gotas frías lentas cayendo al balde de desagüe (burbujas limpias agudas).
    gotas = [0.22, 0.68] if idx != 1 else [0.16, 0.56, 0.96]
    for tg in gotas:
        f0 = float(rng.uniform(980.0, 1680.0))
        gota = _burbuja(f0, 0.022, 4.6, 0.085)
        i0 = int(round(tg * FS))
        m = min(len(gota), n - i0)
        if m > 0:
            sig[i0 : i0 + m] += 0.75 * gota[:m]

    # 3. Hilo muy suave de aire frío descendiendo.
    vaho = pasa_banda(ruido_rosa(n, rng), 900.0, 3200.0, orden=2) * 0.08 * envolvente_ar(n, 0.16, 0.28)
    sig += vaho
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 18.0), objetivo_rms_db=-20.5, pico_max=0.72, usar_activo=True)


def generar_umbral(idx: int) -> np.ndarray:
    """Mimbre de cesta y murmullo suave de mar con gaviotas en la entrada."""
    rng = np.random.default_rng(6350 + idx * 79)
    dur = [0.95, 1.15][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    mar = pasa_banda(ruido_rosa(n, rng), 240.0, 1600.0, orden=2) * envolvente_ar(n, 0.20, 0.38) * 0.45

    # Graznido breve lejano y cálido (sin estridencia).
    t_g = np.maximum(t - 0.14, 0.0)
    f_v = 1320.0 - 340.0 * np.clip(t_g / 0.26, 0.0, 1.0)
    fase = 2.0 * math.pi * np.cumsum(f_v) / FS
    gaviota = pasa_banda(np.sin(fase) * 0.7 + np.sin(2.0 * fase) * 0.22, 650.0, 2900.0)
    gaviota *= (t >= 0.14) * np.exp(-t_g / 0.11) * np.clip(t_g / 0.02, 0.0, 1.0) * 0.42

    sig = mar + gaviota
    return normalizar_sonoridad(fundido_bordes(sig, 10.0, 25.0), objetivo_rms_db=-21.0, pico_max=0.68, usar_activo=True)


def generar_afiche_despegar() -> np.ndarray:
    """Papel grueso encolado despegándose por una esquina y cayendo con aleteo suave."""
    rng = np.random.default_rng(6399)
    dur = 0.82
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Despegue progresivo de cola (0..0.38 s): crujidos en abanico.
    sig = np.zeros(n, dtype=np.float64)
    for k, (ini, flo, fhi, peso) in enumerate([
        (0.01, 1400.0, 5200.0, 0.85),
        (0.08, 1700.0, 6200.0, 1.00),
        (0.17, 1300.0, 4800.0, 0.92),
        (0.27, 1600.0, 5600.0, 0.78),
    ]):
        tp = np.maximum(t - ini, 0.0)
        m = t >= ini
        rasgado = pasa_banda(rng.standard_normal(n), flo, fhi, orden=2) * m
        rasgado *= np.clip(tp / 0.008, 0.0, 1.0) * np.exp(-tp / 0.065)
        sig += rasgado * peso

    # Planeo suave de hoja cayendo (0.36..0.78 s).
    tp_caida = np.maximum(t - 0.36, 0.0)
    caida = pasa_banda(ruido_rosa(n, rng), 420.0, 2400.0, orden=2) * (t >= 0.36)
    caida *= np.sin(math.pi * np.clip(tp_caida / 0.42, 0.0, 1.0)) * (0.7 + 0.3 * np.sin(2.0 * math.pi * 6.5 * tp_caida))
    sig += caida * 0.48
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 20.0), objetivo_rms_db=-18.5, pico_max=0.75, usar_activo=True)


def main() -> None:
    os.makedirs(SALIDA, exist_ok=True)
    piezas = [
        ("oficio_seco_01", generar_seco(0)),
        ("oficio_seco_02", generar_seco(1)),
        ("oficio_seco_03", generar_seco(2)),
        ("oficio_vivo_01", generar_vivo(0)),
        ("oficio_vivo_02", generar_vivo(1)),
        ("oficio_vivo_03", generar_vivo(2)),
        ("oficio_frito_01", generar_frito(0)),
        ("oficio_frito_02", generar_frito(1)),
        ("oficio_frito_03", generar_frito(2)),
        ("oficio_hielo_01", generar_hielo(0)),
        ("oficio_hielo_02", generar_hielo(1)),
        ("oficio_hielo_03", generar_hielo(2)),
        ("oficio_umbral_01", generar_umbral(0)),
        ("oficio_umbral_02", generar_umbral(1)),
        ("oficio_afiche_despegar", generar_afiche_despegar()),
    ]
    for nombre, audio in piezas:
        ruta = os.path.join(SALIDA, f"{nombre}.wav")
        metricas = guardar_wav(ruta, audio)
        print(f"  {nombre}.wav  dur={metricas.duracion_s:.2f}s  pico={metricas.pico:.2f}  rms={metricas.rms_activo_db:.1f}dB")


if __name__ == "__main__":
    main()
