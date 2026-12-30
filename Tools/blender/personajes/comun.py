"""Utilidades compartidas para modelar, aparejar y exportar los personajes de Port-Semblant."""

import hashlib
import math
import os
import bpy
import bmesh
from mathutils import Vector, Euler

# Identificador canónico por nombre de malla para derivar rasgos faciales deterministas (SHA-256)
# sin tocar ningún idPersona ni depender de hash() aleatorio de Python.
ID_PERSONA_POR_MALLA = {
    # Mercado (6)
    "QuienSeca_Malla": "quien-seca",
    "QuienTraeVivo_Malla": "quien-lo-trae-vivo",
    "QuienFrie_Malla": "quien-frie",
    "QuienVendeHielo_Malla": "quien-vende-hielo",
    "TranseunteParaguas_Malla": "transeunte-paraguas",
    "TranseunteMochila_Malla": "transeunte-mochila",
    # Mundo 2: Almacenes (9)
    "QuienCultiva_Malla": "quien-cultiva",
    "QuienCarga_Malla": "quien-carga",
    "QuienRepinta_Malla": "quien-repinta",
    "QuienEstibaCajas_Malla": "quien-estiba-cajas",
    "QuienCuidaFrigorifico_Malla": "quien-cuida-frigorifico",
    "HabitanteInventario_Malla": "habitante-inventario",
    "AmbCanal_Malla": "amb-canal",
    "AmbMuelleEste_Malla": "amb-muelle-este",
    "AmbMesaOrigen_Malla": "amb-mesa-origen",
    # Mundo 3: El Pasaje (9)
    "LaVendedora_Malla": "la-vendedora",
    "TallerTelon_Malla": "taller-telon",
    "QuienFotografia_Malla": "quien-fotografia",
    "QuienLimpiaCristal_Malla": "quien-limpia-cristal",
    "QuienLavaTazas_Malla": "quien-lava-tazas",
    "QuienPusoNombre_Malla": "quien-puso-nombre",
    "QuienCoseToldo_Malla": "quien-cose-toldo",
    "QuienEncuadraPasaje_Malla": "quien-encuadra-pasaje",
    "QuienMiraPasaje_Malla": "quien-mira-pasaje",
    # Mundo 4: Ciudad Alta (17)
    "QuienCuidaBiblioteca_Malla": "quien-cuida-biblioteca",
    "QuienCantaPlaza_Malla": "quien-canta-plaza",
    "RespaldoPortSemblant_Malla": "respaldo-port-semblant",
    "RespaldoLaOtraOrilla_Malla": "respaldo-la-otra-orilla",
    "QuienMantieneGrua_Malla": "quien-mantiene-grua",
    "TrabajadorGruaA_Malla": "trabajador-grua-a",
    "TrabajadorGruaB_Malla": "trabajador-grua-b",
    "QuienUsaBanco_Malla": "quien-usa-banco",
    "RespaldoPlacaBanco_Malla": "respaldo-placa-banco",
    "RespaldoNombreBanco_Malla": "respaldo-nombre-banco",
    "QuienAnotaCaja_Malla": "quien-anota-caja",
    "RespaldoSelloAduana_Malla": "respaldo-sello-aduana",
    "RespaldoSelloCarga_Malla": "respaldo-sello-carga",
    "AmbienteMandaA_Malla": "ambiente-manda-a",
    "AmbienteMandaB_Malla": "ambiente-manda-b",
    "AmbienteLectorBib_Malla": "ambiente-lector-bib",
    "AmbienteVecinoQuiosco_Malla": "ambiente-vecino-quiosco",
    # Mundo 5: Barrio Viejo (10)
    "QuienesHabitan_Malla": "quienes-habitan",
    "FiestaCalle_Malla": "fiesta-calle",
    "HabitanteVecino_Malla": "habitante-vecino",
    "FiestaVecino_Malla": "fiesta-vecino",
    "ComparsaImprovisa_Malla": "comparsa-improvisa",
    "ComparsaVecinoB_Malla": "comparsa-vecino-b",
    "ComparsaVecinoC_Malla": "comparsa-vecino-c",
    "VecinaFachada_Malla": "vecina-fachada",
    "VendedoraBarrio_Malla": "vendedora-barrio",
    "VecinaYaViviaAqui_Malla": "vecina-ya-vivia-aqui",
}

# Solo hombres ya definidos como mayores (perfil="mayor" y ficha masculina mayor) llevan bigote, perilla o barba corta.
MAYORES_CON_VELLO_FACIAL = frozenset({
    "taller-telon",
    "ambiente-vecino-quiosco",
    "respaldo-port-semblant",
    "respaldo-sello-aduana",
    "trabajador-grua-a",
    "habitante-vecino",
})

# Mayores sin gafas en la frente ni gorra/sombrero bajo que admiten un trazo sutil en la frente.
MAYORES_CON_FRENTE_DESPEJADA = frozenset({
    "taller-telon",
    "quien-cose-toldo",
    "quien-usa-banco",
    "respaldo-la-otra-orilla",
    "habitante-vecino",
    "vecina-ya-vivia-aqui",
})


def resolver_id_persona(nombre_malla, id_persona=None):
    """Resuelve el idPersona canónico de una malla para derivación determinista de rasgos."""
    if id_persona:
        return str(id_persona).strip()
    if nombre_malla in ID_PERSONA_POR_MALLA:
        return ID_PERSONA_POR_MALLA[nombre_malla]
    base = nombre_malla[:-6] if nombre_malla.endswith("_Malla") else nombre_malla
    return base.lower()


def _rasgos_deterministas(id_persona):
    """
    Deriva variaciones sutiles, estables y reproducibles de rasgos faciales mediante SHA-256
    del idPersona canónico (cero aleatoriedad, idéntico entre ejecuciones y sistemas).
    """
    clave = str(id_persona or "persona").strip().lower()
    digest = hashlib.sha256(clave.encode("utf-8")).digest()

    def u(idx):
        return (digest[idx] / 127.5) - 1.0  # [-1.0, +1.0]

    return {
        "incl_ceja": u(0) * 0.022,          # inclinación de cejas
        "largo_ceja": 1.0 + u(1) * 0.14,    # largo de cejas
        "sep_ojo": 0.300 + u(2) * 0.032,    # separación horizontal del centro de ojos
        "ap_ojo": 1.0 + u(3) * 0.22,        # apertura vertical de ojos
        "largo_nariz": u(4) * 0.036,        # variación del largo de la nariz (+ = más larga)
        "ancho_boca": 1.0 + u(5) * 0.19,    # ancho de boca
        "curva_boca": u(6) * 0.015,         # sutil curva serena de boca
        "alt_ceja": u(7) * 0.016,           # altura de cejas
        "arco_ceja": 1.0 + u(8) * 0.32,     # arqueo de cejas
        "ancho_ojo": 1.0 + u(9) * 0.13,     # ancho horizontal del párpado
        "incl_ojo": u(10) * 0.009,          # leve inclinación de la comisura externa
        "grosor_ceja": 1.0 + u(11) * 0.14,  # grosor de trazo de ceja
        "estilo_vello": ("bigote", "perilla", "barba")[digest[12] % 3],
        "punta_nariz": 0.064 + u(13) * 0.018,
        "pos_boca": u(14) * 0.016,
        "asimetria_ceja": u(15) * 0.008,
        "arruga_ojos": (digest[16] % 4) != 0,  # 75 % de mayores llevan leves patas de gallo
    }


# Nombres unificados de huesos: garantizan pose cooptada idéntica y gestos claros desde Unity.
HUESOS_BASE = [
    "Cadera",
    "Columna",
    "Pecho",
    "Cuello",
    "Cabeza",
    "Hombro.I", "Brazo.I", "Antebrazo.I", "Mano.I",
    "Hombro.D", "Brazo.D", "Antebrazo.D", "Mano.D",
    "Muslo.I", "Pierna.I", "Pie.I",
    "Muslo.D", "Pierna.D", "Pie.D",
]

# Ángulo canónico de pose A para los brazos en reposo (34 grados desde la vertical hacia fuera).
ANGULO_BRAZO_REPOSO = math.radians(34.0)

# Ranuras de material con orden fijo para mapear PortSemblant/Grisalla en Unity (_Valor y _Pigmento por parte).
RANURAS_MATERIAL = [
    ("Mat_PrendaPrincipal", (0.45, 0.45, 0.45, 1.0)),
    ("Mat_PrendaSecundaria", (0.62, 0.62, 0.62, 1.0)),
    ("Mat_Cuerpo", (0.76, 0.76, 0.76, 1.0)),
    ("Mat_Oscuro", (0.18, 0.18, 0.18, 1.0)),
    ("Mat_Tinta", (0.04, 0.04, 0.04, 1.0)),
    ("Mat_Objeto", (0.34, 0.34, 0.34, 1.0)),
]

MAT_PRENDA = 0
MAT_SECUNDARIA = 1
MAT_CUERPO = 2
MAT_OSCURO = 3
MAT_TINTA = 4
MAT_OBJETO = 5


def limpiar_escena():
    """Deja la escena vacía para construir un personaje desde cero."""
    bpy.ops.wm.read_factory_settings(use_empty=True)


def asegurar_materiales(obj):
    """Adjunta las seis ranuras de material estándar en orden fijo."""
    obj.data.materials.clear()
    for nombre, color in RANURAS_MATERIAL:
        mat = bpy.data.materials.get(nombre)
        if mat is None:
            mat = bpy.data.materials.new(nombre)
            mat.use_nodes = False
            mat.diffuse_color = color
        obj.data.materials.append(mat)


def ruido_organico(x, y, z, semilla=0):
    """Pequeña irregularidad determinista para evitar superficies mecánicas."""
    s = semilla * 1.731
    a = math.sin(x * 7.3 + y * 5.1 + z * 6.7 + s)
    b = math.cos(x * 13.1 - y * 9.7 + z * 4.3 - s * 1.9)
    return a * 0.6 + b * 0.4


def _suave(a, b, x):
    d = b - a
    if abs(d) < 1e-6:
        return 0.0
    t = max(0.0, min(1.0, (x - a) / d))
    return t * t * (3.0 - 2.0 * t)


def _mezclar_pesos(p0, p1, t):
    acum = {}
    for h, w in p0:
        acum[h] = acum.get(h, 0.0) + w * (1.0 - t)
    for h, w in p1:
        acum[h] = acum.get(h, 0.0) + w * t
    return [(h, w) for h, w in acum.items() if w > 1e-4]


def _catmull(v0, v1, v2, v3, t):
    t2 = t * t
    t3 = t2 * t
    return 0.5 * (
        (2.0 * v1)
        + (-v0 + v2) * t
        + (2.0 * v0 - 5.0 * v1 + 4.0 * v2 - v3) * t2
        + (-v0 + 3.0 * v1 - 3.0 * v2 + v3) * t3
    )


def _onda_pliegue(ang, n_base, fase, asimetria=0.42):
    """Pliegue textil pictórico con crestas amplias y valles hondos legibles en grisalla y tinta."""
    p1 = math.sin(ang * n_base + fase)
    p2 = math.cos(ang * max(2, n_base - 2) - fase * 0.72 + 0.65) * asimetria
    p3 = math.sin(ang * (n_base + 3) + fase * 1.35) * 0.20
    raw = p1 * 0.58 + p2 * 0.28 + p3 * 0.14
    # Valles más marcados (pliegue escultórico que atrapa luz y tinta) y crestas suaves.
    if raw < 0.0:
        return -((-raw) ** 0.68)
    return raw ** 1.08


def marco_curva(tangente, referencia=Vector((0.0, -1.0, 0.0))):
    """Calcula un par ortonormal estable alrededor de una tangente."""
    t = tangente.normalized()
    if abs(t.dot(referencia)) > 0.94:
        referencia = Vector((1.0, 0.0, 0.0))
    ejex = referencia.cross(t).normalized()
    ejey = t.cross(ejex).normalized()
    return ejex, ejey


def puntos_esqueleto(m):
    """
    Calcula las posiciones canónicas en pose A para cualquier proporción de personaje.
    En Blender: frente = -Y, arriba = +Z, izquierda del personaje = +X, derecha = -X.
    """
    sa = math.sin(ANGULO_BRAZO_REPOSO)
    ca = math.cos(ANGULO_BRAZO_REPOSO)
    dir_i = Vector((sa, 0.0, -ca))
    dir_d = Vector((-sa, 0.0, -ca))

    z_cad = m["z_cadera"]
    z_col = m["z_columna"]
    z_pec = m["z_pecho"]
    z_cue = m["z_cuello"]
    z_cab = m["z_cabeza"]
    z_cor = m["z_coronilla"]
    z_rod = m["z_rodilla"]
    z_tob = m["z_tobillo"]
    ax_cad = m["ancho_cadera"]
    ax_hom = m["ancho_hombro"]
    z_hom = m.get("z_hombro", z_pec + (z_cue - z_pec) * 0.68)
    l_br = m["largo_brazo"]
    l_ant = m["largo_antebrazo"]
    l_man = m["largo_mano"]

    hom_i = Vector((ax_hom, 0.0, z_hom))
    cod_i = hom_i + dir_i * l_br
    mun_i = cod_i + dir_i * l_ant
    ded_i = mun_i + dir_i * l_man

    hom_d = Vector((-ax_hom, 0.0, z_hom))
    cod_d = hom_d + dir_d * l_br
    mun_d = cod_d + dir_d * l_ant
    ded_d = mun_d + dir_d * l_man

    return {
        "cadera": Vector((0.0, 0.0, z_cad)),
        "columna": Vector((0.0, 0.0, z_col)),
        "pecho": Vector((0.0, 0.0, z_pec)),
        "cuello": Vector((0.0, 0.0, z_cue)),
        "cabeza": Vector((0.0, 0.0, z_cab)),
        "coronilla": Vector((0.0, 0.0, z_cor)),
        "clav_i": Vector((ax_hom * 0.35, 0.0, z_hom)),
        "clav_d": Vector((-ax_hom * 0.35, 0.0, z_hom)),
        "hombro_i": hom_i, "codo_i": cod_i, "muneca_i": mun_i, "dedos_i": ded_i, "dir_i": dir_i,
        "hombro_d": hom_d, "codo_d": cod_d, "muneca_d": mun_d, "dedos_d": ded_d, "dir_d": dir_d,
        "muslo_i": Vector((ax_cad, 0.0, z_cad - 0.03)),
        "rodilla_i": Vector((ax_cad, 0.0, z_rod)),
        "tobillo_i": Vector((ax_cad, 0.0, z_tob)),
        "punta_i": Vector((ax_cad, -0.17, 0.04)),
        "muslo_d": Vector((-ax_cad, 0.0, z_cad - 0.03)),
        "rodilla_d": Vector((-ax_cad, 0.0, z_rod)),
        "tobillo_d": Vector((-ax_cad, 0.0, z_tob)),
        "punta_d": Vector((-ax_cad, -0.17, 0.04)),
    }


