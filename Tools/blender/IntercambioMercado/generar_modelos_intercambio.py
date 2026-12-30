"""Genera los 14 modelos FBX del encargo 53 (intercambios y huellas de uso del Mercado).

Uso:
    /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/IntercambioMercado/generar_modelos_intercambio.py

Exporta en Assets/PortSemblant/Modelos/IntercambioMercado/:
  Mercancías y objetos de trato (origen (0,0,0) en el punto de agarre de la mano, apoyar_suelo=False):
    - trato_paquete_papel.fbx   (umbral-cestas: pescado fresco envuelto en papel con cordel)
    - trato_cucurucho_frito.fbx (frito: cucurucho de papel con pescado frito asomando)
    - trato_bloque_hielo.fbx    (hielo: bloque angular de hielo envuelto en tela con cuerda)
    - trato_balde_vivo.fbx      (vivo: balde de mano con agua y cola de pez viva, pivote en el asa)
    - trato_atado_seco.fbx      (seco/quien-seca: par de pescados secos atados por el lomo)
    - trato_pesca_fresca.fbx    (seco/quien-pesca: pesca fresca recién repartida en sartal)
    - trato_rollo_lona.fbx      (toldos: rollo doblado de lona rayada con cinta)
    - trato_romana.fbx          (vivo: romana de mano para pesar el balde)
    - trato_moneda.fbx          (moneda grande legible para mano a mano)
    - trato_huevo.fbx           (huevo claro ovalado para trueque)
  Huellas de uso (apoyar_suelo=True salvo delantal en su percha):
    - huella_tabla_cortes.fbx   (tabla de madera gastada con cuchillo apoyado)
    - huella_papel_envolver.fbx (resma baja de papel de envolver con cordel)
    - huella_escamas.fbx        (grupo plano de escamas brillantes)
    - huella_delantal_colgado.fbx (delantal de tela colgado de percha)
"""

import math
import os
import sys

import bpy

RAIZ_BLENDER = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
if RAIZ_BLENDER not in sys.path:
    sys.path.insert(0, RAIZ_BLENDER)

from comun import (
    caja,
    cilindro,
    esfera_organica,
    exportar_modelo,
    lamina_curva,
    limpiar_escena,
    mano_de_dibujo,
    revolucion,
    tubo_curvo,
    u,
)

CARPETA_SALIDA = "IntercambioMercado"


def tam_u(ux: float, uy: float, uz: float):
    """Convierte dimensiones (X, Y arriba, Z frente) de Unity a (X, Y frente, Z arriba) de Blender."""
    return (ux, uz, uy)


def exportar_pieza(nombre: str, max_tris: int = 1400, apoyar_suelo: bool = False) -> None:
    objs = list(bpy.context.scene.objects)
    ruta = os.path.join(CARPETA_SALIDA, nombre + ".fbx")
    exportar_modelo(objs, ruta, max_tris=max_tris, angulo_arista=48.0, apoyar_suelo=apoyar_suelo)


def construir_paquete_papel() -> None:
    """Pescado envuelto en papel de estraza con extremos retorcidos, cordel y cola asomando."""
    limpiar_escena()
    esfera_organica("PapelCuerpo", u(0.0, 0.0, 0.0), tam_u(0.18, 0.088, 0.098), seg_u=12, seg_v=8, material="tela", ruido=0.07, semilla=531)
    caja("PlieguePapel", u(0.0, 0.072, 0.012), tam_u(0.28, 0.026, 0.095), material="piedra_clara", bisel=0.006, rot_deg=(10.0, 4.0, 0.0))
    cilindro("PuntaPapelIzq", u(-0.17, 0.005, 0.0), 0.10, 0.046, 0.018, lados=8, material="tela", rot_deg=(0.0, -90.0, 0.0))
    caja("ColaAsoma", u(0.21, 0.005, 0.0), tam_u(0.095, 0.115, 0.026), material="pescado", bisel=0.005, rot_deg=(0.0, 0.0, 12.0))
    cilindro("CordelA", u(-0.025, 0.0, 0.0), 0.022, 0.094, 0.094, lados=12, material="cuerda", rot_deg=(0.0, 90.0, 0.0))
    cilindro("CordelB", u(0.020, 0.0, 0.0), 0.020, 0.092, 0.092, lados=12, material="cuerda", rot_deg=(0.0, 82.0, 0.0))
    mano_de_dibujo(list(bpy.context.scene.objects), amplitud=0.004, semilla=5301, proteger_suelo=False)
    exportar_pieza("trato_paquete_papel", apoyar_suelo=False)


