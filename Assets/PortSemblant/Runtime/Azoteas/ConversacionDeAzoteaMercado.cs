using System;
using PortSemblant.Marco;
using PortSemblant.Mercado;
using UnityEngine;

namespace PortSemblant.Azoteas
{
    public enum EstadoCharlaAzotea
    {
        Inactiva = 0,
        Hablando = 1,
        Pausada = 2,
        Descansando = 3,
    }

    /// <summary>
    /// Conversación viva entre la pareja de una azotea del Mercado (<c>azotea-mercado-sabana</c> o
    /// <c>azotea-mercado-trenzar</c>). Se monta automáticamente al cargar la escena:
    /// - Al acercarse la figura arriba, siguen con su gesto (<see cref="ParejaAzotea"/> intacto) y hablan entre ellas,
    ///   nunca a cámara.
    /// - Usan <see cref="GloboDeConversacionMercado"/> (globo existente) y <see cref="MurmulloDeVoz"/> espacial.
    /// - Cuentan un oficio sin resolver y dónde han visto algo según el escondite REAL y la semilla; con todo resuelto,
    ///   hablan de su vida.
    /// - Respetan pausa, guardar/cargar, tres idiomas y movimiento reducido; nunca cuentan como avance ni abren salidas.
    /// </summary>
    [DefaultExecutionOrder(30)]
    public sealed class ConversacionDeAzoteaMercado : MonoBehaviour
    {
        public const float SegundosDescanso = 22.0f;

        RefugioAzotea refugio;
        CoordinadorAzoteasMercado coordinador;

        Transform cuelloA, cabezaA;
        Transform cuelloB, cabezaB;
        Transform anclaGloboA, anclaGloboB;
        MurmulloDeVoz murmulloA;
        MurmulloDeVoz murmulloB;

        EstadoCharlaAzotea estado = EstadoCharlaAzotea.Inactiva;
        DialogoAzoteaElegido dialogoActual;
        DialogoAzoteaElegido? ultimoCompletado;
        int indiceTurno;
        float tiempoRestanteTurno;
        float tiempoDescanso;
        float relojHabla;
        int vecesCompletada;
        bool forzadaParaCaptura;
        string claveCaptura = string.Empty;
        bool hablanteBCaptura;

        public RefugioAzotea Refugio => refugio;
        public string IdAzotea => refugio ? refugio.IdAzotea : string.Empty;
        public EstadoCharlaAzotea Estado => estado;
        public bool Hablando => forzadaParaCaptura || estado == EstadoCharlaAzotea.Hablando;
        public string ClaveFraseActual
        {
            get
            {
                if (forzadaParaCaptura) return claveCaptura;
                if (estado != EstadoCharlaAzotea.Hablando || dialogoActual.Turnos == null ||
                    indiceTurno < 0 || indiceTurno >= dialogoActual.Turnos.Length)
                    return string.Empty;
                return dialogoActual.Turnos[indiceTurno].ClaveTexto;
            }
        }

        public bool HablanteActualEsB
        {
            get
            {
                if (forzadaParaCaptura) return hablanteBCaptura;
                if (estado != EstadoCharlaAzotea.Hablando || dialogoActual.Turnos == null ||
                    indiceTurno < 0 || indiceTurno >= dialogoActual.Turnos.Length)
                    return false;
                return dialogoActual.Turnos[indiceTurno].HablanteEsB;
            }
        }

        public DialogoAzoteaElegido DialogoActual => dialogoActual;
        public DialogoAzoteaElegido? UltimoDialogoCompletado => ultimoCompletado;
        public int VecesCompletada => vecesCompletada;
        public bool EnDescanso => estado == EstadoCharlaAzotea.Descansando;
        public Transform AnclaHablanteActual
        {
            get
            {
                if (!refugio || !refugio.Pareja) return transform;
                Transform ancla = HablanteActualEsB ? anclaGloboB : anclaGloboA;
                if (ancla) return ancla;
                Transform p = HablanteActualEsB ? refugio.Pareja.PersonaB : refugio.Pareja.PersonaA;
                return p ? p : transform;
            }
        }

