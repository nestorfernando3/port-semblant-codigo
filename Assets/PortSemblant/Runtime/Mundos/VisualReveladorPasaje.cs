using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Mundos
{
    /// <summary>
    /// Visualiza en El Pasaje la cubeta y mancha de revelador junto al trípode vacío,
    /// las huellas reales irregulares de quien fotografió, las huellas impresas idénticas de la Silueta
    /// y la cámara de cartón impresa al final de la pista falsa. Todo sin MeshCollider ni colisiones
    /// que tapen encuadres.
    /// </summary>
    public sealed class VisualReveladorPasaje : MonoBehaviour
    {
        Transform cubetaYMancha;
        Transform trampaCamaraImpresa;
        readonly List<Transform> huellasReales = new();
        readonly List<Transform> huellasFalsas = new();

        Material matReveladorOscuro;
        Material matReveladorBrillo;
        Material matCubetaMetal;
        Material matImpresoCarmin;
        Material matImpresoCrema;
        Material matImpresoNegro;

        bool construido;
        float tiempoTrampaAbatida;

        public Transform ManchaOrigenTransform => cubetaYMancha;
        public Transform TrampaCamaraTransform => trampaCamaraImpresa;

        void OnDestroy()
        {
            DestruirMat(matReveladorOscuro);
            DestruirMat(matReveladorBrillo);
            DestruirMat(matCubetaMetal);
            DestruirMat(matImpresoCarmin);
            DestruirMat(matImpresoCrema);
            DestruirMat(matImpresoNegro);
        }

        public void ConstruirPara(ConfiguracionPartidaPasaje cfg)
        {
            LimpiarInstancias();
            AsegurarMateriales();
            if (cfg == null) return;

            // 1. Cubeta de cuarto oscuro volcada y charco de revelador junto al trípode vacío.
            cubetaYMancha = new GameObject("ManchaDeRevelador").transform;
            cubetaYMancha.SetParent(transform, false);
            cubetaYMancha.position = new Vector3(cfg.PosicionManchaOrigenXZ.x, 0.02f, cfg.PosicionManchaOrigenXZ.y);

            // Charco orgánico compuesto por tres discos oscuros irregulares (no un círculo geométrico).
            CrearPieza(PrimitiveType.Cylinder, "CharcoBase", cubetaYMancha, new Vector3(0f, 0.015f, 0f), new Vector3(1.18f, 0.014f, 0.92f), 14f, matReveladorOscuro);
            CrearPieza(PrimitiveType.Cylinder, "CharcoLobuloA", cubetaYMancha, new Vector3(0.42f, 0.016f, -0.22f), new Vector3(0.68f, 0.013f, 0.56f), -22f, matReveladorOscuro);
            CrearPieza(PrimitiveType.Cylinder, "CharcoLobuloB", cubetaYMancha, new Vector3(-0.34f, 0.018f, 0.28f), new Vector3(0.52f, 0.012f, 0.44f), 32f, matReveladorBrillo);
            // Cubeta de latón/hierro volcada derramando el líquido.
            Transform cubeta = CrearPieza(PrimitiveType.Cube, "CubetaRevelador", cubetaYMancha, new Vector3(-0.52f, 0.14f, 0.24f), new Vector3(0.46f, 0.14f, 0.34f), 26f, matCubetaMetal);
            cubeta.localRotation = Quaternion.Euler(14f, 26f, -18f);

            // 2. Huellas reales de quien fotografió: paso humano con gota irregular al costado.
            for (int i = 0; i < cfg.HuellasReales.Length; i++)
            {
                HuellaReveladorDato h = cfg.HuellasReales[i];
                Transform raiz = new GameObject("HuellaReveladorReal_" + i).transform;
                raiz.SetParent(transform, false);
                raiz.SetPositionAndRotation(
                    new Vector3(h.PosicionXZ.x, 0.024f, h.PosicionXZ.y),
                    Quaternion.Euler(0f, h.AnguloGrados, 0f));

                float s = h.Escala;
                // Pisada de suela + tacón separados y gota suelta irregular.
                CrearPieza(PrimitiveType.Cylinder, "Planta", raiz, new Vector3(0f, 0.008f, 0.10f * s), new Vector3(0.24f * s, 0.010f, 0.36f * s), 0f, matReveladorOscuro);
                CrearPieza(PrimitiveType.Cylinder, "Tacon", raiz, new Vector3(0.02f * s, 0.008f, -0.14f * s), new Vector3(0.18f * s, 0.010f, 0.18f * s), 0f, matReveladorOscuro);
                float ladoGota = (i % 2 == 0) ? 0.22f : -0.20f;
                CrearPieza(PrimitiveType.Cylinder, "Gota", raiz, new Vector3(ladoGota * s, 0.009f, 0.04f * s), new Vector3(0.12f * s, 0.009f, 0.11f * s), 0f, matReveladorBrillo);

                raiz.gameObject.SetActive(false);
                huellasReales.Add(raiz);
            }

            // 3. Huellas impresas de la Silueta: sellos planos rigurosamente idénticos en tinta de catálogo.
            for (int i = 0; i < cfg.HuellasImpresasSilueta.Length; i++)
            {
                HuellaReveladorDato h = cfg.HuellasImpresasSilueta[i];
                Transform raiz = new GameObject("HuellaReveladorImpresa_" + i).transform;
                raiz.SetParent(transform, false);
                raiz.SetPositionAndRotation(
                    new Vector3(h.PosicionXZ.x, 0.022f, h.PosicionXZ.y),
                    Quaternion.Euler(0f, h.AnguloGrados, 0f));

                CrearPieza(PrimitiveType.Cube, "SelloRect", raiz, new Vector3(0f, 0.008f, 0f), new Vector3(0.32f, 0.012f, 0.44f), 0f, matImpresoCarmin);
                CrearPieza(PrimitiveType.Cube, "SelloBorde", raiz, new Vector3(0f, 0.014f, 0f), new Vector3(0.22f, 0.008f, 0.32f), 0f, matImpresoNegro);

                raiz.gameObject.SetActive(false);
                huellasFalsas.Add(raiz);
            }

            // 4. Cámara de cartón impresa plana al final del rastro falso de la Silueta (escena explicativa).
            trampaCamaraImpresa = new GameObject("TrampaCamaraImpresa").transform;
            trampaCamaraImpresa.SetParent(transform, false);
            trampaCamaraImpresa.position = new Vector3(cfg.PosicionTrampaSiluetaXZ.x, 0f, cfg.PosicionTrampaSiluetaXZ.y);
            CrearPieza(PrimitiveType.Cube, "CartonSiluetaCamara", trampaCamaraImpresa, new Vector3(0f, 0.85f, 0f), new Vector3(0.84f, 1.50f, 0.045f), 0f, matImpresoCrema);
            CrearPieza(PrimitiveType.Cube, "BandaCartonCarmin", trampaCamaraImpresa, new Vector3(0f, 1.24f, 0.028f), new Vector3(0.70f, 0.24f, 0.02f), 0f, matImpresoCarmin);
            CrearPieza(PrimitiveType.Cylinder, "ObjetivoImpreso", trampaCamaraImpresa, new Vector3(0f, 0.92f, 0.032f), new Vector3(0.34f, 0.02f, 0.34f), 0f, matImpresoNegro)
                .localRotation = Quaternion.Euler(90f, 0f, 0f);
            trampaCamaraImpresa.gameObject.SetActive(false);
            tiempoTrampaAbatida = 0f;
            construido = true;
        }

        bool huellasActivasPrevias = true;
        bool trampaAbatidaCompleta;

        public void Actualizar(RastroReveladorPasaje rastro, bool mostrarManchaOrigen, float dt)
        {
            if (!construido || rastro == null) return;

            bool mostrarCubeta = mostrarManchaOrigen && !rastro.FotografoEnTripode;
            if (cubetaYMancha && cubetaYMancha.gameObject.activeSelf != mostrarCubeta)
                cubetaYMancha.gameObject.SetActive(mostrarCubeta);

            if (rastro.TieneReveladorEnLinea || huellasActivasPrevias)
            {
                bool algunaActiva = false;
                for (int i = 0; i < huellasReales.Count; i++)
                {
                    float vis = rastro.CalcularVisibilidadHuellaReal(i);
                    bool activa = vis > 0.03f;
                    Transform t = huellasReales[i];
                    if (!t) continue;
                    if (t.gameObject.activeSelf != activa) t.gameObject.SetActive(activa);
                    if (activa)
                    {
                        algunaActiva = true;
                        float s = Mathf.Lerp(0.45f, 1.0f, vis);
                        t.localScale = new Vector3(s, 1f, s);
                    }
                }

                for (int i = 0; i < huellasFalsas.Count; i++)
                {
                    float vis = rastro.CalcularVisibilidadHuellaFalsa(i);
                    bool activa = vis > 0.03f;
                    Transform t = huellasFalsas[i];
                    if (!t) continue;
                    if (t.gameObject.activeSelf != activa) t.gameObject.SetActive(activa);
                    if (activa)
                    {
                        algunaActiva = true;
                        float s = Mathf.Lerp(0.55f, 1.0f, vis);
                        t.localScale = new Vector3(s, 1f, s);
                    }
                }
                huellasActivasPrevias = algunaActiva;
            }

            if (trampaCamaraImpresa)
            {
                bool mostrarTrampa = mostrarCubeta && (rastro.TieneReveladorEnLinea || rastro.TrampaDescubierta);
                if (trampaCamaraImpresa.gameObject.activeSelf != mostrarTrampa)
                    trampaCamaraImpresa.gameObject.SetActive(mostrarTrampa);
                if (mostrarTrampa && rastro.TrampaDescubierta)
                {
                    if (!trampaAbatidaCompleta || tiempoTrampaAbatida < 1f)
                    {
                        tiempoTrampaAbatida = Mathf.Min(1f, tiempoTrampaAbatida + dt * 3.5f);
                        // Al descubrir que era un cartón plano impreso, el cartón se cae de plano al suelo.
                        trampaCamaraImpresa.localRotation = Quaternion.Euler(Mathf.SmoothStep(0f, 82f, tiempoTrampaAbatida), 0f, 0f);
                        trampaAbatidaCompleta = tiempoTrampaAbatida >= 1f;
                    }
                }
                else if (mostrarTrampa)
                {
                    if (trampaAbatidaCompleta || tiempoTrampaAbatida > 0f)
                    {
                        trampaAbatidaCompleta = false;
                        trampaCamaraImpresa.localRotation = Quaternion.identity;
                    }
                }
            }
        }

        void LimpiarInstancias()
        {
            if (cubetaYMancha) Destroy(cubetaYMancha.gameObject);
            if (trampaCamaraImpresa) Destroy(trampaCamaraImpresa.gameObject);
            for (int i = 0; i < huellasReales.Count; i++)
                if (huellasReales[i]) Destroy(huellasReales[i].gameObject);
            for (int i = 0; i < huellasFalsas.Count; i++)
                if (huellasFalsas[i]) Destroy(huellasFalsas[i].gameObject);
            huellasReales.Clear();
            huellasFalsas.Clear();
            cubetaYMancha = null;
            trampaCamaraImpresa = null;
        }

        void AsegurarMateriales()
        {
            if (matReveladorOscuro) return;
            Shader shGris = Shader.Find("PortSemblant/Grisalla") ?? Shader.Find("Sprites/Default");
            Shader shImpreso = Shader.Find("PortSemblant/Impreso") ?? Shader.Find("Sprites/Default");

            matReveladorOscuro = CrearGrisalla(shGris, "MatReveladorOscuro", 0.08f, new Color(0.08f, 0.11f, 0.16f, 0.96f));
            matReveladorBrillo = CrearGrisalla(shGris, "MatReveladorBrillo", 0.24f, new Color(0.18f, 0.24f, 0.34f, 0.92f));
            matCubetaMetal = CrearGrisalla(shGris, "MatCubetaRevelador", 0.36f, new Color(0.32f, 0.34f, 0.38f, 0.92f));

            matImpresoCarmin = CrearImpreso(shImpreso, "MatHuellaSiluetaCarmin", PaletaImpresa.Carmin);
            matImpresoCrema = CrearImpreso(shImpreso, "MatTrampaSiluetaCrema", PaletaImpresa.Crema);
            matImpresoNegro = CrearImpreso(shImpreso, "MatHuellaSiluetaNegro", PaletaImpresa.Negro);
        }

        static Transform CrearPieza(
            PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 esc, float yaw, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            Collider col = go.GetComponent<Collider>();
            if (col) Destroy(col);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = esc;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        static Material CrearGrisalla(Shader sh, string nombre, float valor, Color propio)
        {
            var m = new Material(sh) { name = nombre };
            if (m.HasProperty("_Valor")) m.SetFloat("_Valor", valor);
            if (m.HasProperty("_Propio")) m.SetColor("_Propio", propio);
            if (m.HasProperty("_Color")) m.SetColor("_Color", propio);
            return m;
        }

        static Material CrearImpreso(Shader sh, string nombre, Color color)
        {
            var m = new Material(sh) { name = nombre };
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            return m;
        }

        static void DestruirMat(Material m)
        {
            if (m) Destroy(m);
        }
    }
}
