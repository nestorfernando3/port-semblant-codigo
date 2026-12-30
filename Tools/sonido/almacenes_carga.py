"""Genera los efectos sonoros de la escena del saco de cafe y del hilo tenido (Mundo 2: Almacenes).

Todos los archivos salen en WAV PCM mono de 16 bits a 48 kHz dentro de
Assets/PortSemblant/Sonido/CargaMundo2/, usando el sistema comun de Tools/sonido.
"""

from __future__ import annotations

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
    os.path.join(RAIZ_SONIDO, "..", "..", "Assets", "PortSemblant", "Sonido", "CargaMundo2")
)


def sfx_costura_abrir(semilla: int) -> np.ndarray:
    """Hilo grueso de arpillera rasgandose en tirones cortos al abrir la costura del saco."""
    rng = np.random.default_rng(semilla)
    dur = 0.88
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    env = envolvente_ar(n, 0.04, 0.18, 1.4) * (
        0.55 + 0.45 * np.sin(np.pi * np.clip(t / dur * 2.1, 0.0, 2.1)) ** 2
    )
    tasa = np.linspace(26.0, 42.0, n) + 8.0 * np.sin(2.0 * np.pi * 4.5 * t)
    imp = tren_friccion_stick_slip(n, tasa, rng, ancho_pulso_s=0.0018)
    hilo = modos_amortiguados(
        n,
        imp,
        [(680.0, 14.0, 0.90), (1420.0, 18.0, 0.85), (2650.0, 16.0, 0.55)],
    )
    tela = pasa_banda(ruido_rosa(n, rng), 340.0, 2400.0, orden=3) * 0.52
    corte = pulso_impacto(n, [(0.08, 0.82, 0.003), (0.36, 0.92, 0.003), (0.64, 0.76, 0.004)], rng, 0.65)
    puntadas = pasa_banda(corte, 900.0, 3800.0, orden=2) * 0.65

    sig = env * (0.72 * hilo + tela) + puntadas
    sig = aplicar_eco_corto(sig, [(26.0, 0.18)], 4200.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 4.0, 22.0),
        objetivo_rms_db=-19.2,
        pico_max=0.76,
        usar_activo=True,
    )


def sfx_granos_mano(semilla: int) -> np.ndarray:
    """Mano hundiendose entre granos secos de cafe dentro de un saco de arpillera."""
    rng = np.random.default_rng(semilla)
    dur = 0.82
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    env = envolvente_ar(n, 0.07, 0.22, 1.3) * (0.60 + 0.40 * np.sin(np.pi * t / dur))
    tasa = 75.0 + 40.0 * np.sin(np.pi * t / dur)
    imp = tren_friccion_stick_slip(n, tasa, rng, ancho_pulso_s=0.0014)
    granos = modos_amortiguados(
        n,
        imp,
        [(1350.0, 18.0, 0.85), (2480.0, 22.0, 1.0), (3920.0, 20.0, 0.62)],
    )
    cuerpo = pasa_banda(ruido_rosa(n, rng), 320.0, 1650.0, orden=3) * 0.42
    sig = env * (0.85 * granos + cuerpo)
    sig = aplicar_eco_corto(sig, [(24.0, 0.16)], 4600.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 5.0, 24.0),
        objetivo_rms_db=-19.5,
        pico_max=0.75,
        usar_activo=True,
    )


def sfx_granos_caer(semilla: int) -> np.ndarray:
    """Chorro seco de granos de cafe cayendo entre los dedos sobre el saco abierto."""
    rng = np.random.default_rng(semilla)
    dur = 1.25
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    env = envolvente_ar(n, 0.06, 0.34, 1.5)
    tasa = 95.0 * (1.0 - 0.55 * (t / dur) ** 1.3) + 18.0 * np.sin(2.0 * np.pi * 3.1 * t)
    imp = tren_friccion_stick_slip(n, np.clip(tasa, 12.0, 140.0), rng, ancho_pulso_s=0.0011)
    chispas = modos_amortiguados(
        n,
        imp,
        [(1680.0, 24.0, 0.90), (2960.0, 26.0, 1.0), (4480.0, 22.0, 0.58), (820.0, 14.0, 0.35)],
    )
    cascada = pasa_banda(rng.standard_normal(n), 1400.0, 5200.0, orden=3) * 0.30
    sig = env * (0.88 * chispas + cascada)
    sig = aplicar_eco_corto(sig, [(28.0, 0.18), (62.0, 0.08)], 5200.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 4.0, 28.0),
        objetivo_rms_db=-19.2,
        pico_max=0.76,
        usar_activo=True,
    )


