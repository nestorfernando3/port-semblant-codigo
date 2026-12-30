"""
Transeúnte con paraguas (TranseunteParaguas.fbx).
Referencia principal: «Luna y paraguas» (la silueta oscura vertical con abrigo fluido y el paraguas abombado).
Paraguas de 8 gajos con festón, puntas de varilla, varillas interiores, mástil largo y contera,
claramente por encima de la cabeza con aire entre ambas. Estatura del cuerpo ~1,84 m.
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
    "z_cadera": 0.88,
    "z_columna": 1.08,
    "z_pecho": 1.28,
    "z_hombro": 1.48,
    "z_cuello": 1.54,
    "z_cabeza": 1.63,
    "z_coronilla": 1.84,
    "ancho_cadera": 0.118,
    "z_rodilla": 0.46,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.215,
    "largo_brazo": 0.30,
    "largo_antebrazo": 0.27,
    "largo_mano": 0.14,
    "con_objeto_d": True,
    "con_objeto_i": True,
    "con_faldilla": True,
}


def anadir_paraguas_abombado(c, origen_mano):
    """
    Construye un paraguas inequívoco sobre Objeto.D:
    empuñadura en J bajo la mano, mástil largo visible hasta la copa, corredera y varillas interiores,
    copa abombada de 8 gajos (doble cara con borde festoneado y puntas de varilla) y contera arriba.
    """
    pesos = [("Objeto.D", 1.0)]
    o = Vector(origen_mano)

    p_bajo = o + Vector((0.0, 0.0, -0.17))
    z_borde = 0.74
    z_cima = 1.04
    z_contera = 1.19
    z_corredera = 0.71

    c.anadir_tubo(
        [p_bajo + Vector((0.072, 0.068, 0.045)), p_bajo + Vector((0.038, 0.036, -0.055)), p_bajo, o, o + Vector((0.0, 0.0, z_cima)), o + Vector((0.0, 0.0, z_contera))],
        [0.016, 0.017, 0.017, 0.018, 0.016, 0.009],
        [pesos] * 6, segmentos=6, mat_idx=MAT_OSCURO,
    )
    c.anadir_ovoide(o + Vector((0.0, 0.0, z_corredera)), (0.028, 0.028, 0.022), pesos=pesos, seg_u=8, seg_v=5, mat_idx=MAT_OSCURO)

    n_gajos = 8
    seg = n_gajos * 3
    radio_max = 0.54
    anillos_ext = []
    anillos_int = []

    perfiles = [
        (0.06, 0.995),
        (0.24, 0.945),
        (0.50, 0.805),
        (0.78, 0.500),
        (1.00, 0.000),
    ]
    bm = c.bm
    def _punto_copa(ang, frac_r, frac_h, grosor=0.0):
        paso_g = 2.0 * math.pi / n_gajos
        pos_g = (ang % paso_g) / paso_g
        centro_g = math.sin(pos_g * math.pi)
        r = radio_max * frac_r * (1.0 - 0.055 * centro_g * (frac_r ** 1.4)) - grosor
        feston_z = 0.058 * centro_g * (frac_r ** 2.2)
        z = z_borde + (z_cima - z_borde) * frac_h + feston_z - grosor * 0.7
        return o + Vector((math.cos(ang) * r, math.sin(ang) * r, z))

    for frac_r, frac_h in perfiles:
        ring_e = []
        ring_i = []
        for s in range(seg):
            ang = 2.0 * math.pi * s / seg
            ve = bm.verts.new(_punto_copa(ang, frac_r, frac_h, 0.0))
            c._asignar_pesos(ve, pesos)
            ring_e.append(ve)

            vi = bm.verts.new(_punto_copa(ang, frac_r, frac_h, 0.012))
            c._asignar_pesos(vi, pesos)
            ring_i.append(vi)
        anillos_ext.append(ring_e)
        anillos_int.append(ring_i)

    v_top_e = bm.verts.new(o + Vector((0.0, 0.0, z_cima + 0.005)))
    v_top_i = bm.verts.new(o + Vector((0.0, 0.0, z_cima - 0.012)))
    c._asignar_pesos(v_top_e, pesos)
    c._asignar_pesos(v_top_i, pesos)

    for s in range(seg):
        sn = (s + 1) % seg
        f1 = bm.faces.new((v_top_e, anillos_ext[0][s], anillos_ext[0][sn]))
        f1.material_index = MAT_OBJETO
        f1.smooth = True
        f2 = bm.faces.new((v_top_i, anillos_int[0][sn], anillos_int[0][s]))
        f2.material_index = MAT_OSCURO
        f2.smooth = True

    for r in range(len(perfiles) - 1):
        ae, be = anillos_ext[r], anillos_ext[r + 1]
        ai, bi = anillos_int[r], anillos_int[r + 1]
        for s in range(seg):
            sn = (s + 1) % seg
            fe = bm.faces.new((ae[s], be[s], be[sn], ae[sn]))
            fe.material_index = MAT_OBJETO
            fe.smooth = True
            fi = bm.faces.new((ai[s], ai[sn], bi[sn], bi[s]))
            fi.material_index = MAT_OSCURO
            fi.smooth = True

    ult_e, ult_i = anillos_ext[-1], anillos_int[-1]
    for s in range(seg):
        sn = (s + 1) % seg
        fb = bm.faces.new((ult_e[s], ult_i[s], ult_i[sn], ult_e[sn]))
        fb.material_index = MAT_OSCURO
        fb.smooth = False

    p_corr = o + Vector((0.0, 0.0, z_corredera))
    for k in range(n_gajos):
        ang = 2.0 * math.pi * k / n_gajos
        p_medio = _punto_copa(ang, 0.62, 0.68, 0.015)
        p_esquina = _punto_copa(ang, 1.00, 0.00, 0.006)
        p_punta = p_esquina + Vector((math.cos(ang) * 0.036, math.sin(ang) * 0.036, -0.028))
        c.anadir_tubo([p_corr, p_medio], [0.0065, 0.0055], [pesos] * 2, segmentos=4, mat_idx=MAT_OSCURO)
        c.anadir_tubo([p_medio, p_esquina, p_punta], [0.006, 0.0065, 0.0045], [pesos] * 3, segmentos=4, mat_idx=MAT_OSCURO)


def construir():
    limpiar_escena()
    arm, j = crear_armadura_canonica("TranseunteParaguas", MEDIDAS)
    c = ConstructorMalla("TranseunteParaguas_Malla")

    # Piernas esbeltas con pantalones estrechos y botines direccionales.
    c.anadir_pierna_canonica(j, "D", 0.070, 0.056, 0.045, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.056, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.070, 0.056, 0.045, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.056, altura_bota=0.14)

    # Abrigo largo entallado con caída fluida («Luna y paraguas»), hombros suaves y vuelo que acompaña la zancada.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.44), "rx": 0.235, "ry": 0.205, "rot": (0.10, 0.06, 0.0), "pliegues": (6, 0.055, 0.4),
         "pesos": [("Faldilla", 0.72), ("Cadera", 0.28)]},
        {"centro": (0.0, 0.01, 0.72), "rx": 0.218, "ry": 0.184, "rot": (0.05, 0.03, 0.0),
         "pesos": [("Faldilla", 0.35), ("Cadera", 0.65)]},
        {"centro": (0.0, 0.00, 0.96), "rx": 0.190, "ry": 0.155,
         "pesos": [("Cadera", 0.50), ("Columna", 0.50)]},
        {"centro": (0.0, -0.01, 1.24), "rx": 0.208, "ry": 0.154,
         "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.02, 1.44), "rx": 0.206, "ry": 0.140,
         "pesos": [("Pecho", 0.94), ("Cuello", 0.06)]},
        {"centro": (0.0, -0.02, 1.52), "rx": 0.150, "ry": 0.120,
         "pesos": [("Pecho", 0.72), ("Cuello", 0.28)]},
        {"centro": (0.0, -0.02, 1.58), "rx": 0.108, "ry": 0.102,
         "pesos": [("Pecho", 0.48), ("Cuello", 0.52)]},
    ], segmentos=20, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=51,
       fuerza_pliegues=1.28, abertura_frente=0.14)

    # Solapas altas de gabardina + cinturón ceñido limpio a la cintura.
    c.anadir_solapas_abrigo(1.30, 1.56, 0.150, ancho=0.102, prof_v=0.22, mat_idx=MAT_PRENDA, mat_camisa=MAT_SECUNDARIA)
    c.anadir_cinturon_esculpido(1.00, 0.192, 0.156, alto=0.044,
                                pesos=[("Cadera", 0.42), ("Columna", 0.58)], mat_idx=MAT_OSCURO, mat_hebilla=None)

    # Cuello esculpido + cabeza esbelta + peinado recogido con moño bajo sobrio en la nuca.
    c.anadir_cuello_esculpido(1.51, 1.64, 0.048, 0.044, y_base=-0.018, y_top=-0.036, ancho_clavicula=0.082)
    centro_cab = Vector((0.0, -0.04, 1.73))
    radios_cab = (0.094, 0.106, 0.118)
    c.anadir_cabeza_esculpida(
        centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=1.0, perfil="esbelto",
    )
    c.anadir_cabello_corto(centro_cab, radios_cab, estilo="recogido", mat_idx=MAT_OSCURO, semilla=51)
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.126, -0.028)), (0.058, 0.056, 0.052), rot=(0.20, 0.0, 0.0),
                    pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=6, mat_idx=MAT_OSCURO)

    # Brazos con mangas sobrias y manos expresivas.
    c.anadir_brazo_canonico(j, "D", 0.058, 0.046, 0.035, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.15, curva_mano=0.75)
    c.anadir_brazo_canonico(j, "I", 0.058, 0.046, 0.035, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.14, curva_mano=0.72)

    # Paraguas abombado de 8 gajos con mástil largo, varillas y puntas salientes.
    anadir_paraguas_abombado(c, j["dedos_d"])

    # Objeto.I: bolsa de tela con caída y pliegues suaves, girada 35 grados.
    pesos_i = [("Objeto.I", 1.0)]
    p_mi = j["dedos_i"]
    ca, sa = math.cos(0.60), math.sin(0.60)
    asa_a = Vector((-0.08 * sa, -0.08 * ca, -0.17))
    asa_b = Vector((0.08 * sa, 0.08 * ca, -0.17))
    c.anadir_tubo([p_mi, p_mi + asa_a], [0.011, 0.011], [pesos_i] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_tubo([p_mi, p_mi + asa_b], [0.011, 0.011], [pesos_i] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_loft([
        {"centro": p_mi + Vector((0.0, 0.0, -0.17)), "rx": 0.068, "ry": 0.140, "rot": (0.0, 0.0, 0.60), "pliegues": (4, 0.04, 0.2), "pesos": pesos_i},
        {"centro": p_mi + Vector((0.0, 0.0, -0.30)), "rx": 0.086, "ry": 0.162, "rot": (0.0, 0.0, 0.60), "pliegues": (4, 0.05, 0.6), "pesos": pesos_i},
        {"centro": p_mi + Vector((0.0, 0.0, -0.41)), "rx": 0.094, "ry": 0.170, "rot": (0.0, 0.0, 0.60), "pesos": pesos_i},
    ], segmentos=12, mat_idx=MAT_SECUNDARIA, ruido=0.005, semilla=55)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.abspath(os.path.join(DIR_ACTUAL, "..", "..", "..", "Assets", "PortSemblant", "Personajes", "TranseunteParaguas.fbx"))
    exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