def crear_armadura_canonica(nombre, m, extra_huesos=None):
    """
    Crea la armadura unificada en pose A canónica. Todos los huesos comparten orientaciones
    estándar para que PoseCooptada produzca la misma pose rígida en los vendedores.
    """
    j = puntos_esqueleto(m)
    definicion = [
        ("Cadera", None, j["cadera"], j["columna"]),
        ("Columna", "Cadera", j["columna"], j["pecho"]),
        ("Pecho", "Columna", j["pecho"], j["cuello"]),
        ("Cuello", "Pecho", j["cuello"], j["cabeza"]),
        ("Cabeza", "Cuello", j["cabeza"], j["coronilla"]),

        ("Hombro.I", "Pecho", j["clav_i"], j["hombro_i"]),
        ("Brazo.I", "Hombro.I", j["hombro_i"], j["codo_i"]),
        ("Antebrazo.I", "Brazo.I", j["codo_i"], j["muneca_i"]),
        ("Mano.I", "Antebrazo.I", j["muneca_i"], j["dedos_i"]),

        ("Hombro.D", "Pecho", j["clav_d"], j["hombro_d"]),
        ("Brazo.D", "Hombro.D", j["hombro_d"], j["codo_d"]),
        ("Antebrazo.D", "Brazo.D", j["codo_d"], j["muneca_d"]),
        ("Mano.D", "Antebrazo.D", j["muneca_d"], j["dedos_d"]),

        ("Muslo.I", "Cadera", j["muslo_i"], j["rodilla_i"]),
        ("Pierna.I", "Muslo.I", j["rodilla_i"], j["tobillo_i"]),
        ("Pie.I", "Pierna.I", j["tobillo_i"], j["punta_i"]),

        ("Muslo.D", "Cadera", j["muslo_d"], j["rodilla_d"]),
        ("Pierna.D", "Muslo.D", j["rodilla_d"], j["tobillo_d"]),
        ("Pie.D", "Pierna.D", j["tobillo_d"], j["punta_d"]),
    ]
    if m.get("con_objeto_d", False):
        definicion.append(("Objeto.D", "Mano.D", j["dedos_d"], j["dedos_d"] + Vector((0.0, 0.0, -0.18))))
    if m.get("con_objeto_i", False):
        definicion.append(("Objeto.I", "Mano.I", j["dedos_i"], j["dedos_i"] + Vector((0.0, 0.0, -0.18))))
    if m.get("con_pelo", False):
        definicion.append(("Pelo", "Cabeza", j["cabeza"] + Vector((0.0, 0.09, 0.05)), j["pecho"] + Vector((0.0, 0.14, -0.05))))
    if m.get("con_faldilla", False):
        definicion.append(("Faldilla", "Cadera", j["cadera"] + Vector((0.0, 0.02, -0.06)), Vector((0.0, 0.04, j["cadera"].z * 0.42))))
    if extra_huesos:
        definicion.extend(extra_huesos)

    arm_data = bpy.data.armatures.new(nombre + "_Arm")
    arm_obj = bpy.data.objects.new(nombre, arm_data)
    bpy.context.scene.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")

    edit_bones = arm_data.edit_bones
    creados = {}
    for b_nombre, padre, cabeza, cola in definicion:
        eb = edit_bones.new(b_nombre)
        eb.head = Vector(cabeza)
        eb.tail = Vector(cola)
        if (eb.tail - eb.head).length < 0.02:
            eb.tail = eb.head + Vector((0.0, 0.0, 0.06))
        eb.roll = 0.0
        if padre and padre in creados:
            eb.parent = creados[padre]
            eb.use_connect = False
        creados[b_nombre] = eb

    bpy.ops.object.mode_set(mode="OBJECT")
    return arm_obj, j


