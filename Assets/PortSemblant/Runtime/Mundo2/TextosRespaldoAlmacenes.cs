using System;
using System.Collections.Generic;
using PortSemblant.Marco;

namespace PortSemblant.Mundo2
{
    /// <summary>
    /// Resuelve las claves de texto propias de Almacenes priorizando siempre <see cref="TextosDelJuego"/>
    /// (cuando <c>sonido</c> incorpore <c>TEXTOS-almacenes.json</c> a <c>Resources/Textos</c>) y ofreciendo
    /// respaldo local en español, francés e inglés mientras tanto para no mostrar claves crudas en pantalla.
    /// </summary>
    public static class TextosRespaldoAlmacenes
    {
        static readonly Dictionary<string, (string es, string fr, string en)> Respaldo = new(StringComparer.Ordinal)
        {
            ["almacenes.objetivo"] = (
                "Devolver a cada carga las huellas de su origen",
                "Rendre à chaque cargaison les traces de son origine",
                "Return each cargo to the traces of its origin"),
            ["almacenes.ahora.pintura"] = (
                "Hay pintura fresca goteando junto a un letrero",
                "De la peinture fraîche coule près d'une enseigne",
                "Fresh paint is dripping beside a sign"),
            ["almacenes.ahora.seguir_pintura"] = (
                "Las pisadas de pintura fresca se secan pronto",
                "Les traces de peinture fraîche sèchent vite",
                "The fresh paint footprints dry quickly"),
            ["almacenes.ahora.cajas"] = (
                "Tres cajas con el mismo sello manchan de melaza, sal y tierra roja",
                "Trois caisses au même tampon tachent de mélasse, de sel et de terre rouge",
                "Three crates with the same stamp stain with molasses, salt, and red earth"),
            ["almacenes.ahora.seguir_huellas"] = (
                "Las huellas se secan: unas cambian de paso y otras son idénticas",
                "Les traces sèchent : certaines changent de pas, d'autres sont identiques",
                "The footprints are drying: some vary in stride and others are identical"),
            ["almacenes.ahora.cafe_rastros"] = (
                "El saco de café guarda dos manchas distintas",
                "Le sac de café garde deux taches différentes",
                "The coffee sack holds two different stains"),
            ["almacenes.ahora.cafe_elegir"] = (
                "El saco de café espera el dibujo de quien elijas",
                "Le sac de café attend le dessin de la personne que tu choisis",
                "The coffee sack awaits the drawing of whoever you choose"),
            ["almacenes.ahora.colgar_saco"] = (
                "El dibujo cuelga de tu línea listo para el saco de café",
                "Le dessin pend à ta ligne, prêt pour le sac de café",
                "The drawing hangs from your line, ready for the coffee sack"),
            ["almacenes.ahora.hoja_sello_falso"] = (
                "Esa hoja trae solo un sello repetido de catálogo",
                "Cette feuille ne porte qu'un tampon répété de catalogue",
                "That sheet only carries a repeated catalog stamp"),
            ["almacenes.ahora.salida"] = (
                "La puerta hacia El Pasaje está abierta",
                "La porte vers Le Passage est ouverte",
                "The gate toward The Passage is open"),

            ["almacenes.accion.beber_mancha"] = ("Beber la mancha", "Boire la tache", "Drink the stain"),
            ["almacenes.accion.comprobar_origen"] = ("Seguir el rastro", "Suivre la trace", "Follow the trace"),
            ["almacenes.accion.colgar_saco"] = ("Colgar en el saco", "Accrocher au sac", "Hang on the sack"),
            ["almacenes.accion.tomar_dibujo"] = ("Tomar el dibujo", "Prendre le dessin", "Take the drawing"),
            ["almacenes.accion.distraer_silueta"] = ("Tirar de los sellos", "Tirer sur les tampons", "Pull the stamps"),

            ["almacenes.voz.linea_tenida"] = (
                "La tinta bebe la mancha y despierta las huellas.",
                "L'encre boit la tache et réveille les traces.",
                "The ink drinks the stain and wakes the footprints."),
            ["almacenes.voz.mancha_fresca"] = (
                "La mancha sigue fresca en la punta.",
                "La tache reste fraîche au bout du fil.",
                "The stain stays wet at the tip."),
            ["almacenes.voz.zapatos_pintura"] = (
                "La pintura fresca termina justo en estos zapatos.",
                "La peinture fraîche s'arrête justement sur ces chaussures.",
                "The fresh paint ends right on these shoes."),
            ["almacenes.voz.caja_melaza"] = (
                "Esta melaza no salió de ningún sello impreso.",
                "Cette mélasse ne vient d'aucun tampon imprimé.",
                "This molasses did not come from any printed stamp."),
            ["almacenes.voz.caja_sal"] = (
                "La sal del muelle deja su propia huella al andar.",
                "Le sel du quai laisse sa propre trace en marchant.",
                "The dock salt leaves its own trace in every step."),
            ["almacenes.voz.caja_tierra"] = (
                "Esta tierra roja llegó en los zapatos, no en el papel.",
                "Cette terre rouge est arrivée sous les semelles, pas sur le papier.",
                "This red earth arrived on shoes, not on paper."),
            ["almacenes.voz.cajas_todas"] = (
                "Las tres cajas recuperan el rastro de quienes las trajeron.",
                "Les trois caisses retrouvent la trace de ceux qui les ont portées.",
                "All three crates regain the trace of those who brought them."),
            ["almacenes.voz.dibujo_cultiva"] = (
                "Este dibujo guarda las manos que cosecharon el grano.",
                "Ce dessin garde les mains qui ont récolté le grain.",
                "This drawing holds the hands that harvested the bean."),
            ["almacenes.voz.dibujo_carga"] = (
                "Este dibujo guarda el hombro que cargó el saco en el muelle.",
                "Ce dessin garde l'épaule qui a porté le sac sur le quai.",
                "This drawing holds the shoulder that hauled the sack at the dock."),
            ["almacenes.voz.saco_cultiva"] = (
                "El saco responde a las manos que lo cultivaron.",
                "Le sac répond aux mains qui l'ont cultivé.",
                "The sack answers the hands that grew it."),
            ["almacenes.voz.saco_carga"] = (
                "El saco responde al peso de quien lo carga en el puerto.",
                "Le sac répond au poids de qui le porte sur le port.",
                "The sack answers the weight of who hauls it at the port."),
            ["almacenes.voz.hielo_camara"] = (
                "El frío del mercado llega hasta esta cámara del muelle.",
                "Le froid du marché remonte jusqu'à cette chambre du quai.",
                "The market's cold leads all the way to this dock room."),
            ["almacenes.voz.silueta_distraida"] = (
                "Sus sellos caen al suelo un momento.",
                "Ses tampons tombent au sol un instant.",
                "Its stamps scatter on the floor for a moment."),

            ["almacenes.error.huellas_identicas"] = (
                "Aquí solo hay un sello repetido: todas las pisadas eran idénticas.",
                "Il n'y a ici qu'un tampon répété : toutes les empreintes étaient identiques.",
                "Only a repeated stamp is here: every footprint was identical."),
            ["almacenes.error.rastro_seco"] = (
                "Las huellas se secaron antes de llegar. La mancha de la caja sigue húmeda.",
                "Les traces ont séché avant d'arriver. La tache de la caisse reste humide.",
                "The footprints dried before the end. The stain on the crate is still wet."),
            ["almacenes.error.dibujo_sello_falso"] = (
                "Un sello de catálogo no cuenta de dónde salió este café.",
                "Un tampon de catalogue ne dit pas d'où vient ce café.",
                "A catalog stamp does not tell where this coffee came from."),
            ["almacenes.error.pintura_primero"] = (
                "Esa costra está dura todavía; en el muelle gotea pintura fresca.",
                "Cette croûte est encore sèche ; sur le quai, la peinture fraîche coule.",
                "That crust is still dry; on the dock, fresh paint is dripping."),
            ["almacenes.error.cajas_antes_cafe"] = (
                "El saco sigue precintado mientras las cajas del muelle llevan el mismo sello.",
                "Le sac reste scellé tant que les caisses du quai portent le même tampon.",
                "The sack stays sealed while the dock crates still carry the same stamp."),

            ["almacenes.ayuda.comentario_pintura"] = (
                "Alguien acaba de repintar ese letrero y dejó pintura fresca en el suelo.",
                "Quelqu'un vient de repeindre cette enseigne et a laissé de la peinture fraîche au sol.",
                "Someone just repainted that sign and left fresh paint on the floor."),
            ["almacenes.ayuda.comentario_cajas"] = (
                "Las huellas de alguien que carga nunca caen igual; las del sello salen calcadas.",
                "Les pas de qui porte ne tombent jamais pareil ; ceux du tampon sortent calqués.",
                "Steps from someone carrying weight never land the same; stamped ones are carbon copies."),
            ["almacenes.ayuda.comentario_cafe"] = (
                "Ese saco trae dos manchas distintas: una de tierra y otra de polvo del muelle.",
                "Ce sac porte deux taches : l'une de terre et l'autre de poussière du quai.",
                "That sack carries two different stains: one of earth and one of dock dust."),
            ["almacenes.ayuda.indicacion_beber"] = (
                "Acércate a una mancha húmeda y pulsa {0} para teñir la línea.",
                "Approche-toi d'une tache humide et appuie sur {0} pour teindre le fil.",
                "Step near a wet stain and press {0} to dye the line."),
            ["almacenes.ayuda.indicacion_seguir"] = (
                "Sigue las pisadas que cambian de paso antes de que se sequen y pulsa {0} al llegar.",
                "Suis les empreintes dont le pas varie avant qu'elles ne sèchent et appuie sur {0} à l'arrivée.",
                "Follow the footprints whose stride varies before they dry and press {0} at the end."),
            ["almacenes.ayuda.indicacion_colgar"] = (
                "Lleva el dibujo hasta el saco de café y pulsa {0} para colgarlo.",
                "Porte le dessin jusqu'au sac de café et appuie sur {0} pour l'accrocher.",
                "Carry the drawing to the coffee sack and press {0} to hang it."),
            ["almacenes.ayuda.indicacion_salida"] = (
                "Camina con {1} hacia la puerta abierta del fondo para salir hacia El Pasaje.",
                "Marche avec {1} vers la porte ouverte du fond pour sortir vers Le Passage.",
                "Walk with {1} toward the open gate at the back to head into The Passage."),
        };

        public static string Obtener(string clave)
        {
            if (string.IsNullOrEmpty(clave)) return string.Empty;
            string oficial = TextosDelJuego.Obtener(clave);
            if (!string.IsNullOrEmpty(oficial) && !string.Equals(oficial, clave, StringComparison.Ordinal))
                return oficial;

            if (Respaldo.TryGetValue(clave, out var tripla))
            {
                return TextosDelJuego.IdiomaActual switch
                {
                    IdiomaJuego.Frances => tripla.fr,
                    IdiomaJuego.Ingles => tripla.en,
                    _ => tripla.es,
                };
            }
            return oficial ?? clave;
        }

        public static string Formatear(string clave, params object[] args)
        {
            string plantilla = Obtener(clave);
            if (string.IsNullOrEmpty(plantilla) || args == null || args.Length == 0)
                return plantilla;
            try
            {
                return string.Format(plantilla, args);
            }
            catch
            {
                return plantilla;
            }
        }
    }
}
