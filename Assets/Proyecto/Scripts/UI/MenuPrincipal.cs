using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuPrincipal : MonoBehaviour
{
    public GameObject contenidoPrincipal;
    public GameObject panelOpciones;
    public GameObject panelConfirmacionNuevaPartida; 

    public Button botonContinuar;
    public Button botonNuevaPartida;

    public string nombreEscenaDia = "EscenaDia";
    public string clavePartidaGuardada = ClavePartida;

    public const string ClavePartida = "PartidaIniciada";

    public static void BorrarPartidaGuardada()
    {
        PlayerPrefs.DeleteKey(ClavePartida);
        PlayerPrefs.Save();
        GuardadoPartida.Borrar();
    }

    private void Start()
    {
        if (panelConfirmacionNuevaPartida != null)
            panelConfirmacionNuevaPartida.SetActive(false);
        if (panelOpciones != null)
            panelOpciones.SetActive(false);
        if (contenidoPrincipal != null)
            contenidoPrincipal.SetActive(true);

        ActualizarBotones();
    }

    public void ActualizarBotones()
    {
        bool hayPartidaGuardada = PlayerPrefs.HasKey(clavePartidaGuardada);

        if (botonContinuar != null)
            botonContinuar.interactable = hayPartidaGuardada;
    }

    public void NuevaPartida()
    {
        PlayerPrefs.DeleteKey("IntroVista");
        PlayerPrefs.DeleteKey("TutorialHecho");
        GuardadoPartida.Borrar();
        PlayerPrefs.SetInt(clavePartidaGuardada, 1);
        PlayerPrefs.Save();

        if (GameManager.Instance != null)
        {
            if (GameManager.Instance.GameData != null)
                GameManager.Instance.GameData.ResetData();

            if (GameManager.Instance.ResumenDia != null)
                GameManager.Instance.ResumenDia.Resetear();
        }

        SceneManager.LoadScene(nombreEscenaDia);
    }

    public void ContinuarPartida()
    {
        if (!PlayerPrefs.HasKey(clavePartidaGuardada))
        {
            Debug.LogWarning("No hay partida guardada. Iniciando nueva.");
            NuevaPartida();
            return;
        }

        // Si se volvió al menú desde la pausa, el GameManager sigue vivo con el día a medias
        // (dinero, limpieza, etc. de ese día). Se vuelve a lo guardado al final de la última noche,
        // para que salir al menú y continuar no sirva para repetir el día quedándose con lo ganado.
        if (GameManager.Instance != null && GameManager.Instance.GameData != null)
        {
            var gm = GameManager.Instance;
            gm.GameData.ResetData();
            if (gm.ResumenDia != null) gm.ResumenDia.Resetear();
            GuardadoPartida.Cargar(gm.GameData, gm.ResumenDia);
            gm.GameData.FijarValoresDelDia();
        }

        SceneManager.LoadScene(nombreEscenaDia);
    }

    public void MostrarConfirmacionNuevaPartida()
    {
        if (panelConfirmacionNuevaPartida != null)
        {
            panelConfirmacionNuevaPartida.SetActive(true);
            return;
        }

        if (!PlayerPrefs.HasKey(clavePartidaGuardada))
        {
            NuevaPartida();
            return;
        }

        ConfirmacionUI.Preguntar("¿Empezar una partida nueva?\nSe perderá la partida guardada.", NuevaPartida, "Sí", "No");
    }

    public void CancelarNuevaPartida()
    {
        if (panelConfirmacionNuevaPartida != null)
            panelConfirmacionNuevaPartida.SetActive(false);
    }

    public void ConfirmarNuevaPartida()
    {
        if (panelConfirmacionNuevaPartida != null)
            panelConfirmacionNuevaPartida.SetActive(false);

        NuevaPartida();
    }

    public void AbrirOpciones()
    {
        if (contenidoPrincipal != null) contenidoPrincipal.SetActive(false);
        if (panelOpciones != null) panelOpciones.SetActive(true);
    }

    public void CerrarOpciones()
    {
        if (panelOpciones != null) panelOpciones.SetActive(false);
        if (contenidoPrincipal != null) contenidoPrincipal.SetActive(true);

        ActualizarBotones();
    }

    public void Salir()
    {
        Debug.Log("Cerrando el juego...");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}