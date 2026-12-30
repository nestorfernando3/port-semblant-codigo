using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Mundo2
{
    /// <summary>Estados de la Silueta en los Almacenes: sale en Acto 2 y 3 para estampar huellas idénticas.</summary>
    public enum EstadoSiluetaAlmacenes
    {
        EnCartel = 0,
        Despegando = 1,
        EstampandoHuellas = 2,
        DistraidaRecogiendoSellos = 3,
        VolviendoAlCartel = 4,
    }

    /// <summary>
    /// Controla el tinte bebido por la línea, el secado progresivo de las huellas y la regla
    /// estricta de visibilidad simétrica: tanto las huellas humanas como las impresas de la Silueta
    /// brillan con idéntica intensidad para que quien juega distinga la variación del paso y nunca
    /// obedezca un indicador luminoso único.
    /// </summary>
    public sealed class LogicaSecadoYSeguimiento
    {
        public const float BonusReducirMovimientoSegundos = 4.0f;
        public const float BonusRefrescoGotaSegundos = 6.5f;
        public const float RadioPasoHuella = 2.0f;

        readonly Dictionary<string, int> progresoPorRama = new(StringComparer.Ordinal);
        readonly Dictionary<TipoRastroAlmacenes, int> secadosPorRastro = new();

        TipoRastroAlmacenes rastroActivo = TipoRastroAlmacenes.Ninguno;
        TipoTintaAlmacenes tintaActiva = TipoTintaAlmacenes.Ninguna;
        float tiempoRestante;
        float duracionTotal;
        int pasoMaximoEnRastroActual;

        public TipoRastroAlmacenes RastroActivo => rastroActivo;
        public TipoTintaAlmacenes TintaActiva => tintaActiva;
        public float TiempoRestante => tiempoRestante;
        public float DuracionTotal => duracionTotal;
        public float HumedadNormalizada => duracionTotal > 0.01f ? Mathf.Clamp01(tiempoRestante / duracionTotal) : 0f;
        public bool EstaMojada => rastroActivo != TipoRastroAlmacenes.Ninguno && tiempoRestante > 0.01f;
        public int VecesBebido { get; private set; }
        public int VecesSecadoEnMarcha { get; private set; }

        public void ReiniciarTodo()
        {
            LimpiarTinte();
            secadosPorRastro.Clear();
            VecesBebido = 0;
            VecesSecadoEnMarcha = 0;
        }

        public bool BeberMancha(TipoRastroAlmacenes rastro, bool reducirMovimiento = false)
        {
            if (rastro == TipoRastroAlmacenes.Ninguno) return false;
            float baseSeg = DatosRastroAlmacenes.DuracionSecadoBase(rastro);
            if (baseSeg <= 0.1f) return false;

            secadosPorRastro.TryGetValue(rastro, out int secadosPrevios);
            float margenExtra = (reducirMovimiento ? BonusReducirMovimientoSegundos : 0f)
                                + (secadosPrevios >= 2 ? 3.5f : 0f);

            rastroActivo = rastro;
            tintaActiva = DatosRastroAlmacenes.TintaDeRastro(rastro);
            duracionTotal = baseSeg + margenExtra;
            tiempoRestante = duracionTotal;
            pasoMaximoEnRastroActual = 0;
            progresoPorRama.Clear();
            VecesBebido++;
            return true;
        }

        public bool RefrescarConGota()
        {
            if (!EstaMojada) return false;
            tiempoRestante = Mathf.Min(duracionTotal, tiempoRestante + BonusRefrescoGotaSegundos);
            return true;
        }

        public void LimpiarTinte()
        {
            rastroActivo = TipoRastroAlmacenes.Ninguno;
            tintaActiva = TipoTintaAlmacenes.Ninguna;
            tiempoRestante = 0f;
            duracionTotal = 0f;
            pasoMaximoEnRastroActual = 0;
            progresoPorRama.Clear();
        }

        public int ObtenerProgresoEnRama(string idRama) =>
            !string.IsNullOrEmpty(idRama) && progresoPorRama.TryGetValue(idRama, out int p) ? p : 0;

        /// <summary>
        /// Avanza el reloj de secado y mide sobre qué ramas camina la figura.
        /// </summary>
        public void Avanzar(
            float dt,
            Vector3 posFigura,
            IReadOnlyList<RamaDeRastro> ramasActivas,
            out bool acabaDeSecarseEnMarcha,
            out RamaDeRastro ramaConPasoNuevo)
        {
            acabaDeSecarseEnMarcha = false;
            ramaConPasoNuevo = null;
            if (!EstaMojada) return;

            dt = Mathf.Max(0f, dt);
            tiempoRestante = Mathf.Max(0f, tiempoRestante - dt);

            if (ramasActivas != null)
            {
                float r2 = RadioPasoHuella * RadioPasoHuella;
                for (int r = 0; r < ramasActivas.Count; r++)
                {
                    RamaDeRastro rama = ramasActivas[r];
                    if (rama == null || rama.TipoRastro != rastroActivo) continue;
                    int prev = ObtenerProgresoEnRama(rama.IdRama);
                    int mejor = prev;

                    for (int i = 0; i < rama.Huellas.Length; i++)
                    {
                        Vector3 hp = rama.Huellas[i].Posicion;
                        float dx = posFigura.x - hp.x;
                        float dz = posFigura.z - hp.z;
                        if (dx * dx + dz * dz <= r2 && i + 1 > mejor)
                            mejor = i + 1;
                    }

                    if (mejor > prev)
                    {
                        progresoPorRama[rama.IdRama] = mejor;
                        if (mejor > pasoMaximoEnRastroActual) pasoMaximoEnRastroActual = mejor;
                        ramaConPasoNuevo = rama;
                    }
                }
            }

            if (tiempoRestante <= 0.001f)
            {
                TipoRastroAlmacenes rastroSecado = rastroActivo;
                bool ibaSiguiendo = pasoMaximoEnRastroActual >= 2;
                if (ibaSiguiendo)
                {
                    secadosPorRastro.TryGetValue(rastroSecado, out int n);
                    secadosPorRastro[rastroSecado] = n + 1;
                    VecesSecadoEnMarcha++;
                    acabaDeSecarseEnMarcha = true;
                }
                LimpiarTinte();
            }
        }

        /// <summary>
        /// Visibilidad de una huella (0 seca a 1 fresca).
        /// Regla estricta: NO consulta <c>rama.Origen</c>. Humanas e impresas se ven exactamente igual de vivas
        /// y se secan al mismo ritmo desde el inicio hacia delante.
        /// </summary>
        public float CalcularVisibilidadHuella(RamaDeRastro rama, int indiceHuella)
        {
            if (!EstaMojada || rama == null || rama.TipoRastro != rastroActivo) return 0f;
            if (rama.Huellas == null || rama.Huellas.Length == 0) return 0f;
            if (indiceHuella < 0 || indiceHuella >= rama.Huellas.Length) return 0f;

            float humedad = HumedadNormalizada;
            float u = rama.Huellas.Length > 1 ? (float)indiceHuella / (rama.Huellas.Length - 1) : 0f;
            // La ola de secado avanza desde la salida de la caja (u = 0) hacia el destino (u = 1),
            // manteniendo la misma curva exacta para cualquier rama de la misma mancha.
            float secoEnEstePunto = (1f - humedad) * 1.25f - u * 0.35f;
            float visibilidad = 1f - Mathf.Clamp01((secoEnEstePunto - 0.15f) / 0.75f);
            return Mathf.SmoothStep(0f, 1f, visibilidad);
        }
    }

    /// <summary>
    /// Máquina de estados pura de la Silueta en los Almacenes:
    /// duerme en el cartel en Acto 1 (caso seguro), sale en Acto 2 y Acto 3 para estampar huellas
    /// idénticas sobre las rutas falsas, se distrae 6,5 s al tirar de sus sellos con la línea y
    /// regresa al cartel al completarse el barrio.
    /// </summary>
    public sealed class LogicaSiluetaAlmacenes
    {
        public const float VelocidadMetrosPorSegundo = 1.85f;
        public const float DuracionDespegar = 0.65f;
        public const float DuracionDistraida = 6.5f;
        public const float IntervaloEstampadoSegundos = 2.4f;
        public const float AlcanceDistraer = 3.2f;

        Vector3 posCartel;
        int indiceRamaActual;
        int indiceHuellaActual;
        float relojEstampado;

        public EstadoSiluetaAlmacenes Estado { get; private set; } = EstadoSiluetaAlmacenes.EnCartel;
        public Vector3 Posicion { get; private set; }
        public Vector3 DireccionMirada { get; private set; } = Vector3.forward;
        public float TiempoEnEstado { get; private set; }
        public int SellosEstampados { get; private set; }

        public bool Activa => Estado != EstadoSiluetaAlmacenes.EnCartel;
        public bool PuedeSerDistraida =>
            Estado == EstadoSiluetaAlmacenes.Despegando || Estado == EstadoSiluetaAlmacenes.EstampandoHuellas;
        public float TiempoRestanteDistraida =>
            Estado == EstadoSiluetaAlmacenes.DistraidaRecogiendoSellos
                ? Mathf.Max(0f, DuracionDistraida - TiempoEnEstado)
                : 0f;

        public void ReiniciarEnCartel(Vector3 posicionCartel)
        {
            posCartel = posicionCartel;
            Posicion = posicionCartel;
            DireccionMirada = Vector3.forward;
            Estado = EstadoSiluetaAlmacenes.EnCartel;
            TiempoEnEstado = 0f;
            indiceRamaActual = 0;
            indiceHuellaActual = 0;
            relojEstampado = 0f;
            SellosEstampados = 0;
        }

        public bool Despertar(Vector3 posicionCartel, bool inmediato = false)
        {
            posCartel = posicionCartel;
            if (Estado != EstadoSiluetaAlmacenes.EnCartel) return false;
            Posicion = posicionCartel;
            Estado = inmediato ? EstadoSiluetaAlmacenes.EstampandoHuellas : EstadoSiluetaAlmacenes.Despegando;
            TiempoEnEstado = 0f;
            relojEstampado = 0f;
            return true;
        }

        public bool Distraer()
        {
            if (!PuedeSerDistraida) return false;
            Estado = EstadoSiluetaAlmacenes.DistraidaRecogiendoSellos;
            TiempoEnEstado = 0f;
            return true;
        }

        /// <summary>Alinea la posición lógica con el cuerpo real de ControladorSilueta en escena.</summary>
        public void SincronizarPosicionExterna(Vector3 nuevaPosicion, Vector3 nuevaDireccion)
        {
            if (Estado == EstadoSiluetaAlmacenes.EnCartel) return;
            Posicion = new Vector3(nuevaPosicion.x, 0f, nuevaPosicion.z);
            Vector3 d = new(nuevaDireccion.x, 0f, nuevaDireccion.z);
            if (d.sqrMagnitude > 0.0001f) DireccionMirada = d.normalized;
        }

        public void Avanzar(
            float dt,
            IReadOnlyList<RamaDeRastro> ramasImpresasActivas,
            bool barrioTerminado,
            bool reducirMovimiento,
            out bool acabaDeEstampar,
            out Vector3 puntoEstampado)
        {
            acabaDeEstampar = false;
            puntoEstampado = Posicion;
            dt = Mathf.Max(0f, dt);

            if (Estado == EstadoSiluetaAlmacenes.EnCartel) return;

            if (barrioTerminado && Estado != EstadoSiluetaAlmacenes.VolviendoAlCartel)
            {
                Estado = EstadoSiluetaAlmacenes.VolviendoAlCartel;
                TiempoEnEstado = 0f;
            }

            TiempoEnEstado += dt;

            switch (Estado)
            {
                case EstadoSiluetaAlmacenes.Despegando:
                    if (TiempoEnEstado >= DuracionDespegar)
                    {
                        Estado = EstadoSiluetaAlmacenes.EstampandoHuellas;
                        TiempoEnEstado = 0f;
                    }
                    return;

                case EstadoSiluetaAlmacenes.DistraidaRecogiendoSellos:
                    if (TiempoEnEstado >= DuracionDistraida)
                    {
                        Estado = EstadoSiluetaAlmacenes.EstampandoHuellas;
                        TiempoEnEstado = 0f;
                    }
                    return;

                case EstadoSiluetaAlmacenes.VolviendoAlCartel:
                    if (MoverHacia(posCartel, VelocidadMetrosPorSegundo * dt) <= 0.55f)
                    {
                        Estado = EstadoSiluetaAlmacenes.EnCartel;
                        TiempoEnEstado = 0f;
                    }
                    return;

                case EstadoSiluetaAlmacenes.EstampandoHuellas:
                    if (ramasImpresasActivas == null || ramasImpresasActivas.Count == 0)
                        return;

                    RamaDeRastro rama = ramasImpresasActivas[indiceRamaActual % ramasImpresasActivas.Count];
                    if (rama == null || rama.Huellas == null || rama.Huellas.Length == 0)
                        return;

                    if (indiceHuellaActual >= rama.Huellas.Length)
                    {
                        indiceRamaActual = (indiceRamaActual + 1) % ramasImpresasActivas.Count;
                        indiceHuellaActual = 0;
                        rama = ramasImpresasActivas[indiceRamaActual];
                    }

                    Vector3 meta = rama.Huellas[indiceHuellaActual].Posicion;
                    float vel = reducirMovimiento ? VelocidadMetrosPorSegundo * 0.55f : VelocidadMetrosPorSegundo;
                    if (MoverHacia(meta, vel * dt) <= 0.45f)
                    {
                        indiceHuellaActual++;
                        relojEstampado += 0.9f;
                    }

                    relojEstampado += dt;
                    if (relojEstampado >= IntervaloEstampadoSegundos)
                    {
                        relojEstampado = 0f;
                        SellosEstampados++;
                        acabaDeEstampar = true;
                        puntoEstampado = Posicion;
                    }
                    return;
            }
        }

        float MoverHacia(Vector3 destino, float paso)
        {
            Vector3 d = destino - Posicion;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist <= 0.001f) return 0f;
            Vector3 dir = d / dist;
            DireccionMirada = dir;
            float avance = Mathf.Min(dist, paso);
            Posicion = new Vector3(Posicion.x + dir.x * avance, Posicion.y, Posicion.z + dir.z * avance);
            return dist - avance;
        }
    }
}
