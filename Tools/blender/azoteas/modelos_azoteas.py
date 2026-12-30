"""Genera los modelos FBX propios de las cuatro azoteas (Encargo 58).

Exporta en Assets/PortSemblant/Modelos/Azoteas/:
  - azotea_cesta_ropa.fbx    : cesta de mimbre con ropa doblada
  - azotea_taburete.fbx      : taburete bajo de madera con cojín pintado (altura asiento 0,46 m)
  - azotea_trenza_pelo.fbx   : trenza tejida de tres cabos con lazo (origen en la nuca, cuelga hacia -Y)
  - azotea_peine_cuenco.fbx  : bandeja de madera con peine ancho y dos cuencos de loza
  - azotea_anafe_olla.fbx    : anafe de barro y hierro con brasas y olla de barro con guiso (asas en x=±0,31, y=0,68)
  - azotea_cuchara_madera.fbx: cuchara larga de madera con cuenco de guiso (origen en agarre de mano, cuenco en z=+0,50)
  - azotea_cuatro.fbx        : instrumento acústico de cuatro cuerdas (cuerdas en x=-0,04, clavijas en x=+0,63)
  - azotea_cajon.fbx         : cajón de madera de percusión (tapa superior a y=0,52 m)
  - azotea_linterna.fbx      : linterna de hierro forjado con globo cálido de noche
  - azotea_maceta_planta.fbx : maceta vidriada con hojas anchas pintadas
  - azotea_alfombra.fbx      : alfombra tejida redonda con orilla pintada

Uso:
    /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/azoteas/modelos_azoteas.py
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler, Vector

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
RAIZ_PROYECTO = os.path.abspath(os.path.join(DIR_ACTUAL, "..", "..", ".."))
CARPETA_SALIDA = os.path.join(RAIZ_PROYECTO, "Assets", "PortSemblant", "Modelos", "Azoteas")

# Paleta de vista previa por ranura funcional; ConstruirAzoteas asigna materiales PortSemblant/Grisalla con _TinteDirecto.
PALETA_AZOTEAS = {
    "madera": (0.62, 0.48, 0.34, 1.0),
    "madera_oscura": (0.30, 0.22, 0.16, 1.0),
    "mimbre": (0.72, 0.60, 0.40, 1.0),
    "barro": (0.64, 0.36, 0.26, 1.0),
    "ceramica": (0.82, 0.78, 0.70, 1.0),
    "hierro": (0.16, 0.16, 0.18, 1.0),
    "tela_a": (0.82, 0.50, 0.34, 1.0),
    "tela_b": (0.26, 0.56, 0.62, 1.0),
    "acento": (0.90, 0.72, 0.24, 1.0),
    "pelo": (0.14, 0.12, 0.14, 1.0),
    "cinta": (0.84, 0.28, 0.44, 1.0),
    "brasa": (0.95, 0.42, 0.16, 1.0),
    "guiso": (0.86, 0.46, 0.18, 1.0),
    "cuerda": (0.86, 0.80, 0.68, 1.0),
    "luz": (0.98, 0.90, 0.62, 1.0),
    "hoja": (0.24, 0.56, 0.38, 1.0),
}


def u(x, y, z):
    """Convierte (x, y, z) de Unity (Y arriba, Z frente) a Blender (Z arriba, Y frente)."""
    return Vector((x, z, y))


def limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)
    for mat_item in list(bpy.data.materials):
        bpy.data.materials.remove(mat_item)


def mat(nombre):
    existente = bpy.data.materials.get(nombre)
    if existente is not None:
        return existente
    m = bpy.data.materials.new(name=nombre)
    m.diffuse_color = PALETA_AZOTEAS.get(nombre, (0.6, 0.6, 0.6, 1.0))
    return m


def crear_obj(nombre, bm, material):
    mesh = bpy.data.meshes.new(nombre)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(nombre, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat(material))
    return obj


def aplicar_xform(bm, centro_b, rot_b=(0.0, 0.0, 0.0)):
    if any(abs(a) > 1e-6 for a in rot_b):
        m_rot = Euler([math.radians(a) for a in rot_b], "XYZ").to_matrix().to_4x4()
        bmesh.ops.transform(bm, matrix=m_rot, verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(centro_b), verts=bm.verts)


def caja_u(nombre, cx, cy, cz, sx, sy, sz, material="madera", rot_u=(0.0, 0.0, 0.0), bisel=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector((sx, sz, sy)), verts=bm.verts)
    if bisel > 0.0:
        bmesh.ops.bevel(
            bm, geom=list(bm.edges), offset=min(bisel, min(sx, sy, sz) * 0.25),
            segments=1, affect="EDGES", clamp_overlap=True
        )
    rx, ry, rz = rot_u
    aplicar_xform(bm, u(cx, cy, cz), (-rx, -rz, -ry))
    return crear_obj(nombre, bm, material)


def esfera_u(nombre, cx, cy, cz, rx, ry, rz, material="ceramica", seg_u=12, seg_v=8, rot_u=(0.0, 0.0, 0.0)):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg_u, v_segments=seg_v, radius=1.0)
    bmesh.ops.scale(bm, vec=Vector((rx, rz, ry)), verts=bm.verts)
    arx, ary, arz = rot_u
    aplicar_xform(bm, u(cx, cy, cz), (-arx, -arz, -ary))
    return crear_obj(nombre, bm, material)


def cilindro_u(nombre, x, y_base, z, alto, r_inf, r_sup=None, lados=12, material="madera", rot_u=(0.0, 0.0, 0.0), tapas=True):
    if r_sup is None:
        r_sup = r_inf
    bm = bmesh.new()
    an0 = [bm.verts.new((math.cos(2 * math.pi * i / lados) * r_inf, math.sin(2 * math.pi * i / lados) * r_inf, 0.0)) for i in range(lados)]
    an1 = [bm.verts.new((math.cos(2 * math.pi * i / lados) * r_sup, math.sin(2 * math.pi * i / lados) * r_sup, alto)) for i in range(lados)]
    for i in range(lados):
        ni = (i + 1) % lados
        bm.faces.new((an0[i], an0[ni], an1[ni], an1[i]))
    if tapas:
        if r_inf > 1e-5:
            c0 = bm.verts.new((0.0, 0.0, 0.0))
            for i in range(lados):
                bm.faces.new((c0, an0[(i + 1) % lados], an0[i]))
        if r_sup > 1e-5:
            c1 = bm.verts.new((0.0, 0.0, alto))
            for i in range(lados):
                bm.faces.new((c1, an1[i], an1[(i + 1) % lados]))
    rx, ry, rz = rot_u
    aplicar_xform(bm, u(x, y_base, z), (-rx, -rz, -ry))
    return crear_obj(nombre, bm, material)


def revolucion_u(nombre, perfil_ry, x, y_base, z, lados=14, material="barro", oval_z=1.0, tapas=True):
    bm = bmesh.new()
    filas = []
    for r, yl in perfil_ry:
        rf = max(r, 1e-4)
        an = [
            bm.verts.new((math.cos(2 * math.pi * i / lados) * rf, math.sin(2 * math.pi * i / lados) * rf * oval_z, yl))
            for i in range(lados)
        ]
        filas.append(an)
    for j in range(len(filas) - 1):
        for i in range(lados):
            ni = (i + 1) % lados
            bm.faces.new((filas[j][i], filas[j][ni], filas[j + 1][ni], filas[j + 1][i]))
    if tapas and len(filas) >= 2:
        c0 = bm.verts.new((0.0, 0.0, perfil_ry[0][1]))
        for i in range(lados):
            bm.faces.new((c0, filas[0][(i + 1) % lados], filas[0][i]))
        c1 = bm.verts.new((0.0, 0.0, perfil_ry[-1][1]))
        for i in range(lados):
            bm.faces.new((c1, filas[-1][i], filas[-1][(i + 1) % lados]))
    aplicar_xform(bm, u(x, y_base, z))
    return crear_obj(nombre, bm, material)


def liston_u(nombre, p0, p1, ancho, grosor, material="madera"):
    v0, v1 = u(*p0), u(*p1)
    d = v1 - v0
    largo = d.length
    if largo < 1e-5:
        return None
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector((ancho, grosor, largo)), verts=bm.verts)
    rot = d.normalized().to_track_quat("Z", "Y").to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=rot, verts=bm.verts)
    bmesh.ops.translate(bm, vec=(v0 + v1) * 0.5, verts=bm.verts)
    return crear_obj(nombre, bm, material)


def tubo_u(nombre, puntos_u, radio, lados=7, material="mimbre", cerrar=False):
    pts = [u(*p) for p in puntos_u]
    n = len(pts)
    if n < 2:
        return None
    bm = bmesh.new()
    anillos = []
    for i, p in enumerate(pts):
        if i == 0:
            t = (pts[1] - pts[0]).normalized()
        elif i == n - 1:
            t = (pts[-1] - pts[-2]).normalized()
        else:
            t = (pts[i + 1] - pts[i - 1]).normalized()
        ref = Vector((0.0, 0.0, 1.0)) if abs(t.z) < 0.92 else Vector((1.0, 0.0, 0.0))
        ex = t.cross(ref).normalized()
        ey = t.cross(ex).normalized()
        an = []
        for k in range(lados):
            a = 2.0 * math.pi * k / lados
            pos = p + (ex * math.cos(a) + ey * math.sin(a)) * radio
            an.append(bm.verts.new(pos))
        anillos.append(an)
    lim = n if cerrar else n - 1
    for i in range(lim):
        ni = (i + 1) % n
        for k in range(lados):
            nk = (k + 1) % lados
            bm.faces.new((anillos[i][k], anillos[i][nk], anillos[ni][nk], anillos[ni][k]))
    if not cerrar:
        c0 = bm.verts.new(pts[0])
        c1 = bm.verts.new(pts[-1])
        for k in range(lados):
            nk = (k + 1) % lados
            bm.faces.new((c0, anillos[0][nk], anillos[0][k]))
            bm.faces.new((c1, anillos[-1][k], anillos[-1][nk]))
    return crear_obj(nombre, bm, material)


def mano_de_dibujo(objetos, amplitud=0.008, frecuencia=4.0, semilla=1, proteger_suelo=True):
    for idx, obj in enumerate(objetos):
        if obj is None:
            continue
        mesh = obj.data
        s = semilla + idx * 1.13
        for v in mesh.vertices:
            bx, by, bz = v.co.x, v.co.y, v.co.z
            peso = min(1.0, max(0.0, bz) / 0.08) if proteger_suelo else 1.0
            dx = math.sin(by * frecuencia + bz * frecuencia * 0.7 + s * 1.7) * amplitud * peso
            dy = math.cos(bx * frecuencia + bz * frecuencia * 0.8 + s * 2.3) * amplitud * peso
            dz = math.sin(bx * frecuencia * 0.9 - by * frecuencia * 0.8 + s * 3.1) * amplitud * 0.5 * peso
            v.co.x += dx
            v.co.y += dy
            v.co.z += dz
        mesh.update()


def exportar(objetos, nombre_archivo, max_tris=2000, angulo_arista=48.0, apoyar_suelo=True):
    objetos = [o for o in objetos if o is not None]
    bpy.ops.object.select_all(action="DESELECT")
    for o in objetos:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objetos[0]
    if len(objetos) > 1:
        bpy.ops.object.join()

    obj = bpy.context.view_layer.objects.active
    nombre = os.path.splitext(nombre_archivo)[0]
    obj.name = nombre
    obj.data.name = nombre
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    grandes = [f for f in bm.faces if len(f.verts) > 4]
    if grandes:
        bmesh.ops.triangulate(bm, faces=grandes)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bm.verts and apoyar_suelo:
        min_z = min(v.co.z for v in bm.verts)
        if abs(min_z) > 1e-6:
            bmesh.ops.translate(bm, vec=Vector((0.0, 0.0, -min_z)), verts=bm.verts)
    bm.to_mesh(obj.data)
    bm.free()

    for poly in obj.data.polygons:
        poly.use_smooth = True
    if angulo_arista is not None and angulo_arista < 179.0:
        mod = obj.modifiers.new(name="Aristas", type="EDGE_SPLIT")
        mod.use_edge_angle = True
        mod.split_angle = math.radians(angulo_arista)
        mod.use_edge_sharp = True
        bpy.ops.object.modifier_apply(modifier=mod.name)

    obj.data.update()
    tris = sum(max(0, len(p.vertices) - 2) for p in obj.data.polygons)
    if tris == 0 or tris > max_tris:
        raise RuntimeError(f"{nombre_archivo}: {tris} tris fuera de rango (1..{max_tris})")

    os.makedirs(CARPETA_SALIDA, exist_ok=True)
    ruta_abs = os.path.join(CARPETA_SALIDA, nombre_archivo)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=ruta_abs,
        use_selection=True,
        object_types={"MESH"},
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        use_space_transform=True,
        bake_space_transform=True,
        axis_forward="Z",
        axis_up="Y",
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_tspace=False,
    )
    xs = [v.co.x for v in obj.data.vertices]
    ys = [v.co.y for v in obj.data.vertices]
    zs = [v.co.z for v in obj.data.vertices]
    print(
        f"[FBX Azotea] {nombre_archivo:26s} | tris={tris:4d}/{max_tris} | "
        f"dim=({max(xs)-min(xs):.2f}, {max(zs)-min(zs):.2f}, {max(ys)-min(ys):.2f}) | "
        f"mats={[m.name for m in obj.data.materials]}"
    )
    return tris


def construir_cesta_ropa():
    limpiar()
    piezas = []
    perfil = [(0.24, 0.0), (0.28, 0.08), (0.32, 0.22), (0.35, 0.34), (0.33, 0.35), (0.29, 0.20), (0.24, 0.06)]
    piezas.append(revolucion_u("cesta_cuerpo", perfil, 0.0, 0.0, 0.0, lados=14, material="mimbre", oval_z=0.76, tapas=True))
    # Borde trenzado y dos asas laterales.
    pts_borde = [(math.cos(2 * math.pi * i / 16) * 0.345, 0.345, math.sin(2 * math.pi * i / 16) * 0.262) for i in range(16)]
    piezas.append(tubo_u("cesta_borde", pts_borde, 0.024, lados=6, material="madera", cerrar=True))
    for sgn, tag in ((-1.0, "i"), (1.0, "d")):
        pts_asa = [
            (sgn * 0.33, 0.34, -0.09),
            (sgn * 0.38, 0.42, -0.05),
            (sgn * 0.38, 0.44, 0.05),
            (sgn * 0.33, 0.34, 0.09),
        ]
        piezas.append(tubo_u(f"asa_{tag}", pts_asa, 0.018, lados=6, material="madera"))
    # Pila de ropa limpia doblada rebosando la cesta.
    piezas.append(caja_u("ropa_1", -0.04, 0.33, 0.02, 0.44, 0.11, 0.34, "tela_a", rot_u=(2, 8, -3), bisel=0.025))
    piezas.append(caja_u("ropa_2", 0.03, 0.42, -0.02, 0.38, 0.10, 0.29, "tela_b", rot_u=(-3, -12, 2), bisel=0.024))
    piezas.append(caja_u("ropa_3", -0.02, 0.49, 0.01, 0.30, 0.08, 0.24, "acento", rot_u=(2, 16, -2), bisel=0.020))
    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=5.0, semilla=11)
    return exportar(piezas, "azotea_cesta_ropa.fbx", max_tris=1800)


def construir_taburete():
    limpiar()
    piezas = []
    # Asiento a altura exacta y = 0.46 m con cojín pintado encima (y = 0.46..0.50).
    piezas.append(cilindro_u("asiento", 0.0, 0.41, 0.0, 0.05, 0.23, 0.235, lados=10, material="madera"))
    piezas.append(esfera_u("cojin_asiento", 0.0, 0.475, 0.0, 0.19, 0.032, 0.19, material="acento", seg_u=10, seg_v=6))
    for i in range(4):
        ang = math.radians(45.0 + i * 90.0)
        ca, sa = math.cos(ang), math.sin(ang)
        piezas.append(liston_u(f"pata_{i}", (ca * 0.20, 0.0, sa * 0.20), (ca * 0.15, 0.42, sa * 0.15), 0.048, 0.048, "madera_oscura"))
        ni = (i + 1) % 4
        ang2 = math.radians(45.0 + ni * 90.0)
        cb, sb = math.cos(ang2), math.sin(ang2)
        h_tr = 0.14 if i % 2 == 0 else 0.18
        piezas.append(liston_u(f"trav_{i}", (ca * 0.18, h_tr, sa * 0.18), (cb * 0.18, h_tr, sb * 0.18), 0.032, 0.032, "madera"))
    mano_de_dibujo(piezas, amplitud=0.006, frecuencia=4.5, semilla=12)
    return exportar(piezas, "azotea_taburete.fbx", max_tris=1200)


def construir_trenza_pelo():
    """Trenza gruesa de tres cabos con dos mechones de arranque arriba y lazo vivo abajo."""
    limpiar()
    piezas = []
    # Dos mechones superiores convergiendo desde la nuca hacia el inicio de la trenza.
    piezas.append(tubo_u("mechon_izq", [(-0.075, 0.04, 0.03), (-0.045, -0.01, -0.01), (0.0, -0.05, -0.03)], 0.032, lados=7, material="pelo"))
    piezas.append(tubo_u("mechon_der", [(0.075, 0.04, 0.03), (0.045, -0.01, -0.01), (0.0, -0.05, -0.03)], 0.032, lados=7, material="pelo"))
    # 8 eslabones gruesos alternos izquierda/derecha muy legibles en color, grises y 320 px.
    for i in range(8):
        t = i / 7.0
        y = -0.05 - t * 0.36
        z = -0.03 - t * 0.085
        lado = -0.028 if i % 2 == 0 else 0.028
        r = 0.058 * (1.0 - t * 0.26)
        piezas.append(esfera_u(f"eslabon_{i}", lado, y, z, r * 1.18, r * 0.96, r * 0.90, "pelo", seg_u=8, seg_v=6, rot_u=(14, 0, 24 if i % 2 == 0 else -24)))
    piezas.append(esfera_u("punta_pelo", 0.0, -0.47, -0.125, 0.034, 0.068, 0.030, "pelo", seg_u=8, seg_v=6))
    # Lazo amplio en color vivo atado a y = -0.40.
    piezas.append(esfera_u("nudo_cinta", 0.0, -0.40, -0.115, 0.042, 0.032, 0.040, "cinta", seg_u=8, seg_v=6))
    piezas.append(esfera_u("lazo_i", -0.082, -0.395, -0.12, 0.076, 0.032, 0.024, "cinta", seg_u=8, seg_v=5, rot_u=(0, 14, 18)))
    piezas.append(esfera_u("lazo_d", 0.082, -0.395, -0.12, 0.076, 0.032, 0.024, "cinta", seg_u=8, seg_v=5, rot_u=(0, -14, -18)))
    piezas.append(caja_u("cola_cinta_i", -0.045, -0.485, -0.13, 0.032, 0.14, 0.014, "cinta", rot_u=(10, 0, -14)))
    piezas.append(caja_u("cola_cinta_d", 0.048, -0.480, -0.13, 0.032, 0.13, 0.014, "cinta", rot_u=(10, 0, 16)))
    mano_de_dibujo(piezas, amplitud=0.004, frecuencia=7.0, semilla=13, proteger_suelo=False)
    return exportar(piezas, "azotea_trenza_pelo.fbx", max_tris=1800, apoyar_suelo=False)


def construir_peine_cuenco():
    limpiar()
    piezas = []
    # Bandeja baja de madera.
    piezas.append(caja_u("bandeja", 0.0, 0.018, 0.0, 0.54, 0.036, 0.34, "madera", bisel=0.008))
    # Dos cuencos de loza con aceite y horquillas.
    perfil_c = [(0.065, 0.0), (0.095, 0.045), (0.105, 0.095), (0.094, 0.098), (0.082, 0.045), (0.055, 0.018)]
    piezas.append(revolucion_u("cuenco_a", perfil_c, -0.14, 0.036, -0.03, lados=12, material="ceramica"))
    piezas.append(revolucion_u("cuenco_b", [(r * 0.82, y * 0.88) for r, y in perfil_c], 0.04, 0.036, 0.05, lados=12, material="acento"))
    # Peine ancho de madera tumbado sobre la bandeja.
    piezas.append(caja_u("peine_lomo", 0.16, 0.052, -0.04, 0.032, 0.018, 0.18, "madera_oscura", rot_u=(0, 22, 0)))
    for k in range(6):
        z_d = -0.11 + k * 0.028
        piezas.append(caja_u(f"diente_{k}", 0.125, 0.048, z_d, 0.055, 0.010, 0.011, "madera_oscura", rot_u=(0, 22, 0)))
    mano_de_dibujo(piezas, amplitud=0.003, frecuencia=8.0, semilla=14)
    return exportar(piezas, "azotea_peine_cuenco.fbx", max_tris=1400)


def construir_anafe_olla():
    """Anafe de barro con brasas encendidas y olla ancha de barro con asas en x=±0,31, y=0,68."""
    limpiar()
    piezas = []
    # Anafe (brazier) y = 0..0.46.
    perfil_anafe = [(0.23, 0.0), (0.26, 0.18), (0.28, 0.42), (0.26, 0.46), (0.22, 0.46), (0.20, 0.34)]
    piezas.append(revolucion_u("anafe_cuerpo", perfil_anafe, 0.0, 0.0, 0.0, lados=14, material="hierro"))
    # Boca frontal con brasas vivas pintadas.
    piezas.append(caja_u("boca_marco", 0.0, 0.21, 0.25, 0.22, 0.20, 0.06, "hierro"))
    piezas.append(esfera_u("brasa_centro", 0.0, 0.18, 0.22, 0.11, 0.08, 0.09, "brasa", seg_u=8, seg_v=6))
    # Aro de refuerzo.
    for i in range(3):
        ang = math.radians(i * 120.0 + 30.0)
        piezas.append(caja_u(f"apoyo_{i}", math.cos(ang) * 0.23, 0.46, math.sin(ang) * 0.23, 0.06, 0.05, 0.06, "hierro"))

    # Olla ancha de barro (y = 0.44..0.81).
    perfil_olla = [
        (0.18, 0.0), (0.27, 0.08), (0.31, 0.19), (0.29, 0.30), (0.25, 0.35),
        (0.28, 0.37), (0.24, 0.37), (0.22, 0.32), (0.24, 0.22),
    ]
    piezas.append(revolucion_u("olla_barro", perfil_olla, 0.0, 0.44, 0.0, lados=14, material="barro", tapas=True))
    # Superficie de guiso caliente dentro de la boca (y = 0.77).
    piezas.append(cilindro_u("guiso_superficie", 0.0, 0.75, 0.0, 0.025, 0.235, 0.235, lados=12, material="guiso"))
    # Dos asas curvas firmes en x = ±0.31, y = 0.68 (punto de apoyo para mano izquierda de quien cocina).
    for sgn, tag in ((-1.0, "i"), (1.0, "d")):
        pts_asa = [
            (sgn * 0.26, 0.73, 0.0),
            (sgn * 0.34, 0.71, 0.0),
            (sgn * 0.34, 0.64, 0.0),
            (sgn * 0.28, 0.61, 0.0),
        ]
        piezas.append(tubo_u(f"asa_olla_{tag}", pts_asa, 0.020, lados=6, material="barro"))
    mano_de_dibujo(piezas, amplitud=0.007, frecuencia=5.0, semilla=15)
    return exportar(piezas, "azotea_anafe_olla.fbx", max_tris=1800)


def construir_cuchara_madera():
    """Cuchara larga de madera: origen (0,0,0) = agarre de la mano; cuenco en z=+0.50."""
    limpiar()
    piezas = []
    pts_mango = [
        (0.0, 0.0, -0.10),
        (0.0, 0.0, 0.0),
        (0.0, -0.005, 0.22),
        (0.0, -0.015, 0.42),
    ]
    piezas.append(tubo_u("mango_cuchara", pts_mango, 0.017, lados=7, material="madera"))
    piezas.append(esfera_u("cuenco_cuchara", 0.0, -0.022, 0.495, 0.056, 0.028, 0.078, "madera", seg_u=10, seg_v=7))
    piezas.append(esfera_u("caldo_cuchara", 0.0, -0.005, 0.495, 0.044, 0.016, 0.062, "guiso", seg_u=8, seg_v=6))
    mano_de_dibujo(piezas, amplitud=0.003, frecuencia=8.0, semilla=16, proteger_suelo=False)
    return exportar(piezas, "azotea_cuchara_madera.fbx", max_tris=900, apoyar_suelo=False)


def construir_cuatro():
    """Cuatro/guitarra acústica pintada: cuerpo en x=-0.20..+0.34, cuerdas x=+0.08, clavijas x=-0.52, frente +Z.
    Así al sostenerlo sobre el regazo mirando a +Z, la mano izquierda (-X) afina las clavijas y la derecha (+X) puntea."""
    limpiar()
    piezas = []
    # Cuerpo en ocho centrado cerca de x=+0.14 (lóbulo inferior en +X, mástil hacia -X).
    piezas.append(esfera_u("lobulo_inf", 0.24, 0.0, 0.0, 0.18, 0.165, 0.058, "madera", seg_u=14, seg_v=8))
    piezas.append(esfera_u("lobulo_sup", -0.02, 0.0, 0.0, 0.14, 0.132, 0.055, "madera", seg_u=14, seg_v=8))
    piezas.append(caja_u("cintura", 0.10, 0.0, 0.0, 0.18, 0.20, 0.102, "madera", bisel=0.016))
    # Boca oscura + aro decorativo pintado + puente (frente +Z).
    piezas.append(cilindro_u("boca_aro", 0.07, 0.0, 0.054, 0.012, 0.062, 0.062, lados=12, material="acento", rot_u=(90, 0, 0)))
    piezas.append(cilindro_u("boca_centro", 0.07, 0.0, 0.059, 0.012, 0.046, 0.046, lados=12, material="madera_oscura", rot_u=(90, 0, 0)))
    piezas.append(caja_u("puente", 0.23, 0.0, 0.060, 0.036, 0.13, 0.018, "madera_oscura"))
    # Mástil y diapasón (-X de -0.12 a -0.46).
    piezas.append(caja_u("mastil", -0.29, 0.0, 0.018, 0.36, 0.054, 0.036, "madera_oscura", bisel=0.005))
    # Clavijero inclinado (-X de -0.46 a -0.60) con 4 clavijas bien legibles.
    piezas.append(caja_u("clavijero", -0.53, 0.0, 0.008, 0.14, 0.072, 0.026, "madera", rot_u=(0, -8, 0), bisel=0.004))
    for k, (px, py) in enumerate([(-0.50, 0.048), (-0.56, 0.048), (-0.50, -0.048), (-0.56, -0.048)]):
        piezas.append(esfera_u(f"clavija_{k}", px, py, 0.008, 0.016, 0.024, 0.012, "acento", seg_u=6, seg_v=5))
    # 4 cuerdas claras desde el puente hasta el clavijero.
    for k in range(4):
        sy = -0.021 + k * 0.014
        piezas.append(liston_u(f"cuerda_{k}", (0.23, sy, 0.069), (-0.49, sy * 0.75, 0.039), 0.0045, 0.0045, "cuerda"))
    mano_de_dibujo(piezas, amplitud=0.003, frecuencia=6.0, semilla=17, proteger_suelo=False)
    return exportar(piezas, "azotea_cuatro.fbx", max_tris=1800, apoyar_suelo=False)


def construir_cajon():
    """Cajón peruano/caribeño de madera para llevar el pulso con las manos (tapa superior a y=0.52)."""
    limpiar()
    piezas = []
    piezas.append(caja_u("cuerpo_cajon", 0.0, 0.26, 0.0, 0.36, 0.52, 0.34, "madera", bisel=0.010))
    piezas.append(caja_u("tapa_frontal", 0.0, 0.26, 0.172, 0.33, 0.49, 0.014, "acento"))
    piezas.append(cilindro_u("boca_cajon", 0.0, 0.25, -0.174, 0.014, 0.072, 0.072, lados=12, material="madera_oscura", rot_u=(90, 0, 0)))
    mano_de_dibujo(piezas, amplitud=0.005, frecuencia=5.0, semilla=18)
    return exportar(piezas, "azotea_cajon.fbx", max_tris=900)


def construir_linterna():
    """Linterna de azotea nocturna con armazón de hierro y globo cálido."""
    limpiar()
    piezas = []
    piezas.append(cilindro_u("base_linterna", 0.0, 0.0, 0.0, 0.07, 0.13, 0.11, lados=10, material="hierro"))
    piezas.append(esfera_u("globo_luz", 0.0, 0.20, 0.0, 0.095, 0.135, 0.095, "luz", seg_u=12, seg_v=8))
    piezas.append(cilindro_u("sombrero_linterna", 0.0, 0.33, 0.0, 0.09, 0.14, 0.04, lados=10, material="hierro"))
    for i in range(4):
        ang = math.radians(45.0 + i * 90.0)
        ca, sa = math.cos(ang), math.sin(ang)
        piezas.append(liston_u(f"varilla_{i}", (ca * 0.11, 0.06, sa * 0.11), (ca * 0.12, 0.34, sa * 0.12), 0.014, 0.014, "hierro"))
    pts_aro = [(math.cos(2 * math.pi * i / 10) * 0.048, 0.44 + math.sin(2 * math.pi * i / 10) * 0.048, 0.0) for i in range(10)]
    piezas.append(tubo_u("aro_linterna", pts_aro, 0.009, lados=5, material="hierro", cerrar=True))
    mano_de_dibujo(piezas, amplitud=0.004, frecuencia=7.0, semilla=19)
    return exportar(piezas, "azotea_linterna.fbx", max_tris=1200)


def construir_maceta_planta():
    """Maceta de barro vidriado con hojas anchas pintadas (da altura y color vivo)."""
    limpiar()
    piezas = []
    perfil = [(0.13, 0.0), (0.17, 0.16), (0.20, 0.30), (0.22, 0.34), (0.18, 0.34), (0.16, 0.26)]
    piezas.append(revolucion_u("maceta", perfil, 0.0, 0.0, 0.0, lados=12, material="ceramica"))
    piezas.append(esfera_u("tierra", 0.0, 0.29, 0.0, 0.16, 0.04, 0.16, "madera_oscura", seg_u=8, seg_v=5))
    for i in range(7):
        ang = i * (360.0 / 7.0) + 12.0
        rad = math.radians(ang)
        largo = 0.28 + (i % 3) * 0.07
        inclin = 28.0 + (i % 2) * 18.0
        px = math.cos(rad) * (largo * 0.52)
        pz = math.sin(rad) * (largo * 0.52)
        py = 0.46 + (i % 3) * 0.07
        piezas.append(
            esfera_u(
                f"hoja_{i}", px, py, pz,
                largo * 0.55, 0.025, 0.085,
                "hoja" if i != 2 else "acento",
                seg_u=8, seg_v=5,
                rot_u=(0.0, -ang, inclin),
            )
        )
    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=5.5, semilla=20)
    return exportar(piezas, "azotea_maceta_planta.fbx", max_tris=1400)


def construir_alfombra():
    """Alfombra tejida redonda con doble cenefa pintada para asentar cada refugio."""
    limpiar()
    piezas = []
    piezas.append(cilindro_u("disco_ext", 0.0, 0.0, 0.0, 0.022, 1.42, 1.40, lados=18, material="tela_a"))
    piezas.append(cilindro_u("disco_med", 0.0, 0.004, 0.0, 0.022, 1.08, 1.06, lados=18, material="tela_b"))
    piezas.append(cilindro_u("disco_cen", 0.0, 0.008, 0.0, 0.022, 0.62, 0.60, lados=16, material="acento"))
    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=2.4, semilla=21)
    return exportar(piezas, "azotea_alfombra.fbx", max_tris=800)


def construir_tela_cornisa():
    """Tela pintada doblada suavemente sobre un pretil (origen en el borde superior, cae hacia -Y y +Z)."""
    limpiar()
    piezas = []
    # Malla de tela con pliegues orgánicos que cubre el lomo del pretil (z=-0.30..0) y cae hacia la calle (+Z, y=0..-0.62).
    bm = bmesh.new()
    nx, nv = 10, 10
    ancho = 0.86
    grosor = 0.022
    filas_ext = []
    filas_int = []
    for iv in range(nv + 1):
        fv = iv / nv
        if fv <= 0.30:
            t = fv / 0.30
            cy = 0.028 * math.sin(t * math.pi * 0.5)
            cz = -0.30 + 0.32 * t
        else:
            t = (fv - 0.30) / 0.70
            cy = 0.028 - 0.64 * t
            cz = 0.02 + 0.055 * math.sin(t * math.pi * 0.85) + 0.035 * (t * t)
        f_ext = []
        f_int = []
        for ix in range(nx + 1):
            fx = ix / nx
            u_x = (fx - 0.5) * ancho
            # Pliegues blandos en el borde inferior y caída asimétrica pintada.
            caida_extra = -0.09 * math.sin(fx * math.pi * 2.0 + 0.6) * max(0.0, fv - 0.30)
            pliegue_z = 0.036 * math.sin(fx * math.pi * 3.5 + 0.4) * max(0.0, fv - 0.22)
            p_ext = u(u_x, cy + caida_extra, cz + pliegue_z)
            p_int = u(u_x, cy + caida_extra - (grosor if fv <= 0.30 else 0.0), cz + pliegue_z - (0.0 if fv <= 0.30 else grosor))
            f_ext.append(bm.verts.new(p_ext))
            f_int.append(bm.verts.new(p_int))
        filas_ext.append(f_ext)
        filas_int.append(f_int)

    for iv in range(nv):
        for ix in range(nx):
            bm.faces.new((filas_ext[iv][ix], filas_ext[iv][ix + 1], filas_ext[iv + 1][ix + 1], filas_ext[iv + 1][ix]))
            bm.faces.new((filas_int[iv][ix], filas_int[iv + 1][ix], filas_int[iv + 1][ix + 1], filas_int[iv][ix + 1]))
    # Cierra los bordes.
    for ix in range(nx):
        bm.faces.new((filas_ext[0][ix], filas_int[0][ix], filas_int[0][ix + 1], filas_ext[0][ix + 1]))
        bm.faces.new((filas_ext[nv][ix], filas_ext[nv][ix + 1], filas_int[nv][ix + 1], filas_int[nv][ix]))
    for iv in range(nv):
        bm.faces.new((filas_ext[iv][0], filas_ext[iv + 1][0], filas_int[iv + 1][0], filas_int[iv][0]))
        bm.faces.new((filas_ext[iv][nx], filas_int[iv][nx], filas_int[iv + 1][nx], filas_ext[iv + 1][nx]))

    piezas.append(crear_obj("tela_cornisa", bm, "tela_a"))
    # Cenefa pintada cerca del dobladillo inferior.
    pts_cenefa = [
        ((i / 8.0 - 0.5) * (ancho * 0.94),
         -0.50 - 0.06 * math.sin((i / 8.0) * math.pi * 2.0 + 0.6),
         0.088 + 0.032 * math.sin((i / 8.0) * math.pi * 3.5 + 0.4))
        for i in range(9)
    ]
    piezas.append(tubo_u("cenefa_tela", pts_cenefa, 0.022, lados=6, material="acento"))
    return exportar(piezas, "azotea_tela_cornisa.fbx", max_tris=1200, apoyar_suelo=False)


def construir_prenda_tendida():
    """Prenda blanda colgada en una cuerda con dos pinzas de madera (origen en la cuerda y=0, cuelga hacia -Y)."""
    limpiar()
    piezas = []
    bm = bmesh.new()
    nx, ny = 8, 8
    ancho, alto = 0.82, 0.92
    filas_a, filas_b = [], []
    for iy in range(ny + 1):
        fy = iy / ny
        fa, fb = [], []
        for ix in range(nx + 1):
            fx = ix / nx
            ux = (fx - 0.5) * ancho * (1.0 + 0.08 * fy)
            uy = -fy * alto - 0.04 * math.sin(fx * math.pi) * fy
            uz = 0.055 * math.sin(fx * math.pi * 2.5 + 0.5) * fy + 0.065 * (fy * fy)
            fa.append(bm.verts.new(u(ux, uy, uz)))
            fb.append(bm.verts.new(u(ux, uy, uz - 0.020)))
        filas_a.append(fa)
        filas_b.append(fb)
    for iy in range(ny):
        for ix in range(nx):
            bm.faces.new((filas_a[iy][ix], filas_a[iy][ix + 1], filas_a[iy + 1][ix + 1], filas_a[iy + 1][ix]))
            bm.faces.new((filas_b[iy][ix], filas_b[iy + 1][ix], filas_b[iy + 1][ix + 1], filas_b[iy][ix + 1]))
    # Cierra bordes y recalcula normales hacia fuera para que la prenda se vea por ambas caras.
    for ix in range(nx):
        bm.faces.new((filas_a[0][ix], filas_b[0][ix], filas_b[0][ix + 1], filas_a[0][ix + 1]))
        bm.faces.new((filas_a[ny][ix], filas_a[ny][ix + 1], filas_b[ny][ix + 1], filas_b[ny][ix]))
    for iy in range(ny):
        bm.faces.new((filas_a[iy][0], filas_a[iy + 1][0], filas_b[iy + 1][0], filas_b[iy][0]))
        bm.faces.new((filas_a[iy][nx], filas_b[iy][nx], filas_b[iy + 1][nx], filas_a[iy + 1][nx]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    piezas.append(crear_obj("prenda_cuerpo", bm, "tela_a"))
    # Dos pinzas de madera sujetando arriba.
    piezas.append(caja_u("pinza_i", -0.28, 0.03, 0.0, 0.032, 0.095, 0.038, "madera", rot_u=(0, 0, 8)))
    piezas.append(caja_u("pinza_d", 0.28, 0.03, 0.0, 0.032, 0.095, 0.038, "madera", rot_u=(0, 0, -6)))
    return exportar(piezas, "azotea_prenda_tendida.fbx", max_tris=900, apoyar_suelo=False)


def construir_tabla_cuencos():
    """Tabla de cocina de madera con verduras pintadas y dos cuencos de barro para la azotea de Almacenes."""
    limpiar()
    piezas = []
    piezas.append(caja_u("tabla_cortar", 0.0, 0.02, 0.0, 0.52, 0.04, 0.34, "madera", bisel=0.009))
    perfil_c = [(0.06, 0.0), (0.095, 0.05), (0.105, 0.10), (0.092, 0.10), (0.075, 0.045), (0.05, 0.018)]
    piezas.append(revolucion_u("cuenco_especias", perfil_c, -0.14, 0.04, -0.02, lados=12, material="ceramica"))
    piezas.append(revolucion_u("cuenco_caldo", [(r * 0.85, y * 0.90) for r, y in perfil_c], 0.06, 0.04, 0.05, lados=12, material="barro"))
    # Tres trozos de verdura / ají cálido sobre la tabla.
    piezas.append(esfera_u("verdura_1", 0.16, 0.065, -0.06, 0.055, 0.035, 0.045, "hoja", seg_u=8, seg_v=5))
    piezas.append(esfera_u("verdura_2", 0.19, 0.060, 0.01, 0.042, 0.030, 0.038, "acento", seg_u=8, seg_v=5))
    piezas.append(esfera_u("verdura_3", 0.12, 0.058, -0.09, 0.045, 0.028, 0.035, "guiso", seg_u=8, seg_v=5))
    mano_de_dibujo(piezas, amplitud=0.004, frecuencia=7.0, semilla=22)
    return exportar(piezas, "azotea_tabla_cuencos.fbx", max_tris=1200)


def construir_vapor():
    """Brizna suave y pálida de vapor de caldo (sin bordes chillones ni obstruir rostros)."""
    limpiar()
    piezas = []
    # Dos rizos pálidos y livianos subiendo con suavidad (altura ~0,58 m).
    pts_a = [
        (math.sin(t * math.pi * 1.6) * 0.085, t * 0.58, math.cos(t * math.pi * 1.4) * 0.065)
        for t in [i / 9.0 for i in range(10)]
    ]
    pts_b = [
        (math.cos(t * math.pi * 1.5 + 0.9) * 0.065, 0.08 + t * 0.48, math.sin(t * math.pi * 1.6) * 0.055)
        for t in [i / 8.0 for i in range(9)]
    ]
    piezas.append(tubo_u("vapor_hebra_a", pts_a, 0.024, lados=6, material="vapor"))
    piezas.append(tubo_u("vapor_hebra_b", pts_b, 0.018, lados=6, material="vapor"))
    return exportar(piezas, "azotea_vapor.fbx", max_tris=800, apoyar_suelo=False)


def construir_charco_agua():
    """Charcos irregulares de agua derramada al tender la ropa en el suelo despejado de Mercado 1."""
    limpiar()
    piezas = []

    def disco_organico(nombre, cx, cz, rx, rz, semilla, mat, altura=0.014, segs=22):
        bm = bmesh.new()
        centro_inf = bm.verts.new(u(cx, 0.0, cz))
        centro_sup = bm.verts.new(u(cx, altura, cz))
        anillo_inf = []
        anillo_sup = []
        for i in range(segs):
            ang = 2.0 * math.pi * i / segs
            ondeo = (
                1.0
                + 0.22 * math.sin(ang * 2.0 + semilla)
                + 0.14 * math.cos(ang * 3.0 - semilla * 1.3)
                + 0.08 * math.sin(ang * 5.0 + semilla * 0.7)
            )
            px = cx + math.cos(ang) * rx * ondeo
            pz = cz + math.sin(ang) * rz * ondeo
            anillo_inf.append(bm.verts.new(u(px, 0.0, pz)))
            anillo_sup.append(bm.verts.new(u(px, altura, pz)))
        for i in range(segs):
            ni = (i + 1) % segs
            bm.faces.new((centro_sup, anillo_sup[i], anillo_sup[ni]))
            bm.faces.new((centro_inf, anillo_inf[ni], anillo_inf[i]))
            bm.faces.new((anillo_inf[i], anillo_inf[ni], anillo_sup[ni], anillo_sup[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        return crear_obj(nombre, bm, mat)

    # Dos charcos asimétricos + tres salpicaduras suaves (ningún círculo concéntrico).
    piezas.append(disco_organico("charco_principal", -0.18, 0.08, 0.78, 0.52, 1.2, "agua", altura=0.014))
    piezas.append(disco_organico("charco_brillo", -0.14, 0.12, 0.44, 0.28, 2.7, "agua_clara", altura=0.020))
    piezas.append(disco_organico("charco_secundario", 0.62, -0.34, 0.42, 0.30, 4.1, "agua", altura=0.014))
    piezas.append(disco_organico("gota_1", 0.36, 0.46, 0.14, 0.11, 5.5, "agua", altura=0.013, segs=12))
    piezas.append(disco_organico("gota_2", -0.82, -0.32, 0.18, 0.13, 6.8, "agua_clara", altura=0.013, segs=12))
    return exportar(piezas, "azotea_charco_agua.fbx", max_tris=900)


def construir_ropa_suelo():
    """Montoncito de ropa caída/doblada y barreño bajo de lavadero junto al suelo mojado de Mercado 1."""
    limpiar()
    piezas = []
    # Barreño ovalado bajo de barro/latón con agua.
    perfil = [(0.20, 0.0), (0.24, 0.10), (0.28, 0.22), (0.26, 0.23), (0.22, 0.12)]
    piezas.append(revolucion_u("barreno", perfil, -0.36, 0.0, 0.10, lados=14, material="ceramica"))
    piezas.append(cilindro_u("agua_barreno", -0.36, 0.15, 0.10, 0.02, 0.23, 0.23, lados=14, material="agua_clara"))
    # Dos paños blandos caídos y arrugados sobre el suelo junto al barreño.
    piezas.append(esfera_u("ropa_caida_1", 0.18, 0.06, -0.06, 0.34, 0.07, 0.24, "tela_a", seg_u=12, seg_v=7, rot_u=(0, 24, 0)))
    piezas.append(esfera_u("ropa_caida_2", 0.34, 0.09, 0.08, 0.25, 0.08, 0.19, "acento", seg_u=11, seg_v=6, rot_u=(4, -18, 3)))
    piezas.append(esfera_u("ropa_caida_3", 0.02, 0.11, 0.04, 0.20, 0.06, 0.16, "tela_b", seg_u=10, seg_v=6, rot_u=(-3, 42, 0)))
    mano_de_dibujo(piezas, amplitud=0.012, frecuencia=4.8, semilla=24)
    return exportar(piezas, "azotea_ropa_suelo.fbx", max_tris=1200)


def construir_estera_cocina():
    """Estera rectangular tejida sobre tarima baja de tablones para la azotea de Almacenes (nada circular)."""
    limpiar()
    piezas = []
    # Base de 7 tablones irregulares de madera bajo la estera.
    for i in range(7):
        tz = -0.96 + i * 0.32
        largo = 2.66 + (i % 2) * 0.08 - (i % 3) * 0.04
        piezas.append(caja_u(f"tablon_{i}", (i % 2 - 0.5) * 0.04, 0.015, tz, largo, 0.030, 0.28, "madera", bisel=0.005))
    # Estera rectangular tejida encima con franjas transversales pintadas.
    piezas.append(caja_u("estera_cuerpo", 0.0, 0.036, 0.0, 2.34, 0.018, 1.82, "mimbre", bisel=0.006))
    for sgn, tag in ((-1.0, "i"), (1.0, "d")):
        piezas.append(caja_u(f"cenefa_ext_{tag}", sgn * 0.96, 0.042, 0.0, 0.18, 0.014, 1.80, "tela_b"))
        piezas.append(caja_u(f"cenefa_int_{tag}", sgn * 0.78, 0.042, 0.0, 0.09, 0.014, 1.80, "tela_a"))
        # Flecos cortos en los extremos largos.
        for k in range(7):
            fz = -0.78 + k * 0.26
            piezas.append(caja_u(f"fleco_{tag}_{k}", sgn * 1.22, 0.032, fz, 0.14, 0.010, 0.05, "acento"))
    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=3.0, semilla=25)
    return exportar(piezas, "azotea_estera_cocina.fbx", max_tris=1200)


def construir_manta_retazos():
    """Manta nocturna de retazos irregulares cosidos a mano para Barrio Viejo (silueta asimétrica, nada de diana)."""
    limpiar()
    piezas = []
    # 11 retazos rectangulares/trapezoidales de distintos tamaños, giros leves y colores cosidos con ligero solape.
    retazos = [
        # (x, z, sx, sz, rotY, yOff, mat)
        (-0.82, -0.58, 0.86, 0.78, 3.0, 0.016, "tela_b"),
        ( 0.04, -0.62, 0.94, 0.74, -2.5, 0.018, "acento"),
        ( 0.86, -0.46, 0.82, 0.84, 4.0, 0.016, "tela_a"),
        (-0.94,  0.14, 0.78, 0.72, -3.5, 0.017, "barro"),
        (-0.14,  0.06, 0.92, 0.76, 1.8, 0.020, "tela_a"),
        ( 0.72,  0.22, 0.88, 0.68, -2.0, 0.018, "tela_b"),
        (-0.62,  0.76, 0.86, 0.64, 5.0, 0.016, "mimbre"),
        ( 0.24,  0.72, 0.92, 0.66, -4.0, 0.019, "hoja"),
        ( 0.98,  0.66, 0.56, 0.58, 7.0, 0.015, "acento"),
        (-1.26, -0.18, 0.44, 0.70, -6.0, 0.015, "hoja"),
        ( 0.36, -0.96, 0.68, 0.44, 5.5, 0.015, "barro"),
    ]
    for idx, (rx, rz, sx, sz, ry, yo, mat) in enumerate(retazos):
        piezas.append(caja_u(f"retazo_{idx}", rx, yo, rz, sx, 0.020, sz, mat, rot_u=(0.0, ry, 0.0), bisel=0.005))
    mano_de_dibujo(piezas, amplitud=0.011, frecuencia=3.2, semilla=26)
    return exportar(piezas, "azotea_manta_retazos.fbx", max_tris=1200)


def construir_jardinera_hierbas():
    """Jardinera rectangular baja de barro/madera con hierbas aromáticas tupidas (albahaca, romero, orégano)."""
    limpiar()
    piezas = []
    piezas.append(caja_u("cajon_jardinera", 0.0, 0.16, 0.0, 0.90, 0.32, 0.34, "barro", bisel=0.012))
    piezas.append(caja_u("borde_jardinera", 0.0, 0.31, 0.0, 0.95, 0.05, 0.39, "madera", bisel=0.008))
    piezas.append(caja_u("tierra_jardinera", 0.0, 0.28, 0.0, 0.82, 0.04, 0.28, "madera_oscura"))
    # Matas irregulares de distintas alturas y tonos (hoja + brotes cálidos).
    for i in range(11):
        px = -0.34 + (i / 10.0) * 0.68 + math.sin(i * 2.1) * 0.03
        pz = math.cos(i * 1.7) * 0.08
        alt = 0.40 + (i % 3) * 0.075
        rx = 0.085 + (i % 2) * 0.025
        ry = 0.11 + (i % 3) * 0.035
        mat = "hoja" if i not in (3, 8) else "acento"
        piezas.append(esfera_u(f"mata_{i}", px, alt, pz, rx, ry, rx * 0.85, mat, seg_u=7, seg_v=5, rot_u=(i * 7, i * 29, (i % 3 - 1) * 14)))
    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=6.0, semilla=27)
    return exportar(piezas, "azotea_jardinera_hierbas.fbx", max_tris=1400)


def construir_maceta_alta_agave():
    """Tinaja alta y estrecha de barro cocido con pencas erguidas de agave/sábila."""
    limpiar()
    piezas = []
    perfil = [(0.11, 0.0), (0.17, 0.18), (0.19, 0.36), (0.14, 0.50), (0.16, 0.56), (0.13, 0.56), (0.12, 0.44)]
    piezas.append(revolucion_u("tinaja_alta", perfil, 0.0, 0.0, 0.0, lados=12, material="barro"))
    piezas.append(esfera_u("tierra_alta", 0.0, 0.50, 0.0, 0.12, 0.03, 0.12, "madera_oscura", seg_u=8, seg_v=4))
    # 8 pencas altas y estilizadas en corona ascendente.
    for i in range(8):
        ang = i * 45.0 + (i % 2) * 11.0
        rad = math.radians(ang)
        largo = 0.42 + (i % 3) * 0.08
        inclin = 62.0 - (i % 2) * 14.0
        dist = 0.07 + (0.04 if i % 2 else 0.0)
        px = math.cos(rad) * dist
        pz = math.sin(rad) * dist
        py = 0.58 + largo * 0.38
        piezas.append(
            esfera_u(
                f"penca_{i}", px, py, pz,
                largo * 0.52, 0.022, 0.048,
                "hoja",
                seg_u=7, seg_v=5,
                rot_u=(0.0, -ang, inclin),
            )
        )
    mano_de_dibujo(piezas, amplitud=0.007, frecuencia=5.5, semilla=28)
    return exportar(piezas, "azotea_maceta_alta_agave.fbx", max_tris=1400)


def construir_maceta_colgante():
    """Cuenco bajo de barro con enredadera caída para pretiles y bancos (rompe la repetición de macetas)."""
    limpiar()
    piezas = []
    perfil = [(0.15, 0.0), (0.22, 0.11), (0.24, 0.22), (0.21, 0.23), (0.18, 0.16)]
    piezas.append(revolucion_u("cuenco_planta", perfil, 0.0, 0.0, 0.0, lados=12, material="ceramica"))
    piezas.append(esfera_u("tierra_cuenco", 0.0, 0.19, 0.0, 0.18, 0.04, 0.18, "madera_oscura", seg_u=8, seg_v=4))
    # Copa baja + 5 tallos colgantes cayendo por el borde hacia +Z y los costados.
    piezas.append(esfera_u("copa_base", 0.0, 0.27, 0.0, 0.20, 0.09, 0.20, "hoja", seg_u=9, seg_v=6))
    for i, ang_deg in enumerate((-65, -30, 0, 32, 68)):
        rad = math.radians(ang_deg)
        sx, sz = math.sin(rad), math.cos(rad)
        caida = 0.34 + (i % 3) * 0.09
        pts = [
            (sx * 0.14, 0.26, sz * 0.14),
            (sx * 0.25, 0.22, sz * 0.25),
            (sx * 0.29, 0.08, sz * 0.29),
            (sx * 0.27, 0.22 - caida, sz * 0.27),
        ]
        piezas.append(tubo_u(f"tallo_colg_{i}", pts, 0.014, lados=5, material="hoja"))
        piezas.append(esfera_u(f"hoja_colg_{i}", sx * 0.28, 0.22 - caida * 0.72, sz * 0.28, 0.055, 0.032, 0.042, "hoja" if i != 2 else "acento", seg_u=6, seg_v=4))
    mano_de_dibujo(piezas, amplitud=0.007, frecuencia=6.0, semilla=29)
    return exportar(piezas, "azotea_maceta_colgante.fbx", max_tris=1400, apoyar_suelo=False)


def construir_rostro_trazo(variante, nombre_archivo):
    """Completa el trazo original ceja-nariz de los habitantes del proyecto sobre el elipsoide unitario de cabeza:
    añade la ceja simétrica que faltaba (-X en Unity = derecha del visor), dos trazos finos y serenos de párpado/mirada
    y una boca suave de trazo de tinta. Cero ojos blancos y cero duplicación sobre la ceja-nariz existente."""
    limpiar()
    piezas = []

    def sobre_rostro(u_x, w_y, relieve=1.055):
        rad2 = max(0.08, 1.0 - u_x * u_x - w_y * w_y)
        z_f = math.sqrt(rad2) * relieve
        return (u_x, w_y, z_f)

    # Ajustes sutiles por variante para dar carácter humano propio a las ocho personas.
    if variante == "a":  # sonrisa serena, ceja arqueada suave
        ceja_h, ceja_arco, ojo_curva, boca_y, boca_sonrisa = 0.25, 0.055, 0.024, -0.36, 0.048
    elif variante == "b":  # mirada concentrada y tranquila, ceja recta expresiva
        ceja_h, ceja_arco, ojo_curva, boca_y, boca_sonrisa = 0.23, 0.025, 0.014, -0.37, 0.020
    elif variante == "c":  # gesto cálido abierto
        ceja_h, ceja_arco, ojo_curva, boca_y, boca_sonrisa = 0.26, 0.060, 0.030, -0.35, 0.054
    else:  # "d": expresión reposada de mayor / escucha atenta
        ceja_h, ceja_arco, ojo_curva, boca_y, boca_sonrisa = 0.24, 0.040, 0.018, -0.38, 0.034

    # 1. Ceja complementaria (-X Unity = lado derecho del visor), equilibrando la ceja-nariz ya tallada del prefab.
    pts_ceja_i = [
        sobre_rostro(-0.14, ceja_h - 0.01, 1.062),
        sobre_rostro(-0.30, ceja_h + ceja_arco, 1.062),
        sobre_rostro(-0.47, ceja_h - 0.02, 1.058),
    ]
    piezas.append(tubo_u("ceja_i", pts_ceja_i, 0.040, lados=5, material="tinta"))

    # 2. Dos trazos sutiles de párpado / mirada en tinta fina (NUNCA esferas ni ojos blancos).
    for sgn, tag in ((-1.0, "i"), (1.0, "d")):
        pts_ojo = [
            sobre_rostro(sgn * 0.17, 0.06 - ojo_curva * 0.3, 1.058),
            sobre_rostro(sgn * 0.29, 0.06 + ojo_curva, 1.060),
            sobre_rostro(sgn * 0.41, 0.06 - ojo_curva * 0.4, 1.056),
        ]
        piezas.append(tubo_u(f"mirada_{tag}", pts_ojo, 0.025, lados=5, material="tinta"))

    # 3. Boca suave de trazo de tinta.
    pts_boca = [
        sobre_rostro(-0.20, boca_y + boca_sonrisa, 1.062),
        sobre_rostro(-0.08, boca_y - 0.01, 1.065),
        sobre_rostro( 0.08, boca_y - 0.01, 1.065),
        sobre_rostro( 0.20, boca_y + boca_sonrisa, 1.062),
    ]
    piezas.append(tubo_u("boca_trazo", pts_boca, 0.029, lados=5, material="tinta"))

    return exportar(piezas, nombre_archivo, max_tris=600, apoyar_suelo=False)


def main():
    total = 0
    total += construir_cesta_ropa()
    total += construir_taburete()
    total += construir_trenza_pelo()
    total += construir_peine_cuenco()
    total += construir_anafe_olla()
    total += construir_cuchara_madera()
    total += construir_cuatro()
    total += construir_cajon()
    total += construir_linterna()
    total += construir_maceta_planta()
    total += construir_alfombra()
    total += construir_tela_cornisa()
    total += construir_prenda_tendida()
    total += construir_tabla_cuencos()
    total += construir_vapor()
    total += construir_charco_agua()
    total += construir_ropa_suelo()
    total += construir_estera_cocina()
    total += construir_manta_retazos()
    total += construir_jardinera_hierbas()
    total += construir_maceta_alta_agave()
    total += construir_maceta_colgante()
    total += construir_rostro_trazo("a", "azotea_rostro_a.fbx")
    total += construir_rostro_trazo("b", "azotea_rostro_b.fbx")
    total += construir_rostro_trazo("c", "azotea_rostro_c.fbx")
    total += construir_rostro_trazo("d", "azotea_rostro_d.fbx")
    print(f"=== Azoteas: 26 modelos FBX generados ({total} triángulos totales) ===")


if __name__ == "__main__":
    main()
