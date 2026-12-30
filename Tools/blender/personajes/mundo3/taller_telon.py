"""
Quien pintó el telón (TallerTelon.fbx) — Mundo 3: El Pasaje (idPersona: taller-telon).
Referencia principal: «Baile» (ig-baile.png) e «Is it gone» (ig-is-it-gone.png):
pintor escenógrafo muy alto en pantalón ancho de taller y chaqueta corta abierta con solapas,
brocha escenográfica ancha y paleta maciza escotada con pinceles. Estatura ~1,98 m.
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
    "z_cadera": 0.94,
    "z_columna": 1.15,
    "z_pecho": 1.37,
    "z_hombro": 1.52,
    "z_cuello": 1.61,
    "z_cabeza": 1.705,
    "z_coronilla": 1.955,
    "ancho_cadera": 0.138,
    "z_rodilla": 0.49,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.222,
    "largo_brazo": 0.35,
    "largo_antebrazo": 0.32,
    "largo_mano": 0.18,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.028, 1.82))
    radios_cab = (0.114, 0.130, 0.140)
    arm, j = crear_armadura_mundo3("TallerTelon", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("TallerTelon_Malla")

    # Pantalones muy anchos de taller escenográfico.
    c.anadir_pierna_canonica(j, "D", 0.114, 0.108, 0.092, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.070, altura_bota=0.12)
    c.anadir_pierna_canonica(j, "I", 0.114, 0.108, 0.092, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.070, altura_bota=0.12)

    # Chaqueta corta abierta de taller con pliegues vivos y hombros caídos blandos.
    c.anadir_loft([
        {"centro": (0.0, 0.02, 0.86), "rx": 0.246, "ry": 0.194, "rot": (0.07, -0.09, 0.0), "pliegues": (6, 0.06, 0.4),
         "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, 0.00, 1.16), "rx": 0.224, "ry": 0.170, "pesos": [("Columna", 0.5), ("Pecho", 0.5)]},
        {"centro": (0.0, -0.01, 1.40), "rx": 0.224, "ry": 0.164, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.53), "rx": 0.154, "ry": 0.128, "pesos": [("Pecho", 0.75), ("Cuello", 0.25)]},
        {"centro": (0.0, -0.01, 1.61), "rx": 0.092, "ry": 0.086, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=121,
       fuerza_pliegues=1.24, abertura_frente=0.16)

    # Solapas de blusón de pintor + bolsillo de pinceles en el pecho.
    c.anadir_solapas_abrigo(1.36, 1.60, 0.164, ancho=0.105, prof_v=0.22, mat_idx=MAT_PRENDA, mat_camisa=MAT_SECUNDARIA)
    c.anadir_bolsillo_plano((0.115, -0.178, 1.30), 0.100, 0.110, 0.020, rot=(0.0, 0.0, 0.35),
                            pesos=[("Pecho", 0.8), ("Columna", 0.2)], mat_idx=MAT_SECUNDARIA, con_solapa=False)

    # Cuello proporcionado + rostro mayor esbelto + melena corta peinada atrás con entradas limpias.
    c.anadir_cuello_esculpido(1.57, 1.715, 0.060, 0.053, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.094)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="largo", escala_rostro=1.08, perfil="mayor",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="ralo_mayor", mat_idx=MAT_OSCURO, semilla=123)

    # Brazos largos en manga corta remangada y manos grandes de pintor.
    c.anadir_brazo_canonico(j, "D", 0.066, 0.052, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.44, curva_mano=0.68)
    c.anadir_brazo_canonico(j, "I", 0.066, 0.052, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.40, curva_mano=0.58)

    # Objeto.D: Brocha escenográfica ancha en diagonal.
    pd = j["dedos_d"]
    eje = (j["dir_d"] * 0.90 + Vector((0.0, -0.40, 0.10))).normalized()
    p0 = pd - eje * 0.18
    p1 = pd + eje * 0.44
    c.anadir_tubo([p0, pd, p1], [0.020, 0.021, 0.018], [[("Objeto.D", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OSCURO)
    c.anadir_loft([
        {"centro": p1, "rx": 0.028, "ry": 0.024, "rot": (0.0, 0.60, 0.30), "pesos": [("Objeto.D", 1.0)]},
        {"centro": p1 + eje * 0.08, "rx": 0.128, "ry": 0.032, "rot": (0.0, 0.60, 0.30), "pesos": [("Objeto.D", 1.0)]},
        {"centro": p1 + eje * 0.24, "rx": 0.148, "ry": 0.024, "rot": (0.0, 0.60, 0.30), "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=8, mat_idx=MAT_OBJETO, tipo="simple")

    # Objeto.I: Paleta maciza escotada de pintor + dos pinceles.
    pi = j["dedos_i"] + Vector((0.03, -0.05, 0.05))
    def forma_paleta(ang, rx, ry):
        muesca = 0.56 if (-0.45 < math.sin(ang) < 0.35 and math.cos(ang) < -0.35) else 1.0
        return math.cos(ang) * rx * muesca, math.sin(ang) * ry * (1.0 + 0.14 * math.sin(ang * 2.0))

    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.026)), "rx": 0.24, "ry": 0.18, "rot": (0.72, 0.35, -0.45), "forma": forma_paleta, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0,  0.026)), "rx": 0.24, "ry": 0.18, "rot": (0.72, 0.35, -0.45), "forma": forma_paleta, "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OBJETO, tipo="simple")
    c.anadir_tubo([pi + Vector((0.02, -0.02, 0.02)), pi + Vector((0.18, -0.10, 0.20))], [0.015, 0.010], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_tubo([pi + Vector((0.04, -0.02, 0.00)), pi + Vector((0.24, -0.08, 0.09))], [0.015, 0.010], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "TallerTelon.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
