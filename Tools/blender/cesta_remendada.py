"""Genera el modelo FBX de la cesta de palma remendada (Encargo 54).

Exporta Assets/PortSemblant/Modelos/Continuidad/cesta_remendada.fbx con subobjetos limpios:
  - CestaBase: cuerpo ovalado de palma tejida en cordones orgánicos con borde trenzado,
    interior hueco y asa rota y visiblemente torcida hacia un lado con vueltas de hilo de tinta.
  - CestaNudo: nudo prominente de hilo de tinta con dos puntas claramente desiguales (pivote en
    el centro del nudo para que GestoDelNudo pueda tensarlo durante los dos tirones cortos).
  - CestaCarga: envuelto de tela con pliegue cayendo suave sobre el borde, paquete atado y rollo
    (estado ConCarga).
  - CestaRemiendoExtra: segundo remiendo fresco de hilo de tinta (puntadas de zurcido abrazando
    el borde exterior y atado ceñido en el arranque trasero del asa con cabo corto) más lienzo
    bajo asentado (estado ConRemiendoExtra).
  - Anclas vacías: PuntoCadera, PuntoAsa, PuntoNudo.

Convención de ejes en Unity (tras axis_forward='Z', axis_up='Y', bake_space_transform=True):
  +X hacia la cadera izquierda de quien la carga, -X hacia fuera, +Y arriba, +Z hacia delante.
"""

from __future__ import annotations

import math
import os
import sys

import bpy
import bmesh
from mathutils import Euler, Vector

DIR_BLENDER = os.path.dirname(os.path.abspath(__file__))
RAIZ_PROYECTO = os.path.abspath(os.path.join(DIR_BLENDER, "..", ".."))
RUTA_FBX = os.path.join(
    RAIZ_PROYECTO, "Assets", "PortSemblant", "Modelos", "Continuidad", "cesta_remendada.fbx"
)
CARPETA_PREVIEW = os.path.join(RAIZ_PROYECTO, "Capturas", "cesta", "blender_previa")

MATERIALES_CESTA = {
    "Mat_CestaPalma": (0.72, 0.65, 0.50, 1.0),
    "Mat_CestaPalmaOscura": (0.46, 0.40, 0.30, 1.0),
    "Mat_CestaInterior": (0.24, 0.21, 0.17, 1.0),
    "Mat_CestaHiloTinta": (0.04, 0.04, 0.05, 1.0),
    "Mat_CestaCargaClara": (0.84, 0.81, 0.75, 1.0),
    "Mat_CestaCargaMedia": (0.36, 0.34, 0.32, 1.0),
}

# Coordenadas de anclaje en espacio Unity (metros).
PUNTO_CADERA_U = (0.138, 0.135, 0.000)
PUNTO_ASA_U = (-0.125, 0.240, -0.055)
PUNTO_NUDO_U = (-0.108, 0.422, 0.118)


def u(x: float, y: float, z: float) -> Vector:
    """Convierte coordenadas Unity (X, Y arriba, Z frente) a Blender (X, Z->Y, Y->Z)."""
    return Vector((x, z, y))


def muestrear_catmull(puntos: list[tuple[float, float, float]], muestras_por_tramo: int = 4) -> list[tuple[float, float, float]]:
    """Suaviza una polilínea 3D en espacio Unity con spline Catmull-Rom centrípeta."""
    pts = [Vector(p) for p in puntos]
    if len(pts) < 3:
        return [tuple(p) for p in pts]
    ext = [pts[0] + (pts[0] - pts[1])] + pts + [pts[-1] + (pts[-1] - pts[-2])]
    salida = []
    for i in range(1, len(ext) - 2):
        p0, p1, p2, p3 = ext[i - 1], ext[i], ext[i + 1], ext[i + 2]
        for s in range(muestras_por_tramo):
            t = s / muestras_por_tramo
            t2 = t * t
            t3 = t2 * t
            v = 0.5 * (
                (2.0 * p1)
                + (-p0 + p2) * t
                + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * t2
                + (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * t3
            )
            salida.append((v.x, v.y, v.z))
    salida.append((pts[-1].x, pts[-1].y, pts[-1].z))
    return salida


def interpolar_lista(valores: list[float], n_destino: int) -> list[float]:
    if len(valores) == n_destino:
        return list(valores)
    salida = []
    for i in range(n_destino):
        f = (i / max(1, n_destino - 1)) * (len(valores) - 1)
        idx = int(math.floor(f))
        frac = f - idx
        a = valores[min(idx, len(valores) - 1)]
        b = valores[min(idx + 1, len(valores) - 1)]
        salida.append(a + (b - a) * frac)
    return salida


def limpiar_escena() -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)
    for mat in list(bpy.data.materials):
        bpy.data.materials.remove(mat)


def obtener_material(nombre: str) -> bpy.types.Material:
    existente = bpy.data.materials.get(nombre)
    if existente is not None:
        return existente
    m = bpy.data.materials.new(name=nombre)
    m.diffuse_color = MATERIALES_CESTA[nombre]
    m.use_nodes = False
    return m