        public float AlturaGloboActual
        {
            get
            {
                if (anclaGloboA || anclaGloboB) return 2.06f;
                if (!refugio || !refugio.Pareja) return 1.88f;
                if (refugio.Pareja.Accion == AccionAzotea.Trenzar)
                    return HablanteActualEsB ? 1.62f : 1.78f;
                return 1.92f;
            }
        }

        /// <summary>Coloca las anclas de globo alineadas con la cabeza real de cada hablante.</summary>
        public void SincronizarAnclasDeGlobo()
        {
            if (!refugio || !refugio.Pareja) return;
            if (!cabezaA || !cabezaB || !anclaGloboA || !anclaGloboB) PrepararCabezasYVoces();

            // GloboDeConversacionMercado proyecta cabezaMundo = ancla + up * (offset.y - 0.28f).
            // Con offset.y = 2.06 y ancla.y = cabeza.y - 1.56, el globo despeja ambas cabezas
            // mientras el rabillo apunta exactamente a la cabeza de quien habla.
            if (anclaGloboA && cabezaA)
                anclaGloboA.position = new Vector3(cabezaA.position.x, cabezaA.position.y - 1.56f, cabezaA.position.z);
            if (anclaGloboB && cabezaB)
                anclaGloboB.position = new Vector3(cabezaB.position.x, cabezaB.position.y - 1.56f, cabezaB.position.z);
        }

        public void Configurar(RefugioAzotea refugioAzotea, CoordinadorAzoteasMercado coord)
        {
            refugio = refugioAzotea;
            coordinador = coord;
            PrepararCabezasYVoces();
        }

        public void ReiniciarPorCambioDeSemillaOProgreso()
        {
            if (forzadaParaCaptura) return;
            estado = EstadoCharlaAzotea.Inactiva;
            dialogoActual = default;
            indiceTurno = 0;
            tiempoRestanteTurno = 0f;
            tiempoDescanso = 0f;
            SilenciarMurmullos();
        }

        public void InterrumpirDescansoSiCambioEstado()
        {
            if (estado == EstadoCharlaAzotea.Descansando)
            {
                tiempoDescanso = 0f;
                estado = EstadoCharlaAzotea.Inactiva;
            }
        }

        public void SilenciarMurmullos()
        {
            if (murmulloA) murmulloA.FijarHablando(false);
            if (murmulloB) murmulloB.FijarHablando(false);
        }

        /// <summary>Fija una frase determinista únicamente para las capturas visuales de revisión.</summary>
        public void FijarParaCaptura(string claveTexto, bool esHablanteB)
        {
            forzadaParaCaptura = true;
            claveCaptura = claveTexto ?? string.Empty;
            hablanteBCaptura = esHablanteB;
            SilenciarMurmullos();
        }

        public void SoltarCaptura()
        {
            forzadaParaCaptura = false;
            claveCaptura = string.Empty;
            SilenciarMurmullos();
        }

