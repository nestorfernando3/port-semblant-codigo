using System;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado
{
    public enum TipoSorpresaMercado
    {
        Ninguna = 0,
        NaranjasRodando = 1,
        GatoCorriendo = 2,
        DurmienteBosteza = 3,
        TorreCajasCae = 4,
        PezSalta = 5,
        CangrejoLateral = 6,
        ZapatoViejo = 7,
        BotellaRodando = 8,
        PajarosAlVuelo = 9,
        OllaRodando = 10,
        ChorroBarril = 11,
        NubeDeSal = 12,
    }

    /// <summary>
    /// Sorpresa física y visual pintada en PortSemblant/Grisalla que brota al tirar de un escondite del Mercado.
    /// Hay doce tipos distintos; cada uno responde en el mismo fotograma y puede repetirse al volver a tirar.
    /// </summary>
    public sealed class SorpresaDeEscondite : MonoBehaviour
    {
        [SerializeField] TipoSorpresaMercado tipo = TipoSorpresaMercado.NaranjasRodando;
        [SerializeField] GameObject prefabObjeto;
        [SerializeField] Vector3 origenLocal = new(0f, 0.35f, 0f);
        [SerializeField] float alturaLanzamiento = 0f;

        sealed class PiezaMovil
        {
            public Transform T;
            public Vector3 Pos;
            public Vector3 Vel;
            public Vector3 Giro;
            public float EscalaBase;
            public float Fase;
            public int Rebotes;
        }

        Transform contenedor;
        PiezaMovil[] piezas = Array.Empty<PiezaMovil>();
        Material[] materialesPropios = Array.Empty<Material>();

        // Para el durmiente que bosteza: torso, cabeza y dos brazos articulados.
        Transform durmienteTorso;
        Transform durmienteBrazoI;
        Transform durmienteBrazoD;
        Transform[] durmienteAros = Array.Empty<Transform>();

        bool construida;
        bool activa;
        float reloj;
        float duracion = 3.2f;
        Vector3 dirBase = Vector3.forward;
        int semilla;

        public TipoSorpresaMercado Tipo => tipo;
        public bool Activa => activa;
        public bool SuprimidaPorBusqueda { get; set; }
        public int VecesDisparada { get; private set; }

        public void ConfigurarEnEditor(TipoSorpresaMercado nuevoTipo, GameObject prefab, Vector3 origen, float alturaExtra = 0f)
        {
            tipo = nuevoTipo;
            prefabObjeto = prefab;
            origenLocal = origen;
            alturaLanzamiento = alturaExtra;
        }

        void OnDestroy()
        {
            for (int i = 0; i < materialesPropios.Length; i++)
                if (materialesPropios[i]) Destroy(materialesPropios[i]);
        }

        public bool Disparar(Vector3 direccionHaciaAfuera)
        {
            if (tipo == TipoSorpresaMercado.Ninguna || SuprimidaPorBusqueda) return false;
            AsegurarConstruida();

            dirBase = direccionHaciaAfuera;
            dirBase.y = 0f;
            if (dirBase.sqrMagnitude < 0.001f) dirBase = transform.forward;
            dirBase.Normalize();

            VecesDisparada++;
            semilla = unchecked(GetInstanceID() * 31 + VecesDisparada * 173);
            activa = true;
            reloj = 0f;
            contenedor.gameObject.SetActive(true);

            InicializarMovimiento();
            // Primer paso inmediato para que ya en el mismo fotograma sea visible el brote (< 0,1 s).
            Avanzar(0.03f);
            return true;
        }

        public void Actualizar(float dt)
        {
            if (!activa) return;
            Avanzar(dt);
        }

        public void OcultarInmediato()
        {
            activa = false;
            reloj = 0f;
            if (contenedor) contenedor.gameObject.SetActive(false);
        }

        void AsegurarConstruida()
        {
            if (construida) return;
            construida = true;

            contenedor = new GameObject("Sorpresa_" + tipo).transform;
            contenedor.SetParent(transform, false);
            contenedor.localPosition = Vector3.zero;

            Shader sh = Shader.Find("PortSemblant/Grisalla");
            Material CrearMat(string nombre, float valor, int pigmento = 1)
            {
                var m = new Material(sh) { name = nombre, hideFlags = HideFlags.HideAndDontSave };
                m.SetFloat("_Valor", valor);
                m.SetFloat("_Pigmento", pigmento);
                m.enableInstancing = true;
                Array.Resize(ref materialesPropios, materialesPropios.Length + 1);
                materialesPropios[materialesPropios.Length - 1] = m;
                return m;
            }

            switch (tipo)
            {
                case TipoSorpresaMercado.NaranjasRodando:
                {
                    Material matNaranja = CrearMat("MatSorpresaNaranja", 0.72f, 2);
                    piezas = new PiezaMovil[6];
                    for (int i = 0; i < piezas.Length; i++)
                    {
                        var g = CrearPrimitiva(PrimitiveType.Sphere, "Naranja_" + i, matNaranja, 0.16f);
                        piezas[i] = new PiezaMovil { T = g, EscalaBase = 0.15f + (i % 3) * 0.018f, Fase = i * 1.1f };
                    }
                    duracion = 3.6f;
                    break;
                }
                case TipoSorpresaMercado.GatoCorriendo:
                {
                    Transform gato = InstanciarOPiezal("GatoSorpresa", 0.92f, CrearMat("MatSorpresaGato", 0.18f, 3), PrimitiveType.Capsule);
                    piezas = new[] { new PiezaMovil { T = gato, EscalaBase = 0.92f } };
                    duracion = 2.8f;
                    break;
                }
                case TipoSorpresaMercado.DurmienteBosteza:
                {
                    ConstruirDurmiente(CrearMat("MatDurmienteRopa", 0.36f, 1), CrearMat("MatDurmienteClaro", 0.86f, 0));
                    duracion = 4.2f;
                    break;
                }
                case TipoSorpresaMercado.TorreCajasCae:
                {
                    Material matMadera = CrearMat("MatTorreCaja", 0.62f, 1);
                    piezas = new PiezaMovil[4];
                    for (int i = 0; i < piezas.Length; i++)
                    {
                        var g = CrearPrimitiva(PrimitiveType.Cube, "CajaCaida_" + i, matMadera, 0.44f);
                        piezas[i] = new PiezaMovil { T = g, EscalaBase = 0.44f - i * 0.03f, Fase = i * 0.9f };
                    }
                    duracion = 3.8f;
                    break;
                }
                case TipoSorpresaMercado.PezSalta:
                {
                    Transform pez = InstanciarOPiezal("PezSorpresa", 0.95f, CrearMat("MatSorpresaPez", 0.56f, 2), PrimitiveType.Capsule);
                    Material matGota = CrearMat("MatGotaPez", 0.92f, 0);
                    piezas = new PiezaMovil[5];
                    piezas[0] = new PiezaMovil { T = pez, EscalaBase = 0.95f };
                    for (int i = 1; i < piezas.Length; i++)
                        piezas[i] = new PiezaMovil { T = CrearPrimitiva(PrimitiveType.Sphere, "GotaPez_" + i, matGota, 0.09f), EscalaBase = 0.09f, Fase = i };
                    duracion = 2.6f;
                    break;
                }
                case TipoSorpresaMercado.CangrejoLateral:
                {
                    Transform cang = InstanciarOPiezal("CangrejoSorpresa", 0.92f, CrearMat("MatCangrejo", 0.45f, 2), PrimitiveType.Sphere);
                    piezas = new[] { new PiezaMovil { T = cang, EscalaBase = 0.92f } };
                    duracion = 3.0f;
                    break;
                }
                case TipoSorpresaMercado.ZapatoViejo:
                {
                    Transform zap = InstanciarOPiezal("ZapatoSorpresa", 1.05f, CrearMat("MatZapato", 0.30f, 1), PrimitiveType.Cube);
                    piezas = new[] { new PiezaMovil { T = zap, EscalaBase = 1.05f } };
                    duracion = 3.2f;
                    break;
                }
                case TipoSorpresaMercado.BotellaRodando:
                {
                    Transform bot = InstanciarOPiezal("BotellaSorpresa", 1.05f, CrearMat("MatBotella", 0.80f, 3), PrimitiveType.Cylinder);
                    piezas = new[] { new PiezaMovil { T = bot, EscalaBase = 1.05f } };
                    duracion = 3.5f;
                    break;
                }
                case TipoSorpresaMercado.PajarosAlVuelo:
                {
                    Material matCuerpo = CrearMat("MatPajaro", 0.84f, 0);
                    Material matAla = CrearMat("MatPajaroAla", 0.24f, 3);
                    piezas = new PiezaMovil[4];
                    for (int i = 0; i < piezas.Length; i++)
                    {
                        var raiz = new GameObject("Pajaro_" + i).transform;
                        raiz.SetParent(contenedor, false);
                        var cuerpo = CrearPrimitivaEn(PrimitiveType.Sphere, "Cuerpo", raiz, matCuerpo, new Vector3(0.11f, 0.08f, 0.18f));
                        CrearPrimitivaEn(PrimitiveType.Cube, "AlaI", raiz, matAla, new Vector3(0.24f, 0.02f, 0.08f)).localPosition = new Vector3(-0.13f, 0.02f, 0f);
                        CrearPrimitivaEn(PrimitiveType.Cube, "AlaD", raiz, matAla, new Vector3(0.24f, 0.02f, 0.08f)).localPosition = new Vector3(0.13f, 0.02f, 0f);
                        cuerpo.localPosition = Vector3.zero;
                        piezas[i] = new PiezaMovil { T = raiz, EscalaBase = 1f, Fase = i * 1.45f };
                    }
                    duracion = 3.0f;
                    break;
                }
                case TipoSorpresaMercado.OllaRodando:
                {
                    Transform olla = InstanciarOPiezal("OllaSorpresa", 0.92f, CrearMat("MatOlla", 0.20f, 3), PrimitiveType.Cylinder);
                    piezas = new[] { new PiezaMovil { T = olla, EscalaBase = 0.92f } };
                    duracion = 3.4f;
                    break;
                }
                case TipoSorpresaMercado.ChorroBarril:
                {
                    Material matAgua = CrearMat("MatChorro", 0.90f, 0);
                    Material matCorcho = CrearMat("MatCorcho", 0.54f, 1);
                    piezas = new PiezaMovil[8];
                    piezas[0] = new PiezaMovil { T = CrearPrimitiva(PrimitiveType.Cylinder, "Corcho", matCorcho, 0.08f), EscalaBase = 0.08f };
                    for (int i = 1; i < piezas.Length; i++)
                        piezas[i] = new PiezaMovil { T = CrearPrimitiva(PrimitiveType.Sphere, "Chorro_" + i, matAgua, 0.11f), EscalaBase = 0.10f, Fase = i * 0.45f };
                    duracion = 2.6f;
                    break;
                }
                case TipoSorpresaMercado.NubeDeSal:
                {
                    Material matSal = CrearMat("MatNubeSal", 0.95f, 3);
                    piezas = new PiezaMovil[7];
                    for (int i = 0; i < piezas.Length; i++)
                        piezas[i] = new PiezaMovil { T = CrearPrimitiva(PrimitiveType.Sphere, "NubeSal_" + i, matSal, 0.26f), EscalaBase = 0.24f + (i % 3) * 0.06f, Fase = i * 0.8f };
                    duracion = 2.9f;
                    break;
                }
            }

            OrigenEstable.Fijar(contenedor.gameObject);
            contenedor.gameObject.SetActive(false);
        }

        void ConstruirDurmiente(Material ropa, Material claro)
        {
            var baseGo = new GameObject("DurmienteRaiz").transform;
            baseGo.SetParent(contenedor, false);
            baseGo.localPosition = new Vector3(0f, 0.04f, 0f);

            durmienteTorso = new GameObject("TorsoDurmiente").transform;
            durmienteTorso.SetParent(baseGo, false);
            durmienteTorso.localPosition = new Vector3(0f, 0.16f, 0f);

            CrearPrimitivaEn(PrimitiveType.Capsule, "Cuerpo", durmienteTorso, ropa, new Vector3(0.38f, 0.42f, 0.30f)).localPosition = new Vector3(0f, 0.34f, 0f);
            CrearPrimitivaEn(PrimitiveType.Sphere, "Cabeza", durmienteTorso, claro, new Vector3(0.28f, 0.30f, 0.28f)).localPosition = new Vector3(0f, 0.82f, 0.02f);
            // Sombrero de paja ladeado
            Transform somb = CrearPrimitivaEn(PrimitiveType.Cylinder, "Sombrero", durmienteTorso, ropa, new Vector3(0.46f, 0.04f, 0.46f));
            somb.localPosition = new Vector3(0.02f, 0.95f, -0.02f);
            somb.localRotation = Quaternion.Euler(-14f, 0f, 10f);

            durmienteBrazoI = new GameObject("BrazoI").transform;
            durmienteBrazoI.SetParent(durmienteTorso, false);
            durmienteBrazoI.localPosition = new Vector3(-0.24f, 0.62f, 0f);
            CrearPrimitivaEn(PrimitiveType.Capsule, "MallaBI", durmienteBrazoI, ropa, new Vector3(0.11f, 0.28f, 0.11f)).localPosition = new Vector3(0f, -0.22f, 0f);

            durmienteBrazoD = new GameObject("BrazoD").transform;
            durmienteBrazoD.SetParent(durmienteTorso, false);
            durmienteBrazoD.localPosition = new Vector3(0.24f, 0.62f, 0f);
            CrearPrimitivaEn(PrimitiveType.Capsule, "MallaBD", durmienteBrazoD, ropa, new Vector3(0.11f, 0.28f, 0.11f)).localPosition = new Vector3(0f, -0.22f, 0f);

            durmienteAros = new Transform[3];
            for (int i = 0; i < durmienteAros.Length; i++)
                durmienteAros[i] = CrearPrimitivaEn(PrimitiveType.Sphere, "Suspiro_" + i, baseGo, claro, Vector3.one * 0.11f);
        }

        Transform InstanciarOPiezal(string nombre, float escala, Material matRespaldo, PrimitiveType respaldo)
        {
            if (prefabObjeto)
            {
                GameObject ins = Instantiate(prefabObjeto, contenedor, false);
                ins.name = nombre;
                foreach (Collider c in ins.GetComponentsInChildren<Collider>(true)) Destroy(c);
                ins.transform.localScale = Vector3.one * escala;
                return ins.transform;
            }
            return CrearPrimitiva(respaldo, nombre, matRespaldo, escala * 0.35f);
        }

        Transform CrearPrimitiva(PrimitiveType tipoPrim, string nombre, Material mat, float escala) =>
            CrearPrimitivaEn(tipoPrim, nombre, contenedor, mat, Vector3.one * escala);

        static Transform CrearPrimitivaEn(PrimitiveType tipoPrim, string nombre, Transform padre, Material mat, Vector3 escala)
        {
            var g = GameObject.CreatePrimitive(tipoPrim);
            g.name = nombre;
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(padre, false);
            g.transform.localScale = escala;
            var mr = g.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }

        void InicializarMovimiento()
        {
            Vector3 origenMundo = transform.TransformPoint(origenLocal) + Vector3.up * alturaLanzamiento;
            Vector3 lado = Vector3.Cross(Vector3.up, dirBase).normalized;

            for (int i = 0; i < piezas.Length; i++)
            {
                PiezaMovil p = piezas[i];
                if (p == null || !p.T) continue;
                p.Pos = origenMundo + lado * ((i - (piezas.Length - 1) * 0.5f) * 0.12f);
                p.Rebotes = 0;
                p.T.position = p.Pos;
                p.T.localScale = Vector3.one * p.EscalaBase;
                p.T.gameObject.SetActive(true);

                float azarA = AzarRango(i * 3 + 1, -1f, 1f);
                float azarB = AzarRango(i * 3 + 2, 0.35f, 1f);

                switch (tipo)
                {
                    case TipoSorpresaMercado.NaranjasRodando:
                        p.Vel = (dirBase * (2.4f + azarB * 2.1f) + lado * (azarA * 2.2f)) + Vector3.up * (1.8f + azarB * 1.4f);
                        p.Giro = new Vector3(420f, azarA * 180f, -320f);
                        break;
                    case TipoSorpresaMercado.GatoCorriendo:
                        p.Vel = (dirBase * 4.4f + lado * (azarA * 1.1f)) + Vector3.up * 2.6f;
                        p.T.rotation = Quaternion.LookRotation(new Vector3(p.Vel.x, 0f, p.Vel.z).normalized, Vector3.up);
                        break;
                    case TipoSorpresaMercado.TorreCajasCae:
                        p.Pos = origenMundo + Vector3.up * (0.25f + i * 0.38f);
                        p.Vel = (dirBase * (1.5f + i * 0.55f) + lado * ((i % 2 == 0 ? 1f : -1f) * (0.8f + i * 0.35f))) + Vector3.up * (1.2f + i * 0.45f);
                        p.Giro = new Vector3(180f + i * 65f, azarA * 210f, 160f);
                        break;
                    case TipoSorpresaMercado.PezSalta:
                        if (i == 0)
                        {
                            p.Vel = dirBase * 1.55f + lado * (azarA * 0.7f) + Vector3.up * 4.6f;
                            p.Giro = new Vector3(0f, 0f, 360f);
                        }
                        else
                        {
                            p.Vel = dirBase * (0.8f + azarB) + lado * (azarA * 1.4f) + Vector3.up * (2.5f + azarB * 1.6f);
                        }
                        break;
                    case TipoSorpresaMercado.CangrejoLateral:
                        p.Pos = new Vector3(origenMundo.x, 0.04f, origenMundo.z);
                        p.Vel = lado * (azarA >= 0f ? 2.4f : -2.4f) + dirBase * 1.2f;
                        p.T.rotation = Quaternion.LookRotation(dirBase, Vector3.up);
                        break;
                    case TipoSorpresaMercado.ZapatoViejo:
                        p.Vel = dirBase * 2.4f + lado * (azarA * 1.1f) + Vector3.up * (alturaLanzamiento > 0.5f ? 3.2f : 4.2f);
                        p.Giro = new Vector3(520f, 140f, 260f);
                        break;
                    case TipoSorpresaMercado.BotellaRodando:
                        p.Vel = dirBase * 2.7f + lado * (azarA * 0.9f) + Vector3.up * 2.4f;
                        p.Giro = new Vector3(320f, 90f, 440f);
                        break;
                    case TipoSorpresaMercado.PajarosAlVuelo:
                        p.Vel = (dirBase * (1.8f + azarB * 1.5f) + lado * (azarA * 2.2f)) + Vector3.up * (2.6f + azarB * 1.4f);
                        break;
                    case TipoSorpresaMercado.OllaRodando:
                        p.Vel = dirBase * 2.5f + lado * (azarA * 1.2f) + Vector3.up * 3.0f;
                        p.Giro = new Vector3(240f, 420f, 190f);
                        break;
                    case TipoSorpresaMercado.ChorroBarril:
                        if (i == 0)
                        {
                            p.Vel = dirBase * 0.9f + lado * (azarA * 0.6f) + Vector3.up * 5.2f;
                            p.Giro = new Vector3(540f, 220f, 320f);
                        }
                        else
                        {
                            p.Vel = dirBase * (1.0f + azarB * 1.3f) + lado * (azarA * 1.1f) + Vector3.up * (2.8f + azarB * 1.8f);
                        }
                        break;
                    case TipoSorpresaMercado.NubeDeSal:
                        p.Vel = (dirBase * (0.9f + azarB) + lado * (azarA * 1.2f)) + Vector3.up * (0.85f + azarB * 0.8f);
                        break;
                }
            }
        }

        void Avanzar(float dt)
        {
            reloj += dt;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float frac = Mathf.Clamp01(reloj / duracion);

            if (tipo == TipoSorpresaMercado.DurmienteBosteza)
            {
                ActualizarDurmiente(frac, reducir);
                if (reloj >= duracion) OcultarInmediato();
                return;
            }

            float gravedad = tipo == TipoSorpresaMercado.NubeDeSal ? -0.45f
                : tipo == TipoSorpresaMercado.PajarosAlVuelo ? 0f
                : -11.5f;

            for (int i = 0; i < piezas.Length; i++)
            {
                PiezaMovil p = piezas[i];
                if (p == null || !p.T) continue;

                switch (tipo)
                {
                    case TipoSorpresaMercado.GatoCorriendo:
                    {
                        p.Vel.y += gravedad * dt;
                        p.Pos += p.Vel * dt;
                        if (p.Pos.y <= 0.02f)
                        {
                            p.Pos.y = 0.02f;
                            p.Vel.y = 0f;
                            // Carrera ligera con saltitos en arco
                            float salto = reducir ? 0f : Mathf.Abs(Mathf.Sin(reloj * 14f)) * 0.16f;
                            p.T.position = p.Pos + Vector3.up * salto;
                        }
                        else
                        {
                            p.T.position = p.Pos;
                        }
                        p.Pos.x = Mathf.Clamp(p.Pos.x, -20.5f, 20.5f);
                        p.Pos.z = Mathf.Clamp(p.Pos.z, 2.5f, 44.5f);
                        float salidaEsc = frac > 0.78f ? Mathf.InverseLerp(1f, 0.78f, frac) : 1f;
                        p.T.localScale = Vector3.one * (p.EscalaBase * Mathf.Max(0.05f, salidaEsc));
                        break;
                    }
                    case TipoSorpresaMercado.CangrejoLateral:
                    {
                        float zigzag = Mathf.Sin(reloj * 8.5f) > 0f ? 1f : -0.7f;
                        Vector3 lado = Vector3.Cross(Vector3.up, dirBase).normalized;
                        p.Pos += (lado * (2.4f * zigzag) + dirBase * 0.9f) * dt;
                        p.Pos.y = 0.03f + (reducir ? 0f : Mathf.Abs(Mathf.Sin(reloj * 18f)) * 0.04f);
                        p.Pos.x = Mathf.Clamp(p.Pos.x, -20.5f, 20.5f);
                        p.Pos.z = Mathf.Clamp(p.Pos.z, 2.5f, 44.5f);
                        p.T.position = p.Pos;
                        float escC = frac > 0.80f ? Mathf.InverseLerp(1f, 0.80f, frac) : 1f;
                        p.T.localScale = Vector3.one * (p.EscalaBase * Mathf.Max(0.05f, escC));
                        break;
                    }
                    case TipoSorpresaMercado.PajarosAlVuelo:
                    {
                        float giro = Mathf.Sin(reloj * 3.1f + p.Fase) * 1.4f;
                        Vector3 lateral = Vector3.Cross(Vector3.up, p.Vel.normalized);
                        p.Pos += (p.Vel + lateral * giro + Vector3.up * 0.9f) * dt;
                        p.T.position = p.Pos;
                        if (p.Vel.sqrMagnitude > 0.01f)
                            p.T.rotation = Quaternion.LookRotation(p.Vel.normalized, Vector3.up);
                        if (!reducir && p.T.childCount >= 3)
                        {
                            float aleteo = Mathf.Sin(reloj * 24f + p.Fase) * 42f;
                            p.T.GetChild(1).localRotation = Quaternion.Euler(0f, 0f, aleteo);
                            p.T.GetChild(2).localRotation = Quaternion.Euler(0f, 0f, -aleteo);
                        }
                        float escP = frac > 0.72f ? Mathf.InverseLerp(1f, 0.72f, frac) : 1f;
                        p.T.localScale = Vector3.one * (p.EscalaBase * Mathf.Max(0.05f, escP));
                        break;
                    }
                    case TipoSorpresaMercado.NubeDeSal:
                    {
                        p.Vel *= Mathf.Exp(-1.6f * dt);
                        p.Pos += p.Vel * dt;
                        p.T.position = p.Pos;
                        float curva = Mathf.Sin(frac * Mathf.PI);
                        float escN = p.EscalaBase * (0.65f + frac * 1.15f) * Mathf.Clamp01(curva * 1.6f);
                        p.T.localScale = Vector3.one * Mathf.Max(0.02f, escN);
                        break;
                    }
                    default:
                    {
                        // Naranjas, cajas, pez que salta, zapato, botella, olla, chorro
                        p.Vel.y += gravedad * dt;
                        // La botella describe una curva al rodar por su cuello estrecho.
                        if (tipo == TipoSorpresaMercado.BotellaRodando && p.Rebotes > 0)
                            p.Vel = Quaternion.Euler(0f, 52f * dt, 0f) * p.Vel;

                        p.Pos += p.Vel * dt;
                        float sueloY = p.EscalaBase * 0.45f;
                        if (p.Pos.y <= sueloY)
                        {
                            p.Pos.y = sueloY;
                            if (p.Vel.y < -0.7f && p.Rebotes < 3)
                            {
                                p.Vel.y = -p.Vel.y * (tipo == TipoSorpresaMercado.PezSalta ? 0.58f : 0.44f);
                                p.Vel.x *= 0.82f;
                                p.Vel.z *= 0.82f;
                                p.Rebotes++;
                            }
                            else
                            {
                                p.Vel.y = 0f;
                                p.Vel.x *= Mathf.Exp(-1.8f * dt);
                                p.Vel.z *= Mathf.Exp(-1.8f * dt);
                            }
                        }

                        // Rebote limpio dentro del recinto del mercado (nave y recovecos).
                        float limX = p.Pos.z >= 10.5f ? 20.4f : 11.6f;
                        if (p.Pos.x < -limX || p.Pos.x > limX) { p.Vel.x = -p.Vel.x * 0.6f; p.Pos.x = Mathf.Clamp(p.Pos.x, -limX, limX); }
                        if (p.Pos.z < 2.4f || p.Pos.z > 44.6f) { p.Vel.z = -p.Vel.z * 0.6f; p.Pos.z = Mathf.Clamp(p.Pos.z, 2.4f, 44.6f); }

                        p.T.position = p.Pos;
                        if (!reducir)
                        {
                            float velPlana = new Vector2(p.Vel.x, p.Vel.z).magnitude;
                            float factorGiro = p.Pos.y > sueloY + 0.04f ? 1f : Mathf.Clamp01(velPlana * 0.55f);
                            p.T.Rotate(p.Giro * (dt * factorGiro), Space.Self);
                        }

                        float desvanecer = frac > 0.78f ? Mathf.InverseLerp(1f, 0.78f, frac) : 1f;
                        p.T.localScale = Vector3.one * (p.EscalaBase * Mathf.Max(0.04f, desvanecer));
                        break;
                    }
                }
            }

            if (reloj >= duracion)
                OcultarInmediato();
        }

        void ActualizarDurmiente(float frac, bool reducir)
        {
            if (!durmienteTorso) return;
            // Se incorpora (0..0.24), se despereza con brazos arriba (0.24..0.68), vuelve a tumbarse (0.68..1.0).
            float incorp = frac < 0.24f ? Mathf.SmoothStep(0f, 1f, frac / 0.24f)
                : frac > 0.72f ? Mathf.SmoothStep(1f, 0f, (frac - 0.72f) / 0.28f)
                : 1f;
            float bostezo = frac is >= 0.24f and <= 0.68f
                ? Mathf.Sin(Mathf.InverseLerp(0.24f, 0.68f, frac) * Mathf.PI)
                : 0f;

            durmienteTorso.localRotation = Quaternion.Euler(Mathf.Lerp(-76f, -6f - bostezo * 14f, incorp), 0f, 0f);
            float alzar = reducir ? bostezo * 90f : bostezo * 145f;
            if (durmienteBrazoI) durmienteBrazoI.localRotation = Quaternion.Euler(0f, 0f, -alzar);
            if (durmienteBrazoD) durmienteBrazoD.localRotation = Quaternion.Euler(0f, 0f, alzar);

            for (int i = 0; i < durmienteAros.Length; i++)
            {
                if (!durmienteAros[i]) continue;
                float u = Mathf.Clamp01((frac - 0.22f - i * 0.08f) / 0.36f);
                bool vis = u > 0.02f && u < 0.98f;
                durmienteAros[i].gameObject.SetActive(vis);
                if (!vis) continue;
                durmienteAros[i].localPosition = new Vector3(Mathf.Sin(u * 4f + i) * 0.08f, 1.05f + u * 0.65f, 0.12f);
                durmienteAros[i].localScale = Vector3.one * (0.10f * Mathf.Sin(u * Mathf.PI));
            }
        }

        float AzarRango(int paso, float min, float max)
        {
            uint h = (uint)(semilla ^ (paso * 747796405));
            h ^= h >> 16;
            h *= 2246822519u;
            h ^= h >> 13;
            float u = (h & 0xffff) / 65535f;
            return Mathf.Lerp(min, max, u);
        }
    }
}
