"""Generador Blender para las piezas de madrugada del Regreso y Muelle (encargo 50).

Ejecucion desde la raiz del repositorio:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/muelle_regreso_props.py

Exporta en Assets/PortSemblant/Modelos/Muelle/:
  1. muelle_silla.fbx
  2. muelle_mesa_madrugada.fbx
  3. muelle_balde_escoba.fbx
  4. muelle_serrin_monton.fbx
  5. muelle_carreta_mano.fbx
  6. muelle_farol_colgante.fbx
"""

import math
import os
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun import (
    caja,
    cilindro,
    esfera_organica,
    exportar_modelo,
    limpiar_escena,
    mano_de_dibujo,
    tubo_curvo,
    u,
)


def _caja_u(nombre, cx, cy, cz, sx, sy, sz, material="madera", subdiv=(1, 1, 1), bisel=0.0, rot_deg=(0.0, 0.0, 0.0)):
    return caja(
        nombre,
        centro=u(cx, cy, cz),
        tamano=(sx, sz, sy),
        material=material,
        subdiv=(subdiv[0], subdiv[2], subdiv[1]),
        bisel=bisel,
        rot_deg=rot_deg,
    )


def _cil_u(nombre, cx, base_y, cz, r1, r2, h, lados=10, material="madera", rot_deg=(0.0, 0.0, 0.0)):
    return cilindro(
        nombre,
        base=u(cx, base_y, cz),
        alto=h,
        radio_inf=r1,
        radio_sup=r2,
        lados=lados,
        material=material,
        rot_deg=rot_deg,
    )


def construir_silla():
    """Silla portuaria de madera con respaldo alto de listones y ligero gesto a mano."""
    limpiar_escena()
    piezas = []

    patas = [
        (-0.20, 0.23, -0.19, (3.0, 0.0, -3.0)),
        (0.20, 0.23, -0.19, (3.0, 0.0, 3.0)),
        (-0.21, 0.48, 0.20, (-4.0, 0.0, -2.0)),
        (0.21, 0.48, 0.20, (-4.0, 0.0, 2.0)),
    ]
    for idx, (x, y, z, rot) in enumerate(patas):
        h = 0.46 if z < 0 else 0.96
        piezas.append(_caja_u(f"Pata_{idx}", x, y, z, 0.044, h, 0.044, "madera_oscura", subdiv=(1, 3, 1), rot_deg=rot))

    piezas.append(_caja_u("Asiento", 0.0, 0.465, 0.0, 0.46, 0.036, 0.44, "madera", subdiv=(3, 1, 3), bisel=0.008))

    piezas.append(_caja_u("Travesano_F", 0.0, 0.19, -0.19, 0.38, 0.030, 0.030, "madera_oscura"))
    piezas.append(_caja_u("Travesano_B", 0.0, 0.19, 0.19, 0.38, 0.030, 0.030, "madera_oscura"))
    piezas.append(_caja_u("Travesano_I", -0.20, 0.24, 0.0, 0.030, 0.030, 0.38, "madera_oscura"))
    piezas.append(_caja_u("Travesano_D", 0.20, 0.24, 0.0, 0.030, 0.030, 0.38, "madera_oscura"))

    piezas.append(_caja_u("Respaldo_Sup", 0.0, 0.92, 0.22, 0.46, 0.075, 0.032, "madera", subdiv=(3, 1, 1), bisel=0.006))
    piezas.append(_caja_u("Respaldo_Med", 0.0, 0.69, 0.21, 0.42, 0.048, 0.028, "madera", subdiv=(2, 1, 1)))
    for bx in (-0.11, 0.0, 0.11):
        piezas.append(_caja_u(f"Barrote_{bx:.2f}", bx, 0.70, 0.21, 0.024, 0.42, 0.024, "madera_oscura"))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=2.2, semilla=501, proteger_suelo=True)
    exportar_modelo(piezas, "Muelle/muelle_silla.fbx", max_tris=900, centrar_xy=True)