        public void AvanzarTurno(
            float dt,
            bool figuraArribaEnPie,
            bool bloqueado,
            bool otroGloboMandando,
            Func<DialogoAzoteaElegido> construirDialogo,
            Action<DialogoAzoteaElegido> alCompletar)
        {
            if (forzadaParaCaptura) return;

            if (bloqueado)
            {
                // En pausa, encuadre o transición: mantiene el punto exacto sin avanzar ni perder la charla.
                SilenciarMurmullos();
                return;
            }

            if (estado == EstadoCharlaAzotea.Descansando)
            {
                SilenciarMurmullos();
                tiempoDescanso -= dt;
                if (tiempoDescanso <= 0f)
                {
                    tiempoDescanso = 0f;
                    estado = EstadoCharlaAzotea.Inactiva;
                }
                return;
            }

            if (!figuraArribaEnPie)
            {
                if (estado == EstadoCharlaAzotea.Hablando)
                    estado = EstadoCharlaAzotea.Pausada;
                SilenciarMurmullos();
                return;
            }

            if (otroGloboMandando)
            {
                if (estado == EstadoCharlaAzotea.Hablando)
                    estado = EstadoCharlaAzotea.Pausada;
                SilenciarMurmullos();
                return;
            }

            if (estado == EstadoCharlaAzotea.Pausada)
            {
                if (dialogoActual.Turnos != null && indiceTurno < dialogoActual.Turnos.Length)
                {
                    estado = EstadoCharlaAzotea.Hablando;
                    tiempoRestanteTurno = Mathf.Max(tiempoRestanteTurno, 1.0f);
                    ActualizarMurmullos();
                    return;
                }
                estado = EstadoCharlaAzotea.Inactiva;
            }

            if (estado == EstadoCharlaAzotea.Inactiva)
            {
                DialogoAzoteaElegido elegido = construirDialogo != null ? construirDialogo() : default;
                if (elegido.Turnos == null || elegido.Turnos.Length == 0)
                {
                    SilenciarMurmullos();
                    return;
                }

                dialogoActual = elegido;
                indiceTurno = 0;
                tiempoRestanteTurno = CalcularDuracionTurno(dialogoActual.Turnos[0].ClaveTexto);
                estado = EstadoCharlaAzotea.Hablando;
                ActualizarMurmullos();
                return;
            }

            // En marcha: consume el turno actual y pasa al siguiente hablante.
            relojHabla += dt;
            ActualizarMurmullos();
            tiempoRestanteTurno -= dt;
            if (tiempoRestanteTurno > 0f) return;

            indiceTurno++;
            if (dialogoActual.Turnos != null && indiceTurno < dialogoActual.Turnos.Length)
            {
                tiempoRestanteTurno = CalcularDuracionTurno(dialogoActual.Turnos[indiceTurno].ClaveTexto);
                ActualizarMurmullos();
                return;
            }

            // Conversación terminada.
            ultimoCompletado = dialogoActual;
            vecesCompletada++;
            estado = EstadoCharlaAzotea.Descansando;
            tiempoDescanso = SegundosDescanso;
            indiceTurno = 0;
            tiempoRestanteTurno = 0f;
            SilenciarMurmullos();
            alCompletar?.Invoke(dialogoActual);
        }

        void Update()
        {
            // Mientras conversan entre ellas, mantienen su trabajo sin girar a mirar la cámara.
            if (Hablando && refugio && refugio.Pareja)
                refugio.Pareja.FijarLlegadaFigura(false, null);
        }

        void LateUpdate()
        {
            if (!refugio || !refugio.Pareja) return;
            if (!Hablando || (coordinador && coordinador.EstaBloqueado))
            {
                SincronizarAnclasDeGlobo();
                return;
            }

            // Aplica solo un ligero gesto conversacional en cabeza (en ejes de la persona, sin tocar Pecho ni brazos),
            // preservando la orientación de reposo del esqueleto Blender y el contacto de manos < 2 cm de ParejaAzotea.
            Transform pA = refugio.Pareja.PersonaA;
            Transform pB = refugio.Pareja.PersonaB;
            if (!pA || !pB) return;

            if (!cabezaA || !cabezaB) PrepararCabezasYVoces();

            bool hablaB = HablanteActualEsB;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float pulso = reducir ? 0f : Mathf.Sin(relojHabla * 5.2f);
            float asiente = reducir ? 0f : Mathf.Sin(relojHabla * 2.5f);

            if (refugio.Pareja.Accion == AccionAzotea.Sabana)
            {
                // Frente a frente: en reposo (saludo=0) ya se miran entre sí por encima de la sábana.
                AplicarGestoCabezaSeguro(pA, cabezaA, yawGrados: !hablaB ? pulso * 2.2f : 0f,
                    pitchGrados: !hablaB ? pulso * 3.8f : asiente * 4.2f);
                AplicarGestoCabezaSeguro(pB, cabezaB, yawGrados: hablaB ? pulso * 2.2f : 0f,
                    pitchGrados: hablaB ? pulso * 3.8f : asiente * 4.2f);
            }
            else
            {
                // Trenzar: A detrás mira hacia la trenza y asiente; B gira suavemente un perfil hacia A (no a cámara).
                AplicarGestoCabezaSeguro(pA, cabezaA, yawGrados: !hablaB ? pulso * 2.0f : 0f,
                    pitchGrados: !hablaB ? pulso * 3.2f : asiente * 3.0f);
                AplicarGestoCabezaSeguro(pB, cabezaB, yawGrados: hablaB ? 24f : 16f,
                    pitchGrados: -3f + (hablaB ? pulso * 2.5f : asiente * 3.0f));
            }

            SincronizarAnclasDeGlobo();
        }

