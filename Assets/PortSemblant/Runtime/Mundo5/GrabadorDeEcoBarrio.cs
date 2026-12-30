using System;
using UnityEngine;

namespace PortSemblant.Mundos
{
    /// <summary>
    /// Acciones de la figura que quedan grabadas en el eco del Barrio Viejo y que la Silueta
    /// reproduce unos segundos después.
    /// </summary>
    public enum TipoGestoEco
    {
        Ninguno = 0,
        MarcarPlaca = 1,
        CorregirCartel = 2,
        SoltarLinea = 3,
        GolpeRitmo = 4,
        OcuparPose = 5,
    }

    /// <summary>
    /// Muestra puntual del rastro de la figura para el eco con retraso de la Silueta.
    /// Estructura por valor para evitar asignaciones en caliente.
    /// </summary>
    public readonly struct MuestraDeEco
    {
        public readonly float Tiempo;
        public readonly Vector3 Posicion;
        public readonly float GiroY;
        public readonly TipoGestoEco Gesto;
        public readonly int CodigoLugar;

        public MuestraDeEco(float tiempo, Vector3 posicion, float giroY, TipoGestoEco gesto, int codigoLugar)
        {
            Tiempo = tiempo;
            Posicion = posicion;
            GiroY = giroY;
            Gesto = gesto;
            CodigoLugar = codigoLugar;
        }
    }

    /// <summary>
    /// Búfer circular sin asignaciones que graba los pasos y gestos de la figura y entrega el eco
    /// con un retraso configurable para la Silueta del Barrio Viejo («La que me copia»).
    /// También gestiona la pausa breve cuando la Silueta choca con su propia copia impresa.
    /// </summary>
    public sealed class GrabadorDeEcoBarrio
    {
        public const float RetrasoMinimo = 1.2f;
        public const float RetrasoMaximo = 4.0f;
        public const float BonusRetrasoMovimientoReducido = 0.45f;
        public const float DuracionAturdimientoChoque = 3.2f;

        readonly MuestraDeEco[] muestras;
        readonly MuestraDeEco[] gestosPendientes;

        int cabezaMuestras;
        int cantidadMuestras;
        int inicioGestos;
        int cantidadGestos;

        float retrasoBase;
        float tiempoUltimoRegistro = float.NegativeInfinity;
        float intervaloMuestreo;

        float relojChoqueRestante;
        Vector3 posicionCongeladaChoque;
        float giroCongeladoChoque;
        int vecesChocadaConCopia;

        public float RetrasoBase => retrasoBase;
        public bool EstaChocadaConCopia => relojChoqueRestante > 0f;
        public float TiempoChoqueRestante => Mathf.Max(0f, relojChoqueRestante);
        public int VecesChocadaConCopia => vecesChocadaConCopia;
        public int CantidadMuestras => cantidadMuestras;
        public int GestosEnCola => cantidadGestos;

        public GrabadorDeEcoBarrio(float retrasoSegundos = 2.2f, int capacidadMuestras = 320, int capacidadGestos = 64, float hz = 30f)
        {
            retrasoBase = Mathf.Clamp(retrasoSegundos, RetrasoMinimo, RetrasoMaximo);
            muestras = new MuestraDeEco[Mathf.Max(32, capacidadMuestras)];
            gestosPendientes = new MuestraDeEco[Mathf.Max(8, capacidadGestos)];
            intervaloMuestreo = 1f / Mathf.Clamp(hz, 10f, 60f);
        }

        public float RetrasoEfectivo(bool reducirMovimiento) =>
            Mathf.Clamp(retrasoBase + (reducirMovimiento ? BonusRetrasoMovimientoReducido : 0f), RetrasoMinimo, RetrasoMaximo + 1f);

        public void ConfigurarRetraso(float retrasoSegundos) =>
            retrasoBase = Mathf.Clamp(retrasoSegundos, RetrasoMinimo, RetrasoMaximo);

        /// <summary>Limpia por completo el eco y ancla el historial inicial en una postura segura.</summary>
        public void Reiniciar(Vector3 posicionInicial, float giroInicial, float tiempoInicial)
        {
            cabezaMuestras = 0;
            cantidadMuestras = 0;
            inicioGestos = 0;
            cantidadGestos = 0;
            relojChoqueRestante = 0f;
            posicionCongeladaChoque = posicionInicial;
            giroCongeladoChoque = giroInicial;
            tiempoUltimoRegistro = float.NegativeInfinity;

            AnadirMuestra(new MuestraDeEco(tiempoInicial, posicionInicial, giroInicial, TipoGestoEco.Ninguno, 0));
            tiempoUltimoRegistro = tiempoInicial;
        }

        /// <summary>Avanza el temporizador de choque con copia si la Silueta quedó frenada.</summary>
        public void AvanzarReloj(float dt)
        {
            if (dt <= 0f) return;
            if (relojChoqueRestante > 0f)
                relojChoqueRestante = Mathf.Max(0f, relojChoqueRestante - dt);
        }

        /// <summary>Graba la posición actual de la figura si tocó intervalo o si trae un gesto explícito.</summary>
        public void Registrar(
            float tiempoActual,
            Vector3 posicion,
            float giroY,
            TipoGestoEco gesto = TipoGestoEco.Ninguno,
            int codigoLugar = 0)
        {
            bool esGesto = gesto != TipoGestoEco.Ninguno;
            if (esGesto)
                EncolarGesto(new MuestraDeEco(tiempoActual, posicion, giroY, gesto, codigoLugar));

            if (!esGesto && cantidadMuestras > 0 && (tiempoActual - tiempoUltimoRegistro) < intervaloMuestreo)
                return;

            AnadirMuestra(new MuestraDeEco(tiempoActual, posicion, giroY, gesto, codigoLugar));
            tiempoUltimoRegistro = tiempoActual;
        }

