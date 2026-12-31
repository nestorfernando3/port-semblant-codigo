using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Mundos
{
    /// <summary>
    /// Visitante callejero de El Pasaje que camina por la galería fotografiando carteles impresos.
    /// Al entrar en el marco caminable de la figura se detiene de golpe en pose rígida de postal
    /// (enmarcado por cuatro listones finos de tinta, sin tapar la persona ni usar cajas planas);
    /// al salir vuelve a caminar. Cuando un encuadre deja fuera elementos reales, el visitante más
    /// cercano realiza la escena explicativa fotografiando el cartel impreso, sin bloquear el control.
    /// </summary>
    public sealed class TranseuntePasaje : MonoBehaviour
    {
        Vector3 puntoA;
        Vector3 puntoB;
        Vector3 objetivoError;
        float velocidad = 1.45f;
        float avanceIda = 0.2f;
        bool haciaB = true;
        float relojPaso;
        float tiempoPausaFoto;
        float tiempoEscenaError;
        bool congeladoEnMarco;

        Transform torso;
        Transform brazoCamara;
        Transform brazoLibre;
        Transform piernaI;
        Transform piernaD;
        Transform marcoPostalCongelado;
        Transform destelloPapel;

        Material matAbrigo;
        Material matSombrero;
        Material matCamara;
        Material matMarcoTinta;
        Material matDestello;

        public bool CongeladoEnMarco => congeladoEnMarco;
        public bool EnEscenaError => tiempoEscenaError > 0f;

        void OnDestroy()
        {
            DestruirMat(matAbrigo);
            DestruirMat(matSombrero);
            DestruirMat(matCamara);
            DestruirMat(matMarcoTinta);
            DestruirMat(matDestello);
        }

        public void Configurar(Vector3 a, Vector3 b, float vel, float faseInicial, float tonoAbrigo)
        {
            puntoA = a;
            puntoB = b;
            velocidad = Mathf.Max(0.6f, vel);
            avanceIda = Mathf.Clamp01(faseInicial);
            transform.position = Vector3.Lerp(puntoA, puntoB, avanceIda);
            ConstruirCuerpo(tonoAbrigo);
        }

        public void ActivarEscenaError(Vector3 puntoCartel, float duracion = 2.4f)
        {
            objetivoError = puntoCartel;
            tiempoEscenaError = duracion;
        }

        bool poseCongeladaAplicada;

        public void Actualizar(MarcoCaminablePasaje marco, float dt, out bool cambioEstadoCongelado)
        {
            cambioEstadoCongelado = false;
            dt = Mathf.Clamp(dt, 0f, 0.1f);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            Vector2 posXZ = new(transform.position.x, transform.position.z);
            bool dentro = marco != null && marco.EvaluarPunto(posXZ, 0.45f) == EstadoEnMarcoPasaje.DentroPostal;
            if (dentro != congeladoEnMarco)
            {
                congeladoEnMarco = dentro;
                cambioEstadoCongelado = true;
                poseCongeladaAplicada = false;
            }

            if (marcoPostalCongelado && marcoPostalCongelado.gameObject.activeSelf != congeladoEnMarco)
                marcoPostalCongelado.gameObject.SetActive(congeladoEnMarco);

            if (tiempoEscenaError > 0f)
            {
                poseCongeladaAplicada = false;
                tiempoEscenaError = Mathf.Max(0f, tiempoEscenaError - dt);
                Vector3 dirCartel = objetivoError - transform.position;
                dirCartel.y = 0f;
                if (dirCartel.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.LookRotation(dirCartel.normalized, Vector3.up);

                AplicarPoseFotografiando(reducir);
                if (destelloPapel)
                {
                    bool mostrarFlash = tiempoEscenaError > 1.35f && tiempoEscenaError < 1.95f;
                    if (destelloPapel.gameObject.activeSelf != mostrarFlash)
                        destelloPapel.gameObject.SetActive(mostrarFlash);
                }
                return;
            }

            if (destelloPapel && destelloPapel.gameObject.activeSelf)
                destelloPapel.gameObject.SetActive(false);

            if (congeladoEnMarco)
            {
                if (!poseCongeladaAplicada)
                {
                    AplicarPoseCongeladaPostal();
                    poseCongeladaAplicada = true;
                }
                return;
            }
            poseCongeladaAplicada = false;

            if (tiempoPausaFoto > 0f)
            {
                tiempoPausaFoto -= dt;
                AplicarPoseFotografiando(reducir);
                return;
            }

            float dist = Mathf.Max(0.5f, Vector3.Distance(puntoA, puntoB));
            float paso = (velocidad / dist) * dt;
            avanceIda += haciaB ? paso : -paso;
            if (avanceIda >= 1f)
            {
                avanceIda = 1f;
                haciaB = false;
                tiempoPausaFoto = 1.6f;
            }
            else if (avanceIda <= 0f)
            {
                avanceIda = 0f;
                haciaB = true;
                tiempoPausaFoto = 1.6f;
            }

            Vector3 destino = Vector3.Lerp(puntoA, puntoB, avanceIda);
            Vector3 mov = destino - transform.position;
            mov.y = 0f;
            transform.position = destino;
            if (mov.sqrMagnitude > 1e-5f)
            {
                Quaternion rotObj = Quaternion.LookRotation(mov.normalized, Vector3.up);
                transform.rotation = reducir ? rotObj : Quaternion.Slerp(transform.rotation, rotObj, dt * 8f);
            }

            if (!reducir) relojPaso += dt * 5.2f;
            AplicarPoseCaminando(reducir);
        }

        void ConstruirCuerpo(float tonoAbrigo)
        {
            if (torso) return;
            Shader shGris = Shader.Find("PortSemblant/Grisalla") ?? Shader.Find("Sprites/Default");
            Shader shImpreso = Shader.Find("PortSemblant/Impreso") ?? Shader.Find("Sprites/Default");

            matAbrigo = CrearGrisalla(shGris, "MatTranseunteAbrigo", tonoAbrigo);
            matSombrero = CrearGrisalla(shGris, "MatTranseunteSombrero", Mathf.Clamp(tonoAbrigo - 0.18f, 0.14f, 0.45f));
            matCamara = CrearGrisalla(shGris, "MatTranseunteCamara", 0.12f);
            matMarcoTinta = CrearImpreso(shImpreso, "MatTranseunteMarcoPostal", PaletaImpresa.Carmin);
            matDestello = CrearImpreso(shImpreso, "MatTranseunteDestello", PaletaImpresa.Mostaza);

            // Silueta pintada estilizada en aguada (piernas y abrigo orgánicos, sin cubos rígidos).
            piernaI = CrearPieza(PrimitiveType.Capsule, "PiernaI", transform, new Vector3(-0.10f, 0.40f, 0f), new Vector3(0.14f, 0.42f, 0.15f), matSombrero);
            piernaD = CrearPieza(PrimitiveType.Capsule, "PiernaD", transform, new Vector3(0.10f, 0.40f, 0f), new Vector3(0.14f, 0.42f, 0.15f), matSombrero);

            torso = new GameObject("Torso").transform;
            torso.SetParent(transform, false);
            torso.localPosition = new Vector3(0f, 0.80f, 0f);
            CrearPieza(PrimitiveType.Capsule, "Abrigo", torso, new Vector3(0f, 0.32f, 0f), new Vector3(0.42f, 0.44f, 0.28f), matAbrigo);
            CrearPieza(PrimitiveType.Cylinder, "FaldillaAbrigo", torso, new Vector3(0f, 0.02f, 0f), new Vector3(0.46f, 0.18f, 0.32f), matAbrigo);
            CrearPieza(PrimitiveType.Cylinder, "Cuello", torso, new Vector3(0f, 0.76f, 0f), new Vector3(0.14f, 0.08f, 0.14f), matAbrigo);
            CrearPieza(PrimitiveType.Sphere, "Cabeza", torso, new Vector3(0f, 0.90f, 0f), new Vector3(0.24f, 0.27f, 0.25f), matAbrigo);
            CrearPieza(PrimitiveType.Cylinder, "AlaSombrero", torso, new Vector3(0f, 1.02f, 0f), new Vector3(0.46f, 0.024f, 0.46f), matSombrero);
            CrearPieza(PrimitiveType.Cylinder, "CopaSombrero", torso, new Vector3(0f, 1.10f, 0f), new Vector3(0.26f, 0.08f, 0.26f), matSombrero);

            brazoCamara = new GameObject("BrazoCamara").transform;
            brazoCamara.SetParent(torso, false);
            brazoCamara.localPosition = new Vector3(0.23f, 0.56f, 0.04f);
            CrearPieza(PrimitiveType.Capsule, "MangaD", brazoCamara, new Vector3(0f, -0.22f, 0.06f), new Vector3(0.11f, 0.25f, 0.11f), matAbrigo);
            CrearPieza(PrimitiveType.Cube, "CamaraMano", brazoCamara, new Vector3(-0.08f, -0.44f, 0.22f), new Vector3(0.20f, 0.14f, 0.15f), matCamara);

            destelloPapel = CrearPieza(PrimitiveType.Cylinder, "DestelloPostal", brazoCamara, new Vector3(-0.08f, -0.42f, 0.36f), new Vector3(0.32f, 0.02f, 0.32f), matDestello);
            destelloPapel.localRotation = Quaternion.Euler(90f, 0f, 0f);
            destelloPapel.gameObject.SetActive(false);

            brazoLibre = new GameObject("BrazoLibre").transform;
            brazoLibre.SetParent(torso, false);
            brazoLibre.localPosition = new Vector3(-0.23f, 0.56f, 0f);
            CrearPieza(PrimitiveType.Capsule, "MangaI", brazoLibre, new Vector3(0f, -0.24f, 0f), new Vector3(0.11f, 0.26f, 0.11f), matAbrigo);

            // Marco hueco fino de cuatro listones impresos alrededor del visitante al quedar congelado como postal.
            marcoPostalCongelado = new GameObject("MarcoPostalCongelado").transform;
            marcoPostalCongelado.SetParent(transform, false);
            marcoPostalCongelado.localPosition = new Vector3(0f, 1.04f, 0f);
            CrearPieza(PrimitiveType.Cube, "ListonSup", marcoPostalCongelado, new Vector3(0f, 1.02f, 0f), new Vector3(1.06f, 0.055f, 0.045f), matMarcoTinta);
            CrearPieza(PrimitiveType.Cube, "ListonInf", marcoPostalCongelado, new Vector3(0f, -1.00f, 0f), new Vector3(1.06f, 0.055f, 0.045f), matMarcoTinta);
            CrearPieza(PrimitiveType.Cube, "ListonIzq", marcoPostalCongelado, new Vector3(-0.51f, 0.01f, 0f), new Vector3(0.055f, 2.06f, 0.045f), matMarcoTinta);
            CrearPieza(PrimitiveType.Cube, "ListonDer", marcoPostalCongelado, new Vector3(0.51f, 0.01f, 0f), new Vector3(0.055f, 2.06f, 0.045f), matMarcoTinta);
            marcoPostalCongelado.gameObject.SetActive(false);
        }

        void AplicarPoseCaminando(bool reducir)
        {
            float osc = reducir ? 0f : Mathf.Sin(relojPaso);
            if (piernaI) piernaI.localRotation = Quaternion.Euler(osc * 18f, 0f, 0f);
            if (piernaD) piernaD.localRotation = Quaternion.Euler(-osc * 18f, 0f, 0f);
            if (brazoCamara) brazoCamara.localRotation = Quaternion.Euler(-16f - osc * 8f, 0f, 0f);
            if (brazoLibre) brazoLibre.localRotation = Quaternion.Euler(osc * 14f, 0f, 0f);
            if (torso) torso.localRotation = Quaternion.Euler(4f, 0f, osc * 2.5f);
        }

        void AplicarPoseFotografiando(bool reducir)
        {
            float leve = reducir ? 0f : Mathf.Sin(Time.time * 2.4f) * 2f;
            if (piernaI) piernaI.localRotation = Quaternion.identity;
            if (piernaD) piernaD.localRotation = Quaternion.identity;
            if (brazoCamara) brazoCamara.localRotation = Quaternion.Euler(-84f + leve, -10f, 0f);
            if (brazoLibre) brazoLibre.localRotation = Quaternion.Euler(-66f, 16f, 0f);
            if (torso) torso.localRotation = Quaternion.Euler(8f, 0f, 0f);
        }

        void AplicarPoseCongeladaPostal()
        {
            if (piernaI) piernaI.localRotation = Quaternion.identity;
            if (piernaD) piernaD.localRotation = Quaternion.identity;
            if (brazoCamara) brazoCamara.localRotation = Quaternion.Euler(-10f, 0f, 54f);
            if (brazoLibre) brazoLibre.localRotation = Quaternion.Euler(0f, 0f, -22f);
            if (torso) torso.localRotation = Quaternion.Euler(-2f, 0f, -5f);
        }

        static Transform CrearPieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 esc, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            Collider col = go.GetComponent<Collider>();
            if (col) Destroy(col);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = esc;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        static Material CrearGrisalla(Shader sh, string nombre, float valor)
        {
            var m = new Material(sh) { name = nombre };
            if (m.HasProperty("_Valor")) m.SetFloat("_Valor", valor);
            return m;
        }

        static Material CrearImpreso(Shader sh, string nombre, Color color)
        {
            var m = new Material(sh) { name = nombre };
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            return m;
        }

        static void DestruirMat(Material m)
        {
            if (m) Destroy(m);
        }
    }
}
