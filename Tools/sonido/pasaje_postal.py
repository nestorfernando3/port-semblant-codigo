"""Genera los efectos sonoros propios de la escena de la postal del Pasaje (Mundo 3).

Todos los archivos salen en WAV PCM mono de 16 bits a 48 kHz dentro de
Assets/PortSemblant/Sonido/Mundo3/, usando el sistema comun de Tools/sonido.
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
    os.path.join(RAIZ_SONIDO, "..", "..", "Assets", "PortSemblant", "Sonido", "Mundo3")
)


def sfx_obturador(semilla: int, segundo: bool = False) -> np.ndarray:
    """Golpe de obturador de fuelle antiguo: apertura seca, escape breve y cierre."""
    rng = np.random.default_rng(semilla)
    dur = 0.56 if segundo else 0.46
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    apertura = 0.014
    cierre = 0.135 if segundo else 0.095
    rearme = cierre + (0.145 if segundo else 0.125)
    golpes = [
        (apertura, 1.0, 0.0024),
        (cierre, 0.88 if segundo else 0.82, 0.0024),
        (rearme, 0.52, 0.0040),
    ]
    exc = pulso_impacto(n, golpes, rng, mezcla_ruido=0.46)

    f_laton = 1760.0 if segundo else 1920.0
    mecanismo = modos_amortiguados(
        n,
        exc,
        [
            (f_laton, 24.0, 1.0),
            (f_laton * 1.72, 22.0, 0.72),
            (f_laton * 2.55, 18.0, 0.42),
            (540.0 if segundo else 640.0, 14.0, 0.58),
            (225.0, 10.0, 0.48 if segundo else 0.34),
        ],
    )
    escape = np.zeros(n, dtype=np.float64)
    i1, i2 = int(round(apertura * FS)), int(round(cierre * FS))
    if i2 > i1 + 64:
        tt = np.arange(i2 - i1, dtype=np.float64) / FS
        escape[i1:i2] = 0.22 * np.sin(2.0 * np.pi * 440.0 * tt) * (
            0.5 + 0.5 * np.sin(2.0 * np.pi * 58.0 * tt)
        )
    sig = aplicar_eco_corto(mecanismo + escape, [(28.0, 0.24), (62.0, 0.10)], 5200.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 1.5, 18.0),
        objetivo_rms_db=-19.0,
        pico_max=0.78,
        usar_activo=True,
    )


def sfx_mimbre_roce(semilla: int) -> np.ndarray:
    """Roce y arrastre de cesta de mimbre pesada sobre las losas de la galeria."""
    rng = np.random.default_rng(semilla)
    dur = 1.05
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    env = envolvente_ar(n, 0.08, 0.22, 1.4) * (
        0.65 + 0.35 * np.sin(np.pi * np.clip(t / dur * 1.8, 0.0, 1.8)) ** 2
    )
    losa = pasa_banda(ruido_rosa(n, rng), 260.0, 1650.0, orden=3) * 0.62
    cana = pasa_banda(rng.standard_normal(n), 1150.0, 4200.0, orden=3) * 0.48

    tasa = np.linspace(14.0, 24.0, n) + 4.0 * np.sin(2.0 * np.pi * 2.8 * t)
    imp = tren_friccion_stick_slip(n, tasa, rng, ancho_pulso_s=0.0026)
    crujidos = modos_amortiguados(
        n,
        imp,
        [(480.0, 13.0, 0.90), (890.0, 15.0, 0.65), (1540.0, 14.0, 0.38)],
    )
    sig = env * (losa + cana + 0.70 * crujidos)
    sig = aplicar_eco_corto(sig, [(32.0, 0.20)], 3800.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 6.0, 26.0),
        objetivo_rms_db=-19.5,
        pico_max=0.76,
        usar_activo=True,
    )


def sfx_cesta_apoyo(semilla: int) -> np.ndarray:
    """Peso de la cesta de mimbre y vasijas al apoyarla con firmeza sobre el suelo."""
    rng = np.random.default_rng(semilla)
    dur = 0.50
    n = int(round(dur * FS))

    exc = pulso_impacto(
        n,
        [(0.014, 1.0, 0.016), (0.095, 0.46, 0.010), (0.165, 0.24, 0.007)],
        rng,
        mezcla_ruido=0.36,
    )
    peso = pasa_bajos(
        modos_amortiguados(
            n,
            exc,
            [(108.0, 9.0, 1.25), (195.0, 11.0, 0.80), (410.0, 12.0, 0.55), (780.0, 10.0, 0.32)],
        ),
        2400.0,
        orden=2,
    )
    # Breve toque interior de vasija de loza al asentarse la cesta.
    exc_loza = pulso_impacto(n, [(0.055, 0.48, 0.003), (0.13, 0.28, 0.003)], rng, 0.22)
    loza = modos_amortiguados(n, exc_loza, [(1280.0, 28.0, 0.55), (2410.0, 22.0, 0.32)]) * 0.32
    sig = aplicar_eco_corto(peso + loza, [(30.0, 0.22), (68.0, 0.10)], 3600.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 2.0, 24.0),
        objetivo_rms_db=-18.8,
        pico_max=0.78,
        usar_activo=True,
    )


def sfx_marco_abrir(semilla: int) -> np.ndarray:
    """Apertura firme de un ala de madera del marco sobre bisagra de hierro."""
    rng = np.random.default_rng(semilla)
    dur = 0.96
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    tasa = 18.0 + 16.0 * np.sin(np.pi * t / dur)
    imp = tren_friccion_stick_slip(n, tasa, rng, ancho_pulso_s=0.0024)
    bisagra = modos_amortiguados(
        n,
        imp,
        [(235.0, 14.0, 0.95), (520.0, 18.0, 0.72), (1090.0, 20.0, 0.36)],
    ) * envolvente_ar(n, 0.08, 0.26, 1.5)
    madera = pasa_banda(ruido_rosa(n, rng), 320.0, 1800.0, orden=3) * envolvente_ar(n, 0.06, 0.30, 1.5) * 0.45
    tope = pulso_impacto(n, [(0.78, 0.90, 0.010)], rng, 0.30)
    golpe_tope = modos_amortiguados(n, tope, [(168.0, 11.0, 1.0), (360.0, 12.0, 0.62), (720.0, 10.0, 0.30)])
    sig = aplicar_eco_corto(0.62 * bisagra + madera + 0.80 * golpe_tope, [(30.0, 0.22)], 4000.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 4.0, 24.0),
        objetivo_rms_db=-19.2,
        pico_max=0.76,
        usar_activo=True,
    )


def sfx_telon_tensar(semilla: int) -> np.ndarray:
    """Tela gruesa del telon al doblarse hacia delante y quedar tensa."""
    rng = np.random.default_rng(semilla)
    dur = 1.08
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    env = envolvente_ar(n, 0.09, 0.28, 1.5) * (
        0.55 + 0.45 * np.sin(np.pi * np.clip(t / dur * 1.4, 0.0, 1.4)) ** 2
    )
    lona = pasa_banda(ruido_rosa(n, rng), 210.0, 1480.0, orden=3) * env
    fibra = pasa_banda(rng.standard_normal(n), 950.0, 3400.0, orden=3) * env * 0.42
    # Chasquido tenso de la tela al rematar el pliegue.
    tenso = pulso_impacto(n, [(0.74, 0.95, 0.014), (0.86, 0.48, 0.010)], rng, 0.55)
    cuerpo_tenso = modos_amortiguados(n, tenso, [(142.0, 8.0, 1.15), (295.0, 10.0, 0.70), (620.0, 9.0, 0.35)])
    sig = aplicar_eco_corto(0.75 * lona + fibra + 0.85 * cuerpo_tenso, [(32.0, 0.22)], 3800.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 5.0, 26.0),
        objetivo_rms_db=-19.0,
        pico_max=0.78,
        usar_activo=True,
    )


def sfx_pincelada(semilla: int, segunda: bool = False) -> np.ndarray:
    """Pincelada ancha y audible de acrilico oscuro sobre lienzo tenso."""
    rng = np.random.default_rng(semilla)
    dur = 0.56 if segunda else 0.70
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    u = t / dur

    env = envolvente_ar(n, 0.045, 0.16, 1.4) * (0.62 + 0.38 * np.sin(np.pi * u) ** 1.2)
    ruido = rng.standard_normal(n)
    rosa = ruido_rosa(n, rng)
    cerda_baja = pasa_banda(rosa, 380.0, 1750.0, orden=3)
    cerda_alta = pasa_banda(ruido, 1650.0, 4400.0, orden=3)
    arrastre = env * ((0.85 - 0.25 * u) * cerda_baja + (0.45 + 0.35 * u) * cerda_alta)

    # Resonancia seca del bastidor bajo la presion inicial del pincel.
    toque = pulso_impacto(n, [(0.028, 0.80, 0.008)], rng, 0.45)
    bastidor = resonador_biquad(toque, 260.0 if segunda else 225.0, 6.5) * 0.55
    sig = aplicar_eco_corto(arrastre + bastidor, [(26.0, 0.18)], 4600.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 3.0, 20.0),
        objetivo_rms_db=-19.0,
        pico_max=0.76,
        usar_activo=True,
    )


def sfx_esquina_sujetar(semilla: int) -> np.ndarray:
    """Pinza de madera y tela sujeta al montante del marco."""
    rng = np.random.default_rng(semilla)
    dur = 0.44
    n = int(round(dur * FS))

    exc = pulso_impacto(
        n,
        [(0.015, 0.72, 0.004), (0.095, 1.0, 0.005), (0.18, 0.44, 0.004)],
        rng,
        mezcla_ruido=0.38,
    )
    pinza = modos_amortiguados(
        n,
        exc,
        [(310.0, 14.0, 1.0), (680.0, 16.0, 0.74), (1460.0, 18.0, 0.48), (2420.0, 14.0, 0.26)],
    )
    tela = pasa_banda(ruido_rosa(n, rng), 420.0, 1850.0, orden=2) * envolvente_ar(n, 0.01, 0.12, 1.5) * 0.28
    sig = aplicar_eco_corto(pinza + tela, [(28.0, 0.22)], 4400.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 1.5, 18.0),
        objetivo_rms_db=-19.0,
        pico_max=0.76,
        usar_activo=True,
    )


def main() -> None:
    piezas = [
        ("postal_obturador_01.wav", sfx_obturador(480101, segundo=False)),
        ("postal_obturador_02.wav", sfx_obturador(480102, segundo=True)),
        ("postal_mimbre_roce.wav", sfx_mimbre_roce(480201)),
        ("postal_cesta_apoyo.wav", sfx_cesta_apoyo(480202)),
        ("postal_marco_abrir.wav", sfx_marco_abrir(480301)),
        ("postal_telon_tensar.wav", sfx_telon_tensar(480401)),
        ("postal_pincelada_01.wav", sfx_pincelada(480501, segunda=False)),
        ("postal_pincelada_02.wav", sfx_pincelada(480502, segunda=True)),
        ("postal_esquina_sujetar.wav", sfx_esquina_sujetar(480601)),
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
