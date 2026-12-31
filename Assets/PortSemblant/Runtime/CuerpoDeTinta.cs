using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant
{
    /// <summary>
    /// Cuerpo vivo de la figura: abrigo asimétrico de tinta sin cintura marcada, dos piernas que pisan
    /// sin patinar y se extienden al correr con fase de vuelo breve, cinco cintas suavizadas con Catmull-Rom
    /// detrás de los hombros y la lógica de la tinta (carga/sequedad, huellas, sangrado y salpicaduras).
    /// </summary>
    public sealed class CuerpoDeTinta : MonoBehaviour
    {
        public const int CantidadCintas = 5;

        const int Columnas = 28;
        const int Filas = 24;
        const int FilasFijas = 10;
        const int FilasUnidas = 12;
        const int PuntosSimCinta = 13;
        const int SubdivisionesCurva = 2;
        const int PuntosCurvaCinta = (PuntosSimCinta - 1) * SubdivisionesCurva + 1; // 25 puntos suaves (~4 cm)
        const int LadosPierna = 10;
        const int AnillosPierna = 15;
        const float Paso = 1f / 60f;
        const float SaltoMaximo = 1.5f;
        const float AnguloAbertura = 0.76f; // abierto por un costado, como un abrigo asimétrico
        const float LargoMuslo = 0.492f;
        const float LargoCana = 0.486f;
        const float AlturaCaderaLocal = 0.962f;
        const float AlturaTobillo = 0.052f;
        const float AlturaCabezaLocal = 1.732f;
        const float EsperaSangradoQuieta = 4.0f;
        const float DuracionTinteHuellas = 7.0f;
        const float RadioMaximoDesdeOrigen = 2.08f;

        // Silueta esbelta y continua de una pincelada: (y, radioX, radioZ, desplZ de columna orgánica).
        // Cuello redondeado que enlaza con el borde inferior del círculo, hombros sin esquinas poligonales,
        // cintura >= 84% del hombro (conserva el talle fino de 9f6896f sin sugerir género).
        static readonly Vector4[] Talle =
        {
            new(1.608f, 0.036f, 0.034f,  0.010f), // cuello alto (enlaza con el arco inferior del círculo)
            new(1.584f, 0.044f, 0.042f,  0.008f), // cuello medio
            new(1.552f, 0.064f, 0.054f,  0.004f), // transición cuello-trapecio continua
            new(1.516f, 0.104f, 0.068f, -0.002f), // clavícula redondeada
            new(1.476f, 0.142f, 0.082f, -0.008f), // curva superior de hombros
            new(1.430f, 0.156f, 0.092f, -0.012f), // hombros (ancho máximo = 0,156)
            new(1.365f, 0.152f, 0.096f, -0.014f), // espalda alta con curva torácica orgánica
            new(1.275f, 0.140f, 0.094f, -0.008f), // torso medio esbelto
            new(1.175f, 0.132f, 0.090f,  0.000f), // cintura recta esbelta (84,6% >= 80%)
            new(1.075f, 0.134f, 0.092f,  0.004f), // cadera alta
            new(0.975f, 0.140f, 0.098f,  0.000f), // cadera de abrigo (inicio continuo del faldón)
        };

        static readonly float[] LargoCinta = { 1.14f, 1.06f, 0.90f, 0.88f, 0.98f };
        static readonly float[] AnchoCinta = { 0.064f, 0.086f, 0.070f, 0.088f, 0.076f };
        // Ancladas pegadas a la nuca y a la caída del hombro izquierdo para caer por la espalda sin arco rígido.
        static readonly Vector3[] AnclaCinta =
        {
            new( 0.026f, 1.668f, -0.094f),
            new(-0.034f, 1.525f, -0.056f),
            new( 0.030f, 1.520f, -0.058f),
            new(-0.112f, 1.448f, -0.048f),
            new(-0.124f, 1.395f, -0.054f),
        };

        static readonly float[] CosPierna = CrearTrig(LadosPierna, true);
        static readonly float[] SinPierna = CrearTrig(LadosPierna, false);
        static readonly float[] GrosorPiernaTabla = CrearTablaGrosorPierna();
        static readonly float[] PesoRespiroFila = CrearTablaPesoRespiro();
        static readonly float[] TiroReducidoFila = CrearTablaTiro(true);
        static readonly float[] TiroNormalFila = CrearTablaTiro(false);
        static readonly float[] CosCol25 = CrearTrigPaso(Columnas, 0.25f, true);
        static readonly float[] SinCol25 = CrearTrigPaso(Columnas, 0.25f, false);
        static readonly float[] CosCol18 = CrearTrigPaso(Columnas, 0.18f, true);
        static readonly float[] SinCol18 = CrearTrigPaso(Columnas, 0.18f, false);
        static readonly float[] CosCol20 = CrearTrigPaso(Columnas, 0.20f, true);
        static readonly float[] SinCol20 = CrearTrigPaso(Columnas, 0.20f, false);
        static readonly float[] CosCol28 = CrearTrigPaso(Columnas, 0.28f, true);
        static readonly float[] SinCol28 = CrearTrigPaso(Columnas, 0.28f, false);
        static readonly float[] CombaPiernaTabla = CrearTablaCombaPierna();
        static readonly float[] PesoSegmentoPierna = CrearTablaPesoSegmentoPierna();
        static readonly int[] TramoPiernaTabla = CrearTablaTramoPierna();

        static float[] CrearTrig(int lados, bool coseno)
        {
            var r = new float[lados + 1];
            for (int i = 0; i <= lados; i++)
            {
                float a = i / (float)lados * Mathf.PI * 2f;
                r[i] = coseno ? Mathf.Cos(a) : Mathf.Sin(a);
            }
            return r;
        }

        static float[] CrearTrigPaso(int cols, float paso, bool coseno)
        {
            var r = new float[cols + 1];
            for (int i = 0; i <= cols; i++)
                r[i] = coseno ? Mathf.Cos(i * paso) : Mathf.Sin(i * paso);
            return r;
        }

        static float[] CrearTablaPesoRespiro()
        {
            var r = new float[Filas];
            for (int j = 0; j < Filas; j++)
                r[j] = (j is >= 3 and <= 8) ? Mathf.Sin((j - 2) / 7f * Mathf.PI) : 0f;
            return r;
        }

        static float[] CrearTablaTiro(bool reducir)
        {
            var r = new float[Filas];
            for (int j = FilasFijas; j < Filas; j++)
            {
                float s = Mathf.Clamp01((j - FilasFijas + 1) / (float)(Filas - FilasFijas));
                r[j] = reducir
                    ? Mathf.Lerp(0.28f, 0.065f, Mathf.Pow(s, 0.55f))
                    : Mathf.Lerp(0.135f, 0.008f, Mathf.Pow(s, 0.64f));
            }
            return r;
        }

        static float[] CrearTablaGrosorPierna()
        {
            var r = new float[AnillosPierna];
            for (int j = 0; j < AnillosPierna; j++)
                r[j] = GrosorDePierna(j / (float)(AnillosPierna - 1));
            return r;
        }

        static float[] CrearTablaCombaPierna()
        {
            var r = new float[AnillosPierna];
            for (int j = 0; j < AnillosPierna; j++)
            {
                float t = j / (float)(AnillosPierna - 1);
                if (t < 0.44f) r[j] = Mathf.Sin((t / 0.44f) * Mathf.PI) * 0.015f;
                else if (t < 0.86f) r[j] = Mathf.Sin(((t - 0.44f) / 0.42f) * Mathf.PI) * -0.018f;
                else r[j] = 0f;
            }
            return r;
        }

        static float[] CrearTablaPesoSegmentoPierna()
        {
            var r = new float[AnillosPierna];
            for (int j = 0; j < AnillosPierna; j++)
            {
                float t = j / (float)(AnillosPierna - 1);
                if (t < 0.44f) r[j] = t / 0.44f;
                else if (t < 0.86f) r[j] = (t - 0.44f) / 0.42f;
                else r[j] = Mathf.SmoothStep(0f, 1f, (t - 0.86f) / 0.14f);
            }
            return r;
        }

        static int[] CrearTablaTramoPierna()
        {
            var r = new int[AnillosPierna];
            for (int j = 0; j < AnillosPierna; j++)
            {
                float t = j / (float)(AnillosPierna - 1);
                r[j] = t < 0.44f ? 0 : (t < 0.86f ? 1 : 2);
            }
            return r;
        }

        static readonly int IdPigmento = Shader.PropertyToID("_Pigmento");
        static readonly int IdCarga = Shader.PropertyToID("_Carga");
        static readonly int IdCargaTinta = Shader.PropertyToID("_CargaTinta");
        static readonly int IdDibujo = Shader.PropertyToID("_Dibujo");
        static readonly int IdCabezaDisco = Shader.PropertyToID("_CabezaDisco");

        [SerializeField] Transform cuerpo;
        [SerializeField] MeshFilter manto;
        [SerializeField] MeshFilter piernas;
        [SerializeField] LineRenderer[] cintas;
        [SerializeField] MarcasDeTinta marcas;

        Vector3[] reposo, pos, previo, objetivo, vertManto, normManto;
        float[] largoVertical, largoHorizontal;
        Vector3[] vertPiernas, normPiernas;
        Vector3[][] cintaPos, cintaPrevio, cintaCurva;
        Mesh mallaManto, mallaPiernas;
        Renderer rendererManto, rendererPiernas;
        MaterialPropertyBlock bloque;
        readonly Vector3[] cachePosPieQuieto = new Vector3[2];
        readonly float[] cacheYSueloPieQuieto = new float[2];
        readonly float[] relojSueloPieQuieto = new float[2];
        readonly bool[] tieneCacheSueloPieQuieto = new bool[2];
        readonly Color[] ultPigmentoCinta = new Color[CantidadCintas];
        readonly float[] ultCargaCinta = new float[CantidadCintas];
        readonly bool[] bloqueCintaAplicado = new bool[CantidadCintas];
        float ultCargaTintaCinta = -1f;
        float ultDibujoCinta = -1f;
        Vector4 ultDiscoCabezaCinta;
        float ultAnchoEscalaCinta = -1f;

        readonly Vector3[] caderas = new Vector3[2], rodillas = new Vector3[2], tobillos = new Vector3[2];
        readonly Vector3[] centrosPierna = new Vector3[AnillosPierna];
        readonly bool[] piePlantado = new bool[2];
        readonly Vector3[] pieAnclado = new Vector3[2];
        readonly Vector3[] inicioVuelo = new Vector3[2];
        readonly bool[] huellaPendienteEnPaso = new bool[2];
        readonly Vector3[] ultimaHuellaPie = new Vector3[2];
        readonly bool[] tieneUltimaHuellaPie = new bool[2];
        Vector3 ultimaHuellaGlobal;
        bool tieneUltimaHuellaGlobal;

        readonly Color[] pigmentos = new Color[CantidadCintas];
        readonly float[] carga = new float[CantidadCintas];
        readonly float[] cargaObjetivo = new float[CantidadCintas];
        readonly RaycastHit[] impactosSuelo = new RaycastHit[12];

        float resto, reloj, faseMarcha, marcha;
        Vector3 posicionPrevia, velocidad, velocidadPrevia;
        float anguloPrevio;
        Vector3? anclaCabeza;
        Vector3? tangenteCabeza;
        bool preparado;

        float cargaDeTinta = 0.85f;
        float tiempoQuieta;
        float enfriamientoSalpicadura;
        Color pigmentoHuella;
        float tiempoTinteHuella;
        float progresoDibujo = 1f;
        EstadoSalto estadoSalto = EstadoSalto.EnSuelo;
        float progresoFaseSalto;
        float velocidadVerticalSalto;
        float colapsoMancha;
        bool ocultoEnMancha;
        Vector3 puntoColapsoMancha;
        Vector3 normalColapsoMancha = Vector3.forward;

        // Dinámica expresiva transmitida por FiguraEterea: respiración serena, inercia y asentamiento.
        float respiracionTorso;
        Vector3 aceleracionInercial;
        float velocidadAngularRad;
        float asentamientoAterrizaje;

        public static float AnchoDeCinta(int c) => AnchoCinta[c];
        public static float AnchoHombrosReposo => Talle[5].y;
        public static float AnchoCinturaReposo => Talle[8].y;
        public bool Preparado => preparado;
        public Vector3 Rodilla(int lado) => rodillas[lado];
        public Vector3 Tobillo(int lado) => tobillos[lado];
        public int CantidadVerticesManto => pos != null ? pos.Length : 0;
        public int CantidadPuntosCinta => PuntosCurvaCinta;
        public Vector3 VerticeMantoMundo(int k) => pos[k];
        public Vector3 PuntoCintaMundo(int cinta, int punto) => cintaCurva[cinta][punto];
        public Color PigmentoDeCinta(int cinta) => pigmentos[cinta];
        public float CargaDeCinta(int cinta) => carga[cinta];
        public float CargaObjetivoDeCinta(int cinta) => cargaObjetivo[cinta];
        public bool PieEnApoyo(int lado) => piePlantado[lado];
        public bool EnFaseDeVuelo => marcha > 0.35f && !piePlantado[0] && !piePlantado[1];
        public float CargaDeTinta => cargaDeTinta;
        public float TiempoQuieta => tiempoQuieta;
        public float IntensidadTinteHuellas => Mathf.Clamp01(tiempoTinteHuella / 2.2f);
        public Color PigmentoHuellas => pigmentoHuella;
        public MarcasDeTinta Marcas => marcas;
        public float FaseMarcha => faseMarcha;
        public float Marcha => marcha;

        public void FijarCargaDeTinta(float valor) => cargaDeTinta = Mathf.Clamp(valor, 0.05f, 1f);
        public void FijarProgresoDibujo(float progreso) => progresoDibujo = Mathf.Clamp01(progreso);

        /// <summary>Recibe respiración serena, aceleración horizontal, giro y asentamiento de aterrizaje desde FiguraEterea.</summary>
        public void FijarDinamicaCuerpo(float respiracion, Vector3 aceleracionHoriz, float velAngular, float asentamiento)
        {
            respiracionTorso = Mathf.Clamp(respiracion, -1f, 1f);
            aceleracionInercial = Vector3.ClampMagnitude(aceleracionHoriz, 12f);
            velocidadAngularRad = Mathf.Clamp(velAngular, -6.5f, 6.5f);
            asentamientoAterrizaje = Mathf.Clamp01(asentamiento);
        }

        public void FijarEstadoSalto(EstadoSalto estado, float progresoFase, float velocidadVertical)
        {
            if (estadoSalto == EstadoSalto.Cayendo && estado == EstadoSalto.Aterrizando && !OpcionesDelJuego.ReducirMovimiento)
                SalpicarGesto(transform.position + Vector3.up * 0.12f, transform.forward + Vector3.up * 0.2f, 2.0f, 3);
            estadoSalto = estado;
            progresoFaseSalto = Mathf.Clamp01(progresoFase);
            velocidadVerticalSalto = velocidadVertical;
        }

        public void FijarColapsoMancha(float factor, bool ocultar, Vector3 puntoSuperficie, Vector3 normalSuperficie)
        {
            colapsoMancha = Mathf.Clamp01(factor);
            ocultoEnMancha = ocultar;
            puntoColapsoMancha = puntoSuperficie;
            normalColapsoMancha = normalSuperficie.sqrMagnitude > 0.001f ? normalSuperficie.normalized : Vector3.forward;

            bool mostrar = !ocultoEnMancha;
            if (!rendererManto && manto) manto.TryGetComponent(out rendererManto);
            if (!rendererPiernas && piernas) piernas.TryGetComponent(out rendererPiernas);
            if (rendererManto && rendererManto.enabled != mostrar) rendererManto.enabled = mostrar;
            if (rendererPiernas && rendererPiernas.enabled != mostrar) rendererPiernas.enabled = mostrar;
            if (cintas != null)
            {
                for (int i = 0; i < cintas.Length; i++)
                    if (cintas[i] && cintas[i].enabled != mostrar) cintas[i].enabled = mostrar;
            }
        }

        public void ConfigurarEnEditor(Transform c, MeshFilter m, MeshFilter p, LineRenderer[] cs, MarcasDeTinta mc = null)
        {
            cuerpo = c;
            manto = m;
            piernas = p;
            cintas = cs;
            marcas = mc;
        }

        void OnDestroy()
        {
            Liberar(mallaManto);
            Liberar(mallaPiernas);
        }

        static void Liberar(Object o)
        {
            if (!o) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        /// <summary>Punto del mundo y tangente trasera donde termina el trazo de la cabeza.</summary>
        public void FijarAnclaCabeza(Vector3? ancla, Vector3? tangente = null)
        {
            anclaCabeza = ancla;
            tangenteCabeza = tangente;
        }

        /// <summary>Cada signo rehecho tiñe una cinta, en orden. Las nuevas entradas tiñen unos segundos las huellas.</summary>
        public void FijarPigmentos(IReadOnlyList<Color> colores)
        {
            Color ultimoNuevo = Color.clear;
            bool huboNuevo = false;

            for (int i = 0; i < CantidadCintas; i++)
            {
                bool hay = colores != null && i < colores.Count;
                if (hay)
                {
                    Color nuevo = colores[i];
                    bool cambio = cargaObjetivo[i] < 0.5f ||
                                  Mathf.Abs(pigmentos[i].r - nuevo.r) > 0.02f ||
                                  Mathf.Abs(pigmentos[i].g - nuevo.g) > 0.02f ||
                                  Mathf.Abs(pigmentos[i].b - nuevo.b) > 0.02f;
                    pigmentos[i] = nuevo;
                    if (cambio)
                    {
                        ultimoNuevo = nuevo;
                        huboNuevo = true;
                        if (cargaObjetivo[i] < 0.5f) carga[i] = 0f;
                    }
                }
                cargaObjetivo[i] = hay ? 1f : 0f;
            }

            if (huboNuevo)
            {
                pigmentoHuella = ultimoNuevo;
                tiempoTinteHuella = DuracionTinteHuellas;
            }
            else if (colores == null || colores.Count == 0)
            {
                tiempoTinteHuella = 0f;
            }
        }

        public int CintasTenidas
        {
            get
            {
                int n = 0;
                for (int i = 0; i < CantidadCintas; i++) if (cargaObjetivo[i] > 0.5f) n++;
                return n;
            }
        }

        /// <summary>Regla 4: dispara pocas gotas de tinta por un gesto fuerte (respetando ReducirMovimiento).</summary>
        public void SalpicarGesto(Vector3 origen, Vector3 direccion, float fuerza = 2.6f, int cantidad = 4)
        {
            if (OpcionesDelJuego.ReducirMovimiento) return;
            Preparar();
            if (!marcas) return;
            marcas.Salpicar(origen, direccion, fuerza, cantidad, pigmentoHuella, IntensidadTinteHuellas, Escala);
        }

        // ---------------------------------------------------------------- preparación

        static int Indice(int i, int j) => j * (Columnas + 1) + i;
        float Escala => Mathf.Max(0.25f, transform.lossyScale.y);

        /// <summary>
        /// Forma de reposo del manto en el espacio del cuerpo: abrigo asimétrico de una pincelada,
        /// cintura recta (>= 85% del hombro), abierto por el costado derecho y más largo por detrás.
        /// </summary>
        static Vector3 FormaDeReposo(int i, int j)
        {
            float a = i / (float)Columnas * Mathf.PI * 2f + AnguloAbertura;
            float seno = Mathf.Sin(a), coseno = Mathf.Cos(a);
            if (j < Talle.Length)
            {
                Vector4 t = Talle[j];
                float izquierdaHombro = Mathf.Clamp01(-seno);
                float derechaHombro = Mathf.Clamp01(seno);
                // Caída suave del hombro sin brazo y acople continuo en el hombro del brazo único.
                float pesoHombro = j is >= 3 and <= 6 ? Mathf.Sin((j - 2) / 5f * Mathf.PI) : 0f;
                float rx = t.y + 0.007f * derechaHombro * pesoHombro;
                float y = t.x - 0.013f * izquierdaHombro * pesoHombro;
                return new Vector3(seno * rx, y, coseno * t.z + t.w);
            }

            float s = (j - Talle.Length + 1) / (float)(Filas - Talle.Length);
            float atras = Mathf.Clamp01(-coseno);
            float izquierda = Mathf.Clamp01(-seno);
            float ladoAbierto = Mathf.Clamp01(seno * 0.72f + coseno * 0.68f);

            // Conserva 9f6896f: abrigo esbelto, caída larga casi al suelo por detrás y abertura fluida en el paso.
            float bajo = 0.34f + 0.09f * ladoAbierto - 0.25f * atras - 0.055f * izquierda + 0.022f * Mathf.Sin(a * 3f + 0.7f);
            float pliegue = 1f + 0.095f * s * s * Mathf.Sin(a * 4f + s * 1.45f) + 0.042f * s * Mathf.Sin(a * 2f - 0.55f);
            float r = Mathf.Lerp(0.140f, 0.228f, Mathf.Pow(s, 1.30f)) * pliegue;
            float rz = Mathf.Lerp(0.098f, 0.198f, Mathf.Pow(s, 1.30f)) * pliegue;
            return new Vector3(
                seno * r - 0.036f * izquierda * s,
                Mathf.Lerp(0.975f, bajo, s),
                coseno * rz - 0.165f * s * s * atras);
        }

        /// <summary>Malla del manto en reposo. La segunda UV guarda la posición de reposo para que la pintura no resbale al moverse.</summary>
        public static Mesh CrearMallaManto()
        {
            int total = (Columnas + 1) * Filas;
            var v = new Vector3[total];
            var uv = new Vector2[total];
            var rep = new List<Vector3>(total);
            for (int j = 0; j < Filas; j++)
                for (int i = 0; i <= Columnas; i++)
                {
                    int k = Indice(i, j);
                    v[k] = FormaDeReposo(i, j);
                    uv[k] = new Vector2(i / (float)Columnas, j / (float)(Filas - 1));
                    rep.Add(v[k]);
                }
            var tri = new int[Columnas * (Filas - 1) * 6];
            int q = 0;
            for (int j = 0; j < Filas - 1; j++)
                for (int i = 0; i < Columnas; i++)
                {
                    int a = Indice(i, j), b = Indice(i, j + 1);
                    tri[q++] = a; tri[q++] = b; tri[q++] = a + 1;
                    tri[q++] = a + 1; tri[q++] = b; tri[q++] = b + 1;
                }
            var m = new Mesh { name = "Manto", vertices = v, uv = uv, triangles = tri };
            m.SetUVs(1, rep);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        public static Mesh CrearMallaPiernas()
        {
            int porPierna = (LadosPierna + 1) * AnillosPierna;
            var v = new Vector3[porPierna * 2];
            var uv = new Vector2[porPierna * 2];
            var rep = new List<Vector3>(porPierna * 2);
            var tri = new int[LadosPierna * (AnillosPierna - 1) * 6 * 2];
            int q = 0;
            for (int p = 0; p < 2; p++)
            {
                float lado = p == 0 ? -1f : 1f;
                for (int j = 0; j < AnillosPierna; j++)
                    for (int i = 0; i <= LadosPierna; i++)
                    {
                        float t = j / (float)(AnillosPierna - 1);
                        float a = i / (float)LadosPierna * Mathf.PI * 2f;
                        int k = p * porPierna + j * (LadosPierna + 1) + i;
                        v[k] = new Vector3(lado * 0.07f + Mathf.Cos(a) * 0.03f, Mathf.Lerp(0.95f, 0.03f, t), Mathf.Sin(a) * 0.03f);
                        uv[k] = new Vector2(i / (float)LadosPierna, t);
                        rep.Add(v[k]);
                    }
                for (int j = 0; j < AnillosPierna - 1; j++)
                    for (int i = 0; i < LadosPierna; i++)
                    {
                        int a = p * porPierna + j * (LadosPierna + 1) + i, b = a + LadosPierna + 1;
                        tri[q++] = a; tri[q++] = a + 1; tri[q++] = b;
                        tri[q++] = a + 1; tri[q++] = b + 1; tri[q++] = b;
                    }
            }
            var m = new Mesh { name = "Piernas", vertices = v, uv = uv, triangles = tri };
            m.SetUVs(1, rep);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        void Preparar()
        {
            if (preparado || !cuerpo || !manto || !piernas) return;
            if (!marcas) marcas = GetComponentInChildren<MarcasDeTinta>(true);
            if (marcas) marcas.AsegurarPreparado(transform);

            int total = (Columnas + 1) * Filas;
            reposo = new Vector3[total];
            pos = new Vector3[total];
            previo = new Vector3[total];
            objetivo = new Vector3[total];
            vertManto = new Vector3[total];
            normManto = new Vector3[total];
            largoVertical = new float[total];
            largoHorizontal = new float[total];
            for (int j = 0; j < Filas; j++)
                for (int i = 0; i <= Columnas; i++)
                    reposo[Indice(i, j)] = FormaDeReposo(i, j);
            for (int j = 0; j < Filas; j++)
                for (int i = 0; i <= Columnas; i++)
                {
                    int k = Indice(i, j);
                    if (j > 0) largoVertical[k] = Vector3.Distance(reposo[k], reposo[Indice(i, j - 1)]);
                    if (i > 0) largoHorizontal[k] = Vector3.Distance(reposo[k], reposo[Indice(i - 1, j)]);
                }

            mallaManto = CrearMallaManto();
            mallaPiernas = CrearMallaPiernas();
            mallaManto.hideFlags = mallaPiernas.hideFlags = HideFlags.HideAndDontSave;
            mallaManto.MarkDynamic();
            mallaPiernas.MarkDynamic();
            mallaManto.bounds = new Bounds(new Vector3(0f, 0.9f, 0f), new Vector3(2.8f, 2.4f, 2.8f));
            mallaPiernas.bounds = new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(2.0f, 1.6f, 2.0f));
            manto.sharedMesh = mallaManto;
            piernas.sharedMesh = mallaPiernas;
            manto.TryGetComponent(out rendererManto);
            piernas.TryGetComponent(out rendererPiernas);
            vertPiernas = mallaPiernas.vertices;
            normPiernas = mallaPiernas.normals;

            cintaPos = new Vector3[CantidadCintas][];
            cintaPrevio = new Vector3[CantidadCintas][];
            cintaCurva = new Vector3[CantidadCintas][];
            for (int c = 0; c < CantidadCintas; c++)
            {
                cintaPos[c] = new Vector3[PuntosSimCinta];
                cintaPrevio[c] = new Vector3[PuntosSimCinta];
                cintaCurva[c] = new Vector3[PuntosCurvaCinta];
            }
            preparado = true;
            Recolocar();
        }

        /// <summary>Coloca manto, piernas y cintas en reposo (cayendo por la espalda) donde esté la figura.</summary>
        public void Recolocar(bool limpiarMarcas = false)
        {
            if (!preparado) { Preparar(); return; }
            float esc = Escala;
            resto = 0f;
            posicionPrevia = transform.position;
            anguloPrevio = transform.eulerAngles.y;
            velocidad = velocidadPrevia = Vector3.zero;
            aceleracionInercial = Vector3.zero;
            velocidadAngularRad = 0f;
            respiracionTorso = 0f;
            asentamientoAterrizaje = 0f;
            marcha = 0f;
            tiempoQuieta = 0f;
            tieneUltimaHuellaPie[0] = tieneUltimaHuellaPie[1] = false;
            tieneUltimaHuellaGlobal = false;
            huellaPendienteEnPaso[0] = huellaPendienteEnPaso[1] = false;
            tieneCacheSueloPieQuieto[0] = tieneCacheSueloPieQuieto[1] = false;
            for (int c = 0; c < CantidadCintas; c++) bloqueCintaAplicado[c] = false;
            ultAnchoEscalaCinta = -1f;
            if (marcas)
            {
                marcas.SoltarManchaQuieta();
                if (limpiarMarcas) marcas.LimpiarTodo();
            }

            for (int k = 0; k < pos.Length; k++) pos[k] = previo[k] = cuerpo.TransformPoint(reposo[k]);
            for (int c = 0; c < CantidadCintas; c++)
            {
                Vector3 ancla = Ancla(c);
                // En reposo caen pegadas con naturalidad por la espalda; cinta 0 cae suave hacia fuera-atrás-abajo.
                float abanico = c == 0 ? -0.18f : (c == 1 ? -0.10f : c == 2 ? 0.10f : (c == 3 ? -0.20f : -0.14f));
                Vector3 dir = (-transform.forward * 0.16f + transform.right * abanico - transform.up * 0.97f).normalized;
                float tramo = LargoCinta[c] * esc / (PuntosSimCinta - 1);
                for (int i = 0; i < PuntosSimCinta; i++)
                    cintaPos[c][i] = cintaPrevio[c][i] = ancla + dir * (tramo * i);
            }
            PlantarPiesEnReposo();
            Dibujar();
        }

        void PlantarPiesEnReposo()
        {
            float esc = Escala;
            for (int p = 0; p < 2; p++)
            {
                float lado = p == 0 ? -1f : 1f;
                caderas[p] = cuerpo.TransformPoint(new Vector3(lado * 0.068f, AlturaCaderaLocal, 0f));
                Vector3 basePie = transform.position + transform.right * (lado * 0.072f * esc) + transform.forward * (lado * 0.048f * esc);
                float ySuelo = AlturaDeSueloEn(basePie, transform.position.y);
                pieAnclado[p] = new Vector3(basePie.x, ySuelo + AlturaTobillo * esc, basePie.z);
                inicioVuelo[p] = pieAnclado[p];
                piePlantado[p] = true;
                tobillos[p] = pieAnclado[p];
                rodillas[p] = Rodilla(caderas[p], ref tobillos[p], transform.forward + transform.right * (lado * 0.12f), esc);
            }
        }

        // ---------------------------------------------------------------- avance

        public void Avanzar(float dt)
        {
            Preparar();
            if (!preparado) return;

            dt = Mathf.Clamp(dt, 0.0001f, 0.1f);
            Vector3 delta = transform.position - posicionPrevia;
            if (delta.sqrMagnitude > SaltoMaximo * SaltoMaximo)
            {
                Recolocar(limpiarMarcas: true);
                return;
            }
            posicionPrevia = transform.position;
            delta.y = 0f;
            velocidadPrevia = velocidad;
            Vector3 velInst = Vector3.ClampMagnitude(delta / dt, 6f);
            velocidad = Vector3.Lerp(velocidad, velInst, 1f - Mathf.Exp(-14f * dt));

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            if (!reducir) reloj += dt;

            ActualizarLogicaDeTinta(dt, velInst, reducir);
            MoverPiernas(dt, delta);

            resto = Mathf.Min(resto + dt, 0.1f);
            bool ejecutaraPaso = resto >= Paso;
            int filasObjetivo = ejecutaraPaso ? Filas : FilasFijas;

            Matrix4x4 mCuerpo = cuerpo.localToWorldMatrix;
            float ampRespiro = reducir ? 0f : respiracionTorso;
            bool aplicarRespiro = Mathf.Abs(ampRespiro) > 0.0001f;
            for (int j = 0; j < filasObjetivo; j++)
            {
                // Expansión serena del pecho y hombros al respirar en reposo (desactivada con ReducirMovimiento).
                float pesoPe = PesoRespiroFila[j];
                int filaBase = j * (Columnas + 1);
                if (aplicarRespiro && pesoPe > 0f)
                {
                    float escRad = 1f + ampRespiro * 0.036f * pesoPe;
                    float alzaY = ampRespiro * 0.012f * pesoPe;
                    for (int i = 0; i <= Columnas; i++)
                    {
                        int k = filaBase + i;
                        Vector3 r = reposo[k];
                        objetivo[k] = mCuerpo.MultiplyPoint3x4(new Vector3(r.x * escRad, r.y + alzaY, r.z * escRad));
                    }
                }
                else
                {
                    for (int i = 0; i <= Columnas; i++)
                    {
                        int k = filaBase + i;
                        objetivo[k] = mCuerpo.MultiplyPoint3x4(reposo[k]);
                    }
                }
            }

            for (; resto >= Paso; resto -= Paso)
            {
                PasoDelManto(reducir);
                PasoDeCintas(reducir);
            }
            for (int j = 0; j < FilasFijas; j++)
                for (int i = 0; i <= Columnas; i++)
                {
                    int k = Indice(i, j);
                    pos[k] = previo[k] = objetivo[k];
                }
            for (int c = 0; c < CantidadCintas; c++)
                carga[c] = Mathf.MoveTowards(carga[c], cargaObjetivo[c], dt * 0.65f);

            if (marcas) marcas.AvanzarYActualizarMalla(dt);
            Dibujar();
        }

        void ActualizarLogicaDeTinta(float dt, Vector3 velInst, bool reducir)
        {
            float rapidez = velocidad.magnitude;
            float esc = Escala;

            if (rapidez > 1.0f)
            {
                float tasa = Mathf.Lerp(0.045f, 0.22f, Mathf.Clamp01((rapidez - 1.0f) / 3.4f));
                cargaDeTinta = Mathf.MoveTowards(cargaDeTinta, 0.06f, tasa * dt);
            }
            else if (rapidez < 0.25f)
            {
                cargaDeTinta = Mathf.MoveTowards(cargaDeTinta, 1.0f, 0.26f * dt);
            }

            if (tiempoTinteHuella > 0f) tiempoTinteHuella = Mathf.Max(0f, tiempoTinteHuella - dt);

            if (rapidez < 0.22f && velInst.magnitude < 0.25f)
            {
                tiempoQuieta += dt;
                if (tiempoQuieta >= EsperaSangradoQuieta && marcas)
                    marcas.ActualizarManchaQuieta(transform.position, dt, cargaDeTinta, pigmentoHuella, IntensidadTinteHuellas, esc);
            }
            else
            {
                if (tiempoQuieta >= EsperaSangradoQuieta && marcas)
                    marcas.SoltarManchaQuieta();
                tiempoQuieta = 0f;
            }

            if (enfriamientoSalpicadura > 0f) enfriamientoSalpicadura -= dt;
            float angActual = transform.eulerAngles.y;
            float velAngular = Mathf.Abs(Mathf.DeltaAngle(anguloPrevio, angActual)) / dt * Mathf.Deg2Rad;
            anguloPrevio = angActual;

            if (!reducir && enfriamientoSalpicadura <= 0f && marcas)
            {
                float prevRap = velocidadPrevia.magnitude;
                float desacel = (velInst.magnitude - prevRap) / dt;
                if (prevRap > 2.3f && velInst.magnitude < 0.8f && desacel < -9f)
                {
                    Vector3 dirFreno = velocidadPrevia.normalized;
                    marcas.Salpicar(transform.position + Vector3.up * (0.52f * esc) + dirFreno * (0.18f * esc),
                        dirFreno, 2.8f, 5, pigmentoHuella, IntensidadTinteHuellas, esc);
                    enfriamientoSalpicadura = 0.45f;
                }
                else if (velAngular > 4.2f && (rapidez > 0.7f || velAngular > 7.5f))
                {
                    Vector3 tang = (-transform.forward + transform.right * (Mathf.Sin(reloj * 13f) >= 0f ? 0.8f : -0.8f)).normalized;
                    marcas.Salpicar(transform.position + Vector3.up * (0.68f * esc) - transform.forward * (0.16f * esc),
                        tang, 2.3f, 4, pigmentoHuella, IntensidadTinteHuellas, esc);
                    enfriamientoSalpicadura = 0.42f;
                }
            }
        }

        // Zancada real con apoyo clavado al suelo, empuje extendido de la pierna de atrás, fase de vuelo breve
        // al correr, contrarrotación de cadera respecto a los hombros y una sola huella por apoyo.
        void MoverPiernas(float dt, Vector3 deltaHoriz)
        {
            float esc = Escala;
            float rapidez = velocidad.magnitude;
            float avanceReal = deltaHoriz.magnitude;
            float tRapidez = Mathf.Clamp01(rapidez / 4.4f);

            float marchaPrevia = marcha;
            marcha = Mathf.Lerp(marcha, Mathf.Clamp01(rapidez / 0.75f), 1f - Mathf.Exp(-10f * dt));
            float ciclo = Mathf.Lerp(1.18f, 2.08f, tRapidez) * esc;
            faseMarcha = Mathf.Repeat(faseMarcha + avanceReal / Mathf.Max(ciclo, 0.2f), 1f);

            // Al correr apoyo baja a 0,37: dos fases de vuelo breves (13% del ciclo cada una) donde ambos pies se despegan.
            float apoyo = Mathf.Lerp(0.56f, 0.37f, tRapidez);
            float alcancePaso = Mathf.Min(0.385f * esc, apoyo * ciclo * 0.5f);
            float alzada = Mathf.Lerp(0.08f, 0.28f, tRapidez) * esc;

            Vector3 sentido = avanceReal > 0.0005f
                ? (deltaHoriz / avanceReal)
                : (rapidez > 0.08f ? velocidad / rapidez : transform.forward);

            float maxAlcance = (LargoMuslo + LargoCana) * esc * 0.994f;
            // Contrarrotación de cadera frente a los hombros al avanzar la zancada.
            float giroCadera = Mathf.Sin(faseMarcha * Mathf.PI * 2f) * Mathf.Lerp(0.012f, 0.030f, tRapidez);
            // Centra la zancada bajo la proyección real de la cadera para que la inclinación del torso no estire ni arrastre el pie apoyado.
            Vector3 centroCadera = cuerpo.TransformPoint(new Vector3(0f, AlturaCaderaLocal, 0f));
            Vector3 baseCentro = new(centroCadera.x, transform.position.y, centroCadera.z);

            if (estadoSalto is EstadoSalto.Subiendo or EstadoSalto.Cayendo)
            {
                float sub = estadoSalto == EstadoSalto.Subiendo ? Mathf.Clamp01(velocidadVerticalSalto / 6f) : 0f;
                float cai = estadoSalto == EstadoSalto.Cayendo ? Mathf.Clamp01(-velocidadVerticalSalto / 6f) : 0f;
                for (int p = 0; p < 2; p++)
                {
                    float lado = p == 0 ? -1f : 1f;
                    caderas[p] = cuerpo.TransformPoint(new Vector3(lado * 0.072f, AlturaCaderaLocal, 0f));
                    piePlantado[p] = false;
                    huellaPendienteEnPaso[p] = false;
                    // En ascenso la pierna adelantada recoge rodilla y la trasera se extiende; en caída ambas buscan el suelo.
                    float avancePie = estadoSalto == EstadoSalto.Subiendo
                        ? (p == 1 ? 0.16f * sub : -0.18f * sub)
                        : (p == 1 ? 0.08f : -0.07f);
                    float alturaPie = estadoSalto == EstadoSalto.Subiendo
                        ? (p == 1 ? Mathf.Lerp(0.14f, 0.30f, sub) : Mathf.Lerp(0.08f, 0.10f, sub))
                        : Mathf.Lerp(0.18f, 0.08f, cai) + (p == 0 ? 0.04f : 0f);
                    tobillos[p] = baseCentro
                        + transform.right * (lado * 0.078f * esc)
                        + transform.forward * (avancePie * esc)
                        + Vector3.up * (alturaPie * esc);
                    rodillas[p] = Rodilla(caderas[p], ref tobillos[p], transform.forward + transform.right * (lado * 0.14f), esc);
                }
                return;
            }

            if (estadoSalto is EstadoSalto.Preparacion or EstadoSalto.Aterrizando)
            {
                for (int p = 0; p < 2; p++)
                {
                    float lado = p == 0 ? -1f : 1f;
                    caderas[p] = cuerpo.TransformPoint(new Vector3(lado * 0.072f, AlturaCaderaLocal, 0f));
                    Vector3 apoyoPie = baseCentro + transform.right * (lado * 0.095f * esc) + transform.forward * (lado * 0.055f * esc);
                    float ySuelo = AlturaDeSueloEn(apoyoPie, transform.position.y);
                    pieAnclado[p] = new Vector3(apoyoPie.x, ySuelo + AlturaTobillo * esc, apoyoPie.z);
                    piePlantado[p] = true;
                    huellaPendienteEnPaso[p] = false;
                    tobillos[p] = pieAnclado[p];
                    rodillas[p] = Rodilla(caderas[p], ref tobillos[p], transform.forward + transform.right * (lado * 0.16f), esc);
                }
                return;
            }

            for (int p = 0; p < 2; p++)
            {
                float lado = p == 0 ? -1f : 1f;
                caderas[p] = cuerpo.TransformPoint(new Vector3(lado * 0.068f, AlturaCaderaLocal, -lado * giroCadera));

                if (marcha < 0.08f)
                {
                    huellaPendienteEnPaso[p] = false;
                    Vector3 metaQuieta = baseCentro + transform.right * (lado * 0.072f * esc) + transform.forward * (lado * 0.048f * esc);
                    relojSueloPieQuieto[p] += dt;
                    float yQuieta;
                    if (tieneCacheSueloPieQuieto[p] &&
                        relojSueloPieQuieto[p] < 0.40f &&
                        (metaQuieta - cachePosPieQuieto[p]).sqrMagnitude < 0.0004f)
                    {
                        yQuieta = cacheYSueloPieQuieto[p];
                    }
                    else
                    {
                        yQuieta = AlturaDeSueloEn(metaQuieta, transform.position.y);
                        cachePosPieQuieto[p] = metaQuieta;
                        cacheYSueloPieQuieto[p] = yQuieta;
                        relojSueloPieQuieto[p] = 0f;
                        tieneCacheSueloPieQuieto[p] = true;
                    }
                    metaQuieta.y = yQuieta + AlturaTobillo * esc;

                    if (!piePlantado[p] || (pieAnclado[p] - metaQuieta).sqrMagnitude > (0.24f * esc) * (0.24f * esc))
                    {
                        pieAnclado[p] = Vector3.MoveTowards(tobillos[p], metaQuieta, 3.2f * esc * dt);
                        if ((pieAnclado[p] - metaQuieta).sqrMagnitude <= (0.02f * esc) * (0.02f * esc))
                        {
                            pieAnclado[p] = metaQuieta;
                            piePlantado[p] = true;
                        }
                    }
                    tobillos[p] = pieAnclado[p];
                    rodillas[p] = Rodilla(caderas[p], ref tobillos[p], transform.forward + transform.right * (lado * 0.14f), esc);
                    continue;
                }
                tieneCacheSueloPieQuieto[p] = false;

                // Al arrancar desde quietud, arma solo la próxima pisada tras el primer vuelo (no amontona marcas).
                if (marchaPrevia < 0.08f)
                    huellaPendienteEnPaso[p] = false;

                float f = Mathf.Repeat(faseMarcha + p * 0.5f, 1f);
                bool enFaseApoyo = f < apoyo;

                if (enFaseApoyo)
                {
                    if (!piePlantado[p])
                    {
                        Vector3 aterrizaje = baseCentro + transform.right * (lado * 0.056f * esc) + sentido * alcancePaso;
                        float ySuelo = AlturaDeSueloEn(aterrizaje, transform.position.y);
                        pieAnclado[p] = new Vector3(aterrizaje.x, ySuelo + AlturaTobillo * esc, aterrizaje.z);
                        piePlantado[p] = true;

                        // Una sola marca por apoyo real, separada al menos por la zancada.
                        if (huellaPendienteEnPaso[p] && marcas && dt > 0f)
                        {
                            float dMismo = tieneUltimaHuellaPie[p] ? DistHoriz(pieAnclado[p], ultimaHuellaPie[p]) : 99f;
                            float dOtra = tieneUltimaHuellaGlobal ? DistHoriz(pieAnclado[p], ultimaHuellaGlobal) : 99f;
                            if (dMismo >= 0.48f * esc && dOtra >= 0.30f * esc)
                            {
                                if (marcas.EstamparHuella(pieAnclado[p], sentido, cargaDeTinta, pigmentoHuella, IntensidadTinteHuellas, esc))
                                {
                                    ultimaHuellaPie[p] = pieAnclado[p];
                                    tieneUltimaHuellaPie[p] = true;
                                    ultimaHuellaGlobal = pieAnclado[p];
                                    tieneUltimaHuellaGlobal = true;
                                }
                            }
                        }
                        huellaPendienteEnPaso[p] = false;
                    }

                    // Si la cadera se adelanta demasiado en un tirón brusco, extiende la pierna de empuje sin rearmar huella.
                    float distCadera = Vector3.Distance(caderas[p], pieAnclado[p]);
                    if (distCadera > maxAlcance)
                    {
                        Vector3 dirEstirada = (pieAnclado[p] - caderas[p]) / distCadera;
                        tobillos[p] = caderas[p] + dirEstirada * maxAlcance;
                    }
                    else
                    {
                        tobillos[p] = pieAnclado[p];
                    }
                }
                else
                {
                    if (piePlantado[p])
                    {
                        inicioVuelo[p] = tobillos[p];
                        piePlantado[p] = false;
                        huellaPendienteEnPaso[p] = true;
                    }
                    float u = (f - apoyo) / Mathf.Max(0.01f, 1f - apoyo);
                    Vector3 meta = baseCentro + transform.right * (lado * 0.056f * esc) + sentido * alcancePaso;
                    meta.y = transform.position.y + AlturaTobillo * esc;

                    // Al empezar el vuelo tras empujar, la pierna trasera se extiende brevemente antes de recoger la rodilla.
                    float empujeAtras = Mathf.Sin(Mathf.Clamp01(u / 0.28f) * Mathf.PI) * (0.11f * tRapidez * esc);
                    Vector3 pie = Vector3.Lerp(inicioVuelo[p], meta, Mathf.SmoothStep(0f, 1f, u)) - sentido * empujeAtras;
                    pie.y += Mathf.Sin(u * Mathf.PI) * alzada * Mathf.Lerp(1.12f, 0.86f, u);
                    tobillos[p] = pie;
                }

                rodillas[p] = Rodilla(caderas[p], ref tobillos[p], transform.forward + transform.right * (lado * 0.14f), esc);
            }
        }

        static float DistHoriz(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        float AlturaDeSueloEn(Vector3 punto, float respaldoY)
        {
            int n = Physics.RaycastNonAlloc(
                punto + Vector3.up * 0.7f,
                Vector3.down,
                impactosSuelo,
                1.4f,
                ~0,
                QueryTriggerInteraction.Ignore);

            float menor = float.MaxValue;
            float y = respaldoY;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = impactosSuelo[i];
                if (!h.collider || h.collider.isTrigger) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.normal.y < 0.55f) continue;
                if (h.distance < menor)
                {
                    menor = h.distance;
                    y = h.point.y;
                }
            }
            return y;
        }

        static Vector3 Rodilla(Vector3 cadera, ref Vector3 tobillo, Vector3 frente, float esc)
        {
            float muslo = LargoMuslo * esc;
            float cana = LargoCana * esc;
            Vector3 d = tobillo - cadera;
            float largo = d.magnitude;
            float maximo = (muslo + cana) * 0.996f;
            if (largo > maximo)
            {
                tobillo = cadera + d * (maximo / largo);
                d = tobillo - cadera;
                largo = maximo;
            }
            Vector3 eje = d / Mathf.Max(largo, 0.0001f);
            float a = (muslo * muslo - cana * cana + largo * largo) / (2f * largo);
            float h = Mathf.Sqrt(Mathf.Max(0f, muslo * muslo - a * a));
            Vector3 fuera = Vector3.ProjectOnPlane(frente, eje);
            if (fuera.sqrMagnitude < 0.0001f) fuera = Vector3.forward;
            fuera.Normalize();
            return cadera + eje * a + fuera * h;
        }

        void PasoDelManto(bool reducir)
        {
            float esc = Escala;
            Vector3 origen = transform.position;
            float piso = origen.y + 0.014f * esc;
            float viento = reducir ? 0f : 1f;
            float amortiguacion = reducir ? 0.80f : 0.960f;
            Vector3 lateral = transform.right;
            Vector3 frente = transform.forward;
            Vector3 pelvis = cuerpo.TransformPoint(new Vector3(0f, 0.95f, 0f));
            float radioMax = RadioMaximoDesdeOrigen * esc;
            float radioMax2 = radioMax * radioMax;
            float maxVel = 0.16f * esc;
            float maxVel2 = maxVel * maxVel;
            float paso2 = Paso * Paso;
            float grav = -5.2f * esc;
            float arrastreVertManto = 0f;
            float abanicoSalto = 0f;
            if (!reducir)
            {
                if (estadoSalto is EstadoSalto.Subiendo or EstadoSalto.Cayendo)
                    arrastreVertManto = Mathf.Clamp(-velocidadVerticalSalto * 2.6f, -12f, 16f) * esc;
                else if (estadoSalto == EstadoSalto.Preparacion)
                    abanicoSalto = 4.2f * Mathf.Sin(progresoFaseSalto * Mathf.PI * 0.5f) * esc;
                else if (estadoSalto == EstadoSalto.Aterrizando)
                    abanicoSalto = 5.6f * Mathf.Sin((1f - progresoFaseSalto) * Mathf.PI) * esc;

                if (asentamientoAterrizaje > 0.01f)
                {
                    abanicoSalto = Mathf.Max(abanicoSalto, 5.2f * asentamientoAterrizaje * esc);
                    arrastreVertManto += 3.2f * asentamientoAterrizaje * esc;
                }
            }

            Vector3 inerciaHoriz = reducir ? Vector3.zero : -aceleracionInercial * (0.42f * esc);
            float giroLag = reducir ? 0f : velocidadAngularRad;
            float giroCentrifugo = reducir ? 0f : Mathf.Min(Mathf.Abs(velocidadAngularRad) * 0.42f, 2.4f) * esc;

            float[] tablaTiro = reducir ? TiroReducidoFila : TiroNormalFila;
            bool tieneRadialOTang = !reducir && (abanicoSalto > 0.01f || Mathf.Abs(giroLag) > 0.15f);
            bool tieneColapso = colapsoMancha > 0.001f;

            for (int j = 0; j < FilasFijas; j++)
            {
                int filaBase = j * (Columnas + 1);
                for (int i = 0; i <= Columnas; i++)
                {
                    int k = filaBase + i;
                    previo[k] = pos[k] = objetivo[k];
                }
            }

            for (int j = FilasFijas; j < Filas; j++)
            {
                float s = Mathf.Clamp01((j - FilasFijas + 1) / (float)(Filas - FilasFijas));
                float tiro = tablaTiro[j];
                float ampViento = viento * s * esc;
                float factorInercia = s * (0.45f + 0.55f * s);
                float baseFx = inerciaHoriz.x * factorInercia;
                float baseFy = grav + arrastreVertManto * s;
                float baseFz = inerciaHoriz.z * factorInercia;
                float empujeRad = (abanicoSalto + giroCentrifugo) * s;

                float sA = 0f, cA = 0f, sB = 0f, cB = 0f, sC = 0f, cC = 0f, sD = 0f, cD = 0f;
                Vector3 latViento = Vector3.zero, freViento = Vector3.zero;
                if (ampViento > 0f)
                {
                    float a = reloj * 1.18f - j * 0.40f;
                    float b = reloj * 0.74f - j * 0.26f;
                    float c = reloj * 1.36f - j * 0.36f;
                    float d = reloj * 0.92f - j * 0.24f;
                    sA = Mathf.Sin(a); cA = Mathf.Cos(a);
                    sB = Mathf.Sin(b); cB = Mathf.Cos(b);
                    sC = Mathf.Sin(c); cC = Mathf.Cos(c);
                    sD = Mathf.Sin(d); cD = Mathf.Cos(d);
                    latViento = lateral * (4.0f * ampViento);
                    freViento = frente * (3.4f * ampViento);
                }

                int filaBase = j * (Columnas + 1);
                for (int i = 0; i <= Columnas; i++)
                {
                    int k = filaBase + i;
                    Vector3 p = pos[k];
                    Vector3 v = (p - previo[k]) * amortiguacion;
                    float vm2 = v.sqrMagnitude;
                    if (vm2 > maxVel2) v *= maxVel / Mathf.Sqrt(vm2);
                    float fx = baseFx, fy = baseFy, fz = baseFz;

                    if (tieneRadialOTang)
                    {
                        float rx = p.x - origen.x, rz = p.z - origen.z;
                        float r2 = rx * rx + rz * rz;
                        if (r2 > 0.0004f)
                        {
                            float r = Mathf.Sqrt(r2);
                            float invR = 1f / r;
                            float nx = rx * invR, nz = rz * invR;
                            // Inercia tangencial al girar: el faldón se queda rezagado dibujando una estela curva.
                            float tang = -giroLag * (r < 0.45f ? r : 0.45f) * 3.8f * factorInercia;
                            fx += nx * empujeRad + nz * tang;
                            fz += nz * empujeRad - nx * tang;
                        }
                    }
                    if (ampViento > 0f)
                    {
                        // Conserva 9f6896f: viento lento y continuo que baja por el manto sin temblor nervioso.
                        float n = (sA * CosCol25[i] + cA * SinCol25[i]) * 0.30f
                                + (cB * CosCol18[i] + sB * SinCol18[i]) * 0.18f;
                        float m = (cC * CosCol20[i] - sC * SinCol20[i]) * 0.26f
                                + (sD * CosCol28[i] + cD * SinCol28[i]) * 0.16f;
                        fx += latViento.x * n + freViento.x * m;
                        fy += latViento.y * n + freViento.y * m;
                        fz += latViento.z * n + freViento.z * m;
                    }
                    previo[k] = p;
                    p.x += v.x + fx * paso2;
                    p.y += v.y + fy * paso2;
                    p.z += v.z + fz * paso2;
                    Vector3 obj = objetivo[k];
                    pos[k] = new Vector3(
                        p.x + (obj.x - p.x) * tiro,
                        p.y + (obj.y - p.y) * tiro,
                        p.z + (obj.z - p.z) * tiro);
                    if (tieneColapso)
                    {
                        // El manto cae y se derrama hacia el contacto de la veta en la pared.
                        Vector3 plano = p - puntoColapsoMancha;
                        float sobreNormal = Vector3.Dot(plano, normalColapsoMancha);
                        Vector3 proyectado = p - normalColapsoMancha * (sobreNormal * colapsoMancha * 0.85f);
                        proyectado.y = Mathf.Lerp(proyectado.y, puntoColapsoMancha.y + 0.04f, colapsoMancha * (0.35f + 0.55f * s));
                        pos[k] = Vector3.Lerp(pos[k], proyectado, colapsoMancha * 0.72f);
                    }
                }
            }

            // Precalcula los ejes de las cuatro cápsulas de pierna una sola vez fuera del bucle de vértices.
            Vector3 m0 = rodillas[0] - caderas[0]; float im0 = InvSqr(m0);
            Vector3 c0 = tobillos[0] - rodillas[0]; float ic0 = InvSqr(c0);
            Vector3 m1 = rodillas[1] - caderas[1]; float im1 = InvSqr(m1);
            Vector3 c1 = tobillos[1] - rodillas[1]; float ic1 = InvSqr(c1);
            float rPelvis = 0.128f * esc; float rPelvis2 = rPelvis * rPelvis;
            float rCad = 0.090f * esc, rRod = 0.074f * esc, rTob = 0.058f * esc;

            for (int vuelta = 0; vuelta < 3; vuelta++)
            {
                for (int j = FilasFijas; j < Filas; j++)
                {
                    int filaBase = j * (Columnas + 1);
                    int filaArriba = filaBase - (Columnas + 1);
                    for (int i = 0; i <= Columnas; i++)
                    {
                        int k = filaBase + i;
                        int arriba = filaArriba + i;
                        Vector3 pk = pos[k];
                        Vector3 pa = pos[arriba];
                        float dx = pk.x - pa.x, dy = pk.y - pa.y, dz = pk.z - pa.z;
                        float l2 = dx * dx + dy * dy + dz * dz;
                        if (l2 > 0.00000001f)
                        {
                            float largo = Mathf.Sqrt(l2);
                            float f = (largo - largoVertical[k] * esc) / largo;
                            if (j == FilasFijas)
                            {
                                pk.x -= dx * f; pk.y -= dy * f; pk.z -= dz * f;
                            }
                            else
                            {
                                float f1 = f * 0.72f, f2 = f * 0.28f;
                                pk.x -= dx * f1; pk.y -= dy * f1; pk.z -= dz * f1;
                                pa.x += dx * f2; pa.y += dy * f2; pa.z += dz * f2;
                                pos[arriba] = pa;
                            }
                        }
                        if (i > 0)
                        {
                            Vector3 pi = pos[k - 1];
                            dx = pk.x - pi.x; dy = pk.y - pi.y; dz = pk.z - pi.z;
                            l2 = dx * dx + dy * dy + dz * dz;
                            float lh = largoHorizontal[k] * esc;
                            float minH = lh * 0.45f, maxH = lh * 1.12f;
                            if (l2 > 0.00000001f && (l2 < minH * minH || l2 > maxH * maxH))
                            {
                                float largo = Mathf.Sqrt(l2);
                                float tope = largo < minH ? minH : maxH;
                                float f = (largo - tope) / largo * 0.5f;
                                pk.x -= dx * f; pk.y -= dy * f; pk.z -= dz * f;
                                pi.x += dx * f; pi.y += dy * f; pi.z += dz * f;
                                pos[k - 1] = pi;
                            }
                        }
                        pos[k] = pk;
                    }
                    if (j < FilasUnidas)
                    {
                        int a = filaBase, b = filaBase + Columnas;
                        Vector3 prom = (pos[a] + pos[b]) * 0.5f;
                        pos[a] = pos[b] = prom;
                    }
                }

                if (vuelta == 2)
                {
                    for (int j = FilasFijas; j < Filas; j++)
                    {
                        int filaBase = j * (Columnas + 1);
                        for (int i = 0; i <= Columnas; i++)
                        {
                            int k = filaBase + i;
                            Vector3 p = pos[k];
                            float dpx = p.x - pelvis.x, dpy = p.y - pelvis.y, dpz = p.z - pelvis.z;
                            float dp2 = dpx * dpx + dpy * dpy + dpz * dpz;
                            if (dp2 < rPelvis2 && dp2 > 0.0000001f)
                            {
                                float s = rPelvis / Mathf.Sqrt(dp2);
                                p.x = pelvis.x + dpx * s; p.y = pelvis.y + dpy * s; p.z = pelvis.z + dpz * s;
                            }
                            p = FueraDeRapido(p, caderas[0], m0, im0, rCad, rRod);
                            p = FueraDeRapido(p, rodillas[0], c0, ic0, rRod, rTob);
                            p = FueraDeRapido(p, caderas[1], m1, im1, rCad, rRod);
                            p = FueraDeRapido(p, rodillas[1], c1, ic1, rRod, rTob);
                            if (p.y < piso) { p.y = piso; previo[k] = Vector3.LerpUnclamped(previo[k], p, 0.35f); }
                            float rx = p.x - origen.x, ry = p.y - origen.y, rz = p.z - origen.z;
                            float rel2 = rx * rx + ry * ry + rz * rz;
                            if (rel2 > radioMax2)
                            {
                                float s = radioMax / Mathf.Sqrt(rel2);
                                p.x = origen.x + rx * s; p.y = origen.y + ry * s; p.z = origen.z + rz * s;
                            }
                            pos[k] = p;
                        }
                    }
                }
            }
        }

        static float InvSqr(Vector3 v)
        {
            float m2 = v.sqrMagnitude;
            return m2 > 0.000001f ? 1f / m2 : 0f;
        }

        static Vector3 FueraDeRapido(Vector3 p, Vector3 a, Vector3 ab, float invLargo2, float radioA, float radioB)
        {
            float px = p.x - a.x, py = p.y - a.y, pz = p.z - a.z;
            float t = invLargo2 > 0f ? (px * ab.x + py * ab.y + pz * ab.z) * invLargo2 : 0f;
            if (t < 0f) t = 0f; else if (t > 1f) t = 1f;
            float dx = px - ab.x * t, dy = py - ab.y * t, dz = pz - ab.z * t;
            float r = radioA + (radioB - radioA) * t;
            float m2 = dx * dx + dy * dy + dz * dz;
            if (m2 >= r * r || m2 < 0.0000001f) return p;
            float k = r / Mathf.Sqrt(m2) - 1f;
            p.x += dx * k; p.y += dy * k; p.z += dz * k;
            return p;
        }

        Vector3 Ancla(int c) => c == 0 && anclaCabeza.HasValue ? anclaCabeza.Value : cuerpo.TransformPoint(AnclaCinta[c]);

        void PasoDeCintas(bool reducir)
        {
            float esc = Escala;
            float piso = transform.position.y + 0.04f * esc;
            float viento = reducir ? 0f : 1f;
            float amortiguacion = reducir ? 0.78f : 0.930f;
            Vector3 cabezaCentro = cuerpo.TransformPoint(new Vector3(0f, AlturaCabezaLocal, 0.01f));
            Matrix4x4 mInvCuerpo = cuerpo.worldToLocalMatrix;
            Matrix4x4 mCuerpoMundo = cuerpo.localToWorldMatrix;
            Vector3 planoEspalda = cuerpo.TransformPoint(new Vector3(0f, 1.40f, -0.042f));
            Vector3 frente = transform.forward;
            Vector3 atras = -frente;
            Vector3 lateral = transform.right;
            Vector3 origen = transform.position;
            float radioMax = RadioMaximoDesdeOrigen * esc;
            float radioMax2 = radioMax * radioMax;
            float maxVelPaso = 0.110f * esc;
            float maxVelPaso2 = maxVelPaso * maxVelPaso;
            float paso2 = Paso * Paso;
            // Ángulo máximo entre tramos sucesivos (~25°): curvas de tinta fluidas sin codos ni rigidez.
            const float cosMaxAngulo = 0.906f;
            const float sinMaxAngulo = 0.42327f;

            Vector3 inerciaCintas = reducir ? Vector3.zero : -aceleracionInercial * (0.44f * esc);
            float frenoAdelante = Vector3.Dot(inerciaCintas, frente);
            float factorTangenteMov = Mathf.Clamp01(velocidad.magnitude / 1.8f);
            float giroCinta = reducir ? 0f : velocidadAngularRad;

            for (int c = 0; c < CantidadCintas; c++)
            {
                Vector3[] p = cintaPos[c], a = cintaPrevio[c];
                float tramo = LargoCinta[c] * esc / (PuntosSimCinta - 1);
                p[0] = a[0] = Ancla(c);

                float abanico = c == 0 ? 0f : (c == 1 ? -0.24f : c == 2 ? 0.22f : (c == 3 ? -0.42f : -0.30f));
                Vector3 fueraCola = Vector3.zero;
                if (c == 0)
                {
                    fueraCola = p[0] - cabezaCentro;
                    fueraCola.y = 0f;
                    fueraCola = fueraCola.sqrMagnitude > 0.0001f ? fueraCola.normalized : -lateral;
                }
                float gravedadBase = c == 0 ? 6.6f : 5.6f;

                for (int i = 1; i < PuntosSimCinta; i++)
                {
                    float u = i / (float)(PuntosSimCinta - 1);
                    // Onda lenta y serena de agua-tinta (nunca temblor nervioso).
                    float onda = viento > 0f ? Mathf.Sin(reloj * 1.02f - u * 3.6f + c * 1.65f) : 0f;
                    float onda2 = viento > 0f ? Mathf.Sin(reloj * 0.65f - u * 2.2f + c * 2.75f) : 0f;

                    // Al frenar de golpe, la cinta 0 barre hacia un costado y abajo en vez de subir sobre la cabeza.
                    Vector3 inerciaEsta = inerciaCintas;
                    if (c == 0 && frenoAdelante > 0.25f)
                        inerciaEsta = inerciaCintas * 0.35f + (fueraCola * 0.55f + Vector3.down * 0.85f) * (frenoAdelante * 0.55f);

                    Vector3 fuerza = (Vector3.down * Mathf.Lerp(gravedadBase, gravedadBase * 0.82f, u)
                        + atras * Mathf.Lerp(c == 0 ? 0.28f : 0.30f, 0.24f, u)
                        + lateral * (abanico * 0.28f + onda * 0.68f * u * viento)
                        + fueraCola * Mathf.Lerp(0.82f, 0.12f, u)
                        + Vector3.up * (onda2 * 0.18f * u * viento)) * esc
                        - velocidad * (0.48f * u)
                        + inerciaEsta * (u * (0.35f + 0.65f * u));

                    if (!reducir && Mathf.Abs(giroCinta) > 0.15f)
                    {
                        float rx = p[i].x - origen.x, rz = p[i].z - origen.z;
                        float r2 = rx * rx + rz * rz;
                        if (r2 > 0.0004f)
                        {
                            float r = Mathf.Sqrt(r2);
                            float invR = 1f / r;
                            float tang = -giroCinta * Mathf.Clamp(r, 0.12f, 0.75f) * 3.4f * u * esc;
                            fuerza.x += (rz * invR) * tang;
                            fuerza.z -= (rx * invR) * tang;
                        }
                    }

                    if (!reducir && estadoSalto is EstadoSalto.Subiendo or EstadoSalto.Cayendo)
                        fuerza += Vector3.up * (Mathf.Clamp(-velocidadVerticalSalto * 2.4f, -11f, 15f) * u * esc);
                    else if (!reducir && (estadoSalto == EstadoSalto.Aterrizando || asentamientoAterrizaje > 0.01f))
                    {
                        float ampAt = estadoSalto == EstadoSalto.Aterrizando
                            ? Mathf.Max(Mathf.Sin((1f - progresoFaseSalto) * Mathf.PI), asentamientoAterrizaje)
                            : asentamientoAterrizaje;
                        fuerza += (atras * 2.2f + lateral * (abanico * 2.4f) + Vector3.up * 1.4f) * (ampAt * u * esc);
                    }

                    // En reposo o frenada la cinta 0 acompaña suavemente hacia abajo; al correr se alarga con el trazo.
                    if (c == 0 && i <= 2 && tangenteCabeza.HasValue)
                    {
                        Vector3 tangMod = tangenteCabeza.Value;
                        if (tangMod.y > 0f) tangMod.y *= 0.20f * factorTangenteMov;
                        fuerza += tangMod * (Mathf.Lerp(1.45f, 0.50f, i - 1) * Mathf.Lerp(0.32f, 0.95f, factorTangenteMov) * esc);
                    }

                    Vector3 velVerlet = (p[i] - a[i]) * amortiguacion;
                    float vv2 = velVerlet.sqrMagnitude;
                    if (vv2 > maxVelPaso2) velVerlet *= maxVelPaso / Mathf.Sqrt(vv2);
                    Vector3 n = p[i] + velVerlet + fuerza * paso2;
                    if (colapsoMancha > 0.001f)
                        n = Vector3.Lerp(n, puntoColapsoMancha + normalColapsoMancha * 0.04f, colapsoMancha * (0.25f + 0.55f * u));
                    a[i] = p[i];
                    p[i] = n;
                }

                for (int vuelta = 0; vuelta < 3; vuelta++)
                {
                    // 1. Distancia exacta por tramo.
                    for (int i = 1; i < PuntosSimCinta; i++)
                    {
                        Vector3 d = p[i] - p[i - 1];
                        float l2 = d.sqrMagnitude;
                        if (l2 > 0.00000001f)
                        {
                            float largo = Mathf.Sqrt(l2);
                            Vector3 ajuste = d * ((largo - tramo) / largo);
                            if (i == 1) p[i] -= ajuste;
                            else { p[i] -= ajuste * 0.65f; p[i - 1] += ajuste * 0.35f; }
                        }
                    }

                    // 2. Límite de ángulo entre tramos sucesivos en la última vuelta (sin quiebres en codo recto).
                    if (vuelta == 2)
                    {
                        for (int i = 1; i < PuntosSimCinta - 1; i++)
                        {
                            Vector3 d1 = p[i] - p[i - 1];
                            Vector3 d2 = p[i + 1] - p[i];
                            float l1sq = d1.sqrMagnitude, l2sq = d2.sqrMagnitude;
                            if (l1sq > 0.00000001f && l2sq > 0.00000001f)
                            {
                                Vector3 u1 = d1 / Mathf.Sqrt(l1sq);
                                Vector3 u2 = d2 / Mathf.Sqrt(l2sq);
                                float cosA = Vector3.Dot(u1, u2);
                                if (cosA < cosMaxAngulo)
                                {
                                    Vector3 perp = u2 - u1 * cosA;
                                    float pm2 = perp.sqrMagnitude;
                                    Vector3 uPerp = pm2 > 0.00000001f ? perp / Mathf.Sqrt(pm2) : Vector3.down;
                                    Vector3 acotada = (u1 * cosMaxAngulo + uPerp * sinMaxAngulo).normalized;
                                    p[i + 1] = p[i] + acotada * tramo;
                                }
                            }
                        }
                    }

                    // 3. Colisión con esfera de cabeza y torso elíptico real (sin arco flotante detrás de la espalda).
                    for (int i = 1; i < PuntosSimCinta; i++)
                    {
                        Vector3 q = p[i];
                        float radioCabeza = (c == 0 && i == 1) ? 0.185f * esc : 0.212f * esc;
                        Vector3 dc = q - cabezaCentro;
                        float m2 = dc.sqrMagnitude;
                        if (m2 < radioCabeza * radioCabeza && m2 > 0.0000001f)
                        {
                            // Desvía radialmente hacia fuera y suavemente abajo (nunca dispara la cinta hacia arriba).
                            Vector3 radial = dc / Mathf.Sqrt(m2);
                            Vector3 dirEmpuje = c == 0
                                ? (radial * 0.88f + fueraCola * 0.34f + atras * 0.16f + Vector3.down * 0.38f).normalized
                                : (radial * 0.90f + atras * 0.42f + Vector3.down * 0.36f).normalized;
                            q = cabezaCentro + dirEmpuje * radioCabeza;
                        }

                        // Colisión elíptica fiel al grosor real del abrigo (rx=0,164, rz=0,104 en espalda):
                        // elimina el espacio hueco invisible que empujaba las cintas lejos de la espalda de perfil.
                        Vector3 loc = mInvCuerpo.MultiplyPoint3x4(q);
                        if (loc.y > 0.78f && loc.y < 1.56f)
                        {
                            float hNorm = Mathf.Clamp01((loc.y - 0.78f) / 0.78f);
                            float rxE = Mathf.Lerp(0.155f, 0.164f, hNorm);
                            float rzE = Mathf.Lerp(0.112f, 0.104f, hNorm);
                            float ex = loc.x / rxE;
                            float ez = (loc.z + 0.008f) / rzE;
                            float e2 = ex * ex + ez * ez;
                            if (e2 < 1f && e2 > 0.000001f)
                            {
                                float invE = 1f / Mathf.Sqrt(e2);
                                loc.x = ex * invE * rxE;
                                loc.z = ez * invE * rzE - 0.008f;
                                q = mCuerpoMundo.MultiplyPoint3x4(loc);
                            }
                        }

                        float delante = Vector3.Dot(q - planoEspalda, frente);
                        if (delante > 0f)
                        {
                            float factorPlano = (c == 0 && i == 1) ? 0.28f : (i == 1 ? 0.52f : 0.92f);
                            q -= frente * (delante * factorPlano);
                        }

                        if (q.y < piso) q.y = piso;

                        // Límite duro de estiramiento desde el ancla y desde el origen de la figura (< 2,2 m garantizado).
                        Vector3 desdeAncla = q - p[0];
                        float maxAncla = tramo * i * 1.01f;
                        float da2 = desdeAncla.sqrMagnitude;
                        if (da2 > maxAncla * maxAncla)
                            q = p[0] + desdeAncla * (maxAncla / Mathf.Sqrt(da2));

                        Vector3 desdeOrigen = q - origen;
                        float do2 = desdeOrigen.sqrMagnitude;
                        if (do2 > radioMax2)
                            q = origen + desdeOrigen * (radioMax / Mathf.Sqrt(do2));

                        p[i] = q;
                    }
                }
            }
        }

        // ---------------------------------------------------------------- dibujo

        void Dibujar()
        {
            float esc = Escala;
            Matrix4x4 mInvManto = manto.transform.worldToLocalMatrix;
            for (int k = 0; k < pos.Length; k++) vertManto[k] = mInvManto.MultiplyPoint3x4(pos[k]);
            NormalesDelManto();
            mallaManto.SetVertices(vertManto);
            mallaManto.SetNormals(normManto);

            Matrix4x4 mInvPiernas = piernas.transform.worldToLocalMatrix;
            Vector3 origen = transform.position;
            Vector3 frentePie = transform.forward;
            Vector3 derPie = transform.right;
            int porPierna = (LadosPierna + 1) * AnillosPierna;
            for (int p = 0; p < 2; p++)
            {
                float alzado = piePlantado[p] ? 0f : Mathf.Clamp01((tobillos[p].y - origen.y - AlturaTobillo * esc) / (0.20f * esc));
                Vector3 punta = tobillos[p]
                    + frentePie * (Mathf.Lerp(0.165f, 0.105f, alzado) * esc)
                    + Vector3.down * (Mathf.Lerp(0.042f, 0.125f, alzado) * esc);
                for (int j = 0; j < AnillosPierna; j++)
                    centrosPierna[j] = PuntoDePiernaTabla(p, punta, j, esc, frentePie);

                for (int j = 0; j < AnillosPierna; j++)
                {
                    Vector3 centro = centrosPierna[j];
                    Vector3 eje = (centrosPierna[j < AnillosPierna - 1 ? j + 1 : j] - centrosPierna[j > 0 ? j - 1 : 0]).normalized;
                    Vector3 x = Vector3.Cross(eje, frentePie);
                    float x2 = x.sqrMagnitude;
                    x = x2 < 0.01f ? derPie : x / Mathf.Sqrt(x2);
                    Vector3 z = Vector3.Cross(x, eje);
                    float r = GrosorPiernaTabla[j] * esc;
                    Vector3 centroLoc = mInvPiernas.MultiplyPoint3x4(centro);
                    Vector3 xNormLoc = mInvPiernas.MultiplyVector(x);
                    Vector3 zNormLoc = mInvPiernas.MultiplyVector(z);
                    Vector3 xRadLoc = xNormLoc * r;
                    Vector3 zRadLoc = zNormLoc * r;
                    int filaBase = p * porPierna + j * (LadosPierna + 1);
                    for (int i = 0; i <= LadosPierna; i++)
                    {
                        float cs = CosPierna[i];
                        float sn = SinPierna[i];
                        int k = filaBase + i;
                        vertPiernas[k] = new Vector3(
                            centroLoc.x + xRadLoc.x * cs + zRadLoc.x * sn,
                            centroLoc.y + xRadLoc.y * cs + zRadLoc.y * sn,
                            centroLoc.z + xRadLoc.z * cs + zRadLoc.z * sn);
                        normPiernas[k] = new Vector3(
                            xNormLoc.x * cs + zNormLoc.x * sn,
                            xNormLoc.y * cs + zNormLoc.y * sn,
                            xNormLoc.z * cs + zNormLoc.z * sn);
                    }
                }
            }
            mallaPiernas.SetVertices(vertPiernas);
            mallaPiernas.SetNormals(normPiernas);

            bloque ??= new MaterialPropertyBlock();
            float radioMaxCurva = (RadioMaximoDesdeOrigen + 0.04f) * esc;
            Vector3 cabezaMundo = cuerpo.TransformPoint(new Vector3(0f, AlturaCabezaLocal, 0.008f));
            Vector4 discoCabeza = new(cabezaMundo.x, cabezaMundo.y, cabezaMundo.z, 0.144f * esc);
            bool cambioGlobalCinta = Mathf.Abs(cargaDeTinta - ultCargaTintaCinta) > 1e-5f
                || Mathf.Abs(progresoDibujo - ultDibujoCinta) > 1e-5f
                || (discoCabeza - ultDiscoCabezaCinta).sqrMagnitude > 1e-10f;
            bool cambioAnchoCinta = Mathf.Abs(esc - ultAnchoEscalaCinta) > 1e-5f;

            for (int c = 0; c < CantidadCintas && cintas != null && c < cintas.Length; c++)
            {
                cintaPos[c][0] = Ancla(c);
                EvaluarCatmullRom(cintaPos[c], cintaCurva[c], origen, radioMaxCurva);

                LineRenderer l = cintas[c];
                if (!l) continue;
                if (l.positionCount != PuntosCurvaCinta) l.positionCount = PuntosCurvaCinta;
                if (cambioAnchoCinta) l.widthMultiplier = esc;
                l.SetPositions(cintaCurva[c]);

                Color pig = pigmentos[c];
                float crg = carga[c];
                if (cambioGlobalCinta || !bloqueCintaAplicado[c]
                    || Mathf.Abs(crg - ultCargaCinta[c]) > 1e-5f
                    || Mathf.Abs(pig.r - ultPigmentoCinta[c].r) > 1e-4f
                    || Mathf.Abs(pig.g - ultPigmentoCinta[c].g) > 1e-4f
                    || Mathf.Abs(pig.b - ultPigmentoCinta[c].b) > 1e-4f)
                {
                    ultPigmentoCinta[c] = pig;
                    ultCargaCinta[c] = crg;
                    bloqueCintaAplicado[c] = true;
                    bloque.Clear();
                    bloque.SetColor(IdPigmento, pig.linear);
                    bloque.SetFloat(IdCarga, crg);
                    bloque.SetFloat(IdCargaTinta, cargaDeTinta);
                    bloque.SetFloat(IdDibujo, progresoDibujo);
                    bloque.SetVector(IdCabezaDisco, discoCabeza);
                    l.SetPropertyBlock(bloque);
                }
            }
            ultCargaTintaCinta = cargaDeTinta;
            ultDibujoCinta = progresoDibujo;
            ultDiscoCabezaCinta = discoCabeza;
            ultAnchoEscalaCinta = esc;
        }

        static void EvaluarCatmullRom(Vector3[] ctrl, Vector3[] destino, Vector3 origen, float radioMax)
        {
            int n = ctrl.Length;
            int outIdx = 0;
            float r2 = radioMax * radioMax;
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 p0 = ctrl[i > 0 ? i - 1 : 0];
                Vector3 p1 = ctrl[i];
                Vector3 p2 = ctrl[i + 1];
                Vector3 p3 = ctrl[i + 2 < n ? i + 2 : n - 1];

                // s = 0 (t = 0): punto exacto p1.
                Vector3 d0 = p1 - origen;
                float d0Sq = d0.sqrMagnitude;
                destino[outIdx++] = d0Sq > r2 ? origen + d0 * (radioMax / Mathf.Sqrt(d0Sq)) : p1;

                // s = 1 (t = 0,5): 0,5 * (2*p1 + (-p0+p2)*0,5 + (2*p0-5*p1+4*p2-p3)*0,25 + (-p0+3*p1-3*p2+p3)*0,125)
                //                = 0,0625 * (9*(p1 + p2) - (p0 + p3)).
                Vector3 pt = new(
                    (9f * (p1.x + p2.x) - (p0.x + p3.x)) * 0.0625f,
                    (9f * (p1.y + p2.y) - (p0.y + p3.y)) * 0.0625f,
                    (9f * (p1.z + p2.z) - (p0.z + p3.z)) * 0.0625f);
                Vector3 d1 = pt - origen;
                float d1Sq = d1.sqrMagnitude;
                destino[outIdx++] = d1Sq > r2 ? origen + d1 * (radioMax / Mathf.Sqrt(d1Sq)) : pt;
            }
            destino[outIdx] = ctrl[n - 1];
        }

        // Muslo, caña y pie en un solo trazo caligráfico continuo sin quiebre rígido en rodilla ni tobillo.
        Vector3 PuntoDePiernaTabla(int p, Vector3 punta, int j, float esc, Vector3 frente)
        {
            float u = PesoSegmentoPierna[j];
            int tramo = TramoPiernaTabla[j];
            if (tramo == 0)
                return Vector3.LerpUnclamped(caderas[p], rodillas[p], u) + frente * (CombaPiernaTabla[j] * esc);
            if (tramo == 1)
                return Vector3.LerpUnclamped(rodillas[p], tobillos[p], u) + frente * (CombaPiernaTabla[j] * esc);
            return Vector3.LerpUnclamped(tobillos[p], punta, u);
        }

        static float GrosorDePierna(float t)
        {
            if (t < 0.44f) return Mathf.Lerp(0.052f, 0.033f, Mathf.SmoothStep(0f, 1f, t / 0.44f));
            if (t < 0.86f)
            {
                float u = (t - 0.44f) / 0.42f;
                return Mathf.Lerp(0.033f, 0.0165f, u) + Mathf.Sin(Mathf.Min(u * 1.55f, 1f) * Mathf.PI) * 0.0085f;
            }
            float uP = (t - 0.86f) / 0.14f;
            return Mathf.Lerp(0.0195f, 0.0065f, Mathf.Pow(uP, 0.85f));
        }

        void NormalesDelManto()
        {
            const int stride = Columnas + 1;
            for (int j = 0; j < Filas; j++)
            {
                bool cerrada = j < FilasUnidas;
                int fila = j * stride;
                int filaArr = (j > 0 ? j - 1 : 0) * stride;
                int filaAba = (j < Filas - 1 ? j + 1 : Filas - 1) * stride;
                for (int i = 0; i <= Columnas; i++)
                {
                    int izq = i > 0 ? i - 1 : cerrada ? Columnas - 1 : 0;
                    int der = i < Columnas ? i + 1 : cerrada ? 1 : Columnas;
                    Vector3 vDer = vertManto[fila + der], vIzq = vertManto[fila + izq];
                    Vector3 vAba = vertManto[filaAba + i], vArr = vertManto[filaArr + i];
                    float hx = vDer.x - vIzq.x, hy = vDer.y - vIzq.y, hz = vDer.z - vIzq.z;
                    float vx = vAba.x - vArr.x, vy = vAba.y - vArr.y, vz = vAba.z - vArr.z;
                    float nx = vy * hz - vz * hy;
                    float ny = vz * hx - vx * hz;
                    float nz = vx * hy - vy * hx;
                    float m2 = nx * nx + ny * ny + nz * nz;
                    if (m2 > 1e-12f)
                    {
                        float inv = 1f / Mathf.Sqrt(m2);
                        normManto[fila + i] = new Vector3(nx * inv, ny * inv, nz * inv);
                    }
                    else
                    {
                        normManto[fila + i] = Vector3.up;
                    }
                }
            }
        }
    }
}
