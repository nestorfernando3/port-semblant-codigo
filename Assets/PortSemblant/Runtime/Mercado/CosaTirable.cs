using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado
{
    public enum FamiliaTirable
    {
        Lona = 0,
        TapaDeBalde = 1,
        Cesta = 2,
        PilaDeCajas = 3,
        CuerdaColgada = 4,
        Toldo = 5,
        Gaviota = 6,
        Barril = 7,
    }

    /// <summary>
    /// Todo objeto del Mercado del que la figura puede tirar con su hilo de tinta:
    /// responde en el mismo fotograma (< 0,1 s) con muelle con sobreimpulso, sonido propio,
    /// pequeñas partículas pintadas que saltan o ruedan y, en al menos un tercio, una sorpresa entera.
    /// Al estar al alcance engrosa su contorno de tinta sin iconos ni texto.
    /// </summary>
    public sealed class CosaTirable : MonoBehaviour
    {
        static readonly int IdResalteTinta = Shader.PropertyToID("_ResalteTinta");
        static readonly int IdValor = Shader.PropertyToID("_Valor");
        const float MinimoResalteActivo = 0.65f;
        const float MinimoResalteContrasteAlto = 0.78f;

        [SerializeField] string idTirable;
        [SerializeField] FamiliaTirable familia;
        [SerializeField] Transform piezaAnimada;
        [SerializeField] Transform puntoAnclaHilo;
        [SerializeField] float alcance = 3.1f;
        [SerializeField] SorpresaDeEscondite sorpresa;
        [SerializeField] Transform[] colgantes = Array.Empty<Transform>();
        [SerializeField] Transform[] cajasApiladas = Array.Empty<Transform>();
        [SerializeField] Transform tapaVisual;
        [SerializeField] Vector3[] posasAlternasGaviota = Array.Empty<Vector3>();
        [SerializeField] bool estadoAlternoInicial;

        struct ParticulaTiron
        {
            public Transform T;
            public Vector3 Vel;
            public float Vida;
            public float Duracion;
            public float Escala;
        }

        Renderer[] renderersGrisalla = Array.Empty<Renderer>();
        MaterialPropertyBlock bloqueResalte;
        Material matParticula;
        ParticulaTiron[] particulas = Array.Empty<ParticulaTiron>();

        Vector3 posBaseAnim;
        Quaternion rotBaseAnim;
        Vector3 escBaseAnim;
        Quaternion[] rotBaseColgantes = Array.Empty<Quaternion>();
        Vector3[] posBaseCajas = Array.Empty<Vector3>();
        Quaternion[] rotBaseCajas = Array.Empty<Quaternion>();
        Vector3 posBaseTapa;
        Quaternion rotBaseTapa;

        // Dinámica de muelle con sobreimpulso por familia.
        float desplazamientoMuelle;
        float velocidadMuelle;
        Vector3 direccionTironLocal = Vector3.forward;
        float relojRespuesta;
        float tiempoTapaAnim;
        bool estadoAlterno; // Lona levantada / balde tapado
        bool resaltada;
        float intensidadResalte;
        bool preparada;

        // Respuesta previa a pulsar: la tela/objeto cede un poco y las sombras sobre toldos intentan escapar.
        float cederEnfoque;
        float relojEnfoque;
        bool necesitaRestaurarEnfoque;
        Vector3 direccionEnfoqueLocal = Vector3.forward;
        Transform[] sombrasToldo = Array.Empty<Transform>();
        Vector3[] posBaseSombras = Array.Empty<Vector3>();
        Quaternion[] rotBaseSombras = Array.Empty<Quaternion>();
        int conteoHijosToldoObservado = -1;

        // Vuelo de gaviota de verdad hacia otra posa cercana al tirar de ella.
        bool gaviotaEnVuelo;
        float relojVueloGaviota;
        Vector3 origenVueloGaviota;
        Vector3 destinoVueloGaviota;
        int indicePosaGaviota;

        /// <summary>Gancho para que una búsqueda o el futuro encargo 43 maneje el tirón antes de la sorpresa.</summary>
        public Func<CosaTirable, Vector3, bool> AlTirarPersonalizado;

        /// <summary>Se dispara en todo tirón válido (lo escuchan el gestor del Mercado y futuros hallazgos).</summary>
        public event Action<CosaTirable, Vector3> AlTirar;

        /// <summary>Reservado para que el encargo 43 marque escondites con hallazgos de dibujos de Néstor.</summary>
        public string IdHallazgoReservado { get; set; }

        public string IdTirable => idTirable;
        public FamiliaTirable Familia => familia;
        public float Alcance => alcance;
        public SorpresaDeEscondite Sorpresa => sorpresa;
        public Transform PiezaAnimada => piezaAnimada ? piezaAnimada : transform;
        public Transform[] Colgantes => colgantes;
        public Transform TapaVisual => tapaVisual;
        public Vector3 PuntoAnclaMundo => puntoAnclaHilo ? puntoAnclaHilo.position : transform.position + Vector3.up * 0.85f;
        public bool Resaltada => resaltada;
        public float IntensidadResalte => intensidadResalte;
        public bool EstadoAlterno => estadoAlterno;
        public int VecesTirada { get; private set; }
        public float UltimaLatenciaRespuesta { get; private set; } = -1f;
        public bool Respondiendo => relojRespuesta > 0f || gaviotaEnVuelo || (sorpresa && sorpresa.Activa);
        public bool EnVuelo => gaviotaEnVuelo;
        public bool HabilitadaParaTirar { get; set; } = true;
        public float DesplazamientoActual => desplazamientoMuelle;
        public float CederEnfoque => cederEnfoque;
        public float DesplazamientoSombraActual { get; private set; }

        public void ConfigurarEnEditor(
            string id,
            FamiliaTirable fam,
            Transform animada,
            Transform ancla,
            float radioAlcance = 3.1f,
            SorpresaDeEscondite compSorpresa = null,
            Transform[] piezasColgantes = null,
            Transform[] piezasCajas = null,
            Transform visualTapa = null,
            Vector3[] posasGaviota = null)
        {
            idTirable = id;
            familia = fam;
            piezaAnimada = animada;
            puntoAnclaHilo = ancla;
            alcance = radioAlcance;
            sorpresa = compSorpresa;
            colgantes = piezasColgantes ?? Array.Empty<Transform>();
            cajasApiladas = piezasCajas ?? Array.Empty<Transform>();
            tapaVisual = visualTapa;
            posasAlternasGaviota = posasGaviota ?? Array.Empty<Vector3>();
        }

        void Awake() => AsegurarPreparada();

        void OnDestroy()
        {
            if (resaltada) FijarResalte(false);
            if (matParticula)
            {
                if (Application.isPlaying) Destroy(matParticula);
                else DestroyImmediate(matParticula);
            }
            for (int i = 0; i < particulas.Length; i++)
            {
                if (!particulas[i].T) continue;
                if (Application.isPlaying) Destroy(particulas[i].T.gameObject);
                else DestroyImmediate(particulas[i].T.gameObject);
            }
        }

        public void AsegurarPreparada()
        {
            if (preparada) return;
            preparada = true;

            Transform anim = PiezaAnimada;
            posBaseAnim = anim.localPosition;
            rotBaseAnim = anim.localRotation;
            escBaseAnim = anim.localScale;

            if (colgantes is { Length: > 0 })
            {
                rotBaseColgantes = new Quaternion[colgantes.Length];
                for (int i = 0; i < colgantes.Length; i++)
                    if (colgantes[i]) rotBaseColgantes[i] = colgantes[i].localRotation;
            }
            if (cajasApiladas is { Length: > 0 })
            {
                posBaseCajas = new Vector3[cajasApiladas.Length];
                rotBaseCajas = new Quaternion[cajasApiladas.Length];
                for (int i = 0; i < cajasApiladas.Length; i++)
                {
                    if (!cajasApiladas[i]) continue;
                    posBaseCajas[i] = cajasApiladas[i].localPosition;
                    rotBaseCajas[i] = cajasApiladas[i].localRotation;
                }
            }
            if (tapaVisual)
            {
                posBaseTapa = tapaVisual.localPosition;
                rotBaseTapa = tapaVisual.localRotation;
            }

            RecopilarRenderersGrisalla();
            bloqueResalte = new MaterialPropertyBlock();
            OrigenEstable.Fijar(gameObject);

            // Aplica pose inicial en ejecución (en Editor la tapa se guarda cerrada en su base para medirla bien).
            estadoAlterno = estadoAlternoInicial;
            tiempoTapaAnim = 1f;
            if (familia == FamiliaTirable.TapaDeBalde)
                AplicarPoseActual();
        }

        public void RecopilarRenderersGrisalla()
        {
            var lista = new List<Renderer>(16);
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (!r || !r.sharedMaterial) continue;
                if (r.sharedMaterial.HasProperty(IdResalteTinta))
                    lista.Add(r);
            }
            renderersGrisalla = lista.ToArray();
        }

        public void FijarResalte(bool activo)
        {
            AsegurarPreparada();
            if (resaltada == activo) return;
            resaltada = activo;
            if (activo) necesitaRestaurarEnfoque = true;
            AplicarValorResalte(activo ? 1f : 0f);
        }

        /// <summary>Modula el resalte del objeto enfocado manteniéndolo siempre por encima del umbral 0,5 del shader.</summary>
        public void FijarPulsoResalte(float pulso)
        {
            AsegurarPreparada();
            if (!resaltada) return;
            float piso = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto
                ? MinimoResalteContrasteAlto
                : MinimoResalteActivo;
            float valor = Mathf.Lerp(piso, 1f, Mathf.Clamp01(pulso));
            if (Mathf.Abs(valor - intensidadResalte) <= 0.001f) return;
            AplicarValorResalte(valor);
        }

        void AplicarValorResalte(float valor)
        {
            intensidadResalte = valor;
            for (int i = 0; i < renderersGrisalla.Length; i++)
            {
                Renderer r = renderersGrisalla[i];
                if (!r) continue;
                r.GetPropertyBlock(bloqueResalte);
                bloqueResalte.SetFloat(IdResalteTinta, valor);
                r.SetPropertyBlock(bloqueResalte);
            }
        }

        /// <summary>Marca el enfoque con el origen de la figura para orientar la cesión previa y la huida de sombras.</summary>
        public void FijarEnfoque(bool activo, Vector3 origenFigura)
        {
            FijarResalte(activo);
            if (!activo) return;
            Vector3 dirMundo = PuntoAnclaMundo - origenFigura;
            dirMundo.y = 0f;
            if (dirMundo.sqrMagnitude < 0.001f) dirMundo = transform.forward;
            dirMundo.Normalize();
            Vector3 local = transform.InverseTransformDirection(dirMundo);
            if (local.sqrMagnitude > 0.001f) direccionEnfoqueLocal = local.normalized;
        }

        public void FijarEstadoAlterno(bool valor, bool inmediato = false)
        {
            AsegurarPreparada();
            estadoAlterno = valor;
            if (inmediato)
            {
                tiempoTapaAnim = 1f;
                desplazamientoMuelle = 0f;
                velocidadMuelle = 0f;
                AplicarPoseActual();
            }
            else
            {
                tiempoTapaAnim = 0f;
            }
        }

        public void ReiniciarEstadoVisual()
        {
            AsegurarPreparada();
            estadoAlterno = false;
            desplazamientoMuelle = 0f;
            velocidadMuelle = 0f;
            relojRespuesta = 0f;
            gaviotaEnVuelo = false;
            tiempoTapaAnim = 1f;
            cederEnfoque = 0f;
            relojEnfoque = 0f;
            necesitaRestaurarEnfoque = false;
            DesplazamientoSombraActual = 0f;
            RestaurarSombrasToldo();
            AplicarPoseActual();
            if (sorpresa) sorpresa.OcultarInmediato();
        }

        /// <summary>Ejecuta el tirón en el mismo fotograma: sobreimpulso, partículas, sonido y sorpresa o búsqueda.</summary>
        public bool Tirar(Vector3 origenFigura, AudioSource fuenteSfx, BancoSonidoMercado banco, out bool disparoSorpresa)
        {
            AsegurarPreparada();
            disparoSorpresa = false;
            if (!HabilitadaParaTirar) return false;

            VecesTirada++;
            UltimaLatenciaRespuesta = 0f;

            Vector3 dirMundo = PuntoAnclaMundo - origenFigura;
            dirMundo.y = 0f;
            if (dirMundo.sqrMagnitude < 0.001f) dirMundo = transform.forward;
            dirMundo.Normalize();
            direccionTironLocal = transform.InverseTransformDirection(dirMundo);
            if (direccionTironLocal.sqrMagnitude < 0.001f) direccionTironLocal = Vector3.forward;
            direccionTironLocal.Normalize();

            // Gancho de búsqueda: si la búsqueda toma el control completo (p. ej. desplegar la gaviota de papel), no dispara el comportamiento normal.
            bool consumidoPorBusqueda = AlTirarPersonalizado != null && AlTirarPersonalizado.Invoke(this, origenFigura);

            if (!consumidoPorBusqueda)
            {
                AplicarImpulsoDeFamilia(dirMundo, fuenteSfx, banco);

                if (sorpresa && sorpresa.Disparar(dirMundo))
                {
                    disparoSorpresa = true;
                    ReproducirClip(fuenteSfx, banco != null ? banco.ClipDeSorpresa(sorpresa.Tipo) : null, 0.78f, 1.0f);
                }
            }

            AlTirar?.Invoke(this, origenFigura);
            return true;
        }

        public void AplicarImpulsoDeFamilia(Vector3 dirMundo, AudioSource fuenteSfx, BancoSonidoMercado banco, bool reproducirSonido = true)
        {
            AsegurarPreparada();
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (familia == FamiliaTirable.Lona || familia == FamiliaTirable.TapaDeBalde)
            {
                estadoAlterno = !estadoAlterno;
                tiempoTapaAnim = 0f;
            }

            // Impulso de muelle que se pasa un poco del objetivo y vuelve amortiguado (< 0,1 s al primer pico).
            velocidadMuelle = reducir ? 4.8f : 15.5f;
            desplazamientoMuelle = reducir ? 0.35f : 0.42f;
            relojRespuesta = reducir ? 0.42f : 0.95f;

            if (familia == FamiliaTirable.Gaviota && posasAlternasGaviota is { Length: > 0 })
            {
                gaviotaEnVuelo = true;
                relojVueloGaviota = 0f;
                origenVueloGaviota = transform.position;
                indicePosaGaviota = (indicePosaGaviota + 1) % posasAlternasGaviota.Length;
                destinoVueloGaviota = posasAlternasGaviota[indicePosaGaviota];
            }

            LanzarParticulasDeFamilia(dirMundo);
            AplicarPoseActual();

            if (reproducirSonido && banco != null)
            {
                float pitch = 0.94f + ((VecesTirada * 37) % 13) * 0.01f;
                ReproducirClip(fuenteSfx, banco.ClipDeFamilia(familia), 0.74f, pitch);
            }
        }

        public void Actualizar(float dt)
        {
            if (!preparada) return;

            bool sorpresaActiva = sorpresa && sorpresa.Activa;
            if (!sorpresaActiva && !gaviotaEnVuelo && !tieneParticulasActivas &&
                !resaltada && cederEnfoque <= 0.001f && !necesitaRestaurarEnfoque &&
                relojRespuesta <= 0f && tiempoTapaAnim >= 1f)
                return;

            if (sorpresaActiva)
                sorpresa.Actualizar(dt);

            if (gaviotaEnVuelo)
                ActualizarVueloGaviota(dt);

            if (tieneParticulasActivas)
                ActualizarParticulas(dt);

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float objetivoCeder = (resaltada && HabilitadaParaTirar && !gaviotaEnVuelo) ? 1f : 0f;
            float cederPrevio = cederEnfoque;
            if (reducir)
                cederEnfoque = objetivoCeder;
            else
                cederEnfoque = Mathf.MoveTowards(cederEnfoque, objetivoCeder, dt * (objetivoCeder > cederEnfoque ? 6.5f : 5.0f));

            if (cederEnfoque > 0.001f)
            {
                necesitaRestaurarEnfoque = true;
                if (!reducir) relojEnfoque += dt;
            }
            else if (cederPrevio <= 0.001f)
            {
                relojEnfoque = 0f;
            }

            bool animandoMuelle = relojRespuesta > 0f || tiempoTapaAnim < 1f;
            bool animandoEnfoque = cederEnfoque > 0.001f || necesitaRestaurarEnfoque;
            if (!animandoMuelle && !animandoEnfoque) return;

            if (tiempoTapaAnim < 1f)
                tiempoTapaAnim = Mathf.Min(1f, tiempoTapaAnim + dt * (reducir ? 4.5f : 5.6f));

            if (relojRespuesta > 0f)
            {
                relojRespuesta = Mathf.Max(0f, relojRespuesta - dt);
                if (reducir)
                {
                    desplazamientoMuelle = Mathf.MoveTowards(desplazamientoMuelle, 0f, dt * 1.4f);
                }
                else
                {
                    // Oscilador armónico amortiguado con sobreimpulso visible (~25 % al volver).
                    const float rigidez = 185f;
                    const float amortiguacion = 8.4f;
                    float acel = -rigidez * desplazamientoMuelle - amortiguacion * velocidadMuelle;
                    velocidadMuelle += acel * dt;
                    desplazamientoMuelle += velocidadMuelle * dt;
                }
            }
            else
            {
                desplazamientoMuelle = 0f;
                velocidadMuelle = 0f;
            }

            AplicarPoseActual();
            if (cederEnfoque <= 0.001f && !animandoMuelle)
                necesitaRestaurarEnfoque = false;
        }

        void AplicarPoseActual()
        {
            Transform anim = PiezaAnimada;
            float d = desplazamientoMuelle;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float c = relojRespuesta > 0f ? 0f : cederEnfoque;
            float pulso = (c > 0.001f && !reducir) ? Mathf.Sin(relojEnfoque * 5.2f) * 0.14f : 0f;

            switch (familia)
            {
                case FamiliaTirable.Lona:
                {
                    float abierto = estadoAlterno ? SmoothConSobreimpulso(tiempoTapaAnim) : 1f - SmoothConSobreimpulso(tiempoTapaAnim);
                    float pliegue = Mathf.Clamp01(abierto);
                    float cederY = c * (0.06f + pulso * 0.03f);
                    float cederAng = c * (9.5f + pulso * 3.5f);
                    anim.localPosition = posBaseAnim + new Vector3(0f, pliegue * 0.16f + Mathf.Abs(d) * 0.12f + cederY, -pliegue * 0.28f - c * 0.04f);
                    anim.localRotation = rotBaseAnim * Quaternion.Euler(-pliegue * 56f - d * 24f - cederAng, 0f, d * 9f + c * 3.5f);
                    anim.localScale = new Vector3(
                        escBaseAnim.x * (1f + d * 0.08f + c * 0.03f),
                        escBaseAnim.y * (1f - pliegue * 0.28f + d * 0.12f + c * 0.05f),
                        escBaseAnim.z * (1f - pliegue * 0.22f));
                    break;
                }
                case FamiliaTirable.TapaDeBalde:
                {
                    Transform tapa = tapaVisual ? tapaVisual : anim;
                    float k = estadoAlterno ? SmoothConSobreimpulso(tiempoTapaAnim) : 1f - SmoothConSobreimpulso(tiempoTapaAnim);
                    // EstadoAlterno == true -> tapado encima del balde; false -> apoyada a un costado del borde.
                    Vector3 posAbierta = posBaseTapa + new Vector3(0.42f, -0.34f, 0.18f);
                    Quaternion rotAbierta = rotBaseTapa * Quaternion.Euler(0f, 18f, -68f);
                    float salto = Mathf.Sin(Mathf.Clamp01(tiempoTapaAnim) * Mathf.PI) * 0.26f;
                    tapa.localPosition = Vector3.LerpUnclamped(posAbierta, posBaseTapa, k) + Vector3.up * (salto + c * 0.04f);
                    tapa.localRotation = Quaternion.SlerpUnclamped(rotAbierta, rotBaseTapa, Mathf.Clamp01(k))
                        * Quaternion.Euler(d * 10f + c * (7.5f + pulso * 4f), 0f, -d * 8f - c * 4f);
                    break;
                }
                case FamiliaTirable.Cesta:
                {
                    Vector3 dirRef = relojRespuesta > 0f ? direccionTironLocal : direccionEnfoqueLocal;
                    Vector3 eje = Vector3.Cross(Vector3.up, dirRef);
                    if (eje.sqrMagnitude < 0.001f) eje = Vector3.right;
                    anim.localPosition = posBaseAnim + Vector3.up * (Mathf.Max(0f, d * 0.12f) + c * 0.025f);
                    anim.localRotation = rotBaseAnim * Quaternion.AngleAxis(d * 34f - c * (7.5f + pulso * 3f), eje.normalized);
                    break;
                }
                case FamiliaTirable.PilaDeCajas:
                {
                    anim.localPosition = posBaseAnim + direccionTironLocal * (d * 0.12f) - direccionEnfoqueLocal * (c * 0.03f);
                    anim.localRotation = rotBaseAnim * Quaternion.Euler(d * 6f, d * 12f + c * 3.5f, -d * 9f - c * (4.5f + pulso * 2.5f));
                    for (int i = 0; i < cajasApiladas.Length; i++)
                    {
                        Transform cx = cajasApiladas[i];
                        if (!cx) continue;
                        float factor = (i + 1) * 0.55f;
                        float signo = (i % 2 == 0) ? 1f : -1f;
                        cx.localPosition = posBaseCajas[i] + new Vector3(d * 0.10f * factor * signo + c * 0.025f * factor * signo, Mathf.Abs(d) * 0.05f * factor + c * 0.015f * factor, d * 0.06f * factor);
                        cx.localRotation = rotBaseCajas[i] * Quaternion.Euler(d * 12f * factor + c * 3.5f * factor, d * 16f * signo, -d * 11f * factor - c * (4.5f + pulso * 2.5f) * factor * signo);
                    }
                    break;
                }
                case FamiliaTirable.CuerdaColgada:
                {
                    anim.localPosition = posBaseAnim + Vector3.down * (d * 0.14f + c * (0.055f + pulso * 0.015f));
                    for (int i = 0; i < colgantes.Length; i++)
                    {
                        Transform col = colgantes[i];
                        if (!col) continue;
                        float desfase = relojRespuesta > 0f
                            ? Mathf.Cos(relojRespuesta * (12f + i * 1.6f) + i * 0.9f) * Mathf.Clamp01(relojRespuesta / 0.95f)
                            : (reducir ? 0f : Mathf.Sin(relojEnfoque * (4.8f + i * 0.7f) + i) * c * 0.35f);
                        float ang = (d * 38f + desfase * 26f + c * 8.5f) * (i % 2 == 0 ? 1f : -0.88f);
                        col.localRotation = rotBaseColgantes[i] * Quaternion.Euler(ang, 0f, ang * 0.35f);
                    }
                    break;
                }
                case FamiliaTirable.Toldo:
                {
                    // Primero baja tenso y enseguida dispara hacia arriba como trampolín con sobreimpulso.
                    float impulsoY = 0f;
                    if (relojRespuesta > 0f)
                    {
                        float t = 1f - Mathf.Clamp01(relojRespuesta / 0.95f);
                        impulsoY = t < 0.18f
                            ? -Mathf.Sin((t / 0.18f) * Mathf.PI * 0.5f) * 0.24f
                            : Mathf.Exp(-(t - 0.18f) * 5.2f) * Mathf.Sin((t - 0.18f) * 19f) * 0.26f;
                    }
                    // Antes de pulsar, la tela del toldo cede visiblemente hacia abajo como tirada por el hilo.
                    float cesionTela = -c * (0.11f + pulso * 0.03f);
                    float desplY = impulsoY + cesionTela;
                    anim.localPosition = posBaseAnim + new Vector3(0f, desplY, 0f);
                    anim.localScale = new Vector3(
                        escBaseAnim.x * (1f - impulsoY * 0.14f + c * 0.025f),
                        escBaseAnim.y * (1f + Mathf.Abs(impulsoY) * 0.55f + c * 0.18f),
                        escBaseAnim.z * (1f - impulsoY * 0.14f + c * 0.025f));
                    AplicarEscapeSombrasToldo(c, reducir);
                    break;
                }
                case FamiliaTirable.Gaviota:
                {
                    if (relojRespuesta > 0f)
                    {
                        anim.localPosition = posBaseAnim + Vector3.up * Mathf.Abs(d) * 0.18f;
                        anim.localRotation = rotBaseAnim * Quaternion.Euler(-d * 18f, d * 24f, 0f);
                    }
                    anim.localScale = escBaseAnim * (1f + c * (0.045f + pulso * 0.015f));
                    break;
                }
                case FamiliaTirable.Barril:
                {
                    Vector3 dirRef = relojRespuesta > 0f ? direccionTironLocal : direccionEnfoqueLocal;
                    Vector3 eje = Vector3.Cross(Vector3.up, dirRef);
                    if (eje.sqrMagnitude < 0.001f) eje = Vector3.right;
                    anim.localPosition = posBaseAnim + Vector3.up * (Mathf.Abs(d) * 0.09f + c * 0.02f);
                    anim.localRotation = rotBaseAnim * Quaternion.AngleAxis(d * 25f - c * (6.5f + pulso * 2.5f), eje.normalized);
                    break;
                }
            }
        }

        void AsegurarSombrasToldo()
        {
            if (familia != FamiliaTirable.Toldo) return;
            Transform anim = PiezaAnimada;
            if (!anim) return;
            int hijos = anim.childCount;
            if (hijos == conteoHijosToldoObservado) return;
            conteoHijosToldoObservado = hijos;

            var lista = new List<Transform>(4);
            for (int i = 0; i < hijos; i++)
            {
                Transform h = anim.GetChild(i);
                if (!h) continue;
                if (h.name.StartsWith("SombraObjeto_", StringComparison.Ordinal) ||
                    h.name.StartsWith("SombraDibujo_", StringComparison.Ordinal))
                    lista.Add(h);
            }

            if (lista.Count == 0) return;
            sombrasToldo = lista.ToArray();
            posBaseSombras = new Vector3[sombrasToldo.Length];
            rotBaseSombras = new Quaternion[sombrasToldo.Length];
            for (int i = 0; i < sombrasToldo.Length; i++)
            {
                posBaseSombras[i] = sombrasToldo[i].localPosition;
                rotBaseSombras[i] = sombrasToldo[i].localRotation;
            }
        }

        void RestaurarSombrasToldo()
        {
            for (int i = 0; i < sombrasToldo.Length; i++)
            {
                if (!sombrasToldo[i]) continue;
                sombrasToldo[i].localPosition = posBaseSombras[i];
                sombrasToldo[i].localRotation = rotBaseSombras[i];
            }
        }

        void AplicarEscapeSombrasToldo(float c, bool reducir)
        {
            AsegurarSombrasToldo();
            if (sombrasToldo.Length == 0)
            {
                DesplazamientoSombraActual = 0f;
                return;
            }

            if (c <= 0.001f)
            {
                RestaurarSombrasToldo();
                DesplazamientoSombraActual = 0f;
                return;
            }

            // Dirección de huida sobre la tela del toldo, alejándose de la figura que tensa la borla.
            Vector3 huida = new(direccionEnfoqueLocal.x, 0f, direccionEnfoqueLocal.z);
            if (huida.sqrMagnitude < 0.01f) huida = new Vector3(-0.7f, 0f, 0.7f);
            huida.Normalize();
            Vector3 lateral = new(-huida.z, 0f, huida.x);

            float maxDespl = 0f;
            for (int i = 0; i < sombrasToldo.Length; i++)
            {
                Transform s = sombrasToldo[i];
                if (!s) continue;

                float signo = (i % 2 == 0) ? 1f : -1f;
                float amago = reducir ? 0f : Mathf.Sin(relojEnfoque * 10.5f + i * 2.1f) * 0.055f * c;
                Vector3 paso = huida * (0.26f * c) + lateral * ((0.10f * signo + amago) * c);
                Vector3 destino = posBaseSombras[i] + paso;
                destino.x = Mathf.Clamp(destino.x, -1.12f, 1.12f);
                destino.z = Mathf.Clamp(destino.z, -0.78f, 0.78f);
                destino.y = posBaseSombras[i].y;

                s.localPosition = destino;
                float giro = reducir ? (8f * signo * c) : (10f * signo * c + Mathf.Sin(relojEnfoque * 12f + i) * 6f * c);
                s.localRotation = rotBaseSombras[i] * Quaternion.Euler(0f, 0f, giro);

                if (s.gameObject.activeInHierarchy)
                {
                    float dist = Vector3.Distance(destino, posBaseSombras[i]);
                    if (dist > maxDespl) maxDespl = dist;
                }
            }
            DesplazamientoSombraActual = maxDespl;
        }

        void ActualizarVueloGaviota(float dt)
        {
            const float durVuelo = 1.15f;
            relojVueloGaviota += dt;
            float u = Mathf.Clamp01(relojVueloGaviota / durVuelo);
            Vector3 p = Vector3.Lerp(origenVueloGaviota, destinoVueloGaviota, u);
            p.y += Mathf.Sin(u * Mathf.PI) * 2.1f;
            transform.position = p;

            Vector3 dir = destinoVueloGaviota - origenVueloGaviota;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

            if (!OpcionesDelJuego.ReducirMovimiento)
            {
                Transform anim = PiezaAnimada;
                anim.localRotation = rotBaseAnim * Quaternion.Euler(Mathf.Sin(u * Mathf.PI) * -14f, 0f, Mathf.Sin(relojVueloGaviota * 22f) * 14f);
            }

            if (u >= 1f)
            {
                gaviotaEnVuelo = false;
                transform.position = destinoVueloGaviota;
                PiezaAnimada.localRotation = rotBaseAnim;
            }
        }

        void LanzarParticulasDeFamilia(Vector3 dirMundo)
        {
            AsegurarParticulas();
            if (particulas.Length == 0) return;

            Vector3 origen = PuntoAnclaMundo;
            Vector3 lado = Vector3.Cross(Vector3.up, dirMundo).normalized;
            bool esAgua = familia is FamiliaTirable.TapaDeBalde or FamiliaTirable.Barril or FamiliaTirable.Toldo;
            bool esPluma = familia == FamiliaTirable.Gaviota;

            for (int i = 0; i < particulas.Length; i++)
            {
                float ang = (i - (particulas.Length - 1) * 0.5f) * 0.52f;
                float r = 0.7f + ((i * 29 + VecesTirada * 13) % 10) * 0.12f;
                Vector3 v = (dirMundo * (esPluma ? 0.9f : 1.4f) + lado * (ang * 1.7f)) * r;
                v.y = esPluma ? (1.8f + r * 0.9f) : (esAgua ? (2.6f + r * 1.2f) : (1.9f + r * 0.9f));

                particulas[i].T.position = origen + Vector3.up * 0.08f;
                particulas[i].T.localScale = Vector3.one * particulas[i].Escala;
                particulas[i].T.gameObject.SetActive(true);
                particulas[i].Vel = v;
                particulas[i].Vida = 0f;
                particulas[i].Duracion = esPluma ? 1.15f : 0.78f;
            }
            tieneParticulasActivas = true;
        }

        void AsegurarParticulas()
        {
            if (particulas.Length > 0) return;
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) return;

            float valor = familia switch
            {
                FamiliaTirable.Gaviota => 0.95f,
                FamiliaTirable.TapaDeBalde => 0.90f,
                FamiliaTirable.Barril => 0.86f,
                FamiliaTirable.Toldo => 0.88f,
                FamiliaTirable.Lona => 0.82f,
                _ => 0.52f,
            };
            matParticula = new Material(sh) { name = "MatParticula_" + familia, hideFlags = HideFlags.HideAndDontSave };
            matParticula.SetFloat(IdValor, valor);
            matParticula.enableInstancing = true;

            PrimitiveType prim = familia is FamiliaTirable.PilaDeCajas or FamiliaTirable.Cesta or FamiliaTirable.Gaviota
                ? PrimitiveType.Cube
                : PrimitiveType.Sphere;
            float esc = familia == FamiliaTirable.Gaviota ? 0.08f : 0.075f;

            particulas = new ParticulaTiron[5];
            for (int i = 0; i < particulas.Length; i++)
            {
                var g = GameObject.CreatePrimitive(prim);
                g.name = "Brote_" + i;
                Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(transform, false);
                var mr = g.GetComponent<MeshRenderer>();
                mr.sharedMaterial = matParticula;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                g.SetActive(false);
                particulas[i] = new ParticulaTiron { T = g.transform, Escala = esc, Vida = 99f, Duracion = 0.8f };
            }
        }

        bool tieneParticulasActivas;

        void ActualizarParticulas(float dt)
        {
            if (particulas.Length == 0)
            {
                tieneParticulasActivas = false;
                return;
            }
            float grav = familia == FamiliaTirable.Gaviota ? -2.4f : -9.8f;
            bool algunaActiva = false;

            for (int i = 0; i < particulas.Length; i++)
            {
                if (particulas[i].Vida >= particulas[i].Duracion || !particulas[i].T) continue;
                particulas[i].Vida += dt;
                float u = particulas[i].Vida / particulas[i].Duracion;
                if (u >= 1f)
                {
                    particulas[i].T.gameObject.SetActive(false);
                    continue;
                }
                algunaActiva = true;
                particulas[i].Vel.y += grav * dt;
                if (familia == FamiliaTirable.Gaviota)
                    particulas[i].Vel.x += Mathf.Sin(particulas[i].Vida * 9f + i) * 0.6f * dt;
                Vector3 pos = particulas[i].T.position + particulas[i].Vel * dt;
                if (pos.y < 0.04f)
                {
                    pos.y = 0.04f;
                    particulas[i].Vel.y = -particulas[i].Vel.y * 0.35f;
                    particulas[i].Vel.x *= 0.7f;
                    particulas[i].Vel.z *= 0.7f;
                }
                particulas[i].T.position = pos;
                float s = particulas[i].Escala * (1f - u * 0.65f);
                particulas[i].T.localScale = familia == FamiliaTirable.Gaviota
                    ? new Vector3(s * 1.8f, s * 0.35f, s * 0.7f)
                    : Vector3.one * s;
            }
            tieneParticulasActivas = algunaActiva;
        }

        static float SmoothConSobreimpulso(float t)
        {
            t = Mathf.Clamp01(t);
            if (OpcionesDelJuego.ReducirMovimiento) return t * t * (3f - 2f * t);
            // Curva out-back suave: se pasa ~16 % y vuelve limpiamente al lugar.
            const float c1 = 1.85f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        static void ReproducirClip(AudioSource fuente, AudioClip clip, float volBase, float pitch)
        {
            if (!fuente || !clip) return;
            float vol = Mathf.Clamp01(volBase * MezcladorDeVolumen.Voces);
            if (vol <= 0.001f) return;
            float pitchPrev = fuente.pitch;
            fuente.pitch = pitch;
            fuente.PlayOneShot(clip, vol);
            fuente.pitch = pitchPrev;
        }
    }
}
