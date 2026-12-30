"""
Trabajador de la grúa B (TrabajadorGruaB.fbx, idPersona: trabajador-grua-b).
Mundo 4 · Desarrollo (respaldo del nombre propio La Garúa).
Dibujos: Baile (inclinación elástica, piernas abiertas) y Cuerpo y noche (tensión de carga).
Estatura ~1,54 m: joven enganchador ágil y compacto, sudadera de trabajo con capucha plegada
en la nuca, pantalón cargo con bolsillo plano y aro grande de cable de acero con gancho.
"""

import os
import sys
import math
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
    "z_cadera": 0.72,
    "z_columna": 0.90,
    "z_pecho": 1.07,
    "z_hombro": 1.21,
    "z_cuello": 1.26,
    "z_cabeza": 1.34,
    "z_coronilla": 1.54,
    "ancho_cadera": 0.145,
    "z_rodilla": 0.40,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.228,
    "largo_brazo": 0.26,
    "largo_antebrazo": 0.24,
    "largo_mano": 0.15,
    "con_objeto_d": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.43))
    radios_cab = (0.096, 0.106, 0.110)
    arm, j = crear_armadura_m4("TrabajadorGruaB", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("TrabajadorGruaB_Malla")

    # Pantalón cargo con bolsillo lateral plano con solapa en el muslo izquierdo (+X).
    c.anadir_pierna_canonica(j, "D", 0.102, 0.090, 0.066, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.066, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.102, 0.090, 0.066, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.066, altura_bota=0.14)
    c.anadir_bolsillo_plano((0.240, -0.005, 0.56), 0.130, 0.140, 0.036, rot=(0.0, 0.0, math.pi * 0.5),
                            pesos=[("Muslo.I", 1.0)], mat_idx=MAT_SECUNDARIA, con_solapa=True)

    # Sudadera corta de trabajo holgada con bolsillo canguro plano y capucha plegada en la nuca.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.68), "rx": 0.232, "ry": 0.182, "rot": (0.05, -0.08, 0.0), "pliegues": (6, 0.055, 0.3),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.92), "rx": 0.238, "ry": 0.188, "pesos": [("Columna", 0.70), ("Pecho", 0.30)]},
        {"centro": (0.0, -0.01, 1.15), "rx": 0.232, "ry": 0.176, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.01, 1.27), "rx": 0.146, "ry": 0.126, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=407, fuerza_pliegues=1.18)
    c.anadir_bolsillo_plano((0.0, -0.194, 0.82), 0.210, 0.115, 0.022,
                            pesos=[("Cadera", 0.5), ("Columna", 0.5)], mat_idx=MAT_PRENDA, con_solapa=False)
    # Capucha caída con pliegues detrás del cuello (sustituye ovoide liso).
    c.anadir_loft([
        {"centro": (0.0, 0.11, 1.27), "rx": 0.155, "ry": 0.085, "rot": (0.28, 0.0, 0.0), "pesos": [("Pecho", 0.65), ("Cuello", 0.35)]},
        {"centro": (0.0, 0.19, 1.22), "rx": 0.182, "ry": 0.068, "rot": (0.45, 0.0, 0.0), "pliegues": (4, 0.06, 0.5), "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, 0.23, 1.14), "rx": 0.110, "ry": 0.044, "rot": (0.55, 0.0, 0.0), "pesos": [("Pecho", 1.0)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, tipo="simple")

    # Cuello + cabeza joven + cabello corto con cresta breve centrada.
    anadir_cuello_estandar(c, 1.24, 1.34, 0.054, 0.048)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=0.98, perfil="joven")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="despeinado", mat_idx=MAT_OSCURO, semilla=407)
    c.anadir_tubo(
        [centro_cab + Vector((0.0, -0.065, 0.112)), centro_cab + Vector((0.0, 0.00, 0.144)), centro_cab + Vector((0.0, 0.085, 0.112))],
        [(0.022, 0.024), (0.032, 0.038), (0.024, 0.028)], [[("Cabeza", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OSCURO,
    )

    # Brazos ágiles con hombros suaves y manos orgánicas de maniobra.
    anadir_brazo_organico(c, j, "D", 0.066, 0.052, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.76)
    anadir_brazo_organico(c, j, "I", 0.066, 0.052, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.36, curva_mano=0.22)

    # Objeto.D: Rollo anular de cable de acero con gancho forjado.
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    centro_aro = o + Vector((-0.01, -0.01, -0.145))
    pts_aro = []
    n_seg = 16
    for i in range(n_seg + 1):
        ang = (2.0 * math.pi * i) / n_seg
        lx = math.cos(ang) * 0.145
        lz = math.sin(ang) * 0.155
        pts_aro.append(centro_aro + Vector((lx * 0.86, lx * 0.50, lz)))
    c.anadir_tubo(pts_aro, [0.024] * len(pts_aro), [po] * len(pts_aro), segmentos=6, mat_idx=MAT_OBJETO, cerrar_inicio=False, cerrar_fin=False)
    p_g = centro_aro + Vector((0.0, 0.0, -0.155))
    c.anadir_tubo(
        [p_g, p_g + Vector((0.0, 0.0, -0.065)), p_g + Vector((-0.055, -0.035, -0.105)), p_g + Vector((-0.090, -0.045, -0.045))],
        [0.020, 0.022, 0.020, 0.013], [po] * 4, segmentos=5, mat_idx=MAT_OSCURO,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "TrabajadorGruaB")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
