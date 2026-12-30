"""
Músico junto al tambor (FiestaVecino.fbx, idPersona: fiesta-vecino).
Mundo 5 · Signo clave (acompañante Uso 2 junto al tambor de la plaza de la casa).
Dibujos: Cuerpo y noche (espalda poderosa inclinada) y Muerte y mano (manos enormes de percusionista).
Estatura ~1,54 m: bajo y ancho de espalda, camisa de trabajo con cuello abierto y paño corto de fiesta
sobre un hombro, cabeza despejada con ApoyoMascara (SIN máscara modelada) y par de baquetas grandes.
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
    "z_cadera": 0.70,
    "z_columna": 0.88,
    "z_pecho": 1.07,
    "z_hombro": 1.23,
    "z_cuello": 1.29,
    "z_cabeza": 1.36,
    "z_coronilla": 1.54,
    "ancho_cadera": 0.165,
    "z_rodilla": 0.39,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.285,
    "largo_brazo": 0.26,
    "largo_antebrazo": 0.24,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.04, 1.44))
    radios_cab = (0.102, 0.108, 0.104)
    arm, j = crear_armadura_m5("FiestaVecino", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("FiestaVecino_Malla")

    # Pantalón ancho arremangado al tobillo y calzado robusto.
    c.anadir_pierna_canonica(j, "D", 0.114, 0.102, 0.070, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.075, altura_bota=0.12)
    c.anadir_pierna_canonica(j, "I", 0.114, 0.102, 0.070, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.075, altura_bota=0.12)

    # Camisa ancha de trabajo con hombros suaves caídos, cuello abierto y pliegues vivos.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.60), "rx": 0.296, "ry": 0.226, "rot": (0.06, -0.09, 0.0), "pliegues": (6, 0.065, 0.3),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.88), "rx": 0.274, "ry": 0.214, "pesos": [("Columna", 0.70), ("Pecho", 0.30)]},
        {"centro": (0.0, -0.01, 1.10), "rx": 0.280, "ry": 0.206, "pesos": [("Columna", 0.25), ("Pecho", 0.75)]},
        {"centro": (0.0, -0.01, 1.22), "rx": 0.226, "ry": 0.170, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.31), "rx": 0.136, "ry": 0.120, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=504, fuerza_pliegues=1.22)
    c.anadir_cuello_camisa(1.30, 0.136, 0.118, mat_idx=MAT_PRENDA, abierto=True)

    # Paño corto asimétrico de fiesta orgulloso sobre el hombro izquierdo (+X).
    c.anadir_loft([
        {"centro": (0.12, -0.258, 0.78), "rx": 0.115, "ry": 0.028, "rot": (0.14, -0.22, 0.12), "pliegues": (4, 0.08, 0.3), "pesos": [("Cadera", 0.6), ("Columna", 0.4)]},
        {"centro": (0.16, -0.205, 1.08), "rx": 0.135, "ry": 0.036, "rot": (0.08, -0.14, 0.08), "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.14,  0.020, 1.29), "rx": 0.132, "ry": 0.108, "rot": (0.0, -0.10, 0.0), "pesos": [("Pecho", 1.0)]},
        {"centro": (0.16,  0.265, 0.96), "rx": 0.145, "ry": 0.034, "rot": (-0.22, 0.16, 0.0), "pliegues": (4, 0.08, 0.9), "pesos": [("Columna", 0.6), ("Pecho", 0.4)]},
    ], segmentos=10, mat_idx=MAT_OBJETO, cerrar_abajo=True, cerrar_arriba=True, tipo="simple")

    # Cuello fuerte + cabeza robusta despejada con pelo muy corto (libre para ApoyoMascara, SIN máscara!).
    anadir_cuello_estandar(c, 1.28, 1.36, 0.066, 0.058)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="ancho", escala_rostro=1.06, perfil="robusto")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=504)

    # Brazos fuertes con mangas arremangadas suaves y manos grandes orgánicas de percusionista.
    anadir_brazo_organico(c, j, "D", 0.078, 0.062, 0.044, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.42, curva_mano=0.72)
    anadir_brazo_organico(c, j, "I", 0.078, 0.062, 0.044, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.42, curva_mano=0.72)

    # Objeto.D y Objeto.I: Par de baquetas largas de tambor.
    po_d = [("Objeto.D", 1.0)]
    od = j["agarre_d"]
    eje_d = Vector((-0.46, -0.58, 0.67)).normalized()
    c.anadir_tubo([od - eje_d * 0.14, od, od + eje_d * 0.44], [0.020, 0.022, 0.017], [po_d] * 3, segmentos=6, mat_idx=MAT_OSCURO)
    c.anadir_ovoide(od + eje_d * 0.47, (0.054, 0.054, 0.060), pesos=po_d, seg_u=9, seg_v=6, mat_idx=MAT_OBJETO)

    po_i = [("Objeto.I", 1.0)]
    oi = j["agarre_i"]
    eje_i = Vector((0.46, -0.58, 0.67)).normalized()
    c.anadir_tubo([oi - eje_i * 0.14, oi, oi + eje_i * 0.42], [0.020, 0.022, 0.017], [po_i] * 3, segmentos=6, mat_idx=MAT_OSCURO)
    c.anadir_ovoide(oi + eje_i * 0.45, (0.052, 0.052, 0.058), pesos=po_i, seg_u=9, seg_v=6, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "FiestaVecino")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