def construir_cucurucho_frito() -> None:
    """Cucurucho alto de papel con dos piezas de pescado frito dorado asomando arriba."""
    limpiar_escena()
    cilindro("ConoPapel", u(0.0, -0.15, 0.0), 0.28, 0.032, 0.110, lados=12, material="piedra_clara")
    caja("SolapaCono", u(0.035, 0.12, 0.068), tam_u(0.14, 0.088, 0.024), material="tela", bisel=0.006, rot_deg=(-18.0, 8.0, 12.0))
    esfera_organica("FritoA", u(-0.036, 0.165, -0.010), tam_u(0.054, 0.096, 0.044), seg_u=10, seg_v=6, material="pescado", ruido=0.09, semilla=532)
    esfera_organica("FritoB", u(0.042, 0.152, 0.022), tam_u(0.048, 0.088, 0.040), seg_u=10, seg_v=6, material="madera_oscura", ruido=0.10, semilla=533)
    caja("ColaFrito", u(-0.056, 0.258, -0.016), tam_u(0.072, 0.066, 0.022), material="pescado", bisel=0.004, rot_deg=(0.0, 18.0, 0.0))
    mano_de_dibujo(list(bpy.context.scene.objects), amplitud=0.004, semilla=5302, proteger_suelo=False)
    exportar_pieza("trato_cucurucho_frito", apoyar_suelo=False)


def construir_bloque_hielo() -> None:
    """Bloque angular de hielo de mano envuelto en banda de arpillera y cordel."""
    limpiar_escena()
    caja("BloqueHielo", u(0.0, 0.0, 0.0), tam_u(0.22, 0.17, 0.17), material="hielo", subdiv=(2, 2, 2), bisel=0.018)
    caja("FacetaHielo", u(0.06, 0.045, 0.05), tam_u(0.11, 0.10, 0.10), material="hielo", bisel=0.014, rot_deg=(12.0, -8.0, 24.0))
    caja("PanoBase", u(0.0, -0.078, 0.0), tam_u(0.245, 0.040, 0.185), material="tela", bisel=0.008)
    caja("PanoLadoA", u(-0.115, -0.02, 0.0), tam_u(0.032, 0.145, 0.182), material="tela", bisel=0.006)
    caja("PanoLadoB", u(0.115, -0.02, 0.0), tam_u(0.032, 0.145, 0.182), material="tela", bisel=0.006)
    tubo_curvo(
        "CuerdaHielo",
        [u(-0.126, -0.02, 0.0), u(-0.126, 0.090, 0.0), u(0.0, 0.100, 0.0), u(0.126, 0.090, 0.0), u(0.126, -0.02, 0.0)],
        [0.011] * 5,
        lados=6,
        material="cuerda",
    )
    mano_de_dibujo(list(bpy.context.scene.objects), amplitud=0.004, semilla=5303, proteger_suelo=False)
    exportar_pieza("trato_bloque_hielo", apoyar_suelo=False)


