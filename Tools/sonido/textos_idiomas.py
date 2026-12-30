#!/usr/bin/env python3
"""Validación e incorporación de TEXTOS-<equipo>.json en los tres idiomas (es, fr, en).

Reglas aplicadas (AGENTS.md, CONTEXT.md y docs/agents/version-integrada.md):
  - Paridad exacta de claves entre es.json, fr.json y en.json (sin duplicados ni vacíos).
  - Paridad de marcadores de formato ({0}, {1}, ...).
  - Cero flechas y cero datos personales/URLs.
  - Conservación obligatoria de la nota interna de revisión humana en fr.json (nunca en valores visibles).
  - Respeto de nombres propios no traducibles (Port-Semblant, Le Catalogue / du Catalogue).
  - Revisión de vocabulario estricto de CONTEXT.md y detección de tono imperativo en textos entrantes.

Uso:
  python3 Tools/sonido/textos_idiomas.py --validar
  python3 Tools/sonido/textos_idiomas.py --buscar-talleres
  python3 Tools/sonido/textos_idiomas.py --revisar ../int-20-almacenes/TEXTOS-almacenes.json
  python3 Tools/sonido/textos_idiomas.py --incorporar ../int-20-almacenes/TEXTOS-almacenes.json
"""

from __future__ import annotations

import argparse
import glob
import json
import os
import re
import sys
from typing import Any

RAIZ_SCRIPT = os.path.dirname(os.path.abspath(__file__))
RAIZ_REPO = os.path.abspath(os.path.join(RAIZ_SCRIPT, "..", ".."))
CARPETA_TEXTOS = os.path.join(RAIZ_REPO, "Assets", "PortSemblant", "Resources", "Textos")
IDIOMAS = ("es", "fr", "en")

FLECHAS_PROHIBIDAS = ("→", "←", "↑", "↓", "->", "<-", "=>", "▸", "◂", "▶", "◀", "↔", "⇒", "⇐")
DATOS_PROHIBIDOS = ("@", "/Users/", "http://", "https://")

# Términos explícitamente desaconsejados por CONTEXT.md en español.
VOCABULARIO_EVITAR_ES: list[tuple[str, str]] = [
    (r"\bsigno verdadero\b", "Usar «signo original» o «signo rehecho» (CONTEXT.md)"),
    (r"\bverdad perdida\b", "Evitar «verdad perdida» (CONTEXT.md)"),
    (r"\bsigno restaurado\b", "Usar «signo rehecho» (CONTEXT.md)"),
    (r"\bcoleccionable\b", "Evitar «coleccionable» (CONTEXT.md)"),
    (r"\bcorrupci[oó]n\b", "Usar «cooptación» (CONTEXT.md)"),
    (r"\binfecci[oó]n\b", "Usar «cooptación» (CONTEXT.md)"),
    (r"\bcolor falso\b", "Usar «color impreso» (CONTEXT.md)"),
    (r"\bcolor malo\b", "Usar «color impreso» (CONTEXT.md)"),
    (r"\bvillan[oa]\b", "Usar «Le Catalogue» o «Silueta» (CONTEXT.md)"),
    (r"\benemig[oa]\b", "Usar «Le Catalogue» o «Silueta» (CONTEXT.md)"),
    (r"\bhechizo\b", "Usar «pose» (CONTEXT.md)"),
    (r"\btrance\b", "Usar «pose» (CONTEXT.md)"),
    (r"\bnivel\b", "Usar «mundo» o «barrio» (CONTEXT.md)"),
    (r"\bhabilidad\b", "Usar «verbo» (CONTEXT.md)"),
    (r"\bh[eé]roe\b", "Usar «figura» (CONTEXT.md)"),
    (r"\bavatar\b", "Usar «figura» (CONTEXT.md)"),
    (r"\bprotagonista\b", "Usar «figura» (CONTEXT.md)"),
    (r"\bbarranquilla\b", "Usar «Port-Semblant» o «La Otra Orilla» (CONTEXT.md)"),
    (r"\bpar[ií]s\b", "Usar «Port-Semblant» o «La Otra Orilla» (CONTEXT.md)"),
    (r"\bmacondo\b", "Usar «Port-Semblant» o «La Otra Orilla» (CONTEXT.md)"),
    (r"\bblanco y negro\b", "Usar «grisalla» (CONTEXT.md)"),
    (r"\bdesaturad[oa]\b", "Usar «grisalla» (CONTEXT.md)"),
    (r"\bcastigo\b", "Usar «absorción» si habla de respuesta del simulacro (CONTEXT.md)"),
    (r"\bderrota\b", "Evitar «derrota» (CONTEXT.md)"),
]

