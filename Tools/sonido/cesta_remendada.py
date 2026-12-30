"""Genera las variantes sonoras de la cesta remendada y los tirones del nudo (Encargo 54).

Salida: WAV PCM mono de 16 bits a 48 kHz en Assets/PortSemblant/Sonido/Continuidad/:
  - cesta_nudo_01.wav, cesta_nudo_02.wav, cesta_nudo_03.wav (doble tirón)
  - cesta_nudo_uno_01.wav, cesta_nudo_uno_02.wav (tirón único breve)

Cada pieza sigue el ritmo real del gesto (duración ~1,05 s para un tirón y ~1,60 s para dos):
  1. Crujido discreto de palma seca al apoyar la cesta en la cadera y rozar el nudo con el pulgar.
  2. Primer tirón corto de hilo tenso sobre el asa rota.
  3. Si corresponde a doble tirón: breve pausa humana (~0,17 s) y segundo tirón ligeramente más tirante.
  4. Reposo breve de la fibra.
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
    modos_amortiguados,
    pulso_impacto,
    tren_friccion_stick_slip,
)

SALIDA = os.path.abspath(
    os.path.join(RAIZ_SONIDO, "..", "..", "Assets", "PortSemblant", "Sonido", "Continuidad")
)


def _ventana_gaussiana(t: np.ndarray, centro: float, sigma: float) -> np.ndarray:
    return np.exp(-0.5 * ((t - centro) / max(sigma, 1e-4)) ** 2)


def _tramo_tiron_nudo(
    n: int,
    t: np.ndarray,
    t_inicio: float,
    duracion: float,
    tension: float,
    rng: np.random.Generator,
    escala_freq: float,
) -> np.ndarray:
    """Sintetiza un tirón corto de hilo apretándose sobre fibra seca de palma."""
    salida = np.zeros(n, dtype=np.float64)
    i0 = int(round(t_inicio * FS))
    m = max(64, int(round(duracion * FS)))
    if i0 >= n:
        return salida
    fin = min(n, i0 + m)
    ml = fin - i0
    tt = np.arange(ml, dtype=np.float64) / FS
    u = tt / max(duracion, 1e-4)

    # Envolvente de tirón seco: ataque ágil, pico en el primer tercio y corte limpio al fijar el nudo.
    env = envolvente_ar(ml, 0.014, duracion * 0.58, curva=1.5) * (0.45 + 0.55 * np.sin(np.pi * np.clip(u, 0.0, 1.0)) ** 0.85)

    # Fricción de hilo retorcido pasando por el lazo (acelera al ceñirse).
    tasa = 26.0 + 36.0 * (u ** 1.15)
    imp_hilo = tren_friccion_stick_slip(ml, tasa, rng, ancho_pulso_s=0.0018)
    hilo_tensado = modos_amortiguados(
        ml,
        imp_hilo,
        [
            (460.0 * escala_freq * tension, 11.0, 0.65),
            (1040.0 * escala_freq * tension, 13.0, 0.95),
            (1960.0 * escala_freq * tension, 14.0, 0.72),
            (3150.0 * escala_freq, 10.0, 0.34),
        ],
    )

    # Roce áspero del hilo contra la fibra de palma (banda media-alta discreta).
    roce_hilo = pasa_banda(rng.standard_normal(ml), 1150.0, 3900.0, orden=3) * 0.44
    roce_cuerpo = pasa_banda(ruido_rosa(ml, rng), 420.0, 1750.0, orden=3) * 0.50

    # Pequeño chasquido seco de la caña de palma al ceder bajo el tirón.
    exc_cana = pulso_impacto(
        ml,
        [
            (0.018, 0.72, 0.0024),
            (0.056, 0.95, 0.0028),
            (0.104, 0.42, 0.0022),
        ],
        rng,
        mezcla_ruido=0.45,
    )
    cana = modos_amortiguados(
        ml,
        exc_cana,
        [
            (310.0 * escala_freq, 10.0, 0.90),
            (690.0 * escala_freq, 12.0, 0.75),
            (1480.0 * escala_freq, 13.0, 0.45),
        ],
    )

    tramo = env * (0.78 * hilo_tensado + 0.46 * roce_hilo + 0.38 * roce_cuerpo + 0.62 * cana)
    salida[i0:fin] += tramo
    return salida


def sfx_cesta_nudo(
    semilla: int,
    duracion_s: float,
    t_tiron_1: float,
    t_tiron_2: float | None,
    escala_freq: float,
) -> np.ndarray:
    """Variante discreta de fibra de palma crujiendo y uno o dos tirones cortos del nudo."""
    rng = np.random.default_rng(semilla)
    n = int(round(duracion_s * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # 1. Apoyo suave de la cesta en la cadera y crujido de palma seca (0,04..0,48 s).
    env_apoyo = _ventana_gaussiana(t, 0.21, 0.12)
    tasa_palma = 12.0 + 14.0 * env_apoyo + 3.0 * np.sin(2.0 * np.pi * 4.5 * t)
    imp_palma = tren_friccion_stick_slip(n, tasa_palma, rng, ancho_pulso_s=0.0028)
    crujido_palma = modos_amortiguados(
        n,
        imp_palma,
        [
            (255.0 * escala_freq, 8.5, 0.95),
            (540.0 * escala_freq, 11.0, 0.85),
            (1160.0 * escala_freq, 13.0, 0.58),
            (2280.0 * escala_freq, 11.0, 0.30),
        ],
    )
    roce_palma = pasa_banda(ruido_rosa(n, rng), 520.0, 2600.0, orden=3) * 0.36
    capa_apoyo = env_apoyo * (0.72 * crujido_palma + roce_palma)

    # 2. Paso breve del pulgar sobre el nudo de hilo (0,34..0,52 s), muy íntimo.
    env_pulgar = _ventana_gaussiana(t, (t_tiron_1 - 0.13), 0.065)
    capa_pulgar = env_pulgar * pasa_banda(ruido_rosa(n, rng), 880.0, 3100.0, orden=2) * 0.24

    # 3. Uno o dos tirones cortos para apretar el nudo.
    tiron_1 = _tramo_tiron_nudo(n, t, t_tiron_1, 0.195, tension=1.00, rng=rng, escala_freq=escala_freq)
    if t_tiron_2 is not None:
        tiron_2 = _tramo_tiron_nudo(n, t, t_tiron_2, 0.210, tension=1.08, rng=rng, escala_freq=escala_freq) * 1.12
        t_ultimo = t_tiron_2
    else:
        tiron_2 = np.zeros(n, dtype=np.float64)
        t_ultimo = t_tiron_1

    # 4. Asentamiento breve de la fibra de palma tras el último tirón.
    env_reposo = _ventana_gaussiana(t, t_ultimo + 0.24, 0.080)
    exc_reposo = pulso_impacto(
        n,
        [(t_ultimo + 0.20, 0.34, 0.0030), (t_ultimo + 0.28, 0.22, 0.0032)],
        rng,
        mezcla_ruido=0.40,
    )
    reposo_palma = modos_amortiguados(
        n,
        exc_reposo,
        [(285.0 * escala_freq, 9.0, 0.80), (640.0 * escala_freq, 11.0, 0.55)],
    ) + env_reposo * pasa_banda(ruido_rosa(n, rng), 450.0, 1900.0, orden=2) * 0.18

    mezcla = 0.58 * capa_apoyo + capa_pulgar + 0.96 * tiron_1 + 1.00 * tiron_2 + 0.42 * reposo_palma
    # Suaviza agudos excesivos para conservar carácter íntimo y discreto sin estridencia.
    mezcla = pasa_bajos(mezcla, 4600.0, orden=2)
    mezcla = fundido_bordes(mezcla, entrada_ms=6.0, salida_ms=34.0)

    # Discretas: nivel moderado y techo prudente para acompañar sin invadir la escena.
    return normalizar_sonoridad(
        mezcla,
        objetivo_rms_db=-24.5,
        pico_max=0.56,
        usar_activo=True,
        periodico=False,
    )


def main() -> None:
    especificaciones = [
        ("cesta_nudo_01.wav", 540101, 1.58, 0.52, 0.91, 1.00),
        ("cesta_nudo_02.wav", 540102, 1.66, 0.55, 0.97, 0.95),
        ("cesta_nudo_03.wav", 540103, 1.54, 0.50, 0.86, 1.06),
        ("cesta_nudo_uno_01.wav", 540201, 1.08, 0.50, None, 1.01),
        ("cesta_nudo_uno_02.wav", 540202, 1.04, 0.48, None, 0.96),
    ]
    os.makedirs(SALIDA, exist_ok=True)
    for nombre, sem, dur, t1, t2, esc in especificaciones:
        senal = sfx_cesta_nudo(sem, dur, t1, t2, esc)
        ruta = os.path.join(SALIDA, nombre)
        m = guardar_wav(ruta, senal, es_bucle=False)
        print(
            f"[WAV] {m.nombre}: {m.duracion_s:.2f}s | 48kHz mono | pico={m.pico:.3f} "
            f"({m.pico_db:.1f}dB) | rms_activo={m.rms_activo_db:.1f}dB | "
            f"dc={m.dc:+.6f} | centroide={m.centroide_hz:.0f}Hz"
        )


if __name__ == "__main__":
    main()
