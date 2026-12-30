"""
Estibador mirando el canal (AmbCanal.fbx) — Mundo 2 (idPersona: amb-canal).
Referencia principal: «Staring at the woods» (ig-staring-at-the-woods.png) y «Paisaje y cuerpo»
(ig-paisaje-cuerpo.png): figura alta de hombros blandos y capucha puntiaguda con pliegues caída atrás.
Estatura ~1,91 m.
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
    "z_cadera": 0.94,
    "z_columna": 1.14,
    "z_pecho": 1.35,
    "z_hombro": 1.49,
    "z_cuello": 1.59,
    "z_cabeza": 1.685,
    "z_coronilla": 1.905,
    "ancho_cadera": 0.125,
    "z_rodilla": 0.49,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.205,
    "largo_brazo": 0.33,
    "largo_antebrazo": 0.30,
    "largo_mano": 0.16,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.028, 1.795))
    radios_cab = (0.114, 0.126, 0.136)
    arm, j = crear_armadura_mundo2("AmbCanal", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("AmbCanal_Malla")

    # Pantalón impermeable alto y botas de canal.
    c.anadir_pierna_canonica(j, "D", 0.086, 0.072, 0.058, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.068, altura_bota=0.17)
    c.anadir_pierna_canonica(j, "I", 0.086, 0.072, 0.058, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.068, altura_bota=0.17)

    # Chubasquero corto de muelle con pliegues hondos y hombros en curva descendente.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.85), "rx": 0.236, "ry": 0.176, "rot": (0.06, -0.09, 0.0), "pliegues": (5, 0.055, 0.4),
         "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, 0.00, 1.12), "rx": 0.208, "ry": 0.158, "pesos": [("Columna", 0.7), ("Pecho", 0.3)]},
        {"centro": (0.0, -0.01, 1.34), "rx": 0.208, "ry": 0.154, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.48), "rx": 0.150, "ry": 0.124, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.59), "rx": 0.092, "ry": 0.086, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=81, fuerza_pliegues=1.22)

    # Cuello impermeable alto + bolsillos laterales planos + capucha puntiaguda con pliegues sobre la espalda.
    c.anadir_cuello_camisa(1.58, 0.098, 0.090, mat_idx=MAT_SECUNDARIA, abierto=True)
    c.anadir_bolsillo_plano((-0.145, -0.152, 0.96), 0.105, 0.115, 0.020, rot=(0.04, 0.0, -0.45),
                            pesos=[("Cadera", 0.65), ("Columna", 0.35)], mat_idx=MAT_PRENDA, con_solapa=True)
    c.anadir_bolsillo_plano(( 0.145, -0.152, 0.96), 0.105, 0.115, 0.020, rot=(0.04, 0.0,  0.45),
                            pesos=[("Cadera", 0.65), ("Columna", 0.35)], mat_idx=MAT_PRENDA, con_solapa=True)
    c.anadir_loft([
        {"centro": (0.0, 0.10, 1.53), "rx": 0.175, "ry": 0.105, "rot": (0.48, 0.0, 0.0), "pliegues": (4, 0.05, 0.3), "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, 0.22, 1.43), "rx": 0.145, "ry": 0.085, "rot": (0.55, 0.0, 0.0), "pliegues": (4, 0.06, 0.9), "pesos": [("Pecho", 1.0)]},
        {"centro": (0.0, 0.33, 1.31), "rx": 0.096, "ry": 0.058, "rot": (0.58, 0.0, 0.0), "pesos": [("Pecho", 1.0)]},
        {"centro": (0.0, 0.43, 1.20), "rx": 0.028, "ry": 0.024, "rot": (0.58, 0.0, 0.0), "pesos": [("Pecho", 1.0)]},
    ], segmentos=10, mat_idx=MAT_SECUNDARIA, ruido=0.004, semilla=82, tipo="simple")

    # Cuello esculpido + cabeza angulosa + pelo corto ladeado + rostro pintado.
    c.anadir_cuello_esculpido(1.56, 1.695, 0.058, 0.051, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.092)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="largo", escala_rostro=1.04, perfil="anguloso",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="ladeado", sesgo_x=0.014, mat_idx=MAT_OSCURO, semilla=83)

    # Brazos en manga impermeable y manos fuertes de amarre.
    c.anadir_brazo_canonico(j, "D", 0.062, 0.050, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.65)
    c.anadir_brazo_canonico(j, "I", 0.062, 0.050, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.32, curva_mano=0.72)

    # Objeto.I: Gran aro hueco de cabo orientado a -22°.
    pi = j["dedos_i"]
    centro_aro = pi + Vector((0.06, -0.06, -0.27))
    pts_aro = []
    n_aro = 18
    ang_plano = math.radians(-22.0)
    cp, sp = math.cos(ang_plano), math.sin(ang_plano)
    for k in range(n_aro + 1):
        ang = (2.0 * math.pi * k) / n_aro
        ca, sa = math.cos(ang), math.sin(ang)
        pts_aro.append(centro_aro + Vector((ca * 0.25 * cp, ca * 0.25 * sp, sa * 0.26)))
    c.anadir_tubo(
        pts_aro, [0.044] * len(pts_aro), [[("Objeto.I", 1.0)]] * len(pts_aro),
        segmentos=6, mat_idx=MAT_OBJETO, cerrar_inicio=False, cerrar_fin=False,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "AmbCanal.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
