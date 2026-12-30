"""
Vecino en la tarima (ComparsaVecinoB.fbx, idPersona: comparsa-vecino-b).
Mundo 5 · Desarrollo (vecino alto sobre la tarima leyendo el folleto a medio vestir).
Dibujos: City Lights (espalda alta monumental) e Is it gone (abrigo caído en diagonal).
Estatura ~1,94 m: hombre alto y corpulento con gabardina ligera puesta a medias con solapas
y caída diagonal fluida, cabeza despejada con ApoyoMascara (SIN máscara modelada).
"""

import os
import sys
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
    "z_cadera": 0.96,
    "z_columna": 1.16,
    "z_pecho": 1.38,
    "z_hombro": 1.56,
    "z_cuello": 1.63,
    "z_cabeza": 1.72,
    "z_coronilla": 1.94,
    "ancho_cadera": 0.148,
    "z_rodilla": 0.51,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.280,
    "largo_brazo": 0.33,
    "largo_antebrazo": 0.30,
    "largo_mano": 0.16,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.82))
    radios_cab = (0.100, 0.112, 0.116)
    arm, j = crear_armadura_m5("ComparsaVecinoB", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("ComparsaVecinoB_Malla")

    # Pantalón recto largo y botas urbanas sólidas.
    c.anadir_pierna_canonica(j, "D", 0.100, 0.084, 0.070, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.072, altura_bota=0.15)
    c.anadir_pierna_canonica(j, "I", 0.100, 0.084, 0.070, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.072, altura_bota=0.15)

    # Camisa interior ajustada (clara holgura bajo la gabardina puesta a medias, cero penetración).
    c.anadir_loft([
        {"centro": (0.0, 0.0, 0.92), "rx": 0.192, "ry": 0.145, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.0, 1.24), "rx": 0.208, "ry": 0.150, "pesos": [("Columna", 0.45), ("Pecho", 0.55)]},
        {"centro": (0.0, -0.01, 1.50), "rx": 0.220, "ry": 0.148, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.64), "rx": 0.126, "ry": 0.108, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=18, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False, tipo="simple")
    c.anadir_cuello_camisa(1.63, 0.128, 0.110, mat_idx=MAT_SECUNDARIA, abierto=True)

    # Gabardina ligera puesta a medias en caída diagonal fluida, siempre 4-6 cm por fuera de la camisa.
    c.anadir_loft([
        {"centro": (-0.06, 0.03, 0.50), "rx": 0.320, "ry": 0.228, "rot": (0.08, 0.22, 0.0), "pliegues": (6, 0.065, 0.4),
         "pesos": [("Faldilla", 0.78), ("Cadera", 0.22)]},
        {"centro": (-0.03, 0.01, 0.92), "rx": 0.296, "ry": 0.222, "rot": (0.05, 0.14, 0.0), "pesos": [("Cadera", 0.50), ("Columna", 0.50)]},
        {"centro": (-0.02, 0.00, 1.32), "rx": 0.292, "ry": 0.216, "rot": (0.03, 0.10, 0.0), "pesos": [("Columna", 0.30), ("Pecho", 0.70)]},
        {"centro": (-0.01, -0.005, 1.54), "rx": 0.264, "ry": 0.194, "rot": (0.0, 0.15, 0.0), "pesos": [("Pecho", 1.0)]},
        {"centro": (-0.01, -0.01, 1.61), "rx": 0.172, "ry": 0.148, "rot": (0.0, 0.10, 0.0), "pesos": [("Pecho", 0.75), ("Cuello", 0.25)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=506,
       fuerza_pliegues=1.26, abertura_frente=0.0)

    # Cuello + cabeza despejada de pelo corto (frente 100% libre para ApoyoMascara, SIN máscara modelada!).
    anadir_cuello_estandar(c, 1.61, 1.73, 0.062, 0.054)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.04, perfil="anguloso")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=506)

    # Brazo derecho metido en la manga larga del sobretodo; brazo izquierdo en manga de camisa con manos orgánicas.
    anadir_brazo_organico(c, j, "D", 0.078, 0.062, 0.044, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.28, puño_ancho=1.22)
    anadir_brazo_organico(c, j, "I", 0.068, 0.054, 0.038, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.34, curva_mano=0.60)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "ComparsaVecinoB")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