class ConstructorPieza:
    """Acumula geometría limpia con varias ranuras de material en un único bmesh."""

    def __init__(self, nombre: str, pivote_blender: Vector | None = None):
        self.nombre = nombre
        self.pivote = Vector(pivote_blender) if pivote_blender is not None else Vector((0.0, 0.0, 0.0))
        self.bm = bmesh.new()
        self.materiales: list[str] = []
        self.idx_mat: dict[str, int] = {}

    def mat_index(self, nombre_mat: str) -> int:
        if nombre_mat not in self.idx_mat:
            self.idx_mat[nombre_mat] = len(self.materiales)
            self.materiales.append(nombre_mat)
        return self.idx_mat[nombre_mat]

    def _p(self, pt_blender: Vector) -> Vector:
        return Vector(pt_blender) - self.pivote

    def _ruido(self, p: Vector, amp: float, semilla: float) -> Vector:
        if amp <= 1e-6:
            return Vector((0.0, 0.0, 0.0))
        dx = math.sin(p.y * 19.3 + p.z * 14.1 + semilla * 1.7) * 0.65 + math.cos(p.z * 23.7 - p.x * 11.3 + semilla) * 0.35
        dy = math.cos(p.x * 17.9 + p.z * 16.3 + semilla * 2.3) * 0.65 + math.sin(p.z * 21.1 + p.y * 12.7 - semilla) * 0.35
        dz = math.sin(p.x * 15.7 - p.y * 18.1 + semilla * 3.1) * 0.55
        return Vector((dx * amp, dy * amp, dz * amp))

    def anadir_tubo(
        self,
        puntos_u: list[tuple[float, float, float] | Vector],
        radios: float | list[float],
        lados: int = 8,
        nombre_mat: str = "Mat_CestaPalma",
        cerrar: bool = False,
        tapas: bool = True,
        escala_ab: tuple[float, float] = (1.0, 1.0),
        ruido: float = 0.0,
        semilla: float = 1.0,
    ) -> None:
        pts = [u(p[0], p[1], p[2]) if not isinstance(p, Vector) else p for p in puntos_u]
        n = len(pts)
        if n < 2:
            return
        rads = [float(radios)] * n if isinstance(radios, (int, float)) else interpolar_lista([float(r) for r in radios], n)
        mi = self.mat_index(nombre_mat)

        tangentes = []
        for i in range(n):
            if cerrar:
                t = pts[(i + 1) % n] - pts[(i - 1) % n]
            elif i == 0:
                t = pts[1] - pts[0]
            elif i == n - 1:
                t = pts[-1] - pts[-2]
            else:
                t = pts[i + 1] - pts[i - 1]
            if t.length < 1e-6:
                t = Vector((0.0, 0.0, 1.0))
            tangentes.append(t.normalized())

        ref = Vector((0.0, 0.0, 1.0)) if abs(tangentes[0].z) < 0.9 else Vector((1.0, 0.0, 0.0))
        normal = (ref - tangentes[0] * ref.dot(tangentes[0])).normalized()
        binormal = tangentes[0].cross(normal).normalized()

        filas = []
        sa, sb = escala_ab
        for i in range(n):
            if i > 0:
                rot_q = tangentes[i - 1].rotation_difference(tangentes[i])
                normal = (rot_q @ normal).normalized()
                normal = (normal - tangentes[i] * normal.dot(tangentes[i])).normalized()
                binormal = tangentes[i].cross(normal).normalized()
            r = max(rads[i], 1e-4)
            anillo = []
            for k in range(lados):
                a = 2.0 * math.pi * k / lados
                desp = normal * (math.cos(a) * r * sa) + binormal * (math.sin(a) * r * sb)
                pos = pts[i] + desp
                if ruido > 0.0:
                    pos = pos + self._ruido(pos, ruido, semilla + i * 0.25)
                anillo.append(self.bm.verts.new(self._p(pos)))
            filas.append(anillo)

        tramos = n if cerrar else n - 1
        for i in range(tramos):
            ni = (i + 1) % n
            for k in range(lados):
                nk = (k + 1) % lados
                f = self.bm.faces.new((filas[i][k], filas[i][nk], filas[ni][nk], filas[ni][k]))
                f.material_index = mi
                f.smooth = True

        if tapas and not cerrar:
            c0 = self.bm.verts.new(self._p(pts[0]))
            c1 = self.bm.verts.new(self._p(pts[-1]))
            for k in range(lados):
                nk = (k + 1) % lados
                f0 = self.bm.faces.new((c0, filas[0][nk], filas[0][k]))
                f0.material_index = mi
                f0.smooth = True
                f1 = self.bm.faces.new((c1, filas[-1][k], filas[-1][nk]))
                f1.material_index = mi
                f1.smooth = True

    def anadir_ovoide_u(
        self,
        centro_u: tuple[float, float, float],
        radios_u: tuple[float, float, float],
        seg_u: int = 12,
        seg_v: int = 8,
        nombre_mat: str = "Mat_CestaCargaClara",
        ruido: float = 0.06,
        semilla: float = 1.0,
        rot_u_deg: tuple[float, float, float] = (0.0, 0.0, 0.0),
    ) -> None:
        c = u(*centro_u)
        rx, ry_u, rz_u = radios_u
        rbx, rby, rbz = rx, rz_u, ry_u
        m_rot = Euler(
            (math.radians(rot_u_deg[0]), math.radians(rot_u_deg[2]), math.radians(rot_u_deg[1])),
            "XYZ",
        ).to_matrix()
        mi = self.mat_index(nombre_mat)

        anillos = []
        for j in range(1, seg_v):
            phi = math.pi * j / seg_v
            sp, cp = math.sin(phi), math.cos(phi)
            fila = []
            for i in range(seg_u):
                th = 2.0 * math.pi * i / seg_u
                nx, ny, nz = sp * math.cos(th), sp * math.sin(th), cp
                d = 1.0 + ruido * (
                    0.55 * math.sin(nx * 3.7 + ny * 2.9 + semilla * 1.9)
                    + 0.45 * math.cos(ny * 3.1 - nz * 3.5 + semilla * 2.7)
                )
                local = m_rot @ Vector((nx * rbx * d, ny * rby * d, nz * rbz * d))
                fila.append(self.bm.verts.new(self._p(c + local)))
            anillos.append(fila)

        p_sup = self.bm.verts.new(self._p(c + m_rot @ Vector((0.0, 0.0, rbz))))
        p_inf = self.bm.verts.new(self._p(c + m_rot @ Vector((0.0, 0.0, -rbz))))
        for i in range(seg_u):
            ni = (i + 1) % seg_u
            f1 = self.bm.faces.new((p_sup, anillos[0][i], anillos[0][ni]))
            f1.material_index = mi
            f1.smooth = True
            f2 = self.bm.faces.new((p_inf, anillos[-1][ni], anillos[-1][i]))
            f2.material_index = mi
            f2.smooth = True
        for j in range(len(anillos) - 1):
            for i in range(seg_u):
                ni = (i + 1) % seg_u
                f = self.bm.faces.new((anillos[j][i], anillos[j + 1][i], anillos[j + 1][ni], anillos[j][ni]))
                f.material_index = mi
                f.smooth = True

    @staticmethod
    def _punto_pared(ang: float, y_u: float, rx: float, rz: float, onda_amp: float = 0.014, fase: float = 0.0) -> tuple[float, float, float]:
        ca, sa = math.cos(ang), math.sin(ang)
        trenzado = 1.0 + onda_amp * math.sin(ang * 10.0 + fase)
        peso_altura = min(1.0, y_u / 0.08)
        mano_x = math.sin(ang * 2.0 + y_u * 7.5) * 0.003 * peso_altura
        mano_z = math.cos(ang * 3.0 - y_u * 6.5) * 0.0035 * peso_altura
        # Lado +X ligeramente aplanado para apoyar firme sobre la cadera sin parecer cubo.
        aplanado_cadera = 0.90 if ca > 0.0 else 1.0
        px = ca * rx * trenzado * aplanado_cadera + mano_x
        pz = sa * rz * trenzado + mano_z
        # Borde suavemente ondulado a mano (característica de cesta de palma tejida).
        py = y_u + (math.sin(ang * 2.0 + 0.4) * 0.006 if y_u > 0.21 else 0.0)
        return (px, py, pz)

    def anadir_cuerpo_cesta(self) -> None:
        """Cesta de palma abombada con hiladas tejidas de palma alternadas, interior hueco y borde grueso."""
        segs = 20
        # Perfil orgánico redondeado de cesta caribeña de palma (no balde cónico rígido).
        perfiles_ext = [
            (0.000, 0.098, 0.132, "Mat_CestaPalmaOscura"),
            (0.032, 0.124, 0.168, "Mat_CestaPalma"),
            (0.068, 0.139, 0.188, "Mat_CestaPalmaOscura"),
            (0.104, 0.145, 0.197, "Mat_CestaPalma"),
            (0.140, 0.151, 0.205, "Mat_CestaPalmaOscura"),
            (0.178, 0.152, 0.207, "Mat_CestaPalma"),
            (0.214, 0.156, 0.213, "Mat_CestaPalmaOscura"),
            (0.248, 0.160, 0.218, "Mat_CestaPalma"),
        ]
        perfiles_int = [
            (0.248, 0.136, 0.194, "Mat_CestaPalmaOscura"),
            (0.195, 0.130, 0.184, "Mat_CestaInterior"),
            (0.105, 0.118, 0.164, "Mat_CestaInterior"),
            (0.028, 0.088, 0.120, "Mat_CestaInterior"),
        ]

        def crear_anillo(y_u: float, rx: float, rz: float, onda_amp: float, fase: float, abombado_hilada: float = 0.0):
            anillo = []
            for k in range(segs):
                a = 2.0 * math.pi * k / segs
                px, py, pz = self._punto_pared(a, y_u, rx + abombado_hilada, rz + abombado_hilada, onda_amp, fase)
                anillo.append(self.bm.verts.new(self._p(u(px, py, pz))))
            return anillo

        anillos_ext = []
        for i, (y, rx, rz, _) in enumerate(perfiles_ext):
            # Alternancia sutil de relieve entre hiladas de palma para lectura tejida en Grisalla.
            relieve = 0.0035 if (i % 2 == 0 and i > 0) else 0.0
            anillos_ext.append(crear_anillo(y, rx, rz, 0.016 if i > 0 else 0.005, i * 1.3, relieve))

        anillos_int = [
            crear_anillo(y, rx, rz, 0.006, i * 0.7, 0.0)
            for i, (y, rx, rz, _) in enumerate(perfiles_int)
        ]

        for j in range(len(anillos_ext) - 1):
            mi = self.mat_index(perfiles_ext[j + 1][3])
            for k in range(segs):
                nk = (k + 1) % segs
                f = self.bm.faces.new((anillos_ext[j][k], anillos_ext[j][nk], anillos_ext[j + 1][nk], anillos_ext[j + 1][k]))
                f.material_index = mi
                f.smooth = True

        mi_borde = self.mat_index("Mat_CestaPalmaOscura")
        for k in range(segs):
            nk = (k + 1) % segs
            f = self.bm.faces.new((anillos_ext[-1][k], anillos_ext[-1][nk], anillos_int[0][nk], anillos_int[0][k]))
            f.material_index = mi_borde
            f.smooth = True

        for j in range(len(anillos_int) - 1):
            mi = self.mat_index(perfiles_int[j + 1][3])
            for k in range(segs):
                nk = (k + 1) % segs
                f = self.bm.faces.new((anillos_int[j][k], anillos_int[j][nk], anillos_int[j + 1][nk], anillos_int[j + 1][k]))
                f.material_index = mi
                f.smooth = True

        c_ext = self.bm.verts.new(self._p(u(0.0, 0.000, 0.0)))
        mi_base = self.mat_index("Mat_CestaPalmaOscura")
        for k in range(segs):
            nk = (k + 1) % segs
            f = self.bm.faces.new((c_ext, anillos_ext[0][nk], anillos_ext[0][k]))
            f.material_index = mi_base
            f.smooth = True

        c_int = self.bm.verts.new(self._p(u(0.0, 0.028, 0.0)))
        mi_int = self.mat_index("Mat_CestaInterior")
        for k in range(segs):
            nk = (k + 1) % segs
            f = self.bm.faces.new((c_int, anillos_int[-1][k], anillos_int[-1][nk]))
            f.material_index = mi_int
            f.smooth = True

        # Borde trenzado grueso de palma rematando la boca (ceñido al labio, sin alas ni aros de balde).
        pts_borde = [
            self._punto_pared(2.0 * math.pi * k / segs, 0.252, 0.156, 0.214, 0.010, 0.4)
            for k in range(segs)
        ]
        self.anadir_tubo(
            pts_borde,
            0.0155,
            lados=6,
            nombre_mat="Mat_CestaPalmaOscura",
            cerrar=True,
            tapas=False,
            ruido=0.0018,
            semilla=11.0,
        )

    def anadir_asa_rota_y_vueltas(self) -> None:
        """Asa de palma claramente torcida hacia fuera (-X) y hacia delante (+Z), rota y solapada
        con vueltas prietas de hilo de tinta que se leen como silueta única a 20 m."""
        # Tramo trasero-superior del asa: sube arqueado con curva suave y se vence claramente hacia -X (~24°)
        ctrl_trasero = [
            (0.008, 0.232, -0.206),
            (-0.022, 0.338, -0.198),
            (-0.078, 0.448, -0.128),
            (-0.132, 0.498, -0.005),
            (-0.138, 0.478, 0.086),
            (-0.114, 0.432, 0.132),  # cabo superior astillado de la rotura
        ]
        pts_tras = muestrear_catmull(ctrl_trasero, muestras_por_tramo=3)
        rads_tras = [0.019, 0.017, 0.016, 0.0155, 0.015, 0.0115]
        self.anadir_tubo(
            pts_tras,
            rads_tras,
            lados=7,
            nombre_mat="Mat_CestaPalma",
            escala_ab=(1.15, 0.85),
            ruido=0.0018,
            semilla=31.0,
        )

        # Tramo delantero roto: quiebre visible solapado junto al cabo superior, bajando al borde delantero
        ctrl_delantero = [
            (-0.088, 0.456, 0.098),  # extremo roto superpuesto con leve ángulo
            (-0.096, 0.410, 0.134),
            (-0.072, 0.340, 0.182),
            (-0.032, 0.278, 0.205),
            (-0.008, 0.232, 0.206),
        ]
        pts_del = muestrear_catmull(ctrl_delantero, muestras_por_tramo=3)
        rads_del = [0.0115, 0.015, 0.016, 0.0175, 0.019]
        self.anadir_tubo(
            pts_del,
            rads_del,
            lados=7,
            nombre_mat="Mat_CestaPalmaOscura",
            escala_ab=(1.12, 0.88),
            ruido=0.0018,
            semilla=47.0,
        )

        # Amarres de palma en los dos arranques del asa
        for sx, sz in ((0.008, -0.208), (-0.008, 0.208)):
            self.anadir_ovoide_u(
                (sx, 0.250, sz),
                (0.025, 0.022, 0.025),
                seg_u=8,
                seg_v=5,
                nombre_mat="Mat_CestaPalmaOscura",
                ruido=0.04,
                semilla=53.0,
            )

        # Vendaje de 7 vueltas prietas de hilo de tinta (negro 0.04) abrazando ambos cabos rotos
        p_a = Vector((-0.126, 0.472, 0.082))
        p_b = Vector((-0.084, 0.392, 0.148))
        eje = (p_b - p_a).normalized()
        ref = Vector((1.0, 0.0, 0.0))
        n1 = (ref - eje * ref.dot(eje)).normalized()
        n2 = eje.cross(n1).normalized()

        pts_helice = []
        vueltas = 7.0
        pasos = 56
        for i in range(pasos + 1):
            t = i / pasos
            ang = t * vueltas * 2.0 * math.pi
            centro = p_a.lerp(p_b, t)
            r_vuelta = 0.024 + 0.0045 * math.sin(t * math.pi)
            p = centro + n1 * (math.cos(ang) * r_vuelta) + n2 * (math.sin(ang) * r_vuelta * 1.06)
            pts_helice.append((p.x, p.y, p.z))

        self.anadir_tubo(
            pts_helice,
            0.0072,
            lados=5,
            nombre_mat="Mat_CestaHiloTinta",
            ruido=0.0008,
            semilla=61.0,
        )

    def finalizar(self) -> bpy.types.Object:
        bmesh.ops.remove_doubles(self.bm, verts=self.bm.verts, dist=1e-5)
        caras_grandes = [f for f in self.bm.faces if len(f.verts) > 4]
        if caras_grandes:
            bmesh.ops.triangulate(self.bm, faces=caras_grandes)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)

        mesh = bpy.data.meshes.new(self.nombre + "_Mesh")
        obj = bpy.data.objects.new(self.nombre, mesh)
        bpy.context.collection.objects.link(obj)
        for mat_name in self.materiales:
            obj.data.materials.append(obtener_material(mat_name))
        self.bm.to_mesh(mesh)
        self.bm.free()

        obj.location = self.pivote.copy()
        for poly in obj.data.polygons:
            poly.use_smooth = True

        mod = obj.modifiers.new(name="AristasTinta", type="EDGE_SPLIT")
        mod.use_edge_angle = True
        mod.split_angle = math.radians(52.0)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
        obj.data.update()
        return obj


