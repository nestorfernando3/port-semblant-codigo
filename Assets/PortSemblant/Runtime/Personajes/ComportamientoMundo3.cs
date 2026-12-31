using System;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Controla un habitante del Mundo 3 (El Pasaje): coordina el despertar desde las manos al
    /// rehacerse su signo o llegar el color de <see cref="ZonaDeColor"/>, atiende con cabeza y torso
    /// a la figura y expone <see cref="ApoyoMascara"/> para las máscaras del carnaval.
    /// </summary>
    [DefaultExecutionOrder(6)]
    public sealed class ComportamientoMundo3 : MonoBehaviour, IComportamientoHabitante
    {
        [SerializeField] RolMundo3 rol;
        [SerializeField] float semilla = 1f;
        [SerializeField] float duracionDespertar = 2.2f;
        [SerializeField] float duracionRetorno = 1.2f;
        [SerializeField] float radioMirada = 4.8f;
        [SerializeField] float tiempoAtencion = 3.6f;

        EsqueletoPersonaje esqueleto;
        Transform objetivoMirada;
        bool estadoForzado;
        bool forzadoPropio;
        bool congeladoEnMarco;
        bool vivoFueraDelMarco;
        float avancePropio;
        float tiempoInterno;

        float pesoMirada;
        float tiempoMirando;
        bool yaMiroCerca;
        Vector3 ultimaPosFigura;
        Vector3 miradaPechoActual;
        Vector3 miradaCabezaActual;
        PoseArticulada ultimaPose;
        float proxBusquedaFigura;
        float ultimaEscalaAplicadaD = float.NaN;
        float ultimaEscalaAplicadaI = float.NaN;

        // Anulación opcional de coreografía y contacto de manos (cinemática inversa de dos huesos).
        bool coreografiaActiva;
        bool poseFijaCongelada;
        bool coreografiaSucia;
        bool congeladoAplicado;
        Vector3 ultimaPosRaizAplicada;
        Quaternion ultimaRotRaizAplicada;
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
        bool usarPuntaObjetoDEnIk;
        Vector3? direccionApunteObjetoDMundo;
        Vector3 offsetLocalPuntaObjetoD;
        bool offsetPuntaObjetoDCalculado;
        bool usarPuntaManoIEnIk;
        Vector3? direccionApunteManoIMundo;
        Vector3 offsetLocalPuntaManoI;
        bool offsetPuntaManoICalculado;

        public RolMundo3 Rol => rol;
        public string IdPersona => DatosRolMundo3.IdPersona(rol);
        public bool TieneEsqueleto => Esqueleto.CantidadHuesos > 0;
        public float Libertad => avancePropio;
        public float LibertadManos => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(avancePropio / 0.36f));
        public float LibertadBrazos => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((avancePropio - 0.22f) / 0.46f));
        public float LibertadCuerpo => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((avancePropio - 0.44f) / 0.56f));
        public bool EnColor { get; private set; }
        public float PesoMirada => pesoMirada;
        public PoseArticulada UltimaPose => ultimaPose;
        public EsqueletoPersonaje Esqueleto => esqueleto ??= new EsqueletoPersonaje(transform);
        public Transform ApoyoMascara => Esqueleto.ApoyoMascara ?? Esqueleto.Cabeza;
        public bool CoreografiaActiva => coreografiaActiva;
        /// <summary>Si es true, el habitante se congela en pose de postal dentro del marco caminable de El Pasaje.</summary>
        public bool CongeladoEnMarco
        {
            get => congeladoEnMarco;
            set
            {
                if (congeladoEnMarco != value)
                {
                    congeladoEnMarco = value;
                    congeladoAplicado = false;
                }
            }
        }
        /// <summary>Si es true, fuera del marco caminable el habitante respira y se mueve en gesto propio incluso antes del color.</summary>
        public bool VivoFueraDelMarco { get => vivoFueraDelMarco; set => vivoFueraDelMarco = value; }
        public Vector3 PosicionManoDMundo => Esqueleto.ManoD ? Esqueleto.ManoD.position : transform.position;
        public Vector3 PosicionManoIMundo => Esqueleto.ManoI ? Esqueleto.ManoI.position : transform.position;
        public Vector3 PosicionCabezaMundo => Esqueleto.Cabeza ? Esqueleto.Cabeza.position : transform.position + Vector3.up * 1.62f;

        /// <summary>
        /// Posición real en mundo del extremo lejano de <c>Objeto.D</c> (las cerdas del pincel del taller),
        /// calculada directamente a partir de los vértices de la malla vinculados al hueso.
        /// </summary>
        public Vector3 PosicionPuntaObjetoDMundo
        {
            get
            {
                Transform objD = Esqueleto.ObjetoD;
                if (!objD) return PosicionManoDMundo;
                AsegurarOffsetPuntaObjetoD(objD);
                return objD.TransformPoint(offsetLocalPuntaObjetoD);
            }
        }

        /// <summary>
        /// Posición real en mundo de la punta de los dedos de <c>Mano.I</c>,
        /// calculada a partir de los vértices de la malla vinculados al hueso.
        /// </summary>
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
            bool ikConPuntaObjetoD = false,
            Vector3? apunteObjetoDMundo = null,
            bool ikConPuntaManoI = false,
            Vector3? apunteManoIMundo = null)
        {
            coreografiaActiva = true;
            poseFijaCongelada = false;
            coreografiaSucia = true;
            congeladoAplicado = false;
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
            usarPuntaObjetoDEnIk = ikConPuntaObjetoD;
            direccionApunteObjetoDMundo = apunteObjetoDMundo;
            usarPuntaManoIEnIk = ikConPuntaManoI;
            direccionApunteManoIMundo = apunteManoIMundo;
        }

        public void LimpiarCoreografia()
        {
            coreografiaActiva = false;
            poseFijaCongelada = false;
            coreografiaSucia = false;
            congeladoAplicado = false;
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
            usarPuntaObjetoDEnIk = false;
            direccionApunteObjetoDMundo = null;
            usarPuntaManoIEnIk = false;
            direccionApunteManoIMundo = null;
            AplicarEscalaObjeto(esqueleto?.ObjetoD, 1f, ref ultimaEscalaAplicadaD);
            AplicarEscalaObjeto(esqueleto?.ObjetoI, 1f, ref ultimaEscalaAplicadaI);
        }

        public void Configurar(RolMundo3 nuevoRol, float nuevaSemilla)
        {
            rol = nuevoRol;
            semilla = nuevaSemilla;
            avancePropio = DatosRolMundo3.EsHabitanteDeSigno(rol) ? 0f : 1f;
        }

        public void FijarEstadoDesdeHabitante(bool propio, bool inmediato = false) =>
            ForzarEstado(propio || !DatosRolMundo3.EsHabitanteDeSigno(rol), inmediato);

        public void ForzarEstado(bool propio, bool inmediato = true)
        {
            estadoForzado = true;
            forzadoPropio = propio;
            EnColor = propio;
            congeladoAplicado = false;
            if (inmediato)
            {
                avancePropio = propio ? 1f : 0f;
                EvaluarYAplicar();
            }
        }

        public void UsarSensorColor() => estadoForzado = false;
        public void FijarObjetivoMirada(Transform objetivo) => objetivoMirada = objetivo;

        /// <summary>Evita reevaluar el esqueleto y la IK cada fotograma cuando la coreografía ya alcanzó su pose fija final.</summary>
        public void FijarCongeladoEnFinal(bool congelado) => poseFijaCongelada = congelado && coreografiaActiva;

        void Awake()
        {
            OrigenEstable.Fijar(gameObject);
            esqueleto ??= new EsqueletoPersonaje(transform);
            if (!estadoForzado)
                avancePropio = DatosRolMundo3.EsHabitanteDeSigno(rol) ? 0f : 1f;
        }

        void OnEnable()
        {
            ultimaEscalaAplicadaD = float.NaN;
            ultimaEscalaAplicadaI = float.NaN;
            congeladoAplicado = false;
            coreografiaSucia = coreografiaActiva;
            EvaluarYAplicar();
        }

        void LateUpdate()
        {
            if (coreografiaActiva)
            {
                if (poseFijaCongelada) return;
                if (!coreografiaSucia && pesoCoreografia >= 0.9999f && ignorarGravedadObjetos &&
                    (transform.position - ultimaPosRaizAplicada).sqrMagnitude <= 1e-10f &&
                    Quaternion.Angle(transform.rotation, ultimaRotRaizAplicada) <= 0.001f)
                {
                    return;
                }
                AvanzarInterno(Mathf.Min(Time.deltaTime, 0.1f), aplicarEsqueleto: true);
                return;
            }
            bool aplicar = CribadorDePersonajes.DebeAplicarEsqueleto(transform.position);
            AvanzarInterno(Mathf.Min(Time.deltaTime, 0.1f), aplicar);
        }

        public void Avanzar(float dt) => AvanzarInterno(dt, aplicarEsqueleto: true);

        void AvanzarInterno(float dt, bool aplicarEsqueleto)
        {
            bool congeladoAhora = congeladoEnMarco && !coreografiaActiva && !EnColor;
            if (!congeladoAhora)
                tiempoInterno += dt;
            ActualizarEstado(dt);
            ActualizarMirada(dt);

            if (!aplicarEsqueleto) return;

            bool congeladoDespues = congeladoEnMarco && !coreografiaActiva && !EnColor;
            if (congeladoDespues && congeladoAplicado && pesoMirada <= 0.0001f &&
                miradaPechoActual.sqrMagnitude <= 1e-6f && miradaCabezaActual.sqrMagnitude <= 1e-6f &&
                (transform.position - ultimaPosRaizAplicada).sqrMagnitude <= 1e-10f &&
                Quaternion.Angle(transform.rotation, ultimaRotRaizAplicada) <= 0.001f)
            {
                return;
            }

            EvaluarYAplicar();
        }

        /// <summary>Reaplica de inmediato la pose y la cinemática inversa sin adelantar el reloj interno.</summary>
        public void AplicarPoseAhora() => EvaluarYAplicar();

        void ActualizarEstado(float dt)
        {
            bool objetivoPropio;
            if (estadoForzado)
            {
                objetivoPropio = forzadoPropio;
                EnColor = forzadoPropio;
            }
            else if (!DatosRolMundo3.EsHabitanteDeSigno(rol))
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

                        float yawClamped = Mathf.Clamp(yaw, -68f, 68f);
                        float pitchClamped = Mathf.Clamp(pitch, -22f, 22f);
                        objPecho = new Vector3(pitchClamped * 0.18f, yawClamped * 0.36f, 0f);
                        objCabeza = new Vector3(pitchClamped * 0.82f, yawClamped * 0.64f, 0f);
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

            float factorEstado = DatosRolMundo3.EsHabitanteDeSigno(rol) ? Mathf.Lerp(0.18f, 1f, LibertadCuerpo) : 1f;
            float destinoPeso = debeMirar ? factorEstado : 0f;
            float mezcla = 1f - Mathf.Exp(-(debeMirar ? 4.8f : 2.6f) * Mathf.Max(dt, 0.0001f));
            pesoMirada = Mathf.Lerp(pesoMirada, destinoPeso, mezcla);
            miradaPechoActual = Vector3.Lerp(miradaPechoActual, objPecho * pesoMirada, mezcla);
            miradaCabezaActual = Vector3.Lerp(miradaCabezaActual, objCabeza * pesoMirada, mezcla);
        }

        void EvaluarYAplicar()
        {
            esqueleto ??= new EsqueletoPersonaje(transform);
            bool congeladoAhora = congeladoEnMarco && !coreografiaActiva && !EnColor;
            float libManosBase = LibertadManos;

            if (coreografiaActiva && pesoCoreografia >= 0.9999f)
            {
                ultimaPose = poseCoreografia;
            }
            else
            {
                bool reducir = OpcionesDelJuego.ReducirMovimiento;
                float libManos = libManosBase;
                float libBrazos = LibertadBrazos;
                float libCuerpo = LibertadCuerpo;
                if (congeladoAhora)
                {
                    libManos = 0f;
                    libBrazos = 0f;
                    libCuerpo = 0f;
                }
                else if (vivoFueraDelMarco && !coreografiaActiva && !EnColor)
                {
                    // Fuera del marco caminable, el habitante se mueve vivo en la calle; al entrar en el marco vuelve a pose de postal.
                    libManos = Mathf.Max(libManos, 0.85f);
                    libBrazos = Mathf.Max(libBrazos, 0.72f);
                    libCuerpo = Mathf.Max(libCuerpo, 0.58f);
                }

                if (libManos <= 0f)
                {
                    ultimaPose = GestosMundo3.EvaluarPoseCopiada(congeladoAhora ? 0f : tiempoInterno, reducir || congeladoAhora);
                }
                else if (libCuerpo >= 1f)
                {
                    ultimaPose = GestosMundo3.EvaluarPropio(rol, tiempoInterno, semilla, reducir);
                }
                else
                {
                    PoseArticulada cooptada = GestosMundo3.EvaluarPoseCopiada(congeladoAhora ? 0f : tiempoInterno, reducir || congeladoAhora);
                    PoseArticulada propia = GestosMundo3.EvaluarPropio(rol, tiempoInterno, semilla, reducir);
                    ultimaPose = PoseArticulada.MezclarPorCadena(cooptada, propia, libManos, libBrazos, libCuerpo);
                }

                if (coreografiaActiva && pesoCoreografia > 0.001f)
                {
                    ultimaPose = PoseArticulada.MezclarPorCadena(
                        ultimaPose, poseCoreografia, pesoCoreografia, pesoCoreografia, pesoCoreografia);
                }
            }

            Vector3 mPecho = miradaPechoActual;
            Vector3 mCabeza = miradaCabezaActual;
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

            DatosRolMundo3.GravedadObjetos(rol, out float gravD, out float gravI);
            float mezclaGrav = ignorarGravedadObjetos ? 0f : Mathf.Lerp(0.3f, 1f, libManosBase);
            esqueleto.Aplicar(ultimaPose, mPecho, mCabeza, gravD * mezclaGrav, gravI * mezclaGrav);

            AplicarEscalaObjeto(esqueleto.ObjetoD, coreografiaActiva ? escalaObjetoD : 1f, ref ultimaEscalaAplicadaD);
            AplicarEscalaObjeto(esqueleto.ObjetoI, coreografiaActiva ? escalaObjetoI : 1f, ref ultimaEscalaAplicadaI);

            if (coreografiaActiva)
            {
                if (objetivoIkManoD.HasValue && pesoIkManoD > 0.001f)
                {
                    Transform brazoD = esqueleto.BrazoD;
                    Transform antebrazoD = esqueleto.AntebrazoD;
                    Transform manoD = esqueleto.ManoD;
                    Vector3 polo = poloCodoD ?? (transform.position + transform.right * 0.45f - transform.forward * 0.35f + Vector3.up * 1.05f);

                    if (usarPuntaObjetoDEnIk && manoD && esqueleto.ObjetoD is Transform objD && objD)
                    {
                        AsegurarOffsetPuntaObjetoD(objD);
                        // Iteración convergente hasta 2 mm: orienta la brocha y compensa el desplazamiento real hasta las cerdas.
                        Vector3 objMano = objetivoIkManoD.Value;
                        for (int it = 0; it < 8; it++)
                        {
                            ResolverIkDosHuesos(brazoD, antebrazoD, manoD, objMano, polo, pesoIkManoD);
                            if (direccionApunteObjetoDMundo.HasValue && direccionApunteObjetoDMundo.Value.sqrMagnitude > 1e-5f)
                            {
                                Vector3 ejeActual = objD.TransformDirection(offsetLocalPuntaObjetoD).normalized;
                                Vector3 ejeDeseado = direccionApunteObjetoDMundo.Value.normalized;
                                if (ejeActual.sqrMagnitude > 1e-5f)
                                    objD.rotation = Quaternion.FromToRotation(ejeActual, ejeDeseado) * objD.rotation;
                            }
                            Vector3 puntaActual = objD.TransformPoint(offsetLocalPuntaObjetoD);
                            Vector3 error = objetivoIkManoD.Value - puntaActual;
                            if (error.sqrMagnitude < 4e-6f) break;
                            objMano += error * 0.85f;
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

            ultimaPosRaizAplicada = transform.position;
            ultimaRotRaizAplicada = transform.rotation;
            coreografiaSucia = false;
            congeladoAplicado = congeladoAhora;
        }

        void AsegurarOffsetPuntaObjetoD(Transform objD)
        {
            if (offsetPuntaObjetoDCalculado || !objD) return;
            offsetPuntaObjetoDCalculado = true;
            offsetLocalPuntaObjetoD = CalcularOffsetExtremoHueso(objD);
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

        /// <summary>
        /// Cinemática inversa analítica de dos huesos (brazo y antebrazo) para anclar la mano
        /// al asa de la cesta, al montante del marco o al pliegue del telón sin separaciones ni saltos.
        /// </summary>
        static void ResolverIkDosHuesos(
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
