using System;
using PortSemblant.Comun;
using PortSemblant.Juego;
using PortSemblant.Semiotica;
using UnityEngine;

namespace PortSemblant.Continuidad
{
    /// <summary>
    /// Carga visible dentro o sobre la cesta remendada según el uso semántico del puesto de secado,
    /// Almacenes o Regreso.
    /// </summary>
    public enum CargaSemanticaCesta
    {
        /// <summary>Sin carga semántica adicional; conserva la presentación base de la cesta.</summary>
        Ninguna = 0,

        /// <summary>Uso A de secado (<c>quien-seca</c> / <c>pescado-tendido</c>): atado seco alto ceñido con cuerda para viajar.</summary>
        AtadoDeSecado = 1,

        /// <summary>Uso B de secado (<c>quien-pesca</c> / <c>pez-salto</c>): cesta mojada del desembarco con pesca fresca y cerco húmedo.</summary>
        CestaMojadaDesembarco = 2,
    }

    /// <summary>
    /// Tres gestos reutilizables con la cesta remendada para secado, Almacenes y Regreso.
    /// </summary>
    public enum GestoSemanticoCesta
    {
        /// <summary>Sin gesto semántico activo; devuelve el cuerpo a su postura previa.</summary>
        Ninguno = 0,

        /// <summary>Cargar y sostener la cesta con la postura propia de su uso (alta y ceñida en atado; baja, colgada del asa y con cuerpo vencido en pesca).</summary>
        Cargar = 1,

        /// <summary>Mostrar el remiendo y el nudo negro apoyando el pulgar real sobre el nudo.</summary>
        MostrarRemiendo = 2,

        /// <summary>Ofrecer y pasar la cesta de mano en mano con ambas manos sobre el asa y el borde.</summary>
        Pasar = 3,
    }

    /// <summary>
    /// Estado de presentación en memoria gestionado por <see cref="PresentadorCestaSemantica"/>.
    /// Ninguno de estos estados modifica el guardado.
    /// </summary>
    public enum ModoPresentacionCesta
    {
        Ninguno = 0,
        Ensayo = 1,
        Confirmado = 2,
    }

