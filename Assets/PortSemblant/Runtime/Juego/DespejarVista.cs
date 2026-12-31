using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Con la cámara libre, un farol, una columna o un toldo puede quedar pegado al lente o entre la cámara y la figura.
    /// Mientras estorba solo deja su sombra; al apartarse vuelve a verse. Los puestos y toldos, que son una sola malla,
    /// no desaparecen: se abre en ellos un hueco rasgado alrededor de la figura.
    /// </summary>
    [DefaultExecutionOrder(600)]
    public sealed class DespejarVista : MonoBehaviour
    {
        const string PrefijoFarol = "Muelle_Farol";
        const float RadioLenteFarol = 1.4f;
        const float RadioLente = 0.7f;
        const float RadioLenteDelgado = 1.15f;
        const float RadioLenteTecho = 1.15f;
        const float RadioConoDelantero = 0.85f;
        const float DistanciaConoDelantero = 0.95f;
        const float Holgura = 0.15f;
        const float HolguraAlVolver = 0.45f;
        const float HolguraSecundaria = 0.55f;
        const float HolguraSecundariaAlVolver = 0.72f;
        const float HolguraFranja = 0.55f;
        const float RadioColumnaFranjaXZ = 0.90f;
        const float AtenuacionFranjaTapando = 0.14f;
        const float VelocidadAtenuacionFranja = 7.5f;
        const float RadioHueco = 1.45f;
        const float EsperaSegundaRecogida = 1.5f;

        static readonly int IdHueco = Shader.PropertyToID("_Hueco");
        static readonly int IdFigura = Shader.PropertyToID("_PSFigura");

        sealed class Estorbo
        {
            public Renderer Malla;
            public ShadowCastingMode Sombra;
            public bool Apartado;
            public bool Farol;
            public bool Delgado;
            public bool PuedeSerTecho;
            public float UmbralTecho;
            public bool PuedeSerCuerpo;
            public float Hueco;
            public bool CreoBloquePropio;
            public Bounds BoundsCache;
            public bool TieneBoundsCache;
            public bool Movil;
        }

        readonly List<Estorbo> estorbos = new();
        readonly List<Vector3> columnasApartadasSecundarias = new(4);
        readonly Dictionary<CaminoDeTinta, float> atenuacionesFranjas = new();
        readonly List<CaminoDeTinta> bufferFranjas = new(6);
        readonly Dictionary<Shader, bool> cacheShaderAceptado = new();
        GestorDeMundo gestor;
        int escenasVistas = -1;
        Object ultimoMundo;
        float momentoSegundaRecogida = -1f;
        MaterialPropertyBlock bloque;
        Vector3? puntoAtencionSecundario;
        Vector3? puntoAtencionHabitante;
        Vector3 ultimoPechoGlobal;
        bool figuraGlobalEscrita;
        bool tieneModificados;

        public int Apartados { get; private set; }
        public int FranjasAtenuadas { get; private set; }
        public Vector3? PuntoAtencionSecundario => puntoAtencionSecundario;

        public void Preparar(GestorDeMundo g) => gestor = g;

        /// <summary>
        /// Registra un punto de atención secundario opcional (el cartel del puesto en alcance y, opcionalmente,
        /// el habitante observado) para apartar columnas delgadas y atenuar su franja de tinta mientras lo tapan.
        /// Sin punto secundario, el comportamiento de <see cref="DespejarVista"/> es idéntico al base.
        /// </summary>
        public void FijarAtencionSecundaria(Vector3? puntoCartel, Vector3? puntoHabitante = null)
        {
            puntoAtencionSecundario = puntoCartel;
            puntoAtencionHabitante = puntoCartel.HasValue ? puntoHabitante : null;
        }

        public void LimpiarAtencionSecundaria()
        {
            puntoAtencionSecundario = null;
            puntoAtencionHabitante = null;
        }

        void OnDisable()
        {
            for (int i = 0; i < estorbos.Count; i++) Mostrar(estorbos[i]);
            estorbos.Clear();
            RestaurarTodasLasFranjasInmediato();
            puntoAtencionSecundario = null;
            puntoAtencionHabitante = null;
            escenasVistas = -1;
            tieneModificados = false;
            figuraGlobalEscrita = false;
        }

        void LateUpdate()
        {
            if (!gestor || !gestor.Listo || !gestor.Camara || !gestor.Movimiento) return;
            int escenas = UnityEngine.SceneManagement.SceneManager.loadedSceneCount;
            if (escenas != escenasVistas || ultimoMundo != gestor.MundoActivo)
            {
                escenasVistas = escenas;
                ultimoMundo = gestor.MundoActivo;
                Recoger();
                // Algunas piezas (la sombra de los toldos, las compras) se crean un momento después de cargar.
                momentoSegundaRecogida = Time.unscaledTime + EsperaSegundaRecogida;
            }
            else if (momentoSegundaRecogida > 0f && Time.unscaledTime >= momentoSegundaRecogida)
            {
                momentoSegundaRecogida = -1f;
                Recoger();
            }

            CamaraCompuesta camara = gestor.Camara;
            bool activo = camara.PaseoLibre && !camara.EstaEncuadrando && !camara.EstaCelebrando && !camara.EnPlanoBreve;
            Vector3 posFigura = gestor.Movimiento.transform.position;
            Vector3 pecho = posFigura + Vector3.up * 1.1f;

            if (!figuraGlobalEscrita || (pecho - ultimoPechoGlobal).sqrMagnitude > 1e-8f)
            {
                Shader.SetGlobalVector(IdFigura, new Vector4(pecho.x, pecho.y, pecho.z, RadioHueco));
                ultimoPechoGlobal = pecho;
                figuraGlobalEscrita = true;
            }

            if (!activo && !tieneModificados)
            {
                Apartados = 0;
                ActualizarAtenuacionDeFranjas(false, default, 0f, false, default, 0f);
                return;
            }

            Vector3 ojo = camara.transform.position;
            Vector3 frenteCam = camara.transform.forward;
            float figuraY = posFigura.y;
            Vector3 cabeza = posFigura + Vector3.up * 1.85f;
            Vector3 sobreCabeza = posFigura + Vector3.up * 2.30f;

            Vector3 hacia = pecho - ojo;
            float largo = hacia.magnitude;
            var rayo = new Ray(ojo, hacia);

            Vector3 haciaCabeza = cabeza - ojo;
            float largoCabeza = haciaCabeza.magnitude;
            var rayoCabeza = new Ray(ojo, haciaCabeza);

            Vector3 haciaSobre = sobreCabeza - ojo;
            float largoSobre = haciaSobre.magnitude;
            var rayoSobre = new Ray(ojo, haciaSobre);

            Vector3 puntoDelanteLente = ojo + frenteCam * Mathf.Min(DistanciaConoDelantero, largo * 0.45f);

            bool tieneSecundario = activo && puntoAtencionSecundario.HasValue;
            Ray rayoSec = default;
            float largoSec = 0f;
            bool tieneHab = false;
            Ray rayoHab = default;
            float largoHab = 0f;
            if (tieneSecundario)
            {
                Vector3 haciaSec = puntoAtencionSecundario.Value - ojo;
                largoSec = haciaSec.magnitude;
                if (largoSec > 0.25f)
                    rayoSec = new Ray(ojo, haciaSec / largoSec);
                else
                    tieneSecundario = false;

                if (tieneSecundario && puntoAtencionHabitante.HasValue)
                {
                    Vector3 haciaHab = puntoAtencionHabitante.Value - ojo;
                    largoHab = haciaHab.magnitude;
                    if (largoHab > 0.25f)
                    {
                        rayoHab = new Ray(ojo, haciaHab / largoHab);
                        tieneHab = true;
                    }
                }
            }

            columnasApartadasSecundarias.Clear();

            // Caja envolvente ampliada que cubre el lente, el cono delantero y los tres rayos hasta la figura.
            const float margenConsulta = RadioLenteFarol + HolguraAlVolver + 0.10f;
            float qMinX = Mathf.Min(Mathf.Min(ojo.x, puntoDelanteLente.x), posFigura.x) - margenConsulta;
            float qMaxX = Mathf.Max(Mathf.Max(ojo.x, puntoDelanteLente.x), posFigura.x) + margenConsulta;
            float qMinY = Mathf.Min(Mathf.Min(ojo.y, puntoDelanteLente.y), pecho.y) - margenConsulta;
            float qMaxY = Mathf.Max(Mathf.Max(ojo.y, puntoDelanteLente.y), sobreCabeza.y) + margenConsulta;
            float qMinZ = Mathf.Min(Mathf.Min(ojo.z, puntoDelanteLente.z), posFigura.z) - margenConsulta;
            float qMaxZ = Mathf.Max(Mathf.Max(ojo.z, puntoDelanteLente.z), posFigura.z) + margenConsulta;

            // Con un cartel o un habitante en alcance, la caja también cubre esas dos miradas.
            if (tieneSecundario)
            {
                AmpliarCaja(puntoAtencionSecundario.Value, margenConsulta);
                if (tieneHab) AmpliarCaja(puntoAtencionHabitante.Value, margenConsulta);
            }

            void AmpliarCaja(Vector3 p, float margen)
            {
                qMinX = Mathf.Min(qMinX, p.x - margen); qMaxX = Mathf.Max(qMaxX, p.x + margen);
                qMinY = Mathf.Min(qMinY, p.y - margen); qMaxY = Mathf.Max(qMaxY, p.y + margen);
                qMinZ = Mathf.Min(qMinZ, p.z - margen); qMaxZ = Mathf.Max(qMaxZ, p.z + margen);
            }

            Apartados = 0;
            bool quedaModificado = false;
            float dtPaso = Mathf.Max(Time.deltaTime, 0.001f) * 6f;
            int totalEstorbos = estorbos.Count;

            for (int i = 0; i < totalEstorbos; i++)
            {
                Estorbo e = estorbos[i];
                bool estabaModificado = e.Apartado || e.Hueco > 0f;

                if (e.TieneBoundsCache && !e.Movil && !estabaModificado)
                {
                    Vector3 bMin = e.BoundsCache.min;
                    Vector3 bMax = e.BoundsCache.max;
                    if (bMax.x < qMinX || bMin.x > qMaxX ||
                        bMax.z < qMinZ || bMin.z > qMaxZ ||
                        bMax.y < qMinY || bMin.y > qMaxY)
                    {
                        continue;
                    }
                }

                if (!e.Malla) continue;
                Bounds bOrig = (e.TieneBoundsCache && !e.Movil) ? e.BoundsCache : e.Malla.bounds;
                Bounds b = bOrig;
                if (!estabaModificado)
                {
                    Vector3 bMin = b.min;
                    Vector3 bMax = b.max;
                    if (bMax.x < qMinX || bMin.x > qMaxX ||
                        bMax.z < qMinZ || bMin.z > qMaxZ ||
                        bMax.y < qMinY || bMin.y > qMaxY)
                    {
                        continue;
                    }
                }

                bool esFijo = e.Farol || e.Delgado;
                bool esTecho = !esFijo && e.PuedeSerTecho && b.min.y > e.UmbralTecho + figuraY;
                bool esCuerpo = !esFijo && !esTecho && e.PuedeSerCuerpo && b.max.y > 2.3f + figuraY;

                if (esCuerpo)
                {
                    if (e.Apartado) RestaurarSombra(e);
                    bool tapa = activo && ((b.IntersectRay(rayo, out float dc) && dc < largo) ||
                                           (b.IntersectRay(rayoCabeza, out float dcb) && dcb < largoCabeza));
                    float hueco = Mathf.MoveTowards(e.Hueco, tapa ? 1f : 0f, dtPaso);
                    if (!Mathf.Approximately(hueco, e.Hueco)) FijarHueco(e, hueco);
                    if (tapa) Apartados++;
                    if (e.Hueco > 0f) quedaModificado = true;
                    continue;
                }

                if (!esFijo && !esTecho)
                {
                    Mostrar(e);
                    continue;
                }

                if (e.Hueco > 0f) FijarHueco(e, 0f);
                b.Expand(2f * (e.Apartado ? HolguraAlVolver : Holgura));
                float lente = e.Farol ? RadioLenteFarol : (e.Delgado ? RadioLenteDelgado : (esTecho ? RadioLenteTecho : RadioLente));
                bool enLente = b.SqrDistance(ojo) < lente * lente
                    || (largo > 1.8f && b.SqrDistance(puntoDelanteLente) < RadioConoDelantero * RadioConoDelantero);
                bool cruzaVista = (b.IntersectRay(rayo, out float d) && d < largo)
                    || (b.IntersectRay(rayoCabeza, out float dCab) && dCab < largoCabeza)
                    || (esTecho && b.IntersectRay(rayoSobre, out float dSob) && dSob < largoSobre);

                bool cruzaSecundario = false;
                if (tieneSecundario && e.Delgado)
                {
                    Bounds bSec = bOrig;
                    bSec.Expand(2f * (e.Apartado ? HolguraSecundariaAlVolver : HolguraSecundaria));
                    cruzaSecundario = (bSec.IntersectRay(rayoSec, out float dSec) && dSec > 0.05f && dSec < largoSec - 0.35f)
                        || (tieneHab && bSec.IntersectRay(rayoHab, out float dHab) && dHab > 0.05f && dHab < largoHab - 0.35f);
                }

                // Un toldo solo estorba si está por encima de la figura.
                bool estorba = activo && (!esTecho || b.min.y > pecho.y) && (enLente || cruzaVista || cruzaSecundario);
                if (estorba)
                {
                    Apartar(e);
                    Apartados++;
                    if (cruzaSecundario)
                        columnasApartadasSecundarias.Add(bOrig.center);
                    quedaModificado = true;
                }
                else
                {
                    Mostrar(e);
                }
            }
            tieneModificados = quedaModificado;

            ActualizarAtenuacionDeFranjas(tieneSecundario, rayoSec, largoSec, tieneHab, rayoHab, largoHab);
        }

        void ActualizarAtenuacionDeFranjas(
            bool tieneSecundario,
            Ray rayoSec,
            float largoSec,
            bool tieneHab,
            Ray rayoHab,
            float largoHab)
        {
            FranjasAtenuadas = 0;
            bool inmediato = OpcionesDelJuego.ReducirMovimiento || Time.deltaTime <= 0.0001f;
            float paso = inmediato ? 1f : Mathf.Max(Time.deltaTime, 0.001f) * VelocidadAtenuacionFranja;

            if (!tieneSecundario)
            {
                if (atenuacionesFranjas.Count == 0) return;
                bufferFranjas.Clear();
                foreach (CaminoDeTinta c in atenuacionesFranjas.Keys)
                    bufferFranjas.Add(c);
                for (int i = 0; i < bufferFranjas.Count; i++)
                {
                    CaminoDeTinta c = bufferFranjas[i];
                    if (!c)
                    {
                        atenuacionesFranjas.Remove(c);
                        continue;
                    }
                    float nuevo = Mathf.MoveTowards(atenuacionesFranjas[c], 1f, paso);
                    c.FijarAtenuacionVista(nuevo);
                    if (nuevo >= 0.996f)
                    {
                        c.FijarAtenuacionVista(1f);
                        atenuacionesFranjas.Remove(c);
                    }
                    else
                    {
                        atenuacionesFranjas[c] = nuevo;
                        FranjasAtenuadas++;
                    }
                }
                return;
            }

            IReadOnlyList<CaminoDeTinta> caminos = CaminoDeTinta.Activos;
            for (int i = 0; i < caminos.Count; i++)
            {
                CaminoDeTinta c = caminos[i];
                if (!c || !c.RenderVeta) continue;

                Bounds bv = c.RenderVeta.bounds;
                bool tapa = false;
                for (int k = 0; k < columnasApartadasSecundarias.Count; k++)
                {
                    Vector3 col = columnasApartadasSecundarias[k];
                    float dx = bv.center.x - col.x;
                    float dz = bv.center.z - col.z;
                    if (dx * dx + dz * dz <= RadioColumnaFranjaXZ * RadioColumnaFranjaXZ)
                    {
                        tapa = true;
                        break;
                    }
                }

                if (!tapa)
                {
                    bv.Expand(new Vector3(HolguraFranja * 2f, 0.30f, HolguraFranja * 2f));
                    tapa = (bv.IntersectRay(rayoSec, out float dV) && dV > 0.05f && dV < largoSec - 0.35f)
                        || (tieneHab && bv.IntersectRay(rayoHab, out float dVH) && dVH > 0.05f && dVH < largoHab - 0.35f);
                }

                float objetivo = tapa ? AtenuacionFranjaTapando : 1f;
                bool registrada = atenuacionesFranjas.TryGetValue(c, out float actual);
                if (!tapa && !registrada) continue;
                if (!registrada) actual = c.AtenuacionVista;

                float nuevo = Mathf.MoveTowards(actual, objetivo, paso);
                c.FijarAtenuacionVista(nuevo);
                if (!tapa && nuevo >= 0.996f)
                {
                    c.FijarAtenuacionVista(1f);
                    atenuacionesFranjas.Remove(c);
                }
                else
                {
                    atenuacionesFranjas[c] = nuevo;
                    if (nuevo < 0.99f) FranjasAtenuadas++;
                }
            }
        }

        void RestaurarTodasLasFranjasInmediato()
        {
            if (atenuacionesFranjas.Count == 0)
            {
                FranjasAtenuadas = 0;
                return;
            }
            bufferFranjas.Clear();
            foreach (CaminoDeTinta c in atenuacionesFranjas.Keys)
                bufferFranjas.Add(c);
            for (int i = 0; i < bufferFranjas.Count; i++)
                if (bufferFranjas[i]) bufferFranjas[i].FijarAtenuacionVista(1f);
            atenuacionesFranjas.Clear();
            FranjasAtenuadas = 0;
        }

        bool EsShaderAceptado(Shader shader)
        {
            if (!shader) return false;
            if (cacheShaderAceptado.TryGetValue(shader, out bool aceptado)) return aceptado;
            string n = shader.name;
            aceptado = n == "PortSemblant/Grisalla" || n == "PortSemblant/SombraToldo";
            cacheShaderAceptado[shader] = aceptado;
            return aceptado;
        }

        void Recoger()
        {
            for (int i = 0; i < estorbos.Count; i++) Mostrar(estorbos[i]);
            estorbos.Clear();
            tieneModificados = false;
            Transform figura = gestor.Movimiento.transform;
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                // Lo impreso (letreros, la Silueta) y la gente nunca se borran: forman parte del juego.
                Material m = r.sharedMaterial;
                if (!m || !EsShaderAceptado(m.shader)) continue;

                bool farol = false, excluido = false;
                for (Transform t = r.transform; t; t = t.parent)
                {
                    farol |= t.name.StartsWith(PrefijoFarol, System.StringComparison.Ordinal);
                    excluido |= t == figura;
                }
                if (excluido) continue;

                excluido = r.GetComponentInParent<Animator>(true) ||
                           r.GetComponentInParent<HabitanteEnEscena>(true) ||
                           r.GetComponentInParent<Mercado.CompradorDelMercado>(true) ||
                           r.GetComponentInParent<Mercado.FiguranteConversacion>(true);
                if (excluido) continue;

                Bounds b = r.bounds;
                Vector3 t3 = b.size;
                bool delgado = t3.y > 1.2f && t3.x < OclusionCamara.AnchoDelgado && t3.z < OclusionCamara.AnchoDelgado;
                bool techoBajo = !farol && !delgado && t3.y < 1.3f && Mathf.Max(t3.x, t3.z) < 9f;
                // La cubierta de la nave, cuando la cámara sube por encima de ella.
                bool techoAlto = !farol && !delgado && !techoBajo && t3.y < 2.6f && Mathf.Max(t3.x, t3.z) < 9f;
                // Puestos y toldos enteros: mostrador, postes y tejado en una sola malla.
                bool cuerpo = !farol && !delgado && t3.y is > 1.3f and < 5.5f && Mathf.Max(t3.x, t3.z) < 9f;
                if (farol || delgado || techoBajo || techoAlto || cuerpo)
                {
                    bool movil = r.GetComponentInParent<SalidaDeMundo>(true) != null
                        || r.GetComponentInParent<Mercado.CosaTirable>(true) != null
                        || r.GetComponentInParent<Rigidbody>(true) != null;
                    estorbos.Add(new Estorbo
                    {
                        Malla = r,
                        Sombra = r.shadowCastingMode,
                        Farol = farol,
                        Delgado = delgado,
                        PuedeSerTecho = techoBajo || techoAlto,
                        UmbralTecho = techoBajo ? 1.7f : 4.5f,
                        PuedeSerCuerpo = cuerpo,
                        BoundsCache = b,
                        TieneBoundsCache = true,
                        Movil = movil,
                    });
                }
            }
        }

        void FijarHueco(Estorbo e, float hueco)
        {
            e.Hueco = hueco;
            if (!e.Malla) return;
            if (hueco <= 0.0001f)
            {
                e.Hueco = 0f;
                if (e.CreoBloquePropio)
                {
                    e.Malla.SetPropertyBlock(null);
                    e.CreoBloquePropio = false;
                    return;
                }
            }
            else if (!e.CreoBloquePropio && !e.Malla.HasPropertyBlock())
            {
                e.CreoBloquePropio = true;
            }
            bloque ??= new MaterialPropertyBlock();
            e.Malla.GetPropertyBlock(bloque);
            bloque.SetFloat(IdHueco, e.Hueco);
            e.Malla.SetPropertyBlock(bloque);
        }

        static void Apartar(Estorbo e)
        {
            if (e.Apartado) return;
            e.Apartado = true;
            if (e.Sombra == ShadowCastingMode.Off) e.Malla.forceRenderingOff = true;
            else e.Malla.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        static void RestaurarSombra(Estorbo e)
        {
            if (!e.Apartado) return;
            e.Apartado = false;
            if (!e.Malla) return;
            e.Malla.forceRenderingOff = false;
            e.Malla.shadowCastingMode = e.Sombra;
        }

        void Mostrar(Estorbo e)
        {
            if (e.Hueco > 0f) FijarHueco(e, 0f);
            RestaurarSombra(e);
        }
    }
}
