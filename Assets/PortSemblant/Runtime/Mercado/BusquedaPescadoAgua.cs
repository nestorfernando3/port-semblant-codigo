using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Búsqueda 4 (Pescado en agua): seis baldes con vecindades claras en rejilla 2 x 3.
    /// El pez salta con un arco visible al balde vecino abierto cuando la figura se acerca.
    /// Tirar de un balde lo tapa; tirar otra vez lo destapa. Sin vecinos abiertos, queda atrapado.
    /// </summary>
    public sealed class BusquedaPescadoAgua : IBusquedaDelMercado
    {
        const float RadioSaltoPorCercania = 1.55f;
        const float DuracionArcoSalto = 0.86f;

        readonly LogicaBaldesMercado logica = new();
        readonly CosaTirable[] baldes;
        readonly Vector3[] posicionesBaldes;
        readonly DibujoSueltoMercado dibujoPescadoAgua;
        readonly AudioSource fuenteSfx;
        readonly BancoSonidoMercado banco;
        readonly Transform contenedorDinamico;
        readonly Action alAvanzar;

        int baldeInicialSemilla;
        bool encontrada;
        bool saltando;
        bool modoSoloTirar;
        float relojSalto;
        float cooldownSalto;
        Vector3 origenSalto;
        Vector3 destinoSalto;

        Transform pezVisual;
        Transform[] gotasSalto = Array.Empty<Transform>();
        Vector3[] velGotas = Array.Empty<Vector3>();
        float relojGotas;
        Material matPez;
        Material matGota;

        public void LiberarRecursos()
        {
            if (matPez) { if (Application.isPlaying) UnityEngine.Object.Destroy(matPez); else UnityEngine.Object.DestroyImmediate(matPez); matPez = null; }
            if (matGota) { if (Application.isPlaying) UnityEngine.Object.Destroy(matGota); else UnityEngine.Object.DestroyImmediate(matGota); matGota = null; }
        }

        public string IdBusqueda => "pescado-en-agua";
        public string IdDibujoPrincipal => "pescado-en-agua";
        public string ClaveRumor => "mercado.rumor.agua";
        public string ClavePistaClara => "mercado.pista.agua";
        public bool Activa { get; set; }
        public bool Encontrada => encontrada;
        public int IndiceGanador => baldeInicialSemilla;
        public int BaldeActualDelPez => logica.BaldeDelPez;
        public LogicaBaldesMercado Logica => logica;
        public IReadOnlyList<CosaTirable> Baldes => baldes;

        public Vector3 PosicionDelEscondite
        {
            get
            {
                if (baldes.Length == 0) return new Vector3(7.9f, 0.6f, 35.2f);
                int idx = Mathf.Clamp(logica.BaldeDelPez, 0, baldes.Length - 1);
                return baldes[idx] ? baldes[idx].PuntoAnclaMundo : new Vector3(7.9f, 0.6f, 35.2f);
            }
        }

        public Transform PuntoDeAyuda =>
            baldes.Length > 0 ? baldes[Mathf.Clamp(logica.BaldeDelPez, 0, baldes.Length - 1)].transform : null;

        public void FijarModoSoloTirar(bool soloTirar) => modoSoloTirar = soloTirar;

        public BusquedaPescadoAgua(
            CosaTirable[] seisBaldes,
            DibujoSueltoMercado dibujo,
            AudioSource sfx,
            BancoSonidoMercado bancoSonido,
            Transform contenedor,
            Action onAvance)
        {
            baldes = seisBaldes ?? Array.Empty<CosaTirable>();
            dibujoPescadoAgua = dibujo;
            fuenteSfx = sfx;
            banco = bancoSonido;
            contenedorDinamico = contenedor;
            alAvanzar = onAvance;

            posicionesBaldes = new Vector3[baldes.Length];
            for (int i = 0; i < baldes.Length; i++)
            {
                if (!baldes[i]) continue;
                posicionesBaldes[i] = baldes[i].transform.position;
                baldes[i].AlTirarPersonalizado = AlTirarDeBalde;
            }

            ConstruirVisualPez();
        }

        public float DistanciaA(Vector3 posicion) =>
            Vector2.Distance(new Vector2(posicion.x, posicion.z), new Vector2(PosicionDelEscondite.x, PosicionDelEscondite.z));

        public bool EstaCerca(Vector3 posicion, float radio = 9.5f) => DistanciaA(posicion) <= radio;

        /// <summary>Señal observable: devuelve el balde donde se ve chapotear al pez solo si la figura está mirando el patio.</summary>
        public int BaldeConPezVisibleSiCerca(Vector3 posFigura, float radioVision = 7.5f)
        {
            if (!Activa || encontrada || !pezVisual || !pezVisual.gameObject.activeInHierarchy || baldes.Length == 0)
                return -1;
            int idx = Mathf.Clamp(logica.BaldeDelPez, 0, baldes.Length - 1);
            float d = Vector2.Distance(new Vector2(posFigura.x, posFigura.z), new Vector2(posicionesBaldes[idx].x, posicionesBaldes[idx].z));
            return d <= radioVision ? idx : -1;
        }

        public bool EstaBaldeTapadoVisualmente(int indice) => logica.EstaTapado(indice);

        public void ReiniciarConSemilla(int semilla)
        {
            encontrada = false;
            saltando = false;
            relojSalto = 0f;
            cooldownSalto = 0f;
            if (baldes.Length < LogicaBaldesMercado.TotalBaldes) return;

            baldeInicialSemilla = Mathf.Abs(semilla * 7 + 3) % LogicaBaldesMercado.TotalBaldes;
            logica.Reiniciar(baldeInicialSemilla);

            for (int i = 0; i < baldes.Length; i++)
            {
                if (!baldes[i]) continue;
                baldes[i].ReiniciarEstadoVisual();
                baldes[i].FijarEstadoAlterno(false, inmediato: true);
            }

            PosicionarPezEnBaldeActual();
        }

        public void MarcarYaResueltaPorProgreso()
        {
            encontrada = true;
            saltando = false;
            if (pezVisual) pezVisual.gameObject.SetActive(false);
        }

        /// <summary>Resincroniza las tapas visuales de los baldes con la lógica al abrirse el Acto 2.</summary>
        public void RestaurarVisualesAlActivar()
        {
            if (encontrada) return;
            for (int i = 0; i < baldes.Length; i++)
                if (baldes[i]) baldes[i].FijarEstadoAlterno(logica.EstaTapado(i), inmediato: true);
            PosicionarPezEnBaldeActual();
        }

        public void Actualizar(float dt, Transform figura, Camera camara, IReadOnlyList<CompradorDelMercado> gente)
        {
            ActualizarGotas(dt);

            if (!Activa || encontrada || baldes.Length < LogicaBaldesMercado.TotalBaldes)
            {
                if (pezVisual && pezVisual.gameObject.activeSelf) pezVisual.gameObject.SetActive(false);
                return;
            }

            if (pezVisual && !pezVisual.gameObject.activeSelf)
                pezVisual.gameObject.SetActive(true);

            if (cooldownSalto > 0f) cooldownSalto = Mathf.Max(0f, cooldownSalto - dt);

            if (saltando)
            {
                relojSalto += dt;
                float u = Mathf.Clamp01(relojSalto / DuracionArcoSalto);
                Vector3 p = Vector3.Lerp(origenSalto, destinoSalto, u);
                p.y = 0.56f + Mathf.Sin(u * Mathf.PI) * 1.48f;
                pezVisual.position = p;

                Vector3 dir = destinoSalto - origenSalto;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    float pitch = Mathf.Lerp(-46f, 46f, u);
                    pezVisual.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(pitch, 0f, 0f);
                }

                if (u >= 1f)
                {
                    saltando = false;
                    LanzarGotas(destinoSalto + Vector3.up * 0.55f);
                    PosicionarPezEnBaldeActual();
                }
                return;
            }

            // Chapoteo vivo visible dentro de su balde actual para que el jugador sepa dónde está.
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            Vector3 posBalde = posicionesBaldes[logica.BaldeDelPez];
            float asomo = reducir ? 0.62f : (0.56f + Mathf.Max(0f, Mathf.Sin(Time.time * 4.2f)) * 0.24f);
            pezVisual.position = new Vector3(posBalde.x, asomo, posBalde.z);
            pezVisual.rotation = Quaternion.Euler(-22f, Time.time * (reducir ? 0f : 90f), 0f);

            // Al acercarse la figura al balde del pez, salta en arco visible a un balde vecino abierto.
            if (figura && cooldownSalto <= 0f)
            {
                float dFig = Vector2.Distance(new Vector2(figura.position.x, figura.position.z), new Vector2(posBalde.x, posBalde.z));
                if (dFig <= RadioSaltoPorCercania)
                {
                    int origen = logica.BaldeDelPez;
                    if (logica.IntentarSaltarPorCercania(figura.position, posicionesBaldes, out int destino))
                        IniciarArcoSalto(origen, destino);
                    else if (logica.Atrapado)
                        CompletarCaptura(origen);
                }
            }
        }

        bool AlTirarDeBalde(CosaTirable balde, Vector3 origenFigura)
        {
            if (modoSoloTirar) return false;
            int idx = Array.IndexOf(baldes, balde);
            if (idx < 0 || !Activa || encontrada) return false;

            int origenPez = logica.BaldeDelPez;
            logica.AlternarBalde(idx, origenFigura, posicionesBaldes, out bool salto, out int destinoPez, out bool atrapadoAhora);

            // Sincroniza el estado visual de la tapa (abierta o cerrada) con sonido y sobreimpulso.
            Vector3 dir = (balde.PuntoAnclaMundo - origenFigura).normalized;
            balde.FijarEstadoAlterno(!logica.EstaTapado(idx), inmediato: true); // AplicarImpulsoDeFamilia alternará exactamente al valor de logica
            balde.AplicarImpulsoDeFamilia(dir, fuenteSfx, banco, reproducirSonido: true);

            if (salto)
                IniciarArcoSalto(origenPez, destinoPez);

            if (atrapadoAhora || logica.Atrapado)
                CompletarCaptura(logica.BaldeDelPez);

            return true;
        }

        void IniciarArcoSalto(int origen, int destino)
        {
            saltando = true;
            relojSalto = 0f;
            cooldownSalto = 0.50f;
            origenSalto = posicionesBaldes[origen];
            destinoSalto = posicionesBaldes[destino];
            LanzarGotas(origenSalto + Vector3.up * 0.56f);
            if (fuenteSfx && banco != null && banco.sorpresaChapoteo)
                fuenteSfx.PlayOneShot(banco.sorpresaChapoteo, Mathf.Clamp01(0.84f * MezcladorDeVolumen.Voces));
        }

        void CompletarCaptura(int indiceBalde)
        {
            encontrada = true;
            saltando = false;
            Vector3 pos = posicionesBaldes[Mathf.Clamp(indiceBalde, 0, posicionesBaldes.Length - 1)];
            LanzarGotas(pos + Vector3.up * 0.65f);
            if (pezVisual) pezVisual.gameObject.SetActive(false);

            if (dibujoPescadoAgua)
                dibujoPescadoAgua.RevelarEn(new Vector3(pos.x, 1.05f, pos.z));

            if (fuenteSfx && banco != null && banco.sorpresaChapoteo)
                fuenteSfx.PlayOneShot(banco.sorpresaChapoteo, Mathf.Clamp01(0.90f * MezcladorDeVolumen.Voces));
            alAvanzar?.Invoke();
        }

        void PosicionarPezEnBaldeActual()
        {
            if (!pezVisual || baldes.Length == 0) return;
            Vector3 p = posicionesBaldes[Mathf.Clamp(logica.BaldeDelPez, 0, posicionesBaldes.Length - 1)];
            pezVisual.position = new Vector3(p.x, 0.58f, p.z);
        }

        void ConstruirVisualPez()
        {
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) return;

            matPez = new Material(sh) { name = "MatPezBaldes", hideFlags = HideFlags.HideAndDontSave };
            matPez.SetFloat("_Valor", 0.44f);
            matPez.SetFloat("_Pigmento", 2);

            matGota = new Material(sh) { name = "MatGotaBaldes", hideFlags = HideFlags.HideAndDontSave };
            matGota.SetFloat("_Valor", 0.94f);
            matGota.SetFloat("_Pigmento", 0);

            var go = new GameObject("PezSaltarinBaldes");
            if (contenedorDinamico) go.transform.SetParent(contenedorDinamico, false);
            pezVisual = go.transform;

            // Cuerpo pintado muy legible en el aire durante el salto.
            var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            UnityEngine.Object.Destroy(cuerpo.GetComponent<Collider>());
            cuerpo.transform.SetParent(pezVisual, false);
            cuerpo.transform.localScale = new Vector3(0.22f, 0.28f, 0.56f);
            cuerpo.GetComponent<MeshRenderer>().sharedMaterial = matPez;

            var cola = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.Destroy(cola.GetComponent<Collider>());
            cola.transform.SetParent(pezVisual, false);
            cola.transform.localPosition = new Vector3(0f, 0f, -0.32f);
            cola.transform.localScale = new Vector3(0.06f, 0.24f, 0.22f);
            cola.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            cola.GetComponent<MeshRenderer>().sharedMaterial = matPez;

            OrigenEstable.Fijar(go);
            go.SetActive(false);

            gotasSalto = new Transform[6];
            velGotas = new Vector3[6];
            for (int i = 0; i < gotasSalto.Length; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                g.name = "GotaSaltoPez_" + i;
                if (contenedorDinamico) g.transform.SetParent(contenedorDinamico, false);
                UnityEngine.Object.Destroy(g.GetComponent<Collider>());
                var mr = g.GetComponent<MeshRenderer>();
                mr.sharedMaterial = matGota;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                g.SetActive(false);
                gotasSalto[i] = g.transform;
            }
        }

        void LanzarGotas(Vector3 origen)
        {
            relojGotas = 0.65f;
            for (int i = 0; i < gotasSalto.Length; i++)
            {
                float a = i * (Mathf.PI * 2f / gotasSalto.Length);
                gotasSalto[i].position = origen;
                gotasSalto[i].localScale = Vector3.one * 0.10f;
                gotasSalto[i].gameObject.SetActive(true);
                velGotas[i] = new Vector3(Mathf.Cos(a) * 1.45f, 2.8f + (i % 2) * 0.8f, Mathf.Sin(a) * 1.45f);
            }
        }

        void ActualizarGotas(float dt)
        {
            if (relojGotas <= 0f) return;
            relojGotas = Mathf.Max(0f, relojGotas - dt);
            for (int i = 0; i < gotasSalto.Length; i++)
            {
                if (!gotasSalto[i]) continue;
                if (relojGotas <= 0f)
                {
                    gotasSalto[i].gameObject.SetActive(false);
                    continue;
                }
                velGotas[i].y -= 10.5f * dt;
                gotasSalto[i].position += velGotas[i] * dt;
                gotasSalto[i].localScale = Vector3.one * Mathf.Max(0.02f, 0.11f * (relojGotas / 0.65f));
            }
        }
    }
}
