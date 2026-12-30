"""
Quien limpia el cristal (QuienLimpiaCristal.fbx) — Mundo 3: El Pasaje (idPersona: quien-limpia-cristal).
Referencia principal: «Baile» (ig-baile.png) y «Paisaje y cuerpo» (ig-paisaje-cuerpo.png):
silueta esbelta de zancada abierta, coleta larga fluida en mechones hacia el costado (+X),
rasqueta limpiacristales en T y pulverizador en la mano izquierda. Estatura ~1,84 m.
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
    "z_cadera": 0.90,
    "z_columna": 1.10,
    "z_pecho": 1.30,
    "z_hombro": 1.44,
    "z_cuello": 1.53,
    "z_cabeza": 1.63,
    "z_coronilla": 1.85,
    "ancho_cadera": 0.122,
    "z_rodilla": 0.47,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.190,
    "largo_brazo": 0.32,
    "largo_antebrazo": 0.30,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_objeto_i": True,
    "con_pelo": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.74))
    radios_cab = (0.108, 0.120, 0.128)
    arm, j = crear_armadura_mundo3("QuienLimpiaCristal", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienLimpiaCristal_Malla")

    # Pantalón ligero de faena y calzado flexible.
    c.anadir_pierna_canonica(j, "D", 0.084, 0.068, 0.054, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.084, 0.068, 0.054, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.10)

    # Blusa entallada con pliegues en cintura, cuello doblado y cinturón.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.85), "rx": 0.214, "ry": 0.164, "pliegues": (5, 0.05, 0.4), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.08), "rx": 0.148, "ry": 0.122, "pesos": [("Columna", 0.8), ("Cadera", 0.2)]},
        {"centro": (0.0, -0.01, 1.30), "rx": 0.188, "ry": 0.140, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.43), "rx": 0.140, "ry": 0.110, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.52), "rx": 0.084, "ry": 0.078, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=141, fuerza_pliegues=1.18)

    c.anadir_cuello_camisa(1.51, 0.090, 0.082, mat_idx=MAT_PRENDA, abierto=True)
    c.anadir_cinturon_esculpido(1.02, 0.156, 0.128, alto=0.036,
                                pesos=[("Columna", 0.7), ("Cadera", 0.3)], mat_idx=MAT_OSCURO, mat_hebilla=None)

    # Cuello fino esculpido + cabeza joven + coleta larga fluida en dos mechones sobre Pelo (cero tubo rígido).
    c.anadir_cuello_esculpido(1.48, 1.63, 0.050, 0.044, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.082)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.00, perfil="joven",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=143)
    # Goma lateral + dos mechones fluidos cayendo hacia el costado izquierdo (+X) con gravedad natural.
    c.anadir_ovoide((0.085, 0.068, 1.790), (0.032, 0.034, 0.034), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=5, mat_idx=MAT_SECUNDARIA)
    c.anadir_tubo(
        [(0.08, 0.07, 1.79), (0.20, 0.11, 1.78), (0.31, 0.12, 1.62), (0.34, 0.09, 1.38), (0.30, 0.06, 1.18)],
        [(0.032, 0.024), (0.054, 0.034), (0.050, 0.030), (0.034, 0.020), (0.012, 0.008)],
        [[("Cabeza", 0.4), ("Pelo", 0.6)], [("Pelo", 1.0)], [("Pelo", 1.0)], [("Pelo", 1.0)], [("Pelo", 1.0)]],
        segmentos=8, mat_idx=MAT_OSCURO,
    )
    c.anadir_tubo(
        [(0.09, 0.08, 1.78), (0.23, 0.14, 1.72), (0.36, 0.13, 1.54), (0.38, 0.09, 1.32)],
        [(0.024, 0.018), (0.036, 0.022), (0.032, 0.018), (0.012, 0.008)],
        [[("Cabeza", 0.3), ("Pelo", 0.7)], [("Pelo", 1.0)], [("Pelo", 1.0)], [("Pelo", 1.0)]],
        segmentos=7, mat_idx=MAT_OSCURO,
    )

    # Brazos ágiles en manga corta y manos firmes.
    c.anadir_brazo_canonico(j, "D", 0.056, 0.044, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.28, curva_mano=0.72)
    c.anadir_brazo_canonico(j, "I", 0.056, 0.044, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.28, curva_mano=0.65)

    # Objeto.D: Rasqueta limpiacristales en T con cabezal rotado 45°.
    pd = j["dedos_d"]
    eje = (j["dir_d"] * 0.90 + Vector((0.0, -0.38, 0.12))).normalized()
    p0 = pd - eje * 0.14
    p1 = pd + eje * 0.36
    c.anadir_tubo([p0, p1], [0.022, 0.020], [[("Objeto.D", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OSCURO)
    perp_a = eje.cross(Vector((0.0, -1.0, 0.0))).normalized()
    perp_b = eje.cross(perp_a).normalized()
    barra = (perp_a * 0.72 + perp_b * 0.70).normalized()
    c.anadir_tubo(
        [p1 - barra * 0.30, p1 + barra * 0.30], [0.034, 0.034],
        [[("Objeto.D", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OBJETO, aplastamiento=0.45,
    )

    # Objeto.I: Frasco pulverizador con gatillo y boquilla sobresaliendo limpio.
    pi = j["dedos_i"] + Vector((0.04, -0.02, -0.04))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.14)), "rx": 0.070, "ry": 0.070, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.04)), "rx": 0.056, "ry": 0.056, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.12)), "rx": 0.026, "ry": 0.026, "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=8, mat_idx=MAT_OBJETO, tipo="simple")
    c.anadir_tubo([pi + Vector((0.0, 0.0, 0.13)), pi + Vector((0.12, -0.06, 0.14))], [0.022, 0.016], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "QuienLimpiaCristal.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
