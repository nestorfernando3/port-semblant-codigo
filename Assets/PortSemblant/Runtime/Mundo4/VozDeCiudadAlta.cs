using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Mundo4
{
    /// <summary>
    /// Controla en escena a cada habitante reclutable de Ciudad Alta sin alterar su <c>idPersona</c>,
    /// prefab ni sonido vivo:
    /// - Lo sitúa en su posición de espera según la semilla (dentro de su terraza).
    /// - Al sumarse con la línea, camina detrás de la figura siguiendo su rastro sobre escalinatas y terrazas,
    ///   diciendo su nombre en voz alta.
    /// - Al equivocarse (razón no atendida), hace un gesto corporal claro señalando el motivo.
    /// - Al llegar al destino, sostiene su nombre junto al signo / lado correspondiente de la plaza.
    /// </summary>
    public sealed class VozDeCiudadAlta : MonoBehaviour
    {
        const float VelocidadCaminar = 4.6f;
        const float VelocidadAsentar = 4.2f;
        const float DistanciaPasoEnFila = 1.65f;

        HabitanteEnEscena habitante;
        ComportamientoMundo4 comportamiento;
        Transform raizHabitante;

        string idPersona;
        string idSigno;
        NombreEnDisputa nombreQueDice;
        Vector3 posOriginalEscena;
        Quaternion rotOriginalEscena;
        bool guardoOriginal;
        Vector3 posEsperaSemilla;
        Quaternion rotEsperaSemilla;
        Vector3 posDestinoSostener;
        Quaternion rotDestinoSostener;

        EstadoVozHabitante estadoActual = EstadoVozHabitante.Esperando;
        float tiempoRechazo;
        float faseCaminata;
        float relojCanto;
        Transform objetivoRechazo;

        GameObject aroSuelo;
        MeshRenderer rendererAro;
        Material matAroTinta;

        public string IdPersona => idPersona;
        public string IdSigno => idSigno;
        public NombreEnDisputa NombreQueDice => nombreQueDice;
        public EstadoVozHabitante EstadoActual => estadoActual;
        public Transform RaizHabitante => raizHabitante ? raizHabitante : transform;
        public Vector3 PosicionMundo => RaizHabitante.position;
        public Vector3 PosicionEspera => posEsperaSemilla;

        public void Configurar(
            HabitanteEnEscena hab,
            string idPers,
            string idSig,
            NombreEnDisputa nombre,
            Vector3 posEspera,
            Quaternion rotEspera,
            Vector3 posSostener,
            Quaternion rotSostener)
        {
            habitante = hab;
            raizHabitante = hab ? hab.transform : transform;
            comportamiento = hab ? hab.GetComponentInChildren<ComportamientoMundo4>(true) : null;
            idPersona = idPers;
            idSigno = idSig;
            nombreQueDice = nombre;

            if (!guardoOriginal)
            {
                posOriginalEscena = raizHabitante.position;
                rotOriginalEscena = raizHabitante.rotation;
                guardoOriginal = true;
            }
            if (habitante) habitante.enabled = false;
            posEsperaSemilla = posEspera;
            rotEsperaSemilla = rotEspera;
            posDestinoSostener = posSostener;
            rotDestinoSostener = rotSostener;

            AsegurarAroSuelo();
        }

        void OnDestroy()
        {
            if (habitante) habitante.enabled = true;
            if (matAroTinta) Destroy(matAroTinta);
            if (aroSuelo) Destroy(aroSuelo);
        }

        public void AplicarEstado(EstadoVozHabitante nuevoEstado, bool teletransportar, Transform figuraMirada = null)
        {
            estadoActual = nuevoEstado;
            if (comportamiento)
            {
                if (figuraMirada) comportamiento.FijarObjetivoMirada(figuraMirada);
                bool despierto = nuevoEstado != EstadoVozHabitante.Esperando;
                comportamiento.ForzarEstado(despierto, inmediato: teletransportar);
            }

            if (teletransportar && raizHabitante)
            {
                if (nuevoEstado == EstadoVozHabitante.Esperando)
                {
                    Vector3 p = posEsperaSemilla;
                    p.y = PintorSueloCiudadAlta.MuestrearAlturaSuelo(p.x, p.z);
                    raizHabitante.SetPositionAndRotation(p, rotEsperaSemilla);
                }
                else if (nuevoEstado == EstadoVozHabitante.SosteniendoEnDestino)
                {
                    Vector3 p = posDestinoSostener;
                    p.y = PintorSueloCiudadAlta.MuestrearAlturaSuelo(p.x, p.z);
                    raizHabitante.SetPositionAndRotation(p, rotDestinoSostener);
                }
            }

            ActualizarAroVisual();
        }

        public void RestaurarPosicionOriginalDeEscena()
        {
            if (raizHabitante && guardoOriginal)
                raizHabitante.SetPositionAndRotation(posOriginalEscena, rotOriginalEscena);
            if (habitante) habitante.enabled = true;
            if (aroSuelo) aroSuelo.SetActive(false);
        }

        public void ReproducirGestoRechazo(Transform haciaObjetivo = null)
        {
            tiempoRechazo = 1.6f;
            objetivoRechazo = haciaObjetivo;
            if (comportamiento)
            {
                if (haciaObjetivo) comportamiento.FijarObjetivoMirada(haciaObjetivo);
                comportamiento.ForzarEstado(true, inmediato: false);
            }
        }

        public bool DebeCantarEnFila(float dt, float intervalo = 6.5f)
        {
            if (estadoActual != EstadoVozHabitante.Siguiendo) return false;
            relojCanto += dt;
            if (relojCanto >= intervalo)
            {
                relojCanto = 0f;
                return true;
            }
            return false;
        }

        static readonly int IdValor = Shader.PropertyToID("_Valor");
        static readonly int IdColorPropio = Shader.PropertyToID("_ColorPropio");

        bool destinoSueloMuestreado;
        Vector3 posDestinoMuestreada;
        bool asentadaEnDestino;
        bool matAroTieneValor;
        bool aroVisualInicializado;
        EstadoVozHabitante ultimoEstadoAro;
        bool ultimoAltoContrasteAro;

        public void ActualizarMovimiento(
            float dt,
            IReadOnlyList<Vector3> rastroFigura,
            int indiceEnFila,
            Transform figura)
        {
            if (!raizHabitante) return;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (tiempoRechazo > 0f)
            {
                asentadaEnDestino = false;
                tiempoRechazo = Mathf.Max(0f, tiempoRechazo - dt);
                Vector3 mirar = objetivoRechazo ? objetivoRechazo.position : (figura ? figura.position : raizHabitante.position + raizHabitante.forward);
                Vector3 dir = mirar - raizHabitante.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    float sacudida = reducir ? 0f : Mathf.Sin(tiempoRechazo * 15f) * 18f;
                    Quaternion obj = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0f, sacudida, 0f);
                    raizHabitante.rotation = Quaternion.Slerp(raizHabitante.rotation, obj, Mathf.Clamp01(dt * 8f));
                }
            }

            if (estadoActual == EstadoVozHabitante.Siguiendo && figura)
            {
                asentadaEnDestino = false;
                destinoSueloMuestreado = false;
                Vector3 meta = CalcularPuntoEnFila(rastroFigura, indiceEnFila, figura);
                MoverHacia(meta, VelocidadCaminar, dt, reducir);
            }
            else if (estadoActual == EstadoVozHabitante.SosteniendoEnDestino)
            {
                if (!destinoSueloMuestreado ||
                    Mathf.Abs(posDestinoMuestreada.x - posDestinoSostener.x) > 0.001f ||
                    Mathf.Abs(posDestinoMuestreada.z - posDestinoSostener.z) > 0.001f)
                {
                    posDestinoMuestreada = posDestinoSostener;
                    posDestinoMuestreada.y = PintorSueloCiudadAlta.MuestrearAlturaSuelo(posDestinoMuestreada.x, posDestinoMuestreada.z);
                    destinoSueloMuestreado = true;
                    asentadaEnDestino = false;
                }

                if (!asentadaEnDestino)
                {
                    Vector3 meta = posDestinoMuestreada;
                    if ((raizHabitante.position - meta).sqrMagnitude > 0.14f * 0.14f)
                    {
                        MoverHacia(meta, VelocidadAsentar, dt, reducir);
                    }
                    else if (Quaternion.Angle(raizHabitante.rotation, rotDestinoSostener) > 0.25f)
                    {
                        raizHabitante.rotation = Quaternion.Slerp(raizHabitante.rotation, rotDestinoSostener, Mathf.Clamp01(dt * 5f));
                    }
                    else
                    {
                        raizHabitante.rotation = rotDestinoSostener;
                        asentadaEnDestino = true;
                    }
                }
            }
            else if (estadoActual == EstadoVozHabitante.Esperando && figura && tiempoRechazo <= 0f)
            {
                asentadaEnDestino = false;
                Vector3 hacia = figura.position - raizHabitante.position;
                if (hacia.sqrMagnitude < 6.5f * 6.5f)
                {
                    hacia.y = 0f;
                    if (hacia.sqrMagnitude > 0.01f)
                        raizHabitante.rotation = Quaternion.Slerp(
                            raizHabitante.rotation, Quaternion.LookRotation(hacia.normalized, Vector3.up), Mathf.Clamp01(dt * 3.5f));
                }
            }

            ActualizarAroVisual();
        }

        Vector3 CalcularPuntoEnFila(IReadOnlyList<Vector3> rastro, int indiceEnFila, Transform figura)
        {
            float distDeseada = DistanciaPasoEnFila * (indiceEnFila + 1);
            if (rastro != null && rastro.Count >= 2)
            {
                float acum = 0f;
                for (int i = rastro.Count - 1; i > 0; i--)
                {
                    Vector3 a = rastro[i];
                    Vector3 b = rastro[i - 1];
                    float seg = Vector3.Distance(a, b);
                    if (acum + seg >= distDeseada && seg > 0.001f)
                    {
                        float t = (distDeseada - acum) / seg;
                        Vector3 p = Vector3.Lerp(a, b, t);
                        // Ligero escalonamiento lateral para que en 320 px grises se lean varias siluetas distintas.
                        Vector3 dir = (a - b);
                        dir.y = 0f;
                        if (dir.sqrMagnitude > 0.001f)
                        {
                            Vector3 perp = Vector3.Cross(Vector3.up, dir.normalized);
                            float lado = (indiceEnFila % 2 == 0 ? 1f : -1f) * 0.42f;
                            p += perp * lado;
                        }
                        p.y = PintorSueloCiudadAlta.MuestrearAlturaSuelo(p.x, p.z);
                        return p;
                    }
                    acum += seg;
                }
            }

            Vector3 atras = figura.position - figura.forward * distDeseada;
            atras.y = PintorSueloCiudadAlta.MuestrearAlturaSuelo(atras.x, atras.z);
            return atras;
        }

        void MoverHacia(Vector3 meta, float velocidad, float dt, bool reducir)
        {
            Vector3 actual = raizHabitante.position;
            Vector3 delta = meta - actual;
            Vector3 deltaXZ = new(delta.x, 0f, delta.z);
            float distXZ = deltaXZ.magnitude;
            if (distXZ < 0.08f) return;

            float paso = Mathf.Min(distXZ, velocidad * dt);
            Vector3 nuevo = actual + deltaXZ.normalized * paso;
            float ySuelo = PintorSueloCiudadAlta.MuestrearAlturaSuelo(nuevo.x, nuevo.z);

            if (!reducir)
            {
                faseCaminata += dt * 7.8f;
                nuevo.y = ySuelo + Mathf.Abs(Mathf.Sin(faseCaminata)) * 0.045f;
            }
            else
            {
                nuevo.y = ySuelo;
            }

            raizHabitante.position = nuevo;
            Quaternion rotMeta = Quaternion.LookRotation(deltaXZ.normalized, Vector3.up);
            raizHabitante.rotation = Quaternion.Slerp(raizHabitante.rotation, rotMeta, Mathf.Clamp01(dt * 9f));
        }

        void AsegurarAroSuelo()
        {
            if (aroSuelo || !raizHabitante) return;
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh)
            {
                matAroTinta = new Material(sh) { name = "M4_AroVoz_" + idPersona };
                matAroTieneValor = matAroTinta.HasProperty(IdValor);
                if (matAroTieneValor) matAroTinta.SetFloat(IdValor, 0.12f);
                if (matAroTinta.HasProperty(IdColorPropio))
                    matAroTinta.SetColor(IdColorPropio, new Color(0.10f, 0.10f, 0.14f, 0.92f));
            }

            aroSuelo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            aroSuelo.name = "MarcaTintaVoz_" + idPersona;
            Destroy(aroSuelo.GetComponent<Collider>());
            aroSuelo.transform.SetParent(raizHabitante, false);
            aroSuelo.transform.localPosition = new Vector3(0f, 0.025f, 0f);
            aroSuelo.transform.localScale = new Vector3(0.92f, 0.014f, 0.92f);

            rendererAro = aroSuelo.GetComponent<MeshRenderer>();
            rendererAro.sharedMaterial = matAroTinta;
            rendererAro.shadowCastingMode = ShadowCastingMode.Off;
            rendererAro.receiveShadows = false;
        }

        void ActualizarAroVisual()
        {
            if (!aroSuelo || !matAroTinta) return;
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            if (aroVisualInicializado && estadoActual == ultimoEstadoAro && alto == ultimoAltoContrasteAro)
                return;
            aroVisualInicializado = true;
            ultimoEstadoAro = estadoActual;
            ultimoAltoContrasteAro = alto;

            if (estadoActual == EstadoVozHabitante.Esperando)
            {
                if (!aroSuelo.activeSelf) aroSuelo.SetActive(true);
                aroSuelo.transform.localScale = new Vector3(0.56f, 0.008f, 0.56f);
                if (matAroTieneValor) matAroTinta.SetFloat(IdValor, alto ? 0.14f : 0.44f);
            }
            else if (estadoActual == EstadoVozHabitante.Siguiendo)
            {
                if (!aroSuelo.activeSelf) aroSuelo.SetActive(true);
                aroSuelo.transform.localScale = new Vector3(0.64f, 0.008f, 0.64f);
                if (matAroTieneValor) matAroTinta.SetFloat(IdValor, alto ? 0.08f : 0.28f);
            }
            else
            {
                if (aroSuelo.activeSelf) aroSuelo.SetActive(false);
            }
        }
    }
}
