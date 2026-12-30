"""
Quien lo carga en el puerto (QuienCarga.fbx) — Mundo 2: Almacenes del muelle (idPersona: quien-carga).
Referencia principal: «Cuerpo y noche» (ig-cuerpo-y-noche.png, masa monumental de espalda arqueada y
hombros curvos caídos sin ángulos de caja). Estatura ~1,96 m.
"""

import math
import os
import sys
from mathutils import Vector

DIR_M2 = os.path.dirname(os.path.abspath(__file__))
if DIR_M2 not in sys.path:
    sys.path.insert(0, DIR_M2)

from comun_m2 import (
    ConstructorMalla, limpiar_escena, crear_armadura_mundo2, vincular_armadura, exportar_fbx,
    CARPETA_FBX_M2,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.88,
    "z_columna": 1.10,
    "z_pecho": 1.36,
    "z_hombro": 1.52,
    "z_cuello": 1.64,
    "z_cabeza": 1.74,
    "z_coronilla": 1.98,
    "ancho_cadera": 0.175,
    "z_rodilla": 0.46,
    "z_tobillo": 0.11,
    "ancho_hombro": 0.295,
    "largo_brazo": 0.34,
    "largo_antebrazo": 0.31,
    "largo_mano": 0.18,
    "con_objeto_d": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.86))
    radios_cab = (0.128, 0.136, 0.138)
    arm, j = crear_armadura_mundo2("QuienCarga", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienCarga_Malla")

    # Pantalón grueso de lona y botas pesadas de muelle.
    c.anadir_pierna_canonica(j, "D", 0.128, 0.110, 0.090, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.24, ancho_pie=0.088, altura_bota=0.19)
    c.anadir_pierna_canonica(j, "I", 0.128, 0.110, 0.090, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.24, ancho_pie=0.088, altura_bota=0.19)

    # Torso macizo en cúpula blanda («Cuerpo y noche»): hombros muy redondeados, pliegues pesados de tela.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.78), "rx": 0.278, "ry": 0.222, "rot": (0.04, 0.05, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.06), "rx": 0.292, "ry": 0.236, "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, -0.01, 1.32), "rx": 0.320, "ry": 0.246, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.48), "rx": 0.262, "ry": 0.210, "rot": (0.0, -0.06, 0.0), "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.0, -0.01, 1.58), "rx": 0.184, "ry": 0.160, "pesos": [("Pecho", 0.65), ("Cuello", 0.35)]},
        {"centro": (0.0, -0.01, 1.66), "rx": 0.118, "ry": 0.114, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=31, fuerza_pliegues=1.08)

    # Cuello abierto de camisa de lona + cinturón ancho lumbar orgulloso (cero Z-fighting).
    c.anadir_cuello_camisa(1.65, 0.122, 0.116, mat_idx=MAT_PRENDA, abierto=True)
    c.anadir_cinturon_esculpido(0.91, 0.298, 0.244, alto=0.110,
                                pesos=[("Cadera", 0.58), ("Columna", 0.42)], mat_idx=MAT_OSCURO, mat_hebilla=MAT_OBJETO)

    # Manta de arpillera doblada sobre el hombro izquierdo (+X) para cargar sacos (sustituye óvalo rígido) + eslinga.
    c.anadir_tubo(
        [
            (0.18, -0.23, 1.38), (0.23, -0.17, 1.56), (0.21, 0.00, 1.64),
            (0.22,  0.17, 1.56), (0.19,  0.25, 1.34),
        ],
        [(0.115, 0.036), (0.128, 0.042), (0.132, 0.045), (0.128, 0.042), (0.112, 0.034)],
        [
            [("Pecho", 0.90), ("Hombro.I", 0.10)],
            [("Pecho", 0.78), ("Hombro.I", 0.22)],
            [("Pecho", 0.70), ("Hombro.I", 0.30)],
            [("Pecho", 0.78), ("Hombro.I", 0.22)],
            [("Pecho", 0.92), ("Columna", 0.08)],
        ],
        segmentos=8, mat_idx=MAT_OBJETO, ruido=0.004, semilla=32, referencia=Vector((0.0, 0.0, 1.0)),
    )
    c.anadir_tubo([
        (0.27, -0.22, 1.52), (0.30, -0.13, 1.71), (0.28, 0.14, 1.69), (0.26, 0.26, 1.42),
        (0.21, 0.25, 1.18), (0.22, -0.22, 1.26), (0.27, -0.22, 1.52),
    ], [0.034] * 7, [[("Pecho", 1.0)]] * 7, segmentos=6, mat_idx=MAT_OSCURO)

    # Cuello recio esculpido + cabeza maciza + cabello rapado + trazo ancho de tinta.
    c.anadir_cuello_esculpido(1.62, 1.75, 0.080, 0.074, y_base=-0.010, y_top=-0.024, ancho_clavicula=0.124)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="ancho", escala_rostro=1.14, perfil="robusto",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=33)

    # Brazos musculosos en manga corta de camisa de carga + manos colosales.
    c.anadir_brazo_canonico(j, "D", 0.090, 0.074, 0.052, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.50, curva_mano=0.72)
    c.anadir_brazo_canonico(j, "I", 0.090, 0.074, 0.052, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.44, curva_mano=0.65)

    # Objeto.D: Gancho forjado de estibador en J con empuñadura transversal de madera.
    pd = j["dedos_d"]
    c.anadir_tubo([pd + Vector((-0.10, -0.06, 0.02)), pd + Vector((0.10, 0.06, 0.02))], [0.028, 0.028], [[("Objeto.D", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OBJETO)
    c.anadir_tubo([
        pd, pd + Vector((-0.03, -0.08, -0.20)), pd + Vector((-0.08, -0.16, -0.38)),
        pd + Vector((-0.20, -0.22, -0.40)), pd + Vector((-0.28, -0.20, -0.28)), pd + Vector((-0.24, -0.16, -0.17)),
    ], [0.026, 0.026, 0.028, 0.026, 0.022, 0.012], [[("Objeto.D", 1.0)]] * 6, segmentos=6, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "QuienCarga.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
