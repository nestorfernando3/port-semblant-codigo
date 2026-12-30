using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Señales diegéticas ligeras de la escalera de ayuda (sin luces por píxel ni flechas):
    /// - A los 30 s: breve cambio de claridad y contorno de tinta en el objeto útil más motas pintadas
    ///   (con movimiento reducido, composición fija sin vaivén).
    /// - A los 120 s: cuando el hilo principal está atado a un dibujo llevado o enfocado en otro objeto,
    ///   dibuja una hebra abierta de tinta que se inclina suavemente hacia la pista útil.
    /// </summary>
    public sealed class EfectosAyudaMercado : MonoBehaviour
    {
        static readonly int IdHayResalteTinta = Shader.PropertyToID("_PSHayResalteTinta");
        static readonly int IdResalteTinta = Shader.PropertyToID("_ResalteTinta");
        static readonly int IdValor = Shader.PropertyToID("_Valor");
        static readonly int IdColorLinea = Shader.PropertyToID("_Color");

        const float DuracionPulso = 4.2f;
        const int TotalMotas = 6;
        const int PuntosOnda = 24;
        const int PuntosHebra = 14;

        struct RendererResaltado
        {
            public Renderer Rend;
            public float ValorBase;
            public bool TieneValor;
        }

        readonly List<RendererResaltado> renderersActivos = new(16);
        MaterialPropertyBlock bloque;
        Material matMotaClara;
        Material matMotaOscura;
        Material matOnda;
        Material matHebra;

        Transform raizMotas;
        Transform[] motas;
        LineRenderer ondaAmbiental;
        Vector3[] puntosOnda;
        LineRenderer hebraAuxiliar;
        Vector3[] puntosHebra;

        float tiempoPulso;
        Vector3 centroPulso;
        bool pulsoActivo;
        bool hebraVisible;
        CosaTirable tirablePulso;
        Vector3 destinoHebra;

        public bool PulsoActivo => pulsoActivo;
        public bool HebraAuxiliarVisible => hebraVisible && hebraAuxiliar && hebraAuxiliar.enabled;

        void Awake()
        {
            bloque = new MaterialPropertyBlock();
            ConstruirMotas();
            ConstruirOndaAmbiental();
            ConstruirHebraAuxiliar();
        }

        void OnDestroy()
        {
            LimpiarPulso();
            if (matMotaClara) Destroy(matMotaClara);
            if (matMotaOscura) Destroy(matMotaOscura);
            if (matOnda) Destroy(matOnda);
            if (matHebra) Destroy(matHebra);
        }

        public void DispararPulsoAmbiental(Transform objetivo, Vector3 posicionMundo, CosaTirable tirable = null)
        {
            LimpiarRenderersPulso();
            centroPulso = posicionMundo;
            tiempoPulso = 0f;
            pulsoActivo = true;
            tirablePulso = tirable;

            if (objetivo)
            {
                Renderer[] rends = objetivo.GetComponentsInChildren<Renderer>(false);
                for (int i = 0; i < rends.Length; i++)
                {
                    Renderer r = rends[i];
                    if (!r || !r.sharedMaterial) continue;
                    Material m = r.sharedMaterial;
                    if (!m.HasProperty(IdResalteTinta)) continue;
                    bool tieneValor = m.HasProperty(IdValor);
                    renderersActivos.Add(new RendererResaltado
                    {
                        Rend = r,
                        ValorBase = tieneValor ? m.GetFloat(IdValor) : 0.7f,
                        TieneValor = tieneValor,
                    });
                }
            }

            if (raizMotas)
            {
                raizMotas.position = centroPulso;
                raizMotas.gameObject.SetActive(true);
            }
            if (ondaAmbiental)
                ondaAmbiental.enabled = true;

            AplicarPulso(0.65f);
        }

        public void ActualizarPulso(float dt, bool pausado)
        {
            if (!pulsoActivo) return;
            if (pausado) return;

            tiempoPulso += dt;
            if (tiempoPulso >= DuracionPulso)
            {
                LimpiarPulso();
                return;
            }

            float u = Mathf.Clamp01(tiempoPulso / DuracionPulso);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float env = Mathf.Sin(u * Mathf.PI);
            float intensidad = reducir ? Mathf.Clamp01(env * 1.15f) : Mathf.Clamp01(env * (0.82f + 0.18f * Mathf.Sin(u * Mathf.PI * 3f)));
            AplicarPulso(intensidad);
        }

        public void LimpiarPulso()
        {
            pulsoActivo = false;
            tiempoPulso = 0f;
            tirablePulso = null;
            LimpiarRenderersPulso();
            if (raizMotas) raizMotas.gameObject.SetActive(false);
            if (ondaAmbiental) ondaAmbiental.enabled = false;
        }

        public void ActualizarHebraAuxiliar(bool mostrar, Vector3 origenMundo, Vector3 destinoMundo)
        {
            if (!hebraAuxiliar) return;
            hebraVisible = mostrar;
            if (!mostrar)
            {
                if (hebraAuxiliar.enabled) hebraAuxiliar.enabled = false;
                return;
            }

            destinoHebra = destinoMundo;
            Vector3 hacia = destinoHebra - origenMundo;
            hacia.y = 0f;
            if (hacia.sqrMagnitude < 0.0001f)
            {
                hebraAuxiliar.enabled = false;
                return;
            }

            Vector3 dir = hacia.normalized;
            float largo = Mathf.Min(1.85f, Mathf.Max(0.85f, hacia.magnitude * 0.58f));
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float fase = reducir ? 0f : Time.time * 2.4f;
            Vector3 lado = Vector3.Cross(Vector3.up, dir);

            for (int i = 0; i < PuntosHebra; i++)
            {
                float t = (float)i / (PuntosHebra - 1);
                float arco = Mathf.Sin(t * Mathf.PI);
                float vaiven = reducir ? 0f : Mathf.Sin(fase + t * 4.2f) * 0.055f * t;
                Vector3 p = origenMundo + dir * (largo * t)
                          + Vector3.up * (arco * 0.22f - t * 0.05f)
                          + lado * vaiven;
                puntosHebra[i] = p;
            }

            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            hebraAuxiliar.widthMultiplier = alto ? 0.058f : 0.046f;
            hebraAuxiliar.SetPositions(puntosHebra);
            if (!hebraAuxiliar.enabled) hebraAuxiliar.enabled = true;
        }

        public void OcultarTodo()
        {
            LimpiarPulso();
            if (hebraAuxiliar) hebraAuxiliar.enabled = false;
            hebraVisible = false;
        }

        void AplicarPulso(float intensidad)
        {
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (renderersActivos.Count > 0)
            {
                Shader.SetGlobalFloat(IdHayResalteTinta, 1f);
                for (int i = 0; i < renderersActivos.Count; i++)
                {
                    RendererResaltado item = renderersActivos[i];
                    if (!item.Rend) continue;
                    item.Rend.GetPropertyBlock(bloque);
                    float resalte = tirablePulso && tirablePulso.Resaltada ? 1f : Mathf.Clamp01(intensidad * (alto ? 1f : 0.94f));
                    bloque.SetFloat(IdResalteTinta, resalte);
                    if (item.TieneValor)
                        bloque.SetFloat(IdValor, Mathf.Clamp01(item.ValorBase + intensidad * 0.24f));
                    item.Rend.SetPropertyBlock(bloque);
                }
            }

            float u = Mathf.Clamp01(tiempoPulso / DuracionPulso);
            if (raizMotas && motas != null)
            {
                raizMotas.position = centroPulso;
                for (int i = 0; i < motas.Length; i++)
                {
                    Transform m = motas[i];
                    if (!m) continue;
                    float ang = i * (Mathf.PI * 2f / motas.Length) + (reducir ? 0.35f : u * 1.5f);
                    float radio = reducir ? 0.46f : Mathf.Lerp(0.28f, 0.68f, u);
                    float altura = reducir ? (0.36f + (i % 2) * 0.22f) : (0.16f + u * 0.84f + (i % 2) * 0.18f);
                    m.localPosition = new Vector3(Mathf.Cos(ang) * radio, altura, Mathf.Sin(ang) * radio);
                    float esc = Mathf.Max(0.001f, intensidad * (alto ? 0.155f : 0.135f));
                    m.localScale = Vector3.one * esc;
                }
            }

            // Onda abierta de tinta y papel en el mundo (no es flecha ni luz por píxel; respira alrededor del indicio).
            if (ondaAmbiental && puntosOnda != null)
            {
                float radioOnda = reducir ? 0.62f : Mathf.Lerp(0.42f, 0.86f, u);
                float alturaOnda = centroPulso.y + 0.14f;
                const float arcoRad = Mathf.PI * 1.62f; // Círculo abierto de Port-Semblant (~292°).
                float rot = reducir ? 0.55f : 0.55f + u * 0.7f;
                for (int i = 0; i < PuntosOnda; i++)
                {
                    float t = (float)i / (PuntosOnda - 1);
                    float a = rot + t * arcoRad;
                    puntosOnda[i] = new Vector3(
                        centroPulso.x + Mathf.Cos(a) * radioOnda,
                        alturaOnda + Mathf.Sin(t * Mathf.PI) * 0.08f,
                        centroPulso.z + Mathf.Sin(a) * radioOnda);
                }
                ondaAmbiental.widthMultiplier = (alto ? 0.062f : 0.048f) * Mathf.Lerp(0.45f, 1f, intensidad);
                float alfa = Mathf.Clamp01(intensidad * (alto ? 0.96f : 0.88f));
                Color colOnda = new Color(0.97f, 0.95f, 0.91f, alfa);
                if (matOnda && matOnda.HasProperty(IdColorLinea)) matOnda.SetColor(IdColorLinea, colOnda);
                ondaAmbiental.startColor = colOnda;
                ondaAmbiental.endColor = new Color(colOnda.r, colOnda.g, colOnda.b, alfa * 0.65f);
                ondaAmbiental.SetPositions(puntosOnda);
                ondaAmbiental.enabled = true;
            }
        }

        void LimpiarRenderersPulso()
        {
            for (int i = 0; i < renderersActivos.Count; i++)
            {
                RendererResaltado item = renderersActivos[i];
                if (!item.Rend) continue;
                item.Rend.SetPropertyBlock(null);
                if (tirablePulso && tirablePulso.Resaltada)
                {
                    item.Rend.GetPropertyBlock(bloque);
                    bloque.SetFloat(IdResalteTinta, 1f);
                    item.Rend.SetPropertyBlock(bloque);
                }
            }
            renderersActivos.Clear();
        }

        void ConstruirMotas()
        {
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) return;

            matMotaClara = new Material(sh) { name = "MatMotaAyudaClara", hideFlags = HideFlags.HideAndDontSave };
            matMotaClara.SetFloat(IdValor, 0.98f);
            matMotaClara.SetFloat("_Pigmento", 3);

            matMotaOscura = new Material(sh) { name = "MatMotaAyudaOscura", hideFlags = HideFlags.HideAndDontSave };
            matMotaOscura.SetFloat(IdValor, 0.06f);
            matMotaOscura.SetFloat("_Pigmento", 0);

            var go = new GameObject("MotasAmbientalesAyuda");
            go.transform.SetParent(transform, false);
            raizMotas = go.transform;

            motas = new Transform[TotalMotas];
            for (int i = 0; i < TotalMotas; i++)
            {
                var esfera = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                esfera.name = "Mota_" + i;
                Destroy(esfera.GetComponent<Collider>());
                esfera.transform.SetParent(raizMotas, false);
                var mr = esfera.GetComponent<MeshRenderer>();
                mr.sharedMaterial = (i % 2 == 0) ? matMotaClara : matMotaOscura;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                motas[i] = esfera.transform;
            }
            go.SetActive(false);
        }

        void ConstruirOndaAmbiental()
        {
            var go = new GameObject("OndaAmbientalAyuda");
            go.transform.SetParent(transform, false);
            ondaAmbiental = go.AddComponent<LineRenderer>();
            ondaAmbiental.useWorldSpace = true;
            ondaAmbiental.positionCount = PuntosOnda;
            ondaAmbiental.numCapVertices = 4;
            ondaAmbiental.numCornerVertices = 3;
            ondaAmbiental.shadowCastingMode = ShadowCastingMode.Off;
            ondaAmbiental.receiveShadows = false;
            ondaAmbiental.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.28f),
                new Keyframe(0.5f, 1.0f),
                new Keyframe(1f, 0.28f));

            Shader sh = Shader.Find("PortSemblant/LineaDeVinculo") ?? Shader.Find("Sprites/Default");
            matOnda = new Material(sh) { name = "MatOndaAyuda", hideFlags = HideFlags.HideAndDontSave };
            if (matOnda.HasProperty(IdColorLinea))
                matOnda.SetColor(IdColorLinea, new Color(0.97f, 0.95f, 0.91f, 0.90f));
            ondaAmbiental.sharedMaterial = matOnda;
            puntosOnda = new Vector3[PuntosOnda];
            ondaAmbiental.enabled = false;
        }

        void ConstruirHebraAuxiliar()
        {
            var go = new GameObject("HebraAyudaTinta");
            go.transform.SetParent(transform, false);
            hebraAuxiliar = go.AddComponent<LineRenderer>();
            hebraAuxiliar.useWorldSpace = true;
            hebraAuxiliar.positionCount = PuntosHebra;
            hebraAuxiliar.numCapVertices = 4;
            hebraAuxiliar.numCornerVertices = 3;
            hebraAuxiliar.shadowCastingMode = ShadowCastingMode.Off;
            hebraAuxiliar.receiveShadows = false;

            // Trazo afinado hacia la punta abierta, sin punta de flecha.
            hebraAuxiliar.widthCurve = new AnimationCurve(
                new Keyframe(0f, 1.0f),
                new Keyframe(0.65f, 0.62f),
                new Keyframe(1f, 0.14f));

            Shader sh = Shader.Find("PortSemblant/LineaDeVinculo") ?? Shader.Find("Sprites/Default");
            matHebra = new Material(sh) { name = "MatHebraAyuda", hideFlags = HideFlags.HideAndDontSave };
            if (matHebra.HasProperty(IdColorLinea))
                matHebra.SetColor(IdColorLinea, new Color(0.06f, 0.06f, 0.08f, 0.92f));
            hebraAuxiliar.sharedMaterial = matHebra;
            hebraAuxiliar.startColor = new Color(0.06f, 0.06f, 0.08f, 0.92f);
            hebraAuxiliar.endColor = new Color(0.06f, 0.06f, 0.08f, 0.48f);

            puntosHebra = new Vector3[PuntosHebra];
            hebraAuxiliar.enabled = false;
        }
    }
}
