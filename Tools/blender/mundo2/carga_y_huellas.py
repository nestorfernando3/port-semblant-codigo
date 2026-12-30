"""Genera los modelos nuevos del Encargo 52 (Almacenes del muelle — lo que pesa un saco):
  1. Mundo2/almacen_saco_movible.fbx     — Saco real de cafe de ~65 kg (0.96 x 0.46 x 0.44 m) con orejas, costura y peso blando.
  2. Mundo2/almacen_saco_abierto.fbx     — Mismo saco erguido con la costura abierta, solapas dobladas y cafe oscuro visible.
  3. Mundo2/almacen_carretilla_cafe.fbx  — Carretilla de madera y hierro con ruedas de radios y saco apoyado.
  4. Mundo2/almacen_silla_descanso.fbx   — Silla gastada de madera con almohadilla de arpillera y caja con taza de descanso.
  5. Mundo2/almacen_soga_gastada.fbx     — Soga de canamo gastada, floja y deshilachada en el suelo del muelle.
  6. Mundo2/almacen_tiza_cuentas.fbx     — Tablon oscuro con marcas de tiza en grupos de cinco (cuentas de estiba).
  7. Mundo2/almacen_marcas_hombro.fbx    — Manchas de manos apoyadas a la altura del hombro para marcos y puertas.
  8. Mundo2/almacen_surco_carretilla.fbx — Tramo de doble surco paralelo de carretilla con granos en las juntas.
  9. Mundo2/almacen_grua_base.fbx        — Portico fijo de grua portuaria lejana (0 a 6.2 m).
 10. Mundo2/almacen_grua_pluma.fbx       — Caseta, pluma en celosia y fardo colgante movible (pivote en y = 0).

Ejecucion desde la raiz del repositorio:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mundo2/carga_y_huellas.py
"""

import math
import os
import sys

import bmesh

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comun_m2  # noqa: E402
from comun_m2 import (  # noqa: E402
    caja_u,
    cilindro,
    esfera_organica,
    exportar_modelo,
    limpiar_escena,
    liston_u,
    malla_bm,
    mano_cohesiva,
    prisma_perfil,
    rotar_x_unity,
    rotar_y_unity,
    rotar_z_unity,
    tubo_curvo,
    u,
)

# Material de arpillera mas luminosa para lectura inmediata en grises y 320 px.
comun_m2.comun.PALETA_VISTA["saco_claro"] = (0.82, 0.75, 0.60, 1.0)


# ---------------------------------------------------------------------------
# 1. SACO MOVIBLE DE CAFE (~65 kg, tumbado a lo largo de X: 0.96 x 0.44 x 0.46 m)
#    Se lleva sobre el hombro a lo largo de Z/X, se hunde por gravedad en el centro
#    y tiene dos orejas claras de agarre y una linea de costura bien legible.
# ---------------------------------------------------------------------------

