using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;

namespace PortSemblant.Marco
{
    public enum ModoMedida
    {
        Ninguno = 0,
        Fotogramas = 1,
        Consumo = 2,
    }

    [Serializable]
    public sealed class MetricaDeMedida
    {
        public bool disponible;
        public string estado;
        public string fuente;
        public string unidad;
        public string motivo;
        public int muestras;
        public double media;
        public double mediana;
        public double p95;
        public double maximo;

        public static MetricaDeMedida NoDisponible(string fuente, string unidad, string motivo) => new()
        {
            disponible = false,
            estado = "no_disponible",
            fuente = fuente ?? string.Empty,
            unidad = unidad ?? string.Empty,
            motivo = motivo ?? "No disponible en esta compilación.",
        };

        public static MetricaDeMedida DesdeMuestras(string fuente, string unidad, double[] valores, int cantidad, int decimales = 3)
        {
            if (valores == null || cantidad <= 0)
                return NoDisponible(fuente, unidad, "Sin muestras válidas.");

            var copia = new double[cantidad];
            Array.Copy(valores, copia, cantidad);
            MedirAplicacion.CalcularEstadisticas(copia, out double mediana, out double p95, out double maximo, out double media);
            return new MetricaDeMedida
            {
                disponible = true,
                estado = "disponible",
                fuente = fuente ?? string.Empty,
                unidad = unidad ?? string.Empty,
                motivo = string.Empty,
                muestras = cantidad,
                media = Math.Round(media, decimales),
                mediana = Math.Round(mediana, decimales),
                p95 = Math.Round(p95, decimales),
                maximo = Math.Round(maximo, decimales),
            };
        }
    }

    [Serializable]
    public sealed class MedidaDePunto
    {
        public string idMundo;
        public string escena;
        public string punto;
        public double mediaMs;
        public double mediaVentanasMs;
        public double medianaMs;
        public double p95Ms;
        public double maximoMs;
        public string captura;

        public long inicioUtcMs;
        public long finUtcMs;
        public double duracionSeg;
        public int fotogramasMedidos;
        public double fpsReales;
        public double tiempoCargaEscenaMs;
        public int recoleccionesGc;

        public MetricaDeMedida cpuMs;
        public MetricaDeMedida cpuHiloPrincipalMs;
        public MetricaDeMedida cpuHiloRenderMs;
        public MetricaDeMedida gpuMs;
        public MetricaDeMedida lotes;
        public MetricaDeMedida setPass;
        public MetricaDeMedida drawCalls;
        public MetricaDeMedida triangulos;
        public MetricaDeMedida memoriaTotalMb;
        public MetricaDeMedida memoriaReservadaMb;
        public MetricaDeMedida memoriaGraficaMb;
        public MetricaDeMedida memoriaResidenteMb;
        public MetricaDeMedida memoriaAudioMb;
        public MetricaDeMedida memoriaGcUsadaMb;
        public MetricaDeMedida texturasRenderMb;
        public MetricaDeMedida buferesGraficosMb;
        public MetricaDeMedida sombrasProyectores;
        public MetricaDeMedida vertices;
        public MetricaDeMedida basuraPorFotogramaBytes;
        public MetricaDeMedida crecimientoGcPorFotogramaBytes;
        public MetricaDeMedida asignacionesGcPorFotograma;
    }

    [Serializable]
    public sealed class InformeDeMedidas
    {
        public int anchoSolicitado = 2560;
        public int altoSolicitado = 1440;
        public int anchoReal;
        public int altoReal;
        public int vsync;
        public int fotogramasPorPunto = 300;
        public int fotogramasPorVentana = 10;
        public string fechaUtc;
        public string dispositivoGrafico;
        public string procesador;
        public double figuraCpuMediaMs;
        public double figuraCpuMedianaMs;
        public double figuraCpuP95Ms;
        public double figuraCpuMaximoMs;

        public string modo = "medir";
        public int targetFrameRate;
        public double frecuenciaPantallaHz;
        public string nivelCalidad;
        public bool runInBackground;
        public bool compilacionDesarrollo;
        public bool frameTimingHabilitado;
        public double segundosPorPunto;
        public double tiempoArranqueMs;
        public List<string> contadoresDisponibles = new();
        public List<MedidaDePunto> puntos = new();
    }

    /// <summary>
    /// Medidor automático para la aplicación compilada.
    /// Soporta dos modos activados solo por argumentos de línea de órdenes:
    /// - <c>-ps-medir &lt;carpeta&gt;</c>: recorre los cinco mundos y el regreso a 2560 x 1440 sin sincronía vertical,
    ///   mide 300 fotogramas en llegada y signo clave con color, guarda <c>medidas.json</c> y una captura por punto.
    /// - <c>-ps-consumo &lt;carpeta&gt;</c>: recorre los mismos puntos con los ajustes normales del jugador durante
    ///   al menos 20 s cada uno (opcionalmente <c>-ps-menus</c> añade título y pausa), guarda <c>consumo.json</c>
    ///   y <c>tramos.jsonl</c> para correlacionar medidas externas de CPU y GPU.
    /// Sin estos argumentos no altera nada del juego ni toca la partida guardada del jugador.
    /// </summary>
    public sealed class MedirAplicacion : MonoBehaviour
    {
        public const string Argumento = "-ps-medir";
        public const string ArgumentoConsumo = "-ps-consumo";
        public const string ArgumentoSegundosConsumo = "-ps-segundos";
        public const string ArgumentoIncluirMenus = "-ps-menus";
        public const int AnchoObjetivo = 2560;
        public const int AltoObjetivo = 1440;
        public const int FotogramasEstabilizacion = 120;
        public const int FotogramasMedidos = 300;
        public const int FotogramasDrenajeGpu = 15;
        public const int FotogramasSondaGpu = 75;
        public const int TamanoVentana = 10;
        public const double SegundosConsumoPorDefecto = 20.0;
        public const double SegundosEstabilizacionConsumo = 2.0;

        static readonly UTF8Encoding Utf8SinBom = new(encoderShouldEmitUTF8Identifier: false);
        static bool activo;
        static ModoMedida modoActivo;
        static long instanteInicioProcesoTicks;
        /// <summary>Solo para pruebas automatizadas: simula la ejecución de -ps-medir sin alterar el guardado.</summary>
        public static bool SimularActivoEnPruebas { get; set; }

        string carpetaSalida;
        ModoMedida modoEjecucion;
        double segundosConsumo = SegundosConsumoPorDefecto;
        bool incluirMenusEnConsumo;

        public static bool EstaActivo => activo || SimularActivoEnPruebas;
        public static ModoMedida ModoActual => activo ? modoActivo : (SimularActivoEnPruebas ? ModoMedida.Fotogramas : ModoMedida.Ninguno);
        public static bool EsMedidaSinLimite => (activo && modoActivo == ModoMedida.Fotogramas) || SimularActivoEnPruebas;
        public static bool EsModoConsumo => activo && modoActivo == ModoMedida.Consumo;