def construir_mesa_madrugada():
    """Mesa redonda de acera portuaria con pie de hierro y tablero de madera."""
    limpiar_escena()
    piezas = []

    piezas.append(_cil_u("Tablero", 0.0, 0.74, 0.0, 0.42, 0.43, 0.044, lados=14, material="madera"))
    piezas.append(_cil_u("BordeInf", 0.0, 0.708, 0.0, 0.35, 0.37, 0.032, lados=12, material="madera_oscura"))
    piezas.append(_cil_u("Columna", 0.0, 0.06, 0.0, 0.036, 0.028, 0.66, lados=8, material="hierro"))
    piezas.append(_cil_u("Nudo", 0.0, 0.16, 0.0, 0.068, 0.052, 0.09, lados=8, material="hierro"))

    for i in range(3):
        ang = math.radians(i * 120.0 + 18.0)
        ca, sa = math.cos(ang), math.sin(ang)
        pts = [
            u(ca * 0.04, 0.22, sa * 0.04),
            u(ca * 0.18, 0.15, sa * 0.18),
            u(ca * 0.31, 0.04, sa * 0.31),
            u(ca * 0.34, 0.018, sa * 0.34),
        ]
        piezas.append(tubo_curvo(f"Pata_{i}", pts, radios=0.020, lados=6, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.009, frecuencia=1.9, semilla=502, proteger_suelo=True)
    exportar_modelo(piezas, "Muelle/muelle_mesa_madrugada.fbx", max_tris=900, centrar_xy=True)


def construir_balde_escoba():
    """Balde de madera con zunchos de hierro y escoba de palo largo apoyada al lado."""
    limpiar_escena()
    piezas = []

    piezas.append(_cil_u("BaldeCuerpo", -0.14, 0.0, 0.0, 0.145, 0.185, 0.38, lados=12, material="madera"))
    piezas.append(_cil_u("ZunchoInf", -0.14, 0.075, 0.0, 0.158, 0.165, 0.032, lados=12, material="hierro"))
    piezas.append(_cil_u("ZunchoSup", -0.14, 0.295, 0.0, 0.182, 0.189, 0.032, lados=12, material="hierro"))
    piezas.append(_cil_u("AguaBalde", -0.14, 0.32, 0.0, 0.165, 0.165, 0.02, lados=10, material="agua"))

    pts_asa = [
        u(-0.32, 0.34, 0.0),
        u(-0.27, 0.24, 0.17),
        u(-0.14, 0.19, 0.22),
        u(-0.01, 0.24, 0.17),
        u(0.04, 0.34, 0.0),
    ]
    piezas.append(tubo_curvo("AsaBalde", pts_asa, radios=0.009, lados=5, material="hierro"))

    pts_palo = [
        u(0.22, 0.12, -0.04),
        u(0.14, 0.68, 0.02),
        u(0.05, 1.38, 0.08),
    ]
    piezas.append(tubo_curvo("PaloEscoba", pts_palo, radios=0.017, lados=6, material="madera"))
    piezas.append(_caja_u("CabezaEscoba", 0.23, 0.11, -0.04, 0.34, 0.055, 0.075, "madera_oscura", rot_deg=(0.0, 0.0, -8.0)))
    piezas.append(_caja_u("CerdasEscoba", 0.24, 0.045, -0.04, 0.37, 0.095, 0.095, "cuerda", subdiv=(3, 1, 1), rot_deg=(0.0, 0.0, -8.0)))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=2.3, semilla=503, proteger_suelo=True)
    exportar_modelo(piezas, "Muelle/muelle_balde_escoba.fbx", max_tris=1100, centrar_xy=True)


def construir_serrin_monton():
    """Monton barrido de serrin claro con lengua irregular hacia el bordillo."""
    limpiar_escena()
    piezas = []

    specs = [
        ("SerrinPrincipal", (0.0, 0.045, 0.0), (0.68, 0.46, 0.095), 511),
        ("SerrinCola", (0.44, 0.028, 0.15), (0.48, 0.32, 0.055), 512),
        ("SerrinBorde", (-0.38, 0.025, -0.10), (0.38, 0.26, 0.048), 513),
    ]
    for nombre, (cx, cy, cz), radios, sem in specs:
        obj = esfera_organica(
            nombre,
            centro=u(cx, cy, cz),
            radios=radios,
            seg_u=10,
            seg_v=6,
            material="piedra_clara",
            ruido=0.22,
            semilla=sem,
        )
        for v in obj.data.vertices:
            if v.co.z < 0.0:
                v.co.z = 0.0
        obj.data.update()
        piezas.append(obj)

    exportar_modelo(piezas, "Muelle/muelle_serrin_monton.fbx", max_tris=900, centrar_xy=True)


