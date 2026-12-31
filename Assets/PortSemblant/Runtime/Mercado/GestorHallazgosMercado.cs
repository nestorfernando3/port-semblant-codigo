using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.UI;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Gestiona los seis hallazgos del Mercado (trozos a color de los dibujos de Néstor):
    /// - Los reparte según la semilla de partida (al menos 4 en escondites de los recovecos y 2 en la nave).
    /// - Al tirar del escondite que guarda uno, lo muestra en grande sobre papel 2,5 s, a color y sin texto.
    /// - Lo deja pegado en el muro junto a la puerta del fondo y lo guarda en <see cref="DatosDeProgreso"/>.
    /// </summary>
    public sealed class GestorHallazgosMercado : MonoBehaviour
    {
        public const int TotalHallazgos = 6;
        public const int MinimoEnRecovecos = 4;
        public const float DuracionMuestraSegundos = 2.5f;

        public static readonly string[] IdsHallazgos =
        {
            "hallazgo_01", "hallazgo_02", "hallazgo_03",
            "hallazgo_04", "hallazgo_05", "hallazgo_06",
        };

        readonly Dictionary<string, Texture2D> texturas = new(StringComparer.Ordinal);
        readonly Dictionary<string, GameObject> pinesMuro = new(StringComparer.Ordinal);
        readonly Dictionary<string, string> asignacionActual = new(StringComparer.Ordinal);
        readonly HashSet<string> halladosEnVisita = new(StringComparer.Ordinal);

        // Interfaz de muestra sobre papel (2,5 s, a color, sin texto, no bloquea el juego).
        GestorDeMundo gestorCache;
        Canvas lienzo;
        CanvasGroup grupo;
        RawImage imagenMuestra;
        Image fondoHoja;
        float tiempoRestanteMuestra;
        bool muestraActiva;
        string ultimoHallazgoMostrado = string.Empty;

        public bool MuestraActiva => muestraActiva;
        public string UltimoHallazgoMostrado => ultimoHallazgoMostrado;
        public IReadOnlyDictionary<string, string> AsignacionPorIdHallazgo => asignacionActual;

        public event Action<string> AlEncontrarHallazgo;

        public void Configurar(Transform raizMercado)
        {
            ConstruirVisor();
            RecogerPinesDelMuro(raizMercado);
        }

        void OnEnable() => OpcionesDelJuego.AlCambiar += AplicarEstiloHoja;
        void OnDisable() => OpcionesDelJuego.AlCambiar -= AplicarEstiloHoja;

        /// <summary>
        /// Asigna los 6 hallazgos según la semilla de partida: 4 en los recovecos (id <c>rec_*</c>)
        /// y 2 en escondites curiosos de la nave (sin tocar búsquedas ni franjas ni pizarras).
        /// </summary>
        public void AsignarConSemilla(int semilla, IReadOnlyList<CosaTirable> tirables)
        {
            asignacionActual.Clear();
            if (tirables == null || tirables.Count == 0) return;

            var candidatosRecovecos = new List<CosaTirable>(16);
            var candidatosNave = new List<CosaTirable>(16);

            for (int i = 0; i < tirables.Count; i++)
            {
                CosaTirable t = tirables[i];
                if (!t) continue;
                t.IdHallazgoReservado = null;
                string id = t.IdTirable ?? string.Empty;
                if (id.StartsWith("rec_", StringComparison.Ordinal))
                    candidatosRecovecos.Add(t);
                else if (EsCandidatoCuriosoDeNave(id))
                    candidatosNave.Add(t);
            }

            candidatosRecovecos.Sort((a, b) => string.CompareOrdinal(a.IdTirable, b.IdTirable));
            candidatosNave.Sort((a, b) => string.CompareOrdinal(a.IdTirable, b.IdTirable));

            int s = semilla == 0 ? 4201 : Math.Abs(semilla);
            var elegidos = new List<CosaTirable>(TotalHallazgos);

            ElegirSinRepetir(candidatosRecovecos, MinimoEnRecovecos, s * 19 + 7, elegidos);
            ElegirSinRepetir(candidatosNave, TotalHallazgos - elegidos.Count, s * 29 + 13, elegidos);
            // Respaldo si faltase alguno.
            if (elegidos.Count < TotalHallazgos)
                ElegirSinRepetir(candidatosRecovecos, TotalHallazgos - elegidos.Count, s * 37 + 3, elegidos);

            for (int i = 0; i < elegidos.Count && i < IdsHallazgos.Length; i++)
            {
                string idH = IdsHallazgos[i];
                elegidos[i].IdHallazgoReservado = idH;
                asignacionActual[idH] = elegidos[i].IdTirable;
            }
        }

        public static bool EsCandidatoCuriosoDeNave(string idTirable)
        {
            if (string.IsNullOrEmpty(idTirable)) return false;
            if (idTirable == "cesta_4") return false; // reservado para franjas (toldos)
            if (idTirable.StartsWith("pizarra_", StringComparison.Ordinal)) return false;
            return idTirable.StartsWith("cesta_", StringComparison.Ordinal) ||
                   idTirable.StartsWith("cajas_", StringComparison.Ordinal) ||
                   idTirable.StartsWith("barril_", StringComparison.Ordinal) ||
                   idTirable.StartsWith("cuerda_trapos_", StringComparison.Ordinal) ||
                   idTirable == "balde_extra" ||
                   idTirable == "gaviota_5";
        }

        public void SincronizarDesdeProgreso(DatosDeProgreso datos)
        {
            OcultarMuestraInmediato();
            halladosEnVisita.Clear();

            for (int i = 0; i < IdsHallazgos.Length; i++)
            {
                string id = IdsHallazgos[i];
                bool hallado = datos != null && datos.HallazgoEstaEncontrado(id);
                if (pinesMuro.TryGetValue(id, out GameObject pin) && pin)
                    pin.SetActive(hallado);
            }
        }

        public bool ProcesarTiron(CosaTirable tirada, DatosDeProgreso datos)
        {
            if (!tirada || string.IsNullOrEmpty(tirada.IdHallazgoReservado)) return false;
            string id = tirada.IdHallazgoReservado;
            if (datos != null)
            {
                if (datos.HallazgoEstaEncontrado(id)) return false;
                datos.RegistrarHallazgoMercado(id);
            }
            else if (!halladosEnVisita.Add(id))
            {
                return false;
            }

            if (pinesMuro.TryGetValue(id, out GameObject pin) && pin)
                pin.SetActive(true);

            MostrarEnGrande(id);
            AlEncontrarHallazgo?.Invoke(id);
            return true;
        }

        public void MostrarEnGrande(string idHallazgo)
        {
            Texture2D tex = CargarTextura(idHallazgo);
            if (!tex || !lienzo || !imagenMuestra) return;

            ultimoHallazgoMostrado = idHallazgo;
            imagenMuestra.texture = tex;
            tiempoRestanteMuestra = DuracionMuestraSegundos;
            muestraActiva = true;
            lienzo.gameObject.SetActive(true);
            if (grupo) grupo.alpha = OpcionesDelJuego.ReducirMovimiento ? 1f : 0f;
            AplicarEstiloHoja();
            enabled = true;
        }

        public void OcultarMuestraInmediato()
        {
            muestraActiva = false;
            tiempoRestanteMuestra = 0f;
            if (lienzo && lienzo.gameObject.activeSelf) lienzo.gameObject.SetActive(false);
            enabled = false;
        }

        public bool PinEstaVisibleEnMuro(string idHallazgo) =>
            !string.IsNullOrEmpty(idHallazgo) &&
            pinesMuro.TryGetValue(idHallazgo, out GameObject pin) &&
            pin && pin.activeSelf;

        public int ContarPinesVisiblesEnMuro()
        {
            int n = 0;
            foreach (var kv in pinesMuro)
                if (kv.Value && kv.Value.activeSelf) n++;
            return n;
        }

        void Update()
        {
            if (!muestraActiva || !lienzo) return;
            if (!gestorCache) gestorCache = FindAnyObjectByType<GestorDeMundo>();
            if (gestorCache && gestorCache.Menu)
            {
                if (gestorCache.Menu.PantallaActual == PantallaMenu.Titulo)
                {
                    OcultarMuestraInmediato();
                    return;
                }
                if (gestorCache.Menu.Abierto) return;
            }
            float dt = Mathf.Min(Mathf.Max(Time.unscaledDeltaTime, Time.deltaTime), 0.1f);
            tiempoRestanteMuestra -= dt;
            if (tiempoRestanteMuestra <= 0f)
            {
                OcultarMuestraInmediato();
                return;
            }

            if (grupo)
            {
                if (OpcionesDelJuego.ReducirMovimiento)
                {
                    grupo.alpha = 1f;
                }
                else
                {
                    float transcurrido = DuracionMuestraSegundos - tiempoRestanteMuestra;
                    float entrada = Mathf.Clamp01(transcurrido / 0.24f);
                    float salida = Mathf.Clamp01(tiempoRestanteMuestra / 0.32f);
                    grupo.alpha = Mathf.Min(entrada, salida);
                }
            }
        }

        Texture2D CargarTextura(string idHallazgo)
        {
            if (string.IsNullOrEmpty(idHallazgo)) return null;
            if (texturas.TryGetValue(idHallazgo, out Texture2D existente) && existente)
                return existente;
            Texture2D cargada = Resources.Load<Texture2D>("Hallazgos/" + idHallazgo);
            if (cargada) texturas[idHallazgo] = cargada;
            return cargada;
        }

        void RecogerPinesDelMuro(Transform raizMercado)
        {
            LiberarMaterialesPines();
            pinesMuro.Clear();
            if (!raizMercado) return;

            Transform muro = null;
            foreach (Transform t in raizMercado.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "MuroDeHallazgos") { muro = t; break; }
            }
            if (!muro) return;

            Shader sh = Shader.Find("PortSemblant/HallazgoMuro");
            for (int i = 0; i < IdsHallazgos.Length; i++)
            {
                string id = IdsHallazgos[i];
                Transform slot = muro.Find("Pin_" + id);
                if (!slot) continue;
                MeshRenderer mr = slot.GetComponent<MeshRenderer>();
                if (mr && sh)
                {
                    bool yaConMaterial = mr.sharedMaterial &&
                        mr.sharedMaterial.shader == sh &&
                        mr.sharedMaterial.GetTexture("_MainTex") != null;
                    if (!yaConMaterial)
                    {
                        Texture2D tex = CargarTextura(id);
                        var mat = new Material(sh) { name = "MatPin_" + id, hideFlags = HideFlags.HideAndDontSave };
                        materialesPines.Add(mat);
                        if (tex) mat.SetTexture("_MainTex", tex);
                        mat.SetFloat("_Semilla", i + 1f);
                        mr.sharedMaterial = mat;
                    }
                }
                slot.gameObject.SetActive(false);
                pinesMuro[id] = slot.gameObject;
            }
        }

        readonly List<Material> materialesPines = new();

        void OnDestroy() => LiberarMaterialesPines();

        void LiberarMaterialesPines()
        {
            for (int i = 0; i < materialesPines.Count; i++)
            {
                Material m = materialesPines[i];
                if (!m) continue;
                if (Application.isPlaying) Destroy(m);
                else DestroyImmediate(m);
            }
            materialesPines.Clear();
        }

        void ConstruirVisor()
        {
            if (lienzo) return;

            var go = new GameObject("VisorDeHallazgo");
            go.transform.SetParent(transform, false);
            lienzo = go.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 55;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;

            grupo = go.AddComponent<CanvasGroup>();
            grupo.blocksRaycasts = false;
            grupo.interactable = false;

            // Hoja de papel grande centrada, únicamente con la pintura a color (sin ningún texto).
            GameObject hojaGo = EstiloPapelTinta.CrearHoja(go.transform, "HojaHallazgo", new Vector2(560f, 560f));
            fondoHoja = hojaGo.GetComponent<Image>();
            fondoHoja.raycastTarget = false;
            var rtHoja = hojaGo.GetComponent<RectTransform>();
            rtHoja.anchorMin = rtHoja.anchorMax = new Vector2(0.5f, 0.5f);
            rtHoja.anchoredPosition = Vector2.zero;

            var imgGo = new GameObject("PinturaHallazgo");
            imgGo.transform.SetParent(hojaGo.transform, false);
            var rtImg = imgGo.AddComponent<RectTransform>();
            rtImg.anchorMin = Vector2.zero;
            rtImg.anchorMax = Vector2.one;
            rtImg.offsetMin = new Vector2(34f, 34f);
            rtImg.offsetMax = new Vector2(-34f, -34f);

            imagenMuestra = imgGo.AddComponent<RawImage>();
            imagenMuestra.raycastTarget = false;
            imagenMuestra.color = Color.white;

            go.SetActive(false);
        }

        void AplicarEstiloHoja()
        {
            if (!fondoHoja) return;
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            fondoHoja.color = EstiloPapelTinta.PapelBase(alto);
        }

        static void ElegirSinRepetir(List<CosaTirable> lista, int cantidad, int semilla, List<CosaTirable> destino)
        {
            if (lista == null || lista.Count == 0 || cantidad <= 0) return;
            var orden = new List<CosaTirable>(lista);
            int rng = Math.Abs(semilla) + 17;
            for (int i = orden.Count - 1; i > 0; i--)
            {
                rng = unchecked(rng * 1103515245 + 12345) & 0x7fffffff;
                int j = rng % (i + 1);
                (orden[i], orden[j]) = (orden[j], orden[i]);
            }
            int agregados = 0;
            for (int i = 0; i < orden.Count && agregados < cantidad; i++)
            {
                if (destino.Contains(orden[i])) continue;
                destino.Add(orden[i]);
                agregados++;
            }
        }
    }
}