        /// <summary>
        /// Si los argumentos incluyen <c>-ps-medir</c> o <c>-ps-consumo</c>, fija de inmediato una carpeta temporal
        /// aislada para progreso, primer cuadro y opciones antes de cargar escenas ni arrancar el gestor.
        /// </summary>
        public static bool ActivarAislamientoSiProcede(string[] argumentos, out string carpeta)
        {
            if (!IntentarLeerModo(argumentos, out ModoMedida modo, out carpeta))
                return false;

            string prefijo = modo == ModoMedida.Consumo ? "ps-consumo" : "ps-medir";
            AlmacenamientoDelJuego.ActivarCarpetaTemporal(prefijo);
            OpcionesDelJuego.Almacen.RutaPersonalizada = null;
            if (modo == ModoMedida.Fotogramas)
                OpcionesDelJuego.AplicarPantallaAlSistema = false;
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ComprobarAlArrancar()
        {
            if (Application.isEditor) return;
            string[] args = Environment.GetCommandLineArgs();
            if (!IntentarLeerModo(args, out ModoMedida modo, out string carpeta)) return;
            if (!ActivarAislamientoSiProcede(args, out _)) return;

            instanteInicioProcesoTicks = Stopwatch.GetTimestamp();
            activo = true;
            modoActivo = modo;
            var go = new GameObject("MedirAplicacion");
            DontDestroyOnLoad(go);
            var medidor = go.AddComponent<MedirAplicacion>();
            medidor.carpetaSalida = carpeta;
            medidor.modoEjecucion = modo;
            medidor.segundosConsumo = LeerSegundosConsumo(args);
            medidor.incluirMenusEnConsumo = TieneBandera(args, ArgumentoIncluirMenus);
        }

        /// <summary>Extrae la carpeta destino de <c>-ps-medir &lt;carpeta&gt;</c> o <c>-ps-medir=&lt;carpeta&gt;</c>.</summary>
        public static bool IntentarLeerCarpeta(string[] argumentos, out string carpeta) =>
            IntentarLeerValorArgumento(argumentos, Argumento, out carpeta);

        /// <summary>Extrae la carpeta destino de <c>-ps-consumo &lt;carpeta&gt;</c> o <c>-ps-consumo=&lt;carpeta&gt;</c>.</summary>
        public static bool IntentarLeerCarpetaConsumo(string[] argumentos, out string carpeta) =>
            IntentarLeerValorArgumento(argumentos, ArgumentoConsumo, out carpeta);

        /// <summary>Detecta si los argumentos activan <c>-ps-medir</c> o <c>-ps-consumo</c>.</summary>
        public static bool IntentarLeerModo(string[] argumentos, out ModoMedida modo, out string carpeta)
        {
            if (IntentarLeerCarpeta(argumentos, out carpeta))
            {
                modo = ModoMedida.Fotogramas;
                return true;
            }
            if (IntentarLeerCarpetaConsumo(argumentos, out carpeta))
            {
                modo = ModoMedida.Consumo;
                return true;
            }
            modo = ModoMedida.Ninguno;
            carpeta = null;
            return false;
        }

        public static double LeerSegundosConsumo(string[] argumentos)
        {
            if (!IntentarLeerValorArgumento(argumentos, ArgumentoSegundosConsumo, out string texto))
                return SegundosConsumoPorDefecto;
            if (double.TryParse(texto, NumberStyles.Float, CultureInfo.InvariantCulture, out double seg) && seg >= 1.0)
                return seg;
            return SegundosConsumoPorDefecto;
        }

        static bool TieneBandera(string[] argumentos, string bandera)
        {
            if (argumentos == null) return false;
            for (int i = 0; i < argumentos.Length; i++)
                if (string.Equals(argumentos[i], bandera, StringComparison.Ordinal))
                    return true;
            return false;
        }

        static bool IntentarLeerValorArgumento(string[] argumentos, string clave, out string valor)
        {
            valor = null;
            if (argumentos == null) return false;

            string prefijoIgual = clave + "=";
            for (int i = 0; i < argumentos.Length; i++)
            {
                string arg = argumentos[i];
                if (string.IsNullOrWhiteSpace(arg)) continue;

                if (string.Equals(arg, clave, StringComparison.Ordinal))
                {
                    if (i + 1 < argumentos.Length && !string.IsNullOrWhiteSpace(argumentos[i + 1]) && !argumentos[i + 1].StartsWith("-", StringComparison.Ordinal))
                    {
                        valor = argumentos[i + 1].Trim();
                        return true;
                    }
                    return false;
                }

                if (arg.StartsWith(prefijoIgual, StringComparison.Ordinal))
                {
                    string leido = arg.Substring(prefijoIgual.Length).Trim();
                    if (!string.IsNullOrWhiteSpace(leido))
                    {
                        valor = leido;
                        return true;
                    }
                    return false;
                }
            }
            return false;
        }

        /// <summary>Calcula mediana, percentil 95, máximo y media en milisegundos.</summary>
        public static void CalcularEstadisticas(
            double[] muestras, out double mediana, out double p95, out double maximo, out double media)
        {
            if (muestras == null || muestras.Length == 0)
            {
                mediana = p95 = maximo = media = 0.0;
                return;
            }

            var ordenadas = new double[muestras.Length];
            double suma = 0.0;
            for (int i = 0; i < muestras.Length; i++)
            {
                ordenadas[i] = muestras[i];
                suma += muestras[i];
            }
            Array.Sort(ordenadas);

            int n = ordenadas.Length;
            mediana = (n & 1) == 1
                ? ordenadas[n / 2]
                : (ordenadas[n / 2 - 1] + ordenadas[n / 2]) * 0.5;
            int idx95 = Mathf.Clamp((int)Math.Ceiling(0.95 * n) - 1, 0, n - 1);
            p95 = ordenadas[idx95];
            maximo = ordenadas[n - 1];
            media = suma / n;
        }

        /// <summary>
        /// Agrupa fotogramas consecutivos en ventanas de <paramref name="tamanoVentana"/> para amortiguar
        /// ráfagas sin sincronía vertical y calcula media total y media, mediana, p95 y máximo por ventana.
        /// </summary>
        public static void CalcularEstadisticasPorVentanas(
            double[] muestras, int tamanoVentana,
            out double mediaTotal, out double mediaVentanas, out double medianaVentanas,
            out double p95Ventanas, out double maximoVentanas)
        {
            if (muestras == null || muestras.Length == 0)
            {
                mediaTotal = mediaVentanas = medianaVentanas = p95Ventanas = maximoVentanas = 0.0;
                return;
            }

            double sumaTotal = 0.0;
            for (int i = 0; i < muestras.Length; i++) sumaTotal += muestras[i];
            mediaTotal = sumaTotal / muestras.Length;

            int tam = Math.Max(1, tamanoVentana);
            int numVentanas = muestras.Length / tam;
            if (numVentanas <= 0)
            {
                CalcularEstadisticas(muestras, out medianaVentanas, out p95Ventanas, out maximoVentanas, out mediaVentanas);
                return;
            }

            var ventanas = new double[numVentanas];
            for (int v = 0; v < numVentanas; v++)
            {
                double suma = 0.0;
                int inicio = v * tam;
                for (int k = 0; k < tam; k++) suma += muestras[inicio + k];
                ventanas[v] = suma / tam;
            }

            CalcularEstadisticas(ventanas, out medianaVentanas, out p95Ventanas, out maximoVentanas, out mediaVentanas);
        }

        /// <summary>
        /// Conduce el recorrido paso a paso: C# no admite «yield» dentro de un try con catch, y una excepción
        /// suelta en una corrutina dejaría la aplicación abierta para siempre.
        /// </summary>
        IEnumerator Start()
        {
            int codigoSalida = 0;
            var pila = new Stack<IEnumerator>();
            pila.Push(Recorrer());
            while (pila.Count > 0)
            {
                bool sigue;
                try
                {
                    sigue = pila.Peek().MoveNext();
                }
                catch (Exception e)
                {
                    codigoSalida = 1;
                    Debug.LogError("[Port-Semblant] Error en medida automática: " + e);
                    break;
                }

                if (!sigue) pila.Pop();
                else if (pila.Peek().Current is IEnumerator interior) pila.Push(interior);
                else yield return pila.Peek().Current;
            }

            AlmacenamientoDelJuego.Restablecer(borrarTemporal: true);
            OpcionesDelJuego.AplicarPantallaAlSistema = true;
            activo = false;
            modoActivo = ModoMedida.Ninguno;
            Application.Quit(codigoSalida);
        }

        IEnumerator Recorrer()
        {
            bool esConsumo = modoEjecucion == ModoMedida.Consumo;
            if (!AlmacenamientoDelJuego.EstaAislado)
                AlmacenamientoDelJuego.ActivarCarpetaTemporal(esConsumo ? "ps-consumo" : "ps-medir");

            Directory.CreateDirectory(carpetaSalida);
            string rutaTramos = Path.Combine(carpetaSalida, "tramos.jsonl");
            if (esConsumo && File.Exists(rutaTramos)) File.Delete(rutaTramos);

            OpcionesDelJuego.Almacen.RutaPersonalizada = null;
            if (!esConsumo)
            {
                OpcionesDelJuego.AplicarPantallaAlSistema = false;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                Screen.SetResolution(AnchoObjetivo, AltoObjetivo, FullScreenMode.Windowed);
            }

            for (int i = 0; i < 6; i++) yield return null;

            GestorDeMundo gestor = null;
            float espera = 0f;
            while (espera < 20f)
            {
                gestor = FindAnyObjectByType<GestorDeMundo>();
                if (gestor && gestor.Listo) break;
                espera += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!gestor || !gestor.Listo)
                throw new InvalidOperationException("No se inicializó GestorDeMundo durante la medida automática.");

            double tiempoArranqueMs = instanteInicioProcesoTicks > 0
                ? (Stopwatch.GetTimestamp() - instanteInicioProcesoTicks) * 1000.0 / Stopwatch.Frequency
                : 0.0;

            gestor.Progreso.RutaPersonalizada = null;

            var informe = new InformeDeMedidas
            {
                anchoSolicitado = esConsumo ? Screen.width : AnchoObjetivo,
                altoSolicitado = esConsumo ? Screen.height : AltoObjetivo,
                anchoReal = Screen.width,
                altoReal = Screen.height,
                vsync = QualitySettings.vSyncCount,
                fotogramasPorPunto = esConsumo ? 0 : FotogramasMedidos,
                fotogramasPorVentana = TamanoVentana,
                fechaUtc = DateTime.UtcNow.ToString("O"),
                dispositivoGrafico = SystemInfo.graphicsDeviceName,
                procesador = SystemInfo.processorType,
                modo = esConsumo ? "consumo" : "medir",
                targetFrameRate = Application.targetFrameRate,
                frecuenciaPantallaHz = Math.Round(Screen.currentResolution.refreshRateRatio.value, 2),
                nivelCalidad = QualitySettings.names is { Length: > 0 }
                    ? QualitySettings.names[Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, QualitySettings.names.Length - 1)]
                    : string.Empty,
                runInBackground = Application.runInBackground,
                compilacionDesarrollo = Debug.isDebugBuild,
                frameTimingHabilitado = FrameTimingManager.IsFeatureEnabled(),
                segundosPorPunto = esConsumo ? segundosConsumo : 0.0,
                tiempoArranqueMs = Math.Round(tiempoArranqueMs, 1),
                contadoresDisponibles = ListarContadoresRelevantes(),
            };

            bool gcHiloDisponible = ComprobarGcHiloActualDisponible();
            using var sondas = new SondasDeRendimiento(gcHiloDisponible);

            if (esConsumo && incluirMenusEnConsumo && gestor.Menu)
            {
                gestor.Menu.MostrarTitulo();
                MedidaDePunto medidaTitulo = null;
                yield return MedirPuntoConsumo("marco", "Muelle", "titulo", 0.0, sondas, m => medidaTitulo = m);
                informe.puntos.Add(medidaTitulo);
                RegistrarTramoJsonl(rutaTramos, medidaTitulo);
            }

            gestor.Menu?.Cerrar();
            if (gestor.Movimiento) gestor.Movimiento.Bloqueado = true;

            if (esConsumo && incluirMenusEnConsumo && gestor.Menu)
            {
                gestor.Menu.AbrirPausa();
                MedidaDePunto medidaPausa = null;
                yield return MedirPuntoConsumo("marco", "Mercado", "pausa", 0.0, sondas, m => medidaPausa = m);
                informe.puntos.Add(medidaPausa);
                RegistrarTramoJsonl(rutaTramos, medidaPausa);
                gestor.Menu.Cerrar();
                if (gestor.Movimiento) gestor.Movimiento.Bloqueado = true;
            }

            List<DatosDeMundo> ordenados = gestor.Mundos
                .Where(m => m != null)
                .OrderBy(m => m.orden)
                .ToList();

            for (int i = 0; i < ordenados.Count; i++)
            {
                DatosDeMundo mundo = ordenados[i];
                if (mundo.orden == 6)
                {
                    gestor.Progreso.Guardar(gestor.EstadoPartida);
                    var relojCarga = Stopwatch.StartNew();
                    yield return gestor.IrAMundo(mundo.nombreEscena);
                    relojCarga.Stop();
                    gestor.Menu?.Cerrar();
                    if (gestor.Movimiento) gestor.Movimiento.Bloqueado = true;

                    yield return MedirRegreso(gestor, mundo, informe, sondas, esConsumo, rutaTramos, relojCarga.Elapsed.TotalMilliseconds);
                }
                else if (mundo.orden >= 1 && mundo.orden <= 5)
                {
                    double cargaMs = 0.0;
                    if (gestor.MundoActivo != mundo)
                    {
                        var relojCarga = Stopwatch.StartNew();
                        yield return gestor.IrAMundo(mundo.nombreEscena);
                        relojCarga.Stop();
                        cargaMs = relojCarga.Elapsed.TotalMilliseconds;
                    }

                    gestor.Menu?.Cerrar();
                    if (gestor.Movimiento) gestor.Movimiento.Bloqueado = true;

                    yield return MedirMundo(gestor, mundo, informe, sondas, esConsumo, rutaTramos, cargaMs);
                }
            }

            informe.anchoReal = Screen.width;
            informe.altoReal = Screen.height;
            informe.vsync = QualitySettings.vSyncCount;
            informe.targetFrameRate = Application.targetFrameRate;
            informe.runInBackground = Application.runInBackground;

            if (!esConsumo)
                MedirCosteCpuFigura(gestor, informe);

            string nombreArchivo = esConsumo ? "consumo.json" : "medidas.json";
            string rutaJson = Path.Combine(carpetaSalida, nombreArchivo);
            File.WriteAllText(rutaJson, SerializarInformeJson(informe), Utf8SinBom);
            Debug.Log($"[Port-Semblant] {(esConsumo ? "Consumo" : "Medida")} completado ({informe.puntos.Count} puntos) en {rutaJson}.");
        }

