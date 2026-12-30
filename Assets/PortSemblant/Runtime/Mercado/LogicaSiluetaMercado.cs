using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Mercado
{
    public enum EstadoSilueta
    {
        EnCartel = 0,
        Despegando = 1,
        Patrullando = 2,
        CaminandoHaciaLetrero = 3,
        PegandoEtiqueta = 4,
        RecogiendoHojas = 5,
        VolviendoAlCartel = 6,
    }

    public enum EventoSilueta
    {
        Ninguno = 0,
        EtiquetaPegada = 1,
        VolvioAlCartel = 2,
    }

    public readonly struct ObjetivoSiluetaPuesto
    {
        public readonly string IdSigno;
        public readonly Vector3 PosicionFrente;
        public readonly bool TieneDibujoColgado;
        public readonly bool EstaRehecho;
        public readonly bool EsPuestoPrincipal;

        public ObjetivoSiluetaPuesto(
            string idSigno,
            Vector3 posicionFrente,
            bool tieneDibujoColgado,
            bool estaRehecho,
            bool esPuestoPrincipal = true)
        {
            IdSigno = idSigno;
            PosicionFrente = posicionFrente;
            TieneDibujoColgado = tieneDibujoColgado;
            EstaRehecho = estaRehecho;
            EsPuestoPrincipal = esPuestoPrincipal;
        }
    }

    /// <summary>
    /// Máquina de estados pura de la Silueta del Mercado:
    /// camina a 1,5 m/s hacia el letrero principal más cercano con dibujo y sin color,
    /// tarda 4 s en pegar una etiqueta encima, pasa 7 s recogiendo sus hojas al distraerla,
    /// jamás entra en puestos con color y vuelve al cartel cuando los cuatro puestos lo tienen.
    /// </summary>
    public sealed class LogicaSiluetaMercado
    {
        public const float VelocidadMetrosPorSegundo = 1.5f;
        public const float DuracionPegarEtiqueta = 4.0f;
        public const float DuracionRecogerHojas = 7.0f;
        public const float DuracionDespegar = 0.55f;
        public const float DistanciaLlegada = 0.55f;
        public const float AlcanceDistraer = 3.2f;
        public const string IdObjetivoSenueloPez = "__senuelo-pez__";
        public const float MargenPrioridadSenuelo = 4.0f;

        public EstadoSilueta Estado { get; private set; } = EstadoSilueta.EnCartel;
        public Vector3 Posicion { get; private set; }
        public Vector3 DireccionMirada { get; private set; } = Vector3.forward;
        public string IdSignoObjetivo { get; private set; }
        public float TiempoEnEstado { get; private set; }

        public bool Activa => Estado != EstadoSilueta.EnCartel;

        public static bool EsObjetivoSenuelo(string idSigno) =>
            string.Equals(idSigno, IdObjetivoSenueloPez, StringComparison.Ordinal);

        public bool SiguiendoSenueloPez =>
            (Estado == EstadoSilueta.CaminandoHaciaLetrero || Estado == EstadoSilueta.PegandoEtiqueta) &&
            EsObjetivoSenuelo(IdSignoObjetivo);

        public bool AmenazandoLetrero =>
            (Estado == EstadoSilueta.CaminandoHaciaLetrero || Estado == EstadoSilueta.PegandoEtiqueta) &&
            !EsObjetivoSenuelo(IdSignoObjetivo);
        public float ProgresoPegar => Estado == EstadoSilueta.PegandoEtiqueta
            ? Mathf.Clamp01(TiempoEnEstado / DuracionPegarEtiqueta)
            : 0f;
        public float TiempoRestanteHojas => Estado == EstadoSilueta.RecogiendoHojas
            ? Mathf.Max(0f, DuracionRecogerHojas - TiempoEnEstado)
            : 0f;

        public void ReiniciarEnCartel(Vector3 posCartel)
        {
            Estado = EstadoSilueta.EnCartel;
            Posicion = posCartel;
            DireccionMirada = Vector3.forward;
            IdSignoObjetivo = null;
            TiempoEnEstado = 0f;
        }

        public bool Despertar(Vector3 posCartel)
        {
            if (Estado != EstadoSilueta.EnCartel) return false;
            Posicion = posCartel;
            Estado = EstadoSilueta.Despegando;
            TiempoEnEstado = 0f;
            IdSignoObjetivo = null;
            return true;
        }

        public bool Distraer()
        {
            if (Estado == EstadoSilueta.EnCartel ||
                Estado == EstadoSilueta.VolviendoAlCartel ||
                Estado == EstadoSilueta.RecogiendoHojas)
                return false;

            Estado = EstadoSilueta.RecogiendoHojas;
            TiempoEnEstado = 0f;
            IdSignoObjetivo = null;
            return true;
        }

        public bool ElegirObjetivoMasCercano(IReadOnlyList<ObjetivoSiluetaPuesto> puestos, out ObjetivoSiluetaPuesto elegido)
        {
            elegido = default;
            if (puestos == null) return false;

            float mejorCosto = float.PositiveInfinity;
            bool encontro = false;
            for (int i = 0; i < puestos.Count; i++)
            {
                ObjetivoSiluetaPuesto p = puestos[i];
                if (string.IsNullOrWhiteSpace(p.IdSigno) || !p.EsPuestoPrincipal || p.EstaRehecho || !p.TieneDibujoColgado) continue;
                float dx = p.PosicionFrente.x - Posicion.x;
                float dz = p.PosicionFrente.z - Posicion.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                float costo = EsObjetivoSenuelo(p.IdSigno) ? dist - MargenPrioridadSenuelo : dist;
                if (costo < mejorCosto)
                {
                    mejorCosto = costo;
                    elegido = p;
                    encontro = true;
                }
            }
            return encontro;
        }

        public EventoSilueta Avanzar(
            float dt,
            IReadOnlyList<ObjetivoSiluetaPuesto> puestos,
            bool todosPrincipalesConColor,
            Vector3 posCartel,
            Vector3 posPatrulla,
            out string signoAfectado)
        {
            signoAfectado = null;
            if (Estado == EstadoSilueta.EnCartel) return EventoSilueta.Ninguno;
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return EventoSilueta.Ninguno;

            if (todosPrincipalesConColor && Estado != EstadoSilueta.VolviendoAlCartel)
            {
                Estado = EstadoSilueta.VolviendoAlCartel;
                TiempoEnEstado = 0f;
                IdSignoObjetivo = null;
            }

            TiempoEnEstado += dt;

            switch (Estado)
            {
                case EstadoSilueta.Despegando:
                    MoverHacia(posPatrulla, VelocidadMetrosPorSegundo * 0.85f * dt);
                    if (TiempoEnEstado >= DuracionDespegar)
                    {
                        Estado = EstadoSilueta.Patrullando;
                        TiempoEnEstado = 0f;
                    }
                    return EventoSilueta.Ninguno;

                case EstadoSilueta.RecogiendoHojas:
                    if (TiempoEnEstado >= DuracionRecogerHojas)
                    {
                        Estado = EstadoSilueta.Patrullando;
                        TiempoEnEstado = 0f;
                    }
                    return EventoSilueta.Ninguno;

                case EstadoSilueta.VolviendoAlCartel:
                    if (MoverHacia(posCartel, VelocidadMetrosPorSegundo * dt) <= DistanciaLlegada)
                    {
                        Estado = EstadoSilueta.EnCartel;
                        TiempoEnEstado = 0f;
                        IdSignoObjetivo = null;
                        return EventoSilueta.VolvioAlCartel;
                    }
                    return EventoSilueta.Ninguno;

                case EstadoSilueta.PegandoEtiqueta:
                    if (!BuscarObjetivoValido(puestos, IdSignoObjetivo, out ObjetivoSiluetaPuesto actual))
                    {
                        Estado = EstadoSilueta.Patrullando;
                        TiempoEnEstado = 0f;
                        IdSignoObjetivo = null;
                        return EventoSilueta.Ninguno;
                    }

                    if (TiempoEnEstado >= DuracionPegarEtiqueta)
                    {
                        signoAfectado = actual.IdSigno;
                        Estado = EstadoSilueta.Patrullando;
                        TiempoEnEstado = 0f;
                        IdSignoObjetivo = null;
                        return EventoSilueta.EtiquetaPegada;
                    }
                    return EventoSilueta.Ninguno;

                default: // Patrullando o CaminandoHaciaLetrero
                    if (ElegirObjetivoMasCercano(puestos, out ObjetivoSiluetaPuesto meta))
                    {
                        Estado = EstadoSilueta.CaminandoHaciaLetrero;
                        IdSignoObjetivo = meta.IdSigno;
                        if (MoverHacia(meta.PosicionFrente, VelocidadMetrosPorSegundo * dt) <= DistanciaLlegada)
                        {
                            Estado = EstadoSilueta.PegandoEtiqueta;
                            TiempoEnEstado = 0f;
                        }
                    }
                    else
                    {
                        Estado = EstadoSilueta.Patrullando;
                        IdSignoObjetivo = null;
                        MoverHacia(posPatrulla, VelocidadMetrosPorSegundo * 0.7f * dt);
                    }
                    return EventoSilueta.Ninguno;
            }
        }

        static bool BuscarObjetivoValido(IReadOnlyList<ObjetivoSiluetaPuesto> puestos, string idSigno, out ObjetivoSiluetaPuesto encontrado)
        {
            encontrado = default;
            if (puestos == null || string.IsNullOrWhiteSpace(idSigno)) return false;
            for (int i = 0; i < puestos.Count; i++)
            {
                ObjetivoSiluetaPuesto p = puestos[i];
                if (!string.Equals(p.IdSigno, idSigno, StringComparison.Ordinal)) continue;
                if (!p.EsPuestoPrincipal || p.EstaRehecho || !p.TieneDibujoColgado) return false;
                encontrado = p;
                return true;
            }
            return false;
        }

        float MoverHacia(Vector3 destino, float paso)
        {
            Vector3 delta = destino - Posicion;
            delta.y = 0f;
            float dist = delta.magnitude;
            if (dist > 0.001f)
            {
                Vector3 dir = delta / dist;
                DireccionMirada = dir;
                float avance = Mathf.Min(dist, paso);
                Posicion = new Vector3(Posicion.x + dir.x * avance, Posicion.y, Posicion.z + dir.z * avance);
                return dist - avance;
            }
            return 0f;
        }
    }
}
