"""
Quien cose el toldo (QuienCoseToldo.fbx) — Mundo 3: El Pasaje (idPersona: quien-cose-toldo).
Referencia principal: «Cuerpo y noche» (ig-cuerpo-y-noche.png) y «Muerte y mano» (ig-muerte-y-mano.png):
costurera mayor robusta con rodete bajo ladeado, blusón de lonera con pliegues y cinta métrica plana,
lona doblada colgando del antebrazo derecho y grandes tijeras de sastre abiertas en X. Estatura ~1,64 m.
"""

import math
import os
import sys
from mathutils import Vector

DIR_M3 = os.path.dirname(os.path.abspath(__file__))
if DIR_M3 not in sys.path:
    sys.path.insert(0, DIR_M3)

from comun_m3 import (
    ConstructorMalla, limpiar_escena, crear_armadura_mundo3, vincular_armadura, exportar_fbx,
    CARPETA_FBX_M3,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.74,
    "z_columna": 0.92,
    "z_pecho": 1.11,
    "z_hombro": 1.25,
    "z_cuello": 1.33,
    "z_cabeza": 1.43,
    "z_coronilla": 1.65,
    "ancho_cadera": 0.165,
    "z_rodilla": 0.39,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.240,
    "largo_brazo": 0.27,
    "largo_antebrazo": 0.25,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.54))
    radios_cab = (0.116, 0.124, 0.128)
    arm, j = crear_armadura_mundo3("QuienCoseToldo", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienCoseToldo_Malla")

    # Pantalón ancho de taller y calzado plano recio.
    c.anadir_pierna_canonica(j, "D", 0.114, 0.096, 0.072, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.072, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.114, 0.096, 0.072, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.072, altura_bota=0.11)

    # Blusón amplio de costurera con pliegues hondos y cuello abierto.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.66), "rx": 0.278, "ry": 0.218, "rot": (0.05, 0.07, 0.0), "pliegues": (6, 0.06, 0.4),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.92), "rx": 0.262, "ry": 0.208, "pesos": [("Columna", 0.65), ("Cadera", 0.35)]},
        {"centro": (0.0, -0.01, 1.14), "rx": 0.254, "ry": 0.194, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.26), "rx": 0.188, "ry": 0.148, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.0, -0.01, 1.34), "rx": 0.106, "ry": 0.096, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=171, fuerza_pliegues=1.22)

    c.anadir_cuello_camisa(1.33, 0.110, 0.100, mat_idx=MAT_PRENDA, abierto=True)
    # Cinta métrica plana claramente orgullosa por delante del pecho (cero hundimiento en el blusón).
    c.anadir_tubo(
        [
            (-0.095, -0.232, 0.96), (-0.095, -0.226, 1.14), (-0.088, -0.175, 1.29),
            ( 0.000,  0.112, 1.36), ( 0.088, -0.175, 1.29), ( 0.092, -0.226, 1.14), ( 0.088, -0.232, 1.02),
        ],
        [(0.018, 0.006)] * 7,
        [[("Columna", 1.0)], [("Pecho", 0.6), ("Columna", 0.4)], [("Pecho", 1.0)], [("Cuello", 1.0)], [("Pecho", 1.0)], [("Pecho", 0.6), ("Columna", 0.4)], [("Columna", 1.0)]],
        segmentos=6, mat_idx=MAT_OBJETO, referencia=Vector((0.0, -1.0, 0.0)),
    )
    c.anadir_bolsillo_plano((0.165, -0.190, 0.80), 0.115, 0.120, 0.022, rot=(0.0, 0.0, 0.45),
                            pesos=[("Cadera", 0.7), ("Columna", 0.3)], mat_idx=MAT_SECUNDARIA, con_solapa=False)

    # Cuello esculpido + cabeza mayor robusta + cabello recogido con rodete bajo ladeado.
    c.anadir_cuello_esculpido(1.30, 1.43, 0.064, 0.056, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.100)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="ancho", escala_rostro=1.06, perfil="mayor",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=173)
    c.anadir_loft([
        {"centro": (0.095, 0.068, 1.525), "rx": 0.056, "ry": 0.060, "rot": (0.08, 0.30, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.128, 0.075, 1.515), "rx": 0.082, "ry": 0.084, "rot": (0.08, 0.30, 0.0), "pliegues": (6, 0.05, 0.5), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.155, 0.080, 1.505), "rx": 0.052, "ry": 0.056, "rot": (0.08, 0.30, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OSCURO, tipo="simple")

    # Brazos fuertes en manga corta y manos hábiles.
    c.anadir_brazo_canonico(j, "D", 0.076, 0.060, 0.043, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.65)
    c.anadir_brazo_canonico(j, "I", 0.076, 0.060, 0.043, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.42, curva_mano=0.45)

    # Objeto.D: Paño grueso de toldo doblado colgando alto desde la mano derecha.
    pd = j["dedos_d"]
    c.anadir_loft([
        {"centro": pd + Vector((0.0, 0.0, 0.04)), "rx": 0.10, "ry": 0.09, "pesos": [("Objeto.D", 1.0)]},
        {"centro": pd + Vector((-0.02, -0.02, -0.18)), "rx": 0.15, "ry": 0.08, "pliegues": (4, 0.14, 0.4), "pesos": [("Objeto.D", 1.0)]},
        {"centro": pd + Vector((-0.03, -0.02, -0.34)), "rx": 0.17, "ry": 0.07, "rot": (0.06, -0.16, 0.0), "pliegues": (5, 0.16, 0.9), "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OBJETO, cerrar_abajo=False, ruido=0.005, semilla=172, tipo="simple")

    # Objeto.I: Grandes tijeras de lonero abiertas en X con hojas nítidas.
    pi = j["dedos_i"]
    eje = (j["dir_i"] * 0.85 + Vector((0.0, -0.45, 0.25))).normalized()
    piv = pi + eje * 0.12
    perp = Vector((0.0, 0.0, 1.0))
    c.anadir_tubo([pi - perp * 0.05, piv, piv + eje * 0.30 + perp * 0.12], [0.024, 0.024, 0.011], [[("Objeto.I", 1.0)]] * 3, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_tubo([pi + perp * 0.05, piv, piv + eje * 0.30 - perp * 0.12], [0.024, 0.024, 0.011], [[("Objeto.I", 1.0)]] * 3, segmentos=5, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "QuienCoseToldo.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