def construir_nudo() -> bpy.types.Object:
    """Nudo grueso de hilo de tinta que sobresale del asa con dos puntas desiguales en curva suave."""
    pivote_b = u(*PUNTO_NUDO_U)
    c = ConstructorPieza("CestaNudo", pivote_blender=pivote_b)

    nx, ny, nz = PUNTO_NUDO_U
    # Dos lazos cruzados apretados formando el cuerpo real del nudo
    c.anadir_ovoide_u(
        (nx - 0.008, ny + 0.005, nz + 0.008),
        (0.027, 0.024, 0.025),
        seg_u=9,
        seg_v=6,
        nombre_mat="Mat_CestaHiloTinta",
        ruido=0.09,
        semilla=71.0,
        rot_u_deg=(18.0, -24.0, 12.0),
    )
    c.anadir_ovoide_u(
        (nx + 0.009, ny - 0.005, nz + 0.003),
        (0.022, 0.021, 0.023),
        seg_u=8,
        seg_v=6,
        nombre_mat="Mat_CestaHiloTinta",
        ruido=0.08,
        semilla=73.0,
        rot_u_deg=(-14.0, 20.0, -18.0),
    )

    # Punta larga (~18 cm): cae en curva suave orgánica hacia fuera-delante-abajo (silueta a 20 m)
    ctrl_larga = [
        (nx - 0.005, ny - 0.003, nz + 0.010),
        (nx - 0.048, ny - 0.008, nz + 0.056),
        (nx - 0.096, ny - 0.048, nz + 0.098),
        (nx - 0.124, ny - 0.106, nz + 0.118),
        (nx - 0.130, ny - 0.156, nz + 0.114),
    ]
    pts_larga = muestrear_catmull(ctrl_larga, muestras_por_tramo=3)
    c.anadir_tubo(
        pts_larga,
        [0.0125, 0.0110, 0.0098, 0.0088, 0.0108],
        lados=6,
        nombre_mat="Mat_CestaHiloTinta",
        ruido=0.0010,
        semilla=79.0,
    )

    # Punta corta (~9 cm): sale erguida hacia arriba-fuera en V abierta respecto a la larga
    ctrl_corta = [
        (nx - 0.004, ny + 0.008, nz + 0.008),
        (nx - 0.036, ny + 0.044, nz + 0.032),
        (nx - 0.072, ny + 0.078, nz + 0.042),
        (nx - 0.092, ny + 0.096, nz + 0.036),
    ]
    pts_corta = muestrear_catmull(ctrl_corta, muestras_por_tramo=3)
    c.anadir_tubo(
        pts_corta,
        [0.0120, 0.0105, 0.0092, 0.0076],
        lados=6,
        nombre_mat="Mat_CestaHiloTinta",
        ruido=0.0010,
        semilla=83.0,
    )

    return c.finalizar()


