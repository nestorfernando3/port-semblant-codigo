using UnityEngine;

namespace PortSemblant
{
    /// <summary>Evita que la cámara atraviese muros o pierda a la figura detrás de un volumen.</summary>
    public static class OclusionCamara
    {
        public const int CapaIgnorarRayos = 2;
        public static LayerMask MascaraPorDefecto => ~(1 << CapaIgnorarRayos);

        static readonly Vector3[] desplazamientosEsquive =
        {
            new(1.5f, 0.25f, 0f),
            new(-1.5f, 0.25f, 0f),
            new(0f, 1.35f, 0f),
            new(2.2f, 0.8f, 0f),
            new(-2.2f, 0.8f, 0f),
        };

        static readonly float[] alturasBuffer = new float[3];
        static readonly RaycastHit[] impactosLinea = new RaycastHit[64];
        static readonly RaycastHit[] impactosEsfera = new RaycastHit[64];
        static readonly Collider[] solapesBuffer = new Collider[32];

        static readonly float[] angulosLaterales =
        {
            28f, -28f, 56f, -56f, 84f, -84f, 112f, -112f, 142f, -142f, 180f, 0f,
        };

        /// <summary>
        /// Intenta resolver un encuadre sin acercar la cámara por debajo de <paramref name="distanciaMinima"/>.
        /// Devuelve <c>false</c> si el obstáculo está demasiado cerca de la figura y hay que buscar otro ángulo o encuadre vecino.
        /// </summary>
        public static bool TryResolverEncuadre(
            Vector3 foco, Vector3 deseada, Transform ignorarRaiz,
            float radioCamara, float margenSuperficie, float distanciaMinima,
            LayerMask mascara, out Vector3 segura, out bool obstruida)
        {
            obstruida = false;
            Vector3 vector = deseada - foco;
            float distancia = vector.magnitude;
            if (distancia < 0.001f)
            {
                segura = deseada;
                return false;
            }

            Vector3 dir = vector / distancia;
            bool hayImpacto = PrimerImpacto(foco, dir, distancia, radioCamara, mascara, ignorarRaiz, out float impacto);
            bool libre = distancia >= distanciaMinima
                         && !hayImpacto
                         && !SolapaSolido(deseada, radioCamara, mascara, ignorarRaiz);
            if (libre)
            {
                segura = deseada;
                return true;
            }

            obstruida = true;

            // Ante un obstáculo estrecho (columna o caja), intenta un ligero rodeo antes de acercar la cámara.
            if (distancia > 3.2f)
            {
                Vector3 derecha = Vector3.Cross(Vector3.up, dir);
                derecha = derecha.sqrMagnitude > 0.001f ? derecha.normalized : Vector3.right;
                Vector3 arriba = Vector3.Cross(dir, derecha).normalized;

                for (int i = 0; i < desplazamientosEsquive.Length; i++)
                {
                    Vector3 d = desplazamientosEsquive[i];
                    Vector3 candidata = deseada + derecha * d.x + arriba * d.y;
                    if (candidata.y < 0.55f) candidata.y = 0.55f;
                    Vector3 vCand = candidata - foco;
                    float distCand = vCand.magnitude;
                    if (distCand < distanciaMinima) continue;
                    if (!PrimerImpacto(foco, vCand / distCand, distCand, radioCamara, mascara, ignorarRaiz, out _)
                        && !SolapaSolido(candidata, radioCamara, mascara, ignorarRaiz))
                    {
                        segura = candidata;
                        return true;
                    }
                }
            }

            // Solo acerca sobre el eje original si sigue habiendo sitio de sobra (>= distanciaMinima).
            float distanciaLibre = hayImpacto ? Mathf.Min(distancia, impacto - margenSuperficie) : distancia;
            if (distanciaLibre >= distanciaMinima)
            {
                Vector3 candidata = foco + dir * distanciaLibre;
                if (!SolapaSolido(candidata, radioCamara, mascara, ignorarRaiz)
                    && TieneLineaLibre(candidata, foco, ignorarRaiz, mascara))
                {
                    segura = candidata;
                    return true;
                }
            }

            segura = deseada;
            return false;
        }

