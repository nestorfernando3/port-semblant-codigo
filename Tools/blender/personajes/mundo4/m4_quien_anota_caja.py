"""
Quien anota la caja (QuienAnotaCaja.fbx, idPersona: quien-anota-caja).
Mundo 4 · Relectura (el sello de la caja Produit de France / Caña y Sal).
Dibujos: Baile (cintura viva, movimiento rápido) y Muerte y mano (manos que anotan).
Estatura ~1,62 m: mujer joven espigada, chaleco de bolsillos planos de apuntadora de muelle,
corte bob muy asimétrico abierto al rostro, cuaderno abierto y escuadra en L.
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
    "z_cadera": 0.78,
    "z_columna": 0.96,
    "z_pecho": 1.14,
    "z_hombro": 1.29,
    "z_cuello": 1.34,
    "z_cabeza": 1.42,
    "z_coronilla": 1.62,
    "ancho_cadera": 0.130,
    "z_rodilla": 0.42,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.205,
    "largo_brazo": 0.26,
    "largo_antebrazo": 0.24,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.51))
    radios_cab = (0.092, 0.104, 0.108)
    arm, j = crear_armadura_m4("QuienAnotaCaja", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienAnotaCaja_Malla")

    # Pantalón tobillero recto con botas cortas de cordones.
    c.anadir_pierna_canonica(j, "D", 0.086, 0.072, 0.056, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.086, 0.072, 0.056, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.14)

    # Chaleco corto utilitario sobre camisa remangada con cuello y bolsillo plano con solapa.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.74), "rx": 0.224, "ry": 0.174, "rot": (0.04, 0.06, 0.0), "pliegues": (5, 0.045, 0.3),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.98), "rx": 0.200, "ry": 0.160, "pesos": [("Columna", 0.68), ("Pecho", 0.32)]},
        {"centro": (0.0, -0.01, 1.24), "rx": 0.212, "ry": 0.158, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.01, 1.34), "rx": 0.124, "ry": 0.108, "pesos": [("Pecho", 0.60), ("Cuello", 0.40)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=411, fuerza_pliegues=1.16)
    c.anadir_cuello_camisa(1.33, 0.124, 0.106, mat_idx=MAT_SECUNDARIA, abierto=True)
    c.anadir_bolsillo_plano((-0.142, -0.156, 0.87), 0.105, 0.115, 0.022, rot=(0.0, 0.0, -0.42),
                            pesos=[("Cadera", 0.6), ("Columna", 0.4)], mat_idx=MAT_SECUNDARIA, con_solapa=True)

    # Cuello + cabeza joven + corte bob asimétrico limpio (rostro abierto + gran mechón largo al lado derecho -X).
    anadir_cuello_estandar(c, 1.32, 1.43, 0.048, 0.043)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=0.98, perfil="joven")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="ladeado", sesgo_x=-0.024, mat_idx=MAT_OSCURO, semilla=411)
    c.anadir_tubo(
        [
            centro_cab + Vector((-0.02, -0.02, 0.112)),
            centro_cab + Vector((-0.095, -0.032, 0.068)),
            centro_cab + Vector((-0.115,  0.005, -0.035)),
            centro_cab + Vector((-0.108,  0.020, -0.140)),
        ],
        [(0.046, 0.022), (0.056, 0.028), (0.054, 0.026), (0.024, 0.014)],
        [[("Cabeza", 1.0)]] * 4, segmentos=7, mat_idx=MAT_OSCURO,
    )

    # Brazos con mangas arremangadas suaves y manos orgánicas.
    anadir_brazo_organico(c, j, "D", 0.058, 0.046, 0.034, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.30, curva_mano=0.68)
    anadir_brazo_organico(c, j, "I", 0.058, 0.046, 0.034, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.28, curva_mano=0.58)

    # Objeto.D: Escuadra en L gruesa de inspección de cajas.
    po_d = [("Objeto.D", 1.0)]
    od = j["dedos_d"]
    p_codo_l = od + Vector((-0.04, -0.05, 0.02))
    c.anadir_tubo([p_codo_l, p_codo_l + Vector((-0.34, -0.06, 0.16))], [(0.026, 0.012), (0.024, 0.012)], [po_d] * 2, segmentos=5, mat_idx=MAT_OBJETO)
    c.anadir_tubo([p_codo_l, p_codo_l + Vector((0.06, -0.04, 0.24))], [(0.026, 0.012), (0.022, 0.012)], [po_d] * 2, segmentos=5, mat_idx=MAT_OBJETO)

    # Objeto.I: Gran cuaderno de registro abierto.
    po_i = [("Objeto.I", 1.0)]
    oi = j["dedos_i"] + Vector((0.05, -0.05, 0.04))
    for signo, ang in ((-1.0, 0.26), (1.0, -0.26)):
        c.anadir_loft([
            {"centro": oi + Vector((signo * 0.01, 0.0, -0.14)), "rx": 0.018, "ry": 0.030, "rot": (0.10, ang, 0.0), "pesos": po_i},
            {"centro": oi + Vector((signo * 0.01, 0.0, 0.16)), "rx": 0.018, "ry": 0.030, "rot": (0.10, ang, 0.0), "pesos": po_i},
        ], segmentos=4, mat_idx=MAT_OSCURO, tipo="simple")
        c.anadir_loft([
            {"centro": oi + Vector((signo * 0.11, -0.02, -0.15)), "rx": 0.115, "ry": 0.018, "rot": (0.10, ang, 0.0), "pesos": po_i},
            {"centro": oi + Vector((signo * 0.11, -0.02, 0.17)), "rx": 0.115, "ry": 0.018, "rot": (0.10, ang, 0.0), "pesos": po_i},
        ], segmentos=4, mat_idx=MAT_OBJETO, tipo="simple")

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "QuienAnotaCaja")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
