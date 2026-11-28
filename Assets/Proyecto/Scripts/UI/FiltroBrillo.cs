using UnityEngine;
using UnityEngine.UI;

public static class FiltroBrillo
{
    public static float OscuridadMaxima = 0.6f;
    public static float ClaridadMaxima = 0.25f;

    private static Image capa;

    public static void Aplicar(float brillo)
    {
        brillo = Mathf.Clamp01(brillo);

        Color color;
        if (brillo < 0.5f) color = new Color(0f, 0f, 0f, (0.5f - brillo) * 2f * OscuridadMaxima);
        else color = new Color(1f, 1f, 1f, (brillo - 0.5f) * 2f * ClaridadMaxima);

        if (capa == null)
        {
            if (color.a <= 0.001f) return;
            Crear();
        }

        capa.color = color;
        capa.enabled = color.a > 0.001f;
    }

    private static void Crear()
    {
        var go = new GameObject("FiltroBrillo");
        Object.DontDestroyOnLoad(go);

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        var hijo = new GameObject("Capa", typeof(RectTransform));
        hijo.transform.SetParent(go.transform, false);

        var rt = (RectTransform)hijo.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(-100f, -100f);
        rt.offsetMax = new Vector2(100f, 100f);

        capa = hijo.AddComponent<Image>();
        capa.raycastTarget = false;
    }
}
