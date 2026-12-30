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

        // Anulación opcional de coreografía y contacto de manos (cinemática inversa de dos huesos).
        bool coreografiaActiva;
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
        public Transform ApoyoMascara => Esqueleto.ObtenerTransform("ApoyoMascara") ?? Esqueleto.Cabeza;
        public bool CoreografiaActiva => coreografiaActiva;
        /// <summary>Si es true, el habitante se congela en pose de postal dentro del marco caminable de El Pasaje.</summary>
        public bool CongeladoEnMarco { get => congeladoEnMarco; set => congeladoEnMarco = value; }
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
                Transform objD = Esqueleto.ObtenerTransform("Objeto.D");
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
            AplicarEscalaObjeto("Objeto.D", 1f);
            AplicarEscalaObjeto("Objeto.I", 1f);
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
            if (inmediato)
            {
                avancePropio = propio ? 1f : 0f;
                EvaluarYAplicar();
            }
        }

        public void UsarSensorColor() => estadoForzado = false;
        public void FijarObjetivoMirada(Transform objetivo) => objetivoMirada = objetivo;

        void Awake()
        {
            OrigenEstable.Fijar(gameObject);
            esqueleto ??= new EsqueletoPersonaje(transform);
            if (!estadoForzado)
                avancePropio = DatosRolMundo3.EsHabitanteDeSigno(rol) ? 0f : 1f;
        }

        void OnEnable() => EvaluarYAplicar();
        void LateUpdate() => Avanzar(Mathf.Min(Time.deltaTime, 0.1f));

        public void Avanzar(float dt)
        {
            bool congeladoAhora = congeladoEnMarco && !coreografiaActiva && !EnColor;
            if (!congeladoAhora)
                tiempoInterno += dt;
            ActualizarEstado(dt);
            ActualizarMirada(dt);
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
                EnColor = SensorDeColor.Alcanzado(transform.position + Vector3.up * 0.9f, out _);
                objetivoPropio = true;
            }
            else
            {
                EnColor = SensorDeColor.Alcanzado(transform.position + Vector3.up * 0.9f, out _);
                objetivoPropio = EnColor;
            }

            float tasa = objetivoPropio ? (1f / Mathf.Max(duracionDespertar, 0.01f)) : (1f / Mathf.Max(duracionRetorno, 0.01f));
            avancePropio = Mathf.MoveTowards(avancePropio, objetivoPropio ? 1f : 0f, tasa * dt);
        }

        void ActualizarMirada(float dt)
        {
            if (!objetivoMirada)
            {
                FiguraEterea fig = FindAnyObjectByType<FiguraEterea>();
                if (fig) objetivoMirada = fig.transform;
            }

            Vector3 objPecho = Vector3.zero;
            Vector3 objCabeza = Vector3.zero;
            bool debeMirar = false;

            if (objetivoMirada)
            {
                Vector3 cabezaMundo = transform.position + Vector3.up * 1.55f;
                Vector3 destino = objetivoMirada.position + Vector3.up * 1.65f;
                Vector3 delta = destino - cabezaMundo;
                float dist = delta.magnitude;

                if (dist <= radioMirada && dist > 0.25f)
                {
                    Vector3 local = transform.InverseTransformDirection(delta.normalized);
                    float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                    float pitch = -Mathf.Asin(Mathf.Clamp(local.y, -0.8f, 0.8f)) * Mathf.Rad2Deg;

                    if (yaMiroCerca && Vector3.Distance(objetivoMirada.position, ultimaPosFigura) > 1.2f)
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
                            ultimaPosFigura = objetivoMirada.position;
                        }

                        float yawClamped = Mathf.Clamp(yaw, -68f, 68f);
                        float pitchClamped = Mathf.Clamp(pitch, -22f, 22f);
                        objPecho = new Vector3(pitchClamped * 0.18f, yawClamped * 0.36f, 0f);
                        objCabeza = new Vector3(pitchClamped * 0.82f, yawClamped * 0.64f, 0f);
                    }
                }
                else if (dist > radioMirada + 0.65f)
                {
                    yaMiroCerca = false;
                    tiempoMirando = 0f;
                }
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
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            bool congeladoAhora = congeladoEnMarco && !coreografiaActiva && !EnColor;
            PoseArticulada cooptada = GestosMundo3.EvaluarPoseCopiada(congeladoAhora ? 0f : tiempoInterno, reducir || congeladoAhora);
            PoseArticulada propia = GestosMundo3.EvaluarPropio(rol, tiempoInterno, semilla, reducir);

            float libManos = LibertadManos;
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

            ultimaPose = PoseArticulada.MezclarPorCadena(cooptada, propia, libManos, libBrazos, libCuerpo);
            if (coreografiaActiva && pesoCoreografia > 0.001f)
            {
                ultimaPose = PoseArticulada.MezclarPorCadena(
                    ultimaPose, poseCoreografia, pesoCoreografia, pesoCoreografia, pesoCoreografia);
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
            float mezclaGrav = ignorarGravedadObjetos ? 0f : Mathf.Lerp(0.3f, 1f, LibertadManos);
            esqueleto.Aplicar(ultimaPose, mPecho, mCabeza, gravD * mezclaGrav, gravI * mezclaGrav);

            AplicarEscalaObjeto("Objeto.D", coreografiaActiva ? escalaObjetoD : 1f);
            AplicarEscalaObjeto("Objeto.I", coreografiaActiva ? escalaObjetoI : 1f);

            if (coreografiaActiva)
            {
                if (objetivoIkManoD.HasValue && pesoIkManoD > 0.001f)
                {
                    Transform brazoD = esqueleto.ObtenerTransform("Brazo.D");
                    Transform antebrazoD = esqueleto.ObtenerTransform("Antebrazo.D");
                    Transform manoD = esqueleto.ManoD;
                    Vector3 polo = poloCodoD ?? (transform.position + transform.right * 0.45f - transform.forward * 0.35f + Vector3.up * 1.05f);

                    if (usarPuntaObjetoDEnIk && manoD && esqueleto.ObtenerTransform("Objeto.D") is Transform objD && objD)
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
                    Transform brazoI = esqueleto.ObtenerTransform("Brazo.I");
                    Transform antebrazoI = esqueleto.ObtenerTransform("Antebrazo.I");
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

        Vector3 CalcularOffsetExtremoHueso(Transform hueso)
        {
            if (!hueso) return Vector3.zero;
            SkinnedMeshRenderer smr = GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!smr || !smr.sharedMesh || smr.bones == null) return Vector3.zero;

            int idxBone = Array.IndexOf(smr.bones, hueso);
            if (idxBone < 0) return Vector3.zero;

            Mesh mesh = smr.sharedMesh;
            if (!mesh.isReadable) return Vector3.zero;

            Vector3[] verts = mesh.vertices;
            BoneWeight[] weights = mesh.boneWeights;
            Matrix4x4[] bindposes = mesh.bindposes;
            if (weights == null || weights.Length != verts.Length || bindposes == null || idxBone >= bindposes.Length)
                return Vector3.zero;

            Matrix4x4 bp = bindposes[idxBone];
            float mejorDistSq = 0f;
            Vector3 mejorLocal = Vector3.zero;
            for (int i = 0; i < verts.Length; i++)
            {
                BoneWeight bw = weights[i];
                bool pertenece = (bw.boneIndex0 == idxBone && bw.weight0 > 0.5f)
                                 || (bw.boneIndex1 == idxBone && bw.weight1 > 0.5f);
                if (!pertenece) continue;
                Vector3 localBone = bp.MultiplyPoint3x4(verts[i]);
                float d2 = localBone.sqrMagnitude;
                if (d2 > mejorDistSq)
                {
                    mejorDistSq = d2;
                    mejorLocal = localBone;
                }
            }

            return mejorDistSq > 1e-4f ? mejorLocal : Vector3.zero;
        }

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

        void AplicarEscalaObjeto(string nombreHueso, float escala)
        {
            Transform h = esqueleto?.ObtenerTransform(nombreHueso);
            if (h) h.localScale = Vector3.one * escala;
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
