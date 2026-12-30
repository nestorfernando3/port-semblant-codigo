"""
Quien cuida la cámara frigorífica (QuienCuidaFrigorifico.fbx) — Mundo 2 (idPersona: quien-cuida-frigorifico).
Referencia principal: «Is it gone» (ig-is-it-gone.png) y «Luna y paraguas» (ig-luna-y-paraguas.png).
Parka térmica acolchada corta con costuras horizontales, capucha plegada, gorro con orejeras planas
y llave industrial a altura de pecho. Estatura ~1,88 m.
"""

import math
import os
import sys
from mathutils import Vector

DIR_M2 = os.path.dirname(os.path.abspath(__file__))
if DIR_M2 not in sys.path:
    sys.path.insert(0, DIR_M2)

from comun_m2 import (
    ConstructorMalla, limpiar_escena, crear_armadura_mundo2, vincular_armadura, exportar_fbx,
    CARPETA_FBX_M2,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.86,
    "z_columna": 1.08,
    "z_pecho": 1.29,
    "z_hombro": 1.44,
    "z_cuello": 1.55,
    "z_cabeza": 1.645,
    "z_coronilla": 1.875,
    "ancho_cadera": 0.160,
    "z_rodilla": 0.45,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.270,
    "largo_brazo": 0.31,
    "largo_antebrazo": 0.28,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.036, 1.755))
    radios_cab = (0.118, 0.128, 0.130)
    arm, j = crear_armadura_mundo2("QuienCuidaFrigorifico", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienCuidaFrigorifico_Malla")

    # Pantalón térmico y botas gruesas de cámara fría.
    c.anadir_pierna_canonica(j, "D", 0.118, 0.102, 0.084, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.082, altura_bota=0.23)
    c.anadir_pierna_canonica(j, "I", 0.118, 0.102, 0.084, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.082, altura_bota=0.23)

    # Parka acolchada corta a medio muslo con costuras acolchadas y hombros suavemente redondeados.
    c.anadir_loft([
        {"centro": (0.0, 0.02, 0.72), "rx": 0.330, "ry": 0.260, "rot": (0.09, 0.12, 0.0), "pliegues": (6, 0.055, 0.2),
         "pesos": [("Faldilla", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, 0.01, 0.94), "rx": 0.340, "ry": 0.262, "pesos": [("Cadera", 0.55), ("Columna", 0.45)]},
        {"centro": (0.0, 0.01, 1.03), "rx": 0.324, "ry": 0.248, "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, 0.00, 1.24), "rx": 0.320, "ry": 0.248, "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.01, 1.40), "rx": 0.252, "ry": 0.204, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.0, 0.00, 1.50), "rx": 0.178, "ry": 0.156, "pesos": [("Pecho", 0.65), ("Cuello", 0.35)]},
        {"centro": (0.0, 0.00, 1.57), "rx": 0.114, "ry": 0.110, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=61, fuerza_pliegues=0.95)

    # Bolsillos térmicos bajos con solapa + capucha plegada en cuello trasero (con pliegue real, no huevo).
    c.anadir_bolsillo_plano((-0.205, -0.220, 0.88), 0.130, 0.135, 0.024, rot=(0.04, 0.0, -0.45),
                            pesos=[("Cadera", 0.7), ("Columna", 0.3)], mat_idx=MAT_SECUNDARIA, con_solapa=True)
    c.anadir_bolsillo_plano(( 0.205, -0.220, 0.88), 0.130, 0.135, 0.024, rot=(0.04, 0.0,  0.45),
                            pesos=[("Cadera", 0.7), ("Columna", 0.3)], mat_idx=MAT_SECUNDARIA, con_solapa=True)
    c.anadir_loft([
        {"centro": (0.0, 0.14, 1.53), "rx": 0.175, "ry": 0.095, "rot": (0.28, 0.0, 0.0), "pesos": [("Pecho", 0.7), ("Cuello", 0.3)]},
        {"centro": (0.0, 0.24, 1.46), "rx": 0.215, "ry": 0.075, "rot": (0.45, 0.0, 0.0), "pliegues": (4, 0.06, 0.5), "pesos": [("Pecho", 0.9), ("Cuello", 0.1)]},
        {"centro": (0.0, 0.28, 1.38), "rx": 0.135, "ry": 0.048, "rot": (0.55, 0.0, 0.0), "pesos": [("Pecho", 1.0)]},
    ], segmentos=12, mat_idx=MAT_SECUNDARIA, tipo="simple")

    # Cuello esculpido + cabeza mayor + gorro térmico con vuelta delantera despejando cejas y orejeras planas.
    c.anadir_cuello_esculpido(1.53, 1.655, 0.070, 0.062, y_base=-0.010, y_top=-0.030, ancho_clavicula=0.108)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=1.08, perfil="mayor",
    )
    # Copa estructurada del gorro estrictamente por fuera del cráneo y por encima de la ceja + frente acolchada.
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.0, 0.008, 0.046)), "rx": 0.132, "ry": 0.142, "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.008, 0.096)), "rx": 0.130, "ry": 0.138, "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.010, 0.150)), "rx": 0.088, "ry": 0.094, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OSCURO, tipo="simple")
    c.anadir_bolsillo_plano(centro_cab + Vector((0.0, -0.140, 0.086)), 0.162, 0.068, 0.026,
                            pesos=[("Cabeza", 1.0)], mat_idx=MAT_SECUNDARIA, con_solapa=False)
    for sx in (-1.0, 1.0):
        c.anadir_tubo(
            [centro_cab + Vector((sx * 0.125, 0.00, 0.04)), centro_cab + Vector((sx * 0.142, 0.00, -0.05)), centro_cab + Vector((sx * 0.148, 0.00, -0.14))],
            [(0.018, 0.046), (0.016, 0.042), (0.012, 0.028)],
            [[("Cabeza", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OSCURO, referencia=Vector((sx, 0.0, 0.0)),
        )

    # Mangas acolchadas y guantes térmicos oscuros.
    c.anadir_brazo_canonico(j, "D", 0.084, 0.070, 0.054, MAT_PRENDA, MAT_OSCURO, MAT_OSCURO, manga_corta=False, escala_mano=1.42, curva_mano=0.72, puño_ancho=1.22)
    c.anadir_brazo_canonico(j, "I", 0.084, 0.070, 0.054, MAT_PRENDA, MAT_OSCURO, MAT_OSCURO, manga_corta=False, escala_mano=1.40, curva_mano=0.70, puño_ancho=1.22)

    # Objeto.D: Llave industrial de válvulas con mordazas giradas 38°.
    pd = j["dedos_d"]
    eje = Vector((-0.78, -0.58, -0.22)).normalized()
    p0 = pd - eje * 0.44
    p1 = pd + eje * 0.46
    c.anadir_tubo([p0, pd, p1], [0.030, 0.034, 0.038], [[("Objeto.D", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OBJETO)
    perp = Vector((0.0, 0.52, 0.85)).normalized()
    c.anadir_tubo([p1, p1 + eje * 0.09 + perp * 0.15, p1 + eje * 0.27 + perp * 0.17], [0.038, 0.034, 0.028], [[("Objeto.D", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OBJETO)
    c.anadir_tubo([p1, p1 + eje * 0.09 - perp * 0.15, p1 + eje * 0.27 - perp * 0.17], [0.038, 0.034, 0.028], [[("Objeto.D", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "QuienCuidaFrigorifico.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
