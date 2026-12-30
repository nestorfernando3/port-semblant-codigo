using System;
using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Mercado
{
    public sealed partial class JuegoDelMercado
    {
        sealed class EstadoRespuestaActiva
        {
            public PuestoMercadoJuego Puesto;
            public DibujoSueltoMercado Dibujo;
            public RespuestaVendedorMercado Vendedor;
            public Transform AnclaCabezaRespaldo;
            public Transform PuntoOficio;
            public string ClaveFrase;
            public float TiempoRespuesta;
            public float TiempoRestanteFrase;
            public bool HojaDescolgada;
            public bool EsperandoFinDeCebo;
            public bool PulsoSenalOficioDisparado;
        }

        sealed class VigilanteProgresoPuesto
        {
            public PuestoMercadoJuego Puesto;
            public DibujoSueltoMercado Dibujo;
            public ReglaAciertoPuesto Regla;
            public float TiempoJugable;
            public bool AccionSustitutivaIniciada;
            public float TiempoAccionSustitutiva;
        }

        sealed class PistaCelebracionPendiente
        {
            public string ClavePista;
            public string IdPuestoPista;
            public Transform AnclaPersona;
            public float RetrasoRestante;
            public float TiempoRestanteGlobo;
            public bool Mostrada;
        }

        readonly Dictionary<string, RespuestaVendedorMercado> vendedoresPorPuesto = new(StringComparer.Ordinal);
        readonly Dictionary<string, PulsoOficioMercado> pulsosPorPuesto = new(StringComparer.Ordinal);
        readonly Dictionary<string, Transform> puntosOficioFallback = new(StringComparer.Ordinal);
        readonly Dictionary<string, int> erroresPorPuesto = new(StringComparer.Ordinal);
        readonly Dictionary<string, EstadoRespuestaActiva> respuestasActivas = new(StringComparer.Ordinal);
        readonly Dictionary<string, VigilanteProgresoPuesto> vigilantesProgreso = new(StringComparer.Ordinal);
        readonly HashSet<string> celebracionesDisparadas = new(StringComparer.Ordinal);
        readonly HashSet<string> rehechosEnCurso = new(StringComparer.Ordinal);
        readonly List<string> bufferClavesTemp = new(8);
        readonly Dictionary<DibujoSueltoMercado, HojaCaidaEnSueloMercado> caidasPorDibujo = new();

        GloboRespuestaVendedor globoRespuesta;
        PistaCelebracionPendiente pistaCelebracionActiva;
        string ultimoPuestoPistaSugerido = string.Empty;
        bool estuvoBloqueadoRespuesta;
        int semillaRespuestaSincronizada;

        public GloboRespuestaVendedor GloboRespuesta => globoRespuesta;
        public int CelebracionesDisparadas { get; private set; }
        public string UltimoPuestoCelebrado { get; private set; } = string.Empty;
        public string UltimaClaveRespuestaVendedor { get; private set; } = string.Empty;
        public string UltimaClavePistaCelebracion { get; private set; } = string.Empty;
        public string UltimoIdPuestoPistaCelebracion { get; private set; } = string.Empty;
        public int LlamadasSenalarPista { get; private set; }
        public int LlamadasFijarReveladoAnimado { get; private set; }
        public int LlamadasFijarReveladoInmediato { get; private set; }
        public int VecesProgresoPorPlazo { get; private set; }

        public bool TieneRespuestaVendedorActiva(string idSigno = null)
        {
            if (!string.IsNullOrEmpty(idSigno))
                return respuestasActivas.TryGetValue(idSigno, out EstadoRespuestaActiva st) && EsRespuestaEnCurso(st);

            foreach (EstadoRespuestaActiva st in respuestasActivas.Values)
                if (EsRespuestaEnCurso(st))
                    return true;
            return false;
        }

        bool TieneRespuestaVendedorActivaCerca(Vector3 pos, float radio)
        {
            foreach (EstadoRespuestaActiva st in respuestasActivas.Values)
            {
                if (!EsRespuestaEnCurso(st) || st.Puesto == null) continue;
                if (st.Puesto.DistanciaHorizontal(pos) <= radio)
                    return true;
            }
            return false;
        }

        static bool EsRespuestaEnCurso(EstadoRespuestaActiva st)
        {
            if (st == null) return false;
            if (!st.EsperandoFinDeCebo) return true;
            bool fraseActiva = st.TiempoRestanteFrase > 0.04f;
            bool gestoActivo = st.Vendedor && (st.Vendedor.EstaRespondiendo || st.Vendedor.EstaVolviendo);
            return fraseActiva || gestoActivo;
        }

        HojaCaidaEnSueloMercado ObtenerCaidaCacheada(DibujoSueltoMercado dibujo)
        {
            if (!dibujo) return null;
            if (caidasPorDibujo.TryGetValue(dibujo, out HojaCaidaEnSueloMercado caida))
                return caida;
            return null;
        }

        public RespuestaVendedorMercado ObtenerRespuestaVendedor(string idSigno) =>
            !string.IsNullOrEmpty(idSigno) && vendedoresPorPuesto.TryGetValue(idSigno, out RespuestaVendedorMercado v) ? v : null;

        public PulsoOficioMercado ObtenerPulsoOficio(string idSigno) =>
            !string.IsNullOrEmpty(idSigno) && pulsosPorPuesto.TryGetValue(idSigno, out PulsoOficioMercado p) ? p : null;

        public Transform ResolverPuntoPistaDePuesto(PuestoMercadoJuego puesto) =>
            BuscarPuntoPistaDePuesto(puesto, out _);

        partial void IniciarRespuesta()
        {
            if (!globoRespuesta)
            {
                var goGlobo = new GameObject("GloboRespuestaVendedorHost");
                goGlobo.transform.SetParent(transform, false);
                globoRespuesta = goGlobo.AddComponent<GloboRespuestaVendedor>();
                globoRespuesta.Configurar();
            }

            MontarComponentesDeRespuestaEnPuestos();
            if (gestor)
            {
                gestor.AlRestaurarEstado -= AlRestaurarEstadoRespuesta;
                gestor.AlRestaurarEstado += AlRestaurarEstadoRespuesta;
            }
            SincronizarRespuestaAlCargar(reiniciarContadores: true);
        }

        partial void LiberarRespuesta()
        {
            if (gestor)
                gestor.AlRestaurarEstado -= AlRestaurarEstadoRespuesta;
            CancelarTodasLasRespuestasEnCurso();
            vendedoresPorPuesto.Clear();
            pulsosPorPuesto.Clear();
            puntosOficioFallback.Clear();
        }

        void AlRestaurarEstadoRespuesta()
        {
            if (globos) globos.LimpiarTodo();
            if (globoRespuesta) globoRespuesta.Ocultar();
            for (int i = 0; i < puestos.Count; i++)
            {
                PuestoMercadoJuego p = puestos[i];
                if (p != null && !p.EstaRehecho && p.DibujoColgado != null)
                    p.DescolgarYSoltar();
            }
            SincronizarRespuestaAlCargar(reiniciarContadores: true);
        }

        void MontarComponentesDeRespuestaEnPuestos()
        {
            vendedoresPorPuesto.Clear();
            pulsosPorPuesto.Clear();
            puntosOficioFallback.Clear();

            for (int i = 0; i < puestos.Count; i++)
            {
                PuestoMercadoJuego p = puestos[i];
                if (p == null || p.EsCestaVacia || !p.Signo) continue;

                Transform raizVendedor = BuscarTransformVendedorDePuesto(p);
                if (raizVendedor)
                {
                    ComportamientoPersonaje comp = raizVendedor.GetComponentInChildren<ComportamientoPersonaje>(true);
                    GameObject objetivoComp = comp ? comp.gameObject : raizVendedor.gameObject;
                    var resp = objetivoComp.GetComponent<RespuestaVendedorMercado>() ?? objetivoComp.AddComponent<RespuestaVendedorMercado>();
                    resp.Configurar(101 + i * 37);
                    vendedoresPorPuesto[p.IdSigno] = resp;
                }

                Transform anclaOficio = CrearOAsegurarPuntoOficioFallback(p);
                if (anclaOficio) puntosOficioFallback[p.IdSigno] = anclaOficio;

                OficioDePuesto oficio = p.Signo.GetComponentInChildren<OficioDePuesto>(true);
                Transform objetoAnimable = BuscarObjetoOficioAnimable(p);
                Transform letrero = BuscarLetreroImpreso(p.Signo);
                var pulso = p.Signo.GetComponent<PulsoOficioMercado>() ?? p.Signo.gameObject.AddComponent<PulsoOficioMercado>();
                pulso.Configurar(
                    p.IdSigno,
                    p.Signo.transform,
                    oficio && oficio.PuntoPista ? oficio.PuntoPista : anclaOficio,
                    objetoAnimable,
                    letrero,
                    existeOficioDePuesto: oficio != null);
                pulsosPorPuesto[p.IdSigno] = pulso;
            }
        }

        void SincronizarRespuestaAlCargar(bool reiniciarContadores)
        {
            CancelarTodasLasRespuestasEnCurso();
            if (reiniciarContadores)
            {
                erroresPorPuesto.Clear();
                celebracionesDisparadas.Clear();
                rehechosEnCurso.Clear();
                ultimoPuestoPistaSugerido = string.Empty;
            }

            for (int i = 0; i < puestos.Count; i++)
            {
                PuestoMercadoJuego p = puestos[i];
                if (p == null || p.EsCestaVacia || !p.Signo) continue;

                OficioDePuesto oficio = p.Signo.GetComponentInChildren<OficioDePuesto>(true);
                if (oficio)
                {
                    oficio.FijarRevelado(p.EstaRehecho, inmediato: true);
                    if (p.EstaRehecho) LlamadasFijarReveladoInmediato++;
                }

                if (pulsosPorPuesto.TryGetValue(p.IdSigno, out PulsoOficioMercado pulso) && pulso)
                    pulso.RestaurarEstado(p.EstaRehecho, inmediato: true, existeOficioDePuesto: oficio != null);

                if (p.EstaRehecho)
                    LogicaRespuestaMercado.IntentarRegistrarCelebracion(celebracionesDisparadas, p.IdSigno, p.IdPersonaRehecha);
            }

            semillaRespuestaSincronizada = semillaBusquedasActiva;
        }

        void CancelarTodasLasRespuestasEnCurso()
        {
            respuestasActivas.Clear();
            vigilantesProgreso.Clear();
            pistaCelebracionActiva = null;
            estuvoBloqueadoRespuesta = false;
            DetenerTodosLosTestigosAmbiguos();
            DetenerTodasLasAccionesSustitutivas();

            if (globoRespuesta) globoRespuesta.Ocultar();

            foreach (RespuestaVendedorMercado v in vendedoresPorPuesto.Values)
                if (v) { v.Pausado = false; v.DetenerInmediato(); }

            foreach (PulsoOficioMercado pulso in pulsosPorPuesto.Values)
                if (pulso) pulso.Pausado = false;

            foreach (HojaCaidaEnSueloMercado caida in caidasPorDibujo.Values)
                if (caida) caida.Pausado = false;
        }

        partial void RespuestaAlColgar(PuestoMercadoJuego puesto, DibujoSueltoMercado dibujo, bool sirve)
        {
            if (puesto == null || dibujo == null || puesto.EsCestaVacia) return;

            HojaCaidaEnSueloMercado caidaPrev = ObtenerCaidaCacheada(dibujo);
            if (caidaPrev) caidaPrev.Detener();

            if (sirve)
            {
                CancelarRespuestaEnPuesto(puesto.IdSigno);
                DetenerAccionSustitutivaDePlazo(puesto.IdSigno);

                if (tabla != null && tabla.SirveEnPuesto(dibujo.IdDibujo, puesto.IdSigno, out ReglaAciertoPuesto regla))
                {
                    vigilantesProgreso[puesto.IdSigno] = new VigilanteProgresoPuesto
                    {
                        Puesto = puesto,
                        Dibujo = dibujo,
                        Regla = regla,
                        TiempoJugable = 0f,
                        AccionSustitutivaIniciada = false,
                        TiempoAccionSustitutiva = 0f,
                    };
                }
                return;
            }

            // Hoja equivocada (incluye el pez cualquiera): quien vende se asoma y contesta de inmediato sin esperar compradores.
            DetenerAccionSustitutivaDePlazo(puesto.IdSigno);
            vigilantesProgreso.Remove(puesto.IdSigno);

            // Evita que ActualizarVozDePuestos pise la frase de respuesta.
            relojVozPuesto[puesto.IdSigno] = CooldownVozPuesto;
            for (int i = 0; i < puestos.Count; i++)
            {
                PuestoMercadoJuego otro = puestos[i];
                if (otro != null && !otro.EsCestaVacia && otro != puesto &&
                    (!relojVozPuesto.TryGetValue(otro.IdSigno, out float rem) || rem < 4.5f))
                {
                    relojVozPuesto[otro.IdSigno] = 4.5f;
                }
            }

            int erroresPrevios = erroresPorPuesto.TryGetValue(puesto.IdSigno, out int c) ? c : 0;
            bool esRepeticion = erroresPrevios > 0;
            erroresPorPuesto[puesto.IdSigno] = erroresPrevios + 1;

            string claveFrase = LogicaRespuestaMercado.ClaveRespuestaVendedor(puesto.IdSigno, esRepeticion, dibujo.IdDibujo);
            Transform puntoPista = BuscarPuntoPistaDePuesto(puesto, out OficioDePuesto oficio);
            Vector3 posPistaRespaldo = puntoPista ? puntoPista.position : puesto.PosicionLetreroMundo;

            if (oficio)
            {
                oficio.SenalarPista(LogicaRespuestaMercado.DuracionSenalOficio);
                LlamadasSenalarPista++;
            }

            // Hace notar el objeto del oficio desde el arranque y vuelve a reforzarlo al señalar.
            if (pulsosPorPuesto.TryGetValue(puesto.IdSigno, out PulsoOficioMercado pulso) && pulso)
                pulso.SenalarOficio(LogicaRespuestaMercado.DuracionSenalOficio, bancoSonido);

            bool ceboSilueta = EsCeboParaSilueta(puesto);
            Camera cam = camaraEscena ? camaraEscena : Camera.main;
            vendedoresPorPuesto.TryGetValue(puesto.IdSigno, out RespuestaVendedorMercado vendedor);
            if (vendedor)
            {
                vendedor.IniciarNegacionYSenal(
                    puesto.Signo ? puesto.Signo.transform : null,
                    figura ? figura.transform : null,
                    cam,
                    puntoPista,
                    posPistaRespaldo,
                    puesto.PosicionLetreroMundo,
                    LogicaRespuestaMercado.DuracionRespuestaVendedor,
                    descuelgaAlFinal: !ceboSilueta);
                RegistrarRespuestaVendedorAlPez(dibujo, vendedor);
            }

            Transform anclaRespaldo = BuscarAnclaVendedorDePuesto(puesto);
            if (!string.IsNullOrEmpty(claveFrase))
            {
                UltimaClaveRespuestaVendedor = claveFrase;
                globos?.LimpiarTodo();
                globoRespuesta?.Mostrar(claveFrase, vendedor, anclaRespaldo, puntoPista, radioOficio: 0.65f);
            }

            respuestasActivas[puesto.IdSigno] = new EstadoRespuestaActiva
            {
                Puesto = puesto,
                Dibujo = dibujo,
                Vendedor = vendedor,
                AnclaCabezaRespaldo = anclaRespaldo,
                PuntoOficio = puntoPista,
                ClaveFrase = claveFrase,
                TiempoRespuesta = 0f,
                TiempoRestanteFrase = LogicaRespuestaMercado.DuracionGloboVendedor,
                HojaDescolgada = false,
                EsperandoFinDeCebo = false,
                PulsoSenalOficioDisparado = false,
            };
        }

        partial void RespuestaAlDistinguir(PuestoMercadoJuego puesto, ReglaAciertoPuesto regla)
        {
            if (puesto == null || regla == null) return;

            if (!LogicaRespuestaMercado.IntentarRegistrarCelebracion(celebracionesDisparadas, puesto.IdSigno, regla.idPersona))
                return;

            CancelarRespuestaEnPuesto(puesto.IdSigno);
            DetenerAccionSustitutivaDePlazo(puesto.IdSigno);
            vigilantesProgreso.Remove(puesto.IdSigno);

            CelebracionesDisparadas++;
            UltimoPuestoCelebrado = puesto.IdSigno;

            OficioDePuesto oficio = puesto.Signo ? puesto.Signo.GetComponentInChildren<OficioDePuesto>(true) : null;
            if (oficio)
            {
                oficio.FijarRevelado(true, inmediato: false);
                oficio.SenalarPista(LogicaRespuestaMercado.DuracionCelebracionOficio);
                LlamadasFijarReveladoAnimado++;
                LlamadasSenalarPista++;
            }

            if (pulsosPorPuesto.TryGetValue(puesto.IdSigno, out PulsoOficioMercado pulso) && pulso)
                pulso.CelebrarOficio(LogicaRespuestaMercado.DuracionCelebracionOficio, bancoSonido, existeOficioDePuesto: oficio != null);

            if (vendedoresPorPuesto.TryGetValue(puesto.IdSigno, out RespuestaVendedorMercado vendedor) && vendedor)
                vendedor.IniciarCelebracion(figura ? figura.transform : null);

            AsegurarCompradoraCelebrandoEnPuesto(puesto, regla);

            string otroId = LogicaRespuestaMercado.ElegirOtroPuestoSinResolver(
                puesto.IdSigno, EstadoProgreso, ultimoPuestoPistaSugerido, semillaBusquedasActiva);
            string clavePista = LogicaRespuestaMercado.ClavePistaOtroPuesto(otroId);
            if (!string.IsNullOrEmpty(clavePista))
            {
                ultimoPuestoPistaSugerido = otroId;
                UltimoIdPuestoPistaCelebracion = otroId;
                UltimaClavePistaCelebracion = clavePista;
                Transform personaPista = ElegirPersonaParaPistaCelebracion(puesto);
                pistaCelebracionActiva = new PistaCelebracionPendiente
                {
                    ClavePista = clavePista,
                    IdPuestoPista = otroId,
                    AnclaPersona = personaPista,
                    RetrasoRestante = LogicaRespuestaMercado.RetrasoGloboPistaCelebracion,
                    TiempoRestanteGlobo = LogicaRespuestaMercado.DuracionGloboPistaCelebracion,
                    Mostrada = false,
                };
            }
        }

        partial void ActualizarRespuesta(float dt, bool bloqueado)
        {
            if (semillaRespuestaSincronizada != semillaBusquedasActiva)
                SincronizarRespuestaAlCargar(reiniciarContadores: true);

            foreach (RespuestaVendedorMercado v in vendedoresPorPuesto.Values)
                if (v) v.Pausado = bloqueado;
            foreach (PulsoOficioMercado pulso in pulsosPorPuesto.Values)
                if (pulso) pulso.Pausado = bloqueado;
            foreach (HojaCaidaEnSueloMercado caida in caidasPorDibujo.Values)
                if (caida) caida.Pausado = bloqueado;

            Camera cam = camaraEscena ? camaraEscena : Camera.main;
            RectTransform rectTarjeta = gestor && gestor.TarjetaObjetivo && gestor.TarjetaObjetivo.Visible
                ? gestor.TarjetaObjetivo.RectTarjeta
                : null;
            RectTransform rectAviso = avisoAccion && avisoAccion.Visible ? avisoAccion.RectTarjeta : null;
            Transform tfFigura = figura ? figura.transform : null;

            if (bloqueado)
            {
                if (globoRespuesta)
                    globoRespuesta.FijarContexto(cam, ocultarPorInterfaz: true, rectTarjeta, rectAviso, tfFigura);
                estuvoBloqueadoRespuesta = true;
                return;
            }

            bool acabaDeReanudar = estuvoBloqueadoRespuesta;
            estuvoBloqueadoRespuesta = false;

            ActualizarRespuestasDeVendedores(dt, acabaDeReanudar);
            ActualizarPistaDeCelebracion(dt, acabaDeReanudar);
            ActualizarVigilantesDeProgreso(dt);

            if (globoRespuesta)
                globoRespuesta.FijarContexto(cam, ocultarPorInterfaz: false, rectTarjeta, rectAviso, tfFigura);
        }

        void ActualizarRespuestasDeVendedores(float dt, bool acabaDeReanudar)
        {
            if (respuestasActivas.Count == 0)
            {
                if (globoRespuesta && globoRespuesta.Visible)
                    globoRespuesta.Ocultar();
                return;
            }

            bufferClavesTemp.Clear();
            foreach (string id in respuestasActivas.Keys) bufferClavesTemp.Add(id);

            bool algunGloboActivo = false;

            for (int i = 0; i < bufferClavesTemp.Count; i++)
            {
                string id = bufferClavesTemp[i];
                if (!respuestasActivas.TryGetValue(id, out EstadoRespuestaActiva st)) continue;

                bool mismaHoja = st.Puesto != null && st.Puesto.DibujoColgado == st.Dibujo && !st.Puesto.EstaRehecho;
                if (!st.HojaDescolgada && !mismaHoja)
                {
                    st.Vendedor?.DetenerInmediato();
                    respuestasActivas.Remove(id);
                    continue;
                }

                st.TiempoRespuesta += dt;

                // En el momento exacto en que el brazo empieza a señalar, refuerza sonido y pulso del oficio.
                if (!st.PulsoSenalOficioDisparado && st.Vendedor && st.Vendedor.EstaSenalando)
                {
                    st.PulsoSenalOficioDisparado = true;
                    if (pulsosPorPuesto.TryGetValue(id, out PulsoOficioMercado pulso) && pulso)
                        pulso.SenalarOficio(Mathf.Max(1.8f, LogicaRespuestaMercado.DuracionRespuestaVendedor - st.TiempoRespuesta + 0.35f), bancoSonido);
                }

                if (st.TiempoRestanteFrase > 0f)
                {
                    st.TiempoRestanteFrase = Mathf.Max(0f, st.TiempoRestanteFrase - dt);
                    if (st.TiempoRestanteFrase > 0.04f)
                    {
                        algunGloboActivo = true;
                        if (acabaDeReanudar && globoRespuesta && !string.IsNullOrEmpty(st.ClaveFrase))
                            globoRespuesta.Mostrar(st.ClaveFrase, st.Vendedor, st.AnclaCabezaRespaldo, st.PuntoOficio, 0.65f);
                    }
                }

                bool ceboSilueta = EsCeboParaSilueta(st.Puesto);
                st.Vendedor?.ActualizarBanderaDescolgar(!ceboSilueta);

                if (!st.HojaDescolgada && st.TiempoRespuesta >= LogicaRespuestaMercado.DuracionRespuestaVendedor)
                {
                    if (ceboSilueta)
                    {
                        st.EsperandoFinDeCebo = true;
                    }
                    else
                    {
                        DescolgarYDejarHojaAlPie(st.Puesto, st.Dibujo, conservarTestigosPez: true);
                        st.HojaDescolgada = true;
                    }
                }

                bool fraseTerminada = st.TiempoRestanteFrase <= 0f;
                bool gestoTerminado = !st.Vendedor || (!st.Vendedor.EstaRespondiendo && !st.Vendedor.EstaVolviendo);
                if (st.HojaDescolgada && fraseTerminada && gestoTerminado)
                {
                    respuestasActivas.Remove(id);
                }
                else if (st.EsperandoFinDeCebo && !mismaHoja)
                {
                    respuestasActivas.Remove(id);
                }
            }

            if (!algunGloboActivo && globoRespuesta && globoRespuesta.Visible)
                globoRespuesta.Ocultar();
        }

        void ActualizarPistaDeCelebracion(float dt, bool acabaDeReanudar)
        {
            if (pistaCelebracionActiva == null) return;

            if (!pistaCelebracionActiva.Mostrada)
            {
                pistaCelebracionActiva.RetrasoRestante -= dt;
                if (pistaCelebracionActiva.RetrasoRestante <= 0f)
                {
                    pistaCelebracionActiva.Mostrada = true;
                    Transform ancla = pistaCelebracionActiva.AnclaPersona
                        ? pistaCelebracionActiva.AnclaPersona
                        : ElegirPersonaParaPistaCelebracion(null);
                    pistaCelebracionActiva.AnclaPersona = ancla;
                    globos?.Mostrar(
                        pistaCelebracionActiva.ClavePista,
                        ancla,
                        Vector3.up * 2.80f,
                        pistaCelebracionActiva.TiempoRestanteGlobo);
                }
                return;
            }

            pistaCelebracionActiva.TiempoRestanteGlobo -= dt;
            if (pistaCelebracionActiva.TiempoRestanteGlobo <= 0f)
            {
                pistaCelebracionActiva = null;
                return;
            }

            if (acabaDeReanudar && pistaCelebracionActiva.TiempoRestanteGlobo > 0.08f)
            {
                globos?.Mostrar(
                    pistaCelebracionActiva.ClavePista,
                    pistaCelebracionActiva.AnclaPersona,
                    Vector3.up * 2.80f,
                    pistaCelebracionActiva.TiempoRestanteGlobo);
            }
        }

        void ActualizarVigilantesDeProgreso(float dt)
        {
            if (vigilantesProgreso.Count == 0) return;

            bufferClavesTemp.Clear();
            foreach (string id in vigilantesProgreso.Keys) bufferClavesTemp.Add(id);

            for (int i = 0; i < bufferClavesTemp.Count; i++)
            {
                string id = bufferClavesTemp[i];
                if (!vigilantesProgreso.TryGetValue(id, out VigilanteProgresoPuesto vig)) continue;

                PuestoMercadoJuego p = vig.Puesto;
                if (p == null || p.DibujoColgado != vig.Dibujo || vig.Regla == null)
                {
                    DetenerAccionSustitutivaDePlazo(id);
                    vigilantesProgreso.Remove(id);
                    continue;
                }

                bool yaResueltoParaUso = RespuestaImpideRehacerDuplicado(p, vig.Regla);
                if (yaResueltoParaUso)
                {
                    DetenerAccionSustitutivaDePlazo(id);
                    vigilantesProgreso.Remove(id);
                    continue;
                }

                vig.TiempoJugable += dt;

                bool amenazadaPorSilueta = silueta && silueta.Activa &&
                    (silueta.AmenazaA(p.IdSigno) ||
                     (p.EsPuestoPrincipal && !p.EstaRehecho && silueta.Estado == EstadoSilueta.Despegando));

                if (amenazadaPorSilueta)
                {
                    if (vig.AccionSustitutivaIniciada)
                    {
                        DetenerAccionSustitutivaDePlazo(id);
                        vig.AccionSustitutivaIniciada = false;
                        vig.TiempoAccionSustitutiva = 0f;
                    }
                    continue;
                }

                bool faltanCompradores = p.PersonasContentas < DecisorDeCompraMercado.PersonasParaRehacer;
                if (!vig.AccionSustitutivaIniciada &&
                    LogicaRespuestaMercado.DebeIniciarAccionSustitutiva(vig.TiempoJugable, amenazadaPorSilueta, yaResueltoParaUso, faltanCompradores))
                {
                    vig.AccionSustitutivaIniciada = true;
                    vig.TiempoAccionSustitutiva = 0f;
                    IniciarAccionSustitutivaDePlazo(p, vig.Regla);
                }

                if (vig.AccionSustitutivaIniciada)
                    vig.TiempoAccionSustitutiva += dt;

                if (LogicaRespuestaMercado.PuedeCompletarPlazoConSustitutiva(
                        vig.TiempoJugable, vig.TiempoAccionSustitutiva, amenazadaPorSilueta, yaResueltoParaUso))
                {
                    DetenerAccionSustitutivaDePlazo(id);
                    vigilantesProgreso.Remove(id);
                    VecesProgresoPorPlazo++;
                    if (p.TiempoPrimeraContenta < p.TiempoUltimoColgado)
                        p.RegistrarContenta();
                    ReproducirSfx(sfxContenta, 0.72f);
                    RehacerSignoPorGramatica(p, vig.Regla);
                }
            }
        }

        void DescolgarYDejarHojaAlPie(PuestoMercadoJuego puesto, DibujoSueltoMercado dibujo, bool conservarTestigosPez = false)
        {
            if (puesto == null || dibujo == null || puesto.DibujoColgado != dibujo) return;
            if (conservarTestigosPez)
                NotificarHojaSoltadaPorVendedorSemantica(puesto, dibujo);
            else
                DetenerTestigosAmbiguosEnPuesto(puesto.IdSigno);

            DibujoSueltoMercado descolgado = puesto.DescolgarParaLlevar();
            if (!descolgado) return;

            // Nunca pasa a manos de la figura; cae y reposa plana sobre los adoquines a escala real.
            Vector3 posDejada = LogicaRespuestaMercado.CalcularPosicionDejadaAlPie(
                puesto.PosicionLetreroMundo,
                puesto.PosicionFrente,
                puesto.PosicionSoltarDibujo);
            descolgado.SoltarSueltoEn(posDejada);

            float yawSuelo = puesto.Signo ? puesto.Signo.transform.eulerAngles.y + 18f : 18f;
            HojaCaidaEnSueloMercado caida = ObtenerCaidaCacheada(descolgado);
            if (!caida)
            {
                caida = descolgado.GetComponent<HojaCaidaEnSueloMercado>() ?? descolgado.gameObject.AddComponent<HojaCaidaEnSueloMercado>();
                caidasPorDibujo[descolgado] = caida;
            }
            caida.IniciarCaida(puesto.PosicionLetreroMundo, posDejada, yawSuelo);

            // Coordina con la protección anti-bucle para que pulsar E/botón sin apuntar no la recoja en bucle.
            dibujoProtegidoAlSoltar = descolgado;
            posDibujoAlSoltar = posDejada;
            tiempoDibujoSoltado = Time.time;
            soltadoRequiereReapuntar = true;
            // Quien juega puede seguir pulsando mientras escucha: la hoja no vuelve a la mano hasta dar un paso.
            soltadoRequiereMoverse = figura;
            posFiguraAlSoltarQuienVende = figura ? figura.transform.position : Vector3.zero;

            ReproducirSfx(sfxArrugar, 0.62f);
            RegistrarRespuestaDelMundo(conAvance: false);
            ActualizarObjetivo(notificarSiCambia: true);
        }

        void AsegurarCompradoraCelebrandoEnPuesto(PuestoMercadoJuego puesto, ReglaAciertoPuesto regla)
        {
            if (puesto == null || regla == null) return;

            for (int i = 0; i < compradores.Count; i++)
            {
                CompradorDelMercado c = compradores[i];
                if (c && c.PuestoDestino == puesto && c.Estado == EstadoComprador.ReaccionandoContenta)
                    return;
            }

            tabla.BuscarDemanda(regla.idDemandaNecesaria, out DefinicionDemandaMercado defDem);
            string icono = defDem != null ? defDem.icono : regla.idDibujo;
            CompradorDelMercado mejor = null;
            float menorDist = float.PositiveInfinity;
            for (int i = 0; i < compradores.Count; i++)
            {
                CompradorDelMercado c = compradores[i];
                if (!c || !c.gameObject.activeInHierarchy || c.EnIntercambio) continue;
                if (c.Estado == EstadoComprador.ReaccionandoContenta || c.Estado == EstadoComprador.ReaccionandoDefraudada) continue;
                if (!DecisorDeCompraMercado.PuedeRedirigirseSinCambiarDemanda(c.TieneDemandaMostrada, c.IdDemanda, regla.idDemandaNecesaria))
                    continue;
                float d = DistanciaXZ(c.transform.position, puesto.PosicionFrente);
                if (c.TieneDemandaMostrada && string.Equals(c.IdDemanda, regla.idDemandaNecesaria, StringComparison.Ordinal))
                    d -= 1.5f;
                if (d < menorDist) { menorDist = d; mejor = c; }
            }
            if (mejor)
            {
                bool conservaNube = mejor.TieneNubeActiva || PersonasConNubeActivas < MaximoPersonasConNube;
                string demandaDestino = mejor.TieneDemandaMostrada ? mejor.IdDemanda : regla.idDemandaNecesaria;
                mejor.RedirigirAPuesto(puesto, demandaDestino, conservaNube ? icono : null, mostrarNube: conservaNube);
            }
        }

        Transform ElegirPersonaParaPistaCelebracion(PuestoMercadoJuego puestoCelebrado)
        {
            Vector3 refPos = figura ? figura.transform.position : (puestoCelebrado != null ? puestoCelebrado.PosicionFrente : Vector3.zero);
            CompradorDelMercado mejorVisibleLibre = null;
            float distVisibleLibre = float.PositiveInfinity;
            CompradorDelMercado mejorVisible = null;
            float distVisible = float.PositiveInfinity;
            CompradorDelMercado mejorCualquiera = null;
            float distCualquiera = float.PositiveInfinity;

            for (int i = 0; i < compradores.Count; i++)
            {
                CompradorDelMercado c = compradores[i];
                if (!c || !c.gameObject.activeInHierarchy || c.EnIntercambio) continue;
                float d = DistanciaXZ(c.transform.position, refPos);
                if (d < distCualquiera) { distCualquiera = d; mejorCualquiera = c; }
                if (!EstaALaVista(c.transform.position)) continue;
                if (d < distVisible) { distVisible = d; mejorVisible = c; }
                bool yaHablando = globos && globos.TieneGloboPara(c.transform);
                if (!yaHablando && d < distVisibleLibre) { distVisibleLibre = d; mejorVisibleLibre = c; }
            }

            if (mejorVisibleLibre && distVisibleLibre <= 22f) return mejorVisibleLibre.transform;
            if (mejorVisible && distVisible <= 22f) return mejorVisible.transform;

            Transform anclaPuesto = puestoCelebrado != null && !EstaEnTrato(puestoCelebrado)
                ? BuscarAnclaVendedorDePuesto(puestoCelebrado)
                : null;
            if (anclaPuesto && EstaALaVista(anclaPuesto.position)) return anclaPuesto;
            if (mejorCualquiera && distCualquiera <= 16f) return mejorCualquiera.transform;
            if (anclaPuesto) return anclaPuesto;
            return mejorCualquiera ? mejorCualquiera.transform : (figura ? figura.transform : null);
        }

        void CancelarRespuestaEnPuesto(string idSigno)
        {
            if (string.IsNullOrEmpty(idSigno)) return;
            DetenerTestigosAmbiguosEnPuesto(idSigno);
            if (respuestasActivas.TryGetValue(idSigno, out EstadoRespuestaActiva st))
            {
                st.Vendedor?.DetenerInmediato();
                respuestasActivas.Remove(idSigno);
                if (respuestasActivas.Count == 0 && globoRespuesta)
                    globoRespuesta.Ocultar();
            }
        }

        bool RespuestaEstaActivaEnPuesto(PuestoMercadoJuego puesto) =>
            puesto != null && respuestasActivas.TryGetValue(puesto.IdSigno, out EstadoRespuestaActiva st) && !st.HojaDescolgada;

        bool RespuestaImpideRehacerDuplicado(PuestoMercadoJuego puesto, ReglaAciertoPuesto regla)
        {
            if (puesto == null || regla == null) return true;
            if (rehechosEnCurso.Contains(puesto.IdSigno)) return true;
            if (!puesto.EstaRehecho) return false;
            if (!puesto.PermiteSegundoUso) return true;
            return string.Equals(puesto.IdPersonaRehecha, regla.idPersona, StringComparison.Ordinal);
        }

        bool EsCeboParaSilueta(PuestoMercadoJuego puesto)
        {
            if (puesto == null || !silueta) return false;
            return LogicaRespuestaMercado.DebeQuedarseComoCeboParaSilueta(
                silueta.Activa,
                silueta.Estado,
                silueta.AmenazaA(puesto.IdSigno),
                puesto.EsPuestoPrincipal);
        }

        static Transform BuscarTransformVendedorDePuesto(PuestoMercadoJuego puesto)
        {
            if (puesto?.Signo == null) return null;
            string idPrincipal = puesto.Signo.Datos && puesto.Signo.Datos.usos is { Length: > 0 }
                ? puesto.Signo.Datos.usos[0].idPersona
                : null;

            HabitanteEnEscena[] habitantes = puesto.Signo.GetComponentsInChildren<HabitanteEnEscena>(true);
            for (int i = 0; i < habitantes.Length; i++)
            {
                if (habitantes[i] && !string.IsNullOrEmpty(idPrincipal) &&
                    string.Equals(habitantes[i].IdPersona, idPrincipal, StringComparison.Ordinal))
                    return habitantes[i].transform;
            }
            return habitantes.Length > 0 && habitantes[0] ? habitantes[0].transform : null;
        }

        Transform BuscarPuntoPistaDePuesto(PuestoMercadoJuego puesto, out OficioDePuesto oficio)
        {
            oficio = null;
            if (puesto?.Signo == null) return null;

            oficio = puesto.Signo.GetComponentInChildren<OficioDePuesto>(true);
            if (oficio && oficio.PuntoPista)
                return oficio.PuntoPista;

            if (puntosOficioFallback.TryGetValue(puesto.IdSigno, out Transform punto) && punto)
                return punto;

            return BuscarObjetoOficioAnimable(puesto);
        }

        static Transform CrearOAsegurarPuntoOficioFallback(PuestoMercadoJuego puesto)
        {
            if (puesto?.Signo == null) return null;
            Transform raiz = puesto.Signo.transform;
            string nombre = "PuntoOficioRespaldo_" + puesto.IdSigno;
            Transform existente = raiz.Find(nombre);
            if (existente) return existente;

            // Centro visual exacto del objeto de oficio de cada puesto (coincide con el VolumenDeEncuadre de ConstruirMundo1).
            Vector3 localCentro = puesto.IdSigno switch
            {
                "seco" => new Vector3(-0.65f, 1.72f, 0.72f),
                "vivo" => new Vector3(-0.78f, 1.88f, 0.72f),
                "frito" => new Vector3(-0.92f, 1.66f, 0.72f),
                "hielo" => new Vector3(-0.85f, 1.70f, 0.70f),
                "umbral-cestas" => new Vector3(-1.05f, 0.70f, 0.90f),
                "toldos" => new Vector3(0f, 2.30f, 0.60f),
                _ => Vector3.up * 1.35f,
            };

            var go = new GameObject(nombre);
            go.transform.SetParent(raiz, false);
            go.transform.localPosition = localCentro;
            return go.transform;
        }

        static Transform BuscarObjetoOficioAnimable(PuestoMercadoJuego puesto)
        {
            if (puesto?.Signo == null) return null;
            Transform raiz = puesto.Signo.transform;

            string[] nombresPorId = puesto.IdSigno switch
            {
                "seco" => new[] { "Pez_Colgado", "Secadero" },
                "vivo" => new[] { "Pez_Vivo", "Estanque" },
                "frito" => new[] { "Pez_Frito", "Fogón" },
                "hielo" => new[] { "Pez_Sobre_Hielo", "Hielo" },
                "umbral-cestas" => new[] { "Cesta del mar" },
                "toldos" => new[] { "Lona y tensores" },
                _ => Array.Empty<string>(),
            };

            for (int i = 0; i < nombresPorId.Length; i++)
            {
                Transform t = BuscarHijoPorNombre(raiz, nombresPorId[i]);
                if (t) return t;
            }

            for (int i = 0; i < puesto.Signo.Puntos.Count; i++)
            {
                PuntoDeElemento pt = puesto.Signo.Puntos[i];
                if (pt && pt.Tipo == TipoElementoSigno.Cosa)
                    return pt.transform;
            }
            return raiz;
        }

        static Transform BuscarHijoPorNombre(Transform raiz, string nombre)
        {
            if (!raiz || string.IsNullOrEmpty(nombre)) return null;
            Transform directo = raiz.Find(nombre);
            if (directo) return directo;
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (string.Equals(t.name, nombre, StringComparison.Ordinal))
                    return t;
            return null;
        }

        static Transform BuscarLetreroImpreso(SignoEnEscena signo)
        {
            if (!signo) return null;
            Transform t = signo.transform.Find("Letrero");
            if (t) return t;
            t = signo.transform.Find("Etiqueta mar");
            if (t) return t;
            t = signo.transform.Find("Cenefa del toldo");
            return t;
        }
    }
}
