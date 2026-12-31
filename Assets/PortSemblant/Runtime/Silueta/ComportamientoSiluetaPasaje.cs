using System;
using UnityEngine;

namespace PortSemblant.Silueta
{
    /// <summary>
    /// Representación geométrica del marco callejero que lleva la figura en El Pasaje (Mundo 3).
    /// Permite calcular de forma pura qué queda dentro (detenido como postal) y qué queda fuera al recortar un lado.
    /// </summary>
    public readonly struct RectMarcoCalle
    {
        public readonly Vector3 Centro;
        public readonly Vector3 EjeDerecho;
        public readonly Vector3 EjeProfundidad;
        public readonly float Ancho;
        public readonly float Alto;

        public RectMarcoCalle(Vector3 centro, float ancho, float alto, Vector3? ejeDerecho = null, Vector3? ejeProfundidad = null)
        {
            Centro = centro;
            Vector3 der = ejeDerecho ?? Vector3.right;
            der.y = 0f;
            EjeDerecho = der.sqrMagnitude > 0.0001f ? der.normalized : Vector3.right;

            Vector3 prof = ejeProfundidad ?? Vector3.Cross(Vector3.up, EjeDerecho);
            prof.y = 0f;
            EjeProfundidad = prof.sqrMagnitude > 0.0001f ? prof.normalized : Vector3.forward;

            Ancho = Mathf.Max(0.4f, ancho);
            Alto = Mathf.Max(0.4f, alto);
        }

        public Vector3 PuntoDeBorde(LadoDeMarco lado, float fraccionRecorte = 0f)
        {
            float rec = Mathf.Clamp(fraccionRecorte, 0f, 0.45f);
            return lado switch
            {
                LadoDeMarco.Izquierdo => Centro - EjeDerecho * (Ancho * (0.5f - rec)),
                LadoDeMarco.Derecho => Centro + EjeDerecho * (Ancho * (0.5f - rec)),
                LadoDeMarco.Superior => Centro + EjeProfundidad * (Alto * (0.5f - rec)),
                LadoDeMarco.Inferior => Centro - EjeProfundidad * (Alto * (0.5f - rec)),
                _ => Centro,
            };
        }

        public RectMarcoCalle Recortado(LadoDeMarco lado, float fraccionRecorte)
        {
            float rec = Mathf.Clamp(fraccionRecorte, 0f, 0.45f);
            if (rec <= 0.0001f) return this;

            float nuevoAncho = Ancho;
            float nuevoAlto = Alto;
            Vector3 nuevoCentro = Centro;

            switch (lado)
            {
                case LadoDeMarco.Izquierdo:
                {
                    float perdida = Ancho * rec;
                    nuevoAncho = Mathf.Max(0.4f, Ancho - perdida);
                    nuevoCentro = Centro + EjeDerecho * ((Ancho - nuevoAncho) * 0.5f);
                    break;
                }
                case LadoDeMarco.Derecho:
                {
                    float perdida = Ancho * rec;
                    nuevoAncho = Mathf.Max(0.4f, Ancho - perdida);
                    nuevoCentro = Centro - EjeDerecho * ((Ancho - nuevoAncho) * 0.5f);
                    break;
                }
                case LadoDeMarco.Superior:
                {
                    float perdida = Alto * rec;
                    nuevoAlto = Mathf.Max(0.4f, Alto - perdida);
                    nuevoCentro = Centro - EjeProfundidad * ((Alto - nuevoAlto) * 0.5f);
                    break;
                }
                case LadoDeMarco.Inferior:
                {
                    float perdida = Alto * rec;
                    nuevoAlto = Mathf.Max(0.4f, Alto - perdida);
                    nuevoCentro = Centro + EjeProfundidad * ((Alto - nuevoAlto) * 0.5f);
                    break;
                }
            }

            return new RectMarcoCalle(nuevoCentro, nuevoAncho, nuevoAlto, EjeDerecho, EjeProfundidad);
        }

        public bool ContienePuntoXZ(Vector3 punto)
        {
            Vector3 d = punto - Centro;
            d.y = 0f;
            float x = Vector3.Dot(d, EjeDerecho);
            float z = Vector3.Dot(d, EjeProfundidad);
            return Mathf.Abs(x) <= Ancho * 0.5f && Mathf.Abs(z) <= Alto * 0.5f;
        }
    }

