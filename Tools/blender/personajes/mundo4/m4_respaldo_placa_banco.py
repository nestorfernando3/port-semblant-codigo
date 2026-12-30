"""
Respaldo de la placa (RespaldoPlacaBanco.fbx, idPersona: respaldo-placa-banco).
Mundo 4 · Umbral (respaldo de la placa oficial Banc N° 12).
Dibujos: City Lights (silueta estrecha rectilínea) y Muerte y mano (gesto de anotar).
Estatura ~1,78 m: empleado técnico estrecho, chaqueta ceñida de cuello alto con cinturón con hebilla
y faldón acampanado, peinado barrido atrás y portapapeles rectangular en mano izquierda.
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
    "z_cadera": 0.88,
    "z_columna": 1.07,
    "z_pecho": 1.26,
    "z_hombro": 1.43,
    "z_cuello": 1.49,
    "z_cabeza": 1.58,
    "z_coronilla": 1.78,
    "ancho_cadera": 0.114,
    "z_rodilla": 0.46,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.210,
    "largo_brazo": 0.29,
    "largo_antebrazo": 0.27,
    "largo_mano": 0.15,
    "con_objeto_i": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.67))
    radios_cab = (0.088, 0.106, 0.114)
    arm, j = crear_armadura_m4("RespaldoPlacaBanco", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("RespaldoPlacaBanco_Malla")

    # Pantalón recto muy estrecho y zapatos sobrios.
    c.anadir_pierna_canonica(j, "D", 0.074, 0.062, 0.050, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.056, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.074, 0.062, 0.050, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.056, altura_bota=0.11)

    # Chaqueta técnica ceñida con faldón corto acampanado suave (anillo intermedio en cadera), bolsillo de pecho y cuello alto.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.72), "rx": 0.252, "ry": 0.194, "rot": (0.03, 0.04, 0.0), "pliegues": (6, 0.045, 0.3),
         "pesos": [("Faldilla", 0.65), ("Cadera", 0.35)]},
        {"centro": (0.0, 0.00, 0.85), "rx": 0.228, "ry": 0.174, "pesos": [("Faldilla", 0.30), ("Cadera", 0.70)]},
        {"centro": (0.0, 0.00, 0.96), "rx": 0.176, "ry": 0.144, "pesos": [("Cadera", 0.45), ("Columna", 0.55)]},
        {"centro": (0.0, -0.01, 1.24), "rx": 0.206, "ry": 0.148, "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.01, 1.40), "rx": 0.196, "ry": 0.136, "pesos": [("Pecho", 0.88), ("Cuello", 0.12)]},
        {"centro": (0.0, -0.01, 1.49), "rx": 0.122, "ry": 0.106, "pesos": [("Pecho", 0.45), ("Cuello", 0.55)]},
        {"centro": (0.0, -0.01, 1.56), "rx": 0.102, "ry": 0.096, "pesos": [("Pecho", 0.25), ("Cuello", 0.75)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.003, semilla=409, fuerza_pliegues=1.08)

    c.anadir_cinturon_esculpido(0.96, 0.188, 0.156, alto=0.056,
                                pesos=[("Cadera", 0.5), ("Columna", 0.5)], mat_idx=MAT_OSCURO, mat_hebilla=MAT_OBJETO)
    c.anadir_bolsillo_plano((-0.092, -0.150, 1.22), 0.078, 0.088, 0.018, rot=(0.0, 0.0, -0.25),
                            pesos=[("Pecho", 0.8), ("Columna", 0.2)], mat_idx=MAT_PRENDA, con_solapa=True)

    # Cuello + cabeza angulosa + peinado barrido hacia atrás con onda limpia.
    anadir_cuello_estandar(c, 1.48, 1.59, 0.048, 0.043)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.0, perfil="anguloso")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="ladeado", sesgo_x=0.0, mat_idx=MAT_OSCURO, semilla=409)
    c.anadir_tubo(
        [
            centro_cab + Vector((0.0, -0.05, 0.106)),
            centro_cab + Vector((0.0,  0.04, 0.136)),
            centro_cab + Vector((0.0,  0.14, 0.132)),
        ],
        [(0.062, 0.026), (0.072, 0.036), (0.036, 0.022)],
        [[("Cabeza", 1.0)]] * 3, segmentos=7, mat_idx=MAT_OSCURO, referencia=Vector((0.0, 0.0, 1.0)),
    )

    # Brazos estrechos con hombros suaves y manos finas orgánicas.
    anadir_brazo_organico(c, j, "D", 0.056, 0.044, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.24, curva_mano=0.38)
    anadir_brazo_organico(c, j, "I", 0.056, 0.044, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.24, curva_mano=0.68)

    # Objeto.I: Gran portapapeles rectangular con pinza metálica.
    po = [("Objeto.I", 1.0)]
    o = j["agarre_i"] + Vector((0.03, -0.01, 0.02))
    c.anadir_loft([
        {"centro": o + Vector((0.0, 0.0, -0.22)), "rx": 0.195, "ry": 0.024, "rot": (0.08, -0.10, 0.08), "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.24)), "rx": 0.195, "ry": 0.024, "rot": (0.08, -0.10, 0.08), "pesos": po},
    ], segmentos=4, mat_idx=MAT_OBJETO, tipo="simple")
    c.anadir_loft([
        {"centro": o + Vector((0.0, -0.015, 0.22)), "rx": 0.075, "ry": 0.032, "pesos": po},
        {"centro": o + Vector((0.0, -0.015, 0.30)), "rx": 0.052, "ry": 0.024, "pesos": po},
    ], segmentos=6, mat_idx=MAT_OSCURO, tipo="simple")

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "RespaldoPlacaBanco")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
