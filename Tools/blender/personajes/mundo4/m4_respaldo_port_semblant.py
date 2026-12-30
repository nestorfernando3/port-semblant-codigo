"""
Respaldo de Port-Semblant (RespaldoPortSemblant.fbx, idPersona: respaldo-port-semblant).
Mundo 4 · Signo clave (respaldo del nombre oficial Port-Semblant).
Dibujos: City Lights (verticalidad urbana neta) e Is it gone (tira frontal y sobriedad).
Estatura ~1,84 m: hombre mayor delgado y anguloso, abrigo largo con solapas y caída amplia,
boina de lana drapeada ladeada, bufanda larga ondeando y tubo de planos.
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
    "z_cadera": 0.90,
    "z_columna": 1.09,
    "z_pecho": 1.28,
    "z_hombro": 1.46,
    "z_cuello": 1.52,
    "z_cabeza": 1.62,
    "z_coronilla": 1.84,
    "ancho_cadera": 0.120,
    "z_rodilla": 0.47,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.232,
    "largo_brazo": 0.30,
    "largo_antebrazo": 0.28,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.71))
    radios_cab = (0.092, 0.112, 0.118)
    arm, j = crear_armadura_m4("RespaldoPortSemblant", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("RespaldoPortSemblant_Malla")

    # Piernas delgadas en pantalón estrecho y zapatos alargados.
    c.anadir_pierna_canonica(j, "D", 0.078, 0.066, 0.052, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.058, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.078, 0.066, 0.052, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.058, altura_bota=0.11)

    # Abrigo largo hasta media pantorrilla con vuelo asimétrico marcado y seguimiento de muslos.
    c.anadir_loft([
        {"centro": (0.02, 0.02, 0.44), "rx": 0.282, "ry": 0.205, "rot": (0.06, -0.12, 0.0), "pliegues": (6, 0.055, 0.2),
         "pesos": [("Faldilla", 0.76), ("Cadera", 0.24)]},
        {"centro": (0.01, 0.01, 0.74), "rx": 0.248, "ry": 0.180, "pesos": [("Faldilla", 0.35), ("Cadera", 0.65)]},
        {"centro": (0.0, 0.00, 1.04), "rx": 0.212, "ry": 0.160, "pesos": [("Cadera", 0.40), ("Columna", 0.60)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.220, "ry": 0.160, "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.01, 1.44), "rx": 0.216, "ry": 0.146, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.53), "rx": 0.128, "ry": 0.112, "pesos": [("Pecho", 0.60), ("Cuello", 0.40)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=403,
       fuerza_pliegues=1.26, abertura_frente=0.14)

    c.anadir_solapas_abrigo(1.30, 1.52, 0.156, ancho=0.102, prof_v=0.22, mat_idx=MAT_PRENDA, mat_camisa=None)
    # Bufanda larga rodeando el cuello con elegancia y cola cayendo libre al costado izquierdo (+X), sin rozar la solapa derecha.
    c.anadir_tubo(
        [(0.23, -0.11, 0.84), (0.17, -0.200, 1.14), (0.09, -0.195, 1.45), (0.04, -0.155, 1.52), (-0.07, 0.085, 1.53), (-0.05, -0.125, 1.52)],
        [(0.048, 0.016), (0.046, 0.016), (0.042, 0.016), (0.040, 0.016), (0.042, 0.018), (0.032, 0.014)],
        [[("Faldilla", 0.7), ("Cadera", 0.3)], [("Columna", 0.7), ("Cadera", 0.3)], [("Pecho", 1.0)], [("Pecho", 0.7), ("Cuello", 0.3)], [("Pecho", 0.6), ("Cuello", 0.4)], [("Pecho", 0.7), ("Cuello", 0.3)]],
        segmentos=6, mat_idx=MAT_SECUNDARIA, referencia=Vector((0.0, -1.0, 0.0)),
    )

    # Cuello + cabeza mayor angulosa + pelo corto bajo boina de lana blanda bien asentada (cero disco plano).
    anadir_cuello_estandar(c, 1.50, 1.62, 0.052, 0.046)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.02, perfil="mayor")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="ralo_mayor", mat_idx=MAT_SECUNDARIA, semilla=403)
    c.anadir_loft([
        {"centro": centro_cab + Vector(( 0.000, 0.004, 0.048)), "rx": 0.106, "ry": 0.122, "rot": (0.04, 0.22, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((-0.026, 0.008, 0.088)), "rx": 0.156, "ry": 0.158, "rot": (0.06, 0.28, 0.0), "pliegues": (6, 0.035, 0.4), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((-0.048, 0.012, 0.124)), "rx": 0.144, "ry": 0.146, "rot": (0.08, 0.30, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((-0.042, 0.012, 0.148)), "rx": 0.086, "ry": 0.092, "rot": (0.08, 0.30, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((-0.035, 0.012, 0.168)), "rx": 0.014, "ry": 0.014, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OSCURO, tipo="simple")

    # Brazos en manga sobria con hombros suaves y manos largas orgánicas.
    anadir_brazo_organico(c, j, "D", 0.060, 0.048, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.28, curva_mano=0.72)
    anadir_brazo_organico(c, j, "I", 0.060, 0.048, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.30, curva_mano=0.28)

    # Objeto.D: Tubo/rollo largo de planos de arquitectura.
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    eje = Vector((-0.42, -0.52, 0.74)).normalized()
    p0 = o - eje * 0.26
    p1 = o + eje * 0.42
    c.anadir_tubo([p0, o, p1], [0.042, 0.043, 0.044], [po] * 3, segmentos=9, mat_idx=MAT_OBJETO)
    c.anadir_tubo([p0 - eje * 0.03, p0 + eje * 0.03], [0.046, 0.046], [po] * 2, segmentos=9, mat_idx=MAT_OSCURO)
    c.anadir_tubo([p1 - eje * 0.03, p1 + eje * 0.03], [0.048, 0.048], [po] * 2, segmentos=9, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "RespaldoPortSemblant")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
