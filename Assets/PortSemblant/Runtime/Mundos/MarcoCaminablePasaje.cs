using System;
using UnityEngine;

namespace PortSemblant.Mundos
{
    public enum LadoRecorteSilueta
    {
        Ninguno = 0,
        Izquierda = 1,
        Derecha = 2,
    }

    public enum EstadoEnMarcoPasaje
    {
        Fuera = 0,
        DentroPostal = 1,
        RecortadoPorSilueta = 2,
    }

    /// <summary>
    /// Modelo puro del marco caminable de tinta en El Pasaje (Mundo 3: Desmontar).
    /// Lo que queda dentro del área efectiva se detiene y se vuelve postal; lo de fuera se mueve.
    /// Mover la figura desplaza el marco; mantener o alternar el botón ensancha el marco para meter
    /// lo que había quedado fuera o recolocar qué cae bajo el recorte lateral de la Silueta.
    /// </summary>
    public sealed class MarcoCaminablePasaje
    {
        public const float AnchoMinimo = 2.6f;
        public const float AnchoMaximo = 10.8f;
        public const float FondoMinimo = 2.5f;
        public const float FondoMaximo = 6.4f;
        public const float DistanciaFrentePorDefecto = 2.9f;
        public const float VelocidadEnsanchar = 5.4f;
        public const float VelocidadContraer = 6.2f;
        public const float FraccionRecorteMaxima = 0.46f;

        Vector2 centroXZ;
        Vector2 adelanteXZ = Vector2.up;
        float ancho = AnchoMinimo;
        float fondo = FondoMinimo;
        bool activo;
        bool ensanchando;
        bool botonPrevio;
        LadoRecorteSilueta ladoRecorte = LadoRecorteSilueta.Ninguno;
        float fraccionRecorte;
        float tiempoRecorteDespejado;
        bool listoParaEmitirToma;

        public Vector2 CentroXZ => centroXZ;
        public Vector2 AdelanteXZ => adelanteXZ;
        public Vector2 DerechaXZ => new(adelanteXZ.y, -adelanteXZ.x);
        public float Ancho => ancho;
        public float Fondo => fondo;
        public bool Activo => activo;
        public bool Ensanchando => ensanchando;
        public LadoRecorteSilueta LadoRecorte => ladoRecorte;
        public float FraccionRecorte => fraccionRecorte;
        public bool RecorteDespejado => tiempoRecorteDespejado > 0f;
        public float FactorApertura => Mathf.InverseLerp(AnchoMinimo, AnchoMaximo, ancho);

        public float BordeIzquierdoOriginal => -ancho * 0.5f;
        public float BordeDerechoOriginal => ancho * 0.5f;

        public float BordeIzquierdoEfectivo
        {
            get
            {
                if (ladoRecorte == LadoRecorteSilueta.Izquierda && fraccionRecorte > 0.001f)
                    return -ancho * 0.5f + ancho * fraccionRecorte;
                return -ancho * 0.5f;
            }
        }

        public float BordeDerechoEfectivo
        {
            get
            {
                if (ladoRecorte == LadoRecorteSilueta.Derecha && fraccionRecorte > 0.001f)
                    return ancho * 0.5f - ancho * fraccionRecorte;
                return ancho * 0.5f;
            }
        }

        public float AnchoEfectivo => Mathf.Max(0.4f, BordeDerechoEfectivo - BordeIzquierdoEfectivo);

        public void Reiniciar(Vector2 posFiguraXZ, Vector2 frenteXZ, bool iniciarActivo = true)
        {
            adelanteXZ = NormalizarDireccion(frenteXZ, Vector2.up);
            centroXZ = posFiguraXZ + adelanteXZ * DistanciaFrentePorDefecto;
            ancho = AnchoMinimo;
            fondo = FondoMinimo;
            activo = iniciarActivo;
            ensanchando = false;
            botonPrevio = false;
            ladoRecorte = LadoRecorteSilueta.Ninguno;
            fraccionRecorte = 0f;
            tiempoRecorteDespejado = 0f;
            listoParaEmitirToma = false;
        }

        public void FijarActivo(bool estaActivo)
        {
            activo = estaActivo;
            if (!activo)
            {
                ensanchando = false;
                ancho = AnchoMinimo;
                fondo = FondoMinimo;
                listoParaEmitirToma = false;
            }
        }

        /// <summary>
        /// Coloca el marco directamente para simulaciones, pruebas o reconstrucción determinista.
        /// </summary>
        public void ColocarDirecto(Vector2 nuevoCentroXZ, Vector2 nuevoFrenteXZ, float nuevoAncho, float nuevoFondo)
        {
            activo = true;
            centroXZ = nuevoCentroXZ;
            adelanteXZ = NormalizarDireccion(nuevoFrenteXZ, adelanteXZ);
            ancho = Mathf.Clamp(nuevoAncho, AnchoMinimo, AnchoMaximo);
            fondo = Mathf.Clamp(nuevoFondo, FondoMinimo, FondoMaximo);
        }

