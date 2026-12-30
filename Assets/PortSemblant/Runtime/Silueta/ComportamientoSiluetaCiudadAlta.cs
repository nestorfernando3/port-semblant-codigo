using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Silueta
{
    /// <summary>
    /// Firma impresa idéntica estampada por la Silueta alrededor de la placa en Ciudad Alta (Mundo 4).
    /// Todas repiten la misma rúbrica oficial: suman volumen, jamás diversidad de voces.
    /// </summary>
    public readonly struct FirmaImpresaSilueta
    {
        public readonly int Indice;
        public readonly Vector3 Posicion;
        public readonly float AnguloGrados;
        public readonly string RubricaImpresa;
        public readonly float RadioImpreso;

        public FirmaImpresaSilueta(int indice, Vector3 posicion, float anguloGrados, string rubricaImpresa, float radioImpreso)
        {
            Indice = indice;
            Posicion = posicion;
            AnguloGrados = anguloGrados;
            RubricaImpresa = rubricaImpresa ?? "PORT-SEMBLANT";
            RadioImpreso = Mathf.Max(0.25f, radioImpreso);
        }
    }

    /// <summary>
    /// Comportamiento del Mundo 4 (Ciudad Alta): la Silueta rodea la placa estampando firmas idénticas
    /// que imprimen el suelo. Sin importar cuántas reúna, siempre cuentan como una sola voz repetida:
    /// quien reúne voces distintas supera sus firmas y hace retroceder lo impreso.
    /// </summary>
    public sealed class ComportamientoSiluetaCiudadAlta : IComportamientoSilueta
    {
        public const float RadioAnilloPorDefecto = 2.4f;
        public const float IntervaloFirmaPorDefecto = 3.2f;
        public const int MaximoFirmasPorDefecto = 12;
        public const float VelocidadRondaPorDefecto = 1.55f;

        readonly List<FirmaImpresaSilueta> firmas = new();

        Vector3 posicionPlaca;
        bool placaConfigurada;
        float radioAnillo = RadioAnilloPorDefecto;
        float intervaloFirma = IntervaloFirmaPorDefecto;
        int maximoFirmas = MaximoFirmasPorDefecto;
        string rubricaImpresa = "PORT-SEMBLANT";
        float velocidadRonda = VelocidadRondaPorDefecto;

        float anguloActualRad;
        float relojFirma;
        float pulsoFirma;

        public ModoSilueta Modo => ModoSilueta.FirmasCiudadAlta;
        public EstadoActividadSilueta Estado { get; private set; } = EstadoActividadSilueta.EnCartel;
        public Vector3 Posicion { get; private set; }
        public Vector3 Direccion { get; private set; } = Vector3.forward;
        public bool EnAccion => pulsoFirma > 0.01f;
        public float ProgresoAccion => Mathf.Clamp01(pulsoFirma);
        public float VelocidadActual { get; private set; }

        public Vector3 PosicionPlaca => posicionPlaca;
        public float RadioAnillo => radioAnillo;
        public int MaximoFirmas => maximoFirmas;
        public string RubricaImpresa => rubricaImpresa;
        public int CantidadFirmas => firmas.Count;

        /// <summary>Todas las firmas de la Silueta son idénticas: como mucho suman una única voz oficial.</summary>
        public int VocesDistintas => firmas.Count > 0 ? 1 : 0;

        /// <summary>Fracción (0 a 1) del perímetro de la placa cubierto por suelo impreso.</summary>
        public float CoberturaSueloImpreso => maximoFirmas > 0 ? Mathf.Clamp01((float)firmas.Count / maximoFirmas) : 0f;

        public IReadOnlyList<FirmaImpresaSilueta> FirmasActivas => firmas;

        public event Action<FirmaImpresaSilueta> AlEstamparFirma;
        public event Action<float> AlCambiarCoberturaImpresa;

        public void ConfigurarPlaca(
            Vector3 nuevaPosicionPlaca,
            float nuevoRadioAnillo = RadioAnilloPorDefecto,
            float nuevoIntervaloFirma = IntervaloFirmaPorDefecto,
            int nuevoMaximoFirmas = MaximoFirmasPorDefecto,
            string nuevaRubrica = "PORT-SEMBLANT",
            float nuevaVelocidadRonda = VelocidadRondaPorDefecto)
        {
            posicionPlaca = nuevaPosicionPlaca;
            placaConfigurada = true;
            radioAnillo = Mathf.Max(0.9f, nuevoRadioAnillo);
            intervaloFirma = Mathf.Max(0.4f, nuevoIntervaloFirma);
            maximoFirmas = Mathf.Clamp(nuevoMaximoFirmas, 3, 24);
            rubricaImpresa = string.IsNullOrWhiteSpace(nuevaRubrica) ? "PORT-SEMBLANT" : nuevaRubrica;
            velocidadRonda = Mathf.Max(0.4f, nuevaVelocidadRonda);
        }

        /// <summary>Regla del barrio: no gana quien junta más firmas iguales, sino quien reúne voces distintas.</summary>
        public bool GanaElGrupoDeVoces(int vocesDistintasDelJugador) => vocesDistintasDelJugador > VocesDistintas;

        /// <summary>Cuando llegan voces distintas a la placa, el suelo impreso cede proporcionalmente.</summary>
        public int RetrocederPorVocesDistintas(int vocesDistintasDelJugador)
        {
            if (vocesDistintasDelJugador <= 1 || firmas.Count == 0) return 0;
            int aRetirar = Mathf.Min(firmas.Count, vocesDistintasDelJugador);
            firmas.RemoveRange(firmas.Count - aRetirar, aRetirar);
            AlCambiarCoberturaImpresa?.Invoke(CoberturaSueloImpreso);
            return aRetirar;
        }

        public void LimpiarFirmas()
        {
            bool tenia = firmas.Count > 0;
            firmas.Clear();
            relojFirma = 0f;
            if (tenia) AlCambiarCoberturaImpresa?.Invoke(0f);
        }

        public void Reiniciar(Vector3 posicionInicial, Vector3 direccionInicial)
        {
            Posicion = posicionInicial;
            Vector3 d = new Vector3(direccionInicial.x, 0f, direccionInicial.z);
            Direccion = d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.forward;

            if (!placaConfigurada && posicionInicial.sqrMagnitude > 0.0001f)
                posicionPlaca = posicionInicial + Direccion * radioAnillo;

            Vector3 desdePlaca = Posicion - posicionPlaca;
            desdePlaca.y = 0f;
            anguloActualRad = desdePlaca.sqrMagnitude > 0.001f
                ? Mathf.Atan2(desdePlaca.z, desdePlaca.x)
                : 0f;

            firmas.Clear();
            relojFirma = 0f;
            pulsoFirma = 0f;
            VelocidadActual = 0f;
            Estado = EstadoActividadSilueta.Caminando;
        }

        public void SolicitarRetirada()
        {
            Estado = EstadoActividadSilueta.Retirandose;
            VelocidadActual = 0f;
            pulsoFirma = 0f;
        }

        public void Avanzar(float dt, bool movimientoReducido, Action<EventoSonidoSilueta> emitirSonido)
        {
            dt = Mathf.Max(0f, dt);

            if (pulsoFirma > 0f)
                pulsoFirma = Mathf.Max(0f, pulsoFirma - dt * 2.4f);

            if (Estado == EstadoActividadSilueta.EnCartel || Estado == EstadoActividadSilueta.Distraida)
            {
                VelocidadActual = 0f;
                return;
            }

            if (Estado == EstadoActividadSilueta.Retirandose)
            {
                VelocidadActual = 0f;
                if (firmas.Count > 0)
                {
                    relojFirma += dt;
                    if (relojFirma >= 0.25f)
                    {
                        relojFirma = 0f;
                        firmas.RemoveAt(firmas.Count - 1);
                        AlCambiarCoberturaImpresa?.Invoke(CoberturaSueloImpreso);
                    }
                }
                else
                {
                    Estado = EstadoActividadSilueta.EnCartel;
                }
                return;
            }

            // Camina alrededor de la placa hasta llegar al punto de la siguiente firma en el anillo.
            float pasoAngular = (velocidadRonda / Mathf.Max(0.9f, radioAnillo)) * dt;
            if (pulsoFirma <= 0.15f)
                anguloActualRad += pasoAngular;

            Vector3 destinoAnillo = new(
                posicionPlaca.x + Mathf.Cos(anguloActualRad) * radioAnillo,
                posicionPlaca.y,
                posicionPlaca.z + Mathf.Sin(anguloActualRad) * radioAnillo);

            Vector3 delta = destinoAnillo - Posicion;
            delta.y = 0f;
            float dist = delta.magnitude;
            if (dist > 0.001f)
            {
                float avance = Mathf.Min(dist, velocidadRonda * 1.4f * dt);
                Vector3 dir = delta / dist;
                Posicion = new Vector3(Posicion.x + dir.x * avance, Posicion.y, Posicion.z + dir.z * avance);
                Direccion = dir;
                VelocidadActual = dt > 0.0001f ? avance / dt : 0f;
            }
            else
            {
                VelocidadActual = 0f;
            }

            if (firmas.Count < maximoFirmas)
            {
                relojFirma += dt;
                if (relojFirma >= intervaloFirma)
                {
                    relojFirma -= intervaloFirma;
                    EstamparSiguienteFirma(movimientoReducido, emitirSonido);
                }
            }

            Estado = pulsoFirma > 0.05f ? EstadoActividadSilueta.Actuando : EstadoActividadSilueta.Caminando;
        }

        void EstamparSiguienteFirma(bool movimientoReducido, Action<EventoSonidoSilueta> emitirSonido)
        {
            int idx = firmas.Count;
            float angDeg = (360f / maximoFirmas) * idx;
            float angRad = angDeg * Mathf.Deg2Rad;
            Vector3 posFirma = new(
                posicionPlaca.x + Mathf.Cos(angRad) * (radioAnillo * 0.78f),
                posicionPlaca.y,
                posicionPlaca.z + Mathf.Sin(angRad) * (radioAnillo * 0.78f));

            var firma = new FirmaImpresaSilueta(idx + 1, posFirma, angDeg, rubricaImpresa, radioImpreso: 0.42f);
            firmas.Add(firma);
            pulsoFirma = 1f;

            Vector3 haciaPlaca = posicionPlaca - Posicion;
            haciaPlaca.y = 0f;
            if (haciaPlaca.sqrMagnitude > 0.0001f)
                Direccion = haciaPlaca.normalized;

            AlEstamparFirma?.Invoke(firma);
            AlCambiarCoberturaImpresa?.Invoke(CoberturaSueloImpreso);

            emitirSonido?.Invoke(new EventoSonidoSilueta(
                ModoSilueta.FirmasCiudadAlta,
                TipoEventoSonidoSilueta.FirmaImpresa,
                posFirma,
                intensidad: CoberturaSueloImpreso,
                etiqueta: rubricaImpresa,
                movimientoReducido: movimientoReducido));
        }
    }
}
