using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant
{
    /// <summary>
    /// Piscina fija en una única malla dinámica para las tres marcas de la lógica de la tinta:
    /// huellas de paso (regla 2), mancha en papel húmedo tras 4 s quieta (regla 3) y gotas de gesto (regla 4).
    /// No crea objetos en cada paso ni asigna memoria en ejecución, y proyecta cada esquina contra el suelo
    /// para no flotar nunca en rampas ni bordes.
    /// </summary>
    public sealed class MarcasDeTinta : MonoBehaviour
    {
        public const int MaximoHuellas = 36;
        public const int MaximoManchas = 6;
        public const int MaximoGotas = 24;

        const float VidaHuella = 12f;
        const float VidaManchaAlIrse = 12f;
        const float VidaGota = 0.65f;
        const float AlturaSobreSuelo = 0.015f;
        const float DesnivelMaximoEsquina = 0.085f;
        const float MinNormalY = 0.55f;

        struct Huella
        {
            public bool Activa;
            public Vector3 Centro;
            public Vector3 Normal;
            public Vector3 E0, E1, E2, E3;
            public float Edad;
            public float Carga;
            public float Semilla;
            public Color Tinte;
            public float IntensidadTinte;
        }

        struct Mancha
        {
            public bool Activa;
            public bool Creciendo;
            public Vector3 Centro;
            public Vector3 Normal;
            public Vector3 EjeX;
            public Vector3 EjeZ;
            public float RadioActual;
            public float RadioObjetivo;
            public float EdadTrasIrse;
            public float EdadCrecimiento;
            public float Carga;
            public float Semilla;
            public Color Tinte;
            public float IntensidadTinte;
            public Vector3[] Puntos; // 9 vértices (parche 3x3 proyectado)
        }

        struct Gota
        {
            public bool Activa;
            public Vector3 Posicion;
            public Vector3 Velocidad;
            public float Radio;
            public float Edad;
            public float Semilla;
            public Color Tinte;
            public float IntensidadTinte;
            public float SueloY;
        }

        [SerializeField] MeshFilter filtroMalla;

        readonly Huella[] huellas = new Huella[MaximoHuellas];
        readonly Mancha[] manchas = new Mancha[MaximoManchas];
        readonly Gota[] gotas = new Gota[MaximoGotas];
        readonly bool[] limpiaHuella = new bool[MaximoHuellas];
        readonly bool[] limpiaMancha = new bool[MaximoManchas];
        readonly bool[] limpiaGota = new bool[MaximoGotas];
        readonly RaycastHit[] impactos = new RaycastHit[16];

        Transform raizFigura;
        Camera camaraCacheada;
        Mesh malla;
        Vector3[] vertices;
        List<Vector4> datos;
        Color[] colores;
        int indiceHuella;
        int indiceMancha;
        int indiceGota;
        int manchaQuietaActiva = -1;
        float contadorSemilla = 1.7f;
        bool preparado;
        bool mallaTieneActivas;
        bool coloresSucios = true;
        bool manchaQuietaCambio;
        Vector3 ultimaPosMalla;
        Quaternion ultimaRotMalla;
        bool tieneTransformMalla;

        public int HuellasActivas
        {
            get
            {
                int n = 0;
                for (int i = 0; i < MaximoHuellas; i++) if (huellas[i].Activa) n++;
                return n;
            }
        }

        public int ManchasActivas
        {
            get
            {
                int n = 0;
                for (int i = 0; i < MaximoManchas; i++) if (manchas[i].Activa) n++;
                return n;
            }
        }

        public int GotasActivas
        {
            get
            {
                int n = 0;
                for (int i = 0; i < MaximoGotas; i++) if (gotas[i].Activa) n++;
                return n;
            }
        }

        public int TotalMarcasActivas => HuellasActivas + ManchasActivas + GotasActivas;
        public bool TieneManchaQuietaCreciendo => manchaQuietaActiva >= 0 && manchas[manchaQuietaActiva].Activa && manchas[manchaQuietaActiva].Creciendo;

        public bool TryObtenerHuellaActiva(int indiceActivo, out Vector3 centro, out Vector3[] esquinas, out float edad)
        {
            int visto = 0;
            for (int i = 0; i < MaximoHuellas; i++)
            {
                if (!huellas[i].Activa) continue;
                if (visto == indiceActivo)
                {
                    centro = huellas[i].Centro;
                    esquinas = new[] { huellas[i].E0, huellas[i].E1, huellas[i].E2, huellas[i].E3 };
                    edad = huellas[i].Edad;
                    return true;
                }
                visto++;
            }
            centro = Vector3.zero;
            esquinas = null;
            edad = 0f;
            return false;
        }

        public bool TryObtenerManchaActiva(int indiceActivo, out Vector3 centro, out float radio, out bool creciendo, out Vector3[] puntos)
        {
            int visto = 0;
            for (int i = 0; i < MaximoManchas; i++)
            {
                if (!manchas[i].Activa) continue;
                if (visto == indiceActivo)
                {
                    centro = manchas[i].Centro;
                    radio = manchas[i].RadioActual;
                    creciendo = manchas[i].Creciendo;
                    puntos = (Vector3[])manchas[i].Puntos.Clone();
                    return true;
                }
                visto++;
            }
            centro = Vector3.zero;
            radio = 0f;
            creciendo = false;
            puntos = null;
            return false;
        }

        public void ConfigurarEnEditor(MeshFilter mf) => filtroMalla = mf;

        public static Mesh CrearMallaVacia()
        {
            int totalVerts = MaximoHuellas * 4 + MaximoManchas * 9 + MaximoGotas * 4;
            int totalTris = (MaximoHuellas * 2 + MaximoManchas * 8 + MaximoGotas * 2) * 3;
            var v = new Vector3[totalVerts];
            var uv = new Vector2[totalVerts];
            var tris = new int[totalTris];
            var col = new Color[totalVerts];
            var d = new List<Vector4>(totalVerts);
            for (int i = 0; i < totalVerts; i++) d.Add(Vector4.zero);

            int baseV = 0;
            int q = 0;

            // Huellas (4 verts, 2 tris)
            for (int i = 0; i < MaximoHuellas; i++)
            {
                uv[baseV + 0] = new Vector2(0f, 0f);
                uv[baseV + 1] = new Vector2(1f, 0f);
                uv[baseV + 2] = new Vector2(0f, 1f);
                uv[baseV + 3] = new Vector2(1f, 1f);
                tris[q++] = baseV + 0; tris[q++] = baseV + 2; tris[q++] = baseV + 1;
                tris[q++] = baseV + 1; tris[q++] = baseV + 2; tris[q++] = baseV + 3;
                baseV += 4;
            }

            // Manchas (3x3 = 9 verts, 4 quads = 8 tris)
            for (int i = 0; i < MaximoManchas; i++)
            {
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 3; c++)
                        uv[baseV + r * 3 + c] = new Vector2(c * 0.5f, r * 0.5f);
                for (int r = 0; r < 2; r++)
                    for (int c = 0; c < 2; c++)
                    {
                        int a = baseV + r * 3 + c;
                        int b = a + 3;
                        tris[q++] = a; tris[q++] = b; tris[q++] = a + 1;
                        tris[q++] = a + 1; tris[q++] = b; tris[q++] = b + 1;
                    }
                baseV += 9;
            }

            // Gotas (4 verts, 2 tris)
            for (int i = 0; i < MaximoGotas; i++)
            {
                uv[baseV + 0] = new Vector2(0f, 0f);
                uv[baseV + 1] = new Vector2(1f, 0f);
                uv[baseV + 2] = new Vector2(0f, 1f);
                uv[baseV + 3] = new Vector2(1f, 1f);
                tris[q++] = baseV + 0; tris[q++] = baseV + 2; tris[q++] = baseV + 1;
                tris[q++] = baseV + 1; tris[q++] = baseV + 2; tris[q++] = baseV + 3;
                baseV += 4;
            }

            var m = new Mesh { name = "MarcasDeTinta", vertices = v, uv = uv, colors = col, triangles = tris };
            m.SetUVs(1, d);
            // Límites ajustados en reposo para no inflar la envolvente de la figura en editor ni en encuadres.
            m.bounds = new Bounds(new Vector3(0f, 0.05f, 0f), new Vector3(0.40f, 0.10f, 0.40f));
            return m;
        }

        public void AsegurarPreparado(Transform figuraRaiz)
        {
            raizFigura = figuraRaiz;
            if (preparado) return;
            if (!filtroMalla) filtroMalla = GetComponent<MeshFilter>();
            if (!filtroMalla) return;

            malla = CrearMallaVacia();
            malla.hideFlags = HideFlags.HideAndDontSave;
            malla.MarkDynamic();
            filtroMalla.sharedMesh = malla;

            int totalVerts = malla.vertexCount;
            vertices = new Vector3[totalVerts];
            colores = new Color[totalVerts];
            datos = new List<Vector4>(totalVerts);
            for (int i = 0; i < totalVerts; i++) datos.Add(Vector4.zero);
            for (int i = 0; i < MaximoManchas; i++) manchas[i].Puntos = new Vector3[9];
            coloresSucios = true;
            tieneTransformMalla = false;

            preparado = true;
        }

        void OnDestroy()
        {
            if (!malla) return;
            if (Application.isPlaying) Destroy(malla);
            else DestroyImmediate(malla);
        }

        public void LimpiarTodo()
        {
            for (int i = 0; i < MaximoHuellas; i++) huellas[i].Activa = false;
            for (int i = 0; i < MaximoManchas; i++) manchas[i].Activa = false;
            for (int i = 0; i < MaximoGotas; i++) gotas[i].Activa = false;
            manchaQuietaActiva = -1;
            coloresSucios = true;
            if (preparado) ReconstruirMalla();
        }

        /// <summary>Regla 2: estampa una huella en el punto de apoyo del pie, verificando suelo y bordes.</summary>
        public bool EstamparHuella(Vector3 posicionPie, Vector3 frente, float carga, Color tinte, float intensidadTinte, float escala = 1f)
        {
            if (!preparado) return false;
            if (!RayoSuelo(posicionPie, out Vector3 centro, out Vector3 normal)) return false;

            Vector3 dirFrente = Vector3.ProjectOnPlane(frente, normal);
            if (dirFrente.sqrMagnitude < 0.001f) dirFrente = Vector3.ProjectOnPlane(Vector3.forward, normal);
            dirFrente.Normalize();
            Vector3 dirDer = Vector3.Cross(normal, dirFrente).normalized;

            float c = Mathf.Clamp01(carga);
            // Tamaño real del pie (~24 cm de largo, ~12 cm de ancho).
            float semiancho = Mathf.Lerp(0.052f, 0.068f, c) * escala;
            float semilargo = Mathf.Lerp(0.105f, 0.125f, c) * escala;

            // Si una esquina cae fuera de un borde o escalón, encoge el tamaño; si sigue sin apoyo, no estampa.
            Vector3 e0 = default, e1 = default, e2 = default, e3 = default;
            bool apoyada = false;
            for (int intento = 0; intento < 3; intento++)
            {
                float factor = intento == 0 ? 1f : (intento == 1 ? 0.68f : 0.44f);
                float ax = semiancho * factor;
                float az = semilargo * factor;
                if (ProyectarEsquina(centro, normal, -dirDer * ax - dirFrente * az, out e0) &&
                    ProyectarEsquina(centro, normal, dirDer * ax - dirFrente * az, out e1) &&
                    ProyectarEsquina(centro, normal, -dirDer * ax + dirFrente * az, out e2) &&
                    ProyectarEsquina(centro, normal, dirDer * ax + dirFrente * az, out e3))
                {
                    apoyada = true;
                    break;
                }
            }
            if (!apoyada) return false;

            ref Huella h = ref huellas[indiceHuella];
            indiceHuella = (indiceHuella + 1) % MaximoHuellas;
            h.Activa = true;
            h.Centro = centro + normal * AlturaSobreSuelo;
            h.Normal = normal;
            h.E0 = e0;
            h.E1 = e1;
            h.E2 = e2;
            h.E3 = e3;
            h.Edad = 0f;
            h.Carga = c;
            h.Semilla = SiguienteSemilla();
            h.Tinte = tinte.linear;
            h.IntensidadTinte = Mathf.Clamp01(intensidadTinte);
            coloresSucios = true;
            return true;
        }

        /// <summary>Regla 3: hace crecer la mancha bajo el manto al permanecer quieta más de 4 s.</summary>
        public void ActualizarManchaQuieta(Vector3 centroFigura, float dt, float carga, Color tinte, float intensidadTinte, float escala = 1f)
        {
            if (!preparado) return;
            float radioMax = Mathf.Lerp(0.42f, 0.64f, Mathf.Clamp01(carga)) * escala;

            if (manchaQuietaActiva < 0 || !manchas[manchaQuietaActiva].Activa || !manchas[manchaQuietaActiva].Creciendo)
            {
                if (!RayoSuelo(centroFigura, out Vector3 centro, out Vector3 normal)) return;
                Vector3 ejeX = Vector3.ProjectOnPlane(Vector3.right, normal);
                if (ejeX.sqrMagnitude < 0.001f) ejeX = Vector3.ProjectOnPlane(Vector3.forward, normal);
                ejeX.Normalize();
                Vector3 ejeZ = Vector3.Cross(ejeX, normal).normalized;

                float radioInicial = 0.18f * escala;
                int slot = indiceMancha;
                if (!ProyectarParche(centro, normal, ejeX, ejeZ, radioInicial, manchas[slot].Puntos)) return;

                indiceMancha = (indiceMancha + 1) % MaximoManchas;
                manchaQuietaActiva = slot;
                ref Mancha m = ref manchas[slot];
                m.Activa = true;
                m.Creciendo = true;
                m.Centro = centro;
                m.Normal = normal;
                m.EjeX = ejeX;
                m.EjeZ = ejeZ;
                m.RadioActual = radioInicial;
                m.RadioObjetivo = radioMax;
                m.EdadTrasIrse = 0f;
                m.EdadCrecimiento = 0f;
                m.Carga = Mathf.Clamp01(carga);
                m.Semilla = SiguienteSemilla();
                m.Tinte = tinte.linear;
                m.IntensidadTinte = Mathf.Clamp01(intensidadTinte);
                coloresSucios = true;
                manchaQuietaCambio = true;
                return;
            }

            ref Mancha actual = ref manchas[manchaQuietaActiva];
            actual.EdadCrecimiento += dt;
            float nuevaCarga = Mathf.Lerp(actual.Carga, Mathf.Clamp01(carga), dt * 2f);
            if (Mathf.Abs(nuevaCarga - actual.Carga) > 0.002f)
            {
                actual.Carga = nuevaCarga;
                manchaQuietaCambio = true;
            }
            if (intensidadTinte > actual.IntensidadTinte)
            {
                actual.Tinte = tinte.linear;
                actual.IntensidadTinte = Mathf.Clamp01(intensidadTinte);
                coloresSucios = true;
                manchaQuietaCambio = true;
            }
            float siguienteRadio = Mathf.MoveTowards(actual.RadioActual, radioMax, dt * 0.12f * escala);
            if (siguienteRadio > actual.RadioActual + 0.012f)
            {
                // Solo crece si el borde exterior sigue teniendo suelo real (no desborda sobre el vacío).
                if (ProyectarParche(actual.Centro, actual.Normal, actual.EjeX, actual.EjeZ, siguienteRadio, actual.Puntos))
                {
                    actual.RadioActual = siguienteRadio;
                    manchaQuietaCambio = true;
                }
            }
        }

        /// <summary>Regla 3: al arrancar, la mancha quieta se queda atrás en el suelo y empieza a secarse.</summary>
        public void SoltarManchaQuieta()
        {
            if (manchaQuietaActiva >= 0 && manchas[manchaQuietaActiva].Activa)
                manchas[manchaQuietaActiva].Creciendo = false;
            manchaQuietaActiva = -1;
        }

        /// <summary>Regla 4: lanza pocas gotas nítidas en la dirección del gesto (nunca con ReducirMovimiento).</summary>
        public void Salpicar(Vector3 origen, Vector3 direccion, float fuerza, int cantidad, Color tinte, float intensidadTinte, float escala = 1f)
        {
            if (!preparado || cantidad <= 0) return;
            Vector3 dirBase = direccion.sqrMagnitude > 0.001f ? direccion.normalized : Vector3.forward;
            Vector3 lat = Vector3.Cross(Vector3.up, dirBase);
            if (lat.sqrMagnitude < 0.001f) lat = Vector3.right;
            lat.Normalize();

            float sueloY = raizFigura ? raizFigura.position.y + 0.02f : origen.y - 0.5f;
            int n = Mathf.Clamp(cantidad, 1, 6);
            for (int i = 0; i < n; i++)
            {
                float s = SiguienteSemilla();
                float spread = ((i / (float)Mathf.Max(1, n - 1)) - 0.5f) * 0.7f + (Mathf.Sin(s * 17.3f) * 0.18f);
                float arriba = 0.25f + (Mathf.Cos(s * 9.1f) * 0.5f + 0.5f) * 0.42f;
                Vector3 vel = (dirBase + lat * spread + Vector3.up * arriba).normalized * (fuerza * Mathf.Lerp(0.75f, 1.25f, (i % 3) * 0.5f) * escala);

                ref Gota g = ref gotas[indiceGota];
                indiceGota = (indiceGota + 1) % MaximoGotas;
                g.Activa = true;
                g.Posicion = origen + lat * (spread * 0.12f * escala) + Vector3.up * (Mathf.Sin(s * 5.7f) * 0.08f * escala);
                g.Velocidad = vel;
                g.Radio = Mathf.Lerp(0.022f, 0.042f, (Mathf.Sin(s * 13.7f) * 0.5f + 0.5f)) * escala;
                g.Edad = 0f;
                g.Semilla = s;
                g.Tinte = tinte.linear;
                g.IntensidadTinte = Mathf.Clamp01(intensidadTinte);
                g.SueloY = sueloY;
                coloresSucios = true;
            }
        }

        public void AvanzarYActualizarMalla(float dt, Camera camara = null)
        {
            if (!preparado) return;

            bool hayAlguna = false;
            bool necesitaReconstruir = manchaQuietaCambio || coloresSucios;
            manchaQuietaCambio = false;

            for (int i = 0; i < MaximoHuellas; i++)
            {
                if (!huellas[i].Activa) continue;
                huellas[i].Edad += dt;
                if (huellas[i].Edad >= VidaHuella) { huellas[i].Activa = false; coloresSucios = true; }
                else hayAlguna = true;
                necesitaReconstruir = true;
            }

            for (int i = 0; i < MaximoManchas; i++)
            {
                if (!manchas[i].Activa) continue;
                if (!manchas[i].Creciendo)
                {
                    manchas[i].EdadTrasIrse += dt;
                    if (manchas[i].EdadTrasIrse >= VidaManchaAlIrse) { manchas[i].Activa = false; coloresSucios = true; }
                    else hayAlguna = true;
                    necesitaReconstruir = true;
                }
                else hayAlguna = true;
            }

            for (int i = 0; i < MaximoGotas; i++)
            {
                if (!gotas[i].Activa) continue;
                gotas[i].Edad += dt;
                gotas[i].Velocidad += Vector3.down * (9.2f * dt);
                gotas[i].Velocidad *= Mathf.Exp(-1.6f * dt);
                gotas[i].Posicion += gotas[i].Velocidad * dt;
                if (gotas[i].Edad >= VidaGota || gotas[i].Posicion.y <= gotas[i].SueloY)
                {
                    gotas[i].Activa = false;
                    coloresSucios = true;
                }
                else hayAlguna = true;
                necesitaReconstruir = true;
            }

            if (!hayAlguna && !mallaTieneActivas) return;
            if (!necesitaReconstruir && tieneTransformMalla
                && (transform.position - ultimaPosMalla).sqrMagnitude < 1e-8f
                && Mathf.Abs(Quaternion.Dot(transform.rotation, ultimaRotMalla)) > 0.999999f)
                return;

            ReconstruirMalla(camara);
        }

        public void ReconstruirMalla(Camera camara = null)
        {
            if (!preparado) return;
            Matrix4x4 mInv = transform.worldToLocalMatrix;
            if (camara) camaraCacheada = camara;
            else if (!camaraCacheada) camaraCacheada = Camera.main;
            Vector3 camDir = camaraCacheada ? camaraCacheada.transform.forward : Vector3.forward;

            int baseV = 0;
            bool hayActivas = false;

            // 1. Huellas
            for (int i = 0; i < MaximoHuellas; i++)
            {
                if (!huellas[i].Activa)
                {
                    if (!limpiaHuella[i]) { AnularVerts(baseV, 4); limpiaHuella[i] = true; }
                    baseV += 4;
                    continue;
                }
                limpiaHuella[i] = false;
                hayActivas = true;
                ref Huella h = ref huellas[i];
                vertices[baseV + 0] = mInv.MultiplyPoint3x4(h.E0);
                vertices[baseV + 1] = mInv.MultiplyPoint3x4(h.E1);
                vertices[baseV + 2] = mInv.MultiplyPoint3x4(h.E2);
                vertices[baseV + 3] = mInv.MultiplyPoint3x4(h.E3);
                var d = new Vector4(0f, h.Carga, Mathf.Clamp01(h.Edad / VidaHuella), h.Semilla);
                var c = new Color(h.Tinte.r, h.Tinte.g, h.Tinte.b, h.IntensidadTinte);
                for (int k = 0; k < 4; k++) { datos[baseV + k] = d; colores[baseV + k] = c; }
                baseV += 4;
            }

            // 2. Manchas quietas (parches 3x3)
            for (int i = 0; i < MaximoManchas; i++)
            {
                if (!manchas[i].Activa)
                {
                    if (!limpiaMancha[i]) { AnularVerts(baseV, 9); limpiaMancha[i] = true; }
                    baseV += 9;
                    continue;
                }
                limpiaMancha[i] = false;
                hayActivas = true;
                ref Mancha m = ref manchas[i];
                float edadNorm = m.Creciendo ? 0.08f : Mathf.Clamp01(0.08f + (m.EdadTrasIrse / VidaManchaAlIrse) * 0.92f);
                var d = new Vector4(0.5f, m.Carga, edadNorm, m.Semilla);
                var c = new Color(m.Tinte.r, m.Tinte.g, m.Tinte.b, m.IntensidadTinte);
                for (int k = 0; k < 9; k++)
                {
                    vertices[baseV + k] = mInv.MultiplyPoint3x4(m.Puntos[k]);
                    datos[baseV + k] = d;
                    colores[baseV + k] = c;
                }
                baseV += 9;
            }

            // 3. Gotas de gesto (billboards alargados en la dirección de su velocidad)
            for (int i = 0; i < MaximoGotas; i++)
            {
                if (!gotas[i].Activa)
                {
                    if (!limpiaGota[i]) { AnularVerts(baseV, 4); limpiaGota[i] = true; }
                    baseV += 4;
                    continue;
                }
                limpiaGota[i] = false;
                hayActivas = true;
                ref Gota g = ref gotas[i];
                Vector3 ejeY = g.Velocidad.sqrMagnitude > 0.01f ? g.Velocidad.normalized : Vector3.up;
                Vector3 ejeX = Vector3.Cross(camDir, ejeY);
                if (ejeX.sqrMagnitude < 0.001f) ejeX = Vector3.right;
                ejeX.Normalize();
                float r = g.Radio;
                float estira = 1f + Mathf.Clamp(g.Velocidad.magnitude * 0.22f, 0f, 1.3f);
                Vector3 dx = ejeX * r;
                Vector3 dy = ejeY * (r * estira);
                Vector3 p = g.Posicion;
                vertices[baseV + 0] = mInv.MultiplyPoint3x4(p - dx - dy);
                vertices[baseV + 1] = mInv.MultiplyPoint3x4(p + dx - dy);
                vertices[baseV + 2] = mInv.MultiplyPoint3x4(p - dx + dy);
                vertices[baseV + 3] = mInv.MultiplyPoint3x4(p + dx + dy);
                var d = new Vector4(1f, 1f, Mathf.Clamp01(g.Edad / VidaGota), g.Semilla);
                var c = new Color(g.Tinte.r, g.Tinte.g, g.Tinte.b, g.IntensidadTinte);
                for (int k = 0; k < 4; k++) { datos[baseV + k] = d; colores[baseV + k] = c; }
                baseV += 4;
            }

            malla.SetVertices(vertices);
            if (coloresSucios)
            {
                malla.SetColors(colores);
                coloresSucios = false;
            }
            malla.SetUVs(1, datos);
            ultimaPosMalla = transform.position;
            ultimaRotMalla = transform.rotation;
            tieneTransformMalla = true;
            if (hayActivas != mallaTieneActivas)
            {
                mallaTieneActivas = hayActivas;
                malla.bounds = hayActivas
                    ? new Bounds(Vector3.zero, Vector3.one * 90f)
                    : new Bounds(new Vector3(0f, 0.05f, 0f), new Vector3(0.40f, 0.10f, 0.40f));
            }
        }

        void AnularVerts(int inicio, int cantidad)
        {
            for (int k = 0; k < cantidad; k++)
            {
                vertices[inicio + k] = Vector3.zero;
                datos[inicio + k] = new Vector4(0f, 0f, 1f, 0f);
                colores[inicio + k] = Color.clear;
            }
        }

        bool RayoSuelo(Vector3 punto, out Vector3 impacto, out Vector3 normal)
        {
            // Usa todas las capas porque las rampas de Ciudad Alta viven en Ignore Raycast.
            int n = Physics.RaycastNonAlloc(
                punto + Vector3.up * 0.65f,
                Vector3.down,
                impactos,
                1.35f,
                ~0,
                QueryTriggerInteraction.Ignore);

            float menor = float.MaxValue;
            bool ok = false;
            impacto = Vector3.zero;
            normal = Vector3.up;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = impactos[i];
                if (!h.collider || h.collider.isTrigger) continue;
                if (raizFigura && h.collider.transform.IsChildOf(raizFigura)) continue;
                if (h.normal.y < MinNormalY) continue;
                if (h.distance < menor)
                {
                    menor = h.distance;
                    impacto = h.point;
                    normal = h.normal;
                    ok = true;
                }
            }
            return ok;
        }

        bool ProyectarEsquina(Vector3 centro, Vector3 normalCentro, Vector3 desplazamientoPlano, out Vector3 resultado)
        {
            Vector3 esperado = centro + desplazamientoPlano;
            if (!RayoSuelo(esperado, out Vector3 hit, out Vector3 hitNormal))
            {
                resultado = Vector3.zero;
                return false;
            }
            // Comprueba que la esquina no cae en un bordillo ni queda flotando sobre un hueco.
            if (Mathf.Abs(hit.y - esperado.y) > DesnivelMaximoEsquina)
            {
                resultado = Vector3.zero;
                return false;
            }
            resultado = hit + hitNormal * AlturaSobreSuelo;
            return true;
        }

        bool ProyectarParche(Vector3 centro, Vector3 normal, Vector3 ejeX, Vector3 ejeZ, float radio, Vector3[] destino)
        {
            for (int r = 0; r < 3; r++)
            {
                float fz = (r - 1) * radio;
                for (int c = 0; c < 3; c++)
                {
                    float fx = (c - 1) * radio;
                    if (!ProyectarEsquina(centro, normal, ejeX * fx + ejeZ * fz, out Vector3 pt))
                        return false;
                    destino[r * 3 + c] = pt;
                }
            }
            return true;
        }

        float SiguienteSemilla()
        {
            contadorSemilla += 3.17f;
            if (contadorSemilla > 997f) contadorSemilla -= 990f;
            return contadorSemilla;
        }
    }
}