def construir_carreta_mano():
    """Carreta portuaria de madera con dos ruedas de radios y varas inclinadas para primer termino."""
    limpiar_escena()
    piezas = []

    inclin = (-9.0, 0.0, 0.0)
    piezas.append(_caja_u("BaseCarreta", 0.0, 0.42, 0.0, 0.86, 0.055, 1.32, "madera", subdiv=(2, 1, 3), rot_deg=inclin))
    piezas.append(_caja_u("LateralIzq", -0.42, 0.59, 0.0, 0.055, 0.34, 1.32, "madera", subdiv=(1, 2, 3), rot_deg=inclin))
    piezas.append(_caja_u("LateralDer", 0.42, 0.59, 0.0, 0.055, 0.34, 1.32, "madera", subdiv=(1, 2, 3), rot_deg=inclin))
    piezas.append(_caja_u("TesteroDel", 0.0, 0.57, 0.64, 0.88, 0.34, 0.055, "madera_oscura", rot_deg=inclin))
    piezas.append(_caja_u("TesteroTras", 0.0, 0.61, -0.64, 0.88, 0.28, 0.055, "madera_oscura", rot_deg=inclin))

    for sx in (-0.36, 0.36):
        piezas.append(_caja_u(f"Vara_{sx:.2f}", sx, 0.35, 1.02, 0.055, 0.055, 0.92, "madera_oscura", rot_deg=(-12.0, 0.0, 0.0)))
        piezas.append(_caja_u(f"Pata_{sx:.2f}", sx, 0.19, -0.50, 0.055, 0.38, 0.055, "hierro"))

    piezas.append(_cil_u("Eje", -0.56, 0.34, 0.12, 0.028, 0.028, 1.12, lados=8, material="hierro", rot_deg=(0.0, 90.0, 0.0)))
    for lado, rx in (("Izq", -0.52), ("Der", 0.52)):
        piezas.append(_cil_u(f"Cubo_{lado}", rx - 0.04, 0.34, 0.12, 0.068, 0.068, 0.08, lados=8, material="hierro", rot_deg=(0.0, 90.0, 0.0)))
        pts_aro = []
        r_rueda = 0.34
        for k in range(12):
            a = k * (2.0 * math.pi / 12.0)
            pts_aro.append(u(rx, 0.34 + math.sin(a) * r_rueda, 0.12 + math.cos(a) * r_rueda))
        piezas.append(tubo_curvo(f"Aro_{lado}", pts_aro, radios=0.030, lados=6, material="madera_oscura", cerrar=True))
        for k in range(4):
            piezas.append(_caja_u(
                f"Radio_{lado}_{k}",
                rx, 0.34, 0.12,
                0.028, r_rueda * 1.92, 0.028,
                "madera",
                rot_deg=(k * 45.0, 0.0, 0.0),
            ))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=1.6, semilla=505, proteger_suelo=True)
    exportar_modelo(piezas, "Muelle/muelle_carreta_mano.fbx", max_tris=1450, centrar_xy=True)


def construir_farol_colgante():
    """Palomilla de hierro forjado y farol colgante para fachada de almacen o boca del embarcadero."""
    limpiar_escena()
    piezas = []

    piezas.append(_caja_u("PlacaPared", 0.0, 0.0, 0.0, 0.06, 0.56, 0.12, "hierro"))
    pts_brazo = [
        u(0.02, 0.18, 0.0),
        u(0.32, 0.28, 0.0),
        u(0.62, 0.24, 0.0),
        u(0.76, 0.12, 0.0),
    ]
    piezas.append(tubo_curvo("BrazoSuperior", pts_brazo, radios=0.020, lados=6, material="hierro"))
    pts_tirante = [
        u(0.02, -0.18, 0.0),
        u(0.28, 0.02, 0.0),
        u(0.48, 0.22, 0.0),
    ]
    piezas.append(tubo_curvo("Tirante", pts_tirante, radios=0.014, lados=5, material="hierro"))

    piezas.append(_cil_u("Sombrero", 0.76, -0.09, 0.0, 0.22, 0.06, 0.14, lados=6, material="hierro"))
    piezas.append(_cil_u("Cristal", 0.76, -0.36, 0.0, 0.11, 0.16, 0.28, lados=6, material="vidrio"))
    piezas.append(_cil_u("BaseFarol", 0.76, -0.42, 0.0, 0.05, 0.12, 0.07, lados=6, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.007, frecuencia=2.2, semilla=506, proteger_suelo=False)
    exportar_modelo(piezas, "Muelle/muelle_farol_colgante.fbx", max_tris=900, apoyar_suelo=False, centrar_xy=False)


def main():
    construir_silla()
    construir_mesa_madrugada()
    construir_balde_escoba()
    construir_serrin_monton()
    construir_carreta_mano()
    construir_farol_colgante()
    print("[Encargo 50] 6 piezas portuarias de madrugada exportadas en Assets/PortSemblant/Modelos/Muelle/.")


if __name__ == "__main__":
    main()