        static void MedirCosteCpuFigura(GestorDeMundo gestor, InformeDeMedidas informe)
        {
            FiguraEterea figura = gestor ? gestor.Figura : null;
            if (!figura) return;

            bool habPrevio = figura.enabled;
            var cc = figura.GetComponent<CharacterController>();
            bool ccPrevio = cc && cc.enabled;
            var hilo = figura.GetComponentInChildren<HiloDeTinta>();
            bool hiloPrevio = hilo && hilo.enabled;
            Vector3 posPrev = figura.transform.position;
            Quaternion rotPrev = figura.transform.rotation;

            figura.enabled = false;
            if (cc) cc.enabled = false;
            if (hilo) hilo.enabled = false;

            try
            {
                const int calentamiento = 60;
                const int pasos = 600;
                const float dt = 1f / 60f;
                Vector3 pos = posPrev;
                float yaw = 0f;
                var muestras = new double[pasos];
                var reloj = new Stopwatch();

                for (int i = 0; i < calentamiento + pasos; i++)
                {
                    float t = i * dt;
                    Vector3 dir = new(Mathf.Sin(t * 2.1f), 0f, Mathf.Cos(t * 1.7f));
                    pos = posPrev + dir * 2.5f;
                    yaw = Mathf.Repeat(yaw + 95f * dt, 360f);
                    figura.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

                    if (i < calentamiento)
                    {
                        figura.AvanzarPostura(dt);
                        if (hilo) hilo.Simular(1);
                    }
                    else
                    {
                        reloj.Restart();
                        figura.AvanzarPostura(dt);
                        if (hilo) hilo.Simular(1);
                        reloj.Stop();
                        muestras[i - calentamiento] = reloj.Elapsed.TotalMilliseconds;
                    }
                }

                CalcularEstadisticas(muestras, out double mediana, out double p95, out double maximo, out double media);
                informe.figuraCpuMediaMs = Math.Round(media, 4);
                informe.figuraCpuMedianaMs = Math.Round(mediana, 4);
                informe.figuraCpuP95Ms = Math.Round(p95, 4);
                informe.figuraCpuMaximoMs = Math.Round(maximo, 4);
            }
            finally
            {
                figura.transform.SetPositionAndRotation(posPrev, rotPrev);
                if (cc) cc.enabled = ccPrevio;
                if (hilo) hilo.enabled = hiloPrevio;
                figura.enabled = habPrevio;
            }
        }

        IEnumerator MedirMundo(
            GestorDeMundo gestor, DatosDeMundo mundo, InformeDeMedidas informe,
            SondasDeRendimiento sondas, bool esConsumo, string rutaTramos, double tiempoCargaEscenaMs)
        {
            // 1. Llegada al mundo.
            Vector3 llegada = mundo.orden == 1 ? new Vector3(0f, 0.05f, -56f) : mundo.posicionEntrada;
            MoverFigura(gestor, llegada, Quaternion.identity);
            gestor.Camara?.SalirDeSigno(inmediato: true);
            gestor.Camara?.Actualizar(0f, inmediato: true);
            if (gestor.Figura && gestor.HoraDelDia) gestor.HoraDelDia.AplicarParaZ(gestor.Figura.transform.position.z);

            MedidaDePunto medidaLlegada = null;
            if (esConsumo)
                yield return MedirPuntoConsumo(mundo.idMundo, mundo.nombreEscena, "llegada", tiempoCargaEscenaMs, sondas, m => medidaLlegada = m);
            else
                yield return MedirPunto(mundo.idMundo, mundo.nombreEscena, "llegada", tiempoCargaEscenaMs, sondas, m => medidaLlegada = m);
            informe.puntos.Add(medidaLlegada);
            if (esConsumo) RegistrarTramoJsonl(rutaTramos, medidaLlegada);

            // 2. Signo clave ya con color.
            DatosDeSigno claveDatos = mundo.signos != null ? mundo.signos.FirstOrDefault(s => s && s.esSignoClave) : null;
            SignoEnEscena clave = claveDatos ? gestor.BuscarSignoEnEscena(claveDatos.idSigno) : null;
            if (clave && claveDatos.usos is { Length: > 0 } && claveDatos.formas is { Length: > 0 })
            {
                UsoDato uso = claveDatos.usos[0];
                string forma = claveDatos.formas[0].id;
                clave.AplicarRehecho(forma, uso.idPersona, uso.idPaleta,
                    Array.Empty<(string Primero, string Segundo)>(), inmediato: true);

                bool restaurado = false;
                if (gestor.Gramatica != null && gestor.TryObtenerSignoGramatica(claveDatos.idSigno, out Signo signoGram))
                {
                    Cosa cosa = null;
                    if (!string.IsNullOrWhiteSpace(uso.idCosa) &&
                        gestor.TryObtenerElemento(uso.idCosa, out ElementoDelCuadro ec) && ec is Cosa c)
                        cosa = c;
                    if (gestor.TryObtenerElemento(uso.idPersona, out ElementoDelCuadro ep) && ep is Persona persona)
                        restaurado = gestor.Gramatica.RestaurarRehecho(signoGram, forma, cosa, persona);
                }

                gestor.EstadoPartida.RegistrarManchaDeMundo(mundo.idMundo, mundo.orden, uso.pigmentoFigura);
                if (restaurado)
                {
                    gestor.GuardarProgreso();
                }
                else
                {
                    gestor.EstadoPartida.RegistrarSignoRehecho(new SignoGuardado
                    {
                        idMundo = mundo.idMundo,
                        idSigno = claveDatos.idSigno,
                        forma = forma,
                        idCosa = uso.idCosa,
                        idPersona = uso.idPersona,
                        paleta = uso.idPaleta,
                        esSignoClave = true,
                        paletaColores = uso.paleta,
                    });
                    gestor.Progreso.Guardar(gestor.EstadoPartida);
                }

                if (clave.Encuadrable)
                {
                    MoverFigura(gestor, clave.Encuadrable.CentroActivacionMundo, Quaternion.identity);
                    gestor.Camara?.IntentarEncuadrarSigno(clave.Encuadrable, inmediato: true);
                }
                gestor.Camara?.Actualizar(0f, inmediato: true);
                clave.OcultarMarcasDeElementos();
                HiloDeTinta hiloClave = gestor.Figura ? gestor.Figura.GetComponentInChildren<HiloDeTinta>(true) : null;
                if (hiloClave) hiloClave.AnclaExterna = null;
            }

            MedidaDePunto medidaClave = null;
            if (esConsumo)
                yield return MedirPuntoConsumo(mundo.idMundo, mundo.nombreEscena, "clave", 0.0, sondas, m => medidaClave = m);
            else
                yield return MedirPunto(mundo.idMundo, mundo.nombreEscena, "clave", 0.0, sondas, m => medidaClave = m);
            informe.puntos.Add(medidaClave);
            if (esConsumo) RegistrarTramoJsonl(rutaTramos, medidaClave);

            gestor.Camara?.SalirDeSigno(inmediato: true);
            if (gestor.Movimiento) gestor.Movimiento.Bloqueado = true;
        }

        IEnumerator MedirRegreso(
            GestorDeMundo gestor, DatosDeMundo mundo, InformeDeMedidas informe,
            SondasDeRendimiento sondas, bool esConsumo, string rutaTramos, double tiempoCargaEscenaMs)
        {
            MoverFigura(gestor, mundo.posicionEntrada, Quaternion.Euler(0f, 180f, 0f));
            gestor.Camara?.SalirDeSigno(inmediato: true);
            gestor.Camara?.Actualizar(0f, inmediato: true);

            MedidaDePunto medidaLlegada = null;
            if (esConsumo)
                yield return MedirPuntoConsumo(mundo.idMundo, mundo.nombreEscena, "llegada", tiempoCargaEscenaMs, sondas, m => medidaLlegada = m);
            else
                yield return MedirPunto(mundo.idMundo, mundo.nombreEscena, "llegada", tiempoCargaEscenaMs, sondas, m => medidaLlegada = m);
            informe.puntos.Add(medidaLlegada);
            if (esConsumo) RegistrarTramoJsonl(rutaTramos, medidaLlegada);

            MoverFigura(gestor, new Vector3(0f, 0.05f, 6f), Quaternion.Euler(0f, 180f, 0f));
            gestor.Camara?.Actualizar(0f, inmediato: true);

            MedidaDePunto medidaClave = null;
            if (esConsumo)
                yield return MedirPuntoConsumo(mundo.idMundo, mundo.nombreEscena, "clave", 0.0, sondas, m => medidaClave = m);
            else
                yield return MedirPunto(mundo.idMundo, mundo.nombreEscena, "clave", 0.0, sondas, m => medidaClave = m);
            informe.puntos.Add(medidaClave);
            if (esConsumo) RegistrarTramoJsonl(rutaTramos, medidaClave);
        }

        static readonly WaitForEndOfFrame EsperaFinDeFotograma = new();

