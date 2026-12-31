<p align="center">
  <a href="https://github.com/nestorfernando3/port-semblant"><img src="docs/portada.jpg" width="100%" alt="Port-Semblant: la figura de tinta camina por el muelle gris entre los puestos que recuperaron el color"></a>
</p>

<h3 align="center">El código de Port-Semblant, un juego pintado de Néstor De León Llanos</h3>

<p align="center">
  <a href="https://github.com/nestorfernando3/port-semblant"><b>Descargar el juego</b></a> ·
  <a href="https://nestorfernando3.github.io/port-semblant/"><b>Recorrer la página</b></a>
</p>

---

<p align="center"><img src="docs/vuelve-el-color.gif" width="100%" alt="Tres lugares de la ciudad pasan del gris al color cuando su letrero vuelve a quien lo usa"></p>

Este repositorio contiene el proyecto de Unity de la versión 1.1.0 para Mac ([registro de cambios](CHANGELOG.md)): código, escenas, shaders, modelos, sonido y música, junto con los scripts que generan buena parte de los recursos.

## Abrir y compilar

Necesitas Unity **6000.3.30f1** con el módulo de compilación para Mac.

1. Clona el repositorio y añade la carpeta en Unity Hub.
2. Abre las escenas `Base`, `Muelle` y `Mercado` de `Assets/PortSemblant/Escenas`. Los demás barrios se cargan durante la partida.

Para compilar desde la terminal, con el editor cerrado:

```bash
"/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app/Contents/MacOS/Unity" -batchmode -quit -projectPath . -executeMethod PortSemblant.Edicion.Compilar.Mac -logFile compilar.log
```

La aplicación queda en `Builds/Mac/Port-Semblant.app`.

## Dónde está cada cosa

| Ruta | Contenido |
|---|---|
| `Assets/PortSemblant/Runtime` | Cámara, movimiento, figura, los cinco verbos, habitantes, sonido, menús y accesibilidad |
| `Assets/PortSemblant/Shaders` | Grisalla, pasada de tinta, impreso y el regreso del color en acuarela, acrílico y óleo |
| `Assets/PortSemblant/Escenas` | El muelle, los cinco barrios y el regreso |
| `Assets/PortSemblant/Editor` | Constructores que generan las escenas, los personajes y los materiales |
| `Assets/PortSemblant/Datos` | Los signos y los usos de cada barrio |
| `Assets/PortSemblant/Resources/Textos` | Textos en español, francés e inglés |
| `Tools` | Scripts de Python y Blender para modelos, láminas, sonido y música |
| [`CONTEXT.md`](CONTEXT.md) | Vocabulario del juego |

Las escenas se generan por código: `ConstruirEscenas.Ejecutar` las sobrescribe, así que conviene cambiar su constructor y no la escena a mano. No se incluyen los dibujos originales, por lo que `Tools/hallazgos/recortar_hallazgos.py` no puede ejecutarse aquí; sus resultados sí están en el proyecto.

## Créditos y derechos

**Idea, dirección y dibujos originales:** Néstor De León Llanos. Hecho con Unity 6.3, Blender, Krita y Rebelle, con apoyo de herramientas de inteligencia artificial.

© 2026 Néstor De León Llanos. Todos los derechos reservados: el código se publica para leerlo y estudiarlo. Para cualquier otro uso, pide permiso al autor.