def construir_carga() -> bpy.types.Object:
    """Estado ConCarga: atado de lienzo, paquete oscuro y esquina de tela cayendo ceñida al borde."""
    c = ConstructorPieza("CestaCarga")

    # Atado principal de tela clara asomando suavemente sobre la boca
    c.anadir_ovoide_u(
        (0.006, 0.232, -0.018),
        (0.116, 0.090, 0.148),
        seg_u=12,
        seg_v=7,
        nombre_mat="Mat_CestaCargaClara",
        ruido=0.08,
        semilla=91.0,
        rot_u_deg=(6.0, 10.0, -8.0),
    )
    # Paquete atado más oscuro delante-centro
    c.anadir_ovoide_u(
        (0.022, 0.262, 0.082),
        (0.072, 0.064, 0.080),
        seg_u=10,
        seg_v=6,
        nombre_mat="Mat_CestaCargaMedia",
        ruido=0.07,
        semilla=97.0,
        rot_u_deg=(-10.0, -14.0, 12.0),
    )
    # Rollo de papel o frasco asomando hacia el lado trasero-interior (+X, -Z)
    pts_rollo = muestrear_catmull([
        (0.040, 0.195, -0.095),
        (0.052, 0.285, -0.112),
        (0.062, 0.345, -0.122),
    ], muestras_por_tramo=3)
    c.anadir_tubo(
        pts_rollo,
        [0.030, 0.028, 0.024],
        lados=8,
        nombre_mat="Mat_CestaCargaMedia",
        ruido=0.0015,
        semilla=107.0,
    )
    # Paño doblado cayendo pegado a la pared exterior trasera (lámina curvada sin aleta de canto)
    mi_tela = c.mat_index("Mat_CestaCargaClara")
    angulos_tela = [math.radians(a) for a in (196.0, 208.0, 220.0, 232.0, 244.0)]
    perfil_tela = [
        (0.242, 0.118, 0.172, 0.000),
        (0.278, 0.158, 0.216, 0.000),
        (0.256, 0.174, 0.232, 0.006),
        (0.205, 0.170, 0.228, 0.004),
        (0.162, 0.164, 0.220, 0.002),
    ]
    grosor_tela = 0.007
    rej_ext = []
    rej_int = []
    for iy, (y_u, rx, rz, pliegue) in enumerate(perfil_tela):
        fila_e = []
        fila_i = []
        for ia, ang in enumerate(angulos_tela):
            # Caída más larga en el centro del paño (punta suave de tela doblada)
            u_centro = 1.0 - abs(ia - 2.0) / 2.2
            y_drop = y_u - (0.032 * u_centro if iy >= 3 else 0.0)
            ond = pliegue * math.sin(ia * 1.9 + iy * 0.7)
            pe = ConstructorPieza._punto_pared(ang, y_drop, rx + grosor_tela + ond, rz + grosor_tela + ond, 0.004, 0.0)
            pi = ConstructorPieza._punto_pared(ang, y_drop, rx - grosor_tela + ond, rz - grosor_tela + ond, 0.004, 0.0)
            fila_e.append(c.bm.verts.new(c._p(u(*pe))))
            fila_i.append(c.bm.verts.new(c._p(u(*pi))))
        rej_ext.append(fila_e)
        rej_int.append(fila_i)

    ny_t, na_t = len(perfil_tela), len(angulos_tela)
    for iy in range(ny_t - 1):
        for ia in range(na_t - 1):
            fe = c.bm.faces.new((rej_ext[iy][ia], rej_ext[iy][ia + 1], rej_ext[iy + 1][ia + 1], rej_ext[iy + 1][ia]))
            fe.material_index = mi_tela
            fe.smooth = True
            fi = c.bm.faces.new((rej_int[iy][ia], rej_int[iy + 1][ia], rej_int[iy + 1][ia + 1], rej_int[iy][ia + 1]))
            fi.material_index = mi_tela
            fi.smooth = True
    for ia in range(na_t - 1):
        f1 = c.bm.faces.new((rej_int[0][ia], rej_int[0][ia + 1], rej_ext[0][ia + 1], rej_ext[0][ia]))
        f1.material_index = mi_tela
        f2 = c.bm.faces.new((rej_ext[-1][ia], rej_ext[-1][ia + 1], rej_int[-1][ia + 1], rej_int[-1][ia]))
        f2.material_index = mi_tela
    for iy in range(ny_t - 1):
        f3 = c.bm.faces.new((rej_ext[iy][0], rej_ext[iy + 1][0], rej_int[iy + 1][0], rej_int[iy][0]))
        f3.material_index = mi_tela
        f4 = c.bm.faces.new((rej_int[iy][-1], rej_int[iy + 1][-1], rej_ext[iy + 1][-1], rej_ext[iy][-1]))
        f4.material_index = mi_tela

    return c.finalizar()


