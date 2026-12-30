"""
Quien repinta letreros (QuienRepinta.fbx) — Mundo 2: Almacenes del muelle (idPersona: quien-repinta).
Referencia principal: «Baile» (ig-baile.png, complexión ágil y movimiento diagonal abierto).
Gorro doblado de papel de pintor de aristas limpias, overol con tirante suelto y
rodillo grueso de palo largo trabajado a dos manos. Estatura ~1,79 m.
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
    "z_cadera": 0.86,
    "z_columna": 1.05,
    "z_pecho": 1.24,
    "z_hombro": 1.39,
    "z_cuello": 1.47,
    "z_cabeza": 1.56,
    "z_coronilla": 1.80,
    "ancho_cadera": 0.125,
    "z_rodilla": 0.45,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.190,
    "largo_brazo": 0.31,
    "largo_antebrazo": 0.29,
    "largo_mano": 0.15,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.67))
    radios_cab = (0.110, 0.122, 0.130)
    arm, j = crear_armadura_mundo2("QuienRepinta", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienRepinta_Malla")

    # Piernas del overol de pintor y calzado ligero manchado de oficio.
    c.anadir_pierna_canonica(j, "D", 0.088, 0.076, 0.062, MAT_PRENDA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.066, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.088, 0.076, 0.062, MAT_PRENDA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.066, altura_bota=0.11)

    # Camisa interior de hombros caídos suaves y cuello doblado.
    c.anadir_loft([
        {"centro": (0.0, -0.01, 1.04), "rx": 0.172, "ry": 0.134, "pesos": [("Columna", 0.7), ("Pecho", 0.3)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.186, "ry": 0.136, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.39), "rx": 0.136, "ry": 0.108, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.47), "rx": 0.084, "ry": 0.076, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=16, mat_idx=MAT_SECUNDARIA, ruido=0.004, semilla=41, tipo="simple")
    c.anadir_cuello_camisa(1.46, 0.092, 0.084, mat_idx=MAT_SECUNDARIA, abierto=True)

    # Peto y cintura del overol con caída textil + bolsillo plano en el peto.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.80), "rx": 0.212, "ry": 0.168, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.02), "rx": 0.194, "ry": 0.156, "pesos": [("Columna", 0.75), ("Cadera", 0.25)]},
        {"centro": (0.0, -0.018, 1.24), "rx": 0.156, "ry": 0.154, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=42, fuerza_pliegues=1.15)
    c.anadir_bolsillo_plano((0.0, -0.172, 1.15), 0.135, 0.105, 0.018,
                            pesos=[("Pecho", 0.75), ("Columna", 0.25)], mat_idx=MAT_PRENDA, con_solapa=False)

    # Tirante izquierdo abrochado orgulloso y tirante derecho suelto cayendo en bucle por la cadera (-X).
    c.anadir_tubo(
        [(0.095, -0.168, 1.22), (0.112, -0.115, 1.40), (0.104, 0.118, 1.38), (0.095, 0.166, 1.04)],
        [(0.022, 0.008)] * 4, [[("Pecho", 1.0)]] * 4, segmentos=6, mat_idx=MAT_PRENDA, referencia=Vector((0.0, -1.0, 0.0)),
    )
    c.anadir_tubo(
        [(-0.155, -0.165, 1.05), (-0.285, -0.110, 0.86), (-0.300, 0.020, 0.68), (-0.195, 0.115, 0.80)],
        [(0.024, 0.008)] * 4, [[("Cadera", 1.0)]] * 4, segmentos=6, mat_idx=MAT_PRENDA, referencia=Vector((0.0, -1.0, 0.0)),
    )

    # Cuello esculpido + cabeza juvenil + pelo despeinado + gorro de papel doblado (barquito con doblez neto).
    c.anadir_cuello_esculpido(1.44, 1.56, 0.056, 0.050, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.088)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.04, perfil="joven",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="despeinado", mat_idx=MAT_OSCURO, semilla=43)
    # Doblez inferior (ala doblada del papel) + cresta triangular plana nítida de barquito de pintor.
    rot_gorro = (-0.06, 0.12, 0.18)
    c.anadir_loft([
        {"centro": (0.000, -0.022, 1.745), "rx": 0.132, "ry": 0.168, "rot": rot_gorro, "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.004, -0.022, 1.795), "rx": 0.136, "ry": 0.184, "rot": rot_gorro, "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.006, -0.022, 1.805), "rx": 0.106, "ry": 0.172, "rot": rot_gorro, "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.014, -0.022, 1.885), "rx": 0.052, "ry": 0.188, "rot": rot_gorro, "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.022, -0.022, 1.960), "rx": 0.010, "ry": 0.120, "rot": rot_gorro, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=4, mat_idx=MAT_OBJETO, tipo="simple")

    # Brazos en manga corta de camisa y manos grandes.
    c.anadir_brazo_canonico(j, "D", 0.056, 0.044, 0.033, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.32, curva_mano=0.72)
    c.anadir_brazo_canonico(j, "I", 0.056, 0.044, 0.033, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.32, curva_mano=0.74)

    # Objeto.I: Rodillo grueso de pintor en palo largo trabajado en diagonal a dos manos.
    pi = j["dedos_i"]
    eje = (j["dir_i"] * 0.92 + Vector((0.0, -0.35, 0.15))).normalized()
    p0 = pi - eje * 0.46
    p1 = pi + eje * 0.62
    c.anadir_tubo([p0, pi, p1], [0.020, 0.021, 0.018], [[("Objeto.I", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OSCURO)
    perp = eje.cross(Vector((0.0, -1.0, 0.0))).normalized()
    p_codo = p1 + perp * 0.08 + eje * 0.05
    c.anadir_tubo([p1, p_codo], [0.015, 0.015], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    r_eje = (perp * 0.78 + Vector((0.0, -0.62, 0.0))).normalized()
    c.anadir_tubo([p_codo - r_eje * 0.18, p_codo + r_eje * 0.20], [0.068, 0.068], [[("Objeto.I", 1.0)]] * 2, segmentos=9, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "QuienRepinta.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