# Patrón orientativo para avisar (no bloquear) cuando un rumor/tarjeta suena a orden directa.
IMPERATIVO_AVISO_ES = re.compile(
    r"^\s*(pulsa|presiona|haz clic|ve hacia|ve al|camina hacia|busca el|sigue el|tira de|bebe |enmarca |invita a|suelta )",
    re.IGNORECASE,
)

MARCADORES_RE = re.compile(r"\{(\d+)\}")


def _cargar_idioma(idioma: str) -> dict[str, Any]:
    ruta = os.path.join(CARPETA_TEXTOS, f"{idioma}.json")
    with open(ruta, "r", encoding="utf-8") as f:
        return json.load(f)


def _normalizar_tipografia_fr(texto: str) -> str:
    """Ajusta apóstrofo tipográfico y espacios finos antes de : ; ? ! para coherencia con fr.json."""
    t = texto.replace("'", "’")
    t = re.sub(r" (?=[:;?!])", "\u00a0", t)
    return t


def _guardar_idioma(idioma: str, datos: dict[str, Any]) -> None:
    ruta = os.path.join(CARPETA_TEXTOS, f"{idioma}.json")
    lineas = [
        "{",
        f'  "idioma": {json.dumps(datos["idioma"], ensure_ascii=False)},',
        f'  "nombrePropio": {json.dumps(datos["nombrePropio"], ensure_ascii=False)},',
        f'  "notaInterna": {json.dumps(datos.get("notaInterna", ""), ensure_ascii=False)},',
        '  "entradas": [',
    ]
    entradas = datos["entradas"]
    for idx, entrada in enumerate(entradas):
        coma = "," if idx < len(entradas) - 1 else ""
        c = json.dumps(entrada["clave"], ensure_ascii=False)
        v = json.dumps(entrada["valor"], ensure_ascii=False)
        # Preserva \u00a0 explícito en francés para legibilidad en diffs, como el archivo original.
        if idioma == "fr":
            v = v.replace("\u00a0", "\\u00a0")
        lineas.append(f'    {{ "clave": {c}, "valor": {v} }}{coma}')
    lineas.append("  ]")
    lineas.append("}")
    with open(ruta, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lineas) + "\n")


def _validar_valor(clave: str, idioma: str, valor: Any, errores: list[str]) -> None:
    if not isinstance(valor, str) or not valor.strip():
        errores.append(f"[{idioma}] '{clave}': valor vacío o no es cadena.")
        return
    for flecha in FLECHAS_PROHIBIDAS:
        if flecha in valor:
            errores.append(f"[{idioma}] '{clave}': contiene flecha prohibida '{flecha}'.")
    for dato in DATOS_PROHIBIDOS:
        if dato in valor:
            errores.append(f"[{idioma}] '{clave}': contiene dato personal/URL prohibido '{dato}'.")


