using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Mundo2
{
    /// <summary>
    /// Distribución generada por semilla para una partida de los Almacenes del muelle:
    /// varía qué caja lleva qué mancha, hacia qué rincón camina cada rastro humano,
    /// qué ramas impresas coloca la Silueta y la fase de carretillas y grúas.
    /// </summary>
    public sealed class DistribucionPartidaAlmacenes
    {
        public int Semilla { get; }
        public Vector3 PosicionSacoCafe { get; }
        public IReadOnlyList<FuenteDeManchaAlmacenes> Fuentes { get; }
        public IReadOnlyList<RamaDeRastro> Ramas { get; }
        public IReadOnlyList<ObstaculoMovilAlmacenes> Obstaculos { get; }

        public DistribucionPartidaAlmacenes(
            int semilla,
            Vector3 posicionSacoCafe,
            List<FuenteDeManchaAlmacenes> fuentes,
            List<RamaDeRastro> ramas,
            List<ObstaculoMovilAlmacenes> obstaculos)
        {
            Semilla = semilla;
            PosicionSacoCafe = posicionSacoCafe;
            Fuentes = fuentes;
            Ramas = ramas;
            Obstaculos = obstaculos;
        }

        public FuenteDeManchaAlmacenes BuscarFuente(TipoRastroAlmacenes rastro)
        {
            for (int i = 0; i < Fuentes.Count; i++)
                if (Fuentes[i].TipoRastro == rastro)
                    return Fuentes[i];
            return null;
        }

        public void RecogerRamasDe(TipoRastroAlmacenes rastro, List<RamaDeRastro> destino)
        {
            destino.Clear();
            for (int i = 0; i < Ramas.Count; i++)
                if (Ramas[i].TipoRastro == rastro)
                    destino.Add(Ramas[i]);
        }

        public RamaDeRastro BuscarRamaPorId(string idRama)
        {
            for (int i = 0; i < Ramas.Count; i++)
                if (string.Equals(Ramas[i].IdRama, idRama, StringComparison.Ordinal))
                    return Ramas[i];
            return null;
        }

        public RamaDeRastro BuscarRamaHumana(TipoRastroAlmacenes rastro)
        {
            for (int i = 0; i < Ramas.Count; i++)
                if (Ramas[i].TipoRastro == rastro && Ramas[i].Origen == OrigenHuella.Persona)
                    return Ramas[i];
            return null;
        }
    }

    /// <summary>
    /// Genera de forma determinista por semilla las fuentes de manchas, las ramas humanas variadas,
    /// las ramas impresas idénticas de la Silueta y el tránsito de carretillas y grúas dentro de
    /// las áreas caminables reales de <c>Almacenes.unity</c>.
    /// </summary>
    public static class GeneradorRastrosAlmacenes
    {
        public static readonly Vector3 PosicionSacoCafeMundo = new(41.4f, 0f, 68.2f);
        public static readonly Vector3 PosicionUmbralPinturaMundo = new(2.0f, 0f, 31.8f);
        public static readonly Vector3 PosicionFuenteCafeCultiva = new(38.9f, 0f, 66.2f);
        public static readonly Vector3 PosicionFuenteCafeCarga = new(44.2f, 0f, 66.2f);
        public static readonly Vector3 PosicionFuenteHielo = new(8.0f, 0f, 62.4f);

        static readonly Vector3[] RanurasCajasMuelle =
        {
            new(24.4f, 0f, 31.4f),
            new(28.4f, 0f, 31.4f),
            new(32.6f, 0f, 31.4f),
        };

        struct PlantillaRuta
        {
            public string IdDestino;
            public string ClaveLugar;
            public Vector3[] Puntos;
        }

        // Acto 1 (Enseñar): pintura fresca sobre el muelle oeste, siempre segura y caminable.
        static readonly PlantillaRuta[] RutasUmbralPintura =
        {
            new()
            {
                IdDestino = "zapatos-muelle-este",
                ClaveLugar = "almacenes.lugar.muelle_oeste",
                Puntos = new[]
                {
                    new Vector3(2.0f, 0f, 31.8f),
                    new Vector3(5.2f, 0f, 30.6f),
                    new Vector3(8.4f, 0f, 31.6f),
                    new Vector3(11.6f, 0f, 30.2f),
                },
            },
            new()
            {
                IdDestino = "zapatos-muelle-sur",
                ClaveLugar = "almacenes.lugar.orilla_canal",
                Puntos = new[]
                {
                    new Vector3(2.0f, 0f, 31.8f),
                    new Vector3(0.4f, 0f, 28.4f),
                    new Vector3(-3.8f, 0f, 26.8f),
                    new Vector3(-7.4f, 0f, 28.4f),
                },
            },
            new()
            {
                IdDestino = "zapatos-muelle-centro",
                ClaveLugar = "almacenes.lugar.voladizo_oeste",
                Puntos = new[]
                {
                    new Vector3(2.0f, 0f, 31.8f),
                    new Vector3(6.0f, 0f, 27.6f),
                    new Vector3(11.4f, 0f, 26.4f),
                    new Vector3(15.2f, 0f, 28.8f),
                },
            },
        };

        // Acto 2 (Torcer): seis destinos reales posibles para melaza, sal y tierra roja (cambia en cada partida).
        static readonly PlantillaRuta[] DestinosRealesCajas =
        {
            new()
            {
                IdDestino = "origen-muelle-canal-oeste",
                ClaveLugar = "almacenes.lugar.bolardos_canal",
                Puntos = new[]
                {
                    new Vector3(24.0f, 0f, 28.2f),
                    new Vector3(19.0f, 0f, 26.4f),
                    new Vector3(14.2f, 0f, 25.8f),
                },
            },
            new()
            {
                IdDestino = "origen-muelle-estiba-este",
                ClaveLugar = "almacenes.lugar.voladizo_este",
                Puntos = new[]
                {
                    new Vector3(36.2f, 0f, 30.2f),
                    new Vector3(40.8f, 0f, 30.8f),
                    new Vector3(44.2f, 0f, 31.2f),
                },
            },
            new()
            {
                IdDestino = "origen-paso-porton-sur",
                ClaveLugar = "almacenes.lugar.paso_naves",
                Puntos = new[]
                {
                    new Vector3(38.6f, 0f, 31.6f),
                    new Vector3(42.2f, 0f, 37.2f),
                    new Vector3(41.8f, 0f, 43.2f),
                },
            },
            new()
            {
                IdDestino = "origen-paso-silla-norte",
                ClaveLugar = "almacenes.lugar.paso_norte",
                Puntos = new[]
                {
                    new Vector3(40.6f, 0f, 31.0f),
                    new Vector3(43.2f, 0f, 41.0f),
                    new Vector3(42.2f, 0f, 50.6f),
                },
            },
            new()
            {
                IdDestino = "origen-muelle-vano-centro",
                ClaveLugar = "almacenes.lugar.vano_nave_sur",
                Puntos = new[]
                {
                    new Vector3(21.4f, 0f, 30.2f),
                    new Vector3(16.8f, 0f, 30.4f),
                    new Vector3(12.4f, 0f, 30.8f),
                },
            },
            new()
            {
                IdDestino = "origen-entrada-callejon",
                ClaveLugar = "almacenes.lugar.boca_callejon",
                Puntos = new[]
                {
                    new Vector3(40.2f, 0f, 31.2f),
                    new Vector3(43.0f, 0f, 44.5f),
                    new Vector3(36.2f, 0f, 55.2f),
                },
            },
        };

        // Señuelos impresos de la Silueta para Acto 2 (caminos rectos con sellos idénticos, bien separados de los destinos reales).
        static readonly PlantillaRuta[] SenuelosSiluetaCajas =
        {
            new()
            {
                IdDestino = "senuelo-sello-canal-sur",
                ClaveLugar = "almacenes.lugar.cantil_sur",
                Puntos = new[]
                {
                    new Vector3(28.4f, 0f, 27.6f),
                    new Vector3(28.4f, 0f, 23.4f),
                    new Vector3(22.4f, 0f, 23.4f),
                },
            },
            new()
            {
                IdDestino = "senuelo-sello-muelle-este",
                ClaveLugar = "almacenes.lugar.esquina_este",
                Puntos = new[]
                {
                    new Vector3(36.0f, 0f, 26.8f),
                    new Vector3(43.0f, 0f, 23.6f),
                    new Vector3(49.6f, 0f, 23.6f),
                },
            },
            new()
            {
                IdDestino = "senuelo-sello-paso-muro",
                ClaveLugar = "almacenes.lugar.muro_paso",
                Puntos = new[]
                {
                    new Vector3(40.0f, 0f, 30.8f),
                    new Vector3(48.8f, 0f, 34.0f),
                    new Vector3(48.8f, 0f, 39.2f),
                },
            },
            new()
            {
                IdDestino = "senuelo-sello-explanada",
                ClaveLugar = "almacenes.lugar.muelle_centro",
                Puntos = new[]
                {
                    new Vector3(20.0f, 0f, 25.4f),
                    new Vector3(12.5f, 0f, 25.4f),
                    new Vector3(5.2f, 0f, 25.4f),
                },
            },
            new()
            {
                IdDestino = "senuelo-sello-paso-norte",
                ClaveLugar = "almacenes.lugar.paso_sal",
                Puntos = new[]
                {
                    new Vector3(45.6f, 0f, 35.0f),
                    new Vector3(48.8f, 0f, 45.0f),
                    new Vector3(48.8f, 0f, 54.6f),
                },
            },
            new()
            {
                IdDestino = "senuelo-sello-canal-este",
                ClaveLugar = "almacenes.lugar.muelle_sur_este",
                Puntos = new[]
                {
                    new Vector3(32.0f, 0f, 24.4f),
                    new Vector3(36.0f, 0f, 23.4f),
                    new Vector3(39.2f, 0f, 23.4f),
                },
            },
        };

        // Acto 3 (Combinar): destinos posibles en Nave Alta del Café, Paso y Callejón para quien cultiva y quien carga.
        static readonly PlantillaRuta[] DestinosRealesCafe =
        {
            new()
            {
                IdDestino = "cafe-rincon-bascula",
                ClaveLugar = "almacenes.lugar.bascula_cafe",
                Puntos = new[]
                {
                    new Vector3(45.4f, 0f, 65.2f),
                    new Vector3(50.2f, 0f, 67.2f),
                    new Vector3(52.4f, 0f, 70.6f),
                },
            },
            new()
            {
                IdDestino = "cafe-rincon-mesa-origen",
                ClaveLugar = "almacenes.lugar.mesa_origen",
                Puntos = new[]
                {
                    new Vector3(46.8f, 0f, 63.4f),
                    new Vector3(52.8f, 0f, 63.8f),
                    new Vector3(56.6f, 0f, 66.8f),
                },
            },
            new()
            {
                IdDestino = "cafe-rincon-callejon-este",
                ClaveLugar = "almacenes.lugar.paso_callejon",
                Puntos = new[]
                {
                    new Vector3(40.8f, 0f, 62.6f),
                    new Vector3(35.8f, 0f, 59.6f),
                    new Vector3(28.6f, 0f, 58.6f),
                },
            },
            new()
            {
                IdDestino = "cafe-rincon-terraza-puerta",
                ClaveLugar = "almacenes.lugar.antesala_pasaje",
                Puntos = new[]
                {
                    new Vector3(48.8f, 0f, 68.4f),
                    new Vector3(56.4f, 0f, 71.8f),
                    new Vector3(63.4f, 0f, 68.8f),
                },
            },
            new()
            {
                IdDestino = "cafe-rincon-paso-sur",
                ClaveLugar = "almacenes.lugar.paso_alto",
                Puntos = new[]
                {
                    new Vector3(44.2f, 0f, 61.6f),
                    new Vector3(44.8f, 0f, 55.2f),
                    new Vector3(43.8f, 0f, 48.8f),
                },
            },
            new()
            {
                IdDestino = "cafe-rincon-vano-norte",
                ClaveLugar = "almacenes.lugar.vano_cafe",
                Puntos = new[]
                {
                    new Vector3(43.6f, 0f, 71.8f),
                    new Vector3(48.2f, 0f, 73.6f),
                    new Vector3(53.2f, 0f, 73.2f),
                },
            },
        };

        static readonly PlantillaRuta[] SenuelosSiluetaCafe =
        {
            new()
            {
                IdDestino = "senuelo-cafe-mesa-falsa",
                ClaveLugar = "almacenes.lugar.mesa_sellos",
                Puntos = new[]
                {
                    new Vector3(46.0f, 0f, 64.2f),
                    new Vector3(48.8f, 0f, 62.6f),
                    new Vector3(51.4f, 0f, 61.6f),
                },
            },
            new()
            {
                IdDestino = "senuelo-cafe-callejon",
                ClaveLugar = "almacenes.lugar.callejon_sur",
                Puntos = new[]
                {
                    new Vector3(36.0f, 0f, 59.0f),
                    new Vector3(28.5f, 0f, 54.6f),
                    new Vector3(21.2f, 0f, 54.6f),
                },
            },
            new()
            {
                IdDestino = "senuelo-cafe-paso",
                ClaveLugar = "almacenes.lugar.paso_este",
                Puntos = new[]
                {
                    new Vector3(48.6f, 0f, 58.0f),
                    new Vector3(48.6f, 0f, 50.0f),
                    new Vector3(48.6f, 0f, 42.4f),
                },
            },
            new()
            {
                IdDestino = "senuelo-cafe-terraza",
                ClaveLugar = "almacenes.lugar.terraza_sur",
                Puntos = new[]
                {
                    new Vector3(48.0f, 0f, 62.4f),
                    new Vector3(56.0f, 0f, 62.4f),
                    new Vector3(64.0f, 0f, 62.4f),
                },
            },
        };

        public static DistribucionPartidaAlmacenes Generar(int semilla)
        {
            if (semilla <= 0) semilla = 2401;
            var azar = new System.Random(semilla);

            var fuentes = new List<FuenteDeManchaAlmacenes>(7);
            var ramas = new List<RamaDeRastro>(18);

            // 1. Acto 1 (Enseñar): pintura fresca sin Silueta.
            fuentes.Add(new FuenteDeManchaAlmacenes(
                "fuente-pintura-fresca",
                TipoRastroAlmacenes.PinturaFresca,
                TipoTintaAlmacenes.Pintura,
                PosicionUmbralPinturaMundo,
                DatosRastroAlmacenes.IdSignoUmbral));

            PlantillaRuta rutaPintura = RutasUmbralPintura[azar.Next(RutasUmbralPintura.Length)];
            ramas.Add(CrearRama(
                "rama-pintura-humana",
                TipoRastroAlmacenes.PinturaFresca,
                OrigenHuella.Persona,
                PosicionUmbralPinturaMundo,
                rutaPintura,
                azar));

            // 2. Acto 2 (Torcer): melaza, sal y tierra roja en orden y destinos barajados por semilla,
            //    cada una con 1 rastro humano variado y 2 rastros impresos idénticos de la Silueta.
            TipoRastroAlmacenes[] rastrosCajas =
            {
                TipoRastroAlmacenes.Melaza,
                TipoRastroAlmacenes.Sal,
                TipoRastroAlmacenes.TierraRoja,
            };
            Barajar(rastrosCajas, azar);

            int[] ordenDestinosCajas = CrearPermutacion(DestinosRealesCajas.Length, azar);
            int[] ordenSenuelosCajas = CrearPermutacion(SenuelosSiluetaCajas.Length, azar);

            for (int i = 0; i < rastrosCajas.Length; i++)
            {
                TipoRastroAlmacenes tipo = rastrosCajas[i];
                Vector3 posCaja = RanurasCajasMuelle[i];
                fuentes.Add(new FuenteDeManchaAlmacenes(
                    $"fuente-caja-{tipo.ToString().ToLowerInvariant()}",
                    tipo,
                    DatosRastroAlmacenes.TintaDeRastro(tipo),
                    posCaja,
                    DatosRastroAlmacenes.IdSignoCajas,
                    indiceRanuraCaja: i));

                var bloque = new List<RamaDeRastro>(3)
                {
                    CrearRama(
                        $"rama-{tipo.ToString().ToLowerInvariant()}-humana",
                        tipo,
                        OrigenHuella.Persona,
                        posCaja,
                        DestinosRealesCajas[ordenDestinosCajas[i]],
                        azar),
                    CrearRama(
                        $"rama-{tipo.ToString().ToLowerInvariant()}-silueta-a",
                        tipo,
                        OrigenHuella.SiluetaImpresa,
                        posCaja,
                        SenuelosSiluetaCajas[ordenSenuelosCajas[(i * 2) % ordenSenuelosCajas.Length]],
                        azar),
                    CrearRama(
                        $"rama-{tipo.ToString().ToLowerInvariant()}-silueta-b",
                        tipo,
                        OrigenHuella.SiluetaImpresa,
                        posCaja,
                        SenuelosSiluetaCajas[ordenSenuelosCajas[(i * 2 + 1) % ordenSenuelosCajas.Length]],
                        azar),
                };
                Barajar(bloque, azar);
                ramas.AddRange(bloque);
            }

            // 3. Acto 3 (Combinar): saco de café con DOS manchas y DOS rastros (quien lo cultivó y quien lo carga),
            //    cada uno mezclado con 2 rastros impresos idénticos de la Silueta.
            fuentes.Add(new FuenteDeManchaAlmacenes(
                "fuente-cafe-cultiva",
                TipoRastroAlmacenes.CafeCultiva,
                TipoTintaAlmacenes.Cafe,
                PosicionFuenteCafeCultiva,
                DatosRastroAlmacenes.IdSignoCafe));
            fuentes.Add(new FuenteDeManchaAlmacenes(
                "fuente-cafe-carga",
                TipoRastroAlmacenes.CafeCarga,
                TipoTintaAlmacenes.Cafe,
                PosicionFuenteCafeCarga,
                DatosRastroAlmacenes.IdSignoCafe));

            int[] ordenDestinosCafe = CrearPermutacion(DestinosRealesCafe.Length, azar);
            int[] ordenSenuelosCafe = CrearPermutacion(SenuelosSiluetaCafe.Length, azar);

            TipoRastroAlmacenes[] rastrosCafe = { TipoRastroAlmacenes.CafeCultiva, TipoRastroAlmacenes.CafeCarga };
            Vector3[] origenesCafe = { PosicionFuenteCafeCultiva, PosicionFuenteCafeCarga };
            for (int c = 0; c < rastrosCafe.Length; c++)
            {
                TipoRastroAlmacenes tipo = rastrosCafe[c];
                Vector3 inicio = origenesCafe[c];
                var bloque = new List<RamaDeRastro>(3)
                {
                    CrearRama(
                        $"rama-{tipo.ToString().ToLowerInvariant()}-humana",
                        tipo,
                        OrigenHuella.Persona,
                        inicio,
                        DestinosRealesCafe[ordenDestinosCafe[c]],
                        azar),
                    CrearRama(
                        $"rama-{tipo.ToString().ToLowerInvariant()}-silueta-a",
                        tipo,
                        OrigenHuella.SiluetaImpresa,
                        inicio,
                        SenuelosSiluetaCafe[ordenSenuelosCafe[(c * 2) % ordenSenuelosCafe.Length]],
                        azar),
                    CrearRama(
                        $"rama-{tipo.ToString().ToLowerInvariant()}-silueta-b",
                        tipo,
                        OrigenHuella.SiluetaImpresa,
                        inicio,
                        SenuelosSiluetaCafe[ordenSenuelosCafe[(c * 2 + 1) % ordenSenuelosCafe.Length]],
                        azar),
                };
                Barajar(bloque, azar);
                ramas.AddRange(bloque);
            }

            // 4. Relectura opcional: letrero del hielo hasta la cámara frigorífica (1 humano + 1 impreso).
            fuentes.Add(new FuenteDeManchaAlmacenes(
                "fuente-hielo-escarcha",
                TipoRastroAlmacenes.EscarchaHielo,
                TipoTintaAlmacenes.Escarcha,
                PosicionFuenteHielo,
                DatosRastroAlmacenes.IdSignoHielo));

            var rutaHieloHumana = new PlantillaRuta
            {
                IdDestino = "origen-camara-frigorifica",
                ClaveLugar = "almacenes.lugar.camara_frigorifica",
                Puntos = new[]
                {
                    new Vector3(11.6f, 0f, 61.8f),
                    new Vector3(15.2f, 0f, 60.4f + (float)(azar.NextDouble() * 1.4 - 0.7)),
                    new Vector3(18.6f, 0f, 62.2f),
                },
            };
            var rutaHieloSilueta = new PlantillaRuta
            {
                IdDestino = "senuelo-hielo-sur",
                ClaveLugar = "almacenes.lugar.callejon_frio_sur",
                Puntos = new[]
                {
                    new Vector3(9.4f, 0f, 58.6f),
                    new Vector3(9.4f, 0f, 54.4f),
                    new Vector3(15.0f, 0f, 54.4f),
                },
            };
            ramas.Add(CrearRama("rama-hielo-humana", TipoRastroAlmacenes.EscarchaHielo, OrigenHuella.Persona, PosicionFuenteHielo, rutaHieloHumana, azar));
            ramas.Add(CrearRama("rama-hielo-silueta", TipoRastroAlmacenes.EscarchaHielo, OrigenHuella.SiluetaImpresa, PosicionFuenteHielo, rutaHieloSilueta, azar));

            // 5. Carretillas y grúa en tránsito: fases distintas en cada semilla.
            var obstaculos = new List<ObstaculoMovilAlmacenes>
            {
                new("carretilla-muelle", esGrua: false,
                    new Vector3(12.5f, 0f, 27.0f), new Vector3(39.5f, 0f, 27.0f),
                    velocidad: 2.35f, radio: 1.05f, faseInicial: (float)azar.NextDouble()),
                new("carretilla-paso", esGrua: false,
                    new Vector3(44.8f, 0f, 36.0f), new Vector3(44.8f, 0f, 58.5f),
                    velocidad: 2.15f, radio: 1.05f, faseInicial: (float)azar.NextDouble()),
                new("grua-patio-carga", esGrua: true,
                    new Vector3(20.5f, 0f, 25.0f), new Vector3(33.5f, 0f, 29.8f),
                    velocidad: 1.65f, radio: 1.35f, faseInicial: (float)azar.NextDouble()),
            };

            return new DistribucionPartidaAlmacenes(semilla, PosicionSacoCafeMundo, fuentes, ramas, obstaculos);
        }

        /// <summary>
        /// Genera las huellas de una rama:
        /// - Persona: zancada variable, alternancia pie izquierdo y derecho, ángulo y escala orgánicos, gotas irregulares.
        /// - Silueta impresa: paso exactamente uniforme, ángulo recto sin desvío, escala idéntica, sin alternancia.
        /// </summary>
        public static HuellaGenerada[] GenerarHuellasDePolilinea(
            IReadOnlyList<Vector3> polilinea,
            OrigenHuella origen,
            TipoRastroAlmacenes tipoRastro,
            System.Random azar,
            out float longitudTotal)
        {
            longitudTotal = 0f;
            if (polilinea == null || polilinea.Count < 2)
                return Array.Empty<HuellaGenerada>();

            var acumuladas = new float[polilinea.Count];
            for (int i = 1; i < polilinea.Count; i++)
            {
                longitudTotal += Vector3.Distance(polilinea[i - 1], polilinea[i]);
                acumuladas[i] = longitudTotal;
            }
            if (longitudTotal < 0.8f)
                return Array.Empty<HuellaGenerada>();

            float pasoBase = tipoRastro == TipoRastroAlmacenes.CafeCarga ? 0.92f : 1.16f;
            float separacionLateralBase = tipoRastro == TipoRastroAlmacenes.CafeCarga ? 0.22f : 0.15f;

            var huellas = new List<HuellaGenerada>(24);
            float distancia = 0.65f;
            int indice = 0;

            while (distancia < longitudTotal - 0.35f && indice < 42)
            {
                MuestrearEnPolilinea(polilinea, acumuladas, distancia, out Vector3 puntoBase, out Vector3 tangente);
                Vector3 derecha = new(tangente.z, 0f, -tangente.x);
                if (derecha.sqrMagnitude < 0.0001f) derecha = Vector3.right;
                derecha.Normalize();

                float anguloBase = Mathf.Atan2(tangente.x, tangente.z) * Mathf.Rad2Deg;

                if (origen == OrigenHuella.Persona)
                {
                    bool izquierdo = (indice % 2) == 0;
                    float signo = izquierdo ? -1f : 1f;
                    float lateral = signo * separacionLateralBase * (0.85f + (float)azar.NextDouble() * 0.32f);
                    float desvAngulo = (signo * (5.5f + (float)azar.NextDouble() * 4.5f)) + ((float)azar.NextDouble() * 14f - 7f);
                    float escalaLargo = 0.90f + (float)azar.NextDouble() * 0.22f;
                    float escalaAncho = 0.88f + (float)azar.NextDouble() * 0.24f;
                    float presion = tipoRastro == TipoRastroAlmacenes.CafeCarga
                        ? 0.84f + (float)azar.NextDouble() * 0.16f
                        : 0.62f + (float)azar.NextDouble() * 0.36f;
                    bool gota = azar.NextDouble() < 0.42;
                    Vector2 offsetGota = gota
                        ? new Vector2((float)(azar.NextDouble() * 0.44 - 0.22), (float)(azar.NextDouble() * 0.44 - 0.22))
                        : Vector2.zero;

                    Vector3 pos = puntoBase + derecha * lateral;
                    pos.y = 0.012f;

                    huellas.Add(new HuellaGenerada(
                        indice,
                        OrigenHuella.Persona,
                        pos,
                        anguloBase + desvAngulo,
                        escalaLargo,
                        escalaAncho,
                        lateral,
                        izquierdo,
                        presion,
                        gota,
                        offsetGota));

                    // Zancada humana variable según el esfuerzo y el paso.
                    float factorPaso = 0.78f + (float)azar.NextDouble() * 0.44f;
                    distancia += pasoBase * factorPaso;
                }
                else
                {
                    // Sello impreso de la Silueta: todas las huellas son idénticas, sin alternar pies ni variar ángulo o tamaño.
                    Vector3 pos = puntoBase;
                    pos.y = 0.012f;
                    bool gotaSimetrica = (indice % 2) == 0;

                    huellas.Add(new HuellaGenerada(
                        indice,
                        OrigenHuella.SiluetaImpresa,
                        pos,
                        anguloBase,
                        escalaLargo: 1.0f,
                        escalaAncho: 1.0f,
                        desplazamientoLateral: 0f,
                        esPieIzquierdo: false,
                        presionTalon: 1.0f,
                        tieneGotaExtra: gotaSimetrica,
                        offsetGota: gotaSimetrica ? new Vector2(0.18f, 0f) : Vector2.zero));

                    distancia += pasoBase;
                }

                indice++;
            }

            return huellas.ToArray();
        }

        /// <summary>Analiza las huellas visibles de una rama para distinguir paso humano variado de sello impreso idéntico.</summary>
        public static MetricasVarianzaRastro AnalizarRama(RamaDeRastro rama)
        {
            if (rama == null || rama.Huellas == null || rama.Huellas.Length < 2)
                return default;

            HuellaGenerada[] hs = rama.Huellas;
            int n = hs.Length;

            // Mediana de desviación absoluta (MAD) de distancias entre huellas:
            // inmune a 1 o 2 esquinas de la ruta, pero exacta a 0 en pasos impresos uniformes.
            var pasos = new float[n - 1];
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 a = new(hs[i].Posicion.x, hs[i].Posicion.z);
                Vector2 b = new(hs[i + 1].Posicion.x, hs[i + 1].Posicion.z);
                pasos[i] = Vector2.Distance(a, b);
            }
            float medianaPaso = Mediana(pasos);
            var desvPasos = new float[pasos.Length];
            for (int i = 0; i < pasos.Length; i++)
                desvPasos[i] = Mathf.Abs(pasos[i] - medianaPaso);
            float madPaso = Mediana(desvPasos);

            // Mediana de cambio de ángulo entre huellas consecutivas:
            // 0° en un sello recto que repite la misma orientación; > 6° cuando alternan pies y pisada viva.
            var cambiosAng = new float[n - 1];
            for (int i = 0; i < n - 1; i++)
                cambiosAng[i] = Mathf.Abs(Mathf.DeltaAngle(hs[i].AnguloGrados, hs[i + 1].AnguloGrados));
            float medianaCambioAng = Mediana(cambiosAng);

            float sumaEsc = 0f;
            bool vioIzq = false, vioDer = false, tieneLat = false;
            for (int i = 0; i < n; i++)
            {
                sumaEsc += hs[i].EscalaLargo;
                if (hs[i].EsPieIzquierdo) vioIzq = true;
                else vioDer = true;
                if (Mathf.Abs(hs[i].DesplazamientoLateral) > 0.02f) tieneLat = true;
            }
            float mediaEsc = sumaEsc / n;
            float sumaVarEsc = 0f;
            for (int i = 0; i < n; i++)
            {
                float d = hs[i].EscalaLargo - mediaEsc;
                sumaVarEsc += d * d;
            }
            float stdEsc = Mathf.Sqrt(sumaVarEsc / n);

            return new MetricasVarianzaRastro(
                n,
                madPaso,
                medianaCambioAng,
                stdEsc,
                alternaPies: vioIzq && vioDer,
                tieneDesplazamientoLateral: tieneLat);
        }

        static float Mediana(float[] valores)
        {
            if (valores == null || valores.Length == 0) return 0f;
            var copia = new float[valores.Length];
            Array.Copy(valores, copia, valores.Length);
            Array.Sort(copia);
            int mid = copia.Length / 2;
            return copia.Length % 2 == 1 ? copia[mid] : (copia[mid - 1] + copia[mid]) * 0.5f;
        }

        static RamaDeRastro CrearRama(
            string idRama,
            TipoRastroAlmacenes tipo,
            OrigenHuella origen,
            Vector3 inicio,
            PlantillaRuta plantilla,
            System.Random azar)
        {
            var polilinea = new List<Vector3>(plantilla.Puntos.Length + 1);
            if (Vector3.Distance(inicio, plantilla.Puntos[0]) > 0.4f)
                polilinea.Add(inicio);
            for (int i = 0; i < plantilla.Puntos.Length; i++)
                polilinea.Add(plantilla.Puntos[i]);

            HuellaGenerada[] huellas = GenerarHuellasDePolilinea(polilinea, origen, tipo, azar, out float longitud);

            // Puntos intermedios de refresco en rutas medias y largas para mantener el ritmo entre carretillas sin atascar.
            int[] refrescos = huellas.Length >= 14
                ? new[] { huellas.Length / 3, (huellas.Length * 2) / 3 }
                : (huellas.Length >= 8 ? new[] { huellas.Length / 2 } : Array.Empty<int>());

            Vector3 destino = polilinea[polilinea.Count - 1];
            return new RamaDeRastro(
                idRama,
                tipo,
                DatosRastroAlmacenes.TintaDeRastro(tipo),
                origen,
                inicio,
                destino,
                plantilla.IdDestino,
                plantilla.ClaveLugar,
                huellas,
                refrescos,
                longitud);
        }

        static void MuestrearEnPolilinea(
            IReadOnlyList<Vector3> pts,
            float[] acumuladas,
            float distancia,
            out Vector3 posicion,
            out Vector3 tangente)
        {
            for (int i = 1; i < pts.Count; i++)
            {
                if (distancia <= acumuladas[i] || i == pts.Count - 1)
                {
                    float inicioSeg = acumuladas[i - 1];
                    float largoSeg = Mathf.Max(0.0001f, acumuladas[i] - inicioSeg);
                    float u = Mathf.Clamp01((distancia - inicioSeg) / largoSeg);
                    posicion = Vector3.Lerp(pts[i - 1], pts[i], u);
                    Vector3 dir = pts[i] - pts[i - 1];
                    dir.y = 0f;
                    tangente = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
                    return;
                }
            }
            posicion = pts[pts.Count - 1];
            tangente = Vector3.forward;
        }

        static int[] CrearPermutacion(int n, System.Random azar)
        {
            var arr = new int[n];
            for (int i = 0; i < n; i++) arr[i] = i;
            Barajar(arr, azar);
            return arr;
        }

        static void Barajar<T>(IList<T> lista, System.Random azar)
        {
            for (int i = lista.Count - 1; i > 0; i--)
            {
                int j = azar.Next(i + 1);
                (lista[i], lista[j]) = (lista[j], lista[i]);
            }
        }
    }
}
