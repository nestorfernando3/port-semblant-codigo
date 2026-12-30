"""
Paseante del pasaje (QuienMiraPasaje.fbx) — Mundo 3: El Pasaje (idPersona: quien-mira-pasaje).
Referencia principal: «Luna y paraguas» (ig-luna-y-paraguas.png) y «Staring at the woods»
(ig-staring-at-the-woods.png): sombrero cloche de fieltro con cinta y ala caída,
capa urbana corta asimétrica con pliegues hondos, catálogo abierto en V y bolso rígido. Estatura ~1,63 m.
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
    "ancho_cadera": 0.142,
    "z_rodilla": 0.39,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.208,
    "largo_brazo": 0.27,
    "largo_antebrazo": 0.25,
    "largo_mano": 0.14,
    "con_objeto_d": True,
    "con_objeto_i": True,
    "con_faldilla": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.54))
    radios_cab = (0.114, 0.124, 0.128)
    arm, j = crear_armadura_mundo3("QuienMiraPasaje", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienMiraPasaje_Malla")

    # Pantalón holgado y calzado urbano cómodo.
    c.anadir_pierna_canonica(j, "D", 0.094, 0.082, 0.066, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.066, altura_bota=0.12)
    c.anadir_pierna_canonica(j, "I", 0.094, 0.082, 0.066, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.066, altura_bota=0.12)

    # Capa urbana corta asimétrica con caída blanda, pliegues generosos y cuello vuelto.
    c.anadir_loft([
        {"centro": (0.05, 0.03, 0.74), "rx": 0.305, "ry": 0.225, "rot": (0.09, -0.28, 0.0), "pliegues": (7, 0.07, 0.3),
         "pesos": [("Faldilla", 0.6), ("Cadera", 0.4)]},
        {"centro": (0.03, 0.02, 0.98), "rx": 0.260, "ry": 0.192, "rot": (0.05, -0.15, 0.0), "pesos": [("Columna", 0.6), ("Pecho", 0.4)]},
        {"centro": (0.01, -0.01, 1.20), "rx": 0.214, "ry": 0.158, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.00, -0.01, 1.33), "rx": 0.126, "ry": 0.110, "pesos": [("Pecho", 0.5), ("Cuello", 0.5)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=191, fuerza_pliegues=1.34)
    c.anadir_cuello_camisa(1.32, 0.124, 0.108, mat_idx=MAT_PRENDA, abierto=False)

    # Cuello esculpido + cabeza mayor + melena asomando en la nuca + sombrero cloche con cinta y ala caída.
    c.anadir_cuello_esculpido(1.30, 1.43, 0.054, 0.048, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.088)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=1.00, perfil="mayor",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=193)
    # Sombrero cloche redondeado estrictamente por fuera del cráneo, con ala campaniforme y cinta
    # (levantado ligeramente para despejar por completo las cejas).
    rot_s = (-0.08, 0.07, 0.0)
    c.anadir_loft([
        {"centro": (0.000, -0.024, 1.574), "rx": 0.158, "ry": 0.168, "rot": rot_s, "pliegues": (6, 0.025, 0.2), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.000, -0.024, 1.606), "rx": 0.136, "ry": 0.146, "rot": rot_s, "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.002, -0.022, 1.669), "rx": 0.132, "ry": 0.142, "rot": rot_s, "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.004, -0.018, 1.720), "rx": 0.086, "ry": 0.094, "rot": rot_s, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=16, mat_idx=MAT_OSCURO, tipo="simple")
    c.anadir_loft([
        {"centro": (0.000, -0.024, 1.602), "rx": 0.140, "ry": 0.150, "rot": rot_s, "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.001, -0.023, 1.630), "rx": 0.138, "ry": 0.148, "rot": rot_s, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=14, mat_idx=MAT_SECUNDARIA, tipo="simple")

    # Brazos libres saliendo de la capa.
    c.anadir_brazo_canonico(j, "D", 0.058, 0.046, 0.035, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.26, curva_mano=0.45)
    c.anadir_brazo_canonico(j, "I", 0.058, 0.046, 0.035, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.24, curva_mano=0.68)

    # Objeto.D: Catálogo/guía abierto en V con lomo firme en la palma.
    pd = j["dedos_d"]
    c.anadir_tubo([pd + Vector((0.0, -0.02, -0.10)), pd, pd + Vector((0.0, -0.02, 0.20))], [0.024, 0.026, 0.024], [[("Objeto.D", 1.0)]] * 3, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_loft([
        {"centro": pd + Vector((-0.09, -0.04, -0.10)), "rx": 0.135, "ry": 0.028, "rot": (0.28, -0.25, 0.45), "pesos": [("Objeto.D", 1.0)]},
        {"centro": pd + Vector((-0.09, -0.04,  0.20)), "rx": 0.135, "ry": 0.028, "rot": (0.28, -0.25, 0.45), "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=4, mat_idx=MAT_OBJETO, tipo="simple")
    c.anadir_loft([
        {"centro": pd + Vector((0.08, -0.05, -0.10)), "rx": 0.135, "ry": 0.028, "rot": (0.28, 0.25, -0.35), "pesos": [("Objeto.D", 1.0)]},
        {"centro": pd + Vector((0.08, -0.05,  0.20)), "rx": 0.135, "ry": 0.028, "rot": (0.28, 0.25, -0.35), "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=4, mat_idx=MAT_OBJETO, tipo="simple")

    # Objeto.I: Bolso rígido redondeado de gran tamaño con asa arqueada ancha.
    pi = j["dedos_i"]
    c.anadir_tubo([pi + Vector((-0.07, -0.05, -0.13)), pi, pi + Vector((0.07, 0.05, -0.13))], [0.018] * 3, [[("Objeto.I", 1.0)]] * 3, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_ovoide(pi + Vector((0.0, 0.0, -0.28)), (0.148, 0.128, 0.168), rot=(0.0, 0.0, 0.50), pesos=[("Objeto.I", 1.0)], seg_u=10, seg_v=7, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "QuienMiraPasaje.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
