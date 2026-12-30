"""
Trabajador de la grúa A (TrabajadorGruaA.fbx, idPersona: trabajador-grua-a).
Mundo 4 · Desarrollo (respaldo del número de inventario Grue N° 407).
Dibujos: City Lights (volumen industrial rotundo) y Luna y paraguas (casco recortando la silueta).
Estatura ~1,92 m: gruista veterano alto y ancho de espalda, chaquetón corto de hombros curvos
con cinturón y cartuchera plana portaherramientas, casco industrial y palanca larga de hierro.
"""

import math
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
    "z_cadera": 0.94,
    "z_columna": 1.14,
    "z_pecho": 1.36,
    "z_hombro": 1.54,
    "z_cuello": 1.61,
    "z_cabeza": 1.70,
    "z_coronilla": 1.92,
    "ancho_cadera": 0.158,
    "z_rodilla": 0.50,
    "z_tobillo": 0.11,
    "ancho_hombro": 0.300,
    "largo_brazo": 0.32,
    "largo_antebrazo": 0.30,
    "largo_mano": 0.17,
    "con_objeto_d": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.79))
    radios_cab = (0.104, 0.116, 0.116)
    arm, j = crear_armadura_m4("TrabajadorGruaA", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("TrabajadorGruaA_Malla")

    # Piernas recias en pantalón de faena y botas de obra.
    c.anadir_pierna_canonica(j, "D", 0.112, 0.096, 0.080, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.23, ancho_pie=0.078, altura_bota=0.18)
    c.anadir_pierna_canonica(j, "I", 0.112, 0.096, 0.080, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.23, ancho_pie=0.078, altura_bota=0.18)

    # Chaquetón corto de obra ancho de espalda con hombros redondeados y pliegues pesados.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.88), "rx": 0.252, "ry": 0.194, "rot": (0.04, 0.06, 0.0), "pliegues": (5, 0.045, 0.3),
         "pesos": [("Cadera", 0.88), ("Columna", 0.12)]},
        {"centro": (0.0, 0.00, 1.12), "rx": 0.278, "ry": 0.212, "pesos": [("Columna", 0.70), ("Pecho", 0.30)]},
        {"centro": (0.0, -0.01, 1.38), "rx": 0.312, "ry": 0.220, "pesos": [("Columna", 0.20), ("Pecho", 0.80)]},
        {"centro": (0.0, -0.01, 1.52), "rx": 0.268, "ry": 0.184, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.62), "rx": 0.148, "ry": 0.126, "pesos": [("Pecho", 0.60), ("Cuello", 0.40)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=406, fuerza_pliegues=1.12)

    c.anadir_cuello_camisa(1.61, 0.148, 0.124, mat_idx=MAT_PRENDA, abierto=True)
    # Cinturón portaherramientas orgulloso + cartuchera plana de cuero en la cadera izquierda (+X).
    c.anadir_cinturon_esculpido(0.95, 0.284, 0.224, alto=0.064,
                                pesos=[("Cadera", 0.85), ("Columna", 0.15)], mat_idx=MAT_OSCURO, mat_hebilla=MAT_OBJETO)
    c.anadir_bolsillo_plano((0.305, -0.020, 0.90), 0.150, 0.165, 0.062, rot=(0.0, 0.0, math.pi * 0.5),
                            pesos=[("Cadera", 1.0)], mat_idx=MAT_OSCURO, con_solapa=True)

    # Cuello robusto + cabeza mayor + pelo corto bajo casco industrial con cresta y ala perimetral.
    anadir_cuello_estandar(c, 1.59, 1.71, 0.066, 0.060)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="ancho", escala_rostro=1.08, perfil="mayor")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=406)

    c.anadir_loft([
        {"centro": centro_cab + Vector((0.0, -0.01, 0.052)), "rx": 0.158, "ry": 0.188, "rot": (0.06, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.00, 0.068)), "rx": 0.128, "ry": 0.148, "rot": (0.04, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.00, 0.135)), "rx": 0.112, "ry": 0.132, "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.00, 0.168)), "rx": 0.048, "ry": 0.084, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OBJETO, tipo="simple")
    c.anadir_tubo(
        [centro_cab + Vector((0.0, -0.10, 0.150)), centro_cab + Vector((0.0, 0.0, 0.182)), centro_cab + Vector((0.0, 0.10, 0.150))],
        [0.018, 0.022, 0.018], [[("Cabeza", 1.0)]] * 3, segmentos=5, mat_idx=MAT_OBJETO,
    )

    # Brazos fuertes con hombros suaves y manos grandes orgánicas de gruista.
    anadir_brazo_organico(c, j, "D", 0.082, 0.064, 0.046, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.38, curva_mano=0.78)
    anadir_brazo_organico(c, j, "I", 0.082, 0.064, 0.046, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.38, curva_mano=0.30)

    # Objeto.D: Palanca/barra larga de hierro con uña doblada.
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    eje = Vector((-0.26, -0.32, 0.91)).normalized()
    p_inf = o - eje * 0.46
    p_sup = o + eje * 0.56
    c.anadir_tubo([p_inf, o, p_sup], [0.018, 0.019, 0.020], [po] * 3, segmentos=6, mat_idx=MAT_OSCURO)
    c.anadir_tubo([p_sup, p_sup + eje * 0.08 + Vector((-0.07, -0.05, 0.02)), p_sup + eje * 0.04 + Vector((-0.14, -0.08, -0.04))],
                  [0.020, 0.022, 0.014], [po] * 3, segmentos=5, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "TrabajadorGruaA")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
