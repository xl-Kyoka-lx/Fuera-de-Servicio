using UnityEngine;
using TMPro;
using System.Collections;

public class PanelAccion : MonoBehaviour
{
    public static PanelAccion Instance { get; private set; }

    [Header("=== UI ===")]
    public GameObject panelContenedor;
    public TextMeshProUGUI textoAccion;
    public TextMeshProUGUI textoTiempo; 
    public UnityEngine.UI.Image barraTiempo; 

    [Header("=== CONFIGURACIÓN ===")]
    public Color colorNormal = Color.white;
    public Color colorUrgente = Color.red;
    public float tiempoUrgente = 0.5f; 

    private Coroutine corrutinaActual;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (panelContenedor != null)
            panelContenedor.SetActive(true);

        AjustarAlCuadro(textoAccion);
        AjustarAlCuadro(textoTiempo);
    }

    // Achica la letra lo necesario para que el texto quepa en su cuadro (nunca la agranda).
    private static void AjustarAlCuadro(TextMeshProUGUI t)
    {
        if (t == null || t.enableAutoSizing) return;
        float tam = t.fontSize;
        t.enableAutoSizing = true;
        t.fontSizeMax = tam;
        t.fontSizeMin = Mathf.Max(8f, tam * 0.4f);
        t.textWrappingMode = TextWrappingModes.Normal;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void MostrarAccion(string texto, float duracion)
    {
        MostrarAccion(texto, duracion, duracion);
    }

    public void MostrarAccion(string texto, float duracion, float duracionMostrada)
    {
        texto = Controles.ReemplazarTeclas(texto);
        if (corrutinaActual != null)
            StopCoroutine(corrutinaActual);

        corrutinaActual = StartCoroutine(MostrarAccionCorrutina(texto, duracion, duracionMostrada));
    }

    private IEnumerator MostrarAccionCorrutina(string texto, float duracion, float duracionMostrada)
    {
        if (panelContenedor != null)
            panelContenedor.SetActive(true);

        if (textoAccion != null)
        {
            textoAccion.text = texto;
            textoAccion.color = colorNormal;
        }

        float timer = 0f;

        while (timer < duracion)
        {
            timer += PausaManager.Dt;
            float restante = duracion - timer;
            float porcentaje = restante / duracion;

           
            if (textoTiempo != null)
                textoTiempo.text = (restante * duracionMostrada / duracion).ToString("F1") + "s";

            if (barraTiempo != null)
                barraTiempo.fillAmount = porcentaje;

            
            if (textoAccion != null)
            {
                if (restante <= tiempoUrgente)
                {
                    float t = 1f - (restante / tiempoUrgente);
                    textoAccion.color = Color.Lerp(colorNormal, colorUrgente, t);
                }
            }

            yield return null;
        }

  
        OcultarAccion();
    }
    

    public void OcultarAccion()
    {
        if (corrutinaActual != null)
        {
            StopCoroutine(corrutinaActual);
            corrutinaActual = null;
        }

        if (panelContenedor != null)
            panelContenedor.SetActive(false);
    }

    public bool EstaVisible()
    {
        return panelContenedor != null && panelContenedor.activeSelf;
    }
   
    public void MostrarResultado(string texto, Color color, float duracion = 2f)
    {
        if (corrutinaActual != null)
            StopCoroutine(corrutinaActual);

        corrutinaActual = StartCoroutine(MostrarResultadoCorrutina(texto, color, duracion));
    }

    private IEnumerator MostrarResultadoCorrutina(string texto, Color color, float duracion)
    {
        if (panelContenedor != null)
            panelContenedor.SetActive(true);

        if (textoAccion != null)
        {
            textoAccion.text = texto;
            textoAccion.color = color;
        }

        if (textoTiempo != null) textoTiempo.text = "";
        if (barraTiempo != null) barraTiempo.fillAmount = 0f;

        yield return PausaManager.Esperar(duracion);

        OcultarAccion();
    }
}