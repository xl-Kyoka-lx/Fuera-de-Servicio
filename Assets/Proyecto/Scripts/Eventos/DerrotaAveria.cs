using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class DerrotaAveria : MonoBehaviour
{
    public string titulo = "El ascensor se averió";
    [TextArea] public string mensaje = "El mantenimiento llegó a 0 y el ascensor ya no arranca.";
    public string textoBoton = "Volver al menú";
    [Tooltip("Lo que dice el protagonista mientras la pantalla se va a negro")]
    [TextArea] public string fraseFinal = "No, no, no... papá, se cortó... No pude sostenerlo, ya no podré seguir... Papá, perdón, perdón, perdón.";
    [Tooltip("La que se dice si se pierde desde el día 'Dia Final Aceptado' del GameManager")]
    [TextArea] public string fraseFinalAceptacion = "Lo rompieron... tanto que lo cuidé y lo terminaron de romper, no es mi culpa, papá... perdón.";
    [Tooltip("Nombre exacto de la escena del menú principal")]
    public string escenaMenu = "Menu inicio";
    [Tooltip("Segundos de espera antes de mostrar la pantalla")]
    public float retraso = 1.5f;
    public int ordenCanvas = 200;

    private bool mostrada = false;

    private void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnMantenimientoCero += AlAveriarse;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnMantenimientoCero -= AlAveriarse;
    }

    private void AlAveriarse()
    {
        if (mostrada) return;
        mostrada = true;

        if (PanelMensajesMonitor.Instance != null)
            PanelMensajesMonitor.Instance.MostrarMensajeInmediato("¡El ascensor se averió!", Color.red);

        StartCoroutine(MostrarConRetraso());
    }

    private IEnumerator MostrarConRetraso()
    {
        yield return PausaManager.Esperar(retraso);

        bool aguanto = GameManager.Instance != null && GameManager.Instance.AguantoHastaElFinal;
        PantallaFueraDeServicio.Mostrar(escenaMenu, aguanto ? fraseFinalAceptacion : fraseFinal);
    }
}
