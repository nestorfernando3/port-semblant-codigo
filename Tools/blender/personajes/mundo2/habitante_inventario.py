"""
Habitante de inventario (HabitanteInventario.fbx) — Mundo 2 (idPersona: habitante-inventario).
Referencia principal: «Is it gone» (ig-is-it-gone.png, cuello largo atento, hombros blandos caídos
y guardapolvo acampanado continuo con solapas planas y bolsillos de parche). Estatura ~1,68 m.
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
    "z_cadera": 0.76,
    "z_columna": 0.94,
    "z_pecho": 1.13,
    "z_hombro": 1.28,
    "z_cuello": 1.36,
    "z_cabeza": 1.45,
    "z_coronilla": 1.67,
    "ancho_cadera": 0.118,
    "z_rodilla": 0.41,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.184,
    "largo_brazo": 0.28,
    "largo_antebrazo": 0.26,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_objeto_i": True,
    "con_faldilla": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.028, 1.555))
    radios_cab = (0.112, 0.126, 0.136)
    arm, j = crear_armadura_mundo2("HabitanteInventario", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("HabitanteInventario_Malla")

    # Piernas finas y calzado ligero de almacén.
    c.anadir_pierna_canonica(j, "D", 0.074, 0.062, 0.048, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.074, 0.062, 0.048, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.10)

    # Guardapolvo acampanado continuo con pliegues verticales y seguimiento de muslos al caminar.
    c.anadir_loft([
        {"centro": (0.0, 0.02, 0.48), "rx": 0.275, "ry": 0.205, "rot": (0.08, -0.12, 0.0), "pliegues": (6, 0.06, 0.5),
         "pesos": [("Faldilla", 0.72), ("Cadera", 0.28)]},
        {"centro": (0.0, 0.01, 0.76), "rx": 0.236, "ry": 0.174, "pesos": [("Cadera", 0.65), ("Columna", 0.35)]},
        {"centro": (0.0, 0.00, 0.96), "rx": 0.196, "ry": 0.150, "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, -0.01, 1.16), "rx": 0.188, "ry": 0.142, "pesos": [("Pecho", 0.75), ("Columna", 0.25)]},
        {"centro": (0.0, -0.02, 1.28), "rx": 0.148, "ry": 0.118, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.02, 1.36), "rx": 0.088, "ry": 0.082, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=71,
       fuerza_pliegues=1.28, abertura_frente=0.14)

    # Solapas planas de bata y bolsillos de parche planos (sustituyen tubos y óvalos hinchados).
    c.anadir_solapas_abrigo(1.14, 1.36, 0.140, ancho=0.092, prof_v=0.20, mat_idx=MAT_SECUNDARIA, mat_camisa=MAT_SECUNDARIA)
    c.anadir_bolsillo_plano((-0.175, -0.115, 0.72), 0.110, 0.125, 0.020, rot=(0.04, 0.0, -0.78),
                            pesos=[("Cadera", 0.7), ("Faldilla", 0.3)], mat_idx=MAT_SECUNDARIA, con_solapa=True)
    c.anadir_bolsillo_plano(( 0.175, -0.115, 0.71), 0.110, 0.125, 0.020, rot=(0.04, 0.0,  0.78),
                            pesos=[("Cadera", 0.7), ("Faldilla", 0.3)], mat_idx=MAT_SECUNDARIA, con_solapa=True)

    # Cuello proporcionado + cabeza estilizada + cabello recogido con flequillo alto ladeado (sin cruzar el ojo).
    c.anadir_cuello_esculpido(1.32, 1.46, 0.056, 0.050, y_base=-0.018, y_top=-0.028, ancho_clavicula=0.086)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="largo", escala_rostro=1.02, perfil="esbelto",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="ladeado", sesgo_x=-0.018, mat_idx=MAT_OSCURO, semilla=73)
    c.anadir_tubo(
        [
            centro_cab + Vector(( 0.03, -0.055, 0.118)),
            centro_cab + Vector((-0.04, -0.095, 0.098)),
            centro_cab + Vector((-0.095, -0.068, 0.064)),
        ],
        [(0.036, 0.018), (0.040, 0.020), (0.024, 0.014)],
        [[("Cabeza", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OSCURO,
    )

    # Brazos en manga larga de guardapolvo y manos expresivas.
    c.anadir_brazo_canonico(j, "D", 0.054, 0.043, 0.031, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.36, curva_mano=0.45)
    c.anadir_brazo_canonico(j, "I", 0.054, 0.043, 0.031, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.32, curva_mano=0.65)

    # Objeto.I: Portapapeles grande con pinza metálica girado 35° apoyado directamente en la palma.
    pi = j["dedos_i"] + Vector((0.02, -0.02, 0.14))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.18)), "rx": 0.21, "ry": 0.028, "rot": (0.14, 0.10, 0.58), "pesos": [("Objeto.I", 1.0)]},
        {"centro": j["dedos_i"] + Vector((0.01, -0.01, 0.0)), "rx": 0.21, "ry": 0.028, "rot": (0.14, 0.10, 0.58), "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.24)), "rx": 0.21, "ry": 0.028, "rot": (0.14, 0.10, 0.58), "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=4, mat_idx=MAT_OBJETO, tipo="simple")
    c.anadir_ovoide(pi + Vector((0.0, 0.0, 0.27)), (0.066, 0.044, 0.044), pesos=[("Objeto.I", 1.0)], seg_u=6, seg_v=4, mat_idx=MAT_OSCURO)

    # Objeto.D: Lápiz de carpintero grueso y rotundo.
    pd = j["dedos_d"]
    c.anadir_tubo(
        [pd + Vector((0.09, 0.06, 0.08)), pd + Vector((-0.26, -0.25, 0.02))],
        [0.028, 0.014], [[("Objeto.D", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OBJETO,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "HabitanteInventario.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