def construir_balde_vivo() -> None:
    """Balde pequeño de mano con agua y cola de pez viva asomando. Pivote (0,0,0) en lo alto del asa."""
    limpiar_escena()
    cilindro("CuerpoBalde", u(0.0, -0.34, 0.0), 0.23, 0.092, 0.118, lados=12, material="madera")
    cilindro("ZunchoInf", u(0.0, -0.30, 0.0), 0.022, 0.102, 0.104, lados=12, material="hierro")
    cilindro("ZunchoSup", u(0.0, -0.15, 0.0), 0.024, 0.116, 0.118, lados=12, material="hierro")
    cilindro("AguaBalde", u(0.0, -0.132, 0.0), 0.016, 0.106, 0.108, lados=12, material="agua")
    tubo_curvo(
        "AsaBalde",
        [
            u(-0.118, -0.118, 0.0),
            u(-0.110, -0.045, 0.0),
            u(-0.055, -0.006, 0.0),
            u(0.0, 0.0, 0.0),
            u(0.055, -0.006, 0.0),
            u(0.110, -0.045, 0.0),
            u(0.118, -0.118, 0.0),
        ],
        [0.012] * 7,
        lados=6,
        material="hierro",
    )
    esfera_organica("PezBaldeCuerpo", u(0.02, -0.088, 0.018), tam_u(0.048, 0.076, 0.038), seg_u=10, seg_v=6, material="pescado", ruido=0.05, semilla=534)
    caja("PezBaldeCola", u(0.045, -0.016, 0.030), tam_u(0.078, 0.072, 0.024), material="pescado", bisel=0.005, rot_deg=(12.0, -24.0, -18.0))
    mano_de_dibujo(list(bpy.context.scene.objects), amplitud=0.003, semilla=5304, proteger_suelo=False)
    exportar_pieza("trato_balde_vivo", apoyar_suelo=False)


def construir_atado_seco() -> None:
    """Dos pescados secos aplanados atados juntos por un lazo de cuerda (quien seca)."""
    limpiar_escena()
    esfera_organica("SecoA", u(-0.048, -0.10, 0.0), tam_u(0.044, 0.145, 0.024), seg_u=10, seg_v=6, material="pescado", ruido=0.06, semilla=535)
    caja("SecoColaA", u(-0.056, -0.255, 0.0), tam_u(0.084, 0.062, 0.018), material="madera_oscura", bisel=0.004, rot_deg=(0.0, -10.0, 0.0))
    esfera_organica("SecoB", u(0.048, -0.09, 0.012), tam_u(0.042, 0.138, 0.022), seg_u=10, seg_v=6, material="madera_oscura", ruido=0.06, semilla=536)
    caja("SecoColaB", u(0.056, -0.240, 0.012), tam_u(0.080, 0.058, 0.018), material="pescado", bisel=0.004, rot_deg=(0.0, 12.0, 0.0))
    tubo_curvo(
        "LazoSeco",
        [u(-0.048, -0.02, 0.0), u(-0.028, 0.030, 0.0), u(0.0, 0.044, 0.0), u(0.028, 0.030, 0.008), u(0.048, -0.02, 0.012)],
        [0.012] * 5,
        lados=6,
        material="cuerda",
    )
    cilindro("NudoSeco", u(0.0, -0.018, 0.004), 0.036, 0.026, 0.026, lados=8, material="cuerda")
    mano_de_dibujo(list(bpy.context.scene.objects), amplitud=0.003, semilla=5305, proteger_suelo=False)
    exportar_pieza("trato_atado_seco", apoyar_suelo=False)


