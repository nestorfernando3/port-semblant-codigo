"""
Quien cuida la biblioteca (QuienCuidaBiblioteca.fbx, idPersona: quien-cuida-biblioteca).
Mundo 4 · Signo clave (Uso 1: biblioteca).
Dibujos: Is it gone (cuello largo, hombros caídos, cabeza ladeada) y Paisaje cuerpo (verticalidad).
Estatura ~1,96 m: mujer mayor muy alta y esbelta, chaqueta larga de archivo con solapas planas,
bolsillo plano de parche, moño escultórico envuelto atravesado por un lápiz, gafas de aro hueco
y gran libro de registro abierto en V.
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
    "z_cadera": 0.96,
    "z_columna": 1.15,
    "z_pecho": 1.35,
    "z_hombro": 1.52,
    "z_cuello": 1.59,
    "z_cabeza": 1.675,
    "z_coronilla": 1.885,
    "ancho_cadera": 0.122,
    "z_rodilla": 0.50,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.215,
    "largo_brazo": 0.33,
    "largo_antebrazo": 0.30,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.028, 1.765))
    radios_cab = (0.096, 0.112, 0.124)
    arm, j = crear_armadura_m4("QuienCuidaBiblioteca", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienCuidaBiblioteca_Malla")

    # Piernas largas en pantalón recto ancho y zapatos planos de archivo (holgadas bajo la chaqueta larga).
    c.anadir_pierna_canonica(j, "D", 0.080, 0.070, 0.058, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.060, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.080, 0.070, 0.058, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.060, altura_bota=0.11)

    # Chaqueta larga de archivo recta y asimétrica con caída vertical, pliegues y seguimiento de muslos.
    c.anadir_loft([
        {"centro": (0.01, 0.02, 0.52), "rx": 0.242, "ry": 0.192, "rot": (0.05, 0.10, 0.0), "pliegues": (6, 0.05, 0.3),
         "pesos": [("Faldilla", 0.72), ("Cadera", 0.28)]},
        {"centro": (0.00, 0.01, 0.80), "rx": 0.222, "ry": 0.174, "rot": (0.03, 0.05, 0.0),
         "pesos": [("Faldilla", 0.35), ("Cadera", 0.65)]},
        {"centro": (0.00, 0.00, 1.04), "rx": 0.194, "ry": 0.154,
         "pesos": [("Cadera", 0.45), ("Columna", 0.55)]},
        {"centro": (0.00, -0.01, 1.28), "rx": 0.202, "ry": 0.152,
         "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.00, -0.01, 1.46), "rx": 0.214, "ry": 0.142, "rot": (0.0, -0.06, 0.0),
         "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.00, -0.01, 1.54), "rx": 0.162, "ry": 0.124,
         "pesos": [("Pecho", 0.78), ("Cuello", 0.22)]},
        {"centro": (0.00, -0.01, 1.60), "rx": 0.112, "ry": 0.104,
         "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=401,
       fuerza_pliegues=1.26, abertura_frente=0.14)

    # Solapas planas de cuello chal (sustituye tubo grueso) y bolsillo plano de archivo en la cadera izquierda (+X).
    c.anadir_solapas_abrigo(1.36, 1.59, 0.152, ancho=0.108, prof_v=0.25, mat_idx=MAT_SECUNDARIA, mat_camisa=MAT_SECUNDARIA)
    c.anadir_bolsillo_plano((0.208, -0.040, 0.84), 0.130, 0.142, 0.024, rot=(0.04, 0.0, math.pi * 0.44),
                            pesos=[("Cadera", 0.6), ("Faldilla", 0.4)], mat_idx=MAT_SECUNDARIA, con_solapa=True)

    # Cuello proporcionado + cabeza fina de mujer mayor + cabello recogido con moño envuelto y un lápiz largo.
    anadir_cuello_estandar(c, 1.56, 1.69, 0.056, 0.050)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="largo", escala_rostro=1.02, perfil="mayor")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=401)
    p_mono = centro_cab + Vector((0.032, 0.056, 0.152))
    c.anadir_loft([
        {"centro": p_mono + Vector((-0.008, -0.006, -0.055)), "rx": 0.056, "ry": 0.058, "rot": (0.18, -0.15, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": p_mono,                                    "rx": 0.088, "ry": 0.090, "rot": (0.18, -0.15, 0.0), "pliegues": (6, 0.06, 0.3), "pesos": [("Cabeza", 1.0)]},
        {"centro": p_mono + Vector(( 0.008,  0.006,  0.068)), "rx": 0.054, "ry": 0.058, "rot": (0.18, -0.15, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OSCURO, tipo="simple")
    c.anadir_tubo([p_mono + Vector((-0.16, -0.02, -0.07)), p_mono + Vector((0.18, 0.03, 0.10))], [0.011, 0.008], [[("Cabeza", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OBJETO)

    # Gafas de montura fina hueca apoyadas en el cabello sobre la frente (ceñidas sin flotar).
    c.anadir_gafas_aro(centro_cab, radios_cab, z_rel=0.58, radio_aro=0.024, mat_idx=MAT_TINTA)

    # Brazos largos con hombros suaves caídos y manos grandes orgánicas de archivista.
    anadir_brazo_organico(c, j, "D", 0.058, 0.046, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.45, puño_ancho=1.18)
    anadir_brazo_organico(c, j, "I", 0.058, 0.046, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.36, curva_mano=0.28, puño_ancho=1.18)

    # Objeto.D: Gran libro de registro abierto en V clara.
    po = [("Objeto.D", 1.0)]
    o = j["dedos_d"] + Vector((-0.05, -0.06, 0.05))
    c.anadir_tubo([o + Vector((0.0, -0.16, -0.02)), o + Vector((0.0, 0.16, 0.02))], [0.026, 0.026], [po] * 2, segmentos=6, mat_idx=MAT_OSCURO)
    for signo, ang_y in ((-1.0, 0.50), (1.0, -0.50)):
        c.anadir_loft([
            {"centro": o + Vector((signo * 0.02, 0.0, 0.01)), "rx": 0.022, "ry": 0.170, "rot": (0.14, ang_y, 0.0), "pesos": po},
            {"centro": o + Vector((signo * 0.16, 0.0, 0.08)), "rx": 0.022, "ry": 0.172, "rot": (0.14, ang_y, 0.0), "pesos": po},
            {"centro": o + Vector((signo * 0.28, 0.0, 0.14)), "rx": 0.020, "ry": 0.168, "rot": (0.14, ang_y, 0.0), "pesos": po},
        ], segmentos=6, mat_idx=MAT_OBJETO, tipo="simple")
        c.anadir_loft([
            {"centro": o + Vector((signo * 0.03, 0.0, 0.036)), "rx": 0.012, "ry": 0.148, "rot": (0.14, ang_y * 0.90, 0.0), "pesos": po},
            {"centro": o + Vector((signo * 0.24, 0.0, 0.146)), "rx": 0.010, "ry": 0.148, "rot": (0.14, ang_y * 0.90, 0.0), "pesos": po},
        ], segmentos=6, mat_idx=MAT_CUERPO, tipo="simple")

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "QuienCuidaBiblioteca")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
