"""
La fiesta que la cruza (FiestaCalle.fbx, idPersona: fiesta-calle).
Mundo 5 · Signo clave (Uso 2: la fiesta que cruza la casa de la postal).
Dibujos: Baile (cuerpo altísimo elástico) y Cuerpo y noche (trazo largo de brazo).
Estatura ~2,02 m: persona muy alta y zancuda, chaqueta bomber corta echada sobre un solo hombro
con manga vacía cayendo al costado, cabeza despejada con ApoyoMascara (SIN máscara modelada)
y cinta larga de tela lisa anudada a la mano derecha.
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
    "z_cadera": 1.04,
    "z_columna": 1.24,
    "z_pecho": 1.44,
    "z_hombro": 1.62,
    "z_cuello": 1.69,
    "z_cabeza": 1.785,
    "z_coronilla": 1.995,
    "ancho_cadera": 0.132,
    "z_rodilla": 0.55,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.242,
    "largo_brazo": 0.35,
    "largo_antebrazo": 0.33,
    "largo_mano": 0.17,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.028, 1.88))
    radios_cab = (0.094, 0.108, 0.116)
    arm, j = crear_armadura_m5("FiestaCalle", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("FiestaCalle_Malla")

    # Piernas muy largas en pantalón urbano holgado y botas altas de cordones.
    c.anadir_pierna_canonica(j, "D", 0.084, 0.070, 0.060, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.066, altura_bota=0.20)
    c.anadir_pierna_canonica(j, "I", 0.084, 0.070, 0.060, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.066, altura_bota=0.20)

    # Camiseta interior ajustada de hombros redondeados y cuello limpio.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 1.00), "rx": 0.186, "ry": 0.146, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.26), "rx": 0.196, "ry": 0.148, "pesos": [("Columna", 0.60), ("Pecho", 0.40)]},
        {"centro": (0.0, -0.01, 1.52), "rx": 0.218, "ry": 0.148, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.67), "rx": 0.116, "ry": 0.104, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=18, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False, tipo="simple")
    c.anadir_cuello_camisa(1.66, 0.116, 0.104, mat_idx=MAT_SECUNDARIA, abierto=True)

    # Chaqueta bomber asimétrica echada con orgullo sobre hombro izquierdo (+X) y espalda (sin morder la camiseta).
    c.anadir_loft([
        {"centro": (0.14, 0.16, 0.96), "rx": 0.235, "ry": 0.110, "rot": (0.18, -0.24, 0.0), "pliegues": (5, 0.07, 0.3),
         "pesos": [("Faldilla", 0.55), ("Columna", 0.45)]},
        {"centro": (0.12, 0.12, 1.28), "rx": 0.244, "ry": 0.132, "rot": (0.10, -0.16, 0.0), "pesos": [("Pecho", 0.65), ("Columna", 0.35)]},
        {"centro": (0.07, 0.03, 1.54), "rx": 0.228, "ry": 0.168, "rot": (0.0, -0.12, 0.0), "pesos": [("Pecho", 1.0)]},
    ], segmentos=18, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=502, fuerza_pliegues=1.22)
    # Manga vacía fluida de la chaqueta colgando larga por el costado izquierdo (+X) con puño doblado.
    c.anadir_tubo(
        [(0.24, 0.04, 1.52), (0.36, 0.08, 1.26), (0.42, 0.12, 1.00), (0.41, 0.14, 0.80)],
        [(0.072, 0.048), (0.066, 0.044), (0.058, 0.038), (0.040, 0.028)],
        [[("Pecho", 1.0)], [("Pecho", 0.5), ("Columna", 0.5)], [("Columna", 0.5), ("Faldilla", 0.5)], [("Faldilla", 1.0)]],
        segmentos=8, mat_idx=MAT_PRENDA, referencia=Vector((0.0, -1.0, 0.0)),
    )

    # Cuello proporcionado + cabeza esbelta despejada con pelo muy corto (libre delante para ApoyoMascara, SIN máscara!).
    anadir_cuello_estandar(c, 1.66, 1.795, 0.056, 0.050)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="largo", escala_rostro=1.0, perfil="esbelto")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=502)

    # Brazos larguísimos en manga corta con hombros suaves y manos orgánicas de baile.
    anadir_brazo_organico(c, j, "D", 0.064, 0.050, 0.036, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.45)
    anadir_brazo_organico(c, j, "I", 0.064, 0.050, 0.036, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.28)

    # Objeto.D: Nudo y cinta de tela en S naciendo de la palma derecha.
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    c.anadir_ovoide(o, (0.044, 0.038, 0.044), pesos=po, seg_u=8, seg_v=6, mat_idx=MAT_OBJETO)
    punta = o + Vector((-0.09, -0.01, 0.06))
    c.anadir_tubo(
        [o + Vector((0.05, 0.01, -0.04)), o, punta],
        [0.022, 0.026, 0.024], [po] * 3, segmentos=6, mat_idx=MAT_OBJETO,
    )
    pts_cinta = [
        o,
        punta,
        punta + Vector((-0.20, -0.02, -0.08)),
        punta + Vector((-0.34, 0.02, -0.28)),
        punta + Vector((-0.16, 0.04, -0.48)),
        punta + Vector((-0.34, 0.06, -0.68)),
    ]
    c.anadir_tubo(
        pts_cinta,
        [(0.028, 0.014), (0.044, 0.014), (0.074, 0.014), (0.088, 0.014), (0.076, 0.012), (0.034, 0.008)],
        [po] * len(pts_cinta), segmentos=6, mat_idx=MAT_OBJETO, referencia=Vector((0.0, -1.0, 0.0)),
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "FiestaCalle")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