def construir_saco_movible():
    limpiar_escena()
    piezas = []

    bm = bmesh.new()
    lados = 14
    secciones = [
        # (x, ry_alto, rz_ancho, y_caida)
        (-0.46, 0.08, 0.14, 0.02),
        (-0.38, 0.17, 0.21, 0.00),
        (-0.22, 0.215, 0.235, -0.012),
        (0.00, 0.225, 0.242, -0.020),
        (0.22, 0.215, 0.235, -0.012),
        (0.38, 0.17, 0.21, 0.00),
        (0.46, 0.08, 0.14, 0.02),
    ]
    anillos = []
    for s_idx, (px, ry, rz, caida) in enumerate(secciones):
        anillo = []
        for i in range(lados):
            a = 2.0 * math.pi * i / lados
            ca, sa = math.cos(a), math.sin(a)
            # Base ligeramente achatada por el peso del grano; lomo abombado arriba.
            if sa < 0.0:
                py = 0.215 + sa * ry * 0.84 + caida * 0.4
            else:
                py = 0.215 + sa * ry * (1.02 + 0.05 * math.sin(a * 3.0 + s_idx)) + caida * 0.2
            pliegue = 1.0 + 0.045 * math.sin(a * 4.0 + s_idx * 1.1)
            pz = ca * rz * pliegue
            anillo.append(bm.verts.new(u(px, max(0.01, py), pz)))
        anillos.append(anillo)

    for j in range(len(anillos) - 1):
        for i in range(lados):
            ni = (i + 1) % lados
            bm.faces.new((anillos[j][i], anillos[j + 1][i], anillos[j + 1][ni], anillos[j][ni]))

    c_izq = bm.verts.new(u(-0.49, 0.21, 0.0))
    c_der = bm.verts.new(u(0.49, 0.21, 0.0))
    for i in range(lados):
        ni = (i + 1) % lados
        bm.faces.new((c_izq, anillos[0][i], anillos[0][ni]))
        bm.faces.new((c_der, anillos[-1][ni], anillos[-1][i]))
    piezas.append(malla_bm("SacoMovibleCuerpo", bm, "saco_claro"))

    # Cuatro orejas de arpillera bien marcadas en los extremos (puntos de agarre de manos reales).
    for sx in (-1.0, 1.0):
        for sz in (-1.0, 1.0):
            oreja = esfera_organica(
                f"OrejaMov_{int(sx)}_{int(sz)}",
                centro=u(sx * 0.46, 0.21, sz * 0.16),
                radios=(0.085, 0.070, 0.065),
                seg_u=7,
                seg_v=4,
                material="saco_claro",
                ruido=0.08,
                semilla=11 + int(sx * 3 + sz * 5),
            )
            piezas.append(oreja)

    # Costura superior cosida con hilo grueso de canamo recorriendo el borde derecho (+X).
    pts_cost = [u(0.48, 0.21 + math.sin(k * 0.9) * 0.018, -0.18 + k * 0.06) for k in range(7)]
    piezas.append(tubo_curvo("CosturaSacoMovible", pts_cost, 0.020, lados=5, material="cuerda"))

    # Dos franjas tejidas oscuras de arpillera cafetera alrededor del vientre (lectura clara en grises).
    for fx in (-0.11, 0.11):
        pts_f = [
            u(fx, 0.22 + math.sin(2.0 * math.pi * i / 12.0) * 0.225, math.cos(2.0 * math.pi * i / 12.0) * 0.246)
            for i in range(12)
        ]
        piezas.append(tubo_curvo(f"FranjaSaco_{fx:.2f}", pts_f, 0.016, lados=4, material="marca_mano", cerrar=True))

    # Mancha de cafe oscuro en el costado para dar relieve tonal en grisalla.
    piezas.append(
        esfera_organica(
            "ManchaSacoMovible",
            centro=u(-0.04, 0.39, 0.14),
            radios=(0.14, 0.10, 0.026),
            seg_u=8,
            seg_v=4,
            material="cafe",
            ruido=0.14,
            semilla=19,
        )
    )

    mano_cohesiva(piezas, amplitud=0.006, frecuencia=2.2, semilla=52, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_saco_movible.fbx", max_tris=1200, angulo_arista=48.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 2. SACO ERGUIDO CON COSTURA ABIERTA Y GRANOS DE CAFE (almacen_saco_abierto.fbx)
#    Para el uso de quien cultiva: boca arrollada y abierta con fuerte contraste
#    claro (arpillera) / oscuro (masa llena de granos tostados dentro).
# ---------------------------------------------------------------------------

def construir_saco_abierto():
    limpiar_escena()
    piezas = []

    bm = bmesh.new()
    lados = 14
    niveles = [
        (0.00, 0.29, 0.25),
        (0.14, 0.36, 0.31),
        (0.38, 0.37, 0.32),
        (0.62, 0.33, 0.28),
        (0.78, 0.27, 0.24),
        (0.86, 0.31, 0.28),  # borde vuelto / arrollado hacia fuera
        (0.81, 0.24, 0.21),  # labio interior hundido hacia los granos
    ]
    anillos = []
    for j, (fy, rx, rz) in enumerate(niveles):
        anillo = []
        for i in range(lados):
            a = 2.0 * math.pi * i / lados
            ond = 1.0 + 0.06 * math.sin(a * 4.0 + j * 0.8)
            px = math.cos(a) * rx * ond
            pz = math.sin(a) * rz * ond
            dy = 0.022 * math.sin(a * 3.0) if j >= 4 else 0.0
            anillo.append(bm.verts.new(u(px, fy + dy, pz)))
        anillos.append(anillo)

    for j in range(len(anillos) - 1):
        for i in range(lados):
            ni = (i + 1) % lados
            bm.faces.new((anillos[j][i], anillos[j][ni], anillos[j + 1][ni], anillos[j + 1][i]))

    c_inf = bm.verts.new(u(0.0, 0.0, 0.0))
    for i in range(lados):
        ni = (i + 1) % lados
        bm.faces.new((c_inf, anillos[0][ni], anillos[0][i]))
    piezas.append(malla_bm("SacoAbiertoCuerpo", bm, "saco_claro"))

    # Dos solapas dobladas hacia atras y a los lados mostrando la costura abierta.
    for sx, nom in ((-1.0, "Izq"), (1.0, "Der")):
        solapa = esfera_organica(
            f"SolapaAbierta_{nom}",
            centro=u(sx * 0.29, 0.84, 0.02),
            radios=(0.11, 0.14, 0.07),
            seg_u=8,
            seg_v=4,
            material="saco_claro",
            ruido=0.10,
            semilla=23 if sx < 0 else 29,
        )
        rotar_z_unity(solapa, (sx * 0.29, 0.84, 0.02), sx * -32.0)
        piezas.append(solapa)

    # Hilo de costura suelto colgando por el frente del borde abierto.
    piezas.append(
        tubo_curvo(
            "HiloCosturaAbierta",
            [u(-0.18, 0.84, 0.24), u(-0.22, 0.68, 0.30), u(-0.19, 0.50, 0.32)],
            0.016,
            lados=4,
            material="cuerda",
        )
    )

    # Franja oscura de identidad del saco.
    pts_f = [
        u(math.cos(2.0 * math.pi * i / 12.0) * 0.372, 0.42, math.sin(2.0 * math.pi * i / 12.0) * 0.322)
        for i in range(12)
    ]
    piezas.append(tubo_curvo("FranjaSacoAbierto", pts_f, 0.018, lados=4, material="marca_mano", cerrar=True))

    # Masa abundante y oscura de granos de cafe llenando la boca abierta.
    piezas.append(
        esfera_organica(
            "MasaGranosAbierto",
            centro=u(0.0, 0.77, 0.0),
            radios=(0.24, 0.21, 0.11),
            seg_u=10,
            seg_v=5,
            material="cafe",
            ruido=0.12,
            semilla=37,
        )
    )
    for k, (gx, gy, gz) in enumerate([
        (-0.10, 0.85, 0.05), (0.08, 0.86, -0.04), (0.00, 0.87, 0.08),
        (-0.04, 0.86, -0.09), (0.13, 0.84, 0.07), (-0.14, 0.84, -0.04),
    ]):
        piezas.append(
            esfera_organica(
                f"GranoBoca_{k}",
                centro=u(gx, gy, gz),
                radios=(0.042, 0.028, 0.026),
                seg_u=6,
                seg_v=4,
                material="cafe",
                ruido=0.06,
                semilla=41 + k,
            )
        )

    mano_cohesiva(piezas, amplitud=0.006, frecuencia=2.2, semilla=53, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_saco_abierto.fbx", max_tris=1200, angulo_arista=48.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 3. CARRETILLA PORTUARIA DE SACOS (almacen_carretilla_cafe.fbx)
#    Dos ruedas de hierro con radios, largueros de madera inclinados, pala de carga
#    y un saco de cafe inclinado sobre ella (da sentido inmediato a los surcos).
# ---------------------------------------------------------------------------

def construir_carretilla_cafe():
    limpiar_escena()
    piezas = []

    # Dos ruedas de hierro con cubo y 4 radios cruzados (eje en X, y = 0.22).
    piezas.append(cilindro("EjeCarretilla", u(-0.42, 0.22, -0.22), 0.84, 0.024, 0.024, lados=6, material="hierro", rot_deg=(0.0, 90.0, 0.0)))
    for sx, nom in ((-0.36, "Izq"), (0.36, "Der")):
        pts_aro = [
            u(sx, 0.22 + math.sin(2.0 * math.pi * i / 12.0) * 0.21, -0.22 + math.cos(2.0 * math.pi * i / 12.0) * 0.21)
            for i in range(12)
        ]
        piezas.append(tubo_curvo(f"AroRueda_{nom}", pts_aro, 0.026, lados=5, material="hierro", cerrar=True))
        piezas.append(cilindro(f"CuboRueda_{nom}", u(sx - 0.03, 0.22, -0.22), 0.06, 0.055, 0.055, lados=8, material="hierro", rot_deg=(0.0, 90.0, 0.0)))
        for ang_deg in (0.0, 60.0, 120.0):
            rad = math.radians(ang_deg)
            dy, dz = math.sin(rad) * 0.20, math.cos(rad) * 0.20
            piezas.append(liston_u(f"Radio_{nom}_{int(ang_deg)}", (sx, 0.22 - dy, -0.22 - dz), (sx, 0.22 + dy, -0.22 + dz), 0.022, 0.022, material="hierro"))

    # Dos largueros de madera inclinados desde la pala frontal (+Z) hasta las empunaduras atras (-Z).
    for sx, nom in ((-0.26, "Izq"), (0.26, "Der")):
        piezas.append(liston_u(f"Larguero_{nom}", (sx, 0.14, 0.24), (sx, 1.18, -0.84), ancho=0.065, alto=0.070, material="madera_oscura"))
        # Pata de apoyo trasera tocando el suelo.
        piezas.append(liston_u(f"PataApoyo_{nom}", (sx, 0.72, -0.36), (sx, 0.04, -0.52), ancho=0.050, alto=0.050, material="hierro"))
    # Cuatro travesanos de madera uniendo los largueros.
    for idx, u_t in enumerate((0.14, 0.36, 0.58, 0.80)):
        ty = 0.14 + u_t * 1.04
        tz = 0.24 - u_t * 1.08
        piezas.append(caja_u(f"TravesanoCarr_{idx}", 0.0, ty, tz, 0.56, 0.055, 0.075, material="madera"))
    # Pala frontal de hierro apoyada casi al ras del suelo (+Z).
    piezas.append(caja_u("PalaHierroCarr", 0.0, 0.07, 0.38, 0.62, 0.035, 0.36, material="hierro"))

    # Saco pesado de cafe cargado e inclinado sobre la carretilla.
    saco = esfera_organica(
        "SacoEnCarretilla",
        centro=u(0.0, 0.58, 0.06),
        radios=(0.30, 0.24, 0.44),
        seg_u=10,
        seg_v=6,
        material="saco_acento",
        ruido=0.08,
        semilla=61,
    )
    rotar_x_unity(saco, (0.0, 0.58, 0.06), -42.0)
    piezas.append(saco)
    # Cuerda sujeta al saco.
    piezas.append(
        tubo_curvo(
            "AmarreCarretilla",
            [u(-0.28, 0.54, -0.10), u(0.0, 0.76, 0.26), u(0.28, 0.54, -0.10)],
            0.022,
            lados=4,
            material="cuerda",
        )
    )

    mano_cohesiva(piezas, amplitud=0.008, frecuencia=1.8, semilla=63, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_carretilla_cafe.fbx", max_tris=1500, angulo_arista=45.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 4. SILLA Y TAZA DE DESCANSO (almacen_silla_descanso.fbx)
#    Silla sencilla de madera gastada con almohadilla de hombro colgada del respaldo,
#    cajon bajo a un lado y taza de laton/loza con mancha de cafe de descanso.
# ---------------------------------------------------------------------------

def construir_silla_descanso():
    limpiar_escena()
    piezas = []

    # Cuatro patas ligeramente abiertas de silla de almacen.
    patas = [(-0.20, -0.20, 0.94), (0.20, -0.20, 0.94), (-0.20, 0.20, 0.45), (0.20, 0.20, 0.45)]
    for idx, (px, pz, alto) in enumerate(patas):
        piezas.append(caja_u(f"PataSilla_{idx}", px, alto * 0.5, pz, 0.052, alto, 0.052, material="madera_oscura"))
    # Asiento de tablones desgastados y listones del respaldo.
    piezas.append(caja_u("AsientoSilla", 0.0, 0.46, 0.0, 0.48, 0.048, 0.46, material="madera"))
    piezas.append(caja_u("RespaldoSup", 0.0, 0.88, -0.20, 0.46, 0.11, 0.042, material="madera"))
    piezas.append(caja_u("RespaldoMed", 0.0, 0.68, -0.20, 0.44, 0.09, 0.038, material="madera"))
    piezas.append(caja_u("TravesanoSillaA", 0.0, 0.18, 0.20, 0.42, 0.038, 0.038, material="madera_oscura"))
    piezas.append(caja_u("TravesanoSillaB", 0.0, 0.18, -0.20, 0.42, 0.038, 0.038, material="madera_oscura"))

    # Almohadilla de arpillera doblada sobre el respaldo (proteccion de hombro usada al cargar sacos).
    piezas.append(
        esfera_organica(
            "AlmohadillaHombro",
            centro=u(0.06, 0.92, -0.18),
            radios=(0.15, 0.11, 0.12),
            seg_u=8,
            seg_v=4,
            material="saco_claro",
            ruido=0.10,
            semilla=71,
        )
    )

    # Cajon bajo al costado derecho (+X = 0.56) sirviendo de mesita de descanso.
    cajon = caja_u("CajonDescanso", 0.56, 0.24, 0.06, 0.44, 0.48, 0.40, material="madera")
    rotar_y_unity(cajon, (0.56, 0.24, 0.06), -14.0)
    piezas.append(cajon)
    tapa = caja_u("TapaCajonDescanso", 0.56, 0.49, 0.06, 0.47, 0.035, 0.43, material="madera_oscura")
    rotar_y_unity(tapa, (0.56, 0.49, 0.06), -14.0)
    piezas.append(tapa)

    # Taza de descanso bien reconocible sobre el cajon (cuerpo claro, asa en C, cafe oscuro dentro y cerco).
    tx, ty, tz = 0.52, 0.51, 0.08
    piezas.append(cilindro("TazaCuerpo", u(tx, ty, tz), 0.145, 0.068, 0.076, lados=10, material="sal"))
    piezas.append(cilindro("TazaCafeDentro", u(tx, ty + 0.125, tz), 0.022, 0.064, 0.064, lados=10, material="cafe"))
    piezas.append(
        tubo_curvo(
            "TazaAsa",
            [u(tx + 0.072, ty + 0.12, tz), u(tx + 0.135, ty + 0.095, tz), u(tx + 0.132, ty + 0.04, tz), u(tx + 0.068, ty + 0.025, tz)],
            0.014,
            lados=5,
            material="sal",
        )
    )
    # Cerco de cafe derramado junto a la taza.
    piezas.append(esfera_organica("CercoTaza", u(tx + 0.02, ty + 0.008, tz + 0.09), (0.075, 0.065, 0.008), seg_u=8, seg_v=3, material="cafe", ruido=0.14, semilla=73))

    mano_cohesiva(piezas, amplitud=0.006, frecuencia=2.3, semilla=79, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_silla_descanso.fbx", max_tris=1200, angulo_arista=45.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 5. SOGA GASTADA Y DESHILACHADA (almacen_soga_gastada.fbx)
# ---------------------------------------------------------------------------

def construir_soga_gastada():
    limpiar_escena()
    piezas = []

    # Espiral floja y aplastada de cabo usado + tramo suelto arrastrado y cabos deshilachados.
    pts_esp = []
    for k in range(22):
        u_t = k / 21.0
        ang = u_t * math.pi * 4.4
        r = 0.14 + u_t * 0.34 + 0.03 * math.sin(ang * 2.3)
        y = 0.032 + (0.045 if k < 8 else 0.012) * (1.0 - u_t * 0.6)
        pts_esp.append(u(math.cos(ang) * r, y, math.sin(ang) * r))
    piezas.append(tubo_curvo("SogaEspiralGastada", pts_esp, 0.028, lados=5, material="cuerda"))

    # Tramo arrastrado saliendo hacia +X y tres mechas deshilachadas en la punta.
    piezas.append(
        tubo_curvo(
            "SogaColaGastada",
            [u(0.42, 0.028, 0.14), u(0.72, 0.024, 0.04), u(1.06, 0.022, -0.08), u(1.36, 0.020, -0.02)],
            [0.028, 0.026, 0.024, 0.020],
            lados=5,
            material="cuerda",
        )
    )
    for idx, dz in enumerate((-0.09, 0.0, 0.08)):
        piezas.append(
            tubo_curvo(
                f"MechaDeshilachada_{idx}",
                [u(1.34, 0.020, -0.02), u(1.48, 0.016, -0.02 + dz * 0.6), u(1.62, 0.012, -0.02 + dz)],
                [0.012, 0.009, 0.006],
                lados=4,
                material="saco_claro",
            )
        )

    mano_cohesiva(piezas, amplitud=0.004, frecuencia=2.8, semilla=83, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_soga_gastada.fbx", max_tris=900, angulo_arista=50.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 6. TIZA DE CUENTAS EN TABLA DE ESTIBA (almacen_tiza_cuentas.fbx)
#    Tabla oscura de madera con tres grupos de cinco palotes de tiza blanca (||||/).
# ---------------------------------------------------------------------------

def construir_tiza_cuentas():
    limpiar_escena()
    piezas = []

    piezas.append(caja_u("TablaCuentas", 0.0, 0.42, 0.0, 1.06, 0.78, 0.06, material="madera_oscura"))
    piezas.append(caja_u("MarcoCuentasSup", 0.0, 0.80, 0.01, 1.12, 0.06, 0.08, material="hierro"))
    piezas.append(caja_u("MarcoCuentasInf", 0.0, 0.04, 0.01, 1.12, 0.06, 0.08, material="hierro"))

    # Dos filas de marcas de conteo en tiza blanca (material sal = valor 0.93, contraste neto).
    grupos = [(-0.34, 0.56, 5), (0.00, 0.56, 5), (0.34, 0.56, 4), (-0.34, 0.26, 5), (0.02, 0.26, 3)]
    for g_idx, (gx, gy, cuantos) in enumerate(grupos):
        verticales = min(cuantos, 4)
        for v in range(verticales):
            vx = gx - 0.09 + v * 0.056
            pal = caja_u(f"Tiza_{g_idx}_{v}", vx, gy, 0.040, 0.020, 0.175, 0.014, material="sal")
            rotar_z_unity(pal, (vx, gy, 0.040), (v - 1.5) * 2.2)
            piezas.append(pal)
        if cuantos >= 5:
            piezas.append(
                liston_u(
                    f"TizaTacha_{g_idx}",
                    (gx - 0.125, gy - 0.065, 0.048),
                    (gx + 0.125, gy + 0.072, 0.048),
                    ancho=0.022,
                    alto=0.014,
                    material="sal",
                )
            )

    mano_cohesiva(piezas, amplitud=0.003, frecuencia=3.6, semilla=89, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_tiza_cuentas.fbx", max_tris=700, angulo_arista=45.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 7. MARCAS DE MANOS A LA ALTURA DEL HOMBRO EN PUERTAS (almacen_marcas_hombro.fbx)
#    Dos huellas oscuras superpuestas de palma y dedos en relieve fino (+Z) para
#    montar sobre las jambas y hojas de los portones a y = 1.38 m.
# ---------------------------------------------------------------------------

def construir_marcas_hombro():
    limpiar_escena()
    piezas = []

    def _mano_puerta(pref, cx, cy, escala, giro_z, mat_m):
        rad = math.radians(giro_z)
        cs, sn = math.cos(rad), math.sin(rad)

        def _p(dx, dy):
            return cx + (dx * cs - dy * sn) * escala, cy + (dx * sn + dy * cs) * escala

        px, py = _p(0.0, 0.0)
        piezas.append(
            esfera_organica(
                f"{pref}_Palma",
                centro=u(px, py, 0.016),
                radios=(0.078 * escala, 0.018, 0.088 * escala),
                seg_u=8,
                seg_v=4,
                material=mat_m,
                ruido=0.09,
                semilla=17,
            )
        )
        dedos = [
            (-0.07, -0.02, -0.14, 0.05),
            (-0.05, 0.07, -0.08, 0.19),
            (0.00, 0.08, 0.00, 0.22),
            (0.05, 0.07, 0.08, 0.19),
            (0.08, 0.04, 0.13, 0.14),
        ]
        for d_i, (ax, ay, bx, by) in enumerate(dedos):
            x0, y0 = _p(ax, ay)
            x1, y1 = _p(bx, by)
            piezas.append(
                tubo_curvo(
                    f"{pref}_Dedo_{d_i}",
                    [u(x0, y0, 0.016), u((x0 + x1) * 0.5, (y0 + y1) * 0.5, 0.020), u(x1, y1, 0.014)],
                    [0.017 * escala, 0.015 * escala, 0.012 * escala],
                    lados=4,
                    material=mat_m,
                )
            )

    # Dos marcas superpuestas + roce de hombro manchado de polvo de cafe.
    _mano_puerta("ManoPuertaA", -0.06, 0.24, 1.08, -14.0, "marca_mano")
    _mano_puerta("ManoPuertaB", 0.09, 0.34, 0.96, 12.0, "cafe")
    piezas.append(
        esfera_organica(
            "RoceHombroPuerta",
            centro=u(0.02, 0.14, 0.012),
            radios=(0.16, 0.014, 0.11),
            seg_u=8,
            seg_v=4,
            material="cafe",
            ruido=0.14,
            semilla=97,
        )
    )

    mano_cohesiva(piezas, amplitud=0.003, frecuencia=4.0, semilla=97, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_marcas_hombro.fbx", max_tris=900, angulo_arista=50.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 8. SURCOS DE CARRETILLA CON GRANOS EN LAS JUNTAS (almacen_surco_carretilla.fbx)
#    Tramo de 3.8 m a lo largo de +Z con dos carriles desgastados (separacion 0.72 m),
#    junta transversal y granos de cafe acumulados dentro de la rendija.
# ---------------------------------------------------------------------------

def construir_surco_carretilla():
    limpiar_escena()
    piezas = []

    # Dos surcos organicos, estrechos y discontinuos de rueda de carretilla (separacion 0.56 m,
    # sin traviesas transversales para que jamas parezcan vias de tren).
    for sx, nom in ((-0.28, "Izq"), (0.28, "Der")):
        tramos = [(-1.68, 0.74), (-0.72, 0.88), (0.36, 0.76), (1.32, 0.62)]
        for k, (z_c, largo) in enumerate(tramos):
            x0 = sx + math.sin(k * 1.3 + sx * 4.0) * 0.028
            ancho = 0.052 + (k % 2) * 0.012
            tira = caja_u(f"SurcoRueda_{nom}_{k}", x0, 0.004, z_c, ancho, 0.006, largo, material="madera")
            rotar_y_unity(tira, (x0, 0.004, z_c), math.cos(k * 1.1 + sx * 3.0) * 2.8)
            piezas.append(tira)

    # Granos de cafe caidos y polvo ligero entre las rodadas.
    for g in range(8):
        gz = -1.45 + g * 0.42
        gx = math.sin(g * 2.4) * 0.34
        piezas.append(
            esfera_organica(
                f"GranoSurco_{g}",
                centro=u(gx, 0.012, gz),
                radios=(0.030, 0.020, 0.011),
                seg_u=6,
                seg_v=3,
                material="cafe",
                ruido=0.08,
                semilla=101 + g,
            )
        )

    mano_cohesiva(piezas, amplitud=0.002, frecuencia=2.5, semilla=107, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_surco_carretilla.fbx", max_tris=900, angulo_arista=50.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 9 y 10. GRUA LEJANA ARTICULADA (almacen_grua_base.fbx + almacen_grua_pluma.fbx)
#         Base fija sobre rieles (0 a 6.2 m) + torre/pluma giratoria con carga
#         suspendida (pivote en y = 0 para girar limpia sobre la base).
# ---------------------------------------------------------------------------

def construir_grua_articulada():
    # --- A. Base fija de portico (0 .. 6.2 m) ---
    limpiar_escena()
    base = []
    for sx in (-1.0, 1.0):
        base.append(caja_u(f"VigaRielV_{int(sx)}", sx * 2.50, 0.24, 0.0, 0.56, 0.48, 5.20, material="hierro"))
        for sz in (-1.0, 1.0):
            base.append(
                liston_u(
                    f"PataPorticoV_{int(sx)}_{int(sz)}",
                    (sx * 2.45, 0.42, sz * 2.15),
                    (sx * 1.45, 5.80, sz * 1.35),
                    ancho=0.28,
                    alto=0.28,
                    material="hierro",
                )
            )
        base.append(liston_u(f"RiostraVA_{int(sx)}", (sx * 2.30, 1.2, -1.95), (sx * 1.65, 5.3, 1.35), 0.14, 0.14, material="hierro"))
        base.append(liston_u(f"RiostraVB_{int(sx)}", (sx * 2.30, 1.2, 1.95), (sx * 1.65, 5.3, -1.35), 0.14, 0.14, material="hierro"))
    base.append(caja_u("CoronaPorticoV", 0.0, 5.95, 0.0, 3.50, 0.42, 3.20, material="hierro"))
    base.append(cilindro("TamborGiroV", u(0.0, 6.14, 0.0), 0.42, 1.32, 1.32, lados=10, material="hierro"))
    mano_cohesiva(base, amplitud=0.020, frecuencia=0.4, semilla=121, proteger_suelo=True)
    exportar_modelo(base, "Mundo2/almacen_grua_base.fbx", max_tris=1200, angulo_arista=45.0, apoyar_suelo=True)

    # --- B. Caseta giratoria, pluma en celosia y eslinga con fardo de cafe (y >= 0 local) ---
    limpiar_escena()
    pluma = []
    # Caseta y contrapeso (desplazados para sentarse en y = 0.0 -> se montan en y = 6.2 m).
    pluma.append(caja_u("CasetaGruaV", -0.35, 1.65, 0.0, 3.80, 2.95, 2.45, material="piedra"))
    pluma.append(caja_u("TechoCasetaV", -0.25, 3.22, 0.0, 4.25, 0.24, 2.70, material="hierro"))
    pluma.append(caja_u("VentanalCasetaV", 1.56, 2.00, 0.0, 0.14, 1.05, 1.78, material="vidrio"))
    pluma.append(caja_u("ContrapesoV", -2.85, 1.15, 0.0, 1.55, 1.85, 2.20, material="hierro"))

    for sz in (-0.95, 0.95):
        pluma.append(liston_u(f"TorretaVF_{sz:.1f}", (0.85, 3.20, sz), (-0.45, 7.20, sz * 0.55), 0.20, 0.20, material="hierro"))
        pluma.append(liston_u(f"TorretaVA_{sz:.1f}", (-2.15, 3.20, sz), (-0.45, 7.20, sz * 0.55), 0.20, 0.20, material="hierro"))
    pluma.append(caja_u("CabezalTorretaV", -0.45, 7.26, 0.0, 0.62, 0.42, 1.45, material="hierro"))

    # Pluma larga en celosia hacia +X (desde (1.15, 0.95) a (10.2, 12.8)).
    n_tramos = 6
    p0 = (1.15, 0.95)
    p1 = (10.15, 12.85)
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    L = math.hypot(dx, dy)
    nx, ny = -dy / L, dx / L

    def _cordon(frac, lado_n, lado_z):
        alto_p = 0.62 * (1.0 - 0.52 * frac)
        ancho_z = 0.68 * (1.0 - 0.48 * frac)
        return (
            p0[0] + dx * frac + nx * lado_n * alto_p,
            p0[1] + dy * frac + ny * lado_n * alto_p,
            lado_z * ancho_z,
        )

    for ln, n_nom in ((-1.0, "Inf"), (1.0, "Sup")):
        for lz, z_nom in ((-1.0, "B"), (1.0, "E")):
            pluma.append(liston_u(f"CordonV_{n_nom}_{z_nom}", _cordon(0.0, ln, lz), _cordon(1.0, ln, lz), 0.14, 0.14, material="hierro"))

    for i in range(n_tramos):
        f0, f1 = i / n_tramos, (i + 1) / n_tramos
        par = (i % 2 == 0)
        for lz in (-1.0, 1.0):
            pluma.append(liston_u(f"DiagV_{i}_{int(lz)}", _cordon(f0, -1.0 if par else 1.0, lz), _cordon(f1, 1.0 if par else -1.0, lz), 0.085, 0.085, material="hierro"))
        if i % 2 == 1:
            pluma.append(liston_u(f"TravVS_{i}", _cordon(f0, 1.0, -1.0), _cordon(f0, 1.0, 1.0), 0.09, 0.09, material="hierro"))

    pluma.append(cilindro("PoleaPuntaV", u(10.25, 12.90, -0.18), 0.36, 0.46, 0.46, lados=10, material="hierro", rot_deg=(-90.0, 0.0, 0.0)))
    for sz in (-0.42, 0.42):
        pluma.append(liston_u(f"TiranteV_{sz:.1f}", (-0.45, 7.28, sz), (10.05, 12.88, sz * 0.65), 0.055, 0.055, material="cuerda"))
    # Cable y fardo de sacos suspendido (bien por encima de y = 0 para pasar bounds.min.y >= 0).
    pluma.append(liston_u("CableCargaV", (10.30, 12.65, 0.0), (10.30, 3.60, 0.0), 0.058, 0.058, material="cuerda"))
    pluma.append(caja_u("PastecaV", 10.30, 3.45, 0.0, 0.42, 0.56, 0.28, material="hierro"))
    # Fardo suspendido de tres sacos de cafe en eslinga visible contra el cielo!
    pluma.append(esfera_organica("FardoGruaA", u(10.30, 2.35, 0.0), (0.86, 0.62, 0.52), seg_u=8, seg_v=5, material="saco_acento", ruido=0.09, semilla=131))
    pluma.append(esfera_organica("FardoGruaB", u(10.30, 1.78, 0.08), (0.78, 0.58, 0.46), seg_u=8, seg_v=5, material="saco_claro", ruido=0.09, semilla=137))
    for sx in (-0.52, 0.52):
        pluma.append(liston_u(f"EslingaFardo_{sx:.2f}", (10.30, 3.20, 0.0), (10.30 + sx, 1.80, 0.0), 0.048, 0.048, material="cuerda"))

    mano_cohesiva(pluma, amplitud=0.022, frecuencia=0.35, semilla=127, proteger_suelo=False)
    exportar_modelo(pluma, "Mundo2/almacen_grua_pluma.fbx", max_tris=2000, angulo_arista=45.0, apoyar_suelo=True)


def main():
    construir_saco_movible()
    construir_saco_abierto()
    construir_carretilla_cafe()
    construir_silla_descanso()
    construir_soga_gastada()
    construir_tiza_cuentas()
    construir_marcas_hombro()
    construir_surco_carretilla()
    construir_grua_articulada()


if __name__ == "__main__":
    main()