    /// <summary>
    /// Especificación inmutable de una presentación semántica con la cesta remendada.
    /// </summary>
    public readonly struct EspecificacionCestaSemantica : IEquatable<EspecificacionCestaSemantica>
    {
        public readonly CargaSemanticaCesta Carga;
        public readonly GestoSemanticoCesta Gesto;

        /// <summary>Lado de la cadera (-1 izquierda, +1 derecha, 0 conserva el lado actual).</summary>
        public readonly int LadoCesta;

        /// <summary>Destino opcional hacia el que se orienta la entrega o la mirada (p. ej. otra persona en Regreso).</summary>
        public readonly Transform ObjetivoEntrega;

        /// <summary>Estado base opcional de la cesta; si es nulo conserva el estado previo sin alterar su envejecimiento.</summary>
        public readonly EstadoCestaRemendada? EstadoBaseCesta;

        /// <summary>Muestra el cerco húmedo en el suelo cuando la carga es <see cref="CargaSemanticaCesta.CestaMojadaDesembarco"/>.</summary>
        public readonly bool MostrarCercoSuelo;

        public EspecificacionCestaSemantica(
            CargaSemanticaCesta carga,
            GestoSemanticoCesta gesto,
            int ladoCesta = 0,
            Transform objetivoEntrega = null,
            EstadoCestaRemendada? estadoBaseCesta = null,
            bool mostrarCercoSuelo = true)
        {
            Carga = carga;
            Gesto = gesto;
            LadoCesta = ladoCesta < 0 ? -1 : (ladoCesta > 0 ? 1 : 0);
            ObjetivoEntrega = objetivoEntrega;
            EstadoBaseCesta = estadoBaseCesta;
            MostrarCercoSuelo = mostrarCercoSuelo;
        }

        public bool EsValida => Gesto != GestoSemanticoCesta.Ninguno || Carga != CargaSemanticaCesta.Ninguna;

        public static EspecificacionCestaSemantica ParaSecado(
            GestoSemanticoCesta gesto = GestoSemanticoCesta.Cargar,
            int ladoCesta = 0,
            Transform objetivoEntrega = null,
            EstadoCestaRemendada? estadoBaseCesta = null) =>
            new(CargaSemanticaCesta.AtadoDeSecado, gesto, ladoCesta, objetivoEntrega, estadoBaseCesta, mostrarCercoSuelo: false);

        public static EspecificacionCestaSemantica ParaDesembarco(
            GestoSemanticoCesta gesto = GestoSemanticoCesta.Cargar,
            int ladoCesta = 0,
            Transform objetivoEntrega = null,
            EstadoCestaRemendada? estadoBaseCesta = null,
            bool mostrarCercoSuelo = true) =>
            new(CargaSemanticaCesta.CestaMojadaDesembarco, gesto, ladoCesta, objetivoEntrega, estadoBaseCesta, mostrarCercoSuelo);

        public bool Equals(EspecificacionCestaSemantica other) =>
            Carga == other.Carga
            && Gesto == other.Gesto
            && LadoCesta == other.LadoCesta
            && ObjetivoEntrega == other.ObjetivoEntrega
            && EstadoBaseCesta == other.EstadoBaseCesta
            && MostrarCercoSuelo == other.MostrarCercoSuelo;

        public override bool Equals(object obj) => obj is EspecificacionCestaSemantica other && Equals(other);

        public override int GetHashCode() =>
            HashCode.Combine(Carga, Gesto, LadoCesta, ObjetivoEntrega, EstadoBaseCesta, MostrarCercoSuelo);

        public static bool operator ==(EspecificacionCestaSemantica a, EspecificacionCestaSemantica b) => a.Equals(b);
        public static bool operator !=(EspecificacionCestaSemantica a, EspecificacionCestaSemantica b) => !a.Equals(b);
    }

    /// <summary>
    /// Perfil geométrico y postural puro para una combinación de carga, gesto y composición.
    /// Fuente única de verdad compartida entre el solucionador en tiempo de ejecución y las pruebas de editor.
    /// </summary>
    public readonly struct PerfilPosturaCesta
    {
        /// <summary>Desplazamiento vertical relativo de la cesta respecto a la cadera (metros).</summary>
        public readonly float AlturaRelativaCadera;

        /// <summary>Separación lateral adicional fuera de la cadera (metros).</summary>
        public readonly float SeparacionLateralExtra;

        /// <summary>Avance frontal de la cesta delante del torso (metros).</summary>
        public readonly float AvanceFrontal;

        /// <summary>Inclinación de volcado lateral-frontal de la cesta (grados; positivo vuelca hacia fuera/delante).</summary>
        public readonly float InclinacionVolcadoGrados;

        /// <summary>Inclinación lateral del torso (grados; positivo inclina hacia el lado de la cesta, negativo hace contrapeso opuesto).</summary>
        public readonly float ContrapesoTorsoGrados;

        /// <summary>Inclinación frontal del torso hacia la cesta o la entrega (grados).</summary>
        public readonly float InclinacionFrontalTorsoGrados;

        /// <summary>Cierto si la mano opuesta toca activamente el atado, el nudo o el borde opuesto.</summary>
        public readonly bool ManoOpuestaEnContacto;

        /// <summary>Altura objetivo aproximada de la mano opuesta respecto a la cadera (metros).</summary>
        public readonly float AlturaManoOpuestaRelativa;

        public PerfilPosturaCesta(
            float alturaRelativaCadera,
            float separacionLateralExtra,
            float avanceFrontal,
            float inclinacionVolcadoGrados,
            float contrapesoTorsoGrados,
            float inclinacionFrontalTorsoGrados,
            bool manoOpuestaEnContacto,
            float alturaManoOpuestaRelativa)
        {
            AlturaRelativaCadera = alturaRelativaCadera;
            SeparacionLateralExtra = separacionLateralExtra;
            AvanceFrontal = avanceFrontal;
            InclinacionVolcadoGrados = inclinacionVolcadoGrados;
            ContrapesoTorsoGrados = contrapesoTorsoGrados;
            InclinacionFrontalTorsoGrados = inclinacionFrontalTorsoGrados;
            ManoOpuestaEnContacto = manoOpuestaEnContacto;
            AlturaManoOpuestaRelativa = alturaManoOpuestaRelativa;
        }
    }

