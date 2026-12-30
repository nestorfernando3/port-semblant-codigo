"""
Lector del pórtico (AmbienteLectorBib.fbx, idPersona: ambiente-lector-bib).
Mundo 4 · Ambiente (junto al pórtico de la Biblioteca de Hierro).
Dibujos: Is it gone (hombros caídos envueltos) y Staring at the woods (cabello cubriendo la nuca).
Estatura ~1,64 m: joven estudiante de jersey oversize de hombros caídos sobre piernas finas,
bolso mensajero plano cruzado a la cadera, media melena rizada abierta y libro abierto en mano izquierda.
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
    "z_pecho": 1.15,
    "z_hombro": 1.30,
    "z_cuello": 1.36,
    "z_cabeza": 1.44,
    "z_coronilla": 1.64,
    "ancho_cadera": 0.118,
    "z_rodilla": 0.42,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.255,
    "largo_brazo": 0.27,
    "largo_antebrazo": 0.25,
    "largo_mano": 0.14,
    "con_objeto_i": True,
    "con_pelo": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.53))
    radios_cab = (0.094, 0.104, 0.110)
    arm, j = crear_armadura_m4("AmbienteLectorBib", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("AmbienteLectorBib_Malla")

    # Piernas muy finas contrastando con el jersey enorme.
    c.anadir_pierna_canonica(j, "D", 0.068, 0.056, 0.046, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.058, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.068, 0.056, 0.046, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.058, altura_bota=0.11)

    # Jersey oversize abolsado de hombros suavemente caídos con pliegues blandos y cuello redondo de punto.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.64), "rx": 0.272, "ry": 0.212, "rot": (0.05, -0.07, 0.0), "pliegues": (6, 0.06, 0.3),
         "pesos": [("Cadera", 0.90), ("Columna", 0.10)]},
        {"centro": (0.0, 0.00, 0.92), "rx": 0.290, "ry": 0.222, "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.01, 1.18), "rx": 0.282, "ry": 0.210, "pesos": [("Columna", 0.20), ("Pecho", 0.80)]},
        {"centro": (0.0, -0.01, 1.30), "rx": 0.238, "ry": 0.174, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.39), "rx": 0.128, "ry": 0.118, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.006, semilla=416, fuerza_pliegues=1.22)
    # Cuello redondo acanalado del jersey.
    c.anadir_loft([
        {"centro": (0.0, -0.01, 1.375), "rx": 0.116, "ry": 0.108, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
        {"centro": (0.0, -0.01, 1.408), "rx": 0.108, "ry": 0.102, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, tipo="simple")

    # Bolso mensajero cuadrado plano con solapa y correa orgullosa (+3 cm sobre el suéter).
    c.anadir_tubo(
        [(0.16, -0.198, 1.33), (0.02, -0.280, 1.08), (-0.28, -0.155, 0.76), (-0.34, 0.12, 0.72), (-0.22, 0.258, 0.96), (0.14, 0.222, 1.32)],
        [(0.020, 0.009)] * 6,
        [[("Pecho", 1)], [("Columna", 1)], [("Cadera", 1)], [("Cadera", 1)], [("Columna", 1)], [("Pecho", 1)]],
        segmentos=6, mat_idx=MAT_OSCURO, referencia=Vector((0.0, -1.0, 0.0)),
    )
    c.anadir_loft([
        {"centro": (-0.34, 0.12, 0.44), "rx": 0.078, "ry": 0.168, "rot": (0.06, -0.16, 0.14), "pesos": [("Cadera", 1.0)]},
        {"centro": (-0.31, 0.12, 0.74), "rx": 0.076, "ry": 0.162, "rot": (0.06, -0.16, 0.14), "pesos": [("Cadera", 1.0)]},
    ], segmentos=8, mat_idx=MAT_OSCURO, tipo="simple")

    # Cuello + cabeza joven + media melena rizada ABIERTA al rostro (sustituye casco cerrado).
    anadir_cuello_estandar(c, 1.35, 1.45, 0.050, 0.045)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=0.98, perfil="joven")
    c.anadir_cabello_abierto(
        centro_cab, radios_cab, z_fin=1.41, rx_bajo=0.168, ry_bajo=0.132,
        sesgo_x=0.022, pesos_bajo=[("Pelo", 0.55), ("Cabeza", 0.45)], hueso_pelo="Pelo", mat_idx=MAT_OSCURO, semilla=46,
    )

    # Brazos con mangas largas muy holgadas suaves y manos orgánicas.
    anadir_brazo_organico(c, j, "D", 0.076, 0.068, 0.046, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.24, curva_mano=0.38, puño_ancho=1.28)
    anadir_brazo_organico(c, j, "I", 0.076, 0.068, 0.046, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.24, curva_mano=0.58, puño_ancho=1.28)

    # Objeto.I: Libro abierto en V.
    po = [("Objeto.I", 1.0)]
    o = j["dedos_i"] + Vector((0.04, -0.05, 0.04))
    for signo, ang in ((-1.0, 0.42), (1.0, -0.42)):
        c.anadir_loft([
            {"centro": o + Vector((signo * 0.01, 0.0, 0.0)), "rx": 0.016, "ry": 0.135, "rot": (0.18, ang, 0.0), "pesos": po},
            {"centro": o + Vector((signo * 0.16, 0.0, 0.06)), "rx": 0.014, "ry": 0.135, "rot": (0.18, ang, 0.0), "pesos": po},
        ], segmentos=6, mat_idx=MAT_OBJETO, tipo="simple")

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "AmbienteLectorBib")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
