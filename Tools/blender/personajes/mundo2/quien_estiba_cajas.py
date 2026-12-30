"""
Quien estiba cajas (QuienEstibaCajas.fbx) — Mundo 2: Almacenes del muelle (idPersona: quien-estiba-cajas).
Referencia principal: «Cuerpo y noche» (ig-cuerpo-y-noche.png) y «Muerte y mano» (ig-muerte-y-mano.png).
Mujer robusta de hombros blandos y botas altas de muelle haciendo palanca a dos manos con una pata de
cabra gruesa. Estatura ~1,70 m.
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
    "z_columna": 0.96,
    "z_pecho": 1.16,
    "z_hombro": 1.29,
    "z_cuello": 1.38,
    "z_cabeza": 1.48,
    "z_coronilla": 1.71,
    "ancho_cadera": 0.162,
    "z_rodilla": 0.41,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.232,
    "largo_brazo": 0.28,
    "largo_antebrazo": 0.26,
    "largo_mano": 0.16,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.59))
    radios_cab = (0.118, 0.126, 0.130)
    arm, j = crear_armadura_mundo2("QuienEstibaCajas", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienEstibaCajas_Malla")

    # Pantalón robusto y botas acampanadas de goma hasta media pantorrilla.
    c.anadir_pierna_canonica(j, "D", 0.114, 0.096, 0.072, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.074, altura_bota=0.23, bota_acampanada=True)
    c.anadir_pierna_canonica(j, "I", 0.114, 0.096, 0.072, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.074, altura_bota=0.23, bota_acampanada=True)

    # Chaleco utilitario de lona con pliegues firmes y hombros muy redondeados.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.69), "rx": 0.268, "ry": 0.208, "rot": (0.05, -0.08, 0.0), "pliegues": (5, 0.05, 0.3),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.94), "rx": 0.246, "ry": 0.188, "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, -0.01, 1.15), "rx": 0.242, "ry": 0.184, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.184, "ry": 0.146, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.0, -0.01, 1.37), "rx": 0.104, "ry": 0.096, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=51, fuerza_pliegues=1.18)

    # Cuello doblado de camisa + bolsillos planos de herramientas con solapa (sustituyen óvalos hinchados).
    c.anadir_cuello_camisa(1.36, 0.110, 0.100, mat_idx=MAT_SECUNDARIA, abierto=True)
    c.anadir_bolsillo_plano((-0.165, -0.178, 0.85), 0.120, 0.125, 0.024, rot=(0.0, 0.0, -0.45),
                            pesos=[("Cadera", 0.6), ("Columna", 0.4)], mat_idx=MAT_SECUNDARIA, con_solapa=True)
    c.anadir_bolsillo_plano(( 0.165, -0.178, 0.85), 0.120, 0.125, 0.024, rot=(0.0, 0.0,  0.45),
                            pesos=[("Cadera", 0.6), ("Columna", 0.4)], mat_idx=MAT_SECUNDARIA, con_solapa=True)

    # Cuello firme esculpido + cabeza generosa + corte asimétrico limpio + trazo ancho.
    c.anadir_cuello_esculpido(1.34, 1.49, 0.066, 0.058, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.102)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="ancho", escala_rostro=1.08, perfil="robusto",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="ladeado", sesgo_x=-0.026, mat_idx=MAT_OSCURO, semilla=53)
    # Mechón asimétrico alto sobre la frente-derecha que marca su silueta en 3/4 sin cruzar el ojo.
    c.anadir_tubo(
        [
            centro_cab + Vector(( 0.02, -0.04, 0.120)),
            centro_cab + Vector((-0.06, -0.072, 0.114)),
            centro_cab + Vector((-0.116, -0.032, 0.068)),
        ],
        [(0.046, 0.022), (0.048, 0.024), (0.028, 0.016)],
        [[("Cabeza", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OSCURO,
    )

    # Brazos fuertes en manga corta + manos firmes.
    c.anadir_brazo_canonico(j, "D", 0.076, 0.060, 0.043, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.72)
    c.anadir_brazo_canonico(j, "I", 0.076, 0.060, 0.043, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.72)

    # Objeto.I: Pata de cabra forjada engrosada (+25 %) para lectura impecable a 15 m y en perfil.
    pi = j["dedos_i"]
    eje = (j["dir_i"] * 0.88 + Vector((0.0, -0.45, -0.08))).normalized()
    p_atras = pi - eje * 0.45
    p_cuello = pi + eje * 0.64
    p_curva = p_cuello + eje * 0.13 + Vector((0.0, 0.0, 0.22))
    p_una = p_curva - eje * 0.22 + Vector((0.0, 0.0, 0.11))
    c.anadir_tubo(
        [p_atras, pi, p_cuello, p_curva, p_una],
        [0.032, 0.036, 0.036, 0.034, 0.022],
        [[("Objeto.I", 1.0)]] * 5, segmentos=6, mat_idx=MAT_OBJETO,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "QuienEstibaCajas.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
