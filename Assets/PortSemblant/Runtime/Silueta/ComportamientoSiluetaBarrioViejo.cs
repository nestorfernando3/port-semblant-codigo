using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Silueta
{
    /// <summary>Registro temporal de una postura o gesto de quien juega, reproducido por la Silueta con retraso.</summary>
    public readonly struct MuestraDeEco
    {
        public readonly float Tiempo;
        public readonly Vector3 Posicion;
        public readonly Vector3 Direccion;
        public readonly TipoGestoEco Gesto;
        public readonly string EtiquetaGesto;
        public readonly bool LineaSuelta;

        public MuestraDeEco(
            float tiempo,
            Vector3 posicion,
            Vector3 direccion,
            TipoGestoEco gesto = TipoGestoEco.Ninguno,
            string etiquetaGesto = null,
            bool lineaSuelta = false)
        {
            Tiempo = tiempo;
            Posicion = posicion;
            Vector3 dirPlana = new Vector3(direccion.x, 0f, direccion.z);
            Direccion = dirPlana.sqrMagnitude > 0.0001f ? dirPlana.normalized : Vector3.forward;
            Gesto = gesto;
            EtiquetaGesto = etiquetaGesto ?? string.Empty;
            LineaSuelta = lineaSuelta;
        }
    }

    /// <summary>
    /// Comportamiento del Mundo 5 (Barrio Viejo): repite los pasos y gestos de quien juega con unos segundos de retraso.
    /// Permite usar el eco para sostener puertas u ocupar poses, chocar con una copia anterior y quedarse sin nada que
    /// copiar cuando quien juega suelta la línea o deja huecos abiertos en el carnaval.
    /// </summary>
    public sealed class ComportamientoSiluetaBarrioViejo : IComportamientoSilueta
    {
        public const float RetrasoPorDefecto = 2.4f;
        public const float RadioChoquePorDefecto = 0.72f;
        public const float UmbralHuecoPorDefecto = 1.5f;
        public const float DuracionPausaChoquePorDefecto = 3.0f;
        public const float IntervaloMuestreoMinimo = 0.03f;

        readonly List<MuestraDeEco> historial = new(256);

        float retrasoSegundos = RetrasoPorDefecto;
        float radioChoqueConCopia = RadioChoquePorDefecto;
        float umbralHuecoSegundos = UmbralHuecoPorDefecto;
        float duracionPausaChoque = DuracionPausaChoquePorDefecto;
        float reloj;
        float ultimoTiempoMuestra = -10f;
        float ultimoTiempoGestoReproducido = -10f;
        float pulsoGesto;
        float tiempoSinGestoEnEco;
        float tiempoPausaChoqueRestante;
        float distanciaPasoAcumulada;

        Vector3? puntoCopiaAnterior;
        bool chocoConSuCopia;
        bool enHuecoSinCopiar;
        bool tieneEcoDisponible;
        MuestraDeEco muestraActual;
        TipoGestoEco gestoActual = TipoGestoEco.Ninguno;
        string etiquetaGestoActual = string.Empty;
        int copiasEmitidas;
        int indiceUltimoGestoDisparado = -1;
        int cursorEvaluacion;

        static string EtiquetaGestoPorDefecto(TipoGestoEco gesto) => gesto switch
        {
            TipoGestoEco.Ninguno => "Ninguno",
            TipoGestoEco.Paso => "Paso",
            TipoGestoEco.Tirar => "Tirar",
            TipoGestoEco.MarcarRitmo => "MarcarRitmo",
            TipoGestoEco.Colgar => "Colgar",
            TipoGestoEco.Sostener => "Sostener",
            TipoGestoEco.Pose => "Pose",
            TipoGestoEco.SoltarLinea => "SoltarLinea",
            _ => string.Empty,
        };

        public ModoSilueta Modo => ModoSilueta.EcoBarrioViejo;
        public EstadoActividadSilueta Estado { get; private set; } = EstadoActividadSilueta.EnCartel;
        public Vector3 Posicion { get; private set; }
        public Vector3 Direccion { get; private set; } = Vector3.forward;
        public bool EnAccion => pulsoGesto > 0.01f;
        public float ProgresoAccion => Mathf.Clamp01(pulsoGesto);
        public float VelocidadActual { get; private set; }

        public float RetrasoSegundos => retrasoSegundos;
        public float RelojInterno => reloj;
        public bool TieneEcoDisponible => tieneEcoDisponible;
        public bool EnHuecoSinCopiar => enHuecoSinCopiar;
        public bool ChocoConSuCopia => chocoConSuCopia;
        public MuestraDeEco MuestraActual => muestraActual;
        public TipoGestoEco GestoActual => gestoActual;
        public string EtiquetaGestoActual => etiquetaGestoActual;
        public int CantidadMuestrasEnBufer => historial.Count;
        public int CopiasEmitidas => copiasEmitidas;

        public event Action<MuestraDeEco> AlReproducirGesto;
        public event Action<Vector3> AlChocarConCopia;
        public event Action AlQuedarSinNadaQueCopiar;

        public void ConfigurarEco(
            float nuevoRetrasoSegundos = RetrasoPorDefecto,
            float nuevoRadioChoque = RadioChoquePorDefecto,
            float nuevoUmbralHuecoSegundos = UmbralHuecoPorDefecto,
            float nuevaPausaChoqueSegundos = DuracionPausaChoquePorDefecto)
        {
            retrasoSegundos = Mathf.Clamp(nuevoRetrasoSegundos, 0.35f, 8.0f);
            radioChoqueConCopia = Mathf.Max(0.25f, nuevoRadioChoque);
            umbralHuecoSegundos = Mathf.Max(0.4f, nuevoUmbralHuecoSegundos);
            duracionPausaChoque = Mathf.Max(0.5f, nuevaPausaChoqueSegundos);
        }

        public void FijarPuntoCopiaAnterior(Vector3? posicionCopia)
        {
            puntoCopiaAnterior = posicionCopia;
            if (!posicionCopia.HasValue)
            {
                chocoConSuCopia = false;
                tiempoPausaChoqueRestante = 0f;
            }
        }

        public void RegistrarEstadoJugador(
            Vector3 posicion,
            Vector3 direccion,
            TipoGestoEco gesto = TipoGestoEco.Ninguno,
            string etiquetaGesto = null,
            bool lineaSuelta = false)
        {
            bool esEventoDiscreto = gesto != TipoGestoEco.Ninguno || lineaSuelta;
            if (!esEventoDiscreto && historial.Count > 0 && (reloj - ultimoTiempoMuestra) < IntervaloMuestreoMinimo)
            {
                Vector3 prev = historial[historial.Count - 1].Posicion;
                if ((posicion - prev).sqrMagnitude < 0.0004f) return;
            }

            ultimoTiempoMuestra = reloj;
            historial.Add(new MuestraDeEco(reloj, posicion, direccion, gesto, etiquetaGesto, lineaSuelta));
        }

        public void RegistrarGesto(Vector3 posicion, Vector3 direccion, TipoGestoEco gesto, string etiquetaGesto = null)
        {
            bool suelta = gesto == TipoGestoEco.SoltarLinea;
            RegistrarEstadoJugador(posicion, direccion, gesto, etiquetaGesto, suelta);
        }

        public void ReiniciarHistorial()
        {
            historial.Clear();
            reloj = 0f;
            ultimoTiempoMuestra = -10f;
            ultimoTiempoGestoReproducido = -10f;
            indiceUltimoGestoDisparado = -1;
            cursorEvaluacion = 0;
            tieneEcoDisponible = false;
            enHuecoSinCopiar = false;
            chocoConSuCopia = false;
            tiempoSinGestoEnEco = 0f;
            tiempoPausaChoqueRestante = 0f;
            distanciaPasoAcumulada = 0f;
            gestoActual = TipoGestoEco.Ninguno;
            etiquetaGestoActual = string.Empty;
            copiasEmitidas = 0;
        }

        public void Reiniciar(Vector3 posicionInicial, Vector3 direccionInicial)
        {
            Posicion = posicionInicial;
            Vector3 d = new Vector3(direccionInicial.x, 0f, direccionInicial.z);
            Direccion = d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.forward;
            ReiniciarHistorial();
            Estado = EstadoActividadSilueta.Caminando;
            VelocidadActual = 0f;
            pulsoGesto = 0f;
        }

        public void SolicitarRetirada()
        {
            Estado = EstadoActividadSilueta.Retirandose;
            VelocidadActual = 0f;
            pulsoGesto = 0f;
        }

        public void Avanzar(float dt, bool movimientoReducido, Action<EventoSonidoSilueta> emitirSonido)
        {
            dt = Mathf.Max(0f, dt);
            reloj += dt;

            if (pulsoGesto > 0f)
                pulsoGesto = Mathf.Max(0f, pulsoGesto - dt * 2.5f);

            if (Estado == EstadoActividadSilueta.EnCartel)
            {
                VelocidadActual = 0f;
                return;
            }

            if (Estado == EstadoActividadSilueta.Retirandose)
            {
                VelocidadActual = 0f;
                Estado = EstadoActividadSilueta.EnCartel;
                return;
            }

            float tiempoEco = reloj - retrasoSegundos;
            if (historial.Count == 0 || tiempoEco < historial[0].Tiempo)
            {
                tieneEcoDisponible = false;
                VelocidadActual = 0f;
                return;
            }

            tieneEcoDisponible = true;
            Vector3 posPrevia = Posicion;
            MuestraDeEco evaluada = EvaluarMuestraEn(tiempoEco, out bool gestoDisparado, out MuestraDeEco muestraGesto);
            muestraActual = evaluada;

            if (evaluada.LineaSuelta)
            {
                VelocidadActual = 0f;
                gestoActual = TipoGestoEco.Ninguno;
                etiquetaGestoActual = string.Empty;
                ActivarHuecoSinCopiar();
                Estado = EstadoActividadSilueta.Distraida;
                DepurarHistorialAntiguo(tiempoEco);
                return;
            }

            // Si sigue en pausa tras chocar con su propia copia, mantiene la detención sin bloquear ni dañar.
            if (tiempoPausaChoqueRestante > 0f)
            {
                tiempoPausaChoqueRestante = Mathf.Max(0f, tiempoPausaChoqueRestante - dt);
                VelocidadActual = 0f;
                Estado = EstadoActividadSilueta.Distraida;
                if (tiempoPausaChoqueRestante <= 0f) chocoConSuCopia = false;
                DepurarHistorialAntiguo(tiempoEco);
                return;
            }

            // Si cruza un punto ocupado por su copia previa, se detiene durante la pausa de choque.
            if (puntoCopiaAnterior.HasValue)
            {
                Vector3 dCopia = evaluada.Posicion - puntoCopiaAnterior.Value;
                dCopia.y = 0f;
                if (dCopia.magnitude <= radioChoqueConCopia)
                {
                    Posicion = evaluada.Posicion;
                    Direccion = evaluada.Direccion;
                    VelocidadActual = 0f;
                    Estado = EstadoActividadSilueta.Distraida;
                    chocoConSuCopia = true;
                    tiempoPausaChoqueRestante = duracionPausaChoque;
                    AlChocarConCopia?.Invoke(Posicion);
                    emitirSonido?.Invoke(new EventoSonidoSilueta(
                        ModoSilueta.EcoBarrioViejo,
                        TipoEventoSonidoSilueta.ChoqueConCopia,
                        Posicion,
                        intensidad: 1f,
                        etiqueta: "choque-copia",
                        movimientoReducido: movimientoReducido));
                    DepurarHistorialAntiguo(tiempoEco);
                    return;
                }
            }

            chocoConSuCopia = false;
            Posicion = evaluada.Posicion;
            Direccion = evaluada.Direccion;

            Vector3 desplazamiento = Posicion - posPrevia;
            desplazamiento.y = 0f;
            float distancia = desplazamiento.magnitude;
            VelocidadActual = dt > 0.0001f ? distancia / dt : 0f;
            distanciaPasoAcumulada += distancia;

            if (distanciaPasoAcumulada >= 0.85f)
            {
                distanciaPasoAcumulada -= 0.85f;
                emitirSonido?.Invoke(new EventoSonidoSilueta(
                    ModoSilueta.EcoBarrioViejo,
                    TipoEventoSonidoSilueta.EcoPaso,
                    Posicion,
                    intensidad: 0.75f,
                    etiqueta: "eco-paso",
                    movimientoReducido: movimientoReducido));
            }

            if (gestoDisparado)
            {
                gestoActual = muestraGesto.Gesto;
                etiquetaGestoActual = muestraGesto.EtiquetaGesto;
                ultimoTiempoGestoReproducido = tiempoEco;
                tiempoSinGestoEnEco = 0f;
                enHuecoSinCopiar = false;
                pulsoGesto = 1f;
                copiasEmitidas++;

                AlReproducirGesto?.Invoke(muestraGesto);
                emitirSonido?.Invoke(new EventoSonidoSilueta(
                    ModoSilueta.EcoBarrioViejo,
                    TipoEventoSonidoSilueta.EcoGesto,
                    Posicion,
                    intensidad: 1f,
                    etiqueta: string.IsNullOrEmpty(muestraGesto.EtiquetaGesto) ? EtiquetaGestoPorDefecto(muestraGesto.Gesto) : muestraGesto.EtiquetaGesto,
                    movimientoReducido: movimientoReducido));
            }
            else
            {
                if (VelocidadActual < 0.08f)
                    tiempoSinGestoEnEco += dt;
                else
                {
                    tiempoSinGestoEnEco = 0f;
                    enHuecoSinCopiar = false;
                }

                if (tiempoSinGestoEnEco >= umbralHuecoSegundos && (tiempoEco - ultimoTiempoGestoReproducido) >= umbralHuecoSegundos)
                    ActivarHuecoSinCopiar();
            }

            Estado = pulsoGesto > 0.05f
                ? EstadoActividadSilueta.Actuando
                : (enHuecoSinCopiar ? EstadoActividadSilueta.Distraida : EstadoActividadSilueta.Caminando);

            DepurarHistorialAntiguo(tiempoEco);
        }

        void ActivarHuecoSinCopiar()
        {
            if (enHuecoSinCopiar) return;
            enHuecoSinCopiar = true;
            AlQuedarSinNadaQueCopiar?.Invoke();
        }

        MuestraDeEco EvaluarMuestraEn(float tiempoEco, out bool gestoDisparado, out MuestraDeEco muestraGesto)
        {
            gestoDisparado = false;
            muestraGesto = default;

            int inicio = cursorEvaluacion < historial.Count && historial[cursorEvaluacion].Tiempo <= tiempoEco
                ? cursorEvaluacion
                : 0;
            int idx = inicio;
            for (int i = inicio; i < historial.Count; i++)
            {
                if (historial[i].Tiempo <= tiempoEco)
                {
                    idx = i;
                    if (i > indiceUltimoGestoDisparado && historial[i].Gesto != TipoGestoEco.Ninguno)
                    {
                        indiceUltimoGestoDisparado = i;
                        if (historial[i].Gesto != TipoGestoEco.SoltarLinea)
                        {
                            gestoDisparado = true;
                            muestraGesto = historial[i];
                        }
                    }
                }
                else
                {
                    break;
                }
            }
            cursorEvaluacion = idx;

            MuestraDeEco a = historial[idx];
            if (idx + 1 >= historial.Count) return a;

            MuestraDeEco b = historial[idx + 1];
            float span = b.Tiempo - a.Tiempo;
            float t = span > 0.0001f ? Mathf.Clamp01((tiempoEco - a.Tiempo) / span) : 0f;

            Vector3 pos = Vector3.Lerp(a.Posicion, b.Posicion, t);
            Vector3 dir = Vector3.Slerp(a.Direccion, b.Direccion, t);
            if (dir.sqrMagnitude < 0.0001f) dir = a.Direccion;

            return new MuestraDeEco(
                tiempoEco,
                pos,
                dir.normalized,
                a.Gesto,
                a.EtiquetaGesto,
                a.LineaSuelta);
        }

        void DepurarHistorialAntiguo(float tiempoEco)
        {
            float limite = tiempoEco - 3.0f;
            int borrar = 0;
            while (borrar < historial.Count - 2 && historial[borrar].Tiempo < limite)
                borrar++;
            if (borrar >= 32 || (borrar > 0 && historial.Count > 256))
            {
                historial.RemoveRange(0, borrar);
                indiceUltimoGestoDisparado = Mathf.Max(-1, indiceUltimoGestoDisparado - borrar);
                cursorEvaluacion = Mathf.Max(0, cursorEvaluacion - borrar);
            }
        }
    }
}
