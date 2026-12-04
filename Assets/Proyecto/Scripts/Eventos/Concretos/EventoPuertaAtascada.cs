using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// Puerta atascada: hay que llenar una barra presionando la tecla que se pide (avisar, mover o frenar).
// La tecla cambia cada cierto tiempo, nunca a la misma que la anterior.
// La barra baja sola todo el tiempo, y mientras la puerta sigue trabada la popularidad baja.
public class EventoPuertaAtascada : EventoBase
{
    public string mensajeInicial = "¡La puerta se atascó!";
    [Tooltip("Indicador de sonido (accesibilidad) al destrabar la puerta")]
    public string indicadorDestrabada = "*la puerta se destraba con un crujido*";
    public string mensajeInstruccion = "¡Fuerza la puerta! Presiona:";
    public Color colorMensaje = Color.yellow;

    [Header("Barra")]
    [Tooltip("Con cuánto empieza la barra (0 = vacía, 1 = llena)")]
    [Range(0f, 1f)] public float llenadoInicial = 0.15f;
    [Tooltip("Cuánto sube la barra con cada tecla correcta")]
    public float llenadoPorAcierto = 0.08f;
    [Tooltip("Cuánto baja la barra por segundo, todo el tiempo")]
    public float vaciadoPorSegundo = 0.22f;
    [Tooltip("Cuánto baja la barra al presionar una tecla equivocada")]
    public float castigoTeclaEquivocada = 0.06f;

    [Header("Cambio de tecla")]
    [Tooltip("Segundos que dura cada tecla antes de cambiar a otra")]
    public float segundosPorTecla = 5f;

    [Header("Castigos")]
    [Tooltip("Cada cuántos segundos baja la popularidad mientras la puerta sigue trabada")]
    public float segundosPorPuntoPopularidad = 2f;
    public float popularidadPorTick = 1f;
    [Tooltip("Si pasa este tiempo sin destrabarla, el evento falla (0 = sin límite)")]
    public float tiempoLimite = 20f;
    [Tooltip("Mantenimiento que se pierde si falla")]
    public int dañoAlContadorPuerta = 10;
    [Tooltip("Mantenimiento que se gana al destrabarla")]
    public float bonoSiResuelve = 5f;

    [Header("Tiempo")]
    [Tooltip("Congela el juego (ascensor, reloj) mientras dura el evento")]
    public bool detenerTiempo = true;

    [Header("Colores")]
    public Color colorFondoBarra = new Color(0f, 0f, 0f, 0.7f);
    public Color colorRelleno = new Color(1f, 0.75f, 0.2f, 1f);
    public Color colorTecla = Color.white;
    public Color colorTeclaEquivocada = new Color(1f, 0.3f, 0.3f, 1f);
    [Range(0f, 1f)] public float oscurecerFondo = 0.35f;

    [Header("UI de la barra (hijos del prefab)")]
    [Tooltip("La barra que se ve en pantalla. Muévela y cámbiale el tamaño en el prefab. Si es más alta que ancha, se llena de abajo hacia arriba")]
    public RectTransform barra;
    [Tooltip("La parte que se llena, hija de la barra. Si se deja vacía se crea sola")]
    public RectTransform relleno;
    [Tooltip("Opcional: otro texto (además de la TV) donde mostrar la tecla a presionar")]
    public TextMeshProUGUI textoTecla;
    [Tooltip("Tamaño de la tecla en la TV, en % respecto al resto del mensaje")]
    public int tamañoTeclaEnTV = 180;

    [Header("UI por código (solo si no hay barra en el prefab)")]
    [Tooltip("Ancho y alto de la barra en píxeles (en una pantalla de 1080 de alto)")]
    public Vector2 tamañoBarra = new Vector2(600f, 48f);
    public int ordenCanvas = 100;

    [Header("---input---")]
    public InputActionAsset inputActions;

    public GameObject animacionPuertaPrefab;
    public Transform puntoAnimacion;
    private GameObject animacionInstanciada;

