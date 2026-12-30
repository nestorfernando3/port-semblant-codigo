"""
Quien mantiene la grúa (QuienMantieneGrua.fbx, idPersona: quien-mantiene-grua).
Mundo 4 · Desarrollo (la grúa Grue N° 407 / La Garúa).
Dibujos: Cuerpo y noche (brazo en arco de fuerza) y Muerte y mano (mano firme con herramienta).
Estatura ~1,74 m: mecánica portuaria, peto/overol de lona con un tirante suelto caído,
coleta alta tirante atrás, gafas de taller de aro hueco en la frente y llave inglesa grande.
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
    "z_cadera": 0.85,
    "z_columna": 1.04,
    "z_pecho": 1.24,
    "z_hombro": 1.40,
    "z_cuello": 1.46,
    "z_cabeza": 1.54,
    "z_coronilla": 1.74,
    "ancho_cadera": 0.142,
    "z_rodilla": 0.45,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.245,
    "largo_brazo": 0.29,
    "largo_antebrazo": 0.27,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_pelo": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.63))
    radios_cab = (0.096, 0.110, 0.116)
    arm, j = crear_armadura_m4("QuienMantieneGrua", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienMantieneGrua_Malla")

    # Piernas de overol de lona gruesa con botas pesadas de puntera reforzada.
    c.anadir_pierna_canonica(j, "D", 0.104, 0.090, 0.074, MAT_PRENDA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.072, altura_bota=0.18)
    c.anadir_pierna_canonica(j, "I", 0.104, 0.090, 0.074, MAT_PRENDA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.072, altura_bota=0.18)

    # Camiseta interior ajustada de taller con hombros redondeados.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.82), "rx": 0.220, "ry": 0.172, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.06), "rx": 0.205, "ry": 0.160, "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.01, 1.30), "rx": 0.226, "ry": 0.162, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.01, 1.40), "rx": 0.168, "ry": 0.130, "pesos": [("Pecho", 0.78), ("Cuello", 0.22)]},
        {"centro": (0.0, -0.01, 1.46), "rx": 0.102, "ry": 0.094, "pesos": [("Pecho", 0.50), ("Cuello", 0.50)]},
    ], segmentos=18, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False, tipo="simple")
    c.anadir_cuello_camisa(1.45, 0.106, 0.096, mat_idx=MAT_SECUNDARIA, abierto=True)

    # Peto/overol con pliegues, bolsillo plano inclinado y un tirante abrochado + otro suelto.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.78), "rx": 0.252, "ry": 0.198, "pliegues": (5, 0.05, 0.3), "pesos": [("Cadera", 0.90), ("Columna", 0.10)]},
        {"centro": (-0.015, -0.01, 1.04), "rx": 0.232, "ry": 0.184, "rot": (0.0, 0.09, 0.0), "pesos": [("Columna", 0.75), ("Pecho", 0.25)]},
        {"centro": (-0.030, -0.018, 1.22), "rx": 0.186, "ry": 0.172, "rot": (0.0, 0.15, 0.0), "pesos": [("Pecho", 1.0)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=405, fuerza_pliegues=1.15)
    c.anadir_bolsillo_plano((-0.035, -0.194, 1.12), 0.125, 0.100, 0.020, rot=(0.0, 0.12, 0.0),
                            pesos=[("Pecho", 0.7), ("Columna", 0.3)], mat_idx=MAT_PRENDA, con_solapa=True)
    # Tirante derecho puesto sobre el hombro (-X) orgulloso + tirante izquierdo suelto en bucle.
    c.anadir_tubo([(-0.125, -0.185, 1.20), (-0.132, -0.04, 1.44), (-0.125, 0.175, 1.18)],
                  [(0.024, 0.009)] * 3, [[("Pecho", 1.0)]] * 3, segmentos=6, mat_idx=MAT_PRENDA, referencia=Vector((0.0, -1.0, 0.0)))
    c.anadir_tubo([(0.22, 0.08, 0.92), (0.36, 0.02, 0.76), (0.32, -0.06, 0.56), (0.21, -0.15, 0.78)],
                  [(0.024, 0.009)] * 4, [[("Cadera", 1.0)]] * 4, segmentos=6, mat_idx=MAT_PRENDA, referencia=Vector((0.0, -1.0, 0.0)))

    # Cuello + cabeza angulosa + cabello recogido con coleta alta fluida + gafas de aro hueco con cinta (cero ojos de caracol!).
    anadir_cuello_estandar(c, 1.42, 1.54, 0.054, 0.048)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.02, perfil="anguloso")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=405)
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.105, 0.075)), (0.032, 0.032, 0.032), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=5, mat_idx=MAT_SECUNDARIA)
    c.anadir_tubo(
        [
            centro_cab + Vector((0.0, 0.10, 0.08)),
            centro_cab + Vector((0.02, 0.20, 0.12)),
            centro_cab + Vector((0.04, 0.28, 0.02)),
            centro_cab + Vector((0.05, 0.30, -0.14)),
        ],
        [(0.032, 0.024), (0.050, 0.034), (0.042, 0.028), (0.015, 0.010)],
        [[("Cabeza", 1.0)], [("Cabeza", 0.55), ("Pelo", 0.45)], [("Pelo", 1.0)], [("Pelo", 1.0)]],
        segmentos=8, mat_idx=MAT_OSCURO,
    )
    # Gafas de taller de aro hueco con banda elástica alrededor de la frente/sienes.
    c.anadir_gafas_aro(centro_cab, radios_cab, z_rel=0.68, y_rel=-0.92, radio_aro=0.028, mat_idx=MAT_OBJETO)
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.0, 0.008, 0.068)), "rx": 0.112, "ry": 0.126, "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.008, 0.088)), "rx": 0.112, "ry": 0.126, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OSCURO, tipo="simple")

    # Brazos con manga corta suave y manos grandes orgánicas de mecánica.
    anadir_brazo_organico(c, j, "D", 0.068, 0.054, 0.038, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.36, curva_mano=0.76)
    anadir_brazo_organico(c, j, "I", 0.068, 0.054, 0.038, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.34, curva_mano=0.38)

    # Objeto.D: Gran llave inglesa de boca abierta en C.
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    eje = Vector((-0.55, -0.68, 0.48)).normalized()
    lat = Vector((0.68, -0.55, 0.0)).normalized()
    p0 = o - eje * 0.14
    p1 = o + eje * 0.40
    c.anadir_tubo([p0, o, p1], [(0.022, 0.012), (0.023, 0.012), (0.024, 0.012)], [po] * 3, segmentos=6, mat_idx=MAT_OBJETO, referencia=lat)
    c.anadir_tubo(
        [p1, p1 + eje * 0.05 + lat * 0.085, p1 + eje * 0.15 + lat * 0.075],
        [(0.020, 0.014), (0.022, 0.014), (0.016, 0.012)], [po] * 3, segmentos=5, mat_idx=MAT_OBJETO,
    )
    c.anadir_tubo(
        [p1, p1 + eje * 0.05 - lat * 0.085, p1 + eje * 0.15 - lat * 0.075],
        [(0.020, 0.014), (0.022, 0.014), (0.016, 0.012)], [po] * 3, segmentos=5, mat_idx=MAT_OBJETO,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "QuienMantieneGrua")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
