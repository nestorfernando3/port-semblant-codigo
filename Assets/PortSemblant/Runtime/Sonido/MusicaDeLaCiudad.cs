using System;
using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Partitura de la ciudad: una o varias piezas por lugar, con fundido entre mundos. Donde hay varias se
    /// turnan: pasa a la siguiente cuando la que suena termina o cuando la figura deja el lugar. Bajo la grisalla suena
    /// velada y se abre a medida que los signos del mundo se rehacen. Se retira cerca de un simulacro
    /// que suena o cuando sube su aviso, para que nunca compitan dos melodías, y vuelve al rehacer el signo.
    /// </summary>
    public sealed class MusicaDeLaCiudad : MonoBehaviour
    {
        /// <summary>Lugar 0: título y muelle. Lugares 1 a 5: mundos. Lugar 6: Regreso.</summary>
        [Serializable]
        public struct PiezaDeLugar
        {
            public int lugar;
            public AudioClip clip;
            [Range(0f, 1f)] public float volumen;
        }

        public const int LugarMuelle = 0;
        const float CorteVelado = 5200f;
        const float CorteAbierto = 22000f;
        const float NivelVelado = 0.72f;
        const float RetiradaMaxima = 0.85f;
        /// <summary>Respiro final de cada pieza (Tools/musica/preparar.py): pararse ahí es haber terminado.</summary>
        const float ColaEnSilencio = 4f;

        [SerializeField] PiezaDeLugar[] piezas = Array.Empty<PiezaDeLugar>();
        [SerializeField] Transform objetivo;
        [SerializeField] float cruceMercadoZ = 10f;
        [SerializeField] float margenCruceZ = 4f;
        [SerializeField] float duracionFundido = 4f;

        AudioSource[] fuentes = Array.Empty<AudioSource>();
        AudioLowPassFilter[] filtros = Array.Empty<AudioLowPassFilter>();
        float[] pesos = Array.Empty<float>();
        float[] ultimosTiempos = Array.Empty<float>();
        float[] ultimosVolumenes = Array.Empty<float>();
        float[] ultimosCortes = Array.Empty<float>();
        bool[] esBucle = Array.Empty<bool>();
        readonly Dictionary<int, int> turnos = new();
        GestorDeMundo gestor;
        int lugarActual = LugarMuelle;
        float apertura;
        float retirada;
        float siguienteConsulta;
        float cercaniaSimulacro;
        float fraccionRehechaCache;
        bool fraccionRehechaSucia = true;
        bool estadoAplicado;
        float ultimaEscalaMusica = -1f;

        public int LugarActual => lugarActual;
        public float Apertura => apertura;
        public int CantidadPiezas => piezas.Length;
        public int EscriturasFiltroEnAplicar { get; private set; }

        public AudioClip ClipDe(int lugar)
        {
            int i = Indice(lugar);
            return i >= 0 ? piezas[i].clip : null;
        }

        public float VolumenDe(int lugar)
        {
            int i = Indice(lugar);
            return i >= 0 && i < fuentes.Length && fuentes[i] ? fuentes[i].volume : 0f;
        }

        public void Preparar(PiezaDeLugar[] nuevas, Transform seguir)
        {
            piezas = nuevas ?? Array.Empty<PiezaDeLugar>();
            objetivo = seguir;
            estadoAplicado = false;
        }

        public void CambiarALugar(int lugar)
        {
            if (Indice(lugar) >= 0 && lugarActual != lugar)
            {
                lugarActual = lugar;
                estadoAplicado = false;
            }
        }

        void OnEnable()
        {
            CrearFuentes();
            estadoAplicado = false;
            fraccionRehechaSucia = true;
            MezcladorDeVolumen.AlCambiarVolumenes += AlCambiarVolumenes;
        }

        void OnDisable()
        {
            MezcladorDeVolumen.AlCambiarVolumenes -= AlCambiarVolumenes;
            DesconectarGestor();
            estadoAplicado = false;
            for (int i = 0; i < fuentes.Length; i++)
                if (fuentes[i]) fuentes[i].Stop();
        }

        void OnDestroy() => DesconectarGestor();

        void AlCambiarVolumenes()
        {
            estadoAplicado = false;
            Aplicar();
        }

        void AlCambiarProgresoSigno(SignoEnEscena _, ResultadoDeSoltar __) => fraccionRehechaSucia = true;
        void AlCambiarProgresoMundo(DatosDeMundo _) => fraccionRehechaSucia = true;
        void AlCambiarProgresoSimple() => fraccionRehechaSucia = true;

        void ConectarGestor(GestorDeMundo g)
        {
            if (gestor == g) return;
            DesconectarGestor();
            gestor = g;
            if (!gestor) return;
            gestor.AlSignoRehecho += AlCambiarProgresoSigno;
            gestor.AlCambiarDeMundo += AlCambiarProgresoMundo;
            gestor.AlRestaurarEstado += AlCambiarProgresoSimple;
            gestor.AlVolverATitulo += AlCambiarProgresoSimple;
            fraccionRehechaSucia = true;
        }

        void DesconectarGestor()
        {
            if (!gestor) return;
            gestor.AlSignoRehecho -= AlCambiarProgresoSigno;
            gestor.AlCambiarDeMundo -= AlCambiarProgresoMundo;
            gestor.AlRestaurarEstado -= AlCambiarProgresoSimple;
            gestor.AlVolverATitulo -= AlCambiarProgresoSimple;
            gestor = null;
        }

        void Update()
        {
            if (Time.unscaledTime >= siguienteConsulta)
            {
                siguienteConsulta = Time.unscaledTime + 0.25f;
                if (!gestor) ConectarGestor(GestorDeMundo.Instancia ? GestorDeMundo.Instancia : FindAnyObjectByType<GestorDeMundo>());
                if (gestor) CambiarALugar(ResolverLugar());
                cercaniaSimulacro = CercaniaDeSimulacro();
            }

            float metaApertura;
            if (lugarActual == LugarMuelle || lugarActual > 5)
            {
                metaApertura = 1f;
            }
            else if (gestor)
            {
                if (fraccionRehechaSucia)
                {
                    fraccionRehechaCache = FraccionRehecha(gestor);
                    fraccionRehechaSucia = false;
                }
                metaApertura = fraccionRehechaCache;
            }
            else
            {
                metaApertura = 0f;
            }

            float aviso = gestor && gestor.AvisoSimulacro ? gestor.AvisoSimulacro.NivelActual : 0f;
            Avanzar(Time.unscaledDeltaTime, metaApertura, Mathf.Max(aviso, cercaniaSimulacro));
        }

        /// <summary>Avanza fundidos, apertura y retirada. Público para pruebas deterministas.</summary>
        public void Avanzar(float dt, float metaApertura, float simulacro)
        {
            CrearFuentes();
            dt = Mathf.Max(0f, dt);
            // El Regreso y el muelle no van velados: allí la partitura ya está abierta.
            if (lugarActual == LugarMuelle || lugarActual > 5) metaApertura = 1f;

            bool cambio = !estadoAplicado || !Mathf.Approximately(MezcladorDeVolumen.Musica, ultimaEscalaMusica);

            float nuevaApertura = Mathf.MoveTowards(apertura, Mathf.Clamp01(metaApertura), dt / 6f);
            if (nuevaApertura != apertura) { apertura = nuevaApertura; cambio = true; }

            float nuevaRetirada = Mathf.MoveTowards(retirada, Mathf.Clamp01(simulacro), dt / 1.2f);
            if (nuevaRetirada != retirada) { retirada = nuevaRetirada; cambio = true; }

            if (CederAlTerminar()) cambio = true;

            int enTurno = Indice(lugarActual);
            float pasoPeso = dt / duracionFundido;
            for (int i = 0; i < pesos.Length; i++)
            {
                float previo = pesos[i];
                float meta = i == enTurno ? 1f : 0f;
                if (previo != meta)
                {
                    float nuevo = Mathf.MoveTowards(previo, meta, pasoPeso);
                    pesos[i] = nuevo;
                    cambio = true;
                    if (previo > 0f && nuevo <= 0f && Indice(piezas[i].lugar) == i) PasarTurno(piezas[i].lugar);
                }
            }

            if (cambio)
                Aplicar();
        }

        /// <summary>Da paso a la siguiente pieza del lugar. Con una sola pieza no cambia nada.</summary>
        public void PasarTurno(int lugar)
        {
            int actual = Indice(lugar);
            if (actual < 0) return;
            for (int paso = 1; paso < piezas.Length; paso++)
            {
                int i = (actual + paso) % piezas.Length;
                if (piezas[i].lugar != lugar) continue;
                turnos[lugar] = i;
                estadoAplicado = false;
                return;
            }
        }

        /// <summary>Si la pieza en turno llegó a su final, la siguiente entra sin fundido, desde su propio silencio.</summary>
        bool CederAlTerminar()
        {
            if (!Application.isPlaying) return false;
            int i = Indice(lugarActual);
            if (i < 0 || !fuentes[i] || !fuentes[i].clip || esBucle[i]) return false;
            if (fuentes[i].isPlaying)
            {
                ultimosTiempos[i] = fuentes[i].time;
                return false;
            }
            if (ultimosTiempos[i] <= 0f || ultimosTiempos[i] < fuentes[i].clip.length - ColaEnSilencio) return false;

            float peso = pesos[i];
            pesos[i] = 0f;
            ultimosTiempos[i] = 0f;
            PasarTurno(lugarActual);
            pesos[Indice(lugarActual)] = peso;
            return true;
        }

        void Aplicar()
        {
            float escalaMusica = MezcladorDeVolumen.Musica;
            ultimaEscalaMusica = escalaMusica;
            estadoAplicado = true;

            float comun = Mathf.Lerp(NivelVelado, 1f, apertura)
                * (1f - RetiradaMaxima * retirada)
                * escalaMusica;
            float corte = CorteVelado * Mathf.Pow(CorteAbierto / CorteVelado, apertura);

            for (int i = 0; i < fuentes.Length; i++)
            {
                AudioSource f = fuentes[i];
                if (!f) continue;

                float volObjetivo = Mathf.Sin(pesos[i] * Mathf.PI * 0.5f) * piezas[i].volumen * comun;
                if (Mathf.Abs(volObjetivo - ultimosVolumenes[i]) > 0.0001f)
                {
                    f.volume = volObjetivo;
                    ultimosVolumenes[i] = volObjetivo;
                }

                bool pistaActiva = pesos[i] > 0f || (Application.isPlaying && f.isPlaying);
                if (pistaActiva && Mathf.Abs(corte - ultimosCortes[i]) > 0.5f)
                {
                    filtros[i].cutoffFrequency = corte;
                    ultimosCortes[i] = corte;
                    EscriturasFiltroEnAplicar++;
                }

                if (!Application.isPlaying || !f.clip) continue;
                if (pesos[i] > 0f && !f.isPlaying && isActiveAndEnabled) f.Play();
                else if (pesos[i] <= 0f && f.isPlaying)
                {
                    f.Stop();
                    ultimosTiempos[i] = 0f;
                }
            }
        }

        int ResolverLugar()
        {
            if (gestor.Menu && gestor.Menu.PantallaActual == PantallaMenu.Titulo) return LugarMuelle;
            if (!gestor.MundoActivo) return lugarActual;

            int orden = gestor.MundoActivo.orden;
            if (orden != 1 || !objetivo) return orden;

            // Margen para que la pieza no alterne al caminar justo sobre el límite.
            float limite = lugarActual == 1 ? cruceMercadoZ - margenCruceZ : cruceMercadoZ;
            return objetivo.position.z >= limite ? 1 : LugarMuelle;
        }

        /// <summary>De 0 (ninguno al alcance) a 1 (junto a un simulacro que suena).</summary>
        float CercaniaDeSimulacro()
        {
            if (!objetivo || MezcladorDeVolumen.Simulacro <= 0f) return 0f;
            float mayor = 0f;
            Vector3 posObj = objetivo.position;
            var activos = SonidoSimulacro.Activos;
            for (int i = 0; i < activos.Count; i++)
            {
                SonidoSimulacro sim = activos[i];
                if (!sim || !sim.EstaSonando) continue;
                float dMax = sim.DistanciaMaxima;
                float dSq = (sim.transform.position - posObj).sqrMagnitude;
                if (dSq >= dMax * dMax) continue;
                float d = Mathf.Sqrt(dSq);
                // Se retira del todo a un tercio del alcance: antes de eso el reclamo apenas asoma.
                float cerca = Mathf.InverseLerp(dMax, dMax * 0.35f, d);
                mayor = Mathf.Max(mayor, cerca * sim.IntensidadSinEscala);
            }
            return mayor;
        }

        static float FraccionRehecha(GestorDeMundo g)
        {
            DatosDeMundo mundo = g.MundoActivo;
            if (!mundo || mundo.signos == null || g.Gramatica == null) return 0f;
            int total = 0, rehechos = 0;
            foreach (DatosDeSigno ds in mundo.signos)
            {
                if (!ds || string.IsNullOrWhiteSpace(ds.idSigno)) continue;
                total++;
                if (g.TryObtenerSignoGramatica(ds.idSigno, out Signo s) && g.Gramatica.SignosRehechos.ContainsKey(s))
                    rehechos++;
            }
            return total > 0 ? (float)rehechos / total : 0f;
        }

        /// <summary>Índice de la pieza en turno del lugar, o -1 si no tiene música.</summary>
        int Indice(int lugar)
        {
            if (turnos.TryGetValue(lugar, out int turno) && turno < piezas.Length && piezas[turno].lugar == lugar)
                return turno;
            for (int i = 0; i < piezas.Length; i++)
                if (piezas[i].lugar == lugar) return i;
            return -1;
        }

        void CrearFuentes()
        {
            if (fuentes.Length == piezas.Length) return;
            fuentes = new AudioSource[piezas.Length];
            filtros = new AudioLowPassFilter[piezas.Length];
            pesos = new float[piezas.Length];
            ultimosTiempos = new float[piezas.Length];
            ultimosVolumenes = new float[piezas.Length];
            ultimosCortes = new float[piezas.Length];
            esBucle = new bool[piezas.Length];
            estadoAplicado = false;
            for (int i = 0; i < piezas.Length; i++)
            {
                ultimosVolumenes[i] = -1f;
                ultimosCortes[i] = -1f;
                int lugar = piezas[i].lugar;
                int piezasEnLugar = 0;
                for (int j = 0; j < piezas.Length; j++)
                    if (piezas[j].lugar == lugar) piezasEnLugar++;
                bool bucle = piezasEnLugar < 2;
                esBucle[i] = bucle;
                var go = new GameObject("Música · Lugar " + lugar);
                go.transform.SetParent(transform, false);
                AudioSource f = go.AddComponent<AudioSource>();
                f.clip = piezas[i].clip;
                f.loop = bucle;
                f.playOnAwake = false;
                f.spatialBlend = 0f;
                f.dopplerLevel = 0f;
                f.volume = 0f;
                f.priority = 0;
                fuentes[i] = f;
                filtros[i] = go.AddComponent<AudioLowPassFilter>();
            }
        }
    }
}
