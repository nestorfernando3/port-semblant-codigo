using System;
using System.Collections.Generic;
using PortSemblant.Marco;

namespace PortSemblant.Mundo4
{
    /// <summary>
    /// Resuelve claves de texto de Ciudad Alta vía <see cref="TextosDelJuego"/> con respaldo trilingüe
    /// alineado con <c>TEXTOS-ciudad.json</c> (sin flechas y conforme a <c>CONTEXT.md</c>).
    /// </summary>
    public static class TextosCiudadAlta
    {
        static readonly Dictionary<string, (string es, string fr, string en)> Respaldo = new(StringComparer.Ordinal)
        {
            ["ciudad.objetivo"] = ("Que cada nombre se sostenga con voces distintas", "Que chaque nom tienne par des voix distinctes", "Let each name stand on distinct voices"),
            ["ciudad.ahora.banco_invitar"] = ("Un banco lleva dos nombres; invita con la línea a quien lo nombra", "Un banc porte deux noms ; invite avec la ligne qui le nomme", "A bench holds two names; invite with the line whoever names it"),
            ["ciudad.ahora.banco_segunda_voz"] = ("Una sola voz no sostiene el banco; falta quien dice el otro nombre", "Une seule voix ne tient pas le banc ; il manque l'autre nom", "One voice does not hold the bench; the other name is still missing"),
            ["ciudad.ahora.banco_llevar"] = ("Las dos voces caminan detrás; el banco espera", "Les deux voix marchent derrière ; le banc attend", "Both voices walk behind; the bench is waiting"),
            ["ciudad.ahora.grua_distinguir"] = ("Dos placas llevan el mismo número junto a la grúa", "Deux plaques portent le même numéro près de la grue", "Two plates carry the same number by the crane"),
            ["ciudad.ahora.grua_voces"] = ("Faltan las dos voces que trabajaron en la grúa", "Il manque les deux voix qui ont travaillé sur la grue", "Both voices who worked on the crane are still needed"),
            ["ciudad.ahora.grua_llevar"] = ("Las voces de la grúa ya caminan detrás", "Les voix de la grue marchent déjà derrière", "The voices of the crane are walking behind"),
            ["ciudad.ahora.plaza_dos_grupos"] = ("Faltan dos grupos en la plaza sin borrar ningún nombre", "Il faut deux groupes sur la place sans effacer aucun nom", "Two groups are needed in the square without erasing either name"),
            ["ciudad.ahora.silueta_firmas"] = ("La figura impresa junta firmas iguales; solo ceden ante voces distintas", "La figure imprimée empile des signatures pareilles ; seules des voix distinctes l'emportent", "The printed figure piles identical signatures; only distinct voices outweigh them"),
            ["ciudad.ahora.falta_otra_orilla"] = ("Port-Semblant ya suena; faltan las voces de La Otra Orilla", "Port-Semblant résonne déjà ; il manque les voix de La Otra Orilla", "Port-Semblant is sounding; the voices of La Otra Orilla are still missing"),
            ["ciudad.ahora.falta_port_semblant"] = ("La Otra Orilla ya suena; faltan las voces de Port-Semblant", "La Otra Orilla résonne déjà ; il manque les voix de Port-Semblant", "La Otra Orilla is sounding; the voices of Port-Semblant are still missing"),
            ["ciudad.ahora.elegir_uso"] = ("Los dos nombres conviven: la biblioteca los escribe o la plaza los canta", "Les deux noms cohabitent : la bibliothèque les écrit ou la place les chante", "Both names stand together: the library writes them or the square sings them"),
            ["ciudad.ahora.salida"] = ("La oficina vacía y el balcón esperan arriba; la salida está abierta", "Le bureau vide et le balcon attendent en haut ; la sortie est ouverte", "The empty office and balcony wait above; the way out is open"),

            ["ciudad.error.compania"] = ("Sola no camino; si ya viene alguien más, voy detrás.", "Je ne marche pas seule ; si quelqu'un vient déjà, je suis.", "I will not walk alone; if someone else is already walking, I will follow."),
            ["ciudad.error.cartel"] = ("Con este cartel impreso delante nadie me escucha.", "Avec cette affiche imprimée devant moi, personne ne m'entend.", "With this printed sheet in front of me, nobody hears a word."),
            ["ciudad.error.referencia"] = ("Primero mira con tu línea de qué lugar estamos hablando.", "Touche d'abord avec ta ligne le lieu dont on parle.", "Touch the place we are talking about with your line first."),
            ["ciudad.error.prisa"] = ("Despacio; las prisas son del catálogo.", "Doucement ; la hâte appartient au catalogue.", "Slow down; rushing belongs to the catalogue."),
            ["ciudad.error.otro_nombre"] = ("Antes de caminar, quiero oír también el otro nombre.", "Avant de marcher, je veux aussi entendre l'autre nom.", "Before I walk, I want to hear the other name too."),
            ["ciudad.error.una_voz_banco"] = ("Una sola voz deja la placa muda; faltan los dos nombres del banco.", "Une seule voix laisse la plaque muette ; il faut les deux noms du banc.", "One voice leaves the plaque silent; both names of the bench are needed."),
            ["ciudad.error.una_voz_grua"] = ("Aquí trabajaron voces distintas; una sola no sostiene la grúa.", "Des voix distinctes ont travaillé ici ; une seule ne tient pas la grue.", "Distinct voices worked here; one alone does not hold the crane."),
            ["ciudad.error.una_voz_caja"] = ("Esta caja lleva dos historias; falta la otra voz.", "Cette caisse porte deux histoires ; il manque l'autre voix.", "This crate carries two stories; the other voice is missing."),
            ["ciudad.error.grua_caja"] = ("Esa caja copia el mismo número de la grúa; hay que distinguirla primero.", "Cette caisse copie le même numéro que la grue ; il faut la distinguer d'abord.", "That crate copies the crane's number; it has to be set apart first."),
            ["ciudad.error.firmas_silueta"] = ("Una voz sola no vence tantas firmas iguales; hacen falta voces distintas.", "Une voix seule ne peut rien contre des signatures pareilles ; il faut des voix distinctes.", "One voice cannot outweigh identical signatures; distinct voices are needed."),
            ["ciudad.error.no_borrar"] = ("Ese nombre no puede tapar al otro; cada grupo tiene su lugar en la plaza.", "Ce nom ne doit pas effacer l'autre ; chaque groupe a sa place sur la place.", "That name must not erase the other; each group has its place in the square."),
            ["ciudad.error.faltan_dos_grupos"] = ("Todavía faltan los dos grupos sosteniendo sus nombres en la plaza.", "Il manque encore les deux groupes pour porter leurs noms sur la place.", "Both groups are still needed in the square to hold their names."),

            ["ciudad.voz.banc12"] = ("Banc N° 12.", "Banc N° 12.", "Banc N° 12."),
            ["ciudad.voz.el_mirador"] = ("El Mirador.", "El Mirador.", "El Mirador."),
            ["ciudad.voz.grue407"] = ("Grue N° 407.", "Grue N° 407.", "Grue N° 407."),
            ["ciudad.voz.la_garua"] = ("La Garúa.", "La Garúa.", "La Garúa."),
            ["ciudad.voz.port_semblant"] = ("Port-Semblant.", "Port-Semblant.", "Port-Semblant."),
            ["ciudad.voz.la_otra_orilla"] = ("La Otra Orilla.", "La Otra Orilla.", "La Otra Orilla."),
            ["ciudad.voz.produit_france"] = ("Produit de France.", "Produit de France.", "Produit de France."),
            ["ciudad.voz.cana_sal"] = ("Caña y Sal.", "Caña y Sal.", "Caña y Sal."),

            ["ciudad.hecho.banco"] = ("Banc N° 12 y El Mirador: ahora los dos se entienden.", "Banc N° 12 et El Mirador : maintenant les deux se comprennent.", "Banc N° 12 and El Mirador: now both are understood."),
            ["ciudad.hecho.grua"] = ("El número sigue debajo, pero La Garúa ya tiene voz.", "Le numéro reste dessous, mais La Garúa a retrouvé sa voix.", "The number stays underneath, yet La Garúa has its voice again."),
            ["ciudad.hecho.caja"] = ("El sello sigue ahí, y el origen también se escucha.", "Le tampon reste là, et l'origine s'entend aussi.", "The stamp remains, and the origin is heard alongside it."),
            ["ciudad.hecho.plaza_biblioteca"] = ("La biblioteca escribe los dos nombres sin tachar ninguno.", "La bibliothèque écrit les deux noms sans en rayer aucun.", "The library writes both names without crossing out either."),
            ["ciudad.hecho.plaza_plaza"] = ("La plaza canta los dos nombres y los pinta en el suelo.", "La place chante les deux noms et les peint sur le sol.", "The square sings both names and paints them onto the ground."),

            ["ciudad.accion.invitar"] = ("Invitar", "Inviter", "Invite"),
            ["ciudad.accion.tirar_cartel"] = ("Quitar cartel impreso", "Retirer l'affiche imprimée", "Pull printed sheet"),
            ["ciudad.accion.tocar_ref"] = ("Señalar con la línea", "Toucher avec la ligne", "Touch with the line"),
            ["ciudad.accion.presentar"] = ("Reunir aquí", "Réunir ici", "Gather here"),
            ["ciudad.accion.elegir_biblioteca"] = ("Escribir en la biblioteca", "Écrire à la bibliothèque", "Write in the library"),
            ["ciudad.accion.elegir_plaza"] = ("Cantar en la plaza", "Chanter sur la place", "Sing in the square"),
            ["ciudad.accion.silueta"] = ("Soltar las firmas impresas", "Faire tomber les signatures", "Scatter printed signatures"),
        };

        public static string Obtener(string clave)
        {
            if (string.IsNullOrEmpty(clave)) return string.Empty;
            string deTabla = TextosDelJuego.Obtener(clave);
            if (!string.IsNullOrEmpty(deTabla) && !string.Equals(deTabla, clave, StringComparison.Ordinal))
                return deTabla;

            if (Respaldo.TryGetValue(clave, out var par))
            {
                return TextosDelJuego.IdiomaActual switch
                {
                    IdiomaJuego.Frances => par.fr,
                    IdiomaJuego.Ingles => par.en,
                    _ => par.es,
                };
            }
            return deTabla;
        }
    }
}