    /// <summary>Instantánea del recorte que aplica la Silueta sobre uno de los cuatro lados del marco.</summary>
    public readonly struct EstadoRecorteMarco
    {
        public readonly bool Activo;
        public readonly LadoDeMarco Lado;
        public readonly float FraccionRecorte;
        public readonly Vector3 PuntoBordeMundo;
        public readonly RectMarcoCalle MarcoOriginal;
        public readonly RectMarcoCalle MarcoResultante;

        public EstadoRecorteMarco(
            bool activo,
            LadoDeMarco lado,
            float fraccionRecorte,
            Vector3 puntoBordeMundo,
            RectMarcoCalle marcoOriginal,
            RectMarcoCalle marcoResultante)
        {
            Activo = activo;
            Lado = lado;
            FraccionRecorte = fraccionRecorte;
            PuntoBordeMundo = puntoBordeMundo;
            MarcoOriginal = marcoOriginal;
            MarcoResultante = marcoResultante;
        }
    }

    /// <summary>
    /// Comportamiento del Mundo 3 (El Pasaje): la Silueta se acerca al borde elegido del marco callejero
    /// y lo recorta desde ese lado, obligando a decidir qué se queda dentro y qué se deja fuera.
    /// Nunca cierra el marco del todo ni atasca al jugador: apartarla libera el lado durante una pausa clara.
    /// </summary>
    public sealed class ComportamientoSiluetaPasaje : IComportamientoSilueta
    {
        public const float FraccionRecortePorDefecto = 0.34f;
        public const float FraccionRecorteMaximaSegura = 0.45f;
        public const float VelocidadAcercamientoPorDefecto = 2.0f;
        public const float VelocidadRecortePorDefecto = 0.55f;
        public const float PausaAlApartarPorDefecto = 4.0f;
        public const float DistanciaBordeActuar = 0.35f;

        static readonly LadoDeMarco[] TodosLosLados =
        {
            LadoDeMarco.Izquierdo,
            LadoDeMarco.Derecho,
            LadoDeMarco.Superior,
            LadoDeMarco.Inferior,
        };

        static string EtiquetaLado(LadoDeMarco lado) => lado switch
        {
            LadoDeMarco.Izquierdo => "Izquierdo",
            LadoDeMarco.Derecho => "Derecho",
            LadoDeMarco.Superior => "Superior",
            LadoDeMarco.Inferior => "Inferior",
            _ => "Derecho",
        };

        RectMarcoCalle marcoObjetivo = new(Vector3.zero, 4.5f, 3.2f);
        bool tieneMarco;
        LadoDeMarco ladoActual = LadoDeMarco.Derecho;
        float fraccionObjetivo = FraccionRecortePorDefecto;
        float fraccionActual;
        float velocidadAcercamiento = VelocidadAcercamientoPorDefecto;
        float velocidadRecorte = VelocidadRecortePorDefecto;
        float pausaAlApartar = PausaAlApartarPorDefecto;
        float tiempoDistraidaRestante;
        bool emitioSonidoInicioRecorte;

        public ModoSilueta Modo => ModoSilueta.RecortePasaje;
        public EstadoActividadSilueta Estado { get; private set; } = EstadoActividadSilueta.EnCartel;
        public Vector3 Posicion { get; private set; }
        public Vector3 Direccion { get; private set; } = Vector3.forward;
        public bool EnAccion => Estado == EstadoActividadSilueta.Actuando && fraccionActual > 0.01f;
        public float ProgresoAccion => fraccionObjetivo > 0.001f ? Mathf.Clamp01(fraccionActual / fraccionObjetivo) : 0f;
        public float VelocidadActual { get; private set; }

        public LadoDeMarco LadoActual => ladoActual;
        public float FraccionRecorte => fraccionActual;
        public bool TieneMarcoObjetivo => tieneMarco;

        public EstadoRecorteMarco EstadoRecorte => new(
            activo: tieneMarco && fraccionActual > 0.005f,
            lado: ladoActual,
            fraccionRecorte: fraccionActual,
            puntoBordeMundo: tieneMarco ? marcoObjetivo.PuntoDeBorde(ladoActual, fraccionActual) : Posicion,
            marcoOriginal: marcoObjetivo,
            marcoResultante: tieneMarco ? marcoObjetivo.Recortado(ladoActual, fraccionActual) : marcoObjetivo);