        IEnumerator MedirPunto(
            string idMundo, string escena, string punto, double tiempoCargaEscenaMs,
            SondasDeRendimiento sondas, Action<MedidaDePunto> alTerminar)
        {
            for (int i = 0; i < FotogramasEstabilizacion; i++)
            {
                if (sondas.FrameTimingHabilitado) FrameTimingManager.CaptureFrameTimings();
                yield return EsperaFinDeFotograma;
            }

            sondas.Reiniciar(FotogramasMedidos);
            var muestras = new double[FotogramasMedidos];
            long inicioUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            int gcAntes = GC.CollectionCount(0);
            var relojTotal = Stopwatch.StartNew();
            var reloj = Stopwatch.StartNew();
            for (int i = 0; i < FotogramasMedidos; i++)
            {
                sondas.AntesDeFotograma();
                yield return EsperaFinDeFotograma;
                muestras[i] = reloj.Elapsed.TotalMilliseconds;
                reloj.Restart();
                sondas.DespuesDeFotograma();
            }
            relojTotal.Stop();
            int gcDespues = GC.CollectionCount(0);
            long finUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            CalcularEstadisticasPorVentanas(
                muestras, TamanoVentana,
                out double mediaTotal, out double mediaVentanas, out double medianaVentanas,
                out double p95Ventanas, out double maximoVentanas);

            string nombreCaptura = $"{idMundo}_{punto}.png";
            yield return CapturarPantalla(Path.Combine(carpetaSalida, nombreCaptura));

            double durSeg = Math.Max(0.001, relojTotal.Elapsed.TotalSeconds);
            var medida = new MedidaDePunto
            {
                idMundo = idMundo,
                escena = escena,
                punto = punto,
                mediaMs = Math.Round(mediaTotal, 3),
                mediaVentanasMs = Math.Round(mediaVentanas, 3),
                medianaMs = Math.Round(medianaVentanas, 3),
                p95Ms = Math.Round(p95Ventanas, 3),
                maximoMs = Math.Round(maximoVentanas, 3),
                captura = nombreCaptura,
                inicioUtcMs = inicioUtcMs,
                finUtcMs = finUtcMs,
                duracionSeg = Math.Round(durSeg, 3),
                fotogramasMedidos = FotogramasMedidos,
                fpsReales = Math.Round(FotogramasMedidos / durSeg, 2),
                tiempoCargaEscenaMs = Math.Round(tiempoCargaEscenaMs, 1),
                recoleccionesGc = Math.Max(0, gcDespues - gcAntes),
            };
            sondas.VolcarEn(medida);

            // En Metal sin sincronía vertical (vSync=0) las colas solapadas inflan FrameTimingManager.gpuFrameTime
            // (20 a 55 ms aparentes a 180+ fps). Una sonda breve con vSync=1 drena la cola y da el tiempo real de GPU.
            if (sondas.FrameTimingHabilitado)
                yield return MedirSondaGpuSincronizada(sondas, medida);

            alTerminar?.Invoke(medida);
        }

        IEnumerator MedirSondaGpuSincronizada(SondasDeRendimiento sondas, MedidaDePunto medida)
        {
            int vsyncPrevio = QualitySettings.vSyncCount;
            int targetPrevio = Application.targetFrameRate;
            try
            {
                QualitySettings.vSyncCount = 1;
                Application.targetFrameRate = -1;
                for (int i = 0; i < FotogramasDrenajeGpu; i++)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    yield return EsperaFinDeFotograma;
                }

                sondas.ReiniciarSondaGpu(FotogramasSondaGpu);
                for (int i = 0; i < FotogramasSondaGpu; i++)
                {
                    yield return EsperaFinDeFotograma;
                    sondas.LeerSoloGpu();
                }
                medida.gpuMs = sondas.ConstruirMetricaGpuSincronizada();
            }
            finally
            {
                QualitySettings.vSyncCount = vsyncPrevio;
                Application.targetFrameRate = targetPrevio;
            }
        }

        IEnumerator MedirPuntoConsumo(
            string idMundo, string escena, string punto, double tiempoCargaEscenaMs,
            SondasDeRendimiento sondas, Action<MedidaDePunto> alTerminar)
        {
            var relojEstab = Stopwatch.StartNew();
            int fotogramasEstab = 0;
            while (relojEstab.Elapsed.TotalSeconds < SegundosEstabilizacionConsumo || fotogramasEstab < 30)
            {
                if (sondas.FrameTimingHabilitado) FrameTimingManager.CaptureFrameTimings();
                yield return EsperaFinDeFotograma;
                fotogramasEstab++;
                if (relojEstab.Elapsed.TotalSeconds >= 4.0) break;
            }

            int capacidadInicial = Math.Max(512, (int)Math.Ceiling(segundosConsumo * 200.0));
            sondas.Reiniciar(capacidadInicial);
            var muestras = new double[capacidadInicial];
            int cont = 0;

            long inicioUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            int gcAntes = GC.CollectionCount(0);
            var relojTotal = Stopwatch.StartNew();
            var reloj = Stopwatch.StartNew();

            while (relojTotal.Elapsed.TotalSeconds < segundosConsumo)
            {
                sondas.AntesDeFotograma();
                yield return EsperaFinDeFotograma;
                double ms = reloj.Elapsed.TotalMilliseconds;
                reloj.Restart();
                if (cont >= muestras.Length)
                    Array.Resize(ref muestras, muestras.Length * 2);
                muestras[cont++] = ms;
                sondas.DespuesDeFotograma();
            }

            relojTotal.Stop();
            int gcDespues = GC.CollectionCount(0);
            long finUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var muestrasFinales = new double[cont];
            Array.Copy(muestras, muestrasFinales, cont);
            CalcularEstadisticasPorVentanas(
                muestrasFinales, TamanoVentana,
                out double mediaTotal, out double mediaVentanas, out double medianaVentanas,
                out double p95Ventanas, out double maximoVentanas);

            double durSeg = Math.Max(0.001, relojTotal.Elapsed.TotalSeconds);
            var medida = new MedidaDePunto
            {
                idMundo = idMundo,
                escena = escena,
                punto = punto,
                mediaMs = Math.Round(mediaTotal, 3),
                mediaVentanasMs = Math.Round(mediaVentanas, 3),
                medianaMs = Math.Round(medianaVentanas, 3),
                p95Ms = Math.Round(p95Ventanas, 3),
                maximoMs = Math.Round(maximoVentanas, 3),
                captura = string.Empty,
                inicioUtcMs = inicioUtcMs,
                finUtcMs = finUtcMs,
                duracionSeg = Math.Round(durSeg, 3),
                fotogramasMedidos = cont,
                fpsReales = Math.Round(cont / durSeg, 2),
                tiempoCargaEscenaMs = Math.Round(tiempoCargaEscenaMs, 1),
                recoleccionesGc = Math.Max(0, gcDespues - gcAntes),
            };
            sondas.VolcarEn(medida);
            alTerminar?.Invoke(medida);
        }

        static void RegistrarTramoJsonl(string rutaTramos, MedidaDePunto m)
        {
            if (string.IsNullOrEmpty(rutaTramos) || m == null) return;
            var sb = new StringBuilder(256);
            sb.Append('{');
            EscribirPropString(sb, "idMundo", m.idMundo, false);
            EscribirPropString(sb, "escena", m.escena, true);
            EscribirPropString(sb, "punto", m.punto, true);
            EscribirPropLong(sb, "inicioUtcMs", m.inicioUtcMs, true);
            EscribirPropLong(sb, "finUtcMs", m.finUtcMs, true);
            EscribirPropDouble(sb, "duracionSeg", m.duracionSeg, true);
            EscribirPropInt(sb, "fotogramasMedidos", m.fotogramasMedidos, true);
            EscribirPropDouble(sb, "fpsReales", m.fpsReales, true);
            sb.Append("}\n");
            File.AppendAllText(rutaTramos, sb.ToString(), Utf8SinBom);
        }

        static IEnumerator CapturarPantalla(string rutaPng)
        {
            yield return EsperaFinDeFotograma;
            int ancho = Mathf.Max(1, Screen.width);
            int alto = Mathf.Max(1, Screen.height);
            var tex = new Texture2D(ancho, alto, TextureFormat.RGB24, mipChain: false);
            try
            {
                tex.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
                tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
                byte[] png = ImageConversion.EncodeToPNG(tex);
                File.WriteAllBytes(rutaPng, png);
            }
            finally
            {
                Destroy(tex);
            }
        }

        static void MoverFigura(GestorDeMundo gestor, Vector3 posicion, Quaternion rotacion)
        {
            if (!gestor || !gestor.Figura) return;
            var cc = gestor.Figura.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            gestor.Figura.transform.SetPositionAndRotation(posicion, rotacion);
            if (cc) cc.enabled = true;
            Physics.SyncTransforms();
        }

        static bool ComprobarGcHiloActualDisponible()
        {
            try
            {
                long antes = GC.GetAllocatedBytesForCurrentThread();
                byte[] prueba = new byte[512];
                GC.KeepAlive(prueba);
                long despues = GC.GetAllocatedBytesForCurrentThread();
                return (despues - antes) >= 512;
            }
            catch
            {
                return false;
            }
        }

        static List<string> ListarContadoresRelevantes()
        {
            var resultado = new List<string>();
            try
            {
                var manejadores = new List<ProfilerRecorderHandle>(128);
                ProfilerRecorderHandle.GetAvailable(manejadores);
                for (int i = 0; i < manejadores.Count; i++)
                {
                    ProfilerRecorderDescription desc = ProfilerRecorderHandle.GetDescription(manejadores[i]);
                    string cat = desc.Category.Name;
                    if (cat == "Render" || cat == "Memory" || cat == "Internal" || cat == "Scripts")
                        resultado.Add(cat + "/" + desc.Name);
                }
                resultado.Sort(StringComparer.Ordinal);
            }
            catch
            {
                // Si la plataforma no expone el catálogo, se deja vacío sin fallar.
            }
            return resultado;
        }

        sealed class SondasDeRendimiento : IDisposable
        {
            const double BytesAMb = 1.0 / (1024.0 * 1024.0);
            const double NsAMs = 1e-6;

            public readonly bool FrameTimingHabilitado;
            readonly bool gcHiloDisponible;

            ProfilerRecorder recMainThread;
            ProfilerRecorder recCpuTotal;
            ProfilerRecorder recCpuMain;
            ProfilerRecorder recCpuRender;
            ProfilerRecorder recGpuFrameTime;
            ProfilerRecorder recFrameTimeGpu;
            ProfilerRecorder recBatches;
            ProfilerRecorder recSetPass;
            ProfilerRecorder recDrawCalls;
            ProfilerRecorder recTriangles;
            ProfilerRecorder recVertices;
            ProfilerRecorder recShadowCasters;
            ProfilerRecorder recTotalUsedMem;
            ProfilerRecorder recTotalReservedMem;
            ProfilerRecorder recVideoUsedMem;
            ProfilerRecorder recRenderTexBytes;
            ProfilerRecorder recUsedBuffersBytes;
            ProfilerRecorder recAppResidentMem;
            ProfilerRecorder recAudioUsedMem;
            ProfilerRecorder recGcUsedMem;
            ProfilerRecorder recGcAllocFrame;
            ProfilerRecorder recGcAllocCount;

