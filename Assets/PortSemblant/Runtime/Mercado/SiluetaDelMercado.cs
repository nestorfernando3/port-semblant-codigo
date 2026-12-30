using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// La Silueta plana del Mercado: se despega en el acto 4 del cartel de la vendedora de círculo cerrado
    /// dejando el hueco vacío de su forma, nunca habla, señala con puntos impresos en el suelo a qué letrero va,
    /// pega etiquetas en 4 s sobre letreros sin color y suelta sus hojas durante 7 s al distraerla.
    /// Permanece desactivada mientras sigue en el cartel para no sumar renderers impresos antes del acto 4.
    /// </summary>
    public sealed class SiluetaDelMercado : MonoBehaviour
    {
        static readonly int IdColor = Shader.PropertyToID("_Color");
        const int MaxPuntosSuelo = 28;

        readonly LogicaSiluetaMercado logica = new();

        GameObject cuerpoVisual;
        Transform brazoPegar;
        Transform manoHojas;
        Transform[] hojasVolantes = new Transform[5];
        Vector3[] offsetsHojas = new Vector3[5];
        GameObject etiquetaPegado;
        Transform etiquetaPegadoT;

        // Hueco vacío con la silueta recortada sobre el cartel de LA MARCHANDE mientras la Silueta anda suelta.
        GameObject huecoCartel;

        // Línea de puntos impresos en el suelo señalando hacia qué letrero se dirige.
        GameObject contenedorPuntos;
        Transform[] puntosSuelo = new Transform[MaxPuntosSuelo];
        Transform marcaDestinoSuelo;

        Material matNegro;
        Material matCarmin;
        Material matCrema;
        Material matMostaza;

        Vector3 posCartelMundo;
        Vector3 posPatrulla = new(0.8f, 0f, 16.5f);
        float relojPaso;
        float tiempoVisual;
        PuestoMercadoJuego puestoEnPegado;
        Vector3? posicionSenueloObjetivo;

        public LogicaSiluetaMercado Logica => logica;
        public EstadoSilueta Estado => logica.Estado;
        public bool Activa => logica.Activa;
        public bool AmenazandoLetrero => logica.AmenazandoLetrero;
        public bool SiguiendoSenueloPez => logica.SiguiendoSenueloPez;
        public bool AmenazaA(string idSigno) => logica.AmenazandoLetrero && logica.IdSignoObjetivo == idSigno;
        public bool HuecoEnCartelVisible => huecoCartel && huecoCartel.activeSelf;
        public bool LineaDePuntosVisible => contenedorPuntos && contenedorPuntos.activeSelf;
        public Vector3 Posicion => logica.Posicion;

        public void Configurar(Vector3 posicionCartel, Transform cartelVendedora = null)
        {
            posCartelMundo = new Vector3(posicionCartel.x, 0f, posicionCartel.z);
            logica.ReiniciarEnCartel(posCartelMundo);
            ConstruirCuerpoImpreso();
            ConstruirHuecoEnCartel(cartelVendedora);
            ConstruirLineaDePuntosEnSuelo();
            SincronizarVisibilidad();
        }

        void OnDestroy()
        {
            if (matNegro) Destroy(matNegro);
            if (matCarmin) Destroy(matCarmin);
            if (matCrema) Destroy(matCrema);
            if (matMostaza) Destroy(matMostaza);
            if (etiquetaPegado) Destroy(etiquetaPegado);
            if (huecoCartel) Destroy(huecoCartel);
            if (contenedorPuntos) Destroy(contenedorPuntos);
        }

        void ConstruirCuerpoImpreso()
        {
            Shader shImpreso = Shader.Find("PortSemblant/Impreso");
            if (!shImpreso) shImpreso = Shader.Find("Universal Render Pipeline/Unlit");

            matNegro = CrearMaterialImpreso(shImpreso, "MatSiluetaNegro", PaletaImpresa.Negro);
            matCarmin = CrearMaterialImpreso(shImpreso, "MatSiluetaCarmin", PaletaImpresa.Carmin);
            matCrema = CrearMaterialImpreso(shImpreso, "MatSiluetaCrema", PaletaImpresa.Crema);
            matMostaza = CrearMaterialImpreso(shImpreso, "MatSiluetaMostaza", PaletaImpresa.Mostaza);

            cuerpoVisual = new GameObject("CuerpoSiluetaImpreso");
            cuerpoVisual.transform.SetParent(transform, false);

            // Silueta recortada plana (lámina del catálogo de 0,06 m): vuelo de falda acampanado y hombros
            // claramente diferenciados de cualquier poste vertical en color, grises y 320 px.
            Pieza("FaldaBase", cuerpoVisual.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.76f, 0.44f, 0.06f), matNegro);
            Pieza("Falda", cuerpoVisual.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.58f, 0.56f, 0.06f), matNegro);
            Pieza("Delantal", cuerpoVisual.transform, new Vector3(0f, 0.50f, 0.036f), new Vector3(0.42f, 0.68f, 0.02f), matCrema);
            Pieza("DelantalDorso", cuerpoVisual.transform, new Vector3(0f, 0.50f, -0.036f), new Vector3(0.38f, 0.64f, 0.02f), matCrema);
            Pieza("Faja", cuerpoVisual.transform, new Vector3(0f, 0.92f, 0f), new Vector3(0.54f, 0.12f, 0.078f), matMostaza);
            Pieza("BordeTorso", cuerpoVisual.transform, new Vector3(0f, 1.24f, 0f), new Vector3(0.56f, 0.54f, 0.056f), matNegro);
            Pieza("Torso", cuerpoVisual.transform, new Vector3(0f, 1.24f, 0.004f), new Vector3(0.46f, 0.46f, 0.064f), matCarmin);
            Pieza("Cuello", cuerpoVisual.transform, new Vector3(0f, 1.53f, 0f), new Vector3(0.14f, 0.12f, 0.05f), matNegro);

            // Círculo CERRADO en la cabeza (la marca exacta de Le Catalogue frente al círculo abierto de la figura).
            Transform aro = new GameObject("CirculoCerrado").transform;
            aro.SetParent(cuerpoVisual.transform, false);
            aro.localPosition = new Vector3(0f, 1.79f, 0f);
            Pieza("DiscoCrema", aro, Vector3.zero, new Vector3(0.36f, 0.36f, 0.045f), matCrema);
            const int Segs = 12;
            for (int i = 0; i < Segs; i++)
            {
                float ang = i * (360f / Segs) * Mathf.Deg2Rad;
                Transform s = Pieza("Aro_" + i, aro,
                    new Vector3(Mathf.Cos(ang) * 0.20f, Mathf.Sin(ang) * 0.20f, 0f),
                    new Vector3(0.135f, 0.068f, 0.072f), matNegro);
                s.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 90f);
            }

            // Brazo derecho extendido al andar con la etiqueta impresa de borde negro (rompe el contorno de poste).
            brazoPegar = new GameObject("BrazoPegar").transform;
            brazoPegar.SetParent(cuerpoVisual.transform, false);
            brazoPegar.localPosition = new Vector3(0.28f, 1.38f, 0f);
            Pieza("BrazoD", brazoPegar, new Vector3(0.08f, -0.22f, 0.04f), new Vector3(0.12f, 0.48f, 0.062f), matNegro);
            Pieza("EtiquetaBorde", brazoPegar, new Vector3(0.11f, -0.46f, 0.065f), new Vector3(0.28f, 0.22f, 0.028f), matNegro);
            Pieza("EtiquetaEnMano", brazoPegar, new Vector3(0.11f, -0.46f, 0.072f), new Vector3(0.22f, 0.16f, 0.032f), matCrema);
            Pieza("EtiquetaSello", brazoPegar, new Vector3(0.11f, -0.46f, 0.078f), new Vector3(0.14f, 0.07f, 0.034f), matMostaza);

            // Brazo izquierdo separado con el fajo de hojas sueltas de catálogo.
            manoHojas = new GameObject("ManoHojas").transform;
            manoHojas.SetParent(cuerpoVisual.transform, false);
            manoHojas.localPosition = new Vector3(-0.29f, 1.30f, 0.04f);
            Pieza("BrazoI", manoHojas, new Vector3(-0.08f, -0.16f, 0f), new Vector3(0.12f, 0.44f, 0.062f), matNegro);

            for (int i = 0; i < hojasVolantes.Length; i++)
            {
                Transform h = new GameObject("HojaCatalogo_" + i).transform;
                h.SetParent(cuerpoVisual.transform, false);
                Pieza("HojaBorde", h, Vector3.zero, new Vector3(0.32f, 0.016f, 0.40f), matNegro);
                Pieza("HojaCrema", h, new Vector3(0f, 0.008f, 0f), new Vector3(0.28f, 0.016f, 0.36f), matCrema);
                Pieza("BandaCarmin", h, new Vector3(0f, 0.015f, 0.06f), new Vector3(0.23f, 0.012f, 0.09f), matCarmin);
                hojasVolantes[i] = h;
                float a = i * (Mathf.PI * 2f / hojasVolantes.Length) + 0.4f;
                float r = 0.72f + (i % 2) * 0.42f;
                offsetsHojas[i] = new Vector3(Mathf.Cos(a) * r, 0.03f, Mathf.Sin(a) * r);
            }

            // Etiqueta impresa que sube sobre el letrero durante los 4 s de pegado.
            etiquetaPegado = new GameObject("EtiquetaPegadoSilueta");
            etiquetaPegado.transform.SetParent(transform.parent, false);
            etiquetaPegadoT = etiquetaPegado.transform;
            Pieza("FondoEtiqueta", etiquetaPegadoT, Vector3.zero, new Vector3(1.52f, 0.96f, 0.03f), matCarmin);
            Pieza("MarcoEtiqueta", etiquetaPegadoT, new Vector3(0f, 0f, -0.02f), new Vector3(1.32f, 0.72f, 0.02f), matCrema);
            Pieza("SelloEtiqueta", etiquetaPegadoT, new Vector3(0f, 0f, -0.035f), new Vector3(0.75f, 0.22f, 0.02f), matMostaza);
            etiquetaPegado.SetActive(false);
        }

        void ConstruirHuecoEnCartel(Transform cartelVendedora)
        {
            if (!cartelVendedora) return;
            Transform caraCartel = cartelVendedora.Find("CartelImpresoVendedora") ?? cartelVendedora;

            // Recorte vacío sobre la figura de LA MARCHANDE (x=-0,118 m; encima del mostrador rojo en y=-0,324 m).
            // Queda el papel crema vacío con fino borde negro donde estaba la vendedora; la bandeja de pez sigue aparte.
            huecoCartel = new GameObject("HuecoCartelVendedora");
            huecoCartel.transform.SetParent(caraCartel, false);
            huecoCartel.transform.localPosition = new Vector3(-0.118f, 0f, -0.028f);
            huecoCartel.transform.localRotation = Quaternion.identity;

            // Túnica recortada solo por encima del mostrador (y = -0,315 hasta y = +0,355).
            Pieza("HuecoCuerpoSupBorde", huecoCartel.transform, new Vector3(0f, 0.14f, 0.002f), new Vector3(0.41f, 0.44f, 0.008f), matNegro);
            Pieza("HuecoCuerpoSupCrema", huecoCartel.transform, new Vector3(0f, 0.14f, -0.003f), new Vector3(0.35f, 0.39f, 0.008f), matCrema);
            Pieza("HuecoCuerpoInfBorde", huecoCartel.transform, new Vector3(0f, -0.14f, 0.002f), new Vector3(0.47f, 0.36f, 0.008f), matNegro);
            Pieza("HuecoCuerpoInfCrema", huecoCartel.transform, new Vector3(0f, -0.135f, -0.003f), new Vector3(0.41f, 0.32f, 0.008f), matCrema);

            // Cuello recortado.
            Pieza("HuecoCuelloBorde", huecoCartel.transform, new Vector3(0f, 0.39f, 0.002f), new Vector3(0.12f, 0.14f, 0.008f), matNegro);
            Pieza("HuecoCuelloCrema", huecoCartel.transform, new Vector3(0f, 0.39f, -0.003f), new Vector3(0.08f, 0.13f, 0.008f), matCrema);

            // Cabeza circular cerrada (disco perfecto en cilindro girado 90 grados, centro y=+0,602, diámetro ~0,50 m).
            Transform cabBorde = PiezaCilindro("HuecoCabezaBorde", huecoCartel.transform,
                new Vector3(0f, 0.602f, 0.002f), new Vector3(0.51f, 0.004f, 0.51f), matNegro);
            cabBorde.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Transform cabCrema = PiezaCilindro("HuecoCabezaCrema", huecoCartel.transform,
                new Vector3(0f, 0.602f, -0.003f), new Vector3(0.45f, 0.005f, 0.45f), matCrema);
            cabCrema.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Brazo derecho extendido hacia la bandeja (+X), dejando la bandeja del pez intacta.
            Transform brBorde = Pieza("HuecoBrazoBorde", huecoCartel.transform,
                new Vector3(0.24f, 0.08f, 0.002f), new Vector3(0.38f, 0.14f, 0.008f), matNegro);
            brBorde.localRotation = Quaternion.Euler(0f, 0f, -24f);
            Transform brCrema = Pieza("HuecoBrazoCrema", huecoCartel.transform,
                new Vector3(0.24f, 0.08f, -0.003f), new Vector3(0.34f, 0.095f, 0.008f), matCrema);
            brCrema.localRotation = Quaternion.Euler(0f, 0f, -24f);

            huecoCartel.SetActive(false);
        }

        void ConstruirLineaDePuntosEnSuelo()
        {
            contenedorPuntos = new GameObject("LineaPuntosSilueta");
            contenedorPuntos.transform.SetParent(transform.parent, false);

            for (int i = 0; i < MaxPuntosSuelo; i++)
            {
                Material m = (i % 2 == 0) ? matCarmin : matNegro;
                Transform pt = Pieza("PuntoImpreso_" + i, contenedorPuntos.transform, Vector3.zero, new Vector3(0.26f, 0.030f, 0.26f), m);
                Pieza("BordeCrema_" + i, pt, new Vector3(0f, -0.25f, 0f), new Vector3(1.42f, 0.65f, 1.42f), matCrema);
                pt.gameObject.SetActive(false);
                puntosSuelo[i] = pt;
            }

            // Marco impreso a los pies del letrero amenazado o del señuelo en suelo (una sola línea a la vez).
            var destGo = new GameObject("MarcaDestinoSilueta");
            destGo.transform.SetParent(contenedorPuntos.transform, false);
            Pieza("BordeExternoDestino", destGo.transform, new Vector3(0f, -0.004f, 0f), new Vector3(0.92f, 0.022f, 0.92f), matNegro);
            Pieza("BordeDestino", destGo.transform, Vector3.zero, new Vector3(0.80f, 0.026f, 0.80f), matCarmin);
            Pieza("CentroDestino", destGo.transform, new Vector3(0f, 0.006f, 0f), new Vector3(0.54f, 0.026f, 0.54f), matCrema);
            marcaDestinoSuelo = destGo.transform;

            contenedorPuntos.SetActive(false);
        }

        static Material CrearMaterialImpreso(Shader sh, string nombre, Color color)
        {
            var m = new Material(sh) { name = nombre, hideFlags = HideFlags.HideAndDontSave };
            m.SetColor(IdColor, color);
            return m;
        }

        static Transform Pieza(string nombre, Transform padre, Vector3 pos, Vector3 esc, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = nombre;
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(padre, false);
            g.transform.localPosition = pos;
            g.transform.localScale = esc;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }

        static Transform PiezaCilindro(string nombre, Transform padre, Vector3 pos, Vector3 esc, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = nombre;
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(padre, false);
            g.transform.localPosition = pos;
            g.transform.localScale = esc;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }

        public void ReiniciarEnCartel()
        {
            logica.ReiniciarEnCartel(posCartelMundo);
            puestoEnPegado = null;
            posicionSenueloObjetivo = null;
            relojPaso = 0f;
            tiempoVisual = 0f;
            SincronizarVisibilidad();
        }

        public bool Despertar(bool inmediatoEnNave = false)
        {
            bool ok = logica.Despertar(inmediatoEnNave ? posPatrulla : posCartelMundo);
            if (ok)
            {
                transform.position = logica.Posicion;
                SincronizarVisibilidad();
            }
            return ok;
        }

        public bool Distraer()
        {
            bool ok = logica.Distraer();
            if (ok)
            {
                puestoEnPegado = null;
                posicionSenueloObjetivo = null;
                if (etiquetaPegado) etiquetaPegado.SetActive(false);
                if (contenedorPuntos) contenedorPuntos.SetActive(false);
                ActualizarAnimacionPartes(OpcionesDelJuego.ReducirMovimiento);
            }
            return ok;
        }

        public EventoSilueta Avanzar(
            float dt,
            IReadOnlyList<ObjetivoSiluetaPuesto> objetivos,
            IReadOnlyList<PuestoMercadoJuego> puestos,
            bool todosPrincipalesConColor,
            Transform figura,
            out string signoAfectado)
        {
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
            {
                signoAfectado = null;
                return EventoSilueta.Ninguno;
            }

            if (Activa) tiempoVisual += dt;
            float zPatrulla = 19.5f + Mathf.Sin(tiempoVisual * 0.28f) * 6.0f;
            posPatrulla = new Vector3(0.6f, 0f, zPatrulla);

            EventoSilueta ev = logica.Avanzar(dt, objetivos, todosPrincipalesConColor, posCartelMundo, posPatrulla, out signoAfectado);
            SincronizarVisibilidad();

            if (!Activa) return ev;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            Vector3 posVisual = logica.Posicion;

            // Nunca choca ni toca a la figura: se aparta suavemente de lado si se cruzan muy cerca.
            if (figura)
            {
                Vector3 dFig = posVisual - figura.position;
                dFig.y = 0f;
                float m = dFig.magnitude;
                if (m > 0.001f && m < 1.10f)
                    posVisual += (dFig / m) * (1.10f - m);
            }

            if (Estado == EstadoSilueta.CaminandoHaciaLetrero || Estado == EstadoSilueta.Patrullando || Estado == EstadoSilueta.VolviendoAlCartel)
                relojPaso += dt * 7.5f;

            float pasoVertical = (!reducir && (Estado == EstadoSilueta.CaminandoHaciaLetrero || Estado == EstadoSilueta.Patrullando || Estado == EstadoSilueta.VolviendoAlCartel))
                ? Mathf.Abs(Mathf.Sin(relojPaso)) * 0.06f
                : 0f;

            transform.position = new Vector3(posVisual.x, pasoVertical, posVisual.z);

            puestoEnPegado = AmenazandoLetrero ? BuscarPuesto(puestos, logica.IdSignoObjetivo) : null;
            posicionSenueloObjetivo = SiguiendoSenueloPez ? BuscarPosicionObjetivo(objetivos, logica.IdSignoObjetivo) : null;
            Vector3 mirada = logica.DireccionMirada;
            if (Estado == EstadoSilueta.PegandoEtiqueta && puestoEnPegado != null)
            {
                Vector3 haciaLetrero = puestoEnPegado.PosicionLetreroMundo - transform.position;
                haciaLetrero.y = 0f;
                if (haciaLetrero.sqrMagnitude > 0.001f) mirada = haciaLetrero.normalized;
            }
            else if (SiguiendoSenueloPez && posicionSenueloObjetivo.HasValue)
            {
                Vector3 haciaSenuelo = posicionSenueloObjetivo.Value - transform.position;
                haciaSenuelo.y = 0f;
                if (haciaSenuelo.sqrMagnitude > 0.001f) mirada = haciaSenuelo.normalized;
            }
            if (mirada.sqrMagnitude > 0.001f)
            {
                Quaternion rotObj = Quaternion.LookRotation(mirada, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotObj, 1f - Mathf.Exp(-8f * Mathf.Max(dt, 0.001f)));
            }

            ActualizarAnimacionPartes(reducir);
            ActualizarLineaDePuntos(reducir);
            return ev;
        }

        void ActualizarLineaDePuntos(bool reducir)
        {
            if (!contenedorPuntos) return;
            bool haciaLetrero = AmenazandoLetrero && puestoEnPegado != null;
            bool haciaSenuelo = !haciaLetrero && SiguiendoSenueloPez && posicionSenueloObjetivo.HasValue;
            bool mostrar = haciaLetrero || haciaSenuelo;
            if (contenedorPuntos.activeSelf != mostrar)
                contenedorPuntos.SetActive(mostrar);
            if (!mostrar) return;

            Vector3 meta = haciaLetrero ? puestoEnPegado.PosicionFrente : posicionSenueloObjetivo.Value;
            Vector3 origen = new(transform.position.x, 0.042f, transform.position.z);
            Vector3 destino = new(meta.x, 0.042f, meta.z);
            Vector3 delta = destino - origen;
            float largo = delta.magnitude;
            Vector3 dir = largo > 0.001f ? delta / largo : Vector3.forward;
            Quaternion rotLinea = Quaternion.LookRotation(dir, Vector3.up);

            const float Paso = 0.72f;
            float desplazamiento = reducir ? 0f : Mathf.Repeat(tiempoVisual * 0.9f, Paso);
            int activos = Mathf.Min(MaxPuntosSuelo, Mathf.FloorToInt(largo / Paso));

            for (int i = 0; i < MaxPuntosSuelo; i++)
            {
                Transform pt = puntosSuelo[i];
                if (!pt) continue;
                float d = i * Paso + desplazamiento;
                if (i < activos && d > 0.35f && d < largo - 0.35f)
                {
                    pt.SetPositionAndRotation(origen + dir * d, rotLinea);
                    if (!pt.gameObject.activeSelf) pt.gameObject.SetActive(true);
                }
                else if (pt.gameObject.activeSelf)
                {
                    pt.gameObject.SetActive(false);
                }
            }

            if (marcaDestinoSuelo)
            {
                float pulso = reducir ? 1f : (1f + Mathf.Sin(tiempoVisual * 5.2f) * 0.12f);
                marcaDestinoSuelo.SetPositionAndRotation(destino, rotLinea);
                marcaDestinoSuelo.localScale = new Vector3(pulso, 1f, pulso);
            }
        }

        void ActualizarAnimacionPartes(bool reducir)
        {
            if (!cuerpoVisual) return;

            if (Estado == EstadoSilueta.RecogiendoHojas)
            {
                float frac = Mathf.Clamp01(logica.TiempoEnEstado / LogicaSiluetaMercado.DuracionRecogerHojas);
                int recogidas = Mathf.FloorToInt(frac * hojasVolantes.Length);
                cuerpoVisual.transform.localRotation = Quaternion.Euler(26f, 0f, 0f);
                if (brazoPegar) brazoPegar.localRotation = Quaternion.Euler(-20f, 0f, 0f);
                if (manoHojas) manoHojas.localRotation = Quaternion.identity;

                for (int i = 0; i < hojasVolantes.Length; i++)
                {
                    if (!hojasVolantes[i]) continue;
                    if (i < recogidas)
                    {
                        hojasVolantes[i].localPosition = new Vector3(-0.36f, 1.02f + i * 0.025f, 0.14f);
                        hojasVolantes[i].localRotation = Quaternion.identity;
                    }
                    else
                    {
                        float aleteo = reducir ? 0f : Mathf.Sin(tiempoVisual * 4f + i * 1.7f) * 8f;
                        hojasVolantes[i].localPosition = offsetsHojas[i];
                        hojasVolantes[i].localRotation = Quaternion.Euler(0f, i * 47f + aleteo, 0f);
                    }
                }
            }
            else
            {
                cuerpoVisual.transform.localRotation = Quaternion.identity;
                bool caminandoConObjetivo = Estado == EstadoSilueta.CaminandoHaciaLetrero;
                if (manoHojas)
                {
                    manoHojas.localRotation = caminandoConObjetivo
                        ? Quaternion.Euler(-14f, 0f, -32f)
                        : Quaternion.Euler(0f, 0f, -20f);
                }

                for (int i = 0; i < hojasVolantes.Length; i++)
                {
                    if (!hojasVolantes[i]) continue;
                    float abanico = (i - 2) * 8f;
                    hojasVolantes[i].localPosition = new Vector3(-0.46f - i * 0.022f, 1.00f + i * 0.032f, 0.14f);
                    hojasVolantes[i].localRotation = Quaternion.Euler(0f, abanico, 22f);
                }

                if (brazoPegar)
                {
                    if (Estado == EstadoSilueta.PegandoEtiqueta)
                    {
                        float ang = Mathf.Lerp(-40f, -135f, logica.ProgresoPegar);
                        brazoPegar.localRotation = Quaternion.Euler(ang, 0f, 12f);
                    }
                    else if (caminandoConObjetivo)
                    {
                        // Al perseguir un cartel o el señuelo, levanta la etiqueta hacia fuera: silueta inconfundible a 320 px.
                        brazoPegar.localRotation = Quaternion.Euler(-44f, 0f, 34f);
                    }
                    else
                    {
                        brazoPegar.localRotation = Quaternion.Euler(-12f, 0f, 22f);
                    }
                }
            }

            bool mostrandoPegado = Estado == EstadoSilueta.PegandoEtiqueta && puestoEnPegado != null;
            if (etiquetaPegado)
            {
                if (etiquetaPegado.activeSelf != mostrandoPegado)
                    etiquetaPegado.SetActive(mostrandoPegado);

                if (mostrandoPegado)
                {
                    float p = logica.ProgresoPegar;
                    Vector3 normal = -(puestoEnPegado.RotacionLetreroMundo * Vector3.forward);
                    etiquetaPegadoT.position = puestoEnPegado.PosicionLetreroMundo + normal * 0.05f + Vector3.down * (0.35f * (1f - p));
                    etiquetaPegadoT.rotation = puestoEnPegado.RotacionLetreroMundo;
                    etiquetaPegadoT.localScale = new Vector3(1f, Mathf.Max(0.12f, p), 1f);
                }
            }
        }

        void SincronizarVisibilidad()
        {
            bool visible = Activa;
            if (cuerpoVisual && cuerpoVisual.activeSelf != visible)
                cuerpoVisual.SetActive(visible);
            if (huecoCartel && huecoCartel.activeSelf != visible)
                huecoCartel.SetActive(visible);
            if (!visible)
            {
                posicionSenueloObjetivo = null;
                if (etiquetaPegado && etiquetaPegado.activeSelf) etiquetaPegado.SetActive(false);
                if (contenedorPuntos && contenedorPuntos.activeSelf) contenedorPuntos.SetActive(false);
            }
        }

        static Vector3? BuscarPosicionObjetivo(IReadOnlyList<ObjetivoSiluetaPuesto> objetivos, string idSigno)
        {
            if (objetivos == null || string.IsNullOrEmpty(idSigno)) return null;
            for (int i = 0; i < objetivos.Count; i++)
                if (string.Equals(objetivos[i].IdSigno, idSigno, System.StringComparison.Ordinal))
                    return objetivos[i].PosicionFrente;
            return null;
        }

        static PuestoMercadoJuego BuscarPuesto(IReadOnlyList<PuestoMercadoJuego> puestos, string idSigno)
        {
            if (puestos == null || string.IsNullOrEmpty(idSigno)) return null;
            for (int i = 0; i < puestos.Count; i++)
                if (puestos[i] != null && puestos[i].IdSigno == idSigno)
                    return puestos[i];
            return null;
        }
    }
}