        public event Action<EstadoRecorteMarco> AlActualizarRecorte;
        public event Action<LadoDeMarco> AlIniciarRecorte;
        public event Action<LadoDeMarco> AlSoltarRecorte;

        public void FijarParametrosRecorte(
            float fraccionRecorteObjetivo = FraccionRecortePorDefecto,
            float velocidadMetrosPorSegundo = VelocidadAcercamientoPorDefecto,
            float velocidadCierre = VelocidadRecortePorDefecto,
            float duracionPausaAlApartar = PausaAlApartarPorDefecto)
        {
            fraccionObjetivo = Mathf.Clamp(fraccionRecorteObjetivo, 0.10f, FraccionRecorteMaximaSegura);
            velocidadAcercamiento = Mathf.Max(0.4f, velocidadMetrosPorSegundo);
            velocidadRecorte = Mathf.Max(0.15f, velocidadCierre);
            pausaAlApartar = Mathf.Max(1.0f, duracionPausaAlApartar);
        }

        public void ActualizarMarcoObjetivo(RectMarcoCalle marco, LadoDeMarco? ladoPreferido = null)
        {
            marcoObjetivo = marco;
            bool recienAsignado = !tieneMarco;
            tieneMarco = true;

            if (ladoPreferido.HasValue)
            {
                if (ladoPreferido.Value != ladoActual)
                {
                    ladoActual = ladoPreferido.Value;
                    fraccionActual = 0f;
                    emitioSonidoInicioRecorte = false;
                }
            }
            else if (recienAsignado)
            {
                ladoActual = ElegirLadoMasCercano(marco, Posicion);
            }

            if (Estado == EstadoActividadSilueta.EnCartel)
                Estado = EstadoActividadSilueta.Caminando;
        }

        public void CambiarLado(LadoDeMarco nuevoLado)
        {
            if (ladoActual == nuevoLado) return;
            LadoDeMarco previo = ladoActual;
            bool estabaRecortando = fraccionActual > 0.005f;
            ladoActual = nuevoLado;
            fraccionActual = 0f;
            emitioSonidoInicioRecorte = false;
            if (estabaRecortando) AlSoltarRecorte?.Invoke(previo);
            if (Estado == EstadoActividadSilueta.Actuando)
                Estado = EstadoActividadSilueta.Caminando;
        }

        /// <summary>Libera el lado recortado y pausa a la Silueta para que quien juega recomponga el marco sin atasco.</summary>
        public void ApartarRecorte()
        {
            bool tenia = fraccionActual > 0.005f;
            fraccionActual = 0f;
            emitioSonidoInicioRecorte = false;
            tiempoDistraidaRestante = pausaAlApartar;
            Estado = EstadoActividadSilueta.Distraida;
            VelocidadActual = 0f;
            if (tenia) AlSoltarRecorte?.Invoke(ladoActual);
            AlActualizarRecorte?.Invoke(EstadoRecorte);
        }

        public void SoltarRecorte()
        {
            bool tenia = fraccionActual > 0.005f;
            tieneMarco = false;
            fraccionActual = 0f;
            emitioSonidoInicioRecorte = false;
            if (tenia) AlSoltarRecorte?.Invoke(ladoActual);
            AlActualizarRecorte?.Invoke(EstadoRecorte);
        }

        public void Reiniciar(Vector3 posicionInicial, Vector3 direccionInicial)
        {
            Posicion = posicionInicial;
            Vector3 d = new Vector3(direccionInicial.x, 0f, direccionInicial.z);
            Direccion = d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.forward;
            Estado = EstadoActividadSilueta.Caminando;
            fraccionActual = 0f;
            tiempoDistraidaRestante = 0f;
            VelocidadActual = 0f;
            emitioSonidoInicioRecorte = false;
        }

        public void SolicitarRetirada()
        {
            bool tenia = fraccionActual > 0.005f;
            fraccionActual = 0f;
            emitioSonidoInicioRecorte = false;
            Estado = EstadoActividadSilueta.Retirandose;
            VelocidadActual = 0f;
            if (tenia) AlSoltarRecorte?.Invoke(ladoActual);
            AlActualizarRecorte?.Invoke(EstadoRecorte);
        }

