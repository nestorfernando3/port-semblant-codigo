using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Búsqueda 1 (enseña; 30 a 60 s): cinco gaviotas junto a las cestas.
    /// Las cuatro de verdad picotean, giran la cabeza y dan saltitos; la de papel es plana y quieta.
    /// Tirar de una de verdad la espanta hacia otra posa; tirar de la de papel la despliega en dibujo y las demás vuelan.
    /// </summary>
    public sealed class BusquedaGaviota : IBusquedaDelMercado
    {
        readonly CosaTirable[] gaviotas;
        readonly Vector3[] posasIniciales;
        readonly Quaternion[] rotsIniciales;
        readonly GameObject[] modelosReales;
        readonly GameObject[] recortesPapel;
        readonly DibujoSueltoMercado dibujoGaviota;
        readonly AudioSource fuenteSfx;
        readonly BancoSonidoMercado banco;
        readonly Action alAvanzar;

        int indicePapel;
        bool encontrada;
        bool bandadaHuyendo;
        bool modoSoloTirar;
        float relojBandada;
        readonly Vector3[] dirHuida;
        readonly float[] relojCercaPorGaviota;

        public string IdBusqueda => "gaviota";
        public string IdDibujoPrincipal => "gaviota";
        public string ClaveRumor => "mercado.rumor.gaviota";
        public string ClavePistaClara => "mercado.pista.gaviota";
        public bool Activa { get; set; } = true;
        public bool Encontrada => encontrada;
        public int IndiceGanador => indicePapel;
        public CosaTirable GaviotaDePapel => gaviotas.Length > 0 ? gaviotas[indicePapel] : null;
        public IReadOnlyList<CosaTirable> Gaviotas => gaviotas;

        public void FijarModoSoloTirar(bool soloTirar)
        {
            modoSoloTirar = soloTirar;
            for (int i = 0; i < gaviotas.Length; i++)
            {
                if (!gaviotas[i]) continue;
                bool esPapel = !soloTirar && i == indicePapel && !encontrada;
                if (modelosReales[i]) modelosReales[i].SetActive(!esPapel);
                if (recortesPapel[i]) recortesPapel[i].SetActive(esPapel);
                gaviotas[i].RecopilarRenderersGrisalla();
            }
        }

        public Vector3 PosicionDelEscondite =>
            GaviotaDePapel ? GaviotaDePapel.PuntoAnclaMundo : new Vector3(-4.1f, 0.9f, 8.6f);

        public Transform PuntoDeAyuda => GaviotaDePapel ? GaviotaDePapel.transform : null;

        public BusquedaGaviota(
            CosaTirable[] cincoGaviotas,
            DibujoSueltoMercado dibujo,
            AudioSource sfx,
            BancoSonidoMercado bancoSonido,
            Action onAvance)
        {
            gaviotas = cincoGaviotas ?? Array.Empty<CosaTirable>();
            dibujoGaviota = dibujo;
            fuenteSfx = sfx;
            banco = bancoSonido;
            alAvanzar = onAvance;

            int n = gaviotas.Length;
            posasIniciales = new Vector3[n];
            rotsIniciales = new Quaternion[n];
            modelosReales = new GameObject[n];
            recortesPapel = new GameObject[n];
            dirHuida = new Vector3[n];
            relojCercaPorGaviota = new float[n];

            for (int i = 0; i < n; i++)
            {
                CosaTirable g = gaviotas[i];
                if (!g) continue;
                posasIniciales[i] = g.transform.position;
                rotsIniciales[i] = g.transform.rotation;
                modelosReales[i] = g.PiezaAnimada ? g.PiezaAnimada.gameObject : null;
                recortesPapel[i] = CrearRecortePapelGaviota(g.transform, materialesCreados);
                g.AlTirarPersonalizado = AlTirarDeGaviota;
            }
        }

        readonly List<Material> materialesCreados = new();

        public void LiberarRecursos()
        {
            for (int i = 0; i < materialesCreados.Count; i++)
            {
                Material m = materialesCreados[i];
                if (!m) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(m);
                else UnityEngine.Object.DestroyImmediate(m);
            }
            materialesCreados.Clear();
        }

        public float DistanciaA(Vector3 posicion) =>
            Vector2.Distance(new Vector2(posicion.x, posicion.z), new Vector2(PosicionDelEscondite.x, PosicionDelEscondite.z));

        public bool EstaCerca(Vector3 posicion, float radio = 9.5f) => DistanciaA(posicion) <= radio;

        public void ReiniciarConSemilla(int semilla)
        {
            encontrada = false;
            bandadaHuyendo = false;
            relojBandada = 0f;
            if (gaviotas.Length == 0) return;

            indicePapel = Mathf.Abs(semilla) % gaviotas.Length;

            for (int i = 0; i < gaviotas.Length; i++)
            {
                CosaTirable g = gaviotas[i];
                if (!g) continue;
                relojCercaPorGaviota[i] = 0f;
                g.gameObject.SetActive(true);
                g.HabilitadaParaTirar = true;
                g.transform.SetPositionAndRotation(posasIniciales[i], rotsIniciales[i]);
                g.ReiniciarEstadoVisual();

                bool esPapel = i == indicePapel;
                if (modelosReales[i]) modelosReales[i].SetActive(!esPapel);
                if (recortesPapel[i]) recortesPapel[i].SetActive(esPapel);
                g.RecopilarRenderersGrisalla();
            }
        }

        public void MarcarYaResueltaPorProgreso()
        {
            encontrada = true;
            bandadaHuyendo = false;
            for (int i = 0; i < gaviotas.Length; i++)
            {
                if (!gaviotas[i]) continue;
                gaviotas[i].HabilitadaParaTirar = false;
                gaviotas[i].gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Señal observable para un jugador real (sin trampas): solo se delata como papel si alguien la vio
        /// de costado (plana como una raya) o la observó de cerca más de 1,4 s notando que no se mueve con las otras.
        /// </summary>
        public bool SeNotaQueEsDePapel(CosaTirable gaviota, Vector3 posCamara)
        {
            if (encontrada || !gaviota || gaviota != GaviotaDePapel) return false;
            int idx = indicePapel;
            Vector3 haciaCam = posCamara - gaviota.transform.position;
            haciaCam.y = 0f;
            if (haciaCam.sqrMagnitude > 0.01f)
            {
                // El recorte plano está alineado con el eje X local: mirado desde ±X se ve como una raya fina.
                float perfil = Mathf.Abs(Vector3.Dot(gaviota.transform.right, haciaCam.normalized));
                if (perfil > 0.66f && relojCercaPorGaviota[idx] >= 1.25f && Vector3.Distance(posCamara, gaviota.transform.position) < 14.0f)
                    return true;
            }
            return relojCercaPorGaviota[idx] >= 2.30f && Vector3.Distance(posCamara, gaviota.transform.position) < 14.0f;
        }

        public void Actualizar(float dt, Transform figura, Camera camara, IReadOnlyList<CompradorDelMercado> gente)
        {
            if (bandadaHuyendo)
            {
                ActualizarBandadaHuyendo(dt);
                return;
            }

            if (encontrada) return;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float t = Time.time;

            for (int i = 0; i < gaviotas.Length; i++)
            {
                CosaTirable g = gaviotas[i];
                if (!g || !g.gameObject.activeInHierarchy) continue;

                if (figura && Vector2.Distance(
                    new Vector2(figura.position.x, figura.position.z),
                    new Vector2(g.transform.position.x, g.transform.position.z)) < 5.5f)
                {
                    relojCercaPorGaviota[i] += dt;
                }

                if (i == indicePapel)
                {
                    // La de papel es plana y NO picotea, ni gira la cabeza ni salta con las demás: apenas oscila tiesa.
                    if (recortesPapel[i])
                    {
                        float rigidez = reducir ? 0f : Mathf.Sin(t * 1.4f) * 2.2f;
                        recortesPapel[i].transform.localRotation = Quaternion.Euler(0f, 0f, rigidez);
                    }
                    continue;
                }

                if (g.Respondiendo || !modelosReales[i]) continue;

                // Las de verdad picotean, giran la cabeza y dan saltitos periódicos muy reconocibles.
                float ciclo = Mathf.Repeat(t + i * 1.17f, 3.2f);
                float pitch = 0f, yaw = 0f, salto = 0f;
                if (!reducir)
                {
                    if (ciclo < 0.72f)
                    {
                        // Dos picotazos rápidos hacia abajo.
                        pitch = Mathf.Abs(Mathf.Sin(ciclo * Mathf.PI * 2.8f)) * 28f;
                    }
                    else if (ciclo < 1.55f)
                    {
                        // Giro brusco de cabeza a derecha e izquierda.
                        float u = (ciclo - 0.72f) / 0.83f;
                        yaw = Mathf.Sin(u * Mathf.PI * 2f) * 38f;
                    }
                    else if (ciclo < 2.15f)
                    {
                        // Saltito vivo en el sitio.
                        float u = (ciclo - 1.55f) / 0.60f;
                        salto = Mathf.Sin(u * Mathf.PI) * 0.17f;
                        pitch = -Mathf.Sin(u * Mathf.PI) * 12f;
                    }
                }
                else
                {
                    // Con ReducirMovimiento, cambian de ángulo suavemente cada pocos segundos para seguir distinguiéndose.
                    yaw = Mathf.Floor(ciclo) * 22f - 22f;
                }

                Transform m = modelosReales[i].transform;
                m.localPosition = new Vector3(0f, salto, 0f);
                m.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            }
        }

        bool AlTirarDeGaviota(CosaTirable tirada, Vector3 origenFigura)
        {
            if (modoSoloTirar || encontrada || !Activa) return false;
            if (tirada != GaviotaDePapel)
                return false; // Deja que CosaTirable espante la gaviota real hacia otra posa.

            // Tirar de la gaviota de papel la despliega en dibujo y las demás salen volando.
            encontrada = true;
            tirada.FijarResalte(false);
            tirada.HabilitadaParaTirar = false;
            if (recortesPapel[indicePapel]) recortesPapel[indicePapel].SetActive(false);

            Vector3 posDespliegue = tirada.transform.position + Vector3.up * 0.34f;
            if (dibujoGaviota)
                dibujoGaviota.RevelarEn(posDespliegue);

            if (fuenteSfx && banco != null && banco.gaviotaPapel)
                fuenteSfx.PlayOneShot(banco.gaviotaPapel, Mathf.Clamp01(0.88f * MezcladorDeVolumen.Voces));
            if (fuenteSfx && banco != null && banco.tirarGaviota)
                fuenteSfx.PlayOneShot(banco.tirarGaviota, Mathf.Clamp01(0.55f * MezcladorDeVolumen.Voces));

            // Las cuatro de verdad salen volando en bandada.
            bandadaHuyendo = true;
            relojBandada = 0f;
            for (int i = 0; i < gaviotas.Length; i++)
            {
                if (i == indicePapel || !gaviotas[i]) continue;
                gaviotas[i].HabilitadaParaTirar = false;
                Vector3 d = gaviotas[i].transform.position - posDespliegue;
                d.y = 0f;
                if (d.sqrMagnitude < 0.05f) d = new Vector3(i - 2f, 0f, -1f);
                dirHuida[i] = d.normalized;
            }

            alAvanzar?.Invoke();
            return true;
        }

        void ActualizarBandadaHuyendo(float dt)
        {
            relojBandada += dt;
            bool alguna = false;
            for (int i = 0; i < gaviotas.Length; i++)
            {
                if (i == indicePapel || !gaviotas[i] || !gaviotas[i].gameObject.activeSelf) continue;
                if (relojBandada >= 2.6f)
                {
                    gaviotas[i].gameObject.SetActive(false);
                    continue;
                }
                alguna = true;
                Vector3 vel = dirHuida[i] * 5.2f + Vector3.up * (2.6f + i * 0.25f);
                gaviotas[i].transform.position += vel * dt;
                gaviotas[i].transform.rotation = Quaternion.LookRotation(dirHuida[i], Vector3.up);
                if (!OpcionesDelJuego.ReducirMovimiento && modelosReales[i])
                    modelosReales[i].transform.localRotation = Quaternion.Euler(-16f, 0f, Mathf.Sin(relojBandada * 24f + i) * 22f);
            }
            if (!alguna)
            {
                bandadaHuyendo = false;
                if (GaviotaDePapel) GaviotaDePapel.gameObject.SetActive(false);
            }
        }

        static GameObject CrearRecortePapelGaviota(Transform padre, List<Material> registro)
        {
            Shader shGris = Shader.Find("PortSemblant/Grisalla");
            var matPapel = new Material(shGris) { name = "MatGaviotaPapel", hideFlags = HideFlags.HideAndDontSave };
            matPapel.SetFloat("_Valor", 0.96f);
            matPapel.SetFloat("_Pigmento", 3);
            var matTinta = new Material(shGris) { name = "MatGaviotaPapelTinta", hideFlags = HideFlags.HideAndDontSave };
            matTinta.SetFloat("_Valor", 0.12f);
            matTinta.SetFloat("_Pigmento", 3);
            registro?.Add(matPapel);
            registro?.Add(matTinta);

            // Recorte plano de papel (grosor 0,016 m en X local: de costado es una raya fina).
            var raiz = new GameObject("GaviotaDePapel");
            raiz.transform.SetParent(padre, false);

            void Lamina(string nombre, Vector3 pos, Vector3 esc, Vector3 rot, Material m)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = nombre;
                UnityEngine.Object.Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(raiz.transform, false);
                g.transform.localPosition = pos;
                g.transform.localScale = esc;
                g.transform.localRotation = Quaternion.Euler(rot);
                g.GetComponent<MeshRenderer>().sharedMaterial = m;
            }

            // Silueta de perfil de gaviota recortada en una hoja plana de 1,6 cm de espesor.
            Lamina("PapelCuerpo", new Vector3(0f, 0.25f, -0.02f), new Vector3(0.016f, 0.22f, 0.44f), Vector3.zero, matPapel);
            Lamina("PapelCabeza", new Vector3(0f, 0.41f, 0.18f), new Vector3(0.016f, 0.16f, 0.18f), Vector3.zero, matPapel);
            Lamina("PapelPico", new Vector3(0f, 0.40f, 0.31f), new Vector3(0.014f, 0.045f, 0.15f), new Vector3(6f, 0f, 0f), matTinta);
            Lamina("PapelCola", new Vector3(0f, 0.23f, -0.29f), new Vector3(0.016f, 0.07f, 0.18f), new Vector3(-14f, 0f, 0f), matTinta);
            Lamina("PapelPatas", new Vector3(0f, 0.09f, 0.01f), new Vector3(0.014f, 0.18f, 0.06f), Vector3.zero, matTinta);
            // Pliegue de papel en el lomo que delata el doblez al mirarla de cerca.
            Lamina("PlieguePapel", new Vector3(0.010f, 0.26f, -0.04f), new Vector3(0.006f, 0.12f, 0.30f), new Vector3(10f, 0f, 0f), matTinta);

            OrigenEstable.Fijar(raiz);
            raiz.SetActive(false);
            return raiz;
        }
    }
}
