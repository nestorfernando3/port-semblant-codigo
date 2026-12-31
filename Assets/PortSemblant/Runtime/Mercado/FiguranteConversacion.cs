using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Postura base de cada figurante en los recovecos para evitar parejas rígidas idénticas.
    /// </summary>
    public enum PosturaFigurante
    {
        DePie = 0,
        Sentado = 1,
        Pintando = 2,
        Apoyado = 3,
        Agachado = 4,
        InclinadoMesa = 5,
    }

    /// <summary>
    /// Persona figurante de un recoveco del Mercado (sin UsoDato ni HabitanteEnEscena).
    /// Adopta una postura propia (sentado, pintando, apoyado, agachado, inclinado o de pie),
    /// retira herramientas de otro barrio en Objeto.D/I, gesticula con ambas manos al hablar,
    /// asiente o se ríe al escuchar, emite murmullo espacial y tirita con vaho cerca del hielo.
    /// </summary>
    [DefaultExecutionOrder(22)]
    public sealed class FiguranteConversacion : MonoBehaviour
    {
        [SerializeField] int semillaVoz = 11;
        [SerializeField] bool sentado;
        [SerializeField] PosturaFigurante postura = PosturaFigurante.DePie;

        EsqueletoPersonaje esqueleto;
        Transform cabezaCache;
        MurmulloDeVoz murmullo;
        Transform companero;

        static Camera camaraCacheEstatica;
        static int fotogramaCamaraCache = -1;
        const float DistanciaDormirCuad = 42f * 42f;

        bool hablando;
        bool escuchando;
        float relojGesto;
        float intensidadFrio;
        float relojVaho;
        float pesoHabla;
        bool poseEstaticaAplicada;

        Transform[] bolitasVaho;
        float[] edadVaho;
        Vector3[] velVaho;
        Material matVaho;

        public int SemillaVoz => semillaVoz;
        public bool Sentado => postura == PosturaFigurante.Sentado || sentado;
        public PosturaFigurante Postura => postura == PosturaFigurante.DePie && sentado ? PosturaFigurante.Sentado : postura;
        public bool Hablando => hablando;
        public bool Escuchando => escuchando;
        public bool EstaTiritando => intensidadFrio > 0.1f;
        public MurmulloDeVoz Murmullo => murmullo;
        public float AlturaGlobo => Postura switch
        {
            PosturaFigurante.Agachado => 1.50f,
            PosturaFigurante.Sentado => 1.66f,
            PosturaFigurante.InclinadoMesa => 1.80f,
            _ => 1.94f,
        };
        public Vector3 PosicionCabeza => cabezaCache
            ? cabezaCache.position
            : (esqueleto != null && esqueleto.Cabeza
                ? esqueleto.Cabeza.position
                : transform.position + Vector3.up * (AlturaGlobo - 0.30f));

        public void ConfigurarEnEditor(int semilla, bool estaSentado = false)
        {
            semillaVoz = semilla;
            sentado = estaSentado;
            postura = estaSentado ? PosturaFigurante.Sentado : PosturaFigurante.DePie;
        }

        public void ConfigurarEnEditor(int semilla, PosturaFigurante nuevaPostura)
        {
            semillaVoz = semilla;
            postura = nuevaPostura;
            sentado = nuevaPostura == PosturaFigurante.Sentado;
        }

        public void Preparar(Transform otroCompanero)
        {
            companero = otroCompanero;

            if (TryGetComponent(out HabitanteEnEscena hab))
                Destroy(hab);
            foreach (MonoBehaviour mb in GetComponents<MonoBehaviour>())
                if (mb is IComportamientoHabitante)
                    Destroy(mb);

            esqueleto = new EsqueletoPersonaje(transform);
            cabezaCache = esqueleto.Cabeza;
            OcultarAccesoriosDeOtroBarrio();
            AplicarPose(0f);
            poseEstaticaAplicada = false;
            OrigenEstable.Fijar(gameObject);

            if (!murmullo)
            {
                var boca = new GameObject("MurmulloVoz");
                boca.transform.SetParent(transform, false);
                boca.transform.localPosition = new Vector3(0f, AlturaGlobo - 0.36f, 0.10f);
                murmullo = boca.AddComponent<MurmulloDeVoz>();
                murmullo.Configurar(semillaVoz);
            }
        }

        void OnDestroy()
        {
            if (matVaho) Destroy(matVaho);
            if (bolitasVaho != null)
                for (int i = 0; i < bolitasVaho.Length; i++)
                    if (bolitasVaho[i]) Destroy(bolitasVaho[i].gameObject);
        }

        public void FijarTurno(bool estaHablando, bool estaEscuchando)
        {
            if (hablando != estaHablando || escuchando != estaEscuchando)
                poseEstaticaAplicada = false;
            hablando = estaHablando;
            escuchando = estaEscuchando;
            if (murmullo) murmullo.FijarHablando(estaHablando);
        }

        public void AplicarFrio(float intensidad, float dt)
        {
            float prev = intensidadFrio;
            intensidadFrio = Mathf.MoveTowards(intensidadFrio, Mathf.Clamp01(intensidad), dt * 3.0f);
            if (Mathf.Abs(intensidadFrio - prev) > 0.001f)
                poseEstaticaAplicada = false;
            ActualizarVaho(dt);
        }

        static Camera ObtenerCamaraActiva()
        {
            int frame = Time.frameCount;
            if (fotogramaCamaraCache != frame || !camaraCacheEstatica || !camaraCacheEstatica.isActiveAndEnabled)
            {
                fotogramaCamaraCache = frame;
                if (!camaraCacheEstatica || !camaraCacheEstatica.isActiveAndEnabled)
                    camaraCacheEstatica = Camera.main;
            }
            return camaraCacheEstatica;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (dt <= 0f) return;
            if (!OpcionesDelJuego.ReducirMovimiento)
                relojGesto += dt;
            float prevPeso = pesoHabla;
            pesoHabla = Mathf.MoveTowards(pesoHabla, hablando ? 1f : 0f, dt * 4.8f);
            if (Mathf.Abs(pesoHabla - prevPeso) > 0.0005f)
                poseEstaticaAplicada = false;
        }

        void LateUpdate()
        {
            if (esqueleto == null) return;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            bool quietoEnReposo = !hablando && !escuchando && pesoHabla <= 0.001f && intensidadFrio <= 0.1f;

            if (reducir)
            {
                if (poseEstaticaAplicada) return;
                AplicarPose(0f);
                poseEstaticaAplicada = quietoEnReposo || Mathf.Abs(pesoHabla - (hablando ? 1f : 0f)) <= 0.001f;
                return;
            }

            poseEstaticaAplicada = false;
            if (quietoEnReposo)
            {
                Camera cam = ObtenerCamaraActiva();
                if (cam && (cam.transform.position - transform.position).sqrMagnitude > DistanciaDormirCuad)
                    return;
            }

            AplicarPose(relojGesto);
        }

        void OcultarAccesoriosDeOtroBarrio()
        {
            if (esqueleto == null) return;
            Transform objD = esqueleto.ObtenerTransform("Objeto.D");
            if (objD) objD.localScale = Vector3.zero;
            Transform objI = esqueleto.ObtenerTransform("Objeto.I");
            if (objI) objI.localScale = Vector3.zero;
        }

        void AplicarPose(float t)
        {
            PosturaFigurante pActual = Postura;
            float fase = semillaVoz * 1.37f;
            float lado = (semillaVoz % 2 == 0) ? 1f : -1f;
            float respiro = t > 0f ? Mathf.Sin(t * 1.35f + fase) : 0f;
            float cad = t * 4.6f + fase;
            float pulsoHabla = t > 0f ? (Mathf.Sin(cad) * 0.62f + Mathf.Sin(cad * 1.62f + 0.9f) * 0.38f) : 0.45f;
            float contraHabla = t > 0f ? Mathf.Cos(cad * 0.78f + 0.7f) : -0.30f;
            float peso = pesoHabla;

            // Quien escucha asiente con ritmo orgánico y suelta risas breves (hombros suben y bajan, cabeza atrás).
            float asiente = 0f;
            float risa = 0f;
            if (escuchando && !hablando && t > 0f)
            {
                float cicloRisa = Mathf.Sin(t * 0.72f + fase);
                float envRisa = Mathf.SmoothStep(0.62f, 0.96f, cicloRisa);
                risa = envRisa * Mathf.Sin(t * 11.5f + fase);
                asiente = (1f - envRisa) * Mathf.Sin(t * 2.4f + fase) * 7.5f;
            }

            PoseArticulada pose = PoseBase(pActual, respiro, lado, t, fase);

            // Gesticulación clara de manos, antebrazos y torso al hablar.
            if (peso > 0.01f)
            {
                pose.Pecho += new Vector3(peso * (3.5f + pulsoHabla * 3.8f), peso * contraHabla * 6.0f, 0f);
                pose.Cabeza += new Vector3(peso * pulsoHabla * 7.5f, peso * contraHabla * 9.5f, peso * lado * 3.5f);

                pose.HombroD += new Vector3(0f, 0f, peso * (8f + pulsoHabla * 5f));
                pose.BrazoD += new Vector3(
                    -peso * (32f + pulsoHabla * 16f),
                    -peso * (14f + contraHabla * 10f),
                    peso * (24f + pulsoHabla * 14f));
                pose.AntebrazoD += new Vector3(
                    -peso * (44f - pulsoHabla * 18f),
                    peso * (16f + pulsoHabla * 10f),
                    peso * (16f + contraHabla * 8f));
                pose.ManoD += new Vector3(peso * pulsoHabla * 22f, peso * contraHabla * 18f, peso * 10f);

                pose.HombroI += new Vector3(0f, 0f, -peso * (6f + contraHabla * 4f));
                pose.BrazoI += new Vector3(
                    -peso * (20f + contraHabla * 12f),
                    peso * (10f + pulsoHabla * 8f),
                    -peso * (16f + contraHabla * 10f));
                pose.AntebrazoI += new Vector3(
                    -peso * (30f + contraHabla * 14f),
                    -peso * (12f + pulsoHabla * 8f),
                    -peso * 10f);
                pose.ManoI += new Vector3(peso * contraHabla * 18f, -peso * pulsoHabla * 14f, 0f);
            }
            else if (escuchando)
            {
                pose.Cabeza += new Vector3(asiente - Mathf.Abs(risa) * 7.0f, 0f, risa * 3.2f);
                pose.Pecho += new Vector3(risa * 3.0f, 0f, 0f);
                pose.HombroD += new Vector3(0f, 0f, Mathf.Abs(risa) * 7.5f);
                pose.HombroI += new Vector3(0f, 0f, -Mathf.Abs(risa) * 7.5f);
            }

            Vector3 miradaPecho = Vector3.zero;
            Vector3 miradaCabeza = Vector3.zero;
            if (companero && (escuchando || hablando))
            {
                Vector3 dir = (companero.position + Vector3.up * (AlturaGlobo - 0.34f)) - PosicionCabeza;
                Vector3 localDir = transform.InverseTransformDirection(dir);
                float yaw = Mathf.Clamp(Mathf.Atan2(localDir.x, Mathf.Max(0.25f, localDir.z)) * Mathf.Rad2Deg, -40f, 40f);
                miradaPecho = new Vector3(0f, yaw * 0.28f, 0f);
                miradaCabeza = new Vector3(0f, yaw * 0.72f, 0f);
            }

            if (intensidadFrio > 0.1f && !OpcionesDelJuego.ReducirMovimiento)
            {
                float tiritera = Mathf.Sin(Time.time * 34f + semillaVoz) * 5.8f * intensidadFrio;
                pose.Cabeza += new Vector3(0f, tiritera, tiritera * 0.45f);
                pose.Pecho += new Vector3(4f * intensidadFrio, 0f, Mathf.Sin(Time.time * 30f + semillaVoz) * 2.2f * intensidadFrio);
                pose.HombroD += new Vector3(0f, 0f, 10f * intensidadFrio);
                pose.HombroI += new Vector3(0f, 0f, -10f * intensidadFrio);
            }

            esqueleto.Aplicar(in pose, miradaPecho, miradaCabeza);
        }

        static PoseArticulada PoseBase(PosturaFigurante p, float respiro, float lado, float t, float fase)
        {
            switch (p)
            {
                case PosturaFigurante.Sentado:
                    return new PoseArticulada
                    {
                        DesplazamientoCadera = new Vector3(0f, -0.34f, 0.04f),
                        Cadera = new Vector3(6f, lado * 5f, 0f),
                        Columna = new Vector3(9f + respiro * 0.8f, 0f, lado * 2f),
                        Pecho = new Vector3(4f + respiro * 1.0f, 0f, 0f),
                        Cuello = new Vector3(-4f, 0f, 0f),
                        Cabeza = new Vector3(-2f, 0f, lado * 3f),
                        HombroD = new Vector3(2f, 0f, -4f),
                        BrazoD = new Vector3(-16f, -4f, -24f),
                        AntebrazoD = new Vector3(-48f, 8f, -6f),
                        HombroI = new Vector3(2f, 0f, 4f),
                        BrazoI = new Vector3(-16f, 4f, 24f),
                        AntebrazoI = new Vector3(-46f, -8f, 6f),
                        MusloD = new Vector3(-84f, 8f, 5f),
                        PiernaD = new Vector3(84f, 0f, 0f),
                        PieD = new Vector3(-4f, 6f, 0f),
                        MusloI = new Vector3(-84f, -8f, -5f),
                        PiernaI = new Vector3(84f, 0f, 0f),
                        PieI = new Vector3(-4f, -6f, 0f),
                    };

                case PosturaFigurante.Pintando:
                    float pincelada = t > 0f ? Mathf.Sin(t * 2.2f + fase) : 0.3f;
                    return new PoseArticulada
                    {
                        DesplazamientoCadera = new Vector3(0f, -0.04f, 0.02f),
                        Cadera = new Vector3(3f, -12f, -3f),
                        Columna = new Vector3(7f + respiro * 0.7f, 6f, -2f),
                        Pecho = new Vector3(4f + respiro * 0.8f, 10f, 0f),
                        Cuello = new Vector3(-4f, -4f, -4f),
                        Cabeza = new Vector3(-2f + pincelada * 3f, -6f, -5f),
                        // Brazo derecho alzado trazando pinceladas sobre el lienzo; izquierdo sujetando paleta imaginaria.
                        HombroD = new Vector3(-4f, 6f, 10f),
                        BrazoD = new Vector3(-56f + pincelada * 8f, -8f, 16f + pincelada * 6f),
                        AntebrazoD = new Vector3(-34f - pincelada * 12f, 10f, 12f),
                        ManoD = new Vector3(pincelada * 16f, 8f, 0f),
                        HombroI = new Vector3(4f, -4f, -4f),
                        BrazoI = new Vector3(-24f, 12f, 18f),
                        AntebrazoI = new Vector3(-52f, -14f, 14f),
                        MusloD = new Vector3(-10f, 8f, 5f),
                        PiernaD = new Vector3(14f, 0f, 0f),
                        PieD = new Vector3(-4f, 10f, 0f),
                        MusloI = new Vector3(-4f, -8f, -4f),
                        PiernaI = new Vector3(8f, 0f, 0f),
                        PieI = new Vector3(-4f, -8f, 0f),
                    };

                case PosturaFigurante.Apoyado:
                    return new PoseArticulada
                    {
                        DesplazamientoCadera = new Vector3(lado * 0.04f, -0.05f, -0.02f),
                        Cadera = new Vector3(-4f, lado * 14f, lado * 7f),
                        Columna = new Vector3(4f + respiro * 0.7f, -lado * 6f, -lado * 9f),
                        Pecho = new Vector3(2f + respiro * 0.9f, -lado * 6f, -lado * 5f),
                        Cuello = new Vector3(-2f, lado * 5f, lado * 5f),
                        Cabeza = new Vector3(0f, lado * 6f, lado * 6f),
                        HombroD = new Vector3(0f, 0f, -6f),
                        BrazoD = new Vector3(-18f, -10f, -20f),
                        AntebrazoD = new Vector3(-58f, 18f, -16f),
                        HombroI = new Vector3(0f, 0f, 8f),
                        BrazoI = new Vector3(-10f, 8f, 18f),
                        AntebrazoI = new Vector3(-34f, -12f, 12f),
                        MusloD = new Vector3(-8f, 10f, 7f),
                        PiernaD = new Vector3(12f, 0f, 0f),
                        PieD = new Vector3(-4f, 12f, 0f),
                        MusloI = new Vector3(-16f, -12f, -4f),
                        PiernaI = new Vector3(24f, 0f, 0f),
                        PieI = new Vector3(-6f, -10f, 0f),
                    };

                case PosturaFigurante.Agachado:
                    return new PoseArticulada
                    {
                        DesplazamientoCadera = new Vector3(0f, -0.44f, 0.08f),
                        Cadera = new Vector3(14f, lado * 6f, 0f),
                        Columna = new Vector3(22f + respiro * 0.8f, 0f, 0f),
                        Pecho = new Vector3(14f + respiro * 0.9f, 0f, 0f),
                        Cuello = new Vector3(-16f, 0f, 0f),
                        Cabeza = new Vector3(-16f, 0f, lado * 4f),
                        HombroD = new Vector3(4f, 0f, -4f),
                        BrazoD = new Vector3(-34f, -6f, -16f),
                        AntebrazoD = new Vector3(-44f, 10f, -4f),
                        HombroI = new Vector3(4f, 0f, 4f),
                        BrazoI = new Vector3(-28f, 6f, 18f),
                        AntebrazoI = new Vector3(-48f, -10f, 6f),
                        MusloD = new Vector3(-92f, 12f, 8f),
                        PiernaD = new Vector3(114f, 0f, 0f),
                        PieD = new Vector3(-20f, 10f, 0f),
                        MusloI = new Vector3(-74f, -10f, -6f),
                        PiernaI = new Vector3(96f, 0f, 0f),
                        PieI = new Vector3(-18f, -8f, 0f),
                    };

                case PosturaFigurante.InclinadoMesa:
                    return new PoseArticulada
                    {
                        DesplazamientoCadera = new Vector3(0f, -0.10f, 0.06f),
                        Cadera = new Vector3(12f, lado * 5f, 0f),
                        Columna = new Vector3(20f + respiro * 0.8f, 0f, 0f),
                        Pecho = new Vector3(14f + respiro * 0.9f, 0f, 0f),
                        Cuello = new Vector3(-14f, 0f, 0f),
                        Cabeza = new Vector3(-10f, 0f, lado * 3f),
                        HombroD = new Vector3(4f, 0f, -2f),
                        BrazoD = new Vector3(-38f, -6f, -14f),
                        AntebrazoD = new Vector3(-32f, 8f, -4f),
                        HombroI = new Vector3(4f, 0f, 2f),
                        BrazoI = new Vector3(-34f, 6f, 16f),
                        AntebrazoI = new Vector3(-30f, -8f, 4f),
                        MusloD = new Vector3(-18f, 8f, 6f),
                        PiernaD = new Vector3(26f, 0f, 0f),
                        PieD = new Vector3(-8f, 8f, 0f),
                        MusloI = new Vector3(-14f, -8f, -5f),
                        PiernaI = new Vector3(20f, 0f, 0f),
                        PieI = new Vector3(-6f, -8f, 0f),
                    };

                default: // DePie expresivo y asimétrico
                    return new PoseArticulada
                    {
                        DesplazamientoCadera = new Vector3(0f, -0.025f, 0f),
                        Cadera = new Vector3(2f, lado * 8f, lado * 3f),
                        Columna = new Vector3(4f + respiro * 0.8f, -lado * 4f, -lado * 2f),
                        Pecho = new Vector3(2f + respiro * 1.0f, 0f, 0f),
                        Cuello = new Vector3(-2f, 0f, 0f),
                        Cabeza = new Vector3(0f, 0f, lado * 4f),
                        HombroD = new Vector3(0f, 0f, -4f),
                        BrazoD = new Vector3(-10f, -4f, -26f),
                        AntebrazoD = new Vector3(-22f, 6f, -6f),
                        HombroI = new Vector3(0f, 0f, 4f),
                        BrazoI = new Vector3(-10f, 4f, 26f),
                        AntebrazoI = new Vector3(-20f, -6f, 6f),
                        MusloD = new Vector3(-6f, 6f, 4f),
                        PiernaD = new Vector3(9f, 0f, 0f),
                        PieD = new Vector3(-3f, 8f, 0f),
                        MusloI = new Vector3(-3f, -6f, -3f),
                        PiernaI = new Vector3(5f, 0f, 0f),
                        PieI = new Vector3(-2f, -6f, 0f),
                    };
            }
        }

        void ActualizarVaho(float dt)
        {
            bool emitir = intensidadFrio > 0.15f;
            if (emitir && bolitasVaho == null) CrearVaho();
            if (bolitasVaho == null) return;

            if (OpcionesDelJuego.ReducirMovimiento)
            {
                for (int i = 0; i < bolitasVaho.Length; i++)
                {
                    if (!bolitasVaho[i]) continue;
                    bool mostrar = emitir && i == 0;
                    if (mostrar)
                    {
                        bolitasVaho[i].position = PosicionCabeza + transform.forward * 0.28f - Vector3.up * 0.04f;
                        bolitasVaho[i].localScale = Vector3.one * 0.13f;
                    }
                    if (bolitasVaho[i].gameObject.activeSelf != mostrar)
                        bolitasVaho[i].gameObject.SetActive(mostrar);
                    edadVaho[i] = 99f;
                }
                return;
            }

            if (emitir)
            {
                relojVaho -= dt;
                if (relojVaho <= 0f)
                {
                    relojVaho = 0.78f;
                    int libre = 0;
                    for (int i = 0; i < edadVaho.Length; i++)
                        if (edadVaho[i] >= 1.15f) { libre = i; break; }
                    edadVaho[libre] = 0f;
                    bolitasVaho[libre].position = PosicionCabeza + transform.forward * 0.24f - Vector3.up * 0.06f;
                    velVaho[libre] = transform.forward * 0.30f + Vector3.up * 0.34f;
                    bolitasVaho[libre].gameObject.SetActive(true);
                }
            }

            for (int i = 0; i < bolitasVaho.Length; i++)
            {
                if (!bolitasVaho[i] || edadVaho[i] >= 1.15f) continue;
                edadVaho[i] += dt;
                float u = edadVaho[i] / 1.15f;
                if (u >= 1f)
                {
                    bolitasVaho[i].gameObject.SetActive(false);
                    continue;
                }
                bolitasVaho[i].position += velVaho[i] * dt;
                float esc = Mathf.Sin(u * Mathf.PI) * (0.13f + u * 0.10f);
                bolitasVaho[i].localScale = Vector3.one * Mathf.Max(0.01f, esc);
            }
        }

        void CrearVaho()
        {
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) return;
            matVaho = new Material(sh) { name = "MatVahoFigurante_" + semillaVoz, hideFlags = HideFlags.HideAndDontSave };
            matVaho.SetFloat("_Valor", 0.96f);
            matVaho.SetFloat("_Pigmento", 3);

            bolitasVaho = new Transform[4];
            edadVaho = new float[4];
            velVaho = new Vector3[4];
            for (int i = 0; i < bolitasVaho.Length; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                g.name = "VahoFigurante_" + i;
                Destroy(g.GetComponent<Collider>());
                var mr = g.GetComponent<MeshRenderer>();
                mr.sharedMaterial = matVaho;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                g.SetActive(false);
                bolitasVaho[i] = g.transform;
                edadVaho[i] = 99f;
            }
        }
    }
}
