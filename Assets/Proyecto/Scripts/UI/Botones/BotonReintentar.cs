using UnityEngine;
using UnityEngine.SceneManagement;

// Botón "Reintentar" del panel de derrota (Panel_derrota en EscenaDia y EscenaNoche).
// Empieza una partida nueva desde el día 1 en la escena de día, sin repetir la intro ni el tutorial.
public class BotonReintentar : MonoBehaviour
{
    public string nombreEscenaDia = "EscenaDia";

    public void Reintentar()
    {
        PausaJuego.Limpiar();

        // La partida perdida no se puede continuar: se borra y se marca que hay una partida nueva en curso
        // (así el botón Continuar del menú lleva a esta, no a la anterior).
        MenuPrincipal.BorrarPartidaGuardada();
        PlayerPrefs.SetInt(MenuPrincipal.ClavePartida, 1);
        PlayerPrefs.Save();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetearJuego();
            if (GameManager.Instance.ResumenDia != null)
                GameManager.Instance.ResumenDia.Resetear();
        }

        // Siempre al día, aunque se pierda de noche (antes recargaba la escena actual: día 1 de noche).
        SceneManager.LoadScene(nombreEscenaDia);
    }
}