def construir_remiendo_extra() -> bpy.types.Object:
    """Estado ConRemiendoExtra: zurcido de hilo de tinta ceñido al borde exterior y atado fresco
    abrazando el arranque trasero del asa, más lienzo bajo asentado."""
    c = ConstructorPieza("CestaRemiendoExtra")

    # 1. Cinco puntadas gruesas de zurcido en el labio delantero-exterior (-X/+Z) para lectura clara a distancia de juego
    #    (entran por dentro de la pared, abrazan el borde trenzado y bajan pegadas por fuera).
    angulos_puntada = [math.radians(a) for a in (108.0, 123.0, 138.0, 153.0, 168.0)]
    for i, ang in enumerate(angulos_puntada):
        ang2 = ang + math.radians(7.0)
        p_int = ConstructorPieza._punto_pared(ang, 0.195, 0.132, 0.188, 0.006, 0.0)
        p_top = ConstructorPieza._punto_pared(ang + math.radians(3.5), 0.270, 0.159, 0.217, 0.008, 0.4)
        p_ext_mid = ConstructorPieza._punto_pared(ang2, 0.226, 0.166, 0.224, 0.010, 0.4)
        p_ext_bot = ConstructorPieza._punto_pared(ang2, 0.176, 0.160, 0.216, 0.010, 0.4)
        pts_punt = muestrear_catmull([p_int, p_top, p_ext_mid, p_ext_bot], muestras_por_tramo=3)
        c.anadir_tubo(
            pts_punt,
            0.0092,
            lados=5,
            nombre_mat="Mat_CestaHiloTinta",
            ruido=0.0008,
            semilla=111.0 + i,
        )

    # 2. Segundo atado prieto de hilo de tinta ceñido al arranque trasero del asa (sin huecos flotantes)
    p_base_a = Vector((0.004, 0.236, -0.205))
    p_base_b = Vector((-0.018, 0.320, -0.200))
    eje_b = (p_base_b - p_base_a).normalized()
    ref_b = Vector((1.0, 0.0, 0.0))
    nb1 = (ref_b - eje_b * ref_b.dot(eje_b)).normalized()
    nb2 = eje_b.cross(nb1).normalized()

    pts_atado = []
    for i in range(36):
        t = i / 35.0
        ang = t * 5.0 * 2.0 * math.pi
        centro = p_base_a.lerp(p_base_b, t)
        r = 0.026 + 0.003 * math.sin(t * math.pi)
        p = centro + nb1 * (math.cos(ang) * r) + nb2 * (math.sin(ang) * r)
        pts_atado.append((p.x, p.y, p.z))
    c.anadir_tubo(
        pts_atado,
        0.0084,
        lados=5,
        nombre_mat="Mat_CestaHiloTinta",
        ruido=0.0008,
        semilla=131.0,
    )

    # Nudo pequeño y cabo colgante trasero del segundo remiendo (cambia la silueta sin competir con el nudo principal)
    c.anadir_ovoide_u(
        (-0.022, 0.282, -0.222),
        (0.017, 0.016, 0.017),
        seg_u=7,
        seg_v=5,
        nombre_mat="Mat_CestaHiloTinta",
        ruido=0.08,
        semilla=135.0,
    )
    ctrl_cabo_tras = [
        (-0.022, 0.280, -0.226),
        (-0.056, 0.268, -0.258),
        (-0.078, 0.230, -0.278),
        (-0.082, 0.184, -0.282),
    ]
    c.anadir_tubo(
        muestrear_catmull(ctrl_cabo_tras, muestras_por_tramo=3),
        [0.0085, 0.0078, 0.0070, 0.0075],
        lados=5,
        nombre_mat="Mat_CestaHiloTinta",
        ruido=0.001,
        semilla=137.0,
    )

    # 3. Lienzo bajo doblado dentro de la cesta (carga asentada del final de la jornada)
    c.anadir_ovoide_u(
        (0.008, 0.195, -0.008),
        (0.112, 0.062, 0.140),
        seg_u=10,
        seg_v=6,
        nombre_mat="Mat_CestaCargaClara",
        ruido=0.07,
        semilla=149.0,
        rot_u_deg=(4.0, -8.0, 6.0),
    )

    return c.finalizar()


