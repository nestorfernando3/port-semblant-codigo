using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Controla en tiempo real a un habitante del Mundo 4: alterna entre la pose del cartel (Estatua)
    /// y su gesto propio al recibir el estado de <see cref="HabitanteEnEscena"/> o el color de
    /// <see cref="SensorDeColor"/>, arrancando el despertar desde las manos hacia el cuerpo entero
    /// y mirando a la figura con cabeza y torso.
    /// </summary>
    [DefaultExecutionOrder(5)]
    public sealed class ComportamientoMundo4 : MonoBehaviour, IComportamientoHabitante
    {
        [SerializeField] RolMundo4 rol;
        [SerializeField] float semilla = 1f;
        [SerializeField] float duracionDespertar = 2.2f;
        [SerializeField] float duracionRetorno = 1.2f;
        [SerializeField] float radioMirada = 4.8f;
        [SerializeField] float tiempoAtencion = 3.6f;

        EsqueletoPersonaje esqueleto;
        Transform objetivoMirada;
        bool estadoForzado;
        bool forzadoPropio;
        float avancePropio;
        float tiempoInterno;

        float pesoMirada;
        float tiempoMirando;
        bool yaMiroCerca;
        Vector3 ultimaPosFigura;
        Vector3 miradaPechoActual, miradaCabezaActual;
        PoseArticulada ultimaPose;
        float proxBusquedaFigura;

        public RolMundo4 Rol => rol;
        public string IdPersona => DatosRolMundo4.IdPersona(rol);
        public bool TieneEsqueleto => Esqueleto.CantidadHuesos > 0;
        public float Libertad => avancePropio;
        public float LibertadManos => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(avancePropio / 0.36f));
        public float LibertadBrazos => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((avancePropio - 0.22f) / 0.46f));
        public float LibertadCuerpo => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((avancePropio - 0.44f) / 0.56f));
        public bool EnColor { get; private set; }
        public float PesoMirada => pesoMirada;
        public PoseArticulada UltimaPose => ultimaPose;
        public EsqueletoPersonaje Esqueleto => esqueleto ??= new EsqueletoPersonaje(transform);

        public void Configurar(RolMundo4 nuevoRol, float nuevaSemilla)
        {
            rol = nuevoRol;
            semilla = nuevaSemilla;
            avancePropio = 0f;
        }

        public void FijarEstadoDesdeHabitante(bool propio, bool inmediato = false) =>
            ForzarEstado(propio, inmediato);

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
                avancePropio = 0f;
        }

        void OnEnable() => EvaluarYAplicar();

        void LateUpdate() =>
            AvanzarInterno(Mathf.Min(Time.deltaTime, 0.1f), CribadorDePersonajes.DebeAplicarEsqueleto(transform.position));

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

            float factorEstado = Mathf.Lerp(0.18f, 1f, LibertadCuerpo);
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
            float libM = LibertadManos;
            float libB = LibertadBrazos;
            float libC = LibertadCuerpo;
            if (libM <= 0f)
            {
                ultimaPose = PoseCartelMundo4.Evaluar(tiempoInterno, reducir);
            }
            else if (libC >= 1f)
            {
                ultimaPose = GestosMundo4.Evaluar(rol, tiempoInterno, semilla, reducir);
            }
            else
            {
                PoseArticulada cooptada = PoseCartelMundo4.Evaluar(tiempoInterno, reducir);
                PoseArticulada propia = GestosMundo4.Evaluar(rol, tiempoInterno, semilla, reducir);
                ultimaPose = PoseArticulada.MezclarPorCadena(cooptada, propia, libM, libB, libC);
            }

            (float gravD, float gravI) = DatosRolMundo4.GravedadObjetos(rol);
            esqueleto.Aplicar(ultimaPose, miradaPechoActual, miradaCabezaActual, gravD, gravI);
        }
    }
}
