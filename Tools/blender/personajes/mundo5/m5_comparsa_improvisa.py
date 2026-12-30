"""
Tamborero agachado (ComparsaImprovisa.fbx, idPersona: comparsa-improvisa).
Mundo 5 · Desarrollo (folleto del carnaval, protagonista de improvisación).
Dibujos: Baile (cuerpo en resorte doblado) y Muerte y mano (dos palmas grandes libres).
Estatura ~1,58 m: complexión compacta y elástica, chaleco de trabajo abierto de faldones volados
orgullosamente por fuera de la camiseta (cero intersección), correa de tambor suelta,
cabeza despejada con ApoyoMascara (SIN máscara modelada) y dos manos grandes expresivas.
"""

import os
import sys
from mathutils import Vector

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun_m5 import (
    ConstructorMalla, limpiar_escena, crear_armadura_m5, vincular_armadura,
    exportar_personaje_m5, anadir_cuello_estandar, anadir_cabeza_estandar,
    anadir_brazo_organico,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.74,
    "z_columna": 0.92,
    "z_pecho": 1.10,
    "z_hombro": 1.26,
    "z_cuello": 1.32,
    "z_cabeza": 1.40,
    "z_coronilla": 1.58,
    "ancho_cadera": 0.148,
    "z_rodilla": 0.41,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.236,
    "largo_brazo": 0.27,
    "largo_antebrazo": 0.25,
    "largo_mano": 0.16,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.48))
    radios_cab = (0.096, 0.106, 0.108)
    arm, j = crear_armadura_m5("ComparsaImprovisa", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("ComparsaImprovisa_Malla")

    # Pantalón holgado de trabajo con puño ceñido y zapatillas ligeras.
    c.anadir_pierna_canonica(j, "D", 0.102, 0.094, 0.054, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.064, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.102, 0.094, 0.054, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.064, altura_bota=0.10)

    # Camiseta interior ajustada de hombros redondeados y perfil limpio (sin colisión con el chaleco).
    c.anadir_loft([
        {"centro": (0.0, 0.0, 0.72), "rx": 0.190, "ry": 0.150, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.0, 1.00), "rx": 0.198, "ry": 0.155, "pesos": [("Columna", 0.60), ("Pecho", 0.40)]},
        {"centro": (0.0, -0.01, 1.22), "rx": 0.214, "ry": 0.158, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.32), "rx": 0.118, "ry": 0.104, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=18, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False, tipo="simple")

    # Espalda del chaleco + dos paneles delanteros abiertos que vuelan claramente POR FUERA de la camiseta (+2,5 cm).
    c.anadir_loft([
        {"centro": (0.0, 0.080, 0.64), "rx": 0.240, "ry": 0.110, "rot": (0.14, 0.04, 0.0), "pliegues": (5, 0.06, 0.3),
         "pesos": [("Faldilla", 0.65), ("Cadera", 0.35)]},
        {"centro": (0.0, 0.055, 0.98), "rx": 0.232, "ry": 0.130, "pesos": [("Columna", 0.55), ("Pecho", 0.45)]},
        {"centro": (0.0, 0.020, 1.24), "rx": 0.236, "ry": 0.158, "pesos": [("Pecho", 1.0)]},
        {"centro": (0.0, 0.005, 1.32), "rx": 0.140, "ry": 0.116, "pesos": [("Pecho", 0.60), ("Cuello", 0.40)]},
    ], segmentos=16, mat_idx=MAT_PRENDA, cerrar_abajo=False, tipo="simple")
    # Faldón derecho (-X) naciendo suave en el hombro y volando amplio en diagonal por fuera de la camiseta.
    c.anadir_tubo(
        [(-0.115, -0.095, 1.30), (-0.135, -0.175, 1.18), (-0.175, -0.185, 0.98), (-0.24, -0.145, 0.76), (-0.30, -0.095, 0.56)],
        [(0.044, 0.014), (0.080, 0.018), (0.098, 0.018), (0.116, 0.018), (0.125, 0.016)],
        [[("Pecho", 0.85), ("Cuello", 0.15)], [("Pecho", 1.0)], [("Columna", 0.6), ("Pecho", 0.4)], [("Cadera", 0.5), ("Faldilla", 0.5)], [("Faldilla", 0.85), ("Cadera", 0.15)]],
        segmentos=8, mat_idx=MAT_PRENDA, referencia=Vector((0.0, -1.0, 0.0)),
    )
    # Faldón izquierdo (+X) naciendo suave en el hombro y abierto más corto en asimetría viva.
    c.anadir_tubo(
        [(0.115, -0.095, 1.30), (0.135, -0.175, 1.18), (0.165, -0.185, 1.00), (0.21, -0.150, 0.80), (0.25, -0.115, 0.66)],
        [(0.044, 0.014), (0.080, 0.018), (0.092, 0.018), (0.104, 0.018), (0.108, 0.016)],
        [[("Pecho", 0.85), ("Cuello", 0.15)], [("Pecho", 1.0)], [("Columna", 0.5), ("Pecho", 0.5)], [("Cadera", 0.55), ("Faldilla", 0.45)], [("Faldilla", 0.75), ("Cadera", 0.25)]],
        segmentos=8, mat_idx=MAT_PRENDA, referencia=Vector((0.0, -1.0, 0.0)),
    )

    # Correa larga de tambor claramente orgullosa por fuera del chaleco y camiseta.
    c.anadir_tubo(
        [(0.145, -0.125, 1.31), (0.165, -0.218, 1.16), (0.03, -0.238, 0.94), (-0.27, -0.215, 0.60), (-0.39, -0.02, 0.48), (-0.30, 0.20, 0.78), (0.14, 0.195, 1.28)],
        [(0.026, 0.010)] * 7,
        [[("Pecho", 1)], [("Pecho", 1)], [("Columna", 1)], [("Faldilla", 0.7), ("Cadera", 0.3)], [("Faldilla", 1)], [("Columna", 1)], [("Pecho", 1)]],
        segmentos=6, mat_idx=MAT_OBJETO, referencia=Vector((0.0, -1.0, 0.0)),
    )

    # Cuello + cabeza joven despejada con pelo recogido pegado atrás (frente 100% libre para ApoyoMascara, SIN máscara!).
    anadir_cuello_estandar(c, 1.30, 1.40, 0.052, 0.046)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.0, perfil="joven")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=505)

    # Brazos descubiertos de manga corta con hombros suaves y DOS MANOS GRANDES orgánicas.
    anadir_brazo_organico(c, j, "D", 0.066, 0.052, 0.038, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.45, curva_mano=0.28)
    anadir_brazo_organico(c, j, "I", 0.066, 0.052, 0.038, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.45, curva_mano=0.32)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "ComparsaImprovisa")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