        /// <summary>
        /// Busca una posición lateral o ligeramente elevada en torno a <paramref name="foco"/> a una distancia
        /// siempre mayor o igual que <paramref name="distanciaMinima"/> y con visión directa hacia la figura.
        /// </summary>
        public static bool BuscarPosicionLateral(
            Vector3 foco, Vector3 deseada, Transform ignorarRaiz,
            float radioCamara, float margenSuperficie, float distanciaMinima,
            LayerMask mascara, out Vector3 segura)
        {
            Vector3 vector = deseada - foco;
            Vector3 plano = new(vector.x, 0f, vector.z);
            Vector3 basePlano = plano.sqrMagnitude > 0.001f ? plano.normalized : Vector3.back;
            float distBase = Mathf.Clamp(vector.magnitude, distanciaMinima + 0.35f, 5.2f);
            float alturaBase = Mathf.Clamp(vector.y, 0.85f, 2.2f);
            alturasBuffer[0] = alturaBase;
            alturasBuffer[1] = Mathf.Max(alturaBase + 0.65f, 1.65f);
            alturasBuffer[2] = 2.45f;

            for (int a = 0; a < alturasBuffer.Length; a++)
            {
                for (int i = 0; i < angulosLaterales.Length; i++)
                {
                    Vector3 dirPlano = Quaternion.AngleAxis(angulosLaterales[i], Vector3.up) * basePlano;
                    Vector3 offset = dirPlano * distBase + Vector3.up * alturasBuffer[a];
                    float largo = offset.magnitude;
                    Vector3 dir = offset / largo;

                    bool choca = PrimerImpacto(foco, dir, largo, radioCamara, mascara, ignorarRaiz, out float imp);
                    float d = choca ? imp - margenSuperficie : largo;
                    if (d < distanciaMinima) continue;

                    Vector3 candidata = foco + dir * d;
                    if (candidata.y < 0.65f) continue;
                    if (SolapaSolido(candidata, radioCamara, mascara, ignorarRaiz)) continue;
                    if (!TieneLineaLibre(candidata, foco, ignorarRaiz, mascara)) continue;

                    segura = candidata;
                    return true;
                }
            }

            segura = deseada;
            return false;
        }

        /// <summary>
        /// Devuelve una posición segura con línea de visión despejada hacia <paramref name="foco"/>, fuera de volúmenes sólidos
        /// y nunca más cerca que <paramref name="distanciaMinima"/>.
        /// </summary>
        public static Vector3 Resolver(
            Vector3 foco, Vector3 deseada, Transform ignorarRaiz,
            float radioCamara, float margenSuperficie, float distanciaMinima,
            LayerMask mascara, out bool obstruida)
        {
            if (TryResolverEncuadre(foco, deseada, ignorarRaiz, radioCamara, margenSuperficie, distanciaMinima, mascara, out Vector3 segura, out obstruida))
                return segura;

            obstruida = true;
            return ResolverLateralORespaldo(foco, deseada, ignorarRaiz, radioCamara, margenSuperficie, distanciaMinima, mascara);
        }

        /// <summary>Resuelve posición lateral o respaldo cuando <see cref="TryResolverEncuadre"/> ya devolvió falso.</summary>
        public static Vector3 ResolverLateralORespaldo(
            Vector3 foco, Vector3 deseada, Transform ignorarRaiz,
            float radioCamara, float margenSuperficie, float distanciaMinima,
            LayerMask mascara)
        {
            if (BuscarPosicionLateral(foco, deseada, ignorarRaiz, radioCamara, margenSuperficie, distanciaMinima, mascara, out Vector3 lateral))
                return lateral;

            // Respaldo extremo: mantiene siempre distanciaMinima en la dirección más despejada alrededor de la figura.
            Vector3 vector = deseada - foco;
            Vector3 baseDir = vector.sqrMagnitude > 0.001f ? vector.normalized : (Vector3.back + Vector3.up * 0.45f).normalized;
            Vector3 mejorDir = baseDir;
            float mejorClaro = -1f;

            for (int i = 0; i < angulosLaterales.Length; i++)
            {
                Vector3 dir = (Quaternion.AngleAxis(angulosLaterales[i], Vector3.up) * new Vector3(baseDir.x, 0f, baseDir.z)).normalized;
                if (dir.sqrMagnitude < 0.001f) dir = Vector3.back;
                dir = (dir + Vector3.up * 0.45f).normalized;
                bool choca = PrimerImpacto(foco, dir, Mathf.Max(distanciaMinima + 1f, 3f), radioCamara, mascara, ignorarRaiz, out float imp);
                float claro = choca ? imp : Mathf.Max(distanciaMinima + 1f, 3f);
                if (claro > mejorClaro)
                {
                    mejorClaro = claro;
                    mejorDir = dir;
                }
            }

            Vector3 respaldo = foco + mejorDir * Mathf.Max(distanciaMinima, 0.5f);
            if (respaldo.y < 0.65f) respaldo.y = 0.65f;
            return respaldo;
        }

