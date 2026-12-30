"""Generador Blender para las piezas tirables, escondites y sorpresas del Mercado de Hierro.

Ejecución desde la raíz del repositorio:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mercado_escondites.py

Exporta en Assets/PortSemblant/Modelos/MercadoJuego/:
  - mercado_lona.fbx
  - mercado_balde.fbx
  - mercado_tapa_balde.fbx
  - mercado_barril.fbx
  - mercado_sarten.fbx
  - mercado_gaviota.fbx
  - mercado_toldo_marco.fbx
  - mercado_toldo_lona.fbx
  - mercado_gato.fbx
  - mercado_zapato.fbx
  - mercado_botella.fbx
  - mercado_olla.fbx
  - mercado_cangrejo.fbx
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun import (
    caja,
    cilindro,
    esfera_organica,
    exportar_modelo,
    lamina_curva,
    limpiar_escena,
    liston,
    mano_de_dibujo,
    revolucion,
    tubo_curvo,
    u,
)

CARPETA = "MercadoJuego"


def construir_lona():
    """Lona de tela gruesa caída en pliegues sobre un bulto misterioso (~1,15 x 0,72 x 0,95 m)."""
    limpiar_escena()
    nu, nv = 9, 9
    rejilla = []
    for i in range(nu):
        s = (i / (nu - 1)) * 2.0 - 1.0  # -1..1 en X
        fila = []
        for j in range(nv):
            t = (j / (nv - 1)) * 2.0 - 1.0  # -1..1 en Z Unity (Y Blender)
            r = math.sqrt(s * s + t * t)
            # Cúpula plana arriba que cae en falda con pliegues hacia el suelo.
            if r < 0.58:
                alto = 0.68 - 0.10 * (r / 0.58) ** 2
            else:
                k = min(1.0, (r - 0.58) / 0.72)
                alto = max(0.02, 0.58 * (1.0 - k * k))
            pliegue = math.sin(math.atan2(t, s) * 7.0 + r * 3.0) * 0.032 * min(1.0, r)
            x = s * 0.62 + pliegue * (s / max(r, 0.25))
            z_u = t * 0.52 + pliegue * (t / max(r, 0.25))
            y_u = max(0.015, alto + pliegue * 0.45)
            fila.append(u(x, y_u, z_u))
        rejilla.append(fila)

    tela = lamina_curva("LonaPliegues", rejilla, material="tela", grosor=0.028)
    # Cuerda de agarre en una esquina delantera.
    cabo = tubo_curvo(
        "CuerdaLona",
        [u(0.38, 0.14, 0.34), u(0.52, 0.09, 0.48), u(0.60, 0.04, 0.54)],
        0.018,
        lados=6,
        material="cuerda",
    )
    mano_de_dibujo([tela, cabo], amplitud=0.010, frecuencia=2.3, semilla=11, proteger_suelo=True)
    exportar_modelo([tela, cabo], f"{CARPETA}/mercado_lona.fbx", max_tris=1200, angulo_arista=55.0)


def construir_balde():
    """Balde de madera con zunchos de hierro y agua interior (~0,58 m de diámetro, 0,56 m alto)."""
    limpiar_escena()
    piezas = []
    # Cuerpo cónico de madera
    cuerpo = cilindro("CuerpoBalde", (0, 0, 0), 0.56, 0.23, 0.30, lados=12, anillos=2, material="madera")
    piezas.append(cuerpo)
    # Zunchos metálicos
    piezas.append(cilindro("ZunchoInf", (0, 0, 0.10), 0.055, 0.252, 0.258, lados=12, material="hierro", tapas=False))
    piezas.append(cilindro("ZunchoSup", (0, 0, 0.43), 0.06, 0.292, 0.300, lados=12, material="hierro", tapas=False))
    # Borde superior engrosado y agua visible
    piezas.append(cilindro("AguaBalde", (0, 0, 0.48), 0.04, 0.265, 0.270, lados=12, material="agua"))
    # Asas laterales de cuerda/hierro
    for lado in (-1.0, 1.0):
        pts = [
            u(lado * 0.29, 0.48, -0.06),
            u(lado * 0.36, 0.44, 0.0),
            u(lado * 0.29, 0.48, 0.06),
        ]
        piezas.append(tubo_curvo(f"AsaBalde_{int(lado)}", pts, 0.018, lados=6, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=3.2, semilla=21, proteger_suelo=True)
    exportar_modelo(piezas, f"{CARPETA}/mercado_balde.fbx", max_tris=1000, angulo_arista=48.0)


def construir_tapa_balde():
    """Tapa redonda de madera con listón y asa para los baldes."""
    limpiar_escena()
    piezas = [
        cilindro("DiscoTapa", (0, 0, 0), 0.045, 0.32, 0.315, lados=12, material="madera"),
        caja("TravesanoTapa", (0, 0, 0.062), (0.48, 0.08, 0.036), material="madera_oscura", bisel=0.006),
        caja("AsaTapa", (0, 0, 0.108), (0.16, 0.042, 0.052), material="hierro", bisel=0.005),
    ]
    mano_de_dibujo(piezas, amplitud=0.005, frecuencia=4.0, semilla=23, proteger_suelo=True)
    exportar_modelo(piezas, f"{CARPETA}/mercado_tapa_balde.fbx", max_tris=600, angulo_arista=45.0)


def construir_barril():
    """Barril panzudo de salazón con aros de hierro y tapón superior (~0,72 m ancho, 0,98 m alto)."""
    limpiar_escena()
    perfil = [
        (0.28, 0.00),
        (0.32, 0.14),
        (0.365, 0.34),
        (0.38, 0.50),
        (0.365, 0.68),
        (0.32, 0.86),
        (0.29, 0.98),
    ]
    piezas = [revolucion("DuelasBarril", perfil, (0, 0, 0), lados=14, material="madera")]
    for z, r in [(0.11, 0.322), (0.31, 0.372), (0.67, 0.372), (0.87, 0.324)]:
        piezas.append(cilindro(f"Aro_{int(z * 100)}", (0, 0, z), 0.05, r, r, lados=14, material="hierro", tapas=False))
    # Tapa rehundida y tapón
    piezas.append(cilindro("TapaSupBarril", (0, 0, 0.94), 0.03, 0.27, 0.27, lados=12, material="madera_oscura"))
    piezas.append(cilindro("TaponBarril", (0.10, 0.04, 0.96), 0.075, 0.045, 0.052, lados=8, material="cuerda"))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=2.5, semilla=31, proteger_suelo=True)
    exportar_modelo(piezas, f"{CARPETA}/mercado_barril.fbx", max_tris=1200, angulo_arista=48.0)


def construir_sarten():
    """Sartén de hierro colado con mango largo para colgar en cuerda (pivote en la base del aro)."""
    limpiar_escena()
    # Se construye colgada en vertical (+Z Blender = arriba Unity, cara plana mirando a +Y Blender / +Z Unity)
    # para que colgada de una cuerda se lea de frente y de lado.
    piezas = []
    # Cuerpo circular de la sartén en plano XZ (vertical, centro en y_u = 0.24)
    cuerpo = cilindro(
        "CuerpoSarten",
        u(0.0, 0.24, -0.045),
        0.085,
        0.21,
        0.245,
        lados=14,
        material="hierro",
        rot_deg=(-90.0, 0.0, 0.0),
    )
    piezas.append(cuerpo)
    # Mango hacia arriba (+Y Unity) para colgarla del gancho
    mango = liston("MangoSarten", u(0.0, 0.44, 0.0), u(0.0, 0.78, 0.0), 0.052, 0.026, material="madera_oscura", subdiv_largo=2)
    piezas.append(mango)
    # Argolla superior de hierro
    aro = cilindro("ArgollaSarten", u(0.0, 0.79, -0.015), 0.03, 0.036, 0.036, lados=8, material="hierro", rot_deg=(-90.0, 0.0, 0.0))
    piezas.append(aro)

    mano_de_dibujo(piezas, amplitud=0.005, frecuencia=4.5, semilla=41, proteger_suelo=False)
    exportar_modelo(piezas, f"{CARPETA}/mercado_sarten.fbx", max_tris=700, angulo_arista=48.0, apoyar_suelo=True, centrar_xy=True)


def construir_gaviota():
    """Gaviota costera pintada en 3D con cuerpo regordete, alas plegadas y pico largo."""
    limpiar_escena()
    piezas = [
        # Cuerpo principal (inclinado suavemente hacia delante +Z Unity)
        esfera_organica("CuerpoGaviota", u(0.0, 0.24, -0.02), (0.145, 0.24, 0.125), seg_u=10, seg_v=7, material="humo", ruido=0.06, semilla=51),
        # Pecho y cuello
        esfera_organica("CuelloGaviota", u(0.0, 0.33, 0.14), (0.085, 0.09, 0.095), seg_u=8, seg_v=6, material="humo", ruido=0.05, semilla=52),
        # Cabeza
        esfera_organica("CabezaGaviota", u(0.0, 0.41, 0.19), (0.082, 0.095, 0.078), seg_u=8, seg_v=6, material="humo", ruido=0.04, semilla=53),
        # Pico oscuro y afilado
        cilindro("PicoGaviota", u(0.0, 0.40, 0.26), 0.145, 0.030, 0.008, lados=6, material="hierro", rot_deg=(-92.0, 0.0, 0.0)),
        # Alas plegadas con puntas oscuras
        caja("AlaIzqGav", u(-0.125, 0.25, -0.05), (0.055, 0.34, 0.12), material="piedra_clara", bisel=0.012, rot_deg=(8.0, -10.0, -8.0)),
        caja("AlaDerGav", u(0.125, 0.25, -0.05), (0.055, 0.34, 0.12), material="piedra_clara", bisel=0.012, rot_deg=(8.0, 10.0, 8.0)),
        caja("PuntaAlaI", u(-0.10, 0.22, -0.24), (0.045, 0.18, 0.07), material="hierro", bisel=0.008, rot_deg=(-8.0, 0.0, -12.0)),
        caja("PuntaAlaD", u(0.10, 0.22, -0.24), (0.045, 0.18, 0.07), material="hierro", bisel=0.008, rot_deg=(-8.0, 0.0, 12.0)),
        # Cola
        caja("ColaGav", u(0.0, 0.21, -0.31), (0.14, 0.16, 0.025), material="humo", rot_deg=(-12.0, 0.0, 0.0)),
        # Patas
        liston("PataI", u(-0.055, 0.01, 0.01), u(-0.055, 0.16, -0.01), 0.024, 0.024, material="hierro"),
        liston("PataD", u(0.055, 0.01, 0.01), u(0.055, 0.16, -0.01), 0.024, 0.024, material="hierro"),
        caja("PieI", u(-0.055, 0.012, 0.04), (0.065, 0.09, 0.02), material="hierro"),
        caja("PieD", u(0.055, 0.012, 0.04), (0.065, 0.09, 0.02), material="hierro"),
    ]
    mano_de_dibujo(piezas, amplitud=0.004, frecuencia=5.0, semilla=55, proteger_suelo=True)
    exportar_modelo(piezas, f"{CARPETA}/mercado_gaviota.fbx", max_tris=1200, angulo_arista=50.0)


def construir_toldo_marco():
    """Estructura ligera de cuatro postes de hierro para toldos de isla (3,2 x 3,32 x 2,4 m)."""
    limpiar_escena()
    piezas = []
    hx, hz, alto = 1.55, 1.15, 3.32
    for sx in (-1.0, 1.0):
        for sz in (-1.0, 1.0):
            piezas.append(cilindro(f"Poste_{int(sx)}_{int(sz)}", u(sx * hx, 0.0, sz * hz), alto, 0.05, 0.042, lados=8, material="hierro"))
            piezas.append(cilindro(f"PiePoste_{int(sx)}_{int(sz)}", u(sx * hx, 0.0, sz * hz), 0.12, 0.10, 0.06, lados=8, material="madera_oscura"))
    # Barras superiores perimetrales (inclinadas suavemente hacia delante para ver bien las sombras desde abajo).
    piezas.append(liston("BarraNorte", u(-hx, alto - 0.18, hz), u(hx, alto - 0.18, hz), 0.065, 0.065, material="madera_oscura"))
    piezas.append(liston("BarraSur", u(-hx, alto, -hz), u(hx, alto, -hz), 0.065, 0.065, material="madera_oscura"))
    piezas.append(liston("BarraOeste", u(-hx, alto, -hz), u(-hx, alto - 0.18, hz), 0.06, 0.06, material="hierro"))
    piezas.append(liston("BarraEste", u(hx, alto, -hz), u(hx, alto - 0.18, hz), 0.06, 0.06, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=1.5, semilla=61, proteger_suelo=True)
    exportar_modelo(piezas, f"{CARPETA}/mercado_toldo_marco.fbx", max_tris=1000, angulo_arista=48.0)


def construir_toldo_lona():
    """Lona tensada con ligera comba y faldón festoneado (centrada en el origen para animarla al tirar)."""
    limpiar_escena()
    nu, nv = 9, 7
    hx, hz = 1.62, 1.24
    rejilla = []
    for i in range(nu):
        s = (i / (nu - 1)) * 2.0 - 1.0
        fila = []
        for j in range(nv):
            t = (j / (nv - 1)) * 2.0 - 1.0
            inclinacion = -t * 0.09
            comba = -0.13 * (1.0 - s * s) * (1.0 - t * t)
            onda = math.sin(s * math.pi * 3.0) * 0.018 * (1.0 - abs(t) * 0.4)
            fila.append(u(s * hx, inclinacion + comba + onda, t * hz))
        rejilla.append(fila)

    lona = lamina_curva("TelaToldoIsla", rejilla, material="tela_toldo", grosor=0.032)
    # Cuerda con borla colgando a la altura de la mano (~1,42 m del suelo con lona en 3,24 m).
    cuerda = tubo_curvo(
        "CuerdaToldo",
        [u(hx * 0.86, 0.05, -hz * 0.92), u(hx * 0.90, -0.92, -hz * 0.96), u(hx * 0.88, -1.78, -hz * 0.94)],
        0.022,
        lados=6,
        material="cuerda",
    )
    borla = esfera_organica("BorlaToldo", u(hx * 0.88, -1.86, -hz * 0.94), (0.068, 0.068, 0.088), seg_u=8, seg_v=6, material="madera_oscura", ruido=0.08, semilla=63)
    mano_de_dibujo([lona, cuerda, borla], amplitud=0.008, frecuencia=2.1, semilla=65, proteger_suelo=False)
    exportar_modelo([lona, cuerda, borla], f"{CARPETA}/mercado_toldo_lona.fbx", max_tris=1100, angulo_arista=55.0, apoyar_suelo=False)


def construir_gato():
    """Gato callejero del mercado en postura alerta con cola en interrogación."""
    limpiar_escena()
    piezas = [
        esfera_organica("LomoGato", u(0.0, 0.26, 0.0), (0.11, 0.25, 0.12), seg_u=10, seg_v=7, material="hierro", ruido=0.05, semilla=71),
        esfera_organica("CabezaGato", u(0.0, 0.36, 0.24), (0.09, 0.10, 0.085), seg_u=8, seg_v=6, material="hierro", ruido=0.04, semilla=72),
        # Orejas triangulares
        cilindro("OrejaI", u(-0.055, 0.42, 0.24), 0.085, 0.032, 0.005, lados=4, material="hierro", rot_deg=(0, 14, 0)),
        cilindro("OrejaD", u(0.055, 0.42, 0.24), 0.085, 0.032, 0.005, lados=4, material="hierro", rot_deg=(0, -14, 0)),
        # Patas
        liston("PataGatoFI", u(-0.06, 0.0, 0.16), u(-0.06, 0.22, 0.15), 0.042, 0.042, material="hierro"),
        liston("PataGatoFD", u(0.06, 0.0, 0.16), u(0.06, 0.22, 0.15), 0.042, 0.042, material="hierro"),
        liston("PataGatoTI", u(-0.065, 0.0, -0.15), u(-0.065, 0.22, -0.14), 0.046, 0.046, material="hierro"),
        liston("PataGatoTD", u(0.065, 0.0, -0.15), u(0.065, 0.22, -0.14), 0.046, 0.046, material="hierro"),
        # Cola arqueada arriba
        tubo_curvo(
            "ColaGato",
            [u(0.0, 0.27, -0.22), u(0.0, 0.39, -0.31), u(0.0, 0.54, -0.29), u(0.0, 0.62, -0.21)],
            [0.030, 0.026, 0.022, 0.018],
            lados=6,
            material="hierro",
        ),
    ]
    mano_de_dibujo(piezas, amplitud=0.005, frecuencia=4.0, semilla=75, proteger_suelo=True)
    exportar_modelo(piezas, f"{CARPETA}/mercado_gato.fbx", max_tris=900, angulo_arista=50.0)


def construir_zapato():
    """Bota vieja del puerto que sale disparada de toldos o cestas."""
    limpiar_escena()
    piezas = [
        caja("SuelaZapato", u(0.0, 0.03, 0.04), (0.14, 0.36, 0.055), material="hierro", bisel=0.01),
        esfera_organica("PunteraZapato", u(0.0, 0.09, 0.12), (0.075, 0.13, 0.065), seg_u=8, seg_v=6, material="madera_oscura", ruido=0.06, semilla=81),
        cilindro("CanaZapato", u(0.0, 0.05, -0.06), 0.26, 0.068, 0.078, lados=8, material="madera_oscura"),
    ]
    mano_de_dibujo(piezas, amplitud=0.005, frecuencia=4.2, semilla=83, proteger_suelo=True)
    exportar_modelo(piezas, f"{CARPETA}/mercado_zapato.fbx", max_tris=600, angulo_arista=48.0)


def construir_botella():
    """Botella de vidrio panzuda con cuello estrecho y corcho."""
    limpiar_escena()
    perfil = [
        (0.075, 0.00),
        (0.080, 0.18),
        (0.072, 0.23),
        (0.032, 0.28),
        (0.030, 0.39),
        (0.038, 0.41),
        (0.030, 0.42),
    ]
    piezas = [
        revolucion("CuerpoBotella", perfil, (0, 0, 0), lados=10, material="vidrio"),
        cilindro("CorchoBotella", (0, 0, 0.41), 0.045, 0.024, 0.026, lados=8, material="cuerda"),
    ]
    mano_de_dibujo(piezas, amplitud=0.004, frecuencia=5.0, semilla=91, proteger_suelo=True)
    exportar_modelo(piezas, f"{CARPETA}/mercado_botella.fbx", max_tris=500, angulo_arista=48.0)


def construir_olla():
    """Olla pesada de hierro con dos asas para sorpresas ruidosas."""
    limpiar_escena()
    perfil = [
        (0.16, 0.00),
        (0.22, 0.10),
        (0.21, 0.24),
        (0.19, 0.29),
        (0.215, 0.31),
        (0.18, 0.31),
    ]
    piezas = [revolucion("CuerpoOlla", perfil, (0, 0, 0), lados=12, material="hierro")]
    for lado in (-1.0, 1.0):
        pts = [u(lado * 0.20, 0.24, -0.05), u(lado * 0.28, 0.25, 0.0), u(lado * 0.20, 0.24, 0.05)]
        piezas.append(tubo_curvo(f"AsaOlla_{int(lado)}", pts, 0.018, lados=6, material="madera_oscura"))
    mano_de_dibujo(piezas, amplitud=0.006, frecuencia=3.8, semilla=95, proteger_suelo=True)
    exportar_modelo(piezas, f"{CARPETA}/mercado_olla.fbx", max_tris=700, angulo_arista=48.0)


def construir_cangrejo():
    """Cangrejo de caparazón ancho y pinzas levantadas que corre de lado."""
    limpiar_escena()
    piezas = [
        esfera_organica("Caparazon", u(0.0, 0.09, 0.0), (0.16, 0.11, 0.065), seg_u=10, seg_v=6, material="pescado", ruido=0.07, semilla=101),
    ]
    for lado in (-1.0, 1.0):
        # Pinzas delanteras alzadas
        piezas.append(liston(f"BrazoPinza_{int(lado)}", u(lado * 0.12, 0.09, 0.06), u(lado * 0.22, 0.14, 0.16), 0.032, 0.028, material="pescado"))
        piezas.append(esfera_organica(f"Pinza_{int(lado)}", u(lado * 0.23, 0.16, 0.21), (0.048, 0.065, 0.042), seg_u=7, seg_v=5, material="pescado", ruido=0.05, semilla=103))
        # Tres patas por lado
        for k, dz in enumerate((-0.05, 0.0, 0.05)):
            piezas.append(liston(f"PataC_{int(lado)}_{k}", u(lado * 0.13, 0.08, dz), u(lado * 0.25, 0.01, dz * 1.4), 0.020, 0.020, material="hierro"))
    mano_de_dibujo(piezas, amplitud=0.004, frecuencia=5.0, semilla=107, proteger_suelo=True)
    exportar_modelo(piezas, f"{CARPETA}/mercado_cangrejo.fbx", max_tris=800, angulo_arista=48.0)


def main():
    construir_lona()
    construir_balde()
    construir_tapa_balde()
    construir_barril()
    construir_sarten()
    construir_gaviota()
    construir_toldo_marco()
    construir_toldo_lona()
    construir_gato()
    construir_zapato()
    construir_botella()
    construir_olla()
    construir_cangrejo()
    print("[mercado_escondites] Todas las piezas exportadas correctamente.")


if __name__ == "__main__":
    main()