    /// <summary>
    /// Reglas puras y de solo lectura delegadas al contrato común (<see cref="LecturaDeSecado"/> y <see cref="UsoVigente"/>).
    /// Distingue estrictamente la lectura de una partida guardada (que exige <c>idPersona</c> y conserva la primera
    /// entrada coincidente) de la anticipación provisional de una hoja sin persona antes de colgar.
    /// Jamás modifica el progreso ni los identificadores de persona.
    /// </summary>
    public static class ReglasSemanticaCesta
    {
        public const string IdMundoMercado = LecturaDeSecado.IdMundoMercado;
        public const string IdSignoSecado = LecturaDeSecado.IdSignoSecado;
        public const string IdPersonaSecado = LecturaDeSecado.IdPersonaQuienSeca;
        public const string IdPersonaDesembarco = LecturaDeSecado.IdPersonaQuienPesca;
        public const string IdFormaTendido = LecturaDeSecado.IdDibujoPescadoTendido;
        public const string IdFormaSalto = LecturaDeSecado.IdDibujoPezSalto;

        /// <summary>Traduce un <see cref="UsoDeSecado"/> del contrato común a la carga de la cesta.</summary>
        public static CargaSemanticaCesta DesdeUsoDeSecado(UsoDeSecado uso) => uso switch
        {
            UsoDeSecado.QuienSeca => CargaSemanticaCesta.AtadoDeSecado,
            UsoDeSecado.QuienPesca => CargaSemanticaCesta.CestaMojadaDesembarco,
            _ => CargaSemanticaCesta.Ninguna,
        };

        /// <summary>
        /// Traduce un <c>idPersona</c> confirmado o guardado mediante <see cref="LecturaDeSecado.DesdePersona"/>.
        /// Nunca inventa elección a partir de un dibujo o forma.
        /// </summary>
        public static CargaSemanticaCesta ResolverCargaDesdePersona(string idPersona) =>
            DesdeUsoDeSecado(LecturaDeSecado.DesdePersona(idPersona));

        /// <summary>
        /// Traduce una hoja/dibujo en anticipación antes de colgar mediante <see cref="LecturaDeSecado.DesdeDibujo"/>.
        /// Solo reconoce <c>pescado-tendido</c> y <c>pez-salto</c>; <c>pez</c>, <c>espina</c> o desconocidos devuelven neutro.
        /// </summary>
        public static CargaSemanticaCesta ResolverCargaDesdeDibujo(string idDibujo) =>
            DesdeUsoDeSecado(LecturaDeSecado.DesdeDibujo(idDibujo));

        /// <summary>
        /// Resuelve la carga para ensayos: si hay <paramref name="idPersona"/>, se consulta únicamente
        /// <see cref="LecturaDeSecado.DesdePersona"/>; solo si falta persona se anticipa por
        /// <see cref="LecturaDeSecado.DesdeDibujo"/>. No debe usarse para leer una partida guardada.
        /// </summary>
        public static CargaSemanticaCesta ResolverCargaParaAnticipacion(string idPersona, string idDibujo = null)
        {
            if (!string.IsNullOrWhiteSpace(idPersona))
                return ResolverCargaDesdePersona(idPersona);
            return ResolverCargaDesdeDibujo(idDibujo);
        }

