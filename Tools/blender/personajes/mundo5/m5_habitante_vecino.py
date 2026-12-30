"""
Vecino del balcón (HabitanteVecino.fbx, idPersona: habitante-vecino).
Mundo 5 · Signo clave (acompañante en el balcón de la Casa de la Postal).
Dibujos: Is it gone (hombros caídos, mirada atenta hacia abajo) y Muerte y mano.
Estatura ~1,62 m: hombre mayor menudo en cárdigan grueso de punto con solapas y bolsillo,
corona natural de cabello en sienes y nuca (sin orejeras flotantes) y taza grande de cerámica.
"""

import math
import os
import sys
from mathutils import Vector

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun_m5 import (
    ConstructorMalla, limpiar_escena, crear_armadura_m5, vincular_armadura,
    exportar_personaje_m5, anadir_cuello_estandar, anadir_cabeza_estandar,
    anadir_brazo_organico,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.76,
    "z_columna": 0.94,
    "z_pecho": 1.12,
    "z_hombro": 1.28,
    "z_cuello": 1.34,
    "z_cabeza": 1.42,
    "z_coronilla": 1.62,
    "ancho_cadera": 0.138,
    "z_rodilla": 0.41,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.228,
    "largo_brazo": 0.26,
    "largo_antebrazo": 0.24,
    "largo_mano": 0.15,
    "con_objeto_d": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.51))
    radios_cab = (0.098, 0.108, 0.112)
    arm, j = crear_armadura_m5("HabitanteVecino", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("HabitanteVecino_Malla")

    # Pantalón recto doméstico y zapatillas cerradas de casa.
    c.anadir_pierna_canonica(j, "D", 0.090, 0.076, 0.062, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.064, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.090, 0.076, 0.062, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.064, altura_bota=0.10)

    # Cárdigan grueso de punto de persona mayor con pliegues hondos, solapas y hombros muy caídos.
    c.anadir_loft([
        {"centro": (0.0, -0.02, 0.66), "rx": 0.248, "ry": 0.208, "rot": (0.05, 0.06, 0.0), "pliegues": (6, 0.055, 0.2),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.03, 0.94), "rx": 0.258, "ry": 0.218, "pesos": [("Columna", 0.68), ("Pecho", 0.32)]},
        {"centro": (0.0, -0.01, 1.18), "rx": 0.236, "ry": 0.196, "rot": (0.08, 0.0, 0.0), "pesos": [("Columna", 0.25), ("Pecho", 0.75)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.192, "ry": 0.158, "rot": (0.12, 0.0, 0.0), "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.02, 1.37), "rx": 0.122, "ry": 0.114, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=503,
       fuerza_pliegues=1.22, abertura_frente=0.14)

    c.anadir_solapas_abrigo(1.16, 1.36, 0.192, ancho=0.102, prof_v=0.22, mat_idx=MAT_PRENDA, mat_camisa=MAT_SECUNDARIA)
    c.anadir_bolsillo_plano((0.150, -0.188, 0.80), 0.110, 0.105, 0.022, rot=(0.04, 0.0, 0.46),
                            pesos=[("Cadera", 0.7), ("Columna", 0.3)], mat_idx=MAT_PRENDA, con_solapa=False)

    # Cuello + cabeza de hombre mayor con corona continua natural de cabello en sienes y nuca (cero bolas flotantes!).
    anadir_cuello_estandar(c, 1.33, 1.43, 0.056, 0.050)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="ancho", escala_rostro=1.04, perfil="mayor")
    # Herradura suave de cabello cano pegada a sienes y nuca dejando la coronilla despejada y digna.
    pts_corona = []
    rads_corona = []
    for k in range(11):
        # Ángulo desde sien derecha (-162°) pasando por nuca (+90°) hasta sien izquierda (-18°)
        ang = math.radians(-162.0 + k * (-18.0 - (-162.0)) / 10.0)
        # Mapeamos en el arco trasero (+Y): desde 165° (sien der) pasando por 90° (nuca) hasta 15° (sien izq)
        ang_arc = math.radians(172.0 - k * 16.4)
        ca, sa = math.cos(ang_arc), math.sin(ang_arc)
        p = centro_cab + Vector((ca * radios_cab[0] * 0.96, sa * radios_cab[1] * 1.00, 0.015 - 0.022 * sa))
        pts_corona.append(p)
        ext = math.sin(math.pi * k / 10.0)
        rads_corona.append((0.020 + 0.016 * ext, 0.032 + 0.014 * ext))
    c.anadir_tubo(
        pts_corona, rads_corona, [[("Cabeza", 1.0)]] * len(pts_corona),
        segmentos=8, mat_idx=MAT_SECUNDARIA, ruido=0.004, semilla=53, referencia=Vector((0.0, 0.0, 1.0)),
    )

    # Brazos en manga gruesa de punto con hombros caídos y manos cálidas orgánicas.
    anadir_brazo_organico(c, j, "D", 0.068, 0.054, 0.040, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.28, curva_mano=0.72)
    anadir_brazo_organico(c, j, "I", 0.068, 0.054, 0.040, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.30, curva_mano=0.30)

    # Objeto.D: Taza grande de cerámica con platillo ancho y gran asa en C.
    po = [("Objeto.D", 1.0)]
    o = j["dedos_d"] + Vector((-0.05, -0.03, 0.05))
    c.anadir_loft([
        {"centro": o + Vector((0.0, 0.0, -0.115)), "rx": 0.125, "ry": 0.125, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, -0.095)), "rx": 0.148, "ry": 0.148, "pesos": po},
    ], segmentos=12, mat_idx=MAT_OSCURO, tipo="simple")
    c.anadir_loft([
        {"centro": o + Vector((0.0, 0.0, -0.095)), "rx": 0.088, "ry": 0.088, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.095)), "rx": 0.104, "ry": 0.104, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.112)), "rx": 0.110, "ry": 0.110, "pesos": po},
    ], segmentos=10, mat_idx=MAT_OBJETO, cerrar_arriba=False, tipo="simple")
    c.anadir_tubo(
        [o + Vector((-0.095, 0.0, 0.068)), o + Vector((-0.185, 0.0, 0.038)), o + Vector((-0.180, 0.0, -0.052)), o + Vector((-0.088, 0.0, -0.072))],
        [0.017] * 4, [po] * 4, segmentos=6, mat_idx=MAT_OBJETO,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "HabitanteVecino")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
