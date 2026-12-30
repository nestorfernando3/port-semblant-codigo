"""
Habitante A junto al cartel estatua (AmbienteMandaA.fbx, idPersona: ambiente-manda-a).
Mundo 4 · Ambiente (junto al cartel de la estatua y el mural «la que manda»).
Dibujos: Muerte y mano (mano comentando) y Baile (cintura y soltura).
Estatura ~1,70 m: mujer adulta de suéter amplio de cuello vuelto, falda tubo larga a media pantorrilla,
moño lateral bajo envuelto y periódico doblado en la mano izquierda.
"""

import os
import sys
from mathutils import Vector

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun_m4 import (
    ConstructorMalla, limpiar_escena, crear_armadura_m4, vincular_armadura,
    exportar_personaje_m4, anadir_cuello_estandar, anadir_cabeza_estandar,
    anadir_brazo_organico,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.84,
    "z_columna": 1.02,
    "z_pecho": 1.21,
    "z_hombro": 1.36,
    "z_cuello": 1.42,
    "z_cabeza": 1.51,
    "z_coronilla": 1.70,
    "ancho_cadera": 0.132,
    "z_rodilla": 0.44,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.215,
    "largo_brazo": 0.28,
    "largo_antebrazo": 0.25,
    "largo_mano": 0.15,
    "con_objeto_i": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.60))
    radios_cab = (0.092, 0.104, 0.112)
    arm, j = crear_armadura_m4("AmbienteMandaA", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("AmbienteMandaA_Malla")

    # Piernas finas saliendo bajo la falda tubo con botines de tacón ancho bajo.
    c.anadir_pierna_canonica(j, "D", 0.070, 0.056, 0.044, MAT_CUERPO, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.055, altura_bota=0.16)
    c.anadir_pierna_canonica(j, "I", 0.070, 0.056, 0.044, MAT_CUERPO, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.055, altura_bota=0.16)

    # Falda tubo moderna hasta media pantorrilla con caída y seguimiento de muslos.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.34), "rx": 0.190, "ry": 0.156, "rot": (0.04, 0.05, 0.0), "pliegues": (5, 0.04, 0.2),
         "pesos": [("Faldilla", 0.78), ("Cadera", 0.22)]},
        {"centro": (0.0, 0.01, 0.58), "rx": 0.214, "ry": 0.170, "pesos": [("Faldilla", 0.40), ("Cadera", 0.60)]},
        {"centro": (0.0, 0.00, 0.84), "rx": 0.228, "ry": 0.184, "pesos": [("Cadera", 0.90), ("Columna", 0.10)]},
        {"centro": (0.0, 0.00, 0.96), "rx": 0.188, "ry": 0.152, "pesos": [("Cadera", 0.40), ("Columna", 0.60)]},
    ], segmentos=20, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False, ruido=0.004, semilla=414, fuerza_pliegues=1.12)

    # Suéter corto abullonado de gran cuello vuelto (cisne grueso doblado).
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.92), "rx": 0.208, "ry": 0.170, "pliegues": (6, 0.05, 0.4), "pesos": [("Cadera", 0.45), ("Columna", 0.55)]},
        {"centro": (0.0, -0.01, 1.15), "rx": 0.236, "ry": 0.182, "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.01, 1.34), "rx": 0.212, "ry": 0.160, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.44), "rx": 0.130, "ry": 0.120, "pesos": [("Pecho", 0.45), ("Cuello", 0.55)]},
        {"centro": (0.0, -0.02, 1.52), "rx": 0.118, "ry": 0.114, "pliegues": (5, 0.04, 0.7), "pesos": [("Cuello", 0.85), ("Cabeza", 0.15)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=4140, fuerza_pliegues=1.16)

    # Cabeza + cabello recogido limpio + moño bajo redondeado sobre la nuca izquierda (+X).
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=1.0, perfil="medio")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=414)
    c.anadir_ovoide(
        centro_cab + Vector((0.098, 0.056, -0.034)),
        (0.064, 0.068, 0.066),
        pesos=[("Cabeza", 1.0)], seg_u=12, seg_v=8, mat_idx=MAT_OSCURO,
    )

    # Brazos con mangas abullonadas suaves de punto y manos orgánicas.
    anadir_brazo_organico(c, j, "D", 0.072, 0.064, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.28, puño_ancho=1.32)
    anadir_brazo_organico(c, j, "I", 0.072, 0.064, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.30, curva_mano=0.72, puño_ancho=1.32)

    # Objeto.I: Gran periódico doblado en pliego ancho.
    po = [("Objeto.I", 1.0)]
    o = j["agarre_i"] + Vector((0.03, -0.01, -0.01))
    c.anadir_loft([
        {"centro": o + Vector((0.0, 0.0, -0.22)), "rx": 0.185, "ry": 0.034, "rot": (0.10, 0.18, 0.14), "pesos": po},
        {"centro": o + Vector((0.02, 0.0, 0.04)), "rx": 0.195, "ry": 0.032, "rot": (0.10, 0.18, 0.14), "pesos": po},
        {"centro": o + Vector((0.05, 0.0, 0.23)), "rx": 0.155, "ry": 0.026, "rot": (0.14, 0.22, 0.14), "pesos": po},
    ], segmentos=6, mat_idx=MAT_OBJETO, tipo="simple")

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "AmbienteMandaA")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
