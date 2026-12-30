"""
Habitante B junto al cartel estatua (AmbienteMandaB.fbx, idPersona: ambiente-manda-b).
Mundo 4 · Ambiente (junto al cartel de la estatua y el mural «la que manda»).
Dibujos: Staring at the woods (figura altísima espigada que se inclina) y Baile (brazo a la nuca).
Estatura ~1,98 m: hombre extremadamente alto y larguirucho de piernas infinitas, cazadora corta
con cuello y hombros suaves, copete ondulado y bufanda larguísima cayendo casi a la rodilla.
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
    "z_cadera": 1.06,
    "z_columna": 1.24,
    "z_pecho": 1.42,
    "z_hombro": 1.58,
    "z_cuello": 1.65,
    "z_cabeza": 1.730,
    "z_coronilla": 1.920,
    "ancho_cadera": 0.115,
    "z_rodilla": 0.56,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.210,
    "largo_brazo": 0.36,
    "largo_antebrazo": 0.34,
    "largo_mano": 0.17,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.028, 1.815))
    radios_cab = (0.090, 0.104, 0.114)
    arm, j = crear_armadura_m4("AmbienteMandaB", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("AmbienteMandaB_Malla")

    # Piernas larguísimas y muy finas.
    c.anadir_pierna_canonica(j, "D", 0.070, 0.056, 0.046, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.058, altura_bota=0.13)
    c.anadir_pierna_canonica(j, "I", 0.070, 0.056, 0.046, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.058, altura_bota=0.13)

    # Cazadora corta cortada muy arriba en la cintura alta con hombros suaves y cuello doblado.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 1.06), "rx": 0.178, "ry": 0.138, "pliegues": (5, 0.045, 0.3), "pesos": [("Cadera", 0.80), ("Columna", 0.20)]},
        {"centro": (0.0, 0.00, 1.28), "rx": 0.196, "ry": 0.146, "pesos": [("Columna", 0.55), ("Pecho", 0.45)]},
        {"centro": (0.0, -0.01, 1.50), "rx": 0.206, "ry": 0.142, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.58), "rx": 0.160, "ry": 0.124, "pesos": [("Pecho", 0.75), ("Cuello", 0.25)]},
        {"centro": (0.0, -0.01, 1.65), "rx": 0.104, "ry": 0.098, "pesos": [("Pecho", 0.45), ("Cuello", 0.55)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=415, fuerza_pliegues=1.15)
    c.anadir_cuello_camisa(1.64, 0.108, 0.098, mat_idx=MAT_PRENDA, abierto=True)

    # Bufanda larguísima en cinta plana ondeando libre al costado izquierdo.
    c.anadir_tubo(
        [
            (-0.09, -0.155, 1.60), (0.0, 0.112, 1.64), (0.10, -0.160, 1.58),
            ( 0.17, -0.185, 1.30), (0.25, -0.165, 0.98), (0.31, -0.120, 0.66),
        ],
        [(0.038, 0.014), (0.044, 0.016), (0.044, 0.015), (0.050, 0.015), (0.056, 0.014), (0.048, 0.012)],
        [
            [("Pecho", 0.7), ("Cuello", 0.3)], [("Pecho", 0.7), ("Cuello", 0.3)], [("Pecho", 0.9), ("Cuello", 0.1)],
            [("Columna", 0.6), ("Pecho", 0.4)], [("Cadera", 0.5), ("Faldilla", 0.5)], [("Faldilla", 1.0)],
        ],
        segmentos=6, mat_idx=MAT_OBJETO, referencia=Vector((0.0, -1.0, 0.0)),
    )

    # Cuello proporcionado + cabeza esbelta con cabello corto y copete ondulado hacia delante.
    anadir_cuello_estandar(c, 1.62, 1.745, 0.056, 0.050)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="largo", escala_rostro=1.0, perfil="esbelto")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="ladeado", sesgo_x=0.010, mat_idx=MAT_OSCURO, semilla=415)
    c.anadir_tubo(
        [
            centro_cab + Vector((0.0,  0.04, 0.108)),
            centro_cab + Vector((0.0, -0.02, 0.142)),
            centro_cab + Vector((0.0, -0.09, 0.148)),
            centro_cab + Vector((0.0, -0.14, 0.118)),
        ],
        [(0.058, 0.028), (0.068, 0.036), (0.060, 0.032), (0.026, 0.016)],
        [[("Cabeza", 1.0)]] * 4, segmentos=7, mat_idx=MAT_OSCURO, referencia=Vector((0.0, 0.0, 1.0)),
    )

    # Brazos larguísimos finos con hombros suaves y manos grandes orgánicas.
    anadir_brazo_organico(c, j, "D", 0.052, 0.042, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.38, curva_mano=0.32)
    anadir_brazo_organico(c, j, "I", 0.052, 0.042, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.36, curva_mano=0.35)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "AmbienteMandaB")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
