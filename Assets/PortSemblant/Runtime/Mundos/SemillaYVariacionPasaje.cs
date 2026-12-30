using System;
using UnityEngine;

namespace PortSemblant.Mundos
{
    public readonly struct HuellaReveladorDato
    {
        public readonly Vector2 PosicionXZ;
        public readonly float AnguloGrados;
        public readonly float Escala;
        public readonly bool EsImpresaSilueta;

        public HuellaReveladorDato(Vector2 posXZ, float anguloGrados, float escala, bool esImpresaSilueta)
        {
            PosicionXZ = posXZ;
            AnguloGrados = anguloGrados;
            Escala = escala;
            EsImpresaSilueta = esImpresaSilueta;
        }
    }

    public readonly struct EsconditeFotografoDato
    {
        public readonly string IdLugar;
        public readonly Vector2 PosicionXZ;
        public readonly float GiroGrados;
        public readonly Vector2[] PuntosRutaReal;

        public EsconditeFotografoDato(string idLugar, Vector2 posicionXZ, float giroGrados, Vector2[] puntosRutaReal)
        {
            IdLugar = idLugar;
            PosicionXZ = posicionXZ;
            GiroGrados = giroGrados;
            PuntosRutaReal = puntosRutaReal;
        }
    }

    /// <summary>
    /// Configuración generada por semilla para que cada partida en El Pasaje cambie:
    /// dónde está quien fotografió (5 escondites y rutas de mancha de revelador distintos),
    /// qué ruta falsa deja la Silueta, la variante del reflejo del escaparate, el puesto del atril
    /// de «Exotique» y el lado por el que la Silueta empieza a recortar el marco.
    /// </summary>
    public sealed class ConfiguracionPartidaPasaje
    {
        public int Semilla { get; }
        public int IndiceVarianteEscaparate { get; }
        public Vector2 DesplazamientoReflejoEscaparate { get; }
        public string DistraccionEscaparate { get; }
        public int IndiceVarianteTaza { get; }
        public Vector2 DesplazamientoAtrilTaza { get; }
        public LadoRecorteSilueta LadoRecorteActo2 { get; }
        public LadoRecorteSilueta LadoRecorteActo3 { get; }
        public int IndiceEsconditeFotografo { get; }
        public EsconditeFotografoDato EsconditeFotografo { get; }
        public int IndiceTrampaSilueta { get; }
        public Vector2 PosicionTrampaSiluetaXZ { get; }
        public Vector2 PosicionManchaOrigenXZ { get; }
        public HuellaReveladorDato[] HuellasReales { get; }
        public HuellaReveladorDato[] HuellasImpresasSilueta { get; }

        public ConfiguracionPartidaPasaje(
            int semilla,
            int indiceVarianteEscaparate,
            Vector2 desplazamientoReflejoEscaparate,
            string distraccionEscaparate,
            int indiceVarianteTaza,
            Vector2 desplazamientoAtrilTaza,
            LadoRecorteSilueta ladoRecorteActo2,
            LadoRecorteSilueta ladoRecorteActo3,
            int indiceEsconditeFotografo,
            EsconditeFotografoDato esconditeFotografo,
            int indiceTrampaSilueta,
            Vector2 posicionTrampaSiluetaXZ,
            Vector2 posicionManchaOrigenXZ,
            HuellaReveladorDato[] huellasReales,
            HuellaReveladorDato[] huellasImpresasSilueta)
        {
            Semilla = semilla;
            IndiceVarianteEscaparate = indiceVarianteEscaparate;
            DesplazamientoReflejoEscaparate = desplazamientoReflejoEscaparate;
            DistraccionEscaparate = distraccionEscaparate;
            IndiceVarianteTaza = indiceVarianteTaza;
            DesplazamientoAtrilTaza = desplazamientoAtrilTaza;
            LadoRecorteActo2 = ladoRecorteActo2;
            LadoRecorteActo3 = ladoRecorteActo3;
            IndiceEsconditeFotografo = indiceEsconditeFotografo;
            EsconditeFotografo = esconditeFotografo;
            IndiceTrampaSilueta = indiceTrampaSilueta;
            PosicionTrampaSiluetaXZ = posicionTrampaSiluetaXZ;
            PosicionManchaOrigenXZ = posicionManchaOrigenXZ;
            HuellasReales = huellasReales;
            HuellasImpresasSilueta = huellasImpresasSilueta;
        }
    }

    public static class SemillaYVariacionPasaje
    {
        public const int SemillaPorDefecto = 3107;
        public static readonly Vector2 PosicionTripodeRotondaXZ = new(-4.55f, 98.25f);
        public static readonly Vector2 PosicionManchaReveladorOrigenXZ = new(-3.20f, 97.40f);

