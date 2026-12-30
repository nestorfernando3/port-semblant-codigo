"""
Quien encuadra el pasaje (QuienEncuadraPasaje.fbx) — Mundo 3 (idPersona: quien-encuadra-pasaje).
Referencia principal: «Girasol» (ig-girasol.png) y «Baile» (ig-baile.png):
gabardina corta abierta asimétrica de solapas altas, bufanda larga en cinta ondulante al viento,
flequillo despeinado y marco visor rectangular hueco. Estatura ~1,75 m.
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
    "z_cadera": 0.82,
    "z_columna": 1.01,
    "z_pecho": 1.21,
    "z_hombro": 1.36,
    "z_cuello": 1.44,
    "z_cabeza": 1.54,
    "z_coronilla": 1.76,
    "ancho_cadera": 0.122,
    "z_rodilla": 0.43,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.200,
    "largo_brazo": 0.30,
    "largo_antebrazo": 0.28,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.65))
    radios_cab = (0.110, 0.122, 0.130)
    arm, j = crear_armadura_mundo3("QuienEncuadraPasaje", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienEncuadraPasaje_Malla")

    # Pantalón recto y botines de calle.
    c.anadir_pierna_canonica(j, "D", 0.080, 0.066, 0.052, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.060, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.080, 0.066, 0.052, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.060, altura_bota=0.14)

    # Gabardina corta abierta asimétrica con vuelo dinámico y hombros caídos suaves.
    c.anadir_loft([
        {"centro": (0.01, 0.04, 0.64), "rx": 0.274, "ry": 0.214, "rot": (0.14, -0.20, 0.0), "pliegues": (6, 0.065, 0.4),
         "pesos": [("Faldilla", 0.78), ("Cadera", 0.22)]},
        {"centro": (0.0, 0.01, 0.92), "rx": 0.202, "ry": 0.154, "pesos": [("Cadera", 0.55), ("Columna", 0.45)]},
        {"centro": (0.0, -0.01, 1.20), "rx": 0.206, "ry": 0.150, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, 0.00, 1.35), "rx": 0.154, "ry": 0.130, "pesos": [("Pecho", 0.75), ("Cuello", 0.25)]},
        {"centro": (0.0, 0.01, 1.44), "rx": 0.118, "ry": 0.112, "pesos": [("Pecho", 0.5), ("Cuello", 0.5)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=181,
       fuerza_pliegues=1.30, abertura_frente=0.14)

    c.anadir_solapas_abrigo(1.22, 1.43, 0.152, ancho=0.098, prof_v=0.22, mat_idx=MAT_PRENDA, mat_camisa=MAT_SECUNDARIA)

    # Bufanda en vuelta de cuello + cinta larga ondeando atrás (+X/+Y).
    c.anadir_loft([
        {"centro": (0.0, -0.01, 1.425), "rx": 0.118, "ry": 0.116, "pliegues": (5, 0.05, 0.3), "pesos": [("Pecho", 0.45), ("Cuello", 0.55)]},
        {"centro": (0.0, -0.01, 1.478), "rx": 0.114, "ry": 0.112, "pliegues": (5, 0.04, 0.8), "pesos": [("Cuello", 0.8), ("Pecho", 0.2)]},
    ], segmentos=14, mat_idx=MAT_SECUNDARIA, tipo="simple")
    c.anadir_tubo([
        (0.08, 0.06, 1.45), (0.19, 0.21, 1.36), (0.29, 0.37, 1.20), (0.36, 0.48, 0.99),
    ], [(0.056, 0.018), (0.062, 0.018), (0.066, 0.016), (0.052, 0.014)],
       [[("Pecho", 0.7), ("Columna", 0.3)]] * 4, segmentos=6, mat_idx=MAT_SECUNDARIA, referencia=Vector((0.0, 0.0, 1.0)))

    # Cuello esculpido + cabeza joven angulosa + pelo despeinado con mechón al viento.
    c.anadir_cuello_esculpido(1.42, 1.54, 0.050, 0.044, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.082)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.02, perfil="joven",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="despeinado", mat_idx=MAT_OSCURO, semilla=183)
    c.anadir_tubo(
        [
            centro_cab + Vector(( 0.02, -0.045, 0.118)),
            centro_cab + Vector((-0.055, -0.090, 0.100)),
            centro_cab + Vector((-0.110, -0.064, 0.064)),
        ],
        [(0.042, 0.020), (0.044, 0.022), (0.024, 0.014)],
        [[("Cabeza", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OSCURO,
    )

    # Brazos en manga larga y manos encuadrando.
    c.anadir_brazo_canonico(j, "D", 0.058, 0.046, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.30, curva_mano=0.68)
    c.anadir_brazo_canonico(j, "I", 0.058, 0.046, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.28, curva_mano=0.68)

    # Objeto.D: Marco visor rectangular hueco orientado a -18°.
    pd = j["dedos_d"]
    centro_v = pd + Vector((0.08, -0.08, 0.20))
    w_v, h_v = 0.24, 0.18
    ang_v = math.radians(-18.0)
    cv, sv = math.cos(ang_v), math.sin(ang_v)
    esquinas = [
        centro_v + Vector((-w_v * cv, -w_v * sv, -h_v)),
        centro_v + Vector(( w_v * cv,  w_v * sv, -h_v)),
        centro_v + Vector(( w_v * cv,  w_v * sv,  h_v)),
        centro_v + Vector((-w_v * cv, -w_v * sv,  h_v)),
    ]
    c.anadir_tubo([pd, centro_v + Vector((0.0, 0.0, -h_v))], [0.022, 0.022], [[("Objeto.D", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    for k in range(4):
        c.anadir_tubo([esquinas[k], esquinas[(k + 1) % 4]], [0.030, 0.030], [[("Objeto.D", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "QuienEncuadraPasaje.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