        /// <summary>Comprueba si hay línea de visión directa sin volúmenes sólidos entre dos puntos.</summary>
        public static bool TieneLineaLibre(Vector3 desde, Vector3 hasta, Transform ignorarRaiz, LayerMask mascara)
        {
            Vector3 vector = hasta - desde;
            float distancia = vector.magnitude;
            if (distancia < 0.001f) return true;
            int n = Physics.RaycastNonAlloc(desde, vector / distancia, impactosLinea, distancia, mascara, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider col = impactosLinea[i].collider;
                if (!col || EsIgnorado(col, ignorarRaiz)) continue;
                return false;
            }
            return true;
        }

        static bool PrimerImpacto(
            Vector3 origen, Vector3 direccion, float distancia, float radio,
            LayerMask mascara, Transform ignorarRaiz, out float menorDistancia)
        {
            menorDistancia = distancia;
            int n = Physics.SphereCastNonAlloc(origen, radio, direccion, impactosEsfera, distancia, mascara, QueryTriggerInteraction.Ignore);
            bool hallado = false;
            for (int i = 0; i < n; i++)
            {
                Collider col = impactosEsfera[i].collider;
                if (!col || EsIgnorado(col, ignorarRaiz)) continue;
                if (impactosEsfera[i].distance < menorDistancia)
                {
                    menorDistancia = impactosEsfera[i].distance;
                    hallado = true;
                }
            }
            return hallado;
        }

        static readonly RaycastHit[] impactosLibres = new RaycastHit[32];

        /// <summary>Lo que se aparta de la vista en lugar de empujar la cámara: columnas, postes, barriles, personas.</summary>
        public const float AnchoDelgado = 1.15f;

        /// <summary>Distancia sin muros ni volúmenes grandes desde el foco hacia el punto deseado, sin contar lo delgado.</summary>
        public static float DistanciaLibre(Vector3 foco, Vector3 deseada, Transform ignorarRaiz, float radio)
        {
            Vector3 vector = deseada - foco;
            float distancia = vector.magnitude;
            if (distancia < 0.01f) return distancia;
            float menor = distancia;
            int n = Physics.SphereCastNonAlloc(foco, radio, vector / distancia, impactosLibres, distancia, MascaraPorDefecto, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = impactosLibres[i];
                // Distancia cero: el volumen ya envolvía a la figura al empezar.
                if (!h.collider || h.distance <= 0f || h.distance >= menor || EsIgnorado(h.collider, ignorarRaiz)) continue;
                Vector3 t = h.collider.bounds.size;
                if (t.x < AnchoDelgado && t.z < AnchoDelgado) continue;
                // Lonas, cajas y mostradores bajos: acercar la cámara por ellos la pegaría a la figura.
                if (t.y < 1.6f && Mathf.Max(t.x, t.z) < 3.5f) continue;
                menor = h.distance;
            }
            return Mathf.Max(Mathf.Min(1.1f, distancia), menor);
        }

        static bool SolapaSolido(Vector3 punto, float radio, LayerMask mascara, Transform ignorarRaiz)
        {
            int n = Physics.OverlapSphereNonAlloc(punto, radio, solapesBuffer, mascara, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (solapesBuffer[i] && !EsIgnorado(solapesBuffer[i], ignorarRaiz)) return true;
            return false;
        }

        static bool EsIgnorado(Collider col, Transform ignorarRaiz)
        {
            if (!ignorarRaiz) return false;
            Transform t = col.transform;
            if (t == ignorarRaiz) return true;
            if (ignorarRaiz.parent == null) return t.root == ignorarRaiz;
            return t.IsChildOf(ignorarRaiz);
        }
    }
}