    private static readonly string[] nombresTeclas = { Controles.Timbre, Controles.Acelerar, Controles.Frenar };
    private readonly InputAction[] acciones = new InputAction[3];

    private int teclaActual;
    private float tiempoConEstaTecla;
    private float llenado;
    private float tiempoTranscurrido;
    private float tiempoHastaTick;
    private float destelloError;
    private bool minijuegoActivo;
    private bool yaResuelto;
    private bool tiempoDetenido;

    private bool barraVertical;

    private void Awake()
    {
        var asset = inputActions != null ? inputActions : Controles.Asset;
        if (inputActions != null) Controles.Aplicar(inputActions);

        var mapa = asset.FindActionMap("Gameplay");
        for (int i = 0; i < nombresTeclas.Length; i++)
        {
            acciones[i] = mapa?.FindAction(nombresTeclas[i]);
            if (acciones[i] == null)
                Debug.LogError($"EventoPuertaAtascada: no se encontró la acción '{nombresTeclas[i]}'");
        }
    }

    private void OnEnable()
    {
        foreach (var a in acciones)
            a?.Enable();
    }

    protected override void Start()
    {
        base.Start();

        if (PanelMensajesMonitor.Instance != null)
            PanelMensajesMonitor.Instance.MostrarMensajeInmediato(mensajeInicial, colorMensaje);

        if (animacionPuertaPrefab != null)
            animacionInstanciada = Instantiate(animacionPuertaPrefab, puntoAnimacion);

        CrearUI();

        llenado = llenadoInicial;
        tiempoTranscurrido = 0f;
        tiempoHastaTick = segundosPorPuntoPopularidad;
        teclaActual = Random.Range(0, nombresTeclas.Length);
        tiempoConEstaTecla = 0f;
        minijuegoActivo = true;

        if (detenerTiempo)
        {
            PausaJuego.Pedir(this);
            tiempoDetenido = true;
        }

        ActualizarUI();
    }

    private void OnDestroy()
    {
        if (tiempoDetenido)
        {
            tiempoDetenido = false;
            PausaJuego.Liberar(this);
        }
    }

    protected override void Update()
    {
        if (!minijuegoActivo || PausaManager.juegoPausado) return;

        float dt = Time.unscaledDeltaTime;

        LeerTeclas();
        if (!minijuegoActivo) return;

        llenado = Mathf.Max(0f, llenado - vaciadoPorSegundo * dt);
        destelloError = Mathf.Max(0f, destelloError - dt);

        tiempoConEstaTecla += dt;
        if (segundosPorTecla > 0f && tiempoConEstaTecla >= segundosPorTecla)
            CambiarTecla();

        tiempoTranscurrido += dt;
        tiempoHastaTick -= dt;
        if (tiempoHastaTick <= 0f)
        {
            tiempoHastaTick += segundosPorPuntoPopularidad;
            if (GameManager.Instance != null)
                GameManager.Instance.ModificarPopularidad(-popularidadPorTick);
        }

        ActualizarUI();

        if (tiempoLimite > 0f && tiempoTranscurrido >= tiempoLimite)
            FallarMinijuego();
    }

    private void LeerTeclas()
    {
        for (int i = 0; i < acciones.Length; i++)
        {
            if (acciones[i] == null || !acciones[i].WasPressedThisFrame()) continue;

            if (i == teclaActual)
                Acertar();
            else
                Equivocarse();

            if (!minijuegoActivo) return;
        }
    }

    private void Acertar()
    {
        llenado += llenadoPorAcierto;
        if (llenado >= 1f)
        {
            llenado = 1f;
            ResolverMinijuego();
            return;
        }

    }

    private void Equivocarse()
    {
        llenado = Mathf.Max(0f, llenado - castigoTeclaEquivocada);
        destelloError = 0.2f;
        Sonidos.ReproducirQte(b => b.pestilloFallo);
    }

