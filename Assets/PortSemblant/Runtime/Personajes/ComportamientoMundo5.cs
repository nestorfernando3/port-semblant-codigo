using System;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Controla en tiempo real a un habitante del Mundo 5 (Barrio Viejo): alterna entre la pose de
    /// Fachada y su gesto propio al recibir el estado de <see cref="HabitanteEnEscena"/> o el color de
    /// <see cref="SensorDeColor"/>, arranca el cambio desde las manos hacia el cuerpo entero, responde
    /// a la atención de Dudar (<c>MirandoExtremoAbierto</c>), mira a la figura con cabeza y torso, y
    /// admite coreografías físicas con cinemática inversa de dos huesos para contacto real de manos.
    /// </summary>
    [DefaultExecutionOrder(5)]
    public sealed class ComportamientoMundo5 : MonoBehaviour, IComportamientoHabitante
    {
        [SerializeField] RolMundo5 rol;
        [SerializeField] float semilla = 1f;
        [SerializeField] float duracionDespertar = 2.2f;
        [SerializeField] float duracionRetorno = 1.2f;
        [SerializeField] float radioMirada = 4.8f;
        [SerializeField] float tiempoAtencion = 3.6f;

        EsqueletoPersonaje esqueleto;
        HabitanteEnEscena habitantePadre;
        Transform objetivoMirada;
        bool estadoForzado;
        bool forzadoPropio;
        float avancePropio;
        float tiempoInterno;

        float pesoMirada;
        float pesoDudar;
        float tiempoMirando;
        bool yaMiroCerca;
        Vector3 ultimaPosFigura;
        Vector3 miradaPechoActual, miradaCabezaActual;
        PoseArticulada ultimaPose;
        float proxBusquedaFigura;
        float ultimaEscalaAplicadaD = float.NaN;
        float ultimaEscalaAplicadaI = float.NaN;

        // Coreografía opcional y contacto de manos (cinemática inversa de dos huesos).
        bool coreografiaActiva;
        bool coreografiaCongelada;
        int llamadasAplicarPoseAhora;
        PoseArticulada poseCoreografia;
        float pesoCoreografia;
        Vector3? miradaExternaMundo;
        Vector3? objetivoIkManoD;
        float pesoIkManoD;
        Vector3? poloCodoD;
        Vector3? objetivoIkManoI;
        float pesoIkManoI;
        Vector3? poloCodoI;
        float escalaObjetoD = 1f;
        float escalaObjetoI = 1f;
        bool ignorarGravedadObjetos;
        bool usarPuntaManoDEnIk;
        Vector3? direccionApunteManoDMundo;
        Vector3 offsetLocalPuntaManoD;
        bool offsetPuntaManoDCalculado;
        bool usarPuntaManoIEnIk;
        Vector3? direccionApunteManoIMundo;
        Vector3 offsetLocalPuntaManoI;
        bool offsetPuntaManoICalculado;

        public RolMundo5 Rol => rol;
        public string IdPersona => DatosRolMundo5.IdPersona(rol);
        public bool TieneEsqueleto => Esqueleto.CantidadHuesos > 0;
        public float Libertad => avancePropio;
        public float LibertadManos => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(avancePropio / 0.36f));
        public float LibertadBrazos => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((avancePropio - 0.22f) / 0.46f));
        public float LibertadCuerpo => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((avancePropio - 0.44f) / 0.56f));
        public bool EnColor { get; private set; }
        public float PesoMirada => pesoMirada;
        public PoseArticulada UltimaPose => ultimaPose;
        public EsqueletoPersonaje Esqueleto => esqueleto ??= new EsqueletoPersonaje(transform);
        public Transform ApoyoMascara => Esqueleto.ApoyoMascara;
        public bool CoreografiaActiva => coreografiaActiva;
        public bool CoreografiaCongelada => coreografiaCongelada;
        public int LlamadasAplicarPoseAhora => llamadasAplicarPoseAhora;
        public Vector3 PosicionManoDMundo => Esqueleto.ManoD ? Esqueleto.ManoD.position : transform.position;
        public Vector3 PosicionManoIMundo => Esqueleto.ManoI ? Esqueleto.ManoI.position : transform.position;
        public Vector3 PosicionCabezaMundo => Esqueleto.Cabeza ? Esqueleto.Cabeza.position : transform.position + Vector3.up * 1.62f;

        /// <summary>Posición real en mundo de la punta de los dedos de <c>Mano.D</c>.</summary>
        public Vector3 PosicionPuntaDedosDMundo
        {
            get
            {
                Transform manoD = Esqueleto.ManoD;
                if (!manoD) return PosicionManoDMundo;
                AsegurarOffsetPuntaManoD(manoD);
                return manoD.TransformPoint(offsetLocalPuntaManoD);
            }
        }

        /// <summary>Posición real en mundo de la punta de los dedos de <c>Mano.I</c>.</summary>
        public Vector3 PosicionPuntaDedosIMundo
        {
            get
            {
                Transform manoI = Esqueleto.ManoI;
                if (!manoI) return PosicionManoIMundo;
                AsegurarOffsetPuntaManoI(manoI);
                return manoI.TransformPoint(offsetLocalPuntaManoI);
            }
        }

        public void FijarCoreografia(
            in PoseArticulada pose,
            float pesoPose,
            Vector3? miradaMundo = null,
            Vector3? ikManoD = null,
            float pesoIkD = 0f,
            Vector3? poloD = null,
            Vector3? ikManoI = null,
            float pesoIkI = 0f,
            Vector3? poloI = null,
            float escObjD = 1f,
            float escObjI = 1f,
            bool sinGravedadObjetos = false,
            bool ikConPuntaManoD = false,
            Vector3? apunteManoDMundo = null,
            bool ikConPuntaManoI = false,
            Vector3? apunteManoIMundo = null,
            bool congelarEnLateUpdate = false)
        {
            coreografiaActiva = true;
            coreografiaCongelada = congelarEnLateUpdate;
            poseCoreografia = pose;
            pesoCoreografia = Mathf.Clamp01(pesoPose);
            miradaExternaMundo = miradaMundo;
            objetivoIkManoD = ikManoD;
            pesoIkManoD = Mathf.Clamp01(pesoIkD);
            poloCodoD = poloD;
            objetivoIkManoI = ikManoI;
            pesoIkManoI = Mathf.Clamp01(pesoIkI);
            poloCodoI = poloI;
            escalaObjetoD = Mathf.Clamp(escObjD, 0.001f, 2f);
            escalaObjetoI = Mathf.Clamp(escObjI, 0.001f, 2f);
            ignorarGravedadObjetos = sinGravedadObjetos;
            usarPuntaManoDEnIk = ikConPuntaManoD;
            direccionApunteManoDMundo = apunteManoDMundo;
            usarPuntaManoIEnIk = ikConPuntaManoI;
            direccionApunteManoIMundo = apunteManoIMundo;
        }

        public void LimpiarCoreografia()
        {
            coreografiaActiva = false;
            coreografiaCongelada = false;
            pesoCoreografia = 0f;
            miradaExternaMundo = null;
            objetivoIkManoD = null;
            pesoIkManoD = 0f;
            poloCodoD = null;
            objetivoIkManoI = null;
            pesoIkManoI = 0f;
            poloCodoI = null;
            escalaObjetoD = 1f;
            escalaObjetoI = 1f;
            ignorarGravedadObjetos = false;
            usarPuntaManoDEnIk = false;
            direccionApunteManoDMundo = null;
            usarPuntaManoIEnIk = false;
            direccionApunteManoIMundo = null;
            AplicarEscalaObjeto(esqueleto?.ObjetoD, 1f, ref ultimaEscalaAplicadaD);
            AplicarEscalaObjeto(esqueleto?.ObjetoI, 1f, ref ultimaEscalaAplicadaI);
        }

        public void Configurar(RolMundo5 nuevoRol, float nuevaSemilla)
        {
            rol = nuevoRol;
            semilla = nuevaSemilla;
            avancePropio = DatosRolMundo5.IniciaEnPropio(rol) ? 1f : 0f;
        }

        public void FijarEstadoDesdeHabitante(bool propio, bool inmediato = false) =>
            ForzarEstado(propio || DatosRolMundo5.IniciaEnPropio(rol), inmediato);

        public void ForzarEstado(bool propio, bool inmediato = true)
        {
            estadoForzado = true;
            forzadoPropio = propio;
            EnColor = propio;
            if (inmediato)
            {
                avancePropio = propio ? 1f : 0f;
                EvaluarYAplicar();
            }
        }

        public void UsarSensorColor() => estadoForzado = false;

        public void FijarObjetivoMirada(Transform objetivo) => objetivoMirada = objetivo;

        /// <summary>Reaplica de inmediato la pose y la cinemática inversa sin adelantar el reloj interno.</summary>
        public void AplicarPoseAhora()
        {
            llamadasAplicarPoseAhora++;
            EvaluarYAplicar();
        }

        void Awake()
        {
            OrigenEstable.Fijar(gameObject);
            esqueleto ??= new EsqueletoPersonaje(transform);
            habitantePadre = GetComponentInParent<HabitanteEnEscena>();
            if (!estadoForzado)
                avancePropio = DatosRolMundo5.IniciaEnPropio(rol) ? 1f : 0f;
        }

        void OnEnable()
        {
            ultimaEscalaAplicadaD = float.NaN;
            ultimaEscalaAplicadaI = float.NaN;
            EvaluarYAplicar();
        }

        void LateUpdate()
        {
            if (coreografiaActiva && coreografiaCongelada) return;
            bool aplicar = coreografiaActiva || CribadorDePersonajes.DebeAplicarEsqueleto(transform.position);
            AvanzarInterno(Mathf.Min(Time.deltaTime, 0.1f), aplicar);
        }

        public void Avanzar(float dt) => AvanzarInterno(dt, aplicarEsqueleto: true);

        void AvanzarInterno(float dt, bool aplicarEsqueleto)
        {
            tiempoInterno += dt;
            ActualizarEstado(dt);
            ActualizarMirada(dt);
            if (aplicarEsqueleto)
                EvaluarYAplicar();
        }

        void ActualizarEstado(float dt)
        {
            bool objetivoPropio;
            if (estadoForzado)
            {
                objetivoPropio = forzadoPropio;
                EnColor = forzadoPropio;
            }
            else if (DatosRolMundo5.IniciaEnPropio(rol))
            {
                Vector3 p = transform.position;
                EnColor = SensorDeColor.Alcanzado(new Vector3(p.x, p.y + 0.9f, p.z));
                objetivoPropio = true;
            }
            else
            {
                Vector3 p = transform.position;
                EnColor = SensorDeColor.Alcanzado(new Vector3(p.x, p.y + 0.9f, p.z));
                objetivoPropio = EnColor;
            }

            float tasa = objetivoPropio ? (1f / Mathf.Max(duracionDespertar, 0.01f)) : (1f / Mathf.Max(duracionRetorno, 0.01f));
            avancePropio = Mathf.MoveTowards(avancePropio, objetivoPropio ? 1f : 0f, tasa * dt);

            bool mirandoExtremo = !objetivoPropio && habitantePadre && habitantePadre.MirandoExtremoAbierto;
            pesoDudar = Mathf.MoveTowards(pesoDudar, mirandoExtremo ? 1f : 0f, 3.5f * dt);
        }

        void ActualizarMirada(float dt)
        {
            if (!objetivoMirada)
            {
                FiguraEterea fig = FiguraEterea.Instancia;
                if (!fig && Time.unscaledTime >= proxBusquedaFigura)
                {
                    proxBusquedaFigura = Time.unscaledTime + 0.5f;
                    fig = FindAnyObjectByType<FiguraEterea>();
                }
                if (fig) objetivoMirada = fig.transform;
            }

            Vector3 objPecho = Vector3.zero;
            Vector3 objCabeza = Vector3.zero;
            bool debeMirar = false;

            if (objetivoMirada)
            {
                Vector3 posRaiz = transform.position;
                Vector3 posObj = objetivoMirada.position;
                Vector3 delta = new(posObj.x - posRaiz.x, (posObj.y + 1.65f) - (posRaiz.y + 1.55f), posObj.z - posRaiz.z);
                float distSq = delta.sqrMagnitude;
                float radioMax = radioMirada + 0.65f;

                if (distSq <= radioMirada * radioMirada && distSq > 0.0625f)
                {
                    float invDist = 1f / Mathf.Sqrt(distSq);
                    Vector3 local = transform.InverseTransformDirection(delta * invDist);
                    float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                    float pitch = -Mathf.Asin(Mathf.Clamp(local.y, -0.8f, 0.8f)) * Mathf.Rad2Deg;

                    if (yaMiroCerca && (posObj - ultimaPosFigura).sqrMagnitude > 1.44f)
                    {
                        yaMiroCerca = false;
                        tiempoMirando = 0f;
                    }

                    if (Mathf.Abs(yaw) <= 118f && !yaMiroCerca)
                    {
                        debeMirar = true;
                        tiempoMirando += dt;
                        if (tiempoMirando >= tiempoAtencion)
                        {
                            yaMiroCerca = true;
                            ultimaPosFigura = posObj;
                        }

                        float yawClamped = Mathf.Clamp(yaw, -66f, 66f);
                        float pitchClamped = Mathf.Clamp(pitch, -22f, 22f);
                        objPecho = new Vector3(pitchClamped * 0.20f, yawClamped * 0.36f, 0f);
                        objCabeza = new Vector3(pitchClamped * 0.80f, yawClamped * 0.64f, 0f);
                    }
                }
                else if (distSq > radioMax * radioMax)
                {
                    yaMiroCerca = false;
                    tiempoMirando = 0f;
                }
            }

            if (!debeMirar && pesoMirada <= 0.0001f && miradaPechoActual.sqrMagnitude <= 1e-6f && miradaCabezaActual.sqrMagnitude <= 1e-6f)
            {
                pesoMirada = 0f;
                miradaPechoActual = Vector3.zero;
                miradaCabezaActual = Vector3.zero;
                return;
            }

            float factorEstado = DatosRolMundo5.IniciaEnPropio(rol) ? 1f : Mathf.Lerp(0.18f, 1f, LibertadCuerpo);
            float destinoPeso = debeMirar ? factorEstado : 0f;
            float mezcla = 1f - Mathf.Exp(-(debeMirar ? 4.8f : 2.6f) * Mathf.Max(dt, 0.0001f));
            pesoMirada = Mathf.Lerp(pesoMirada, destinoPeso, mezcla);
            miradaPechoActual = Vector3.Lerp(miradaPechoActual, objPecho * pesoMirada, mezcla);
            miradaCabezaActual = Vector3.Lerp(miradaCabezaActual, objCabeza * pesoMirada, mezcla);
        }

        void EvaluarYAplicar()
        {
            esqueleto ??= new EsqueletoPersonaje(transform);
            if (coreografiaActiva && pesoCoreografia >= 0.9999f)
            {
                ultimaPose = poseCoreografia;
            }
            else
            {
                bool reducir = OpcionesDelJuego.ReducirMovimiento;
                float libM = LibertadManos;
                float libB = LibertadBrazos;
                float libC = LibertadCuerpo;
                if (libM <= 0f)
                {
                    ultimaPose = PoseCartelMundo5.Evaluar(tiempoInterno, reducir);
                }
                else if (libC >= 1f)
                {
                    ultimaPose = GestosMundo5.Evaluar(rol, tiempoInterno, semilla, reducir);
                }
                else
                {
                    PoseArticulada cooptada = PoseCartelMundo5.Evaluar(tiempoInterno, reducir);
                    PoseArticulada propia = GestosMundo5.Evaluar(rol, tiempoInterno, semilla, reducir);
                    ultimaPose = PoseArticulada.MezclarPorCadena(cooptada, propia, libM, libB, libC);
                }

                if (coreografiaActiva && pesoCoreografia > 0.001f)
                {
                    ultimaPose = PoseArticulada.MezclarPorCadena(
                        ultimaPose, poseCoreografia, pesoCoreografia, pesoCoreografia, pesoCoreografia);
                }
            }

            Vector3 mPecho = miradaPechoActual + new Vector3(5f, 0f, 0f) * pesoDudar;
            Vector3 mCabeza = miradaCabezaActual + new Vector3(8f, 0f, 0f) * pesoDudar;
            if (coreografiaActiva)
            {
                if (miradaExternaMundo.HasValue)
                    CalcularMiradaDirecta(miradaExternaMundo.Value, out mPecho, out mCabeza);
                else
                {
                    mPecho = Vector3.zero;
                    mCabeza = Vector3.zero;
                }
            }

            (float gravD, float gravI) = DatosRolMundo5.GravedadObjetos(rol);
            float escGrav = ignorarGravedadObjetos ? 0f : 1f;
            esqueleto.Aplicar(ultimaPose, mPecho, mCabeza, gravD * escGrav, gravI * escGrav);

            AplicarEscalaObjeto(esqueleto.ObjetoD, coreografiaActiva ? escalaObjetoD : 1f, ref ultimaEscalaAplicadaD);
            AplicarEscalaObjeto(esqueleto.ObjetoI, coreografiaActiva ? escalaObjetoI : 1f, ref ultimaEscalaAplicadaI);

            if (!coreografiaActiva) return;

            if (objetivoIkManoD.HasValue && pesoIkManoD > 0.001f)
            {
                Transform brazoD = esqueleto.BrazoD;
                Transform antebrazoD = esqueleto.AntebrazoD;
                Transform manoD = esqueleto.ManoD;
                Vector3 polo = poloCodoD ?? (transform.position + transform.right * 0.45f - transform.forward * 0.35f + Vector3.up * 1.05f);

                if (usarPuntaManoDEnIk && manoD)
                {
                    AsegurarOffsetPuntaManoD(manoD);
                    Vector3 objMuneca = objetivoIkManoD.Value;
                    for (int it = 0; it < 8; it++)
                    {
                        ResolverIkDosHuesos(brazoD, antebrazoD, manoD, objMuneca, polo, pesoIkManoD);
                        if (direccionApunteManoDMundo.HasValue && direccionApunteManoDMundo.Value.sqrMagnitude > 1e-5f)
                        {
                            Vector3 ejeActual = manoD.TransformDirection(offsetLocalPuntaManoD).normalized;
                            Vector3 ejeDeseado = direccionApunteManoDMundo.Value.normalized;
                            if (ejeActual.sqrMagnitude > 1e-5f)
                                manoD.rotation = Quaternion.FromToRotation(ejeActual, ejeDeseado) * manoD.rotation;
                        }
                        Vector3 puntaActual = manoD.TransformPoint(offsetLocalPuntaManoD);
                        Vector3 error = objetivoIkManoD.Value - puntaActual;
                        if (error.sqrMagnitude < 4e-6f) break;
                        objMuneca += error * 0.85f;
                    }
                }
                else
                {
                    ResolverIkDosHuesos(brazoD, antebrazoD, manoD, objetivoIkManoD.Value, polo, pesoIkManoD);
                }
            }

            if (objetivoIkManoI.HasValue && pesoIkManoI > 0.001f)
            {
                Transform brazoI = esqueleto.BrazoI;
                Transform antebrazoI = esqueleto.AntebrazoI;
                Transform manoI = esqueleto.ManoI;
                Vector3 polo = poloCodoI ?? (transform.position - transform.right * 0.45f - transform.forward * 0.35f + Vector3.up * 1.05f);

                if (usarPuntaManoIEnIk && manoI)
                {
                    AsegurarOffsetPuntaManoI(manoI);
                    Vector3 objMuneca = objetivoIkManoI.Value;
                    for (int it = 0; it < 8; it++)
                    {
                        ResolverIkDosHuesos(brazoI, antebrazoI, manoI, objMuneca, polo, pesoIkManoI);
                        if (direccionApunteManoIMundo.HasValue && direccionApunteManoIMundo.Value.sqrMagnitude > 1e-5f)
                        {
                            Vector3 ejeActual = manoI.TransformDirection(offsetLocalPuntaManoI).normalized;
                            Vector3 ejeDeseado = direccionApunteManoIMundo.Value.normalized;
                            if (ejeActual.sqrMagnitude > 1e-5f)
                                manoI.rotation = Quaternion.FromToRotation(ejeActual, ejeDeseado) * manoI.rotation;
                        }
                        Vector3 puntaActual = manoI.TransformPoint(offsetLocalPuntaManoI);
                        Vector3 error = objetivoIkManoI.Value - puntaActual;
                        if (error.sqrMagnitude < 4e-6f) break;
                        objMuneca += error * 0.85f;
                    }
                }
                else
                {
                    ResolverIkDosHuesos(brazoI, antebrazoI, manoI, objetivoIkManoI.Value, polo, pesoIkManoI);
                }
            }
        }

        void AsegurarOffsetPuntaManoD(Transform manoD)
        {
            if (offsetPuntaManoDCalculado || !manoD) return;
            offsetPuntaManoDCalculado = true;
            offsetLocalPuntaManoD = CalcularOffsetExtremoHueso(manoD);
        }

        void AsegurarOffsetPuntaManoI(Transform manoI)
        {
            if (offsetPuntaManoICalculado || !manoI) return;
            offsetPuntaManoICalculado = true;
            offsetLocalPuntaManoI = CalcularOffsetExtremoHueso(manoI);
        }

        Vector3 CalcularOffsetExtremoHueso(Transform hueso) =>
            EsqueletoPersonaje.CalcularOffsetExtremoHueso(this, hueso);

        void CalcularMiradaDirecta(Vector3 objetivoMundo, out Vector3 mPecho, out Vector3 mCabeza)
        {
            Vector3 cabezaMundo = transform.position + Vector3.up * 1.55f;
            Vector3 delta = objetivoMundo - cabezaMundo;
            if (delta.sqrMagnitude < 0.01f)
            {
                mPecho = Vector3.zero;
                mCabeza = Vector3.zero;
                return;
            }
            Vector3 local = transform.InverseTransformDirection(delta.normalized);
            float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -72f, 72f);
            float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(local.y, -0.85f, 0.85f)) * Mathf.Rad2Deg, -26f, 26f);
            mPecho = new Vector3(pitch * 0.16f, yaw * 0.28f, 0f);
            mCabeza = new Vector3(pitch * 0.84f, yaw * 0.72f, 0f);
        }

        static void AplicarEscalaObjeto(Transform h, float escala, ref float ultimaEscala)
        {
            if (!h) return;
            if (!float.IsNaN(ultimaEscala) && Mathf.Approximately(ultimaEscala, escala)) return;
            ultimaEscala = escala;
            h.localScale = new Vector3(escala, escala, escala);
        }

        /// <summary>Cinemática inversa analítica de dos huesos para contacto real de manos en silla, plato, mesa y puerta.</summary>
        public static void ResolverIkDosHuesos(
            Transform brazo, Transform antebrazo, Transform mano,
            Vector3 objetivoMundo, Vector3 poloMundo, float peso)
        {
            if (!brazo || !antebrazo || !mano || peso <= 0.001f) return;

            Vector3 a = brazo.position;
            Vector3 b = antebrazo.position;
            Vector3 c = mano.position;
            float l1 = Vector3.Distance(a, b);
            float l2 = Vector3.Distance(b, c);
            if (l1 < 0.01f || l2 < 0.01f) return;

            Vector3 hacia = objetivoMundo - a;
            float dist = hacia.magnitude;
            if (dist < 0.001f) return;

            Vector3 dir = hacia / dist;
            float dMin = Mathf.Abs(l1 - l2) + 0.015f;
            float dMax = (l1 + l2) - 0.004f;
            float d = Mathf.Clamp(dist, dMin, dMax);

            Vector3 pista = poloMundo - a;
            Vector3 plano = pista - dir * Vector3.Dot(pista, dir);
            if (plano.sqrMagnitude < 1e-5f)
            {
                plano = Vector3.Cross(dir, Vector3.up);
                if (plano.sqrMagnitude < 1e-5f) plano = Vector3.Cross(dir, Vector3.right);
            }
            plano.Normalize();

            float cosAlfa = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f);
            float sinAlfa = Mathf.Sqrt(Mathf.Max(0f, 1f - cosAlfa * cosAlfa));
            Vector3 bDeseado = a + (dir * cosAlfa + plano * sinAlfa) * l1;

            Vector3 v1Actual = (b - a).normalized;
            Vector3 v1Deseado = (bDeseado - a).normalized;
            Quaternion rotBrazo = Quaternion.FromToRotation(v1Actual, v1Deseado) * brazo.rotation;
            brazo.rotation = Quaternion.Slerp(brazo.rotation, rotBrazo, peso);

            Vector3 bNuevo = antebrazo.position;
            Vector3 cNuevo = mano.position;
            Vector3 v2Actual = (cNuevo - bNuevo).normalized;
            Vector3 v2Deseado = (objetivoMundo - bNuevo).normalized;
            if (v2Actual.sqrMagnitude > 1e-5f && v2Deseado.sqrMagnitude > 1e-5f)
            {
                Quaternion rotAntebrazo = Quaternion.FromToRotation(v2Actual, v2Deseado) * antebrazo.rotation;
                antebrazo.rotation = Quaternion.Slerp(antebrazo.rotation, rotAntebrazo, peso);
            }
        }
    }
}
