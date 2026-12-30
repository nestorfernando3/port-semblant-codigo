using System;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Marco
{
    /// <summary>
    /// Objetivo sencillo para los barrios que todavía conservan el juego de encuadre (mundos 2 a 5, regreso,
    /// y mercado si no hay un <see cref="IObjetivoDeBarrio"/> propio en la escena). Lee el umbral y los letreros
    /// clave de <see cref="GestorDeMundo"/> sin prometer mecánicas que aún no existen.
    /// </summary>
    public sealed class ObjetivoDeRespaldo : IObjetivoDeBarrio
    {
        readonly GestorDeMundo gestor;
        bool conectado;
        DatosDeMundo mundoCacheIds;
        DatosDeSigno[] signosCacheRef;
        string[] clavesCacheRef;
        string[] idsSalidaCache = Array.Empty<string>();

        public event Action AlCambiar;

        public ObjetivoDeRespaldo(GestorDeMundo g)
        {
            gestor = g;
            Conectar();
        }

        public void Conectar()
        {
            if (conectado || !gestor) return;
            gestor.AlSignoRehecho += AlSignoRehecho;
            gestor.AlAbrirSalida += AlCambiarEstado;
            gestor.AlCambiarDeMundo += AlCambiarMundo;
            conectado = true;
        }

        public void Desconectar()
        {
            if (!conectado || !gestor) return;
            gestor.AlSignoRehecho -= AlSignoRehecho;
            gestor.AlAbrirSalida -= AlCambiarEstado;
            gestor.AlCambiarDeMundo -= AlCambiarMundo;
            conectado = false;
            mundoCacheIds = null;
        }

        public void NotificarCambio() => AlCambiar?.Invoke();

        public string IdMundo => gestor && gestor.MundoActivo ? gestor.MundoActivo.idMundo : string.Empty;

        public string ClaveObjetivo
        {
            get
            {
                if (!gestor || !gestor.MundoActivo) return string.Empty;
                return gestor.MundoActivo.orden switch
                {
                    1 => "sentido.obj.mundo1",
                    2 => "sentido.obj.mundo2",
                    3 => "sentido.obj.mundo3",
                    4 => "sentido.obj.mundo4",
                    5 => "sentido.obj.mundo5",
                    6 => "sentido.obj.regreso",
                    _ => string.Empty,
                };
            }
        }

        public int Total
        {
            get
            {
                if (!gestor || !gestor.MundoActivo || gestor.MundoActivo.orden == 6) return 0;
                return ObtenerIdsSalida().Length;
            }
        }

        public int Hechos
        {
            get
            {
                if (!gestor || !gestor.MundoActivo || gestor.MundoActivo.orden == 6) return 0;
                string[] requeridos = ObtenerIdsSalida();
                int hechos = 0;
                for (int i = 0; i < requeridos.Length; i++)
                    if (EstaRehechoEnMundoActivo(requeridos[i]))
                        hechos++;
                return hechos;
            }
        }

        public bool Terminado
        {
            get
            {
                if (!gestor || !gestor.MundoActivo) return false;
                if (gestor.MundoActivo.orden == 6)
                {
                    ActoFinalMuelle final = gestor.RegresoActivo ? gestor.RegresoActivo.ActoFinal : null;
                    return final && final.LineaAtadaYMuelleAbierto;
                }
                return gestor.PuedeAbrirSalida();
            }
        }

        public string ClaveAhora
        {
            get
            {
                if (!gestor || !gestor.MundoActivo) return string.Empty;
                if (gestor.MundoActivo.orden == 6)
                {
                    ActoFinalMuelle final = gestor.RegresoActivo ? gestor.RegresoActivo.ActoFinal : null;
                    if (final && final.Estado != EstadoActoFinal.Esperando) return string.Empty;
                    return "sentido.ahora.regreso";
                }

                if (Terminado) return "sentido.ahora.salida";
                if (gestor.Camara && gestor.Camara.EstaEncuadrando) return string.Empty;
                return Hechos == 0 ? "sentido.ahora.empezar" : "sentido.ahora.siguiente";
            }
        }

        public Transform LugarSenalado
        {
            get
            {
                if (!gestor || !gestor.MundoActivo) return null;
                if (gestor.Camara && gestor.Camara.EstaEncuadrando) return null;

                if (gestor.MundoActivo.orden == 6)
                {
                    ActoFinalMuelle final = gestor.RegresoActivo ? gestor.RegresoActivo.ActoFinal : null;
                    if (!final || final.Estado != EstadoActoFinal.Esperando) return null;
                    return final.PuntoMuelle ? final.PuntoMuelle.transform : final.transform;
                }

                if (Terminado)
                    return gestor.SalidaActiva ? gestor.SalidaActiva.transform : null;

                string[] requeridos = ObtenerIdsSalida();
                for (int i = 0; i < requeridos.Length; i++)
                {
                    string id = requeridos[i];
                    if (EstaRehechoEnMundoActivo(id)) continue;
                    SignoEnEscena signo = gestor.BuscarSignoEnEscena(id);
                    if (!signo) continue;
                    PuntoDeElemento punto = signo.BuscarPunto(id);
                    return punto ? punto.transform : signo.transform;
                }
                return null;
            }
        }

        bool EstaRehechoEnMundoActivo(string idSigno)
        {
            if (string.IsNullOrWhiteSpace(idSigno) || !gestor) return false;
            if (gestor.Gramatica != null &&
                gestor.TryObtenerSignoGramatica(idSigno, out Signo s) &&
                gestor.Gramatica.SignosRehechos.ContainsKey(s))
                return true;
            SignoEnEscena enEscena = gestor.BuscarSignoEnEscena(idSigno);
            return enEscena && enEscena.EstaRehecho;
        }

        string[] ObtenerIdsSalida()
        {
            DatosDeMundo activo = gestor ? gestor.MundoActivo : null;
            if (!activo) return Array.Empty<string>();
            if (mundoCacheIds != activo || !ReferenceEquals(signosCacheRef, activo.signos) || !ReferenceEquals(clavesCacheRef, activo.signosClaveRequeridos))
            {
                mundoCacheIds = activo;
                signosCacheRef = activo.signos;
                clavesCacheRef = activo.signosClaveRequeridos;
                idsSalidaCache = activo.ObtenerIdsSignosDeSalida();
            }
            return idsSalidaCache;
        }

        void AlSignoRehecho(SignoEnEscena _, ResultadoDeSoltar __) => AlCambiar?.Invoke();
        void AlCambiarEstado() => AlCambiar?.Invoke();
        void AlCambiarMundo(DatosDeMundo _)
        {
            mundoCacheIds = null;
            AlCambiar?.Invoke();
        }
    }
}
