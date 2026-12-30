"""
Vecina que la reconoce (VecinaYaViviaAqui.fbx, idPersona: vecina-ya-vivia-aqui).
Mundo 5 · Ambiente (junto a la puerta cálida y el tablero «La que ya vivía aquí»).
Dibujos: Is it gone (chaquetón envolvente de hombros caídos) y Muerte y mano (saludo sereno).
Estatura ~1,66 m: mujer mayor cálida de poncho grueso de punto con cuello vuelto drapeado
(sin collar salchicha), cabello corto rizado suave y aro grande con llaves domésticas.
"""

import os
import sys
import math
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
    "z_cadera": 0.78,
    "z_columna": 0.96,
    "z_pecho": 1.15,
    "z_hombro": 1.31,
    "z_cuello": 1.37,
    "z_cabeza": 1.46,
    "z_coronilla": 1.66,
    "ancho_cadera": 0.152,
    "z_rodilla": 0.42,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.245,
    "largo_brazo": 0.27,
    "largo_antebrazo": 0.25,
    "largo_mano": 0.15,
    "con_objeto_i": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.55))
    radios_cab = (0.098, 0.108, 0.112)
    arm, j = crear_armadura_m5("VecinaYaViviaAqui", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("VecinaYaViviaAqui_Malla")

    # Pantalón recto holgado de casa y zapatos bajos cómodos.
    c.anadir_pierna_canonica(j, "D", 0.098, 0.084, 0.066, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.066, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.098, 0.084, 0.066, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.066, altura_bota=0.10)

    # Poncho / capa corta envolvente de punto grueso con hombros muy caídos y pliegues hondos.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.66), "rx": 0.322, "ry": 0.248, "rot": (0.07, -0.10, 0.0), "pliegues": (7, 0.07, 0.3),
         "pesos": [("Cadera", 0.88), ("Columna", 0.12)]},
        {"centro": (0.0, 0.00, 0.94), "rx": 0.286, "ry": 0.226, "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.01, 1.18), "rx": 0.246, "ry": 0.196, "pesos": [("Columna", 0.25), ("Pecho", 0.75)]},
        {"centro": (0.0, -0.01, 1.31), "rx": 0.194, "ry": 0.160, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.01, 1.39), "rx": 0.132, "ry": 0.124, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=510, fuerza_pliegues=1.28)

    # Gran cuello chal drapeado doblado sobre los hombros (manta tejida real, sustituye aro salchicha).
    c.anadir_loft([
        {"centro": (0.0, -0.01, 1.24), "rx": 0.246, "ry": 0.196, "rot": (0.06, 0.04, 0.0), "pliegues": (6, 0.06, 0.4), "pesos": [("Pecho", 0.95), ("Columna", 0.05)]},
        {"centro": (0.0, -0.01, 1.34), "rx": 0.212, "ry": 0.174, "pliegues": (6, 0.05, 0.9), "pesos": [("Pecho", 0.75), ("Cuello", 0.25)]},
        {"centro": (0.0, -0.01, 1.42), "rx": 0.136, "ry": 0.126, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=18, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False, tipo="simple")
    c.anadir_solapas_abrigo(1.16, 1.39, 0.192, ancho=0.118, prof_v=0.22, mat_idx=MAT_SECUNDARIA, mat_camisa=None)

    # Cuello + cabeza mayor cálida + cabello corto rizado ahuecado (limpio en rostro y orejas).
    anadir_cuello_estandar(c, 1.36, 1.46, 0.054, 0.049)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=1.02, perfil="mayor")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="despeinado", mat_idx=MAT_OSCURO, semilla=511)

    # Brazos con mangas gruesas suaves de punto y manos cálidas orgánicas.
    anadir_brazo_organico(c, j, "D", 0.072, 0.058, 0.042, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.28)
    anadir_brazo_organico(c, j, "I", 0.072, 0.058, 0.042, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.30, curva_mano=0.72)

    # Objeto.I: Gran aro de hierro con tres llaves en abanico.
    po = [("Objeto.I", 1.0)]
    o = j["dedos_i"] + Vector((0.04, -0.02, -0.02))
    c_aro = o + Vector((0.02, -0.01, -0.10))
    pts_aro = []
    for i in range(13):
        ang = 2.0 * math.pi * i / 12.0
        pts_aro.append(c_aro + Vector((math.cos(ang) * 0.105, math.cos(ang) * 0.022, math.sin(ang) * 0.105)))
    c.anadir_tubo(pts_aro, [0.016] * len(pts_aro), [po] * len(pts_aro), segmentos=5, mat_idx=MAT_OSCURO, cerrar_inicio=False, cerrar_fin=False)
    for dx, dy, largo in ((-0.105, -0.01, 0.24), (0.0, -0.01, 0.28), (0.105, 0.01, 0.22)):
        p_top = c_aro + Vector((dx * 0.55, dy * 0.5, -0.095))
        p_bot = p_top + Vector((dx, dy, -largo))
        c.anadir_tubo([p_top, p_bot], [0.016, 0.015], [po] * 2, segmentos=5, mat_idx=MAT_OBJETO)
        c.anadir_tubo([p_bot + Vector((0.0, 0.0, 0.055)), p_bot + Vector((0.072, 0.0, 0.055)), p_bot + Vector((0.072, 0.0, 0.008))],
                      [0.016, 0.016, 0.015], [po] * 3, segmentos=4, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "VecinaYaViviaAqui")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
