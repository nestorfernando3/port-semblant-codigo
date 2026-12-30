"""
Quien lava las tazas (QuienLavaTazas.fbx) — Mundo 3: El Pasaje (idPersona: quien-lava-tazas).
Referencia principal: «Muerte y mano» (ig-muerte-y-mano.png) y «Baile» (ig-baile.png):
mujer compacta y recia con delantal de oficio con bolsillo y cinta, grandes guantes de goma,
media melena ondulada abierta al rostro, gran taza con asa en C y paño de secar. Estatura ~1,56 m.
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
    "z_cadera": 0.70,
    "z_columna": 0.87,
    "z_pecho": 1.05,
    "z_hombro": 1.18,
    "z_cuello": 1.25,
    "z_cabeza": 1.35,
    "z_coronilla": 1.57,
    "ancho_cadera": 0.145,
    "z_rodilla": 0.38,
    "z_tobillo": 0.08,
    "ancho_hombro": 0.206,
    "largo_brazo": 0.25,
    "largo_antebrazo": 0.23,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.46))
    radios_cab = (0.112, 0.122, 0.126)
    arm, j = crear_armadura_mundo3("QuienLavaTazas", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienLavaTazas_Malla")

    # Pantalón amplio de cafetería y calzado antideslizante.
    c.anadir_pierna_canonica(j, "D", 0.096, 0.082, 0.066, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.068, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.096, 0.082, 0.066, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.068, altura_bota=0.10)

    # Blusa y delantal impermeable de lavado con pliegues y seguimiento de muslos.
    c.anadir_loft([
        {"centro": (0.0, -0.01, 0.48), "rx": 0.244, "ry": 0.184, "rot": (0.04, 0.05, 0.0), "pliegues": (6, 0.06, 0.3),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.78), "rx": 0.228, "ry": 0.178, "pesos": [("Cadera", 0.5), ("Columna", 0.5)]},
        {"centro": (0.0, -0.01, 1.04), "rx": 0.214, "ry": 0.166, "pesos": [("Pecho", 0.75), ("Columna", 0.25)]},
        {"centro": (0.0, -0.01, 1.18), "rx": 0.156, "ry": 0.128, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.26), "rx": 0.090, "ry": 0.084, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=151, fuerza_pliegues=1.22)

    # Cuello de blusa + cinta del delantal orgullosa + bolsillo central de delantal.
    c.anadir_cuello_camisa(1.25, 0.096, 0.088, mat_idx=MAT_SECUNDARIA, abierto=True)
    c.anadir_cinturon_esculpido(0.79, 0.230, 0.180, alto=0.038,
                                pesos=[("Cadera", 0.55), ("Columna", 0.45)], mat_idx=MAT_OSCURO, mat_hebilla=None)
    c.anadir_bolsillo_plano((0.0, -0.188, 0.65), 0.160, 0.120, 0.020,
                            pesos=[("Cadera", 0.8), ("Columna", 0.2)], mat_idx=MAT_SECUNDARIA, con_solapa=False)

    # Cuello esculpido + cabeza robusta + media melena abierta ondulada (sustituye dos bolas apiladas).
    c.anadir_cuello_esculpido(1.22, 1.35, 0.054, 0.049, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.088)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=1.02, perfil="robusto",
    )
    c.anadir_cabello_abierto(
        centro_cab, radios_cab, z_fin=1.36, rx_bajo=0.148, ry_bajo=0.128,
        sesgo_x=-0.015, pesos_bajo=[("Cabeza", 1.0)], hueso_pelo="Cabeza", mat_idx=MAT_OSCURO, semilla=153,
    )

    # Mangas cortas y guantes grandes de lavado de loza.
    c.anadir_brazo_canonico(j, "D", 0.064, 0.052, 0.046, MAT_PRENDA, MAT_SECUNDARIA, MAT_SECUNDARIA, manga_corta=True, escala_mano=1.46, curva_mano=0.58, puño_ancho=1.34)
    c.anadir_brazo_canonico(j, "I", 0.064, 0.052, 0.046, MAT_PRENDA, MAT_SECUNDARIA, MAT_SECUNDARIA, manga_corta=True, escala_mano=1.46, curva_mano=0.62, puño_ancho=1.34)

    # Objeto.I: Gran taza de loza con asa en C sobre platillo ancho.
    pi = j["dedos_i"] + Vector((0.06, -0.04, 0.03))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, 0.0)), "rx": 0.155, "ry": 0.155, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.025)), "rx": 0.175, "ry": 0.175, "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OBJETO, tipo="simple")
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, 0.025)), "rx": 0.088, "ry": 0.088, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.19)), "rx": 0.125, "ry": 0.125, "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OBJETO, cerrar_arriba=False, tipo="simple")
    c.anadir_tubo([
        pi + Vector((0.11, 0.0, 0.16)), pi + Vector((0.20, 0.0, 0.13)),
        pi + Vector((0.19, 0.0, 0.05)), pi + Vector((0.10, 0.0, 0.04)),
    ], [0.022] * 4, [[("Objeto.I", 1.0)]] * 4, segmentos=6, mat_idx=MAT_OBJETO)

    # Objeto.D: Paño de secar cayendo blando desde la mano enguantada.
    pd = j["dedos_d"]
    c.anadir_loft([
        {"centro": pd, "rx": 0.040, "ry": 0.034, "pesos": [("Objeto.D", 1.0)]},
        {"centro": pd + Vector((-0.03, -0.02, -0.19)), "rx": 0.092, "ry": 0.044, "rot": (0.12, -0.15, 0.0), "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=8, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False, tipo="simple")

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "QuienLavaTazas.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