def sfx_saco_agarrar(semilla: int) -> np.ndarray:
    """Tension de arpillera gruesa y roce de manos al aferrar un saco pesado."""
    rng = np.random.default_rng(semilla)
    dur = 0.72
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    env = envolvente_ar(n, 0.06, 0.22, 1.4)
    lona = pasa_banda(ruido_rosa(n, rng), 180.0, 1280.0, orden=3) * 0.72
    fibra = pasa_banda(rng.standard_normal(n), 1100.0, 3100.0, orden=3) * 0.36
    grano_int = tren_friccion_stick_slip(n, 38.0 + 16.0 * np.sin(np.pi * t / dur), rng, 0.0018)
    grano_res = pasa_banda(grano_int, 650.0, 2200.0, orden=2) * 0.45
    tiron = pulso_impacto(n, [(0.16, 0.85, 0.014), (0.42, 0.70, 0.012)], rng, 0.48)
    bajo = resonador_biquad(tiron, 138.0, 5.5) * 0.85

    sig = env * (lona + fibra + grano_res) + bajo
    sig = aplicar_eco_corto(sig, [(30.0, 0.20)], 3400.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 4.0, 22.0),
        objetivo_rms_db=-19.0,
        pico_max=0.76,
        usar_activo=True,
    )


def sfx_saco_hombro(semilla: int) -> np.ndarray:
    """Saco pesado cayendo y asentandose con peso sordo sobre el hombro."""
    rng = np.random.default_rng(semilla)
    dur = 0.68
    n = int(round(dur * FS))

    exc = pulso_impacto(
        n,
        [(0.020, 1.0, 0.022), (0.140, 0.56, 0.016), (0.260, 0.28, 0.012)],
        rng,
        mezcla_ruido=0.52,
    )
    peso = pasa_bajos(
        modos_amortiguados(
            n,
            exc,
            [(78.0, 7.0, 1.35), (146.0, 9.0, 0.95), (290.0, 11.0, 0.48)],
        ),
        1600.0,
        orden=2,
    )
    arpillera = pasa_banda(ruido_rosa(n, rng), 260.0, 1850.0, orden=3) * envolvente_ar(n, 0.03, 0.30, 1.6) * 0.52
    sig = aplicar_eco_corto(peso + arpillera, [(34.0, 0.24), (74.0, 0.11)], 2800.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 2.0, 26.0),
        objetivo_rms_db=-18.4,
        pico_max=0.80,
        usar_activo=True,
    )


def sfx_paso_pesado(semilla: int, indice: int) -> np.ndarray:
    """Pisada lenta y cargada sobre tablones de almacen con leve crujido de madera."""
    rng = np.random.default_rng(semilla)
    dur = 0.42
    n = int(round(dur * FS))

    f_base = 82.0 + (indice % 3) * 9.0
    exc = pulso_impacto(
        n,
        [(0.012, 1.0, 0.018), (0.088, 0.48, 0.014)],
        rng,
        mezcla_ruido=0.44,
    )
    tablon = pasa_bajos(
        modos_amortiguados(
            n,
            exc,
            [(f_base, 8.0, 1.30), (f_base * 2.15, 11.0, 0.78), (380.0, 13.0, 0.42)],
        ),
        1900.0,
        orden=2,
    )
    crujido_imp = tren_friccion_stick_slip(n, np.full(n, 16.0 + indice * 3.0), rng, 0.0024)
    crujido = modos_amortiguados(
        n,
        crujido_imp,
        [(240.0 + indice * 18.0, 16.0, 0.50), (540.0, 18.0, 0.34)],
    ) * envolvente_ar(n, 0.02, 0.18, 1.5) * 0.42
    sig = aplicar_eco_corto(tablon + crujido, [(32.0, 0.22)], 3200.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 2.0, 20.0),
        objetivo_rms_db=-18.8,
        pico_max=0.78,
        usar_activo=True,
    )


