#!/usr/bin/env python3
"""Sintetiza los 8 efectos propios de las nuevas mecánicas de la línea y de la Silueta.

Todos los archivos salen en WAV PCM mono de 16 bits a 48 kHz dentro de
Assets/PortSemblant/Sonido/Resources/Sonido/ para que puedan cargarse tanto en
editor como en compilación Mac sin depender de escenas ni tocar archivos ajenos.

Acciones de la línea (acústicas, pintadas y táctiles; canal Voces):
  - Mecanicas/linea_beber.wav    (Mundo 2, Almacenes: beber una mancha de pigmento)
  - Mecanicas/linea_enmarcar.wav (Mundo 3, El Pasaje: armar y cerrar el marco callejero)
  - Mecanicas/linea_invitar.wav  (Mundo 4, Ciudad Alta: tender la línea para invitar voces)
  - Mecanicas/linea_soltar.wav   (Mundo 5, Barrio Viejo: soltar el extremo abierto de la línea)

Silueta (planas, impresas, mecánicas y exactas; canal Simulacro):
  - Silueta/silueta_m2_huellas.wav (Mundo 2: huellas impresas idénticas a compás exacto)
  - Silueta/silueta_m3_recorte.wav (Mundo 3: recorte limpio de guillotina sobre un lado del marco)
  - Silueta/silueta_m4_firmas.wav  (Mundo 4: sellado mecánico rápido de firmas repetidas)
  - Silueta/silueta_m5_eco.wav     (Mundo 5: copia impresa en doble eco cuantizado)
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
    MetricasAudio,
    envolvente_ar,
    fundido_bordes,
    guardar_wav,
    normalizar_sonoridad,
    nota_a_hz,
    pasa_altos,
    pasa_bajos,
    pasa_banda,
    resonador_biquad,
    ruido_rosa,
)
from sintesis_base import (  # noqa: E402
    aplicar_eco_corto,
    burbuja_minnaert,
    modos_amortiguados,
    pulso_impacto,
    tren_friccion_stick_slip,
)

RAIZ_SALIDA = os.path.abspath(
    os.path.join(
        RAIZ_SONIDO, "..", "..", "Assets", "PortSemblant", "Sonido", "Resources", "Sonido"
    )
)


def _sumar_en(buf: np.ndarray, pieza: np.ndarray, t0: float, ganancia: float = 1.0) -> None:
    i0 = int(round(t0 * FS))
    if i0 < 0 or i0 >= len(buf) or len(pieza) == 0:
        return
    fin = min(len(buf), i0 + len(pieza))
    buf[i0:fin] += ganancia * pieza[: fin - i0]


# ---------------------------------------------------------------------------
# 4 acciones nuevas de la línea (orgánicas, táctiles, pintura y cuerda)
# ---------------------------------------------------------------------------


def sfx_linea_beber(semilla: int = 650201) -> np.ndarray:
    """Almacenes: la punta de la línea bebe tinta/mancha y sube por capilaridad."""
    rng = np.random.default_rng(semilla)
    dur = 0.62
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    u = t / dur

    # Inmersión inicial sobre mancha húmeda (dos burbujas Minnaert ascendentes).
    burbujas = np.zeros(n, dtype=np.float64)
    _sumar_en(burbujas, burbuja_minnaert(340.0, 0.032, 3.2, 0.14), 0.025, 0.78)
    _sumar_en(burbujas, burbuja_minnaert(510.0, 0.028, 4.1, 0.12), 0.105, 0.92)
    _sumar_en(burbujas, burbuja_minnaert(720.0, 0.024, 3.8, 0.10), 0.195, 0.64)

    # Absorción capilar a lo largo del hilo: roce líquido que sube de registro suavemente.
    env_sorbo = envolvente_ar(n, 0.045, 0.24, curva=1.5) * (0.45 + 0.55 * np.sin(np.pi * u) ** 1.1)
    rosa = ruido_rosa(n, rng)
    fluido_bajo = pasa_banda(rosa, 260.0, 1150.0, orden=3) * (1.0 - 0.35 * u)
    fluido_alto = pasa_banda(rng.standard_normal(n), 1150.0, 3400.0, orden=3) * (0.35 + 0.65 * u)
    absorcion = env_sorbo * (0.72 * fluido_bajo + 0.42 * fluido_alto)

    # Resonancia cálida de cuerda empapada subiendo una tercera suave (sin sonar electrónico).
    f_subida = 260.0 + 185.0 * (1.0 - np.exp(-t * 5.2))
    fase = 2.0 * np.pi * np.cumsum(f_subida / FS)
    hilo_humedo = (
        (0.55 * np.sin(fase) + 0.22 * np.sin(2.0 * fase))
        * envolvente_ar(n, 0.05, 0.28, curva=1.7)
        * np.exp(-t * 3.1)
    )

    sig = 0.85 * burbujas + 0.78 * absorcion + 0.42 * hilo_humedo
    sig = aplicar_eco_corto(sig, [(30.0, 0.20), (66.0, 0.09)], corte_bajos_hz=3800.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 3.0, 24.0),
        objetivo_rms_db=-19.2,
        pico_max=0.76,
        usar_activo=True,
    )


def sfx_linea_enmarcar(semilla: int = 650301) -> np.ndarray:
    """El Pasaje: la línea tensa cuatro esquinas de bastidor con eco claro de galería."""
    rng = np.random.default_rng(semilla)
    dur = 0.54
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Cuatro encajes rápidos de madera y latón formando el rectángulo del marco.
    esquinas = [
        (0.015, 0.76, 460.0),
        (0.082, 0.86, 540.0),
        (0.148, 0.94, 620.0),
        (0.220, 1.00, 740.0),
    ]
    marco = np.zeros(n, dtype=np.float64)
    for t0, amp, f_mad in esquinas:
        exc = pulso_impacto(n, [(t0, amp, 0.0045)], rng, mezcla_ruido=0.34)
        marco += modos_amortiguados(
            n,
            exc,
            [
                (f_mad, 15.0, 0.95),
                (f_mad * 2.18, 18.0, 0.58),
                (f_mad * 3.42, 20.0, 0.26),
                (215.0, 10.0, 0.42),
            ],
        )

    # Tensión fina de la línea al abrir el cuadro y leve aire de cristal de pasaje.
    t_aire = np.maximum(t - 0.04, 0.0)
    hilo = (
        pasa_banda(ruido_rosa(n, rng), 900.0, 3600.0, orden=3)
        * (t >= 0.04)
        * np.exp(-t_aire / 0.14)
        * 0.34
    )
    sig = aplicar_eco_corto(0.90 * marco + hilo, [(26.0, 0.26), (58.0, 0.13)], corte_bajos_hz=4800.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 2.0, 22.0),
        objetivo_rms_db=-19.0,
        pico_max=0.76,
        usar_activo=True,
    )


def sfx_linea_invitar(semilla: int = 650401) -> np.ndarray:
    """Ciudad Alta: llamada abierta y cálida del hilo (quinta D4-A4 en madera y cuerda) para sumar voces."""
    rng = np.random.default_rng(semilla)
    dur = 0.72
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Dos pulsos acústicos abiertos en re-la (coherentes con la tonalidad de la ciudad),
    # excitados por impacto suave como cuerda de madera o bandola en la plaza.
    f_re = nota_a_hz(62)  # D4 = 293.66 Hz
    f_la = nota_a_hz(69)  # A4 = 440.00 Hz

    exc1 = pulso_impacto(n, [(0.018, 0.92, 0.0055)], rng, mezcla_ruido=0.28)
    nota1 = modos_amortiguados(
        n,
        exc1,
        [
            (f_re, 28.0, 1.05),
            (f_re * 2.0, 26.0, 0.56),
            (f_re * 3.0, 22.0, 0.26),
            (f_re * 4.0, 18.0, 0.11),
        ],
    )

    exc2 = pulso_impacto(n, [(0.155, 1.00, 0.0050)], rng, mezcla_ruido=0.26)
    nota2 = modos_amortiguados(
        n,
        exc2,
        [
            (f_la, 32.0, 1.00),
            (f_la * 2.0, 28.0, 0.48),
            (f_la * 3.0, 24.0, 0.20),
            (f_re * 0.5, 16.0, 0.28),
        ],
    )

    # Roce cálido de lienzo/aire que acompaña el gesto de tender la línea.
    gesto_aire = (
        pasa_banda(ruido_rosa(n, rng), 420.0, 2100.0, orden=3)
        * envolvente_ar(n, 0.04, 0.34, curva=1.6)
        * 0.24
    )

    sig = 0.78 * nota1 + 0.92 * nota2 + gesto_aire
    sig = aplicar_eco_corto(sig, [(34.0, 0.24), (78.0, 0.12)], corte_bajos_hz=4200.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 2.5, 28.0),
        objetivo_rms_db=-19.0,
        pico_max=0.76,
        usar_activo=True,
    )


def sfx_linea_soltar(semilla: int = 650501) -> np.ndarray:
    """Barrio Viejo: la cuerda cede su tensión, se suelta suavemente y queda abierta en la noche."""
    rng = np.random.default_rng(semilla)
    dur = 0.68
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    u = t / dur

    # Distensión suave de la línea (caída orgánica de frecuencia sin golpe brusco).
    f_bajada = 318.0 - 112.0 * (1.0 - np.exp(-t * 4.2))
    fase = 2.0 * np.pi * np.cumsum(f_bajada / FS)
    env_cuerda = envolvente_ar(n, 0.018, 0.42, curva=1.8) * np.exp(-t * 2.9)
    cuerda = (0.78 * np.sin(fase) + 0.28 * np.sin(2.0 * fase) + 0.10 * np.sin(3.0 * fase)) * env_cuerda

    # Despegue suave del pincel de óleo y soplo abierto que deja espacio a los vecinos.
    tasa = np.linspace(26.0, 7.0, n)
    rozamiento = tren_friccion_stick_slip(n, tasa, rng, ancho_pulso_s=0.0026)
    lienzo = (
        pasa_banda(rozamiento, 260.0, 1480.0, orden=3)
        * envolvente_ar(n, 0.02, 0.28, curva=1.5)
        * 0.50
    )
    respiro = (
        pasa_banda(ruido_rosa(n, rng), 340.0, 1750.0, orden=3)
        * envolvente_ar(n, 0.08, 0.36, curva=1.8)
        * (0.45 + 0.55 * (1.0 - u))
        * 0.34
    )

    sig = 0.90 * cuerda + lienzo + respiro
    sig = aplicar_eco_corto(sig, [(32.0, 0.22), (74.0, 0.10)], corte_bajos_hz=3200.0)
    return normalizar_sonoridad(
        fundido_bordes(sig, 3.0, 32.0),
        objetivo_rms_db=-19.8,
        pico_max=0.72,
        usar_activo=True,
    )


# ---------------------------------------------------------------------------
# 4 sonidos propios de la Silueta (impresos, mecánicos, planos, cero rubato)
# ---------------------------------------------------------------------------


def _pulso_tampongoma(f_baja: float, f_clic: float, dur_s: float = 0.085) -> np.ndarray:
    """Golpe determinista de tampón/sello impreso: exactamente idéntico cada vez."""
    n = int(round(dur_s * FS))
    t = np.arange(n, dtype=np.float64) / FS
    ataque = 1.0 - np.exp(-t / 0.0012)
    cuerpo = (
        0.85 * np.sin(2.0 * np.pi * f_baja * t) * np.exp(-t / 0.017)
        + 0.44 * np.sin(2.0 * np.pi * (f_baja * 2.75) * t) * np.exp(-t / 0.010)
        + 0.32 * np.sin(2.0 * np.pi * f_clic * t) * np.exp(-t / 0.005)
    )
    # Resorte metálico seco al despegar el sello.
    t_res = np.maximum(t - 0.028, 0.0)
    resorte = (
        0.24
        * (t >= 0.028)
        * np.sin(2.0 * np.pi * (f_clic * 1.38) * t_res)
        * np.exp(-t_res / 0.012)
    )
    return ataque * (cuerpo + resorte)


def sfx_silueta_m2_huellas(semilla: int = 651201) -> np.ndarray:
    """Mundo 2 (Almacenes): tres huellas impresas estrictamente idénticas a intervalos fijos (135 ms)."""
    rng = np.random.default_rng(semilla)
    dur = 0.56
    n = int(round(dur * FS))
    buf = np.zeros(n, dtype=np.float64)

    # El mismo golpe exacto repetido tres veces con precisión de máquina (sin variación humana).
    sello = _pulso_tampongoma(f_baja=172.0, f_clic=1640.0, dur_s=0.095)
    succion_papel = pasa_banda(rng.standard_normal(len(sello)), 1800.0, 4800.0, orden=3)
    succion_papel *= envolvente_ar(len(sello), 0.002, 0.030, curva=1.8) * 0.16
    huella_unica = sello + succion_papel

    for k in range(3):
        _sumar_en(buf, huella_unica, 0.018 + k * 0.135, 1.0)

    # Ningún eco cálido de madera: sonido plano, seco e impreso.
    sig = pasa_bajos(buf, 5800.0, orden=2)
    return normalizar_sonoridad(
        fundido_bordes(sig, 1.5, 16.0),
        objetivo_rms_db=-18.8,
        pico_max=0.78,
        usar_activo=True,
    )


def sfx_silueta_m3_recorte(semilla: int = 651301) -> np.ndarray:
    """Mundo 3 (El Pasaje): corte recto de guillotina/tijera impresa recortando el marco."""
    rng = np.random.default_rng(semilla)
    dur = 0.50
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Cuchilla metálica deslizando con barrido lineal exacto (0.015 s a 0.21 s).
    dur_corte = 0.195
    m_corte = (t >= 0.015) & (t <= 0.015 + dur_corte)
    tc = np.clip((t - 0.015) / dur_corte, 0.0, 1.0)
    env_corte = m_corte * (0.35 + 0.65 * np.sin(np.pi * tc))

    f_hoja = 2150.0 + 1750.0 * tc
    fase_hoja = 2.0 * np.pi * np.cumsum(f_hoja / FS)
    metal = (0.48 * np.sin(fase_hoja) + 0.28 * np.sin(2.0 * fase_hoja)) * env_corte

    cartulina = pasa_banda(rng.standard_normal(n), 2200.0, 7400.0, orden=3) * env_corte * 0.85

    # Tope seco de cierre de guillotina y chasquido rígido de cartón recortado.
    t_tope = 0.215
    exc_tope = pulso_impacto(n, [(t_tope, 1.0, 0.0024), (t_tope + 0.055, 0.42, 0.0020)], rng, 0.22)
    tope = modos_amortiguados(
        n,
        exc_tope,
        [(1320.0, 26.0, 0.85), (2760.0, 28.0, 0.68), (4120.0, 24.0, 0.35), (420.0, 12.0, 0.40)],
    )

    sig = 0.68 * metal + 0.72 * cartulina + 0.95 * tope
    return normalizar_sonoridad(
        fundido_bordes(sig, 1.5, 16.0),
        objetivo_rms_db=-18.8,
        pico_max=0.78,
        usar_activo=True,
    )


def sfx_silueta_m4_firmas(semilla: int = 651401) -> np.ndarray:
    """Mundo 4 (Ciudad Alta): ráfaga burocrática de 4 firmas idénticas selladas + índice metálico."""
    rng = np.random.default_rng(semilla)
    dur = 0.58
    n = int(round(dur * FS))
    buf = np.zeros(n, dtype=np.float64)

    # Cuatro sellos numeradores en cuadrícula exacta de 82 ms, misma amplitud exacta.
    sello_oficina = _pulso_tampongoma(f_baja=238.0, f_clic=2180.0, dur_s=0.068)
    papel_seco = pasa_banda(rng.standard_normal(len(sello_oficina)), 2600.0, 6400.0, orden=3)
    papel_seco *= envolvente_ar(len(sello_oficina), 0.0015, 0.022, curva=2.0) * 0.14
    unidad = sello_oficina + papel_seco

    for k in range(4):
        _sumar_en(buf, unidad, 0.014 + k * 0.082, 0.92)

    # Índice de oficina/catálogo al cerrar la serie (campanilla fría en A6/D6 sin calor).
    n_idx = int(round(0.16 * FS))
    ti = np.arange(n_idx, dtype=np.float64) / FS
    env_i = (1.0 - np.exp(-ti / 0.0012)) * np.exp(-ti / 0.042)
    f_idx = nota_a_hz(86)  # D6 = 1174.66 Hz (anclado a re menor del catálogo)
    indice = env_i * (
        0.75 * np.sin(2.0 * np.pi * f_idx * ti)
        + 0.42 * np.sin(2.0 * np.pi * (f_idx * 2.0) * ti) * np.exp(-ti / 0.018)
        + 0.22 * np.sin(2.0 * np.pi * (f_idx * 3.0) * ti) * np.exp(-ti / 0.010)
    )
    _sumar_en(buf, indice, 0.355, 0.78)

    sig = pasa_altos(buf, 120.0, orden=2)
    return normalizar_sonoridad(
        fundido_bordes(sig, 1.5, 18.0),
        objetivo_rms_db=-19.0,
        pico_max=0.78,
        usar_activo=True,
    )


def sfx_silueta_m5_eco(semilla: int = 651501) -> np.ndarray:
    """Mundo 5 (Barrio Viejo): eco impreso mecánico en tres copias planas exactamente cuantizadas."""
    rng = np.random.default_rng(semilla)
    dur = 0.66
    n = int(round(dur * FS))
    buf = np.zeros(n, dtype=np.float64)

    # Núcleo mecánico impreso: timbre FM vítreo (pariente de Vitrina/Altavoz en re menor) + clic plano.
    dur_n = 0.145
    nn = int(round(dur_n * FS))
    tn = np.arange(nn, dtype=np.float64) / FS
    ataque = 0.5 * (1.0 - np.cos(np.pi * np.clip(tn / 0.0035, 0.0, 1.0)))
    caida = np.exp(-tn / 0.042)
    f0 = nota_a_hz(74)  # D5 = 587.33 Hz
    mod = 0.75 * np.exp(-tn / 0.035) * np.sin(2.0 * np.pi * (3.0 * f0) * tn)
    lamina = ataque * caida * (
        0.85 * np.sin(2.0 * np.pi * f0 * tn + mod)
        + 0.35 * np.sin(2.0 * np.pi * (nota_a_hz(81)) * tn) * np.exp(-tn / 0.028)
    )
    clic_hoja = (
        pasa_banda(rng.standard_normal(nn), 2400.0, 6200.0, orden=3)
        * envolvente_ar(nn, 0.0015, 0.016, curva=2.0)
        * 0.25
    )
    nucleo = lamina + clic_hoja

    # Copia original + dos ecos mecánicos idénticos cada 160 ms, cada vez más delgados (filtrados en agudos).
    copia_1 = nucleo
    copia_2 = pasa_altos(nucleo, 750.0, orden=2)
    copia_3 = pasa_altos(nucleo, 1450.0, orden=2)

    _sumar_en(buf, copia_1, 0.014, 1.00)
    _sumar_en(buf, copia_2, 0.174, 0.68)
    _sumar_en(buf, copia_3, 0.334, 0.44)

    return normalizar_sonoridad(
        fundido_bordes(buf, 1.5, 22.0),
        objetivo_rms_db=-19.2,
        pico_max=0.76,
        usar_activo=True,
    )


def sintetizar_todas() -> list[tuple[str, np.ndarray]]:
    return [
        ("Mecanicas/linea_beber.wav", sfx_linea_beber()),
        ("Mecanicas/linea_enmarcar.wav", sfx_linea_enmarcar()),
        ("Mecanicas/linea_invitar.wav", sfx_linea_invitar()),
        ("Mecanicas/linea_soltar.wav", sfx_linea_soltar()),
        ("Silueta/silueta_m2_huellas.wav", sfx_silueta_m2_huellas()),
        ("Silueta/silueta_m3_recorte.wav", sfx_silueta_m3_recorte()),
        ("Silueta/silueta_m4_firmas.wav", sfx_silueta_m4_firmas()),
        ("Silueta/silueta_m5_eco.wav", sfx_silueta_m5_eco()),
    ]


def _verificar_calidad_y_distincion(
    piezas: list[tuple[str, np.ndarray]], metricas: list[MetricasAudio]
) -> None:
    errores: list[str] = []
    for m in metricas:
        if m.pico >= 0.88:
            errores.append(f"{m.nombre}: pico demasiado alto ({m.pico:.4f})")
        if m.pico < 0.10:
            errores.append(f"{m.nombre}: pico demasiado bajo ({m.pico:.4f})")
        if abs(m.dc) > 2e-3:
            errores.append(f"{m.nombre}: desplazamiento DC ({m.dc:.5f})")

    # Garantiza que ninguno de los 8 archivos sea copia o cuasi-duplicado de otro.
    for i in range(len(piezas)):
        nom_a, a = piezas[i]
        for j in range(i + 1, len(piezas)):
            nom_b, b = piezas[j]
            n = min(len(a), len(b))
            sa, sb = a[:n], b[:n]
            denom = float(np.linalg.norm(sa) * np.linalg.norm(sb))
            corr = abs(float(np.dot(sa, sb)) / max(denom, 1e-9))
            if corr > 0.65:
                errores.append(f"{nom_a} y {nom_b} son demasiado parecidos (corr={corr:.3f})")

    if errores:
        raise RuntimeError("Falló la verificación acústica:\n  " + "\n  ".join(errores))


def main() -> None:
    piezas = sintetizar_todas()
    metricas: list[MetricasAudio] = []
    for rel, senal in piezas:
        ruta = os.path.join(RAIZ_SALIDA, rel)
        m = guardar_wav(ruta, senal, es_bucle=False)
        metricas.append(m)
        print(
            f"{rel:36s} {m.duracion_s:5.2f}s  pico={m.pico:.3f} ({m.pico_db:6.2f}dB)  "
            f"rms_act={m.rms_activo_db:6.2f}dB  dc={m.dc:+.5f}  cent={m.centroide_hz:5.0f}Hz"
        )
    _verificar_calidad_y_distincion(piezas, metricas)
    print(f"\nGenerados {len(metricas)} WAV mono a {FS} Hz en {RAIZ_SALIDA} sin saturación.")


if __name__ == "__main__":
    main()
