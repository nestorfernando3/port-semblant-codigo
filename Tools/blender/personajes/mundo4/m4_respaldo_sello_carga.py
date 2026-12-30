"""
Respaldo de carga (RespaldoSelloCarga.fbx, idPersona: respaldo-sello-carga).
Mundo 4 · Relectura (respaldo del nombre de origen Caña y Sal).
Dibujos: Cuerpo y noche (espalda ancha poderosa, brazo tenso) y Muerte y mano (manos recias).
Estatura ~1,60 m: cargador bajo y macizo de espalda ancha, camiseta sin mangas con hombros
redondeados, faja lumbar orgullosa con hebilla, cinta de frente y mazo grande de madera en T.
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
    "z_cadera": 0.72,
    "z_columna": 0.90,
    "z_pecho": 1.10,
    "z_hombro": 1.27,
    "z_cuello": 1.33,
    "z_cabeza": 1.40,
    "z_coronilla": 1.60,
    "ancho_cadera": 0.162,
    "z_rodilla": 0.40,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.305,
    "largo_brazo": 0.27,
    "largo_antebrazo": 0.25,
    "largo_mano": 0.16,
    "con_objeto_d": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.04, 1.49))
    radios_cab = (0.102, 0.110, 0.108)
    arm, j = crear_armadura_m4("RespaldoSelloCarga", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("RespaldoSelloCarga_Malla")

    # Piernas cortas anchas en pantalón recio arremangado y botas de carga.
    c.anadir_pierna_canonica(j, "D", 0.116, 0.100, 0.080, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.078, altura_bota=0.16)
    c.anadir_pierna_canonica(j, "I", 0.116, 0.100, 0.080, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.078, altura_bota=0.16)

    # Torso poderoso con camiseta sin mangas de hombros curvos naturales (cero esquina cuadrada).
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.68), "rx": 0.232, "ry": 0.184, "pesos": [("Cadera", 0.90), ("Columna", 0.10)]},
        {"centro": (0.0, 0.00, 0.92), "rx": 0.242, "ry": 0.192, "pesos": [("Columna", 0.72), ("Pecho", 0.28)]},
        {"centro": (0.0, -0.01, 1.14), "rx": 0.305, "ry": 0.216, "pesos": [("Columna", 0.20), ("Pecho", 0.80)]},
        {"centro": (0.0, -0.01, 1.25), "rx": 0.258, "ry": 0.182, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.01, 1.34), "rx": 0.145, "ry": 0.125, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=413, fuerza_pliegues=1.05)

    # Faja lumbar ancha de estibador claramente orgullosa (+2,4 cm) con hebilla.
    c.anadir_cinturon_esculpido(0.83, 0.248, 0.198, alto=0.150,
                                pesos=[("Cadera", 0.50), ("Columna", 0.50)], mat_idx=MAT_OSCURO, mat_hebilla=MAT_OBJETO)

    # Cuello ancho corto + cabeza robusta + pelo rapado + cinta deportiva fina orgullosa con nudo atrás.
    anadir_cuello_estandar(c, 1.31, 1.40, 0.072, 0.064)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="ancho", escala_rostro=1.08, perfil="robusto")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=413)
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.0, 0.002, 0.044)), "rx": 0.118, "ry": 0.128, "rot": (-0.06, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.002, 0.070)), "rx": 0.117, "ry": 0.127, "rot": (-0.06, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OBJETO, tipo="simple")
    c.anadir_tubo([centro_cab + Vector((0.0, 0.122, 0.052)), centro_cab + Vector((0.055, 0.195, 0.012))], [0.016, 0.012], [[("Cabeza", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OBJETO)

    # Brazos musculosos descubiertos con hombros orgánicos suaves y manos grandes.
    anadir_brazo_organico(c, j, "D", 0.080, 0.064, 0.046, MAT_CUERPO, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.42, curva_mano=0.80, puño_ancho=0.92)
    anadir_brazo_organico(c, j, "I", 0.080, 0.064, 0.046, MAT_CUERPO, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.40, curva_mano=0.45, puño_ancho=0.92)

    # Objeto.D: Mazo grande de madera de estibador en T.
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    eje = Vector((-0.34, -0.20, 0.92)).normalized()
    p_base = o - eje * 0.22
    p_top = o + eje * 0.42
    c.anadir_tubo([p_base, o, p_top], [0.022, 0.025, 0.024], [po] * 3, segmentos=7, mat_idx=MAT_OSCURO)
    dir_t = Vector((0.88, -0.34, 0.32)).normalized()
    c.anadir_tubo(
        [p_top - dir_t * 0.16, p_top - dir_t * 0.08, p_top + dir_t * 0.08, p_top + dir_t * 0.16],
        [0.062, 0.072, 0.072, 0.062], [po] * 4, segmentos=8, mat_idx=MAT_OBJETO,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "RespaldoSelloCarga")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
