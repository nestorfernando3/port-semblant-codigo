"""
Transeúnte con mochila (TranseunteMochila.fbx).
Referencia principal: «Baile» (cuerpo joven menudo y vivo, zancada amplia, brazos expresivos)
y «Staring at the woods» (espalda reconocible por pelo y mochila). Persona de paso 2 (~1,50 m).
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
    "z_cadera": 0.72,
    "z_columna": 0.88,
    "z_pecho": 1.03,
    "z_hombro": 1.15,
    "z_cuello": 1.20,
    "z_cabeza": 1.29,
    "z_coronilla": 1.50,
    "ancho_cadera": 0.138,
    "z_rodilla": 0.40,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.195,
    "largo_brazo": 0.25,
    "largo_antebrazo": 0.23,
    "largo_mano": 0.14,
}


def construir():
    limpiar_escena()
    arm, j = crear_armadura_canonica("TranseunteMochila", MEDIDAS)
    c = ConstructorMalla("TranseunteMochila_Malla")

    # Pantalones anchos recogidos en el tobillo con separación limpia entre muslos y zapatillas.
    c.anadir_pierna_canonica(j, "D", 0.090, 0.098, 0.048, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.062, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.090, 0.098, 0.048, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.062, altura_bota=0.10)

    # Chaqueta corta juvenil ligeramente abierta con vuelo en cadera y seguimiento de muslos (z_min < z_cadera - 0.10).
    c.anadir_loft([
        {"centro": (0.0, 0.015, 0.61), "rx": 0.262, "ry": 0.200, "rot": (0.04, 0.0, 0.0), "pliegues": (5, 0.042, 0.3),
         "pesos": [("Cadera", 0.92), ("Columna", 0.08)]},
        {"centro": (0.0, 0.006, 0.75), "rx": 0.246, "ry": 0.184,
         "pesos": [("Cadera", 0.88), ("Columna", 0.12)]},
        {"centro": (0.0, 0.000, 0.91), "rx": 0.188, "ry": 0.150,
         "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.008, 1.07), "rx": 0.182, "ry": 0.138,
         "pesos": [("Pecho", 0.90), ("Columna", 0.10)]},
        {"centro": (0.0, -0.010, 1.15), "rx": 0.152, "ry": 0.116,
         "pesos": [("Pecho", 0.82), ("Cuello", 0.18)]},
        {"centro": (0.0, -0.010, 1.20), "rx": 0.102, "ry": 0.092,
         "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=61,
       fuerza_pliegues=1.12, abertura_frente=0.12)

    # Cuello doblado juvenil + camiseta interior anidada limpiamente en la abertura superior del pecho.
    c.anadir_cuello_camisa(1.19, 0.104, 0.096, mat_idx=MAT_PRENDA, abierto=True)
    c.anadir_tubo(
        [(0.0, -0.124, 0.96), (0.0, -0.122, 1.07), (0.0, -0.104, 1.17)],
        [(0.028, 0.008), (0.032, 0.008), (0.030, 0.008)],
        [[("Columna", 0.45), ("Pecho", 0.55)], [("Pecho", 0.90), ("Columna", 0.10)], [("Pecho", 0.80), ("Cuello", 0.20)]],
        segmentos=6, mat_idx=MAT_SECUNDARIA, referencia=Vector((0.0, -1.0, 0.0)),
    )

    # Mochila cotidiana bien asentada en la espalda media con solapa superior orgullosa (cero Z-fighting), bolsillo plano y correas ceñidas.
    pesos_moc = [("Pecho", 0.72), ("Columna", 0.28)]
    pesos_moc_sup = [("Pecho", 0.88), ("Columna", 0.12)]
    c.anadir_loft([
        {"centro": (0.0, 0.232, 0.75), "rx": 0.142, "ry": 0.096, "rot": (0.08, 0.0, 0.0), "pesos": pesos_moc},
        {"centro": (0.0, 0.240, 0.91), "rx": 0.150, "ry": 0.110, "rot": (0.05, 0.0, 0.0), "pesos": pesos_moc},
        {"centro": (0.0, 0.214, 1.04), "rx": 0.128, "ry": 0.088, "rot": (0.02, 0.0, 0.0), "pesos": pesos_moc_sup},
    ], segmentos=14, mat_idx=MAT_OBJETO, ruido=0.0, semilla=63, tipo="simple")
    # Solapa superior doblada claramente por fuera y por encima del cuerpo de la mochila (+2..3 cm de holgura, cero coplanaridad).
    c.anadir_loft([
        {"centro": (0.0, 0.244, 0.96), "rx": 0.164, "ry": 0.124, "rot": (0.10, 0.0, 0.0), "pesos": pesos_moc},
        {"centro": (0.0, 0.222, 1.05), "rx": 0.150, "ry": 0.108, "rot": (0.06, 0.0, 0.0), "pesos": pesos_moc_sup},
        {"centro": (0.0, 0.208, 1.095), "rx": 0.114, "ry": 0.082, "rot": (0.02, 0.0, 0.0), "pesos": pesos_moc_sup},
    ], segmentos=14, mat_idx=MAT_OSCURO, tipo="simple")
    # Bolsillo trasero plano exterior bajo la solapa (z=0.77..0.90, holgado bajo la solapa en z=0.96).
    c.anadir_bolsillo_plano((0.0, 0.348, 0.835), 0.180, 0.125, 0.042, rot=(0.06, 0.0, math.pi),
                            pesos=pesos_moc, mat_idx=MAT_OSCURO, con_solapa=True)
    # Correas continuas pegadas al contorno real de hombro, pecho y costado bajo la axila (sin huecos ni cortes).
    for sgn in (-1.0, 1.0):
        c.anadir_tubo(
            [
                (sgn * 0.104,  0.160, 1.045),
                (sgn * 0.108,  0.114, 1.136),
                (sgn * 0.114, -0.012, 1.184),
                (sgn * 0.120, -0.142, 1.065),
                (sgn * 0.148, -0.128, 0.965),
                (sgn * 0.184, -0.082, 0.912),
                (sgn * 0.204, -0.010, 0.874),
                (sgn * 0.200,  0.104, 0.822),
                (sgn * 0.160,  0.160, 0.794),
                (sgn * 0.125,  0.190, 0.780),
            ],
            [(0.015, 0.009)] * 10,
            [
                pesos_moc_sup,
                [("Pecho", 0.90), ("Cuello", 0.10)],
                [("Pecho", 0.82), ("Cuello", 0.18)],
                [("Pecho", 0.90), ("Columna", 0.10)],
                [("Columna", 0.50), ("Pecho", 0.50)],
                [("Columna", 0.62), ("Pecho", 0.38)],
                [("Columna", 0.68), ("Pecho", 0.32)],
                [("Columna", 0.55), ("Pecho", 0.30), ("Cadera", 0.15)],
                [("Columna", 0.45), ("Pecho", 0.45), ("Cadera", 0.10)],
                pesos_moc,
            ],
            segmentos=6, mat_idx=MAT_OSCURO,
        )

    # Cuello + cabeza juvenil esculpida + melena corta despeinada con coleta baja viva.
    c.anadir_cuello_esculpido(1.16, 1.29, 0.046, 0.041, y_base=-0.010, y_top=-0.028, ancho_clavicula=0.078)
    centro_cab = Vector((0.0, -0.03, 1.37))
    radios_cab = (0.094, 0.104, 0.112)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=0.98, perfil="joven",
    )

    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="despeinado", mat_idx=MAT_OSCURO, semilla=61)
    # Coleta baja fluida cayendo sobre la nuca y la mochila.
    c.anadir_tubo(
        [
            centro_cab + Vector((0.010, 0.102, -0.010)),
            centro_cab + Vector((0.016, 0.145, -0.048)),
            centro_cab + Vector((0.026, 0.158, -0.118)),
            centro_cab + Vector((0.032, 0.142, -0.172)),
        ],
        [0.028, 0.046, 0.038, 0.014],
        [[("Cabeza", 1.0)]] * 4, segmentos=8, mat_idx=MAT_OSCURO,
    )

    # Brazos ágiles y manos expresivas («Baile»).
    c.anadir_brazo_canonico(j, "D", 0.056, 0.044, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.24, curva_mano=0.25)
    c.anadir_brazo_canonico(j, "I", 0.056, 0.044, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.24, curva_mano=0.25)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.abspath(os.path.join(DIR_ACTUAL, "..", "..", "..", "Assets", "PortSemblant", "Personajes", "TranseunteMochila.fbx"))
    exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