        /// <summary>
        /// Compatibilidad con la firma previa: delega a <see cref="ResolverCargaParaAnticipacion"/>.
        /// Para lecturas de partida usa <see cref="ResolverCargaDesdePartida"/> o <see cref="ResolverCargaDesdeProgreso"/>.
        /// </summary>
        public static CargaSemanticaCesta ResolverCarga(string idPersona, string idFormaODibujo = null) =>
            ResolverCargaParaAnticipacion(idPersona, idFormaODibujo);

        /// <summary>
        /// Lee el uso vigente del signo de secado (<c>mundo-1</c> / <c>seco</c>) en modo solo lectura mediante
        /// <see cref="LecturaDeSecado.DesdePartida"/> (primera entrada coincidente, actualizada al releer; sin persona queda neutro).
        /// </summary>
        public static CargaSemanticaCesta ResolverCargaDesdePartida(DatosDeProgreso partida) =>
            DesdeUsoDeSecado(LecturaDeSecado.DesdePartida(partida));

        /// <summary>
        /// Consulta en modo estrictamente de solo lectura qué carga corresponde según el signo guardado
        /// en <paramref name="progreso"/> usando <see cref="LecturaDeSecado.DesdePartida"/> y <see cref="UsoVigente.Leer"/>.
        /// Conserva la primera entrada coincidente (que actualiza <c>RegistrarSignoRehecho</c> al releer) y
        /// devuelve <see cref="CargaSemanticaCesta.Ninguna"/> si falta <c>idPersona</c>, aunque exista forma o paleta.
        /// </summary>
        public static CargaSemanticaCesta ResolverCargaDesdeProgreso(
            DatosDeProgreso progreso,
            string idSigno = IdSignoSecado,
            string idMundo = IdMundoMercado)
        {
            if (string.Equals(idSigno, LecturaDeSecado.IdSignoSecado, StringComparison.Ordinal)
                && string.Equals(idMundo, LecturaDeSecado.IdMundoMercado, StringComparison.Ordinal))
            {
                return DesdeUsoDeSecado(LecturaDeSecado.DesdePartida(progreso));
            }

            UsoVigente uso = UsoVigente.Leer(progreso, idMundo, idSigno);
            return uso.Existe ? ResolverCargaDesdePersona(uso.IdPersona) : CargaSemanticaCesta.Ninguna;
        }

        /// <summary>Devuelve el gesto por defecto sugerido según la carga y si se trata de un traspaso.</summary>
        public static GestoSemanticoCesta GestoRecomendadoPara(CargaSemanticaCesta carga, bool esTraspaso = false)
        {
            if (carga == CargaSemanticaCesta.Ninguna)
                return GestoSemanticoCesta.Ninguno;
            return esTraspaso ? GestoSemanticoCesta.Pasar : GestoSemanticoCesta.Cargar;
        }

        /// <summary>
        /// Construye una especificación desde un <see cref="UsoDeSecado"/> del contrato común.
        /// Devuelve falso cuando <paramref name="uso"/> es <see cref="UsoDeSecado.Ninguno"/>.
        /// </summary>
        public static bool TryConstruirDesdeUsoDeSecado(
            UsoDeSecado uso,
            GestoSemanticoCesta gesto,
            out EspecificacionCestaSemantica especificacion,
            int ladoCesta = 0,
            Transform objetivoEntrega = null,
            EstadoCestaRemendada? estadoBaseCesta = null)
        {
            CargaSemanticaCesta carga = DesdeUsoDeSecado(uso);
            return TryConstruirDesdeCarga(carga, gesto, out especificacion, ladoCesta, objetivoEntrega, estadoBaseCesta);
        }