def _validar_triplete(
    clave: str,
    es: str,
    fr: str,
    en: str,
    errores: list[str],
    avisos: list[str],
    estricto_vocabulario: bool = False,
) -> None:
    for idioma, val in (("es", es), ("fr", fr), ("en", en)):
        _validar_valor(clave, idioma, val, errores)
    if not all(isinstance(v, str) and v.strip() for v in (es, fr, en)):
        return

    m_es = sorted(set(MARCADORES_RE.findall(es)))
    m_fr = sorted(set(MARCADORES_RE.findall(fr)))
    m_en = sorted(set(MARCADORES_RE.findall(en)))
    if m_es != m_fr or m_es != m_en:
        errores.append(
            f"'{clave}': marcadores de formato distintos (es={m_es}, fr={m_fr}, en={m_en})."
        )

    # Nombres propios no traducibles.
    if "Port-Semblant" in es:
        if "Port-Semblant" not in fr:
            errores.append(f"[fr] '{clave}': debe conservar 'Port-Semblant' sin traducir.")
        if "Port-Semblant" not in en:
            errores.append(f"[en] '{clave}': debe conservar 'Port-Semblant' sin traducir.")
    if "PORT-SEMBLANT" in es:
        if "PORT-SEMBLANT" not in fr or "PORT-SEMBLANT" not in en:
            errores.append(f"'{clave}': debe conservar 'PORT-SEMBLANT' sin traducir.")
    if "Le Catalogue" in es:
        if "Catalogue" not in fr:
            errores.append(f"[fr] '{clave}': debe conservar 'Le Catalogue' (o 'du Catalogue').")
        if "Le Catalogue" not in en:
            errores.append(f"[en] '{clave}': debe conservar 'Le Catalogue' sin traducir.")

    # Vocabulario de CONTEXT.md sobre textos en español.
    for patron, motivo in VOCABULARIO_EVITAR_ES:
        if re.search(patron, es, re.IGNORECASE):
            destino = errores if estricto_vocabulario else avisos
            destino.append(f"[es] '{clave}': vocabulario prohibido ({motivo}) -> {es!r}")

    # Brevedad y tono (solo avisos orientativos en entradas nuevas).
    if estricto_vocabulario:
        if len(es) > 150:
            avisos.append(f"[es] '{clave}': texto largo ({len(es)} caracteres); revisar brevedad.")
        if not clave.startswith(("guia.", "ayuda.", "controles.", "opciones.", "mercado.ayuda.ind.")):
            if IMPERATIVO_AVISO_ES.search(es):
                avisos.append(
                    f"[es] '{clave}': suena a instrucción («qué hacer») en lugar de «qué pasa» -> {es!r}"
                )


def validar_archivos_del_juego() -> tuple[list[str], list[str]]:
    errores: list[str] = []
    avisos: list[str] = []
    tablas: dict[str, dict[str, str]] = {}
    archivos: dict[str, dict[str, Any]] = {}

    for idioma in IDIOMAS:
        datos = _cargar_idioma(idioma)
        archivos[idioma] = datos
        if datos.get("idioma") != idioma:
            errores.append(f"[{idioma}] campo 'idioma' incorrecto: {datos.get('idioma')!r}")
        entradas = datos.get("entradas")
        if not isinstance(entradas, list) or len(entradas) < 50:
            errores.append(f"[{idioma}] 'entradas' inválido o incompleto.")
            continue
        tabla: dict[str, str] = {}
        for idx, item in enumerate(entradas):
            clave = item.get("clave") if isinstance(item, dict) else None
            valor = item.get("valor") if isinstance(item, dict) else None
            if not isinstance(clave, str) or not clave.strip():
                errores.append(f"[{idioma}] entrada #{idx} con clave vacía.")
                continue
            if clave in tabla:
                errores.append(f"[{idioma}] clave duplicada: '{clave}'.")
                continue
            tabla[clave] = valor
        tablas[idioma] = tabla

    if set(tablas.keys()) == set(IDIOMAS):
        claves_es = set(tablas["es"].keys())
        for idioma in ("fr", "en"):
            faltan = sorted(claves_es - set(tablas[idioma].keys()))
            sobran = sorted(set(tablas[idioma].keys()) - claves_es)
            if faltan:
                errores.append(f"[{idioma}] faltan {len(faltan)} claves respecto a es: {faltan[:10]}")
            if sobran:
                errores.append(f"[{idioma}] sobran {len(sobran)} claves respecto a es: {sobran[:10]}")

        comunes = sorted(claves_es & set(tablas["fr"].keys()) & set(tablas["en"].keys()))
        for clave in comunes:
            _validar_triplete(
                clave,
                tablas["es"][clave],
                tablas["fr"][clave],
                tablas["en"][clave],
                errores,
                avisos,
                estricto_vocabulario=False,
            )

    nota_fr = archivos.get("fr", {}).get("notaInterna", "")
    if not isinstance(nota_fr, str) or not nota_fr.strip():
        errores.append("[fr] falta 'notaInterna' de revisión humana pendiente.")
    else:
        for clave, val in tablas.get("fr", {}).items():
            if isinstance(val, str) and nota_fr in val:
                errores.append(f"[fr] '{clave}': expone la nota interna en texto visible.")

    return errores, avisos


