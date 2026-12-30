"""Genera los sonidos suaves propios de cada una de las cuatro azoteas (Encargo 58).

Salida: WAV PCM mono 16 bits a 48 kHz en Assets/PortSemblant/Sonido/Azoteas/.
Usa las utilidades comunes de Tools/sonido/nucleo.py y Tools/sonido/mundos/sintesis_base.py.
"""

from __future__ import annotations

import math
import os
import sys

import numpy as np

RAIZ_SONIDO = os.path.dirname(os.path.abspath(__file__))
DIR_MUNDOS = os.path.join(RAIZ_SONIDO, "mundos")
for ruta in (RAIZ_SONIDO, DIR_MUNDOS):
    if ruta not in sys.path:
        sys.path.insert(0, ruta)

from nucleo import (  # noqa: E402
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
from sintesis_base import (  # noqa: E402
    aplicar_eco_corto,
    modos_amortiguados,
    pulso_impacto,
    tren_friccion_stick_slip,
)

SALIDA = os.path.abspath(
    os.path.join(RAIZ_SONIDO, "..", "..", "Assets", "PortSemblant", "Sonido", "Azoteas")
)


def sfx_sabana_ondeo(semilla: int, suave: bool = False) -> np.ndarray:
    """Tela de sabana grande movida por la brisa de amanecer y sacudida suave entre dos."""
    rng = np.random.default_rng(semilla)
    dur = 1.45 if suave else 1.20
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    u = t / dur

    env = envolvente_ar(n, 0.14, 0.34, 1.5) * (0.58 + 0.42 * np.sin(np.pi * u * 1.4) ** 2)
    rosa = ruido_rosa(n, rng)
    lona_grave = pasa_banda(rosa, 110.0, 520.0, orden=3) * env * 0.78
    fibra_aire = pasa_banda(rng.standard_normal(n), 680.0, 2600.0, orden=3) * env * 0.34

    # Sacudida blanda al tensar las puntas.
    t_golpe = 0.62 if suave else 0.48
    exc = pulso_impacto(n, [(t_golpe, 0.72 if suave else 0.92, 0.022)], rng, mezcla_ruido=0.62)
    golpe = modos_amortiguados(n, exc, [(118.0, 6.0, 1.15), (228.0, 7.5, 0.62), (420.0, 8.0, 0.28)])

    sig = lona_grave + fibra_aire + 0.65 * golpe
    sig = aplicar_eco_corto(sig, [(24.0, 0.12)], 3200.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 10.0, 36.0),
        objetivo_rms_db=-24.0,
        pico_max=0.62,
        usar_activo=True,
    )


def sfx_sabana_pliegue(semilla: int) -> np.ndarray:
    """Roce suave de algodon al doblar y alisar la sabana junto con un leve toque de pinza de madera."""
    rng = np.random.default_rng(semilla)
    dur = 0.92
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    env = envolvente_ar(n, 0.08, 0.24, 1.4) * (0.55 + 0.45 * np.sin(np.pi * t / dur))
    roce = pasa_banda(ruido_rosa(n, rng), 340.0, 2100.0, orden=3) * env * 0.85
    exc_pinza = pulso_impacto(n, [(0.64, 0.55, 0.0032)], rng, mezcla_ruido=0.35)
    pinza = modos_amortiguados(n, exc_pinza, [(860.0, 18.0, 0.75), (1680.0, 20.0, 0.42)]) * 0.42

    sig = roce + pinza
    return normalizar_sonoridad(
        fundido_bordes(sig, 6.0, 28.0),
        objetivo_rms_db=-25.0,
        pico_max=0.58,
        usar_activo=True,
    )


