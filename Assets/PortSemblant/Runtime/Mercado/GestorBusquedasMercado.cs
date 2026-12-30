using System;
using System.Collections.Generic;
using UnityEngine;
using PortSemblant.Marco;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Coordina las cinco búsquedas del Mercado de Hierro, la semilla de partida,
    /// los dos o tres escondites con el pez cualquiera, el escondite opcional de franjas (toldos),
    /// el temblor de la punta del hilo (< 5 m), la pista de una persona a los 45 s.
    /// </summary>
    public sealed class GestorBusquedasMercado
    {
        public const float RadioTemblorHilo = 5.0f;
        public const float SegundosPistaPersona = 45.0f;
        public const float SegundosAroAyuda = 100.0f;

        readonly List<IBusquedaDelMercado> busquedas = new(5);
        readonly List<CosaTirable> esconditesPezCualquiera = new(3);
        readonly HashSet<CosaTirable> esconditesPezActivados = new();
        readonly List<DibujoSueltoMercado> dibujosPezCualquiera = new(3);

        BusquedaGaviota busquedaGaviota;
        BusquedaSarten busquedaSarten;
        BusquedaHielo busquedaHielo;
        BusquedaPescadoAgua busquedaAgua;
        BusquedaToldos busquedaToldos;

        CosaTirable esconditeFranjas;
        DibujoSueltoMercado dibujoFranjas;
        bool franjasSacadas;

        int semillaActual = 4201;
        bool primerTironRealizado;
        bool modoSoloTirar;
        float tiempoCercaBusquedaActual;
        string idBusquedaCercanaRastreada;
        bool pistaPersonaMostradaEnActual;

        public IReadOnlyList<IBusquedaDelMercado> Busquedas => busquedas;
        public BusquedaGaviota Gaviota => busquedaGaviota;
        public BusquedaSarten Sarten => busquedaSarten;
        public BusquedaHielo Hielo => busquedaHielo;
        public BusquedaPescadoAgua PescadoAgua => busquedaAgua;
        public BusquedaToldos Toldos => busquedaToldos;
        public IReadOnlyList<CosaTirable> EsconditesPezCualquiera => esconditesPezCualquiera;
        public CosaTirable EsconditeFranjas => esconditeFranjas;
        public int SemillaActual => semillaActual;
        public bool PrimerTironRealizado => primerTironRealizado;
        public float TiempoCercaBusquedaSinAvance => tiempoCercaBusquedaActual;
        public bool PistaPersonaMostrada => pistaPersonaMostradaEnActual;

        public event Action AlAvanzarBusqueda;

        public void FijarModoSoloTirar(bool soloTirar)
        {
            modoSoloTirar = soloTirar;
            busquedaGaviota?.FijarModoSoloTirar(soloTirar);
            busquedaSarten?.FijarModoSoloTirar(soloTirar);
            busquedaHielo?.FijarModoSoloTirar(soloTirar);
            busquedaAgua?.FijarModoSoloTirar(soloTirar);
            busquedaToldos?.FijarModoSoloTirar(soloTirar);
        }

        public void Configurar(
            ControladorDeTirablesMercado tirables,
            Func<string, DibujoSueltoMercado> buscarDibujo,
            IReadOnlyList<DibujoSueltoMercado> copiasPezCualquiera,
            AudioSource fuenteSfx,
            BancoSonidoMercado banco,
            Transform contenedorDinamico)
        {
            LiberarRecursos();
            busquedas.Clear();
            dibujosPezCualquiera.Clear();
            if (copiasPezCualquiera != null)
            {
                for (int i = 0; i < copiasPezCualquiera.Count; i++)
                    if (copiasPezCualquiera[i]) dibujosPezCualquiera.Add(copiasPezCualquiera[i]);
            }

            Action onAvance = NotificarAvance;

            // 1. Gaviota (gaviota_0..4)
            var cincoGaviotas = RecogerSerie(tirables, "gaviota_", 5);
            busquedaGaviota = new BusquedaGaviota(cincoGaviotas, buscarDibujo("gaviota"), fuenteSfx, banco, onAvance);

            // 2. Sartén (cuerda_sartenes_0..1 y sarten_0..7)
            var dosCuerdas = RecogerSerie(tirables, "cuerda_sartenes_", 2);
            var ochoSartenes = RecogerSerie(tirables, "sarten_", 8);
            busquedaSarten = new BusquedaSarten(dosCuerdas, ochoSartenes, buscarDibujo("sarten"), fuenteSfx, banco, contenedorDinamico, onAvance);

            // 3. Bloque de hielo (lona_0..6)
            var sieteLonas = RecogerSerie(tirables, "lona_", 7);
            busquedaHielo = new BusquedaHielo(sieteLonas, buscarDibujo("bloque"), fuenteSfx, banco, contenedorDinamico, onAvance);

            // 4. Pescado en agua (balde_0..5)
            var seisBaldes = RecogerSerie(tirables, "balde_", 6);
            busquedaAgua = new BusquedaPescadoAgua(seisBaldes, buscarDibujo("pescado-en-agua"), fuenteSfx, banco, contenedorDinamico, onAvance);

            // 5. Toldos: pescado-tendido y pez-salto (toldo_0..4)
            var cincoToldos = RecogerSerie(tirables, "toldo_", 5);
            busquedaToldos = new BusquedaToldos(cincoToldos, buscarDibujo("pescado-tendido"), buscarDibujo("pez-salto"), fuenteSfx, banco, onAvance);

            busquedas.Add(busquedaGaviota);
            busquedas.Add(busquedaSarten);
            busquedas.Add(busquedaHielo);
            busquedas.Add(busquedaAgua);
            busquedas.Add(busquedaToldos);

            // Franjas (puesto opcional de toldos): escondido en la cesta norte (cesta_4), nunca a la vista al empezar.
            esconditeFranjas = tirables.BuscarPorId("cesta_4");
            dibujoFranjas = buscarDibujo("franjas");

            tirables.AlTirarDeAlgo -= AlTirarDeCualquierCosa;
            tirables.AlTirarDeAlgo += AlTirarDeCualquierCosa;
        }

        public void LiberarRecursos()
        {
            busquedaGaviota?.LiberarRecursos();
            busquedaSarten?.LiberarRecursos();
            busquedaHielo?.LiberarRecursos();
            busquedaAgua?.LiberarRecursos();
            busquedaToldos?.LiberarRecursos();
        }

        public void ReiniciarConSemilla(int semilla, ControladorDeTirablesMercado tirables, EstadoProgresoMercado progreso)
        {
            if (semilla == 0) semilla = 4201;
            semillaActual = semilla;
            tiempoCercaBusquedaActual = 0f;
            idBusquedaCercanaRastreada = null;
            pistaPersonaMostradaEnActual = false;
            franjasSacadas = false;
            esconditesPezActivados.Clear();

            for (int i = 0; i < busquedas.Count; i++)
                busquedas[i].ReiniciarConSemilla(semilla);

            SincronizarDisponibilidadPorProgreso(progreso);
            ElegirEsconditesPezCualquiera(semilla, tirables);
        }

        public void SincronizarDisponibilidadPorProgreso(EstadoProgresoMercado progreso)
        {
            bool naveAbierta = progreso.UmbralHecho || progreso.SalidaHeredadaAbierta;

            if (busquedaGaviota != null)
            {
                busquedaGaviota.Activa = !progreso.UmbralHecho && !progreso.SalidaHeredadaAbierta;
                if (progreso.UmbralHecho) busquedaGaviota.MarcarYaResueltaPorProgreso();
            }
            if (busquedaSarten != null)
            {
                busquedaSarten.Activa = naveAbierta && !progreso.FritoHecho;
                if (progreso.FritoHecho) busquedaSarten.MarcarYaResueltaPorProgreso();
            }
            if (busquedaHielo != null)
            {
                bool eraActiva = busquedaHielo.Activa;
                bool ahoraActiva = naveAbierta && !progreso.HieloHecho;
                busquedaHielo.Activa = ahoraActiva;
                if (progreso.HieloHecho) busquedaHielo.MarcarYaResueltaPorProgreso();
                else if (!eraActiva && ahoraActiva) busquedaHielo.RestaurarVisualesAlActivar();
            }
            if (busquedaAgua != null)
            {
                bool eraActiva = busquedaAgua.Activa;
                bool ahoraActiva = naveAbierta && !progreso.VivoHecho;
                busquedaAgua.Activa = ahoraActiva;
                if (progreso.VivoHecho) busquedaAgua.MarcarYaResueltaPorProgreso();
                else if (!eraActiva && ahoraActiva) busquedaAgua.RestaurarVisualesAlActivar();
            }
            if (busquedaToldos != null)
            {
                // Sigue activa incluso con seco hecho si queda el otro uso por descubrir (relectura).
                bool eraActiva = busquedaToldos.Activa;
                bool ahoraActiva = naveAbierta && !busquedaToldos.AmbosEncontrados;
                busquedaToldos.Activa = ahoraActiva;
                busquedaToldos.MarcarYaResueltaPorProgreso();
                if (!eraActiva && ahoraActiva) busquedaToldos.RestaurarVisualesAlActivar();
                else busquedaToldos.SincronizarSombras();
            }
        }

        public void RegistrarPrimerTiron() => primerTironRealizado = true;

        public void RestablecerPrimerTironParaPartidaNueva() => primerTironRealizado = false;

        /// <summary>Construye la foto instantánea de qué búsquedas están abiertas y cuáles ya resueltas.</summary>
        public void RecogerEstadosAbiertos(EstadoProgresoMercado progreso, List<EstadoBusquedaAbierta> destino)
        {
            destino.Clear();
            bool naveAbierta = progreso.UmbralHecho;

            bool gavResuelta = progreso.UmbralHecho || (busquedaGaviota != null && busquedaGaviota.Encontrada);
            destino.Add(new EstadoBusquedaAbierta("gaviota", abierta: !progreso.UmbralHecho, resuelta: gavResuelta));

            bool sartenResuelta = progreso.FritoHecho || (busquedaSarten != null && busquedaSarten.Encontrada);
            destino.Add(new EstadoBusquedaAbierta("sarten", abierta: naveAbierta, resuelta: sartenResuelta));

            bool hieloResuelta = progreso.HieloHecho || (busquedaHielo != null && busquedaHielo.Encontrada);
            destino.Add(new EstadoBusquedaAbierta("hielo", abierta: naveAbierta, resuelta: hieloResuelta));

            bool aguaResuelta = progreso.VivoHecho || (busquedaAgua != null && busquedaAgua.Encontrada);
            destino.Add(new EstadoBusquedaAbierta("pescado-en-agua", abierta: naveAbierta, resuelta: aguaResuelta));

            bool toldosResuelta = progreso.SecoHecho || (busquedaToldos != null && busquedaToldos.Encontrada);
            destino.Add(new EstadoBusquedaAbierta("toldos-seco", abierta: naveAbierta, resuelta: toldosResuelta));
        }

        /// <summary>
        /// Devuelve la búsqueda activa y todavía sin resolver más cercana a la figura.
        /// En acto 1 siempre devuelve la gaviota; tras las cestas, cualquiera de las cuatro abiertas.
        /// </summary>
        public IBusquedaDelMercado BusquedaMasCercanaSinResolver(Vector3 posFigura, EstadoProgresoMercado progreso)
        {
            if (!progreso.UmbralHecho)
                return busquedaGaviota != null && !busquedaGaviota.Encontrada ? busquedaGaviota : null;

            IBusquedaDelMercado mejor = null;
            float menorDist = float.PositiveInfinity;

            for (int i = 1; i < busquedas.Count; i++)
            {
                IBusquedaDelMercado b = busquedas[i];
                if (b == null || !b.Activa || EstaResueltaParaObjetivo(b, progreso)) continue;
                float d = b.DistanciaA(posFigura);
                if (d < menorDist)
                {
                    menorDist = d;
                    mejor = b;
                }
            }
            return mejor;
        }

        /// <summary>Calcula la intensidad (0..1) de temblor del hilo al estar a menos de 5 m de un dibujo escondido.</summary>
        public float CalcularTemblorCercania(Vector3 posFigura, EstadoProgresoMercado progreso)
        {
            float menorDist = float.PositiveInfinity;
            for (int i = 0; i < busquedas.Count; i++)
            {
                IBusquedaDelMercado b = busquedas[i];
                if (b == null || !b.Activa || b.Encontrada) continue;
                if (EstaResueltaParaObjetivo(b, progreso)) continue;
                float d = b.DistanciaA(posFigura);
                if (d < menorDist) menorDist = d;
            }
            if (menorDist >= RadioTemblorHilo) return 0f;
            return Mathf.Clamp01(1f - (menorDist - 0.6f) / (RadioTemblorHilo - 0.6f));
        }

        public void Actualizar(
            float dt,
            Transform figura,
            Camera camara,
            HiloDeTinta hilo,
            EstadoProgresoMercado progreso,
            bool llevandoDibujo,
            IReadOnlyList<CompradorDelMercado> gente,
            GloboDePapelMercado globos)
        {
            for (int i = 0; i < busquedas.Count; i++)
                busquedas[i]?.Actualizar(dt, figura, camara, gente);

            if (!figura) return;

            // Temblor del hilo (< 5 m de un dibujo escondido; ReducirMovimiento engrosa en vez de temblar).
            if (hilo)
                hilo.TemblorCercania = llevandoDibujo ? 0f : CalcularTemblorCercania(figura.position, progreso);

            // A los 45 s cerca de una búsqueda sin avanzar, una persona se para, mira hacia allá y dice algo más claro.
            if (llevandoDibujo || progreso.Terminado)
            {
                tiempoCercaBusquedaActual = 0f;
                pistaPersonaMostradaEnActual = false;
                return;
            }

            IBusquedaDelMercado cercana = BusquedaMasCercanaSinResolver(figura.position, progreso);
            if (cercana == null || !cercana.EstaCerca(figura.position, 11.5f))
            {
                tiempoCercaBusquedaActual = Mathf.Max(0f, tiempoCercaBusquedaActual - dt * 0.5f);
                return;
            }

            if (!string.Equals(idBusquedaCercanaRastreada, cercana.IdBusqueda, StringComparison.Ordinal))
            {
                idBusquedaCercanaRastreada = cercana.IdBusqueda;
                tiempoCercaBusquedaActual = 0f;
                pistaPersonaMostradaEnActual = false;
            }

            tiempoCercaBusquedaActual += dt;
            if (!pistaPersonaMostradaEnActual && tiempoCercaBusquedaActual >= SegundosPistaPersona)
            {
                pistaPersonaMostradaEnActual = true;
                DispararPistaDePersona(cercana, figura.position, gente, globos);
            }
        }

        /// <summary>Compara dos semillas sobre los índices elegidos de las cinco búsquedas (sin escena necesaria).</summary>
        public static int ContarBusquedasDistintasEntreSemillas(int semillaA, int semillaB)
        {
            int gA = Mathf.Abs(semillaA) % 5, gB = Mathf.Abs(semillaB) % 5;
            int sA = Mathf.Abs(semillaA * 3 + 1) % 8, sB = Mathf.Abs(semillaB * 3 + 1) % 8;
            int hA = Mathf.Abs(semillaA * 5 + 2) % 7, hB = Mathf.Abs(semillaB * 5 + 2) % 7;
            int bA = Mathf.Abs(semillaA * 7 + 3) % 6, bB = Mathf.Abs(semillaB * 7 + 3) % 6;
            int t1A = Mathf.Abs(semillaA * 11 + 4) % 5, t2A = (t1A + 1 + (Mathf.Abs(semillaA * 13 + 7) % 4)) % 5;
            int t1B = Mathf.Abs(semillaB * 11 + 4) % 5, t2B = (t1B + 1 + (Mathf.Abs(semillaB * 13 + 7) % 4)) % 5;

            int dif = 0;
            if (gA != gB) dif++;
            if (sA != sB) dif++;
            if (hA != hB) dif++;
            if (bA != bB) dif++;
            if (t1A != t1B || t2A != t2B) dif++;
            return dif;
        }

        void DispararPistaDePersona(
            IBusquedaDelMercado busqueda,
            Vector3 posFigura,
            IReadOnlyList<CompradorDelMercado> gente,
            GloboDePapelMercado globos)
        {
            if (busqueda == null || gente == null || gente.Count == 0) return;
            if (OpcionesDelJuego.AyudaMercado != ModoAyudaMercado.Completa) return;

            CompradorDelMercado mejor = null;
            float menor = float.PositiveInfinity;
            for (int i = 0; i < gente.Count; i++)
            {
                CompradorDelMercado c = gente[i];
                if (!c || !c.gameObject.activeInHierarchy || c.EnIntercambio) continue;
                float d = Vector2.Distance(new Vector2(c.transform.position.x, c.transform.position.z), new Vector2(posFigura.x, posFigura.z));
                if (d < menor) { menor = d; mejor = c; }
            }

            if (!mejor) return;
            mejor.PararseYMirarHacia(busqueda.PosicionDelEscondite, 4.5f);
            globos?.Mostrar(busqueda.ClavePistaClara, mejor.transform, Vector3.up * 2.85f, 4.2f);
        }

        void AlTirarDeCualquierCosa(CosaTirable tirada, bool _)
        {
            if (modoSoloTirar) return;
            primerTironRealizado = true;
            if (!tirada) return;

            // El pez cualquiera sale en 2 o 3 escondites repartidos por la nave.
            if (busquedaGaviota != null && busquedaGaviota.Encontrada)
            {
                int idxPez = esconditesPezCualquiera.IndexOf(tirada);
                if (idxPez >= 0 && esconditesPezActivados.Add(tirada))
                {
                    DibujoSueltoMercado dibPez = idxPez < dibujosPezCualquiera.Count ? dibujosPezCualquiera[idxPez] : null;
                    if (dibPez && dibPez.Estado == EstadoDibujoMercado.Oculto)
                        dibPez.RevelarEn(tirada.PuntoAnclaMundo + Vector3.up * 0.35f);
                }

                // Dibujo opcional de toldos («franjas») escondido en la cesta del fondo oeste.
                if (tirada == esconditeFranjas && !franjasSacadas && dibujoFranjas && dibujoFranjas.Estado == EstadoDibujoMercado.Oculto)
                {
                    franjasSacadas = true;
                    dibujoFranjas.RevelarEn(tirada.PuntoAnclaMundo + Vector3.up * 0.35f);
                }
            }
        }

        void ElegirEsconditesPezCualquiera(int semilla, ControladorDeTirablesMercado tirables)
        {
            esconditesPezCualquiera.Clear();
            string[] candidatos = { "cesta_1", "cesta_2", "cesta_3", "cajas_0", "cajas_1", "cajas_2", "cajas_3", "barril_0", "barril_1", "barril_2", "barril_3", "balde_extra" };
            int cantidad = 2 + (Mathf.Abs(semilla) % 2); // 2 o 3 escondites con pez cualquiera
            int inicio = Mathf.Abs(semilla * 17 + 5) % candidatos.Length;

            for (int k = 0; k < candidatos.Length && esconditesPezCualquiera.Count < cantidad; k++)
            {
                string id = candidatos[(inicio + k * 3) % candidatos.Length];
                CosaTirable t = tirables.BuscarPorId(id);
                if (t && !esconditesPezCualquiera.Contains(t))
                    esconditesPezCualquiera.Add(t);
            }
        }

        void NotificarAvance()
        {
            tiempoCercaBusquedaActual = 0f;
            pistaPersonaMostradaEnActual = false;
            AlAvanzarBusqueda?.Invoke();
        }

        static bool EstaResueltaParaObjetivo(IBusquedaDelMercado b, EstadoProgresoMercado p) => b.IdBusqueda switch
        {
            "gaviota" => p.UmbralHecho || b.Encontrada,
            "sarten" => p.FritoHecho || b.Encontrada,
            "hielo" => p.HieloHecho || b.Encontrada,
            "pescado-en-agua" => p.VivoHecho || b.Encontrada,
            "toldos-seco" => p.SecoHecho || b.Encontrada,
            _ => b.Encontrada,
        };

        static CosaTirable[] RecogerSerie(ControladorDeTirablesMercado tirables, string prefijo, int cantidad)
        {
            var lista = new List<CosaTirable>(cantidad);
            for (int i = 0; i < cantidad; i++)
            {
                CosaTirable t = tirables.BuscarPorId(prefijo + i);
                if (t) lista.Add(t);
            }
            return lista.ToArray();
        }
    }
}
