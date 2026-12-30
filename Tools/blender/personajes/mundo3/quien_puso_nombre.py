"""
Quien puso el nombre (QuienPusoNombre.fbx) — Mundo 3: El Pasaje (idPersona: quien-puso-nombre).
Referencia principal: «Is it gone» (ig-is-it-gone.png) y «City lights» (ig-city-lights.png):
rotulista alto y elegante con tupé ondulado esculpido, americana de solapas planas,
pincel proyectado hacia fuera y gran escuadra triangular hueca. Estatura ~1,92 m.
"""

import math
import os
import sys
from mathutils import Vector

DIR_M3 = os.path.dirname(os.path.abspath(__file__))
if DIR_M3 not in sys.path:
    sys.path.insert(0, DIR_M3)

from comun_m3 import (
    ConstructorMalla, limpiar_escena, crear_armadura_mundo3, vincular_armadura, exportar_fbx,
    CARPETA_FBX_M3,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.92,
    "z_columna": 1.13,
    "z_pecho": 1.35,
    "z_hombro": 1.50,
    "z_cuello": 1.59,
    "z_cabeza": 1.685,
    "z_coronilla": 1.915,
    "ancho_cadera": 0.122,
    "z_rodilla": 0.49,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.222,
    "largo_brazo": 0.33,
    "largo_antebrazo": 0.30,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.028, 1.795))
    radios_cab = (0.106, 0.124, 0.138)
    arm, j = crear_armadura_mundo3("QuienPusoNombre", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienPusoNombre_Malla")

    # Pantalón recto entallado y zapatos alargados de pasaje.
    c.anadir_pierna_canonica(j, "D", 0.076, 0.062, 0.050, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.23, ancho_pie=0.058, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.076, 0.062, 0.050, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.23, ancho_pie=0.058, altura_bota=0.10)

    # Americana entallada de rotulista con caída limpia y hombros suaves.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.74), "rx": 0.226, "ry": 0.166, "rot": (0.05, 0.0, 0.0), "pliegues": (5, 0.045, 0.2),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.06), "rx": 0.168, "ry": 0.128, "pesos": [("Columna", 0.8), ("Cadera", 0.2)]},
        {"centro": (0.0, -0.01, 1.34), "rx": 0.218, "ry": 0.146, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.48), "rx": 0.170, "ry": 0.124, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.58), "rx": 0.092, "ry": 0.084, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.003, semilla=161,
       fuerza_pliegues=1.12, abertura_frente=0.16)

    # Solapas planas largas de americana + bolsillo plano de pañuelo.
    c.anadir_solapas_abrigo(1.30, 1.57, 0.148, ancho=0.102, prof_v=0.28, mat_idx=MAT_SECUNDARIA, mat_camisa=MAT_SECUNDARIA)
    c.anadir_bolsillo_plano((0.115, -0.154, 1.30), 0.085, 0.036, 0.016, rot=(0.0, 0.0, 0.32),
                            pesos=[("Pecho", 0.9), ("Columna", 0.1)], mat_idx=MAT_SECUNDARIA, con_solapa=False)

    # Cuello proporcionado + cabeza afilada + cabello peinado atrás con copete ondulado elegante.
    c.anadir_cuello_esculpido(1.55, 1.695, 0.056, 0.049, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.088)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="largo", escala_rostro=1.06, perfil="esbelto",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="ladeado", sesgo_x=0.012, mat_idx=MAT_OSCURO, semilla=163)
    # Onda curva de tupé engominado hacia delante y atrás (sustituye cono rígido).
    c.anadir_tubo(
        [
            centro_cab + Vector((0.0, -0.125, 0.102)),
            centro_cab + Vector((0.0, -0.112, 0.175)),
            centro_cab + Vector((0.0, -0.025, 0.188)),
            centro_cab + Vector((0.0,  0.075, 0.145)),
        ],
        [(0.052, 0.026), (0.076, 0.042), (0.084, 0.044), (0.068, 0.032)],
        [[("Cabeza", 1.0)]] * 4, segmentos=8, mat_idx=MAT_OSCURO, referencia=Vector((0.0, 0.0, 1.0)),
    )

    # Brazos en manga larga y manos precisas de rotulista.
    c.anadir_brazo_canonico(j, "D", 0.058, 0.045, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.35)
    c.anadir_brazo_canonico(j, "I", 0.058, 0.045, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.32, curva_mano=0.65)

    # Objeto.D: Pincel de rotulista proyectado hacia fuera.
    pd = j["dedos_d"]
    c.anadir_tubo(
        [pd + Vector((0.04, 0.02, 0.02)), pd + Vector((-0.26, -0.22, 0.06))],
        [0.022, 0.012], [[("Objeto.D", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO,
    )

    # Objeto.I: Gran escuadra triangular hueca engrosada.
    pi = j["dedos_i"]
    v0 = pi + Vector((0.0, 0.0, -0.04))
    v1 = pi + Vector((0.36, 0.18, -0.04))
    v2 = pi + Vector((0.02, 0.02, 0.44))
    c.anadir_tubo([v0, v1], [0.036, 0.036], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OBJETO, aplastamiento=0.48)
    c.anadir_tubo([v1, v2], [0.036, 0.036], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OBJETO, aplastamiento=0.48)
    c.anadir_tubo([v2, v0], [0.036, 0.036], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OBJETO, aplastamiento=0.48)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "QuienPusoNombre.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