        /// <summary>
        /// Evalúa dónde debe estar la Silueta en este instante repitiendo el rastro con retraso.
        /// Cuando está chocada contra su propia copia, permanece detenida en el punto de choque.
        /// </summary>
        public bool EvaluarPosicionEnRetraso(float tiempoActual, bool reducirMovimiento, out MuestraDeEco eco)
        {
            if (cantidadMuestras == 0)
            {
                eco = default;
                return false;
            }

            if (relojChoqueRestante > 0f)
            {
                eco = new MuestraDeEco(tiempoActual, posicionCongeladaChoque, giroCongeladoChoque, TipoGestoEco.Ninguno, 0);
                return true;
            }

            float objetivo = tiempoActual - RetrasoEfectivo(reducirMovimiento);
            MuestraDeEco masAntigua = ObtenerMuestraOrdenada(0);
            if (objetivo <= masAntigua.Tiempo || cantidadMuestras == 1)
            {
                eco = masAntigua;
                return true;
            }

            MuestraDeEco masReciente = ObtenerMuestraOrdenada(cantidadMuestras - 1);
            if (objetivo >= masReciente.Tiempo)
            {
                eco = masReciente;
                return true;
            }

            // Búsqueda binaria sobre el búfer circular ordenado por tiempo creciente.
            int izq = 0;
            int der = cantidadMuestras - 1;
            while (der - izq > 1)
            {
                int mid = (izq + der) >> 1;
                if (ObtenerMuestraOrdenada(mid).Tiempo <= objetivo) izq = mid;
                else der = mid;
            }

            MuestraDeEco a = ObtenerMuestraOrdenada(izq);
            MuestraDeEco b = ObtenerMuestraOrdenada(der);
            float span = Mathf.Max(0.0001f, b.Tiempo - a.Tiempo);
            float u = Mathf.Clamp01((objetivo - a.Tiempo) / span);

            // En movimiento reducido evita vibraciones entre muestras muy próximas.
            Vector3 pos = reducirMovimiento && u < 0.5f ? a.Posicion : Vector3.Lerp(a.Posicion, b.Posicion, u);
            float giro = Mathf.LerpAngle(a.GiroY, b.GiroY, u);
            eco = new MuestraDeEco(objetivo, pos, giro, a.Gesto, a.CodigoLugar);
            return true;
        }

        /// <summary>
        /// Entrega el siguiente gesto que ya alcanzó su instante de eco, garantizando un único disparo por gesto.
        /// Los gestos de soltar la línea nunca son imitados (no hay nada que copiar).
        /// </summary>
        public bool ConsumirGestoListo(float tiempoActual, bool reducirMovimiento, out MuestraDeEco gesto)
        {
            float corte = tiempoActual - RetrasoEfectivo(reducirMovimiento);
            while (cantidadGestos > 0)
            {
                MuestraDeEco primero = gestosPendientes[inicioGestos];
                if (primero.Tiempo > corte)
                {
                    gesto = default;
                    return false;
                }

                inicioGestos = (inicioGestos + 1) % gestosPendientes.Length;
                cantidadGestos--;

                // Soltar la línea no produce copia; mientras está chocada tampoco ejecuta gestos nuevos.
                if (primero.Gesto == TipoGestoEco.SoltarLinea || relojChoqueRestante > 0f)
                    continue;

                gesto = primero;
                return true;
            }

            gesto = default;
            return false;
        }

        /// <summary>
        /// Comprueba si el eco entra en colisión con una copia o pose impresa situada en <paramref name="posicionCopia"/>.
        /// Si choca, la Silueta queda frenada unos segundos y descarta gestos pendientes de copia.
        /// </summary>
        public bool ComprobarYRegistrarChoqueConCopia(
            Vector3 posicionEco,
            float giroEco,
            Vector3 posicionCopia,
            float radioChoque = 1.05f,
            float duracionPausa = DuracionAturdimientoChoque)
        {
            if (relojChoqueRestante > 0f) return false;
            Vector2 d = new(posicionEco.x - posicionCopia.x, posicionEco.z - posicionCopia.z);
            if (d.sqrMagnitude > radioChoque * radioChoque) return false;

            relojChoqueRestante = Mathf.Max(0.5f, duracionPausa);
            posicionCongeladaChoque = posicionCopia;
            giroCongeladoChoque = giroEco;
            vecesChocadaConCopia++;
            DescartarGestosDeCopia();
            return true;
        }

        /// <summary>Limpia gestos pendientes de sobrecorrección cuando la figura suelta la línea.</summary>
        public void DescartarGestosDeCopia()
        {
            inicioGestos = 0;
            cantidadGestos = 0;
        }

        void AnadirMuestra(MuestraDeEco m)
        {
            muestras[cabezaMuestras] = m;
            cabezaMuestras = (cabezaMuestras + 1) % muestras.Length;
            if (cantidadMuestras < muestras.Length)
                cantidadMuestras++;
        }

        void EncolarGesto(MuestraDeEco m)
        {
            if (cantidadGestos == gestosPendientes.Length)
            {
                inicioGestos = (inicioGestos + 1) % gestosPendientes.Length;
                cantidadGestos--;
            }
            int idx = (inicioGestos + cantidadGestos) % gestosPendientes.Length;
            gestosPendientes[idx] = m;
            cantidadGestos++;
        }

        MuestraDeEco ObtenerMuestraOrdenada(int indiceDesdeAntigua)
        {
            int inicio = (cabezaMuestras - cantidadMuestras + muestras.Length) % muestras.Length;
            int idx = (inicio + indiceDesdeAntigua) % muestras.Length;
            return muestras[idx];
        }
    }
}
