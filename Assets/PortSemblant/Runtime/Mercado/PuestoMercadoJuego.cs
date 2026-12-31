using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Estado vivo de cada puesto o cesta del Mercado de Hierro durante la partida:
    /// posición del letrero para estampar un dibujo, frente despejado de columnas,
    /// dos plazas para compradoras y recuento de reacciones contentas o defraudadas.
    /// </summary>
    public sealed class PuestoMercadoJuego
    {
        public string IdSigno { get; }
        public SignoEnEscena Signo { get; }
        public bool EsPuestoPrincipal { get; }
        public bool EsUmbral { get; }
        public bool EsCestaVacia { get; }
        public bool EsOpcional { get; }
        public bool PermiteSegundoUso { get; }

        public Vector3 PosicionLetreroMundo { get; }
        public Quaternion RotacionLetreroMundo { get; }
        public Vector2 TamanoEstampado { get; }
        public Vector3 PosicionFrente { get; }
        public Vector3 PosicionSoltarDibujo { get; }
        public Vector3[] PuntosEspera { get; }
        public Color ColorPaleta { get; }

        public DibujoSueltoMercado DibujoColgado { get; private set; }
        public int PersonasContentas { get; private set; }
        public int PersonasDefraudadas { get; private set; }
        public float TiempoUltimoColgado { get; private set; }

        /// <summary>Instante en que la primera persona quedó contenta con el último dibujo colgado; negativo si aún no ocurrió.</summary>
        public float TiempoPrimeraContenta { get; private set; } = -1f;
        public bool HuecoVisible => huecoGo && huecoGo.activeSelf;

        static readonly int IdModoHueco = Shader.PropertyToID("_ModoHueco");
        static readonly int IdOpacidadHueco = Shader.PropertyToID("_Opacidad");
        GameObject huecoGo;
        MeshRenderer rendererHueco;
        Material materialHueco;
        MaterialPropertyBlock bloqueHueco;

        /// <summary>Se dispara al registrar una compra contenta (sin alterar tiempos ni lógica).</summary>
        public static event System.Action<PuestoMercadoJuego, int> AlRegistrarContenta;

        /// <summary>Se dispara al consumirse el dibujo cuando el puesto queda rehecho.</summary>
        public static event System.Action<PuestoMercadoJuego> AlConsumirDibujoAlRehacer;

        public bool EstaRehecho => Signo && Signo.EstaRehecho;
        public string IdPersonaRehecha => Signo ? Signo.PersonaElegida : null;
        public string IdDibujoColgado => DibujoColgado ? DibujoColgado.IdDibujo : null;
        public Transform TransformReferencia => Signo ? Signo.transform : null;

        int turnoPlaza;

        public PuestoMercadoJuego(
            string idSigno,
            SignoEnEscena signo,
            bool esPrincipal,
            bool esUmbral,
            bool esCestaVacia,
            bool esOpcional,
            bool permiteSegundoUso,
            Vector3 posLetrero,
            Quaternion rotLetrero,
            Vector2 tamanoEstampado,
            Vector3 posFrente,
            Vector3 posSoltar,
            Vector3[] puntosEspera,
            Color colorPaleta)
        {
            IdSigno = idSigno;
            Signo = signo;
            EsPuestoPrincipal = esPrincipal;
            EsUmbral = esUmbral;
            EsCestaVacia = esCestaVacia;
            EsOpcional = esOpcional;
            PermiteSegundoUso = permiteSegundoUso;
            PosicionLetreroMundo = posLetrero;
            RotacionLetreroMundo = rotLetrero;
            TamanoEstampado = tamanoEstampado;
            PosicionFrente = posFrente;
            PosicionSoltarDibujo = posSoltar;
            PuntosEspera = puntosEspera;
            ColorPaleta = colorPaleta;
        }

        public EstadoPuestoLectura CrearLectura() => new(
            IdSigno,
            IdDibujoColgado,
            EstaRehecho,
            IdPersonaRehecha,
            PermiteSegundoUso);

        public ObjetivoSiluetaPuesto CrearObjetivoSilueta() => new(
            IdSigno,
            PosicionFrente,
            DibujoColgado != null,
            EstaRehecho,
            EsPuestoPrincipal);

        public Vector3 SiguientePuntoEspera()
        {
            if (PuntosEspera == null || PuntosEspera.Length == 0) return PosicionFrente;
            Vector3 p = PuntosEspera[turnoPlaza % PuntosEspera.Length];
            turnoPlaza++;
            return p;
        }

        public void Colgar(DibujoSueltoMercado nuevoDibujo, float tiempoActual)
        {
            if (DibujoColgado && DibujoColgado != nuevoDibujo)
                DibujoColgado.SoltarSueltoEn(PosicionSoltarDibujo);

            DibujoColgado = nuevoDibujo;
            PersonasContentas = 0;
            PersonasDefraudadas = 0;
            TiempoUltimoColgado = tiempoActual;
            TiempoPrimeraContenta = -1f;

            if (DibujoColgado)
                DibujoColgado.ColgarEnLetrero(PosicionLetreroMundo, RotacionLetreroMundo, TamanoEstampado);
        }

        public DibujoSueltoMercado DescolgarYSoltar()
        {
            DibujoSueltoMercado anterior = DibujoColgado;
            DibujoColgado = null;
            PersonasContentas = 0;
            PersonasDefraudadas = 0;
            if (anterior) anterior.SoltarSueltoEn(PosicionSoltarDibujo);
            return anterior;
        }

        public DibujoSueltoMercado DescolgarParaLlevar()
        {
            DibujoSueltoMercado anterior = DibujoColgado;
            DibujoColgado = null;
            PersonasContentas = 0;
            PersonasDefraudadas = 0;
            return anterior;
        }

        public void ConsumirDibujoAlRehacer()
        {
            if (DibujoColgado)
                DibujoColgado.MarcarConsumido();
            DibujoColgado = null;
            PersonasContentas = 0;
            PersonasDefraudadas = 0;
            AlConsumirDibujoAlRehacer?.Invoke(this);
        }

        public void LimpiarSinSoltar()
        {
            DibujoColgado = null;
            PersonasContentas = 0;
            PersonasDefraudadas = 0;
            OcultarHueco();
        }

        /// <summary>
        /// Muestra sobre el letrero el hueco punteado con el contorno del dibujo llevado al acercarse.
        /// </summary>
        public void ActualizarHueco(bool mostrar, Texture2D texturaDibujo, float intensidad, Transform padre)
        {
            if (!mostrar || EsCestaVacia || !texturaDibujo)
            {
                OcultarHueco();
                return;
            }

            if (!huecoGo)
            {
                Shader sh = Shader.Find("PortSemblant/DibujoPapel");
                if (!sh) sh = Shader.Find("Sprites/Default");
                materialHueco = new Material(sh) { name = "MatHueco_" + IdSigno, hideFlags = HideFlags.HideAndDontSave };
                bloqueHueco = new MaterialPropertyBlock();

                huecoGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                huecoGo.name = "HuecoLetrero_" + IdSigno;
                Object.Destroy(huecoGo.GetComponent<Collider>());
                if (padre) huecoGo.transform.SetParent(padre, false);

                Vector3 normalAfuera = -(RotacionLetreroMundo * Vector3.forward);
                huecoGo.transform.SetPositionAndRotation(PosicionLetreroMundo + normalAfuera * 0.025f, RotacionLetreroMundo);
                huecoGo.transform.localScale = new Vector3(TamanoEstampado.x * 1.06f, TamanoEstampado.y * 1.06f, 1f);

                rendererHueco = huecoGo.GetComponent<MeshRenderer>();
                rendererHueco.sharedMaterial = materialHueco;
                rendererHueco.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rendererHueco.receiveShadows = false;
            }

            Texture2D texActual = texturaDibujo;
            if (ultimaTexturaHueco != texActual)
            {
                ultimaTexturaHueco = texActual;
                materialHueco.mainTexture = texActual;
            }
            float opacidad = Mathf.Clamp01(intensidad);
            if (!huecoBloqueInicializado || Mathf.Abs(opacidad - ultimaIntensidadHueco) > 0.002f)
            {
                huecoBloqueInicializado = true;
                ultimaIntensidadHueco = opacidad;
                rendererHueco.GetPropertyBlock(bloqueHueco);
                bloqueHueco.SetFloat(IdModoHueco, 1f);
                bloqueHueco.SetFloat(IdOpacidadHueco, opacidad);
                rendererHueco.SetPropertyBlock(bloqueHueco);
            }
            if (!huecoGo.activeSelf) huecoGo.SetActive(true);
        }

        Texture2D ultimaTexturaHueco;
        float ultimaIntensidadHueco = -1f;
        bool huecoBloqueInicializado;

        Transform anclaLetrero;

        /// <summary>Punto del letrero para señalarlo; la raíz del puesto queda lejos de donde se cuelga.</summary>
        public Transform AnclaDelLetrero(Transform padre)
        {
            if (!anclaLetrero)
            {
                anclaLetrero = new GameObject("AnclaLetrero_" + IdSigno).transform;
                anclaLetrero.SetParent(padre, false);
                anclaLetrero.position = PosicionLetreroMundo;
            }
            return anclaLetrero;
        }

        public void OcultarHueco()
        {
            if (huecoGo && huecoGo.activeSelf) huecoGo.SetActive(false);
        }

        public void DestruirVisuales()
        {
            if (huecoGo) Object.Destroy(huecoGo);
            if (materialHueco) Object.Destroy(materialHueco);
            if (anclaLetrero) Object.Destroy(anclaLetrero.gameObject);
            huecoGo = null;
            materialHueco = null;
            ultimaTexturaHueco = null;
            ultimaIntensidadHueco = -1f;
            huecoBloqueInicializado = false;
        }

        public int RegistrarContenta()
        {
            PersonasContentas++;
            if (TiempoPrimeraContenta < 0f) TiempoPrimeraContenta = Time.time;
            AlRegistrarContenta?.Invoke(this, PersonasContentas);
            return PersonasContentas;
        }

        public bool RegistrarDefraudada(ResultadoVisitaPuesto resultado)
        {
            bool debeCaer = DecisorDeCompraMercado.DebeCaerDibujoEquivocado(resultado, PersonasDefraudadas, out int nuevo);
            PersonasDefraudadas = nuevo;
            return debeCaer;
        }

        public float DistanciaHorizontal(Vector3 posicion)
        {
            float dFrente = Vector2.Distance(
                new Vector2(posicion.x, posicion.z),
                new Vector2(PosicionFrente.x, PosicionFrente.z));
            float dLetrero = Vector2.Distance(
                new Vector2(posicion.x, posicion.z),
                new Vector2(PosicionLetreroMundo.x, PosicionLetreroMundo.z));
            return Mathf.Min(dFrente, dLetrero);
        }

        public static PuestoMercadoJuego CrearDesdeSigno(SignoEnEscena signo, string idSigno)
        {
            bool esPrincipal = idSigno is "frito" or "hielo" or "vivo" or "seco";
            bool esUmbral = idSigno == "umbral-cestas";
            bool esOpcional = idSigno == "toldos";
            bool dobleUso = idSigno == "seco";

            Transform raiz = signo.transform;
            Vector3 normalAfuera = raiz.forward;
            normalAfuera.y = 0f;
            if (normalAfuera.sqrMagnitude < 0.001f) normalAfuera = Vector3.forward;
            normalAfuera.Normalize();

            // En Unity la cara frontal del Quad apunta hacia -Z local, así que mirar hacia -normalAfuera deja el dibujo derecho.
            Quaternion rotLetrero = Quaternion.LookRotation(-normalAfuera, Vector3.up);
            Vector3 posLetrero;
            Vector2 tamano;
            Vector3 posFrente;
            Vector3 posSoltar;
            Vector3[] esperas;

            if (esUmbral)
            {
                Transform etq = raiz.Find("Etiqueta mar");
                Vector3 centro = etq ? etq.position : raiz.TransformPoint(new Vector3(-1.05f, 1.12f, 1.32f));
                posLetrero = centro + normalAfuera * 0.09f;
                tamano = new Vector2(0.96f, 0.56f);
                posFrente = new Vector3(centro.x, 0f, centro.z) + normalAfuera * 1.45f;
                posSoltar = new Vector3(posFrente.x, 0.88f, posFrente.z) + normalAfuera * 0.35f;
                Vector3 lado = Vector3.Cross(Vector3.up, normalAfuera);
                esperas = new[]
                {
                    posFrente - lado * 0.65f,
                    posFrente + lado * 0.65f,
                };
            }
            else
            {
                posLetrero = raiz.TransformPoint(new Vector3(0f, 2.55f, 1.85f));
                tamano = new Vector2(1.42f, 0.92f);

                // Posiciones de frente y espera despejadas de las columnas y ladeadas para no tapar jamás el letrero.
                float ladoX = raiz.position.x < 0f ? -4.75f : 4.75f;
                float esperaX = raiz.position.x < 0f ? -4.55f : 4.55f;
                float zBase = raiz.position.z;

                if (idSigno is "frito" or "hielo")
                {
                    posFrente = new Vector3(ladoX, 0f, 29.55f);
                    esperas = new[]
                    {
                        new Vector3(esperaX, 0f, 30.85f),
                        new Vector3(esperaX, 0f, 31.95f),
                    };
                }
                else
                {
                    posFrente = new Vector3(ladoX, 0f, zBase);
                    esperas = new[]
                    {
                        new Vector3(esperaX, 0f, zBase - 1.35f),
                        new Vector3(esperaX, 0f, zBase + 1.35f),
                    };
                }

                float soltarX = raiz.position.x < 0f ? -3.85f : 3.85f;
                posSoltar = new Vector3(soltarX, 0.90f, posFrente.z);
            }

            Color paleta = new(0.85f, 0.45f, 0.25f, 1f);
            if (signo.Datos && signo.Datos.usos is { Length: > 0 } && signo.Datos.usos[0].paleta is { Length: > 0 })
                paleta = signo.Datos.usos[0].paleta[0];

            return new PuestoMercadoJuego(
                idSigno, signo, esPrincipal, esUmbral, false, esOpcional, dobleUso,
                posLetrero, rotLetrero, tamano, posFrente, posSoltar, esperas, paleta);
        }

        public static PuestoMercadoJuego CrearCestaVacia(SignoEnEscena signoUmbral)
        {
            Transform raiz = signoUmbral.transform;
            Vector3 normalAfuera = raiz.forward;
            normalAfuera.y = 0f;
            normalAfuera.Normalize();
            Transform etqVacia = raiz.Find("Etiqueta vacía");
            Vector3 centro = etqVacia ? etqVacia.position : raiz.TransformPoint(new Vector3(1.15f, 1.12f, 1.32f));
            Vector3 posFrente = new Vector3(centro.x, 0f, centro.z) + normalAfuera * 1.45f;
            Vector3 lado = Vector3.Cross(Vector3.up, normalAfuera);
            return new PuestoMercadoJuego(
                "umbral-cesta-vacia",
                null,
                esPrincipal: false,
                esUmbral: false,
                esCestaVacia: true,
                esOpcional: false,
                permiteSegundoUso: false,
                posLetrero: centro + normalAfuera * 0.09f,
                rotLetrero: Quaternion.LookRotation(-normalAfuera, Vector3.up),
                tamanoEstampado: new Vector2(0.96f, 0.56f),
                posFrente: posFrente,
                posSoltar: posFrente + Vector3.up * 0.88f,
                puntosEspera: new[] { posFrente - lado * 0.55f, posFrente + lado * 0.55f },
                colorPaleta: Color.gray);
        }
    }
}
