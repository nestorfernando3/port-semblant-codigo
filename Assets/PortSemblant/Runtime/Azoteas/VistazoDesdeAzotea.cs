using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using PortSemblant.Mercado;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Azoteas
{
    /// <summary>
    /// Gestiona la observación real desde los pretiles de las azoteas del Mercado:
    /// 1. Prueba real de línea de visión (colliders + cubiertas inclinadas <c>Mercado_Cubierta</c> sin collider).
    /// 2. Señales ciertas y físicas en el escondite real de la partida: el dibujo del pescado tendido/salto
    ///    sobre la cara superior del toldo ganador, vaho frío sobre la lona del hielo y salpicaduras en el balde activo.
    ///    No añade luces por píxel ni alcances especiales.
    /// </summary>
    public sealed class VistazoDesdeAzotea : MonoBehaviour
    {
        // Geometría exacta de Mercado_Cubierta (Tools/blender/mercado.py):
        // x local en [-3.90, +3.90], z local en [-3.00, +3.00], y(x) = 0.36 + 1.78 * (x + 3.90) / 7.80.
        const float CubiertaMinX = -3.90f;
        const float CubiertaMaxX = 3.90f;
        const float CubiertaMinZ = -3.00f;
        const float CubiertaMaxZ = 3.00f;
        const float CubiertaYAl = 0.36f;
        const float CubiertaYAlto = 2.14f;
        // Más allá de 36,5 m detrás de la estructura de hierro de la nave no hay lectura visual útil desde el pretil.
        public const float DistanciaMaximaVisionUtil = 36.5f;

        readonly List<Transform> cubiertas = new(16);
        readonly Vector3[] bufferPuntosVista = new Vector3[9];
        readonly Vector3[] bufferDesplazamientos = new Vector3[4];
        readonly RaycastHit[] bufferRayos = new RaycastHit[64];
        bool cubiertasBuscadas;

        // Visuales sobre los escondites reales (sin modificar las escenas ni construir nada falso).
        GameObject pezSobreToldoTendido;
        Material matPezTendido;
        GameObject pezSobreToldoSalto;
        Material matPezSalto;

        Transform raizVahoLona;
        Transform[] bolitasVahoLona = Array.Empty<Transform>();
        Material matVahoLona;

        Transform raizSalpicaduraBalde;
        Transform[] gotasBalde = Array.Empty<Transform>();
        Material matGotaBalde;

        float reloj;

        public GameObject PezSobreToldoTendido => pezSobreToldoTendido;
        public GameObject PezSobreToldoSalto => pezSobreToldoSalto;
        public bool VahoSobreLonaVisible => raizVahoLona && raizVahoLona.gameObject.activeSelf;
        public bool SalpicaduraBaldeVisible => raizSalpicaduraBalde && raizSalpicaduraBalde.gameObject.activeSelf;

        void OnDestroy()
        {
            if (pezSobreToldoTendido) Destroy(pezSobreToldoTendido);
            if (matPezTendido) Destroy(matPezTendido);
            if (pezSobreToldoSalto) Destroy(pezSobreToldoSalto);
            if (matPezSalto) Destroy(matPezSalto);
            if (raizVahoLona) Destroy(raizVahoLona.gameObject);
            if (matVahoLona) Destroy(matVahoLona);
            if (raizSalpicaduraBalde) Destroy(raizSalpicaduraBalde.gameObject);
            if (matGotaBalde) Destroy(matGotaBalde);
        }

        public void AsegurarCubiertas()
        {
            if (cubiertasBuscadas) return;
            cubiertasBuscadas = true;
            cubiertas.Clear();

            UnityEngine.SceneManagement.Scene escena = gameObject.scene;
            if (escena.IsValid() && escena.isLoaded)
            {
                GameObject[] raices = escena.GetRootGameObjects();
                for (int r = 0; r < raices.Length; r++)
                {
                    if (!raices[r]) continue;
                    Transform[] hijos = raices[r].GetComponentsInChildren<Transform>(false);
                    for (int i = 0; i < hijos.Length; i++)
                    {
                        Transform t = hijos[i];
                        if (t && t.name.StartsWith("Mercado_Cubierta", StringComparison.Ordinal))
                            cubiertas.Add(t);
                    }
                }
            }
            if (cubiertas.Count > 0) return;

            Transform[] todos = FindObjectsByType<Transform>(FindObjectsSortMode.None);
            for (int i = 0; i < todos.Length; i++)
            {
                Transform t = todos[i];
                if (t && t.name.StartsWith("Mercado_Cubierta", StringComparison.Ordinal))
                    cubiertas.Add(t);
            }
        }

        /// <summary>Actualiza las señales físicas sobre los escondites reales según el estado vivo del Mercado.</summary>
        public void ActualizarVisualesEscondites(JuegoDelMercado mercado, float dt)
        {
            if (!mercado || !mercado.Listo || mercado.ModoSoloTirarSinDibujos)
            {
                OcultarTodos();
                return;
            }

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            if (!reducir) reloj += dt;

            ActualizarPecesSobreToldos(mercado.Busquedas.Toldos, reducir);
            ActualizarVahoSobreLona(mercado.Busquedas.Hielo, reducir);
            ActualizarSalpicaduraSobreBalde(mercado.Busquedas.PescadoAgua, reducir);
        }

        public void OcultarTodos()
        {
            if (pezSobreToldoTendido && pezSobreToldoTendido.activeSelf) pezSobreToldoTendido.SetActive(false);
            if (pezSobreToldoSalto && pezSobreToldoSalto.activeSelf) pezSobreToldoSalto.SetActive(false);
            if (raizVahoLona && raizVahoLona.gameObject.activeSelf) raizVahoLona.gameObject.SetActive(false);
            if (raizSalpicaduraBalde && raizSalpicaduraBalde.gameObject.activeSelf) raizSalpicaduraBalde.gameObject.SetActive(false);
        }

        /// <summary>
        /// Comprueba con rayos reales si existe línea de visión libre desde el pretil de <paramref name="azotea"/>
        /// hasta <paramref name="destinoMundo"/>, considerando tanto colliders físicos como los planos opacos
        /// de las cubiertas inclinadas <c>Mercado_Cubierta</c>.
        /// </summary>
        public bool TieneLineaDeVisionReal(
            RefugioAzotea azotea,
            Vector3 destinoMundo,
            Transform raizObjetivo,
            out float mejorDistancia,
            out string bloqueador)
        {
            mejorDistancia = float.MaxValue;
            bloqueador = "ninguno";
            if (!azotea) return false;

            RellenarPuntosVistaAzotea(azotea.transform.position);
            return TieneLineaDeVisionRealDesdePuntosInterno(
                bufferPuntosVista, azotea.transform, destinoMundo, raizObjetivo, resolverBloqueador: true,
                out mejorDistancia, out bloqueador);
        }

        /// <summary>
        /// Comprueba con el mismo haz real (colliders físicos + planos opacos <c>Mercado_Cubierta</c>)
        /// si existe línea de visión libre desde cualquiera de los puntos elevados en <paramref name="puntosVista"/>
        /// (azotea o pasarela de hierro) hasta <paramref name="destinoMundo"/>.
        /// </summary>
        public bool TieneLineaDeVisionRealDesdePuntos(
            Vector3[] puntosVista,
            Transform raizObservador,
            Vector3 destinoMundo,
            Transform raizObjetivo,
            out float mejorDistancia,
            out string bloqueador)
        {
            return TieneLineaDeVisionRealDesdePuntosInterno(
                puntosVista, raizObservador, destinoMundo, raizObjetivo, resolverBloqueador: true,
                out mejorDistancia, out bloqueador);
        }

        bool TieneLineaDeVisionRealSinNombre(RefugioAzotea azotea, Vector3 destinoMundo, Transform raizObjetivo)
        {
            if (!azotea) return false;
            RellenarPuntosVistaAzotea(azotea.transform.position);
            return TieneLineaDeVisionRealDesdePuntosInterno(
                bufferPuntosVista, azotea.transform, destinoMundo, raizObjetivo, resolverBloqueador: false,
                out _, out _);
        }

        void RellenarPuntosVistaAzotea(Vector3 c)
        {
            // Puntos reales a lo largo del pretil este y esquina sur-este (altura de ojo y cámara libre asomada).
            bufferPuntosVista[0] = c + new Vector3(2.35f, 1.68f, -2.75f);
            bufferPuntosVista[1] = c + new Vector3(2.35f, 1.62f, -2.00f);
            bufferPuntosVista[2] = c + new Vector3(2.35f, 1.62f, -1.00f);
            bufferPuntosVista[3] = c + new Vector3(2.35f, 1.62f,  0.00f);
            bufferPuntosVista[4] = c + new Vector3(2.35f, 1.62f,  1.20f);
            bufferPuntosVista[5] = c + new Vector3(2.35f, 1.62f,  2.40f);
            bufferPuntosVista[6] = c + new Vector3(2.15f, 2.35f, -2.65f);
            bufferPuntosVista[7] = c + new Vector3(2.10f, 2.35f,  0.00f);
            bufferPuntosVista[8] = c + new Vector3(2.10f, 2.35f,  2.00f);
        }

        bool TieneLineaDeVisionRealDesdePuntosInterno(
            Vector3[] puntosVista,
            Transform raizObservador,
            Vector3 destinoMundo,
            Transform raizObjetivo,
            bool resolverBloqueador,
            out float mejorDistancia,
            out string bloqueador)
        {
            AsegurarCubiertas();
            mejorDistancia = float.MaxValue;
            bloqueador = resolverBloqueador ? "ninguno" : string.Empty;
            if (puntosVista == null || puntosVista.Length == 0) return false;

            for (int i = 0; i < puntosVista.Length; i++)
            {
                Vector3 origen = puntosVista[i];
                float dist = Vector3.Distance(origen, destinoMundo);

                if (dist > DistanciaMaximaVisionUtil)
                {
                    if (dist < mejorDistancia)
                    {
                        mejorDistancia = dist;
                        if (resolverBloqueador) bloqueador = "fuera de alcance visual (>36.5m)";
                    }
                    continue;
                }

                if (HazVisualLibre(origen, destinoMundo, raizObservador, raizObjetivo, resolverBloqueador, out string hit))
                {
                    mejorDistancia = dist;
                    bloqueador = string.Empty;
                    return true;
                }

                if (dist < mejorDistancia)
                {
                    mejorDistancia = dist;
                    if (resolverBloqueador) bloqueador = hit;
                }
            }

            return false;
        }

        /// <summary>Construye la foto instantánea del Mercado y de las líneas de visión reales desde una azotea.</summary>
        public FotoMercadoAzotea ConstruirFoto(JuegoDelMercado mercado, RefugioAzotea azotea)
        {
            EstadoProgresoMercado prog = mercado.EstadoProgreso;
            GestorBusquedasMercado busq = mercado.Busquedas;

            int idxGav = busq.Gaviota != null ? busq.Gaviota.IndiceGanador : 0;
            int idxSar = busq.Sarten != null ? busq.Sarten.IndiceGanador : 0;
            int idxLon = busq.Hielo != null ? busq.Hielo.IndiceGanador : 0;
            int idxBal = busq.PescadoAgua != null ? busq.PescadoAgua.BaldeActualDelPez : 0;
            int idxTol = 0;
            if (busq.Toldos != null)
                idxTol = !busq.Toldos.TendidoEncontrado ? busq.Toldos.IndiceTendido : busq.Toldos.IndiceSalto;

            bool gavRes = prog.UmbralHecho || (busq.Gaviota != null && busq.Gaviota.Encontrada);
            bool sarRes = prog.FritoHecho || (busq.Sarten != null && busq.Sarten.Encontrada);
            bool hieRes = prog.HieloHecho || (busq.Hielo != null && busq.Hielo.Encontrada);
            bool aguRes = prog.VivoHecho || (busq.PescadoAgua != null && busq.PescadoAgua.Encontrada);
            bool tolRes = prog.SecoHecho || (busq.Toldos != null && busq.Toldos.Encontrada);

            bool veGav = false;
            if (!gavRes && busq.Gaviota != null && busq.Gaviota.GaviotaDePapel)
                veGav = TieneLineaDeVisionRealSinNombre(azotea, busq.Gaviota.PosicionDelEscondite, busq.Gaviota.GaviotaDePapel.transform);

            bool veSar = false;
            if (!sarRes && busq.Sarten != null && busq.Sarten.SartenMuda)
                veSar = TieneLineaDeVisionRealSinNombre(azotea, busq.Sarten.PosicionDelEscondite, busq.Sarten.SartenMuda.transform);

            bool veLon = false;
            if (!hieRes && busq.Hielo != null && busq.Hielo.LonaDelHielo)
            {
                // Se comprueba la nube de vaho real (y + 2,35 m) que sube sobre la lona del hielo.
                Vector3 posVaho = busq.Hielo.LonaDelHielo.transform.position + Vector3.up * 2.35f;
                veLon = TieneLineaDeVisionRealSinNombre(azotea, posVaho, busq.Hielo.LonaDelHielo.transform);
            }

            bool veBal = false;
            if (!aguRes && busq.PescadoAgua != null && busq.PescadoAgua.Baldes.Count > 0)
            {
                CosaTirable b = busq.PescadoAgua.Baldes[Mathf.Clamp(idxBal, 0, busq.PescadoAgua.Baldes.Count - 1)];
                if (b)
                    veBal = TieneLineaDeVisionRealSinNombre(azotea, b.transform.position + Vector3.up * 1.35f, b.transform);
            }

            bool veTol = false;
            if (!tolRes && busq.Toldos != null && busq.Toldos.Toldos.Count > 0)
            {
                CosaTirable t = busq.Toldos.Toldos[Mathf.Clamp(idxTol, 0, busq.Toldos.Toldos.Count - 1)];
                if (t)
                    veTol = TieneLineaDeVisionRealSinNombre(azotea, t.transform.position + Vector3.up * 3.42f, t.transform);
            }

            string ultimaAyuda = mercado.SelectorAyuda != null
                ? (!string.IsNullOrEmpty(mercado.SelectorAyuda.UltimoIdEnConversacion)
                    ? mercado.SelectorAyuda.UltimoIdEnConversacion
                    : mercado.SelectorAyuda.UltimoIdAyudaGlobal)
                : string.Empty;

            return new FotoMercadoAzotea
            {
                Semilla = busq.SemillaActual,
                Progreso = prog,
                GaviotaActiva = busq.Gaviota != null && busq.Gaviota.Activa,
                GaviotaResuelta = gavRes,
                IndiceGaviota = idxGav,
                VeGaviota = veGav,
                SartenActiva = busq.Sarten != null && busq.Sarten.Activa,
                SartenResuelta = sarRes,
                IndiceSarten = idxSar,
                VeSarten = veSar,
                HieloActiva = busq.Hielo != null && busq.Hielo.Activa,
                HieloResuelta = hieRes,
                IndiceLona = idxLon,
                VeLona = veLon,
                AguaActiva = busq.PescadoAgua != null && busq.PescadoAgua.Activa,
                AguaResuelta = aguRes,
                IndiceBalde = idxBal,
                VeBalde = veBal,
                ToldosActiva = busq.Toldos != null && busq.Toldos.Activa,
                ToldosResuelta = tolRes,
                IndiceToldo = idxTol,
                VeToldo = veTol,
                UltimoIdAyudaCalle = ultimaAyuda,
            };
        }

        /// <summary>Mide la distancia real más corta (horizontal y 3D) desde la azotea o su camino de tinta hasta un objetivo.</summary>
        public static void MedirDistanciaDesdeAzoteaYCamino(
            RefugioAzotea azotea,
            Vector3 objetivoMundo,
            out float distMinAzoteaXZ,
            out float distMinAzotea3D,
            out float distMinCaminoXZ,
            out float distMinCamino3D)
        {
            distMinAzoteaXZ = float.MaxValue;
            distMinAzotea3D = float.MaxValue;
            distMinCaminoXZ = float.MaxValue;
            distMinCamino3D = float.MaxValue;
            if (!azotea) return;

            Vector3 c = azotea.transform.position;
            Vector3[] bordeAzotea =
            {
                c + new Vector3(2.40f, 0.05f, -3.0f),
                c + new Vector3(2.40f, 0.05f,  0.0f),
                c + new Vector3(2.40f, 0.05f,  3.0f),
                c + new Vector3(-2.40f, 0.05f, 0.0f),
            };

            for (int i = 0; i < bordeAzotea.Length; i++)
            {
                float d3 = Vector3.Distance(bordeAzotea[i], objetivoMundo);
                float dxz = Vector2.Distance(new Vector2(bordeAzotea[i].x, bordeAzotea[i].z), new Vector2(objetivoMundo.x, objetivoMundo.z));
                if (d3 < distMinAzotea3D) distMinAzotea3D = d3;
                if (dxz < distMinAzoteaXZ) distMinAzoteaXZ = dxz;
            }

            if (azotea.Camino != null)
            {
                IReadOnlyList<Transform> pts = azotea.Camino.Puntos;
                for (int i = 0; i < pts.Count; i++)
                {
                    if (!pts[i]) continue;
                    Vector3 p = pts[i].position;
                    float d3 = Vector3.Distance(p, objetivoMundo);
                    float dxz = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(objetivoMundo.x, objetivoMundo.z));
                    if (d3 < distMinCamino3D) distMinCamino3D = d3;
                    if (dxz < distMinCaminoXZ) distMinCaminoXZ = dxz;
                }
            }
        }

        // ---- Raycast real (física + cubiertas inclinadas sin collider, en haz para no fingir por rendijas) ----

        bool HazVisualLibre(
            Vector3 origen,
            Vector3 destino,
            Transform raizAzotea,
            Transform raizObjetivo,
            bool resolverBloqueador,
            out string bloqueador)
        {
            if (!RayoVisualLibre(origen, destino, raizAzotea, raizObjetivo, resolverBloqueador, out bloqueador))
                return false;

            Vector3 dir = (destino - origen).normalized;
            Vector3 lat = Vector3.Cross(Vector3.up, dir);
            if (lat.sqrMagnitude < 0.001f) lat = Vector3.right;
            else lat.Normalize();

            const float radio = 0.24f;
            bufferDesplazamientos[0] = lat * radio;
            bufferDesplazamientos[1] = -lat * radio;
            bufferDesplazamientos[2] = Vector3.up * radio;
            bufferDesplazamientos[3] = Vector3.down * (radio * 0.6f);

            int libres = 0;
            string primerBloq = string.Empty;
            for (int i = 0; i < bufferDesplazamientos.Length; i++)
            {
                if (RayoVisualLibre(origen, destino + bufferDesplazamientos[i], raizAzotea, raizObjetivo, resolverBloqueador, out string b))
                {
                    libres++;
                    if (libres >= 2) return true;
                }
                else if (resolverBloqueador && string.IsNullOrEmpty(primerBloq))
                {
                    primerBloq = b;
                }

                int restantes = bufferDesplazamientos.Length - 1 - i;
                if (libres + restantes < 2) break;
            }

            if (resolverBloqueador)
                bloqueador = string.IsNullOrEmpty(primerBloq) ? "celosia" : primerBloq;
            return false;
        }

        bool RayoVisualLibre(
            Vector3 origen,
            Vector3 destino,
            Transform raizAzotea,
            Transform raizObjetivo,
            bool resolverBloqueador,
            out string bloqueador)
        {
            bloqueador = string.Empty;
            Vector3 delta = destino - origen;
            float dist = delta.magnitude;
            if (dist < 0.05f) return true;
            Vector3 dir = delta / dist;

            // 1. Comprueba intersección exacta con los planos opacos de Mercado_Cubierta (sin collider).
            for (int i = 0; i < cubiertas.Count; i++)
            {
                Transform cub = cubiertas[i];
                if (!cub || !cub.gameObject.activeInHierarchy) continue;
                if (RayoCortaCubierta(cub, origen, destino))
                {
                    if (resolverBloqueador) bloqueador = cub.name;
                    return false;
                }
            }

            // 2. Comprueba colliders físicos de la escena sin alocar arrays ni ordenar.
            int numHits = Physics.RaycastNonAlloc(
                origen, dir, bufferRayos, dist - 0.14f, OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore);
            Transform bloqueadorMasCercano = null;
            float minDist = float.PositiveInfinity;

            for (int i = 0; i < numHits; i++)
            {
                Collider col = bufferRayos[i].collider;
                if (!col || !col.enabled || col.isTrigger) continue;
                Transform t = col.transform;
                if (raizObjetivo && (t == raizObjetivo || t.IsChildOf(raizObjetivo))) continue;
                if (t.GetComponentInParent<FiguraEterea>() != null) continue;
                // Al asomarse al borde del propio pretil, se ignora el canto inmediato (< 0,95 m).
                if (raizAzotea && t.IsChildOf(raizAzotea) && bufferRayos[i].distance < 0.95f) continue;

                if (!resolverBloqueador) return false;
                if (bufferRayos[i].distance < minDist)
                {
                    minDist = bufferRayos[i].distance;
                    bloqueadorMasCercano = t;
                }
            }

            if (bloqueadorMasCercano != null)
            {
                bloqueador = bloqueadorMasCercano.parent
                    ? $"{bloqueadorMasCercano.parent.name}/{bloqueadorMasCercano.name}"
                    : bloqueadorMasCercano.name;
                return false;
            }

            return true;
        }

        static bool RayoCortaCubierta(Transform cub, Vector3 origenMundo, Vector3 destinoMundo)
        {
            Vector3 p0 = cub.InverseTransformPoint(origenMundo);
            Vector3 p1 = cub.InverseTransformPoint(destinoMundo);
            Vector3 d = p1 - p0;

            // Plano inclinado: y = CubiertaYAl + m * (x - CubiertaMinX), con m = (2.14 - 0.36) / 7.80.
            const float m = (CubiertaYAlto - CubiertaYAl) / (CubiertaMaxX - CubiertaMinX);
            const float b = CubiertaYAl - m * CubiertaMinX;

            float denom = d.y - m * d.x;
            if (Mathf.Abs(denom) < 0.0001f) return false;

            float t = (m * p0.x + b - p0.y) / denom;
            if (t <= 0.002f || t >= 0.998f) return false;

            float x = p0.x + t * d.x;
            float z = p0.z + t * d.z;
            return x >= CubiertaMinX && x <= CubiertaMaxX && z >= CubiertaMinZ && z <= CubiertaMaxZ;
        }

        // ---- Señales físicas reales sobre los escondites ----

        void ActualizarPecesSobreToldos(BusquedaToldos toldos, bool reducir)
        {
            if (toldos == null || !toldos.Activa || toldos.Toldos.Count == 0)
            {
                if (pezSobreToldoTendido && pezSobreToldoTendido.activeSelf) pezSobreToldoTendido.SetActive(false);
                if (pezSobreToldoSalto && pezSobreToldoSalto.activeSelf) pezSobreToldoSalto.SetActive(false);
                return;
            }

            // Pez tendido encima del toldo ganador de pescado-tendido: hoja tendida sobre la lona con brisa leve.
            bool mostrarTendido = !toldos.TendidoEncontrado && toldos.IndiceTendido >= 0 && toldos.IndiceTendido < toldos.Toldos.Count;
            if (mostrarTendido)
            {
                CosaTirable t = toldos.Toldos[toldos.IndiceTendido];
                if (t)
                {
                    AsegurarPezSobreToldo(ref pezSobreToldoTendido, ref matPezTendido, "PezTendidoSobreToldo", "pescado-tendido");
                    float brisa = reducir ? 0f : Mathf.Sin(reloj * 1.65f) * 1.4f;
                    ColocarPezSobreToldo(pezSobreToldoTendido, t, new Vector3(0.32f, 0.11f, -0.06f), 11f + brisa, 94.2f - brisa * 0.6f);
                }
            }
            else if (pezSobreToldoTendido && pezSobreToldoTendido.activeSelf)
            {
                pezSobreToldoTendido.SetActive(false);
            }

            // Pez que salta encima del toldo ganador de pez-salto: coleo periódico legible desde arriba (quieto si reducir).
            bool mostrarSalto = !toldos.SaltoEncontrado && toldos.IndiceSalto >= 0 && toldos.IndiceSalto < toldos.Toldos.Count;
            if (mostrarSalto)
            {
                CosaTirable t = toldos.Toldos[toldos.IndiceSalto];
                if (t)
                {
                    AsegurarPezSobreToldo(ref pezSobreToldoSalto, ref matPezSalto, "PezSaltoSobreToldo", "pez-salto");
                    float ciclo = reducir ? 0f : Mathf.Repeat(reloj * 0.58f, 1f);
                    float impulso = (!reducir && ciclo < 0.38f) ? Mathf.Sin((ciclo / 0.38f) * Mathf.PI) : 0f;
                    float saltoY = impulso * 0.11f;
                    float coleo = reducir ? 0f : Mathf.Sin(reloj * 6.8f) * 4.5f * impulso;
                    ColocarPezSobreToldo(pezSobreToldoSalto, t, new Vector3(-0.26f, 0.145f + saltoY, 0.08f), -14f + coleo, 94.2f - impulso * 9f);
                }
            }
            else if (pezSobreToldoSalto && pezSobreToldoSalto.activeSelf)
            {
                pezSobreToldoSalto.SetActive(false);
            }
        }

        void AsegurarPezSobreToldo(ref GameObject quad, ref Material mat, string nombre, string icono)
        {
            if (quad) return;
            Shader sh = Shader.Find("PortSemblant/DibujoPapel") ?? Shader.Find("Sprites/Default");
            mat = new Material(sh) { name = "Mat_" + nombre, hideFlags = HideFlags.HideAndDontSave };
            mat.mainTexture = DibujoSueltoMercado.ObtenerTexturaIcono(icono);
            if (mat.HasProperty("_Opacidad")) mat.SetFloat("_Opacidad", 0.99f);
            if (mat.HasProperty("_Foco")) mat.SetFloat("_Foco", 0.24f);
            if (mat.HasProperty("_HaloAlcance")) mat.SetFloat("_HaloAlcance", 0.38f);

            quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = nombre;
            Destroy(quad.GetComponent<Collider>());
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            quad.SetActive(false);
        }

        static void ColocarPezSobreToldo(GameObject quad, CosaTirable toldo, Vector3 offsetLocal, float giroY, float inclinacionX)
        {
            if (!quad || !toldo) return;
            Transform lona = toldo.PiezaAnimada ? toldo.PiezaAnimada : toldo.transform;
            if (quad.transform.parent != lona)
                quad.transform.SetParent(lona, false);

            // Cara superior siguiendo la caída real de la lona (94,2°): oculta desde la calle por la tela opaca,
            // y nítidamente legible desde la pasarela de hierro y los pretiles altos.
            quad.transform.localPosition = offsetLocal;
            quad.transform.localRotation = Quaternion.Euler(inclinacionX, giroY, 0f);
            quad.transform.localScale = new Vector3(1.56f, 1.12f, 1f);
            if (!quad.activeSelf) quad.SetActive(true);
        }

        void ActualizarVahoSobreLona(BusquedaHielo hielo, bool reducir)
        {
            bool activo = hielo != null && hielo.Activa && !hielo.Encontrada && hielo.LonaDelHielo != null;
            if (!activo)
            {
                if (raizVahoLona && raizVahoLona.gameObject.activeSelf) raizVahoLona.gameObject.SetActive(false);
                return;
            }

            AsegurarVahoLona();
            if (!raizVahoLona) return;
            if (!raizVahoLona.gameObject.activeSelf) raizVahoLona.gameObject.SetActive(true);

            Vector3 basePos = hielo.LonaDelHielo.transform.position;
            raizVahoLona.position = basePos;

            int n = bolitasVahoLona.Length;
            for (int i = 0; i < n; i++)
            {
                Transform b = bolitasVahoLona[i];
                if (!b) continue;
                float fase = reducir
                    ? (0.12f + (float)i / n * 0.80f)
                    : Mathf.Repeat(reloj * 0.24f + (float)i / n, 1f);
                float altura = 0.46f + fase * 2.45f;
                float derivaX = Mathf.Sin(fase * 4.5f + i * 1.7f) * 0.36f * fase;
                float derivaZ = Mathf.Cos(fase * 3.9f + i * 2.1f) * 0.30f * fase;
                b.localPosition = new Vector3(derivaX, altura, derivaZ);
                float esc = Mathf.Sin(fase * Mathf.PI) * (0.22f + fase * 0.24f);
                b.localScale = new Vector3(esc * 1.48f, esc * 0.68f, esc * 1.32f);
            }
        }

        void AsegurarVahoLona()
        {
            if (raizVahoLona) return;
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) return;

            matVahoLona = new Material(sh) { name = "MatVahoLonaAzotea", hideFlags = HideFlags.HideAndDontSave };
            matVahoLona.SetFloat("_Valor", 0.98f);
            matVahoLona.SetFloat("_Pigmento", 0);

            var go = new GameObject("VahoSobreLonaHielo");
            go.transform.SetParent(transform, false);
            raizVahoLona = go.transform;

            bolitasVahoLona = new Transform[8];
            for (int i = 0; i < bolitasVahoLona.Length; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = "VahoLona_" + i;
                Destroy(s.GetComponent<Collider>());
                s.transform.SetParent(raizVahoLona, false);
                var mr = s.GetComponent<MeshRenderer>();
                mr.sharedMaterial = matVahoLona;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                bolitasVahoLona[i] = s.transform;
            }
            go.SetActive(false);
        }

        void ActualizarSalpicaduraSobreBalde(BusquedaPescadoAgua agua, bool reducir)
        {
            bool activo = agua != null && agua.Activa && !agua.Encontrada && agua.Baldes.Count > 0;
            if (!activo)
            {
                if (raizSalpicaduraBalde && raizSalpicaduraBalde.gameObject.activeSelf)
                    raizSalpicaduraBalde.gameObject.SetActive(false);
                return;
            }

            AsegurarSalpicaduraBalde();
            if (!raizSalpicaduraBalde) return;
            if (!raizSalpicaduraBalde.gameObject.activeSelf) raizSalpicaduraBalde.gameObject.SetActive(true);

            int idx = Mathf.Clamp(agua.BaldeActualDelPez, 0, agua.Baldes.Count - 1);
            CosaTirable balde = agua.Baldes[idx];
            if (!balde) return;
            raizSalpicaduraBalde.position = balde.transform.position;

            float ciclo = reducir ? 0.35f : Mathf.Repeat(reloj * 0.72f, 1f);
            bool enPulso = ciclo < 0.58f;
            float u = enPulso ? (ciclo / 0.58f) : 0f;

            for (int i = 0; i < gotasBalde.Length; i++)
            {
                Transform g = gotasBalde[i];
                if (!g) continue;
                g.gameObject.SetActive(enPulso);
                if (!enPulso) continue;
                float ang = i * (Mathf.PI * 2f / gotasBalde.Length) + 0.4f;
                float radio = 0.08f + u * 0.36f;
                float alto = 0.54f + Mathf.Sin(u * Mathf.PI) * (0.78f + (i % 2) * 0.22f);
                g.localPosition = new Vector3(Mathf.Cos(ang) * radio, alto, Mathf.Sin(ang) * radio);
                float esc = Mathf.Sin(u * Mathf.PI) * 0.11f;
                g.localScale = Vector3.one * Mathf.Max(0.02f, esc);
            }
        }

        void AsegurarSalpicaduraBalde()
        {
            if (raizSalpicaduraBalde) return;
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) return;

            matGotaBalde = new Material(sh) { name = "MatGotaBaldeAzotea", hideFlags = HideFlags.HideAndDontSave };
            matGotaBalde.SetFloat("_Valor", 0.95f);
            matGotaBalde.SetFloat("_Pigmento", 0);

            var go = new GameObject("SalpicaduraBaldePez");
            go.transform.SetParent(transform, false);
            raizSalpicaduraBalde = go.transform;

            gotasBalde = new Transform[5];
            for (int i = 0; i < gotasBalde.Length; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = "GotaBalde_" + i;
                Destroy(s.GetComponent<Collider>());
                s.transform.SetParent(raizSalpicaduraBalde, false);
                var mr = s.GetComponent<MeshRenderer>();
                mr.sharedMaterial = matGotaBalde;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                gotasBalde[i] = s.transform;
            }
            go.SetActive(false);
        }
    }
}