        /// <summary>
        /// Aplica o actualiza el recorte lateral ejercido por la Silueta.
        /// Si el recorte fue despejado temporalmente por el jugador, se ignora hasta que pase la tregua.
        /// </summary>
        public void AplicarRecorteSilueta(LadoRecorteSilueta lado, float fraccion)
        {
            if (tiempoRecorteDespejado > 0f || lado == LadoRecorteSilueta.Ninguno)
            {
                ladoRecorte = LadoRecorteSilueta.Ninguno;
                fraccionRecorte = 0f;
                return;
            }

            ladoRecorte = lado;
            fraccionRecorte = Mathf.Clamp(fraccion, 0f, FraccionRecorteMaxima);
        }

        /// <summary>
        /// Aparta el recorte de la Silueta durante unos segundos tras tirar de sus bordes impresos.
        /// </summary>
        public void DespejarRecorteTemporal(float duracionSegundos = 5.0f)
        {
            tiempoRecorteDespejado = Mathf.Max(tiempoRecorteDespejado, Mathf.Max(0.5f, duracionSegundos));
            ladoRecorte = LadoRecorteSilueta.Ninguno;
            fraccionRecorte = 0f;
        }

        /// <summary>
        /// Avanza un paso del marco con la figura caminando y el botón de la línea.
        /// Devuelve true exactamente en el fotograma en que el jugador suelta el marco ensanchado
        /// (o da el segundo toque en modo alternar) para comprobar el cuadro.
        /// </summary>
        public bool Actualizar(
            Vector2 posFiguraXZ,
            Vector2 frenteFiguraXZ,
            float dt,
            bool botonMantenido,
            bool modoAlternar,
            bool botonPulsadoEsteFotograma,
            bool reducirMovimiento)
        {
            dt = Mathf.Clamp(dt, 0f, 0.25f);
            if (tiempoRecorteDespejado > 0f)
            {
                tiempoRecorteDespejado = Mathf.Max(0f, tiempoRecorteDespejado - dt);
            }

            if (!activo)
            {
                botonPrevio = botonMantenido;
                return false;
            }

            bool dispararToma = false;
            if (modoAlternar)
            {
                if (botonPulsadoEsteFotograma)
                {
                    if (!ensanchando)
                    {
                        ensanchando = true;
                        listoParaEmitirToma = true;
                    }
                    else
                    {
                        ensanchando = false;
                        dispararToma = listoParaEmitirToma;
                        listoParaEmitirToma = false;
                    }
                }
            }
            else
            {
                if (botonMantenido)
                {
                    ensanchando = true;
                    listoParaEmitirToma = true;
                }
                else
                {
                    if (botonPrevio && listoParaEmitirToma)
                        dispararToma = true;
                    ensanchando = false;
                    listoParaEmitirToma = false;
                }
            }
            botonPrevio = botonMantenido;

            // Orientación y posición del marco acompañan siempre el paseo sin congelar la cámara ni la figura.
            Vector2 frenteObj = NormalizarDireccion(frenteFiguraXZ, adelanteXZ);
            float tGiro = reducirMovimiento ? 1f : Mathf.Clamp01(dt * (ensanchando ? 5.5f : 9.0f));
            adelanteXZ = NormalizarDireccion(Vector2.Lerp(adelanteXZ, frenteObj, tGiro), frenteObj);

            float distFrente = Mathf.Lerp(DistanciaFrentePorDefecto, DistanciaFrentePorDefecto + 1.05f, FactorApertura);
            Vector2 centroObj = posFiguraXZ + adelanteXZ * distFrente;
            bool saltoGrande = (centroObj - centroXZ).sqrMagnitude > 20.25f; // > 4.5 m: sigue al instante sin arrastrar.
            float tPos = (reducirMovimiento || saltoGrande) ? 1f : Mathf.Clamp01(dt * (ensanchando ? 6.5f : 11.0f));
            centroXZ = Vector2.Lerp(centroXZ, centroObj, tPos);

            if (ensanchando)
            {
                if (reducirMovimiento)
                {
                    ancho = AnchoMaximo;
                    fondo = FondoMaximo;
                }
                else
                {
                    ancho = Mathf.MoveTowards(ancho, AnchoMaximo, VelocidadEnsanchar * dt);
                    fondo = Mathf.MoveTowards(fondo, FondoMaximo, (VelocidadEnsanchar * 0.45f) * dt);
                }
            }
            else if (!dispararToma)
            {
                if (reducirMovimiento)
                {
                    ancho = AnchoMinimo;
                    fondo = FondoMinimo;
                }
                else
                {
                    ancho = Mathf.MoveTowards(ancho, AnchoMinimo, VelocidadContraer * dt);
                    fondo = Mathf.MoveTowards(fondo, FondoMinimo, (VelocidadContraer * 0.5f) * dt);
                }
            }

            return dispararToma;
        }