def crear_ancla(nombre: str, pos_u: tuple[float, float, float], padre: bpy.types.Object) -> bpy.types.Object:
    vacio = bpy.data.objects.new(nombre, None)
    vacio.empty_display_type = "PLAIN_AXES"
    vacio.empty_display_size = 0.05
    vacio.location = u(*pos_u)
    bpy.context.collection.objects.link(vacio)
    vacio.parent = padre
    return vacio


def contar_triangulos(obj: bpy.types.Object) -> int:
    if obj.type != "MESH" or obj.data is None:
        return 0
    return sum(max(0, len(p.vertices) - 2) for p in obj.data.polygons)


def renderizar_previa_blender(raiz: bpy.types.Object, nudo: bpy.types.Object, carga: bpy.types.Object, remiendo: bpy.types.Object) -> None:
    os.makedirs(CARPETA_PREVIEW, exist_ok=True)
    escena = bpy.context.scene
    escena.render.engine = "BLENDER_WORKBENCH"
    escena.display.shading.light = "STUDIO"
    escena.display.shading.color_type = "MATERIAL"
    escena.display.shading.show_cavity = True
    escena.render.resolution_x = 640
    escena.render.resolution_y = 640
    escena.render.film_transparent = False
    mundo = bpy.data.worlds.new("MundoPrevia")
    mundo.color = (0.94, 0.93, 0.90)
    escena.world = mundo

    cam_data = bpy.data.cameras.new("CamPrevia")
    cam_data.lens = 65.0
    cam_obj = bpy.data.objects.new("CamPrevia", cam_data)
    bpy.context.collection.objects.link(cam_obj)
    escena.camera = cam_obj

    objetivo = u(-0.04, 0.27, 0.00)
    vistas = [
        ("frente_34", u(-0.72, 0.40, 0.92)),
        ("lado_ext", u(-1.18, 0.34, 0.04)),
        ("espalda_34", u(-0.75, 0.40, -0.90)),
    ]

    estados = [
        ("vacia", False, False),
        ("carga", True, False),
        ("remiendo_extra", False, True),
    ]
    for nombre_est, ver_carga, ver_rem in estados:
        carga.hide_render = not ver_carga
        remiendo.hide_render = not ver_rem
        for nombre_v, pos_cam in vistas:
            cam_obj.location = pos_cam
            d = objetivo - pos_cam
            cam_obj.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
            escena.render.filepath = os.path.join(CARPETA_PREVIEW, f"previa_{nombre_est}_{nombre_v}.png")
            bpy.ops.render.render(write_still=True)

    bpy.data.objects.remove(cam_obj, do_unlink=True)
    bpy.data.cameras.remove(cam_data)
    carga.hide_render = False
    remiendo.hide_render = False


