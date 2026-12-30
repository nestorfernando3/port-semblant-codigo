"""
Quien lo trae vivo (QuienTraeVivo.fbx).
Referencia principal: «Baile» (cuerpo compacto de manchas pesadas que se inclina entero)
y «Muerte y mano» (manos fuertes). Estatura ~1,58 m, chubasquero actual con bolsillos de solapa,
botas de agua altas, gorro marinero ladeado con vuelta y balde abierto con cola de pez asomando.
"""

import math
import os
import sys
from mathutils import Vector

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun import (
    ConstructorMalla, limpiar_escena, crear_armadura_canonica, vincular_armadura, exportar_fbx,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.68,
    "z_columna": 0.86,
    "z_pecho": 1.04,
    "z_hombro": 1.21,
    "z_cuello": 1.28,
    "z_cabeza": 1.37,
    "z_coronilla": 1.58,
    "ancho_cadera": 0.165,
    "z_rodilla": 0.40,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.275,
    "largo_brazo": 0.26,
    "largo_antebrazo": 0.24,
    "largo_mano": 0.15,
    "con_objeto_d": True,
}


def construir():
    limpiar_escena()
    arm, j = crear_armadura_canonica("QuienTraeVivo", MEDIDAS)
    c = ConstructorMalla("QuienTraeVivo_Malla")

    # Piernas cortas y firmes con botas altas de agua acampanadas y planta direccional real.
    c.anadir_pierna_canonica(j, "D", 0.110, 0.094, 0.086, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.078, altura_bota=0.38, bota_acampanada=True)
    c.anadir_pierna_canonica(j, "I", 0.110, 0.094, 0.086, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.078, altura_bota=0.38, bota_acampanada=True)

    # Chubasquero impermeable holgado de faena: caída pesada con pliegues hondos,
    # hombros redondeados sin esquina cuadrada y cuello alto de tormenta.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.59), "rx": 0.305, "ry": 0.235, "rot": (0.06, -0.09, 0.0), "pliegues": (5, 0.055, 0.3),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.83), "rx": 0.315, "ry": 0.240, "pliegues": (4, 0.035, 0.7),
         "pesos": [("Cadera", 0.35), ("Columna", 0.65)]},
        {"centro": (0.0, -0.01, 1.05), "rx": 0.295, "ry": 0.220,
         "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.01, 1.18), "rx": 0.258, "ry": 0.188,
         "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.26), "rx": 0.188, "ry": 0.148,
         "pesos": [("Pecho", 0.75), ("Cuello", 0.25)]},
        {"centro": (0.0, 0.00, 1.33), "rx": 0.130, "ry": 0.118,
         "pesos": [("Pecho", 0.45), ("Cuello", 0.55)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.006, semilla=21, fuerza_pliegues=1.18)

    # Cuello de tormenta vuelto en el escote + tapeta impermeable cosida hasta el cuello + dos bolsillos bajos de lluvia.
    c.anadir_cuello_camisa(1.33, 0.130, 0.118, mat_idx=MAT_PRENDA, abierto=True)
    c.anadir_tubo(
        [(0.018, -0.260, 0.62), (0.018, -0.278, 0.85), (0.016, -0.258, 1.06), (0.012, -0.205, 1.22), (0.008, -0.145, 1.31)],
        [(0.015, 0.007), (0.020, 0.009), (0.019, 0.009), (0.016, 0.008), (0.010, 0.006)],
        [[("Cadera", 1.0)], [("Columna", 0.7), ("Cadera", 0.3)], [("Pecho", 0.6), ("Columna", 0.4)], [("Pecho", 0.9), ("Cuello", 0.1)], [("Pecho", 0.6), ("Cuello", 0.4)]],
        segmentos=6, mat_idx=MAT_SECUNDARIA, referencia=Vector((0.0, -1.0, 0.0)),
    )
    c.anadir_bolsillo_plano((-0.185, -0.205, 0.74), 0.120, 0.115, 0.022, rot=(0.04, 0.0, -0.46),
                            pesos=[("Cadera", 0.75), ("Columna", 0.25)], mat_idx=MAT_PRENDA, con_solapa=True)
    c.anadir_bolsillo_plano((0.185, -0.205, 0.75), 0.120, 0.115, 0.022, rot=(0.04, 0.0, 0.46),
                            pesos=[("Cadera", 0.75), ("Columna", 0.25)], mat_idx=MAT_PRENDA, con_solapa=True)

    # Cuello robusto + cabeza esculpida + gorro marinero con vuelta doblada y caída ladeada.
    c.anadir_cuello_esculpido(1.25, 1.38, 0.068, 0.060, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.105)
    centro_cab = Vector((0.0, -0.03, 1.46))
    radios_cab = (0.110, 0.116, 0.114)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="ancho", escala_rostro=1.06, perfil="robusto",
    )

    # Gorro de punto con vuelta gruesa y copa completa por fuera del cráneo, despejando las cejas.
    c.anadir_loft([
        {"centro": centro_cab + Vector(( 0.000, 0.006, 0.042)), "rx": 0.125, "ry": 0.131, "rot": (-0.08, -0.10, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector(( 0.004, 0.010, 0.082)), "rx": 0.129, "ry": 0.135, "rot": (-0.10, -0.14, 0.0), "pliegues": (8, 0.03, 0.2), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector(( 0.010, 0.014, 0.116)), "rx": 0.116, "ry": 0.122, "rot": (-0.12, -0.18, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector(( 0.044, 0.032, 0.156)), "rx": 0.094, "ry": 0.100, "rot": (-0.16, -0.32, 0.0), "pliegues": (5, 0.04, 0.9), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector(( 0.096, 0.060, 0.186)), "rx": 0.038, "ry": 0.042, "rot": (-0.22, -0.44, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OSCURO, cerrar_abajo=True, cerrar_arriba=True, tipo="simple")

    # Brazos fuertes con mangas holgadas y manos grandes de agarre.
    c.anadir_brazo_canonico(j, "D", 0.080, 0.064, 0.044, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.72, puño_ancho=1.22)
    c.anadir_brazo_canonico(j, "I", 0.080, 0.064, 0.044, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.32, curva_mano=0.35, puño_ancho=1.22)

    # Objeto de oficio en Objeto.D: balde alto abierto colgando del asa con aire limpio y cola de pez vivo asomando.
    pesos_o = [("Objeto.D", 1.0)]
    p_asa = j["dedos_d"]
    b_top = p_asa + Vector((-0.02, -0.02, -0.22))
    b_bot = b_top + Vector((0.0, 0.0, -0.36))
    c.anadir_loft([
        {"centro": b_bot, "rx": 0.140, "ry": 0.140, "pesos": pesos_o},
        {"centro": b_top + Vector((0.0, 0.0, -0.03)), "rx": 0.198, "ry": 0.198, "pesos": pesos_o},
        {"centro": b_top + Vector((0.0, 0.0, 0.01)), "rx": 0.218, "ry": 0.218, "pesos": pesos_o},
    ], segmentos=12, mat_idx=MAT_OBJETO, cerrar_arriba=False)
    c.anadir_loft([
        {"centro": b_top + Vector((0.0, 0.0, -0.08)), "rx": 0.175, "ry": 0.175, "pesos": pesos_o},
        {"centro": b_top + Vector((0.0, 0.0, -0.05)), "rx": 0.180, "ry": 0.180, "pesos": pesos_o},
    ], segmentos=10, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False, cerrar_arriba=True)
    c.anadir_tubo([
        b_top + Vector((0.0, -0.20, -0.01)),
        b_top + Vector((0.0, -0.11, 0.15)),
        p_asa,
        b_top + Vector((0.0, 0.11, 0.15)),
        b_top + Vector((0.0, 0.20, -0.01)),
    ], [0.014, 0.014, 0.019, 0.014, 0.014], [pesos_o] * 5, segmentos=6, mat_idx=MAT_OSCURO)
    p_pez = b_top + Vector((-0.07, -0.06, -0.03))
    c.anadir_tubo([p_pez, p_pez + Vector((-0.08, -0.06, 0.15)), p_pez + Vector((-0.12, -0.09, 0.23))],
                  [0.052, 0.024, 0.013], [pesos_o] * 3, segmentos=6, mat_idx=MAT_PRENDA)
    c.anadir_tubo([p_pez + Vector((-0.11, -0.08, 0.20)), p_pez + Vector((-0.23, -0.12, 0.28))], [0.020, 0.011], [pesos_o] * 2, segmentos=5, mat_idx=MAT_PRENDA)
    c.anadir_tubo([p_pez + Vector((-0.11, -0.08, 0.20)), p_pez + Vector((-0.08, -0.07, 0.35))], [0.020, 0.011], [pesos_o] * 2, segmentos=5, mat_idx=MAT_PRENDA)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.abspath(os.path.join(DIR_ACTUAL, "..", "..", "..", "Assets", "PortSemblant", "Personajes", "QuienTraeVivo.fbx"))
    exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
