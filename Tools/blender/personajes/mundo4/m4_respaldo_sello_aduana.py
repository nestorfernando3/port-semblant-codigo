"""
Respaldo de aduana (RespaldoSelloAduana.fbx, idPersona: respaldo-sello-aduana).
Mundo 4 · Relectura (respaldo del sello Produit de France).
Dibujos: Is it gone (abrigo pesado de hombros vencidos) y City Lights (rigor de uniforme).
Estatura ~1,90 m: inspector mayor alto de barriga prominente, gabardina cruzada con solapas,
cinturón ceñido y bolsillos de solapa, gorra rígida de plato de aduana y sello grande con perilla.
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
    "z_columna": 1.12,
    "z_pecho": 1.34,
    "z_hombro": 1.50,
    "z_cuello": 1.57,
    "z_cabeza": 1.66,
    "z_coronilla": 1.90,
    "ancho_cadera": 0.165,
    "z_rodilla": 0.48,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.265,
    "largo_brazo": 0.31,
    "largo_antebrazo": 0.28,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.02, 1.76))
    radios_cab = (0.108, 0.118, 0.114)
    arm, j = crear_armadura_m4("RespaldoSelloAduana", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("RespaldoSelloAduana_Malla")

    # Piernas relativamente finas sosteniendo un torso ovalado pesado.
    c.anadir_pierna_canonica(j, "D", 0.096, 0.080, 0.064, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.072, altura_bota=0.13)
    c.anadir_pierna_canonica(j, "I", 0.096, 0.080, 0.064, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.072, altura_bota=0.13)

    # Gabardina de uniforme con pliegues, solapas cruzadas y cinturón sobre barriga pronunciada.
    c.anadir_loft([
        {"centro": (0.0, -0.04, 0.68), "rx": 0.305, "ry": 0.280, "rot": (0.05, 0.07, 0.0), "pliegues": (6, 0.05, 0.3),
         "pesos": [("Faldilla", 0.55), ("Cadera", 0.45)]},
        {"centro": (0.0, -0.08, 0.98), "rx": 0.342, "ry": 0.318, "pesos": [("Cadera", 0.45), ("Columna", 0.55)]},
        {"centro": (0.0, -0.05, 1.24), "rx": 0.306, "ry": 0.264, "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.01, 1.46), "rx": 0.236, "ry": 0.180, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.01, 1.58), "rx": 0.142, "ry": 0.122, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=412,
       fuerza_pliegues=1.12, abertura_frente=0.10)

    c.anadir_solapas_abrigo(1.34, 1.57, 0.238, ancho=0.118, prof_v=0.22, mat_idx=MAT_PRENDA, mat_camisa=MAT_SECUNDARIA)
    # Cinturón de uniforme ceñido sobre el contorno real de la barriga (desplazado en Y=-0.08).
    c.anadir_loft([
        {"centro": (0.0, -0.08, 0.92), "rx": 0.380, "ry": 0.354, "pesos": [("Cadera", 0.55), ("Columna", 0.45)]},
        {"centro": (0.0, -0.08, 0.98), "rx": 0.384, "ry": 0.358, "pesos": [("Cadera", 0.45), ("Columna", 0.55)]},
        {"centro": (0.0, -0.08, 1.02), "rx": 0.378, "ry": 0.352, "pesos": [("Columna", 0.65), ("Cadera", 0.35)]},
    ], segmentos=18, mat_idx=MAT_OSCURO, tipo="simple")
    c.anadir_bolsillo_plano((0.0, -0.448, 0.97), 0.068, 0.056, 0.018,
                            pesos=[("Cadera", 0.5), ("Columna", 0.5)], mat_idx=MAT_OBJETO, con_solapa=False)
    c.anadir_bolsillo_plano((-0.215, -0.310, 0.80), 0.130, 0.115, 0.022, rot=(0.04, 0.0, -0.52),
                            pesos=[("Cadera", 0.7), ("Faldilla", 0.3)], mat_idx=MAT_PRENDA, con_solapa=True)
    c.anadir_bolsillo_plano(( 0.215, -0.310, 0.80), 0.130, 0.115, 0.022, rot=(0.04, 0.0,  0.52),
                            pesos=[("Cadera", 0.7), ("Faldilla", 0.3)], mat_idx=MAT_PRENDA, con_solapa=True)

    # Cuello corto + cabeza ancha mayor + pelo corto + gorra rígida de plato de aduana.
    anadir_cuello_estandar(c, 1.55, 1.66, 0.070, 0.062)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="ancho", escala_rostro=1.08, perfil="mayor")
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="ralo_mayor", mat_idx=MAT_SECUNDARIA, semilla=412)

    c.anadir_loft([
        {"centro": centro_cab + Vector((0.0, 0.0, 0.060)), "rx": 0.118, "ry": 0.130, "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.0, 0.104)), "rx": 0.120, "ry": 0.132, "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, -0.01, 0.156)), "rx": 0.172, "ry": 0.180, "rot": (-0.08, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, -0.01, 0.172)), "rx": 0.160, "ry": 0.168, "rot": (-0.08, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OSCURO, tipo="simple")
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.0, -0.115, 0.062)), "rx": 0.098, "ry": 0.017, "rot": (0.22, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, -0.195, 0.042)), "rx": 0.074, "ry": 0.012, "rot": (0.22, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=8, mat_idx=MAT_TINTA, tipo="simple")

    # Brazos sólidos con hombros suaves vencidos y manos grandes orgánicas.
    anadir_brazo_organico(c, j, "D", 0.072, 0.058, 0.044, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.76)
    anadir_brazo_organico(c, j, "I", 0.072, 0.058, 0.044, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.32, curva_mano=0.45)

    # Objeto.D: Gran sello de aduana en campana.
    po = [("Objeto.D", 1.0)]
    o = j["dedos_d"] + Vector((-0.03, -0.04, -0.03))
    c.anadir_loft([
        {"centro": o + Vector((0.0, 0.0, -0.22)), "rx": 0.185, "ry": 0.105, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, -0.14)), "rx": 0.185, "ry": 0.105, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, -0.06)), "rx": 0.056, "ry": 0.056, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.05)), "rx": 0.032, "ry": 0.032, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.14)), "rx": 0.088, "ry": 0.088, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.21)), "rx": 0.038, "ry": 0.038, "pesos": po},
    ], segmentos=10, mat_idx=MAT_OBJETO, tipo="simple")

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "RespaldoSelloAduana")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