def sfx_trenzar_peine(semilla: int, lento: bool = False) -> np.ndarray:
    """Peine de madera deslizando suavemente al separar mechones y tejer una trenza."""
    rng = np.random.default_rng(semilla)
    dur = 1.15 if lento else 0.88
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    u = t / dur

    env = envolvente_ar(n, 0.10, 0.26, 1.5) * (0.50 + 0.50 * np.sin(np.pi * u) ** 1.3)
    tasa = (22.0 if lento else 34.0) + 8.0 * np.sin(2.0 * np.pi * 1.4 * t)
    imp = tren_friccion_stick_slip(n, tasa, rng, ancho_pulso_s=0.0018)
    dientes = modos_amortiguados(
        n,
        imp,
        [(540.0, 14.0, 0.62), (1240.0, 16.0, 0.85), (2420.0, 18.0, 0.46)],
    )
    seda = pasa_banda(rng.standard_normal(n), 1500.0, 4400.0, orden=3) * 0.32
    sig = env * (0.68 * dientes + seda)
    return normalizar_sonoridad(
        fundido_bordes(sig, 8.0, 30.0),
        objetivo_rms_db=-26.0,
        pico_max=0.52,
        usar_activo=True,
    )


def sfx_trenzar_calma(semilla: int) -> np.ndarray:
    """Tarareo muy suave e intimo acompañado del toque delicado de un cuenco sobre madera."""
    rng = np.random.default_rng(semilla)
    dur = 1.65
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Dos notas muy suaves tipo tarareo con labios cerrados (D4 -> C4).
    f_t = np.where(t < 0.85, 293.66, 261.63)
    f_suave = pasa_bajos(f_t, 6.0, orden=2)
    vibrato = 1.0 + 0.0045 * np.sin(2.0 * np.pi * 4.8 * t)
    fase = np.cumsum(2.0 * np.pi * f_suave * vibrato / FS)
    voz = 0.65 * np.sin(fase) + 0.28 * np.sin(2.0 * fase + 0.3) + 0.10 * np.sin(3.0 * fase)
    voz = resonador_biquad(voz, 420.0, 2.2) * envolvente_ar(n, 0.24, 0.48, 1.6) * 0.45

    # Pequeño roce de cinta y apoyo de peine.
    exc = pulso_impacto(n, [(1.12, 0.42, 0.004)], rng, mezcla_ruido=0.25)
    cuenco = modos_amortiguados(n, exc, [(740.0, 20.0, 0.65), (1490.0, 22.0, 0.35)]) * 0.32
    aire = pasa_banda(ruido_rosa(n, rng), 320.0, 1400.0, orden=2) * envolvente_ar(n, 0.2, 0.4, 1.5) * 0.10

    sig = voz + cuenco + aire
    return normalizar_sonoridad(
        fundido_bordes(sig, 12.0, 40.0),
        objetivo_rms_db=-26.5,
        pico_max=0.50,
        usar_activo=True,
    )


def sfx_cocinar_hervor(semilla: int) -> np.ndarray:
    """Chup-chup lento de olla de barro al fuego bajo con vapor suave."""
    rng = np.random.default_rng(semilla)
    dur = 1.80
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    vapor = pasa_banda(ruido_rosa(n, rng), 420.0, 2400.0, orden=3) * 0.24
    vapor *= 0.82 + 0.18 * np.sin(2.0 * np.pi * 0.7 * t)
    burbujas = np.zeros(n, dtype=np.float64)

    n_burb = 11
    tiempos = np.sort(rng.uniform(0.08, dur - 0.18, size=n_burb))
    for tb in tiempos:
        dur_b = rng.uniform(0.045, 0.095)
        nb = int(round(dur_b * FS))
        i0 = int(round(tb * FS))
        if i0 + nb >= n:
            continue
        tt = np.arange(nb, dtype=np.float64) / FS
        f0 = rng.uniform(220.0, 440.0)
        f1 = f0 * rng.uniform(1.45, 1.95)
        fase = 2.0 * np.pi * (f0 * tt + 0.5 * (f1 - f0) * (tt**2) / dur_b)
        env_b = np.sin(np.pi * tt / dur_b) ** 1.4 * np.exp(-tt / (dur_b * 0.65))
        burbujas[i0 : i0 + nb] += rng.uniform(0.45, 1.0) * env_b * np.sin(fase)

    burbujas = pasa_bajos(burbujas, 1800.0, orden=2)
    sig = envolvente_ar(n, 0.14, 0.24, 1.4) * (vapor + 0.72 * burbujas)
    return normalizar_sonoridad(
        fundido_bordes(sig, 10.0, 32.0),
        objetivo_rms_db=-24.5,
        pico_max=0.58,
        usar_activo=True,
    )


