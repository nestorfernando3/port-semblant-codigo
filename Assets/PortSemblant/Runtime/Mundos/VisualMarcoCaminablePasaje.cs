using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Mundos
{
    /// <summary>
    /// Representación visual del marco caminable de tinta en El Pasaje (Mundo 3: Desmontar):
    /// rectángulo de tinta en el suelo con cuatro esquineros verticales legibles a 320 px en grises,
    /// banda impresa plana cuando la Silueta recorta un costado del marco, y marca discreta sobre
    /// la persona que preside el encuadre en la rotonda. Sin flechas y sin MeshCollider.
    /// </summary>
    public sealed class VisualMarcoCaminablePasaje : MonoBehaviour
    {
        const float AlturaSuelo = 0.085f;
        const float AltoEsquinero = 1.58f;
        const float BrazoEsquinero = 0.42f;

        LineRenderer lineaBase;
        LineRenderer lineaContraste;
        readonly LineRenderer[] esquineros = new LineRenderer[4];
        Transform contenedorRecorte;
        Transform placaRecorteSuelo;
        Transform muroRecorteBorde;
        Transform franjaImpresaRecorte;
        Transform anilloUso;
        LineRenderer lineaAnilloUso;

        Material matTinta;
        Material matContraste;
        Material matImpresoCarmin;
        Material matImpresoNegro;
        Material matImpresoCrema;

        readonly Vector3[] esquinasEfectivas = new Vector3[4];
        readonly Vector3[] esquinasRecorte = new Vector3[4];
        readonly Vector3[] ptsBase = new Vector3[5];
        readonly Vector3[] ptsEsquina = new Vector3[3];
        readonly Vector3[] ptsAnillo = new Vector3[25];

        float relojPulso;
        bool construido;

        public bool RecorteVisible => contenedorRecorte && contenedorRecorte.gameObject.activeSelf;

        void Awake() => AsegurarConstruido();

        void OnDestroy()
        {
            DestruirMat(matTinta);
            DestruirMat(matContraste);
            DestruirMat(matImpresoCarmin);
            DestruirMat(matImpresoNegro);
            DestruirMat(matImpresoCrema);
        }

        public void AsegurarConstruido()
        {
            if (construido) return;
            construido = true;

            Shader shLinea = Shader.Find("PortSemblant/LineaDeVinculo") ?? Shader.Find("Sprites/Default");
            Shader shImpreso = Shader.Find("PortSemblant/Impreso") ?? Shader.Find("Sprites/Default");

            matTinta = new Material(shLinea) { name = "MatMarcoTintaPasaje" };
            AplicarColorShader(matTinta, new Color(0.06f, 0.06f, 0.08f, 0.96f));

            matContraste = new Material(shLinea) { name = "MatMarcoContrastePasaje" };
            AplicarColorShader(matContraste, new Color(0.98f, 0.96f, 0.90f, 0.94f));

            matImpresoCarmin = CrearImpreso(shImpreso, "MatRecorteCarmin", PaletaImpresa.Carmin);
            matImpresoNegro = CrearImpreso(shImpreso, "MatRecorteNegro", PaletaImpresa.Negro);
            matImpresoCrema = CrearImpreso(shImpreso, "MatRecorteCrema", PaletaImpresa.Crema);

            lineaBase = CrearLinea("PerimetroMarcoTinta", matTinta, 5, loop: false);
            lineaContraste = CrearLinea("PerimetroMarcoContraste", matContraste, 5, loop: false);
            lineaContraste.enabled = false;

            for (int i = 0; i < 4; i++)
                esquineros[i] = CrearLinea("EsquineroMarco_" + i, matTinta, 3, loop: false);

            // Banda plana impresa que muestra visualmente la franja recortada por la Silueta.
            contenedorRecorte = new GameObject("RecorteImpresoSilueta").transform;
            contenedorRecorte.SetParent(transform, false);

            placaRecorteSuelo = CrearPlaca("PlacaRecorteSuelo", contenedorRecorte, matImpresoCarmin);
            franjaImpresaRecorte = CrearPlaca("FranjaRecorteCrema", contenedorRecorte, matImpresoCrema);
            muroRecorteBorde = CrearPlaca("BordeRecorteVertical", contenedorRecorte, matImpresoNegro);
            contenedorRecorte.gameObject.SetActive(false);

            // Anillo discreto de tinta para indicar qué uso preside el encuadre en la rotonda.
            anilloUso = new GameObject("AnilloUsoPostal").transform;
            anilloUso.SetParent(transform, false);
            lineaAnilloUso = CrearLinea("TrazoAnilloUso", matTinta, 25, loop: true);
            lineaAnilloUso.transform.SetParent(anilloUso, false);
            anilloUso.gameObject.SetActive(false);
        }

        bool estabaVisibleMarco = true;
        bool anilloUsoInicializado;
        Vector3 ultPosUsoAnillo;
        float ultRadioUsoAnillo = -1f;
        bool ultContrasteUsoAnillo;

        public void ActualizarVisual(
            MarcoCaminablePasaje marco,
            bool visible,
            float dt,
            Vector3? posicionUsoDestacado = null,
            bool usarColorUsoTaller = false)
        {
            AsegurarConstruido();

            if (!visible || marco == null || !marco.Activo)
            {
                if (estabaVisibleMarco)
                {
                    estabaVisibleMarco = false;
                    FijarLineasActivas(false);
                    if (contenedorRecorte && contenedorRecorte.gameObject.activeSelf) contenedorRecorte.gameObject.SetActive(false);
                    if (anilloUso && anilloUso.gameObject.activeSelf) anilloUso.gameObject.SetActive(false);
                }
                return;
            }
            estabaVisibleMarco = true;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            bool contraste = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            if (!reducir) relojPulso += dt;

            marco.ObtenerEsquinasEfectivasMundo(AlturaSuelo, esquinasEfectivas);

            float pulso = reducir ? 0f : Mathf.Sin(relojPulso * 4.2f) * 0.010f;
            float anchoBase = (marco.Ensanchando ? 0.135f : 0.095f) * (contraste ? 1.55f : 1.0f) + pulso;

            for (int i = 0; i < 4; i++) ptsBase[i] = esquinasEfectivas[i];
            ptsBase[4] = esquinasEfectivas[0];

            lineaBase.enabled = true;
            lineaBase.startWidth = anchoBase;
            lineaBase.endWidth = anchoBase;
            lineaBase.SetPositions(ptsBase);

            lineaContraste.enabled = contraste;
            if (contraste)
            {
                float anchoBorde = anchoBase * 1.72f;
                lineaContraste.startWidth = anchoBorde;
                lineaContraste.endWidth = anchoBorde;
                for (int i = 0; i < 5; i++)
                    lineaContraste.SetPosition(i, ptsBase[i] + Vector3.down * 0.012f);
            }

            // Cuatro escuadras verticales en las esquinas del marco (altas para leerse a 320 px grises).
            float altoEsc = Mathf.Lerp(1.18f, AltoEsquinero, marco.FactorApertura);
            Vector3 dirDer = new(marco.DerechaXZ.x, 0f, marco.DerechaXZ.y);
            Vector3 dirAde = new(marco.AdelanteXZ.x, 0f, marco.AdelanteXZ.y);

            for (int i = 0; i < 4; i++)
            {
                Vector3 e = esquinasEfectivas[i];
                float sx = (i == 0 || i == 1) ? 1f : -1f;
                float sz = (i == 0 || i == 3) ? 1f : -1f;
                Vector3 hombro = e + Vector3.up * altoEsc;
                Vector3 ala = hombro + (dirDer * sx + dirAde * sz).normalized * BrazoEsquinero;

                ptsEsquina[0] = e;
                ptsEsquina[1] = hombro;
                ptsEsquina[2] = ala;

                esquineros[i].enabled = true;
                esquineros[i].startWidth = anchoBase * 0.88f;
                esquineros[i].endWidth = anchoBase * 0.72f;
                esquineros[i].SetPositions(ptsEsquina);
            }

            // Recorte lateral de la Silueta: banda plana impresa en el suelo + barra vertical en la línea de corte.
            bool hayRecorte = marco.ObtenerEsquinasRecorteMundo(AlturaSuelo + 0.015f, esquinasRecorte);
            if (contenedorRecorte.gameObject.activeSelf != hayRecorte)
                contenedorRecorte.gameObject.SetActive(hayRecorte);
            if (hayRecorte)
            {
                Vector3 centroRec = (esquinasRecorte[0] + esquinasRecorte[1] + esquinasRecorte[2] + esquinasRecorte[3]) * 0.25f;
                float anchoRec = Vector3.Distance(esquinasRecorte[0], esquinasRecorte[3]);
                float fondoRec = Vector3.Distance(esquinasRecorte[0], esquinasRecorte[1]);
                Quaternion rotMarco = Quaternion.LookRotation(dirAde, Vector3.up);

                placaRecorteSuelo.SetPositionAndRotation(centroRec, rotMarco);
                placaRecorteSuelo.localScale = new Vector3(Mathf.Max(0.08f, anchoRec), 0.025f, Mathf.Max(0.2f, fondoRec));

                franjaImpresaRecorte.SetPositionAndRotation(centroRec + Vector3.up * 0.018f, rotMarco);
                franjaImpresaRecorte.localScale = new Vector3(Mathf.Max(0.05f, anchoRec * 0.45f), 0.020f, Mathf.Max(0.2f, fondoRec * 0.86f));

                // Línea vertical impresa justo en el borde que invade el cuadro (lado derecho si recorte Izquierda, e inverso).
                Vector3 pCorteA = marco.LadoRecorte == LadoRecorteSilueta.Izquierda ? esquinasRecorte[3] : esquinasRecorte[0];
                Vector3 pCorteB = marco.LadoRecorte == LadoRecorteSilueta.Izquierda ? esquinasRecorte[2] : esquinasRecorte[1];
                Vector3 centroBorde = (pCorteA + pCorteB) * 0.5f + Vector3.up * (altoEsc * 0.55f);
                muroRecorteBorde.SetPositionAndRotation(centroBorde, rotMarco);
                muroRecorteBorde.localScale = new Vector3(0.09f, altoEsc * 1.1f, Mathf.Max(0.2f, fondoRec));
            }

            // Indicador sin texto de qué persona preside la toma en la rotonda.
            bool mostrarUso = posicionUsoDestacado.HasValue;
            if (anilloUso.gameObject.activeSelf != mostrarUso)
                anilloUso.gameObject.SetActive(mostrarUso);
            if (mostrarUso)
            {
                Vector3 c = posicionUsoDestacado.Value;
                c.y = AlturaSuelo + 0.03f;
                float radio = usarColorUsoTaller ? 1.05f : 0.92f;
                if (!anilloUsoInicializado ||
                    (c - ultPosUsoAnillo).sqrMagnitude > 1e-6f ||
                    Mathf.Abs(radio - ultRadioUsoAnillo) > 0.001f ||
                    contraste != ultContrasteUsoAnillo)
                {
                    anilloUsoInicializado = true;
                    ultPosUsoAnillo = c;
                    ultRadioUsoAnillo = radio;
                    ultContrasteUsoAnillo = contraste;
                    for (int i = 0; i < ptsAnillo.Length; i++)
                    {
                        float ang = (i / (float)(ptsAnillo.Length - 1)) * Mathf.PI * 2f;
                        ptsAnillo[i] = new Vector3(c.x + Mathf.Cos(ang) * radio, c.y, c.z + Mathf.Sin(ang) * radio);
                    }
                    lineaAnilloUso.startWidth = contraste ? 0.14f : 0.095f;
                    lineaAnilloUso.endWidth = lineaAnilloUso.startWidth;
                    lineaAnilloUso.SetPositions(ptsAnillo);
                }
                if (!lineaAnilloUso.enabled) lineaAnilloUso.enabled = true;
            }
        }

        void FijarLineasActivas(bool activas)
        {
            if (lineaBase) lineaBase.enabled = activas;
            if (lineaContraste) lineaContraste.enabled = false;
            for (int i = 0; i < esquineros.Length; i++)
                if (esquineros[i]) esquineros[i].enabled = activas;
        }

        LineRenderer CrearLinea(string nombre, Material mat, int numPuntos, bool loop)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.positionCount = numPuntos;
            lr.numCornerVertices = 3;
            lr.numCapVertices = 3;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.sharedMaterial = mat;
            lr.startWidth = 0.095f;
            lr.endWidth = 0.095f;
            return lr;
        }

        static Transform CrearPlaca(string nombre, Transform padre, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            Collider col = go.GetComponent<Collider>();
            if (col) Destroy(col);
            go.transform.SetParent(padre, false);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        static Material CrearImpreso(Shader sh, string nombre, Color color)
        {
            var m = new Material(sh) { name = nombre };
            AplicarColorShader(m, color);
            return m;
        }

        static void AplicarColorShader(Material mat, Color color)
        {
            if (!mat) return;
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        }

        static void DestruirMat(Material m)
        {
            if (m) Destroy(m);
        }
    }
}
