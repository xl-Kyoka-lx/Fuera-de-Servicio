using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Solo en la versión de navegador (WebGL, por ejemplo en itch.io). No hay que ponerlo en ninguna escena.
// Al cargar cada escena oculta los botones que en el navegador no sirven:
// - "Salir del juego": una página web no se puede cerrar sola (Application.Quit no hace nada).
// - "Abrir carpeta de música": en el navegador no hay carpeta donde poner canciones.
public static class AjustesWeb
{
#if UNITY_WEBGL && !UNITY_EDITOR
    private static readonly string[] MetodosSalir = { "Salir", "SalirDelJuego" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        foreach (var boton in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
        {
            if (boton.gameObject.scene != escena) continue;

            if (boton.name == Configuracion.NombreBotonCarpetaMusica || LlamaASalir(boton))
                boton.gameObject.SetActive(false);
        }
    }

    private static bool LlamaASalir(Button boton)
    {
        for (int i = 0; i < boton.onClick.GetPersistentEventCount(); i++)
        {
            // Solo los de MenuPrincipal y PausaManager: "SalirDeLaTienda" de la tienda sí sirve.
            string metodo = boton.onClick.GetPersistentMethodName(i);
            if (System.Array.IndexOf(MetodosSalir, metodo) >= 0) return true;
        }
        return false;
    }
#endif
}
