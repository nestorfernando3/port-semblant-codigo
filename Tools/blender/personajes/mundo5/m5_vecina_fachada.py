"""
Vecina de la fachada (VecinaFachada.fbx, idPersona: vecina-fachada).
Mundo 5 · Umbral (fachada copiada de una postal).
Dibujos: Staring at the woods (perfil y espalda definidos por melena y abrigo) y Paisaje cuerpo.
Estatura ~1,84 m: mujer alta y esbelta de abrigo amplio acampanado con chal drapeado sobre los hombros,
melena ondulada abierta al rostro y barrida al hombro derecho, y atillo anudado de tela con dos puntas.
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
    "z_cadera": 0.90,
    "z_columna": 1.09,
    "z_pecho": 1.29,
    "z_hombro": 1.47,
    "z_cuello": 1.54,
    "z_cabeza": 1.63,
    "z_coronilla": 1.84,
    "ancho_cadera": 0.128,
    "z_rodilla": 0.48,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.228,
    "largo_brazo": 0.31,
    "largo_antebrazo": 0.28,
    "largo_mano": 0.15,
    "con_objeto_i": True,
    "con_pelo": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.73))
    radios_cab = (0.094, 0.106, 0.116)
    arm, j = crear_armadura_m5("VecinaFachada", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("VecinaFachada_Malla")

    # Piernas largas y estrechas con botines urbanos.
    c.anadir_pierna_canonica(j, "D", 0.076, 0.064, 0.050, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.058, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.076, 0.064, 0.050, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.058, altura_bota=0.14)

    # Abrigo acampanado amplio con vuelo sesgado, pliegues hondos y seguimiento de muslos.
    c.anadir_loft([
        {"centro": (0.02, 0.02, 0.44), "rx": 0.350, "ry": 0.260, "rot": (0.06, 0.12, 0.0), "pliegues": (7, 0.065, 0.5),
         "pesos": [("Faldilla", 0.78), ("Cadera", 0.22)]},
        {"centro": (0.01, 0.01, 0.78), "rx": 0.268, "ry": 0.204, "pesos": [("Faldilla", 0.35), ("Cadera", 0.65)]},
        {"centro": (0.0, 0.00, 1.12), "rx": 0.214, "ry": 0.165, "pesos": [("Columna", 0.55), ("Pecho", 0.45)]},
        {"centro": (0.0, -0.01, 1.42), "rx": 0.218, "ry": 0.152, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.54), "rx": 0.132, "ry": 0.118, "pesos": [("Pecho", 0.45), ("Cuello", 0.55)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=508, fuerza_pliegues=1.30)

    # Chal drapeado orgánico abrazando los hombros con caída plegada por el pecho derecho (-X) (sustituye placa rígida).
    c.anadir_loft([
        {"centro": (0.0, 0.02, 1.38), "rx": 0.258, "ry": 0.184, "rot": (0.04, 0.16, 0.0), "pliegues": (7, 0.07, 0.4), "pesos": [("Pecho", 0.9), ("Columna", 0.1)]},
        {"centro": (0.0, 0.01, 1.48), "rx": 0.236, "ry": 0.168, "rot": (0.02, 0.10, 0.0), "pliegues": (6, 0.05, 0.9), "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, 0.00, 1.55), "rx": 0.146, "ry": 0.132, "pesos": [("Pecho", 0.4), ("Cuello", 0.6)]},
    ], segmentos=18, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False, tipo="simple")
    c.anadir_tubo(
        [(-0.08, -0.172, 1.46), (-0.14, -0.205, 1.24), (-0.17, -0.205, 0.98)],
        [(0.075, 0.018), (0.088, 0.018), (0.054, 0.014)],
        [[("Pecho", 1.0)], [("Pecho", 0.6), ("Columna", 0.4)], [("Columna", 0.7), ("Cadera", 0.3)]],
        segmentos=7, mat_idx=MAT_SECUNDARIA, referencia=Vector((0.0, -1.0, 0.0)),
    )

    # Cuello + cabeza esbelta + melena media ABIERTA al rostro y barrida al hombro derecho (-X) (sustituye casco).
    anadir_cuello_estandar(c, 1.52, 1.63, 0.050, 0.045)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="largo", escala_rostro=1.02, perfil="esbelto")
    c.anadir_cabello_abierto(
        centro_cab, radios_cab, z_fin=1.50, rx_bajo=0.175, ry_bajo=0.135,
        sesgo_x=-0.068, pesos_bajo=[("Pelo", 0.85), ("Pecho", 0.15)], hueso_pelo="Pelo", mat_idx=MAT_OSCURO, semilla=58,
    )
    # Gran mechón ondulado cayendo por delante del hombro derecho (-X).
    c.anadir_tubo(
        [
            centro_cab + Vector((-0.02, -0.02, 0.112)),
            centro_cab + Vector((-0.105, -0.015, 0.050)),
            centro_cab + Vector((-0.135, -0.025, -0.090)),
            centro_cab + Vector((-0.125, -0.050, -0.220)),
        ],
        [(0.042, 0.022), (0.054, 0.028), (0.056, 0.026), (0.024, 0.014)],
        [[("Cabeza", 1.0)], [("Cabeza", 0.7), ("Pelo", 0.3)], [("Pelo", 0.85), ("Pecho", 0.15)], [("Pelo", 0.7), ("Pecho", 0.3)]],
        segmentos=7, mat_idx=MAT_OSCURO,
    )

    # Brazos en manga sobria suave y manos orgánicas.
    anadir_brazo_organico(c, j, "D", 0.060, 0.048, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.32, curva_mano=0.28)
    anadir_brazo_organico(c, j, "I", 0.060, 0.048, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.28, curva_mano=0.74)

    # Objeto.I: Atillo anudado de tela con dos orejas en V.
    po = [("Objeto.I", 1.0)]
    o = j["dedos_i"] + Vector((0.08, -0.02, -0.04))
    c.anadir_tubo([o + Vector((-0.01, 0.0, 0.0)), o + Vector((-0.09, -0.02, 0.10)), o + Vector((-0.14, -0.03, 0.14))],
                  [0.022, 0.034, 0.014], [po] * 3, segmentos=6, mat_idx=MAT_OBJETO, aplastamiento=0.45)
    c.anadir_tubo([o + Vector((0.01, 0.0, 0.0)), o + Vector((0.10, 0.02, 0.11)), o + Vector((0.16, 0.03, 0.15))],
                  [0.022, 0.034, 0.014], [po] * 3, segmentos=6, mat_idx=MAT_OBJETO, aplastamiento=0.45)
    c.anadir_loft([
        {"centro": o + Vector((0.01, 0.0, 0.00)), "rx": 0.036, "ry": 0.038, "pesos": po},
        {"centro": o + Vector((0.02, 0.0, -0.08)), "rx": 0.095, "ry": 0.090, "pliegues": (5, 0.07, 0.3), "pesos": po},
        {"centro": o + Vector((0.02, 0.0, -0.19)), "rx": 0.145, "ry": 0.130, "pliegues": (5, 0.08, 0.8), "pesos": po},
        {"centro": o + Vector((0.02, 0.0, -0.26)), "rx": 0.085, "ry": 0.078, "pesos": po},
    ], segmentos=10, mat_idx=MAT_OBJETO, ruido=0.007, semilla=580, tipo="simple")

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "VecinaFachada")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
