using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Azoteas
{
    public enum AccionAzotea
    {
        Sabana = 0,
        Trenzar = 1,
        Cocinar = 2,
        Afinar = 3,
    }

    /// <summary>
    /// Coreografía humana entre dos personas sobre una azotea que conserva el color:
    /// poses con peso y pausas, contacto real de manos medido por debajo de 4 cm mediante IK de dos huesos,
    /// gesto pequeño y propio al llegar la figura, y dos composiciones fijas con movimiento reducido.
    /// </summary>
    [DefaultExecutionOrder(25)]
    public sealed class ParejaAzotea : MonoBehaviour
    {
        // Desfase corto de muñeca a centro de palma: mantiene la mano envolviendo el agarre
        // y la distancia real del hueso Mano al punto de contacto por debajo de 2,5 cm.
        const float DesfasePalma = 0.018f;
        const float DistanciaMaximaSabana = 28f;
        const float DistanciaMaximaSabanaCuad = DistanciaMaximaSabana * DistanciaMaximaSabana;

        [SerializeField] AccionAzotea accion;
        [SerializeField] Transform personaA;
        [SerializeField] Transform personaB;
        [SerializeField] float semilla = 3.1f;

        // Referencias de contacto reales según acción.
        [SerializeField] Transform contactoAI;
        [SerializeField] Transform contactoAD;
        [SerializeField] Transform contactoBI;
        [SerializeField] Transform contactoBD;
        [SerializeField] SabanaEntreDos sabana;
        [SerializeField] Transform objetoDinamico;   // cuchara en Cocinar, trenza en Trenzar, cuatro en Afinar
        [SerializeField] Transform puntoLlegada;     // hacia donde se orienta el gesto pequeño al llegar la figura

        EsqueletoPersonaje esqA;
        EsqueletoPersonaje esqB;

        Transform brazoAI, anteAI, manoAI, brazoAD, anteAD, manoAD;
        Transform brazoBI, anteBI, manoBI, brazoBD, anteBD, manoBD;

        // Posiciones locales iniciales de anclas para moverlas sin deriva.
        Vector3 baseAI, baseAD, baseBI, baseBD;
        Vector3 baseObjPos;
        Quaternion baseObjRot;
        bool inicializado;

        float tiempo;
        float pesoSaludo;
        bool figuraPresente;
        Transform objetivoMirada;
        bool forzadoParaCaptura;
        bool sabanaTieneEstado;
        bool ultimoReducirSabana;
        float ultimoSaludoSabana = -1f;

        public AccionAzotea Accion => accion;
        public Transform PersonaA => personaA;
        public Transform PersonaB => personaB;
        public float PesoSaludo => pesoSaludo;

        public void ConfigurarEnEditor(
            AccionAzotea nuevaAccion,
            Transform pA,
            Transform pB,
            Transform cAI,
            Transform cAD,
            Transform cBI,
            Transform cBD,
            Transform llegada,
            SabanaEntreDos mallaSabana = null,
            Transform dinamico = null,
            float nuevaSemilla = 3.1f)
        {
            accion = nuevaAccion;
            personaA = pA;
            personaB = pB;
            contactoAI = cAI;
            contactoAD = cAD;
            contactoBI = cBI;
            contactoBD = cBD;
            puntoLlegada = llegada;
            sabana = mallaSabana;
            objetoDinamico = dinamico;
            semilla = nuevaSemilla;
        }

        public void FijarLlegadaFigura(bool presente, Transform figura)
        {
            if (forzadoParaCaptura) return;
            figuraPresente = presente;
            objetivoMirada = figura;
        }

        /// <summary>Coloca la pareja en un instante y estado de saludo deterministas para capturas y pruebas.</summary>
        public void FijarParaCaptura(float tiempoFijo, float saludoFijo, Transform mirada = null)
        {
            AsegurarInicializado();
            forzadoParaCaptura = true;
            tiempo = tiempoFijo;
            pesoSaludo = Mathf.Clamp01(saludoFijo);
            figuraPresente = pesoSaludo > 0.5f;
            objetivoMirada = mirada;
            EvaluarYAplicar(reducir: false);
        }

        public void SoltarCaptura() => forzadoParaCaptura = false;

        /// <summary>
        /// Mide en espacio mundo la distancia máxima entre las manos reales (<c>Mano.I</c>/<c>Mano.D</c>)
        /// y sus puntos de contacto reales asignados.
        /// </summary>
        public float MedirDistanciaMaximaContacto(out string detalle)
        {
            AsegurarInicializado();
            float maxDist = 0f;
            string peor = "ninguno";

            void Comprobar(string etiqueta, Transform mano, Transform contacto)
            {
                if (!mano || !contacto) return;
                float d = Vector3.Distance(mano.position, contacto.position);
                if (d > maxDist)
                {
                    maxDist = d;
                    peor = $"{etiqueta}={d * 100f:F2} cm";
                }
            }

            Comprobar("A.ManoI", manoAI, contactoAI);
            Comprobar("A.ManoD", manoAD, contactoAD);
            Comprobar("B.ManoI", manoBI, contactoBI);
            Comprobar("B.ManoD", manoBD, contactoBD);

            detalle = $"{accion}: max {maxDist * 100f:F2} cm ({peor})";
            return maxDist;
        }

        void Awake() => AsegurarInicializado();

        void OnEnable()
        {
            AsegurarInicializado();
            EvaluarYAplicar(OpcionesDelJuego.ReducirMovimiento);
        }

        Camera camCache;
        bool poseReducidaAplicada;
        float ultimoPesoSaludoAplicado = -1f;
        const float DistanciaDormirParejaCuad = 42f * 42f;

        void LateUpdate()
        {
            if (forzadoParaCaptura) return;
            AsegurarInicializado();

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (reducir)
            {
                // Con movimiento reducido: dos composiciones fijas (trabajo o bienvenida) con transición discreta sin vaivén.
                float destino = figuraPresente ? 1f : 0f;
                pesoSaludo = Mathf.MoveTowards(pesoSaludo, destino, dt * 3.5f);
                if (poseReducidaAplicada && Mathf.Abs(pesoSaludo - ultimoPesoSaludoAplicado) < 0.0001f)
                    return;
                EvaluarYAplicar(true);
                poseReducidaAplicada = true;
                ultimoPesoSaludoAplicado = pesoSaludo;
                return;
            }

            poseReducidaAplicada = false;
            tiempo += dt;
            float destinoVivo = figuraPresente ? 1f : 0f;
            pesoSaludo = Mathf.MoveTowards(pesoSaludo, destinoVivo, dt * 1.45f);

            if (!figuraPresente && pesoSaludo <= 0.001f)
            {
                if (!camCache || !camCache.isActiveAndEnabled) camCache = Camera.main;
                if (camCache && (camCache.transform.position - transform.position).sqrMagnitude > DistanciaDormirParejaCuad)
                    return;
            }

            EvaluarYAplicar(false);
        }

        void AsegurarInicializado()
        {
            if (inicializado) return;
            inicializado = true;

            if (personaA)
            {
                LimpiarComponentesExternos(personaA);
                esqA = new EsqueletoPersonaje(personaA);
                OcultarObjetosPrefab(esqA);
                OrigenEstable.Fijar(personaA.gameObject);
                brazoAI = esqA.ObtenerTransform("Brazo.I");
                anteAI = esqA.ObtenerTransform("Antebrazo.I");
                manoAI = esqA.ObtenerTransform("Mano.I");
                brazoAD = esqA.ObtenerTransform("Brazo.D");
                anteAD = esqA.ObtenerTransform("Antebrazo.D");
                manoAD = esqA.ObtenerTransform("Mano.D");
            }

            if (personaB)
            {
                LimpiarComponentesExternos(personaB);
                esqB = new EsqueletoPersonaje(personaB);
                OcultarObjetosPrefab(esqB);
                OrigenEstable.Fijar(personaB.gameObject);
                brazoBI = esqB.ObtenerTransform("Brazo.I");
                anteBI = esqB.ObtenerTransform("Antebrazo.I");
                manoBI = esqB.ObtenerTransform("Mano.I");
                brazoBD = esqB.ObtenerTransform("Brazo.D");
                anteBD = esqB.ObtenerTransform("Antebrazo.D");
                manoBD = esqB.ObtenerTransform("Mano.D");
            }

            if (contactoAI) baseAI = contactoAI.localPosition;
            if (contactoAD) baseAD = contactoAD.localPosition;
            if (contactoBI) baseBI = contactoBI.localPosition;
            if (contactoBD) baseBD = contactoBD.localPosition;
            if (objetoDinamico)
            {
                baseObjPos = objetoDinamico.localPosition;
                baseObjRot = objetoDinamico.localRotation;
            }
        }

        static void LimpiarComponentesExternos(Transform raiz)
        {
            foreach (HabitanteEnEscena h in raiz.GetComponentsInChildren<HabitanteEnEscena>(true))
                h.enabled = false;
            foreach (MonoBehaviour mb in raiz.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb is IComportamientoHabitante)
                    mb.enabled = false;
            foreach (Collider col in raiz.GetComponentsInChildren<Collider>(true))
                col.enabled = false;
        }

        static void OcultarObjetosPrefab(EsqueletoPersonaje esq)
        {
            if (esq == null) return;
            Transform d = esq.ObtenerTransform("Objeto.D");
            if (d) d.localScale = Vector3.zero;
            Transform i = esq.ObtenerTransform("Objeto.I");
            if (i) i.localScale = Vector3.zero;
        }

        void EvaluarYAplicar(bool reducir)
        {
            if (esqA == null || esqB == null) return;

            // Con movimiento reducido fijamos t = 0,85 s (composición equilibrada clara y legible).
            float t = reducir ? 0.85f : tiempo;
            float saludo = Mathf.SmoothStep(0f, 1f, pesoSaludo);

            switch (accion)
            {
                case AccionAzotea.Sabana:
                    EvaluarSabana(t, saludo, reducir);
                    break;
                case AccionAzotea.Trenzar:
                    EvaluarTrenzar(t, saludo, reducir);
                    break;
                case AccionAzotea.Cocinar:
                    EvaluarCocinar(t, saludo, reducir);
                    break;
                case AccionAzotea.Afinar:
                    EvaluarAfinar(t, saludo, reducir);
                    break;
            }
        }

        // ---- 1. TENDER Y DOBLAR UNA SÁBANA ENTRE DOS ----
        void EvaluarSabana(float t, float saludo, bool reducir)
        {
            // Ciclo lento con pausas: alzar con la brisa, sostener, recoger un poco hacia el centro.
            float ciclo = Mathf.Sin(t * 0.72f + semilla);
            float alzar = Mathf.SmoothStep(-0.4f, 0.9f, 0.5f + 0.5f * ciclo) * (1f - saludo * 0.65f);
            float pliegue = Mathf.SmoothStep(0.25f, 0.95f, Mathf.Sin(t * 0.36f + 0.8f) * 0.5f + 0.5f) * (1f - saludo);
            float respiro = reducir ? 0f : Mathf.Sin(t * 1.25f) * 1.8f;

            // Dos personas de pie frente a frente, con peso apoyado ligeramente atrás al tensar la sábana.
            var poseA = new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.04f - alzar * 0.02f, -0.02f * alzar),
                Cadera = new Vector3(-3f, -5f + saludo * 14f, 0f),
                Columna = new Vector3(4f - alzar * 6f + respiro * 0.4f, saludo * 12f, 2f),
                Pecho = new Vector3(5f - alzar * 5f + respiro * 0.6f, saludo * 10f, -2f),
                Cuello = new Vector3(2f - alzar * 4f, saludo * 8f, 0f),
                Cabeza = new Vector3(4f - alzar * 6f, saludo * 12f, -3f),
                MusloD = new Vector3(-10f, 8f, 4f),
                PiernaD = new Vector3(14f, 0f, 0f),
                MusloI = new Vector3(-6f, -8f, -4f),
                PiernaI = new Vector3(10f, 0f, 0f),
            };

            var poseB = new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.045f - alzar * 0.015f, -0.01f * alzar),
                Cadera = new Vector3(-2f, 3f - saludo * 4f, 0f),
                Columna = new Vector3(6f - alzar * 4f + respiro * 0.4f, -saludo * 4f, -2f),
                Pecho = new Vector3(6f - alzar * 4f + respiro * 0.5f, -saludo * 4f, 2f),
                Cuello = new Vector3(2f - alzar * 3f, -saludo * 6f, 0f),
                Cabeza = new Vector3(4f - alzar * 5f, -saludo * 12f, 3f),
                MusloD = new Vector3(-8f, 6f, 4f),
                PiernaD = new Vector3(12f, 0f, 0f),
                MusloI = new Vector3(-11f, -8f, -4f),
                PiernaI = new Vector3(15f, 0f, 0f),
            };

            AplicarConMirada(esqA, personaA, poseA, saludo);
            AplicarConMirada(esqB, personaB, poseB, saludo * 0.72f);

            // Actualiza las cuatro esquinas reales de la sábana dentro del alcance cómodo de ambos cuerpos.
            float dy = -0.06f + alzar * 0.22f;
            float dx = -pliegue * 0.08f;
            if (contactoAI) contactoAI.localPosition = baseAI + new Vector3(dx, dy, pliegue * 0.06f);
            // Al llegar la figura, A tiende suavemente su punta derecha hacia la llegada.
            Vector3 gestoPunta = saludo > 0.01f ? new Vector3(saludo * 0.12f, saludo * 0.05f, -saludo * 0.09f) : Vector3.zero;
            if (contactoAD) contactoAD.localPosition = baseAD + new Vector3(-dx, dy, pliegue * 0.06f) + gestoPunta;
            if (contactoBI) contactoBI.localPosition = baseBI + new Vector3(dx, dy, -pliegue * 0.05f + saludo * 0.05f);
            if (contactoBD) contactoBD.localPosition = baseBD + new Vector3(-dx, dy, -pliegue * 0.05f + saludo * 0.05f);

            ResolverMano(personaA, brazoAI, anteAI, manoAI, contactoAI, izq: true);
            ResolverMano(personaA, brazoAD, anteAD, manoAD, contactoAD, izq: false);
            ResolverMano(personaB, brazoBI, anteBI, manoBI, contactoBI, izq: true);
            ResolverMano(personaB, brazoBD, anteBD, manoBD, contactoBD, izq: false);

            // La malla de sábana se ancla en las cuatro posiciones reales de las manos -> 0 cm de hueco.
            if (sabana && contactoAI && contactoAD && contactoBI && contactoBD && DebeActualizarSabana(saludo, reducir))
            {
                sabana.Actualizar(
                    contactoAI.position,
                    contactoAD.position,
                    contactoBI.position,
                    contactoBD.position,
                    t,
                    factorCaida: 1.15f - alzar * 0.35f + pliegue * 0.25f,
                    reducirMovimiento: reducir);
                sabanaTieneEstado = true;
                ultimoReducirSabana = reducir;
                ultimoSaludoSabana = saludo;
            }
        }

        bool DebeActualizarSabana(float saludo, bool reducir)
        {
            if (forzadoParaCaptura || !sabanaTieneEstado) return true;
            if (reducir && ultimoReducirSabana && Mathf.Abs(saludo - ultimoSaludoSabana) < 0.0001f)
                return false;
            if (!figuraPresente)
            {
                if (!camCache || !camCache.isActiveAndEnabled) camCache = Camera.main;
                if (camCache && (camCache.transform.position - sabana.transform.position).sqrMagnitude > DistanciaMaximaSabanaCuad)
                    return false;
            }
            return true;
        }

        // ---- 2. TRENZAR EL PELO ----
        void EvaluarTrenzar(float t, float saludo, bool reducir)
        {
            // Ritmo alterno y calmo de tejer mechones con pausas breves para alisar.
            float paso = t * 1.45f + semilla;
            float pausa = Mathf.SmoothStep(0.20f, 0.72f, Mathf.PerlinNoise(semilla, t * 0.22f));
            float teje = Mathf.Sin(paso) * pausa * (1f - saludo * 0.85f);
            float cruce = Mathf.Cos(paso * 0.5f) * pausa * (1f - saludo * 0.85f);
            float respiro = reducir ? 0f : Mathf.Sin(t * 1.1f) * 1.6f;

            // Persona B sentada cómodamente en el taburete bajo, levemente inclinada hacia delante.
            var poseB = new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.35f, 0.02f),
                Cadera = new Vector3(-6f, saludo * 14f, 0f),
                Columna = new Vector3(11f + respiro * 0.4f, saludo * 10f, 0f),
                Pecho = new Vector3(8f + respiro * 0.5f, saludo * 12f, 2f),
                Cuello = new Vector3(8f - saludo * 10f, saludo * 12f, 0f),
                Cabeza = new Vector3(10f - saludo * 14f, saludo * 16f, -3f),
                MusloD = new Vector3(-84f, 10f, 5f),
                PiernaD = new Vector3(86f, 0f, 0f),
                PieD = new Vector3(-4f, 6f, 0f),
                MusloI = new Vector3(-82f, -10f, -5f),
                PiernaI = new Vector3(84f, 0f, 0f),
                PieI = new Vector3(-4f, -6f, 0f),
            };

            // Persona A sentada un poco más alta detrás de B: al saludar levanta la vista sin apartar los hombros de la trenza.
            var poseA = new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.22f, 0.06f),
                Cadera = new Vector3(5f, 0f, 0f),
                Columna = new Vector3(15f + respiro * 0.4f - saludo * 2f, saludo * 4f, 0f),
                Pecho = new Vector3(12f + respiro * 0.5f - saludo * 2f, saludo * 5f, -2f),
                Cuello = new Vector3(4f - saludo * 12f, saludo * 10f, 0f),
                Cabeza = new Vector3(8f - saludo * 18f, saludo * 16f, 3f),
                MusloD = new Vector3(-70f, 24f, 10f),
                PiernaD = new Vector3(72f, 0f, 0f),
                MusloI = new Vector3(-68f, -24f, -10f),
                PiernaI = new Vector3(70f, 0f, 0f),
            };

            AplicarConMirada(esqB, personaB, poseB, saludo);
            AplicarConMirada(esqA, personaA, poseA, saludo * 0.90f);

            // Coloca la trenza esculpida bien despejada en la nuca de B para que se lea entera y limpia.
            if (objetoDinamico && esqB.Cabeza)
            {
                Transform cabB = esqB.Cabeza;
                objetoDinamico.position = cabB.position - personaB.forward * 0.165f + Vector3.up * 0.03f;
                objetoDinamico.rotation = Quaternion.LookRotation(personaB.forward, Vector3.up)
                    * Quaternion.Euler(10f + teje * 3.5f, 0f, cruce * 4f);
            }

            // Los dos puntos de agarre de la trenza viajan sobre la trenza real de B.
            if (objetoDinamico)
            {
                Vector3 anclaTrenza = objetoDinamico.position;
                Vector3 abajo = -objetoDinamico.up;
                Vector3 derecha = objetoDinamico.right;
                Vector3 atras = -objetoDinamico.forward;

                if (contactoAI)
                    contactoAI.position = anclaTrenza + abajo * (0.14f + teje * 0.025f) - derecha * (0.048f + cruce * 0.015f) + atras * 0.045f;
                if (contactoAD)
                    contactoAD.position = anclaTrenza + abajo * (0.20f - teje * 0.025f) + derecha * (0.048f - cruce * 0.015f) + atras * 0.055f;
            }

            // Al llegar la figura, B mueve suavemente su mano derecha hacia el taburete libre (hacer sitio).
            if (contactoBI) contactoBI.localPosition = baseBI;
            if (contactoBD) contactoBD.localPosition = baseBD + new Vector3(saludo * 0.16f, saludo * 0.05f, saludo * 0.06f);

            ResolverMano(personaA, brazoAI, anteAI, manoAI, contactoAI, izq: true, codoAlto: true);
            ResolverMano(personaA, brazoAD, anteAD, manoAD, contactoAD, izq: false, codoAlto: true);
            ResolverMano(personaB, brazoBI, anteBI, manoBI, contactoBI, izq: true);
            ResolverMano(personaB, brazoBD, anteBD, manoBD, contactoBD, izq: false);
        }

        // ---- 3. COCINAR Y PROBAR DE LA MISMA CUCHARA ----
        void EvaluarCocinar(float t, float saludo, bool reducir)
        {
            // Ciclo lento con pausa larga arriba: 0 = remover brevemente en la olla, 1 = alzar la cuchara sobre la olla hacia B.
            float onda = 0.5f + 0.5f * Mathf.Sin(t * 0.62f + 0.65f);
            float ofrecer = reducir ? 0.96f : Mathf.SmoothStep(0.10f, 0.68f, onda);
            float giroOlla = (1f - ofrecer) * Mathf.Sin(t * 2.2f);
            float respiro = reducir ? 0f : Mathf.Sin(t * 1.2f) * 1.5f;

            // Persona A (quien cocina): inclinada con peso sobre la olla, tendiendo la cuchara.
            var poseA = new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.08f, 0.03f),
                Cadera = new Vector3(6f, -6f + saludo * 14f, 0f),
                Columna = new Vector3(14f - ofrecer * 4f + respiro * 0.4f, 4f + saludo * 10f, -2f),
                Pecho = new Vector3(12f - ofrecer * 4f + respiro * 0.5f, 6f + saludo * 12f, -3f),
                Cuello = new Vector3(4f - saludo * 8f, -4f + saludo * 8f, 0f),
                Cabeza = new Vector3(6f - ofrecer * 4f - saludo * 10f, -4f + saludo * 14f, 2f),
                MusloD = new Vector3(-16f, 8f, 5f),
                PiernaD = new Vector3(24f, 0f, 0f),
                MusloI = new Vector3(-12f, -8f, -5f),
                PiernaI = new Vector3(18f, 0f, 0f),
            };

            // Persona B (sentado en caja/taburete alto): se inclina hacia la cuchara ahuecando la mano debajo.
            var poseB = new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.34f, 0.04f + ofrecer * 0.04f),
                Cadera = new Vector3(-4f, -saludo * 10f, 0f),
                Columna = new Vector3(12f + ofrecer * 10f - saludo * 8f + respiro * 0.4f, -saludo * 8f, 0f),
                Pecho = new Vector3(10f + ofrecer * 8f - saludo * 6f + respiro * 0.5f, -saludo * 10f, 2f),
                Cuello = new Vector3(4f + ofrecer * 4f - saludo * 8f, -saludo * 8f, 0f),
                Cabeza = new Vector3(8f + ofrecer * 6f - saludo * 12f, -saludo * 14f, -4f),
                MusloD = new Vector3(-78f, 10f, 6f),
                PiernaD = new Vector3(80f, 0f, 0f),
                MusloI = new Vector3(-76f, -10f, -6f),
                PiernaI = new Vector3(78f, 0f, 0f),
            };

            AplicarConMirada(esqA, personaA, poseA, saludo);
            AplicarConMirada(esqB, personaB, poseB, saludo * 0.80f);

            // Posiciona la cuchara de madera bien visible en alto sobre la olla, tendida de A hacia la mano ahuecada de B.
            if (objetoDinamico)
            {
                Vector3 posOlla = baseObjPos + new Vector3(-0.08f + Mathf.Sin(giroOlla) * 0.04f, -0.22f, Mathf.Cos(giroOlla) * 0.04f);
                Vector3 posProbar = baseObjPos + new Vector3(0.03f - saludo * 0.04f, 0.06f, -saludo * 0.08f);
                objetoDinamico.localPosition = Vector3.Lerp(posOlla, posProbar, ofrecer);
                Quaternion rotOlla = baseObjRot * Quaternion.Euler(32f, giroOlla * 10f, 0f);
                Quaternion rotProbar = baseObjRot * Quaternion.Euler(-3f, -saludo * 14f, 0f);
                objetoDinamico.localRotation = Quaternion.Slerp(rotOlla, rotProbar, ofrecer);
            }

            // Mano A.D agarra el mango real (contactoAD es hijo de la cuchara en (0,0,0));
            // Mano A.I apoya en el asa de la olla (contactoAI);
            // Mano B.I ahueca justo debajo del cuenco de la cuchara (contactoBI es hijo de la cuchara en (0,-0.045,0.50));
            // Mano B.D apoya en el cuenco/borde de mesa (contactoBD).
            ResolverMano(personaA, brazoAI, anteAI, manoAI, contactoAI, izq: true);
            ResolverMano(personaA, brazoAD, anteAD, manoAD, contactoAD, izq: false);
            ResolverMano(personaB, brazoBI, anteBI, manoBI, contactoBI, izq: true);
            ResolverMano(personaB, brazoBD, anteBD, manoBD, contactoBD, izq: false);
        }

        // ---- 4. AFINAR UN INSTRUMENTO ENTRE DOS (NOCHE EN BARRIO VIEJO) ----
        void EvaluarAfinar(float t, float saludo, bool reducir)
        {
            // Punteo calmo con pausas de escucha y pequeños giros de clavija.
            float pulso = Mathf.Sin(t * 2.4f + semilla);
            float pausaEscucha = Mathf.SmoothStep(0.28f, 0.72f, Mathf.PerlinNoise(semilla + 4f, t * 0.25f));
            float punteo = pulso * pausaEscucha * (1f - saludo * 0.75f);
            float golpeCajon = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 1.9f + 0.6f)), 4f) * (1f - saludo * 0.85f);
            float respiro = reducir ? 0f : Mathf.Sin(t * 1.05f) * 1.5f;

            // Persona A (músico sentado): cabeza inclinada escuchando la cuerda, torso acogiendo el cuatro.
            var poseA = new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.35f, 0.02f),
                Cadera = new Vector3(-5f, -6f + saludo * 12f, 0f),
                Columna = new Vector3(11f + respiro * 0.4f - saludo * 6f, 4f + saludo * 8f, -3f),
                Pecho = new Vector3(10f + respiro * 0.5f - saludo * 5f, 6f + saludo * 10f, -4f),
                Cuello = new Vector3(8f - saludo * 10f, -8f + saludo * 12f, -6f),
                Cabeza = new Vector3(12f - saludo * 14f, -12f + saludo * 16f, -10f + saludo * 8f),
                MusloD = new Vector3(-84f, 12f, 6f),
                PiernaD = new Vector3(86f, 0f, 0f),
                MusloI = new Vector3(-82f, -12f, -6f),
                PiernaI = new Vector3(84f, 0f, 0f),
            };

            // Persona B (acompañante sentado junto al cajón y la linterna): inclinado escuchando y llevando el pulso.
            var poseB = new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.35f, 0.04f),
                Cadera = new Vector3(-4f, 6f - saludo * 6f, 0f),
                Columna = new Vector3(14f + respiro * 0.4f - saludo * 3f, -5f - saludo * 4f, 3f),
                Pecho = new Vector3(11f + respiro * 0.5f - saludo * 2f, -8f - saludo * 5f, 4f),
                Cuello = new Vector3(5f - saludo * 8f, -10f - saludo * 8f, 6f),
                Cabeza = new Vector3(7f - saludo * 12f, -14f - saludo * 14f, 8f - saludo * 6f),
                MusloD = new Vector3(-82f, 10f, 5f),
                PiernaD = new Vector3(84f, 0f, 0f),
                MusloI = new Vector3(-84f, -10f, -5f),
                PiernaI = new Vector3(86f, 0f, 0f),
            };

            AplicarConMirada(esqA, personaA, poseA, saludo);
            AplicarConMirada(esqB, personaB, poseB, saludo);

            // Micro-movimiento vivo del instrumento en brazos de A y del pulso de mano en el cajón.
            if (objetoDinamico)
            {
                objetoDinamico.localPosition = baseObjPos + new Vector3(0f, punteo * 0.008f, 0f);
                objetoDinamico.localRotation = baseObjRot * Quaternion.Euler(punteo * 1.4f, 0f, punteo * 1.8f);
            }

            if (contactoBD) contactoBD.localPosition = baseBD + new Vector3(0f, golpeCajon * 0.028f, 0f);
            if (contactoBI) contactoBI.localPosition = baseBI + new Vector3(-saludo * 0.04f, saludo * 0.02f, saludo * 0.02f);

            // A.ManoI en clavija del clavijero; A.ManoD en cuerdas sobre la boca; B.ManoD en tapa del cajón; B.ManoI en cuaderno/sitio.
            ResolverMano(personaA, brazoAI, anteAI, manoAI, contactoAI, izq: true);
            ResolverMano(personaA, brazoAD, anteAD, manoAD, contactoAD, izq: false);
            ResolverMano(personaB, brazoBI, anteBI, manoBI, contactoBI, izq: true);
            ResolverMano(personaB, brazoBD, anteBD, manoBD, contactoBD, izq: false);
        }

        void AplicarConMirada(EsqueletoPersonaje esq, Transform raizPersona, in PoseArticulada pose, float peso)
        {
            Vector3 mPecho = Vector3.zero;
            Vector3 mCabeza = Vector3.zero;

            Vector3 destino = objetivoMirada
                ? objetivoMirada.position + Vector3.up * 1.55f
                : (puntoLlegada ? puntoLlegada.position + Vector3.up * 1.55f : Vector3.zero);

            if (peso > 0.01f && (objetivoMirada || puntoLlegada))
            {
                Vector3 cabeza = raizPersona.position + Vector3.up * 1.38f;
                Vector3 delta = destino - cabeza;
                if (delta.sqrMagnitude > 0.08f)
                {
                    Vector3 loc = raizPersona.InverseTransformDirection(delta.normalized);
                    float yaw = Mathf.Clamp(Mathf.Atan2(loc.x, loc.z) * Mathf.Rad2Deg, -62f, 62f);
                    float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(loc.y, -0.75f, 0.75f)) * Mathf.Rad2Deg, -20f, 20f);
                    mPecho = new Vector3(pitch * 0.20f, yaw * 0.34f, 0f) * peso;
                    mCabeza = new Vector3(pitch * 0.80f, yaw * 0.66f, 0f) * peso;
                }
            }

            esq.Aplicar(pose, mPecho, mCabeza, 0f, 0f);
        }

        static void ResolverMano(
            Transform raizPersona,
            Transform brazo,
            Transform antebrazo,
            Transform mano,
            Transform contacto,
            bool izq,
            bool codoAlto = false)
        {
            if (!raizPersona || !brazo || !antebrazo || !mano || !contacto) return;

            // El polo del codo se sitúa hacia fuera y abajo/atrás del hombro para una flexión anatómica natural.
            float lado = izq ? -1f : 1f;
            Vector3 offsetPolo = codoAlto
                ? new Vector3(lado * 0.55f, 0.08f, -0.35f)
                : new Vector3(lado * 0.45f, -0.42f, -0.32f);
            Vector3 poloMundo = brazo.position + raizPersona.TransformDirection(offsetPolo);

            Vector3 dirDesdeHombro = (contacto.position - brazo.position);
            Vector3 objetivo = dirDesdeHombro.sqrMagnitude > 0.01f
                ? contacto.position - dirDesdeHombro.normalized * DesfasePalma
                : contacto.position;

            SolucionadorBrazoIK.Resolver(brazo, antebrazo, mano, objetivo, poloMundo, 1f);
        }
    }
}