def sfx_cocinar_cuchara(semilla: int) -> np.ndarray:
    """Cuchara de madera removiendo el guiso contra la olla de barro y leve soplo al probar."""
    rng = np.random.default_rng(semilla)
    dur = 1.35
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Dos toques cálidos de madera contra barro.
    exc = pulso_impacto(
        n,
        [(0.14, 0.78, 0.0055), (0.48, 0.52, 0.0048)],
        rng,
        mezcla_ruido=0.30,
    )
    barro = modos_amortiguados(
        n,
        exc,
        [(360.0, 14.0, 0.92), (690.0, 18.0, 0.75), (1280.0, 16.0, 0.36)],
    )
    # Remolino suave de caldo.
    remolino = pasa_banda(ruido_rosa(n, rng), 260.0, 1350.0, orden=3)
    remolino *= envolvente_ar(n, 0.12, 0.55, 1.6) * 0.36
    # Soplo breve y tibio para enfriar la cuchara (0.76..1.24 s).
    soplo = np.zeros(n, dtype=np.float64)
    i1, i2 = int(round(0.76 * FS)), int(round(1.26 * FS))
    ns = i2 - i1
    if ns > 64:
        soplo[i1:i2] = (
            pasa_banda(ruido_rosa(ns, rng), 420.0, 1850.0, orden=3)
            * envolvente_ar(ns, 0.10, 0.22, 1.4)
            * 0.44
        )

    sig = 0.75 * barro + remolino + soplo
    sig = aplicar_eco_corto(sig, [(26.0, 0.14)], 3400.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 6.0, 30.0),
        objetivo_rms_db=-24.0,
        pico_max=0.60,
        usar_activo=True,
    )


def _cuerda_pulsada(dur: float, f_ini: float, f_fin: float, rng: np.random.Generator) -> np.ndarray:
    """Síntesis física cálida de cuerda de nylon/tripa con deslizamiento sutil de clavija al afinar."""
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    # Curva suave de afinación que corrige unos pocos cents al girar la clavija.
    curva = 0.5 * (1.0 - np.cos(np.pi * np.clip((t - 0.18) / 0.55, 0.0, 1.0)))
    f_t = f_ini + (f_fin - f_ini) * curva
    fase = np.cumsum(2.0 * np.pi * f_t / FS)

    sig = np.zeros(n, dtype=np.float64)
    # Armónicos naturales de cuerda pulsada con amortiguación creciente en agudos.
    pesos = [1.00, 0.62, 0.34, 0.18, 0.09, 0.04]
    for k, w in enumerate(pesos, start=1):
        tau = 1.45 / (k**0.88)
        dec = np.exp(-t / tau)
        sig += w * dec * np.sin(k * fase + 0.12 * k)

    # Pequeño ataque de yema de dedo sobre la cuerda.
    ataque = pasa_banda(rng.standard_normal(n), 900.0, 3400.0, orden=2) * np.exp(-t / 0.008) * 0.22
    cuerpo = resonador_biquad(sig + ataque, 185.0, 2.6) * 0.38 + (sig + ataque) * 0.72
    return cuerpo * envolvente_ar(n, 0.006, 0.28, 1.6)