            readonly FrameTiming[] frameTimings = new FrameTiming[8];
            ulong ultimoTimestampCpu;
            ulong ultimoTimestampGpu;
            long bytesGcInicioFotograma;
            long ultimoGcUsadoBytes;
            int ultimoGcCount;

            double[] cpuMs, cpuMainMs, cpuRenderMs, gpuMs;
            int nCpu, nCpuMain, nCpuRender, nGpu;
            double[] lotes, setPass, drawCalls, triangulos, verticesArr, sombrasArr;
            int nLotes, nSetPass, nDrawCalls, nTriangulos, nVertices, nSombras;
            double[] memTotalMb, memResMb, memGfxMb, memResidenteMb, memAudioMb, memGcMb, texRenderMb, bufGfxMb;
            int nMemTotal, nMemRes, nMemGfx, nMemResidente, nMemAudio, nMemGc, nTexRender, nBufGfx;
            double[] basuraBytes, crecGcBytes, asigGcCuenta;
            int nBasura, nCrecGc, nAsigGc;

            string fuenteCpu, fuenteCpuMain, fuenteCpuRender, fuenteGpu;
            string fuenteMemTotal, fuenteMemRes, fuenteMemGfx, fuenteMemGc, fuenteBasura;

            public SondasDeRendimiento(bool gcHiloDisp)
            {
                FrameTimingHabilitado = FrameTimingManager.IsFeatureEnabled();
                gcHiloDisponible = gcHiloDisp;

                recMainThread = IniciarSiExiste(ProfilerCategory.Internal, "Main Thread");
                recCpuTotal = IniciarSiExiste(ProfilerCategory.Render, "CPU Total Frame Time");
                recCpuMain = IniciarSiExiste(ProfilerCategory.Render, "CPU Main Thread Frame Time");
                recCpuRender = IniciarSiExiste(ProfilerCategory.Render, "CPU Render Thread Frame Time");
                recGpuFrameTime = IniciarSiExiste(ProfilerCategory.Render, "GPU Frame Time");
                recFrameTimeGpu = IniciarSiExiste(ProfilerCategory.Render, "FrameTime.GPU");
                recBatches = IniciarSiExiste(ProfilerCategory.Render, "Batches Count");
                recSetPass = IniciarSiExiste(ProfilerCategory.Render, "SetPass Calls Count");
                recDrawCalls = IniciarSiExiste(ProfilerCategory.Render, "Draw Calls Count");
                recTriangles = IniciarSiExiste(ProfilerCategory.Render, "Triangles Count");
                recVertices = IniciarSiExiste(ProfilerCategory.Render, "Vertices Count");
                recShadowCasters = IniciarSiExiste(ProfilerCategory.Render, "Shadow Casters Count");
                recTotalUsedMem = IniciarSiExiste(ProfilerCategory.Memory, "Total Used Memory");
                recTotalReservedMem = IniciarSiExiste(ProfilerCategory.Memory, "Total Reserved Memory");
                recVideoUsedMem = IniciarSiExiste(ProfilerCategory.Memory, "Video Used Memory");
                recRenderTexBytes = IniciarSiExiste(ProfilerCategory.Render, "Render Textures Bytes");
                recUsedBuffersBytes = IniciarSiExiste(ProfilerCategory.Render, "Used Buffers Bytes");
                recAppResidentMem = IniciarSiExiste(ProfilerCategory.Memory, "App Resident Memory");
                recAudioUsedMem = IniciarSiExiste(ProfilerCategory.Memory, "Audio Used Memory");
                recGcUsedMem = IniciarSiExiste(ProfilerCategory.Memory, "GC Used Memory");
                recGcAllocFrame = IniciarSiExiste(ProfilerCategory.Memory, "GC Allocated In Frame");
                recGcAllocCount = IniciarSiExiste(ProfilerCategory.Memory, "GC Allocation In Frame Count");

                Reiniciar(FotogramasMedidos);
            }

            static ProfilerRecorder IniciarSiExiste(ProfilerCategory categoria, string nombre)
            {
                try
                {
                    return ProfilerRecorder.StartNew(categoria, nombre, 2);
                }
                catch
                {
                    return default;
                }
            }

            static double AUnidadMs(ProfilerRecorder r, long valor) =>
                r.UnitType == ProfilerMarkerDataUnit.TimeNanoseconds ? valor * NsAMs : valor * NsAMs;

            public void Reiniciar(int capacidad)
            {
                int cap = Math.Max(64, capacidad);
                if (cpuMs == null || cpuMs.Length < cap)
                {
                    cpuMs = new double[cap];
                    cpuMainMs = new double[cap];
                    cpuRenderMs = new double[cap];
                    gpuMs = new double[cap];
                    lotes = new double[cap];
                    setPass = new double[cap];
                    drawCalls = new double[cap];
                    triangulos = new double[cap];
                    verticesArr = new double[cap];
                    sombrasArr = new double[cap];
                    memTotalMb = new double[cap];
                    memResMb = new double[cap];
                    memGfxMb = new double[cap];
                    memResidenteMb = new double[cap];
                    memAudioMb = new double[cap];
                    memGcMb = new double[cap];
                    texRenderMb = new double[cap];
                    bufGfxMb = new double[cap];
                    basuraBytes = new double[cap];
                    crecGcBytes = new double[cap];
                    asigGcCuenta = new double[cap];
                }

                nCpu = nCpuMain = nCpuRender = nGpu = 0;
                nLotes = nSetPass = nDrawCalls = nTriangulos = nVertices = nSombras = 0;
                nMemTotal = nMemRes = nMemGfx = nMemResidente = nMemAudio = nMemGc = nTexRender = nBufGfx = 0;
                nBasura = nCrecGc = nAsigGc = 0;
                ultimoTimestampCpu = 0;
                ultimoTimestampGpu = 0;
                if (FrameTimingHabilitado)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    uint prev = FrameTimingManager.GetLatestTimings((uint)frameTimings.Length, frameTimings);
                    for (int k = 0; k < prev; k++)
                    {
                        ulong marca = frameTimings[k].cpuTimeFrameComplete != 0 ? frameTimings[k].cpuTimeFrameComplete : frameTimings[k].cpuTimePresentCalled;
                        if (marca > ultimoTimestampCpu) ultimoTimestampCpu = marca;
                        if (frameTimings[k].gpuFrameTime > 0.0 && marca > ultimoTimestampGpu) ultimoTimestampGpu = marca;
                    }
                }
                ultimoGcUsadoBytes = -1;
                ultimoGcCount = GC.CollectionCount(0);

                fuenteCpu = FrameTimingHabilitado ? "FrameTimingManager.cpuFrameTime" : "ProfilerRecorder(Internal/Main Thread)";
                fuenteCpuMain = FrameTimingHabilitado ? "FrameTimingManager.cpuMainThreadFrameTime" : "ProfilerRecorder(Internal/Main Thread)";
                fuenteCpuRender = FrameTimingHabilitado ? "FrameTimingManager.cpuRenderThreadFrameTime" : "ProfilerRecorder(Render/CPU Render Thread Frame Time)";
                fuenteGpu = FrameTimingHabilitado ? "FrameTimingManager.gpuFrameTime" : "ProfilerRecorder(Render/GPU Frame Time)";
                fuenteMemTotal = recTotalUsedMem.Valid ? "ProfilerRecorder(Memory/Total Used Memory)" : "Profiler.GetTotalAllocatedMemoryLong";
                fuenteMemRes = recTotalReservedMem.Valid ? "ProfilerRecorder(Memory/Total Reserved Memory)" : "Profiler.GetTotalReservedMemoryLong";
                fuenteMemGfx = recVideoUsedMem.Valid
                    ? "ProfilerRecorder(Memory/Video Used Memory)"
                    : "Profiler.GetAllocatedMemoryForGraphicsDriver";
                fuenteMemGc = recGcUsedMem.Valid ? "ProfilerRecorder(Memory/GC Used Memory)" : "Profiler.GetMonoUsedSizeLong";
                fuenteBasura = recGcAllocFrame.Valid
                    ? "ProfilerRecorder(Memory/GC Allocated In Frame)"
                    : (gcHiloDisponible ? "GC.GetAllocatedBytesForCurrentThread" : "ProfilerRecorder(Memory/GC Allocated In Frame)");
            }

