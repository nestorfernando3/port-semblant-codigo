using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Muelle
{
    public enum ModoReflejoAgua
    {
        PrologoMuelle = 0,
        LlegadaFinal = 1,
    }

    /// <summary>
    /// Reflejo pintado sobre el agua: copia invertida de la figura rota en franjas horizontales de tinta.
    /// En el muelle del principio sigue a la figura junto al cartel (tiembla al caminar y se aquieta al detenerse);
    /// en el acto final acompaña primero a la figura que llega desde el mar.
    /// </summary>
    [DefaultExecutionOrder(20)]
    public sealed class ReflejoDeAguaMuelle : MonoBehaviour
    {
        public const float AperturaMinima = 0.16f;

        [SerializeField] Renderer mallaReflejo;
        [SerializeField] ModoReflejoAgua modo = ModoReflejoAgua.PrologoMuelle;
        [SerializeField] Transform objetivoExplicito;
        [SerializeField] float alturaAgua = -0.78f;
        [SerializeField] float offsetAguaY = 0.04f;
        [SerializeField] float offsetXBase = -4.15f;
        [SerializeField] float factorSeguimientoX = 0.36f;
        [SerializeField] float minX = -5.65f;
        [SerializeField] float maxX = -3.35f;
        [SerializeField] float offsetZ = 2.05f;
        [SerializeField] float zInicioDesvanecer = -26.5f;
        [SerializeField] float zFinDesvanecer = -20.5f;
        [SerializeField] float opacidadBase = 0.94f;
        [SerializeField, Range(AperturaMinima, 0.40f)] float aperturaCirculo = 0.27f;
        [SerializeField] float giroAperturaRad = 2.29f;
        [SerializeField] float aspectoPlano = 0.85f;
        [SerializeField] float franjasHorizontales = 32f;
        [SerializeField] float anchoPlano = 2.45f;
        [SerializeField] float largoPlano = 3.75f;

        static readonly int IdApertura = Shader.PropertyToID("_Apertura");
        static readonly int IdTemblor = Shader.PropertyToID("_Temblor");
        static readonly int IdDeshacer = Shader.PropertyToID("_Deshacer");
        static readonly int IdOpacidad = Shader.PropertyToID("_Opacidad");
        static readonly int IdAspecto = Shader.PropertyToID("_Aspecto");
        static readonly int IdFranjas = Shader.PropertyToID("_Franjas");
        static readonly int IdGiroApertura = Shader.PropertyToID("_GiroApertura");
        static readonly int IdFase = Shader.PropertyToID("_Fase");
        static readonly int IdCentroOnda = Shader.PropertyToID("_CentroOnda");

        MaterialPropertyBlock bloque;
        Transform objetivoCache;
        MenuDePartida menuCache;
        float siguienteBusquedaMenu;
        bool bloqueInicializado;
        float ultAperturaBloque, ultTemblorBloque, ultDeshacerBloque, ultOpacidadBloque, ultFaseBloque;
        Vector2 ultCentroOndaBloque;
        Vector3 posicionObjetivoPrevia;
        bool previoInicializado;
        float velocidadMedida;
        float temblorActual;
        float deshacerActual;
        float opacidadActual;
        float visibilidadExterna = 1f;
        float faseInterna;
        Vector2 centroOndaUv = new(0.5f, 0.5f);
        Vector3 direccionMiradaFinal = new(0.95f, 0f, -0.26f);

        public ModoReflejoAgua Modo => modo;
        public Renderer MallaReflejo => mallaReflejo;
        public Transform ObjetivoSeguido => ResolverObjetivo();
        public Vector3 PosicionReflejoMundo => transform.position;
        public float AlturaAgua => alturaAgua;
        public float VelocidadMedida => velocidadMedida;
        public float TemblorActual => temblorActual;
        public float DeshacerActual => deshacerActual;
        public float OpacidadActual => opacidadActual;
        public float VisibilidadExterna
        {
            get => visibilidadExterna;
            set
            {
                visibilidadExterna = Mathf.Clamp01(value);
                AplicarBloque();
            }
        }

        /// <summary>Apertura real del circulo de la cabeza en el reflejo (0..1); nunca llega a cerrarse.</summary>
        public float AperturaCirculoNormalizada => Mathf.Max(aperturaCirculo, AperturaMinima);
        public float AperturaCirculoGrados => AperturaCirculoNormalizada * 360f;
        public bool CirculoAbierto => AperturaCirculoGrados >= 30f;
        public bool VisibleEnAgua => opacidadActual > 0.05f && mallaReflejo && mallaReflejo.enabled && gameObject.activeInHierarchy;

        public void ConfigurarPrologo(
            Renderer malla,
            float yAgua = -0.78f,
            float xBase = -4.15f,
            float zDesp = 2.05f,
            float ancho = 2.45f,
            float largo = 3.75f,
            float apertura = 0.22f)
        {
            mallaReflejo = malla;
            modo = ModoReflejoAgua.PrologoMuelle;
            alturaAgua = yAgua;
            offsetXBase = xBase;
            offsetZ = zDesp;
            anchoPlano = ancho;
            largoPlano = largo;
            aspectoPlano = 0.85f;
            aperturaCirculo = Mathf.Max(apertura, AperturaMinima);
            visibilidadExterna = 1f;
            AplicarEscalaPlano();
        }

        public void ConfigurarLlegadaFinal(
            Renderer malla,
            Transform objetivoOtraFigura,
            Vector3 direccionHaciaCamaraXZ,
            float yAgua = -0.78f,
            float ancho = 2.35f,
            float largo = 3.85f,
            float apertura = 0.22f)
        {
            mallaReflejo = malla;
            modo = ModoReflejoAgua.LlegadaFinal;
            objetivoExplicito = objetivoOtraFigura;
            alturaAgua = yAgua;
            anchoPlano = ancho;
            largoPlano = largo;
            aspectoPlano = 0.85f;
            aperturaCirculo = Mathf.Max(apertura, AperturaMinima);
            direccionHaciaCamaraXZ.y = 0f;
            if (direccionHaciaCamaraXZ.sqrMagnitude > 0.001f)
                direccionMiradaFinal = direccionHaciaCamaraXZ.normalized;
            visibilidadExterna = 0f;
            AplicarEscalaPlano();
        }

        /// <summary>Aplica la perturbacion del anillo abierto de tinta (0 en calma, 1 deshecho).</summary>
        public void FijarPerturbacion(float intensidadDeshacer, Vector3 centroOndaMundo)
        {
            deshacerActual = Mathf.Clamp01(intensidadDeshacer);
            Vector3 local = transform.InverseTransformPoint(centroOndaMundo);
            float u = Mathf.Clamp01(local.x + 0.5f);
            float v = Mathf.Clamp01(0.5f - local.z);
            centroOndaUv = new Vector2(u, v);
            AplicarBloque();
        }

        public void LimpiarPerturbacion()
        {
            deshacerActual = 0f;
            centroOndaUv = new Vector2(0.5f, 0.5f);
            AplicarBloque();
        }

        /// <summary>Sincroniza posicion y shader de inmediato (util en capturas, inicios y pruebas).</summary>
        public void SincronizarInmediato(float? temblorForzado = null)
        {
            Transform obj = ResolverObjetivo();
            if (obj)
            {
                ActualizarTransformDesde(obj);
                posicionObjetivoPrevia = obj.position;
                previoInicializado = true;
            }
            if (temblorForzado.HasValue)
                temblorActual = Mathf.Clamp01(temblorForzado.Value);
            ActualizarOpacidad();
            AplicarBloque();
        }

        /// <summary>Avanza el seguimiento y temblor en un paso fijo (determinista para pruebas).</summary>
        public void AvanzarPaso(float dt)
        {
            dt = Mathf.Clamp(dt, 0.0001f, 0.15f);
            if (!OpcionesDelJuego.ReducirMovimiento)
                faseInterna += dt;

            Transform obj = ResolverObjetivo();
            if (!obj)
            {
                if (opacidadActual > 0f || (mallaReflejo && mallaReflejo.enabled))
                {
                    opacidadActual = 0f;
                    AplicarBloque();
                }
                return;
            }

            Vector3 posActual = obj.position;
            if ((modo == ModoReflejoAgua.PrologoMuelle && posActual.z > zFinDesvanecer + 1f) ||
                visibilidadExterna <= 0.001f)
            {
                if (opacidadActual > 0f || (mallaReflejo && mallaReflejo.enabled))
                {
                    opacidadActual = 0f;
                    AplicarBloque();
                }
                posicionObjetivoPrevia = posActual;
                previoInicializado = true;
                velocidadMedida = 0f;
                temblorActual = 0f;
                return;
            }
            if (!previoInicializado)
            {
                posicionObjetivoPrevia = posActual;
                previoInicializado = true;
                velocidadMedida = 0f;
            }
            else
            {
                Vector3 delta = posActual - posicionObjetivoPrevia;
                posicionObjetivoPrevia = posActual;
                delta.y = 0f;
                float dist = delta.magnitude;
                if (dist > 2.5f)
                {
                    velocidadMedida = 0f;
                    temblorActual = 0f;
                }
                else
                {
                    float velInst = dist / dt;
                    velocidadMedida = Mathf.Lerp(velocidadMedida, velInst, 1f - Mathf.Exp(-10f * dt));
                }
            }

            float objTemblor = modo == ModoReflejoAgua.LlegadaFinal
                ? Mathf.Clamp01(velocidadMedida / 2.2f) * 0.45f
                : Mathf.Clamp01((velocidadMedida - 0.14f) / 1.9f);
            if (OpcionesDelJuego.ReducirMovimiento)
                objTemblor = 0f;

            float tasa = objTemblor > temblorActual ? 8.5f : 4.2f;
            temblorActual = Mathf.Lerp(temblorActual, objTemblor, 1f - Mathf.Exp(-tasa * dt));
            if (temblorActual < 0.005f) temblorActual = 0f;

            ActualizarTransformDesde(obj);
            ActualizarOpacidad();
            AplicarBloque();
        }

        void OnEnable()
        {
            previoInicializado = false;
            AplicarEscalaPlano();
            SincronizarInmediato();
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            if (!menuCache && Time.unscaledTime >= siguienteBusquedaMenu)
            {
                siguienteBusquedaMenu = Time.unscaledTime + 0.5f;
                menuCache = FindAnyObjectByType<MenuDePartida>();
            }
            if (menuCache && menuCache.Abierto) return;
            AvanzarPaso(Time.deltaTime);
        }

        Transform ResolverObjetivo()
        {
            if (objetivoExplicito) return objetivoExplicito;
            if (modo == ModoReflejoAgua.LlegadaFinal) return null;
            if (objetivoCache) return objetivoCache;

            MovimientoFigura mov = FindAnyObjectByType<MovimientoFigura>();
            if (mov) return objetivoCache = mov.transform;
            FiguraEterea fig = FindAnyObjectByType<FiguraEterea>();
            if (fig) return objetivoCache = fig.transform;
            return null;
        }

        void ActualizarTransformDesde(Transform obj)
        {
            if (modo == ModoReflejoAgua.PrologoMuelle)
            {
                Vector3 p = obj.position;
                float xAgua = Mathf.Clamp(offsetXBase + p.x * factorSeguimientoX, minX, maxX);
                // Mantiene el reflejo junto al cartel en la llegada (-56 -> -53.95) y junto a la figura al acercarse al borde.
                float ajusteZ = Mathf.Lerp(offsetZ, 0.35f, Mathf.InverseLerp(-56.5f, -47.0f, p.z));
                float zAgua = p.z + ajusteZ;
                transform.position = new Vector3(xAgua, alturaAgua + offsetAguaY, zAgua);
                transform.rotation = Quaternion.identity;
            }
            else
            {
                Vector3 p = obj.position;
                Vector3 dir = direccionMiradaFinal;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
                dir.Normalize();

                // El plano se extiende desde los pies de la figura que llega hacia la camara, invertido sobre el agua.
                transform.position = new Vector3(p.x, alturaAgua + offsetAguaY, p.z) + dir * (largoPlano * 0.44f);
                transform.rotation = Quaternion.LookRotation(-dir, Vector3.up);
            }
        }

        void ActualizarOpacidad()
        {
            if (modo == ModoReflejoAgua.PrologoMuelle)
            {
                Transform obj = ResolverObjetivo();
                if (!obj) { opacidadActual = 0f; return; }
                float z = obj.position.z;
                float factorLugar = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(zInicioDesvanecer, zFinDesvanecer, z));
                opacidadActual = opacidadBase * factorLugar * visibilidadExterna;
            }
            else
            {
                opacidadActual = opacidadBase * visibilidadExterna;
            }
        }

        void AplicarEscalaPlano()
        {
            transform.localScale = new Vector3(anchoPlano, 1f, largoPlano);
        }

        void AplicarBloque()
        {
            if (!mallaReflejo) return;
            bool activo = opacidadActual > 0.004f;
            if (mallaReflejo.enabled != activo) mallaReflejo.enabled = activo;
            if (!activo) return;

            float apertura = AperturaCirculoNormalizada;
            if (bloqueInicializado &&
                Mathf.Abs(apertura - ultAperturaBloque) < 0.0002f &&
                Mathf.Abs(temblorActual - ultTemblorBloque) < 0.0005f &&
                Mathf.Abs(deshacerActual - ultDeshacerBloque) < 0.0005f &&
                Mathf.Abs(opacidadActual - ultOpacidadBloque) < 0.0005f &&
                Mathf.Abs(faseInterna - ultFaseBloque) < 0.0001f &&
                (centroOndaUv - ultCentroOndaBloque).sqrMagnitude < 1e-6f)
                return;

            bloque ??= new MaterialPropertyBlock();
            mallaReflejo.GetPropertyBlock(bloque);
            if (!bloqueInicializado)
            {
                bloque.SetFloat(IdAspecto, aspectoPlano);
                bloque.SetFloat(IdFranjas, franjasHorizontales);
                bloque.SetFloat(IdGiroApertura, giroAperturaRad);
                bloqueInicializado = true;
            }
            ultAperturaBloque = apertura;
            ultTemblorBloque = temblorActual;
            ultDeshacerBloque = deshacerActual;
            ultOpacidadBloque = opacidadActual;
            ultFaseBloque = faseInterna;
            ultCentroOndaBloque = centroOndaUv;

            bloque.SetFloat(IdApertura, apertura);
            bloque.SetFloat(IdTemblor, temblorActual);
            bloque.SetFloat(IdDeshacer, deshacerActual);
            bloque.SetFloat(IdOpacidad, opacidadActual);
            bloque.SetFloat(IdFase, faseInterna);
            bloque.SetVector(IdCentroOnda, new Vector4(centroOndaUv.x, centroOndaUv.y, 0f, 0f));
            mallaReflejo.SetPropertyBlock(bloque);
        }

        /// <summary>Crea una malla horizontal 1x1 en XZ donde uv.y=0 esta en +Z (pies) y uv.y=1 en -Z (cabeza invertida).</summary>
        public static Mesh CrearMallaPlanoAgua(string nombre = "MallaReflejoAgua")
        {
            var m = new Mesh { name = nombre };
            m.vertices = new[]
            {
                new Vector3(-0.5f, 0f,  0.5f),
                new Vector3( 0.5f, 0f,  0.5f),
                new Vector3( 0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f, -0.5f),
            };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f),
            };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            return m;
        }
    }
}