        public void Avanzar(float dt, bool movimientoReducido, Action<EventoSonidoSilueta> emitirSonido)
        {
            dt = Mathf.Max(0f, dt);

            if (Estado == EstadoActividadSilueta.EnCartel)
            {
                VelocidadActual = 0f;
                return;
            }

            if (Estado == EstadoActividadSilueta.Retirandose)
            {
                fraccionActual = Mathf.MoveTowards(fraccionActual, 0f, dt * velocidadRecorte * 1.5f);
                VelocidadActual = 0f;
                if (fraccionActual <= 0.001f)
                    Estado = EstadoActividadSilueta.EnCartel;
                return;
            }

            if (Estado == EstadoActividadSilueta.Distraida)
            {
                VelocidadActual = 0f;
                tiempoDistraidaRestante -= dt;
                if (tiempoDistraidaRestante <= 0f)
                {
                    tiempoDistraidaRestante = 0f;
                    Estado = EstadoActividadSilueta.Caminando;
                }
                return;
            }

            if (!tieneMarco)
            {
                VelocidadActual = 0f;
                return;
            }

            Vector3 puntoBorde = marcoObjetivo.PuntoDeBorde(ladoActual, fraccionActual);
            Vector3 haciaBorde = puntoBorde - Posicion;
            haciaBorde.y = 0f;
            float dist = haciaBorde.magnitude;

            if (Estado != EstadoActividadSilueta.Actuando && dist > DistanciaBordeActuar)
            {
                Vector3 dir = haciaBorde / dist;
                Direccion = dir;
                float paso = Mathf.Min(dist, velocidadAcercamiento * dt);
                Posicion = new Vector3(Posicion.x + dir.x * paso, Posicion.y, Posicion.z + dir.z * paso);
                VelocidadActual = dt > 0.0001f ? paso / dt : 0f;
                Estado = EstadoActividadSilueta.Caminando;
                return;
            }

            // En el borde del marco: empuja el recorte hacia el interior de forma estable y legible.
            Estado = EstadoActividadSilueta.Actuando;
            float previa = fraccionActual;
            fraccionActual = Mathf.MoveTowards(fraccionActual, fraccionObjetivo, velocidadRecorte * dt);

            Vector3 puntoActualizado = marcoObjetivo.PuntoDeBorde(ladoActual, fraccionActual);
            Vector3 pasoBorde = puntoActualizado - Posicion;
            pasoBorde.y = 0f;
            float avance = Mathf.Min(pasoBorde.magnitude, velocidadAcercamiento * dt);
            if (pasoBorde.sqrMagnitude > 0.0001f)
                Posicion = new Vector3(Posicion.x + pasoBorde.normalized.x * avance, Posicion.y, Posicion.z + pasoBorde.normalized.z * avance);
            VelocidadActual = dt > 0.0001f ? avance / dt : 0f;

            Vector3 haciaCentro = marcoObjetivo.Centro - Posicion;
            haciaCentro.y = 0f;
            if (haciaCentro.sqrMagnitude > 0.0001f)
                Direccion = haciaCentro.normalized;

            if (!emitioSonidoInicioRecorte && fraccionActual > 0.005f)
            {
                emitioSonidoInicioRecorte = true;
                AlIniciarRecorte?.Invoke(ladoActual);
                emitirSonido?.Invoke(new EventoSonidoSilueta(
                    ModoSilueta.RecortePasaje,
                    TipoEventoSonidoSilueta.RecorteMarco,
                    puntoActualizado,
                    intensidad: 1f,
                    etiqueta: EtiquetaLado(ladoActual),
                    movimientoReducido: movimientoReducido));
            }

            if (Mathf.Abs(fraccionActual - previa) > 0.0001f || previa <= 0.005f)
                AlActualizarRecorte?.Invoke(EstadoRecorte);
        }

        public static LadoDeMarco ElegirLadoMasCercano(RectMarcoCalle marco, Vector3 posicion)
        {
            LadoDeMarco mejor = LadoDeMarco.Derecho;
            float menorSq = float.PositiveInfinity;
            for (int i = 0; i < TodosLosLados.Length; i++)
            {
                Vector3 p = marco.PuntoDeBorde(TodosLosLados[i]);
                Vector3 d = p - posicion;
                d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq < menorSq)
                {
                    menorSq = sq;
                    mejor = TodosLosLados[i];
                }
            }
            return mejor;
        }
    }
}
