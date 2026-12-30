using System.IO;
using PortSemblant.Edicion.Mundos;
using UnityEditor;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Pinta las placas de la Ciudad Alta en español e inglés e importa igual que las francesas todas las láminas de
    /// <c>Resources/Laminas</c>. No toca escenas ni materiales.
    /// </summary>
    public static class PrepararLaminasPorIdioma
    {
        const string Carpeta = "Assets/PortSemblant/Resources/Laminas/";
        const string CarpetaMercado = "Assets/PortSemblant/Texturas/Mercado/";

        public static void Ejecutar()
        {
            AssetDatabase.Refresh();
            if (Directory.Exists(CarpetaMercado))
            {
                foreach (string ruta in Directory.GetFiles(CarpetaMercado, "*.png"))
                    MaterialesBase.ImportarLamina(ruta.Replace('\\', '/'));
            }
            foreach (string idioma in new[] { "es", "en" })
            {
                foreach (string ruta in Directory.GetFiles(Carpeta + idioma, "*.png"))
                    if (!Path.GetFileName(ruta).StartsWith("M4_Pint_"))
                        MaterialesBase.ImportarLamina(ruta.Replace('\\', '/'));
                ConstruirMundo4.PintarPlacasEnIdioma(idioma, Carpeta + idioma + "/");
            }
            AssetDatabase.SaveAssets();
        }
    }
}