def construir_pesca_fresca() -> None:
    """Pez grande recién pescado en sartal de junco/cuerda (quien pesca reparte)."""
    limpiar_escena()
    esfera_organica("PezFresco", u(0.0, -0.15, 0.0), tam_u(0.075, 0.170, 0.054), seg_u=12, seg_v=8, material="pescado", ruido=0.04, semilla=537)
    caja("PezFrescoCola", u(0.018, -0.335, 0.0), tam_u(0.120, 0.088, 0.024), material="pescado", bisel=0.006, rot_deg=(0.0, 14.0, 0.0))
    caja("PezFrescoAleta", u(-0.072, -0.14, 0.0), tam_u(0.046, 0.095, 0.018), material="agua", bisel=0.004, rot_deg=(0.0, -18.0, 0.0))
    tubo_curvo(
        "SartalFresco",
        [u(-0.024, -0.04, 0.0), u(-0.032, 0.012, 0.0), u(0.0, 0.038, 0.0), u(0.032, 0.012, 0.0), u(0.024, -0.04, 0.0)],
        [0.012] * 5,
        lados=6,
        material="cuerda",
    )
    mano_de_dibujo(list(bpy.context.scene.objects), amplitud=0.003, semilla=5306, proteger_suelo=False)
    exportar_pieza("trato_pesca_fresca", apoyar_suelo=False)


def construir_rollo_lona() -> None:
    """Rollo de tela de toldo rayada atado al centro (puesto opcional de toldos)."""
    limpiar_escena()
    cilindro("RolloLona", u(-0.18, 0.0, 0.0), 0.36, 0.070, 0.072, lados=12, material="tela_toldo", rot_deg=(0.0, 90.0, 0.0))
    cilindro("BordeRolloI", u(-0.19, 0.0, 0.0), 0.018, 0.058, 0.058, lados=10, material="tela", rot_deg=(0.0, 90.0, 0.0))
    cilindro("BordeRolloD", u(0.172, 0.0, 0.0), 0.018, 0.058, 0.058, lados=10, material="tela", rot_deg=(0.0, 90.0, 0.0))
    cilindro("CintaRollo", u(-0.018, 0.0, 0.0), 0.036, 0.076, 0.076, lados=12, material="cuerda", rot_deg=(0.0, 90.0, 0.0))
    mano_de_dibujo(list(bpy.context.scene.objects), amplitud=0.003, semilla=5307, proteger_suelo=False)
    exportar_pieza("trato_rollo_lona", apoyar_suelo=False)


def construir_romana() -> None:
    """Balanza romana de mano con gancho y pesa móvil (para el paso de pesar en vivo)."""
    limpiar_escena()
    tubo_curvo(
        "AnillaRomana",
        [u(-0.024, 0.0, 0.0), u(0.0, 0.032, 0.0), u(0.024, 0.0, 0.0), u(0.0, -0.026, 0.0), u(-0.024, 0.0, 0.0)],
        [0.009] * 5,
        lados=6,
        material="hierro",
    )
    caja("BrazoRomana", u(0.09, -0.055, 0.0), tam_u(0.36, 0.020, 0.016), material="hierro", bisel=0.003)
    cilindro("PilonRomana", u(0.21, -0.185, 0.0), 0.088, 0.030, 0.022, lados=10, material="madera_oscura")
    caja("HiloPilon", u(0.21, -0.085, 0.0), tam_u(0.010, 0.065, 0.010), material="hierro")
    tubo_curvo(
        "GanchoRomana",
        [u(-0.055, -0.055, 0.0), u(-0.055, -0.145, 0.0), u(-0.030, -0.172, 0.0), u(-0.010, -0.145, 0.0)],
        [0.010] * 4,
        lados=6,
        material="hierro",
    )
    mano_de_dibujo(list(bpy.context.scene.objects), amplitud=0.002, semilla=5308, proteger_suelo=False)
    exportar_pieza("trato_romana", apoyar_suelo=False)


def construir_moneda() -> None:
    """Moneda gruesa de mercado (10 cm para leerse nítida incluso a 320 px)."""
    limpiar_escena()
    cilindro("DiscoMoneda", u(0.0, -0.008, 0.0), 0.016, 0.050, 0.050, lados=14, material="madera")
    cilindro("RelieveMoneda", u(0.0, -0.010, 0.0), 0.020, 0.038, 0.038, lados=12, material="piedra_clara")
    exportar_pieza("trato_moneda", apoyar_suelo=False)


