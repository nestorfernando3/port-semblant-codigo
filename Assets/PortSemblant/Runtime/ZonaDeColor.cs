using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant
{
    /// <summary>
    /// Lugar donde un signo rehecho devuelve el color con la técnica de su mundo.
    /// Mientras avanza o seca ocupa una de las ocho plazas activas; al secar se funde en el banco de pintura seca
    /// para no limitar cuántos signos pueden convivir rehechos en una escena.
    /// </summary>
    public sealed class ZonaDeColor : MonoBehaviour
    {
        public const int Maximo = 8;
        public const int MaximoFundidas = 255;

        const int LadoMapa = 64;
        const float MargenMapa = 3.8f;

        [SerializeField] GameObject signoRehecho;
        [SerializeField] Renderer[] impresos;
        [SerializeField] Color[] paleta = new Color[4];
        [SerializeField] float alcance = 6f;
        [SerializeField] float duracion = 9f;
        [SerializeField] float secado = 5f;
        [SerializeField] TecnicaDeColor tecnica = TecnicaDeColor.Acuarela;

        static readonly List<ZonaDeColor> activas = new();
        static readonly List<ZonaDeColor> fundidas = new();
        static readonly List<ZonaDeColor> visiblesSecas = new();
        static readonly Vector4[] zona = new Vector4[Maximo], estado = new Vector4[Maximo], colores = new Vector4[Maximo * 4];

        static readonly int IdCede = Shader.PropertyToID("_Cede");
        static readonly int IdZona = Shader.PropertyToID("_PSZona");
        static readonly int IdZonaEstado = Shader.PropertyToID("_PSZonaEstado");
        static readonly int IdPaleta = Shader.PropertyToID("_PSPaleta");
        static readonly int IdZonas = Shader.PropertyToID("_PSZonas");
        static readonly int IdZonasSecas = Shader.PropertyToID("_PSZonasSecas");
        static readonly int IdTieneTintaCorrida = Shader.PropertyToID("_PSTieneTintaCorrida");
        static readonly int IdTintaCorridaRect = Shader.PropertyToID("_PSTintaCorridaRect");
        static readonly int IdTieneOtrasTecnicas = Shader.PropertyToID("_PSTieneOtrasTecnicas");
        static readonly int IdMapaRect = Shader.PropertyToID("_PSMapaRect");
        static readonly int IdMapaTam = Shader.PropertyToID("_PSMapaTam");
        static readonly int IdDatosTam = Shader.PropertyToID("_PSDatosTam");
        static readonly int IdMapaSeco = Shader.PropertyToID("_PSMapaSeco");
        static readonly int IdDatosSecos = Shader.PropertyToID("_PSDatosSecos");

        static MaterialPropertyBlock bloqueMostrar;
        static Texture2D mapaSeco;
        static Texture2D datosSecos;
        static Color32[] celdasMapa;
        static Color[] pixelesDatos;
        static int capacidadDatos;
        static bool secasSucias = true;
        static bool cierreSuscrito;
        static int versionSecas;
        static ZonaDeColorReloj relojActivas;

        float tiempo;
        float radioActual;
        bool soloPanorama;
        bool enActivas;
        bool enFundidas;
        bool impresosRetirados;

        sealed class ZonaDeColorReloj : MonoBehaviour
        {
            void Update() => AvanzarActivas(Time.deltaTime);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstaticos()
        {
            activas.Clear();
            fundidas.Clear();
            visiblesSecas.Clear();
            secasSucias = true;
            versionSecas = 0;
            relojActivas = null;
        }

        /// <summary>Marca manchas puramente panorámicas (p. ej. VistaCiudadTendida) para que SensorDeColor las ignore.</summary>
        public bool SoloPanorama { get => soloPanorama; set => soloPanorama = value; }

        public Renderer[] Impresos => impresos;
        public static int Activas => activas.Count;
        public static int Fundidas => fundidas.Count;
        public static int FundidasEnGpu => visiblesSecas.Count;
        public static int VersionSecas => versionSecas;
        public float Total => duracion + secado;
        /// <summary>El signo tiene color, tanto si aún avanza como si ya secó y se fundió.</summary>
        public bool Activa => enActivas || enFundidas;
        public float Tiempo => tiempo;
        public float Duracion => duracion;
        public float Secado => secado;
        public bool Completada => Activa && Seca;
        public bool Seca => tiempo >= Total;
        public Color[] Paleta => paleta;
        public float Alcance => alcance;

        /// <summary>Comprueba si alguna zona activa o ya fundida (seca) alcanza una posición del mundo.</summary>
        public static bool Alcanza(Vector3 posicionMundo, out float margenDentro, float holgura = 0.25f)
        {
            margenDentro = -100f;
            for (int i = 0; i < activas.Count; i++)
            {
                ZonaDeColor z = activas[i];
                if (!z || z.soloPanorama) continue;
                float rActual = z.radioActual;
                if (rActual <= 0.001f) continue;
                Vector3 d = posicionMundo - z.transform.position;
                float d2 = d.sqrMagnitude;
                float limite = rActual + holgura - margenDentro;
                if (limite <= 0f || d2 >= limite * limite) continue;
                float dentro = rActual - Mathf.Sqrt(d2) + holgura;
                if (dentro > margenDentro) margenDentro = dentro;
            }
            for (int i = 0; i < fundidas.Count; i++)
            {
                ZonaDeColor z = fundidas[i];
                if (!z || z.soloPanorama || z.alcance <= 0.001f) continue;
                Vector3 d = posicionMundo - z.transform.position;
                float d2 = d.sqrMagnitude;
                float limite = z.alcance + holgura - margenDentro;
                if (limite <= 0f || d2 >= limite * limite) continue;
                float dentro = z.alcance - Mathf.Sqrt(d2) + holgura;
                if (dentro > margenDentro) margenDentro = dentro;
            }
            return margenDentro >= 0f;
        }

        /// <summary>Comprobación booleana rápida con salida temprana y sin raíces cuadradas.</summary>
        public static bool AlcanzaRapido(Vector3 posicionMundo, float holgura = 0.25f)
        {
            for (int i = 0; i < activas.Count; i++)
            {
                ZonaDeColor z = activas[i];
                if (!z || z.soloPanorama) continue;
                float rActual = z.radioActual;
                if (rActual <= 0.001f) continue;
                float limite = rActual + holgura;
                if (limite < 0f) continue;
                Vector3 d = posicionMundo - z.transform.position;
                if (d.sqrMagnitude <= limite * limite) return true;
            }
            for (int i = 0; i < fundidas.Count; i++)
            {
                ZonaDeColor z = fundidas[i];
                if (!z || z.soloPanorama || z.alcance <= 0.001f) continue;
                float limite = z.alcance + holgura;
                if (limite < 0f) continue;
                Vector3 d = posicionMundo - z.transform.position;
                if (d.sqrMagnitude <= limite * limite) return true;
            }
            return false;
        }

        public event Action<ZonaDeColor> AlComenzar;
        public event Action<ZonaDeColor> AlRetirar;

        public TecnicaDeColor Tecnica
        {
            get => tecnica;
            set
            {
                if (tecnica == value) return;
                tecnica = value;
                if (enFundidas) MarcarSecasSucias();
                if (enActivas || enFundidas) Subir();
            }
        }

        public void Preparar(GameObject signo, Renderer[] letrero, Color[] p, float a) =>
            Preparar(signo, letrero, p, a, TecnicaDeColor.Acuarela);

        public void Preparar(GameObject signo, Renderer[] letrero, Color[] p, float a, TecnicaDeColor t)
        {
            signoRehecho = signo; impresos = letrero; paleta = p; alcance = a; tecnica = t;
            ActualizarRadioActual();
            if (enFundidas) MarcarSecasSucias();
            if (enActivas || enFundidas) Subir();
        }

        public void ConfigurarTiempos(float nuevaDuracion, float nuevoSecado)
        {
            duracion = Mathf.Max(0.01f, nuevaDuracion);
            secado = Mathf.Max(0f, nuevoSecado);
            ActualizarRadioActual();
        }

        /// <summary>La ciudad usa el signo: empieza a volver el color.</summary>
        public void Comenzar() => Fijar(0f);

        /// <summary>Coloca la zona en un momento del avance, en segundos. Al completar el secado se funde automáticamente.</summary>
        public void Fijar(float segundos)
        {
            bool eraActiva = Activa;
            float durSegura = Mathf.Max(0.01f, duracion);
            float totalSeguro = durSegura + Mathf.Max(0f, secado);

            if (segundos >= totalSeguro)
            {
                if (!enFundidas && fundidas.Count >= MaximoFundidas)
                {
                    Debug.LogWarning("Demasiadas zonas secas fundidas.", this);
                    return;
                }
                tiempo = segundos;
                radioActual = alcance;
                Mostrar(true);
                RetirarImpresos();
                QuitarActiva(this);
                AgregarFundida(this);
                SincronizarReloj();
                Subir();
                if (!eraActiva) AlComenzar?.Invoke(this);
                return;
            }

            if (!enActivas)
            {
                FundirSecasEnActivas();
                if (activas.Count >= Maximo)
                {
                    Debug.LogWarning("Demasiadas zonas de color a la vez.", this);
                    return;
                }
            }

            tiempo = segundos;
            ActualizarRadioActual();
            Mostrar(true);
            if (tiempo >= durSegura) RetirarImpresos();
            QuitarFundida(this);
            AgregarActiva(this);
            SincronizarReloj();
            Subir();
            if (!eraActiva) AlComenzar?.Invoke(this);
        }

        public void Retirar()
        {
            Mostrar(false);
            bool cambio = QuitarActiva(this);
            if (QuitarFundida(this)) cambio = true;
            if (cambio)
            {
                SincronizarReloj();
                Subir();
                AlRetirar?.Invoke(this);
            }
        }

        /// <summary>Solo cede el letrero de este signo; los demás simulacros resisten el color.</summary>
        void Mostrar(bool rehecho)
        {
            impresosRetirados = false;
            if (signoRehecho && signoRehecho.activeSelf != rehecho) signoRehecho.SetActive(rehecho);
            if (impresos == null || impresos.Length == 0) return;
            bloqueMostrar ??= new MaterialPropertyBlock();
            float valorCede = rehecho ? 1f : 0f;
            for (int i = 0; i < impresos.Length; i++)
            {
                Renderer r = impresos[i];
                if (!r) continue;
                if (!r.enabled) r.enabled = true;
                r.GetPropertyBlock(bloqueMostrar);
                bloqueMostrar.SetFloat(IdCede, valorCede);
                r.SetPropertyBlock(bloqueMostrar);
            }
        }

        void OnDisable()
        {
            bool cambio = QuitarActiva(this);
            if (QuitarFundida(this)) cambio = true;
            if (cambio)
            {
                SincronizarReloj();
                Subir();
                AlRetirar?.Invoke(this);
            }
        }

        void ActualizarRadioActual()
        {
            float t = Mathf.Clamp01(tiempo / Mathf.Max(duracion, 0.01f));
            float avance = 1f - Mathf.Pow(1f - t, 2.2f) + Mathf.Sin(t * Mathf.PI * 4f) * 0.018f * (1f - t);
            radioActual = alcance * avance;
        }

        static void MarcarSecasSucias()
        {
            secasSucias = true;
            versionSecas++;
        }

        static bool AgregarActiva(ZonaDeColor z)
        {
            if (z.enActivas) return false;
            z.enActivas = true;
            activas.Add(z);
            return true;
        }

        static bool QuitarActiva(ZonaDeColor z)
        {
            if (!z.enActivas) return false;
            z.enActivas = false;
            activas.Remove(z);
            return true;
        }

        static bool AgregarFundida(ZonaDeColor z)
        {
            if (z.enFundidas || fundidas.Count >= MaximoFundidas) return false;
            z.enFundidas = true;
            fundidas.Add(z);
            MarcarSecasSucias();
            return true;
        }

        static bool QuitarFundida(ZonaDeColor z)
        {
            if (!z.enFundidas) return false;
            z.enFundidas = false;
            fundidas.Remove(z);
            MarcarSecasSucias();
            return true;
        }

        static void SincronizarReloj()
        {
            if (!Application.isPlaying) return;
            if (activas.Count > 0)
            {
                if (!relojActivas)
                {
                    var go = new GameObject("RelojZonasDeColor") { hideFlags = HideFlags.HideAndDontSave };
                    DontDestroyOnLoad(go);
                    relojActivas = go.AddComponent<ZonaDeColorReloj>();
                }
                if (!relojActivas.enabled) relojActivas.enabled = true;
            }
            else if (relojActivas && relojActivas.enabled)
            {
                relojActivas.enabled = false;
            }
        }

        static void AvanzarActivas(float dt)
        {
            if (activas.Count == 0)
            {
                SincronizarReloj();
                return;
            }

            for (int i = activas.Count - 1; i >= 0; i--)
            {
                ZonaDeColor z = activas[i];
                if (!z)
                {
                    activas.RemoveAt(i);
                    continue;
                }
                z.tiempo += dt;
                if (z.tiempo >= z.duracion && !z.impresosRetirados) z.RetirarImpresos();
                if (z.tiempo >= z.Total)
                {
                    z.radioActual = z.alcance;
                    z.enActivas = false;
                    activas.RemoveAt(i);
                    AgregarFundida(z);
                }
                else
                {
                    z.ActualizarRadioActual();
                }
            }

            SincronizarReloj();
            Subir();
        }

        // Al terminar no puede quedar ningún resto del simulacro.
        void RetirarImpresos()
        {
            if (impresosRetirados) return;
            impresosRetirados = true;
            if (impresos == null) return;
            for (int i = 0; i < impresos.Length; i++)
                if (impresos[i] && impresos[i].enabled) impresos[i].enabled = false;
        }

        static void FundirSecasEnActivas()
        {
            for (int i = activas.Count - 1; i >= 0; i--)
            {
                ZonaDeColor z = activas[i];
                if (!z)
                {
                    activas.RemoveAt(i);
                    continue;
                }
                if (!z.Seca) continue;
                z.radioActual = z.alcance;
                z.enActivas = false;
                activas.RemoveAt(i);
                AgregarFundida(z);
            }
        }

        static void Subir()
        {
            bool tieneTintaCorrida = false;
            bool tieneOtrasTecnicas = false;
            float tcMinX = float.PositiveInfinity, tcMaxX = float.NegativeInfinity;
            float tcMinZ = float.PositiveInfinity, tcMaxZ = float.NegativeInfinity;

            for (int i = 0; i < activas.Count; i++)
            {
                ZonaDeColor z = activas[i];
                Vector3 o = z.transform.position;
                float dur = Mathf.Max(0.001f, z.duracion);
                float t = Mathf.Clamp01(z.tiempo / dur);
                // Capilaridad: sale rápido y se frena. Dos pulsos, como una mano que vuelve a cargar agua.
                float avance = 1f - Mathf.Pow(1f - t, 2.2f) + Mathf.Sin(t * Mathf.PI * 4f) * 0.018f * (1f - t);
                float rActual = z.alcance * avance;
                z.radioActual = rActual;
                zona[i] = new Vector4(o.x, o.y, o.z, rActual);
                float denomHum = Mathf.Max(0.001f, dur * 0.4f + Mathf.Max(0f, z.secado));
                float humedad = 1f - Mathf.SmoothStep(0f, 1f, (z.tiempo - dur * 0.6f) / denomHum);
                estado[i] = new Vector4(humedad, (float)z.tecnica, t, 0f);
                for (int c = 0; c < 4; c++)
                    colores[i * 4 + c] = z.paleta != null && c < z.paleta.Length ? z.paleta[c].linear : Color.white;

                if (z.tecnica == TecnicaDeColor.AcuarelaConTintaCorrida)
                {
                    tieneTintaCorrida = true;
                    float r = rActual + MargenMapa;
                    if (o.x - r < tcMinX) tcMinX = o.x - r;
                    if (o.x + r > tcMaxX) tcMaxX = o.x + r;
                    if (o.z - r < tcMinZ) tcMinZ = o.z - r;
                    if (o.z + r > tcMaxZ) tcMaxZ = o.z + r;
                }
                if (z.tecnica != TecnicaDeColor.Acuarela) tieneOtrasTecnicas = true;
            }

            if (secasSucias)
            {
                SubirSecas();
                secasSucias = false;
            }

            for (int i = 0; i < visiblesSecas.Count; i++)
            {
                ZonaDeColor z = visiblesSecas[i];
                if (z.tecnica == TecnicaDeColor.AcuarelaConTintaCorrida)
                {
                    tieneTintaCorrida = true;
                    Vector3 o = z.transform.position;
                    float r = z.alcance + MargenMapa;
                    if (o.x - r < tcMinX) tcMinX = o.x - r;
                    if (o.x + r > tcMaxX) tcMaxX = o.x + r;
                    if (o.z - r < tcMinZ) tcMinZ = o.z - r;
                    if (o.z + r > tcMaxZ) tcMaxZ = o.z + r;
                }
                if (z.tecnica != TecnicaDeColor.Acuarela) tieneOtrasTecnicas = true;
            }

            Shader.SetGlobalVectorArray(IdZona, zona);
            Shader.SetGlobalVectorArray(IdZonaEstado, estado);
            Shader.SetGlobalVectorArray(IdPaleta, colores);
            Shader.SetGlobalFloat(IdZonas, activas.Count);
            Shader.SetGlobalFloat(IdZonasSecas, visiblesSecas.Count);
            Shader.SetGlobalFloat(IdTieneTintaCorrida, tieneTintaCorrida ? 1f : 0f);
            Shader.SetGlobalVector(IdTintaCorridaRect, tieneTintaCorrida ? new Vector4(tcMinX, tcMinZ, tcMaxX, tcMaxZ) : Vector4.zero);
            Shader.SetGlobalFloat(IdTieneOtrasTecnicas, tieneOtrasTecnicas ? 1f : 0f);
        }

        /// <summary>
        /// Compacta las zonas ya secas en dos texturas globales: una rejilla espacial XZ (O(1) en GPU)
        /// y un banco RGBAFloat sin pérdida de precisión. Las zonas envueltas por otra idéntica se omiten.
        /// </summary>
        static void SubirSecas()
        {
            visiblesSecas.Clear();
            for (int i = 0; i < fundidas.Count; i++)
            {
                ZonaDeColor a = fundidas[i];
                if (!a || a.alcance <= 0f) continue;
                bool eclipsada = false;
                for (int j = i + 1; j < fundidas.Count; j++)
                {
                    ZonaDeColor b = fundidas[j];
                    if (!b || !Eclipsa(b, a)) continue;
                    eclipsada = true;
                    break;
                }
                if (!eclipsada) visiblesSecas.Add(a);
            }

            int total = visiblesSecas.Count;
            if (total == 0)
            {
                AsegurarTexturas(1);
                Shader.SetGlobalVector(IdMapaRect, Vector4.zero);
                Shader.SetGlobalVector(IdMapaTam, new Vector4(LadoMapa, LadoMapa, 0f, 1f / LadoMapa));
                Shader.SetGlobalVector(IdDatosTam, new Vector4(5f, 1f / capacidadDatos, capacidadDatos, 0f));
                Shader.SetGlobalTexture(IdMapaSeco, mapaSeco);
                Shader.SetGlobalTexture(IdDatosSecos, datosSecos);
                return;
            }

            AsegurarTexturas(total);

            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minZ = float.PositiveInfinity, maxZ = float.NegativeInfinity;

            for (int i = 0; i < total; i++)
            {
                ZonaDeColor z = visiblesSecas[i];
                Vector3 o = z.transform.position;
                float r = z.alcance + MargenMapa;
                if (o.x - r < minX) minX = o.x - r;
                if (o.x + r > maxX) maxX = o.x + r;
                if (o.z - r < minZ) minZ = o.z - r;
                if (o.z + r > maxZ) maxZ = o.z + r;

                int fila = i * 5;
                pixelesDatos[fila] = new Color(o.x, o.y, o.z, z.alcance);
                for (int c = 0; c < 4; c++)
                {
                    Color lin = z.paleta != null && c < z.paleta.Length ? z.paleta[c].linear : Color.white;
                    pixelesDatos[fila + 1 + c] = new Color(lin.r, lin.g, lin.b, c == 0 ? (float)z.tecnica : 0f);
                }
            }
            datosSecos.SetPixels(pixelesDatos);
            datosSecos.Apply(false, false);

            float tamX = Mathf.Max(maxX - minX, 0.1f);
            float tamZ = Mathf.Max(maxZ - minZ, 0.1f);
            float pasoX = tamX / LadoMapa;
            float pasoZ = tamZ / LadoMapa;

            Array.Clear(celdasMapa, 0, celdasMapa.Length);
            bool desborde = false;

            for (int i = 0; i < total; i++)
            {
                ZonaDeColor z = visiblesSecas[i];
                Vector3 o = z.transform.position;
                float r = z.alcance + MargenMapa;
                float r2 = r * r;
                byte codigo = (byte)(i + 1);

                int x0 = Mathf.Clamp(Mathf.FloorToInt(((o.x - r) - minX) / tamX * LadoMapa), 0, LadoMapa - 1);
                int x1 = Mathf.Clamp(Mathf.FloorToInt(((o.x + r) - minX) / tamX * LadoMapa), 0, LadoMapa - 1);
                int z0 = Mathf.Clamp(Mathf.FloorToInt(((o.z - r) - minZ) / tamZ * LadoMapa), 0, LadoMapa - 1);
                int z1 = Mathf.Clamp(Mathf.FloorToInt(((o.z + r) - minZ) / tamZ * LadoMapa), 0, LadoMapa - 1);

                for (int cz = z0; cz <= z1; cz++)
                {
                    float celMinZ = minZ + cz * pasoZ, celMaxZ = celMinZ + pasoZ;
                    float dz = o.z < celMinZ ? celMinZ - o.z : (o.z > celMaxZ ? o.z - celMaxZ : 0f);
                    float dz2 = dz * dz;
                    int filaMapa = cz * (LadoMapa * 2);

                    for (int cx = x0; cx <= x1; cx++)
                    {
                        float celMinX = minX + cx * pasoX, celMaxX = celMinX + pasoX;
                        float dx = o.x < celMinX ? celMinX - o.x : (o.x > celMaxX ? o.x - celMaxX : 0f);
                        if (dx * dx + dz2 > r2) continue;

                        if (!InsertarEnCelda(filaMapa + cx * 2, codigo)) desborde = true;
                    }
                }
            }

            mapaSeco.SetPixels32(celdasMapa);
            mapaSeco.Apply(false, false);

            Shader.SetGlobalVector(IdMapaRect, new Vector4(minX, minZ, 1f / tamX, 1f / tamZ));
            Shader.SetGlobalVector(IdMapaTam, new Vector4(LadoMapa, LadoMapa, desborde ? 1f : 0f, 1f / LadoMapa));
            Shader.SetGlobalVector(IdDatosTam, new Vector4(5f, 1f / capacidadDatos, capacidadDatos, 0f));
            Shader.SetGlobalTexture(IdMapaSeco, mapaSeco);
            Shader.SetGlobalTexture(IdDatosSecos, datosSecos);
        }

        static bool InsertarEnCelda(int baseIdx, byte codigo)
        {
            ref Color32 c0 = ref celdasMapa[baseIdx];
            if (c0.r == 0) { c0.r = codigo; return true; }
            if (c0.g == 0) { c0.g = codigo; return true; }
            if (c0.b == 0) { c0.b = codigo; return true; }
            if (c0.a == 0) { c0.a = codigo; return true; }

            ref Color32 c1 = ref celdasMapa[baseIdx + 1];
            if (c1.r == 0) { c1.r = codigo; return true; }
            if (c1.g == 0) { c1.g = codigo; return true; }
            if (c1.b == 0) { c1.b = codigo; return true; }
            if (c1.a == 0) { c1.a = codigo; return true; }
            return false;
        }

        static bool Eclipsa(ZonaDeColor mayor, ZonaDeColor menor)
        {
            if (mayor.tecnica != menor.tecnica) return false;
            Vector3 pm = mayor.transform.position, pn = menor.transform.position;
            if (Vector3.Distance(pm, pn) + menor.alcance > mayor.alcance) return false;
            bool usaChorro = mayor.tecnica == TecnicaDeColor.Acuarela || mayor.tecnica == TecnicaDeColor.AcuarelaConTintaCorrida;
            if (usaChorro && pn.y > pm.y + 0.01f) return false;
            return MismaPaleta(mayor.paleta, menor.paleta);
        }

        static bool MismaPaleta(Color[] a, Color[] b)
        {
            if (a == null || b == null || a.Length < 4 || b.Length < 4) return false;
            for (int c = 0; c < 4; c++)
            {
                Color d = a[c] - b[c];
                if (Mathf.Abs(d.r) > 0.002f || Mathf.Abs(d.g) > 0.002f || Mathf.Abs(d.b) > 0.002f) return false;
            }
            return true;
        }

        static void AsegurarTexturas(int necesarias)
        {
            if (!cierreSuscrito)
            {
                cierreSuscrito = true;
                Application.quitting += LiberarTexturasEstaticas;
            }
            if (!mapaSeco)
            {
                mapaSeco = new Texture2D(LadoMapa * 2, LadoMapa, TextureFormat.RGBA32, false, true)
                {
                    name = "PS_MapaSeco",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                celdasMapa = new Color32[LadoMapa * 2 * LadoMapa];
                mapaSeco.SetPixels32(celdasMapa);
                mapaSeco.Apply(false, false);
            }

            int nuevaCap = Math.Max(16, capacidadDatos);
            while (nuevaCap < necesarias) nuevaCap *= 2;
            if (nuevaCap > MaximoFundidas) nuevaCap = MaximoFundidas;

            if (!datosSecos || nuevaCap != capacidadDatos)
            {
                if (datosSecos)
                {
                    if (Application.isPlaying) Destroy(datosSecos);
                    else DestroyImmediate(datosSecos);
                }
                capacidadDatos = nuevaCap;
                datosSecos = new Texture2D(5, capacidadDatos, TextureFormat.RGBAFloat, false, true)
                {
                    name = "PS_DatosSecos",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                pixelesDatos = new Color[5 * capacidadDatos];
                datosSecos.SetPixels(pixelesDatos);
                datosSecos.Apply(false, false);
            }
        }

        static void LiberarTexturasEstaticas()
        {
            if (mapaSeco)
            {
                if (Application.isPlaying) Destroy(mapaSeco);
                else DestroyImmediate(mapaSeco);
                mapaSeco = null;
            }
            if (datosSecos)
            {
                if (Application.isPlaying) Destroy(datosSecos);
                else DestroyImmediate(datosSecos);
                datosSecos = null;
            }
            capacidadDatos = 0;
        }
    }
}