        /// <summary>
        /// Construye una especificación solo a partir de un <c>idPersona</c> confirmado (nunca por dibujo).
        /// </summary>
        public static bool TryConstruirDesdePersona(
            string idPersona,
            GestoSemanticoCesta gesto,
            out EspecificacionCestaSemantica especificacion,
            int ladoCesta = 0,
            Transform objetivoEntrega = null,
            EstadoCestaRemendada? estadoBaseCesta = null)
        {
            CargaSemanticaCesta carga = ResolverCargaDesdePersona(idPersona);
            return TryConstruirDesdeCarga(carga, gesto, out especificacion, ladoCesta, objetivoEntrega, estadoBaseCesta);
        }

        /// <summary>
        /// Construye una especificación de anticipación a partir de una hoja/dibujo sin persona antes de colgar.
        /// </summary>
        public static bool TryConstruirDesdeDibujo(
            string idDibujo,
            GestoSemanticoCesta gesto,
            out EspecificacionCestaSemantica especificacion,
            int ladoCesta = 0,
            Transform objetivoEntrega = null,
            EstadoCestaRemendada? estadoBaseCesta = null)
        {
            CargaSemanticaCesta carga = ResolverCargaDesdeDibujo(idDibujo);
            return TryConstruirDesdeCarga(carga, gesto, out especificacion, ladoCesta, objetivoEntrega, estadoBaseCesta);
        }

        /// <summary>
        /// Construye una especificación para anticipación (<paramref name="idPersona"/> si existe o dibujo sin persona).
        /// Devuelve falso cuando el dato es neutro o ambiguo.
        /// </summary>
        public static bool TryConstruirEspecificacion(
            string idPersona,
            string idFormaODibujo,
            GestoSemanticoCesta gesto,
            out EspecificacionCestaSemantica especificacion,
            int ladoCesta = 0,
            Transform objetivoEntrega = null,
            EstadoCestaRemendada? estadoBaseCesta = null)
        {
            CargaSemanticaCesta carga = ResolverCargaParaAnticipacion(idPersona, idFormaODibujo);
            return TryConstruirDesdeCarga(carga, gesto, out especificacion, ladoCesta, objetivoEntrega, estadoBaseCesta);
        }

        static bool TryConstruirDesdeCarga(
            CargaSemanticaCesta carga,
            GestoSemanticoCesta gesto,
            out EspecificacionCestaSemantica especificacion,
            int ladoCesta,
            Transform objetivoEntrega,
            EstadoCestaRemendada? estadoBaseCesta)
        {
            if (carga == CargaSemanticaCesta.Ninguna)
            {
                especificacion = default;
                return false;
            }

            GestoSemanticoCesta gestoEfectivo = gesto == GestoSemanticoCesta.Ninguno
                ? GestoSemanticoCesta.Cargar
                : gesto;

            especificacion = new EspecificacionCestaSemantica(
                carga,
                gestoEfectivo,
                ladoCesta,
                objetivoEntrega,
                estadoBaseCesta,
                mostrarCercoSuelo: carga == CargaSemanticaCesta.CestaMojadaDesembarco);
            return true;
        }

