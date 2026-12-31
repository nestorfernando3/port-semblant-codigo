using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Búsqueda 3 (Bloque de hielo): bajo una de siete lonas.
    /// Quien pasa a menos de 3 m tirita y echa vaho, y un charco pequeño asoma por el borde de esa lona.
    /// Cada lona tapa algo distinto.
    /// </summary>
    public sealed class BusquedaHielo : IBusquedaDelMercado
    {
        public const float RadioFrio = 3.0f;

        readonly CosaTirable[] lonas;
        readonly DibujoSueltoMercado dibujoBloque;
        readonly AudioSource fuenteSfx;
        readonly BancoSonidoMercado banco;
        readonly Transform contenedorDinamico;
        readonly Action alAvanzar;

        int indiceHielo;
        bool encontrada;
        bool figuraTieneFrio;
        bool modoSoloTirar;
        float relojSonidoFrio;
        float relojVahoFigura;

        GameObject charcoVisual;
        GameObject bloqueVisual;
        Transform[] vahoFigura = Array.Empty<Transform>();
        float[] edadVahoFigura = Array.Empty<float>();
        Vector3[] velVahoFigura = Array.Empty<Vector3>();
        Material matCharco;
        Material matBrilloCharco;
        Material matHielo;
        Material matVaho;

        public void LiberarRecursos()
        {
            DestruirMaterial(ref matCharco);
            DestruirMaterial(ref matBrilloCharco);
            DestruirMaterial(ref matHielo);
            DestruirMaterial(ref matVaho);
        }

        static void DestruirMaterial(ref Material m)
        {
            if (!m) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(m);
            else UnityEngine.Object.DestroyImmediate(m);
            m = null;
        }

        public string IdBusqueda => "hielo";
        public string IdDibujoPrincipal => "bloque";
        public string ClaveRumor => "mercado.rumor.hielo";
        public string ClavePistaClara => "mercado.pista.hielo";
        public bool Activa { get; set; }
        public bool Encontrada => encontrada;
        public int IndiceGanador => indiceHielo;
        public bool FiguraConFrio => figuraTieneFrio;
        public CosaTirable LonaDelHielo => lonas.Length > 0 ? lonas[indiceHielo] : null;
        public IReadOnlyList<CosaTirable> Lonas => lonas;

        public Vector3 PosicionDelEscondite =>
            LonaDelHielo ? LonaDelHielo.transform.position + Vector3.up * 0.45f : new Vector3(1.6f, 0.45f, 23.6f);

        public Transform PuntoDeAyuda => LonaDelHielo ? LonaDelHielo.transform : null;

        public void FijarModoSoloTirar(bool soloTirar) => modoSoloTirar = soloTirar;

        public BusquedaHielo(
            CosaTirable[] sieteLonas,
            DibujoSueltoMercado dibujo,
            AudioSource sfx,
            BancoSonidoMercado bancoSonido,
            Transform contenedor,
            Action onAvance)
        {
            lonas = sieteLonas ?? Array.Empty<CosaTirable>();
            dibujoBloque = dibujo;
            fuenteSfx = sfx;
            banco = bancoSonido;
            contenedorDinamico = contenedor;
            alAvanzar = onAvance;

            ConstruirVisualesHielo();
            for (int i = 0; i < lonas.Length; i++)
                if (lonas[i]) lonas[i].AlTirarPersonalizado = AlTirarDeLona;
        }

        public float DistanciaA(Vector3 posicion) =>
            Vector2.Distance(new Vector2(posicion.x, posicion.z), new Vector2(PosicionDelEscondite.x, PosicionDelEscondite.z));

        public bool EstaCerca(Vector3 posicion, float radio = 9.5f) => DistanciaA(posicion) <= radio;

        /// <summary>Indicio observable para un jugador real: está a menos de 3 m de esa lona (siente frío y ve el charco).</summary>
        public bool SeSienteFrioEnLona(CosaTirable lona, Vector3 posFigura)
        {
            if (encontrada || !Activa || !lona || lona != LonaDelHielo) return false;
            return Vector2.Distance(new Vector2(posFigura.x, posFigura.z), new Vector2(lona.transform.position.x, lona.transform.position.z)) <= RadioFrio;
        }

        public void ReiniciarConSemilla(int semilla)
        {
            encontrada = false;
            figuraTieneFrio = false;
            relojSonidoFrio = 0f;
            if (lonas.Length == 0) return;

            indiceHielo = Mathf.Abs(semilla * 5 + 2) % lonas.Length;

            for (int i = 0; i < lonas.Length; i++)
            {
                CosaTirable l = lonas[i];
                if (!l) continue;
                l.ReiniciarEstadoVisual();
                if (l.Sorpresa) l.Sorpresa.SuprimidaPorBusqueda = (i == indiceHielo);
            }

            ColocarCharcoYBloqueEn(LonaDelHielo, bloqueVisible: false);
        }

        public void MarcarYaResueltaPorProgreso()
        {
            encontrada = true;
            figuraTieneFrio = false;
            if (LonaDelHielo) LonaDelHielo.FijarEstadoAlterno(true, inmediato: true);
            if (bloqueVisual) bloqueVisual.SetActive(true);
            if (charcoVisual) charcoVisual.SetActive(true);
        }

        /// <summary>Restaura el estado visual de las lonas no resueltas al abrirse el Acto 2.</summary>
        public void RestaurarVisualesAlActivar()
        {
            if (encontrada) return;
            for (int i = 0; i < lonas.Length; i++)
                if (lonas[i]) lonas[i].FijarEstadoAlterno(false, inmediato: true);
            if (bloqueVisual) bloqueVisual.SetActive(false);
            if (charcoVisual) charcoVisual.SetActive(Activa && LonaDelHielo != null);
        }

        bool hayFrioCompradoresPendiente;
        bool hayFrioFigurantesPendiente;
        bool hayVahoFiguraPendiente;

        public void Actualizar(float dt, Transform figura, Camera camara, IReadOnlyList<CompradorDelMercado> gente)
        {
            if (charcoVisual)
            {
                bool mostrarCharco = Activa && LonaDelHielo != null;
                if (charcoVisual.activeSelf != mostrarCharco)
                    charcoVisual.SetActive(mostrarCharco);
            }

            if (!Activa || encontrada || !LonaDelHielo)
            {
                figuraTieneFrio = false;
                if (hayFrioCompradoresPendiente && gente != null)
                {
                    bool algunoFrio = false;
                    for (int i = 0; i < gente.Count; i++)
                    {
                        CompradorDelMercado c = gente[i];
                        if (!c) continue;
                        c.AplicarFrio(0f, dt);
                        if (c.EstaTiritando) algunoFrio = true;
                    }
                    hayFrioCompradoresPendiente = algunoFrio;
                }
                if (hayVahoFiguraPendiente)
                {
                    ActualizarVahoFigura(dt, null, false);
                    hayVahoFiguraPendiente = HayVahoFiguraActivo();
                }
                return;
            }

            Vector3 centro = LonaDelHielo.transform.position;

            // Gente cercana (< 3 m) tirita y echa vaho visible.
            if (gente != null)
            {
                bool algunoFrio = false;
                for (int i = 0; i < gente.Count; i++)
                {
                    CompradorDelMercado c = gente[i];
                    if (!c || !c.gameObject.activeInHierarchy) continue;
                    float d = Vector2.Distance(new Vector2(c.transform.position.x, c.transform.position.z), new Vector2(centro.x, centro.z));
                    float frio = d <= RadioFrio ? Mathf.Clamp01(1f - d / (RadioFrio + 0.5f)) : 0f;
                    if (frio > 0f || hayFrioCompradoresPendiente || c.EstaTiritando)
                    {
                        c.AplicarFrio(frio, dt);
                        if (frio > 0f || c.EstaTiritando) algunoFrio = true;
                    }
                }
                hayFrioCompradoresPendiente = algunoFrio;
            }

            // La figura también siente el frío (< 3 m) y echa vaho.
            float dFig = figura
                ? Vector2.Distance(new Vector2(figura.position.x, figura.position.z), new Vector2(centro.x, centro.z))
                : 99f;
            figuraTieneFrio = dFig <= RadioFrio;
            if (figuraTieneFrio)
            {
                relojSonidoFrio -= dt;
                if (relojSonidoFrio <= 0f)
                {
                    relojSonidoFrio = 3.2f;
                    if (fuenteSfx && banco != null && banco.frio)
                        fuenteSfx.PlayOneShot(banco.frio, Mathf.Clamp01(0.45f * MezcladorDeVolumen.Voces));
                }
            }
            else
            {
                relojSonidoFrio = Mathf.Min(relojSonidoFrio, 0.4f);
            }

            if (figuraTieneFrio || hayVahoFiguraPendiente)
            {
                ActualizarVahoFigura(dt, figura, figuraTieneFrio);
                hayVahoFiguraPendiente = figuraTieneFrio || HayVahoFiguraActivo();
            }
        }

        bool HayVahoFiguraActivo()
        {
            if (vahoFigura == null) return false;
            for (int i = 0; i < vahoFigura.Length; i++)
                if (vahoFigura[i] && vahoFigura[i].gameObject.activeSelf)
                    return true;
            return false;
        }

        /// <summary>Quien conversa cerca de la lona del hielo (en un recoveco) también tirita y echa vaho.</summary>
        public void ActualizarFrioFigurantes(float dt, IReadOnlyList<FiguranteConversacion> figurantes)
        {
            if (figurantes == null || figurantes.Count == 0) return;

            bool hayFrio = Activa && !encontrada && LonaDelHielo != null;
            if (!hayFrio && !hayFrioFigurantesPendiente) return;

            Vector3 centro = hayFrio ? LonaDelHielo.transform.position : Vector3.zero;
            const float RadioFrioRecoveco = 4.2f;
            bool algunoConFrio = false;

            for (int i = 0; i < figurantes.Count; i++)
            {
                FiguranteConversacion f = figurantes[i];
                if (!f) continue;
                float frio = 0f;
                if (hayFrio)
                {
                    float d = Vector2.Distance(
                        new Vector2(f.transform.position.x, f.transform.position.z),
                        new Vector2(centro.x, centro.z));
                    if (d <= RadioFrioRecoveco)
                        frio = Mathf.Clamp01(1f - d / (RadioFrioRecoveco + 0.6f));
                }
                if (frio > 0f || hayFrioFigurantesPendiente || f.EstaTiritando)
                {
                    f.AplicarFrio(frio, dt);
                    if (frio > 0f || f.EstaTiritando) algunoConFrio = true;
                }
            }
            hayFrioFigurantesPendiente = algunoConFrio;
        }

        bool AlTirarDeLona(CosaTirable lona, Vector3 origenFigura)
        {
            if (modoSoloTirar || !Activa || encontrada || lona != LonaDelHielo)
                return false; // Las otras seis lonas se comportan con su propia sorpresa distinta.

            encontrada = true;
            figuraTieneFrio = false;
            Vector3 dir = (lona.PuntoAnclaMundo - origenFigura).normalized;
            lona.AplicarImpulsoDeFamilia(dir, fuenteSfx, banco, reproducirSonido: true);
            lona.FijarEstadoAlterno(true, inmediato: false);

            if (bloqueVisual) bloqueVisual.SetActive(true);
            if (dibujoBloque)
                dibujoBloque.RevelarEn(lona.transform.position + Vector3.up * 0.94f + lona.transform.forward * 0.25f);

            if (fuenteSfx && banco != null && banco.frio)
                fuenteSfx.PlayOneShot(banco.frio, Mathf.Clamp01(0.75f * MezcladorDeVolumen.Voces));

            alAvanzar?.Invoke();
            return true;
        }

        void ColocarCharcoYBloqueEn(CosaTirable lona, bool bloqueVisible)
        {
            if (!lona || !charcoVisual || !bloqueVisual) return;
            charcoVisual.transform.SetParent(lona.transform, false);
            charcoVisual.transform.localPosition = new Vector3(0.48f, 0.018f, 0.46f);
            charcoVisual.SetActive(Activa);

            bloqueVisual.transform.SetParent(lona.transform, false);
            bloqueVisual.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            bloqueVisual.SetActive(bloqueVisible);
        }

        void ConstruirVisualesHielo()
        {
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) return;

            matCharco = new Material(sh) { name = "MatCharcoHielo", hideFlags = HideFlags.HideAndDontSave };
            matCharco.SetFloat("_Valor", 0.28f);
            matCharco.SetFloat("_Deriva", 0.12f);
            matCharco.SetFloat("_Pigmento", 0);

            matBrilloCharco = new Material(sh) { name = "MatBrilloCharcoHielo", hideFlags = HideFlags.HideAndDontSave };
            matBrilloCharco.SetFloat("_Valor", 0.94f);
            matBrilloCharco.SetFloat("_Deriva", 0.08f);
            matBrilloCharco.SetFloat("_Pigmento", 0);

            matHielo = new Material(sh) { name = "MatBloqueHieloEscondido", hideFlags = HideFlags.HideAndDontSave };
            matHielo.SetFloat("_Valor", 0.95f);
            matHielo.SetFloat("_Pigmento", 0);

            matVaho = new Material(sh) { name = "MatVahoFigura", hideFlags = HideFlags.HideAndDontSave };
            matVaho.SetFloat("_Valor", 0.97f);
            matVaho.SetFloat("_Pigmento", 3);

            // Charco pequeño irregular que asoma por debajo de la lona del hielo (agua oscura con brillo claro).
            charcoVisual = new GameObject("CharcoDeHielo");
            if (contenedorDinamico) charcoVisual.transform.SetParent(contenedorDinamico, false);
            CrearDisco(charcoVisual.transform, "CharcoA", Vector3.zero, new Vector3(0.92f, 0.018f, 0.72f), matCharco);
            CrearDisco(charcoVisual.transform, "CharcoB", new Vector3(0.36f, 0.002f, 0.24f), new Vector3(0.48f, 0.018f, 0.40f), matCharco);
            CrearDisco(charcoVisual.transform, "CharcoC", new Vector3(-0.28f, 0.002f, 0.28f), new Vector3(0.38f, 0.018f, 0.30f), matCharco);
            CrearDisco(charcoVisual.transform, "CharcoBrillo", new Vector3(0.08f, 0.008f, 0.06f), new Vector3(0.42f, 0.012f, 0.26f), matBrilloCharco);
            charcoVisual.SetActive(false);

            // Bloque translúcido de hielo bajo la lona (visible al levantarla).
            bloqueVisual = new GameObject("BloqueHieloBajoLona");
            if (contenedorDinamico) bloqueVisual.transform.SetParent(contenedorDinamico, false);
            var cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.Destroy(cubo.GetComponent<Collider>());
            cubo.transform.SetParent(bloqueVisual.transform, false);
            cubo.transform.localScale = new Vector3(0.62f, 0.44f, 0.50f);
            cubo.transform.localRotation = Quaternion.Euler(2f, 14f, -3f);
            cubo.GetComponent<MeshRenderer>().sharedMaterial = matHielo;
            bloqueVisual.SetActive(false);

            vahoFigura = new Transform[5];
            edadVahoFigura = new float[5];
            velVahoFigura = new Vector3[5];
            for (int i = 0; i < vahoFigura.Length; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                g.name = "VahoFigura_" + i;
                if (contenedorDinamico) g.transform.SetParent(contenedorDinamico, false);
                UnityEngine.Object.Destroy(g.GetComponent<Collider>());
                var mr = g.GetComponent<MeshRenderer>();
                mr.sharedMaterial = matVaho;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                g.SetActive(false);
                vahoFigura[i] = g.transform;
                edadVahoFigura[i] = 99f;
            }
        }

        void ActualizarVahoFigura(float dt, Transform figura, bool emitir)
        {
            if (OpcionesDelJuego.ReducirMovimiento)
            {
                for (int i = 0; i < vahoFigura.Length; i++)
                {
                    if (!vahoFigura[i]) continue;
                    bool mostrarFijo = emitir && figura && i == 0;
                    if (mostrarFijo)
                    {
                        vahoFigura[i].position = figura.position + Vector3.up * 1.58f + figura.forward * 0.34f;
                        vahoFigura[i].localScale = Vector3.one * 0.14f;
                    }
                    if (vahoFigura[i].gameObject.activeSelf != mostrarFijo)
                        vahoFigura[i].gameObject.SetActive(mostrarFijo);
                    edadVahoFigura[i] = 99f;
                }
                return;
            }

            if (emitir && figura)
            {
                relojVahoFigura -= dt;
                if (relojVahoFigura <= 0f)
                {
                    relojVahoFigura = 0.72f;
                    int libre = 0;
                    for (int i = 0; i < edadVahoFigura.Length; i++)
                        if (edadVahoFigura[i] >= 1.15f) { libre = i; break; }
                    edadVahoFigura[libre] = 0f;
                    vahoFigura[libre].position = figura.position + Vector3.up * 1.56f + figura.forward * 0.26f;
                    velVahoFigura[libre] = figura.forward * 0.36f + Vector3.up * 0.35f;
                    vahoFigura[libre].gameObject.SetActive(true);
                }
            }

            for (int i = 0; i < vahoFigura.Length; i++)
            {
                if (!vahoFigura[i] || edadVahoFigura[i] >= 1.15f) continue;
                edadVahoFigura[i] += dt;
                float u = edadVahoFigura[i] / 1.15f;
                if (u >= 1f)
                {
                    vahoFigura[i].gameObject.SetActive(false);
                    continue;
                }
                vahoFigura[i].position += velVahoFigura[i] * dt;
                float esc = Mathf.Sin(u * Mathf.PI) * (0.14f + u * 0.11f);
                vahoFigura[i].localScale = Vector3.one * Mathf.Max(0.01f, esc);
            }
        }

        static void CrearDisco(Transform padre, string nombre, Vector3 pos, Vector3 esc, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = nombre;
            UnityEngine.Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(padre, false);
            g.transform.localPosition = pos;
            g.transform.localScale = esc;
            var mr = g.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
