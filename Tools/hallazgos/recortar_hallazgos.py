#!/usr/bin/env python3
"""Recorta seis piezas limpias y completas a color de copias de los dibujos de Néstor
en Referencias/dibujos/ (sin tocar jamás los originales, sin marcas de Instagram
ni textos ni firmas) y los guarda en Assets/PortSemblant/Resources/Hallazgos/.

Conserva la proporción original de cada dibujo completa sobre un margen estrecho
de papel crema para que ningún pétalo, rostro, reflejo ni mano quede cortado."""

from pathlib import Path
from PIL import Image

RAIZ = Path(__file__).resolve().parents[2]
ORIGEN = RAIZ / "Referencias" / "dibujos"
DESTINO = RAIZ / "Assets" / "PortSemblant" / "Resources" / "Hallazgos"

# (archivo_origen, nombre_salida, recorte_borde_normalizado (left, top, right, bottom))
RECORTES = [
    ("ig-baile.png", "hallazgo_01.png", (0.005, 0.005, 0.995, 0.995)),
    ("ig-city-lights.png", "hallazgo_02.png", (0.005, 0.005, 0.995, 0.995)),
    ("ig-cuerpo-y-noche.png", "hallazgo_03.png", (0.005, 0.005, 0.995, 0.995)),
    ("ig-girasol.png", "hallazgo_04.png", (0.005, 0.005, 0.995, 0.985)),
    ("ig-luna-y-paraguas.png", "hallazgo_05.png", (0.005, 0.005, 0.995, 0.995)),
    ("ig-muerte-y-mano.png", "hallazgo_06.png", (0.005, 0.005, 0.995, 0.995)),
]

TAMANO = 512
MARGEN = 10
PAPEL_FONDO = (244, 239, 228)


def main() -> None:
    DESTINO.mkdir(parents=True, exist_ok=True)
    area_max = TAMANO - MARGEN * 2
    for src_name, dst_name, (l, t, r, b) in RECORTES:
        src = ORIGEN / src_name
        if not src.exists():
            raise FileNotFoundError(f"Falta dibujo de referencia: {src}")
        with Image.open(src) as im:
            im = im.convert("RGB")
            w, h = im.size
            caja = (int(w * l), int(h * t), int(w * r), int(h * b))
            limpio = im.crop(caja)
            cw, ch = limpio.size
            escala = min(area_max / cw, area_max / ch)
            nw, nh = max(1, int(round(cw * escala))), max(1, int(round(ch * escala)))
            escalado = limpio.resize((nw, nh), Image.Resampling.LANCZOS)

            lienzo = Image.new("RGB", (TAMANO, TAMANO), PAPEL_FONDO)
            ox = (TAMANO - nw) // 2
            oy = (TAMANO - nh) // 2
            lienzo.paste(escalado, (ox, oy))
            lienzo.save(DESTINO / dst_name, format="PNG", optimize=True)
            print(f"OK {dst_name} <- {src_name} ({w}x{h} -> {nw}x{nh} en {TAMANO}x{TAMANO})")


if __name__ == "__main__":
    main()