        /// <summary>
        /// Devuelve el perfil geométrico y postural para cada combinación de carga, gesto y composición fija
        /// de movimiento reducido (<paramref name="composicionReducida"/>: 0 = preparación/espera, 1 = gesto pleno).
        /// </summary>
        public static PerfilPosturaCesta EvaluarPerfilPostura(
            CargaSemanticaCesta carga,
            GestoSemanticoCesta gesto,
            int composicionReducida = 1)
        {
            bool plena = composicionReducida != 0;

            switch (gesto)
            {
                case GestoSemanticoCesta.Cargar:
                    if (carga == CargaSemanticaCesta.AtadoDeSecado)
                    {
                        // Atado de secado para viaje: cesta alta y ceñida contra el pecho/costado, mano opuesta arriba tensando el cordel.
                        return plena
                            ? new PerfilPosturaCesta(
                                alturaRelativaCadera: 0.118f,
                                separacionLateralExtra: 0.014f,
                                avanceFrontal: 0.215f,
                                inclinacionVolcadoGrados: -6f,
                                contrapesoTorsoGrados: 4.5f,
                                inclinacionFrontalTorsoGrados: 23f,
                                manoOpuestaEnContacto: true,
                                alturaManoOpuestaRelativa: 0.38f)
                            : new PerfilPosturaCesta(
                                alturaRelativaCadera: 0.080f,
                                separacionLateralExtra: 0.020f,
                                avanceFrontal: 0.185f,
                                inclinacionVolcadoGrados: -4f,
                                contrapesoTorsoGrados: 3.0f,
                                inclinacionFrontalTorsoGrados: 16f,
                                manoOpuestaEnContacto: false,
                                alturaManoOpuestaRelativa: 0.23f);
                    }

                    if (carga == CargaSemanticaCesta.CestaMojadaDesembarco)
                    {
                        // Cesta mojada del desembarco: colgada baja por el asa junto al muslo, cuerpo vencido en contrapeso natural
                        // con brazo contrario suelto en caída diagonal relajada (sin codo rígido a 320 px).
                        return plena
                            ? new PerfilPosturaCesta(
                                alturaRelativaCadera: -0.345f,
                                separacionLateralExtra: 0.004f,
                                avanceFrontal: 0.095f,
                                inclinacionVolcadoGrados: 16.5f,
                                contrapesoTorsoGrados: -20f,
                                inclinacionFrontalTorsoGrados: 23f,
                                manoOpuestaEnContacto: false,
                                alturaManoOpuestaRelativa: -0.15f)
                            : new PerfilPosturaCesta(
                                alturaRelativaCadera: -0.275f,
                                separacionLateralExtra: 0.010f,
                                avanceFrontal: 0.085f,
                                inclinacionVolcadoGrados: 12f,
                                contrapesoTorsoGrados: -13f,
                                inclinacionFrontalTorsoGrados: 15f,
                                manoOpuestaEnContacto: false,
                                alturaManoOpuestaRelativa: -0.16f);
                    }

                    return new PerfilPosturaCesta(
                        alturaRelativaCadera: -0.070f,
                        separacionLateralExtra: 0.036f,
                        avanceFrontal: 0.120f,
                        inclinacionVolcadoGrados: 3f,
                        contrapesoTorsoGrados: -2f,
                        inclinacionFrontalTorsoGrados: 10f,
                        manoOpuestaEnContacto: false,
                        alturaManoOpuestaRelativa: -0.08f);

                case GestoSemanticoCesta.MostrarRemiendo:
                    // Cesta en cadera exponiendo el asa rota y el nudo; en composición 1 el pulgar real apoya en PuntoNudo.
                    float ajusteAltura = carga == CargaSemanticaCesta.CestaMojadaDesembarco ? -0.035f : 0.0f;
                    float ajusteVolcado = carga == CargaSemanticaCesta.CestaMojadaDesembarco ? 10f : -10f;
                    return plena
                        ? new PerfilPosturaCesta(
                            alturaRelativaCadera: -0.065f + ajusteAltura,
                            separacionLateralExtra: 0.034f,
                            avanceFrontal: 0.145f,
                            inclinacionVolcadoGrados: ajusteVolcado,
                            contrapesoTorsoGrados: 4.0f,
                            inclinacionFrontalTorsoGrados: 15f,
                            manoOpuestaEnContacto: true,
                            alturaManoOpuestaRelativa: 0.22f + ajusteAltura)
                        : new PerfilPosturaCesta(
                            alturaRelativaCadera: -0.095f + ajusteAltura,
                            separacionLateralExtra: 0.040f,
                            avanceFrontal: 0.125f,
                            inclinacionVolcadoGrados: ajusteVolcado * 0.65f,
                            contrapesoTorsoGrados: 2.5f,
                            inclinacionFrontalTorsoGrados: 11f,
                            manoOpuestaEnContacto: false,
                            alturaManoOpuestaRelativa: 0.10f + ajusteAltura);

                case GestoSemanticoCesta.Pasar:
                    // Entrega bilateral delante del cuerpo; atado ofrecido alto y recto, cesta mojada ofrecida baja y abierta.
                    if (carga == CargaSemanticaCesta.AtadoDeSecado)
                    {
                        return plena
                            ? new PerfilPosturaCesta(
                                alturaRelativaCadera: 0.095f,
                                separacionLateralExtra: 0.0f,
                                avanceFrontal: 0.415f,
                                inclinacionVolcadoGrados: -4f,
                                contrapesoTorsoGrados: 0f,
                                inclinacionFrontalTorsoGrados: 17f,
                                manoOpuestaEnContacto: true,
                                alturaManoOpuestaRelativa: 0.30f)
                            : new PerfilPosturaCesta(
                                alturaRelativaCadera: 0.060f,
                                separacionLateralExtra: 0.0f,
                                avanceFrontal: 0.275f,
                                inclinacionVolcadoGrados: -2f,
                                contrapesoTorsoGrados: 0f,
                                inclinacionFrontalTorsoGrados: 11f,
                                manoOpuestaEnContacto: true,
                                alturaManoOpuestaRelativa: 0.26f);
                    }

                    if (carga == CargaSemanticaCesta.CestaMojadaDesembarco)
                    {
                        return plena
                            ? new PerfilPosturaCesta(
                                alturaRelativaCadera: -0.105f,
                                separacionLateralExtra: 0.0f,
                                avanceFrontal: 0.435f,
                                inclinacionVolcadoGrados: 15f,
                                contrapesoTorsoGrados: 0f,
                                inclinacionFrontalTorsoGrados: 20f,
                                manoOpuestaEnContacto: true,
                                alturaManoOpuestaRelativa: 0.12f)
                            : new PerfilPosturaCesta(
                                alturaRelativaCadera: -0.135f,
                                separacionLateralExtra: 0.0f,
                                avanceFrontal: 0.255f,
                                inclinacionVolcadoGrados: 8f,
                                contrapesoTorsoGrados: 0f,
                                inclinacionFrontalTorsoGrados: 11f,
                                manoOpuestaEnContacto: true,
                                alturaManoOpuestaRelativa: 0.09f);
                    }

                    return plena
                        ? new PerfilPosturaCesta(
                            alturaRelativaCadera: 0.010f,
                            separacionLateralExtra: 0.0f,
                            avanceFrontal: 0.405f,
                            inclinacionVolcadoGrados: 4f,
                            contrapesoTorsoGrados: 0f,
                            inclinacionFrontalTorsoGrados: 13f,
                            manoOpuestaEnContacto: true,
                            alturaManoOpuestaRelativa: 0.21f)
                        : new PerfilPosturaCesta(
                            alturaRelativaCadera: -0.025f,
                            separacionLateralExtra: 0.0f,
                            avanceFrontal: 0.275f,
                            inclinacionVolcadoGrados: 2f,
                            contrapesoTorsoGrados: 0f,
                            inclinacionFrontalTorsoGrados: 6f,
                            manoOpuestaEnContacto: true,
                            alturaManoOpuestaRelativa: 0.18f);

                default:
                    return new PerfilPosturaCesta(
                        alturaRelativaCadera: -0.32f,
                        separacionLateralExtra: 0.012f,
                        avanceFrontal: 0.040f,
                        inclinacionVolcadoGrados: 0f,
                        contrapesoTorsoGrados: 0f,
                        inclinacionFrontalTorsoGrados: 0f,
                        manoOpuestaEnContacto: false,
                        alturaManoOpuestaRelativa: -0.10f);
            }
        }
    }
}
