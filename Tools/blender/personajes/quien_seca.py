"""
Quien seca el pescado (QuienSeca.fbx).
Referencia principal: «Is it gone» (abrigo-campana de hombros caídos, cuello largo, cabeza ladeada)
y «Muerte y mano» (manos grandes expresivas). Estatura ~2,00 m.
"""

import math
import os
import sys
from mathutils import Vector, Euler

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun import (
    ConstructorMalla, limpiar_escena, crear_armadura_canonica, vincular_armadura, exportar_fbx,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.96,
    "z_columna": 1.15,
    "z_pecho": 1.36,
    "z_hombro": 1.54,
    "z_cuello": 1.60,
    "z_cabeza": 1.685,
    "z_coronilla": 1.915,
    "ancho_cadera": 0.125,
    "z_rodilla": 0.50,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.225,
    "largo_brazo": 0.34,
    "largo_antebrazo": 0.31,
    "largo_mano": 0.17,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def anadir_pez_seco(c, origen, largo=0.40, ancho=0.098, giro_z=0.0):
    """Pescado abierto colgado de la cola por un cordel: legible a 15 m."""
    o = Vector(origen)
    m = Euler((0.04, 0.0, giro_z), "XYZ").to_matrix()
    pesos = [("Objeto.D", 1.0)]
    p_cuerda = o + m @ Vector((0.0, 0.0, -0.055))
    p_nudo = p_cuerda + m @ Vector((0.0, 0.0, -0.048))
    c.anadir_tubo([o, p_cuerda], [0.007, 0.007], [pesos] * 2, segmentos=5, mat_idx=MAT_TINTA)
    c.anadir_tubo([p_nudo, p_cuerda + m @ Vector((-ancho * 0.78, 0.0, 0.015))], [0.016, 0.009], [pesos] * 2, segmentos=5, mat_idx=MAT_OBJETO)
    c.anadir_tubo([p_nudo, p_cuerda + m @ Vector((ancho * 0.78, 0.0, 0.015))], [0.016, 0.009], [pesos] * 2, segmentos=5, mat_idx=MAT_OBJETO)
    anillos = [
        {"centro": p_nudo, "rx": ancho * 0.24, "ry": 0.018, "rot": (0.04, 0.0, giro_z), "pesos": pesos},
        {"centro": p_nudo + m @ Vector((0, 0, -largo * 0.30)), "rx": ancho * 0.86, "ry": 0.026, "rot": (0.04, 0.0, giro_z), "pesos": pesos},
        {"centro": p_nudo + m @ Vector((0, 0, -largo * 0.62)), "rx": ancho * 1.00, "ry": 0.028, "rot": (0.04, 0.0, giro_z), "pesos": pesos},
        {"centro": p_nudo + m @ Vector((0, 0, -largo * 0.88)), "rx": ancho * 0.56, "ry": 0.022, "rot": (0.04, 0.0, giro_z), "pesos": pesos},
        {"centro": p_nudo + m @ Vector((0, 0, -largo)), "rx": ancho * 0.14, "ry": 0.014, "rot": (0.04, 0.0, giro_z), "pesos": pesos},
    ]
    c.anadir_loft(anillos, segmentos=8, mat_idx=MAT_OBJETO)


def construir():
    limpiar_escena()
    arm, j = crear_armadura_canonica("QuienSeca", MEDIDAS)
    c = ConstructorMalla("QuienSeca_Malla")

    # Piernas largas y enjutas con pantalones de trabajo que quedan holgadamente dentro del gabán.
    c.anadir_pierna_canonica(j, "D", 0.080, 0.066, 0.054, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.062, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.080, 0.066, 0.054, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.062, altura_bota=0.14)

    # Gabán largo de trabajo en campana («Is it gone»): hombros caídos suaves, cintura marcada,
    # abertura delantera limpia sin colisión interior y caída amplia que acompaña la zancada.
    c.anadir_loft([
        {"centro": (0.01, 0.02, 0.44), "rx": 0.305, "ry": 0.235, "rot": (0.07, -0.15, 0.0), "pliegues": (6, 0.065, 0.6),
         "pesos": [("Faldilla", 0.72), ("Cadera", 0.28)]},
        {"centro": (0.01, 0.01, 0.72), "rx": 0.258, "ry": 0.200, "rot": (0.04, -0.09, 0.0), "pliegues": (5, 0.045, 0.4),
         "pesos": [("Faldilla", 0.42), ("Cadera", 0.58)]},
        {"centro": (0.00, 0.00, 0.98), "rx": 0.212, "ry": 0.168,
         "pesos": [("Cadera", 0.55), ("Columna", 0.45)]},
        {"centro": (0.00, -0.01, 1.22), "rx": 0.204, "ry": 0.156,
         "pesos": [("Columna", 0.45), ("Pecho", 0.55)]},
        {"centro": (0.01, -0.01, 1.44), "rx": 0.228, "ry": 0.150, "rot": (0.0, 0.06, 0.0),
         "pesos": [("Pecho", 1.0)]},
        {"centro": (0.01, -0.01, 1.54), "rx": 0.172, "ry": 0.128, "rot": (0.0, 0.05, 0.0),
         "pesos": [("Pecho", 0.88), ("Cuello", 0.12)]},
        {"centro": (0.01, -0.01, 1.60), "rx": 0.112, "ry": 0.104,
         "pesos": [("Pecho", 0.62), ("Cuello", 0.38)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=11,
       fuerza_pliegues=1.32, abertura_frente=0.14)

    # Solapas planas esculpidas de abrigo y tira limpia de camisa interior en el escote en V (cero Z-fighting).
    c.anadir_solapas_abrigo(1.36, 1.59, 0.152, ancho=0.115, prof_v=0.26, mat_idx=MAT_PRENDA, mat_camisa=MAT_SECUNDARIA)

    # Dos bolsillos planos de parche en los costados del gabán.
    c.anadir_bolsillo_plano((-0.185, -0.110, 0.88), 0.110, 0.125, 0.020, rot=(0.04, 0.0, -0.58),
                            pesos=[("Cadera", 0.72), ("Faldilla", 0.28)], mat_idx=MAT_PRENDA, con_solapa=True)
    c.anadir_bolsillo_plano((0.185, -0.110, 0.89), 0.110, 0.125, 0.020, rot=(0.04, 0.0, 0.58),
                            pesos=[("Cadera", 0.72), ("Faldilla", 0.28)], mat_idx=MAT_PRENDA, con_solapa=True)

    # Cuello proporcionado + cabeza esbelta esculpida + cabello corto ladeado despejando ambos ojos.
    c.anadir_cuello_esculpido(1.57, 1.705, 0.060, 0.052, y_base=-0.010, y_top=-0.026, ancho_clavicula=0.096)
    centro_cab = Vector((0.0, -0.028, 1.790))
    radios_cab = (0.098, 0.116, 0.132)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, rot=(0.0, 0.0, 0.0),
        estilo_rostro="largo", escala_rostro=1.04, perfil="esbelto",
    )
    # Cabello corto mayor ladeado estrictamente por fuera del cráneo y por encima de la frente.
    c.anadir_cabello_corto(centro_cab, radios_cab, rot=(0.0, 0.0, 0.0), estilo="ladeado", sesgo_x=0.014, mat_idx=MAT_OSCURO, semilla=11)

    # Brazos largos con mangas remangadas y manos grandes expresivas («Muerte y mano»).
    c.anadir_brazo_canonico(j, "D", 0.064, 0.048, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.42, curva_mano=0.62, puño_ancho=1.18)
    c.anadir_brazo_canonico(j, "I", 0.064, 0.048, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.40, curva_mano=0.28, puño_ancho=1.18)

    # Objeto de oficio en Objeto.D: vara corta de secado proyectada hacia delante-costado con dos pescados abiertos.
    p_agarre = j["dedos_d"]
    p_punta = p_agarre + Vector((-0.48, -0.26, -0.04))
    p_tras = p_agarre + Vector((0.10, 0.05, 0.01))
    c.anadir_tubo([p_tras, p_punta], [0.014, 0.012], [[("Objeto.D", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OSCURO)
    anadir_pez_seco(c, p_agarre.lerp(p_punta, 0.45), largo=0.38, ancho=0.095, giro_z=0.35)
    anadir_pez_seco(c, p_agarre.lerp(p_punta, 0.90), largo=0.44, ancho=0.105, giro_z=-0.25)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.abspath(os.path.join(DIR_ACTUAL, "..", "..", "..", "Assets", "PortSemblant", "Personajes", "QuienSeca.fbx"))
    exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