    // Nunca repite la tecla anterior: elige una de las otras dos.
    private void CambiarTecla()
    {
        teclaActual = (teclaActual + Random.Range(1, nombresTeclas.Length)) % nombresTeclas.Length;
        tiempoConEstaTecla = 0f;
    }

    private void ActualizarUI()
    {
        if (relleno != null)
            relleno.anchorMax = barraVertical ? new Vector2(1f, llenado) : new Vector2(llenado, 1f);

        string tecla = Controles.Tecla(nombresTeclas[teclaActual]);
        Color color = destelloError > 0f ? colorTeclaEquivocada : colorTecla;

        if (textoTecla != null)
        {
            textoTecla.text = tecla;
            textoTecla.color = color;
        }

        // La tecla a presionar sale en la TV, grande, y se pone roja al equivocarse.
        if (PanelMensajesMonitor.Instance != null)
            PanelMensajesMonitor.Instance.MostrarMensajeInmediato(
                $"{mensajeInstruccion}\n<size={tamañoTeclaEnTV}%><b><color=#{ColorUtility.ToHtmlStringRGB(color)}>{tecla}</color></b></size>",
                colorMensaje);
    }

    private void CrearUI()
    {
        float escala = 1f;
        Transform canvasT;

        if (barra != null)
        {
            // La barra viene del prefab: se usa donde la dejaste.
            Canvas canvasPrefab = barra.GetComponentInParent<Canvas>();
            canvasT = canvasPrefab != null ? canvasPrefab.transform : barra.parent;
        }
        else
        {
            escala = Screen.height / 1080f;

            GameObject canvasGO = new GameObject("CanvasPuerta", typeof(Canvas), typeof(GraphicRaycaster));
            canvasGO.transform.SetParent(transform, false);
            Canvas canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = ordenCanvas;
            canvasT = canvasGO.transform;

            barra = CrearImagen("Barra", canvasT, colorFondoBarra).rectTransform;
            barra.anchorMin = barra.anchorMax = new Vector2(0.5f, 0.5f);
            barra.sizeDelta = tamañoBarra * escala;
            barra.anchoredPosition = new Vector2(0f, -80f * escala);
        }

        if (oscurecerFondo > 0f)
        {
            Image fondo = CrearImagen("Fondo", canvasT, new Color(0f, 0f, 0f, oscurecerFondo));
            Estirar(fondo.rectTransform);
            fondo.transform.SetAsFirstSibling();
        }

        barraVertical = barra.rect.height > barra.rect.width;

        if (relleno == null)
        {
            relleno = CrearImagen("Relleno", barra, colorRelleno).rectTransform;
            Estirar(relleno);
        }
        relleno.anchorMin = Vector2.zero;
        relleno.offsetMin = relleno.offsetMax = Vector2.zero;

    }

    private static Image CrearImagen(string nombre, Transform padre, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private void ResolverMinijuego()
    {
        if (yaResuelto) return;
        yaResuelto = true;
        minijuegoActivo = false;

        if (GameManager.Instance != null)
            GameManager.Instance.ModificarPolea(bonoSiResuelve);

        Sonidos.ReproducirQte(b => b.puertaDestrabada);
        IndicadoresSonido.Mostrar(indicadorDestrabada, IndicadoresSonido.Lado.Frente, true, 2f);

        if (PanelMensajesMonitor.Instance != null)
            PanelMensajesMonitor.Instance.MostrarMensaje("¡Puerta desatascada!", Color.green, 2f);

        if (animacionInstanciada != null)
            Destroy(animacionInstanciada);

        Terminar();
    }

    private void FallarMinijuego()
    {
        if (yaResuelto) return;
        yaResuelto = true;
        minijuegoActivo = false;

        if (GameManager.Instance != null)
            GameManager.Instance.ModificarPolea(-dañoAlContadorPuerta);

        if (PanelMensajesMonitor.Instance != null)
            PanelMensajesMonitor.Instance.MostrarMensaje("¡No la desatascaste a tiempo!", Color.red, 3f);

        if (animacionInstanciada != null)
            Destroy(animacionInstanciada);

        Terminar();
    }
}
