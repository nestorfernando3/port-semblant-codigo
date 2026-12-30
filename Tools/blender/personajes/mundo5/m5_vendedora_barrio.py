"""
Vendedora de postales (VendedoraBarrio.fbx, idPersona: vendedora-barrio).
Mundo 5 · Relectura opcional (la postal del Pasaje releída en su taller nocturno).
Dibujos: Muerte y mano (manos decididas) y Paisaje cuerpo (porte erguido y firme).
Estatura ~1,70 m: camisa actual de taller con cuello abierto, chaleco corto estructurado de trabajo
con bolsillo plano, pantalón amplio de lona, cabello natural recogido en corona trenzada alta
y bastidor hueco de madera en la mano derecha.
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
    "z_cadera": 0.84,
    "z_columna": 1.02,
    "z_pecho": 1.21,
    "z_hombro": 1.37,
    "z_cuello": 1.44,
    "z_cabeza": 1.52,
    "z_coronilla": 1.70,
    "ancho_cadera": 0.140,
    "z_rodilla": 0.44,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.238,
    "largo_brazo": 0.28,
    "largo_antebrazo": 0.26,
    "largo_mano": 0.16,
    "con_objeto_d": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.61))
    radios_cab = (0.095, 0.108, 0.114)
    arm, j = crear_armadura_m5("VendedoraBarrio", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("VendedoraBarrio_Malla")

    # Pantalón recto ancho de taller de lona y botas bajas urbanas firmes.
    c.anadir_pierna_canonica(j, "D", 0.100, 0.090, 0.072, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.066, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.100, 0.090, 0.072, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.066, altura_bota=0.14)

    # Chaleco estructurado corto de taller con hombros redondeados, pliegues y bolsillo de herramientas.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.78), "rx": 0.248, "ry": 0.184, "rot": (0.04, 0.07, 0.0), "pliegues": (5, 0.045, 0.3),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.02), "rx": 0.220, "ry": 0.172, "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.01, 1.26), "rx": 0.236, "ry": 0.168, "pesos": [("Columna", 0.20), ("Pecho", 0.80)]},
        {"centro": (0.0, -0.01, 1.37), "rx": 0.214, "ry": 0.150, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.45), "rx": 0.128, "ry": 0.112, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=509, fuerza_pliegues=1.15)

    c.anadir_cuello_camisa(1.44, 0.130, 0.112, mat_idx=MAT_SECUNDARIA, abierto=True)
    c.anadir_bolsillo_plano((0.125, -0.172, 0.92), 0.105, 0.112, 0.022, rot=(0.0, 0.0, 0.40),
                            pesos=[("Cadera", 0.5), ("Columna", 0.5)], mat_idx=MAT_SECUNDARIA, con_solapa=True)

    # Cuello erguido + cabeza firme angulosa + recogido natural en corona trenzada alta.
    anadir_cuello_estandar(c, 1.42, 1.53, 0.052, 0.047)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.04, perfil="anguloso")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=509)
    # Corona trenzada alta redondeada atrás-arriba con textura orgánica.
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.0, 0.052, 0.048)), "rx": 0.072, "ry": 0.074, "rot": (-0.38, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.088, 0.098)), "rx": 0.096, "ry": 0.098, "rot": (-0.38, 0.0, 0.0), "pliegues": (7, 0.06, 0.4), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.118, 0.145)), "rx": 0.058, "ry": 0.060, "rot": (-0.38, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OSCURO, tipo="simple")

    # Brazos con mangas de camisa dobladas suaves y manos firmes orgánicas.
    anadir_brazo_organico(c, j, "D", 0.068, 0.052, 0.038, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.68, puño_ancho=1.18)
    anadir_brazo_organico(c, j, "I", 0.068, 0.052, 0.038, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.30, puño_ancho=1.18)

    # Objeto.D: Gran bastidor hueco de madera en plano frontal XZ.
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    p00 = o + Vector((0.01, 0.0, -0.01))
    p10 = p00 + Vector((-0.38, 0.0, 0.0))
    p11 = p10 + Vector((0.0, 0.0, 0.32))
    p01 = p00 + Vector((0.0, 0.0, 0.32))
    for a, b in ((p00, p10), (p10, p11), (p11, p01), (p01, p00)):
        c.anadir_tubo([a, b], [(0.024, 0.016), (0.024, 0.016)], [po] * 2, segmentos=5, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "VendedoraBarrio")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
