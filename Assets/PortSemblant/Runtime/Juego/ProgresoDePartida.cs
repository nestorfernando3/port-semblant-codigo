using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PortSemblant.Juego
{
    [Serializable]
    public sealed class ParVinculoGuardado
    {
        public string primero;
        public string segundo;
    }

    [Serializable]
    public sealed class SignoGuardado
    {
        public string idMundo;
        public string idSigno;
        public string forma;
        public string idCosa;
        public string idPersona;
        public string paleta;
        public bool esSignoClave;
        public Color[] paletaColores;
        public List<ParVinculoGuardado> vinculos = new();
        public List<string> partesUnidas = new();
        public List<string> nombresRespaldados = new();
        public bool conExtremoAbierto;
    }

    [Serializable]
    public sealed class ManchaDeMundoGuardada
    {
        public string idMundo;
        public int ordenMundo;
        public Color pigmento;
    }

    /// <summary>
    /// Estado propio serializable de cada barrio (semilla, hitos y carga JSON propia del juego del barrio).
    /// Campo puramente aditivo para conservar compatibilidad total con partidas v1.0.0 y réplicas v3.
    /// </summary>
    [Serializable]
    public sealed class EstadoDeBarrioGuardado
    {
        public string idMundo;
        public int versionEstado = 1;
        public int semilla;
        public string datosJson;
        public List<string> hitos = new();

        public void Normalizar()
        {
            hitos ??= new List<string>();
            datosJson ??= string.Empty;
        }
    }

    [Serializable]
    public sealed class DatosDeProgreso
    {
        public const int VersionActual = 3;

        public int version = VersionActual;
        public string mundoActual = "mundo-1";
        public float definicionFigura;
        public bool tienePigmentoFigura;
        public Color pigmentoFigura;
        public bool alternarTrazado;
        public bool salidaAbierta;
        public Vector3 posicionFigura;
        public bool tienePosicionFigura;
        public int semillaMercado;
        public List<SignoGuardado> signosRehechos = new();
        public List<string> mundosVisitados = new();
        public List<string> mundosCompletados = new();
        public List<ManchaDeMundoGuardada> manchasPorMundo = new();
        public List<string> salidasHeredadasAbiertas = new();
        public List<string> charlasOidas = new();
        public List<string> pizarrasVolteadas = new();
        public List<string> hallazgosMercado = new();
        public List<EstadoDeBarrioGuardado> estadosDeBarrio = new();

        public void AsegurarListas()
        {
            signosRehechos ??= new List<SignoGuardado>();
            mundosVisitados ??= new List<string>();
            mundosCompletados ??= new List<string>();
            manchasPorMundo ??= new List<ManchaDeMundoGuardada>();
            salidasHeredadasAbiertas ??= new List<string>();
            charlasOidas ??= new List<string>();
            pizarrasVolteadas ??= new List<string>();
            hallazgosMercado ??= new List<string>();
            estadosDeBarrio ??= new List<EstadoDeBarrioGuardado>();
        }

        public void NormalizarListas()
        {
            AsegurarListas();

            DeduplicarSignosRehechos(signosRehechos);
            DeduplicarManchasPorMundo(manchasPorMundo);
            DeduplicarEstadosDeBarrio(estadosDeBarrio);
            DeduplicarCadenas(mundosVisitados);
            DeduplicarCadenas(mundosCompletados);
            DeduplicarCadenas(salidasHeredadasAbiertas);
            DeduplicarCadenas(charlasOidas);
            DeduplicarCadenas(pizarrasVolteadas);
            DeduplicarCadenas(hallazgosMercado);
            for (int i = 0; i < estadosDeBarrio.Count; i++)
                estadosDeBarrio[i]?.Normalizar();
        }

        static void DeduplicarSignosRehechos(List<SignoGuardado> lista)
        {
            if (lista == null || lista.Count == 0) return;

            for (int i = lista.Count - 1; i >= 0; i--)
            {
                if (lista[i] == null || string.IsNullOrWhiteSpace(lista[i].idSigno))
                    lista.RemoveAt(i);
            }

            // Para cada par (idMundo, idSigno) conserva una sola entrada canónica:
            // gana la última entrada (última escritura/relectura), salvo que sea un esbozo sin idPersona frente a una completa.
            for (int i = lista.Count - 1; i >= 0; i--)
            {
                SignoGuardado actual = lista[i];
                string mundoActual = actual.idMundo ?? string.Empty;
                bool actualCompleta = !string.IsNullOrWhiteSpace(actual.idPersona);

                for (int j = i - 1; j >= 0; j--)
                {
                    SignoGuardado previa = lista[j];
                    if (!string.Equals(previa.idSigno, actual.idSigno, StringComparison.Ordinal)) continue;
                    if (!string.Equals(previa.idMundo ?? string.Empty, mundoActual, StringComparison.Ordinal)) continue;

                    bool previaCompleta = !string.IsNullOrWhiteSpace(previa.idPersona);
                    if (!actualCompleta && previaCompleta)
                    {
                        lista[i] = previa;
                        actual = previa;
                        actualCompleta = true;
                    }
                    lista.RemoveAt(j);
                    i--;
                }
            }
        }

        static void DeduplicarManchasPorMundo(List<ManchaDeMundoGuardada> lista)
        {
            if (lista == null || lista.Count == 0) return;
            for (int i = lista.Count - 1; i >= 0; i--)
            {
                if (lista[i] == null || string.IsNullOrWhiteSpace(lista[i].idMundo))
                    lista.RemoveAt(i);
            }
            for (int i = lista.Count - 1; i >= 0; i--)
            {
                string idMundo = lista[i].idMundo;
                for (int j = i - 1; j >= 0; j--)
                {
                    if (!string.Equals(lista[j].idMundo, idMundo, StringComparison.Ordinal)) continue;
                    lista.RemoveAt(j);
                    i--;
                }
            }
        }

        static void DeduplicarEstadosDeBarrio(List<EstadoDeBarrioGuardado> lista)
        {
            if (lista == null || lista.Count == 0) return;
            for (int i = lista.Count - 1; i >= 0; i--)
            {
                if (lista[i] == null || string.IsNullOrWhiteSpace(lista[i].idMundo))
                    lista.RemoveAt(i);
            }
            for (int i = lista.Count - 1; i >= 0; i--)
            {
                string idMundo = lista[i].idMundo;
                for (int j = i - 1; j >= 0; j--)
                {
                    if (!string.Equals(lista[j].idMundo, idMundo, StringComparison.Ordinal)) continue;
                    lista.RemoveAt(j);
                    i--;
                }
            }
        }

        static void DeduplicarCadenas(List<string> lista)
        {
            if (lista == null || lista.Count == 0) return;
            for (int i = lista.Count - 1; i >= 0; i--)
            {
                if (string.IsNullOrWhiteSpace(lista[i]))
                    lista.RemoveAt(i);
            }
            for (int i = 0; i < lista.Count; i++)
            {
                string valor = lista[i];
                for (int j = lista.Count - 1; j > i; j--)
                {
                    if (string.Equals(lista[j], valor, StringComparison.Ordinal))
                        lista.RemoveAt(j);
                }
            }
        }

        public SignoGuardado BuscarSignoRehecho(string idMundo, string idSigno)
        {
            AsegurarListas();
            if (string.IsNullOrWhiteSpace(idSigno)) return null;
            for (int i = signosRehechos.Count - 1; i >= 0; i--)
            {
                SignoGuardado s = signosRehechos[i];
                if (s == null || !string.Equals(s.idSigno, idSigno, StringComparison.Ordinal)) continue;
                if (string.IsNullOrWhiteSpace(idMundo) || string.Equals(s.idMundo, idMundo, StringComparison.Ordinal))
                    return s;
            }
            return null;
        }

        public bool SignoEstaRehecho(string idMundo, string idSigno) =>
            BuscarSignoRehecho(idMundo, idSigno) != null;

        public void RegistrarSignoRehecho(SignoGuardado guardado)
        {
            AsegurarListas();
            if (guardado == null || string.IsNullOrWhiteSpace(guardado.idSigno)) return;
            string mundo = guardado.idMundo ?? string.Empty;
            int indice = -1;
            for (int i = signosRehechos.Count - 1; i >= 0; i--)
            {
                SignoGuardado existente = signosRehechos[i];
                if (existente != null
                    && string.Equals(existente.idMundo ?? string.Empty, mundo, StringComparison.Ordinal)
                    && string.Equals(existente.idSigno, guardado.idSigno, StringComparison.Ordinal))
                {
                    if (indice < 0)
                    {
                        signosRehechos[i] = guardado;
                        indice = i;
                    }
                    else
                    {
                        signosRehechos.RemoveAt(i);
                    }
                }
            }
            if (indice < 0) signosRehechos.Add(guardado);
        }

        public void RegistrarManchaDeMundo(string idMundo, int ordenMundo, Color pigmento)
        {
            AsegurarListas();
            if (string.IsNullOrWhiteSpace(idMundo)) return;
            tienePigmentoFigura = true;
            pigmentoFigura = pigmento;

            for (int i = 0; i < manchasPorMundo.Count; i++)
            {
                ManchaDeMundoGuardada m = manchasPorMundo[i];
                if (m != null && m.idMundo == idMundo)
                {
                    m.ordenMundo = ordenMundo;
                    m.pigmento = pigmento;
                    return;
                }
            }
            manchasPorMundo.Add(new ManchaDeMundoGuardada
            {
                idMundo = idMundo,
                ordenMundo = ordenMundo,
                pigmento = pigmento,
            });
        }

        public bool BuscarManchaDeMundo(string idMundo, out Color pigmento)
        {
            AsegurarListas();
            for (int i = 0; i < manchasPorMundo.Count; i++)
            {
                if (manchasPorMundo[i] != null && manchasPorMundo[i].idMundo == idMundo)
                {
                    pigmento = manchasPorMundo[i].pigmento;
                    return true;
                }
            }
            pigmento = Color.clear;
            return false;
        }

        public bool RegistrarMundoVisitado(string idMundo)
        {
            AsegurarListas();
            if (string.IsNullOrWhiteSpace(idMundo) || mundosVisitados.Contains(idMundo)) return false;
            mundosVisitados.Add(idMundo);
            return true;
        }

        public bool EstaMundoVisitado(string idMundo)
        {
            AsegurarListas();
            return !string.IsNullOrWhiteSpace(idMundo) && mundosVisitados.Contains(idMundo);
        }

        public bool RegistrarMundoCompletado(string idMundo)
        {
            AsegurarListas();
            if (string.IsNullOrWhiteSpace(idMundo) || mundosCompletados.Contains(idMundo)) return false;
            mundosCompletados.Add(idMundo);
            RegistrarMundoVisitado(idMundo);
            return true;
        }

        public bool EstaMundoCompletado(string idMundo)
        {
            AsegurarListas();
            return !string.IsNullOrWhiteSpace(idMundo) && mundosCompletados.Contains(idMundo);
        }

        public bool RegistrarSalidaHeredada(string idMundo)
        {
            AsegurarListas();
            if (string.IsNullOrWhiteSpace(idMundo) || salidasHeredadasAbiertas.Contains(idMundo)) return false;
            salidasHeredadasAbiertas.Add(idMundo);
            return true;
        }

        public bool TieneSalidaHeredada(string idMundo)
        {
            AsegurarListas();
            return !string.IsNullOrWhiteSpace(idMundo) && salidasHeredadasAbiertas.Contains(idMundo);
        }

        public bool RegistrarCharlaOida(string idCharla)
        {
            AsegurarListas();
            if (string.IsNullOrWhiteSpace(idCharla) || charlasOidas.Contains(idCharla)) return false;
            charlasOidas.Add(idCharla);
            return true;
        }

        public bool CharlaEstaOida(string idCharla)
        {
            AsegurarListas();
            return !string.IsNullOrWhiteSpace(idCharla) && charlasOidas.Contains(idCharla);
        }

        public bool RegistrarPizarraVolteada(string idSigno)
        {
            AsegurarListas();
            if (string.IsNullOrWhiteSpace(idSigno) || pizarrasVolteadas.Contains(idSigno)) return false;
            pizarrasVolteadas.Add(idSigno);
            return true;
        }

        public bool PizarraEstaVolteada(string idSigno)
        {
            AsegurarListas();
            return !string.IsNullOrWhiteSpace(idSigno) && pizarrasVolteadas.Contains(idSigno);
        }

        public bool RegistrarHallazgoMercado(string idHallazgo)
        {
            AsegurarListas();
            if (string.IsNullOrWhiteSpace(idHallazgo) || hallazgosMercado.Contains(idHallazgo)) return false;
            hallazgosMercado.Add(idHallazgo);
            return true;
        }

        public bool HallazgoEstaEncontrado(string idHallazgo)
        {
            AsegurarListas();
            return !string.IsNullOrWhiteSpace(idHallazgo) && hallazgosMercado.Contains(idHallazgo);
        }

        public int ContarHallazgosMercado()
        {
            AsegurarListas();
            return hallazgosMercado.Count;
        }

        public EstadoDeBarrioGuardado BuscarEstadoBarrio(string idMundo)
        {
            AsegurarListas();
            if (string.IsNullOrWhiteSpace(idMundo)) return null;
            for (int i = 0; i < estadosDeBarrio.Count; i++)
            {
                EstadoDeBarrioGuardado e = estadosDeBarrio[i];
                if (e != null && string.Equals(e.idMundo, idMundo, StringComparison.Ordinal))
                    return e;
            }
            return null;
        }

        public EstadoDeBarrioGuardado GuardarEstadoBarrio(string idMundo, int semilla, string datosJson, int versionEstado = 1)
        {
            AsegurarListas();
            if (string.IsNullOrWhiteSpace(idMundo)) return null;

            EstadoDeBarrioGuardado existente = BuscarEstadoBarrio(idMundo);
            if (existente != null)
            {
                if (semilla > 0) existente.semilla = semilla;
                existente.datosJson = datosJson ?? string.Empty;
                existente.versionEstado = versionEstado > 0 ? versionEstado : 1;
                existente.Normalizar();
                return existente;
            }

            var nuevo = new EstadoDeBarrioGuardado
            {
                idMundo = idMundo,
                versionEstado = versionEstado > 0 ? versionEstado : 1,
                semilla = semilla > 0 ? semilla : 0,
                datosJson = datosJson ?? string.Empty,
                hitos = new List<string>(),
            };
            estadosDeBarrio.Add(nuevo);
            return nuevo;
        }

        public string ObtenerJsonEstadoBarrio(string idMundo) =>
            BuscarEstadoBarrio(idMundo)?.datosJson ?? string.Empty;

        public int ObtenerSemillaBarrio(string idMundo)
        {
            if (string.Equals(idMundo, "mundo-1", StringComparison.Ordinal))
                return semillaMercado;
            return BuscarEstadoBarrio(idMundo)?.semilla ?? 0;
        }

        public int ObtenerOAsegurarSemillaBarrio(string idMundo, Func<int> generador = null)
        {
            if (string.Equals(idMundo, "mundo-1", StringComparison.Ordinal))
            {
                if (semillaMercado <= 0)
                    semillaMercado = generador != null ? Math.Max(1, generador()) : GestorDeMundo.GenerarSemillaMercado();
                return semillaMercado;
            }

            if (string.IsNullOrWhiteSpace(idMundo)) return 0;
            EstadoDeBarrioGuardado e = BuscarEstadoBarrio(idMundo);
            if (e != null && e.semilla > 0) return e.semilla;

            int nueva = generador != null ? generador() : GestorDeMundo.GenerarSemillaMercado();
            if (nueva <= 0) nueva = 4201;
            if (e != null)
            {
                e.semilla = nueva;
                return nueva;
            }
            GuardarEstadoBarrio(idMundo, nueva, string.Empty);
            return nueva;
        }

        public bool RegistrarHitoBarrio(string idMundo, string idHito)
        {
            if (string.IsNullOrWhiteSpace(idMundo) || string.IsNullOrWhiteSpace(idHito)) return false;
            EstadoDeBarrioGuardado e = BuscarEstadoBarrio(idMundo) ?? GuardarEstadoBarrio(idMundo, 0, string.Empty);
            e.Normalizar();
            if (e.hitos.Contains(idHito)) return false;
            e.hitos.Add(idHito);
            return true;
        }

        public bool HitoBarrioRegistrado(string idMundo, string idHito)
        {
            if (string.IsNullOrWhiteSpace(idMundo) || string.IsNullOrWhiteSpace(idHito)) return false;
            EstadoDeBarrioGuardado e = BuscarEstadoBarrio(idMundo);
            if (e == null) return false;
            e.Normalizar();
            return e.hitos.Contains(idHito);
        }

        public void BorrarEstadoBarrio(string idMundo)
        {
            AsegurarListas();
            if (string.IsNullOrWhiteSpace(idMundo)) return;
            for (int i = estadosDeBarrio.Count - 1; i >= 0; i--)
                if (estadosDeBarrio[i] == null || string.Equals(estadosDeBarrio[i].idMundo, idMundo, StringComparison.Ordinal))
                    estadosDeBarrio.RemoveAt(i);
        }

        /// <summary>Cuenta cuántos mundos distintos han aportado ya su 0,2 de definición (por clave o por salida).</summary>
        public int ContarMundosConAvance()
        {
            AsegurarListas();
            int total = 0;
            for (int i = 0; i < mundosCompletados.Count; i++)
            {
                string id = mundosCompletados[i];
                if (string.IsNullOrWhiteSpace(id)) continue;
                bool repetido = false;
                for (int j = 0; j < i; j++)
                    if (string.Equals(mundosCompletados[j], id, StringComparison.Ordinal)) { repetido = true; break; }
                if (!repetido) total++;
            }
            for (int i = 0; i < manchasPorMundo.Count; i++)
            {
                ManchaDeMundoGuardada m = manchasPorMundo[i];
                if (m == null || string.IsNullOrWhiteSpace(m.idMundo)) continue;
                string id = m.idMundo;
                bool yaContado = false;
                for (int j = 0; j < mundosCompletados.Count; j++)
                    if (string.Equals(mundosCompletados[j], id, StringComparison.Ordinal)) { yaContado = true; break; }
                if (yaContado) continue;
                for (int j = 0; j < i; j++)
                    if (manchasPorMundo[j] != null && string.Equals(manchasPorMundo[j].idMundo, id, StringComparison.Ordinal)) { yaContado = true; break; }
                if (!yaContado) total++;
            }
            return total;
        }

        public DatosDeProgreso Clonar()
        {
            NormalizarListas();
            string json = JsonUtility.ToJson(this);
            DatosDeProgreso copia = JsonUtility.FromJson<DatosDeProgreso>(json);
            copia.NormalizarListas();
            return copia;
        }
    }

    /// <summary>
    /// Guardado automático en <see cref="AlmacenamientoDelJuego.CarpetaActiva"/> (la carpeta real en la aplicación normal,
    /// o una carpeta temporal durante pruebas, películas y <c>-ps-medir</c>), con soporte para cinco mundos en cadena,
    /// manchas por mundo, elementos entre mundos, continuar y empezar de nuevo.
    /// Las pruebas pueden asignar <see cref="RutaPersonalizada"/> para casos concretos.
    /// </summary>
    public sealed class ProgresoDePartida
    {
        const string NombreArchivo = "progreso-port-semblant.json";
        const string NombreArchivoPrimerCuadro = "primer-cuadro-port-semblant.jpg";

        public string RutaPersonalizada { get; set; }

        public string RutaArchivo => string.IsNullOrWhiteSpace(RutaPersonalizada)
            ? Path.Combine(AlmacenamientoDelJuego.CarpetaActiva, NombreArchivo)
            : RutaPersonalizada;

        public string RutaPrimerCuadro
        {
            get
            {
                if (string.IsNullOrWhiteSpace(RutaPersonalizada))
                    return Path.Combine(AlmacenamientoDelJuego.CarpetaActiva, NombreArchivoPrimerCuadro);

                string carpeta = Path.GetDirectoryName(RutaPersonalizada) ?? string.Empty;
                string baseNombre = Path.GetFileNameWithoutExtension(RutaPersonalizada);
                if (string.IsNullOrWhiteSpace(baseNombre)) baseNombre = "progreso";
                return Path.Combine(carpeta, baseNombre + "-primer-cuadro.jpg");
            }
        }

        string cacheRutaValida;
        bool cacheTieneArchivo;
        long cacheTicksArchivo;
        long cacheLargoArchivo;
        bool cacheTieneRespaldo;
        long cacheTicksRespaldo;
        long cacheLargoRespaldo;
        bool cacheEsValido;

        public string RutaRespaldo => RutaArchivo + ".bak";
        public bool ExisteGuardado => File.Exists(RutaArchivo) || File.Exists(RutaRespaldo);
        public bool ExisteGuardadoValido => ComprobarGuardadoValidoConCache();
        public bool ExisteGuardadoIlegible => ExisteGuardado && !ExisteGuardadoValido;
        public bool ExistePrimerCuadro => File.Exists(RutaPrimerCuadro);
        public int GeneracionReinicio { get; private set; }

        bool ComprobarGuardadoValidoConCache()
        {
            string ruta = RutaArchivo;
            string respaldo = ruta + ".bak";
            bool existeA = File.Exists(ruta);
            bool existeB = File.Exists(respaldo);
            if (!existeA && !existeB)
            {
                cacheRutaValida = null;
                cacheEsValido = false;
                return false;
            }

            long ticksA = existeA ? File.GetLastWriteTimeUtc(ruta).Ticks : 0L;
            long largoA = existeA ? new FileInfo(ruta).Length : -1L;
            long ticksB = existeB ? File.GetLastWriteTimeUtc(respaldo).Ticks : 0L;
            long largoB = existeB ? new FileInfo(respaldo).Length : -1L;

            if (cacheEsValido
                && string.Equals(cacheRutaValida, ruta, StringComparison.Ordinal)
                && cacheTieneArchivo == existeA && cacheTicksArchivo == ticksA && cacheLargoArchivo == largoA
                && cacheTieneRespaldo == existeB && cacheTicksRespaldo == ticksB && cacheLargoRespaldo == largoB
                && ((existeA && EsArchivoLegible(ruta)) || (existeB && EsArchivoLegible(respaldo))))
            {
                return true;
            }

            bool valido = IntentarCargar(out _, registrarAviso: false);
            cacheRutaValida = ruta;
            cacheTieneArchivo = existeA;
            cacheTicksArchivo = ticksA;
            cacheLargoArchivo = largoA;
            cacheTieneRespaldo = existeB;
            cacheTicksRespaldo = ticksB;
            cacheLargoRespaldo = largoB;
            cacheEsValido = valido;
            return valido;
        }

        static bool EsArchivoLegible(string ruta)
        {
            try
            {
                using (File.Open(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    return true;
            }
            catch
            {
                return false;
            }
        }

        public void Guardar(DatosDeProgreso datos)
        {
            cacheRutaValida = null;
            cacheEsValido = false;
            if (datos == null) return;
            datos.NormalizarListas();
            string ruta = RutaArchivo;
            try
            {
                string carpeta = Path.GetDirectoryName(ruta);
                if (!string.IsNullOrEmpty(carpeta)) Directory.CreateDirectory(carpeta);

                string json = JsonUtility.ToJson(datos, prettyPrint: true);
                string temporal = ruta + ".tmp";
                File.WriteAllText(temporal, json);
                ReemplazarArchivoConRespaldo(temporal, ruta, RutaRespaldo);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Port-Semblant] No se pudo guardar el progreso en disco: " + e.Message);
            }
        }

        public bool IntentarCargar(out DatosDeProgreso datos) =>
            IntentarCargar(out datos, registrarAviso: true);

        bool IntentarCargar(out DatosDeProgreso datos, bool registrarAviso)
        {
            string ruta = RutaArchivo;
            if (File.Exists(ruta) && IntentarLeerArchivo(ruta, out datos))
                return true;

            if (File.Exists(RutaRespaldo) && IntentarLeerArchivo(RutaRespaldo, out datos))
            {
                if (registrarAviso)
                    Debug.LogWarning("[Port-Semblant] Progreso principal ilegible o ausente; restaurado desde el respaldo .bak.");
                return true;
            }
            datos = null;
            return false;
        }

        static bool IntentarLeerArchivo(string ruta, out DatosDeProgreso datos)
        {
            datos = null;
            if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta)) return false;

            try
            {
                string json = File.ReadAllText(ruta);
                if (string.IsNullOrWhiteSpace(json)) return false;
                datos = JsonUtility.FromJson<DatosDeProgreso>(json);
                if (datos == null) return false;
                if (json.IndexOf("\"version\"", StringComparison.Ordinal) < 0)
                    datos.version = 1;
                datos.NormalizarListas();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Port-Semblant] No se pudo leer el archivo de progreso: " + e.Message);
                return false;
            }
        }

        internal static void ReemplazarArchivoConRespaldo(string temporal, string destino, string respaldo)
        {
            if (File.Exists(destino))
            {
                try
                {
                    File.Replace(temporal, destino, respaldo, ignoreMetadataErrors: true);
                    return;
                }
                catch
                {
                    if (!string.IsNullOrEmpty(respaldo))
                        File.Copy(destino, respaldo, overwrite: true);
                    File.Delete(destino);
                }
            }
            File.Move(temporal, destino);
        }

        public bool GuardarPrimerCuadro(byte[] bytesImagen, int? generacionEsperada = null)
        {
            if (bytesImagen == null || bytesImagen.Length < 128) return false;
            if (generacionEsperada.HasValue && generacionEsperada.Value != GeneracionReinicio) return false;

            try
            {
                string ruta = RutaPrimerCuadro;
                string carpeta = Path.GetDirectoryName(ruta);
                if (!string.IsNullOrEmpty(carpeta)) Directory.CreateDirectory(carpeta);

                string temporal = ruta + ".tmp";
                File.WriteAllBytes(temporal, bytesImagen);
                ReemplazarArchivoConRespaldo(temporal, ruta, null);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Port-Semblant] No se pudo guardar el primer cuadro: " + e.Message);
                return false;
            }
        }

        public bool IntentarCargarPrimerCuadro(out Texture2D textura)
        {
            textura = null;
            string ruta = RutaPrimerCuadro;
            if (!File.Exists(ruta)) return false;

            try
            {
                byte[] bytes = File.ReadAllBytes(ruta);
                if (!TieneCabeceraImagenValida(bytes)) return false;

                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false)
                {
                    name = "PrimerCuadroJugador",
                    hideFlags = HideFlags.DontSave,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };

                if (!ImageConversion.LoadImage(tex, bytes, markNonReadable: true) ||
                    tex.width < 32 || tex.height < 32)
                {
                    DestruirTextura(tex);
                    return false;
                }

                textura = tex;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Port-Semblant] No se pudo cargar el primer cuadro, se usará la lámina fija: " + e.Message);
                return false;
            }
        }

        public void BorrarPrimerCuadro()
        {
            string ruta = RutaPrimerCuadro;
            IntentarBorrarArchivo(ruta);
            IntentarBorrarArchivo(ruta + ".tmp");
        }

        public bool SignoEstaRehechoEnDisco(string idMundo, string idSigno) =>
            IntentarCargar(out DatosDeProgreso datos) && datos.SignoEstaRehecho(idMundo, idSigno);

        /// <summary>
        /// Aparta los archivos de guardado ilegibles con otro nombre en la misma carpeta en lugar de borrarlos.
        /// </summary>
        public bool ApartarGuardadoIlegible() => ApartarGuardadoIlegible(out _, out _);

        public bool ApartarGuardadoIlegible(out string rutaPrincipalApartada, out string rutaRespaldoApartada)
        {
            cacheRutaValida = null;
            cacheEsValido = false;
            GeneracionReinicio++;
            rutaPrincipalApartada = null;
            rutaRespaldoApartada = null;

            string ruta = RutaArchivo;
            string respaldo = RutaRespaldo;
            string carpeta = Path.GetDirectoryName(ruta) ?? string.Empty;
            string nombreBase = Path.GetFileNameWithoutExtension(ruta);
            if (string.IsNullOrWhiteSpace(nombreBase)) nombreBase = "progreso";
            string ext = Path.GetExtension(ruta);
            string marca = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string destinoBase = ResolverDestinoUnicoApartado(carpeta, nombreBase, marca, ext);

            bool ok = true;
            if (File.Exists(ruta))
            {
                if (IntentarMoverArchivo(ruta, destinoBase))
                    rutaPrincipalApartada = destinoBase;
                else
                    ok = false;
            }

            if (File.Exists(respaldo))
            {
                string destinoBak = destinoBase + ".bak";
                if (IntentarMoverArchivo(respaldo, destinoBak))
                    rutaRespaldoApartada = destinoBak;
                else
                    ok = false;
            }

            IntentarBorrarArchivo(ruta + ".tmp");
            BorrarPrimerCuadro();
            return ok;
        }

        public void Borrar()
        {
            cacheRutaValida = null;
            cacheEsValido = false;
            GeneracionReinicio++;
            string ruta = RutaArchivo;
            IntentarBorrarArchivo(ruta);
            IntentarBorrarArchivo(RutaRespaldo);
            IntentarBorrarArchivo(ruta + ".tmp");
            BorrarPrimerCuadro();
        }

        static string ResolverDestinoUnicoApartado(string carpeta, string nombreBase, string marca, string ext)
        {
            for (int intento = 1; intento < 1000; intento++)
            {
                string sufijo = intento == 1 ? marca : $"{marca}-{intento}";
                string candidato = Path.Combine(carpeta, $"{nombreBase}.ilegible-{sufijo}{ext}");
                if (!File.Exists(candidato) && !File.Exists(candidato + ".bak"))
                    return candidato;
            }
            return Path.Combine(carpeta, $"{nombreBase}.ilegible-{Guid.NewGuid():N}{ext}");
        }

        static bool IntentarMoverArchivo(string origen, string destino)
        {
            try
            {
                File.Move(origen, destino);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Port-Semblant] No se pudo apartar el archivo de progreso: " + e.Message);
                return false;
            }
        }

        static void IntentarBorrarArchivo(string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta)) return;
            try
            {
                File.Delete(ruta);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Port-Semblant] No se pudo borrar el archivo de progreso: " + e.Message);
            }
        }

        static bool TieneCabeceraImagenValida(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 128) return false;
            // JPEG (FF D8 FF) o PNG (89 50 4E 47 0D 0A 1A 0A).
            bool esJpg = bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
            bool esPng = bytes.Length >= 8 &&
                         bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
                         bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A;
            return esJpg || esPng;
        }

        static void DestruirTextura(Texture2D tex)
        {
            if (!tex) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(tex);
            else UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
