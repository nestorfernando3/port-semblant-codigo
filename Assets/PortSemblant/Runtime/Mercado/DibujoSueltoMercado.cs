using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado
{
    public enum EstadoDibujoMercado
    {
        Oculto = 0,
        Suelto = 1,
        Llevado = 2,
        Colgado = 3,
        Consumido = 4,
    }

    /// <summary>
    /// Representa en la escena un dibujo de tinta sobre papel del Mercado:
    /// puede esperar quieto, volar con el viento en una ruta fija, sostenerlo una gaviota posada,
    /// ir detrás de la figura como cometa en el hilo o quedar estampado en un letrero.
    /// </summary>
    public sealed class DibujoSueltoMercado : MonoBehaviour
    {
        static readonly int IdFoco = Shader.PropertyToID("_Foco");
        static readonly int IdHaloAlcance = Shader.PropertyToID("_HaloAlcance");
        static readonly int IdModoHueco = Shader.PropertyToID("_ModoHueco");
        static readonly int IdArrugado = Shader.PropertyToID("_Arrugado");
        static readonly int IdEstampado = Shader.PropertyToID("_Estampado");
        static readonly int IdOpacidad = Shader.PropertyToID("_Opacidad");
        static readonly int IdTintePapel = Shader.PropertyToID("_TintePapel");
        static readonly int IdValorGrisalla = Shader.PropertyToID("_Valor");

        static readonly Dictionary<string, Texture2D> CacheIconos = new();
        static bool ganchoSalidaRegistrado;

        const float MinXEntrada = -9.6f;
        const float MaxXEntrada = 6.2f;
        const float MinXRecinto = -20.4f;
        const float MaxXRecinto = 20.4f;
        const float MinZEntrada = 2.6f;
        const float MaxZAlcanzable = 42.8f;

        static Vector3 AcotarARecintoAlcanzable(Vector3 p)
        {
            // En pasarela o azoteas (y > 2,2 m) conserva siempre el plano elevado sin bajar la hoja a la nave.
            if (p.y > 2.2f)
                return p;

            float y = Mathf.Max(0.86f, p.y);
            // En el Muelle (z < 2,6 m), acota solo a la anchura caminable del muelle.
            if (p.z < MinZEntrada)
                return new Vector3(Mathf.Clamp(p.x, -5.4f, 5.4f), y, Mathf.Clamp(p.z, -58.0f, MinZEntrada));

            float z = Mathf.Clamp(p.z, MinZEntrada, MaxZAlcanzable);
            // Incluye nave central, bahías laterales (puestos/baldes/toldos) y recovecos traseros sin teletransportar.
            float minX = z < 10.5f ? MinXEntrada : MinXRecinto;
            float maxX = z < 10.5f ? MaxXEntrada : MaxXRecinto;
            return new Vector3(Mathf.Clamp(p.x, minX, maxX), y, z);
        }

        static void AsegurarGanchoSalida()
        {
            if (ganchoSalidaRegistrado) return;
            ganchoSalidaRegistrado = true;
            Application.quitting += LiberarCacheEstatica;
        }

        public static void LiberarCacheEstatica()
        {
            foreach (Texture2D tex in CacheIconos.Values)
            {
                if (!tex) continue;
                if (Application.isPlaying) Destroy(tex);
                else DestroyImmediate(tex);
            }
            CacheIconos.Clear();
        }

        DefinicionDibujoMercado definicion;
        EstadoDibujoMercado estado = EstadoDibujoMercado.Oculto;
        Transform raizVisual;
        Transform papelTransform;
        MeshFilter filtroPapel;
        MeshRenderer rendererPapel;
        Mesh mallaSiluetaAmbigua;
        Material materialPapel;
        MaterialPropertyBlock bloquePapel;
        bool esAmbiguoVisual;
        Vector3? atraccionCometaObjetivo;

        // Planeo lento al salir despedido de un toldo (búsqueda 5).
        bool planeando;
        float relojPlaneo;
        float duracionPlaneo = 3.2f;
        Vector3 inicioPlaneo;
        Vector3 destinoPlaneo;

        // Cometa y estampado.
        float tiempoEstampado;
        float focoObjetivo;
        float focoActual;
        float haloObjetivo;
        float haloActual;
        float fase;
        float alturaBaseSuelto = 0.92f;
        Vector3 ultimoApoyo;
        Vector3 posColgado;
        Quaternion rotColgado;
        Vector2 tamanoColgado = new(1.35f, 0.92f);

        public DefinicionDibujoMercado Definicion => definicion;
        public string IdDibujo => definicion != null ? definicion.idDibujo : string.Empty;
        public EstadoDibujoMercado Estado => estado;
        public bool PuedeSerAtrapado => estado == EstadoDibujoMercado.Suelto && gameObject.activeSelf && !planeando;
        public bool Planeando => planeando;
        public bool EsFormaSiluetaAmbigua => esAmbiguoVisual;
        public Mesh MallaHoja => filtroPapel ? filtroPapel.sharedMesh : null;
        public Texture2D TexturaActual => materialPapel ? materialPapel.mainTexture as Texture2D : null;
        public Vector3 PosicionOrigen => definicion != null ? definicion.posicionOrigen : transform.position;
        public Vector3 PosicionCaptura => papelTransform ? papelTransform.position : transform.position;

        static readonly Vector2 EscalaSueltoNormal = new(0.84f, 0.62f);
        static readonly Vector2 EscalaSueltoAmbiguo = new(1.06f, 0.54f);
        static readonly Vector2 EscalaCometaNormal = new(0.62f, 0.46f);
        static readonly Vector2 EscalaCometaAmbiguo = new(0.84f, 0.42f);

        public static Texture2D ObtenerTexturaIcono(string icono)
        {
            if (string.IsNullOrWhiteSpace(icono)) icono = "pez";
            if (CacheIconos.TryGetValue(icono, out Texture2D existente) && existente)
                return existente;
            AsegurarGanchoSalida();
            Texture2D tex = string.Equals(icono, "pez", System.StringComparison.Ordinal)
                ? DibujarTexturaPezAmbiguo()
                : DibujanteDeIconosDeTinta.Dibujar(icono);
            tex.hideFlags = HideFlags.HideAndDontSave;
            CacheIconos[icono] = tex;
            return tex;
        }

        public void FijarAtraccionCometa(Vector3? objetivoMundo) => atraccionCometaObjetivo = objetivoMundo;

        public void Configurar(DefinicionDibujoMercado def, float semillaFase)
        {
            definicion = def;
            fase = semillaFase;
            bloquePapel = new MaterialPropertyBlock();

            ConstruirVisuales();
            VolverAlOrigen(ocultar: true);
        }

        void OnDestroy()
        {
            if (materialPapel) Destroy(materialPapel);
            if (mallaSiluetaAmbigua) Destroy(mallaSiluetaAmbigua);
        }

        void ConstruirVisuales()
        {
            esAmbiguoVisual = definicion != null && definicion.esAmbiguo;
            Shader shPapel = Shader.Find("PortSemblant/DibujoPapel");
            if (!shPapel) shPapel = Shader.Find("Sprites/Default");
            materialPapel = new Material(shPapel) { name = "MatDibujo_" + IdDibujo, hideFlags = HideFlags.HideAndDontSave };
            materialPapel.mainTexture = ObtenerTexturaIcono(definicion.icono);

            raizVisual = new GameObject("VisualDibujo").transform;
            raizVisual.SetParent(transform, false);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = esAmbiguoVisual ? "SiluetaPezDiscontinuo" : "HojaTinta";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(raizVisual, false);
            filtroPapel = quad.GetComponent<MeshFilter>();
            if (esAmbiguoVisual)
            {
                mallaSiluetaAmbigua = CrearMallaSiluetaPezAmbiguo();
                filtroPapel.sharedMesh = mallaSiluetaAmbigua;
            }
            Vector2 esc = esAmbiguoVisual ? EscalaSueltoAmbiguo : EscalaSueltoNormal;
            quad.transform.localScale = new Vector3(esc.x, esc.y, 1f);
            rendererPapel = quad.GetComponent<MeshRenderer>();
            rendererPapel.sharedMaterial = materialPapel;
            rendererPapel.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendererPapel.receiveShadows = false;
            papelTransform = quad.transform;
        }

        public void OcultarEnEscondite()
        {
            estado = EstadoDibujoMercado.Oculto;
            planeando = false;
            relojPlaneo = 0f;
            tiempoEstampado = 0f;
            focoObjetivo = 0f;
            haloObjetivo = 0f;
            gameObject.SetActive(false);
        }

        /// <summary>Revela el dibujo en el lugar exacto donde se descubrió: ya no hay que volver a buscarlo.</summary>
        public void RevelarEn(Vector3 posicionMundo)
        {
            planeando = false;
            SoltarSueltoEn(posicionMundo);
        }

        /// <summary>Lanza el dibujo desde lo alto de un toldo para que baje planeando y haya que ir a por él.</summary>
        public void RevelarPlaneandoDesde(Vector3 origenAire, Vector3 destinoSuelo, float duracion = 3.2f)
        {
            estado = EstadoDibujoMercado.Suelto;
            planeando = true;
            relojPlaneo = 0f;
            duracionPlaneo = Mathf.Max(1.2f, duracion);
            inicioPlaneo = origenAire;
            destinoPlaneo = AcotarARecintoAlcanzable(new Vector3(destinoSuelo.x, Mathf.Max(0.88f, destinoSuelo.y), destinoSuelo.z));
            ultimoApoyo = destinoPlaneo;
            alturaBaseSuelto = destinoPlaneo.y;
            transform.position = inicioPlaneo;
            Vector2 escBase = esAmbiguoVisual ? EscalaSueltoAmbiguo : EscalaSueltoNormal;
            if (papelTransform) papelTransform.localScale = new Vector3(escBase.x, escBase.y, 1f);
            gameObject.SetActive(true);
            AplicarPropiedadesPapel(0.25f, 0.5f, 0f, 0f, 1f, Color.clear);
        }

        public void VolverAlOrigen(bool ocultar = false)
        {
            if (ocultar)
            {
                OcultarEnEscondite();
                return;
            }
            planeando = false;
            estado = EstadoDibujoMercado.Suelto;
            tiempoEstampado = 0f;
            focoObjetivo = 0f;
            atraccionCometaObjetivo = null;
            alturaBaseSuelto = Mathf.Max(0.86f, definicion.posicionOrigen.y);
            ultimoApoyo = AcotarARecintoAlcanzable(definicion.posicionOrigen);
            transform.position = definicion.posicionOrigen;
            Vector2 escBase = esAmbiguoVisual ? EscalaSueltoAmbiguo : EscalaSueltoNormal;
            if (papelTransform) papelTransform.localScale = new Vector3(escBase.x, escBase.y, 1f);
            gameObject.SetActive(true);
            AplicarPropiedadesPapel(0f, 0f, 0f, 0f, 1f, Color.clear);
        }

        public void AtraparComoCometa(Vector3 direccionEscapeGaviota)
        {
            planeando = false;
            estado = EstadoDibujoMercado.Llevado;
            tiempoEstampado = 0f;
            atraccionCometaObjetivo = null;
            gameObject.SetActive(true);
            Vector2 escCometa = esAmbiguoVisual ? EscalaCometaAmbiguo : EscalaCometaNormal;
            if (papelTransform) papelTransform.localScale = new Vector3(escCometa.x, escCometa.y, 1f);
            AplicarPropiedadesPapel(0.25f, 0f, 0f, 0f, 1f, Color.clear);
        }

        public void ColgarEnLetrero(Vector3 posMundo, Quaternion rotMundo, Vector2 tamano)
        {
            planeando = false;
            estado = EstadoDibujoMercado.Colgado;
            posColgado = posMundo;
            rotColgado = rotMundo;
            tamanoColgado = tamano;
            tiempoEstampado = 1f;
            colgadoAsentado = false;
            atraccionCometaObjetivo = null;

            gameObject.SetActive(true);
            transform.SetPositionAndRotation(posColgado, rotColgado);
            float factorY = esAmbiguoVisual ? 0.96f : 1.24f;
            if (papelTransform) papelTransform.localScale = new Vector3(tamanoColgado.x * 1.24f, tamanoColgado.y * factorY, 1f);
            AplicarPropiedadesPapel(0f, 0f, 0f, 1f, 1f, Color.clear);
        }

        public void SoltarSueltoEn(Vector3 posicionSuelo)
        {
            planeando = false;
            estado = EstadoDibujoMercado.Suelto;
            tiempoEstampado = 0f;
            atraccionCometaObjetivo = null;
            posicionSuelo = AcotarARecintoAlcanzable(posicionSuelo);
            ultimoApoyo = posicionSuelo;
            alturaBaseSuelto = posicionSuelo.y;

            transform.position = posicionSuelo;
            gameObject.SetActive(true);
            Vector2 escBase = esAmbiguoVisual ? EscalaSueltoAmbiguo : EscalaSueltoNormal;
            if (papelTransform) papelTransform.localScale = new Vector3(escBase.x, escBase.y, 1f);
            AplicarPropiedadesPapel(0f, 0f, 0.15f, 0f, 1f, Color.clear);
        }

        public void MarcarConsumido()
        {
            planeando = false;
            estado = EstadoDibujoMercado.Consumido;
            gameObject.SetActive(false);
        }

        public void FijarFoco(float foco, float halo = 0f)
        {
            focoObjetivo = Mathf.Clamp01(foco);
            haloObjetivo = Mathf.Clamp01(halo);
        }

        public void Actualizar(float dt, Transform figura, Camera camara)
        {
            if (estado == EstadoDibujoMercado.Oculto || estado == EstadoDibujoMercado.Consumido)
                return;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            focoActual = Mathf.MoveTowards(focoActual, focoObjetivo, dt * 6f);
            haloActual = Mathf.MoveTowards(haloActual, haloObjetivo, dt * 6f);
            focoObjetivo = 0f;
            haloObjetivo = 0f;

            switch (estado)
            {
                case EstadoDibujoMercado.Suelto:
                    ActualizarSuelto(dt, figura, camara, reducir);
                    break;

                case EstadoDibujoMercado.Llevado:
                    ActualizarCometa(dt, figura, camara, reducir);
                    break;

                case EstadoDibujoMercado.Colgado:
                    ActualizarColgado(dt, reducir);
                    break;
            }
        }

        void ActualizarSuelto(float dt, Transform figura, Camera camara, bool reducir)
        {
            if (planeando)
            {
                relojPlaneo += dt;
                float u = Mathf.Clamp01(relojPlaneo / duracionPlaneo);
                Vector3 basePos = Vector3.Lerp(inicioPlaneo, destinoPlaneo, u);
                // Sube un instante al salir despedido y luego planea en zigzag suave hasta el suelo.
                float arcoImpulso = Mathf.Sin(Mathf.Clamp01(u * 3.5f) * Mathf.PI) * 0.72f * (1f - u);
                float vaivenLat = reducir ? 0f : Mathf.Sin(u * Mathf.PI * 3.5f) * 0.85f * (1f - u * 0.6f);
                Vector3 dir = destinoPlaneo - inicioPlaneo;
                dir.y = 0f;
                Vector3 lado = dir.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, dir.normalized) : Vector3.right;
                transform.position = basePos + Vector3.up * arcoImpulso + lado * vaivenLat;
                MirarHaciaCamara(camara, reducir ? 0f : Mathf.Sin(u * Mathf.PI * 5f) * 26f);
                AplicarPropiedadesPapel(0.25f, 0.55f, 0f, 0f, 1f, Color.clear);

                if (u >= 1f)
                {
                    planeando = false;
                    transform.position = destinoPlaneo;
                }
                return;
            }

            // Un dibujo que se suelta o se cae queda donde cayó, a la vista: solo se corrige si saliera del recinto caminable.
            Vector3 actual = transform.position;
            Vector3 acotado = AcotarARecintoAlcanzable(actual);
            if (Mathf.Abs(actual.x - acotado.x) > 0.01f || Mathf.Abs(actual.z - acotado.z) > 0.01f)
                // Si la hoja sale del recinto, vuelve al último punto válido. Proyectarla sobre
                // el borde puede enviarla a una esquina de otra bahía, lejos de quien la soltó.
                actual = ultimoApoyo;
            else
                ultimoApoyo = acotado;

            float vaiven = reducir ? 0f : Mathf.Sin(Time.time * 2.2f + fase) * 0.045f;
            float elevacionFoco = focoActual * 0.09f;
            transform.position = new Vector3(actual.x, alturaBaseSuelto + vaiven + elevacionFoco, actual.z);

            float inclinacion = reducir ? -5f : (-6f + Mathf.Sin(Time.time * 2.8f + fase) * 9.5f);
            float escalaFoco = 1f + focoActual * 0.16f;
            Vector2 escBase = esAmbiguoVisual ? EscalaSueltoAmbiguo : EscalaSueltoNormal;
            if (papelTransform) papelTransform.localScale = new Vector3(escBase.x * escalaFoco, escBase.y * escalaFoco, 1f);
            MirarHaciaCamara(camara, inclinacion);
            AplicarPropiedadesPapel(focoActual, haloActual, 0f, 0f, 1f, Color.clear);
        }

        void ActualizarCometa(float dt, Transform figura, Camera camara, bool reducir)
        {
            if (!figura) return;

            Vector3 frente = figura.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.001f) frente = Vector3.forward;
            frente.Normalize();

            Vector3 derecha = Vector3.Cross(Vector3.up, frente).normalized;
            // Siempre baja (y ~ 1,14 m, muy por debajo de la cabeza en 1,74 m) y apartada detrás-derecha de la figura.
            Vector3 objetivo = figura.position - frente * 0.88f + derecha * 0.90f + Vector3.up * 1.14f;

            // Ante un cartel al alcance, la hoja y su hilo se inclinan suavemente hacia el letrero antes de pulsar.
            if (atraccionCometaObjetivo.HasValue)
            {
                Vector3 haciaObj = atraccionCometaObjetivo.Value - objetivo;
                if (haciaObj.sqrMagnitude > 0.01f)
                    objetivo += haciaObj.normalized * Mathf.Min(0.32f, haciaObj.magnitude * 0.16f);
            }

            // Comprueba que nunca se cruce entre la cámara y la cabeza de la figura ni en el centro del encuadre.
            if (camara)
            {
                Vector3 cabeza = figura.position + Vector3.up * 1.65f;
                Vector3 haciaCam = camara.transform.position - cabeza;
                haciaCam.y = 0f;
                if (haciaCam.sqrMagnitude > 0.01f)
                {
                    Vector3 dirCam = haciaCam.normalized;
                    Vector3 rel = objetivo - cabeza;
                    rel.y = 0f;
                    float proj = Vector3.Dot(rel, dirCam);
                    Vector3 lateral = rel - dirCam * proj;
                    if (proj > -0.15f && lateral.magnitude < 0.85f)
                    {
                        Vector3 ladoCam = camara.transform.right;
                        ladoCam.y = 0f;
                        if (ladoCam.sqrMagnitude < 0.001f) ladoCam = derecha;
                        ladoCam.Normalize();
                        objetivo = figura.position + ladoCam * 1.05f - dirCam * 0.55f + Vector3.up * 1.12f;
                    }
                }
            }

            if (!reducir)
            {
                objetivo.y += Mathf.Sin(Time.time * 4.4f + fase) * 0.06f;
                objetivo += derecha * (Mathf.Cos(Time.time * 3.1f + fase) * 0.045f);
            }

            float k = reducir ? 14f : 8.5f;
            transform.position = Vector3.Lerp(transform.position, objetivo, 1f - Mathf.Exp(-k * Mathf.Max(dt, 0.001f)));
            MirarHaciaCamara(camara, reducir ? 0f : Mathf.Sin(Time.time * 3.6f + fase) * 8f);
            AplicarPropiedadesPapel(0.20f, 0f, 0f, 0f, 1f, Color.clear);
        }

        bool colgadoAsentado;

        void ActualizarColgado(float dt, bool reducir)
        {
            if (tiempoEstampado > 0f)
            {
                tiempoEstampado = Mathf.Max(0f, tiempoEstampado - dt * 2.4f);
                colgadoAsentado = false;
            }
            else if (colgadoAsentado)
            {
                return;
            }

            float golpe = reducir ? 0f : Mathf.Sin(tiempoEstampado * Mathf.PI) * 0.14f;
            transform.SetPositionAndRotation(posColgado, rotColgado);
            float factorY = esAmbiguoVisual ? 0.96f : 1.24f;
            if (papelTransform)
                papelTransform.localScale = new Vector3(tamanoColgado.x * 1.24f * (1f + golpe), tamanoColgado.y * factorY * (1f + golpe), 1f);

            AplicarPropiedadesPapel(0f, 0f, 0f, tiempoEstampado, 1f, Color.clear);
            if (tiempoEstampado <= 0f)
                colgadoAsentado = true;
        }

        // ---- Forma y trazo discontinuo del pez cualquiera (distinto por silueta y vacío por dentro) ----

        /// <summary>Contorno suave cerrado (22 vértices) en [-0,5..0,5] de una silueta de pez recortada con cola ahorquillada.</summary>
        static Vector2[] ContornoPezAmbiguo() => new[]
        {
            new Vector2(-0.49f,  0.00f), // 0 hocico
            new Vector2(-0.44f,  0.14f), // 1 frente baja sup
            new Vector2(-0.34f,  0.27f), // 2 frente alta sup
            new Vector2(-0.21f,  0.36f), // 3 lomo ant
            new Vector2(-0.07f,  0.39f), // 4 cumbre lomo
            new Vector2( 0.06f,  0.35f), // 5 lomo post
            new Vector2( 0.16f,  0.23f), // 6 grupa sup
            new Vector2( 0.23f,  0.09f), // 7 cintura cola sup
            new Vector2( 0.36f,  0.28f), // 8 borde cola sup
            new Vector2( 0.48f,  0.43f), // 9 punta cola sup
            new Vector2( 0.40f,  0.20f), // 10 interior cola sup
            new Vector2( 0.33f,  0.00f), // 11 muesca central cola
            new Vector2( 0.40f, -0.20f), // 12 interior cola inf
            new Vector2( 0.48f, -0.43f), // 13 punta cola inf
            new Vector2( 0.36f, -0.28f), // 14 borde cola inf
            new Vector2( 0.23f, -0.09f), // 15 cintura cola inf
            new Vector2( 0.16f, -0.23f), // 16 grupa inf
            new Vector2( 0.06f, -0.35f), // 17 vientre post
            new Vector2(-0.07f, -0.39f), // 18 fondo vientre
            new Vector2(-0.21f, -0.36f), // 19 vientre ant
            new Vector2(-0.34f, -0.27f), // 20 barbilla alta
            new Vector2(-0.44f, -0.14f), // 21 barbilla baja
        };

        /// <summary>
        /// Malla recortada con la silueta del pez (sin rectángulo de papel alrededor) y UVs interiores [0,21..0,79]
        /// para que <c>PortSemblant/DibujoPapel</c> no dibuje el marco rectangular de las cinco hojas buenas.
        /// </summary>
        static Mesh CrearMallaSiluetaPezAmbiguo()
        {
            Vector2[] c = ContornoPezAmbiguo();
            int n = c.Length; // 22 puntos de borde + 2 pivotes interiores: cuerpo (-0,10, 0) y pedúnculo (0,28, 0).
            var verts = new Vector3[n + 2];
            var uvs = new Vector2[n + 2];
            var norms = new Vector3[n + 2];

            for (int i = 0; i < n; i++)
            {
                verts[i] = new Vector3(c[i].x, c[i].y, 0f);
                uvs[i] = new Vector2(0.21f + (c[i].x + 0.5f) * 0.58f, 0.21f + (c[i].y + 0.5f) * 0.58f);
                norms[i] = Vector3.back;
            }
            int idxCuerpo = n;
            int idxCola = n + 1;
            verts[idxCuerpo] = new Vector3(-0.10f, 0f, 0f);
            uvs[idxCuerpo] = new Vector2(0.21f + (-0.10f + 0.5f) * 0.58f, 0.50f);
            norms[idxCuerpo] = Vector3.back;

            verts[idxCola] = new Vector3(0.28f, 0f, 0f);
            uvs[idxCola] = new Vector2(0.21f + (0.28f + 0.5f) * 0.58f, 0.50f);
            norms[idxCola] = Vector3.back;

            var tris = new List<int>(72);
            void Tri(int a, int b, int d) { tris.Add(a); tris.Add(b); tris.Add(d); }

            // Cuerpo: abanico desde idxCuerpo sobre borde superior (0..7) e inferior (15..21 -> 0).
            for (int i = 0; i < 7; i++) Tri(idxCuerpo, i, i + 1);
            Tri(idxCuerpo, 7, idxCola);
            Tri(idxCuerpo, idxCola, 15);
            for (int i = 15; i < n - 1; i++) Tri(idxCuerpo, i, i + 1);
            Tri(idxCuerpo, n - 1, 0);

            // Aleta caudal ahorquillada: dos lóbulos nítidos con muesca vacía en 11.
            Tri(idxCola, 7, 8);
            Tri(idxCola, 8, 9);
            Tri(idxCola, 9, 10);
            Tri(idxCola, 10, 11);
            Tri(idxCola, 11, 12);
            Tri(idxCola, 12, 13);
            Tri(idxCola, 13, 14);
            Tri(idxCola, 14, 15);

            var mesh = new Mesh { name = "MallaPezAmbiguoRecortado" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.normals = norms;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Textura de tinta para el pez cualquiera: contorno grueso en 24 guiones discontinuos metidos ligeramente
        /// dentro del borde para que ningún trazo se corte, y centro completamente vacío (sin ojo, branquia ni aguada).
        /// </summary>
        static Texture2D DibujarTexturaPezAmbiguo()
        {
            const int W = 256, H = 192;
            var tinta = new float[W * H];
            Vector2[] c = ContornoPezAmbiguo();
            int n = c.Length;

            // Retrae ligeramente el contorno hacia el centro de cada mitad (cuerpo / cola) para que todo el grosor del guion quede dentro de la silueta.
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 pivote = (i >= 8 && i <= 14) ? new Vector2(0.32f, 0f) : new Vector2(-0.10f, 0f);
                Vector2 dirCentro = pivote - c[i];
                float mag = dirCentro.magnitude;
                Vector2 retraido = mag > 0.01f ? c[i] + (dirCentro / mag) * 0.028f : c[i];

                float uShader = 0.21f + (retraido.x + 0.5f) * 0.58f;
                float vShader = 0.21f + (retraido.y + 0.5f) * 0.58f;
                float uM = Mathf.Clamp01(((uShader - 0.10f) / 0.80f - 0.06f) / 0.88f);
                float vM = Mathf.Clamp01(((vShader - 0.10f) / 0.80f - 0.06f) / 0.88f);
                pts[i] = new Vector2(uM * (W - 1), vM * (H - 1));
            }

            float perimetro = 0f;
            for (int i = 0; i < n; i++)
                perimetro += Vector2.Distance(pts[i], pts[(i + 1) % n]);

            // 24 guiones nítidos con huecos generosos (50 % trazo / 50 % hueco) alrededor del contorno y nada dentro.
            const int CantidadGuiones = 24;
            float pasoCiclo = perimetro / CantidadGuiones;
            float radioTrazo = 4.6f;
            float acumulado = 0f;

            void PintarDisco(float cx, float cy, float r)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r - 2));
                int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(cx + r + 2));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r - 2));
                int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(cy + r + 2));
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        float a = 1f - Mathf.Clamp01((d - r + 1.0f) / 1.6f);
                        int idx = y * W + x;
                        if (a > tinta[idx]) tinta[idx] = a;
                    }
                }
            }

            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % n];
                float largo = Vector2.Distance(a, b);
                int muestras = Mathf.Max(10, Mathf.CeilToInt(largo * 1.6f));
                for (int m = 0; m < muestras; m++)
                {
                    float t = (float)m / muestras;
                    float s = acumulado + t * largo;
                    float faseGuion = (s % pasoCiclo) / pasoCiclo;
                    if (faseGuion <= 0.50f)
                    {
                        Vector2 p = Vector2.Lerp(a, b, t);
                        PintarDisco(p.x, p.y, radioTrazo);
                    }
                }
                acumulado += largo;
            }

            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = "IconoPezAmbiguoDiscontinuo",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pix = new Color[W * H];
            for (int i = 0; i < pix.Length; i++)
                pix[i] = new Color(tinta[i], 0f, 0f, 1f);
            tex.SetPixels(pix);
            tex.Apply();
            return tex;
        }

        void MirarHaciaCamara(Camera camara, float giroZ)
        {
            if (!camara) return;
            Vector3 dir = transform.position - camara.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, giroZ);
        }

        bool propiedadesPapelInicializadas;
        float ultFoco, ultHalo, ultArrugado, ultEstampado, ultOpacidad;
        Color ultTinte;

        void AplicarPropiedadesPapel(float foco, float halo, float arrugado, float estampado, float opacidad, Color tinte)
        {
            if (!rendererPapel) return;
            if (propiedadesPapelInicializadas &&
                Mathf.Abs(foco - ultFoco) < 0.0005f &&
                Mathf.Abs(halo - ultHalo) < 0.0005f &&
                Mathf.Abs(arrugado - ultArrugado) < 0.0005f &&
                Mathf.Abs(estampado - ultEstampado) < 0.0005f &&
                Mathf.Abs(opacidad - ultOpacidad) < 0.0005f &&
                tinte == ultTinte)
                return;

            propiedadesPapelInicializadas = true;
            ultFoco = foco;
            ultHalo = halo;
            ultArrugado = arrugado;
            ultEstampado = estampado;
            ultOpacidad = opacidad;
            ultTinte = tinte;

            rendererPapel.GetPropertyBlock(bloquePapel);
            bloquePapel.SetFloat(IdFoco, foco);
            bloquePapel.SetFloat(IdHaloAlcance, halo);
            bloquePapel.SetFloat(IdModoHueco, 0f);
            bloquePapel.SetFloat(IdArrugado, arrugado);
            bloquePapel.SetFloat(IdEstampado, estampado);
            bloquePapel.SetFloat(IdOpacidad, opacidad);
            bloquePapel.SetColor(IdTintePapel, tinte);
            rendererPapel.SetPropertyBlock(bloquePapel);
        }
    }
}