def construir_huevo() -> None:
    """Huevo ovalado claro y legible (trueque en el puesto de hielo)."""
    limpiar_escena()
    perfil = [
        (0.002, -0.058),
        (0.030, -0.048),
        (0.045, -0.018),
        (0.042, 0.018),
        (0.028, 0.046),
        (0.002, 0.060),
    ]
    revolucion("HuevoTrueque", perfil, u(0.0, 0.0, 0.0), lados=14, material="hielo")
    exportar_pieza("trato_huevo", apoyar_suelo=False)


def construir_tabla_cortes() -> None:
    """Tabla de madera gruesa con mango, cortes tallados y cuchillo apoyado encima."""
    limpiar_escena()
    caja("TablaBase", u(0.0, 0.020, 0.0), tam_u(0.46, 0.040, 0.31), material="madera", subdiv=(3, 2, 1), bisel=0.008)
    caja("TablaMango", u(-0.27, 0.020, 0.0), tam_u(0.12, 0.034, 0.11), material="madera_oscura", bisel=0.006)
    for i, (cx, cz, ang) in enumerate([(-0.04, 0.03, 16.0), (0.04, -0.02, -22.0), (0.10, 0.04, 8.0)]):
        caja(f"Corte_{i}", u(cx, 0.041, cz), tam_u(0.013, 0.005, 0.16), material="madera_oscura", rot_deg=(0.0, 0.0, ang))
    caja("HojaCuchillo", u(0.11, 0.046, -0.06), tam_u(0.19, 0.008, 0.044), material="piedra_clara", bisel=0.002, rot_deg=(0.0, 0.0, -28.0))
    caja("MangoCuchillo", u(0.22, 0.048, -0.01), tam_u(0.11, 0.022, 0.028), material="hierro", bisel=0.004, rot_deg=(0.0, 0.0, -28.0))
    mano_de_dibujo(list(bpy.context.scene.objects), amplitud=0.003, semilla=5311, proteger_suelo=True)
    exportar_pieza("huella_tabla_cortes", apoyar_suelo=True)


def construir_papel_envolver() -> None:
    """Resma baja de hojas de papel de envolver con esquina levantada y ovillo de cordel."""
    limpiar_escena()
    caja("ResmaBase", u(0.0, 0.018, 0.0), tam_u(0.38, 0.036, 0.28), material="piedra_clara", bisel=0.005)
    caja("HojaMedia", u(0.012, 0.040, -0.008), tam_u(0.37, 0.008, 0.27), material="tela", rot_deg=(0.0, 0.0, 6.0))
    # Hoja superior ligeramente curvada/levantada en la esquina
    nx, ny = 6, 4
    rejilla = []
    for ix in range(nx):
        fx = -0.175 + 0.35 * (ix / (nx - 1))
        fila = []
        for iy in range(ny):
            fz = -0.13 + 0.26 * (iy / (ny - 1))
            levant = 0.028 * max(0.0, (fx + 0.05) / 0.23) ** 2 + 0.008 * math.sin(fz * 10.0)
            fila.append(u(fx, 0.048 + levant, fz))
        rejilla.append(fila)
    lamina_curva("HojaCurva", rejilla, material="piedra_clara", grosor=0.008)
    esfera_organica("OvilloCordel", u(-0.11, 0.078, 0.055), tam_u(0.048, 0.038, 0.048), seg_u=10, seg_v=6, material="cuerda", ruido=0.06, semilla=538)
    mano_de_dibujo(list(bpy.context.scene.objects), amplitud=0.002, semilla=5312, proteger_suelo=True)
    exportar_pieza("huella_papel_envolver", apoyar_suelo=True)