        void OnDisable() => SilenciarMurmullos();

        void PrepararCabezasYVoces()
        {
            if (!refugio || !refugio.Pareja) return;
            Transform pA = refugio.Pareja.PersonaA;
            Transform pB = refugio.Pareja.PersonaB;

            cuelloA = BuscarHueso(pA, "Cuello");
            cabezaA = BuscarHueso(pA, "Cabeza");
            cuelloB = BuscarHueso(pB, "Cuello");
            cabezaB = BuscarHueso(pB, "Cabeza");

            if (!anclaGloboA)
            {
                var goA = new GameObject("AnclaGloboAzoteaA");
                goA.transform.SetParent(transform, false);
                anclaGloboA = goA.transform;
            }
            if (!anclaGloboB)
            {
                var goB = new GameObject("AnclaGloboAzoteaB");
                goB.transform.SetParent(transform, false);
                anclaGloboB = goB.transform;
            }

            bool esSabana = string.Equals(refugio.IdAzotea, LogicaPistasDeAzotea.IdAzoteaSabana, StringComparison.Ordinal);
            if (pA && !murmulloA) murmulloA = CrearMurmullo(pA, esSabana ? 6401 : 6403);
            if (pB && !murmulloB) murmulloB = CrearMurmullo(pB, esSabana ? 6402 : 6404);
        }

        void ActualizarMurmullos()
        {
            bool activo = estado == EstadoCharlaAzotea.Hablando;
            bool hablaB = HablanteActualEsB;
            if (murmulloA) murmulloA.FijarHablando(activo && !hablaB);
            if (murmulloB) murmulloB.FijarHablando(activo && hablaB);
        }

        static MurmulloDeVoz CrearMurmullo(Transform persona, int semilla)
        {
            Transform existente = persona.Find("MurmulloAzotea");
            if (existente && existente.TryGetComponent(out MurmulloDeVoz m))
                return m;

            var go = new GameObject("MurmulloAzotea");
            go.transform.SetParent(persona, false);
            go.transform.localPosition = new Vector3(0f, 1.48f, 0.10f);
            var comp = go.AddComponent<MurmulloDeVoz>();
            comp.Configurar(semilla);
            return comp;
        }

        static Transform BuscarHueso(Transform raiz, string nombre)
        {
            if (!raiz) return null;
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre || t.name.Replace('_', '.') == nombre)
                    return t;
            return null;
        }

        static void AplicarGestoCabezaSeguro(Transform raizPersona, Transform cabeza, float yawGrados, float pitchGrados)
        {
            if (!raizPersona || !cabeza) return;
            Quaternion delta = Quaternion.AngleAxis(yawGrados, raizPersona.up)
                             * Quaternion.AngleAxis(pitchGrados, raizPersona.right);
            cabeza.rotation = delta * cabeza.rotation;
        }

        static float CalcularDuracionTurno(string clave)
        {
            string texto = TextosDelJuego.Obtener(clave);
            return DatosConversacionesMercado.CalcularDuracionFrase(texto);
        }
    }
}
