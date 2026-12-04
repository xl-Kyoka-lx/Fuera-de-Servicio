using UnityEditor;
using UnityEngine;

public static class PruebasPartida
{
    private const string ClavePartida = "PartidaIniciada";
    private const string ClaveTutorial = "TutorialHecho";

    [MenuItem("Herramientas/Pruebas/Simular partida guardada")]
    private static void SimularPartida()
    {
        PlayerPrefs.SetInt(ClavePartida, 1);
        Guardar("Partida guardada simulada: el botón Continuar queda activo y Nueva partida pide confirmación.");
    }

    [MenuItem("Herramientas/Pruebas/Borrar partida guardada")]
    private static void BorrarPartida()
    {
        PlayerPrefs.DeleteKey(ClavePartida);
        Guardar("Partida guardada borrada: Continuar queda desactivado.");
    }

    [MenuItem("Herramientas/Pruebas/Marcar tutorial como hecho")]
    private static void SaltarTutorial()
    {
        PlayerPrefs.SetInt(ClaveTutorial, 1);
        Guardar("Tutorial marcado como hecho: no aparecerá al jugar.");
    }

    [MenuItem("Herramientas/Pruebas/Repetir tutorial")]
    private static void RepetirTutorial()
    {
        PlayerPrefs.DeleteKey(ClaveTutorial);
        Guardar("El tutorial volverá a aparecer al jugar.");
    }

    [MenuItem("Herramientas/Pruebas/Lanzar timbre de la cabina de abajo")]
    private static void LanzarSenalDeAbajo()
    {
        var proceso = ProcesoPartida.Instance;
        if (proceso == null)
        {
            Debug.LogWarning("[Pruebas] No hay ProcesoPartida en la escena.");
            return;
        }

        string motivo = proceso.ForzarSenalDeAbajo();
        if (motivo != null)
            Debug.LogWarning("[Pruebas] No se pudo lanzar el timbre: " + motivo);
        else
            Debug.Log("[Pruebas] Timbre de la cabina de abajo lanzado: cobra ahora y suena en unos segundos.");
    }

    [MenuItem("Herramientas/Pruebas/Lanzar timbre de la cabina de abajo", true)]
    private static bool PuedeLanzarSenalDeAbajo() => Application.isPlaying;

    [MenuItem("Herramientas/Pruebas/Forzar diálogo raro (token pirata)")]
    private static void ForzarDialogoRaro()
    {
        BondadososManager.ForzarDialogoRaro = true;
        Debug.Log("[Pruebas] El próximo pasajero que suba dirá el diálogo raro al llegar.");
    }

    [MenuItem("Herramientas/Pruebas/Forzar diálogo raro (token pirata)", true)]
    private static bool PuedeForzarDialogoRaro() => Application.isPlaying;

    // ---- Forzar QTE (solo en Play, en la escena del día) ----

    [MenuItem("Herramientas/Pruebas/QTE/Puerta atascada")]
    private static void QtePuerta() => ForzarQte<EventoPuertaAtascada>("Puerta atascada");

    [MenuItem("Herramientas/Pruebas/QTE/Pestillo trabado")]
    private static void QtePestillo() => ForzarQte<EventoPestillo>("Pestillo trabado");

    [MenuItem("Herramientas/Pruebas/QTE/Polea trabada")]
    private static void QtePolea() => ForzarQte<EventoPoleaTrabada>("Polea trabada");

    [MenuItem("Herramientas/Pruebas/QTE/Engrase de emergencia")]
    private static void QteEngrase() => ForzarQte<EventoEngrase>("Engrase de emergencia");

    [MenuItem("Herramientas/Pruebas/QTE/Colillas y latas")]
    private static void QteColillas() => ForzarQte<EventoColillasLatas>("Colillas y latas");

    [MenuItem("Herramientas/Pruebas/QTE/Timbre con interferencia")]
    private static void QteTimbre() => ForzarQte<EventoTimbreInterferencia>("Timbre con interferencia");

    [MenuItem("Herramientas/Pruebas/QTE/Puerta atascada", true)]
    [MenuItem("Herramientas/Pruebas/QTE/Timbre con interferencia", true)]
    [MenuItem("Herramientas/Pruebas/QTE/Pestillo trabado", true)]
    [MenuItem("Herramientas/Pruebas/QTE/Polea trabada", true)]
    [MenuItem("Herramientas/Pruebas/QTE/Engrase de emergencia", true)]
    [MenuItem("Herramientas/Pruebas/QTE/Colillas y latas", true)]
    private static bool PuedeForzarQte() => Application.isPlaying;

    private static void ForzarQte<T>(string nombre) where T : EventoBase
    {
        var estado = Object.FindAnyObjectByType<EventoEstadoManager>();
        if (estado == null)
        {
            Debug.LogWarning("[Pruebas] No hay EventoEstadoManager en la escena: abre la escena del día.");
            return;
        }

        if (estado.HayEventoEnCurso)
        {
            Debug.LogWarning("[Pruebas] Ya hay un QTE en curso; espera a que termine.");
            return;
        }

        if (!estado.enabled) estado.enabled = true;

        if (estado.ForzarEvento<T>())
            Debug.Log($"[Pruebas] QTE lanzado: {nombre}.");
        else
            Debug.LogWarning($"[Pruebas] No se pudo lanzar {nombre}: revisa que su prefab esté en la lista del EventoEstadoManager.");
    }

    private static void Guardar(string mensaje)
    {
        PlayerPrefs.Save();

        if (Application.isPlaying)
        {
            var menu = Object.FindAnyObjectByType<MenuPrincipal>();
            if (menu != null) menu.ActualizarBotones();
        }

        Debug.Log("[Pruebas] " + mensaje);
    }
}
