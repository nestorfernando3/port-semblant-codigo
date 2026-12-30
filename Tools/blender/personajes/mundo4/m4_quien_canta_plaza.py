"""
Quien canta en la plaza (QuienCantaPlaza.fbx, idPersona: quien-canta-plaza).
Mundo 4 · Signo clave (Uso 2: plaza, canta y pinta el nombre en el suelo).
Dibujos: Baile (cuerpo expansivo que gesticula entero) y Girasol (corona radial de cabello).
Estatura ~1,66 m: cuerpo robusto y ágil, gran corona asimétrica de cabello rizado (rostro despejado),
paño contemporáneo echado sobre un hombro y brocha ancha de mango largo.
"""

import math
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
    "z_hombro": 1.30,
    "z_cuello": 1.36,
    "z_cabeza": 1.44,
    "z_coronilla": 1.66,
    "ancho_cadera": 0.155,
    "z_rodilla": 0.43,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.255,
    "largo_brazo": 0.28,
    "largo_antebrazo": 0.25,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_pelo": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.04, 1.53))
    radios_cab = (0.104, 0.112, 0.116)
    arm, j = crear_armadura_m4("QuienCantaPlaza", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienCantaPlaza_Malla")

    # Pantalón ancho de trabajo remangado y botas bajas firmes.
    c.anadir_pierna_canonica(j, "D", 0.112, 0.102, 0.070, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.068, altura_bota=0.12)
    c.anadir_pierna_canonica(j, "I", 0.112, 0.102, 0.070, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.068, altura_bota=0.12)

    # Camisa amplia de trabajo con pliegues vivos, cuello abierto y vuelo corto sesgado.
    c.anadir_loft([
        {"centro": (0.00, 0.01, 0.66), "rx": 0.290, "ry": 0.220, "rot": (0.06, -0.12, 0.0), "pliegues": (6, 0.065, 0.4),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.00, 0.00, 0.92), "rx": 0.255, "ry": 0.200, "pesos": [("Cadera", 0.35), ("Columna", 0.65)]},
        {"centro": (0.00, -0.01, 1.14), "rx": 0.262, "ry": 0.194, "pesos": [("Columna", 0.30), ("Pecho", 0.70)]},
        {"centro": (0.00, -0.01, 1.28), "rx": 0.220, "ry": 0.164, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.00, -0.01, 1.37), "rx": 0.132, "ry": 0.118, "pesos": [("Pecho", 0.60), ("Cuello", 0.40)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=402, fuerza_pliegues=1.24)
    c.anadir_cuello_camisa(1.36, 0.132, 0.116, mat_idx=MAT_PRENDA, abierto=True)

    # Estola de algodón orgullosa sobre el hombro izquierdo (+X) con caída fluida.
    c.anadir_loft([
        {"centro": (0.14, -0.255, 0.80), "rx": 0.095, "ry": 0.024, "rot": (0.14, -0.20, 0.10), "pliegues": (4, 0.08, 0.3), "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.16, -0.215, 1.10), "rx": 0.115, "ry": 0.030, "rot": (0.06, -0.12, 0.08), "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.15,  0.000, 1.35), "rx": 0.128, "ry": 0.095, "rot": (0.0, -0.08, 0.0), "pesos": [("Pecho", 1.0)]},
        {"centro": (0.14,  0.245, 1.04), "rx": 0.135, "ry": 0.032, "rot": (-0.18, 0.14, 0.0), "pliegues": (4, 0.08, 0.8), "pesos": [("Pecho", 0.5), ("Columna", 0.5)]},
        {"centro": (0.18,  0.320, 0.68), "rx": 0.075, "ry": 0.020, "rot": (-0.28, 0.22, 0.0), "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
    ], segmentos=10, mat_idx=MAT_OBJETO, cerrar_abajo=True, cerrar_arriba=True, tipo="simple")

    # Cuello firme + cabeza robusta + gran corona radial de cabello rizado (Girasol, con frente y cara limpios).
    anadir_cuello_estandar(c, 1.33, 1.44, 0.060, 0.054)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="ancho", escala_rostro=1.04, perfil="robusto")

    def def_afro(lx, ly, lz, th, ph):
        onda = 1.0 + 0.11 * math.sin(th * 7.0 + ph * 3.0) + 0.07 * math.cos(th * 5.0 - ph * 4.0)
        # Empuja suavemente hacia atrás el frente bajo para jamás morder la cara ni las mejillas.
        if ly < -0.04 and lz < 0.05:
            ly = max(ly, -0.08)
        return lx * onda, ly * onda, lz * onda
    c.anadir_ovoide(
        centro_cab + Vector((0.02, 0.068, 0.075)), (0.218, 0.190, 0.185),
        rot=(-0.14, 0.10, 0.0), pesos=[("Cabeza", 0.78), ("Pelo", 0.22)],
        seg_u=16, seg_v=11, mat_idx=MAT_OSCURO, deformar=def_afro, ruido=0.008, semilla=42,
    )

    # Brazos con mangas arremangadas suaves y manos grandes expresivas.
    anadir_brazo_organico(c, j, "D", 0.074, 0.056, 0.040, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.68, puño_ancho=1.18)
    anadir_brazo_organico(c, j, "I", 0.074, 0.056, 0.040, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.42, curva_mano=0.24, puño_ancho=1.18)

    # Objeto.D: Brocha ancha de encalar de mango grueso.
    po = [("Objeto.D", 1.0)]
    p_m = j["agarre_d"]
    eje = Vector((-0.24, -0.34, -0.91)).normalized()
    c.anadir_tubo([p_m - eje * 0.14, p_m, p_m + eje * 0.34], [0.028, 0.026, 0.024], [po] * 3, segmentos=7, mat_idx=MAT_OSCURO)
    p_cabeza = p_m + eje * 0.39
    c.anadir_loft([
        {"centro": p_cabeza - eje * 0.04, "rx": 0.115, "ry": 0.038, "rot": (0.20, -0.22, 0.0), "pesos": po},
        {"centro": p_cabeza + eje * 0.04, "rx": 0.128, "ry": 0.042, "rot": (0.20, -0.22, 0.0), "pesos": po},
    ], segmentos=6, mat_idx=MAT_OSCURO, tipo="simple")
    c.anadir_loft([
        {"centro": p_cabeza + eje * 0.04, "rx": 0.126, "ry": 0.036, "rot": (0.20, -0.22, 0.0), "pesos": po},
        {"centro": p_cabeza + eje * 0.18, "rx": 0.158, "ry": 0.028, "rot": (0.20, -0.22, 0.0), "pliegues": (6, 0.09, 0.2), "pesos": po},
    ], segmentos=8, mat_idx=MAT_OBJETO, tipo="simple")

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "QuienCantaPlaza")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