def construir_y_exportar(render_previa: bool = True) -> None:
    limpiar_escena()

    raiz = bpy.data.objects.new("CestaRemendada", None)
    bpy.context.collection.objects.link(raiz)

    base_builder = ConstructorPieza("CestaBase")
    base_builder.anadir_cuerpo_cesta()
    base_builder.anadir_asa_rota_y_vueltas()
    obj_base = base_builder.finalizar()
    obj_base.parent = raiz

    obj_nudo = construir_nudo()
    obj_nudo.parent = raiz

    obj_carga = construir_carga()
    obj_carga.parent = raiz

    obj_remiendo = construir_remiendo_extra()
    obj_remiendo.parent = raiz

    anclas = [
        crear_ancla("PuntoCadera", PUNTO_CADERA_U, raiz),
        crear_ancla("PuntoAsa", PUNTO_ASA_U, raiz),
        crear_ancla("PuntoNudo", PUNTO_NUDO_U, raiz),
    ]

    mallas = [obj_base, obj_nudo, obj_carga, obj_remiendo]
    tris_por_pieza = {o.name: contar_triangulos(o) for o in mallas}
    total_tris = sum(tris_por_pieza.values())
    if total_tris > 6000:
        raise RuntimeError(f"cesta_remendada.fbx supera el presupuesto: {total_tris} triángulos")

    if render_previa:
        renderizar_previa_blender(raiz, obj_nudo, obj_carga, obj_remiendo)

    os.makedirs(os.path.dirname(RUTA_FBX), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in [raiz, *mallas, *anclas]:
        o.select_set(True)
    bpy.context.view_layer.objects.active = raiz

    bpy.ops.export_scene.fbx(
        filepath=RUTA_FBX,
        use_selection=True,
        object_types={"MESH", "EMPTY"},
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

    print(f"[FBX] {RUTA_FBX} | tris totales: {total_tris} | detalle: {tris_por_pieza}")


if __name__ == "__main__":
    sin_previa = "--sin-previa" in sys.argv
    construir_y_exportar(render_previa=not sin_previa)