def construir_escamas() -> None:
    """Grupo orgánico de escamas claras esparcidas sobre mostrador o piedra."""
    limpiar_escena()
    pts = [
        (-0.18, -0.08, 0.024, 12.0),
        (-0.12, 0.04, 0.028, -28.0),
        (-0.07, -0.04, 0.020, 44.0),
        (-0.02, 0.07, 0.026, 5.0),
        (0.03, -0.02, 0.030, -16.0),
        (0.06, 0.06, 0.022, 62.0),
        (0.11, -0.06, 0.026, -40.0),
        (0.16, 0.02, 0.022, 18.0),
        (-0.14, 0.11, 0.019, 35.0),
        (0.00, -0.10, 0.024, -55.0),
        (0.09, 0.11, 0.023, 24.0),
        (0.19, -0.03, 0.019, -12.0),
    ]
    for i, (x, z, r, ang) in enumerate(pts):
        cilindro(
            f"Escama_{i}",
            u(x, 0.0, z),
            0.007,
            r,
            r * 0.88,
            lados=7,
            material="hielo" if i % 3 != 0 else "piedra_clara",
            rot_deg=(0.0, 0.0, ang),
        )
    exportar_pieza("huella_escamas", apoyar_suelo=True)


def construir_delantal_colgado() -> None:
    """Delantal de lona/hule colgado de un clavo/percha de madera (pivote en la percha (0,0,0))."""
    limpiar_escena()
    cilindro("PerchaMadera", u(0.0, 0.0, -0.02), 0.09, 0.022, 0.018, lados=8, material="madera_oscura", rot_deg=(-90.0, 0.0, 0.0))
    tubo_curvo(
        "CintaCuelloI",
        [u(0.0, 0.01, 0.045), u(-0.065, -0.06, 0.050), u(-0.088, -0.16, 0.054)],
        [0.012] * 3,
        lados=5,
        material="cuerda",
    )
    tubo_curvo(
        "CintaCuelloD",
        [u(0.0, 0.01, 0.045), u(0.065, -0.06, 0.050), u(0.088, -0.16, 0.054)],
        [0.012] * 3,
        lados=5,
        material="cuerda",
    )
    caja("PetoDelantal", u(0.0, -0.25, 0.056), tam_u(0.24, 0.22, 0.030), material="tela", subdiv=(3, 1, 2), bisel=0.006)
    caja("FaldaDelantal", u(0.0, -0.54, 0.062), tam_u(0.38, 0.44, 0.036), material="tela_toldo", subdiv=(4, 1, 3), bisel=0.008)
    caja("BolsilloDelantal", u(0.02, -0.46, 0.082), tam_u(0.16, 0.13, 0.016), material="tela", bisel=0.004)
    tubo_curvo(
        "LazoI",
        [u(-0.18, -0.35, 0.058), u(-0.21, -0.50, 0.066), u(-0.19, -0.66, 0.062)],
        [0.011] * 3,
        lados=5,
        material="cuerda",
    )
    tubo_curvo(
        "LazoD",
        [u(0.18, -0.35, 0.058), u(0.22, -0.51, 0.068), u(0.20, -0.65, 0.060)],
        [0.011] * 3,
        lados=5,
        material="cuerda",
    )
    mano_de_dibujo(list(bpy.context.scene.objects), amplitud=0.006, semilla=5314, proteger_suelo=False)
    exportar_pieza("huella_delantal_colgado", apoyar_suelo=False)


def main() -> None:
    os.makedirs(os.path.join(RAIZ_BLENDER, "..", "Assets", "PortSemblant", "Modelos", CARPETA_SALIDA), exist_ok=True)
    construir_paquete_papel()
    construir_cucurucho_frito()
    construir_bloque_hielo()
    construir_balde_vivo()
    construir_atado_seco()
    construir_pesca_fresca()
    construir_rollo_lona()
    construir_romana()
    construir_moneda()
    construir_huevo()
    construir_tabla_cortes()
    construir_papel_envolver()
    construir_escamas()
    construir_delantal_colgado()
    print("[Encargo53] 14 modelos FBX exportados en Assets/PortSemblant/Modelos/IntercambioMercado/")


if __name__ == "__main__":
    main()