        /// <summary>
        /// Evalúa si un punto del mundo queda fuera (se mueve), dentro del marco efectivo (se detiene
        /// y se vuelve postal) o en la franja recortada por la Silueta.
        /// </summary>
        public EstadoEnMarcoPasaje EvaluarPunto(Vector2 puntoXZ, float radio = 0f)
        {
            if (!activo) return EstadoEnMarcoPasaje.Fuera;

            Vector2 rel = puntoXZ - centroXZ;
            float xLocal = Vector2.Dot(rel, DerechaXZ);
            float zLocal = Vector2.Dot(rel, adelanteXZ);

            float medioFondo = fondo * 0.5f + radio;
            if (Mathf.Abs(zLocal) > medioFondo)
                return EstadoEnMarcoPasaje.Fuera;

            float izqOrig = BordeIzquierdoOriginal - radio;
            float derOrig = BordeDerechoOriginal + radio;
            if (xLocal < izqOrig || xLocal > derOrig)
                return EstadoEnMarcoPasaje.Fuera;

            float izqEf = BordeIzquierdoEfectivo - radio;
            float derEf = BordeDerechoEfectivo + radio;
            if (xLocal >= izqEf && xLocal <= derEf)
                return EstadoEnMarcoPasaje.DentroPostal;

            return EstadoEnMarcoPasaje.RecortadoPorSilueta;
        }

        /// <summary>
        /// Proyecta un punto a las coordenadas locales del marco: x (derecha), z (adelante).
        /// </summary>
        public Vector2 CoordenadaLocal(Vector2 puntoXZ)
        {
            Vector2 rel = puntoXZ - centroXZ;
            return new Vector2(Vector2.Dot(rel, DerechaXZ), Vector2.Dot(rel, adelanteXZ));
        }

        /// <summary>
        /// Calcula las cuatro esquinas en mundo del marco efectivo (orden horario mirando desde arriba:
        /// inferior-izq, superior-izq, superior-der, inferior-der) para trazar el marco de tinta.
        /// </summary>
        public void ObtenerEsquinasEfectivasMundo(float alturaY, Vector3[] destino4)
        {
            if (destino4 == null || destino4.Length < 4) return;
            float x0 = BordeIzquierdoEfectivo;
            float x1 = BordeDerechoEfectivo;
            float z0 = -fondo * 0.5f;
            float z1 = fondo * 0.5f;

            destino4[0] = LocalAMundo(x0, z0, alturaY);
            destino4[1] = LocalAMundo(x0, z1, alturaY);
            destino4[2] = LocalAMundo(x1, z1, alturaY);
            destino4[3] = LocalAMundo(x1, z0, alturaY);
        }

        /// <summary>
        /// Calcula las cuatro esquinas en mundo de la franja recortada por la Silueta.
        /// Devuelve false si no hay recorte activo.
        /// </summary>
        public bool ObtenerEsquinasRecorteMundo(float alturaY, Vector3[] destino4)
        {
            if (destino4 == null || destino4.Length < 4) return false;
            if (ladoRecorte == LadoRecorteSilueta.Ninguno || fraccionRecorte <= 0.001f) return false;

            float x0, x1;
            if (ladoRecorte == LadoRecorteSilueta.Izquierda)
            {
                x0 = BordeIzquierdoOriginal;
                x1 = BordeIzquierdoEfectivo;
            }
            else
            {
                x0 = BordeDerechoEfectivo;
                x1 = BordeDerechoOriginal;
            }

            float z0 = -fondo * 0.5f;
            float z1 = fondo * 0.5f;
            destino4[0] = LocalAMundo(x0, z0, alturaY);
            destino4[1] = LocalAMundo(x0, z1, alturaY);
            destino4[2] = LocalAMundo(x1, z1, alturaY);
            destino4[3] = LocalAMundo(x1, z0, alturaY);
            return true;
        }

        Vector3 LocalAMundo(float xLocal, float zLocal, float alturaY)
        {
            Vector2 p = centroXZ + DerechaXZ * xLocal + adelanteXZ * zLocal;
            return new Vector3(p.x, alturaY, p.y);
        }

        static Vector2 NormalizarDireccion(Vector2 dir, Vector2 respaldo)
        {
            float m = dir.sqrMagnitude;
            if (m < 1e-6f) return respaldo.sqrMagnitude > 1e-6f ? respaldo.normalized : Vector2.up;
            return dir / Mathf.Sqrt(m);
        }
    }
}
