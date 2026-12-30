"""Genera los efectos sonoros propios de la Casa de la Postal y el gesto del hilo en Barrio Viejo (Mundo 5).

Todos los archivos salen en WAV PCM mono de 16 bits a 48 kHz dentro de
Assets/PortSemblant/Sonido/CasaMundo5/, usando el sistema comun de Tools/sonido.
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
    os.path.join(RAIZ_SONIDO, "..", "..", "Assets", "PortSemblant", "Sonido", "CasaMundo5")
)


def sfx_silla_levantar(semilla: int) -> np.ndarray:
    """Madera ligera de silla levantada del suelo con crujido calido de ensamble."""
    rng = np.random.default_rng(semilla)
    dur = 0.62
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    exc = pulso_impacto(
        n,
        [(0.025, 0.85, 0.008), (0.14, 0.52, 0.006), (0.31, 0.34, 0.005)],
        rng,
        mezcla_ruido=0.40,
    )
    madera = modos_amortiguados(
        n, exc, [(185.0, 12.0, 1.0), (390.0, 15.0, 0.72), (760.0, 16.0, 0.44), (1380.0, 14.0, 0.24)]
    )
    roce = pasa_banda(ruido_rosa(n, rng), 240.0, 1400.0, orden=3) * envolvente_ar(n, 0.04, 0.22, 1.4) * 0.36
    sig = aplicar_eco_corto(madera + roce, [(22.0, 0.24), (52.0, 0.12)], 3400.0)
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 22.0), objetivo_rms_db=-19.5, pico_max=0.76, usar_activo=True)


def sfx_silla_arrimar(semilla: int) -> np.ndarray:
    """Patas de silla deslizandose sobre piedra y alfombra hasta asentarse junto a la mesa."""
    rng = np.random.default_rng(semilla)
    dur = 0.92
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    tasa = np.linspace(26.0, 16.0, n) + 3.0 * np.sin(2.0 * np.pi * 4.5 * t)
    imp = tren_friccion_stick_slip(n, tasa, rng, ancho_pulso_s=0.0028)
    arrastre = modos_amortiguados(
        n, imp, [(210.0, 11.0, 1.0), (465.0, 14.0, 0.78), (920.0, 16.0, 0.42)]
    ) * envolvente_ar(n, 0.06, 0.28, 1.5)
    apoyo = pulso_impacto(n, [(0.68, 1.0, 0.012), (0.76, 0.56, 0.009)], rng, 0.34)
    golpe = modos_amortiguados(n, apoyo, [(135.0, 9.0, 1.15), (290.0, 12.0, 0.68), (610.0, 11.0, 0.34)])
    sig = aplicar_eco_corto(0.66 * arrastre + 0.85 * golpe, [(24.0, 0.22), (56.0, 0.10)], 3600.0)
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 24.0), objetivo_rms_db=-19.0, pico_max=0.78, usar_activo=True)


def sfx_plato_servir(semilla: int) -> np.ndarray:
    """Plato de loza asentado sobre mesa de madera, toque de cuchara y calidez domestica."""
    rng = np.random.default_rng(semilla)
    dur = 0.88
    n = int(round(dur * FS))

    exc_mad = pulso_impacto(n, [(0.025, 0.90, 0.010), (0.10, 0.42, 0.006)], rng, 0.32)
    mesa = modos_amortiguados(n, exc_mad, [(148.0, 10.0, 1.10), (320.0, 12.0, 0.65), (690.0, 11.0, 0.32)])

    exc_loza = pulso_impacto(n, [(0.028, 0.92, 0.0028), (0.115, 0.54, 0.0024), (0.42, 0.62, 0.0020)], rng, 0.20)
    loza = modos_amortiguados(
        n,
        exc_loza,
        [(1340.0, 26.0, 0.85), (2480.0, 24.0, 0.56), (3920.0, 20.0, 0.28), (820.0, 18.0, 0.40)],
    )
    sig = aplicar_eco_corto(0.75 * mesa + 0.72 * loza, [(22.0, 0.22), (50.0, 0.11)], 4800.0)
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 24.0), objetivo_rms_db=-19.2, pico_max=0.76, usar_activo=True)


def sfx_papel_pegar(semilla: int) -> np.ndarray:
    """Hoja gruesa de dibujo desplegada y presionada con la palma contra el estuco de la pared."""
    rng = np.random.default_rng(semilla)
    dur = 0.72
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    env = envolvente_ar(n, 0.05, 0.22, 1.4) * (0.55 + 0.45 * np.sin(np.pi * np.clip(t / dur * 1.4, 0.0, 1.4)) ** 2)
    papel = pasa_banda(rng.standard_normal(n), 900.0, 4200.0, orden=3) * env * 0.55
    mano = pasa_banda(ruido_rosa(n, rng), 260.0, 1250.0, orden=3) * env * 0.65
    palma = pulso_impacto(n, [(0.38, 0.78, 0.012), (0.54, 0.52, 0.010)], rng, 0.48)
    muro = modos_amortiguados(n, palma, [(165.0, 9.0, 0.90), (380.0, 10.0, 0.48)])
    sig = aplicar_eco_corto(papel + mano + 0.65 * muro, [(20.0, 0.20)], 4400.0)
    return normalizar_sonoridad(fundido_bordes(sig, 3.0, 22.0), objetivo_rms_db=-20.0, pico_max=0.74, usar_activo=True)


def sfx_mesa_arrastrar(semilla: int) -> np.ndarray:
    """Mesa pesada de madera empujada con fuerza contra la pared sobre las losas."""
    rng = np.random.default_rng(semilla)
    dur = 1.28
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    env = envolvente_ar(n, 0.08, 0.24, 1.4) * (0.65 + 0.35 * np.sin(np.pi * t / dur) ** 1.2)
    tasa = np.linspace(15.0, 24.0, n) + 4.0 * np.sin(2.0 * np.pi * 2.6 * t)
    imp = tren_friccion_stick_slip(n, tasa, rng, ancho_pulso_s=0.0038)
    graves = pasa_bajos(
        modos_amortiguados(n, imp, [(94.0, 8.0, 1.35), (178.0, 10.0, 0.92), (355.0, 12.0, 0.56)]),
        1800.0,
        orden=2,
    ) * env
    losa = pasa_banda(ruido_rosa(n, rng), 180.0, 1250.0, orden=3) * env * 0.58
    tope_pared = pulso_impacto(n, [(1.06, 1.0, 0.016), (1.14, 0.45, 0.010)], rng, 0.36)
    golpe = modos_amortiguados(n, tope_pared, [(112.0, 8.0, 1.25), (240.0, 10.0, 0.72), (510.0, 10.0, 0.32)])
    sig = aplicar_eco_corto(0.75 * graves + losa + 0.90 * golpe, [(26.0, 0.25), (60.0, 0.12)], 3200.0)
    return normalizar_sonoridad(fundido_bordes(sig, 5.0, 26.0), objetivo_rms_db=-18.5, pico_max=0.80, usar_activo=True)


def sfx_puerta_abrir(semilla: int) -> np.ndarray:
    """Puerta de madera empujada de par en par con argolla de hierro y tope firme."""
    rng = np.random.default_rng(semilla)
    dur = 0.96
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    tasa = 22.0 + 18.0 * np.sin(np.pi * t / dur)
    imp = tren_friccion_stick_slip(n, tasa, rng, ancho_pulso_s=0.0022)
    bisagra = modos_amortiguados(
        n, imp, [(290.0, 16.0, 0.85), (610.0, 22.0, 0.72), (1180.0, 24.0, 0.42)]
    ) * envolvente_ar(n, 0.06, 0.24, 1.5)
    argolla = pulso_impacto(n, [(0.08, 0.75, 0.003), (0.72, 0.95, 0.004)], rng, 0.28)
    hierro = modos_amortiguados(n, argolla, [(940.0, 24.0, 0.75), (1890.0, 22.0, 0.52), (3120.0, 18.0, 0.24)])
    tope = pulso_impacto(n, [(0.74, 1.0, 0.014)], rng, 0.36)
    madera = modos_amortiguados(n, tope, [(128.0, 9.0, 1.2), (275.0, 11.0, 0.68)])
    sig = aplicar_eco_corto(0.55 * bisagra + 0.58 * hierro + 0.88 * madera, [(28.0, 0.24), (62.0, 0.11)], 4200.0)
    return normalizar_sonoridad(fundido_bordes(sig, 3.0, 24.0), objetivo_rms_db=-18.8, pico_max=0.78, usar_activo=True)


def sfx_pasos_fiesta(semilla: int) -> np.ndarray:
    """Pasos animados y roce de ropa de varias personas cruzando el umbral abierto."""
    rng = np.random.default_rng(semilla)
    dur = 1.35
    n = int(round(dur * FS))

    tiempos = [0.08, 0.26, 0.42, 0.58, 0.74, 0.91, 1.08, 1.22]
    golpes = [(ts, float(rng.uniform(0.58, 1.0)), float(rng.uniform(0.008, 0.013))) for ts in tiempos]
    exc = pulso_impacto(n, golpes, rng, mezcla_ruido=0.45)
    pasos = modos_amortiguados(
        n, exc, [(125.0, 8.0, 1.15), (285.0, 10.0, 0.72), (640.0, 11.0, 0.42), (1240.0, 10.0, 0.24)]
    )
    tela = pasa_banda(ruido_rosa(n, rng), 520.0, 2800.0, orden=3) * envolvente_ar(n, 0.10, 0.25, 1.4) * 0.34
    sig = aplicar_eco_corto(pasos + tela, [(32.0, 0.26), (72.0, 0.14)], 3800.0)
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 26.0), objetivo_rms_db=-19.2, pico_max=0.76, usar_activo=True)


def sfx_gesto_soltar(semilla: int) -> np.ndarray:
    """Chasquido suave de tinta y cuerda al dejar un intervalo suelto en el aire."""
    rng = np.random.default_rng(semilla)
    dur = 0.42
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    exc = pulso_impacto(n, [(0.016, 0.90, 0.004)], rng, 0.42)
    cuerda = modos_amortiguados(n, exc, [(340.0, 18.0, 0.85), (680.0, 20.0, 0.52), (1280.0, 16.0, 0.28)])
    aire = pasa_banda(rng.standard_normal(n), 800.0, 3200.0, orden=3) * np.exp(-t * 11.0) * 0.30
    sig = aplicar_eco_corto(cuerda + aire, [(24.0, 0.22)], 4200.0)
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 18.0), objetivo_rms_db=-20.5, pico_max=0.72, usar_activo=True)


def sfx_gesto_variacion(indice: int, semilla: int) -> np.ndarray:
    """Cuatro respuestas sonoras distintas cuando un vecino retoma y completa el intervalo suelto."""
    rng = np.random.default_rng(semilla)
    dur = 0.95
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    if indice == 0:
        # Cadencia de marimba de madera (tres golpes calidos ascendentes).
        notas = [(0.04, 392.0, 0.85), (0.24, 493.88, 0.95), (0.46, 587.33, 0.80)]
        sig = np.zeros(n, dtype=np.float64)
        for t0, f0, amp in notas:
            exc = pulso_impacto(n, [(t0, amp, 0.005)], rng, 0.25)
            sig += modos_amortiguados(n, exc, [(f0, 22.0, 1.0), (f0 * 2.98, 28.0, 0.38), (f0 * 0.5, 14.0, 0.22)])
    elif indice == 1:
        # Dos pulsos de cuerda pulsada calida (re menor abierto).
        notas = [(0.05, 293.66, 0.95), (0.34, 440.0, 0.82)]
        sig = np.zeros(n, dtype=np.float64)
        for t0, f0, amp in notas:
            exc = pulso_impacto(n, [(t0, amp, 0.003)], rng, 0.32)
            sig += modos_amortiguados(
                n, exc, [(f0, 32.0, 1.0), (f0 * 2.0, 30.0, 0.58), (f0 * 3.0, 26.0, 0.30), (f0 * 4.0, 22.0, 0.14)]
            )
    elif indice == 2:
        # Tintineo suave de farol de cristal y aro de laton.
        exc = pulso_impacto(n, [(0.04, 0.90, 0.0025), (0.28, 0.68, 0.0025)], rng, 0.18)
        sig = modos_amortiguados(
            n, exc, [(880.0, 36.0, 0.90), (1320.0, 34.0, 0.65), (2110.0, 30.0, 0.38), (528.0, 24.0, 0.40)]
        )
    else:
        # Dos palmas secas y golpe alegre de parche de tambor.
        exc_p = pulso_impacto(n, [(0.06, 0.90, 0.008), (0.26, 0.82, 0.008)], rng, 0.72)
        palmas = pasa_banda(exc_p, 750.0, 2900.0, orden=3) * 1.4
        exc_t = pulso_impacto(n, [(0.48, 1.0, 0.012)], rng, 0.30)
        tambor = modos_amortiguados(n, exc_t, [(168.0, 14.0, 1.15), (295.0, 16.0, 0.65), (470.0, 14.0, 0.32)])
        sig = palmas + tambor

    sig = aplicar_eco_corto(sig, [(30.0, 0.24), (68.0, 0.12)], 4800.0)
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 28.0), objetivo_rms_db=-19.5, pico_max=0.75, usar_activo=True)


def main() -> None:
    piezas = [
        ("casa_silla_levantar.wav", sfx_silla_levantar(510101)),
        ("casa_silla_arrimar.wav", sfx_silla_arrimar(510102)),
        ("casa_plato_servir.wav", sfx_plato_servir(510103)),
        ("casa_papel_pegar.wav", sfx_papel_pegar(510104)),
        ("casa_mesa_arrastrar.wav", sfx_mesa_arrastrar(510201)),
        ("casa_puerta_abrir.wav", sfx_puerta_abrir(510202)),
        ("casa_pasos_fiesta.wav", sfx_pasos_fiesta(510203)),
        ("casa_gesto_soltar.wav", sfx_gesto_soltar(510300)),
        ("casa_gesto_var_0.wav", sfx_gesto_variacion(0, 510301)),
        ("casa_gesto_var_1.wav", sfx_gesto_variacion(1, 510302)),
        ("casa_gesto_var_2.wav", sfx_gesto_variacion(2, 510303)),
        ("casa_gesto_var_3.wav", sfx_gesto_variacion(3, 510304)),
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