def cargar_paquete_equipo(ruta: str) -> list[dict[str, str]]:
    """Admite lista de {clave, es, fr, en}, objeto {entradas/textos: [...]} o mapa {clave: {es, fr, en}}."""
    with open(ruta, "r", encoding="utf-8") as f:
        crudo = json.load(f)

    filas: list[dict[str, str]] = []
    if isinstance(crudo, list):
        lista = crudo
    elif isinstance(crudo, dict):
        if isinstance(crudo.get("entradas"), list):
            lista = crudo["entradas"]
        elif isinstance(crudo.get("textos"), list):
            lista = crudo["textos"]
        elif isinstance(crudo.get("claves"), dict):
            lista = [
                {"clave": k, "es": v.get("es", ""), "fr": v.get("fr", ""), "en": v.get("en", "")}
                for k, v in crudo["claves"].items()
                if isinstance(v, dict)
            ]
        else:
            lista = []
            for k, v in crudo.items():
                if isinstance(v, dict) and any(lang in v for lang in IDIOMAS):
                    lista.append({"clave": k, "es": v.get("es", ""), "fr": v.get("fr", ""), "en": v.get("en", "")})
    else:
        raise ValueError(f"Formato no reconocido en {ruta}")

    for idx, item in enumerate(lista):
        if not isinstance(item, dict):
            raise ValueError(f"Entrada #{idx} inválida en {ruta}")
        clave = item.get("clave") or item.get("key") or ""
        filas.append(
            {
                "clave": str(clave).strip(),
                "es": item.get("es", ""),
                "fr": item.get("fr", ""),
                "en": item.get("en", ""),
            }
        )
    return filas


def revisar_paquetes(rutas: list[str]) -> tuple[list[dict[str, str]], list[str], list[str]]:
    errores: list[str] = []
    avisos: list[str] = []
    combinadas: list[dict[str, str]] = []
    vistas: dict[str, str] = {}

    for ruta in rutas:
        filas = cargar_paquete_equipo(ruta)
        if not filas:
            avisos.append(f"{ruta}: sin entradas.")
            continue
        for fila in filas:
            clave = fila["clave"]
            if not clave:
                errores.append(f"{ruta}: entrada con clave vacía.")
                continue
            if clave in vistas:
                errores.append(f"{ruta}: clave '{clave}' duplicada (ya estaba en {vistas[clave]}).")
                continue
            vistas[clave] = ruta
            _validar_triplete(
                clave,
                fila["es"],
                fila["fr"],
                fila["en"],
                errores,
                avisos,
                estricto_vocabulario=True,
            )
            combinadas.append(fila)

    return combinadas, errores, avisos