def sfx_cambiar_hombro(semilla: int) -> np.ndarray:
    """Envion, desplazamiento de granos y apoyo nuevo del saco al cambiar de hombro."""
    rng = np.random.default_rng(semilla)
    dur = 0.95
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    env_roce = envolvente_ar(n, 0.08, 0.28, 1.4)
    roce = pasa_banda(ruido_rosa(n, rng), 210.0, 1650.0, orden=3) * env_roce * 0.62
    tasa = 24.0 + 36.0 * np.sin(np.pi * t / dur)
    granos = pasa_banda(tren_friccion_stick_slip(n, tasa, rng, 0.0016), 900.0, 3200.0, orden=2) * env_roce * 0.36
    asiento = pulso_impacto(n, [(0.62, 1.0, 0.022), (0.74, 0.46, 0.015)], rng, 0.48)
    golpe = pasa_bajos(
        modos_amortiguados(n, asiento, [(84.0, 7.5, 1.25), (165.0, 9.5, 0.80), (310.0, 11.0, 0.42)]),
        1750.0,
        orden=2,
    )
    sig = aplicar_eco_corto(roce + granos + golpe, [(36.0, 0.24)], 3100.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 4.0, 26.0),
        objetivo_rms_db=-18.6,
        pico_max=0.80,
        usar_activo=True,
    )


def sfx_saco_golpe(semilla: int) -> np.ndarray:
    """Golpe contundente del saco de 65 kg al caer sobre la tarima de madera."""
    rng = np.random.default_rng(semilla)
    dur = 0.88
    n = int(round(dur * FS))

    exc = pulso_impacto(
        n,
        [(0.010, 1.0, 0.026), (0.062, 0.68, 0.020), (0.145, 0.34, 0.014)],
        rng,
        mezcla_ruido=0.48,
    )
    grave = pasa_bajos(
        modos_amortiguados(
            n,
            exc,
            [(58.0, 6.0, 1.55), (112.0, 8.0, 1.15), (218.0, 10.0, 0.68), (440.0, 11.0, 0.34)],
        ),
        1950.0,
        orden=2,
    )
    tarima = pasa_banda(ruido_rosa(n, rng), 140.0, 1100.0, orden=3) * envolvente_ar(n, 0.01, 0.36, 1.8) * 0.56
    asentamiento = pasa_banda(
        tren_friccion_stick_slip(n, np.linspace(44.0, 8.0, n), rng, 0.0016),
        1100.0,
        3600.0,
        orden=2,
    ) * envolvente_ar(n, 0.08, 0.40, 1.6) * 0.28
    sig = aplicar_eco_corto(grave + tarima + asentamiento, [(42.0, 0.28), (94.0, 0.14)], 2600.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 1.5, 30.0),
        objetivo_rms_db=-17.6,
        pico_max=0.82,
        usar_activo=True,
    )


def sfx_polvo_nube(semilla: int) -> np.ndarray:
    """Soplo seco de polvo fino de cafe levantandose y cayendo tras el golpe del saco."""
    rng = np.random.default_rng(semilla)
    dur = 0.96
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    env = envolvente_ar(n, 0.05, 0.62, 1.9) * np.exp(-1.2 * t / dur)
    aire = pasa_banda(ruido_rosa(n, rng), 360.0, 2600.0, orden=3) * 0.75
    polvo = pasa_banda(rng.standard_normal(n), 2200.0, 6200.0, orden=3) * 0.42
    sig = aplicar_eco_corto(env * (aire + polvo), [(38.0, 0.22)], 4400.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 4.0, 32.0),
        objetivo_rms_db=-20.5,
        pico_max=0.72,
        usar_activo=True,
    )


