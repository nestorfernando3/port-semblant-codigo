using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Búsqueda 2 (Sartén): dos cuerdas con cuatro sartenes cada una.
    /// Al tirar de la cuerda todas se balancean y suenan; una no suena.
    /// Al tirar de esa, cae y huye rodando por la nave, rebota en cajas y descansa cada pocos segundos.
    /// Se atrapa acercándose por delante o cuando descansa.
    /// </summary>
    public sealed class BusquedaSarten : IBusquedaDelMercado
    {
        public const float DesnivelMaximoCaptura = 1.6f;
        public const float DuracionArcosNormal = 0.55f;
        public const float DuracionHuellaQuieta = 6.0f;

        const float EscalaInicialArcosNormal = 0.85f;
        const float AmplitudEscalaArcosNormal = 0.55f;
        const float VelocidadHuida = 5.4f;
        const float DuracionRodar = 4.2f;
        const float DuracionDescanso = 1.9f;
        const float MinX = -7.0f;
        const float MaxX = 7.0f;
        const float MinZ = 11.8f;
        const float MaxZ = 40.5f;

        static readonly int IdResalteTinta = Shader.PropertyToID("_ResalteTinta");
        static readonly int IdHayResalteTinta = Shader.PropertyToID("_PSHayResalteTinta");
        static readonly int IdValor = Shader.PropertyToID("_Valor");
        static readonly int IdValorTrazo = Shader.PropertyToID("_ValorTrazo");
        static readonly int IdPigmento = Shader.PropertyToID("_Pigmento");
        static readonly int IdMainTex = Shader.PropertyToID("_MainTex");

        readonly CosaTirable[] cuerdas;
        readonly CosaTirable[] sartenes;
        readonly GameObject[] arcosSonido;
        readonly float[] relojArcos;
        readonly GameObject[] huellasGolpe;
        readonly float[] relojHuellas;
        readonly Vector3[] posBaseHuella;
        readonly Quaternion[] rotBaseHuella;
        readonly bool[] tieneBaseHuella;
        readonly bool[] cuerdaProbada;
        readonly DibujoSueltoMercado dibujoSarten;
        readonly AudioSource fuenteSfx;
        readonly BancoSonidoMercado banco;
        readonly Transform contenedorDinamico;
        readonly Action alAvanzar;
        readonly List<Material> materialesCreados = new();
        readonly MaterialPropertyBlock bloqueResalteRodante = new();

        int indiceMuda;
        bool encontrada;
        bool huyendo;
        bool descansando;
        bool modoSoloTirar;
        EstadoDibujoMercado estadoDibujoObservado;
        float relojFaseHuida;
        float relojTotalHuida;
        Transform sartenRodante;
        Renderer[] renderersRodante = Array.Empty<Renderer>();
        bool resalteRodanteAplicado;
        RastroDeTintaSarten rastro;
        Material matEcoSarten;
        Material matHuellaTinta;
        Material matHuellaPapel;
        Vector3 posRodante;
        Vector3 dirRodante = Vector3.forward;
        int semillaRebote = 313;

        public string IdBusqueda => "sarten";
        public string IdDibujoPrincipal => "sarten";
        public string ClaveRumor => "mercado.rumor.sarten";
        public string ClavePistaClara => "mercado.pista.sarten";
        public bool Activa { get; set; }
        public bool Encontrada => encontrada;
        public bool Huyendo => huyendo;
        public bool Descansando => huyendo && descansando;
        public int IndiceGanador => indiceMuda;
        public CosaTirable SartenMuda => sartenes.Length > 0 ? sartenes[indiceMuda] : null;
        public IReadOnlyList<CosaTirable> Cuerdas => cuerdas;
        public IReadOnlyList<CosaTirable> Sartenes => sartenes;
        public Vector3 PosicionRodante => posRodante;
        public RastroDeTintaSarten Rastro => rastro;

        public int CantidadArcosAnimadosActivos
        {
            get
            {
                int n = 0;
                for (int i = 0; i < arcosSonido.Length; i++)
                    if (TieneArcoAnimadoActivo(i)) n++;
                return n;
            }
        }

        public int CantidadHuellasQuietasActivas
        {
            get
            {
                int n = 0;
                for (int i = 0; i < huellasGolpe.Length; i++)
                    if (TieneHuellaQuietaActiva(i)) n++;
                return n;
            }
        }

        public bool TieneArcoAnimadoActivo(int indice) =>
            indice >= 0 && indice < arcosSonido.Length && relojArcos[indice] > 0f &&
            arcosSonido[indice] && arcosSonido[indice].activeInHierarchy;

        public bool TieneHuellaQuietaActiva(int indice) =>
            indice >= 0 && indice < huellasGolpe.Length && relojHuellas[indice] > 0f &&
            huellasGolpe[indice] && huellasGolpe[indice].activeInHierarchy;

        public bool TieneResonanciaVisualActiva(int indice) =>
            TieneArcoAnimadoActivo(indice) || TieneHuellaQuietaActiva(indice);

        public Transform ObtenerArcoResonancia(int indice) =>
            indice >= 0 && indice < arcosSonido.Length && arcosSonido[indice] ? arcosSonido[indice].transform : null;

        public Transform ObtenerHuellaQuieta(int indice) =>
            indice >= 0 && indice < huellasGolpe.Length && huellasGolpe[indice] ? huellasGolpe[indice].transform : null;

        public float TiempoRestanteResonancia(int indice)
        {
            if (indice < 0 || indice >= relojArcos.Length) return 0f;
            return Mathf.Max(relojArcos[indice], relojHuellas[indice]);
        }

        public Vector3 PosicionDelEscondite =>
            huyendo ? posRodante : (SartenMuda ? SartenMuda.PuntoAnclaMundo : new Vector3(-0.7f, 1.5f, 24.4f));

        public Transform PuntoDeAyuda =>
            huyendo && sartenRodante ? sartenRodante : (SartenMuda ? SartenMuda.transform : null);

        public void FijarModoSoloTirar(bool soloTirar) => modoSoloTirar = soloTirar;

        public BusquedaSarten(
            CosaTirable[] dosCuerdas,
            CosaTirable[] ochoSartenes,
            DibujoSueltoMercado dibujo,
            AudioSource sfx,
            BancoSonidoMercado bancoSonido,
            Transform contenedor,
            Action onAvance)
        {
            cuerdas = dosCuerdas ?? Array.Empty<CosaTirable>();
            sartenes = ochoSartenes ?? Array.Empty<CosaTirable>();
            dibujoSarten = dibujo;
            fuenteSfx = sfx;
            banco = bancoSonido;
            contenedorDinamico = contenedor;
            alAvanzar = onAvance;

            cuerdaProbada = new bool[cuerdas.Length];
            arcosSonido = new GameObject[sartenes.Length];
            relojArcos = new float[sartenes.Length];
            huellasGolpe = new GameObject[sartenes.Length];
            relojHuellas = new float[sartenes.Length];
            posBaseHuella = new Vector3[sartenes.Length];
            rotBaseHuella = new Quaternion[sartenes.Length];
            tieneBaseHuella = new bool[sartenes.Length];
            estadoDibujoObservado = dibujoSarten ? dibujoSarten.Estado : EstadoDibujoMercado.Oculto;

            for (int i = 0; i < cuerdas.Length; i++)
                if (cuerdas[i]) cuerdas[i].AlTirarPersonalizado = AlTirarDeCuerda;

            for (int i = 0; i < sartenes.Length; i++)
            {
                if (!sartenes[i]) continue;
                sartenes[i].AlTirarPersonalizado = AlTirarDeSarten;
                arcosSonido[i] = CrearArcosResonancia(sartenes[i].transform);
                RegistrarBaseHuella(i);
                huellasGolpe[i] = CrearHuellaGolpeQuieta(i);
            }

            AsegurarRastro();
        }

        public void LimpiarRastro()
        {
            if (rastro) rastro.Limpiar();
            LimpiarResonancias();
        }

        public void LimpiarResonancias()
        {
            for (int i = 0; i < relojArcos.Length; i++)
                LimpiarResonanciaEn(i);
        }

        public void LiberarRecursos()
        {
            LimpiarResonancias();
            OcultarSartenRodante();
            if (sartenRodante)
            {
                DestruirObjeto(sartenRodante.gameObject);
                sartenRodante = null;
            }
            renderersRodante = Array.Empty<Renderer>();
            resalteRodanteAplicado = false;

            for (int i = 0; i < arcosSonido.Length; i++)
            {
                if (!arcosSonido[i]) continue;
                DestruirObjeto(arcosSonido[i]);
                arcosSonido[i] = null;
            }

            for (int i = 0; i < huellasGolpe.Length; i++)
            {
                if (!huellasGolpe[i]) continue;
                DestruirObjeto(huellasGolpe[i]);
                huellasGolpe[i] = null;
            }

            if (rastro)
            {
                rastro.LiberarRecursos();
                DestruirObjeto(rastro.gameObject);
                rastro = null;
            }

            for (int i = 0; i < materialesCreados.Count; i++)
            {
                Material m = materialesCreados[i];
                if (!m) continue;
                DestruirObjeto(m);
            }
            materialesCreados.Clear();
            matEcoSarten = null;
            matHuellaTinta = null;
            matHuellaPapel = null;
        }

        public float DistanciaA(Vector3 posicion) =>
            Vector2.Distance(new Vector2(posicion.x, posicion.z), new Vector2(PosicionDelEscondite.x, PosicionDelEscondite.z));

        public bool EstaCerca(Vector3 posicion, float radio = 9.5f) => DistanciaA(posicion) <= radio;

        /// <summary>Indica si el jugador ya tiró de la cuerda donde cuelga la sartén muda y pudo oír cuál no suena.</summary>
        public bool SartenMudaDelatadaPorSonido
        {
            get
            {
                int idxCuerda = indiceMuda / 4;
                return idxCuerda >= 0 && idxCuerda < cuerdaProbada.Length && cuerdaProbada[idxCuerda];
            }
        }

        /// <summary>
        /// Señal estrictamente observable tras tirar de la cuerda de una sartén:
        /// devuelve null si aún no se probó su cuerda, true si sonó metálica y false si se quedó muda.
        /// </summary>
        public bool? SonoAlTirarDeCuerda(CosaTirable sarten)
        {
            int idx = Array.IndexOf(sartenes, sarten);
            if (idx < 0) return null;
            int idxCuerda = idx / 4;
            if (idxCuerda < 0 || idxCuerda >= cuerdaProbada.Length || !cuerdaProbada[idxCuerda]) return null;
            return idx != indiceMuda;
        }

        public bool SartenRodanteVisible => huyendo && sartenRodante && sartenRodante.gameObject.activeInHierarchy;

        public void ReiniciarConSemilla(int semilla)
        {
            encontrada = false;
            huyendo = false;
            descansando = false;
            relojFaseHuida = 0f;
            relojTotalHuida = 0f;
            estadoDibujoObservado = dibujoSarten ? dibujoSarten.Estado : EstadoDibujoMercado.Oculto;
            OcultarSartenRodante();
            LimpiarRastro();

            Array.Clear(cuerdaProbada, 0, cuerdaProbada.Length);
            if (sartenes.Length == 0) return;

            indiceMuda = Mathf.Abs(semilla * 3 + 1) % sartenes.Length;

            for (int i = 0; i < sartenes.Length; i++)
            {
                CosaTirable s = sartenes[i];
                if (!s) continue;
                s.gameObject.SetActive(true);
                s.HabilitadaParaTirar = true;
                s.ReiniciarEstadoVisual();
                LimpiarResonanciaEn(i);
                RefrescarBaseHuellaSiEnReposo(i);

                // La sartén muda es ligeramente más delgada de perfil (papel recortado).
                Transform modelo = s.Colgantes is { Length: > 0 } ? s.Colgantes[0] : null;
                if (modelo)
                {
                    modelo.gameObject.SetActive(true);
                    modelo.localScale = i == indiceMuda ? new Vector3(1f, 1f, 0.25f) : Vector3.one;
                }
            }
        }

        public void MarcarYaResueltaPorProgreso()
        {
            encontrada = true;
            huyendo = false;
            descansando = false;
            estadoDibujoObservado = dibujoSarten ? dibujoSarten.Estado : EstadoDibujoMercado.Oculto;
            OcultarSartenRodante();
            LimpiarRastro();
            if (SartenMuda)
            {
                SartenMuda.HabilitadaParaTirar = false;
                SartenMuda.gameObject.SetActive(false);
            }
        }

        /// <summary>Permite atrapar la sartén rodante al pulsar el botón cerca de ella mientras descansa o por delante.</summary>
        public bool IntentarAtraparRodantePorBoton(Vector3 posFigura)
        {
            if (!huyendo || encontrada || relojTotalHuida < 1.50f) return false;
            if (Mathf.Abs(posFigura.y - posRodante.y) > DesnivelMaximoCaptura) return false;
            float d = Vector2.Distance(new Vector2(posFigura.x, posFigura.z), new Vector2(posRodante.x, posRodante.z));
            if (d > 2.85f) return false;
            if (descansando || EstaPorDelante(posFigura))
            {
                CompletarCaptura();
                return true;
            }
            return false;
        }

        public void Actualizar(float dt, Transform figura, Camera camara, IReadOnlyList<CompradorDelMercado> gente)
        {
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            SincronizarLimpiezaPorDibujo();
            SincronizarModoResonancia(reducir);

            if (dt <= 0f)
            {
                if (huyendo && !encontrada && sartenRodante)
                    AplicarResalteSartenRodante(true);
                return;
            }

            // En modo normal expande y desvanece los arcos animados de las sartenes que sí sonaron;
            // en movimiento reducido conserva inmóviles las huellas de golpe hasta su caducidad.
            ActualizarResonancias(dt, reducir);

            if (!huyendo || encontrada || !sartenRodante)
            {
                if (rastro) rastro.Avanzar(dt);
                return;
            }

            relojFaseHuida += dt;
            relojTotalHuida += dt;

            if (figura && (descansando || relojTotalHuida >= 2.20f) &&
                Mathf.Abs(figura.position.y - posRodante.y) <= DesnivelMaximoCaptura)
            {
                float dFig = Vector2.Distance(new Vector2(figura.position.x, figura.position.z), new Vector2(posRodante.x, posRodante.z));
                // Se atrapa acercándose por delante (cortándole el paso) o cuando descansa.
                if ((descansando && dFig <= 2.15f) || (!descansando && dFig <= 1.85f && EstaPorDelante(figura.position)))
                {
                    CompletarCaptura();
                    return;
                }
            }

            AplicarResalteSartenRodante(true);

            if (descansando)
            {
                // Al descansar no añade marcas, pero las existentes siguen su vida útil.
                if (rastro) rastro.Avanzar(dt);

                // Se bambolea quieta tomando aliento antes de volver a rodar.
                float vaiven = reducir ? 0f : Mathf.Sin(relojFaseHuida * 10f) * 14f;
                sartenRodante.position = new Vector3(posRodante.x, 0.32f, posRodante.z);
                sartenRodante.rotation = Quaternion.LookRotation(dirRodante, Vector3.up) * Quaternion.Euler(0f, 0f, vaiven);
                if (relojFaseHuida >= DuracionDescanso)
                {
                    descansando = false;
                    relojFaseHuida = 0f;
                    if (figura)
                    {
                        Vector3 huir = posRodante - figura.position;
                        huir.y = 0f;
                        if (huir.sqrMagnitude > 0.05f) dirRodante = huir.normalized;
                    }
                    ReproducirSonido(banco != null ? banco.sorpresaRodar : null, 0.58f, 1.05f);
                }
                return;
            }

            // Rueda por la nave y rebota en cajas y columnas.
            float paso = VelocidadHuida * dt;
            bool reboto = false;
            Vector3 origenRayo = new(posRodante.x, 0.42f, posRodante.z);
            if (Physics.SphereCast(origenRayo, 0.32f, dirRodante, out RaycastHit hit, paso + 0.35f, OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore))
            {
                Vector3 n = hit.normal;
                n.y = 0f;
                if (n.sqrMagnitude > 0.01f)
                {
                    dirRodante = Vector3.Reflect(dirRodante, n.normalized).normalized;
                    dirRodante = Quaternion.Euler(0f, AzarAngulo(), 0f) * dirRodante;
                    if (figura && relojTotalHuida < 3.6f)
                    {
                        Vector3 haciaFig = figura.position - posRodante;
                        haciaFig.y = 0f;
                        if (haciaFig.sqrMagnitude > 0.1f && Vector3.Dot(dirRodante, haciaFig.normalized) > 0.45f)
                            dirRodante = Quaternion.Euler(0f, 75f, 0f) * dirRodante;
                    }
                    ReproducirSonido(banco != null ? banco.tirarCajas : null, 0.52f, 1.15f);
                    reboto = true;
                }
            }

            posRodante += dirRodante * paso;
            if (posRodante.x < MinX || posRodante.x > MaxX)
            {
                posRodante.x = Mathf.Clamp(posRodante.x, MinX, MaxX);
                dirRodante.x = -dirRodante.x;
                ReproducirSonido(banco != null ? banco.sorpresaRodar : null, 0.48f, 1.1f);
                reboto = true;
            }
            if (posRodante.z < MinZ || posRodante.z > MaxZ)
            {
                posRodante.z = Mathf.Clamp(posRodante.z, MinZ, MaxZ);
                dirRodante.z = -dirRodante.z;
                ReproducirSonido(banco != null ? banco.sorpresaRodar : null, 0.48f, 1.1f);
                reboto = true;
            }

            sartenRodante.position = new Vector3(posRodante.x, 0.34f, posRodante.z);
            if (!reducir)
                sartenRodante.rotation = Quaternion.LookRotation(dirRodante, Vector3.up) * Quaternion.Euler(relojFaseHuida * 520f, 90f, 0f);
            else
                sartenRodante.rotation = Quaternion.LookRotation(dirRodante, Vector3.up) * Quaternion.Euler(0f, 90f, 0f);

            if (rastro)
            {
                rastro.AvanzarTiempoInterno(dt);
                rastro.RegistrarPasoInterno(posRodante, dirRodante, reboto);
                rastro.SincronizarMalla();
            }

            if (relojFaseHuida >= DuracionRodar)
            {
                descansando = true;
                relojFaseHuida = 0f;
            }
        }

        bool AlTirarDeCuerda(CosaTirable cuerda, Vector3 origenFigura)
        {
            if (modoSoloTirar) return false;
            int idxCuerda = Array.IndexOf(cuerdas, cuerda);
            if (idxCuerda < 0) return false;

            Vector3 dir = (cuerda.PuntoAnclaMundo - origenFigura).normalized;
            cuerda.AplicarImpulsoDeFamilia(dir, fuenteSfx, banco, reproducirSonido: true);

            if (Activa) cuerdaProbada[idxCuerda] = true;

            // Balancea y hace sonar las sartenes de esta cuerda: todas cantan salvo la muda.
            int inicio = idxCuerda * 4;
            int fin = Mathf.Min(inicio + 4, sartenes.Length);
            for (int i = inicio; i < fin; i++)
            {
                CosaTirable s = sartenes[i];
                if (!s || !s.gameObject.activeInHierarchy) continue;
                s.AplicarImpulsoDeFamilia(dir, fuenteSfx, banco, reproducirSonido: false);

                if (Activa && !encontrada && !huyendo && i == indiceMuda)
                {
                    // La muda NO suena metálica: apenas un leve susurro de papel y ninguna resonancia visual.
                    LimpiarResonanciaEn(i);
                    ReproducirSonido(banco != null ? banco.sartenMuda : null, 0.55f, 1.0f);
                }
                else
                {
                    float pitch = 0.88f + (i % 4) * 0.09f;
                    ReproducirSonido(banco != null ? banco.sartenSuena : null, 0.52f, pitch);
                    ActivarResonanciaEn(i);
                }
            }
            return true;
        }

        bool AlTirarDeSarten(CosaTirable sarten, Vector3 origenFigura)
        {
            if (modoSoloTirar) return false;
            int idx = Array.IndexOf(sartenes, sarten);
            if (idx < 0) return false;

            Vector3 dir = (sarten.PuntoAnclaMundo - origenFigura);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            dir.Normalize();

            if (!Activa || encontrada || huyendo || idx != indiceMuda)
            {
                sarten.AplicarImpulsoDeFamilia(dir, fuenteSfx, banco, reproducirSonido: false);
                ReproducirSonido(banco != null ? banco.sartenSuena : null, 0.78f, 0.90f + (idx % 4) * 0.08f);
                ActivarResonanciaEn(idx);
                return true;
            }

            // Al tirar de la que no suena, cae y huye rodando por la nave.
            LimpiarResonancias();
            int idxCuerda = idx / 4;
            if (idxCuerda >= 0 && idxCuerda < cuerdaProbada.Length)
                cuerdaProbada[idxCuerda] = true;
            sarten.FijarResalte(false);
            sarten.HabilitadaParaTirar = false;
            sarten.gameObject.SetActive(false);

            AsegurarRastro();
            AsegurarSartenRodante(sarten);
            posRodante = new Vector3(
                Mathf.Clamp(sarten.PuntoAnclaMundo.x, MinX + 0.8f, MaxX - 0.8f),
                0.34f,
                Mathf.Clamp(sarten.PuntoAnclaMundo.z, MinZ + 0.8f, MaxZ - 0.8f));
            dirRodante = dir;
            huyendo = true;
            descansando = false;
            relojFaseHuida = 0f;
            relojTotalHuida = 0f;
            sartenRodante.position = posRodante;
            sartenRodante.gameObject.SetActive(true);
            AplicarResalteSartenRodante(true);

            if (rastro)
            {
                rastro.Limpiar();
                rastro.RegistrarPaso(posRodante, dirRodante, rebote: false);
            }

            ReproducirSonido(banco != null ? banco.sartenMuda : null, 0.82f, 1.0f);
            ReproducirSonido(banco != null ? banco.sorpresaRodar : null, 0.76f, 1.0f);
            alAvanzar?.Invoke();
            return true;
        }

        void CompletarCaptura()
        {
            encontrada = true;
            huyendo = false;
            descansando = false;
            OcultarSartenRodante();
            LimpiarRastro();

            if (dibujoSarten)
            {
                dibujoSarten.RevelarEn(new Vector3(posRodante.x, 0.90f, posRodante.z));
                estadoDibujoObservado = dibujoSarten.Estado;
            }

            ReproducirSonido(banco != null ? banco.gaviotaPapel : null, 0.82f, 0.96f);
            alAvanzar?.Invoke();
        }

        bool EstaPorDelante(Vector3 posFigura)
        {
            Vector3 haciaFig = posFigura - posRodante;
            haciaFig.y = 0f;
            if (haciaFig.sqrMagnitude < 0.01f) return true;
            return Vector3.Dot(dirRodante, haciaFig.normalized) > 0.22f;
        }

        void AsegurarRastro()
        {
            if (rastro) return;
            var go = new GameObject("RastroDeTintaSarten");
            if (contenedorDinamico) go.transform.SetParent(contenedorDinamico, false);
            rastro = go.AddComponent<RastroDeTintaSarten>();
            rastro.AsegurarPreparado(sartenRodante);
        }

        void AsegurarSartenRodante(CosaTirable plantilla)
        {
            if (sartenRodante) return;
            var go = new GameObject("SartenHuyendoRodando");
            if (contenedorDinamico) go.transform.SetParent(contenedorDinamico, false);
            sartenRodante = go.transform;
            Transform modeloOrig = plantilla && plantilla.Colgantes is { Length: > 0 } ? plantilla.Colgantes[0] : null;
            if (modeloOrig)
            {
                GameObject copia = UnityEngine.Object.Instantiate(modeloOrig.gameObject, sartenRodante, false);
                copia.transform.localPosition = new Vector3(0f, -0.26f, 0f);
                copia.transform.localRotation = Quaternion.identity;
                copia.transform.localScale = new Vector3(1.18f, 1.18f, 0.55f);
                copia.SetActive(true);
            }
            else
            {
                var disco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                DestruirObjeto(disco.GetComponent<Collider>());
                disco.transform.SetParent(sartenRodante, false);
                disco.transform.localScale = new Vector3(0.46f, 0.04f, 0.46f);
                var mr = disco.GetComponent<MeshRenderer>();
                if (mr)
                {
                    Shader sh = Shader.Find("PortSemblant/Grisalla");
                    if (sh)
                    {
                        var matDisco = new Material(sh) { name = "MatSartenRodanteRespaldo", hideFlags = HideFlags.HideAndDontSave };
                        matDisco.SetFloat(IdValor, 0.24f);
                        matDisco.SetFloat(IdPigmento, 3);
                        materialesCreados.Add(matDisco);
                        mr.sharedMaterial = matDisco;
                    }
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
            }
            OrigenEstable.Fijar(go);
            renderersRodante = go.GetComponentsInChildren<Renderer>(true);
            resalteRodanteAplicado = false;
            if (rastro) rastro.FijarTransformIgnorado(sartenRodante);
        }

        void AplicarResalteSartenRodante(bool activo)
        {
            if (activo)
                Shader.SetGlobalFloat(IdHayResalteTinta, 1f);

            if (resalteRodanteAplicado == activo && renderersRodante.Length > 0)
                return;

            resalteRodanteAplicado = activo;
            float valor = activo ? 1f : 0f;
            for (int i = 0; i < renderersRodante.Length; i++)
            {
                Renderer r = renderersRodante[i];
                if (!r) continue;
                r.GetPropertyBlock(bloqueResalteRodante);
                bloqueResalteRodante.SetFloat(IdResalteTinta, valor);
                r.SetPropertyBlock(bloqueResalteRodante);
            }
        }

        void OcultarSartenRodante()
        {
            AplicarResalteSartenRodante(false);
            if (sartenRodante) sartenRodante.gameObject.SetActive(false);
        }

        GameObject CrearArcosResonancia(Transform padre)
        {
            if (!matEcoSarten)
            {
                Shader sh = Shader.Find("PortSemblant/Grisalla");
                if (!sh) return null;
                matEcoSarten = new Material(sh) { name = "MatEcoSarten", hideFlags = HideFlags.HideAndDontSave };
                matEcoSarten.SetFloat(IdValor, 0.08f);
                matEcoSarten.SetFloat(IdPigmento, 3);
                materialesCreados.Add(matEcoSarten);
            }

            var raiz = new GameObject("EcoSonidoSarten");
            raiz.transform.SetParent(padre, false);
            raiz.transform.localPosition = new Vector3(0f, -0.78f, 0f);

            foreach (float lado in new[] { -1f, 1f })
            {
                for (int k = 0; k < 2; k++)
                {
                    var trazo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestruirObjeto(trazo.GetComponent<Collider>());
                    trazo.transform.SetParent(raiz.transform, false);
                    trazo.transform.localPosition = new Vector3(lado * (0.32f + k * 0.11f), 0f, 0f);
                    trazo.transform.localScale = new Vector3(0.025f, 0.22f + k * 0.10f, 0.025f);
                    trazo.transform.localRotation = Quaternion.Euler(0f, 0f, lado * (14f + k * 6f));
                    var mr = trazo.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = matEcoSarten;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
            }
            raiz.SetActive(false);
            return raiz;
        }

        void ActivarResonanciaEn(int indice)
        {
            if (indice < 0 || indice >= sartenes.Length) return;
            CosaTirable s = sartenes[indice];
            if (!s || !s.gameObject.activeInHierarchy)
            {
                LimpiarResonanciaEn(indice);
                return;
            }

            if (OpcionesDelJuego.ReducirMovimiento)
            {
                LimpiarArcoEn(indice);
                relojHuellas[indice] = DuracionHuellaQuieta;
                GameObject huella = huellasGolpe[indice];
                if (huella && !huella.activeSelf)
                {
                    if (!tieneBaseHuella[indice]) RegistrarBaseHuella(indice);
                    huella.transform.SetPositionAndRotation(posBaseHuella[indice], rotBaseHuella[indice]);
                    huella.transform.localScale = Vector3.one;
                    huella.SetActive(true);
                }
            }
            else
            {
                LimpiarHuellaEn(indice);
                relojArcos[indice] = DuracionArcosNormal;
                GameObject arco = arcosSonido[indice];
                if (arco)
                {
                    arco.transform.localScale = Vector3.one * EscalaInicialArcosNormal;
                    arco.SetActive(true);
                }
            }
        }

        void ActualizarResonancias(float dt, bool reducir)
        {
            for (int i = 0; i < relojArcos.Length; i++)
            {
                CosaTirable s = sartenes[i];
                if (!s || !s.gameObject.activeInHierarchy)
                {
                    if (relojArcos[i] > 0f || relojHuellas[i] > 0f)
                        LimpiarResonanciaEn(i);
                    continue;
                }

                if (relojArcos[i] > 0f)
                {
                    relojArcos[i] = Mathf.Max(0f, relojArcos[i] - dt);
                    if (arcosSonido[i])
                    {
                        bool vis = !reducir && relojArcos[i] > 0f;
                        arcosSonido[i].SetActive(vis);
                        if (vis)
                        {
                            float k = 1f - relojArcos[i] / DuracionArcosNormal;
                            arcosSonido[i].transform.localScale = Vector3.one * (EscalaInicialArcosNormal + k * AmplitudEscalaArcosNormal);
                        }
                    }
                }

                if (relojHuellas[i] > 0f)
                {
                    relojHuellas[i] = Mathf.Max(0f, relojHuellas[i] - dt);
                    if (relojHuellas[i] <= 0f)
                        LimpiarHuellaEn(i);
                }
            }
        }

        void SincronizarModoResonancia(bool reducir)
        {
            if (reducir)
            {
                for (int i = 0; i < relojArcos.Length; i++)
                {
                    if (relojArcos[i] <= 0f) continue;
                    LimpiarArcoEn(i);
                    bool esMudaActiva = Activa && !encontrada && !huyendo && i == indiceMuda;
                    if (!esMudaActiva && sartenes[i] && sartenes[i].gameObject.activeInHierarchy)
                    {
                        relojHuellas[i] = DuracionHuellaQuieta;
                        GameObject huella = huellasGolpe[i];
                        if (huella && !huella.activeSelf)
                        {
                            if (!tieneBaseHuella[i]) RegistrarBaseHuella(i);
                            huella.transform.SetPositionAndRotation(posBaseHuella[i], rotBaseHuella[i]);
                            huella.transform.localScale = Vector3.one;
                            huella.SetActive(true);
                        }
                    }
                }
            }
            else
            {
                for (int i = 0; i < relojHuellas.Length; i++)
                {
                    if (relojHuellas[i] > 0f || (huellasGolpe[i] && huellasGolpe[i].activeSelf))
                        LimpiarHuellaEn(i);
                }
            }
        }

        void SincronizarLimpiezaPorDibujo()
        {
            if (!dibujoSarten) return;
            EstadoDibujoMercado actual = dibujoSarten.Estado;
            if (actual == estadoDibujoObservado) return;
            estadoDibujoObservado = actual;
            if (actual == EstadoDibujoMercado.Llevado ||
                actual == EstadoDibujoMercado.Colgado ||
                actual == EstadoDibujoMercado.Consumido)
            {
                LimpiarResonancias();
            }
        }

        void LimpiarResonanciaEn(int indice)
        {
            LimpiarArcoEn(indice);
            LimpiarHuellaEn(indice);
        }

        void LimpiarArcoEn(int indice)
        {
            if (indice < 0 || indice >= relojArcos.Length) return;
            relojArcos[indice] = 0f;
            if (arcosSonido[indice])
            {
                arcosSonido[indice].SetActive(false);
                arcosSonido[indice].transform.localScale = Vector3.one * EscalaInicialArcosNormal;
            }
        }

        void LimpiarHuellaEn(int indice)
        {
            if (indice < 0 || indice >= relojHuellas.Length) return;
            relojHuellas[indice] = 0f;
            if (huellasGolpe[indice])
                huellasGolpe[indice].SetActive(false);
        }

        void RegistrarBaseHuella(int indice)
        {
            if (indice < 0 || indice >= sartenes.Length || !sartenes[indice]) return;
            posBaseHuella[indice] = sartenes[indice].PuntoAnclaMundo;
            rotBaseHuella[indice] = sartenes[indice].transform.rotation;
            tieneBaseHuella[indice] = true;
        }

        void RefrescarBaseHuellaSiEnReposo(int indice)
        {
            if (indice < 0 || indice >= sartenes.Length || !sartenes[indice]) return;
            CosaTirable s = sartenes[indice];
            int idxCuerda = indice / 4;
            CosaTirable cuerda = idxCuerda >= 0 && idxCuerda < cuerdas.Length ? cuerdas[idxCuerda] : null;
            bool cuerdaEnReposo = !cuerda || (!cuerda.Respondiendo && Mathf.Abs(cuerda.DesplazamientoActual) < 0.001f && cuerda.CederEnfoque < 0.001f);
            bool sartenEnReposo = !s.Respondiendo && Mathf.Abs(s.DesplazamientoActual) < 0.001f && s.CederEnfoque < 0.001f;
            if (cuerdaEnReposo && sartenEnReposo)
            {
                RegistrarBaseHuella(indice);
                if (huellasGolpe[indice])
                {
                    huellasGolpe[indice].transform.SetPositionAndRotation(posBaseHuella[indice], rotBaseHuella[indice]);
                    huellasGolpe[indice].transform.localScale = Vector3.one;
                }
            }
        }

        GameObject CrearHuellaGolpeQuieta(int indice)
        {
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) return null;

            if (!matHuellaTinta)
            {
                matHuellaTinta = new Material(sh) { name = "MatHuellaGolpeSartenTinta", hideFlags = HideFlags.HideAndDontSave };
                matHuellaTinta.SetFloat(IdValor, 0.04f);
                matHuellaTinta.SetFloat(IdPigmento, 3);
                materialesCreados.Add(matHuellaTinta);
            }

            if (!matHuellaPapel)
            {
                matHuellaPapel = new Material(sh) { name = "MatHuellaGolpeSartenPapel", hideFlags = HideFlags.HideAndDontSave };
                matHuellaPapel.SetFloat(IdValor, 0.94f);
                matHuellaPapel.SetFloat(IdPigmento, 3);
                // Usa el modo tiza del propio shader Grisalla para conservar contraste de papel incluso en sombra (cuerda este).
                matHuellaPapel.EnableKeyword("_TRAZOTEXTO_ON");
                matHuellaPapel.SetTexture(IdMainTex, Texture2D.whiteTexture);
                matHuellaPapel.SetFloat(IdValorTrazo, 0.96f);
                materialesCreados.Add(matHuellaPapel);
            }

            // Vive bajo contenedorDinamico (fijo en el mundo) para garantizar inmovilidad absoluta
            // aunque la cuerda o las sartenes aún amortigüen su impulso o cedan al enfoque.
            var raiz = new GameObject("HuellaGolpeSarten_" + indice);
            if (contenedorDinamico) raiz.transform.SetParent(contenedorDinamico, false);
            raiz.transform.SetPositionAndRotation(posBaseHuella[indice], rotBaseHuella[indice]);
            raiz.transform.localScale = Vector3.one;

            // Dos arcos quietos concéntricos de alto contraste (papel tiza + tinta profunda) abrazando el borde
            // y marca de golpe bajo el fondo de la sartén para lectura en color, gris y desde cualquier ángulo.
            foreach (float lado in new[] { -1f, 1f })
            {
                CrearPiezaHuella(raiz.transform, "PapelCentro", new Vector3(lado * 0.335f, -0.02f, 0f), new Vector3(0.048f, 0.175f, 0.038f), 0f, matHuellaPapel);
                CrearPiezaHuella(raiz.transform, "PapelArriba", new Vector3(lado * 0.292f, 0.145f, 0f), new Vector3(0.042f, 0.115f, 0.038f), lado * 28f, matHuellaPapel);
                CrearPiezaHuella(raiz.transform, "PapelAbajo", new Vector3(lado * 0.292f, -0.185f, 0f), new Vector3(0.042f, 0.115f, 0.038f), -lado * 28f, matHuellaPapel);

                CrearPiezaHuella(raiz.transform, "TintaCentro", new Vector3(lado * 0.412f, -0.02f, 0f), new Vector3(0.036f, 0.21f, 0.046f), 0f, matHuellaTinta);
                CrearPiezaHuella(raiz.transform, "TintaArriba", new Vector3(lado * 0.362f, 0.182f, 0f), new Vector3(0.032f, 0.115f, 0.044f), lado * 30f, matHuellaTinta);
                CrearPiezaHuella(raiz.transform, "TintaAbajo", new Vector3(lado * 0.362f, -0.222f, 0f), new Vector3(0.032f, 0.115f, 0.044f), -lado * 30f, matHuellaTinta);
            }

            CrearPiezaHuella(raiz.transform, "GolpeInferiorPapel", new Vector3(0f, -0.325f, 0f), new Vector3(0.21f, 0.048f, 0.076f), 0f, matHuellaPapel);
            CrearPiezaHuella(raiz.transform, "GolpeInferiorTinta", new Vector3(0f, -0.390f, 0f), new Vector3(0.145f, 0.034f, 0.060f), 0f, matHuellaTinta);

            OrigenEstable.Fijar(raiz);
            raiz.SetActive(false);
            return raiz;
        }

        static void CrearPiezaHuella(Transform padre, string nombre, Vector3 posLocal, Vector3 escalaLocal, float giroZ, Material mat)
        {
            var pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pieza.name = nombre;
            DestruirObjeto(pieza.GetComponent<Collider>());
            pieza.transform.SetParent(padre, false);
            pieza.transform.localPosition = posLocal;
            pieza.transform.localScale = escalaLocal;
            pieza.transform.localRotation = Quaternion.Euler(0f, 0f, giroZ);
            var mr = pieza.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        static void DestruirObjeto(UnityEngine.Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }

        void ReproducirSonido(AudioClip clip, float volBase, float pitch)
        {
            if (!fuenteSfx || !clip) return;
            float vol = Mathf.Clamp01(volBase * MezcladorDeVolumen.Voces);
            if (vol <= 0.001f) return;
            float prev = fuenteSfx.pitch;
            fuenteSfx.pitch = pitch;
            fuenteSfx.PlayOneShot(clip, vol);
            fuenteSfx.pitch = prev;
        }

        float AzarAngulo()
        {
            semillaRebote = unchecked(semillaRebote * 1103515245 + 12345) & 0x7fffffff;
            return ((semillaRebote % 50) - 25f);
        }
    }
}
