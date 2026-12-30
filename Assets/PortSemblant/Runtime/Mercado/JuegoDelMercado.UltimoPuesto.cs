using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using PortSemblant.Mercado.Intercambio;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// La pista de la tarjeta avanza con lo que se sabe de esta partida, y cuando falta un solo
    /// letrero quienes ya tienen el suyo cuentan cómo era ese oficio, dónde queda y qué buscar.
    /// </summary>
    public sealed partial class JuegoDelMercado
    {
        enum FraseDeComerciante { Memoria, Direccion, Escondite, Fin }

        readonly Dictionary<string, float> esperaPorComerciante = new(StringComparer.Ordinal);
        readonly List<string> bufferComerciantes = new(6);
        PuestoMercadoJuego comercianteHablando;
        FraseDeComerciante fraseComerciante = FraseDeComerciante.Fin;
        float restoFraseComerciante;

        /// <summary>Tratos mano a mano; se anota solo al enlazarse. Quien está en uno no habla.</summary>
        internal GestorDeIntercambioMercado Intercambio { get; set; }

        bool EstaEnTrato(PuestoMercadoJuego puesto) =>
            puesto != null && Intercambio && Intercambio.TratoEnCurso &&
            string.Equals(Intercambio.IdSignoActivo, puesto.IdSigno, StringComparison.Ordinal);

        public string IdUltimoPuestoPendiente => LogicaUltimoPuestoMercado.IdPendiente(EstadoProgreso);
        public string UltimaClaveMemoriaComerciante { get; private set; } = string.Empty;
        public string UltimaClaveDireccionComerciante { get; private set; } = string.Empty;
        public string UltimaClaveEsconditeComerciante { get; private set; } = string.Empty;
        public string UltimoComercianteQueAyudo { get; private set; } = string.Empty;
        public int FaseDePistaActual { get; private set; }

        /// <summary>Clave que la tarjeta muestra en lugar del rumor fijo de una búsqueda.</summary>
        string ElegirClaveDePista(IBusquedaDelMercado busqueda)
        {
            FaseDePistaActual = 0;
            if (busqueda == null) return null;

            FaseDePistaActual = LogicaUltimoPuestoMercado.Fase(
                escaleraAyuda.TiempoSinAvance, OpcionesDelJuego.AyudaMercado == ModoAyudaMercado.Completa);

            BusquedaSarten sarten = busqueda as BusquedaSarten;
            bool rodando = sarten != null && sarten.Huyendo;
            bool probada = sarten != null && sarten.SartenMudaDelatadaPorSonido;
            string zona = FaseDePistaActual == 1 ? ConstruirContextoDeBusqueda(busqueda).ClaveComentario : null;
            string escondite = FaseDePistaActual < 2
                ? null
                : sarten != null ? ClaveCuentaDeLaMuda(sarten) : busqueda.ClavePistaClara;

            return LogicaUltimoPuestoMercado.ClaveDePista(
                FaseDePistaActual, busqueda.ClaveRumor, zona, escondite, rodando, probada);
        }

        static string ClaveCuentaDeLaMuda(BusquedaSarten sarten)
        {
            int inicio = sarten.IndiceGanador / 4 * 4;
            if (inicio + 4 > sarten.Sartenes.Count) return sarten.ClavePistaClara;
            for (int i = inicio; i < inicio + 4; i++)
                if (!sarten.Sartenes[i]) return sarten.ClavePistaClara;

            bool ladoOeste = sarten.IndiceGanador < 4;
            float zM = sarten.SartenMuda.PuntoAnclaMundo.z;
            float z0 = sarten.Sartenes[inicio].PuntoAnclaMundo.z;
            float z1 = sarten.Sartenes[inicio + 1].PuntoAnclaMundo.z;
            float z2 = sarten.Sartenes[inicio + 2].PuntoAnclaMundo.z;
            float z3 = sarten.Sartenes[inicio + 3].PuntoAnclaMundo.z;

            string claveConCuerda = LogicaUltimoPuestoMercado.ClaveCuentaDeSarten(ladoOeste, zM, z0, z1, z2, z3);
            if (!string.Equals(TextosDelJuego.Obtener(claveConCuerda), claveConCuerda, StringComparison.Ordinal))
                return claveConCuerda;

            return LogicaUltimoPuestoMercado.ClaveCuentaDeSarten(zM, z0, z1, z2, z3);
        }

        void ActualizarUltimoPuesto(float dt, bool bloqueado)
        {
            if (bloqueado || !figura || !globos) return;

            string pendiente = IdUltimoPuestoPendiente;
            if (string.IsNullOrEmpty(LogicaUltimoPuestoMercado.ClaveMemoria(pendiente)) ||
                OpcionesDelJuego.AyudaMercado != ModoAyudaMercado.Completa ||
                !puestosPorId.TryGetValue(pendiente, out PuestoMercadoJuego destino))
            {
                LimpiarUltimoPuesto();
                return;
            }

            DescontarEsperasDeComerciantes(dt);

            // Quien contesta a una hoja equivocada o celebra tiene la palabra.
            if (TieneRespuestaVendedorActiva() || pistaCelebracionActiva != null) return;

            Vector3 posFig = figura.transform.position;
            if (comercianteHablando != null)
            {
                if (EstaEnTrato(comercianteHablando))
                {
                    // El trato lo interrumpe; al terminar puede empezar de nuevo sin espera.
                    esperaPorComerciante.Remove(comercianteHablando.IdSigno);
                    CortarComerciante();
                    return;
                }

                if (comercianteHablando.DistanciaHorizontal(posFig) > LogicaUltimoPuestoMercado.DistanciaCortar)
                {
                    CortarComerciante();
                    return;
                }

                if (restoFraseComerciante > 0f)
                {
                    restoFraseComerciante -= dt;
                    // La hebra parte de quien habla y se tiende hacia el puesto que falta.
                    if (fraseComerciante == FraseDeComerciante.Direccion && efectosAyuda)
                        efectosAyuda.ActualizarHebraAuxiliar(true, PuntoDeVoz(comercianteHablando), destino.PosicionLetreroMundo);
                    if (restoFraseComerciante > 0f) return;
                    if (efectosAyuda) efectosAyuda.ActualizarHebraAuxiliar(false, Vector3.zero, Vector3.zero);
                    fraseComerciante++;
                }

                if (globos.GlobosActivos >= GloboDePapelMercado.MaximoGlobos) return;
                DecirFraseDeComerciante(destino);
                return;
            }

            if (globos.GlobosActivos >= GloboDePapelMercado.MaximoGlobos) return;
            PuestoMercadoJuego cercano = BuscarComercianteQueAyude(posFig, destino);
            if (cercano == null) return;

            comercianteHablando = cercano;
            fraseComerciante = FraseDeComerciante.Memoria;
            UltimoComercianteQueAyudo = cercano.IdSigno;
            esperaPorComerciante[cercano.IdSigno] = LogicaUltimoPuestoMercado.EsperaMismoPuesto;
            DecirFraseDeComerciante(destino);
        }

        /// <summary>Quien ya tiene letrero propio, o quien todavía lo espera si la figura está ante ese puesto.</summary>
        PuestoMercadoJuego BuscarComercianteQueAyude(Vector3 posFig, PuestoMercadoJuego destino)
        {
            PuestoMercadoJuego mejor = null;
            float menor = LogicaUltimoPuestoMercado.AlcanceAyuda;
            for (int i = 0; i < puestos.Count; i++)
            {
                PuestoMercadoJuego p = puestos[i];
                if (p == null || !(p.EsUmbral || p.EsPuestoPrincipal)) continue;
                if (!p.EstaRehecho && p != destino) continue;
                if (EstaEnTrato(p)) continue;
                if (esperaPorComerciante.ContainsKey(p.IdSigno)) continue;
                float d = p.DistanciaHorizontal(posFig);
                if (d >= menor) continue;
                menor = d;
                mejor = p;
            }
            return mejor;
        }

        void DecirFraseDeComerciante(PuestoMercadoJuego destino)
        {
            string clave = string.Empty;
            while (string.IsNullOrEmpty(clave) && fraseComerciante != FraseDeComerciante.Fin)
            {
                clave = ClaveDeFraseActual(destino);
                if (string.IsNullOrEmpty(clave)) fraseComerciante++;
            }

            if (string.IsNullOrEmpty(clave))
            {
                CortarComerciante();
                return;
            }

            restoFraseComerciante = LogicaUltimoPuestoMercado.SegundosPorFrase;
            globos.Mostrar(clave, BuscarAnclaVendedorDePuesto(comercianteHablando), Vector3.up * 2.45f, restoFraseComerciante);
            RegistrarRespuestaDelMundo(conAvance: false);
        }

        string ClaveDeFraseActual(PuestoMercadoJuego destino)
        {
            switch (fraseComerciante)
            {
                case FraseDeComerciante.Memoria:
                    return UltimaClaveMemoriaComerciante = LogicaUltimoPuestoMercado.ClaveMemoria(destino.IdSigno);

                case FraseDeComerciante.Direccion:
                    if (comercianteHablando == destino) return string.Empty;
                    if (oficiosPorIdAyuda.TryGetValue(destino.IdSigno, out OficioDePuesto oficio) && oficio)
                        oficio.SenalarPista(LogicaUltimoPuestoMercado.SegundosPorFrase);
                    return UltimaClaveDireccionComerciante = LogicaUltimoPuestoMercado.ClaveDireccion(
                        comercianteHablando.PosicionLetreroMundo, destino.PosicionLetreroMundo, comercianteHablando.EsUmbral);

                case FraseDeComerciante.Escondite:
                    // Se resuelve ahora: la sartén pudo empezar a rodar mientras hablaba.
                    ContextoAyudaMercado ctx = ResolverContextoDeAyuda();
                    if (ctx.Situacion == SituacionAyudaMercado.HojaBuenaEnMano) return string.Empty;
                    return UltimaClaveEsconditeComerciante = ctx.ClaveComentario ?? string.Empty;

                default:
                    return string.Empty;
            }
        }

        static Vector3 PuntoDeVoz(PuestoMercadoJuego puesto)
        {
            Transform ancla = BuscarAnclaVendedorDePuesto(puesto);
            return ancla ? ancla.position + Vector3.up * 1.4f : puesto.PosicionLetreroMundo;
        }

        void DescontarEsperasDeComerciantes(float dt)
        {
            if (esperaPorComerciante.Count == 0) return;
            bufferComerciantes.Clear();
            foreach (string id in esperaPorComerciante.Keys) bufferComerciantes.Add(id);
            for (int i = 0; i < bufferComerciantes.Count; i++)
            {
                string id = bufferComerciantes[i];
                float resto = esperaPorComerciante[id] - dt;
                if (resto <= 0f) esperaPorComerciante.Remove(id);
                else esperaPorComerciante[id] = resto;
            }
        }

        void CortarComerciante()
        {
            if (comercianteHablando != null && fraseComerciante == FraseDeComerciante.Direccion && efectosAyuda)
                efectosAyuda.ActualizarHebraAuxiliar(false, Vector3.zero, Vector3.zero);
            comercianteHablando = null;
            fraseComerciante = FraseDeComerciante.Fin;
            restoFraseComerciante = 0f;
        }

        void LimpiarUltimoPuesto()
        {
            CortarComerciante();
            esperaPorComerciante.Clear();
        }
    }
}