def sfx_hilo_mojar(semilla: int) -> np.ndarray:
    """Toque breve de la punta del hilo bebiendo tinta o pigmento humedo en una mancha."""
    rng = np.random.default_rng(semilla)
    dur = 0.48
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    env = envolvente_ar(n, 0.025, 0.24, 1.6)
    gota = pulso_impacto(n, [(0.020, 0.90, 0.004), (0.110, 0.55, 0.005)], rng, 0.35)
    burbuja = modos_amortiguados(n, gota, [(480.0, 14.0, 0.95), (920.0, 18.0, 0.72), (1640.0, 20.0, 0.42)])
    absorcion = pasa_banda(ruido_rosa(n, rng), 520.0, 2900.0, orden=3) * env * 0.48
    barrido = 0.22 * np.sin(2.0 * np.pi * (380.0 + 260.0 * (t / dur)) * t) * envolvente_ar(n, 0.03, 0.22, 1.8)
    sig = aplicar_eco_corto(burbuja + absorcion + barrido, [(28.0, 0.20)], 4400.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 2.0, 22.0),
        objetivo_rms_db=-20.0,
        pico_max=0.74,
        usar_activo=True,
    )


def sfx_manchas_eco(semilla: int) -> np.ndarray:
    """Eco suave de pincel humedo cuando responden todas las manchas cercanas de esa tinta."""
    rng = np.random.default_rng(semilla)
    dur = 0.64
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    env = envolvente_ar(n, 0.09, 0.38, 1.7)
    papel = pasa_banda(ruido_rosa(n, rng), 420.0, 2100.0, orden=3) * env * 0.58
    tinta = (
        0.18 * np.sin(2.0 * np.pi * 293.66 * t)
        + 0.14 * np.sin(2.0 * np.pi * 440.0 * t + 0.6)
    ) * env * np.exp(-1.5 * t)
    sig = aplicar_eco_corto(papel + tinta, [(44.0, 0.26), (92.0, 0.14)], 3600.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 6.0, 28.0),
        objetivo_rms_db=-21.5,
        pico_max=0.68,
        usar_activo=True,
    )


def main() -> None:
    piezas = [
        ("carga_costura_abrir.wav", sfx_costura_abrir(520101)),
        ("carga_granos_mano.wav", sfx_granos_mano(520102)),
        ("carga_granos_caer.wav", sfx_granos_caer(520103)),
        ("carga_saco_agarrar.wav", sfx_saco_agarrar(520201)),
        ("carga_saco_hombro.wav", sfx_saco_hombro(520202)),
        ("carga_paso_pesado_01.wav", sfx_paso_pesado(520203, 0)),
        ("carga_paso_pesado_02.wav", sfx_paso_pesado(520204, 1)),
        ("carga_paso_pesado_03.wav", sfx_paso_pesado(520205, 2)),
        ("carga_cambiar_hombro.wav", sfx_cambiar_hombro(520206)),
        ("carga_saco_golpe.wav", sfx_saco_golpe(520207)),
        ("carga_polvo_nube.wav", sfx_polvo_nube(520208)),
        ("carga_hilo_mojar.wav", sfx_hilo_mojar(520301)),
        ("carga_manchas_eco.wav", sfx_manchas_eco(520302)),
    ]
    os.makedirs(SALIDA, exist_ok=True)
    for nombre, senal in piezas:
        ruta = os.path.join(SALIDA, nombre)
        m = guardar_wav(ruta, senal, es_bucle=False)
        print(
            f"{m.nombre}: {m.duracion_s:.2f}s  pico={m.pico:.3f}  "
            f"rms={m.rms_activo_db:.1f}dB  dc={m.dc:+.5f}  centroide={m.centroide_hz:.0f}Hz"
        )


if __name__ == "__main__":
    main()
