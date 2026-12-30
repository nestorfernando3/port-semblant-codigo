"""
Quien vende hielo (QuienVendeHielo.fbx).
Referencia: «Muerte y mano» (guantes gruesos grandes), «Is it gone» (cuello largo y cabeza ladeada)
y «Luna y paraguas» (silueta vertical definida por el objeto). Estatura ~1,90 m.
Chaleco acolchado de cámara fría con bafles y bolsillos, gorra con visera larga, tenazas con hielo.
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
    "z_cadera": 0.94,
    "z_columna": 1.14,
    "z_pecho": 1.35,
    "z_hombro": 1.52,
    "z_cuello": 1.57,
    "z_cabeza": 1.665,
    "z_coronilla": 1.875,
    "ancho_cadera": 0.138,
    "z_rodilla": 0.50,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.265,
    "largo_brazo": 0.32,
    "largo_antebrazo": 0.29,
    "largo_mano": 0.17,
    "con_objeto_d": True,
}


def construir():
    limpiar_escena()
    arm, j = crear_armadura_canonica("QuienVendeHielo", MEDIDAS)
    c = ConstructorMalla("QuienVendeHielo_Malla")

    # Piernas largas en pantalón de lona y botas pesadas de cámara fría.
    c.anadir_pierna_canonica(j, "D", 0.100, 0.084, 0.070, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.075, altura_bota=0.18)
    c.anadir_pierna_canonica(j, "I", 0.100, 0.084, 0.070, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.075, altura_bota=0.18)

    # Sudadera térmica asomando bajo el chaleco con caída orgánica y sesgada.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.85), "rx": 0.224, "ry": 0.172, "rot": (0.06, -0.12, 0.0), "pliegues": (5, 0.055, 0.2),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.04), "rx": 0.212, "ry": 0.162,
         "pesos": [("Cadera", 0.35), ("Columna", 0.65)]},
    ], segmentos=18, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False, fuerza_pliegues=1.05)

    # Chaleco acolchado térmico con costuras horizontales suaves y hombros redondeados sin caja.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.94), "rx": 0.236, "ry": 0.182, "rot": (0.04, -0.09, 0.0), "pliegues": (5, 0.04, 0.1),
         "pesos": [("Cadera", 0.72), ("Columna", 0.28)]},
        {"centro": (0.0, 0.00, 1.08), "rx": 0.258, "ry": 0.200,
         "pesos": [("Cadera", 0.22), ("Columna", 0.78)]},
        {"centro": (0.0, 0.00, 1.15), "rx": 0.246, "ry": 0.192,  # costura horizontal de acolchado
         "pesos": [("Columna", 0.72), ("Pecho", 0.28)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.274, "ry": 0.206,
         "pesos": [("Columna", 0.28), ("Pecho", 0.72)]},
        {"centro": (0.0, -0.01, 1.36), "rx": 0.262, "ry": 0.195,  # segunda costura horizontal
         "pesos": [("Pecho", 0.90), ("Columna", 0.10)]},
        {"centro": (0.0, -0.01, 1.46), "rx": 0.256, "ry": 0.184, "rot": (0.0, -0.05, 0.0),
         "pesos": [("Pecho", 0.96), ("Cuello", 0.04)]},
        {"centro": (0.0, -0.01, 1.54), "rx": 0.192, "ry": 0.148,
         "pesos": [("Pecho", 0.80), ("Cuello", 0.20)]},
        {"centro": (0.0, 0.00, 1.60), "rx": 0.128, "ry": 0.118,
         "pesos": [("Pecho", 0.50), ("Cuello", 0.50)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=41, fuerza_pliegues=0.88)

    # Cremallera frontal orgullosa siguiendo el perfil real del chaleco + dos bolsillos calientamanos planos.
    c.anadir_tubo(
        [(0.0, -0.214, 0.96), (0.0, -0.236, 1.12), (0.0, -0.244, 1.30), (0.0, -0.224, 1.46), (0.0, -0.172, 1.56)],
        [(0.014, 0.009)] * 5,
        [[("Cadera", 0.6), ("Columna", 0.4)], [("Columna", 0.8), ("Cadera", 0.2)], [("Columna", 0.3), ("Pecho", 0.7)], [("Pecho", 1.0)], [("Pecho", 0.8), ("Cuello", 0.2)]],
        segmentos=5, mat_idx=MAT_OSCURO, referencia=Vector((0.0, -1.0, 0.0)),
    )
    c.anadir_bolsillo_plano((-0.145, -0.172, 1.07), 0.100, 0.110, 0.020, rot=(0.0, 0.0, -0.42),
                            pesos=[("Columna", 0.75), ("Cadera", 0.25)], mat_idx=MAT_PRENDA, con_solapa=True)
    c.anadir_bolsillo_plano((0.145, -0.172, 1.07), 0.100, 0.110, 0.020, rot=(0.0, 0.0, 0.42),
                            pesos=[("Columna", 0.75), ("Cadera", 0.25)], mat_idx=MAT_PRENDA, con_solapa=True)

    # Cuello esculpido + cabeza angulosa + gorra con banda y visera curva despejando cejas y ojos.
    c.anadir_cuello_esculpido(1.55, 1.675, 0.062, 0.055, y_base=-0.010, y_top=-0.030, ancho_clavicula=0.098)
    centro_cab = Vector((0.0, -0.036, 1.755))
    radios_cab = (0.098, 0.114, 0.120)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.04, perfil="anguloso",
    )
    # Pelo corto en la nuca bajo la gorra.
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.068, -0.030)), (0.082, 0.056, 0.060), rot=(-0.20, 0.0, 0.0),
                    pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=5, mat_idx=MAT_OSCURO)
    # Copa estructurada de gorra + banda + visera larga ligeramente arqueada sobre la frente.
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.00, 0.006, 0.056)), "rx": 0.104, "ry": 0.122, "rot": (0.04, -0.05, -0.22), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.00, 0.010, 0.096)), "rx": 0.100, "ry": 0.116, "rot": (0.04, -0.05, -0.22), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.00, 0.014, 0.130)), "rx": 0.058, "ry": 0.068, "rot": (0.04, -0.05, -0.22), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OSCURO, cerrar_abajo=True, cerrar_arriba=True, tipo="simple")
    c.anadir_loft([
        {"centro": centro_cab + Vector((-0.02, -0.100, 0.058)), "rx": 0.090, "ry": 0.019, "rot": (0.14, -0.05, -0.24), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((-0.05, -0.170, 0.050)), "rx": 0.080, "ry": 0.015, "rot": (0.18, -0.05, -0.24), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((-0.07, -0.232, 0.036)), "rx": 0.064, "ry": 0.011, "rot": (0.20, -0.05, -0.24), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=8, mat_idx=MAT_OSCURO, tipo="simple")

    # Brazos con mangas térmicas (secundaria) y guantes gruesos grandes («Muerte y mano»).
    c.anadir_brazo_canonico(j, "D", 0.072, 0.056, 0.046, MAT_SECUNDARIA, MAT_SECUNDARIA, MAT_OSCURO, manga_corta=False, escala_mano=1.42, curva_mano=0.76, puño_ancho=1.18)
    c.anadir_brazo_canonico(j, "I", 0.072, 0.056, 0.046, MAT_SECUNDARIA, MAT_SECUNDARIA, MAT_OSCURO, manga_corta=False, escala_mano=1.44, curva_mano=0.45, puño_ancho=1.18)

    # Objeto de oficio en Objeto.D: tenazas gruesas de hierro mordiendo un bloque angular de hielo.
    pesos_o = [("Objeto.D", 1.0)]
    piv = j["dedos_d"] + Vector((-0.04, -0.05, -0.08))
    c.anadir_tubo([j["dedos_d"], piv], [0.020, 0.026], [pesos_o] * 2, segmentos=6, mat_idx=MAT_OSCURO)
    ang_t = math.radians(24.0)
    ca, sa = math.cos(ang_t), math.sin(ang_t)
    def r_t(dx, dy, dz):
        return piv + Vector((dx * ca - dy * sa, dx * sa + dy * ca, dz))

    c.anadir_tubo(
        [piv, r_t(-0.22, 0.0, -0.11), r_t(-0.24, 0.0, -0.32), r_t(-0.13, 0.0, -0.38)],
        [0.025, 0.024, 0.022, 0.017], [pesos_o] * 4, segmentos=6, mat_idx=MAT_OSCURO,
    )
    c.anadir_tubo(
        [piv, r_t(0.22, 0.0, -0.11), r_t(0.24, 0.0, -0.32), r_t(0.13, 0.0, -0.38)],
        [0.025, 0.024, 0.022, 0.017], [pesos_o] * 4, segmentos=6, mat_idx=MAT_OSCURO,
    )
    bloque_c = r_t(0.0, 0.0, -0.32)
    rot_b = (0.06, 0.10, ang_t + 0.30)
    c.anadir_loft([
        {"centro": bloque_c + Vector((0.0, 0.0, -0.165)), "rx": 0.185, "ry": 0.155, "rot": rot_b, "pesos": pesos_o},
        {"centro": bloque_c + Vector((0.01, 0.0, 0.0)), "rx": 0.195, "ry": 0.165, "rot": rot_b, "pesos": pesos_o},
        {"centro": bloque_c + Vector((-0.01, 0.0, 0.165)), "rx": 0.175, "ry": 0.145, "rot": rot_b, "pesos": pesos_o},
    ], segmentos=4, mat_idx=MAT_OBJETO, cerrar_abajo=True, cerrar_arriba=True)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.abspath(os.path.join(DIR_ACTUAL, "..", "..", "..", "Assets", "PortSemblant", "Personajes", "QuienVendeHielo.fbx"))
    exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
