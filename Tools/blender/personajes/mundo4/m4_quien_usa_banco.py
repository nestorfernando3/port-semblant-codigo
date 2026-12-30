"""
Quien usa el banco (QuienUsaBanco.fbx, idPersona: quien-usa-banco).
Mundo 4 · Umbral (la placa pequeña y el banco El Mirador).
Dibujos: Is it gone (espalda suave inclinada) y Luna y paraguas (objeto vertical que define la silueta).
Estatura ~1,48 m: persona mayor menuda y ligeramente encorvada, rebeca de punto largo con solapas
y bolsillos de parche, cabello ondulado claro y bastón curvo de madera.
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
    "z_cadera": 0.68,
    "z_columna": 0.85,
    "z_pecho": 1.02,
    "z_hombro": 1.17,
    "z_cuello": 1.22,
    "z_cabeza": 1.30,
    "z_coronilla": 1.48,
    "ancho_cadera": 0.132,
    "z_rodilla": 0.38,
    "z_tobillo": 0.08,
    "ancho_hombro": 0.205,
    "largo_brazo": 0.25,
    "largo_antebrazo": 0.23,
    "largo_mano": 0.14,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.07, 1.37))
    radios_cab = (0.094, 0.104, 0.106)
    arm, j = crear_armadura_m4("QuienUsaBanco", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienUsaBanco_Malla")

    # Pantalón suelto cómodo y zapatos bajos de paseo.
    c.anadir_pierna_canonica(j, "D", 0.090, 0.076, 0.060, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.18, ancho_pie=0.062, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.090, 0.076, 0.060, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.18, ancho_pie=0.062, altura_bota=0.10)

    # Rebeca / chaqueta larga de punto holgada con espalda suavemente encorvada, pliegues y seguimiento de muslos.
    c.anadir_loft([
        {"centro": (0.0, 0.03, 0.46), "rx": 0.260, "ry": 0.218, "rot": (0.09, -0.09, 0.0), "pliegues": (6, 0.06, 0.4),
         "pesos": [("Faldilla", 0.72), ("Cadera", 0.28)]},
        {"centro": (0.0, 0.02, 0.72), "rx": 0.242, "ry": 0.206, "pesos": [("Cadera", 0.65), ("Columna", 0.35)]},
        {"centro": (0.0, 0.03, 0.98), "rx": 0.230, "ry": 0.205, "rot": (0.12, 0.0, 0.0), "pesos": [("Columna", 0.45), ("Pecho", 0.55)]},
        {"centro": (0.0, 0.01, 1.15), "rx": 0.198, "ry": 0.180, "rot": (0.16, 0.0, 0.0), "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.03, 1.24), "rx": 0.124, "ry": 0.116, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.006, semilla=408,
       fuerza_pliegues=1.26, abertura_frente=0.14)

    c.anadir_solapas_abrigo(1.04, 1.23, 0.180, ancho=0.092, prof_v=0.20, mat_idx=MAT_PRENDA, mat_camisa=MAT_SECUNDARIA)
    c.anadir_bolsillo_plano((-0.145, -0.182, 0.68), 0.105, 0.105, 0.020, rot=(0.04, 0.0, -0.45),
                            pesos=[("Cadera", 0.7), ("Faldilla", 0.3)], mat_idx=MAT_PRENDA, con_solapa=False)
    c.anadir_bolsillo_plano(( 0.145, -0.182, 0.68), 0.105, 0.105, 0.020, rot=(0.04, 0.0,  0.45),
                            pesos=[("Cadera", 0.7), ("Faldilla", 0.3)], mat_idx=MAT_PRENDA, con_solapa=False)

    # Cuello levemente adelantado + cabeza mayor + cabello ondulado despeinado claro.
    anadir_cuello_estandar(c, 1.21, 1.30, 0.050, 0.045, y_base=-0.03, y_top=-0.06)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=0.98, perfil="mayor")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="despeinado", mat_idx=MAT_SECUNDARIA, semilla=48)

    # Brazos con mangas de punto amplias, hombros caídos y manos orgánicas.
    anadir_brazo_organico(c, j, "D", 0.064, 0.052, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.28, curva_mano=0.72)
    anadir_brazo_organico(c, j, "I", 0.064, 0.052, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.30, curva_mano=0.30)

    # Objeto.D: Bastón grueso de madera con cayado en J.
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    pts_b = [
        o + Vector((0.088, 0.01, -0.055)),
        o + Vector((0.082, 0.01, 0.022)),
        o + Vector((0.036, 0.00, 0.052)),
        o + Vector((-0.006, 0.00, 0.022)),
        o + Vector((-0.016, -0.01, -0.06)),
        o + Vector((-0.026, -0.03, -0.28)),
        o + Vector((-0.034, -0.04, -0.50)),
    ]
    c.anadir_tubo(pts_b, [0.023, 0.026, 0.028, 0.028, 0.026, 0.024, 0.021], [po] * len(pts_b), segmentos=7, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "QuienUsaBanco")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
