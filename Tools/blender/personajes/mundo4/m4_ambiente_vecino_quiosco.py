"""
Vecino del quiosco (AmbienteVecinoQuiosco.fbx, idPersona: ambiente-vecino-quiosco).
Mundo 4 · Ambiente (junto al Quiosco de Música de la Plaza Alta).
Dibujos: Baile (vaivén musical) y Luna y paraguas (sombrero urbano definiendo la cabeza).
Estatura ~1,82 m: melómano mayor con americana abierta de solapas planas,
sombrero urbano de ala ondulada con cinta y estuche alargado de instrumento en la mano izquierda.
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
    "z_cadera": 0.88,
    "z_columna": 1.07,
    "z_pecho": 1.26,
    "z_hombro": 1.43,
    "z_cuello": 1.49,
    "z_cabeza": 1.59,
    "z_coronilla": 1.82,
    "ancho_cadera": 0.132,
    "z_rodilla": 0.46,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.258,
    "largo_brazo": 0.30,
    "largo_antebrazo": 0.27,
    "largo_mano": 0.16,
    "con_objeto_i": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.69))
    radios_cab = (0.096, 0.110, 0.116)
    arm, j = crear_armadura_m4("AmbienteVecinoQuiosco", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("AmbienteVecinoQuiosco_Malla")

    # Pantalón holgado recto y zapatos urbanos.
    c.anadir_pierna_canonica(j, "D", 0.096, 0.082, 0.066, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.066, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.096, 0.082, 0.066, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.066, altura_bota=0.11)

    # Chaqueta americana informal abierta con pliegues suaves y solapas planas.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.72), "rx": 0.246, "ry": 0.186, "rot": (0.05, 0.08, 0.0), "pliegues": (5, 0.05, 0.3),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.00), "rx": 0.226, "ry": 0.176, "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.248, "ry": 0.180, "pesos": [("Columna", 0.20), ("Pecho", 0.80)]},
        {"centro": (0.0, -0.01, 1.42), "rx": 0.220, "ry": 0.156, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.51), "rx": 0.130, "ry": 0.114, "pesos": [("Pecho", 0.60), ("Cuello", 0.40)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=417,
       fuerza_pliegues=1.18, abertura_frente=0.14)
    c.anadir_solapas_abrigo(1.26, 1.50, 0.176, ancho=0.110, prof_v=0.25, mat_idx=MAT_PRENDA, mat_camisa=MAT_SECUNDARIA)

    # Cuello + cabeza mayor + pelo asomando en la nuca + sombrero urbano de ala corta ondulada con cinta.
    anadir_cuello_estandar(c, 1.47, 1.59, 0.054, 0.049)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=1.04, perfil="mayor")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="ralo_mayor", mat_idx=MAT_SECUNDARIA, semilla=417)
    rot_s = (0.12, -0.12, 0.0)
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.01, -0.01, 0.056)), "rx": 0.180, "ry": 0.208, "rot": (0.14, -0.14, 0.0), "pliegues": (2, 0.06, 0.3), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.01, -0.01, 0.074)), "rx": 0.118, "ry": 0.132, "rot": rot_s, "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.02, 0.00, 0.155)), "rx": 0.098, "ry": 0.118, "rot": rot_s, "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.02, 0.00, 0.176)), "rx": 0.070, "ry": 0.098, "rot": rot_s, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=16, mat_idx=MAT_OSCURO, tipo="simple")
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.01, -0.01, 0.074)), "rx": 0.122, "ry": 0.136, "rot": rot_s, "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.014, -0.006, 0.102)), "rx": 0.116, "ry": 0.130, "rot": rot_s, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OBJETO, tipo="simple")

    # Brazos con mangas sobrias suaves y manos orgánicas.
    anadir_brazo_organico(c, j, "D", 0.068, 0.054, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.28)
    anadir_brazo_organico(c, j, "I", 0.068, 0.054, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.28, curva_mano=0.76)

    # Objeto.I: Estuche curvo de instrumento despegado de la pierna.
    po = [("Objeto.I", 1.0)]
    o = j["dedos_i"]
    c_est = o + Vector((0.10, -0.02, -0.18))
    c.anadir_tubo([c_est + Vector((-0.02, -0.07, 0.08)), o, c_est + Vector((-0.02, 0.07, 0.08))], [0.014, 0.016, 0.014], [po] * 3, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_tubo(
        [c_est + Vector((0.0, -0.32, 0.0)), c_est + Vector((0.0, -0.06, 0.0)), c_est + Vector((0.0, 0.26, 0.0))],
        [(0.095, 0.098), (0.072, 0.078), (0.048, 0.056)],
        [po] * 3, segmentos=10, mat_idx=MAT_OBJETO, referencia=Vector((1.0, 0.0, 0.0)),
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "AmbienteVecinoQuiosco")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