def incorporar_paquetes(rutas: list[str], permitir_actualizar: bool = False) -> int:
    filas, errores, avisos = revisar_paquetes(rutas)
    for av in avisos:
        print(f"AVISO: {av}")
    if errores:
        for err in errores:
            print(f"ERROR: {err}", file=sys.stderr)
        return 1

    datos = {idioma: _cargar_idioma(idioma) for idioma in IDIOMAS}
    indices = {
        idioma: {e["clave"]: i for i, e in enumerate(datos[idioma]["entradas"])}
        for idioma in IDIOMAS
    }

    agregadas = 0
    actualizadas = 0
    for fila in filas:
        clave = fila["clave"]
        existe = clave in indices["es"]
        if existe and not permitir_actualizar:
            print(
                f"ERROR: la clave '{clave}' ya existe; usa --permitir-actualizar si deseas reemplazarla.",
                file=sys.stderr,
            )
            return 1
        for idioma in IDIOMAS:
            valor = _normalizar_tipografia_fr(fila[idioma]) if idioma == "fr" else fila[idioma]
            if existe:
                idx = indices[idioma][clave]
                datos[idioma]["entradas"][idx]["valor"] = valor
            else:
                datos[idioma]["entradas"].append({"clave": clave, "valor": valor})
                indices[idioma][clave] = len(datos[idioma]["entradas"]) - 1
        if existe:
            actualizadas += 1
        else:
            agregadas += 1

    for idioma in IDIOMAS:
        _guardar_idioma(idioma, datos[idioma])

    errores_post, _ = validar_archivos_del_juego()
    if errores_post:
        for err in errores_post:
            print(f"ERROR POST-INCORPORACIÓN: {err}", file=sys.stderr)
        return 1

    print(
        f"Incorporación completada: +{agregadas} claves nuevas, {actualizadas} actualizadas. "
        f"Total por idioma: {len(datos['es']['entradas'])}."
    )
    return 0


def buscar_en_talleres() -> list[str]:
    talleres = os.path.abspath(os.path.join(RAIZ_REPO, ".."))
    patron = os.path.join(talleres, "int-*", "TEXTOS-*.json")
    propios: list[str] = []
    for ruta in sorted(glob.glob(patron)):
        carpeta = os.path.basename(os.path.dirname(ruta))
        archivo = os.path.basename(ruta)
        # int-20-almacenes -> almacenes; ignora copias heredadas tras merge (p. ej. TEXTOS-plataforma.json).
        partes = carpeta.split("-", 2)
        equipo_carpeta = partes[2] if len(partes) == 3 else carpeta
        equipo_archivo = archivo[len("TEXTOS-") : -len(".json")]
        if equipo_archivo == equipo_carpeta:
            propios.append(ruta)
    return propios


def main() -> int:
    parser = argparse.ArgumentParser(description="Valida e incorpora textos en es/fr/en.")
    parser.add_argument("--validar", action="store_true", help="Valida es.json, fr.json y en.json.")
    parser.add_argument("--buscar-talleres", action="store_true", help="Lista TEXTOS-*.json publicados en .talleres.")
    parser.add_argument("--revisar", nargs="+", metavar="ARCHIVO", help="Valida uno o varios TEXTOS-*.json sin escribir.")
    parser.add_argument("--incorporar", nargs="+", metavar="ARCHIVO", help="Valida e incorpora TEXTOS-*.json a es/fr/en.")
    parser.add_argument("--permitir-actualizar", action="store_true", help="Permite sobrescribir claves existentes.")
    args = parser.parse_args()

    if not any([args.validar, args.buscar_talleres, args.revisar, args.incorporar]):
        args.validar = True

    codigo = 0
    if args.buscar_talleres:
        hallados = buscar_en_talleres()
        if not hallados:
            print("No hay archivos TEXTOS-*.json publicados aún en .talleres/int-*/.")
        else:
            for h in hallados:
                print(h)

    if args.revisar:
        filas, errores, avisos = revisar_paquetes(args.revisar)
        for av in avisos:
            print(f"AVISO: {av}")
        for err in errores:
            print(f"ERROR: {err}", file=sys.stderr)
        print(f"Revisadas {len(filas)} claves ({len(errores)} errores, {len(avisos)} avisos).")
        if errores:
            codigo = 1

    if args.incorporar:
        r = incorporar_paquetes(args.incorporar, permitir_actualizar=args.permitir_actualizar)
        if r != 0:
            return r

    if args.validar:
        errores, avisos = validar_archivos_del_juego()
        for err in errores:
            print(f"ERROR: {err}", file=sys.stderr)
        print(
            f"Validación es/fr/en: {len(errores)} errores, {len(avisos)} avisos informativos en textos previos."
        )
        if errores:
            codigo = 1

    return codigo


if __name__ == "__main__":
    raise SystemExit(main())
