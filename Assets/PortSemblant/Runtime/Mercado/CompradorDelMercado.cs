using System;
using System.Collections.Generic;
using PortSemblant.Continuidad;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Mercado
{
    public enum EstadoComprador
    {
        CaminandoAPuesto = 0,
        ObservandoPuesto = 1,
        ReaccionandoContenta = 2,
        ReaccionandoDefraudada = 3,
        Saliendo = 4,
        PaseandoSinNube = 5,
    }

    /// <summary>
    /// Persona viva del Mercado de Hierro sobre los personajes aprobados (Paraguas, Mochila y transeúntes
    /// de otros barrios sin idPersona): puede llevar una nube de pensamiento de tinta con cola de burbujas
    /// (sin papel), que se tacha y se deshace al defraudarse, o pasear sin nube.
    /// Si se cruza entre la cámara y la figura se vuelve tinta casi transparente (_Desvanecer).
    /// </summary>
    [DefaultExecutionOrder(20)]
    public sealed class CompradorDelMercado : MonoBehaviour
    {
        static readonly int IdTachado = Shader.PropertyToID("_Tachado");
        static readonly int IdDeshacer = Shader.PropertyToID("_Deshacer");
        static readonly int IdOpacidad = Shader.PropertyToID("_Opacidad");
        static readonly int IdTinteAcuarela = Shader.PropertyToID("_TinteAcuarela");
        static readonly int IdTinteDirecto = Shader.PropertyToID("_TinteDirecto");
        static readonly int IdDesvanecer = Shader.PropertyToID("_Desvanecer");

        static readonly Vector2[] ColumnasInteriores =
        {
            new(-5f, 10f), new(5f, 10f),
            new(-5f, 16f), new(5f, 16f),
            new(-5f, 22f), new(5f, 22f),
            new(-5f, 28f), new(5f, 28f),
            new(-5f, 34f), new(5f, 34f),
            new(-5f, 40f), new(5f, 40f),
            new(-5f, 46f), new(5f, 46f),
        };

        static readonly Vector3[] PuntosPaseoLibre =
        {
            new(-2.8f, 0f, 14.2f),
            new(2.8f, 0f, 15.8f),
            new(2.8f, 0f, 25.4f),
            new(-2.8f, 0f, 26.8f),
            new(-2.8f, 0f, 35.4f),
            new(2.8f, 0f, 34.0f),
        };

        ComportamientoPersonaje comportamiento;
        RecorridoTranseunte recorridoBase;
        EsqueletoPersonaje esqueletoPropio;
        Renderer[] renderersCuerpo = Array.Empty<Renderer>();
        MaterialPropertyBlock bloqueCuerpo;

        Transform nubeTransform;
        MeshRenderer rendererNube;
        Material materialNube;
        MaterialPropertyBlock bloqueNube;
        float alturaNube = 2.42f;

        EstadoComprador estado = EstadoComprador.PaseandoSinNube;
        string idDemanda;
        string iconoDemanda;
        PuestoMercadoJuego puestoDestino;
        Vector3 puntoEspera;
        Vector3 puntoSalida;
        Vector3 puntoIntermedio;
        bool usaIntermedio;
        int indicePaseo;
        float relojEstado;
        float velocidadBase = 2.45f;
        float pasoActual;
        float relojPaso;
        float tachadoActual;
        float deshacerActual;
        float opacidadNube = 1f;
        Color colorAcuarela = Color.clear;
        float fuerzaAcuarela;
        float desvanecerActual;
        float relojGestoCabeza;
        bool gestoContenta;
        bool gestoDefraudada;
        Vector3? miradaDeDuda;
        bool paraCestas;
        bool prisaHaciaPuesto;
        bool enIntercambio;

        /// <summary>Notifica al iniciar la reacción contenta ante un puesto (enganche de intercambio).</summary>
        public static event Action<CompradorDelMercado, PuestoMercadoJuego> AlEntrarEnContenta;

        // Reacción de cabeza al tirar cerca, parada para dar pista a los 45 s y tiritera por frío.
        Vector3 miradaCuriosaPunto;
        float relojMiradaCuriosa;
        float duracionMiradaCuriosa;
        float cooldownMiradaCuriosa;
        Vector3? paradaPistaPunto;
        float relojParadaPista;
        float relojReclamoCicloPaseo;
        float intensidadFrio;
        float relojVaho;
        Transform[] bolitasVaho;
        float[] edadVaho;
        Vector3[] velVaho;
        Material matVaho;

        // Testimonio visual ante el pez cualquiera: atracción por ruta normal y gesto de oficio al llegar.
        float relojTestimonioAmbiguo;
        float duracionTestimonioAmbiguo;
        string idPuestoTestimonio;
        PuestoMercadoJuego puestoTestimonioActivo;
        string interpretacionTestimonio;
        ObjetoTestigoAmbiguo objetoTestimonio = ObjetoTestigoAmbiguo.Ninguno;
        Vector3 puntoPuestoTestimonio;
        Vector3 puntoOficioTestimonio;
        bool pausadoTestimonio;
        bool enCaminoTestimonioPez;
        PuestoMercadoJuego puestoCaminoTestimonioPez;
        Vector3 puntoParadaTestimonioPez;
        Action<CompradorDelMercado, PuestoMercadoJuego> alLlegarTestimonioPez;
        Action<CompradorDelMercado, PuestoMercadoJuego> alTerminarTestimonioPez;
        Material matPropTestimonioOscuro;
        Material matPropTestimonioClaro;
        GameObject[] propsTestimonio;
        GameObject propTestimonioActivo;
        GestoDelNudo gestoNudoPropio;

        public EstadoComprador Estado => estado;
        public string IdDemanda => idDemanda;
        public PuestoMercadoJuego PuestoDestino => puestoDestino;
        public bool ParaCestas { get => paraCestas; set => paraCestas = value; }
        public bool EstaMirandoTiron => relojMiradaCuriosa > 0f;
        public int VecesVolvioCabeza { get; private set; }
        public bool EstaTiritando => intensidadFrio > 0.1f;
        public bool EnParadaDePista => relojParadaPista > 0f;
        public bool EnIntercambio => enIntercambio;
        public bool EnCaminoTestimonioPez => enCaminoTestimonioPez && !enIntercambio;
        public PuestoMercadoJuego PuestoCaminoTestimonioPez => EnCaminoTestimonioPez ? puestoCaminoTestimonioPez : null;
        public Vector3 PuntoParadaTestimonioPez => puntoParadaTestimonioPez;
        public bool EnTestimonioAmbiguo => relojTestimonioAmbiguo > 0f && !enIntercambio;
        public string IdPuestoTestimonio => EnTestimonioAmbiguo ? idPuestoTestimonio : null;
        public string InterpretacionTestimonioActual => EnTestimonioAmbiguo ? interpretacionTestimonio : null;
        public ObjetoTestigoAmbiguo ObjetoTestimonioActual => EnTestimonioAmbiguo ? objetoTestimonio : ObjetoTestigoAmbiguo.Ninguno;
        public bool ObjetoTestimonioVisible => EnTestimonioAmbiguo && propTestimonioActivo && propTestimonioActivo.activeInHierarchy;
        public bool PausadoTestimonio { get => pausadoTestimonio; set => pausadoTestimonio = value; }
        public EsqueletoPersonaje EsqueletoPropio => esqueletoPropio;
        // Cuenta también la nube recién asignada o tapada un momento: si no, otra persona ocuparía su cupo.
        public bool TieneNubeActiva =>
            !enIntercambio &&
            estado != EstadoComprador.PaseandoSinNube &&
            !string.IsNullOrEmpty(iconoDemanda) && nubeTransform &&
            opacidadNube > 0.08f && deshacerActual < 0.85f;
        public bool TieneDemandaMostrada =>
            !enIntercambio &&
            estado != EstadoComprador.PaseandoSinNube &&
            !string.IsNullOrEmpty(idDemanda) &&
            (TieneNubeActiva ||
             estado == EstadoComprador.ObservandoPuesto ||
             estado == EstadoComprador.ReaccionandoContenta ||
             estado == EstadoComprador.ReaccionandoDefraudada);
        public Vector3 PosicionGlobo => transform.position + Vector3.up * (alturaNube + 0.45f);
        public bool EstaEnAcuarela => fuerzaAcuarela > 0.15f;
        public float DesvanecerActual => desvanecerActual;

        public void FijarPuntoSalida(Vector3 nuevaSalida) => puntoSalida = nuevaSalida;

        public void Configurar(float velocidad, bool tieneParaguas, Vector3 salida, float estatura = 1f, int inicioPaseo = 0)
        {
            velocidadBase = Mathf.Clamp(velocidad, 1.85f, 3.1f);
            alturaNube = tieneParaguas ? 2.80f : 2.30f;
            puntoSalida = salida;
            indicePaseo = Mathf.Abs(inicioPaseo) % PuntosPaseoLibre.Length;

            if (Mathf.Abs(estatura - 1f) > 0.005f)
                transform.localScale = Vector3.one * Mathf.Clamp(estatura, 0.90f, 1.08f);

            comportamiento = GetComponent<ComportamientoPersonaje>();
            recorridoBase = GetComponent<RecorridoTranseunte>();
            gestoNudoPropio = GetComponent<GestoDelNudo>();
            if (recorridoBase) recorridoBase.ControlExterno = true;

            // Fuerza gesto propio en habitantes de otros mundos reutilizados como gente de paso (sin idPersona).
            var habitanteOtro = GetComponent<IComportamientoHabitante>();
            if (habitanteOtro != null && !comportamiento)
                habitanteOtro.FijarEstadoDesdeHabitante(true, inmediato: true);

            if (comportamiento != null)
                esqueletoPropio = comportamiento.Esqueleto;
            else if (TryGetComponent(out ComportamientoMundo2 m2))
                esqueletoPropio = m2.Esqueleto;
            else if (TryGetComponent(out ComportamientoMundo3 m3))
                esqueletoPropio = m3.Esqueleto;
            else if (TryGetComponent(out ComportamientoMundo4 m4))
                esqueletoPropio = m4.Esqueleto;
            else
                esqueletoPropio = new EsqueletoPersonaje(transform);

            OrigenEstable.Fijar(gameObject);
            if (esqueletoPropio != null)
            {
                musloDCache = esqueletoPropio.ObtenerTransform("Muslo.D");
                musloICache = esqueletoPropio.ObtenerTransform("Muslo.I");
                cabezaCache = esqueletoPropio.Cabeza;
            }
            RecopilarRenderersCuerpo();
            bloqueCuerpo = new MaterialPropertyBlock();
            bloqueNube = new MaterialPropertyBlock();
            CrearNubePensamiento();
        }

        void OnDisable()
        {
            if (gestoNudoPropio) gestoNudoPropio.MarcarAccionDeManos(this, false);
        }

        Transform musloDCache;
        Transform musloICache;
        Transform cabezaCache;
        bool nubeBloqueInicializado;
        float ultTachadoNube, ultDeshacerNube, ultOpacidadNube;
        Color ultTinteNube;
        bool cuerpoBloqueInicializado;
        Vector4 ultTinteCuerpo;
        float ultDesvanecerCuerpo;

        void OnDestroy()
        {
            if (gestoNudoPropio) gestoNudoPropio.MarcarAccionDeManos(this, false);
            if (materialNube) Destroy(materialNube);
            if (matVaho) Destroy(matVaho);
            if (matPropTestimonioOscuro) Destroy(matPropTestimonioOscuro);
            if (matPropTestimonioClaro) Destroy(matPropTestimonioClaro);
            if (propsTestimonio != null)
                for (int i = 0; i < propsTestimonio.Length; i++)
                    if (propsTestimonio[i]) Destroy(propsTestimonio[i]);
            if (bolitasVaho != null)
                for (int i = 0; i < bolitasVaho.Length; i++)
                    if (bolitasVaho[i]) Destroy(bolitasVaho[i].gameObject);
            if (recorridoBase) recorridoBase.ControlExterno = false;
            if (desvanecerActual > 0.001f)
            {
                desvanecerActual = 0f;
                AplicarPropiedadesCuerpo();
            }
        }

        void RecopilarRenderersCuerpo()
        {
            var lista = new List<Renderer>(16);
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (!r || !r.sharedMaterial) continue;
                if (r.sharedMaterial.HasProperty(IdTinteDirecto) || r.sharedMaterial.HasProperty(IdDesvanecer))
                    lista.Add(r);
            }
            renderersCuerpo = lista.ToArray();
        }

        void CrearNubePensamiento()
        {
            Shader sh = Shader.Find("PortSemblant/NubePensamiento");
            if (!sh) sh = Shader.Find("Sprites/Default");
            materialNube = new Material(sh) { name = "MatNube_" + name, hideFlags = HideFlags.HideAndDontSave };

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "NubePensamiento";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(transform, false);
            quad.transform.localPosition = new Vector3(0f, alturaNube, 0f);
            quad.transform.localScale = new Vector3(0.68f, 0.62f, 1f);
            rendererNube = quad.GetComponent<MeshRenderer>();
            rendererNube.sharedMaterial = materialNube;
            rendererNube.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendererNube.receiveShadows = false;
            nubeTransform = quad.transform;
            nubeTransform.gameObject.SetActive(false);
        }

        public void FijarEnIntercambio(bool activo)
        {
            if (enIntercambio == activo) return;
            enIntercambio = activo;
            if (activo)
            {
                CancelarAtraccionTestimonioPez(detenerTestimonio: true);
                estado = EstadoComprador.ReaccionandoContenta;
                relojEstado = 0f;
                opacidadNube = 0f;
                pasoActual = 0f;
                desvanecerActual = 0f;
                prisaHaciaPuesto = false;
                relojParadaPista = 0f;
                paradaPistaPunto = null;
                miradaDeDuda = null;
                relojMiradaCuriosa = 0f;
                AplicarPropiedadesCuerpo();
                if (comportamiento) comportamiento.IntensidadPaso = 0f;
                if (nubeTransform) nubeTransform.gameObject.SetActive(false);
                if (gestoNudoPropio) gestoNudoPropio.MarcarAccionDeManos(this, true);
            }
            else
            {
                if (gestoNudoPropio) gestoNudoPropio.MarcarAccionDeManos(this, EnTestimonioAmbiguo);
                estado = EstadoComprador.Saliendo;
                relojEstado = 0f;
                opacidadNube = 0f;
                gestoContenta = false;
                gestoDefraudada = false;
                relojGestoCabeza = 0f;
                CalcularRutaSegura(puntoSalida);
            }
        }

        public void PasarAPaseoSinNube()
        {
            if (enIntercambio) return;
            CancelarAtraccionTestimonioPez(detenerTestimonio: true);
            idDemanda = null;
            iconoDemanda = null;
            puestoDestino = null;
            estado = EstadoComprador.PaseandoSinNube;
            relojEstado = 0f;
            relojReclamoCicloPaseo = 0f;
            tachadoActual = 0f;
            deshacerActual = 0f;
            opacidadNube = 0f;
            gestoContenta = false;
            gestoDefraudada = false;
            relojGestoCabeza = 0f;
            prisaHaciaPuesto = false;
            fuerzaAcuarela = 0f;
            AplicarPropiedadesCuerpo();
            if (nubeTransform) nubeTransform.gameObject.SetActive(false);
            puntoEspera = PuntosPaseoLibre[indicePaseo % PuntosPaseoLibre.Length];
            CalcularRutaSegura(puntoEspera);
        }

        public void AsignarDemandaYPuesto(string nuevaDemanda, string nuevoIcono, PuestoMercadoJuego destino, bool reiniciarAcuarela = true)
        {
            if (enIntercambio)
            {
                // Cede el cupo de nube a otro comprador libre en ReasignarGenteDelActoActual;
                // en Avanzar/LateUpdate vuelve a ReaccionandoContenta para no ser teletransportado.
                estado = EstadoComprador.PaseandoSinNube;
                return;
            }
            CancelarAtraccionTestimonioPez(detenerTestimonio: true);
            idDemanda = nuevaDemanda;
            iconoDemanda = nuevoIcono;
            puestoDestino = destino;
            estado = EstadoComprador.CaminandoAPuesto;
            relojEstado = 0f;
            tachadoActual = 0f;
            deshacerActual = 0f;
            opacidadNube = 1f;
            gestoContenta = false;
            gestoDefraudada = false;
            relojGestoCabeza = 0f;
            prisaHaciaPuesto = false;

            if (reiniciarAcuarela)
            {
                fuerzaAcuarela = 0f;
                AplicarPropiedadesCuerpo();
            }

            if (materialNube)
                materialNube.mainTexture = DibujoSueltoMercado.ObtenerTexturaIcono(iconoDemanda);

            if (destino != null)
            {
                puntoEspera = destino.SiguientePuntoEspera();
                CalcularRutaSegura(puntoEspera);
            }
        }

        public void RedirigirAPuesto(PuestoMercadoJuego destino, string demandaForzada = null, string iconoForzado = null, bool mostrarNube = true)
        {
            if (enIntercambio || destino == null) return;
            CancelarAtraccionTestimonioPez(detenerTestimonio: true);
            if (!string.IsNullOrWhiteSpace(demandaForzada))
                idDemanda = demandaForzada;
            if (mostrarNube)
            {
                if (!string.IsNullOrWhiteSpace(iconoForzado))
                {
                    iconoDemanda = iconoForzado;
                    if (materialNube)
                        materialNube.mainTexture = DibujoSueltoMercado.ObtenerTexturaIcono(iconoDemanda);
                }
                opacidadNube = 1f;
            }
            else
            {
                iconoDemanda = null;
                opacidadNube = 0f;
                if (nubeTransform) nubeTransform.gameObject.SetActive(false);
            }

            puestoDestino = destino;
            estado = EstadoComprador.CaminandoAPuesto;
            relojEstado = 0f;
            tachadoActual = 0f;
            deshacerActual = 0f;
            gestoContenta = false;
            gestoDefraudada = false;
            relojGestoCabeza = 0f;
            relojParadaPista = 0f;
            paradaPistaPunto = null;
            miradaDeDuda = null;
            prisaHaciaPuesto = true;
            puntoEspera = destino.SiguientePuntoEspera();
            CalcularRutaSegura(puntoEspera);
        }

        /// <summary>
        /// Redirige a esta persona hacia un puesto manteniendo intactas su demanda y su nube actual
        /// (por ejemplo, al marcharse hacia el puesto que sí resuelve su demanda tras probar el pez).
        /// </summary>
        public void RedirigirAPuestoManteniendoDemanda(PuestoMercadoJuego destino, bool conPrisa = false)
        {
            if (enIntercambio || destino == null) return;
            CancelarAtraccionTestimonioPez(detenerTestimonio: true);
            puestoDestino = destino;
            estado = EstadoComprador.CaminandoAPuesto;
            relojEstado = 0f;
            tachadoActual = 0f;
            deshacerActual = 0f;
            opacidadNube = string.IsNullOrEmpty(iconoDemanda) ? 0f : 1f;
            gestoContenta = false;
            gestoDefraudada = false;
            relojGestoCabeza = 0f;
            relojParadaPista = 0f;
            paradaPistaPunto = null;
            miradaDeDuda = null;
            prisaHaciaPuesto = conPrisa;
            puntoEspera = destino.SiguientePuntoEspera();
            CalcularRutaSegura(puntoEspera);
        }

        /// <summary>
        /// Atrae andando por su ruta normal (sin teletransportar ni cambiar demanda) a una persona cuya demanda
        /// ya mostrada responde al pez colgado, hacia un punto visible junto a los bordes del cartel.
        /// El testimonio empieza al llegar.
        /// </summary>
        public void AtraerAPuntoTestimonioPez(
            PuestoMercadoJuego puesto,
            Vector3 puntoParada,
            Action<CompradorDelMercado, PuestoMercadoJuego> alLlegar,
            Action<CompradorDelMercado, PuestoMercadoJuego> alTerminar)
        {
            if (enIntercambio || puesto == null) return;
            DetenerTestimonioAmbiguo(invocarFin: false);
            enCaminoTestimonioPez = true;
            puestoCaminoTestimonioPez = puesto;
            puntoParadaTestimonioPez = new Vector3(puntoParada.x, 0f, puntoParada.z);
            alLlegarTestimonioPez = alLlegar;
            alTerminarTestimonioPez = alTerminar;
            puestoDestino = puesto;
            estado = EstadoComprador.CaminandoAPuesto;
            relojEstado = 0f;
            tachadoActual = 0f;
            deshacerActual = 0f;
            opacidadNube = string.IsNullOrEmpty(iconoDemanda) ? 0f : 1f;
            gestoContenta = false;
            gestoDefraudada = false;
            relojGestoCabeza = 0f;
            relojParadaPista = 0f;
            paradaPistaPunto = null;
            miradaDeDuda = null;
            prisaHaciaPuesto = true;
            puntoEspera = puntoParadaTestimonioPez;
            CalcularRutaSegura(puntoParadaTestimonioPez);
        }

        public void CancelarAtraccionTestimonioPez(bool detenerTestimonio = true)
        {
            enCaminoTestimonioPez = false;
            puestoCaminoTestimonioPez = null;
            alLlegarTestimonioPez = null;
            alTerminarTestimonioPez = null;
            if (detenerTestimonio)
                DetenerTestimonioAmbiguo(invocarFin: false);
        }

        /// <summary>
        /// Muestra una lectura corporal y un objeto de oficio visible ante el pez cualquiera,
        /// sin sobrescribir la demanda propia del comprador ni invadir el cuadro del vendedor.
        /// </summary>
        public void IniciarTestimonioAmbiguo(
            string idPuesto,
            string interpretacion,
            ObjetoTestigoAmbiguo objeto,
            Vector3 puntoPuesto,
            Vector3 puntoOficio,
            float duracion,
            PuestoMercadoJuego puesto = null,
            Action<CompradorDelMercado, PuestoMercadoJuego> alTerminar = null)
        {
            if (enIntercambio || string.IsNullOrWhiteSpace(interpretacion) || objeto == ObjetoTestigoAmbiguo.Ninguno)
                return;

            enCaminoTestimonioPez = false;
            puestoCaminoTestimonioPez = null;
            alLlegarTestimonioPez = null;
            idPuestoTestimonio = idPuesto;
            puestoTestimonioActivo = puesto;
            if (alTerminar != null) alTerminarTestimonioPez = alTerminar;
            interpretacionTestimonio = interpretacion;
            objetoTestimonio = objeto;
            puntoPuestoTestimonio = puntoPuesto;
            puntoOficioTestimonio = puntoOficio;
            duracionTestimonioAmbiguo = Mathf.Max(0.8f, duracion);
            relojTestimonioAmbiguo = duracionTestimonioAmbiguo;
            desvanecerActual = 0f;
            ActivarPropTestimonio(objeto);
            AplicarPropiedadesCuerpo();
            if (gestoNudoPropio) gestoNudoPropio.MarcarAccionDeManos(this, true);
        }

        public void DetenerTestimonioAmbiguo() => DetenerTestimonioAmbiguo(invocarFin: false);

        void DetenerTestimonioAmbiguo(bool invocarFin)
        {
            PuestoMercadoJuego puestoPrev = puestoTestimonioActivo;
            Action<CompradorDelMercado, PuestoMercadoJuego> cbFin = invocarFin ? alTerminarTestimonioPez : null;
            relojTestimonioAmbiguo = 0f;
            duracionTestimonioAmbiguo = 0f;
            idPuestoTestimonio = null;
            puestoTestimonioActivo = null;
            interpretacionTestimonio = null;
            objetoTestimonio = ObjetoTestigoAmbiguo.Ninguno;
            if (invocarFin) alTerminarTestimonioPez = null;
            if (propTestimonioActivo)
            {
                propTestimonioActivo.SetActive(false);
                propTestimonioActivo = null;
            }
            AplicarPropiedadesCuerpo();
            if (gestoNudoPropio) gestoNudoPropio.MarcarAccionDeManos(this, enIntercambio);
            cbFin?.Invoke(this, puestoPrev);
        }

        /// <summary>Acelera el paso de una persona que ya acudía al puesto recién colgado y despeja cualquier pausa de pista.</summary>
        public void ActivarPrisaHaciaPuesto()
        {
            relojParadaPista = 0f;
            paradaPistaPunto = null;
            miradaDeDuda = null;
            prisaHaciaPuesto = true;
        }

        /// <summary>Sigue ante el puesto sin decidirse, mientras algo le hace desconfiar del letrero.</summary>
        public void DudarMirandoA(Vector3 punto) => miradaDeDuda = punto;

        public bool Duda => miradaDeDuda.HasValue;

        /// <summary>Vuelve la cabeza hacia un tirón cercano del mercado sin interrumpir su paseo.</summary>
        public bool ReaccionarATiron(Vector3 origenTiron, float duracion = 1.6f)
        {
            if (cooldownMiradaCuriosa > 0f) return false;
            miradaCuriosaPunto = origenTiron;
            duracionMiradaCuriosa = Mathf.Clamp(duracion, 0.9f, 2.6f);
            relojMiradaCuriosa = duracionMiradaCuriosa;
            cooldownMiradaCuriosa = 2.4f;
            VecesVolvioCabeza++;
            return true;
        }

        /// <summary>Se detiene brevemente y mira hacia una búsqueda para decir una pista más clara (45 s).</summary>
        public void PararseYMirarHacia(Vector3 punto, float duracion = 4.2f)
        {
            paradaPistaPunto = punto;
            relojParadaPista = Mathf.Max(1.5f, duracion);
            miradaCuriosaPunto = punto;
            duracionMiradaCuriosa = relojParadaPista;
            relojMiradaCuriosa = relojParadaPista;
        }

        /// <summary>Aplica tiritera y vaho visible cuando pasa a menos de 3 m del bloque de hielo escondido.</summary>
        public void AplicarFrio(float intensidad, float dt)
        {
            intensidadFrio = Mathf.MoveTowards(intensidadFrio, Mathf.Clamp01(intensidad), dt * 3.5f);
            ActualizarVaho(dt);
        }

        void ActualizarVaho(float dt)
        {
            if (intensidadFrio <= 0.1f && bolitasVaho == null) return;

            if (bolitasVaho == null)
            {
                Shader sh = Shader.Find("PortSemblant/Grisalla");
                if (!sh) return;
                matVaho = new Material(sh) { name = "MatVahoPersona_" + name, hideFlags = HideFlags.HideAndDontSave };
                matVaho.SetFloat("_Valor", 0.96f);
                bolitasVaho = new Transform[4];
                edadVaho = new float[4];
                velVaho = new Vector3[4];
                for (int i = 0; i < bolitasVaho.Length; i++)
                {
                    var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    g.name = "VahoPersona_" + i;
                    Destroy(g.GetComponent<Collider>());
                    g.GetComponent<MeshRenderer>().sharedMaterial = matVaho;
                    g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    g.SetActive(false);
                    bolitasVaho[i] = g.transform;
                    edadVaho[i] = 99f;
                }
            }

            if (OpcionesDelJuego.ReducirMovimiento)
            {
                bool emitirFijo = intensidadFrio > 0.1f;
                for (int i = 0; i < bolitasVaho.Length; i++)
                {
                    if (!bolitasVaho[i]) continue;
                    bool mostrar = emitirFijo && i == 0;
                    if (mostrar)
                    {
                        Vector3 boca = transform.position + Vector3.up * 1.56f + transform.forward * 0.28f;
                        bolitasVaho[i].position = boca;
                        bolitasVaho[i].localScale = Vector3.one * 0.14f;
                    }
                    if (bolitasVaho[i].gameObject.activeSelf != mostrar)
                        bolitasVaho[i].gameObject.SetActive(mostrar);
                    edadVaho[i] = 99f;
                }
                return;
            }

            if (intensidadFrio > 0.1f)
            {
                relojVaho -= dt;
                if (relojVaho <= 0f)
                {
                    relojVaho = 0.85f;
                    int libre = 0;
                    for (int i = 0; i < edadVaho.Length; i++)
                        if (edadVaho[i] >= 1.1f) { libre = i; break; }
                    edadVaho[libre] = 0f;
                    Transform cab = esqueletoPropio != null ? esqueletoPropio.Cabeza : null;
                    Vector3 boca = cab ? cab.position + transform.forward * 0.22f : transform.position + Vector3.up * 1.55f + transform.forward * 0.22f;
                    bolitasVaho[libre].position = boca;
                    velVaho[libre] = transform.forward * 0.35f + Vector3.up * 0.32f;
                    bolitasVaho[libre].gameObject.SetActive(true);
                }
            }

            for (int i = 0; i < bolitasVaho.Length; i++)
            {
                if (!bolitasVaho[i] || edadVaho[i] >= 1.1f) continue;
                edadVaho[i] += dt;
                float f = edadVaho[i] / 1.1f;
                if (f >= 1f)
                {
                    bolitasVaho[i].gameObject.SetActive(false);
                    continue;
                }
                bolitasVaho[i].position += velVaho[i] * dt;
                float esc = Mathf.Sin(f * Mathf.PI) * (0.14f + f * 0.10f);
                bolitasVaho[i].localScale = Vector3.one * Mathf.Max(0.01f, esc);
            }
        }

        public void ActualizarDesvanecerOclusion(float objetivo, float dt)
        {
            if (enIntercambio || EnTestimonioAmbiguo) objetivo = 0f;
            float tasa = objetivo > desvanecerActual ? 12f : 6f;
            float nuevo = Mathf.MoveTowards(desvanecerActual, Mathf.Clamp01(objetivo), tasa * Mathf.Max(dt, 0.001f));
            if (Mathf.Abs(nuevo - desvanecerActual) > 0.002f)
            {
                desvanecerActual = nuevo;
                AplicarPropiedadesCuerpo();
            }
        }

        void CalcularRutaSegura(Vector3 destino)
        {
            Vector3 actual = transform.position;
            bool enNaveActual = actual.z >= 9.5f;
            bool enNaveDestino = destino.z >= 9.5f;
            bool ladosOpuestos = actual.x * destino.x < -4f;
            bool tramoLateralLargo = Mathf.Abs(actual.x) > 3.6f && Mathf.Abs(destino.z - actual.z) > 4.5f;

            if (enNaveActual && enNaveDestino && (ladosOpuestos || tramoLateralLargo))
            {
                float xPasillo = Mathf.Clamp((actual.x + destino.x) * 0.25f, -2.2f, 2.2f);
                float zMedio = Mathf.Lerp(actual.z, destino.z, 0.45f);
                puntoIntermedio = new Vector3(xPasillo, 0f, Mathf.Clamp(zMedio, 11.2f, 42.5f));
                usaIntermedio = true;
            }
            else if (!enNaveActual && enNaveDestino && Mathf.Abs(actual.x) > 3.2f)
            {
                puntoIntermedio = new Vector3(Mathf.Clamp(actual.x, -2.5f, 2.5f), 0f, 9.6f);
                usaIntermedio = true;
            }
            else
            {
                usaIntermedio = false;
            }
        }

        public void Avanzar(
            float dt,
            Camera camara,
            Transform figura,
            IReadOnlyList<CompradorDelMercado> otros,
            Vector3? posSilueta,
            Action<CompradorDelMercado, PuestoMercadoJuego> alEvaluarPuesto,
            Action<CompradorDelMercado> alNecesitarNuevoCiclo)
        {
            relojEstado += dt;
            if (enIntercambio)
            {
                estado = EstadoComprador.ReaccionandoContenta;
                pasoActual = 0f;
                if (comportamiento) comportamiento.IntensidadPaso = 0f;
                opacidadNube = 0f;
                fuerzaAcuarela = Mathf.MoveTowards(fuerzaAcuarela, 0.85f, dt * 1.6f);
                AplicarPropiedadesCuerpo();
                ActualizarNube(camara);
                return;
            }
            if (cooldownMiradaCuriosa > 0f) cooldownMiradaCuriosa = Mathf.Max(0f, cooldownMiradaCuriosa - dt);
            if (relojMiradaCuriosa > 0f) relojMiradaCuriosa = Mathf.Max(0f, relojMiradaCuriosa - dt);

            float pasoAnim = 0f;

            if (relojTestimonioAmbiguo > 0f)
            {
                if (!pausadoTestimonio)
                    relojTestimonioAmbiguo = Mathf.Max(0f, relojTestimonioAmbiguo - dt);
                float u = duracionTestimonioAmbiguo > 0.01f ? 1f - (relojTestimonioAmbiguo / duracionTestimonioAmbiguo) : 0f;
                Vector3 miraBase = u > 0.58f ? puntoOficioTestimonio : puntoPuestoTestimonio;
                // Orienta en perfil tres cuartos entre el puesto y la cámara para que el brazo y el objeto de oficio
                // se recorten fuera del torso (y nunca queden ocultos detrás de la espalda).
                Vector3 dirObjetivo = miraBase - transform.position;
                dirObjetivo.y = 0f;
                Vector3 dirPerfil = dirObjetivo.sqrMagnitude > 0.01f ? dirObjetivo.normalized : transform.forward;
                if (camara)
                {
                    Vector3 haciaCam = camara.transform.position - transform.position;
                    haciaCam.y = 0f;
                    if (haciaCam.sqrMagnitude > 0.01f)
                    {
                        Vector3 camDir = haciaCam.normalized;
                        Vector3 tangente = Vector3.Cross(Vector3.up, dirPerfil);
                        float ladoCam = Vector3.Dot(tangente, camDir) >= 0f ? 1f : -1f;
                        Vector3 perfil = (dirPerfil * 0.35f + tangente * (ladoCam * 0.65f) + camDir * 0.45f).normalized;
                        dirPerfil = perfil;
                    }
                }
                MirarHacia(transform.position + dirPerfil * 2.0f, dt);
                pasoActual = Mathf.MoveTowards(pasoActual, 0f, dt * 6f);
                if (comportamiento) comportamiento.IntensidadPaso = pasoActual;
                ActualizarNube(camara);
                if (relojTestimonioAmbiguo <= 0f)
                    DetenerTestimonioAmbiguo(invocarFin: true);
                return;
            }

            if (enCaminoTestimonioPez)
            {
                if (pausadoTestimonio)
                {
                    pasoActual = Mathf.MoveTowards(pasoActual, 0f, dt * 6f);
                    if (comportamiento) comportamiento.IntensidadPaso = pasoActual;
                    ActualizarNube(camara);
                    return;
                }

                Vector3 metaTestigo = usaIntermedio ? puntoIntermedio : puntoParadaTestimonioPez;
                float distTestigo = MoverConSeparacion(metaTestigo, velocidadBase * 1.38f, dt, camara, figura, otros, posSilueta);
                pasoActual = Mathf.MoveTowards(pasoActual, 1f, dt * 5f);
                relojPaso += dt * (4.2f * pasoActual);
                if (comportamiento) comportamiento.IntensidadPaso = pasoActual;
                ActualizarNube(camara);

                if (usaIntermedio && distTestigo < 0.75f)
                {
                    usaIntermedio = false;
                }
                else if (!usaIntermedio && distTestigo < 0.45f)
                {
                    PuestoMercadoJuego pObj = puestoCaminoTestimonioPez;
                    Action<CompradorDelMercado, PuestoMercadoJuego> cbLlegada = alLlegarTestimonioPez;
                    enCaminoTestimonioPez = false;
                    puestoCaminoTestimonioPez = null;
                    alLlegarTestimonioPez = null;
                    prisaHaciaPuesto = false;
                    pasoActual = 0f;
                    if (comportamiento) comportamiento.IntensidadPaso = 0f;
                    cbLlegada?.Invoke(this, pObj);
                }
                return;
            }

            if (relojParadaPista > 0f)
            {
                relojParadaPista = Mathf.Max(0f, relojParadaPista - dt);
                if (paradaPistaPunto.HasValue) MirarHacia(paradaPistaPunto.Value, dt);
                pasoActual = Mathf.MoveTowards(pasoActual, 0f, dt * 6f);
                if (comportamiento) comportamiento.IntensidadPaso = pasoActual;
                ActualizarNube(camara);
                return;
            }

            switch (estado)
            {
                case EstadoComprador.PaseandoSinNube:
                    Vector3 metaPaseo = usaIntermedio ? puntoIntermedio : puntoEspera;
                    float distPaseo = MoverConSeparacion(metaPaseo, velocidadBase * 0.78f, dt, camara, figura, otros, posSilueta);
                    pasoAnim = 0.78f;
                    relojReclamoCicloPaseo += dt;
                    if (usaIntermedio && distPaseo < 0.75f)
                        usaIntermedio = false;
                    else if (!usaIntermedio && (distPaseo < 0.75f || relojEstado > 11f))
                    {
                        indicePaseo = (indicePaseo + 1) % PuntosPaseoLibre.Length;
                        puntoEspera = PuntosPaseoLibre[indicePaseo];
                        relojEstado = 0f;
                        CalcularRutaSegura(puntoEspera);
                    }
                    if (relojReclamoCicloPaseo >= 0.80f)
                    {
                        relojReclamoCicloPaseo = 0f;
                        alNecesitarNuevoCiclo?.Invoke(this);
                    }
                    break;

                case EstadoComprador.CaminandoAPuesto:
                    if (puestoDestino == null)
                    {
                        alNecesitarNuevoCiclo?.Invoke(this);
                        break;
                    }

                    Vector3 metaActual = usaIntermedio ? puntoIntermedio : puntoEspera;
                    float velCamino = prisaHaciaPuesto ? velocidadBase * 1.16f : velocidadBase;
                    float distRestante = MoverConSeparacion(metaActual, velCamino, dt, camara, figura, otros, posSilueta);
                    pasoAnim = 1f;

                    if (usaIntermedio && distRestante < 0.75f)
                    {
                        usaIntermedio = false;
                    }
                    else if (!usaIntermedio && (distRestante < 0.45f || (relojEstado > 10f && distRestante < 2.2f)))
                    {
                        estado = EstadoComprador.ObservandoPuesto;
                        relojEstado = 0f;
                    }
                    break;

                case EstadoComprador.ObservandoPuesto:
                    // Si duda, mira unas veces el letrero y otras a la Silueta.
                    if (miradaDeDuda.HasValue && Mathf.Repeat(relojEstado, 2.4f) > 1.2f)
                        MirarHacia(miradaDeDuda.Value, dt);
                    else
                        MirarHacia(puestoDestino != null ? puestoDestino.PosicionLetreroMundo : transform.position + transform.forward, dt);
                    miradaDeDuda = null;
                    if (relojEstado >= 0.55f)
                        alEvaluarPuesto?.Invoke(this, puestoDestino);
                    break;

                case EstadoComprador.ReaccionandoContenta:
                    MirarHacia(puestoDestino != null ? puestoDestino.PosicionLetreroMundo : transform.position + transform.forward, dt);
                    fuerzaAcuarela = Mathf.MoveTowards(fuerzaAcuarela, 0.85f, dt * 1.6f);
                    opacidadNube = Mathf.MoveTowards(opacidadNube, 0f, dt * 1.2f);
                    relojGestoCabeza += dt;
                    AplicarPropiedadesCuerpo();
                    if (relojEstado >= 1.35f)
                    {
                        estado = EstadoComprador.Saliendo;
                        relojEstado = 0f;
                        CalcularRutaSegura(puntoSalida);
                    }
                    break;

                case EstadoComprador.ReaccionandoDefraudada:
                    MirarHacia(puestoDestino != null ? puestoDestino.PosicionLetreroMundo : transform.position + transform.forward, dt);
                    // Primero tacha con dos trazos de tinta, luego la nube se deshace.
                    tachadoActual = Mathf.MoveTowards(tachadoActual, 1f, dt * 3.8f);
                    if (tachadoActual > 0.75f)
                        deshacerActual = Mathf.MoveTowards(deshacerActual, 1f, dt * 1.65f);
                    relojGestoCabeza += dt;
                    if (relojEstado >= 1.15f)
                    {
                        estado = EstadoComprador.Saliendo;
                        relojEstado = 0f;
                        opacidadNube = 0f;
                        CalcularRutaSegura(puntoSalida);
                    }
                    break;

                case EstadoComprador.Saliendo:
                    Vector3 metaSalida = usaIntermedio ? puntoIntermedio : puntoSalida;
                    float distSalida = MoverConSeparacion(metaSalida, velocidadBase * 0.95f, dt, camara, figura, otros, posSilueta);
                    pasoAnim = 0.9f;
                    if (fuerzaAcuarela > 0f)
                    {
                        fuerzaAcuarela = Mathf.MoveTowards(fuerzaAcuarela, 0f, dt * 0.35f);
                        AplicarPropiedadesCuerpo();
                    }
                    if (usaIntermedio && distSalida < 0.75f)
                        usaIntermedio = false;
                    else if (!usaIntermedio && (distSalida < 0.85f || relojEstado > 10f))
                        alNecesitarNuevoCiclo?.Invoke(this);
                    else if (gestoDefraudada && fuerzaAcuarela <= 0.05f && relojEstado >= 2.2f)
                    {
                        relojReclamoCicloPaseo += dt;
                        if (relojReclamoCicloPaseo >= 0.65f)
                        {
                            relojReclamoCicloPaseo = 0f;
                            alNecesitarNuevoCiclo?.Invoke(this);
                        }
                    }
                    break;
            }

            pasoActual = Mathf.MoveTowards(pasoActual, pasoAnim, dt * 5f);
            relojPaso += dt * (4.2f * pasoActual);
            if (comportamiento)
                comportamiento.IntensidadPaso = pasoActual;

            ActualizarNube(camara);
        }

        public void EntrarEnContenta(Color colorPuesto)
        {
            estado = EstadoComprador.ReaccionandoContenta;
            relojEstado = 0f;
            prisaHaciaPuesto = false;
            gestoContenta = true;
            gestoDefraudada = false;
            relojGestoCabeza = 0f;
            colorAcuarela = colorPuesto;
            tachadoActual = 0f;
            deshacerActual = 0f;
            AlEntrarEnContenta?.Invoke(this, puestoDestino);
        }

        public void EntrarEnDefraudada()
        {
            estado = EstadoComprador.ReaccionandoDefraudada;
            relojEstado = 0f;
            prisaHaciaPuesto = false;
            gestoContenta = false;
            gestoDefraudada = true;
            relojGestoCabeza = 0f;
            tachadoActual = 0f;
            deshacerActual = 0f;
        }

        float MoverConSeparacion(
            Vector3 destino,
            float velocidad,
            float dt,
            Camera camara,
            Transform figura,
            IReadOnlyList<CompradorDelMercado> otros,
            Vector3? posSilueta)
        {
            Vector3 pos = transform.position;
            Vector3 delta = destino - pos;
            delta.y = 0f;
            float dist = delta.magnitude;
            if (dist < 0.001f) return 0f;

            Vector3 dir = delta / dist;
            Vector3 empuje = Vector3.zero;

            // Separación entre personas para no atravesarse jamás.
            if (otros != null)
            {
                for (int i = 0; i < otros.Count; i++)
                {
                    CompradorDelMercado otra = otros[i];
                    if (!otra || otra == this) continue;
                    Vector3 d = pos - otra.transform.position;
                    d.y = 0f;
                    float m = d.magnitude;
                    if (m > 0.001f && m < 1.25f)
                        empuje += (d / m) * ((1.25f - m) * 1.9f);
                }
            }

            // Cede el paso a la figura del jugador sin bloquearla ni empujarla.
            if (figura)
            {
                Vector3 dFig = pos - figura.position;
                dFig.y = 0f;
                float mFig = dFig.magnitude;
                if (mFig > 0.001f && mFig < 1.30f)
                    empuje += (dFig / mFig) * ((1.30f - mFig) * 2.2f);
            }

            // Evita pararse delante de la cámara o cruzarse en el pasillo visual cámara-figura,
            // suavizando el rodeo al llegar al flanco del puesto para no quedar atascada fuera de su marca.
            float factorCercaDestino = Mathf.Clamp01((dist - 0.75f) / 1.85f);
            if (camara && factorCercaDestino > 0.01f)
            {
                Vector3 posCam = camara.transform.position;
                Vector3 dCam = pos - new Vector3(posCam.x, 0f, posCam.z);
                float mCam = dCam.magnitude;
                if (mCam > 0.001f && mCam < 2.6f)
                    empuje += (dCam / mCam) * ((2.6f - mCam) * 2.2f * factorCercaDestino);

                if (figura)
                {
                    Vector2 a = new(posCam.x, posCam.z);
                    Vector2 b = new(figura.position.x, figura.position.z);
                    Vector2 p2 = new(pos.x, pos.z);
                    Vector2 ab = b - a;
                    float lenSq = ab.sqrMagnitude;
                    if (lenSq > 0.5f)
                    {
                        float t = Mathf.Clamp01(Vector2.Dot(p2 - a, ab) / lenSq);
                        if (t > 0.08f && t < 0.90f)
                        {
                            Vector2 proj = a + ab * t;
                            Vector2 lat = p2 - proj;
                            float mLat = lat.magnitude;
                            if (mLat < 1.45f)
                            {
                                Vector2 lado = mLat > 0.02f ? lat / mLat : new Vector2(-ab.y, ab.x).normalized;
                                empuje += new Vector3(lado.x, 0f, lado.y) * ((1.45f - mLat) * 1.9f * factorCercaDestino);
                            }
                        }
                    }
                }
            }

            if (posSilueta.HasValue)
            {
                Vector3 dSil = pos - posSilueta.Value;
                dSil.y = 0f;
                float mSil = dSil.magnitude;
                if (mSil > 0.001f && mSil < 0.95f)
                    empuje += (dSil / mSil) * ((0.95f - mSil) * 1.6f);
            }

            // Evita las columnas de hierro de la nave.
            for (int i = 0; i < ColumnasInteriores.Length; i++)
            {
                Vector2 col = ColumnasInteriores[i];
                float dx = pos.x - col.x;
                float dz = pos.z - col.y;
                float dSq = dx * dx + dz * dz;
                if (dSq > 0.0001f && dSq < 0.88f * 0.88f)
                {
                    float m = Mathf.Sqrt(dSq);
                    empuje += new Vector3(dx / m, 0f, dz / m) * ((0.88f - m) * 2.8f);
                }
            }

            Vector3 vel = dir + empuje;
            vel.y = 0f;
            if (vel.sqrMagnitude > 0.001f) vel.Normalize();
            else vel = dir;

            // Impide que los rodeos reviertan por completo el avance hacia el destino y causen bloqueos.
            if (Vector3.Dot(vel, dir) < 0.25f)
                vel = (dir * 0.72f + vel * 0.28f).normalized;

            float avance = Mathf.Min(dist, velocidad * dt);
            Vector3 nuevaPos = pos + vel * avance;
            nuevaPos.y = 0f;
            nuevaPos.x = Mathf.Clamp(nuevaPos.x, -9.8f, 9.8f);
            nuevaPos.z = Mathf.Clamp(nuevaPos.z, 2.2f, 44.2f);
            transform.position = nuevaPos;

            MirarEnDireccion(vel, dt);
            return Vector2.Distance(new Vector2(nuevaPos.x, nuevaPos.z), new Vector2(destino.x, destino.z));
        }

        void MirarHacia(Vector3 punto, float dt)
        {
            Vector3 dir = punto - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f) MirarEnDireccion(dir.normalized, dt);
        }

        void MirarEnDireccion(Vector3 dir, float dt)
        {
            Quaternion objetivo = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, objetivo, 1f - Mathf.Exp(-7.5f * Mathf.Max(dt, 0.001f)));
        }

        void LateUpdate()
        {
            if (enIntercambio)
            {
                estado = EstadoComprador.ReaccionandoContenta;
                return;
            }
            if (esqueletoPropio == null) return;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            bool necesitaPaso = !comportamiento && pasoActual > 0.05f;
            bool necesitaCabeza = !reducir && (
                (gestoDefraudada && relojGestoCabeza < 1.0f) ||
                (gestoContenta && relojGestoCabeza < 1.2f) ||
                (relojMiradaCuriosa > 0f && duracionMiradaCuriosa > 0.01f) ||
                intensidadFrio > 0.1f);
            bool testimonio = EnTestimonioAmbiguo;
            if (!necesitaPaso && !necesitaCabeza && !testimonio) return;

            // Los habitantes aprobados de otros mundos sin ComportamientoPersonaje reciben un paso sobrio al caminar.
            if (necesitaPaso)
            {
                float zancada = Mathf.Sin(relojPaso) * (reducir ? 9f : 18f) * pasoActual;
                if (musloDCache) musloDCache.localRotation *= Quaternion.Euler(zancada, 0f, 0f);
                if (musloICache) musloICache.localRotation *= Quaternion.Euler(-zancada, 0f, 0f);
            }

            if (testimonio)
            {
                AplicarGestoTestimonioAmbiguo(reducir);
                return;
            }

            if (!necesitaCabeza) return;
            Transform cabeza = cabezaCache ? cabezaCache : esqueletoPropio.Cabeza;
            if (!cabeza) return;

            if (gestoDefraudada && relojGestoCabeza < 1.0f)
            {
                float envolvente = Mathf.Sin(Mathf.Clamp01(relojGestoCabeza / 1.0f) * Mathf.PI);
                float yaw = Mathf.Sin(relojGestoCabeza * 17f) * 24f * envolvente;
                cabeza.localRotation *= Quaternion.Euler(0f, yaw, 0f);
            }
            else if (gestoContenta && relojGestoCabeza < 1.2f)
            {
                float envolvente = Mathf.Sin(Mathf.Clamp01(relojGestoCabeza / 1.2f) * Mathf.PI);
                float pitch = Mathf.Sin(relojGestoCabeza * 11f) * 14f * envolvente;
                cabeza.localRotation *= Quaternion.Euler(pitch, 0f, 0f);
            }
            else if (relojMiradaCuriosa > 0f && duracionMiradaCuriosa > 0.01f)
            {
                float u = 1f - (relojMiradaCuriosa / duracionMiradaCuriosa);
                float env = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
                Vector3 dir = miradaCuriosaPunto - cabeza.position;
                Vector3 localDir = transform.InverseTransformDirection(dir);
                float yaw = Mathf.Clamp(Mathf.Atan2(localDir.x, Mathf.Max(0.15f, localDir.z)) * Mathf.Rad2Deg, -56f, 56f);
                float pitch = Mathf.Clamp(-Mathf.Atan2(localDir.y, Mathf.Max(0.35f, new Vector2(localDir.x, localDir.z).magnitude)) * Mathf.Rad2Deg, -22f, 18f);
                cabeza.localRotation *= Quaternion.Euler(pitch * env, yaw * env, 0f);
            }

            if (intensidadFrio > 0.1f)
            {
                float tiritera = Mathf.Sin(Time.time * 34f) * 5.5f * intensidadFrio;
                cabeza.localRotation *= Quaternion.Euler(0f, tiritera, tiritera * 0.45f);
            }
        }

        void ActualizarNube(Camera camara)
        {
            if (!nubeTransform || !rendererNube) return;
            float factorVisible = Mathf.Clamp01(1f - desvanecerActual * 1.55f);
            float opacidadEfectiva = opacidadNube * factorVisible;
            bool mostrar = !enIntercambio &&
                           estado != EstadoComprador.PaseandoSinNube &&
                           !string.IsNullOrEmpty(iconoDemanda) &&
                           opacidadEfectiva > 0.06f &&
                           deshacerActual < 0.98f;
            if (nubeTransform.gameObject.activeSelf != mostrar)
                nubeTransform.gameObject.SetActive(mostrar);
            if (!mostrar) return;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float flotacion = reducir ? 0f : Mathf.Sin(Time.time * 1.9f + GetInstanceID() * 0.1f) * 0.035f;
            float subidaDisolucion = deshacerActual * 0.14f;
            nubeTransform.localPosition = new Vector3(0f, alturaNube + flotacion + subidaDisolucion, 0f);

            // La nube se mantiene siempre erguida (sin inclinación), a diferencia de las hojas sueltas.
            if (camara)
            {
                Vector3 dir = nubeTransform.position - camara.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    nubeTransform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }

            float esc = 1f + deshacerActual * 0.12f;
            nubeTransform.localScale = new Vector3(0.68f * esc, 0.62f * esc, 1f);

            Color tinte = gestoContenta ? new Color(colorAcuarela.r, colorAcuarela.g, colorAcuarela.b, 0.85f) : Color.clear;
            if (!nubeBloqueInicializado ||
                Mathf.Abs(tachadoActual - ultTachadoNube) > 0.001f ||
                Mathf.Abs(deshacerActual - ultDeshacerNube) > 0.001f ||
                Mathf.Abs(opacidadEfectiva - ultOpacidadNube) > 0.001f ||
                tinte != ultTinteNube)
            {
                nubeBloqueInicializado = true;
                ultTachadoNube = tachadoActual;
                ultDeshacerNube = deshacerActual;
                ultOpacidadNube = opacidadEfectiva;
                ultTinteNube = tinte;
                rendererNube.GetPropertyBlock(bloqueNube);
                bloqueNube.SetFloat(IdTachado, tachadoActual);
                bloqueNube.SetFloat(IdDeshacer, deshacerActual);
                bloqueNube.SetFloat(IdOpacidad, opacidadEfectiva);
                bloqueNube.SetColor(IdTinteAcuarela, tinte);
                rendererNube.SetPropertyBlock(bloqueNube);
            }
        }

        void AplicarPropiedadesCuerpo()
        {
            Vector4 tinte = EnTestimonioAmbiguo && fuerzaAcuarela < 0.1f
                ? new Vector4(0.86f, 0.86f, 0.86f, 0.48f)
                : new Vector4(colorAcuarela.r, colorAcuarela.g, colorAcuarela.b, fuerzaAcuarela);
            if (cuerpoBloqueInicializado &&
                Mathf.Abs(desvanecerActual - ultDesvanecerCuerpo) < 0.001f &&
                (tinte - ultTinteCuerpo).sqrMagnitude < 1e-6f)
                return;
            cuerpoBloqueInicializado = true;
            ultTinteCuerpo = tinte;
            ultDesvanecerCuerpo = desvanecerActual;
            for (int i = 0; i < renderersCuerpo.Length; i++)
            {
                Renderer r = renderersCuerpo[i];
                if (!r) continue;
                // Preserva siempre _OrigenFijo leyendo primero el PropertyBlock existente.
                r.GetPropertyBlock(bloqueCuerpo);
                bloqueCuerpo.SetVector(IdTinteDirecto, tinte);
                bloqueCuerpo.SetFloat(IdDesvanecer, desvanecerActual);
                r.SetPropertyBlock(bloqueCuerpo);
            }
        }

        void AplicarGestoTestimonioAmbiguo(bool reducir)
        {
            Transform brazoD = esqueletoPropio.ObtenerTransform("Brazo.D");
            Transform anteD = esqueletoPropio.ObtenerTransform("Antebrazo.D");
            Transform brazoI = esqueletoPropio.ObtenerTransform("Brazo.I");
            Transform anteI = esqueletoPropio.ObtenerTransform("Antebrazo.I");
            Transform cabeza = esqueletoPropio.Cabeza;

            float transcurrido = duracionTestimonioAmbiguo - relojTestimonioAmbiguo;
            float pulso = reducir ? 0f : Mathf.Sin(transcurrido * 5.2f);

            switch (objetoTestimonio)
            {
                case ObjetoTestigoAmbiguo.Sarten:
                    // Extiende la sartén ancha al frente a la altura del hombro en gesto horizontal de freír.
                    if (brazoD) brazoD.localRotation *= Quaternion.Euler(-72f + pulso * 8f, -14f, 18f);
                    if (anteD) anteD.localRotation *= Quaternion.Euler(-22f + pulso * 6f, 0f, 0f);
                    if (brazoI) brazoI.localRotation *= Quaternion.Euler(-20f, 12f, -16f);
                    if (cabeza) cabeza.localRotation *= Quaternion.Euler(-6f, -10f + pulso * 5f, 0f);
                    break;

                case ObjetoTestigoAmbiguo.Cubo:
                    // Inclina el brazo hacia fuera sosteniendo bajo el cubo de agua con borde claro.
                    if (brazoD) brazoD.localRotation *= Quaternion.Euler(-22f, 16f, 34f + pulso * 5f);
                    if (anteD) anteD.localRotation *= Quaternion.Euler(-16f, 0f, 0f);
                    if (brazoI) brazoI.localRotation *= Quaternion.Euler(-48f + pulso * 6f, 18f, -18f);
                    if (cabeza) cabeza.localRotation *= Quaternion.Euler(10f, 12f - pulso * 5f, 0f);
                    break;

                case ObjetoTestigoAmbiguo.Atado:
                    // Alza el atado blanco con cordel oscuro por encima del hombro con silueta alta y clara.
                    if (brazoD) brazoD.localRotation *= Quaternion.Euler(-108f + pulso * 5f, -18f, 14f);
                    if (anteD) anteD.localRotation *= Quaternion.Euler(-28f, 0f, 0f);
                    if (brazoI) brazoI.localRotation *= Quaternion.Euler(-88f - pulso * 4f, 22f, -14f);
                    if (anteI) anteI.localRotation *= Quaternion.Euler(-34f, 0f, 0f);
                    if (cabeza) cabeza.localRotation *= Quaternion.Euler(-8f, 6f, 0f);
                    break;

                case ObjetoTestigoAmbiguo.Red:
                    // Abre el brazo hacia fuera sosteniendo la red caída con boyas claras.
                    if (brazoD) brazoD.localRotation *= Quaternion.Euler(-56f + pulso * 7f, 34f, 32f);
                    if (anteD) anteD.localRotation *= Quaternion.Euler(-20f, 0f, 0f);
                    if (cabeza) cabeza.localRotation *= Quaternion.Euler(4f, 16f, 0f);
                    break;
            }
        }

        void ActivarPropTestimonio(ObjetoTestigoAmbiguo tipo)
        {
            if (propTestimonioActivo) propTestimonioActivo.SetActive(false);
            propTestimonioActivo = null;

            int idx = (int)tipo;
            if (idx <= 0 || idx > 4) return;

            AsegurarPropsTestimonio();
            if (propsTestimonio == null || idx >= propsTestimonio.Length || !propsTestimonio[idx]) return;
            propTestimonioActivo = propsTestimonio[idx];
            propTestimonioActivo.SetActive(true);
        }

        void AsegurarPropsTestimonio()
        {
            if (propsTestimonio != null) return;
            propsTestimonio = new GameObject[5];

            Shader sh = Shader.Find("PortSemblant/Grisalla") ?? Shader.Find("Sprites/Default");
            matPropTestimonioOscuro = new Material(sh) { name = "MatTestigoOscuro_" + name, hideFlags = HideFlags.HideAndDontSave };
            if (matPropTestimonioOscuro.HasProperty("_Valor")) matPropTestimonioOscuro.SetFloat("_Valor", 0.16f);
            matPropTestimonioClaro = new Material(sh) { name = "MatTestigoClaro_" + name, hideFlags = HideFlags.HideAndDontSave };
            if (matPropTestimonioClaro.HasProperty("_Valor")) matPropTestimonioClaro.SetFloat("_Valor", 0.92f);

            Transform ancla = esqueletoPropio?.ManoD ?? transform;
            Vector3 offsetRespaldo = esqueletoPropio?.ManoD ? Vector3.zero : new Vector3(0.36f, 1.20f, 0.38f);

            // 1. Sartén (disco ancho oscuro con borde claro + mango largo)
            var sarten = new GameObject("TestigoProp_Sarten");
            sarten.transform.SetParent(ancla, false);
            sarten.transform.localPosition = offsetRespaldo + new Vector3(0f, -0.02f, 0.18f);
            PiezaProp(PrimitiveType.Cylinder, "PlatoSarten", sarten.transform, new Vector3(0f, 0f, 0.16f), new Vector3(0.38f, 0.032f, 0.38f), matPropTestimonioOscuro);
            PiezaProp(PrimitiveType.Cylinder, "InteriorSarten", sarten.transform, new Vector3(0f, 0.018f, 0.16f), new Vector3(0.28f, 0.012f, 0.28f), matPropTestimonioClaro);
            PiezaProp(PrimitiveType.Cube, "MangoSarten", sarten.transform, new Vector3(0f, 0.01f, -0.08f), new Vector3(0.055f, 0.036f, 0.28f), matPropTestimonioOscuro);
            sarten.SetActive(false);
            propsTestimonio[(int)ObjetoTestigoAmbiguo.Sarten] = sarten;

            // 2. Cubo de agua (cilindro oscuro + corona blanca de agua + asa alta)
            var cubo = new GameObject("TestigoProp_Cubo");
            cubo.transform.SetParent(ancla, false);
            cubo.transform.localPosition = offsetRespaldo + new Vector3(0f, -0.22f, 0.06f);
            PiezaProp(PrimitiveType.Cylinder, "CuerpoCubo", cubo.transform, Vector3.zero, new Vector3(0.34f, 0.20f, 0.34f), matPropTestimonioOscuro);
            PiezaProp(PrimitiveType.Cylinder, "AguaCubo", cubo.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.30f, 0.03f, 0.30f), matPropTestimonioClaro);
            PiezaProp(PrimitiveType.Cube, "AsaCubo", cubo.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.30f, 0.03f, 0.03f), matPropTestimonioOscuro);
            cubo.SetActive(false);
            propsTestimonio[(int)ObjetoTestigoAmbiguo.Cubo] = cubo;

            // 3. Atado alto de pescado seco (bulto claro grande + cruz negra de cordel)
            var atado = new GameObject("TestigoProp_Atado");
            atado.transform.SetParent(ancla, false);
            atado.transform.localPosition = offsetRespaldo + new Vector3(0f, 0.06f, 0.12f);
            PiezaProp(PrimitiveType.Cube, "PaqueteAtado", atado.transform, Vector3.zero, new Vector3(0.34f, 0.22f, 0.22f), matPropTestimonioClaro);
            PiezaProp(PrimitiveType.Cube, "CuerdaAtadoH", atado.transform, Vector3.zero, new Vector3(0.365f, 0.045f, 0.245f), matPropTestimonioOscuro);
            PiezaProp(PrimitiveType.Cube, "CuerdaAtadoV", atado.transform, Vector3.zero, new Vector3(0.045f, 0.245f, 0.245f), matPropTestimonioOscuro);
            atado.SetActive(false);
            propsTestimonio[(int)ObjetoTestigoAmbiguo.Atado] = atado;

            // 4. Red recogida (paño ancho oscuro + hilera blanca de boyas)
            var redProp = new GameObject("TestigoProp_Red");
            redProp.transform.SetParent(ancla, false);
            redProp.transform.localPosition = offsetRespaldo + new Vector3(0f, -0.10f, 0.14f);
            PiezaProp(PrimitiveType.Cube, "MallaRed", redProp.transform, Vector3.zero, new Vector3(0.38f, 0.26f, 0.10f), matPropTestimonioOscuro);
            PiezaProp(PrimitiveType.Cube, "BoyasRed", redProp.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.42f, 0.06f, 0.09f), matPropTestimonioClaro);
            redProp.SetActive(false);
            propsTestimonio[(int)ObjetoTestigoAmbiguo.Red] = redProp;
        }

        static void PiezaProp(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 esc, Material mat)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = esc;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }
}
