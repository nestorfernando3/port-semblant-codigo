"""
Quien lo fríe (QuienFrie.fbx).
Referencia principal: «Staring at the woods» (gran melena escultórica asimétrica cayendo sobre
hombros y espalda mientras abre limpio el rostro) y «Baile». Estatura ~1,76 m.
Camisa actual de trabajo de manga corta con cuello abierto y espumadera ancha.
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
    "z_cadera": 0.84,
    "z_columna": 1.04,
    "z_pecho": 1.24,
    "z_hombro": 1.40,
    "z_cuello": 1.46,
    "z_cabeza": 1.54,
    "z_coronilla": 1.77,
    "ancho_cadera": 0.148,
    "z_rodilla": 0.45,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.275,
    "largo_brazo": 0.29,
    "largo_antebrazo": 0.27,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_pelo": True,
}


def construir():
    limpiar_escena()
    arm, j = crear_armadura_canonica("QuienFrie", MEDIDAS)
    c = ConstructorMalla("QuienFrie_Malla")

    # Piernas sólidas en pantalón recto de faena y calzado de trabajo cerrado.
    c.anadir_pierna_canonica(j, "D", 0.106, 0.088, 0.072, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.072, altura_bota=0.12)
    c.anadir_pierna_canonica(j, "I", 0.106, 0.088, 0.072, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.072, altura_bota=0.12)

    # Camisa de trabajo holgada de algodón con caída viva, hombros redondeados y bajo sesgado.
    c.anadir_loft([
        {"centro": (0.01, 0.01, 0.72), "rx": 0.275, "ry": 0.202, "rot": (0.06, 0.10, 0.0), "pliegues": (6, 0.060, 0.4),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.00, 0.00, 0.98), "rx": 0.244, "ry": 0.180,
         "pesos": [("Cadera", 0.30), ("Columna", 0.70)]},
        {"centro": (0.00, -0.01, 1.24), "rx": 0.272, "ry": 0.192,
         "pesos": [("Columna", 0.30), ("Pecho", 0.70)]},
        {"centro": (0.00, -0.01, 1.37), "rx": 0.246, "ry": 0.168,
         "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.00, -0.01, 1.45), "rx": 0.152, "ry": 0.118,
         "pesos": [("Pecho", 0.65), ("Cuello", 0.35)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=31, fuerza_pliegues=1.22)

    # Cuello de camisa abierto + bolsillo plano de pecho bien orgulloso.
    c.anadir_cuello_camisa(1.46, 0.136, 0.116, mat_idx=MAT_PRENDA, abierto=True)
    c.anadir_bolsillo_plano((0.105, -0.204, 1.23), 0.095, 0.105, 0.020, rot=(0.0, 0.0, 0.24),
                            pesos=[("Pecho", 0.80), ("Columna", 0.20)], mat_idx=MAT_PRENDA, con_solapa=False)

    # Cuello esculpido + cabeza + rostro limpio con trazo de tinta asentado.
    c.anadir_cuello_esculpido(1.41, 1.54, 0.062, 0.056, y_base=-0.012, y_top=-0.032, ancho_clavicula=0.098)
    centro_cab = Vector((0.0, -0.04, 1.63))
    radios_cab = (0.104, 0.114, 0.122)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=1.04, perfil="medio",
    )

    # GRAN MELENA ESCULTÓRICA ABIERTA AL ROSTRO («Staring at the woods»):
    # enmarca sienes y nuca sin tapar la cara ni parecer capucha cerrada, y cae en capas asimétricas atrás.
    c.anadir_cabello_abierto(
        centro_cab, radios_cab, z_fin=1.21, rx_bajo=0.33, ry_bajo=0.16,
        sesgo_x=0.055, pesos_bajo=[("Pelo", 0.85), ("Pecho", 0.15)], mat_idx=MAT_OSCURO, semilla=33,
    )
    # Mechón delantero suelto ladeado sobre la sien izquierda para romper la simetría en frente.
    c.anadir_tubo(
        [
            centro_cab + Vector((0.02, -0.06, 0.110)),
            centro_cab + Vector((0.095, -0.068, 0.062)),
            centro_cab + Vector((0.122, -0.018, -0.035)),
            centro_cab + Vector((0.140,  0.035, -0.145)),
        ],
        [(0.042, 0.022), (0.046, 0.024), (0.044, 0.022), (0.026, 0.014)],
        [[("Cabeza", 1.0)], [("Cabeza", 1.0)], [("Cabeza", 0.7), ("Pelo", 0.3)], [("Pelo", 0.8), ("Cabeza", 0.2)]],
        segmentos=7, mat_idx=MAT_OSCURO,
    )

    # Brazos de manga corta holgada con vuelta y manos grandes expresivas.
    c.anadir_brazo_canonico(j, "D", 0.086, 0.064, 0.042, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.32, curva_mano=0.70, puño_ancho=1.12)
    c.anadir_brazo_canonico(j, "I", 0.086, 0.064, 0.042, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.34, curva_mano=0.22, puño_ancho=1.12)

    # Objeto de oficio en Objeto.D: espumadera ancha de mango largo orientada en 3/4.
    pesos_o = [("Objeto.D", 1.0)]
    p_mano = j["dedos_d"]
    eje = Vector((-0.58, -0.76, -0.28)).normalized()
    m0 = p_mano - eje * 0.14
    m1 = p_mano + eje * 0.56
    c.anadir_tubo([m0, m1], [0.019, 0.017], [pesos_o] * 2, segmentos=6, mat_idx=MAT_OSCURO)
    p_pala = m1 + eje * 0.14
    c.anadir_ovoide(p_pala, (0.165, 0.036, 0.155), rot=(0.45, -0.22, 0.52), pesos=pesos_o, seg_u=12, seg_v=6, mat_idx=MAT_OBJETO)
    c.anadir_ovoide(p_pala, (0.170, 0.020, 0.160), rot=(0.45, -0.22, 0.52), pesos=pesos_o, seg_u=12, seg_v=4, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.abspath(os.path.join(DIR_ACTUAL, "..", "..", "..", "Assets", "PortSemblant", "Personajes", "QuienFrie.fbx"))
    exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
