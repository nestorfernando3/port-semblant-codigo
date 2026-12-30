"""Genera los 3 modelos modulares de la pasarela ligera de hierro del Mercado (encargo 66).

Misma familia constructiva de hierro fundido de 1890 que Tools/blender/mercado.py
(vigas Warren, aros forjados calados, ménsulas con voluta y lamas claras de madera):
  1. PasarelaMercado/pasarela_tramo.fbx    (tramo de 6,00 m x 1,64 m, altura total 1,22 m)
  2. PasarelaMercado/pasarela_mensula.fbx  (abrazadera octogonal y ménsula forjada sobre ColumnaAlta)
  3. PasarelaMercado/pasarela_remate.fbx   (baranda de cierre extremo con vano limpio para el camino de tinta)

Ejecución desde la raíz del repositorio:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/pasarela_mercado.py
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix

CARPETA_SCRIPT = os.path.dirname(os.path.abspath(__file__))
if CARPETA_SCRIPT not in sys.path:
    sys.path.insert(0, CARPETA_SCRIPT)

from comun import (  # noqa: E402
    caja,
    exportar_modelo,
    limpiar_escena,
    liston,
    mano_de_dibujo,
    mat,
    revolucion,
    u,
)


def _crear_malla(nombre, bm, material):
    mesh = bpy.data.meshes.new(nombre)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(nombre, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat(material))
    return obj


def _suave(a, b, x):
    if b <= a:
        return 1.0 if x >= b else 0.0
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def mano_modular(
    objetos,
    amplitud=0.008,
    frecuencia=1.8,
    semilla=61,
    margen=0.14,
    limites_x=None,
    limites_y=None,
    limites_z=None,
    planos_x=(),
    planos_y=(),
    planos_z=(),
):
    if not isinstance(objetos, (list, tuple)):
        objetos = [objetos]
    originales = [[v.co.copy() for v in obj.data.vertices] for obj in objetos]
    mano_de_dibujo(
        objetos,
        amplitud=amplitud,
        frecuencia=frecuencia,
        semilla=semilla,
        proteger_suelo=False,
    )
    for obj, coords_orig in zip(objetos, originales):
        mesh = obj.data
        for v, orig in zip(mesh.vertices, coords_orig):
            ux, uy, uz = orig.x, orig.z, orig.y
            peso = 1.0
            for px in planos_x:
                peso = min(peso, _suave(0.0, margen, abs(ux - px)))
            for py in planos_y:
                peso = min(peso, _suave(0.0, margen, abs(uy - py)))
            for pz in planos_z:
                peso = min(peso, _suave(0.0, margen, abs(uz - pz)))
            nuevo = orig.lerp(v.co, peso)
            if limites_x is not None:
                nuevo.x = max(limites_x[0], min(limites_x[1], nuevo.x))
            if limites_y is not None:
                nuevo.z = max(limites_y[0], min(limites_y[1], nuevo.z))
            if limites_z is not None:
                nuevo.y = max(limites_z[0], min(limites_z[1], nuevo.y))
            v.co = nuevo
        mesh.update()


def caja_u(nombre, centro_u, tamano_u, material="hierro", subdiv=(1, 1, 1), rot_deg=(0.0, 0.0, 0.0)):
    dx, dy_u, dz_u = tamano_u
    return caja(
        nombre,
        centro=u(*centro_u),
        tamano=(dx, dz_u, dy_u),
        material=material,
        subdiv=subdiv,
        rot_deg=rot_deg,
    )


def liston_u(nombre, a_u, b_u, ancho, alto=None, material="hierro"):
    return liston(nombre, u(*a_u), u(*b_u), ancho, alto=alto, material=material, subdiv_largo=1)


def cinta_plana(nombre, puntos_2d, ancho_prof, espesor_rad, plano="XY", desp_prof=0.0, cerrar=False, material="hierro"):
    n = len(puntos_2d)
    tangentes = []
    for i in range(n):
        if cerrar:
            p0, p1 = puntos_2d[(i - 1) % n], puntos_2d[(i + 1) % n]
        elif i == 0:
            p0, p1 = puntos_2d[0], puntos_2d[1]
        elif i == n - 1:
            p0, p1 = puntos_2d[-2], puntos_2d[-1]
        else:
            p0, p1 = puntos_2d[i - 1], puntos_2d[i + 1]
        da, db = p1[0] - p0[0], p1[1] - p0[1]
        largo = math.hypot(da, db) or 1.0
        tangentes.append((da / largo, db / largo))

    hp = ancho_prof * 0.5
    hr = espesor_rad * 0.5
    bm = bmesh.new()
    anillos = []
    for (a, b), (ta, tb) in zip(puntos_2d, tangentes):
        na, nb = -tb, ta
        esquinas = (
            (a - na * hr, b - nb * hr, desp_prof - hp),
            (a + na * hr, b + nb * hr, desp_prof - hp),
            (a + na * hr, b + nb * hr, desp_prof + hp),
            (a - na * hr, b - nb * hr, desp_prof + hp),
        )
        anillo = []
        for ca, cb, cp in esquinas:
            if plano == "XY":
                anillo.append(bm.verts.new(u(ca, cb, cp)))
            else:
                anillo.append(bm.verts.new(u(cp, cb, ca)))
        anillos.append(anillo)

    tramos = n if cerrar else n - 1
    for i in range(tramos):
        ni = (i + 1) % n
        for k in range(4):
            nk = (k + 1) % 4
            bm.faces.new((anillos[i][k], anillos[i][nk], anillos[ni][nk], anillos[ni][k]))
    if not cerrar:
        bm.faces.new(list(reversed(anillos[0])))
        bm.faces.new(anillos[-1])
    return _crear_malla(nombre, bm, material)


def _aro(nombre, ca, cb, radio, plano, desp_prof, lados=10, ancho_prof=0.036, grosor=0.026):
    pts = [
        (ca + math.cos(2.0 * math.pi * k / lados) * radio, cb + math.sin(2.0 * math.pi * k / lados) * radio)
        for k in range(lados)
    ]
    return cinta_plana(nombre, pts, ancho_prof=ancho_prof, espesor_rad=grosor, plano=plano, desp_prof=desp_prof, cerrar=True, material="hierro")


# ---------------------------------------------------------------------------
# 1. TRAMO MODULAR DE PASARELA (6.00 m largo Z x 1.64 m ancho X, y=0 suelo)
# ---------------------------------------------------------------------------


def construir_tramo(ruta_relativa="PasarelaMercado/pasarela_tramo.fbx"):
    limpiar_escena()
    piezas = []

    largo_z = 6.00
    hz = largo_z * 0.5
    x_bar = 0.785
    y_sup_viga = -0.022
    y_inf_viga = -0.215
    y_baranda = 0.945

    # 1. Dos vigas laterales caladas de hierro (cordones + celosía ligera Warren).
    for signo, lado in ((-1.0, "Oeste"), (1.0, "Este")):
        xv = signo * x_bar
        piezas.append(caja_u(f"CordonSup_{lado}", (xv, y_sup_viga, 0.0), (0.068, 0.044, largo_z), "hierro", subdiv=(1, 1, 4)))
        piezas.append(caja_u(f"CordonInf_{lado}", (xv, y_inf_viga, 0.0), (0.060, 0.034, largo_z), "hierro", subdiv=(1, 1, 4)))

        n_diag = 6
        paso_z = largo_z / n_diag
        for i in range(n_diag):
            za = -hz + i * paso_z
            zb = za + paso_z
            if i % 2 == 0:
                pa, pb = (xv, y_inf_viga + 0.015, za), (xv, y_sup_viga - 0.015, zb)
            else:
                pa, pb = (xv, y_sup_viga - 0.015, za), (xv, y_inf_viga + 0.015, zb)
            piezas.append(liston_u(f"DiagViga_{lado}_{i}", pa, pb, ancho=0.030, alto=0.032, material="hierro"))

        # 2. Baranda ligera de hierro forjado a juego con el Mercado (0,95 m de alto).
        piezas.append(caja_u(f"Pasamanos_{lado}", (xv, y_baranda, 0.0), (0.064, 0.044, largo_z), "hierro", subdiv=(1, 1, 4)))
        piezas.append(caja_u(f"ListonFriso_{lado}", (xv, 0.77, 0.0), (0.036, 0.030, largo_z), "hierro", subdiv=(1, 1, 2)))
        piezas.append(caja_u(f"Rodapie_{lado}", (xv, 0.09, 0.0), (0.040, 0.046, largo_z), "hierro", subdiv=(1, 1, 2)))

        # Montantes principales (extremos y centro) y barrotes intermedios.
        for idx_m, zm in enumerate((-2.95, 0.0, 2.95)):
            piezas.append(caja_u(f"Montante_{lado}_{idx_m}", (xv, 0.47, zm), (0.052, 0.94, 0.052), "hierro"))

        for idx_b, zb in enumerate((-2.25, -0.75, 0.75, 2.25)):
            piezas.append(caja_u(f"Barrote_{lado}_{idx_b}", (xv, 0.43, zb), (0.026, 0.68, 0.026), "hierro"))

        # Dos aros calados forjados centrados en cada medio tramo (sello del Mercado de Hierro).
        for idx_a, za in enumerate((-1.50, 1.50)):
            piezas.append(_aro(f"AroBaranda_{lado}_{idx_a}", za, 0.43, 0.21, plano="ZY", desp_prof=xv, lados=10, ancho_prof=0.034, grosor=0.024))

    # 3. Cinco travesaños inferiores de hierro.
    for idx_t, zt in enumerate((-2.88, -1.44, 0.0, 1.44, 2.88)):
        piezas.append(caja_u(f"Travesano_{idx_t}", (0.0, -0.09, zt), (x_bar * 2.0 - 0.06, 0.062, 0.054), "hierro"))

    # 4. Tarima de 6 lamas longitudinales de madera clara con rendijas de luz (cara superior exacta en y = 0.00).
    n_lamas = 6
    ancho_util = 1.48
    paso_x = ancho_util / n_lamas
    ancho_lama = paso_x * 0.84
    for i in range(n_lamas):
        xl = -ancho_util * 0.5 + (i + 0.5) * paso_x
        piezas.append(caja_u(f"LamaSuelo_{i}", (xl, -0.021, 0.0), (ancho_lama, 0.042, largo_z - 0.02), "madera", subdiv=(1, 1, 2)))

    mano_modular(
        piezas,
        amplitud=0.006,
        frecuencia=1.7,
        semilla=661,
        margen=0.18,
        limites_x=(-0.825, 0.825),
        limites_y=(-0.235, 0.970),
        limites_z=(-hz, hz),
        planos_y=(0.0,),
        planos_z=(-hz, hz),
    )

    return exportar_modelo(
        piezas,
        ruta_relativa,
        max_tris=1500,
        angulo_arista=45.0,
        apoyar_suelo=False,
        centrar_xy=False,
    )


# ---------------------------------------------------------------------------
# 2. MÉNSULA FORJADA SOBRE COLUMNA ALTA (x=0 centro columna -> x=+1.76)
# ---------------------------------------------------------------------------


def construir_mensula(ruta_relativa="PasarelaMercado/pasarela_mensula.fbx"):
    limpiar_escena()
    piezas = []

    # Abrazadera octogonal de hierro que ciñe el fuste de ColumnaAlta (ancho fuste ~0,26 m).
    r_col = 0.165 / math.cos(math.pi / 8.0)
    perfil_collar = [
        (r_col * 0.96, -0.82),
        (r_col * 1.12, -0.78),
        (r_col * 1.04, -0.68),
        (r_col * 1.04, -0.14),
        (r_col * 1.14, -0.06),
        (r_col * 0.96, -0.02),
    ]
    piezas.append(revolucion("CollarColumna", perfil_collar, centro=u(0.0, 0.0, 0.0), lados=8, material="hierro", rot_deg=(0.0, 0.0, 22.5)))

    # Brazo horizontal superior de apoyo bajo la pasarela (de x=0.12 a x=1.76).
    piezas.append(caja_u("BrazoSuperior", (0.94, -0.255, 0.0), (1.66, 0.062, 0.088), "hierro"))
    # Pletina de asiento en la punta exterior bajo la viga este.
    piezas.append(caja_u("ZapataExterior", (1.74, -0.255, 0.0), (0.11, 0.085, 0.12), "hierro"))

    # Arco cóncavo forjado desde el collar inferior (x=0.14, y=-0.80) hasta el apoyo exterior (x=1.68, y=-0.26).
    curva_arco = []
    for k in range(9):
        t = k / 8.0
        px = 0.14 + 1.54 * (t ** 0.92)
        py = -0.80 + 0.54 * (1.0 - (1.0 - t) ** 1.55)
        curva_arco.append((px, py))
    piezas.append(cinta_plana("ArcoMensula", curva_arco, ancho_prof=0.056, espesor_rad=0.044, plano="XY", desp_prof=0.0, cerrar=False, material="hierro"))

    # Dos aros calados decrecientes inscritos en la enjuta de la ménsula.
    piezas.append(_aro("VolutaGrande", 0.54, -0.42, 0.135, plano="XY", desp_prof=0.0, lados=10, ancho_prof=0.042, grosor=0.030))
    piezas.append(_aro("VolutaChica", 0.96, -0.35, 0.082, plano="XY", desp_prof=0.0, lados=8, ancho_prof=0.038, grosor=0.026))

    mano_modular(
        piezas,
        amplitud=0.006,
        frecuencia=1.9,
        semilla=662,
        margen=0.12,
        limites_y=(-0.84, -0.01),
        planos_y=(-0.22,),
    )

    return exportar_modelo(
        piezas,
        ruta_relativa,
        max_tris=700,
        angulo_arista=45.0,
        apoyar_suelo=False,
        centrar_xy=False,
    )


# ---------------------------------------------------------------------------
# 3. REMATE DE EXTREMO CON VANO DE ENTRADA PARA EL CAMINO DE TINTA
# ---------------------------------------------------------------------------


def construir_remate(ruta_relativa="PasarelaMercado/pasarela_remate.fbx"):
    limpiar_escena()
    piezas = []

    x_bar = 0.785
    # Viga de testa inferior a todo el ancho (x = -0.80 a +0.80).
    piezas.append(caja_u("TestaInferior", (0.0, -0.118, 0.0), (x_bar * 2.0 + 0.04, 0.23, 0.056), "hierro"))

    # Media baranda ornamental en el lado este (x = 0.00 a +0.785), dejando el vano limpio junto a la columna (x = -0.785..0.00).
    x0, x1 = -0.02, x_bar
    xm = (x0 + x1) * 0.5
    ancho = x1 - x0
    piezas.append(caja_u("PasamanosRemate", (xm, 0.945, 0.0), (ancho + 0.04, 0.044, 0.064), "hierro"))
    piezas.append(caja_u("FrisoRemate", (xm, 0.77, 0.0), (ancho, 0.030, 0.036), "hierro"))
    piezas.append(caja_u("RodapieRemate", (xm, 0.09, 0.0), (ancho, 0.046, 0.040), "hierro"))

    # Poste torneado de entrada en x = -0.02 con remate de bola forjada (marca el desembarco de la tinta).
    piezas.append(caja_u("PosteEntrada", (x0, 0.48, 0.0), (0.062, 0.96, 0.062), "hierro"))
    piezas.append(
        revolucion(
            "PomoEntrada",
            [(0.024, 0.96), (0.044, 0.99), (0.045, 1.015), (0.030, 1.035), (0.008, 1.045)],
            centro=u(x0, 0.0, 0.0),
            lados=8,
            material="hierro",
        )
    )

    # Aro calado central en el paño cerrado.
    piezas.append(_aro("AroRemate", xm, 0.43, 0.19, plano="XY", desp_prof=0.0, lados=10, ancho_prof=0.034, grosor=0.024))

    mano_modular(
        piezas,
        amplitud=0.005,
        frecuencia=2.0,
        semilla=663,
        margen=0.10,
        limites_y=(-0.235, 1.10),
        planos_y=(0.0,),
    )

    return exportar_modelo(
        piezas,
        ruta_relativa,
        max_tris=500,
        angulo_arista=45.0,
        apoyar_suelo=False,
        centrar_xy=False,
    )


def generar():
    print("=== Generando modelos de la pasarela del Mercado (Encargo 66) ===")
    construir_tramo()
    construir_mensula()
    construir_remate()
    print("=== Pasarela completada ===")


if __name__ == "__main__":
    generar()