        static readonly string[] DistraccionesEscaparate = { "abanico", "sombrero", "reloj" };

        static readonly Vector2[] DesplazamientosReflejo =
        {
            new(0.0f, 0.0f),
            new(0.35f, -0.55f),
            new(0.35f, 0.55f),
        };

        static readonly Vector2[] DesplazamientosAtril =
        {
            new(0.0f, 0.0f),
            new(-0.35f, 0.70f),
            new(-0.35f, -0.65f),
        };

        /// <summary>
        /// Cinco escondites reales para quien fotografió, todos dentro de zonas transitables de Pasaje.unity
        /// (sin chocar con muros ni límites).
        /// </summary>
        static readonly EsconditeFotografoDato[] Escondites =
        {
            new(
                "galeria-sur-relojes",
                new Vector2(-2.75f, 51.0f),
                68f,
                new[]
                {
                    new Vector2(-2.40f, 93.0f),
                    new Vector2(-1.60f, 84.5f),
                    new Vector2(-1.90f, 75.0f),
                    new Vector2(-2.35f, 64.5f),
                    new Vector2(-2.60f, 56.5f),
                    new Vector2(-2.75f, 51.0f),
                }),
            new(
                "galeria-sur-maniquies",
                new Vector2(2.75f, 74.5f),
                -74f,
                new[]
                {
                    new Vector2(-1.20f, 93.5f),
                    new Vector2(1.10f, 87.5f),
                    new Vector2(2.15f, 81.5f),
                    new Vector2(2.75f, 74.5f),
                }),
            new(
                "rotonda-expositor-este",
                new Vector2(5.65f, 98.8f),
                -118f,
                new[]
                {
                    new Vector2(-0.60f, 98.4f),
                    new Vector2(1.90f, 96.2f),
                    new Vector2(4.10f, 97.4f),
                    new Vector2(5.65f, 98.8f),
                }),
            new(
                "galeria-norte-ventanal",
                new Vector2(-2.75f, 114.8f),
                78f,
                new[]
                {
                    new Vector2(-2.10f, 102.2f),
                    new Vector2(-1.95f, 107.8f),
                    new Vector2(-2.55f, 111.6f),
                    new Vector2(-2.75f, 114.8f),
                }),
            new(
                "galeria-norte-mirador",
                new Vector2(3.10f, 121.2f),
                -82f,
                new[]
                {
                    new Vector2(-0.80f, 102.6f),
                    new Vector2(1.25f, 108.8f),
                    new Vector2(2.35f, 115.4f),
                    new Vector2(3.10f, 121.2f),
                }),
        };

        public static int CantidadEscondites => Escondites.Length;

        public static int NormalizarSemilla(int semilla) => semilla == 0 ? SemillaPorDefecto : semilla;

        public static ConfiguracionPartidaPasaje Generar(int semillaEntrada)
        {
            int semilla = NormalizarSemilla(semillaEntrada);
            var rng = new GeneradorDeterminista(semilla);

            int varEsc = rng.SiguienteEnRango(0, DesplazamientosReflejo.Length);
            int varTaza = rng.SiguienteEnRango(0, DesplazamientosAtril.Length);
            LadoRecorteSilueta lado2 = rng.SiguienteEnRango(0, 2) == 0
                ? LadoRecorteSilueta.Izquierda
                : LadoRecorteSilueta.Derecha;
            LadoRecorteSilueta lado3 = rng.SiguienteEnRango(0, 2) == 0
                ? LadoRecorteSilueta.Derecha
                : LadoRecorteSilueta.Izquierda;

            int idxEscondite = rng.SiguienteEnRango(0, Escondites.Length);
            // La ruta falsa de la Silueta siempre apunta a un escondite distinto del real.
            int desplazamientoTrampa = rng.SiguienteEnRango(1, Escondites.Length);
            int idxTrampa = (idxEscondite + desplazamientoTrampa) % Escondites.Length;

            EsconditeFotografoDato real = Escondites[idxEscondite];
            EsconditeFotografoDato trampa = Escondites[idxTrampa];

            HuellaReveladorDato[] huellasReales = ConstruirHuellasReales(
                PosicionManchaReveladorOrigenXZ, real.PuntosRutaReal, ref rng);
            HuellaReveladorDato[] huellasFalsas = ConstruirHuellasImpresas(
                PosicionManchaReveladorOrigenXZ, trampa.PuntosRutaReal);

            return new ConfiguracionPartidaPasaje(
                semilla,
                varEsc,
                DesplazamientosReflejo[varEsc],
                DistraccionesEscaparate[varEsc],
                varTaza,
                DesplazamientosAtril[varTaza],
                lado2,
                lado3,
                idxEscondite,
                real,
                idxTrampa,
                trampa.PosicionXZ,
                PosicionManchaReveladorOrigenXZ,
                huellasReales,
                huellasFalsas);
        }

