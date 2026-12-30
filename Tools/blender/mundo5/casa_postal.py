"""Genera los modelos del signo clave del Mundo 5: la casa de la postal por fuera, su interior vivido
y las piezas movibles de las dos noches (quienes habitan / la fiesta).

Referencias de Néstor:
  - ig-girasol.png: casita con hastial ligeramente ladeado, vano arqueado y chimenea torcida.
  - ig-cuerpo-y-noche.png: perfiles suaves y pincelada nocturna densa.
  - ig-city-lights.png: ventanas encendidas en la noche sobre fachadas oscuras.

Exporta en Assets/PortSemblant/Modelos/Mundo5/:
  - casa_postal_exterior.fbx (<= 3800 tris): fachada de la postal, sala hueca transitable
    con puerta arqueada de 2,48 m (sin hoja fija: la hoja articulada va aparte) y obra reciente.
  - casa_postal_interior.fbx (<= 2400 tris): alfombra, alacena, cortina, hamaca, lámpara de techo
    y objetos usados (zapatos en la puerta, juguete en el suelo, ropa tendida interior, banqueta de farol).
  - hoja_puerta_casa.fbx (<= 900 tris): hoja de puerta con pivote en la bisagra y argolla de hierro.
  - mesa_casa.fbx (<= 1400 tris): mesa usada con tabla de cortes, muescas, taza con marca de uso,
    jarra, cuencos, platos y lámpara de mesa.
  - silla_remendada.fbx (<= 900 tris): silla de madera con pata entablillada, ataduras de cuerda,
    listón cambiado y paño colgado.
  - silla_casa.fbx (<= 800 tris): silla doméstica de madera con pivote en el suelo (para la tercera silla).
  - plato_extra.fbx (<= 500 tris): plato hondo de loza con cuchara para servir al invitado esperado.
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun_m5 import (
    caja_u,
    cilindro_u,
    esfera_u,
    exportar_m5,
    lamina_u,
    limpiar_escena,
    liston_u,
    mano_de_dibujo,
    prisma_u,
    revolucion_u,
    tubo_u,
)


def _ventana_postigos(prefijo, cx, cy, z_frente, ancho=1.12, alto=1.62, abierta=True):
    """Ventana nocturna con luz interior cálida y dos hojas de postigos de celosía."""
    piezas = []
    piezas.append(caja_u(f"{prefijo}_marco_sup", cx, cy + alto * 0.5 + 0.05, z_frente + 0.04, ancho + 0.20, 0.11, 0.14, "madera_oscura"))
    piezas.append(caja_u(f"{prefijo}_alfeizar", cx, cy - alto * 0.5 - 0.06, z_frente + 0.08, ancho + 0.28, 0.12, 0.22, "piedra_clara"))
    piezas.append(caja_u(f"{prefijo}_jamba_i", cx - ancho * 0.5 - 0.05, cy, z_frente + 0.04, 0.10, alto, 0.12, "madera_oscura"))
    piezas.append(caja_u(f"{prefijo}_jamba_d", cx + ancho * 0.5 + 0.05, cy, z_frente + 0.04, 0.10, alto, 0.12, "madera_oscura"))
    piezas.append(caja_u(f"{prefijo}_luz", cx, cy, z_frente - 0.01, ancho - 0.04, alto - 0.06, 0.05, "luz_fiesta"))
    piezas.append(caja_u(f"{prefijo}_cruz_v", cx, cy, z_frente + 0.025, 0.05, alto - 0.04, 0.04, "madera_oscura"))
    piezas.append(caja_u(f"{prefijo}_cruz_h", cx, cy + 0.14, z_frente + 0.025, ancho - 0.04, 0.05, 0.04, "madera_oscura"))

    hoja_w = ancho * 0.48
    for sgn, tag, ang in ((-1.0, "i", -16.0 if abierta else -4.0), (1.0, "d", 14.0 if abierta else 4.0)):
        px = cx + sgn * (ancho * 0.5 + hoja_w * 0.5 + 0.06)
        piezas.append(
            caja_u(f"{prefijo}_post_{tag}", px, cy, z_frente + 0.08, hoja_w, alto - 0.04, 0.06, "madera_oscura", rot_u=(0.0, ang, 0.0))
        )
    return piezas


def construir_casa_exterior():
    limpiar_escena()
    piezas = []

    zf = 0.0
    zb = -5.6
    y_piso2 = 3.35
    y_alero = 5.85

    # Solera interior continua (y = 0..0,024 para que alfombra, zapatos, juguete y patas apoyen limpios encima).
    piezas.append(caja_u("solera_interior", 0.0, 0.012, -2.80, 8.80, 0.024, 5.75, "piedra_calle", subdiv=(2, 1, 2)))
    piezas.append(caja_u("umbral_entrada", 0.0, 0.020, 0.24, 2.85, 0.040, 0.56, "piedra_clara"))

    # Planta baja frontal partida por el gran vano arqueado de entrada (x in [-1.25, +1.25]).
    piezas.append(caja_u("muro_frente_izq", -2.82, 1.68, zf, 3.16, 3.36, 0.36, "estuco_fachada", subdiv=(2, 2, 1)))
    piezas.append(caja_u("muro_frente_der", 2.82, 1.68, zf, 3.16, 3.36, 0.36, "estuco_fachada", subdiv=(2, 2, 1)))
    piezas.append(caja_u("zocalo_frente_izq", -2.82, 0.32, zf + 0.04, 3.22, 0.64, 0.42, "piedra_calle"))
    piezas.append(caja_u("zocalo_frente_der", 2.82, 0.32, zf + 0.04, 3.22, 0.64, 0.42, "piedra_calle"))
    piezas.append(caja_u("dintel_entrada", 0.0, 3.10, zf, 2.80, 0.52, 0.38, "estuco_fachada"))

    # Arco moldeado de piedra clara rodeando el vano (sin hoja fija: la hoja articulada se monta aparte).
    piezas.append(caja_u("jamba_puerta_i", -1.28, 1.42, zf + 0.08, 0.24, 2.84, 0.44, "piedra_clara"))
    piezas.append(caja_u("jamba_puerta_d", 1.28, 1.42, zf + 0.08, 0.24, 2.84, 0.44, "piedra_clara"))
    n_arco = 7
    for i in range(n_arco):
        tm = math.pi * ((i + 0.5) / n_arco)
        ax = math.cos(tm) * 1.24
        ay = 2.52 + math.sin(tm) * 0.44
        ang_z = math.degrees(math.atan2(0.44 * math.cos(tm), -1.24 * math.sin(tm)))
        piezas.append(caja_u(f"dovela_{i}", ax, ay, zf + 0.12, 0.36, 0.22, 0.28, "piedra_clara", rot_u=(0.0, 0.0, ang_z)))

    # Ventanas bajas encendidas.
    piezas.extend(_ventana_postigos("vent_baja_i", -2.85, 1.82, zf + 0.18, ancho=1.08, alto=1.32, abierta=True))
    piezas.extend(_ventana_postigos("vent_baja_d", 2.85, 1.82, zf + 0.18, ancho=1.08, alto=1.32, abierta=True))

    # Planta alta de fachada frontal y hastial escalonado.
    piezas.append(caja_u("muro_frente_alto", 0.0, 4.60, zf, 8.80, 2.50, 0.36, "estuco_fachada", subdiv=(3, 2, 1)))
    piezas.append(caja_u("cornisa_media", 0.0, y_piso2 + 0.04, zf + 0.18, 9.10, 0.18, 0.44, "piedra_clara"))
    piezas.append(caja_u("cornisa_alero", 0.0, y_alero, zf + 0.24, 9.20, 0.20, 0.56, "piedra_clara"))

    perfil_hastial = [
        (-4.35, y_alero),
        (-2.20, y_alero + 0.92),
        (-0.18, y_alero + 1.62),
        (2.35, y_alero + 0.85),
        (4.35, y_alero),
    ]
    piezas.append(prisma_u("hastial_frente", perfil_hastial, 0.36, 0.0, 0.0, zf, "estuco_fachada"))
    piezas.append(cilindro_u("oculo_luz", -0.10, y_alero + 0.72, zf + 0.16, 0.12, 0.40, 0.40, lados=10, material="luz_fiesta", rot_b=(90.0, 0.0, 0.0)))
    pts_aro = [
        (-0.10 + math.cos(2.0 * math.pi * k / 10.0) * 0.44, y_alero + 0.72 + math.sin(2.0 * math.pi * k / 10.0) * 0.44, zf + 0.22)
        for k in range(10)
    ]
    piezas.append(tubo_u("oculo_aro", pts_aro, 0.055, lados=5, material="piedra_clara", cerrar=True))

    piezas.extend(_ventana_postigos("vent_alta_i", -2.35, 4.62, zf + 0.18, ancho=1.18, alto=1.68, abierta=True))
    piezas.extend(_ventana_postigos("vent_alta_d", 2.35, 4.62, zf + 0.18, ancho=1.18, alto=1.68, abierta=True))

    # Balcón de hierro forjado.
    piezas.append(caja_u("balcon_losa", 0.0, y_piso2 + 0.08, zf + 0.62, 6.20, 0.14, 1.05, "piedra_clara"))
    for bx in (-2.7, -0.9, 0.9, 2.7):
        piezas.append(liston_u(f"mensula_{bx:.1f}", (bx, y_piso2 - 0.48, zf + 0.16), (bx, y_piso2 + 0.04, zf + 1.02), 0.08, 0.09, "hierro"))
    piezas.append(liston_u("baranda_sup_f", (-3.06, y_piso2 + 1.02, zf + 1.10), (3.06, y_piso2 + 1.02, zf + 1.10), 0.05, 0.05, "hierro"))
    piezas.append(liston_u("baranda_inf_f", (-3.06, y_piso2 + 0.22, zf + 1.10), (3.06, y_piso2 + 0.22, zf + 1.10), 0.04, 0.04, "hierro"))
    for sgn, tag in ((-1.0, "i"), (1.0, "d")):
        piezas.append(liston_u(f"baranda_lat_{tag}", (sgn * 3.06, y_piso2 + 1.02, zf + 0.16), (sgn * 3.06, y_piso2 + 1.02, zf + 1.10), 0.05, 0.05, "hierro"))
        piezas.append(liston_u(f"baranda_lat_p_{tag}", (sgn * 3.06, y_piso2 + 0.14, zf + 1.10), (sgn * 3.06, y_piso2 + 1.04, zf + 1.10), 0.055, 0.055, "hierro"))
    for k in range(13):
        kx = -2.80 + k * (5.60 / 12.0)
        piezas.append(liston_u(f"barrote_{k}", (kx, y_piso2 + 0.16, zf + 1.10), (kx, y_piso2 + 1.02, zf + 1.10), 0.028, 0.028, "hierro"))

    # Farol cálido colgado sobre el dintel de la puerta.
    piezas.append(liston_u("farol_sop", (0.0, 3.24, zf + 0.18), (0.0, 3.24, zf + 0.62), 0.04, 0.04, "hierro"))
    piezas.append(esfera_u("farol_globo", 0.0, 3.02, zf + 0.58, 0.18, 0.22, 0.18, seg_u=8, seg_v=6, material="luz_fiesta", ruido=0.05, semilla=4))

    # Muros interiores / laterales y forjado del salón transitable.
    # El muro del fondo lleva estuco más cálido y claro en su interior para destacar siluetas, postal y dibujo.
    piezas.append(caja_u("muro_fondo", 0.0, 2.95, zb, 8.80, 5.90, 0.34, "estuco_fachada", subdiv=(2, 2, 1)))
    piezas.append(caja_u("muro_lat_izq", -4.24, 2.95, -2.80, 0.34, 5.90, 5.60, "estuco_noche", subdiv=(1, 2, 2)))
    piezas.append(caja_u("muro_lat_der_sup", 4.24, 4.60, -2.80, 0.34, 2.50, 5.60, "estuco_noche"))
    piezas.append(caja_u("muro_lat_der_tramo", 4.24, 1.68, -4.15, 0.34, 3.36, 2.90, "ladrillo_fresco", subdiv=(1, 2, 2)))
    piezas.append(caja_u("pilar_lat_der", 4.24, 1.68, -0.45, 0.38, 3.36, 0.72, "ladrillo_fresco"))
    piezas.append(caja_u("forjado_techo", 0.0, y_piso2, -2.80, 8.60, 0.22, 5.50, "madera_oscura"))

    # Cubierta a dos aguas y chimenea torcida.
    perfil_hastial_fondo = [(-4.35, y_alero), (-0.12, y_alero + 1.56), (4.35, y_alero)]
    piezas.append(prisma_u("hastial_fondo", perfil_hastial_fondo, 0.34, 0.0, 0.0, zb, "estuco_noche"))
    piezas.append(caja_u("tejado_izq", -2.30, y_alero + 0.78, -2.85, 5.10, 0.22, 6.45, "teja", subdiv=(2, 1, 2), rot_u=(0.0, 0.0, 19.5)))
    piezas.append(caja_u("tejado_der", 2.30, y_alero + 0.76, -2.85, 5.10, 0.22, 6.45, "teja", subdiv=(2, 1, 2), rot_u=(0.0, 0.0, -19.0)))
    piezas.append(caja_u("cumbrera", 0.0, y_alero + 1.62, -2.85, 0.38, 0.28, 6.50, "teja"))
    piezas.append(caja_u("chimenea", -2.60, y_alero + 1.55, -4.10, 0.72, 1.55, 0.72, "ladrillo_fresco", rot_u=(3.0, 4.0, -4.5)))
    piezas.append(caja_u("remate_chimenea", -2.65, y_alero + 2.34, -4.12, 0.88, 0.16, 0.88, "piedra_clara", rot_u=(3.0, 4.0, -4.5)))

    # Evidencia de obra reciente (puntales, ladrillos frescos y escalera).
    piezas.append(liston_u("puntal_obra_1", (4.40, 4.75, -0.35), (5.38, 0.02, -0.95), 0.11, 0.11, "madera"))
    piezas.append(liston_u("puntal_obra_2", (4.40, 3.60, -1.95), (5.28, 0.02, -2.45), 0.11, 0.11, "madera"))
    piezas.append(liston_u("travesano_obra", (4.95, 1.80, -0.75), (4.95, 1.80, -2.35), 0.08, 0.08, "madera_oscura"))
    ladrillos = [
        (4.78, 0.11, -3.45, 0.42, 0.22, 0.24, 6.0),
        (5.12, 0.11, -3.65, 0.40, 0.22, 0.24, -12.0),
        (4.92, 0.33, -3.55, 0.42, 0.22, 0.24, 14.0),
        (4.84, 0.55, -3.52, 0.38, 0.22, 0.22, -4.0),
    ]
    for idx, (lx, ly, lz, wx, wy, wz, gy) in enumerate(ladrillos):
        piezas.append(caja_u(f"ladrillo_{idx}", lx, ly, lz, wx, wy, wz, "ladrillo_fresco", rot_u=(0.0, gy, 0.0)))

    piezas.append(liston_u("escalera_izq", (-4.82, 0.02, -1.30), (-4.42, 4.25, -1.30), 0.075, 0.075, "madera"))
    piezas.append(liston_u("escalera_der", (-4.82, 0.02, -2.02), (-4.42, 4.25, -2.02), 0.075, 0.075, "madera"))
    for k in range(7):
        t = (k + 0.7) / 7.8
        ex = -4.82 + 0.40 * t
        ey = 0.02 + 4.23 * t
        piezas.append(liston_u(f"peldano_{k}", (ex, ey, -1.30), (ex, ey, -2.02), 0.055, 0.045, "madera_oscura"))

    mano_de_dibujo(piezas, amplitud=0.018, frecuencia=1.4, semilla=51, proteger_suelo=True, inclinar_xz=(0.008, -0.004))
    return exportar_m5(piezas, "casa_postal_exterior.fbx", max_tris=3800, angulo_arista=48.0, apoyar_suelo=True)


def construir_casa_interior():
    """Entorno fijo vivido de la habitación (mesa, sillas y puerta van como piezas movibles aparte).

    Incluye objetos usados que cuentan que alguien vive ahí:
      - Zapatos gastados junto a la jamba de la puerta.
      - Juguete de madera con ruedas en el borde de la alfombra.
      - Ropa tendida interior en el rincón izquierdo (camisa, paño y pinzas).
      - Alfombra tejida, alacena con vajilla y libros, hamaca, cortina y lámpara colgante.
    """
    limpiar_escena()
    piezas = []

    # Alfombra tejida en el centro del salón apoyada sobre la solera (y = 0,026..0,054).
    piezas.append(caja_u("alfombra_sala", 0.05, 0.040, -2.75, 3.65, 0.028, 2.55, "tela", subdiv=(2, 1, 2)))
    piezas.append(caja_u("alfombra_franja_a", -1.45, 0.050, -2.75, 0.28, 0.016, 2.48, "tela_fiesta"))
    piezas.append(caja_u("alfombra_franja_b", 1.55, 0.050, -2.75, 0.28, 0.016, 2.48, "tela_fiesta"))

    # Alacena / aparador contra el muro del fondo derecho (-X), dejando limpio x in [-0.75, +2.0] para postal + dibujo.
    ax, az = -1.92, -5.02
    piezas.append(caja_u("alacena_base", ax, 0.48, az, 1.80, 0.96, 0.62, "madera_oscura"))
    piezas.append(caja_u("alacena_tapa", ax, 0.98, az + 0.03, 1.88, 0.07, 0.68, "madera"))
    piezas.append(caja_u("alacena_estante_i", ax - 0.84, 1.56, az - 0.08, 0.08, 1.12, 0.36, "madera_oscura"))
    piezas.append(caja_u("alacena_estante_d", ax + 0.84, 1.56, az - 0.08, 0.08, 1.12, 0.36, "madera_oscura"))
    piezas.append(caja_u("alacena_balda_1", ax, 1.52, az - 0.08, 1.72, 0.06, 0.34, "madera"))
    piezas.append(caja_u("alacena_balda_2", ax, 2.08, az - 0.08, 1.78, 0.07, 0.38, "madera"))
    # Vajilla usada, cazo y libros ladeados en la alacena.
    piezas.append(cilindro_u("platos_pila", ax - 0.46, 1.02, az + 0.05, 0.16, 0.14, 0.15, lados=8, material="ceramica"))
    piezas.append(revolucion_u("olla_alacena", [(0.11, 0.0), (0.14, 0.08), (0.12, 0.18), (0.13, 0.20)], ax + 0.04, 1.02, az + 0.04, lados=8, material="ladrillo_fresco"))
    piezas.append(caja_u("libros_1", ax + 0.44, 1.16, az - 0.04, 0.11, 0.28, 0.22, "tela_fiesta", rot_u=(0.0, 0.0, 10.0)))
    piezas.append(caja_u("libros_2", ax + 0.58, 1.15, az - 0.04, 0.10, 0.26, 0.22, "tela", rot_u=(0.0, 0.0, -7.0)))
    piezas.append(caja_u("cuaderno_balda", ax - 0.18, 1.58, az - 0.04, 0.34, 0.05, 0.24, "tela", rot_u=(0.0, 14.0, 0.0)))

    # Cortina doméstica colgada junto al muro lateral derecho (-X).
    rej_cortina = []
    for i in range(6):
        tx = i / 5.0
        z_c = -2.35 + tx * 1.40
        ond = math.sin(tx * 3.0 * math.pi) * 0.07
        rej_cortina.append([
            (-3.88 + ond, 2.95, z_c),
            (-3.82 + ond * 1.4, 1.75, z_c + 0.04),
            (-3.72 + ond * 1.6, 0.35, z_c + 0.08),
        ])
    piezas.append(lamina_u("cortina_sala", rej_cortina, material="tela", grosor=0.026))

    # Hamaca recogida en el rincón fondo-izquierdo (+X).
    rej_hamaca = []
    for i in range(7):
        t = i / 6.0
        hx = 1.65 + t * 2.15
        hz = -4.95 + t * 1.05
        pandeo = math.sin(t * math.pi) * 0.52
        ancho = 0.06 + math.sin(t * math.pi) * 0.38
        hy = 1.52 - pandeo
        rej_hamaca.append([
            (hx - ancho * 0.35, hy + 0.14, hz - ancho * 0.45),
            (hx, hy, hz),
            (hx + ancho * 0.35, hy + 0.14, hz + ancho * 0.45),
        ])
    piezas.append(lamina_u("hamaca_rincon", rej_hamaca, material="tela_fiesta", grosor=0.024))
    piezas.append(tubo_u("hamaca_cuerda_a", [(1.32, 2.04, -5.40), (1.65, 1.52, -4.95)], 0.024, lados=5, material="cuerda"))
    piezas.append(tubo_u("hamaca_cuerda_b", [(3.80, 1.52, -3.90), (4.04, 2.04, -3.72)], 0.024, lados=5, material="cuerda"))
    piezas.append(caja_u("hamaca_argolla_a", 1.32, 2.04, -5.41, 0.12, 0.16, 0.10, "hierro"))
    piezas.append(caja_u("hamaca_argolla_b", 4.05, 2.04, -3.72, 0.10, 0.16, 0.12, "hierro"))

    # --- OBJETO USADO 1: ZAPATOS EN LA PUERTA (par gastado y ladeado junto a la jamba izquierda, visible desde la calle) ---
    for z_idx, (zx, zz, zang) in enumerate(((0.98, -0.62, 22.0), (1.28, -0.74, -14.0))):
        piezas.append(caja_u(f"zapato_suela_{z_idx}", zx, 0.046, zz, 0.14, 0.042, 0.32, "hierro", rot_u=(0.0, zang, 0.0)))
        piezas.append(caja_u(f"zapato_cuerpo_{z_idx}", zx, 0.115, zz - 0.01, 0.13, 0.11, 0.29, "madera_oscura", rot_u=(0.0, zang, 0.0)))
        piezas.append(esfera_u(f"zapato_punta_{z_idx}", zx + math.sin(math.radians(zang)) * 0.10, 0.095, zz + math.cos(math.radians(zang)) * 0.10, 0.068, 0.058, 0.088, seg_u=6, seg_v=4, material="madera_oscura", ruido=0.05, semilla=21 + z_idx))
        piezas.append(caja_u(f"zapato_boca_{z_idx}", zx - math.sin(math.radians(zang)) * 0.06, 0.165, zz - math.cos(math.radians(zang)) * 0.06, 0.095, 0.045, 0.115, "hierro", rot_u=(0.0, zang, 0.0)))

    # --- OBJETO USADO 2: JUGUETE EN EL SUELO (caballito/carrito de madera con 4 ruedas y cuerda en el borde de la alfombra) ---
    jx, jz = 0.96, -1.62
    piezas.append(caja_u("juguete_base", jx, 0.14, jz, 0.40, 0.07, 0.21, "madera", rot_u=(0.0, -34.0, 0.0)))
    piezas.append(caja_u("juguete_cuerpo", jx - 0.04, 0.27, jz + 0.02, 0.24, 0.21, 0.15, "tela_fiesta", rot_u=(0.0, -34.0, 0.0)))
    piezas.append(caja_u("juguete_cabeza", jx + 0.10, 0.37, jz - 0.06, 0.13, 0.16, 0.11, "madera", rot_u=(0.0, -34.0, -18.0)))
    for r_i, (rx, rz) in enumerate(((-0.15, -0.11), (0.15, -0.11), (-0.15, 0.11), (0.15, 0.11))):
        a = math.radians(-34.0)
        wx = jx + rx * math.cos(a) + rz * math.sin(a)
        wz = jz - rx * math.sin(a) + rz * math.cos(a)
        piezas.append(cilindro_u(f"juguete_rueda_{r_i}", wx, 0.095, wz, 0.042, 0.072, 0.072, lados=8, material="madera_oscura", rot_b=(90.0, 0.0, 34.0)))
    piezas.append(tubo_u("juguete_cuerda", [(jx + 0.16, 0.14, jz - 0.10), (jx + 0.32, 0.075, jz - 0.22), (jx + 0.44, 0.075, jz - 0.16)], 0.015, lados=4, material="cuerda"))

    # --- OBJETO USADO 3: ROPA TENDIDA INTERIOR (cuerda baja de casa con paño, delantal y camisa colgados) ---
    pts_cuerda_int = [
        (0.95, 2.52, -5.36),
        (1.65, 2.34, -4.65),
        (2.45, 2.28, -3.72),
        (3.25, 2.36, -2.75),
        (4.02, 2.54, -1.95),
    ]
    piezas.append(tubo_u("cuerda_ropa_int", pts_cuerda_int, 0.016, lados=5, material="cuerda"))
    # Dos prendas visibles en diagonal al fondo-izquierdo (visibles desde la puerta y dentro).
    for idx, (cx, cy, cz, ancho, alto, mat_p, ang) in enumerate((
        (1.62, 2.34, -4.66, 0.56, 0.66, "tela", 44.0),
        (2.38, 2.28, -3.78, 0.62, 0.72, "tela_fiesta", 44.0),
        (3.15, 2.35, -2.86, 0.48, 0.58, "estuco_fachada", 44.0),
    )):
        rad = math.radians(ang)
        ca, sa = math.cos(rad), math.sin(rad)
        rej = []
        for j in range(4):
            v = j / 3.0
            py = cy - 0.02 - v * alto
            ond = math.sin(v * 2.5 + idx) * 0.05 * v
            fila = []
            for i in range(3):
                u_s = (i / 2.0 - 0.5) * ancho * (1.0 + 0.08 * v)
                px = cx + u_s * ca + ond * sa
                pz = cz - u_s * sa + ond * ca
                fila.append((px, py, pz))
            rej.append(fila)
        piezas.append(lamina_u(f"ropa_int_{idx}", rej, material=mat_p, grosor=0.018))
        piezas.append(caja_u(f"pinza_int_{idx}", cx, cy + 0.03, cz, 0.04, 0.09, 0.04, "madera"))

    # Banqueta baja junto a la entrada izquierda para apoyar el farol al entrar.
    piezas.append(caja_u("banqueta_entrada_tapa", 1.88, 0.44, -0.58, 0.54, 0.06, 0.42, "madera"))
    for dx, dz, tag in ((-0.20, -0.15, "1"), (0.20, -0.15, "2"), (-0.20, 0.15, "3"), (0.20, 0.15, "4")):
        piezas.append(caja_u(f"banqueta_pata_{tag}", 1.88 + dx, 0.22, -0.58 + dz, 0.06, 0.42, 0.06, "madera_oscura"))

    # Lámpara de techo colgando sobre el centro de la habitación (y = 2,66 m).
    piezas.append(tubo_u("lampara_techo_cable", [(0.05, 3.24, -2.75), (0.05, 2.76, -2.75)], 0.02, lados=5, material="hierro"))
    piezas.append(revolucion_u("lampara_pantalla", [(0.08, 0.20), (0.38, 0.02), (0.42, 0.0)], 0.05, 2.58, -2.75, lados=10, material="tela"))
    piezas.append(esfera_u("lampara_bombilla", 0.05, 2.55, -2.75, 0.12, 0.13, 0.12, seg_u=8, seg_v=5, material="luz_fiesta", ruido=0.03, semilla=12))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=2.2, semilla=52, proteger_suelo=True)
    return exportar_m5(piezas, "casa_postal_interior.fbx", max_tris=2400, angulo_arista=48.0, apoyar_suelo=True)


def construir_hoja_puerta():
    """Hoja de puerta de madera con pivote exacto en la bisagra (x=0, y=0, z=0), creciendo hacia +X."""
    limpiar_escena()
    piezas = []

    ancho = 1.14
    alto = 2.62
    cx = ancho * 0.5
    # Bastidor principal y paneles hundidos/sobresalientes de puerta usada.
    piezas.append(caja_u("puerta_cuerpo", cx, alto * 0.5, 0.0, ancho, alto, 0.085, "madera_oscura", subdiv=(2, 2, 1)))
    piezas.append(caja_u("puerta_panel_sup", cx, 1.86, 0.0, 0.78, 0.92, 0.105, "madera"))
    piezas.append(caja_u("puerta_panel_inf", cx, 0.74, 0.0, 0.78, 0.86, 0.105, "madera"))
    piezas.append(caja_u("puerta_travesano", cx, 1.28, 0.0, ancho - 0.06, 0.14, 0.108, "madera_oscura"))

    # Dos bisagras largas de hierro forjado en el canto pivote (x = 0..0.42).
    for hy, tag in ((0.46, "inf"), (2.14, "sup")):
        piezas.append(caja_u(f"bisagra_{tag}", 0.22, hy, 0.0, 0.44, 0.09, 0.115, "hierro"))
        piezas.append(cilindro_u(f"eje_bisagra_{tag}", 0.02, hy - 0.08, 0.0, 0.16, 0.032, 0.032, lados=6, material="hierro"))

    # Gran argolla/tirador de hierro en ambas caras (x = 0.92, y = 1.18) para agarre visible.
    for sz, tag in ((-0.07, "int"), (0.07, "ext")):
        piezas.append(caja_u(f"placa_argolla_{tag}", 0.92, 1.24, sz * 0.75, 0.12, 0.20, 0.03, "hierro"))
        pts_aro = [
            (0.92 + math.cos(2.0 * math.pi * k / 10.0) * 0.085, 1.14 + math.sin(2.0 * math.pi * k / 10.0) * 0.085, sz)
            for k in range(10)
        ]
        piezas.append(tubo_u(f"argolla_{tag}", pts_aro, 0.018, lados=5, material="hierro", cerrar=True))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=2.0, semilla=505, proteger_suelo=True)
    return exportar_m5(piezas, "hoja_puerta_casa.fbx", max_tris=900, angulo_arista=48.0, apoyar_suelo=True)


def construir_mesa_casa():
    """Mesa de comedor movible (centro en 0,0,0) con tabla de cortes, muescas y taza con marca de uso."""
    limpiar_escena()
    piezas = []

    # Tablero principal (1,74 x 1,02 m, cara superior en y = 0,78 m).
    piezas.append(caja_u("mesa_tapa", 0.0, 0.74, 0.0, 1.74, 0.08, 1.02, "madera", subdiv=(3, 1, 2)))
    for dx, dz, tag in ((-0.74, -0.40, "1"), (0.74, -0.40, "2"), (-0.74, 0.40, "3"), (0.74, 0.40, "4")):
        piezas.append(liston_u(f"mesa_pata_{tag}", (dx * 1.04, 0.0, dz * 1.04), (dx, 0.71, dz), 0.078, 0.078, "madera_oscura"))
    piezas.append(liston_u("mesa_trav_l", (-0.72, 0.22, 0.0), (0.72, 0.22, 0.0), 0.06, 0.06, "madera_oscura"))
    piezas.append(liston_u("mesa_trav_a", (-0.72, 0.22, -0.38), (-0.72, 0.22, 0.38), 0.055, 0.055, "madera_oscura"))
    piezas.append(liston_u("mesa_trav_b", (0.72, 0.22, -0.38), (0.72, 0.22, 0.38), 0.055, 0.055, "madera_oscura"))

    # --- OBJETO USADO 4: MESA CON CORTES (tabla de cortar marcada + surcos/muescas de cuchillo sobre el tablero) ---
    piezas.append(caja_u("tabla_cortes", 0.46, 0.795, -0.14, 0.42, 0.032, 0.28, "estuco_fachada", rot_u=(0.0, 8.0, 0.0)))
    # Muescas oscuras de cuchillo tanto en la tabla como en la madera de la mesa.
    cortes = [
        ((0.32, 0.814, -0.22), (0.56, 0.814, -0.06)),
        ((0.36, 0.814, -0.18), (0.58, 0.814, -0.16)),
        ((0.40, 0.814, -0.08), (0.60, 0.814, -0.20)),
        ((-0.44, 0.784, 0.08), (-0.18, 0.784, 0.22)),
        ((-0.38, 0.784, 0.18), (-0.14, 0.784, 0.12)),
        ((0.02, 0.784, -0.32), (0.24, 0.784, -0.24)),
    ]
    for ci, (pa, pb) in enumerate(cortes):
        piezas.append(liston_u(f"corte_mesa_{ci}", pa, pb, 0.016, 0.012, "hierro"))
    # Cuchillo de cocina pequeño apoyado junto a la tabla.
    piezas.append(caja_u("cuchillo_mango", 0.62, 0.80, -0.26, 0.12, 0.025, 0.032, "madera_oscura", rot_u=(0.0, -24.0, 0.0)))
    piezas.append(caja_u("cuchillo_hoja", 0.48, 0.798, -0.20, 0.18, 0.010, 0.038, "piedra_clara", rot_u=(0.0, -24.0, 0.0)))

    # --- OBJETO USADO 5: TAZA CON MARCA (taza grande de cerámica con asa, cerco oscuro de café y huella en el borde) ---
    tx, tz = 0.06, 0.22
    piezas.append(cilindro_u("cerco_taza_mesa", tx + 0.14, 0.782, tz - 0.06, 0.008, 0.075, 0.075, lados=10, material="madera_oscura"))
    piezas.append(cilindro_u("taza_cuerpo", tx, 0.782, tz, 0.135, 0.062, 0.072, lados=10, material="ceramica"))
    piezas.append(cilindro_u("taza_cafe_interior", tx, 0.89, tz, 0.018, 0.056, 0.056, lados=8, material="hierro"))
    # Marca/mancha oscura escurrida en el costado exterior de la taza (visible de cerca y en grises).
    piezas.append(caja_u("taza_marca_borde", tx - 0.02, 0.885, tz + 0.068, 0.048, 0.055, 0.024, "hierro", rot_u=(0.0, 12.0, 0.0)))
    piezas.append(caja_u("taza_marca_gota", tx - 0.01, 0.832, tz + 0.066, 0.024, 0.055, 0.022, "madera_oscura"))
    # Asa de la taza.
    piezas.append(tubo_u("taza_asa", [(tx + 0.064, 0.885, tz), (tx + 0.115, 0.870, tz), (tx + 0.115, 0.812, tz), (tx + 0.062, 0.805, tz)], 0.013, lados=5, material="ceramica"))

    # Resto de la mesa cotidiana: lámpara de mesa, jarra de cerámica y dos platos ya servidos (el tercero llega en Uso 1).
    piezas.append(revolucion_u("lampara_pie", [(0.10, 0.0), (0.08, 0.05), (0.04, 0.13), (0.075, 0.18)], -0.18, 0.782, -0.02, lados=8, material="ceramica"))
    piezas.append(esfera_u("lampara_luz", -0.18, 1.08, -0.02, 0.13, 0.16, 0.13, seg_u=8, seg_v=5, material="luz_fiesta", ruido=0.04, semilla=9))
    piezas.append(revolucion_u("jarra", [(0.08, 0.0), (0.125, 0.11), (0.06, 0.25), (0.092, 0.31)], 0.22, 0.782, -0.22, lados=8, material="ceramica"))
    piezas.append(revolucion_u("plato_1", [(0.09, 0.0), (0.165, 0.055), (0.155, 0.07)], 0.56, 0.782, 0.18, lados=10, material="ceramica"))
    piezas.append(revolucion_u("plato_2", [(0.09, 0.0), (0.165, 0.055), (0.155, 0.07)], -0.42, 0.782, -0.26, lados=10, material="ceramica"))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=2.2, semilla=506, proteger_suelo=True)
    return exportar_m5(piezas, "mesa_casa.fbx", max_tris=1400, angulo_arista=48.0, apoyar_suelo=True)


def construir_silla_remendada():
    """OBJETO USADO 6: Silla remendada (pata entablillada con ataduras de cuerda, listón desigual y paño colgado)."""
    limpiar_escena()
    piezas = []

    piezas.append(caja_u("silla_rem_asiento", 0.0, 0.46, 0.0, 0.50, 0.06, 0.48, "madera"))
    for p_i, (lx, lz) in enumerate(((-0.21, -0.20), (0.21, -0.20), (-0.21, 0.20), (0.21, 0.20))):
        piezas.append(liston_u(f"silla_rem_p_{p_i}", (lx, 0.0, lz), (lx, 0.45, lz), 0.052, 0.052, "madera_oscura"))

    # Remiendo visible en la pata delantera derecha (+0.21, +0.20): tablilla clara y tres ataduras gruesas de cuerda.
    piezas.append(liston_u("remiendo_tablilla", (0.255, 0.06, 0.215), (0.245, 0.40, 0.215), 0.042, 0.056, "estuco_fachada"))
    for cy in (0.12, 0.23, 0.34):
        pts_lazo = [
            (0.225 + math.cos(2.0 * math.pi * k / 8.0) * 0.062, cy, 0.205 + math.sin(2.0 * math.pi * k / 8.0) * 0.054)
            for k in range(8)
        ]
        piezas.append(tubo_u(f"remiendo_cuerda_{cy:.2f}", pts_lazo, 0.015, lados=4, material="cuerda", cerrar=True))

    # Respaldo con listón superior cambiado (más claro y ligeramente torcido).
    piezas.append(liston_u("silla_rem_ri", (-0.21, 0.45, -0.20), (-0.21, 1.00, -0.26), 0.052, 0.052, "madera_oscura"))
    piezas.append(liston_u("silla_rem_rd", (0.21, 0.45, -0.20), (0.21, 1.00, -0.26), 0.052, 0.052, "madera_oscura"))
    piezas.append(liston_u("silla_rem_r1", (-0.21, 0.72, -0.23), (0.21, 0.72, -0.23), 0.042, 0.095, "madera"))
    piezas.append(liston_u("silla_rem_r2_cambiado", (-0.22, 0.92, -0.25), (0.22, 0.96, -0.25), 0.046, 0.11, "estuco_fachada"))

    # Paño / chal doméstico echado sobre el costado izquierdo del respaldo (como en inmersion.png).
    rej_pano = [
        [(-0.24, 0.56, -0.14), (-0.11, 0.54, -0.14), (0.02, 0.58, -0.15)],
        [(-0.25, 0.99, -0.22), (-0.11, 1.01, -0.22), (0.03, 0.99, -0.22)],
        [(-0.26, 0.97, -0.31), (-0.11, 0.98, -0.31), (0.03, 0.96, -0.30)],
        [(-0.28, 0.46, -0.36), (-0.12, 0.42, -0.37), (0.02, 0.48, -0.35)],
    ]
    piezas.append(lamina_u("pano_silla_remendada", rej_pano, material="tela_fiesta", grosor=0.022))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=2.2, semilla=507, proteger_suelo=True)
    return exportar_m5(piezas, "silla_remendada.fbx", max_tris=900, angulo_arista=48.0, apoyar_suelo=True)


def construir_silla_casa():
    """Silla doméstica movible (pivote en 0,0,0; respaldo en -Z hasta y = 0,99 m para agarre real)."""
    limpiar_escena()
    piezas = []

    piezas.append(caja_u("silla_asiento", 0.0, 0.46, 0.0, 0.49, 0.06, 0.47, "madera"))
    for p_i, (lx, lz) in enumerate(((-0.20, -0.19), (0.20, -0.19), (-0.20, 0.19), (0.20, 0.19))):
        piezas.append(liston_u(f"silla_p_{p_i}", (lx, 0.0, lz), (lx, 0.45, lz), 0.050, 0.050, "madera_oscura"))
    piezas.append(liston_u("silla_trav_i", (-0.20, 0.18, -0.19), (-0.20, 0.18, 0.19), 0.036, 0.036, "madera_oscura"))
    piezas.append(liston_u("silla_trav_d", (0.20, 0.18, -0.19), (0.20, 0.18, 0.19), 0.036, 0.036, "madera_oscura"))
    piezas.append(liston_u("silla_ri", (-0.20, 0.45, -0.19), (-0.20, 0.99, -0.25), 0.050, 0.050, "madera_oscura"))
    piezas.append(liston_u("silla_rd", (0.20, 0.45, -0.19), (0.20, 0.99, -0.25), 0.050, 0.050, "madera_oscura"))
    piezas.append(liston_u("silla_r1", (-0.20, 0.72, -0.22), (0.20, 0.72, -0.22), 0.042, 0.092, "madera"))
    piezas.append(liston_u("silla_r2", (-0.20, 0.94, -0.24), (0.20, 0.94, -0.24), 0.045, 0.105, "madera"))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=2.2, semilla=508, proteger_suelo=True)
    return exportar_m5(piezas, "silla_casa.fbx", max_tris=800, angulo_arista=48.0, apoyar_suelo=True)


def construir_plato_extra():
    """Plato hondo de loza clara con cuchara (el plato más que se sirve para quien se espera)."""
    limpiar_escena()
    piezas = []

    piezas.append(revolucion_u("plato_extra_base", [(0.095, 0.0), (0.185, 0.058), (0.175, 0.075), (0.11, 0.035)], 0.0, 0.0, 0.0, lados=12, material="ceramica"))
    piezas.append(cilindro_u("plato_extra_caldo", 0.0, 0.036, 0.0, 0.016, 0.125, 0.125, lados=10, material="ladrillo_fresco"))
    piezas.append(liston_u("plato_extra_cuchara", (0.04, 0.055, 0.02), (0.24, 0.095, 0.06), 0.022, 0.012, "madera_oscura"))
    piezas.append(esfera_u("plato_extra_cuchara_pala", 0.02, 0.050, 0.01, 0.042, 0.014, 0.030, seg_u=6, seg_v=4, material="madera_oscura", ruido=0.02, semilla=509))

    mano_de_dibujo(piezas, amplitud=0.003, frecuencia=2.5, semilla=509, proteger_suelo=True)
    return exportar_m5(piezas, "plato_extra.fbx", max_tris=500, angulo_arista=48.0, apoyar_suelo=True)


if __name__ == "__main__":
    construir_casa_exterior()
    construir_casa_interior()
    construir_hoja_puerta()
    construir_mesa_casa()
    construir_silla_remendada()
    construir_silla_casa()
    construir_plato_extra()