def sfx_afinar_cuerda(semilla: int, nota_hz: float, desvio_cents: float) -> np.ndarray:
    """Punteo suave de cuatro/guitarra corrigiendo afinación en la noche tranquila."""
    rng = np.random.default_rng(semilla)
    f_ini = nota_hz * (2.0 ** (desvio_cents / 1200.0))
    cuerda = _cuerda_pulsada(1.75, f_ini, nota_hz, rng)

    # Crujido minúsculo de clavija de madera al girar.
    n = len(cuerda)
    t = np.arange(n, dtype=np.float64) / FS
    clavija = np.zeros(n, dtype=np.float64)
    i1, i2 = int(round(0.22 * FS)), int(round(0.56 * FS))
    if i2 > i1 + 64:
        imp = tren_friccion_stick_slip(i2 - i1, np.full(i2 - i1, 16.0), rng, ancho_pulso_s=0.0022)
        clavija[i1:i2] = (
            modos_amortiguados(i2 - i1, imp, [(410.0, 16.0, 0.55), (890.0, 18.0, 0.35)])
            * envolvente_ar(i2 - i1, 0.04, 0.08, 1.2)
            * 0.14
        )

    sig = aplicar_eco_corto(cuerda + clavija, [(34.0, 0.16), (72.0, 0.07)], 3600.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 3.0, 42.0),
        objetivo_rms_db=-23.5,
        pico_max=0.62,
        usar_activo=True,
    )


def sfx_afinar_cajon(semilla: int) -> np.ndarray:
    """Dos golpes muy suaves de palma sobre cajón de madera llevando el pulso tranquilo."""
    rng = np.random.default_rng(semilla)
    dur = 0.95
    n = int(round(dur * FS))

    exc = pulso_impacto(
        n,
        [(0.06, 0.92, 0.012), (0.44, 0.62, 0.009)],
        rng,
        mezcla_ruido=0.40,
    )
    caja = modos_amortiguados(
        n,
        exc,
        [(102.0, 8.5, 1.25), (218.0, 11.0, 0.72), (485.0, 12.0, 0.34)],
    )
    sig = pasa_altos(pasa_bajos(caja, 2200.0, orden=2), 45.0, orden=2)
    sig = aplicar_eco_corto(sig, [(28.0, 0.14)], 2800.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 3.0, 26.0),
        objetivo_rms_db=-24.5,
        pico_max=0.58,
        usar_activo=True,
    )


def main() -> None:
    os.makedirs(SALIDA, exist_ok=True)
    clips = {
        "azotea_sabana_ondeo_01.wav": sfx_sabana_ondeo(5801, suave=False),
        "azotea_sabana_ondeo_02.wav": sfx_sabana_ondeo(5802, suave=True),
        "azotea_sabana_pliegue_01.wav": sfx_sabana_pliegue(5803),
        "azotea_trenzar_peine_01.wav": sfx_trenzar_peine(5811, lento=False),
        "azotea_trenzar_peine_02.wav": sfx_trenzar_peine(5812, lento=True),
        "azotea_trenzar_calma_01.wav": sfx_trenzar_calma(5813),
        "azotea_cocinar_hervor_01.wav": sfx_cocinar_hervor(5821),
        "azotea_cocinar_hervor_02.wav": sfx_cocinar_hervor(5822),
        "azotea_cocinar_cuchara_01.wav": sfx_cocinar_cuchara(5823),
        "azotea_afinar_cuerda_01.wav": sfx_afinar_cuerda(5831, 220.00, -18.0),
        "azotea_afinar_cuerda_02.wav": sfx_afinar_cuerda(5832, 293.66, 14.0),
        "azotea_afinar_cuerda_03.wav": sfx_afinar_cuerda(5833, 369.99, -11.0),
        "azotea_afinar_cajon_01.wav": sfx_afinar_cajon(5834),
    }

    for nombre, senal in clips.items():
        ruta = os.path.join(SALIDA, nombre)
        metricas = guardar_wav(ruta, senal)
        print(
            f"  {nombre:32s}  {metricas.duracion_s:4.2f}s  "
            f"rms={metricas.rms_activo_db:6.1f} dB  pico={metricas.pico:4.2f}  dc={metricas.dc:.4f}"
        )
    print(f"Generados {len(clips)} sonidos de azoteas en {SALIDA}")


if __name__ == "__main__":
    main()