            public void ReiniciarSondaGpu(int capacidad)
            {
                int cap = Math.Max(64, capacidad);
                if (gpuMs == null || gpuMs.Length < cap) gpuMs = new double[cap];
                nGpu = 0;
                ultimoTimestampGpu = 0;
                if (FrameTimingHabilitado)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    uint prev = FrameTimingManager.GetLatestTimings((uint)frameTimings.Length, frameTimings);
                    for (int k = 0; k < prev; k++)
                    {
                        ulong marca = frameTimings[k].cpuTimeFrameComplete != 0 ? frameTimings[k].cpuTimeFrameComplete : frameTimings[k].cpuTimePresentCalled;
                        if (frameTimings[k].gpuFrameTime > 0.0 && marca > ultimoTimestampGpu) ultimoTimestampGpu = marca;
                    }
                }
            }

            public void LeerSoloGpu()
            {
                if (!FrameTimingHabilitado) return;
                FrameTimingManager.CaptureFrameTimings();
                uint obtenidas = FrameTimingManager.GetLatestTimings((uint)frameTimings.Length, frameTimings);
                for (int k = (int)obtenidas - 1; k >= 0; k--)
                {
                    FrameTiming ft = frameTimings[k];
                    ulong marca = ft.cpuTimeFrameComplete != 0 ? ft.cpuTimeFrameComplete : ft.cpuTimePresentCalled;
                    bool nuevaGpu = marca == 0 || marca > ultimoTimestampGpu;
                    if (nuevaGpu && ft.gpuFrameTime > 0.0)
                    {
                        if (marca != 0) ultimoTimestampGpu = marca;
                        Agregar(ref gpuMs, ref nGpu, ft.gpuFrameTime);
                    }
                }
            }

            public MetricaDeMedida ConstruirMetricaGpuSincronizada() => nGpu > 0
                ? MetricaDeMedida.DesdeMuestras("FrameTimingManager.gpuFrameTime (sonda vSync=1)", "ms", gpuMs, nGpu, 3)
                : MetricaDeMedida.NoDisponible("FrameTimingManager.gpuFrameTime (sonda vSync=1)", "ms",
                    "FrameTimingManager no devolvió muestras válidas de GPU (> 0) en la sonda sincronizada.");

            public void AntesDeFotograma()
            {
                if (!recGcAllocFrame.Valid && gcHiloDisponible)
                    bytesGcInicioFotograma = GC.GetAllocatedBytesForCurrentThread();
            }

            public void DespuesDeFotograma()
            {
                bool cpuLeido = false, cpuMainLeido = false, cpuRenderLeido = false, gpuLeido = false;

                if (FrameTimingHabilitado)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    uint obtenidas = FrameTimingManager.GetLatestTimings((uint)frameTimings.Length, frameTimings);
                    for (int k = (int)obtenidas - 1; k >= 0; k--)
                    {
                        FrameTiming ft = frameTimings[k];
                        ulong marca = ft.cpuTimeFrameComplete != 0 ? ft.cpuTimeFrameComplete : ft.cpuTimePresentCalled;
                        bool nuevaCpu = marca == 0 || marca > ultimoTimestampCpu;
                        if (nuevaCpu && (ft.cpuFrameTime > 0.0 || ft.cpuMainThreadFrameTime > 0.0 || ft.cpuRenderThreadFrameTime > 0.0))
                        {
                            if (marca != 0) ultimoTimestampCpu = marca;
                            if (ft.cpuFrameTime > 0.0) { Agregar(ref cpuMs, ref nCpu, ft.cpuFrameTime); cpuLeido = true; }
                            if (ft.cpuMainThreadFrameTime > 0.0) { Agregar(ref cpuMainMs, ref nCpuMain, ft.cpuMainThreadFrameTime); cpuMainLeido = true; }
                            if (ft.cpuRenderThreadFrameTime > 0.0) { Agregar(ref cpuRenderMs, ref nCpuRender, ft.cpuRenderThreadFrameTime); cpuRenderLeido = true; }
                        }
                        bool nuevaGpu = marca == 0 || marca > ultimoTimestampGpu;
                        if (nuevaGpu && ft.gpuFrameTime > 0.0)
                        {
                            if (marca != 0) ultimoTimestampGpu = marca;
                            fuenteGpu = "FrameTimingManager.gpuFrameTime";
                            Agregar(ref gpuMs, ref nGpu, ft.gpuFrameTime);
                            gpuLeido = true;
                        }
                    }
                }

                if (!cpuLeido)
                {
                    if (recCpuTotal.Valid && recCpuTotal.Count > 0 && recCpuTotal.LastValue > 0)
                    {
                        fuenteCpu = "ProfilerRecorder(Render/CPU Total Frame Time)";
                        Agregar(ref cpuMs, ref nCpu, AUnidadMs(recCpuTotal, recCpuTotal.LastValue));
                    }
                    else if (recMainThread.Valid && recMainThread.Count > 0 && recMainThread.LastValue > 0)
                    {
                        fuenteCpu = "ProfilerRecorder(Internal/Main Thread)";
                        Agregar(ref cpuMs, ref nCpu, AUnidadMs(recMainThread, recMainThread.LastValue));
                    }
                }
                if (!cpuMainLeido)
                {
                    if (recCpuMain.Valid && recCpuMain.Count > 0 && recCpuMain.LastValue > 0)
                    {
                        fuenteCpuMain = "ProfilerRecorder(Render/CPU Main Thread Frame Time)";
                        Agregar(ref cpuMainMs, ref nCpuMain, AUnidadMs(recCpuMain, recCpuMain.LastValue));
                    }
                    else if (recMainThread.Valid && recMainThread.Count > 0 && recMainThread.LastValue > 0)
                    {
                        fuenteCpuMain = "ProfilerRecorder(Internal/Main Thread)";
                        Agregar(ref cpuMainMs, ref nCpuMain, AUnidadMs(recMainThread, recMainThread.LastValue));
                    }
                }
                if (!cpuRenderLeido && recCpuRender.Valid && recCpuRender.Count > 0 && recCpuRender.LastValue > 0)
                {
                    fuenteCpuRender = "ProfilerRecorder(Render/CPU Render Thread Frame Time)";
                    Agregar(ref cpuRenderMs, ref nCpuRender, AUnidadMs(recCpuRender, recCpuRender.LastValue));
                }
                if (!gpuLeido)
                {
                    if (recGpuFrameTime.Valid && recGpuFrameTime.Count > 0 && recGpuFrameTime.LastValue > 0)
                    {
                        fuenteGpu = "ProfilerRecorder(Render/GPU Frame Time)";
                        Agregar(ref gpuMs, ref nGpu, AUnidadMs(recGpuFrameTime, recGpuFrameTime.LastValue));
                    }
                    else if (recFrameTimeGpu.Valid && recFrameTimeGpu.Count > 0 && recFrameTimeGpu.LastValue > 0)
                    {
                        fuenteGpu = "ProfilerRecorder(Render/FrameTime.GPU)";
                        Agregar(ref gpuMs, ref nGpu, AUnidadMs(recFrameTimeGpu, recFrameTimeGpu.LastValue));
                    }
                }

                if (recBatches.Valid && recBatches.Count > 0) Agregar(ref lotes, ref nLotes, recBatches.LastValue);
                if (recSetPass.Valid && recSetPass.Count > 0) Agregar(ref setPass, ref nSetPass, recSetPass.LastValue);
                if (recDrawCalls.Valid && recDrawCalls.Count > 0) Agregar(ref drawCalls, ref nDrawCalls, recDrawCalls.LastValue);
                if (recTriangles.Valid && recTriangles.Count > 0) Agregar(ref triangulos, ref nTriangulos, recTriangles.LastValue);
                if (recVertices.Valid && recVertices.Count > 0) Agregar(ref verticesArr, ref nVertices, recVertices.LastValue);
                if (recShadowCasters.Valid && recShadowCasters.Count > 0) Agregar(ref sombrasArr, ref nSombras, recShadowCasters.LastValue);

                if (recTotalUsedMem.Valid && recTotalUsedMem.Count > 0)
                {
                    Agregar(ref memTotalMb, ref nMemTotal, recTotalUsedMem.LastValue * BytesAMb);
                }
                else
                {
                    long v = Profiler.GetTotalAllocatedMemoryLong();
                    if (v > 0) Agregar(ref memTotalMb, ref nMemTotal, v * BytesAMb);
                }

                if (recTotalReservedMem.Valid && recTotalReservedMem.Count > 0)
                {
                    Agregar(ref memResMb, ref nMemRes, recTotalReservedMem.LastValue * BytesAMb);
                }
                else
                {
                    long v = Profiler.GetTotalReservedMemoryLong();
                    if (v > 0) Agregar(ref memResMb, ref nMemRes, v * BytesAMb);
                }

                if (recVideoUsedMem.Valid && recVideoUsedMem.Count > 0 && recVideoUsedMem.LastValue > 0)
                {
                    fuenteMemGfx = "ProfilerRecorder(Memory/Video Used Memory)";
                    Agregar(ref memGfxMb, ref nMemGfx, recVideoUsedMem.LastValue * BytesAMb);
                }
                else
                {
                    long v = Profiler.GetAllocatedMemoryForGraphicsDriver();
                    if (v > 0)
                    {
                        fuenteMemGfx = "Profiler.GetAllocatedMemoryForGraphicsDriver";
                        Agregar(ref memGfxMb, ref nMemGfx, v * BytesAMb);
                    }
                }

                if (recRenderTexBytes.Valid && recRenderTexBytes.Count > 0 && recRenderTexBytes.LastValue > 0)
                    Agregar(ref texRenderMb, ref nTexRender, recRenderTexBytes.LastValue * BytesAMb);
                if (recUsedBuffersBytes.Valid && recUsedBuffersBytes.Count > 0 && recUsedBuffersBytes.LastValue > 0)
                    Agregar(ref bufGfxMb, ref nBufGfx, recUsedBuffersBytes.LastValue * BytesAMb);
                if (recAppResidentMem.Valid && recAppResidentMem.Count > 0 && recAppResidentMem.LastValue > 0)
                    Agregar(ref memResidenteMb, ref nMemResidente, recAppResidentMem.LastValue * BytesAMb);
                if (recAudioUsedMem.Valid && recAudioUsedMem.Count > 0 && recAudioUsedMem.LastValue > 0)
                    Agregar(ref memAudioMb, ref nMemAudio, recAudioUsedMem.LastValue * BytesAMb);

                long gcActualBytes = -1;
                if (recGcUsedMem.Valid && recGcUsedMem.Count > 0)
                {
                    gcActualBytes = recGcUsedMem.LastValue;
                    Agregar(ref memGcMb, ref nMemGc, gcActualBytes * BytesAMb);
                }
                else
                {
                    long v = Profiler.GetMonoUsedSizeLong();
                    if (v > 0)
                    {
                        gcActualBytes = v;
                        Agregar(ref memGcMb, ref nMemGc, v * BytesAMb);
                    }
                }

                int gcCountAhora = GC.CollectionCount(0);
                if (gcActualBytes >= 0)
                {
                    if (ultimoGcUsadoBytes >= 0 && gcCountAhora == ultimoGcCount)
                    {
                        long deltaGc = gcActualBytes - ultimoGcUsadoBytes;
                        if (deltaGc >= 0) Agregar(ref crecGcBytes, ref nCrecGc, deltaGc);
                    }
                    ultimoGcUsadoBytes = gcActualBytes;
                    ultimoGcCount = gcCountAhora;
                }

                if (recGcAllocFrame.Valid && recGcAllocFrame.Count > 0)
                {
                    Agregar(ref basuraBytes, ref nBasura, recGcAllocFrame.LastValue);
                }
                else if (gcHiloDisponible)
                {
                    long delta = GC.GetAllocatedBytesForCurrentThread() - bytesGcInicioFotograma;
                    if (delta >= 0) Agregar(ref basuraBytes, ref nBasura, delta);
                }

                if (recGcAllocCount.Valid && recGcAllocCount.Count > 0)
                    Agregar(ref asigGcCuenta, ref nAsigGc, recGcAllocCount.LastValue);
            }

            public void VolcarEn(MedidaDePunto m)
            {
                string motivoFt = FrameTimingHabilitado
                    ? "FrameTimingManager no devolvió muestras válidas mayores que cero."
                    : "FrameTimingManager desactivado (enableFrameTimingStats=0) y Render/GPU Frame Time devolvió 0 en compilación normal.";
                string motivoProfiler = "Contador ProfilerRecorder no disponible en compilación normal (no desarrollo).";

                m.cpuMs = nCpu > 0
                    ? MetricaDeMedida.DesdeMuestras(fuenteCpu, "ms", cpuMs, nCpu, 3)
                    : MetricaDeMedida.NoDisponible(fuenteCpu, "ms", motivoProfiler);
                m.cpuHiloPrincipalMs = nCpuMain > 0
                    ? MetricaDeMedida.DesdeMuestras(fuenteCpuMain, "ms", cpuMainMs, nCpuMain, 3)
                    : MetricaDeMedida.NoDisponible(fuenteCpuMain, "ms", motivoProfiler);
                m.cpuHiloRenderMs = nCpuRender > 0
                    ? MetricaDeMedida.DesdeMuestras(fuenteCpuRender, "ms", cpuRenderMs, nCpuRender, 3)
                    : MetricaDeMedida.NoDisponible(fuenteCpuRender, "ms", FrameTimingHabilitado ? motivoFt : "Sin muestras > 0 de hilo de render en compilación normal (enableFrameTimingStats=0).");
                m.gpuMs = nGpu > 0
                    ? MetricaDeMedida.DesdeMuestras(fuenteGpu, "ms", gpuMs, nGpu, 3)
                    : MetricaDeMedida.NoDisponible(fuenteGpu, "ms", motivoFt);

                m.lotes = nLotes > 0
                    ? MetricaDeMedida.DesdeMuestras("ProfilerRecorder(Render/Batches Count)", "cuenta", lotes, nLotes, 1)
                    : MetricaDeMedida.NoDisponible("ProfilerRecorder(Render/Batches Count)", "cuenta", motivoProfiler);
                m.setPass = nSetPass > 0
                    ? MetricaDeMedida.DesdeMuestras("ProfilerRecorder(Render/SetPass Calls Count)", "cuenta", setPass, nSetPass, 1)
                    : MetricaDeMedida.NoDisponible("ProfilerRecorder(Render/SetPass Calls Count)", "cuenta", motivoProfiler);
                m.drawCalls = nDrawCalls > 0
                    ? MetricaDeMedida.DesdeMuestras("ProfilerRecorder(Render/Draw Calls Count)", "cuenta", drawCalls, nDrawCalls, 1)
                    : MetricaDeMedida.NoDisponible("ProfilerRecorder(Render/Draw Calls Count)", "cuenta", motivoProfiler);
                m.triangulos = nTriangulos > 0
                    ? MetricaDeMedida.DesdeMuestras("ProfilerRecorder(Render/Triangles Count)", "cuenta", triangulos, nTriangulos, 1)
                    : MetricaDeMedida.NoDisponible("ProfilerRecorder(Render/Triangles Count)", "cuenta", motivoProfiler);
                m.vertices = nVertices > 0
                    ? MetricaDeMedida.DesdeMuestras("ProfilerRecorder(Render/Vertices Count)", "cuenta", verticesArr, nVertices, 1)
                    : MetricaDeMedida.NoDisponible("ProfilerRecorder(Render/Vertices Count)", "cuenta", motivoProfiler);
                m.sombrasProyectores = nSombras > 0
                    ? MetricaDeMedida.DesdeMuestras("ProfilerRecorder(Render/Shadow Casters Count)", "cuenta", sombrasArr, nSombras, 1)
                    : MetricaDeMedida.NoDisponible("ProfilerRecorder(Render/Shadow Casters Count)", "cuenta", motivoProfiler);

                m.memoriaTotalMb = nMemTotal > 0
                    ? MetricaDeMedida.DesdeMuestras(fuenteMemTotal, "MB", memTotalMb, nMemTotal, 2)
                    : MetricaDeMedida.NoDisponible(fuenteMemTotal, "MB", motivoProfiler);
                m.memoriaReservadaMb = nMemRes > 0
                    ? MetricaDeMedida.DesdeMuestras(fuenteMemRes, "MB", memResMb, nMemRes, 2)
                    : MetricaDeMedida.NoDisponible(fuenteMemRes, "MB", motivoProfiler);
                m.memoriaGraficaMb = nMemGfx > 0
                    ? MetricaDeMedida.DesdeMuestras(fuenteMemGfx, "MB", memGfxMb, nMemGfx, 2)
                    : MetricaDeMedida.NoDisponible(fuenteMemGfx, "MB", "Memory/Video Used Memory y Profiler.GetAllocatedMemoryForGraphicsDriver devuelven 0 en compilación normal sobre Metal; consultar texturasRenderMb y buferesGraficosMb.");
                m.memoriaResidenteMb = nMemResidente > 0
                    ? MetricaDeMedida.DesdeMuestras("ProfilerRecorder(Memory/App Resident Memory)", "MB", memResidenteMb, nMemResidente, 2)
                    : MetricaDeMedida.NoDisponible("ProfilerRecorder(Memory/App Resident Memory)", "MB", motivoProfiler);
                m.memoriaAudioMb = nMemAudio > 0
                    ? MetricaDeMedida.DesdeMuestras("ProfilerRecorder(Memory/Audio Used Memory)", "MB", memAudioMb, nMemAudio, 2)
                    : MetricaDeMedida.NoDisponible("ProfilerRecorder(Memory/Audio Used Memory)", "MB", "Memory/Audio Used Memory devuelve 0 en compilación normal.");
                m.memoriaGcUsadaMb = nMemGc > 0
                    ? MetricaDeMedida.DesdeMuestras(fuenteMemGc, "MB", memGcMb, nMemGc, 2)
                    : MetricaDeMedida.NoDisponible(fuenteMemGc, "MB", motivoProfiler);
                m.texturasRenderMb = nTexRender > 0
                    ? MetricaDeMedida.DesdeMuestras("ProfilerRecorder(Render/Render Textures Bytes)", "MB", texRenderMb, nTexRender, 2)
                    : MetricaDeMedida.NoDisponible("ProfilerRecorder(Render/Render Textures Bytes)", "MB", motivoProfiler);
                m.buferesGraficosMb = nBufGfx > 0
                    ? MetricaDeMedida.DesdeMuestras("ProfilerRecorder(Render/Used Buffers Bytes)", "MB", bufGfxMb, nBufGfx, 2)
                    : MetricaDeMedida.NoDisponible("ProfilerRecorder(Render/Used Buffers Bytes)", "MB", motivoProfiler);

                m.basuraPorFotogramaBytes = nBasura > 0
                    ? MetricaDeMedida.DesdeMuestras(fuenteBasura, "B", basuraBytes, nBasura, 1)
                    : MetricaDeMedida.NoDisponible(fuenteBasura, "B", "GC Allocated In Frame no disponible en compilación normal y GC.GetAllocatedBytesForCurrentThread no mide asignaciones en este runtime.");
                m.crecimientoGcPorFotogramaBytes = nCrecGc > 0
                    ? MetricaDeMedida.DesdeMuestras("Delta positivo de " + fuenteMemGc + " (sin GC)", "B", crecGcBytes, nCrecGc, 1)
                    : MetricaDeMedida.NoDisponible("Delta positivo de " + fuenteMemGc, "B", "Sin muestras consecutivas sin recolección.");
                m.asignacionesGcPorFotograma = nAsigGc > 0
                    ? MetricaDeMedida.DesdeMuestras("ProfilerRecorder(Memory/GC Allocation In Frame Count)", "cuenta", asigGcCuenta, nAsigGc, 1)
                    : MetricaDeMedida.NoDisponible("ProfilerRecorder(Memory/GC Allocation In Frame Count)", "cuenta", motivoProfiler);
            }

            static void Agregar(ref double[] arreglo, ref int indice, double valor)
            {
                if (indice >= arreglo.Length)
                    Array.Resize(ref arreglo, arreglo.Length * 2);
                arreglo[indice++] = valor;
            }

            public void Dispose()
            {
                DisposeSiValido(ref recMainThread);
                DisposeSiValido(ref recCpuTotal);
                DisposeSiValido(ref recCpuMain);
                DisposeSiValido(ref recCpuRender);
                DisposeSiValido(ref recGpuFrameTime);
                DisposeSiValido(ref recFrameTimeGpu);
                DisposeSiValido(ref recBatches);
                DisposeSiValido(ref recSetPass);
                DisposeSiValido(ref recDrawCalls);
                DisposeSiValido(ref recTriangles);
                DisposeSiValido(ref recVertices);
                DisposeSiValido(ref recShadowCasters);
                DisposeSiValido(ref recTotalUsedMem);
                DisposeSiValido(ref recTotalReservedMem);
                DisposeSiValido(ref recVideoUsedMem);
                DisposeSiValido(ref recRenderTexBytes);
                DisposeSiValido(ref recUsedBuffersBytes);
                DisposeSiValido(ref recAppResidentMem);
                DisposeSiValido(ref recAudioUsedMem);
                DisposeSiValido(ref recGcUsedMem);
                DisposeSiValido(ref recGcAllocFrame);
                DisposeSiValido(ref recGcAllocCount);
            }

            static void DisposeSiValido(ref ProfilerRecorder r)
            {
                if (r.Valid) r.Dispose();
            }
        }

        /// <summary>
        /// Serializa el informe conservando todos los campos previos y omitiendo valores numéricos
        /// en cualquier métrica marcada como no disponible (nunca rellena con cero).
        /// </summary>
        public static string SerializarInformeJson(InformeDeMedidas inf)
        {
            var sb = new StringBuilder(8192);
            sb.Append("{\n");
            EscribirPropInt(sb, "anchoSolicitado", inf.anchoSolicitado, false, 2);
            EscribirPropInt(sb, "altoSolicitado", inf.altoSolicitado, true, 2);
            EscribirPropInt(sb, "anchoReal", inf.anchoReal, true, 2);
            EscribirPropInt(sb, "altoReal", inf.altoReal, true, 2);
            EscribirPropInt(sb, "vsync", inf.vsync, true, 2);
            EscribirPropInt(sb, "fotogramasPorPunto", inf.fotogramasPorPunto, true, 2);
            EscribirPropInt(sb, "fotogramasPorVentana", inf.fotogramasPorVentana, true, 2);
            EscribirPropString(sb, "fechaUtc", inf.fechaUtc, true, 2);
            EscribirPropString(sb, "dispositivoGrafico", inf.dispositivoGrafico, true, 2);
            EscribirPropString(sb, "procesador", inf.procesador, true, 2);
            EscribirPropDouble(sb, "figuraCpuMediaMs", inf.figuraCpuMediaMs, true, 2);
            EscribirPropDouble(sb, "figuraCpuMedianaMs", inf.figuraCpuMedianaMs, true, 2);
            EscribirPropDouble(sb, "figuraCpuP95Ms", inf.figuraCpuP95Ms, true, 2);
            EscribirPropDouble(sb, "figuraCpuMaximoMs", inf.figuraCpuMaximoMs, true, 2);
            EscribirPropString(sb, "modo", inf.modo, true, 2);
            EscribirPropInt(sb, "targetFrameRate", inf.targetFrameRate, true, 2);
            EscribirPropDouble(sb, "frecuenciaPantallaHz", inf.frecuenciaPantallaHz, true, 2);
            EscribirPropString(sb, "nivelCalidad", inf.nivelCalidad, true, 2);
            EscribirPropBool(sb, "runInBackground", inf.runInBackground, true, 2);
            EscribirPropBool(sb, "compilacionDesarrollo", inf.compilacionDesarrollo, true, 2);
            EscribirPropBool(sb, "frameTimingHabilitado", inf.frameTimingHabilitado, true, 2);
            EscribirPropDouble(sb, "segundosPorPunto", inf.segundosPorPunto, true, 2);
            EscribirPropDouble(sb, "tiempoArranqueMs", inf.tiempoArranqueMs, true, 2);

            sb.Append(",\n  \"contadoresDisponibles\": [");
            if (inf.contadoresDisponibles != null && inf.contadoresDisponibles.Count > 0)
            {
                sb.Append('\n');
                for (int i = 0; i < inf.contadoresDisponibles.Count; i++)
                {
                    if (i > 0) sb.Append(",\n");
                    sb.Append("    \"");
                    EscaparJson(sb, inf.contadoresDisponibles[i]);
                    sb.Append('"');
                }
                sb.Append("\n  ]");
            }
            else
            {
                sb.Append(']');
            }

            sb.Append(",\n  \"puntos\": [");
            if (inf.puntos != null && inf.puntos.Count > 0)
            {
                sb.Append('\n');
                for (int i = 0; i < inf.puntos.Count; i++)
                {
                    if (i > 0) sb.Append(",\n");
                    EscribirPuntoJson(sb, inf.puntos[i], 4);
                }
                sb.Append("\n  ]");
            }
            else
            {
                sb.Append(']');
            }

            sb.Append("\n}\n");
            return sb.ToString();
        }

        static void EscribirPuntoJson(StringBuilder sb, MedidaDePunto p, int indent)
        {
            string pad = new string(' ', indent);
            int cIndent = indent + 2;
            sb.Append(pad).Append("{\n");
            EscribirPropString(sb, "idMundo", p.idMundo, false, cIndent);
            EscribirPropString(sb, "escena", p.escena, true, cIndent);
            EscribirPropString(sb, "punto", p.punto, true, cIndent);
            EscribirPropDouble(sb, "mediaMs", p.mediaMs, true, cIndent);
            EscribirPropDouble(sb, "mediaVentanasMs", p.mediaVentanasMs, true, cIndent);
            EscribirPropDouble(sb, "medianaMs", p.medianaMs, true, cIndent);
            EscribirPropDouble(sb, "p95Ms", p.p95Ms, true, cIndent);
            EscribirPropDouble(sb, "maximoMs", p.maximoMs, true, cIndent);
            EscribirPropString(sb, "captura", p.captura, true, cIndent);
            EscribirPropLong(sb, "inicioUtcMs", p.inicioUtcMs, true, cIndent);
            EscribirPropLong(sb, "finUtcMs", p.finUtcMs, true, cIndent);
            EscribirPropDouble(sb, "duracionSeg", p.duracionSeg, true, cIndent);
            EscribirPropInt(sb, "fotogramasMedidos", p.fotogramasMedidos, true, cIndent);
            EscribirPropDouble(sb, "fpsReales", p.fpsReales, true, cIndent);
            EscribirPropDouble(sb, "tiempoCargaEscenaMs", p.tiempoCargaEscenaMs, true, cIndent);
            EscribirPropInt(sb, "recoleccionesGc", p.recoleccionesGc, true, cIndent);

            EscribirPropMetrica(sb, "cpuMs", p.cpuMs, cIndent);
            EscribirPropMetrica(sb, "cpuHiloPrincipalMs", p.cpuHiloPrincipalMs, cIndent);
            EscribirPropMetrica(sb, "cpuHiloRenderMs", p.cpuHiloRenderMs, cIndent);
            EscribirPropMetrica(sb, "gpuMs", p.gpuMs, cIndent);
            EscribirPropMetrica(sb, "lotes", p.lotes, cIndent);
            EscribirPropMetrica(sb, "setPass", p.setPass, cIndent);
            EscribirPropMetrica(sb, "drawCalls", p.drawCalls, cIndent);
            EscribirPropMetrica(sb, "triangulos", p.triangulos, cIndent);
            EscribirPropMetrica(sb, "vertices", p.vertices, cIndent);
            EscribirPropMetrica(sb, "sombrasProyectores", p.sombrasProyectores, cIndent);
            EscribirPropMetrica(sb, "memoriaTotalMb", p.memoriaTotalMb, cIndent);
            EscribirPropMetrica(sb, "memoriaReservadaMb", p.memoriaReservadaMb, cIndent);
            EscribirPropMetrica(sb, "memoriaGraficaMb", p.memoriaGraficaMb, cIndent);
            EscribirPropMetrica(sb, "memoriaResidenteMb", p.memoriaResidenteMb, cIndent);
            EscribirPropMetrica(sb, "memoriaAudioMb", p.memoriaAudioMb, cIndent);
            EscribirPropMetrica(sb, "memoriaGcUsadaMb", p.memoriaGcUsadaMb, cIndent);
            EscribirPropMetrica(sb, "texturasRenderMb", p.texturasRenderMb, cIndent);
            EscribirPropMetrica(sb, "buferesGraficosMb", p.buferesGraficosMb, cIndent);
            EscribirPropMetrica(sb, "basuraPorFotogramaBytes", p.basuraPorFotogramaBytes, cIndent);
            EscribirPropMetrica(sb, "crecimientoGcPorFotogramaBytes", p.crecimientoGcPorFotogramaBytes, cIndent);
            EscribirPropMetrica(sb, "asignacionesGcPorFotograma", p.asignacionesGcPorFotograma, cIndent);

            sb.Append('\n').Append(pad).Append('}');
        }

        static void EscribirPropMetrica(StringBuilder sb, string clave, MetricaDeMedida m, int indent)
        {
            MetricaDeMedida v = m ?? MetricaDeMedida.NoDisponible(string.Empty, string.Empty, "Métrica no inicializada.");
            sb.Append(",\n").Append(' ', indent).Append('"').Append(clave).Append("\": {\n");
            int sub = indent + 2;
            EscribirPropBool(sb, "disponible", v.disponible, false, sub);
            EscribirPropString(sb, "estado", string.IsNullOrEmpty(v.estado) ? (v.disponible ? "disponible" : "no_disponible") : v.estado, true, sub);
            EscribirPropString(sb, "fuente", v.fuente, true, sub);
            EscribirPropString(sb, "unidad", v.unidad, true, sub);
            if (v.disponible)
            {
                EscribirPropInt(sb, "muestras", v.muestras, true, sub);
                EscribirPropDouble(sb, "media", v.media, true, sub);
                EscribirPropDouble(sb, "mediana", v.mediana, true, sub);
                EscribirPropDouble(sb, "p95", v.p95, true, sub);
                EscribirPropDouble(sb, "maximo", v.maximo, true, sub);
            }
            else
            {
                EscribirPropString(sb, "motivo", v.motivo, true, sub);
            }
            sb.Append('\n').Append(' ', indent).Append('}');
        }

        static void EscribirPropString(StringBuilder sb, string clave, string valor, bool coma, int indent = 0)
        {
            if (coma) sb.Append(indent > 0 ? ",\n" : ",");
            if (indent > 0) sb.Append(' ', indent);
            sb.Append('"').Append(clave).Append("\": \"");
            EscaparJson(sb, valor ?? string.Empty);
            sb.Append('"');
        }

        static void EscribirPropInt(StringBuilder sb, string clave, int valor, bool coma, int indent = 0)
        {
            if (coma) sb.Append(indent > 0 ? ",\n" : ",");
            if (indent > 0) sb.Append(' ', indent);
            sb.Append('"').Append(clave).Append("\": ").Append(valor.ToString(CultureInfo.InvariantCulture));
        }

        static void EscribirPropLong(StringBuilder sb, string clave, long valor, bool coma, int indent = 0)
        {
            if (coma) sb.Append(indent > 0 ? ",\n" : ",");
            if (indent > 0) sb.Append(' ', indent);
            sb.Append('"').Append(clave).Append("\": ").Append(valor.ToString(CultureInfo.InvariantCulture));
        }

        static void EscribirPropBool(StringBuilder sb, string clave, bool valor, bool coma, int indent = 0)
        {
            if (coma) sb.Append(indent > 0 ? ",\n" : ",");
            if (indent > 0) sb.Append(' ', indent);
            sb.Append('"').Append(clave).Append("\": ").Append(valor ? "true" : "false");
        }

        static void EscribirPropDouble(StringBuilder sb, string clave, double valor, bool coma, int indent = 0)
        {
            if (coma) sb.Append(indent > 0 ? ",\n" : ",");
            if (indent > 0) sb.Append(' ', indent);
            double seguro = double.IsNaN(valor) || double.IsInfinity(valor) ? 0.0 : valor;
            sb.Append('"').Append(clave).Append("\": ").Append(seguro.ToString("0.####", CultureInfo.InvariantCulture));
        }

        static void EscaparJson(StringBuilder sb, string texto)
        {
            for (int i = 0; i < texto.Length; i++)
            {
                char c = texto[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else
                            sb.Append(c);
                        break;
                }
            }
        }
    }
}
