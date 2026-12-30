"""
Cargador junto al voladizo (AmbMuelleEste.fbx) — Mundo 2 (idPersona: amb-muelle-este).
Referencia principal: «Baile» (ig-baile.png, tensión diagonal viva con contrapeso corporal).
Hombros redondeados suaves, coleta alta fluida atrás y gran polea de carga con gancho forjado.
Estatura ~1,74 m.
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
    "z_cadera": 0.80,
    "z_columna": 0.99,
    "z_pecho": 1.19,
    "z_hombro": 1.33,
    "z_cuello": 1.42,
    "z_cabeza": 1.52,
    "z_coronilla": 1.75,
    "ancho_cadera": 0.138,
    "z_rodilla": 0.43,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.228,
    "largo_brazo": 0.29,
    "largo_antebrazo": 0.27,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_pelo": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.64))
    radios_cab = (0.114, 0.124, 0.132)
    arm, j = crear_armadura_mundo2("AmbMuelleEste", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("AmbMuelleEste_Malla")

    # Pantalón ancho de faena y botas de muelle.
    c.anadir_pierna_canonica(j, "D", 0.098, 0.086, 0.066, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.068, altura_bota=0.15)
    c.anadir_pierna_canonica(j, "I", 0.098, 0.086, 0.066, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.068, altura_bota=0.15)

    # Camisola de trabajo con pliegues vivos y hombros suavemente redondeados.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.74), "rx": 0.214, "ry": 0.172, "pliegues": (5, 0.055, 0.3), "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 0.99), "rx": 0.222, "ry": 0.174, "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.01, 1.20), "rx": 0.234, "ry": 0.178, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.33), "rx": 0.174, "ry": 0.136, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.42), "rx": 0.096, "ry": 0.088, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=91, fuerza_pliegues=1.18)

    # Cuello de camisa abierto + bandolera diagonal claramente orgullosa (cero hundimiento).
    c.anadir_cuello_camisa(1.41, 0.102, 0.092, mat_idx=MAT_PRENDA, abierto=True)
    c.anadir_tubo(
        [
            (-0.222, -0.196, 0.81), (-0.09, -0.220, 0.96), (0.04, -0.218, 1.14), (0.148, -0.172, 1.34),
            ( 0.140,  0.156, 1.32), ( 0.00,  0.212, 1.05), (-0.210,  0.196, 0.81), (-0.222, -0.196, 0.81),
        ],
        [(0.022, 0.010)] * 8,
        [[("Cadera", 1.0)], [("Columna", 0.6), ("Cadera", 0.4)], [("Pecho", 0.5), ("Columna", 0.5)], [("Pecho", 1.0)],
         [("Pecho", 1.0)], [("Columna", 1.0)], [("Cadera", 1.0)], [("Cadera", 1.0)]],
        segmentos=6, mat_idx=MAT_OSCURO, referencia=Vector((0.0, -1.0, 0.0)),
    )

    # Cuello esculpido + cabeza joven + cabello recogido con coleta alta viva (Pelo).
    c.anadir_cuello_esculpido(1.38, 1.52, 0.058, 0.052, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.092)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.04, perfil="joven",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=93)
    # Goma + coleta alta ondulante.
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.125, 0.04)), (0.036, 0.034, 0.034), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=5, mat_idx=MAT_SECUNDARIA)
    c.anadir_tubo(
        [(0.0, 0.10, 1.68), (0.02, 0.21, 1.66), (0.05, 0.29, 1.54), (0.06, 0.31, 1.40)],
        [0.036, 0.054, 0.042, 0.016],
        [[("Cabeza", 0.5), ("Pelo", 0.5)], [("Pelo", 1.0)], [("Pelo", 1.0)], [("Pelo", 1.0)]],
        segmentos=8, mat_idx=MAT_OSCURO,
    )

    # Brazos en manga corta y manos recias.
    c.anadir_brazo_canonico(j, "D", 0.070, 0.055, 0.039, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.34, curva_mano=0.68)
    c.anadir_brazo_canonico(j, "I", 0.070, 0.055, 0.039, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.32, curva_mano=0.55)

    # Objeto.D: Gran polea de carga ovalada con argolla superior y gancho forjado abajo.
    pd = j["dedos_d"]
    p_anilla = pd + Vector((-0.02, -0.04, -0.10))
    c.anadir_tubo([pd, p_anilla], [0.020, 0.022], [[("Objeto.D", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OSCURO)
    c.anadir_ovoide(p_anilla + Vector((0.0, 0.0, -0.17)), (0.145, 0.100, 0.175), rot=(0.0, 0.0, 0.55), pesos=[("Objeto.D", 1.0)], seg_u=12, seg_v=8, mat_idx=MAT_OBJETO)
    p_gan = p_anilla + Vector((0.0, 0.0, -0.34))
    c.anadir_tubo([
        p_gan, p_gan + Vector((0.0, 0.0, -0.10)), p_gan + Vector((-0.10, -0.07, -0.19)),
        p_gan + Vector((-0.15, -0.09, -0.10)), p_gan + Vector((-0.11, -0.07, -0.03)),
    ], [0.024, 0.024, 0.026, 0.022, 0.014], [[("Objeto.D", 1.0)]] * 5, segmentos=6, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "AmbMuelleEste.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
