using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Rastro temporal de tinta sobre el suelo que deja la sartén muda al huir rodando.
    /// Usa una única malla dinámica con piscina fija, sin asignaciones por fotograma y con
    /// respaldo de altura si no hay colisionador bajo la sartén.
    /// </summary>
    public sealed class RastroDeTintaSarten : MonoBehaviour
    {
        public const int MaximoMarcas = 48;
        public const float DistanciaEntreMarcas = 0.35f;
        public const float VidaMarca = 7.0f;
        public const float AlturaSobreSuelo = 0.015f;
        public const float AlturaRespaldoSuelo = 0.02f;

        const float MinNormalY = 0.55f;
        const float EpsilonDistancia = 0.0001f;
        const float FactorAnchoContrasteAlto = 1.38f;
        const float FactorLargoContrasteAlto = 1.08f;
        const float OpacidadNormal = 0.86f;
        const float OpacidadContrasteAlto = 1.0f;

        static readonly int IdOpacidad = Shader.PropertyToID("_Opacidad");

        struct Marca
        {
            public bool Activa;
            public bool EsRebote;
            public Vector3 Centro;
            public Vector3 EjeAncho;
            public Vector3 EjeLargo;
            public float SemianchoBase;
            public float SemilargoBase;
            public float Edad;
            public float CargaBase;
            public float Semilla;
        }

        readonly Marca[] marcas = new Marca[MaximoMarcas];
        readonly bool[] limpia = new bool[MaximoMarcas];
        readonly RaycastHit[] impactos = new RaycastHit[16];

        MeshFilter filtroMalla;
        MeshRenderer renderizador;
        Mesh malla;
        Material material;
        Transform ignorarColision;

        Vector3[] vertices;
        List<Vector4> datos;

        int marcasActivas;
        int indiceEscritura;
        float contadorSemilla = 2.31f;
        bool tieneUltimaPosicion;
        Vector3 ultimaPosicion;
        Vector3 ultimaDireccion = Vector3.forward;
        float distanciaAcumulada;

        bool preparado;
        bool mallaTieneActivas;
        bool mallaSucia;
        bool ultimoContrasteAlto;
        bool ultimoReducirMovimiento;

        public int MarcasActivas => marcasActivas;
        public Mesh Malla => malla;
        public Material MaterialRastro => material;
        public int EscriturasDeMalla { get; private set; }

        void Awake() => AsegurarPreparado();

        void OnDestroy() => LiberarRecursos();

        public void AsegurarPreparado(Transform raizAIgnorar = null)
        {
            if (raizAIgnorar) ignorarColision = raizAIgnorar;
            if (preparado) return;

            filtroMalla = GetComponent<MeshFilter>();
            if (!filtroMalla) filtroMalla = gameObject.AddComponent<MeshFilter>();

            renderizador = GetComponent<MeshRenderer>();
            if (!renderizador) renderizador = gameObject.AddComponent<MeshRenderer>();

            malla = CrearMallaVacia();
            malla.hideFlags = HideFlags.HideAndDontSave;
            malla.MarkDynamic();
            filtroMalla.sharedMesh = malla;

            Shader sh = Shader.Find("PortSemblant/MarcaDeTintaSuelo");
            if (!sh) sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) sh = Shader.Find("Sprites/Default");
            if (sh)
            {
                material = new Material(sh)
                {
                    name = "MatRastroSarten",
                    hideFlags = HideFlags.HideAndDontSave,
                };
                AplicarOpacidadMaterial(OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto);
            }

            renderizador.sharedMaterial = material;
            renderizador.shadowCastingMode = ShadowCastingMode.Off;
            renderizador.receiveShadows = false;
            renderizador.lightProbeUsage = LightProbeUsage.Off;
            renderizador.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderizador.enabled = false;

            int totalVerts = MaximoMarcas * 4;
            vertices = new Vector3[totalVerts];
            datos = new List<Vector4>(totalVerts);
            for (int i = 0; i < totalVerts; i++)
                datos.Add(new Vector4(0f, 0f, 1f, 0f));

            for (int i = 0; i < MaximoMarcas; i++)
                limpia[i] = true;

            ultimoContrasteAlto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            ultimoReducirMovimiento = OpcionesDelJuego.ReducirMovimiento;
            preparado = true;
        }

        public void FijarTransformIgnorado(Transform raizAIgnorar) => ignorarColision = raizAIgnorar;

        public void Limpiar()
        {
            tieneUltimaPosicion = false;
            distanciaAcumulada = 0f;
            ultimaDireccion = Vector3.forward;

            if (marcasActivas == 0 && !mallaTieneActivas)
                return;

            for (int i = 0; i < MaximoMarcas; i++)
                marcas[i].Activa = false;
            marcasActivas = 0;
            indiceEscritura = 0;
            mallaSucia = true;

            if (preparado)
                SincronizarMalla();
        }

        /// <summary>Avanza la vida de las marcas activas según el tiempo del juego (se detiene en pausa).</summary>
        public void Avanzar(float dt)
        {
            if (dt <= 0f) return;
            if (!preparado) return;

            AvanzarTiempoInterno(dt);
            SincronizarMalla();
        }

        /// <summary>
        /// Registra un paso de la sartén rodante: estampa una marca cada 0,35 m recorridos
        /// o una mancha más ancha de inmediato al rebotar.
        /// </summary>
        public void RegistrarPaso(Vector3 pos, Vector3 dir, bool rebote)
        {
            AsegurarPreparado();
            if (RegistrarPasoInterno(pos, dir, rebote))
                SincronizarMalla();
        }

        /// <summary>Destruye la malla dinámica y el material creados en ejecución.</summary>
        public void LiberarRecursos()
        {
            tieneUltimaPosicion = false;
            distanciaAcumulada = 0f;
            for (int i = 0; i < MaximoMarcas; i++)
            {
                marcas[i].Activa = false;
                limpia[i] = true;
            }
            marcasActivas = 0;
            indiceEscritura = 0;

            if (filtroMalla) filtroMalla.sharedMesh = null;
            if (renderizador)
            {
                renderizador.sharedMaterial = null;
                renderizador.enabled = false;
            }

            DestruirObjeto(ref malla);
            DestruirObjeto(ref material);

            preparado = false;
            mallaTieneActivas = false;
            mallaSucia = false;
        }

        /// <summary>Consulta una marca activa sin reservar memoria (útil para verificación).</summary>
        public bool TryObtenerMarcaActiva(
            int indiceActivo,
            out Vector3 centro,
            out float ancho,
            out float largo,
            out float edad,
            out bool esRebote)
        {
            bool contrasteAlto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            int visto = 0;

            for (int i = 0; i < MaximoMarcas; i++)
            {
                if (!marcas[i].Activa) continue;
                if (visto == indiceActivo)
                {
                    ref Marca m = ref marcas[i];
                    float escala = EscalaActual(m.Edad, reducir);
                    centro = m.Centro;
                    ancho = m.SemianchoBase * 2f * escala * (contrasteAlto ? FactorAnchoContrasteAlto : 1f);
                    largo = m.SemilargoBase * 2f * escala * (contrasteAlto ? FactorLargoContrasteAlto : 1f);
                    edad = m.Edad;
                    esRebote = m.EsRebote;
                    return true;
                }
                visto++;
            }

            centro = Vector3.zero;
            ancho = 0f;
            largo = 0f;
            edad = 0f;
            esRebote = false;
            return false;
        }

        internal void AvanzarTiempoInterno(float dt)
        {
            if (dt <= 0f || !preparado) return;

            bool contrasteAlto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (contrasteAlto != ultimoContrasteAlto)
            {
                ultimoContrasteAlto = contrasteAlto;
                AplicarOpacidadMaterial(contrasteAlto);
                if (marcasActivas > 0) mallaSucia = true;
            }

            if (reducir != ultimoReducirMovimiento)
            {
                ultimoReducirMovimiento = reducir;
                if (marcasActivas > 0) mallaSucia = true;
            }

            if (marcasActivas == 0) return;

            bool algunaExpiro = false;
            for (int i = 0; i < MaximoMarcas; i++)
            {
                if (!marcas[i].Activa) continue;
                marcas[i].Edad += dt;
                if (marcas[i].Edad >= VidaMarca)
                {
                    marcas[i].Activa = false;
                    marcasActivas--;
                    algunaExpiro = true;
                }
            }

            // Con movimiento reducido las marcas activas permanecen fijas hasta caducar.
            if (algunaExpiro || (!reducir && marcasActivas > 0))
                mallaSucia = true;
        }

        internal bool RegistrarPasoInterno(Vector3 pos, Vector3 dir, bool rebote)
        {
            if (!preparado) return false;

            Vector3 dirPlana = new Vector3(dir.x, 0f, dir.z);
            bool tieneDirExplicita = dirPlana.sqrMagnitude > 0.0001f;
            if (tieneDirExplicita)
            {
                dirPlana.Normalize();
                ultimaDireccion = dirPlana;
            }

            if (rebote)
            {
                Vector3 dirRebote = tieneDirExplicita ? dirPlana : ultimaDireccion;
                EstamparMarca(pos, dirRebote, esRebote: true);
                tieneUltimaPosicion = true;
                ultimaPosicion = pos;
                distanciaAcumulada = 0f;
                return true;
            }

            if (!tieneUltimaPosicion)
            {
                tieneUltimaPosicion = true;
                ultimaPosicion = pos;
                distanciaAcumulada = 0f;
                return false;
            }

            Vector3 delta = pos - ultimaPosicion;
            delta.y = 0f;
            float dist = delta.magnitude;
            if (dist <= 0.0001f)
                return false;

            Vector3 dirPaso = tieneDirExplicita ? dirPlana : (delta / dist);
            ultimaDireccion = dirPaso;

            float totalAcum = distanciaAcumulada + dist;
            bool creoAlguna = false;

            if (totalAcum + EpsilonDistancia >= DistanciaEntreMarcas)
            {
                int cuantasTotales = Mathf.FloorToInt((totalAcum + EpsilonDistancia) / DistanciaEntreMarcas);
                int saltar = cuantasTotales > MaximoMarcas ? cuantasTotales - MaximoMarcas : 0;
                float recorrido = 0f;

                if (saltar > 0)
                {
                    recorrido = saltar * DistanciaEntreMarcas - distanciaAcumulada;
                    distanciaAcumulada = 0f;
                }

                int cuantasAEstampar = cuantasTotales - saltar;
                for (int i = 0; i < cuantasAEstampar; i++)
                {
                    float falta = DistanciaEntreMarcas - distanciaAcumulada;
                    recorrido += falta;
                    float t = Mathf.Clamp01(recorrido / dist);
                    Vector3 punto = Vector3.Lerp(ultimaPosicion, pos, t);
                    EstamparMarca(punto, dirPaso, esRebote: false);
                    distanciaAcumulada = 0f;
                    creoAlguna = true;
                }

                distanciaAcumulada = Mathf.Max(0f, totalAcum - cuantasTotales * DistanciaEntreMarcas);
            }
            else
            {
                distanciaAcumulada = totalAcum;
            }

            ultimaPosicion = pos;
            return creoAlguna;
        }

        internal void SincronizarMalla()
        {
            if (!preparado || !mallaSucia) return;
            ReconstruirMalla();
        }

        void EstamparMarca(Vector3 pos, Vector3 dirPlana, bool esRebote)
        {
            ObtenerSuelo(pos, out Vector3 centro, out Vector3 normal);

            Vector3 ejeLargo = Vector3.ProjectOnPlane(dirPlana, normal);
            if (ejeLargo.sqrMagnitude < 0.0001f) ejeLargo = Vector3.ProjectOnPlane(Vector3.forward, normal);
            if (ejeLargo.sqrMagnitude < 0.0001f) ejeLargo = Vector3.right;
            ejeLargo.Normalize();

            float semilla = SiguienteSemilla();
            float r1 = Mathf.Sin(semilla * 1.73f);
            float r2 = Mathf.Cos(semilla * 2.91f);
            float r3 = Mathf.Sin(semilla * 4.37f);

            // Pequeña variación orgánica de ángulo y asiento para que no parezcan sellos repetidos.
            ejeLargo = (Quaternion.AngleAxis(r1 * (esRebote ? 18f : 8f), normal) * ejeLargo).normalized;
            Vector3 ejeAncho = Vector3.Cross(normal, ejeLargo);
            if (ejeAncho.sqrMagnitude < 0.0001f) ejeAncho = Vector3.right;
            ejeAncho.Normalize();

            centro += ejeAncho * (r2 * (esRebote ? 0.02f : 0.028f));

            ref Marca m = ref marcas[indiceEscritura];
            indiceEscritura = (indiceEscritura + 1) % MaximoMarcas;
            if (!m.Activa) marcasActivas++;

            m.Activa = true;
            m.EsRebote = esRebote;
            m.Centro = centro;
            m.EjeAncho = ejeAncho;
            m.EjeLargo = ejeLargo;
            m.Edad = 0f;
            m.Semilla = semilla;

            if (esRebote)
            {
                m.SemianchoBase = 0.285f + r2 * 0.030f;
                m.SemilargoBase = 0.315f + r3 * 0.035f;
                m.CargaBase = 0.84f;
            }
            else
            {
                m.SemianchoBase = 0.125f + r2 * 0.020f;
                m.SemilargoBase = 0.245f + r3 * 0.032f;
                m.CargaBase = 0.62f + (r1 * 0.5f + 0.5f) * 0.12f;
            }

            mallaSucia = true;
        }

        void ReconstruirMalla()
        {
            bool contrasteAlto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (contrasteAlto != ultimoContrasteAlto)
            {
                ultimoContrasteAlto = contrasteAlto;
                AplicarOpacidadMaterial(contrasteAlto);
            }
            ultimoReducirMovimiento = reducir;

            Matrix4x4 mInv = transform.worldToLocalMatrix;
            float factorAncho = contrasteAlto ? FactorAnchoContrasteAlto : 1f;
            float factorLargo = contrasteAlto ? FactorLargoContrasteAlto : 1f;

            bool hayActivas = false;
            Vector3 minLocal = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Vector3 maxLocal = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);

            int baseV = 0;
            for (int i = 0; i < MaximoMarcas; i++)
            {
                if (!marcas[i].Activa)
                {
                    if (!limpia[i])
                    {
                        AnularVerts(baseV);
                        limpia[i] = true;
                    }
                    baseV += 4;
                    continue;
                }

                limpia[i] = false;
                hayActivas = true;

                ref Marca m = ref marcas[i];
                float u = Mathf.Clamp01(m.Edad / VidaMarca);
                float escala = EscalaActual(m.Edad, reducir);

                Vector3 dx = m.EjeAncho * (m.SemianchoBase * escala * factorAncho);
                Vector3 dz = m.EjeLargo * (m.SemilargoBase * escala * factorLargo);
                Vector3 c = m.Centro;

                Vector3 p0 = mInv.MultiplyPoint3x4(c - dx - dz);
                Vector3 p1 = mInv.MultiplyPoint3x4(c + dx - dz);
                Vector3 p2 = mInv.MultiplyPoint3x4(c - dx + dz);
                Vector3 p3 = mInv.MultiplyPoint3x4(c + dx + dz);

                vertices[baseV + 0] = p0;
                vertices[baseV + 1] = p1;
                vertices[baseV + 2] = p2;
                vertices[baseV + 3] = p3;

                ExpandirLimites(p0, ref minLocal, ref maxLocal);
                ExpandirLimites(p1, ref minLocal, ref maxLocal);
                ExpandirLimites(p2, ref minLocal, ref maxLocal);
                ExpandirLimites(p3, ref minLocal, ref maxLocal);

                float tipo = m.EsRebote ? 0.5f : 0f;
                float cargaBase = contrasteAlto ? 1.0f : m.CargaBase;
                float carga = reducir ? cargaBase : cargaBase * Mathf.Lerp(1f, 0.32f, u);
                float edadShader = reducir
                    ? 0.08f
                    : Mathf.Lerp(m.EsRebote ? 0.08f : 0.06f, 1.0f, u);

                var d = new Vector4(tipo, carga, edadShader, m.Semilla);
                datos[baseV + 0] = d;
                datos[baseV + 1] = d;
                datos[baseV + 2] = d;
                datos[baseV + 3] = d;

                baseV += 4;
            }

            malla.SetVertices(vertices);
            malla.SetUVs(1, datos);

            if (hayActivas)
            {
                Vector3 centroB = (minLocal + maxLocal) * 0.5f;
                Vector3 tamB = (maxLocal - minLocal) + new Vector3(0.4f, 0.4f, 0.4f);
                malla.bounds = new Bounds(centroB, tamB);
            }
            else
            {
                malla.bounds = new Bounds(Vector3.zero, new Vector3(0.2f, 0.1f, 0.2f));
            }

            mallaTieneActivas = hayActivas;
            if (renderizador) renderizador.enabled = hayActivas;
            mallaSucia = false;
            EscriturasDeMalla++;
        }

        void ObtenerSuelo(Vector3 pos, out Vector3 centro, out Vector3 normal)
        {
            Vector3 origen = new Vector3(pos.x, pos.y + 0.65f, pos.z);
            int n = Physics.RaycastNonAlloc(
                origen,
                Vector3.down,
                impactos,
                2.0f,
                OclusionCamara.MascaraPorDefecto,
                QueryTriggerInteraction.Ignore);

            float menor = float.MaxValue;
            bool hallado = false;
            Vector3 impacto = Vector3.zero;
            normal = Vector3.up;

            for (int i = 0; i < n; i++)
            {
                RaycastHit h = impactos[i];
                if (!h.collider || h.collider.isTrigger) continue;
                if (ignorarColision && (h.collider.transform == ignorarColision || h.collider.transform.IsChildOf(ignorarColision)))
                    continue;
                if (h.normal.y < MinNormalY) continue;
                if (h.point.y > pos.y + 0.35f) continue;
                if (h.distance < menor)
                {
                    menor = h.distance;
                    impacto = h.point;
                    normal = h.normal;
                    hallado = true;
                }
            }

            if (hallado)
            {
                centro = impacto + normal * AlturaSobreSuelo;
            }
            else
            {
                normal = Vector3.up;
                centro = new Vector3(pos.x, AlturaRespaldoSuelo, pos.z);
            }
        }

        void AnularVerts(int inicio)
        {
            var vacio = new Vector4(0f, 0f, 1f, 0f);
            for (int k = 0; k < 4; k++)
            {
                vertices[inicio + k] = Vector3.zero;
                datos[inicio + k] = vacio;
            }
        }

        void AplicarOpacidadMaterial(bool contrasteAlto)
        {
            if (material && material.HasProperty(IdOpacidad))
                material.SetFloat(IdOpacidad, contrasteAlto ? OpacidadContrasteAlto : OpacidadNormal);
        }

        float SiguienteSemilla()
        {
            contadorSemilla += 3.17f;
            if (contadorSemilla > 997f) contadorSemilla -= 990f;
            return contadorSemilla;
        }

        static float EscalaActual(float edad, bool reducir)
        {
            if (reducir) return 1f;
            float u = Mathf.Clamp01(edad / VidaMarca);
            return Mathf.Lerp(1f, 0.38f, u);
        }

        static void ExpandirLimites(Vector3 p, ref Vector3 min, ref Vector3 max)
        {
            if (p.x < min.x) min.x = p.x;
            if (p.y < min.y) min.y = p.y;
            if (p.z < min.z) min.z = p.z;
            if (p.x > max.x) max.x = p.x;
            if (p.y > max.y) max.y = p.y;
            if (p.z > max.z) max.z = p.z;
        }

        static Mesh CrearMallaVacia()
        {
            int totalVerts = MaximoMarcas * 4;
            int totalTris = MaximoMarcas * 6;
            var v = new Vector3[totalVerts];
            var uv = new Vector2[totalVerts];
            var tris = new int[totalTris];
            var col = new Color[totalVerts];
            var d = new List<Vector4>(totalVerts);

            for (int i = 0; i < totalVerts; i++)
            {
                col[i] = Color.clear;
                d.Add(new Vector4(0f, 0f, 1f, 0f));
            }

            int baseV = 0;
            int q = 0;
            for (int i = 0; i < MaximoMarcas; i++)
            {
                uv[baseV + 0] = new Vector2(0f, 0f);
                uv[baseV + 1] = new Vector2(1f, 0f);
                uv[baseV + 2] = new Vector2(0f, 1f);
                uv[baseV + 3] = new Vector2(1f, 1f);

                tris[q++] = baseV + 0;
                tris[q++] = baseV + 2;
                tris[q++] = baseV + 1;
                tris[q++] = baseV + 1;
                tris[q++] = baseV + 2;
                tris[q++] = baseV + 3;
                baseV += 4;
            }

            var m = new Mesh
            {
                name = "RastroDeTintaSarten",
                vertices = v,
                uv = uv,
                colors = col,
                triangles = tris,
            };
            m.SetUVs(1, d);
            m.bounds = new Bounds(Vector3.zero, new Vector3(0.2f, 0.1f, 0.2f));
            return m;
        }

        static void DestruirObjeto<T>(ref T obj) where T : UnityEngine.Object
        {
            if (!obj) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
            obj = null;
        }
    }
}
