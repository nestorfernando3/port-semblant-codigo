"""
Operario junto a la mesa de origen (AmbMesaOrigen.fbx) — Mundo 2 (idPersona: amb-mesa-origen).
Referencia principal: «Muerte y mano» (ig-muerte-y-mano.png) y «Girasol» (ig-girasol.png):
adulta menuda con melena corta asimétrica abierta al rostro, blusón de hombros caídos,
jarra alta de muestras de café con gran asa en C y calador cónico limpio. Estatura ~1,58 m.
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
    "z_cadera": 0.72,
    "z_columna": 0.90,
    "z_pecho": 1.08,
    "z_hombro": 1.21,
    "z_cuello": 1.28,
    "z_cabeza": 1.38,
    "z_coronilla": 1.60,
    "ancho_cadera": 0.125,
    "z_rodilla": 0.39,
    "z_tobillo": 0.08,
    "ancho_hombro": 0.184,
    "largo_brazo": 0.25,
    "largo_antebrazo": 0.23,
    "largo_mano": 0.14,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.49))
    radios_cab = (0.108, 0.118, 0.124)
    arm, j = crear_armadura_mundo2("AmbMesaOrigen", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("AmbMesaOrigen_Malla")

    # Pantalón recto y botas bajas ligeras.
    c.anadir_pierna_canonica(j, "D", 0.082, 0.068, 0.054, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.18, ancho_pie=0.058, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.082, 0.068, 0.054, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.18, ancho_pie=0.058, altura_bota=0.10)

    # Blusón de cata/clasificación con pliegues suaves y bajo sesgado.
    c.anadir_loft([
        {"centro": (0.0, -0.01, 0.56), "rx": 0.235, "ry": 0.172, "rot": (0.06, -0.12, 0.0), "pliegues": (6, 0.055, 0.3),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.86), "rx": 0.186, "ry": 0.146, "pesos": [("Columna", 0.65), ("Cadera", 0.35)]},
        {"centro": (0.0, -0.01, 1.10), "rx": 0.186, "ry": 0.140, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.21), "rx": 0.142, "ry": 0.114, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.084, "ry": 0.078, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=101, fuerza_pliegues=1.24)

    # Cuello de blusa abierto + bolsillo frontal plano de libreta (sustituye óvalo hinchado).
    c.anadir_cuello_camisa(1.27, 0.090, 0.082, mat_idx=MAT_SECUNDARIA, abierto=True)
    c.anadir_bolsillo_plano((0.0, -0.152, 0.82), 0.140, 0.118, 0.020,
                            pesos=[("Cadera", 0.5), ("Columna", 0.5)], mat_idx=MAT_SECUNDARIA, con_solapa=True)

    # Cuello esculpido + cabeza joven + melena bob asimétrica abierta al rostro (sustituye casco cerrado).
    c.anadir_cuello_esculpido(1.25, 1.39, 0.050, 0.044, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.080)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=0.98, perfil="joven",
    )
    c.anadir_cabello_abierto(
        centro_cab, radios_cab, z_fin=1.34, rx_bajo=0.168, ry_bajo=0.125,
        sesgo_x=0.024, pesos_bajo=[("Cabeza", 1.0)], hueso_pelo="Cabeza", mat_idx=MAT_OSCURO, semilla=103,
    )

    # Brazos en manga corta y manos limpias.
    c.anadir_brazo_canonico(j, "D", 0.054, 0.043, 0.031, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.24, curva_mano=0.78)
    c.anadir_brazo_canonico(j, "I", 0.054, 0.043, 0.031, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.28, curva_mano=0.68)

    # Objeto.D: Calador cónico de sacos pasando exactamente por la palma de la mano derecha.
    pd = j["dedos_d"]
    c.anadir_tubo(
        [pd + Vector((0.08, 0.05, 0.03)), pd, pd + Vector((-0.14, -0.14, -0.05)), pd + Vector((-0.38, -0.28, -0.13))],
        [0.030, 0.032, 0.032, 0.012], [[("Objeto.D", 1.0)]] * 4, segmentos=6, mat_idx=MAT_OBJETO,
    )

    # Objeto.I: Jarra cónica alta de muestras de café con cuello estrecho y gran asa en C.
    pi = j["dedos_i"] + Vector((0.08, -0.04, -0.02))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.14)), "rx": 0.105, "ry": 0.105, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.04)), "rx": 0.075, "ry": 0.075, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.14)), "rx": 0.095, "ry": 0.095, "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=10, mat_idx=MAT_OBJETO, cerrar_arriba=False, tipo="simple")
    c.anadir_tubo([
        pi + Vector((0.08, 0.0, 0.10)), pi + Vector((0.17, 0.0, 0.04)),
        pi + Vector((0.16, 0.0, -0.08)), pi + Vector((0.09, 0.0, -0.11)),
    ], [0.018] * 4, [[("Objeto.I", 1.0)]] * 4, segmentos=5, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "AmbMesaOrigen.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
