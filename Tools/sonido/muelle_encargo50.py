"""Genera los efectos sonoros del muelle y el acto final (encargo 50).

Salida en WAV PCM mono de 16 bits a 48 kHz dentro de
Assets/PortSemblant/Sonido/Muelle/, usando las primitivas de Tools/sonido.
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
    ruido_rosa,
)
from sintesis_base import (  # noqa: E402
    aplicar_eco_corto,
    burbuja_minnaert,
    modos_amortiguados,
    pulso_impacto,
    tren_friccion_stick_slip,
)

SALIDA = os.path.abspath(
    os.path.join(RAIZ_SONIDO, "..", "..", "Assets", "PortSemblant", "Sonido", "Muelle")
)


def sfx_mojar_hilo(semilla: int, variante: int = 0) -> np.ndarray:
    """Punta de hilo de tinta tocando el agua quieta del embarcadero: gota breve y onda que se abre."""
    rng = np.random.default_rng(semilla)
    dur = 1.35
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    sig = np.zeros(n, dtype=np.float64)

    # Contacto inicial del hilo sobre la lamina: una gota oscura contenida y dos microburbujas.
    f0 = 510.0 if variante == 0 else 465.0
    b1 = burbuja_minnaert(f0, 0.032, 3.8, 0.16)
    i1 = int(round(0.035 * FS))
    sig[i1 : i1 + len(b1)] += 0.58 * b1

    b2 = burbuja_minnaert(f0 * 1.34, 0.024, 4.6, 0.12)
    i2 = int(round(0.088 * FS))
    sig[i2 : i2 + len(b2)] += 0.28 * b2

    b3 = burbuja_minnaert(f0 * 0.78, 0.042, 2.4, 0.18)
    i3 = int(round(0.145 * FS))
    sig[i3 : i3 + len(b3)] += 0.24 * b3

    # Onda de agua que se abre y lame despacio el pilote de madera cercano.
    env_onda = envolvente_ar(n, 0.11, 0.88, curva=1.7) * (
        0.55 + 0.45 * np.sin(np.pi * np.clip((t - 0.04) / 1.15, 0.0, 1.0))
    )
    agua = pasa_banda(ruido_rosa(n, rng), 180.0, 1450.0, orden=3) * 0.48
    brillo = pasa_banda(rng.standard_normal(n), 1500.0, 3400.0, orden=2) * 0.14
    lamido = (agua + brillo) * env_onda

    # Levisima resonancia hueca bajo las tablas del embarcadero.
    exc_madera = pulso_impacto(n, [(0.032, 0.35, 0.012)], rng, mezcla_ruido=0.4)
    madera = modos_amortiguados(n, exc_madera, [(118.0, 8.0, 0.65), (214.0, 10.0, 0.35)]) * 0.18

    total = pasa_bajos(sig + lamido + madera, 4200.0, orden=2)
    total = aplicar_eco_corto(total, [(42.0, 0.18), (94.0, 0.09)], 2600.0)
    return normalizar_sonoridad(
        fundido_bordes(total, 4.0, 45.0),
        objetivo_rms_db=-21.5,
        pico_max=0.68,
        usar_activo=True,
    )


def sfx_atar_hilo_final(semilla: int) -> np.ndarray:
    """Nudo suave de la linea en el bolardo y caida lenta del extremo abierto sobre el agua."""
    rng = np.random.default_rng(semilla)
    dur = 1.75
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Roce breve de cuerda / tinta al ceñirse al bolardo (0.04..0.52 s).
    env_roce = np.exp(-((t - 0.24) / 0.16) ** 2)
    tasa = 16.0 + 12.0 * env_roce
    imp = tren_friccion_stick_slip(n, tasa, rng, ancho_pulso_s=0.0025)
    cabo = modos_amortiguados(
        n,
        imp,
        [(310.0, 10.0, 0.75), (620.0, 12.0, 0.45), (1180.0, 11.0, 0.22)],
    ) * env_roce * 0.65

    # Toque suave en el agua al soltarse el extremo libre (0.48..1.65 s).
    agua_sig = np.zeros(n, dtype=np.float64)
    for dt_b, f_b, amp_b in ((0.48, 390.0, 0.42), (0.61, 470.0, 0.25), (0.76, 330.0, 0.20)):
        b = burbuja_minnaert(f_b, 0.040, 2.6, 0.20)
        idx = int(round(dt_b * FS))
        fin = min(n, idx + len(b))
        agua_sig[idx:fin] += amp_b * b[: fin - idx]

    env_corriente = np.clip((t - 0.40) / 0.35, 0.0, 1.0) * np.exp(-np.maximum(0.0, t - 0.65) / 0.62)
    corriente = pasa_banda(ruido_rosa(n, rng), 140.0, 1250.0, orden=3) * env_corriente * 0.55

    total = pasa_bajos(cabo + agua_sig + corriente, 3800.0, orden=2)
    total = aplicar_eco_corto(total, [(55.0, 0.16), (118.0, 0.08)], 2400.0)
    return normalizar_sonoridad(
        fundido_bordes(total, 6.0, 60.0),
        objetivo_rms_db=-21.0,
        pico_max=0.70,
        usar_activo=True,
    )


def sfx_reflejo_llega(semilla: int) -> np.ndarray:
    """Respiracion minima del agua oscura cuando asoma primero el reflejo de la figura que llega."""
    rng = np.random.default_rng(semilla)
    dur = 2.40
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    env = envolvente_ar(n, 0.55, 1.25, curva=1.8) * (0.72 + 0.28 * np.sin(2.0 * np.pi * 0.45 * t))
    mar_bajo = pasa_banda(ruido_rosa(n, rng), 95.0, 680.0, orden=3) * 0.65
    espuma_suave = pasa_banda(ruido_rosa(n, rng), 700.0, 1850.0, orden=2) * 0.22
    total = (mar_bajo + espuma_suave) * env
    total = pasa_bajos(total, 2400.0, orden=2)
    return normalizar_sonoridad(
        fundido_bordes(total, 20.0, 90.0),
        objetivo_rms_db=-24.0,
        pico_max=0.55,
        usar_activo=True,
    )


def main() -> None:
    os.makedirs(SALIDA, exist_ok=True)
    piezas = {
        "muelle_mojar_hilo_01.wav": sfx_mojar_hilo(5001, 0),
        "muelle_mojar_hilo_02.wav": sfx_mojar_hilo(5002, 1),
        "muelle_atar_hilo_final.wav": sfx_atar_hilo_final(5010),
        "muelle_reflejo_llega.wav": sfx_reflejo_llega(5020),
    }
    for nombre, muestras in piezas.items():
        ruta = os.path.join(SALIDA, nombre)
        guardar_wav(ruta, muestras, FS)
        print(f"Generado: {ruta} ({len(muestras) / FS:.2f} s)")


if __name__ == "__main__":
    main()