        /// <summary>
        /// Huellas de persona: paso ligeramente irregular, ángulo y tamaño variables, pequeñas desviaciones orgánicas.
        /// </summary>
        static HuellaReveladorDato[] ConstruirHuellasReales(
            Vector2 origen, Vector2[] waypoints, ref GeneradorDeterminista rng)
        {
            var lista = new System.Collections.Generic.List<HuellaReveladorDato>(32);
            Vector2 actual = origen;
            int pasoIndice = 0;

            for (int w = 0; w < waypoints.Length; w++)
            {
                Vector2 destino = waypoints[w];
                Vector2 delta = destino - actual;
                float dist = delta.magnitude;
                if (dist < 0.25f) continue;

                Vector2 dir = delta / dist;
                Vector2 perp = new(-dir.y, dir.x);
                float avanzado = 0.85f;
                while (avanzado < dist - 0.35f)
                {
                    float ladoPie = (pasoIndice % 2 == 0) ? -1f : 1f;
                    float desvioLat = ladoPie * (0.14f + rng.SiguienteFloat() * 0.14f);
                    Vector2 pos = actual + dir * avanzado + perp * desvioLat;
                    float angBase = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                    float variacionAng = (rng.SiguienteFloat() - 0.5f) * 28f;
                    float escala = 0.78f + rng.SiguienteFloat() * 0.44f;
                    lista.Add(new HuellaReveladorDato(pos, angBase + variacionAng, escala, esImpresaSilueta: false));
                    // Paso humano variable (1,45 m a 2,15 m).
                    avanzado += 1.45f + rng.SiguienteFloat() * 0.70f;
                    pasoIndice++;
                }

                actual = destino;
            }

            if (waypoints.Length > 0)
            {
                Vector2 fin = waypoints[waypoints.Length - 1];
                lista.Add(new HuellaReveladorDato(fin, 14f, 1.08f, esImpresaSilueta: false));
            }

            return lista.ToArray();
        }

        /// <summary>
        /// Huellas impresas de la Silueta: todas rigurosamente idénticas en espaciado (1,80 m exactos),
        /// escala (1,00 exacta) y sin desviación lateral, para que quien juega las distinga mirando.
        /// </summary>
        static HuellaReveladorDato[] ConstruirHuellasImpresas(Vector2 origen, Vector2[] waypoints)
        {
            var lista = new System.Collections.Generic.List<HuellaReveladorDato>(24);
            Vector2 actual = origen;
            const float pasoExacto = 1.80f;

            for (int w = 0; w < waypoints.Length; w++)
            {
                Vector2 destino = waypoints[w];
                Vector2 delta = destino - actual;
                float dist = delta.magnitude;
                if (dist < 0.25f) continue;

                Vector2 dir = delta / dist;
                float angExacto = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                for (float d = 1.10f; d < dist - 0.30f; d += pasoExacto)
                {
                    lista.Add(new HuellaReveladorDato(actual + dir * d, angExacto, 1.0f, esImpresaSilueta: true));
                }
                actual = destino;
            }

            if (waypoints.Length > 0)
            {
                lista.Add(new HuellaReveladorDato(waypoints[waypoints.Length - 1], 0f, 1.0f, esImpresaSilueta: true));
            }

            return lista.ToArray();
        }

        struct GeneradorDeterminista
        {
            uint estado;

            public GeneradorDeterminista(int semilla)
            {
                unchecked
                {
                    estado = (uint)semilla * 747796405u + 2891336453u;
                    if (estado == 0u) estado = 0x9E3779B9u;
                }
            }

            public uint Siguiente()
            {
                uint x = estado;
                x ^= x << 13;
                x ^= x >> 17;
                x ^= x << 5;
                estado = x;
                return x;
            }

            public int SiguienteEnRango(int minInclusivo, int maxExclusivo)
            {
                if (maxExclusivo <= minInclusivo) return minInclusivo;
                uint rango = (uint)(maxExclusivo - minInclusivo);
                return minInclusivo + (int)(Siguiente() % rango);
            }

            public float SiguienteFloat() => (Siguiente() & 0x00FFFFFFu) / 16777216f;
        }
    }
}
