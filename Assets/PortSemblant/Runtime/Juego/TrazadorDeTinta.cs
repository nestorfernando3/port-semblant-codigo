using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Dibuja en el cuadro el punto de tinta, el trazo vivo nacido del hilo de la figura
    /// y los vínculos del intento actual siempre legibles de extremo a extremo por delante de postes y personas.
    /// </summary>
    public sealed class TrazadorDeTinta : MonoBehaviour
    {
        static readonly int IdImpreso = Shader.PropertyToID("_Impreso");
        static readonly int IdOpacidad = Shader.PropertyToID("_Opacidad");
        static readonly int IdPulso = Shader.PropertyToID("_Pulso");
        static readonly int IdFiloPapel = Shader.PropertyToID("_FiloPapel");
        static readonly int IdPruebaZ = Shader.PropertyToID("_PruebaZ");
        static readonly int IdEstado = Shader.PropertyToID("_Estado");

        readonly List<LineRenderer> lineasVinculo = new();
        readonly List<(Vector3 a, Vector3 b)> cacheSegmentos = new();
        readonly Vector3[] bufferTrazoVivo = new Vector3[24];
        readonly Vector3[] bufferVinculo = new Vector3[18];
        LineRenderer lineaViva;
        Material matViva;
        Material matVinculos;
        Transform puntoTinta;
        MeshRenderer rendererPunto;
        MaterialPropertyBlock bloque;
        Shader shaderLinea;

        bool puntoBloqueAplicado;
        bool ultimoPuntoEnfocado;
        Vector3 ultimaPosPunto;
        bool tienePosPunto;

        bool vivaMatAplicada;
        bool ultimaVivaDebil;
        float ultimoVivaPulso = -1f;

        bool vinculosMatAplicada;
        bool ultimosVinculosDebil;
        float ultimoVinculosPulso = -1f;
        float ultimoVinculosPasoT = -1f;
        bool ultimoVinculosReducir;
        int ultimoVinculosCantidad = -1;

        public bool LineaVivaActiva => lineaViva && lineaViva.enabled;

        void Awake()
        {
            shaderLinea = Shader.Find("PortSemblant/LineaDeVinculo");
            bloque = new MaterialPropertyBlock();
            CrearObjetos();
            OcultarTodo();
        }

        public void OcultarTodo()
        {
            if (lineaViva && lineaViva.enabled) lineaViva.enabled = false;
            if (puntoTinta && puntoTinta.gameObject.activeSelf) puntoTinta.gameObject.SetActive(false);
            for (int i = 0; i < lineasVinculo.Count; i++)
                if (lineasVinculo[i] && lineasVinculo[i].enabled) lineasVinculo[i].enabled = false;
            ultimoVinculosCantidad = 0;
            cacheSegmentos.Clear();
        }

        public void MostrarPuntoDeTinta(Vector3 posMundo, bool enfocado)
        {
            if (!puntoTinta) CrearObjetos();
            if (!puntoTinta.gameObject.activeSelf) puntoTinta.gameObject.SetActive(true);
            if (!tienePosPunto || (posMundo - ultimaPosPunto).sqrMagnitude > 1e-8f)
            {
                puntoTinta.position = posMundo;
                ultimaPosPunto = posMundo;
                tienePosPunto = true;
            }
            if (!puntoBloqueAplicado || enfocado != ultimoPuntoEnfocado)
            {
                puntoTinta.localScale = Vector3.one * (enfocado ? 0.22f : 0.16f);
                bloque.SetFloat(IdEstado, 2f);
                bloque.SetFloat(IdOpacidad, 0.96f);
                bloque.SetFloat(IdPulso, enfocado ? 1f : 0f);
                rendererPunto.SetPropertyBlock(bloque);
                puntoBloqueAplicado = true;
                ultimoPuntoEnfocado = enfocado;
            }
        }

        public void OcultarPuntoDeTinta()
        {
            if (puntoTinta && puntoTinta.gameObject.activeSelf) puntoTinta.gameObject.SetActive(false);
        }

        /// <summary>Dibuja la línea viva que nace del hilo de la figura, pasa por el elemento de origen y llega al punto de tinta.</summary>
        public void ActualizarTrazoVivo(Vector3 origenHilo, Vector3 origenElemento, Vector3 destino, bool debil, float pulso)
        {
            if (!lineaViva) CrearObjetos();
            if (!lineaViva.enabled) lineaViva.enabled = true;
            if (!vivaMatAplicada || debil != ultimaVivaDebil || Mathf.Abs(pulso - ultimoVivaPulso) > 1e-4f)
            {
                lineaViva.widthMultiplier = debil ? 0.080f : 0.068f;
                matViva.SetFloat(IdImpreso, debil ? 1f : 0f);
                matViva.SetFloat(IdPulso, pulso);
                vivaMatAplicada = true;
                ultimaVivaDebil = debil;
                ultimoVivaPulso = pulso;
            }

            const int tramoHilo = 8;
            const int tramoTrazo = 16;
            if (lineaViva.positionCount != tramoHilo + tramoTrazo)
                lineaViva.positionCount = tramoHilo + tramoTrazo;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float pasoT = reducir ? 0f : Mathf.Floor(Time.time * 4f) * 1.13f;
            float ampTemblor = reducir ? 0f : 0.045f;

            for (int i = 0; i < tramoHilo; i++)
            {
                float t = (float)i / tramoHilo;
                Vector3 p = Vector3.Lerp(origenHilo, origenElemento, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * 0.14f;
                bufferTrazoVivo[i] = p;
            }

            float largo = Vector3.Distance(origenElemento, destino);
            for (int i = 0; i < tramoTrazo; i++)
            {
                float t = (float)i / (tramoTrazo - 1);
                Vector3 p = Vector3.Lerp(origenElemento, destino, t);
                if (!debil)
                {
                    float arco = Mathf.Sin(t * Mathf.PI);
                    p.y += arco * Mathf.Min(0.24f, largo * 0.09f);
                    if (ampTemblor > 0f)
                    {
                        float n = (Mathf.PerlinNoise(t * 5.2f + pasoT, 3.1f) - 0.5f) * ampTemblor * arco;
                        p += Vector3.up * n;
                    }
                }
                bufferTrazoVivo[tramoHilo + i] = p;
            }
            lineaViva.SetPositions(bufferTrazoVivo);
        }

        public void OcultarTrazoVivo()
        {
            if (lineaViva && lineaViva.enabled) lineaViva.enabled = false;
        }

        /// <summary>Dibuja los vínculos fijados en el cuadro siempre por delante; si la firmeza es débil se vuelven impresos y rígidos.</summary>
        public void ActualizarVinculos(IReadOnlyList<(Vector3 a, Vector3 b)> segmentos, bool debil, float pulso)
        {
            int necesarios = segmentos?.Count ?? 0;
            if (necesarios > 0 && !matVinculos) CrearMaterialVinculos();
            while (lineasVinculo.Count < necesarios)
                lineasVinculo.Add(CrearLinea("Vinculo_" + lineasVinculo.Count, matVinculos));

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float pasoT = (debil || reducir) ? 0f : Mathf.Floor(Time.time * 4f) * 1.31f;

            if (necesarios > 0 && (!vinculosMatAplicada || debil != ultimosVinculosDebil || Mathf.Abs(pulso - ultimoVinculosPulso) > 1e-4f))
            {
                matVinculos.SetFloat(IdImpreso, debil ? 1f : 0f);
                matVinculos.SetFloat(IdPulso, pulso);
                vinculosMatAplicada = true;
                ultimoVinculosPulso = pulso;
            }

            bool geometriaIgual = necesarios == ultimoVinculosCantidad
                && debil == ultimosVinculosDebil
                && reducir == ultimoVinculosReducir
                && Mathf.Approximately(pasoT, ultimoVinculosPasoT)
                && cacheSegmentos.Count == necesarios;
            if (geometriaIgual)
            {
                for (int i = 0; i < necesarios; i++)
                {
                    if ((segmentos[i].a - cacheSegmentos[i].a).sqrMagnitude > 1e-8f ||
                        (segmentos[i].b - cacheSegmentos[i].b).sqrMagnitude > 1e-8f)
                    {
                        geometriaIgual = false;
                        break;
                    }
                }
            }
            if (geometriaIgual) return;

            ultimosVinculosDebil = debil;
            ultimoVinculosReducir = reducir;
            ultimoVinculosPasoT = pasoT;
            ultimoVinculosCantidad = necesarios;
            cacheSegmentos.Clear();
            float ancho = debil ? 0.084f : 0.068f;
            float ampTemblor = reducir ? 0f : 0.042f;
            const int puntos = 18;
            const float invP = 1f / (puntos - 1);

            for (int i = 0; i < lineasVinculo.Count; i++)
            {
                LineRenderer lr = lineasVinculo[i];
                if (i >= necesarios)
                {
                    if (lr.enabled) lr.enabled = false;
                    continue;
                }

                if (!lr.enabled) lr.enabled = true;
                lr.widthMultiplier = ancho;

                Vector3 pa = segmentos[i].a;
                Vector3 pb = segmentos[i].b;
                cacheSegmentos.Add((pa, pb));
                float dist = Vector3.Distance(pa, pb);
                if (lr.positionCount != puntos) lr.positionCount = puntos;

                for (int k = 0; k < puntos; k++)
                {
                    float t = k * invP;
                    Vector3 p = Vector3.Lerp(pa, pb, t);
                    if (!debil)
                    {
                        float arco = Mathf.Sin(t * Mathf.PI);
                        p.y += arco * Mathf.Min(0.28f, dist * 0.11f);
                        if (ampTemblor > 0f)
                        {
                            float temblor = (Mathf.PerlinNoise(t * 6.0f + pasoT + i * 2.1f, 1.7f) - 0.5f) * ampTemblor * arco;
                            p += Vector3.up * temblor;
                        }
                    }
                    bufferVinculo[k] = p;
                }
                lr.SetPositions(bufferVinculo);
            }
        }

        void CrearMaterialVinculos()
        {
            if (!shaderLinea) shaderLinea = Shader.Find("PortSemblant/LineaDeVinculo");
            matVinculos = new Material(shaderLinea) { hideFlags = HideFlags.DontSave };
            matVinculos.SetFloat(IdOpacidad, 0.98f);
            matVinculos.SetFloat(IdFiloPapel, 1f);
            matVinculos.SetFloat(IdPruebaZ, (float)CompareFunction.Always);
            vinculosMatAplicada = false;
        }

        void CrearObjetos()
        {
            if (!lineaViva)
            {
                if (!shaderLinea) shaderLinea = Shader.Find("PortSemblant/LineaDeVinculo");
                matViva = new Material(shaderLinea) { hideFlags = HideFlags.DontSave };
                matViva.SetFloat(IdOpacidad, 0.98f);
                matViva.SetFloat(IdFiloPapel, 1f);
                matViva.SetFloat(IdPruebaZ, (float)CompareFunction.Always);
                lineaViva = CrearLinea("TrazoVivo", matViva);
                vivaMatAplicada = false;
            }
            if (!puntoTinta)
            {
                var go = new GameObject("PuntoDeTinta");
                go.hideFlags = HideFlags.DontSave;
                go.layer = OclusionCamara.CapaIgnorarRayos;
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = PuntoDeElemento.ObtenerCuadro();
                rendererPunto = go.AddComponent<MeshRenderer>();
                rendererPunto.sharedMaterial = PuntoDeElemento.ObtenerMaterial();
                rendererPunto.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rendererPunto.receiveShadows = false;
                puntoTinta = go.transform;
                puntoBloqueAplicado = false;
            }
        }

        LineRenderer CrearLinea(string nombre, Material material)
        {
            var go = new GameObject(nombre);
            go.hideFlags = HideFlags.DontSave;
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCornerVertices = 4;
            lr.numCapVertices = 4;
            lr.textureMode = LineTextureMode.Stretch;
            lr.sharedMaterial = material;
            return lr;
        }

        void OnDestroy()
        {
            if (matViva) Destroy(matViva);
            if (matVinculos) Destroy(matVinculos);
        }
    }
}
