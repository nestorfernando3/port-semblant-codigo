"""
Quien fotografía (QuienFotografia.fbx) — Mundo 3: El Pasaje (idPersona: quien-fotografia).
Referencia principal: «Luna y paraguas» (ig-luna-y-paraguas.png) y «Muerte y mano» (ig-muerte-y-mano.png):
chaleco de bolsillos, paño negro de enfoque con pliegues echado atrás sobre el hombro izquierdo,
gran lupa de enfoque hueca y pera disparadora con cable. Estatura ~1,72 m.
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
    "z_cadera": 0.78,
    "z_columna": 0.97,
    "z_pecho": 1.17,
    "z_hombro": 1.32,
    "z_cuello": 1.40,
    "z_cabeza": 1.49,
    "z_coronilla": 1.71,
    "ancho_cadera": 0.132,
    "z_rodilla": 0.42,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.204,
    "largo_brazo": 0.29,
    "largo_antebrazo": 0.27,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.036, 1.595))
    radios_cab = (0.112, 0.124, 0.130)
    arm, j = crear_armadura_mundo3("QuienFotografia", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienFotografia_Malla")

    # Pantalón recto y botines de estudio.
    c.anadir_pierna_canonica(j, "D", 0.088, 0.074, 0.056, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.064, altura_bota=0.12)
    c.anadir_pierna_canonica(j, "I", 0.088, 0.074, 0.056, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.064, altura_bota=0.12)

    # Chaleco de fotógrafo sobre camisa de manga larga con pliegues limpios y bolsillos planos.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.72), "rx": 0.214, "ry": 0.164, "pliegues": (5, 0.05, 0.3), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.98), "rx": 0.198, "ry": 0.152, "pesos": [("Columna", 0.7), ("Pecho", 0.3)]},
        {"centro": (0.0, -0.01, 1.22), "rx": 0.212, "ry": 0.158, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.34), "rx": 0.150, "ry": 0.122, "pesos": [("Pecho", 0.75), ("Cuello", 0.25)]},
        {"centro": (0.0, -0.01, 1.41), "rx": 0.090, "ry": 0.084, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=131, fuerza_pliegues=1.14)

    c.anadir_cuello_camisa(1.41, 0.096, 0.088, mat_idx=MAT_SECUNDARIA, abierto=True)
    c.anadir_bolsillo_plano((-0.125, -0.152, 0.88), 0.100, 0.110, 0.022, rot=(0.0, 0.0, -0.38),
                            pesos=[("Cadera", 0.6), ("Columna", 0.4)], mat_idx=MAT_SECUNDARIA, con_solapa=True)
    c.anadir_bolsillo_plano(( 0.125, -0.152, 0.88), 0.100, 0.110, 0.022, rot=(0.0, 0.0,  0.38),
                            pesos=[("Cadera", 0.6), ("Columna", 0.4)], mat_idx=MAT_SECUNDARIA, con_solapa=True)
    c.anadir_bolsillo_plano((-0.100, -0.154, 1.15), 0.082, 0.086, 0.018, rot=(0.0, 0.0, -0.30),
                            pesos=[("Pecho", 0.8), ("Columna", 0.2)], mat_idx=MAT_SECUNDARIA, con_solapa=True)

    # Paño negro de enfoque echado sobre el hombro izquierdo (+X) volando con pliegues hondos atrás (+Y).
    c.anadir_loft([
        {"centro": (0.18, 0.42, 0.84), "rx": 0.20, "ry": 0.068, "rot": (0.58, -0.18, 0.10), "pliegues": (5, 0.14, 0.5), "pesos": [("Pecho", 0.6), ("Columna", 0.4)]},
        {"centro": (0.16, 0.27, 1.10), "rx": 0.18, "ry": 0.082, "rot": (0.40, -0.14, 0.08), "pliegues": (4, 0.10, 0.9), "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.13, 0.10, 1.34), "rx": 0.14, "ry": 0.120, "rot": (0.12, -0.10, 0.0), "pesos": [("Pecho", 0.9), ("Hombro.I", 0.1)]},
    ], segmentos=14, mat_idx=MAT_OSCURO, cerrar_abajo=False, tipo="simple")

    # Cuello despejado + cabeza + cabello corto ladeado + rostro pintado.
    c.anadir_cuello_esculpido(1.37, 1.50, 0.058, 0.052, y_base=-0.010, y_top=-0.030, ancho_clavicula=0.090)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=1.03, perfil="medio",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="ladeado", sesgo_x=0.015, mat_idx=MAT_OSCURO, semilla=133)

    # Brazos en manga larga y manos precisas de enfoque.
    c.anadir_brazo_canonico(j, "D", 0.060, 0.048, 0.035, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.68)
    c.anadir_brazo_canonico(j, "I", 0.060, 0.048, 0.035, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.62)

    # Objeto.D: Pera disparadora grande + cable colgando.
    pd = j["dedos_d"]
    c.anadir_ovoide(pd + Vector((-0.07, -0.06, 0.04)), (0.072, 0.072, 0.096), pesos=[("Objeto.D", 1.0)], seg_u=8, seg_v=6, mat_idx=MAT_OBJETO)
    c.anadir_tubo([
        pd + Vector((-0.07, -0.06, -0.04)),
        pd + Vector((-0.18, -0.10, -0.28)),
        pd + Vector((-0.04, -0.08, -0.46)),
        pd + Vector((0.08, -0.05, -0.28)),
    ], [0.022, 0.020, 0.020, 0.017], [[("Objeto.D", 1.0)]] * 4, segmentos=5, mat_idx=MAT_OSCURO)

    # Objeto.I: Gran lupa de enfoque hueca orientada a -20°.
    pi = j["dedos_i"]
    centro_l = pi + Vector((0.12, -0.10, 0.16))
    c.anadir_tubo([pi, centro_l + Vector((-0.06, 0.04, -0.11))], [0.022, 0.022], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    pts_l = []
    ang_l = math.radians(-20.0)
    cl, sl = math.cos(ang_l), math.sin(ang_l)
    for k in range(17):
        ang = (2.0 * math.pi * k) / 16
        ca, sa = math.cos(ang), math.sin(ang)
        pts_l.append(centro_l + Vector((ca * 0.145 * cl, ca * 0.145 * sl, sa * 0.145)))
    c.anadir_tubo(
        pts_l, [0.032] * len(pts_l), [[("Objeto.I", 1.0)]] * len(pts_l),
        segmentos=6, mat_idx=MAT_OBJETO, cerrar_inicio=False, cerrar_fin=False,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "QuienFotografia.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