class ConstructorMalla:
    """Acumula piezas escultóricas con ranuras de material y grupos de peso de huesos."""

    def __init__(self, nombre):
        self.nombre = nombre
        self.bm = bmesh.new()
        self.capa_deform = self.bm.verts.layers.deform.new()
        self.indice_grupo = {}
        self.nombres_grupos = []
        self._pelvis_creada = False
        self._z_cadera_ref = None
        self._z_rodilla_ref = None
        self._ax_cadera_ref = None
        self._r_muslo_ref = None
        self._r_rodilla_ref = None

    def grupo(self, nombre_hueso):
        if nombre_hueso not in self.indice_grupo:
            self.indice_grupo[nombre_hueso] = len(self.nombres_grupos)
            self.nombres_grupos.append(nombre_hueso)
        return self.indice_grupo[nombre_hueso]

    def _asignar_pesos(self, vert, pesos):
        dvert = vert[self.capa_deform]
        # Conserva máximo los 4 huesos más fuertes (compatible con Unity SkinQuality.Bone4).
        ordenados = sorted([(h, w) for h, w in pesos if w > 1e-4], key=lambda x: -x[1])[:4]
        total = sum(w for _, w in ordenados)
        if total <= 1e-6:
            return
        for hueso, w in ordenados:
            dvert[self.grupo(hueso)] = w / total

    def _es_prenda_cuerpo(self, anillos, segmentos, mat_idx, cerrar_abajo):
        if cerrar_abajo or segmentos < 10 or len(anillos) < 3:
            return False
        if mat_idx not in (MAT_PRENDA, MAT_SECUNDARIA):
            return False
        zs = [Vector(r["centro"]).z for r in anillos]
        if (max(zs) - min(zs)) < 0.24:
            return False
        for r in anillos:
            for h, _ in r.get("pesos", [("Cadera", 1.0)]):
                if h.startswith("Objeto.") or h in ("Cabeza", "Pelo"):
                    return False
        return True

    def _subdividir_anillos_prenda(self, anillos):
        """Inserta anillos Catmull-Rom intermedios para una caída textil fluida y sin triángulos largos."""
        n = len(anillos)
        if n < 3:
            return list(anillos)
        centros = [Vector(r["centro"]) for r in anillos]
        rxs = [float(r["rx"]) for r in anillos]
        rys = [float(r.get("ry", r["rx"])) for r in anillos]
        rots = [Vector(r.get("rot", (0.0, 0.0, 0.0))) for r in anillos]
        pesos_l = [r.get("pesos", [("Cadera", 1.0)]) for r in anillos]

        salida = []
        for i in range(n - 1):
            c_prev = centros[max(0, i - 1)]
            c0 = centros[i]
            c1 = centros[i + 1]
            c_next = centros[min(n - 1, i + 2)]
            dist = (c1 - c0).length
            pasos = 2 if dist > 0.145 else 1

            r_prev_x, r0_x, r1_x, r_next_x = rxs[max(0, i - 1)], rxs[i], rxs[i + 1], rxs[min(n - 1, i + 2)]
            r_prev_y, r0_y, r1_y, r_next_y = rys[max(0, i - 1)], rys[i], rys[i + 1], rys[min(n - 1, i + 2)]

            salida.append(dict(anillos[i]))
            if pasos == 2:
                t = 0.5
                c_mid = _catmull(c_prev, c0, c1, c_next, t)
                rx_mid = max(0.02, _catmull(r_prev_x, r0_x, r1_x, r_next_x, t))
                ry_mid = max(0.02, _catmull(r_prev_y, r0_y, r1_y, r_next_y, t))
                rot_mid = rots[i].lerp(rots[i + 1], t)
                mid_ring = {
                    "centro": c_mid,
                    "rx": rx_mid,
                    "ry": ry_mid,
                    "rot": (rot_mid.x, rot_mid.y, rot_mid.z),
                    "pesos": _mezclar_pesos(pesos_l[i], pesos_l[i + 1], t),
                }
                if anillos[i].get("forma") is not None and anillos[i + 1].get("forma") is not None:
                    mid_ring["forma"] = anillos[i]["forma"]
                if anillos[i].get("pliegues") is not None:
                    mid_ring["pliegues"] = anillos[i]["pliegues"]
                salida.append(mid_ring)
        salida.append(dict(anillos[-1]))
        return salida

    def _pesos_con_muslos(self, p, pesos_base, es_faldilla_larga):
        """
        En abrigos, faldas y túnicas que bajan por debajo de la cadera, los paneles delanteros y
        laterales siguen firmemente a Muslo.I/D (y Pierna.I/D en el bajo) para acompañar cualquier
        zancada sin que los muslos ni las rodillas atraviesen jamás el faldón.
        """
        if not es_faldilla_larga or self._z_cadera_ref is None:
            return pesos_base
        z_cad = self._z_cadera_ref
        if p.z >= z_cad + 0.01:
            return pesos_base
        bajo = _suave(z_cad + 0.01, z_cad - 0.16, p.z)
        if bajo <= 0.01:
            return pesos_base

        # Transición estrecha en la línea media (-3..+3 cm) para que cada muslo arrastre su panel entero.
        t_lado = _suave(-0.032, 0.032, p.x)  # 0 = D, 1 = I
        w_izq = t_lado
        w_der = 1.0 - t_lado
        # Peso alto en frente y costados (hasta 0.96) para que el abrigo acompañe zancadas amplias sin cortes.
        frente_w = 0.84 + 0.16 * _suave(0.10, -0.04, p.y)
        peso_piernas = min(0.96, 0.96 * bajo * frente_w)
        if peso_piernas <= 0.02:
            return pesos_base

        resto = 1.0 - peso_piernas
        acum = {}
        for h, w in pesos_base:
            acum[h] = acum.get(h, 0.0) + w * resto

        t_rod = 0.0
        if self._z_rodilla_ref is not None and p.z < self._z_rodilla_ref + 0.12:
            t_rod = _suave(self._z_rodilla_ref + 0.12, self._z_rodilla_ref - 0.12, p.z)

        for suf, wl in ((".I", w_izq), (".D", w_der)):
            wp = peso_piernas * wl
            if wp <= 0.01:
                continue
            if t_rod > 0.02:
                acum["Muslo" + suf] = acum.get("Muslo" + suf, 0.0) + wp * (1.0 - 0.36 * t_rod)
                acum["Pierna" + suf] = acum.get("Pierna" + suf, 0.0) + wp * (0.36 * t_rod)
            else:
                acum["Muslo" + suf] = acum.get("Muslo" + suf, 0.0) + wp
        return [(h, w) for h, w in acum.items() if w > 1e-4]

    def anadir_loft(
        self,
        anillos,
        segmentos=14,
        mat_idx=0,
        cerrar_abajo=True,
        cerrar_arriba=True,
        ruido=0.0,
        semilla=0,
        tipo=None,
        grosor_bajo=None,
        fuerza_pliegues=1.0,
        abertura_frente=0.0,
        seguir_muslos=True,
    ):
        """
        Crea un volumen orgánico a partir de anillos con pesos por anillo.
        Cuando detecta una prenda de cuerpo abierto (o `tipo='prenda'`), esculpe automáticamente:
        - subdivisión vertical Catmull-Rom sin triángulos estirados,
        - pliegues gravitatorios con crestas y valles claros para Grisalla + PasadaDeTinta,
        - anatomía de pecho, espalda, cintura y hombros redondeados sin esquinas de caja,
        - seguimiento suave de Muslo.I/D en faldones largos para cero interpenetración al caminar,
        - dobladillo doblado hacia dentro con espesor textil real y malla estanca.
        """
        es_prenda = (tipo == "prenda") if tipo is not None else self._es_prenda_cuerpo(
            anillos, segmentos, mat_idx, cerrar_abajo
        )

        rings = list(anillos)
        seg = segmentos
        if es_prenda:
            rings = self._subdividir_anillos_prenda(rings)
            seg = max(segmentos, 20)

        grosor = (0.017 if es_prenda else 0.0) if grosor_bajo is None else grosor_bajo
        tiene_dobladillo = (not cerrar_abajo) and grosor > 0.001 and len(rings) >= 2

        zs = [Vector(r["centro"]).z for r in rings]
        z_min_r, z_max_r = min(zs), max(zs)
        z_span = max(0.05, z_max_r - z_min_r)
        es_faldilla_larga = es_prenda and seguir_muslos and (
            self._z_cadera_ref is not None and z_min_r < self._z_cadera_ref - 0.10
        )

        fase_base = (semilla * 1.17 + z_min_r * 3.7 + rings[0]["rx"] * 9.3) % (2.0 * math.pi)
        n_pliegues_auto = 5 + (int(abs(semilla) + round(z_span * 10)) % 3)

        def _evaluar_anillo(ring, idx_r, n_total, escala_r=1.0, dz_extra=0.0, factor_pliegue=1.0):
            c = Vector(ring["centro"])
            rx = ring["rx"] * escala_r
            ry = ring.get("ry", ring["rx"]) * escala_r
            rot = Euler(ring.get("rot", (0.0, 0.0, 0.0)), "XYZ").to_matrix()
            pesos = ring.get("pesos", [("Cadera", 1.0)])
            pliegues = ring.get("pliegues", None)
            forma_fn = ring.get("forma", None)

            t_alt = (c.z - z_min_r) / z_span  # 0 abajo (dobladillo), 1 arriba (cuello/hombro)
            # Pliegues profundos en bajo y caída media; tensión diagonal desde pecho/axila hacia cintura.
            peso_caida = ((1.0 - t_alt) ** 0.92) * (1.0 - 0.88 * _suave(0.76, 0.97, t_alt))
            anatomia = es_prenda and (forma_fn is None)

            # Redondeo generoso del hombro superior en prendas para matar tapas cuadradas.
            caida_hombro = 0.0
            if es_prenda and t_alt > 0.74 and t_alt < 0.99 and rx > 0.15:
                caida_hombro = 0.030 * _suave(0.74, 0.90, t_alt) * (1.0 - _suave(0.91, 0.99, t_alt))

            # Holgura delantera/lateral bajo la cadera en prendas abiertas para despejar siempre los muslos.
            holgura_muslo = 0.0
            if es_prenda and self._z_cadera_ref is not None and c.z < self._z_cadera_ref + 0.02:
                holgura_muslo = (0.022 if es_faldilla_larga else 0.012) * _suave(self._z_cadera_ref + 0.02, z_min_r, c.z) * escala_r

            verts_ring = []
            for s in range(seg):
                ang = (2.0 * math.pi * s) / seg
                ca, sa = math.cos(ang), math.sin(ang)
                if forma_fn is not None:
                    lx, ly = forma_fn(ang, rx, ry)
                    if es_prenda and factor_pliegue > 0.0 and fuerza_pliegues > 0.0:
                        drape = _onda_pliegue(ang + (1.0 - t_alt) * 0.28, n_pliegues_auto, fase_base)
                        amp = (0.095 * peso_caida + 0.026) * fuerza_pliegues * factor_pliegue
                        lx *= (1.0 + max(-0.045, drape * amp))
                        ly *= (1.0 + max(-0.045, drape * amp))
                else:
                    escala = 1.0
                    if pliegues is not None:
                        n_p, amp_p, fase_p = pliegues
                        dp = _onda_pliegue(ang, max(3, int(n_p)), fase_p) * amp_p * max(0.65, factor_pliegue)
                        escala += max(-0.045, dp)
                    if es_prenda and fuerza_pliegues > 0.0 and factor_pliegue > 0.0:
                        amp_grav = (0.115 * peso_caida + 0.038 * math.sin(t_alt * math.pi)) * fuerza_pliegues * factor_pliegue
                        torsion = (1.0 - t_alt) * 0.34
                        # Sesgo ligeramente positivo (+0.22*amp) para que los valles esculpan hacia fuera y nunca muerdan los muslos.
                        val_drape = _onda_pliegue(ang + torsion, n_pliegues_auto, fase_base) + 0.22
                        escala += max(-0.055, val_drape * amp_grav)
                        # Pliegues suaves de cintura / arrastre oblicuo en zona media.
                        banda_cint = math.exp(-((t_alt - 0.44) / 0.16) ** 2)
                        escala += math.sin(ang * 3.0 + t_alt * 4.5 + fase_base * 0.5) * 0.032 * banda_cint * fuerza_pliegues * factor_pliegue

                    lx = ca * rx * escala
                    ly = sa * ry * escala

                    if anatomia:
                        if sa > 0.0:
                            surco_esp = math.exp(-((ca / 0.26) ** 2)) * (sa ** 1.4)
                            ly -= ry * 0.075 * surco_esp * (0.35 + 0.65 * _suave(0.25, 0.80, t_alt))
                        else:
                            pecho_alto = _suave(0.42, 0.76, t_alt) * (1.0 - _suave(0.84, 0.98, t_alt))
                            ly -= ry * 0.058 * pecho_alto * ((-sa) ** 1.35)
                            if holgura_muslo > 0.0:
                                ly -= holgura_muslo * ((-sa) ** 1.1)
                        if holgura_muslo > 0.0:
                            lx += (1.0 if ca >= 0.0 else -1.0) * holgura_muslo * 0.55 * (abs(ca) ** 1.2)

                        # Abertura delantera SOLO sobre pecho/cintura (nunca hundir sobre muslos en faldones largos).
                        if abertura_frente > 0.0 and sa < -0.52 and (not es_faldilla_larga or t_alt > 0.48):
                            cerca_frente = max(0.0, (-sa - 0.52) / 0.48) ** 1.5
                            prof_ab = abertura_frente * _suave(0.42, 0.68, t_alt) * (1.0 - 0.35 * _suave(0.75, 1.0, t_alt))
                            ly += ry * prof_ab * cerca_frente

                dz_pliegue = 0.0
                if es_prenda and factor_pliegue > 0.0 and t_alt < 0.30:
                    dz_pliegue = _onda_pliegue(ang, n_pliegues_auto, fase_base) * 0.020 * (1.0 - t_alt / 0.30) * fuerza_pliegues
                dz_hombro = -caida_hombro * (abs(ca) ** 1.5)

                p = c + rot @ Vector((lx, ly, dz_extra + dz_pliegue + dz_hombro))
                if ruido > 0.0 and factor_pliegue > 0.5:
                    radial = p - c
                    if radial.length > 1e-5:
                        p = p + radial.normalized() * (ruido_organico(p.x, p.y, p.z, semilla + idx_r * 0.37) * ruido)
                # Garantía geométrica anti-penetración: ninguna prenda exterior ni valle de pliegue muerde jamás el muslo.
                if es_prenda and factor_pliegue > 0.8 and self._z_cadera_ref is not None and self._ax_cadera_ref is not None:
                    if p.z < self._z_cadera_ref + 0.04:
                        t_leg = _suave(self._z_cadera_ref, self._z_rodilla_ref or (self._z_cadera_ref * 0.5), p.z)
                        r_leg = self._r_muslo_ref * (1.0 - t_leg) + self._r_rodilla_ref * t_leg
                        min_dist = r_leg * 1.12 + 0.022
                        for sx_l in (-1.0, 1.0):
                            cx_l = sx_l * self._ax_cadera_ref
                            dx_l = p.x - cx_l
                            dy_l = p.y
                            d_l = math.hypot(dx_l, dy_l)
                            if d_l < min_dist and d_l > 1e-5:
                                empuje = (min_dist - d_l)
                                p = Vector((p.x + (dx_l / d_l) * empuje, p.y + (dy_l / d_l) * empuje, p.z))
                v = self.bm.verts.new(p)
                pesos_v = self._pesos_con_muslos(p, pesos, es_faldilla_larga)
                self._asignar_pesos(v, pesos_v)
                verts_ring.append(v)
            return verts_ring

        malla_anillos = []
        r0 = rings[0]
        if tiene_dobladillo:
            escala_in = max(0.76, 1.0 - grosor / max(0.06, min(r0["rx"], r0.get("ry", r0["rx"]))))
            malla_anillos.append(_evaluar_anillo(r0, -3, len(rings), escala_r=escala_in * 0.95, dz_extra=0.036, factor_pliegue=0.50))
            malla_anillos.append(_evaluar_anillo(r0, -2, len(rings), escala_r=escala_in, dz_extra=-0.004, factor_pliegue=0.78))
            malla_anillos.append(_evaluar_anillo(r0, -1, len(rings), escala_r=0.992, dz_extra=-0.007, factor_pliegue=0.95))

        for idx_r, ring in enumerate(rings):
            malla_anillos.append(_evaluar_anillo(ring, idx_r, len(rings), escala_r=1.0, dz_extra=0.0, factor_pliegue=1.0))

        for r in range(len(malla_anillos) - 1):
            a, b = malla_anillos[r], malla_anillos[r + 1]
            for s in range(seg):
                sn = (s + 1) % seg
                try:
                    f = self.bm.faces.new((a[s], a[sn], b[sn], b[s]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass

        if (cerrar_abajo or tiene_dobladillo) and malla_anillos:
            c_cap = Vector(r0["centro"]) + (Vector((0.0, 0.0, 0.036)) if tiene_dobladillo else Vector((0.0, 0.0, 0.0)))
            vc = self.bm.verts.new(c_cap)
            self._asignar_pesos(vc, r0.get("pesos", [("Cadera", 1.0)]))
            a = malla_anillos[0]
            for s in range(seg):
                sn = (s + 1) % seg
                try:
                    f = self.bm.faces.new((vc, a[sn], a[s]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass

        if cerrar_arriba and malla_anillos:
            ringn = rings[-1]
            c_top = Vector(ringn["centro"]) + (Vector((0.0, 0.0, 0.014)) if es_prenda else Vector((0.0, 0.0, 0.0)))
            vc = self.bm.verts.new(c_top)
            self._asignar_pesos(vc, ringn.get("pesos", [("Cadera", 1.0)]))
            a = malla_anillos[-1]
            for s in range(seg):
                sn = (s + 1) % seg
                try:
                    f = self.bm.faces.new((vc, a[s], a[sn]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass

    def anadir_tubo(
        self,
        puntos,
        radios,
        pesos_por_punto,
        segmentos=10,
        mat_idx=0,
        aplastamiento=1.0,
        cerrar_inicio=True,
        cerrar_fin=True,
        ruido=0.0,
        semilla=0,
        referencia=Vector((0.0, -1.0, 0.0)),
    ):
        """Crea un tubo orgánico siguiendo una polilínea 3D."""
        pts = [Vector(p) for p in puntos]
        n = len(pts)
        anillos_verts = []
        ejex_prev = None

        for i in range(n):
            if i == 0:
                tang = pts[1] - pts[0]
            elif i == n - 1:
                tang = pts[-1] - pts[-2]
            else:
                tang = pts[i + 1] - pts[i - 1]
            if tang.length < 1e-6:
                tang = Vector((0.0, 0.0, 1.0))
            tang.normalize()

            if ejex_prev is None:
                ejex, ejey = marco_curva(tang, referencia)
            else:
                proy = ejex_prev - tang * ejex_prev.dot(tang)
                if proy.length < 1e-5:
                    ejex, ejey = marco_curva(tang, referencia)
                else:
                    ejex = proy.normalized()
                    ejey = tang.cross(ejex).normalized()
            ejex_prev = ejex

            rad = radios[i]
            rx, ry = (rad[0], rad[1]) if isinstance(rad, (tuple, list)) else (rad, rad * aplastamiento)
            pesos = pesos_por_punto[i]
            verts_ring = []
            for s in range(segmentos):
                ang = (2.0 * math.pi * s) / segmentos
                offset = ejex * (math.cos(ang) * rx) + ejey * (math.sin(ang) * ry)
                p = pts[i] + offset
                if ruido > 0.0 and offset.length > 1e-5:
                    p = p + offset.normalized() * (ruido_organico(p.x, p.y, p.z, semilla + i) * ruido)
                v = self.bm.verts.new(p)
                self._asignar_pesos(v, pesos)
                verts_ring.append(v)
            anillos_verts.append(verts_ring)

        for i in range(n - 1):
            a, b = anillos_verts[i], anillos_verts[i + 1]
            for s in range(segmentos):
                sn = (s + 1) % segmentos
                try:
                    f = self.bm.faces.new((a[s], a[sn], b[sn], b[s]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass

        if cerrar_inicio:
            vc = self.bm.verts.new(pts[0])
            self._asignar_pesos(vc, pesos_por_punto[0])
            a = anillos_verts[0]
            for s in range(segmentos):
                sn = (s + 1) % segmentos
                try:
                    f = self.bm.faces.new((vc, a[sn], a[s]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass

        if cerrar_fin:
            vc = self.bm.verts.new(pts[-1])
            self._asignar_pesos(vc, pesos_por_punto[-1])
            a = anillos_verts[-1]
            for s in range(segmentos):
                sn = (s + 1) % segmentos
                try:
                    f = self.bm.faces.new((vc, a[s], a[sn]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass

    def anadir_ovoide(
        self,
        centro,
        radios,
        rot=(0.0, 0.0, 0.0),
        pesos=None,
        seg_u=14,
        seg_v=10,
        mat_idx=0,
        ruido=0.0,
        semilla=0,
        deformar=None,
    ):
        """Crea un volumen escultórico redondeado y asimétrico."""
        if pesos is None:
            pesos = [("Cabeza", 1.0)]
        c = Vector(centro)
        rx, ry, rz = radios
        m_rot = Euler(rot, "XYZ").to_matrix()
        anillos = []
        for j in range(1, seg_v):
            phi = math.pi * j / seg_v
            sp, cp = math.sin(phi), math.cos(phi)
            verts = []
            for i in range(seg_u):
                theta = 2.0 * math.pi * i / seg_u
                lx = math.cos(theta) * sp * rx
                ly = math.sin(theta) * sp * ry
                lz = -cp * rz
                if deformar is not None:
                    lx, ly, lz = deformar(lx, ly, lz, theta, phi)
                p = c + m_rot @ Vector((lx, ly, lz))
                if ruido > 0.0:
                    d = p - c
                    if d.length > 1e-5:
                        p = p + d.normalized() * (ruido_organico(p.x, p.y, p.z, semilla) * ruido)
                v = self.bm.verts.new(p)
                self._asignar_pesos(v, pesos)
                verts.append(v)
            anillos.append(verts)

        polo_abajo = Vector(deformar(0.0, 0.0, -rz, 0.0, 0.0)) if deformar else Vector((0.0, 0.0, -rz))
        polo_arriba = Vector(deformar(0.0, 0.0, rz, 0.0, math.pi)) if deformar else Vector((0.0, 0.0, rz))
        v_abajo = self.bm.verts.new(c + m_rot @ polo_abajo)
        v_arriba = self.bm.verts.new(c + m_rot @ polo_arriba)
        self._asignar_pesos(v_abajo, pesos)
        self._asignar_pesos(v_arriba, pesos)

        for i in range(seg_u):
            inext = (i + 1) % seg_u
            try:
                f = self.bm.faces.new((v_abajo, anillos[0][inext], anillos[0][i]))
                f.material_index = mat_idx
                f.smooth = True
            except ValueError:
                pass
        for j in range(len(anillos) - 1):
            a, b = anillos[j], anillos[j + 1]
            for i in range(seg_u):
                inext = (i + 1) % seg_u
                try:
                    f = self.bm.faces.new((a[i], a[inext], b[inext], b[i]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass
        ultimo = anillos[-1]
        for i in range(seg_u):
            inext = (i + 1) % seg_u
            try:
                f = self.bm.faces.new((v_arriba, ultimo[i], ultimo[inext]))
                f.material_index = mat_idx
                f.smooth = True
            except ValueError:
                pass

    def anadir_cuello_esculpido(
        self,
        z_base,
        z_top,
        r_base,
        r_top,
        y_base=-0.01,
        y_top=-0.025,
        mat_idx=MAT_CUERPO,
        ancho_clavicula=None,
    ):
        """
        Cuello anatómico con transición suave a trapecios, clavículas y base de la mandíbula
        (nunca un cilindro delgado clavado en caja ni un palo bajo la cabeza).
        """
        r_clav = ancho_clavicula if ancho_clavicula is not None else r_base * 1.50
        z_clav = z_base - 0.026
        z_m1 = z_base + (z_top - z_base) * 0.36
        z_m2 = z_base + (z_top - z_base) * 0.72
        y_m1 = y_base + (y_top - y_base) * 0.38
        y_m2 = y_base + (y_top - y_base) * 0.76

        anillos = [
            {"centro": (0.0, y_base + 0.008, z_clav), "rx": r_clav, "ry": r_base * 1.24,
             "pesos": [("Pecho", 0.78), ("Cuello", 0.22)]},
            {"centro": (0.0, y_base, z_base + 0.005), "rx": r_base * 1.15, "ry": r_base * 1.08,
             "pesos": [("Pecho", 0.38), ("Cuello", 0.62)]},
            {"centro": (0.0, y_m1, z_m1), "rx": (r_base + r_top) * 0.52, "ry": (r_base + r_top) * 0.53,
             "pesos": [("Cuello", 0.92), ("Pecho", 0.08)]},
            {"centro": (0.0, y_m2, z_m2), "rx": r_top * 1.01, "ry": r_top * 1.05,
             "pesos": [("Cuello", 0.55), ("Cabeza", 0.45)]},
            {"centro": (0.0, y_top, z_top + 0.026), "rx": r_top * 1.04, "ry": r_top * 1.08,
             "pesos": [("Cuello", 0.25), ("Cabeza", 0.75)]},
        ]
        self.anadir_loft(anillos, segmentos=10, mat_idx=mat_idx, cerrar_abajo=True, cerrar_arriba=True, tipo="simple")

    def anadir_cabeza_esculpida(
        self,
        centro,
        radios,
        rot=(0.0, 0.0, 0.0),
        estilo_rostro="arco",
        escala_rostro=1.0,
        perfil="medio",
        con_orejas=True,
        deformar_extra=None,
        mat_idx=MAT_CUERPO,
        id_persona=None,
    ):
        """
        Cabeza estilizada esculpida a partir de los dibujos de Néstor:
        cráneo lleno atrás, arco superciliar, cuencas orbitales suaves, nariz modelada con relieve,
        pómulos, plano labial y mentón diferenciados por edad y complexión, más trazos pintados en
        `Mat_Tinta` pegados a la superficie con variación determinista derivada del idPersona
        (cero ojos blancos caricaturescos, cero trazos flotantes).
        """
        c = Vector(centro)
        rx, ry, rz = radios
        m_rot = Euler(rot, "XYZ").to_matrix()
        clave_persona = resolver_id_persona(self.nombre, id_persona)
        rasgos = _rasgos_deterministas(clave_persona)

        if perfil == "esbelto":
            k_menton, k_pomulo, k_nariz, k_nuca = 0.78, 1.05, 0.120, 1.08
        elif perfil == "anguloso":
            k_menton, k_pomulo, k_nariz, k_nuca = 0.80, 1.07, 0.126, 1.06
        elif perfil == "robusto":
            k_menton, k_pomulo, k_nariz, k_nuca = 0.96, 1.06, 0.105, 1.05
        elif perfil == "mayor":
            k_menton, k_pomulo, k_nariz, k_nuca = 0.85, 1.08, 0.125, 1.07
        elif perfil == "joven":
            k_menton, k_pomulo, k_nariz, k_nuca = 0.84, 1.05, 0.095, 1.06
        else:
            k_menton, k_pomulo, k_nariz, k_nuca = 0.85, 1.05, 0.112, 1.06

        nz_punta = -0.14 - rasgos["largo_nariz"] * 0.75
        u_cuenca = rasgos["sep_ojo"]

        def deformar_cabeza(lx, ly, lz, th, ph):
            nx = lx / max(1e-5, rx)
            ny = ly / max(1e-5, ry)
            nz = lz / max(1e-5, rz)

            if nz < 0.0:
                t_bajo = min(1.0, -nz)
                estrech = 1.0 - (1.0 - k_menton) * (t_bajo ** 1.25)
                lx *= estrech
                if ny < -0.25:
                    ly -= ry * 0.056 * (t_bajo ** 1.35) * ((-ny) ** 1.15)
            else:
                if ny > 0.15:
                    ly *= 1.0 + (k_nuca - 1.0) * (ny ** 1.4) * (1.0 - 0.35 * nz)

            banda_pom = math.exp(-((nz + 0.04) / 0.22) ** 2)
            if ny < 0.15:
                lx *= 1.0 + (k_pomulo - 1.0) * banda_pom * (1.0 - abs(ny) * 0.42)

            if ny < -0.40:
                frente_w = max(0.0, (-ny - 0.40) / 0.60)
                ceja = math.exp(-((nz - 0.21) / 0.10) ** 2) * math.exp(-((abs(nx) - 0.26) / 0.34) ** 2)
                ly -= ry * 0.050 * ceja * frente_w
                cuenca = math.exp(-((nz - 0.05) / 0.11) ** 2) * math.exp(-((abs(nx) - u_cuenca) / 0.20) ** 2)
                ly += ry * 0.032 * cuenca * frente_w
                pom_frente = math.exp(-((nz + 0.12) / 0.14) ** 2) * math.exp(-((abs(nx) - 0.36) / 0.22) ** 2)
                ly -= ry * 0.028 * pom_frente * frente_w
                puente = math.exp(-((nx / 0.16) ** 2)) * _suave(nz_punta - 0.10, nz_punta + 0.12, nz) * (1.0 - _suave(0.14, 0.28, nz))
                punta = math.exp(-((nx / 0.17) ** 2)) * math.exp(-((nz - nz_punta) / 0.11) ** 2)
                ly -= min(0.017, ry * k_nariz) * (0.50 * puente + 0.84 * punta) * frente_w
                surco_labio = math.exp(-((nx / 0.24) ** 2)) * math.exp(-((nz + 0.35) / 0.10) ** 2)
                ly += ry * 0.022 * surco_labio * frente_w
                menton = math.exp(-((nx / 0.24) ** 2)) * math.exp(-((nz + 0.64) / 0.14) ** 2)
                ly -= ry * 0.034 * menton * frente_w

            if deformar_extra is not None:
                lx, ly, lz = deformar_extra(lx, ly, lz, th, ph)
            return lx, ly, lz

        self.anadir_ovoide(
            c, radios, rot=rot, pesos=[("Cabeza", 1.0)],
            seg_u=16, seg_v=11, mat_idx=mat_idx, deformar=deformar_cabeza,
        )

        if con_orejas:
            for sx in (-1.0, 1.0):
                p_or = c + m_rot @ Vector((sx * rx * 0.94, ry * 0.09, -rz * 0.04))
                self.anadir_ovoide(
                    p_or, (rx * 0.14, ry * 0.18, rz * 0.24),
                    rot=(rot[0], rot[1], rot[2] - sx * 0.18),
                    pesos=[("Cabeza", 1.0)], seg_u=6, seg_v=5, mat_idx=mat_idx,
                )

        self.anadir_rostro_trazo(
            c, radios, rot_cabeza=rot, estilo=estilo_rostro,
            escala=escala_rostro, perfil=perfil, deformar_superficie=deformar_cabeza,
            id_persona=clave_persona,
        )

    def anadir_cabello_abierto(
        self,
        centro_cab,
        radios_cab,
        z_fin,
        rx_bajo=0.28,
        ry_bajo=0.16,
        sesgo_x=0.04,
        pesos_bajo=None,
        hueso_pelo="Pelo",
        mat_idx=MAT_OSCURO,
        semilla=33,
    ):
        """
        Melena escultórica en capas al estilo de «Staring at the woods»:
        abre el rostro con claridad en frente (-Y) y cae en mechones asimétricos con volumen
        sobre sienes, nuca, hombros y espalda (jamás envuelve la cara como capucha cerrada).
        """
        c = Vector(centro_cab)
        rx, ry, rz = radios_cab
        hp = hueso_pelo
        if pesos_bajo is None:
            pesos_bajo = [(hp, 0.85), ("Pecho", 0.15)] if hp != "Cabeza" else [("Cabeza", 1.0)]

        # 6 anillos con curva S suave sobre nuca, hombros y espalda (sin cuña triangular recta).
        z_top = c.z + rz * 1.15
        z_cor = c.z + rz * 0.76
        z_sien = c.z + rz * 0.08
        z_nuc = c.z - rz * 0.82
        z_hom = (z_nuc + z_fin) * 0.52
        z_niveles = [
            (z_fin,  rx_bajo,        ry_bajo,        sesgo_x,        0.105, pesos_bajo, 1.00),
            (z_hom,  rx_bajo * 0.95, ry_bajo * 1.06, sesgo_x * 0.80, 0.095, [(hp, 0.72), ("Pecho", 0.14), ("Cabeza", 0.14)] if hp != "Cabeza" else [("Cabeza", 1.0)], 0.85),
            (z_nuc,  rx_bajo * 0.72, ry_bajo * 0.96, sesgo_x * 0.50, 0.070, [(hp, 0.45), ("Cabeza", 0.55)] if hp != "Cabeza" else [("Cabeza", 1.0)], 0.60),
            (z_sien, rx * 1.38,      ry * 1.28,      sesgo_x * 0.25, 0.045, [("Cabeza", 0.88), (hp, 0.12)] if hp != "Cabeza" else [("Cabeza", 1.0)], 0.40),
            (z_cor,  rx * 1.22,      ry * 1.22,      0.0,            0.015, [("Cabeza", 1.0)], 0.15),
            (z_top,  rx * 0.52,      ry * 0.56,      0.0,            0.000, [("Cabeza", 1.0)], 0.00),
        ]

        seg = 18
        anillos = []
        for idx, (z_n, rx_n, ry_n, off_x, off_y, p_n, w_mechon) in enumerate(z_niveles):
            ring = []
            for s in range(seg):
                ang = (2.0 * math.pi * s) / seg
                ca, sa = math.cos(ang), math.sin(ang)  # sa < 0 es frente (-Y)
                if sa < 0.0 and idx <= 3:
                    frente = (-sa) ** 1.15
                    if idx == 3:  # sienes: marco limpio alrededor de la frente/pómulos
                        ly = sa * ry_n * (1.0 - 0.82 * frente) + ry * 0.18 * frente
                        lx = ca * rx_n * (1.0 + 0.08 * frente)
                    elif idx == 2:  # mandíbula/cuello
                        ly = sa * ry_n * (1.0 - 1.25 * frente) + 0.03 * frente
                        lx = ca * rx_n * (1.0 + 0.10 * frente)
                    else:  # hombros y espalda: masa posterior en capas
                        ly = sa * ry_n * (1.0 - 1.35 * frente) + 0.05 * frente
                        lx = ca * rx_n
                else:
                    mechon = 1.0 + _onda_pliegue(ang + idx * 0.15, 7, semilla * 0.41) * (0.14 * w_mechon)
                    lx = ca * rx_n * mechon
                    ly = sa * ry_n * mechon

                dz_m = _onda_pliegue(ang, 7, semilla * 0.41) * 0.032 if idx == 0 else 0.0
                p = Vector((c.x + off_x + lx, c.y + off_y + ly, z_n + dz_m))
                v = self.bm.verts.new(p)
                self._asignar_pesos(v, p_n)
                ring.append(v)
            anillos.append(ring)

        for r in range(len(anillos) - 1):
            a, b = anillos[r], anillos[r + 1]
            for s in range(seg):
                sn = (s + 1) % seg
                try:
                    f = self.bm.faces.new((a[s], a[sn], b[sn], b[s]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass
        # Tapa superior y cierre inferior recogido hacia la espalda.
        v_bot = self.bm.verts.new(Vector((c.x + sesgo_x, c.y + 0.11, z_fin + 0.03)))
        v_top = self.bm.verts.new(Vector((c.x, c.y + 0.01, z_top + 0.018)))
        self._asignar_pesos(v_bot, pesos_bajo)
        self._asignar_pesos(v_top, [("Cabeza", 1.0)])
        for s in range(seg):
            sn = (s + 1) % seg
            try:
                f0 = self.bm.faces.new((v_bot, anillos[0][sn], anillos[0][s]))
                f0.material_index = mat_idx
                f0.smooth = True
                f1 = self.bm.faces.new((v_top, anillos[-1][s], anillos[-1][sn]))
                f1.material_index = mat_idx
                f1.smooth = True
            except ValueError:
                pass

    def anadir_cabello_corto(
        self,
        centro_cab,
        radios_cab,
        rot=(0.0, 0.0, 0.0),
        estilo="ladeado",
        sesgo_x=0.012,
        mat_idx=MAT_OSCURO,
        semilla=19,
    ):
        """
        Cabello corto o recogido esculpido como casquete anatómico real con línea de nacimiento clara:
        envuelve estrictamente por fuera de la coronilla (+9..14%), libera rostro, mejillas y orejas,
        y baja limpio hacia la nuca (jamás parece casco cerrado ni deja calvas por cruce de malla).
        Estilos: 'ladeado', 'recogido', 'despeinado', 'ralo_mayor', 'tupido'.
        """
        c = Vector(centro_cab)
        rx, ry, rz = radios_cab
        m_rot = Euler(rot, "XYZ").to_matrix()
        pesos = [("Cabeza", 1.0)]

        # 5 anillos desde la línea de nacimiento (frente alta -> sienes sobre orejas -> nuca baja) hasta la coronilla.
        seg = 18
        escala_vol = 1.15 if estilo == "despeinado" else (1.10 if estilo == "ralo_mayor" else 1.12)
        h_extra_top = 1.15 if estilo == "despeinado" else (1.08 if estilo == "ralo_mayor" else 1.12)

        def _z_linea_nacimiento(ang):
            ca, sa = math.cos(ang), math.sin(ang)  # sa < 0 frente, sa > 0 nuca, abs(ca) ~ 1 orejas
            # Frente limpia y despejada muy por encima de las cejas y ojos (jamás cruza ningún ojo).
            if sa < 0.0:
                f_frente = -sa
                base_fr = (
                    0.62 if estilo == "ralo_mayor" else
                    (0.50 if estilo == "despeinado" else
                     (0.56 if estilo == "ladeado" else 0.54))
                )
                base_sien = 0.20 if estilo == "ralo_mayor" else 0.16
                # Raya sutil en la parte alta de la frente sin caer jamás sobre el ojo de ningún lado.
                raya = (0.040 * ca if estilo == "ladeado" else 0.0) * (f_frente ** 1.2)
                nz = base_sien + (base_fr - base_sien) * (f_frente ** 0.60) + raya
                if f_frente > 0.32 and abs(ca) < 0.84:
                    nz = max(nz, 0.46 if estilo != "despeinado" else 0.43)
            else:
                f_nuca = sa
                base_sien = 0.20 if estilo == "ralo_mayor" else 0.16
                base_nuc = -0.34 if estilo == "ralo_mayor" else (-0.48 if estilo == "despeinado" else -0.42)
                nz = base_sien + (base_nuc - base_sien) * (f_nuca ** 0.90)
            return nz

        niveles_t = [0.00, 0.22, 0.52, 0.80, 0.96]
        anillos = []
        for idx_t, t_v in enumerate(niveles_t):
            ring = []
            for s in range(seg):
                ang = (2.0 * math.pi * s) / seg
                ca, sa = math.cos(ang), math.sin(ang)
                nz_min = _z_linea_nacimiento(ang)
                nz = nz_min + (0.985 - nz_min) * t_v
                # Radio horizontal de la superficie del cráneo a altura nz.
                r_elip = math.sqrt(max(0.02, 1.0 - min(0.99, nz * nz)))
                # Grosor del cabello: se pega al cráneo en el borde (idx_t==0 -> 0.95 para meterse limpio)
                # y sale orgullo a +12..16% sobre el cráneo desde idx_t==1 en adelante.
                if idx_t == 0:
                    k_r = 0.95
                elif idx_t == 1:
                    k_r = escala_vol
                else:
                    k_r = escala_vol + 0.03 * math.sin(t_v * math.pi)
                # Nuca trasera ligeramente más llena (+6%) que el frente para acompañar el cráneo esculpido.
                k_y = k_r * (1.07 if sa > 0.1 else 1.01)
                onda = _onda_pliegue(ang + t_v * 0.5, 6 if estilo != "despeinado" else 7, semilla * 0.73)
                amp = (0.044 if estilo == "despeinado" else (0.024 if estilo == "ladeado" else 0.018)) * math.sin(t_v * math.pi)
                lx = ca * rx * r_elip * k_r * (1.0 + onda * amp)
                ly = sa * ry * r_elip * k_y * (1.0 + onda * amp)
                lz = nz * rz * (1.0 + (h_extra_top - 1.0) * _suave(0.25, 1.0, t_v))
                if estilo == "ladeado" and t_v > 0.45:
                    lx += sesgo_x * _suave(0.45, 0.95, t_v)
                p = c + m_rot @ Vector((lx, ly, lz))
                v = self.bm.verts.new(p)
                self._asignar_pesos(v, pesos)
                ring.append(v)
            anillos.append(ring)

        for r in range(len(anillos) - 1):
            a, b = anillos[r], anillos[r + 1]
            for s in range(seg):
                sn = (s + 1) % seg
                try:
                    f = self.bm.faces.new((a[s], a[sn], b[sn], b[s]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass
        v_top = self.bm.verts.new(c + m_rot @ Vector((sesgo_x * 0.6 if estilo == "ladeado" else 0.0, ry * 0.06, rz * h_extra_top)))
        v_in = self.bm.verts.new(c + m_rot @ Vector((0.0, 0.0, rz * 0.15)))
        self._asignar_pesos(v_top, pesos)
        self._asignar_pesos(v_in, pesos)
        for s in range(seg):
            sn = (s + 1) % seg
            try:
                f0 = self.bm.faces.new((v_in, anillos[0][sn], anillos[0][s]))
                f0.material_index = mat_idx
                f0.smooth = True
                f1 = self.bm.faces.new((v_top, anillos[-1][s], anillos[-1][sn]))
                f1.material_index = mat_idx
                f1.smooth = True
            except ValueError:
                pass

    def anadir_mano(
        self,
        muneca,
        dir_dedos,
        dir_pulgar,
        escala=1.0,
        hueso="Mano.D",
        mat_idx=MAT_CUERPO,
        curva=0.38,
        separar_indice=True,
    ):
        """
        Mano escultórica pintada al estilo de «Muerte y mano» y «Cuerpo y noche»:
        palma trapezoidal carnosa con eminencia tenar y cresta de nudillos, pulgar oponible
        bien proyectado hacia delante (conserva SeparacionMunecaAPulgar > 8 cm y < 4 cm de contacto),
        índice articulado y tres dedos agrupados con surcos y longitudes escalonadas que sujetan.
        """
        o = Vector(muneca)
        fwd = Vector(dir_dedos).normalized()
        lat = Vector(dir_pulgar).normalized()
        palma = fwd.cross(lat)
        if palma.length < 1e-5:
            palma = Vector((0.0, -1.0, 0.0))
        palma.normalize()
        lat = palma.cross(fwd).normalized()

        pesos = [(hueso, 1.0)]
        lp = 0.096 * escala
        ap = 0.050 * escala
        gp = 0.024 * escala

        # Solapa ligeramente hacia la muñeca (-0.010) para empalme sin costura en primeros planos.
        palma_secciones = [
            (-0.08, 0.00, 0.000, ap * 0.62, gp * 0.86, 0.00, 0.00),
            ( 0.28, 0.06, 0.005, ap * 0.96, gp * 1.05, 0.30, 0.00),
            ( 0.70, 0.04, 0.011, ap * 1.06, gp * 0.96, 0.14, 0.10),
            ( 1.00, 0.00, 0.015, ap * 0.98, gp * 0.78, 0.00, 0.24),
        ]
        seg_p = 10
        anillos_palma = []
        for u_f, o_l, o_p, rx_p, ry_p, tenar, nud_h in palma_secciones:
            c_sec = o + fwd * (lp * u_f) + lat * (ap * o_l) + palma * (o_p * escala)
            ring = []
            for s in range(seg_p):
                ang = (2.0 * math.pi * s) / seg_p
                ca, sa = math.cos(ang), math.sin(ang)
                extra_tenar = (tenar * gp * max(0.0, ca) * max(0.0, sa)) if tenar > 0.0 else 0.0
                cuenco = -0.18 * gp * max(0.0, sa) * (1.0 - ca * ca) * max(0.0, u_f)
                nud = (-nud_h * gp * max(0.0, -sa) * (0.5 + 0.5 * math.cos(ca * 5.2))) if nud_h > 0.0 else 0.0
                p = c_sec + lat * (ca * rx_p) + palma * (sa * ry_p + extra_tenar + cuenco + nud)
                v = self.bm.verts.new(p)
                self._asignar_pesos(v, pesos)
                ring.append(v)
            anillos_palma.append(ring)

        for r in range(len(anillos_palma) - 1):
            a, b = anillos_palma[r], anillos_palma[r + 1]
            for s in range(seg_p):
                sn = (s + 1) % seg_p
                try:
                    f = self.bm.faces.new((a[s], a[sn], b[sn], b[s]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass
        v_mun = self.bm.verts.new(o - fwd * (lp * 0.10))
        self._asignar_pesos(v_mun, pesos)
        v_nud = self.bm.verts.new(o + fwd * (lp * 1.03) + palma * (0.016 * escala))
        self._asignar_pesos(v_nud, pesos)
        for s in range(seg_p):
            sn = (s + 1) % seg_p
            try:
                f0 = self.bm.faces.new((v_mun, anillos_palma[0][sn], anillos_palma[0][s]))
                f0.material_index = mat_idx
                f0.smooth = True
                f1 = self.bm.faces.new((v_nud, anillos_palma[-1][s], anillos_palma[-1][sn]))
                f1.material_index = mat_idx
                f1.smooth = True
            except ValueError:
                pass

        # Pulgar carnoso oponible bien proyectado hacia delante (lat = -Y en pose A).
        base_pulgar = o + fwd * (lp * 0.24) + lat * (ap * 0.66) + palma * (0.010 * escala)
        dir_p1 = (fwd * 0.56 + lat * 0.80 + palma * 0.22).normalized()
        dir_p2 = (fwd * 0.74 + lat * 0.52 + palma * 0.42).normalized()
        dir_p3 = (fwd * 0.68 + lat * 0.24 + palma * 0.68).normalized()
        p1 = base_pulgar + dir_p1 * (0.046 * escala)
        p2 = p1 + dir_p2 * (0.038 * escala)
        p3 = p2 + dir_p3 * (0.024 * escala)
        self.anadir_tubo(
            [base_pulgar, p1, p2, p3],
            [
                (0.023 * escala, 0.020 * escala),
                (0.0185 * escala, 0.0165 * escala),
                (0.0155 * escala, 0.0135 * escala),
                (0.0115 * escala, 0.0095 * escala),
            ],
            [pesos] * 4, segmentos=6, mat_idx=mat_idx, referencia=palma,
        )

        # Índice articulado en pinza con el pulgar.
        nudillos = o + fwd * (lp * 0.94) + palma * (0.014 * escala)
        curv_i = curva * (0.68 if separar_indice else 0.92)
        bi = nudillos + lat * (ap * 0.60) - palma * (0.001 * escala)
        di1 = (fwd + palma * (curv_i * 0.42) + lat * 0.05).normalized()
        di2 = (fwd * (1.0 - curv_i * 0.26) + palma * (curv_i * 0.96)).normalized()
        di3 = (fwd * (1.0 - curv_i * 0.55) + palma * (curv_i * 1.30)).normalized()
        i1 = bi + di1 * (0.044 * escala)
        i2 = i1 + di2 * (0.034 * escala)
        i3 = i2 + di3 * (0.022 * escala)
        self.anadir_tubo(
            [bi, i1, i2, i3],
            [0.0160 * escala, 0.0145 * escala, 0.0124 * escala, 0.0094 * escala],
            [pesos] * 4, segmentos=6, mat_idx=mat_idx, referencia=lat,
        )

        # Dedos agrupados (corazón + anular + meñique): bloque esculpido curvo con 3 lóbulos y punta escalonada.
        bm_base = nudillos - lat * (ap * 0.22)
        dm1 = (fwd + palma * (curva * 0.66) - lat * 0.04).normalized()
        dm2 = (fwd * (1.0 - curva * 0.45) + palma * (curva * 1.24)).normalized()
        dm3 = (fwd * (1.0 - curva * 0.78) + palma * (curva * 1.56)).normalized()
        m0 = bm_base
        m1 = m0 + dm1 * (0.046 * escala)
        m2 = m1 + dm2 * (0.036 * escala)
        m3 = m2 + dm3 * (0.022 * escala)

        eje_centros = [m0, m1, m2, m3]
        anchos_g = [ap * 0.72, ap * 0.68, ap * 0.58, ap * 0.38]
        grosores_g = [0.0180 * escala, 0.0162 * escala, 0.0138 * escala, 0.0098 * escala]
        seg_g = 12
        anillos_g = []
        for idx_g in range(4):
            cg = eje_centros[idx_g]
            tang = (eje_centros[min(3, idx_g + 1)] - eje_centros[max(0, idx_g - 1)]).normalized()
            n_pal = tang.cross(lat)
            if n_pal.length < 1e-5:
                n_pal = palma
            else:
                n_pal.normalize()
                if n_pal.dot(palma) < 0.0:
                    n_pal = -n_pal
            ag, gg = anchos_g[idx_g], grosores_g[idx_g]
            frac_tip = idx_g / 3.0
            ring = []
            for s in range(seg_g):
                ang = (2.0 * math.pi * s) / seg_g
                ca, sa = math.cos(ang), math.sin(ang)
                lobulo = 1.0 + 0.14 * math.cos(ca * 3.0 * math.pi) * (0.35 + 0.65 * frac_tip)
                acorte = -0.022 * escala * max(0.0, -ca) * (frac_tip ** 1.1)
                curv_extra = 0.010 * escala * max(0.0, -ca) * (frac_tip ** 1.4)
                p = cg + lat * (ca * ag) + n_pal * (sa * gg * lobulo + curv_extra) + tang * acorte
                v = self.bm.verts.new(p)
                self._asignar_pesos(v, pesos)
                ring.append(v)
            anillos_g.append(ring)

        for r in range(3):
            a, b = anillos_g[r], anillos_g[r + 1]
            for s in range(seg_g):
                sn = (s + 1) % seg_g
                try:
                    f = self.bm.faces.new((a[s], a[sn], b[sn], b[s]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass
        v_g0 = self.bm.verts.new(m0)
        v_g3 = self.bm.verts.new(m3 + dm3 * (0.006 * escala))
        self._asignar_pesos(v_g0, pesos)
        self._asignar_pesos(v_g3, pesos)
        for s in range(seg_g):
            sn = (s + 1) % seg_g
            try:
                f0 = self.bm.faces.new((v_g0, anillos_g[0][sn], anillos_g[0][s]))
                f0.material_index = mat_idx
                f0.smooth = True
                f1 = self.bm.faces.new((v_g3, anillos_g[-1][s], anillos_g[-1][sn]))
                f1.material_index = mat_idx
                f1.smooth = True
            except ValueError:
                pass

    def _anadir_puno_abierto(self, p_borde, dir_eje, r_ext, r_int, pesos, mat_idx, segmentos=10):
        """Remate de manga con labio doblado y abertura hueca hacia dentro (nunca cilindro tapado)."""
        d = dir_eje.normalized()
        pts = [
            p_borde - d * 0.016,
            p_borde,
            p_borde + d * 0.006,
            p_borde - d * 0.002,
            p_borde - d * 0.026,
        ]
        rads = [
            r_ext * 0.96,
            r_ext * 1.06,
            r_ext * 1.02,
            max(0.016, r_int),
            max(0.014, r_int * 0.92),
        ]
        self.anadir_tubo(
            pts, rads, [pesos] * 5,
            segmentos=segmentos, mat_idx=mat_idx,
            cerrar_inicio=False, cerrar_fin=True,
        )

    def anadir_brazo_canonico(
        self,
        j,
        lado,
        r_hombro,
        r_codo,
        r_muneca,
        mat_manga=MAT_PRENDA,
        mat_antebrazo=MAT_CUERPO,
        mat_mano=MAT_CUERPO,
        manga_corta=False,
        escala_mano=1.28,
        curva_mano=0.38,
        puño_ancho=1.0,
    ):
        """
        Brazo articulado en pose A canónica con hombro/deltoides redondeado sin esquina de caja,
        pliegues de manga en el codo (3 anillos de articulación suave), puño hueco vuelto,
        antebrazo anatómico y mano escultórica.
        """
        suf = "." + lado
        key = lado.lower()
        p_hom = j["hombro_" + key]
        p_cod = j["codo_" + key]
        p_mun = j["muneca_" + key]
        d = j["dir_" + key]
        signo_x = -1.0 if lado == "D" else 1.0

        # Curva suave en arco continuo clavícula -> hombro caído -> deltoides -> bíceps (cero esquina de percha).
        p_raiz = Vector((signo_x * abs(j["clav_" + key].x) * 0.30, 0.004, p_hom.z - 0.016))
        p_clav = j["clav_" + key].lerp(p_hom, 0.48) + Vector((0.0, 0.002, -0.004))
        p_hom_int = j["clav_" + key].lerp(p_hom, 0.80) + Vector((0.0, 0.000, -0.010))
        p_delt = p_hom + Vector((-signo_x * 0.008, 0.0, -0.022))
        p_bra_sup = p_hom.lerp(p_cod, 0.20)
        p_mid1 = p_hom.lerp(p_cod, 0.52)
        p_codo_arr = p_hom.lerp(p_cod, 0.84)
        p_codo_abj = p_cod.lerp(p_mun, 0.16)
        p_ant_lleno = p_cod.lerp(p_mun, 0.38)
        p_mid2 = p_cod.lerp(p_mun, 0.66)
        p_cuff = p_cod.lerp(p_mun, 0.87)

        sin_manga = (mat_manga == mat_antebrazo == MAT_CUERPO)

        if manga_corta:
            if sin_manga:
                pts = [p_raiz, p_clav, p_hom_int, p_delt, p_bra_sup, p_mid1, p_codo_arr, p_cod, p_codo_abj, p_ant_lleno, p_mid2, p_mun]
                rads = [
                    r_hombro * 0.68, r_hombro * 0.86, r_hombro * 0.94, (r_hombro * 0.94, r_hombro * 1.00),
                    r_hombro * 0.90, r_hombro * 0.84, r_codo * 0.90, r_codo * 0.86, r_codo * 0.88,
                    r_codo * 0.86, (r_codo + r_muneca) * 0.48, (r_muneca * 0.92, r_muneca * 1.06),
                ]
                pesos = [
                    [("Pecho", 0.88), ("Hombro" + suf, 0.12)],
                    [("Pecho", 0.62), ("Hombro" + suf, 0.38)],
                    [("Pecho", 0.28), ("Hombro" + suf, 0.54), ("Brazo" + suf, 0.18)],
                    [("Hombro" + suf, 0.36), ("Brazo" + suf, 0.64)],
                    [("Hombro" + suf, 0.12), ("Brazo" + suf, 0.88)],
                    [("Brazo" + suf, 1.0)],
                    [("Brazo" + suf, 0.80), ("Antebrazo" + suf, 0.20)],
                    [("Brazo" + suf, 0.50), ("Antebrazo" + suf, 0.50)],
                    [("Brazo" + suf, 0.20), ("Antebrazo" + suf, 0.80)],
                    [("Antebrazo" + suf, 1.0)],
                    [("Antebrazo" + suf, 0.90), ("Mano" + suf, 0.10)],
                    [("Antebrazo" + suf, 0.35), ("Mano" + suf, 0.65)],
                ]
                self.anadir_tubo(pts, rads, pesos, segmentos=10, mat_idx=mat_antebrazo)
            else:
                p_boca = p_hom.lerp(p_cod, 0.90)
                pts_m = [p_raiz, p_clav, p_hom_int, p_delt, p_bra_sup, p_mid1, p_boca]
                rads_m = [
                    r_hombro * 0.68,
                    r_hombro * 0.88,
                    r_hombro * 0.96,
                    (r_hombro * 0.96, r_hombro * 1.02),
                    r_hombro * 0.95,
                    r_hombro * 0.93,
                    r_codo * 1.24 * puño_ancho,
                ]
                pesos_m = [
                    [("Pecho", 0.88), ("Hombro" + suf, 0.12)],
                    [("Pecho", 0.62), ("Hombro" + suf, 0.38)],
                    [("Pecho", 0.28), ("Hombro" + suf, 0.54), ("Brazo" + suf, 0.18)],
                    [("Hombro" + suf, 0.36), ("Brazo" + suf, 0.64)],
                    [("Hombro" + suf, 0.12), ("Brazo" + suf, 0.88)],
                    [("Brazo" + suf, 1.0)],
                    [("Brazo" + suf, 0.74), ("Antebrazo" + suf, 0.26)],
                ]
                self.anadir_tubo(pts_m, rads_m, pesos_m, segmentos=10, mat_idx=mat_manga, cerrar_fin=False, ruido=0.0025, semilla=17)
                self._anadir_puno_abierto(
                    p_boca, d, r_codo * 1.24 * puño_ancho, r_codo * 0.86,
                    [("Brazo" + suf, 0.74), ("Antebrazo" + suf, 0.26)], mat_manga, segmentos=10,
                )

                pts_a = [p_hom.lerp(p_cod, 0.72), p_codo_arr, p_cod, p_codo_abj, p_ant_lleno, p_mid2, p_mun]
                rads_a = [
                    r_codo * 0.82,
                    r_codo * 0.85,
                    r_codo * 0.84,
                    r_codo * 0.86,
                    (r_codo * 0.86, r_codo * 0.80),
                    (r_codo * 0.66, r_codo * 0.62),
                    (r_muneca * 0.90, r_muneca * 1.05),
                ]
                pesos_a = [
                    [("Brazo" + suf, 0.90), ("Antebrazo" + suf, 0.10)],
                    [("Brazo" + suf, 0.76), ("Antebrazo" + suf, 0.24)],
                    [("Brazo" + suf, 0.50), ("Antebrazo" + suf, 0.50)],
                    [("Brazo" + suf, 0.22), ("Antebrazo" + suf, 0.78)],
                    [("Antebrazo" + suf, 1.0)],
                    [("Antebrazo" + suf, 0.90), ("Mano" + suf, 0.10)],
                    [("Antebrazo" + suf, 0.38), ("Mano" + suf, 0.62)],
                ]
                self.anadir_tubo(pts_a, rads_a, pesos_a, segmentos=9, mat_idx=mat_antebrazo)
        else:
            pts_m = [p_raiz, p_clav, p_hom_int, p_delt, p_bra_sup, p_mid1, p_codo_arr, p_cod, p_codo_abj, p_mid2, p_cuff]
            rads_m = [
                r_hombro * 0.68,
                r_hombro * 0.86,
                r_hombro * 0.94,
                (r_hombro * 0.95, r_hombro * 1.00),
                r_hombro * 0.92,
                r_hombro * 0.86,
                r_codo * 1.06,
                r_codo * 0.96,
                r_codo * 1.04,
                r_codo * 0.88,
                r_muneca * 1.24 * puño_ancho,
            ]
            pesos_m = [
                [("Pecho", 0.88), ("Hombro" + suf, 0.12)],
                [("Pecho", 0.62), ("Hombro" + suf, 0.38)],
                [("Pecho", 0.28), ("Hombro" + suf, 0.54), ("Brazo" + suf, 0.18)],
                [("Hombro" + suf, 0.36), ("Brazo" + suf, 0.64)],
                [("Hombro" + suf, 0.12), ("Brazo" + suf, 0.88)],
                [("Brazo" + suf, 1.0)],
                [("Brazo" + suf, 0.78), ("Antebrazo" + suf, 0.22)],
                [("Brazo" + suf, 0.50), ("Antebrazo" + suf, 0.50)],
                [("Brazo" + suf, 0.22), ("Antebrazo" + suf, 0.78)],
                [("Antebrazo" + suf, 1.0)],
                [("Antebrazo" + suf, 0.84), ("Mano" + suf, 0.16)],
            ]
            self.anadir_tubo(pts_m, rads_m, pesos_m, segmentos=10, mat_idx=mat_manga, cerrar_fin=False, ruido=0.0025, semilla=23)
            self._anadir_puno_abierto(
                p_cuff, d, r_muneca * 1.24 * puño_ancho, r_muneca * 0.88,
                [("Antebrazo" + suf, 0.84), ("Mano" + suf, 0.16)], mat_manga, segmentos=10,
            )

            self.anadir_tubo(
                [p_cuff - d * 0.022, p_cuff, p_mun],
                [r_muneca * 0.90, r_muneca * 0.92, (r_muneca * 0.88, r_muneca * 1.02)],
                [
                    [("Antebrazo" + suf, 0.85), ("Mano" + suf, 0.15)],
                    [("Antebrazo" + suf, 0.65), ("Mano" + suf, 0.35)],
                    [("Antebrazo" + suf, 0.35), ("Mano" + suf, 0.65)],
                ],
                segmentos=8, mat_idx=mat_antebrazo,
            )

        dir_pulgar = Vector((-signo_x * 0.15, -0.98, 0.08)).normalized()
        self.anadir_mano(
            p_mun, d, dir_pulgar, escala=escala_mano, hueso="Mano" + suf,
            mat_idx=mat_mano, curva=curva_mano, separar_indice=True,
        )

    def _anadir_puente_pelvis(self, j, r_muslo, mat_pantalon):
        """Puente discreto de cadera/pelvis entre ambos muslos para evitar huecos rígidos bajo prendas cortas."""
        if self._pelvis_creada:
            return
        self._pelvis_creada = True
        p_cad = j["cadera"]
        ax = abs(j["muslo_i"].x)
        rx_pel = max(ax + r_muslo * 0.56, 0.145)
        ry_pel = max(r_muslo * 0.92, 0.095)
        anillos = [
            {"centro": (0.0, 0.010, p_cad.z - 0.105), "rx": rx_pel * 0.72, "ry": ry_pel * 0.76, "pesos": [("Cadera", 1.0)]},
            {"centro": (0.0, 0.008, p_cad.z - 0.045), "rx": rx_pel * 0.96, "ry": ry_pel * 0.96, "pesos": [("Cadera", 1.0)]},
            {"centro": (0.0, 0.003, p_cad.z + 0.025), "rx": rx_pel * 0.92, "ry": ry_pel * 0.92, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
            {"centro": (0.0, 0.000, p_cad.z + 0.060), "rx": rx_pel * 0.80, "ry": ry_pel * 0.80, "pesos": [("Cadera", 0.55), ("Columna", 0.45)]},
        ]
        self.anadir_loft(anillos, segmentos=12, mat_idx=mat_pantalon, cerrar_abajo=True, cerrar_arriba=True, tipo="simple")

    def _anadir_calzado_apoyado(
        self,
        p_tob,
        suf,
        largo_pie,
        ancho_pie,
        altura_bota,
        r_tobillo,
        mat_bota,
        bota_acampanada=False,
    ):
        """
        Zapato o bota esculpidos con suela plana apoyada firmemente en Z = 0.004 (jamás bajo 0),
        tacón, empeine anatómico, puntera direccional y borde de caña real.
        """
        pesos_pie = [("Pie" + suf, 1.0)]
        z_base = 0.004
        h_suela = 0.015
        z_empeine_max = max(0.088, min(0.112, p_tob.z + 0.006))

        z_cana_ini = z_base + h_suela + 0.025
        z_cana_fin = max(z_cana_ini + 0.035, altura_bota)
        r_top = r_tobillo * (1.28 if bota_acampanada else 1.08)
        r_mid = r_tobillo * (1.06 if bota_acampanada else 1.02)
        pts_cana = [
            Vector((p_tob.x, p_tob.y + 0.008, z_cana_ini)),
            Vector((p_tob.x, p_tob.y + 0.004, z_cana_ini + (z_cana_fin - z_cana_ini) * 0.48)),
            Vector((p_tob.x, p_tob.y, z_cana_fin - 0.014)),
            Vector((p_tob.x, p_tob.y, z_cana_fin)),
        ]
        rads_cana = [
            (ancho_pie * 0.86, ancho_pie * 0.96),
            r_mid,
            r_top * 0.98,
            r_top * (1.08 if bota_acampanada else 1.04),
        ]
        pesos_cana = [
            [("Pie" + suf, 0.72), ("Pierna" + suf, 0.28)],
            [("Pierna" + suf, 0.88), ("Pie" + suf, 0.12)],
            [("Pierna" + suf, 0.96), ("Pie" + suf, 0.04)],
            [("Pierna" + suf, 1.0)],
        ]
        self.anadir_tubo(pts_cana, rads_cana, pesos_cana, segmentos=10, mat_idx=mat_bota)

        y_talon = p_tob.y + largo_pie * 0.30
        y_arco = p_tob.y - largo_pie * 0.06
        y_bola = p_tob.y - largo_pie * 0.42
        y_punta = p_tob.y - largo_pie * 0.72

        secciones_pie = [
            (y_talon + 0.012, z_base + 0.004, 0.054, ancho_pie * 0.62),
            (y_talon - 0.018, z_base,         0.082, ancho_pie * 0.86),
            (y_arco,          z_base + 0.003, z_empeine_max - z_base, ancho_pie * 0.82),
            (y_bola,          z_base,         0.060, ancho_pie * 0.98),
            (y_punta + 0.018, z_base + 0.003, 0.040, ancho_pie * 0.78),
            (y_punta,         z_base + 0.007, 0.022, ancho_pie * 0.44),
        ]

        perfil_d = [
            (-0.96, 0.00),
            ( 0.00, 0.00),
            ( 0.96, 0.00),
            ( 1.04, 0.22),
            ( 0.92, 0.56),
            ( 0.56, 0.90),
            ( 0.00, 1.00),
            (-0.56, 0.90),
            (-0.92, 0.56),
            (-1.04, 0.22),
        ]
        n_p = len(perfil_d)
        anillos_pie = []
        for y_s, z_piso, alto, semiancho in secciones_pie:
            ring = []
            for ux, uz in perfil_d:
                px = p_tob.x + ux * semiancho
                pz = z_piso + uz * alto
                v = self.bm.verts.new(Vector((px, y_s, pz)))
                self._asignar_pesos(v, pesos_pie)
                ring.append(v)
            anillos_pie.append(ring)

        for r in range(len(anillos_pie) - 1):
            a, b = anillos_pie[r], anillos_pie[r + 1]
            for s in range(n_p):
                sn = (s + 1) % n_p
                try:
                    f = self.bm.faces.new((a[s], b[s], b[sn], a[sn]))
                    f.material_index = mat_bota
                    f.smooth = (s >= 3 and s <= 8)
                except ValueError:
                    pass

        v_atras = self.bm.verts.new(Vector((p_tob.x, y_talon + 0.020, z_base + 0.030)))
        v_punta = self.bm.verts.new(Vector((p_tob.x, y_punta - 0.012, z_base + 0.016)))
        self._asignar_pesos(v_atras, pesos_pie)
        self._asignar_pesos(v_punta, pesos_pie)
        for s in range(n_p):
            sn = (s + 1) % n_p
            try:
                f0 = self.bm.faces.new((v_atras, anillos_pie[0][s], anillos_pie[0][sn]))
                f0.material_index = mat_bota
                f0.smooth = True
                f1 = self.bm.faces.new((v_punta, anillos_pie[-1][sn], anillos_pie[-1][s]))
                f1.material_index = mat_bota
                f1.smooth = True
            except ValueError:
                pass

    def anadir_pierna_canonica(
        self,
        j,
        lado,
        r_muslo,
        r_rodilla,
        r_tobillo,
        mat_pantalon=MAT_SECUNDARIA,
        mat_bota=MAT_OSCURO,
        largo_pie=0.20,
        ancho_pie=0.068,
        altura_bota=0.14,
        bota_acampanada=False,
    ):
        """Pierna articulada con puente de cadera, rodilla/pantorrilla esculpidas, quiebre de bajo y bota apoyada."""
        suf = "." + lado
        key = lado.lower()
        p_mus = j["muslo_" + key]
        p_rod = j["rodilla_" + key]
        p_tob = j["tobillo_" + key]

        # Registra alturas y radios reales de cadera/muslo para holgura y skinning de prendas.
        self._z_cadera_ref = j["cadera"].z
        self._z_rodilla_ref = p_rod.z
        self._ax_cadera_ref = abs(p_mus.x)
        self._r_muslo_ref = r_muslo
        self._r_rodilla_ref = r_rodilla

        if mat_pantalon != MAT_CUERPO:
            self._anadir_puente_pelvis(j, r_muslo, mat_pantalon)

        es_pierna_desnuda = (mat_pantalon == MAT_CUERPO)
        p_sup = p_mus + Vector((0.0, 0.0, 0.06))
        p_mid_m = p_mus.lerp(p_rod, 0.52) + Vector((0.0, -0.004, 0.0))
        p_rod_real = p_rod + Vector((0.0, -0.007, 0.0))
        p_fin_pant = Vector((p_tob.x, p_tob.y, max(p_tob.z + 0.02, altura_bota * 0.88)))
        p_pantorrilla = p_rod_real.lerp(p_fin_pant, 0.34) + Vector((0.0, 0.011, 0.0))
        p_tob_arr = p_rod_real.lerp(p_fin_pant, 0.78)

        if es_pierna_desnuda:
            pts = [p_sup, p_mus, p_mid_m, p_rod_real, p_pantorrilla, p_tob_arr, p_fin_pant]
            rads = [
                r_muslo * 1.06,
                r_muslo * 1.02,
                r_muslo * 0.90,
                (r_rodilla * 0.94, r_rodilla * 0.98),
                (r_rodilla * 0.92, r_rodilla * 1.04),
                r_tobillo * 1.06,
                r_tobillo * 0.96,
            ]
        else:
            pts = [p_sup, p_mus, p_mid_m, p_rod_real, p_pantorrilla, p_tob_arr, p_fin_pant]
            rads = [
                (r_muslo * 1.04, r_muslo * 1.08),
                (r_muslo * 1.00, r_muslo * 1.04),
                r_muslo * 0.92,
                (r_rodilla * 0.96, r_rodilla * 1.04),
                (r_rodilla * 0.92, r_rodilla * 0.98),
                r_tobillo * 1.05,
                r_tobillo * (1.02 if bota_acampanada else 1.14),
            ]

        pesos_p = [
            [("Cadera", 0.68), ("Muslo" + suf, 0.32)],
            [("Cadera", 0.32), ("Muslo" + suf, 0.68)],
            [("Muslo" + suf, 1.0)],
            [("Muslo" + suf, 0.50), ("Pierna" + suf, 0.50)],
            [("Pierna" + suf, 1.0)],
            [("Pierna" + suf, 0.95), ("Pie" + suf, 0.05)],
            [("Pierna" + suf, 0.85), ("Pie" + suf, 0.15)],
        ]
        self.anadir_tubo(
            pts, rads, pesos_p, segmentos=10, mat_idx=mat_pantalon,
            ruido=(0.0 if es_pierna_desnuda else 0.0025), semilla=41 if lado == "D" else 43,
        )

        self._anadir_calzado_apoyado(
            p_tob, suf, largo_pie, ancho_pie, altura_bota, r_tobillo, mat_bota, bota_acampanada=bota_acampanada,
        )

    def anadir_rostro_trazo(
        self,
        centro_cabeza,
        radios_cabeza,
        rot_cabeza=(0.0, 0.0, 0.0),
        hueso="Cabeza",
        estilo="arco",
        escala=1.0,
        perfil="medio",
        deformar_superficie=None,
        id_persona=None,
    ):
        """
        Rostro pintado con trazos sobrios de tinta (`Mat_Tinta`) asentados EXACTAMENTE sobre el
        relieve esculpido con variación determinista derivada del idPersona (SHA-256):
        dos cejas (inclinación y largo), dos ojos (separación y apertura en tinta oscura sin blanco
        ni caricatura), nariz (largo variable), boca (ancho y curva) y arrugas sutiles o bigote/barba
        recortada únicamente en personas ya definidas como mayores (`perfil="mayor"`).
        Legible tanto de cerca como a distancia de juego, sin flotar en perfil.
        """
        c = Vector(centro_cabeza)
        rx, ry, rz = radios_cabeza
        m_rot = Euler(rot_cabeza, "XYZ").to_matrix()
        pesos = [(hueso, 1.0)]
        clave_persona = resolver_id_persona(self.nombre, id_persona)
        r = _rasgos_deterministas(clave_persona)

        def proyectar(u, w, empuje=0.0028):
            u_c = max(-0.88, min(0.88, u))
            w_c = max(-0.88, min(0.88, w))
            v_elip = -math.sqrt(max(0.08, 1.0 - min(0.92, u_c * u_c + w_c * w_c)))
            lx, ly, lz = u_c * rx, v_elip * ry, w_c * rz
            if deformar_superficie is not None:
                th = math.atan2(v_elip, u_c)
                ph = math.acos(max(-1.0, min(1.0, -w_c)))
                lx, ly, lz = deformar_superficie(lx, ly, lz, th, ph)
            n_loc = Vector((u_c / max(1e-4, rx), v_elip / max(1e-4, ry), w_c / max(1e-4, rz)))
            if n_loc.length < 1e-5:
                n_loc = Vector((0.0, -1.0, 0.0))
            else:
                n_loc.normalize()
            return c + m_rot @ (Vector((lx, ly, lz)) + n_loc * empuje)

        def trazo(curva_uw, grosores, empuje=0.0028, aplast=0.44, seg=4, mat_trazo=MAT_TINTA):
            pts = [proyectar(u, w, empuje) for u, w in curva_uw]
            rads = [g * escala for g in grosores]
            self.anadir_tubo(
                pts, rads, [pesos] * len(pts),
                segmentos=seg, mat_idx=mat_trazo, aplastamiento=aplast,
                referencia=m_rot @ Vector((0.0, -1.0, 0.0)),
            )

        # Base por estilo y perfil, modulada de forma determinista por SHA-256 del idPersona.
        if estilo == "largo":
            w_ceja, arco_c, w_ojo, alto_ojo, w_boca, ancho_b = 0.215, 0.019, 0.075, 0.084, -0.370, 0.168
            curva_b = -0.004
        elif estilo == "ancho":
            w_ceja, arco_c, w_ojo, alto_ojo, w_boca, ancho_b = 0.198, 0.015, 0.066, 0.082, -0.365, 0.194
            curva_b = 0.004
        elif estilo == "anguloso":
            w_ceja, arco_c, w_ojo, alto_ojo, w_boca, ancho_b = 0.205, 0.023, 0.070, 0.080, -0.368, 0.174
            curva_b = -0.003
        else:
            w_ceja, arco_c, w_ojo, alto_ojo, w_boca, ancho_b = 0.208, 0.019, 0.072, 0.086, -0.366, 0.182
            curva_b = 0.007

        if perfil == "mayor":
            alto_ojo *= 0.88
            curva_b -= 0.004
        elif perfil == "joven":
            alto_ojo *= 1.07
            curva_b += 0.005
        elif perfil == "esbelto":
            alto_ojo *= 0.96

        # Aplicar variación individual determinista dentro de márgenes sobrios y naturales.
        w_ceja = max(0.180, min(0.242, w_ceja + r["alt_ceja"]))
        arco_c = arco_c * r["arco_ceja"]
        incl_c = r["incl_ceja"]
        largo_c = r["largo_ceja"]
        g_ceja = r["grosor_ceja"]

        u_ojo = r["sep_ojo"]
        mitad_ojo = 0.122 * r["ancho_ojo"]
        alto_ojo = max(0.056, min(0.106, alto_ojo * r["ap_ojo"]))
        incl_o = r["incl_ojo"]

        w_nariz_fin = max(-0.222, min(-0.132, -0.176 - r["largo_nariz"]))
        punta_n = r["punta_nariz"]

        w_boca = min(w_nariz_fin - 0.148, max(-0.415, w_boca + r["pos_boca"]))
        ancho_b = max(0.132, min(0.232, ancho_b * r["ancho_boca"]))
        curva_b = max(-0.022, min(0.022, curva_b + r["curva_boca"]))

        # 1. Dos cejas expresivas y legibles a distancia de juego (inclinación y largo por persona).
        u_c_in = max(0.085, u_ojo - 0.185 * largo_c)
        u_c_out = min(0.515, u_ojo + 0.175 * largo_c)
        u_c_m1 = u_c_in + (u_c_out - u_c_in) * 0.34
        u_c_m2 = u_c_in + (u_c_out - u_c_in) * 0.68
        for sx in (-1.0, 1.0):
            matiz = r["asimetria_ceja"] if sx < 0.0 else -r["asimetria_ceja"] * 0.6
            trazo(
                [
                    (sx * u_c_out, w_ceja - 0.012 + incl_c + matiz),
                    (sx * u_c_m2,  w_ceja + arco_c + incl_c * 0.45 + matiz),
                    (sx * u_c_m1,  w_ceja + arco_c * 0.72 - incl_c * 0.25 + matiz * 0.5),
                    (sx * u_c_in,  w_ceja - 0.004 - incl_c * 0.70),
                ],
                [0.0022 * g_ceja, 0.0044 * g_ceja, 0.0042 * g_ceja, 0.0024 * g_ceja],
                empuje=0.0034, aplast=0.44, seg=4,
            )

        # 2. Dos ojos sobrios y legibles en tinta: párpado superior + mirada en tinta oscura (cero blanco).
        for sx in (-1.0, 1.0):
            u_out = min(0.50, u_ojo + mitad_ojo)
            u_in = max(0.115, u_ojo - mitad_ojo * 0.94)
            u_m2 = u_in + (u_out - u_in) * 0.64
            u_m1 = u_in + (u_out - u_in) * 0.34
            trazo(
                [
                    (sx * u_out, w_ojo - 0.004 + incl_o),
                    (sx * u_m2,  w_ojo + 0.015 + incl_o * 0.35),
                    (sx * u_m1,  w_ojo + 0.013 - incl_o * 0.20),
                    (sx * u_in,  w_ojo - 0.004 - incl_o * 0.45),
                ],
                [0.0021, 0.0045, 0.0043, 0.0021],
                empuje=0.0040, aplast=0.44, seg=4,
            )
            # Mirada/iris en trazo vertical-ovalado de tinta oscura recogido bajo el párpado (reforzado para distancia de juego).
            u_iris = sx * u_ojo
            trazo(
                [
                    (u_iris, w_ojo + 0.006),
                    (u_iris, w_ojo - alto_ojo * 0.48),
                    (u_iris, w_ojo - alto_ojo),
                ],
                [0.0062, 0.0088, 0.0056],
                empuje=0.0046, aplast=0.44, seg=4,
            )

        # 3. Nariz pintada con largo propio por persona (trazo por el lateral del tabique + punta legible).
        w_n_top = min(w_ceja - 0.048, 0.148)
        w_n_m1 = w_n_top + (w_nariz_fin - w_n_top) * 0.36
        w_n_m2 = w_n_top + (w_nariz_fin - w_n_top) * 0.74
        trazo(
            [
                (-0.064, w_n_top),
                (-0.042, w_n_m1),
                (-0.026, w_n_m2),
                (-0.006, w_nariz_fin),
                ( punta_n, w_nariz_fin - 0.013),
            ],
            [0.0020, 0.0030, 0.0033, 0.0038, 0.0023],
            empuje=0.0023, aplast=0.40, seg=4,
        )

        # 4. Boca serena con ancho y curva propios (pincelada contenida legible a distancia de juego).
        trazo(
            [
                (-ancho_b, w_boca + curva_b),
                (-ancho_b * 0.34, w_boca - 0.005),
                ( ancho_b * 0.34, w_boca - 0.005),
                ( ancho_b, w_boca + curva_b),
            ],
            [0.0020, 0.0039, 0.0039, 0.0020],
            empuje=0.0030, aplast=0.42, seg=4,
        )

        # 5. Rasgos de edad SOLO en personas ya definidas como mayores (perfil == "mayor").
        if perfil == "mayor":
            tiene_barba = (
                clave_persona in MAYORES_CON_VELLO_FACIAL
                and r["estilo_vello"] == "barba"
            )
            # Arrugas sobrias en tinta fina: surcos nasolabiales suaves abiertos hacia la mejilla
            # (se omiten bajo barba completa para no recargar el tercio inferior).
            for sx in (-1.0, 1.0):
                if not tiene_barba:
                    trazo(
                        [
                            (sx * max(0.20, ancho_b + 0.03), w_nariz_fin - 0.008),
                            (sx * min(0.38, ancho_b + 0.095), (w_nariz_fin + w_boca) * 0.50 + 0.012),
                            (sx * min(0.43, ancho_b + 0.145), w_boca + 0.018),
                        ],
                        [0.0011, 0.0016, 0.0010],
                        empuje=0.0025, aplast=0.38, seg=4,
                    )
                # Leves líneas en la comisura externa del ojo (deterministas).
                if r["arruga_ojos"]:
                    u_ext = min(0.56, u_ojo + mitad_ojo + 0.025)
                    trazo(
                        [
                            (sx * u_ext, w_ojo - 0.012),
                            (sx * min(0.64, u_ext + 0.075), w_ojo - 0.042),
                        ],
                        [0.0016, 0.0012],
                        empuje=0.0026, aplast=0.38, seg=4,
                    )

            # Línea sutil en la frente solo en mayores con frente despejada (nunca sobre gafas ni gorras).
            if clave_persona in MAYORES_CON_FRENTE_DESPEJADA:
                w_fr = min(0.37, w_ceja + 0.115)
                trazo(
                    [
                        (-0.22, w_fr - 0.006),
                        ( 0.00, w_fr + 0.008),
                        ( 0.22, w_fr - 0.006),
                    ],
                    [0.0013, 0.0021, 0.0013],
                    empuje=0.0026, aplast=0.38, seg=4,
                )

            # Bigote, perilla o barba corta sobria SOLO en hombres ya mayores (en tono del cabello oscuro).
            if clave_persona in MAYORES_CON_VELLO_FACIAL:
                estilo_vello = r["estilo_vello"]
                w_big = (w_nariz_fin + w_boca) * 0.50 + 0.012
                # Bigote recortado limpio sobre el labio superior (presente en bigote, perilla y barba).
                for sx in (-1.0, 1.0):
                    trazo(
                        [
                            (sx * 0.015, w_big + 0.014),
                            (sx * (ancho_b * 0.62), w_big + 0.008),
                            (sx * min(0.34, ancho_b + 0.075), w_big - 0.042),
                        ],
                        [0.0046, 0.0064, 0.0032],
                        empuje=0.0036, aplast=0.52, seg=4, mat_trazo=MAT_OSCURO,
                    )
                if estilo_vello == "perilla":
                    # Perilla sobria ceñida al mentón.
                    trazo(
                        [
                            (-0.14, w_boca - 0.115),
                            (-0.07, w_boca - 0.245),
                            ( 0.00, w_boca - 0.285),
                            ( 0.07, w_boca - 0.245),
                            ( 0.14, w_boca - 0.115),
                        ],
                        [0.0062, 0.0105, 0.0120, 0.0105, 0.0062],
                        empuje=0.0038, aplast=0.58, seg=4, mat_trazo=MAT_OSCURO,
                    )
                elif estilo_vello == "barba":
                    # Barba corta escultórica siguiendo el arco de la mandíbula y el mentón (deja la boca despejada).
                    trazo(
                        [
                            (-0.46, w_boca + 0.040),
                            (-0.34, w_boca - 0.140),
                            (-0.15, w_boca - 0.265),
                            ( 0.00, w_boca - 0.305),
                            ( 0.15, w_boca - 0.265),
                            ( 0.34, w_boca - 0.140),
                            ( 0.46, w_boca + 0.040),
                        ],
                        [0.0054, 0.0118, 0.0150, 0.0164, 0.0150, 0.0118, 0.0054],
                        empuje=0.0040, aplast=0.60, seg=4, mat_trazo=MAT_OSCURO,
                    )

    # ---- Piezas textiles esculpidas reutilizables (solapas, bolsillos planos, cinturones, gafas huecas) ----

    def anadir_solapas_abrigo(
        self,
        z_pecho,
        z_cuello,
        ry_pecho,
        ancho=0.11,
        prof_v=0.22,
        mat_idx=MAT_PRENDA,
        mat_camisa=None,
        pesos_pecho=None,
    ):
        """
        Solapas planas dobladas de abrigo/americana (al estilo de «Is it gone»),
        siempre ligeramente orgullosas por delante del pecho (+1,5 cm) para cero interpenetración.
        """
        if pesos_pecho is None:
            pesos_pecho = [("Pecho", 0.90), ("Cuello", 0.10)]
        z_v = z_cuello - prof_v

        for sx in (-1.0, 1.0):
            pts = [
                Vector((sx * 0.018, -ry_pecho - 0.022, z_v)),
                Vector((sx * ancho * 0.88, -ry_pecho - 0.018, z_v + prof_v * 0.48)),
                Vector((sx * ancho * 1.10, -ry_pecho * 0.72 - 0.012, z_cuello - 0.010)),
                Vector((sx * ancho * 0.74,  ry_pecho * 0.48 + 0.010, z_cuello + 0.022)),
                Vector((0.0,                ry_pecho * 0.78 + 0.012, z_cuello + 0.028)),
            ]
            rads = [
                (0.022, 0.008),
                (0.044, 0.010),
                (0.040, 0.011),
                (0.032, 0.010),
                (0.028, 0.010),
            ]
            pesos_l = [
                [("Pecho", 1.0)],
                [("Pecho", 1.0)],
                pesos_pecho,
                [("Pecho", 0.55), ("Cuello", 0.45)],
                [("Pecho", 0.45), ("Cuello", 0.55)],
            ]
            self.anadir_tubo(
                pts, rads, pesos_l, segmentos=6, mat_idx=mat_idx,
                referencia=Vector((0.0, -1.0, 0.0)),
            )

        if mat_camisa is not None:
            self.anadir_tubo(
                [
                    Vector((0.0, -ry_pecho - 0.012, z_v - 0.02)),
                    Vector((0.0, -ry_pecho - 0.010, z_v + prof_v * 0.50)),
                    Vector((0.0, -ry_pecho * 0.70 - 0.008, z_cuello - 0.005)),
                ],
                [(0.030, 0.008), (0.042, 0.009), (0.032, 0.009)],
                [[("Pecho", 1.0)], [("Pecho", 1.0)], [("Pecho", 0.6), ("Cuello", 0.4)]],
                segmentos=6, mat_idx=mat_camisa, referencia=Vector((0.0, -1.0, 0.0)),
            )

    def anadir_cuello_camisa(self, z_cuello, rx_cuello, ry_cuello, mat_idx=MAT_PRENDA, abierto=True):
        """Cuello doblado de camisa o chubasquero apoyado orgullosamente sobre la línea del escote."""
        p_pesos = [("Pecho", 0.58), ("Cuello", 0.42)]
        for sx in (-1.0, 1.0):
            pts = [
                Vector((sx * (0.056 if abierto else 0.026), -ry_cuello - 0.030, z_cuello - 0.028)),
                Vector((sx * (rx_cuello * 0.98), -ry_cuello * 0.52 - 0.018, z_cuello + 0.008)),
                Vector((sx * (rx_cuello * 0.92),  ry_cuello * 0.42 + 0.018, z_cuello + 0.028)),
                Vector((0.0,                      ry_cuello * 0.84 + 0.018, z_cuello + 0.034)),
            ]
            self.anadir_tubo(
                pts,
                [(0.024, 0.009), (0.034, 0.011), (0.030, 0.011), (0.026, 0.010)],
                [p_pesos] * 4, segmentos=6, mat_idx=mat_idx, referencia=Vector((0.0, -1.0, 0.0)),
            )

    def anadir_bolsillo_plano(self, centro, ancho, alto, grosor=0.026, rot=(0.0, 0.0, 0.0), pesos=None, mat_idx=MAT_SECUNDARIA, con_solapa=True):
        """Bolsillo plano textil con solapa superior (sustituye óvalos abultados pegados al cuerpo)."""
        if pesos is None:
            pesos = [("Cadera", 0.7), ("Columna", 0.3)]
        c = Vector(centro)
        m_rot = Euler(rot, "XYZ").to_matrix()
        w = ancho * 0.5
        h = alto * 0.5
        g = grosor * 0.5
        pts = [
            c + m_rot @ Vector((0.0, -0.014, -h)),
            c + m_rot @ Vector((0.0, -0.014,  0.0)),
            c + m_rot @ Vector((0.0, -0.014,  h)),
        ]
        self.anadir_tubo(
            pts, [(w * 0.92, g), (w, g * 1.15), (w, g)],
            [pesos] * 3, segmentos=6, mat_idx=mat_idx,
            referencia=m_rot @ Vector((0.0, -1.0, 0.0)),
        )
        if con_solapa:
            p_sol = [
                c + m_rot @ Vector((0.0, -0.014 - g * 0.92, h * 0.42)),
                c + m_rot @ Vector((0.0, -0.014 - g * 0.62, h * 1.06)),
            ]
            self.anadir_tubo(
                p_sol, [(w * 1.05, g * 0.58), (w * 1.02, g * 0.58)],
                [pesos] * 2, segmentos=6, mat_idx=mat_idx,
                referencia=m_rot @ Vector((0.0, -1.0, 0.0)),
            )

    def anadir_cinturon_esculpido(self, z_cint, rx, ry, alto=0.048, pesos=None, mat_idx=MAT_OSCURO, mat_hebilla=MAT_OBJETO):
        """Cinturón plano ceñido y claramente orgulloso (+2,5 cm) para evitar Z-fighting con la prenda."""
        if pesos is None:
            pesos = [("Cadera", 0.65), ("Columna", 0.35)]
        rx_c = rx + 0.024
        ry_c = ry + 0.024
        self.anadir_loft([
            {"centro": (0.0, 0.0, z_cint - alto * 0.5), "rx": rx_c * 0.98, "ry": ry_c * 0.98, "pesos": pesos},
            {"centro": (0.0, 0.0, z_cint),              "rx": rx_c,        "ry": ry_c,        "pesos": pesos},
            {"centro": (0.0, 0.0, z_cint + alto * 0.5), "rx": rx_c * 0.98, "ry": ry_c * 0.98, "pesos": pesos},
        ], segmentos=16, mat_idx=mat_idx, cerrar_abajo=True, cerrar_arriba=True, tipo="simple")
        if mat_hebilla is not None:
            self.anadir_bolsillo_plano(
                (0.0, -ry_c - 0.008, z_cint), alto * 1.15, alto * 1.05, 0.016,
                pesos=pesos, mat_idx=mat_hebilla, con_solapa=False,
            )

    def anadir_gafas_aro(self, centro_cab, radios_cab, z_rel=0.68, y_rel=-0.92, radio_aro=0.028, mat_idx=MAT_TINTA):
        """
        Gafas de montura hueca fina apoyadas tangencialmente sobre la frente/cabello sin flotar en el aire.
        Jamás esferas sólidas oscuras sobre la cara.
        """
        c = Vector(centro_cab)
        rx, ry, rz = radios_cab
        pesos = [("Cabeza", 1.0)]
        z_g = c.z + rz * z_rel
        sep = rx * 0.40

        def punto_en_frente(lx, lz, despeje=0.011):
            u = max(-0.92, min(0.92, lx / max(1e-4, rx)))
            w = max(-0.92, min(0.92, lz / max(1e-4, rz)))
            v_sup = -math.sqrt(max(0.08, 1.0 - min(0.92, u * u + w * w)))
            # Sobre el cabello (w > 0.46) el volumen craneal sobresale un 11 % extra.
            k_pelo = 1.11 if w > 0.46 else 1.01
            return Vector((c.x + lx, c.y + v_sup * ry * k_pelo - despeje, c.z + lz))

        for sx in (-1.0, 1.0):
            pts = []
            for k in range(11):
                a = 2.0 * math.pi * k / 10.0
                lx = sx * sep + math.cos(a) * radio_aro
                lz = rz * z_rel + math.sin(a) * radio_aro * 0.78
                pts.append(punto_en_frente(lx, lz, despeje=0.010))
            self.anadir_tubo(pts, [0.0038] * len(pts), [pesos] * len(pts), segmentos=4, mat_idx=mat_idx, cerrar_inicio=False, cerrar_fin=False)

        p_izq = punto_en_frente(-sep + radio_aro * 0.85, rz * z_rel + 0.003, despeje=0.010)
        p_cen = punto_en_frente(0.0, rz * z_rel + 0.005, despeje=0.011)
        p_der = punto_en_frente( sep - radio_aro * 0.85, rz * z_rel + 0.003, despeje=0.010)
        self.anadir_tubo([p_izq, p_cen, p_der], [0.0038, 0.0038, 0.0038], [pesos] * 3, segmentos=4, mat_idx=mat_idx)

    def finalizar(self):
        """Convierte el bmesh en objeto Mesh de Blender conservando todas las ranuras de material y grupos de vértices."""
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        mesh = bpy.data.meshes.new(self.nombre)
        obj = bpy.data.objects.new(self.nombre, mesh)
        bpy.context.scene.collection.objects.link(obj)
        # Las ranuras de material deben existir en la malla ANTES de bm.to_mesh o Blender 4.2 las resetea a 0.
        asegurar_materiales(obj)
        self.bm.to_mesh(mesh)
        self.bm.free()

        for nombre_g in self.nombres_grupos:
            obj.vertex_groups.new(name=nombre_g)

        return obj


def contar_triangulos(obj):
    """Cuenta los triángulos exactos tras triangular caras poligonales."""
    return sum(max(0, len(p.vertices) - 2) for p in obj.data.polygons)


def vincular_armadura(obj_malla, arm_obj):
    """Emparenta la malla a la armadura y añade el modificador Armature."""
    obj_malla.parent = arm_obj
    mod = obj_malla.modifiers.new(name="Armature", type="ARMATURE")
    mod.object = arm_obj
    mod.use_vertex_groups = True


def _resolver_ruta_exportacion(ruta_fbx):
    """Si PS_OUT_DIR está definido en el entorno, redirige la salida preservando subcarpeta relativa a Personajes/."""
    redir = os.environ.get("PS_OUT_DIR")
    if not redir:
        return ruta_fbx
    norm = os.path.abspath(ruta_fbx)
    marcador = os.sep + "Personajes" + os.sep
    if marcador in norm:
        rel = norm.split(marcador, 1)[1]
    else:
        rel = os.path.basename(norm)
    return os.path.join(os.path.abspath(redir), rel)


def exportar_fbx(arm_obj, obj_malla, ruta_fbx, limite_triangulos=5000):
    """Verifica presupuesto de triángulos y exporta la pareja armadura + malla a FBX para Unity."""
    tris = contar_triangulos(obj_malla)
    if tris > limite_triangulos:
        raise RuntimeError(f"{obj_malla.name} supera el presupuesto: {tris} > {limite_triangulos} triángulos")

    destino = _resolver_ruta_exportacion(ruta_fbx)
    os.makedirs(os.path.dirname(os.path.abspath(destino)), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    obj_malla.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

    bpy.ops.export_scene.fbx(
        filepath=destino,
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        use_mesh_modifiers=False,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        axis_forward="-Z",
        axis_up="Y",
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=False,
        bake_anim=False,
    )
    print(f"[Port-Semblant] Exportado {destino} ({tris} triángulos)")
    return tris
