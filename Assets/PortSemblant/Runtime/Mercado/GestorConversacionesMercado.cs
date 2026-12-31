using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Coordina las diez conversaciones de los recovecos del Mercado:
    /// - Máximo un globo de conversación a la vez.
    /// - Si manda el juego (pista, voz de compradora o puesto), la conversación espera.
    /// - Guarda las conversaciones oídas enteras y enciende/restaura su acuarela (radio 2,2 m).
    /// - Ofrece acceso a los 20 figurantes para la señal de frío y la ayuda global de los 150 s.
    /// </summary>
    public sealed class GestorConversacionesMercado
    {
        static readonly Func<string, string> ResolverTextoCache = TextosDelJuego.Obtener;

        readonly List<ConversacionRecoveco> grupos = new(10);
        readonly List<FiguranteConversacion> figurantes = new(20);

        GloboDeConversacionMercado globo;
        ConversacionRecoveco grupoActivo;

        public IReadOnlyList<ConversacionRecoveco> Grupos => grupos;
        public IReadOnlyList<FiguranteConversacion> Figurantes => figurantes;
        public GloboDeConversacionMercado Globo => globo;
        public ConversacionRecoveco GrupoActivo => grupoActivo;

        public event Action<ConversacionRecoveco> AlOirConversacionEntera;

        public void Configurar(Transform raizMercado, Transform padreRuntime)
        {
            grupos.Clear();
            figurantes.Clear();
            grupoActivo = null;

            ConversacionRecoveco[] encontrados = raizMercado
                ? raizMercado.GetComponentsInChildren<ConversacionRecoveco>(true)
                : UnityEngine.Object.FindObjectsByType<ConversacionRecoveco>(FindObjectsSortMode.None);

            for (int i = 0; i < encontrados.Length; i++)
            {
                ConversacionRecoveco g = encontrados[i];
                if (!g) continue;
                g.AsegurarPreparada();
                grupos.Add(g);
                if (g.FiguranteA) figurantes.Add(g.FiguranteA);
                if (g.FiguranteB) figurantes.Add(g.FiguranteB);
            }

            if (!globo && padreRuntime)
            {
                var go = new GameObject("GloboConversacionMercado");
                go.transform.SetParent(padreRuntime, false);
                globo = go.AddComponent<GloboDeConversacionMercado>();
                globo.Configurar();
            }
        }

        public void SincronizarDesdeProgreso(DatosDeProgreso datos, bool reiniciarEnCurso)
        {
            if (reiniciarEnCurso)
            {
                grupoActivo = null;
                if (globo) globo.Ocultar();
            }

            for (int i = 0; i < grupos.Count; i++)
            {
                ConversacionRecoveco g = grupos[i];
                if (!g || g.Logica == null) continue;
                bool oida = datos != null && datos.CharlaEstaOida(g.IdCharla);
                if (oida)
                {
                    if (!g.Logica.YaOidaEntera) g.Logica.RestaurarYaOida();
                    g.ActivarColor(inmediatoSeco: true);
                }
                else if (reiniciarEnCurso)
                {
                    g.Logica.Reiniciar();
                    g.RetirarColor();
                    g.SilenciarVisualYAudio();
                }
            }
        }

        public void SilenciarTodo()
        {
            if (globo) globo.Ocultar();
            for (int i = 0; i < grupos.Count; i++)
                grupos[i]?.SilenciarVisualYAudio();
        }

        public void Actualizar(
            float dt,
            Transform figura,
            Camera camara,
            bool bloqueadoPorMenuOCuadro,
            bool juegoHablando,
            RectTransform tarjetaObjetivo,
            Func<string, string> elegirClaveAyudaParaGrupo)
        {
            if (bloqueadoPorMenuOCuadro || !figura)
            {
                if (globo) globo.Ocultar();
                for (int i = 0; i < grupos.Count; i++)
                    grupos[i]?.SilenciarVisualYAudio();
                return;
            }

            // Si el grupo activo dejó de hablar (p. ej. se alejó o terminó), libera el turno.
            if (grupoActivo && grupoActivo.Logica != null &&
                grupoActivo.Logica.Estado is EstadoConversacion.Inactiva or EstadoConversacion.Descansando or EstadoConversacion.PausadaPorLejania)
            {
                grupoActivo.SilenciarVisualYAudio();
                grupoActivo = null;
            }

            // Si nadie ocupa el globo, busca el grupo más cercano que pueda arrancar o reanudar (< 6,5 m + línea de paso).
            ConversacionRecoveco candidato = grupoActivo;
            bool losCandidatoVerificado = false;
            if (!candidato)
            {
                float menorDist = float.PositiveInfinity;
                for (int i = 0; i < grupos.Count; i++)
                {
                    ConversacionRecoveco g = grupos[i];
                    if (!g || g.Logica == null) continue;
                    if (g.Logica.Estado == EstadoConversacion.Descansando) continue;
                    float d = g.DistanciaHorizontalA(figura.position);
                    if (d < LogicaConversacion.DistanciaInicio && d < menorDist && g.HayLineaDePaso(figura))
                    {
                        menorDist = d;
                        candidato = g;
                        losCandidatoVerificado = true;
                    }
                }
            }

            for (int i = 0; i < grupos.Count; i++)
            {
                ConversacionRecoveco g = grupos[i];
                if (!g || g.Logica == null) continue;

                float dist = g.DistanciaHorizontalA(figura.position);
                bool esElElegido = (g == candidato);
                bool los = esElElegido && dist < LogicaConversacion.DistanciaInicio &&
                           (losCandidatoVerificado || g.HayLineaDePaso(figura));

                EventoConversacion ev = g.Logica.Avanzar(
                    dt,
                    dist,
                    los,
                    juegoHablando,
                    puedeOcuparGlobo: esElElegido,
                    resolverTexto: ResolverTextoCache,
                    elegirClaveAyudaPorId: elegirClaveAyudaParaGrupo);

                if (g.Logica.EstaActiva)
                    grupoActivo = g;
                else if (grupoActivo == g && g.Logica.Estado != EstadoConversacion.PausadaPorJuego)
                    grupoActivo = null;

                if (ev == EventoConversacion.TerminadaPrimeraVez)
                {
                    g.ActivarColor(inmediatoSeco: false);
                    AlOirConversacionEntera?.Invoke(g);
                }

                g.AplicarGestosDeTurno();
            }

            if (globo)
            {
                if (grupoActivo && grupoActivo.Hablando && !juegoHablando)
                {
                    globo.Mostrar(
                        grupoActivo.Logica.ClaveFraseActual,
                        grupoActivo.AnclaHablanteActual,
                        Vector3.up * grupoActivo.AlturaGloboActual,
                        esHablanteB: grupoActivo.Logica.HablanteActualEsB);
                    globo.Actualizar(camara, figura, ocultarPorInterfazOJuego: false, tarjeta: tarjetaObjetivo);
                }
                else
                {
                    globo.Ocultar();
                }
            }
        }

        public FiguranteConversacion BuscarFiguranteMasCercano(Vector3 pos, out float distancia)
        {
            FiguranteConversacion mejor = null;
            distancia = float.PositiveInfinity;
            for (int i = 0; i < figurantes.Count; i++)
            {
                FiguranteConversacion f = figurantes[i];
                if (!f || !f.gameObject.activeInHierarchy) continue;
                float d = Vector2.Distance(new Vector2(f.transform.position.x, f.transform.position.z), new Vector2(pos.x, pos.z));
                if (d < distancia) { distancia = d; mejor = f; }
            }
            return mejor;
        }

        public ConversacionRecoveco BuscarPorId(string idCharla)
        {
            for (int i = 0; i < grupos.Count; i++)
                if (grupos[i] && string.Equals(grupos[i].IdCharla, idCharla, StringComparison.Ordinal))
                    return grupos[i];
            return null;
        }
    }
}
