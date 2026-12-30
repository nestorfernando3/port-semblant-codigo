using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Búsqueda 5 (Pescado tendido y salto de pez — los dos usos de «seco»): sobre dos de cinco toldos.
    /// Desde abajo se ve la sombra a través de la tela, junto a sombras de otras cosas (gato, zapato, botella).
    /// Al tirar y soltar, todo sale despedido y el dibujo baja planeando para ir a por él.
    /// </summary>
    public sealed class BusquedaToldos : IBusquedaDelMercado
    {
        static readonly Texture2D[] CacheSombrasExtras = new Texture2D[4];
        static bool ganchoSalidaRegistrado;

        static void AsegurarGanchoSalida()
        {
            if (ganchoSalidaRegistrado) return;
            ganchoSalidaRegistrado = true;
            Application.quitting += LiberarCacheEstatica;
        }

        public static void LiberarCacheEstatica()
        {
            for (int i = 0; i < CacheSombrasExtras.Length; i++)
            {
                if (!CacheSombrasExtras[i]) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(CacheSombrasExtras[i]);
                else UnityEngine.Object.DestroyImmediate(CacheSombrasExtras[i]);
                CacheSombrasExtras[i] = null;
            }
        }

        readonly CosaTirable[] toldos;
        readonly GameObject[] panelesSombraExtra;
        readonly GameObject[] panelesSombraDibujo;
        readonly MeshRenderer[] renderersSombraDibujo;
        readonly Material[] matsSombraDibujo;
        readonly DibujoSueltoMercado dibujoTendido;
        readonly DibujoSueltoMercado dibujoSalto;
        readonly AudioSource fuenteSfx;
        readonly BancoSonidoMercado banco;
        readonly Action alAvanzar;

        int indiceTendido;
        int indiceSalto;
        bool tendidoSacado;
        bool saltoSacado;
        bool modoSoloTirar;

        public void FijarModoSoloTirar(bool soloTirar) => modoSoloTirar = soloTirar;

        public string IdBusqueda => "toldos-seco";
        public string IdDibujoPrincipal => tendidoSacado ? "pez-salto" : "pescado-tendido";
        public string ClaveRumor => "mercado.rumor.toldos";
        public string ClavePistaClara => "mercado.pista.toldos";
        public bool Activa { get; set; }
        /// <summary>Para el objetivo principal basta encontrar cualquiera de los dos usos de «seco».</summary>
        public bool Encontrada => tendidoSacado || saltoSacado;
        public bool AmbosEncontrados => tendidoSacado && saltoSacado;
        public bool TendidoEncontrado => tendidoSacado;
        public bool SaltoEncontrado => saltoSacado;
        public int IndiceTendido => indiceTendido;
        public int IndiceSalto => indiceSalto;
        public int IndiceGanador => indiceTendido * 5 + indiceSalto;
        public IReadOnlyList<CosaTirable> Toldos => toldos;

        public Vector3 PosicionDelEscondite
        {
            get
            {
                CosaTirable t = ToldoObjetivoMasCercano(Vector3.zero, preferirCualquiera: true);
                return t ? t.transform.position + Vector3.up * 2.65f : new Vector3(0f, 2.65f, 13.8f);
            }
        }

        public Transform PuntoDeAyuda
        {
            get
            {
                CosaTirable t = ToldoObjetivoMasCercano(Vector3.zero, preferirCualquiera: true);
                return t ? t.transform : null;
            }
        }

        public BusquedaToldos(
            CosaTirable[] cincoToldos,
            DibujoSueltoMercado dibTendido,
            DibujoSueltoMercado dibSalto,
            AudioSource sfx,
            BancoSonidoMercado bancoSonido,
            Action onAvance)
        {
            toldos = cincoToldos ?? Array.Empty<CosaTirable>();
            dibujoTendido = dibTendido;
            dibujoSalto = dibSalto;
            fuenteSfx = sfx;
            banco = bancoSonido;
            alAvanzar = onAvance;

            int n = toldos.Length;
            panelesSombraExtra = new GameObject[n];
            panelesSombraDibujo = new GameObject[n];
            renderersSombraDibujo = new MeshRenderer[n];
            matsSombraDibujo = new Material[n];

            Shader shSombra = Shader.Find("PortSemblant/SombraToldo") ?? Shader.Find("PortSemblant/DibujoPapel");

            for (int i = 0; i < n; i++)
            {
                CosaTirable t = toldos[i];
                if (!t) continue;
                t.AlTirarPersonalizado = AlTirarDeToldo;

                Transform lona = t.PiezaAnimada ? t.PiezaAnimada : t.transform;
                // Sombra permanente de un objeto cotidiano (gato, zapato, botella, olla) bajo la comba de cada toldo.
                panelesSombraExtra[i] = CrearQuadSombra(lona, "SombraObjeto_" + i, new Vector3(-0.58f, -0.195f, 0.14f), new Vector2(0.95f, 0.85f), shSombra, ObtenerTexturaSombraExtra(i % 4), out Material matExtra);
                if (matExtra) materialesCreados.Add(matExtra);
                // Sombra del dibujo (visible solo en los 2 toldos ganadores mientras el dibujo siga arriba).
                panelesSombraDibujo[i] = CrearQuadSombra(lona, "SombraDibujo_" + i, new Vector3(0.46f, -0.195f, -0.10f), new Vector2(1.22f, 0.90f), shSombra, null, out Material matDib);
                if (matDib) materialesCreados.Add(matDib);
                matsSombraDibujo[i] = matDib;
                renderersSombraDibujo[i] = panelesSombraDibujo[i].GetComponent<MeshRenderer>();
                panelesSombraDibujo[i].SetActive(false);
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

        public float DistanciaA(Vector3 posicion)
        {
            CosaTirable t = ToldoObjetivoMasCercano(posicion, preferirCualquiera: false);
            if (!t) return 999f;
            return Vector2.Distance(new Vector2(posicion.x, posicion.z), new Vector2(t.transform.position.x, t.transform.position.z));
        }

        public bool EstaCerca(Vector3 posicion, float radio = 9.5f) => DistanciaA(posicion) <= radio;

        /// <summary>Señal observable al mirar el toldo desde abajo o al acercarse a él.</summary>
        public bool TieneSombraDeDibujoVisible(CosaTirable toldo)
        {
            if (!Activa || !toldo) return false;
            int idx = Array.IndexOf(toldos, toldo);
            if (idx < 0 || idx >= panelesSombraDibujo.Length) return false;
            return panelesSombraDibujo[idx] && panelesSombraDibujo[idx].activeSelf;
        }

        /// <summary>Comprueba si la sombra a contraluz del toldo está dentro del encuadre de la cámara.</summary>
        public bool SombraEnCuadro(CosaTirable toldo, Camera camara)
        {
            if (!toldo || !camara) return false;
            int idx = Array.IndexOf(toldos, toldo);
            if (idx < 0 || idx >= panelesSombraDibujo.Length || !panelesSombraDibujo[idx]) return false;
            Vector3 vp = camara.WorldToViewportPoint(panelesSombraDibujo[idx].transform.position);
            return vp.z > 0.25f && vp.x is >= 0.05f and <= 0.95f && vp.y is >= 0.05f and <= 0.95f;
        }

        public void SincronizarSombras()
        {
            if (panelesSombraDibujo.Length == 0) return;
            for (int i = 0; i < panelesSombraDibujo.Length; i++)
            {
                if (!panelesSombraDibujo[i]) continue;
                bool vis = Activa && ((i == indiceTendido && !tendidoSacado) || (i == indiceSalto && !saltoSacado));
                if (panelesSombraDibujo[i].activeSelf != vis)
                    panelesSombraDibujo[i].SetActive(vis);
            }
        }

        public void ReiniciarConSemilla(int semilla)
        {
            tendidoSacado = false;
            saltoSacado = false;
            if (toldos.Length < 2) return;

            int n = toldos.Length;
            indiceTendido = Mathf.Abs(semilla * 11 + 4) % n;
            int paso = 1 + (Mathf.Abs(semilla * 13 + 7) % (n - 1));
            indiceSalto = (indiceTendido + paso) % n;

            for (int i = 0; i < n; i++)
            {
                if (toldos[i]) toldos[i].ReiniciarEstadoVisual();
                if (panelesSombraExtra[i]) panelesSombraExtra[i].SetActive(true);
                if (panelesSombraDibujo[i]) panelesSombraDibujo[i].SetActive(false);
            }

            ConfigurarSombraDibujo(indiceTendido, "pescado-tendido");
            ConfigurarSombraDibujo(indiceSalto, "pez-salto");
            SincronizarSombras();
        }

        public void MarcarYaResueltaPorProgreso()
        {
            // Si seco ya se rehízo con un uso, deja el otro dibujo todavía arriba para poder releer el puesto.
            if (dibujoTendido && dibujoTendido.Estado == EstadoDibujoMercado.Consumido)
                tendidoSacado = true;
            if (dibujoSalto && dibujoSalto.Estado == EstadoDibujoMercado.Consumido)
                saltoSacado = true;
            SincronizarSombras();
        }

        /// <summary>Restaura sombras señuelo y estado de toldos sin resolver al abrirse el Acto 2.</summary>
        public void RestaurarVisualesAlActivar()
        {
            for (int i = 0; i < toldos.Length; i++)
            {
                bool yaResuelto = (i == indiceTendido && tendidoSacado) || (i == indiceSalto && saltoSacado);
                if (!yaResuelto)
                {
                    if (toldos[i]) toldos[i].ReiniciarEstadoVisual();
                    if (panelesSombraExtra[i]) panelesSombraExtra[i].SetActive(true);
                }
            }
            SincronizarSombras();
        }

        public void Actualizar(float dt, Transform figura, Camera camara, IReadOnlyList<CompradorDelMercado> gente)
        {
            SincronizarSombras();
        }

        bool AlTirarDeToldo(CosaTirable toldo, Vector3 origenFigura)
        {
            if (modoSoloTirar || !Activa) return false;
            int idx = Array.IndexOf(toldos, toldo);
            if (idx < 0) return false;

            // Al tirar con la búsqueda activa, se sacude el toldo y sale despedido lo que haya encima (gato, zapato, botella...).
            if (panelesSombraExtra[idx]) panelesSombraExtra[idx].SetActive(false);

            bool lanzaTendido = idx == indiceTendido && !tendidoSacado;
            bool lanzaSalto = idx == indiceSalto && !saltoSacado;
            if (!lanzaTendido && !lanzaSalto) return false;

            Vector3 dir = toldo.transform.position - origenFigura;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.05f) dir = Vector3.forward;
            dir.Normalize();

            toldo.AplicarImpulsoDeFamilia(dir, fuenteSfx, banco, reproducirSonido: true);
            if (toldo.Sorpresa) toldo.Sorpresa.Disparar(dir);

            Vector3 origenAire = toldo.transform.position + Vector3.up * 3.15f;
            Vector3 destinoSuelo = CalcularAterrizajePlaneo(toldo.transform.position, dir);

            if (lanzaTendido)
            {
                tendidoSacado = true;
                if (panelesSombraDibujo[idx]) panelesSombraDibujo[idx].SetActive(false);
                if (dibujoTendido) dibujoTendido.RevelarPlaneandoDesde(origenAire, destinoSuelo, 5.6f);
            }
            else if (lanzaSalto)
            {
                saltoSacado = true;
                if (panelesSombraDibujo[idx]) panelesSombraDibujo[idx].SetActive(false);
                if (dibujoSalto) dibujoSalto.RevelarPlaneandoDesde(origenAire, destinoSuelo, 5.6f);
            }

            alAvanzar?.Invoke();
            return true;
        }

        static Vector3 CalcularAterrizajePlaneo(Vector3 centroToldo, Vector3 dir)
        {
            // Si el toldo está en un recoveco trasero (|x| > 12), planea hacia una zona despejada del propio recoveco.
            if (Mathf.Abs(centroToldo.x) > 12.0f)
            {
                float signo = Mathf.Sign(centroToldo.x);
                float destX = signo * Mathf.Clamp(Mathf.Abs(centroToldo.x) + (centroToldo.x > 0f ? -0.4f : 0.4f), 14.5f, 18.6f);
                float destZ = Mathf.Clamp(centroToldo.z + (centroToldo.z > 33.5f ? -2.4f : 2.4f), 12.5f, 41.0f);
                return new Vector3(destX, 0.90f, destZ);
            }

            // Planea unos 6 m hacia el pasillo central despejado para obligar a seguirlo con la vista e ir a por él.
            Vector3 haciaPasillo = new(centroToldo.x > 1.5f ? -0.78f : (centroToldo.x < -1.5f ? 0.78f : dir.x), 0f,
                centroToldo.z > 28f ? -0.62f : 0.62f);
            if (haciaPasillo.sqrMagnitude < 0.05f) haciaPasillo = Vector3.forward;
            Vector3 destino = centroToldo + haciaPasillo.normalized * 7.2f;
            destino.x = Mathf.Clamp(destino.x, -1.8f, 1.8f);
            destino.z = Mathf.Clamp(destino.z, 12.6f, 40.2f);
            destino.y = 0.90f;
            return destino;
        }

        CosaTirable ToldoObjetivoMasCercano(Vector3 pos, bool preferirCualquiera)
        {
            CosaTirable a = !tendidoSacado && indiceTendido < toldos.Length ? toldos[indiceTendido] : null;
            CosaTirable b = !saltoSacado && indiceSalto < toldos.Length ? toldos[indiceSalto] : null;
            if (a && !b) return a;
            if (b && !a) return b;
            if (!a && !b) return preferirCualquiera && toldos.Length > 0 ? toldos[indiceTendido] : null;
            float da = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(a.transform.position.x, a.transform.position.z));
            float db = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(b.transform.position.x, b.transform.position.z));
            return da <= db ? a : b;
        }

        void ConfigurarSombraDibujo(int indiceToldo, string icono)
        {
            if (indiceToldo < 0 || indiceToldo >= matsSombraDibujo.Length || !matsSombraDibujo[indiceToldo]) return;
            matsSombraDibujo[indiceToldo].mainTexture = DibujoSueltoMercado.ObtenerTexturaIcono(icono);
        }

        static GameObject CrearQuadSombra(
            Transform padre, string nombre, Vector3 posLocal, Vector2 tam, Shader sh, Texture2D tex, out Material matCreado)
        {
            matCreado = new Material(sh) { name = "Mat_" + nombre, hideFlags = HideFlags.HideAndDontSave };
            if (tex) matCreado.mainTexture = tex;
            if (matCreado.HasProperty("_Opacidad")) matCreado.SetFloat("_Opacidad", 0.86f);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = nombre;
            UnityEngine.Object.Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(padre, false);
            quad.transform.localPosition = posLocal;
            // Plano paralelo a la caída de la lona (visible desde abajo y al mirar hacia arriba).
            quad.transform.localRotation = Quaternion.Euler(94.2f, 0f, 0f);
            quad.transform.localScale = new Vector3(tam.x, tam.y, 1f);
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = matCreado;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return quad;
        }

        /// <summary>Siluetas de tinta de gato, zapato, botella y olla para leer las sombras sobre los toldos.</summary>
        static Texture2D ObtenerTexturaSombraExtra(int tipo)
        {
            tipo = ((tipo % 4) + 4) % 4;
            if (CacheSombrasExtras[tipo]) return CacheSombrasExtras[tipo];
            AsegurarGanchoSalida();

            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "SombraToldoExtra_" + tipo,
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pix = new Color[N * N];

            void Elipse(float cx, float cy, float rx, float ry)
            {
                for (int y = 0; y < N; y++)
                {
                    float ny = (y / (float)N - cy) / ry;
                    for (int x = 0; x < N; x++)
                    {
                        float nx = (x / (float)N - cx) / rx;
                        float d = nx * nx + ny * ny;
                        if (d < 1f)
                        {
                            float v = Mathf.Clamp01((1f - d) * 2.2f);
                            int i = y * N + x;
                            pix[i].r = Mathf.Max(pix[i].r, v);
                            pix[i].g = Mathf.Max(pix[i].g, v);
                            pix[i].a = 1f;
                        }
                    }
                }
            }

            switch (tipo)
            {
                case 0: // Gato ovillado con orejas y cola curva
                    Elipse(0.46f, 0.44f, 0.24f, 0.16f);
                    Elipse(0.68f, 0.54f, 0.11f, 0.10f);
                    Elipse(0.65f, 0.67f, 0.04f, 0.07f);
                    Elipse(0.73f, 0.66f, 0.04f, 0.07f);
                    Elipse(0.24f, 0.56f, 0.05f, 0.16f);
                    break;
                case 1: // Zapato / bota de perfil
                    Elipse(0.50f, 0.34f, 0.28f, 0.11f);
                    Elipse(0.36f, 0.56f, 0.13f, 0.22f);
                    break;
                case 2: // Botella acostada con cuello
                    Elipse(0.38f, 0.50f, 0.22f, 0.14f);
                    Elipse(0.68f, 0.50f, 0.15f, 0.06f);
                    break;
                default: // Olla con dos asas
                    Elipse(0.50f, 0.50f, 0.22f, 0.22f);
                    Elipse(0.24f, 0.50f, 0.07f, 0.05f);
                    Elipse(0.76f, 0.50f, 0.07f, 0.05f);
                    break;
            }

            tex.SetPixels(pix);
            tex.Apply();
            CacheSombrasExtras[tipo] = tex;
            return tex;
        }
    }
}
