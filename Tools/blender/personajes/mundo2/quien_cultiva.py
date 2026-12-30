"""
Quien lo cultivó (QuienCultiva.fbx) — Mundo 2: Almacenes del muelle (idPersona: quien-cultiva).
Referencia principal: «Paisaje y cuerpo» (ig-paisaje-cuerpo.png, hombros blandos y contorno fluido)
y «Muerte y mano» (ig-muerte-y-mano.png, manos grandes de labor). Estatura ~1,62 m.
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
    "z_hombro": 1.22,
    "z_cuello": 1.30,
    "z_cabeza": 1.40,
    "z_coronilla": 1.63,
    "ancho_cadera": 0.125,
    "z_rodilla": 0.39,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.180,
    "largo_brazo": 0.27,
    "largo_antebrazo": 0.25,
    "largo_mano": 0.15,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.51))
    radios_cab = (0.112, 0.124, 0.132)
    arm, j = crear_armadura_mundo2("QuienCultiva", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienCultiva_Malla")

    # Pantalón de faena remangado y botas bajas de tierra.
    c.anadir_pierna_canonica(j, "D", 0.088, 0.072, 0.056, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.062, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.088, 0.072, 0.056, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.062, altura_bota=0.14)

    # Blusa amplia de trabajo con hombros caídos suaves, pliegues vivos y bajo sesgado.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.59), "rx": 0.236, "ry": 0.176, "rot": (0.06, 0.09, 0.0), "pliegues": (6, 0.06, 0.4),
         "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, 0.00, 0.86), "rx": 0.190, "ry": 0.150, "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, -0.01, 1.10), "rx": 0.196, "ry": 0.148, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.22), "rx": 0.154, "ry": 0.122, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.0, -0.01, 1.30), "rx": 0.088, "ry": 0.082, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=21, fuerza_pliegues=1.24)

    # Cuello de camisa doblado abierto y faja ceñida orgullosa que sujeta la cesta de recolección.
    c.anadir_cuello_camisa(1.29, 0.096, 0.086, mat_idx=MAT_SECUNDARIA, abierto=True)
    c.anadir_cinturon_esculpido(0.86, 0.192, 0.152, alto=0.044,
                                pesos=[("Cadera", 0.55), ("Columna", 0.45)], mat_idx=MAT_OSCURO, mat_hebilla=None)

    # Cesta profunda de recolección atada al costado derecho (-X) con borde trenzado.
    c.anadir_loft([
        {"centro": (-0.25, 0.10, 0.56), "rx": 0.104, "ry": 0.114, "rot": (0.14, -0.22, 0.0), "pesos": [("Cadera", 1.0)]},
        {"centro": (-0.28, 0.09, 0.68), "rx": 0.136, "ry": 0.142, "rot": (0.14, -0.22, 0.0), "pliegues": (6, 0.04, 0.3), "pesos": [("Cadera", 1.0)]},
        {"centro": (-0.29, 0.08, 0.80), "rx": 0.156, "ry": 0.160, "rot": (0.14, -0.22, 0.0), "pesos": [("Cadera", 1.0)]},
        {"centro": (-0.30, 0.08, 0.85), "rx": 0.172, "ry": 0.176, "rot": (0.14, -0.22, 0.0), "pesos": [("Cadera", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OBJETO, cerrar_arriba=False, ruido=0.004, semilla=22, tipo="simple")

    # Cuello esculpido + cabeza con carácter + cabello natural texturado + trazo único de tinta.
    c.anadir_cuello_esculpido(1.28, 1.41, 0.054, 0.048, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.086)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, rot=(0.03, 0.0, 0.0),
        estilo_rostro="arco", escala_rostro=1.02, perfil="medio",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, rot=(0.03, 0.0, 0.0), estilo="despeinado", mat_idx=MAT_OSCURO, semilla=23)

    # Brazos con mangas remangadas y manos grandes expresivas de labranza.
    c.anadir_brazo_canonico(j, "D", 0.056, 0.044, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.45, curva_mano=0.30)
    c.anadir_brazo_canonico(j, "I", 0.056, 0.044, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.60)

    # Objeto.I: Zaranda honda de café (aro de madera y malla honda) venteada en aire limpio.
    pi = j["dedos_i"] + Vector((0.08, -0.06, -0.14))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.08)), "rx": 0.18, "ry": 0.22, "rot": (0.55, 0.38, 0.25), "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.02)), "rx": 0.23, "ry": 0.26, "rot": (0.55, 0.38, 0.25), "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.05)), "rx": 0.245, "ry": 0.275, "rot": (0.55, 0.38, 0.25), "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OBJETO, ruido=0.004, semilla=24, tipo="simple")

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "QuienCultiva.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
