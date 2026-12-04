using UnityEngine;
using UnityEngine.InputSystem;

// Polea trabada: la pantalla se oscurece y brilla al ritmo de la polea. Hay que presionar en cada brillo.
// Con cada acierto el ritmo acelera (la polea se va soltando). A veces se salta un brillo:
// presionar ahí es un error, así que hay que mirar y no solo contar.
// Se gana juntando una racha de aciertos; los errores y los brillos perdidos bajan la racha.
public class EventoPoleaTrabada : EventoBase
{
    protected override bool CausadoPorLaGente => true;

    [Header("Indicadores de sonido (accesibilidad)")]
    public string indicadorTrabada = "*chirrido de la polea, el ascensor frena de golpe*";
    public string indicadorLiberada = "*la polea vuelve a girar*";

    [Header("Mensajes (salen en la TV)")]
    public string mensajeInicial = "¡La polea se trabó!";
    public string mensajeInstruccion = "Presiona {teclaAcelerar} en cada brillo";
    public Color colorMensaje = Color.yellow;

    [Header("Ritmo")]
    [Tooltip("Segundos entre brillos al empezar (polea trabada, lenta)")]
    public float periodoInicial = 1.2f;
    [Tooltip("Segundos entre brillos con la racha casi completa (polea suelta, rápida)")]
    public float periodoFinal = 0.6f;
    [Tooltip("Margen (en segundos) antes o después del brillo para que cuente como acierto")]
    public float tolerancia = 0.12f;
    [Tooltip("Cuánto dura el brillo alrededor de cada pulso, en segundos")]
    public float anchoBrillo = 0.25f;

    [Header("Brillos saltados")]
    [Tooltip("Probabilidad de que un pulso no brille. Presionar en él es un error")]
    [Range(0f, 1f)] public float probabilidadSaltarBrillo = 0.2f;
    [Tooltip("Los primeros pulsos siempre brillan, para que el jugador agarre el ritmo")]
    public int pulsosSegurosAlInicio = 3;

    [Header("Reglas")]
    [Tooltip("Aciertos seguidos necesarios para liberar la polea")]
    public int rachaRequerida = 6;
    [Tooltip("Cuánto baja la racha al presionar fuera de tiempo o en un brillo saltado")]
    public int rachaPerdidaPorError = 2;
    [Tooltip("Cuánto baja la racha si pasa un brillo sin presionar")]
    public int rachaPerdidaPorBrilloPerdido = 1;
    [Tooltip("Errores (presionar mal) antes de fallar el evento")]
    public int erroresMaximos = 4;
    public float tiempoLimite = 20f;

    [Header("Pantalla oscura")]
    [Tooltip("CanvasGroup de una Image negra a pantalla completa, hija de este prefab")]
    public CanvasGroup overlay;
    [Range(0f, 1f)] public float alphaOscuro = 0.85f;

    [Header("Tiempo")]
    [Tooltip("Congela el juego (ascensor, reloj) mientras dura el evento")]
    public bool detenerTiempo = true;

    [Header("Resultado sobre la polea")]
    public float bonoSiResuelve = 5f;
    public float dañoSiFalla = 10f;

    [Header("---input---")]
    public InputActionAsset inputActions;
    public string actionMapName = "Gameplay";
    public string actionName = "MoverAscensor";
    private InputAction inputResolver;

    private struct Pulso
    {
        public float t;
        public bool brilla;
        public bool acertado;
        public bool revisado;
    }

    private Pulso anterior;
    private Pulso siguiente;
    private int pulsosCreados;

    private float tiempo = 0f;
    private float tiempoRestante = 0f;
    private int racha = 0;
    private int errores = 0;
    private bool minijuegoActivo = false;
    private bool yaResuelto = false;
    private bool tiempoDetenido = false;

    private void Awake()
    {
        if (inputActions != null)
        {
            Controles.Aplicar(inputActions);
            inputResolver = inputActions.FindActionMap(actionMapName)?.FindAction(actionName);

            if (inputResolver == null)
                Debug.LogError($"No se encontró '{actionName}' en '{actionMapName}'");
        }
    }

    private void OnEnable()
    {
        if (inputResolver != null)
        {
            inputResolver.Enable();
            inputResolver.performed += OnResolverPerformed;
        }
    }

    private void OnDisable()
    {
        if (inputResolver != null)
        {
            inputResolver.performed -= OnResolverPerformed;
        }
    }

    protected override void Start()
    {
        base.Start();

        Debug.Log("EventoPoleaTrabada iniciado");

        if (GameManager.Instance != null && GameManager.Instance.GameData.ascensorEnMovimiento)
        {
            Sonidos.ReproducirQte(b => b.ascensorDetenido);
            IndicadoresSonido.Mostrar(indicadorTrabada, IndicadoresSonido.Lado.Frente, true);
        }

        if (PanelMensajesMonitor.Instance != null)
            PanelMensajesMonitor.Instance.MostrarMensajeInmediato(mensajeInicial, colorMensaje);

        tiempo = 0f;
        tiempoRestante = tiempoLimite;
        racha = 0;
        errores = 0;
        pulsosCreados = 0;

        // Un pulso "anterior" ya pasado y sin brillo, para no tener casos especiales.
        anterior = new Pulso { t = -10f, brilla = false, revisado = true };
        siguiente = CrearPulso(periodoInicial);

        minijuegoActivo = true;

        if (detenerTiempo)
        {
            PausaJuego.Pedir(this);
            tiempoDetenido = true;
        }

        ActualizarTextoProgreso();
    }

    private void RestaurarTiempo()
    {
        if (!tiempoDetenido) return;
        tiempoDetenido = false;
        PausaJuego.Liberar(this);
    }

    private void OnDestroy()
    {
        RestaurarTiempo();
    }

    // El ritmo acelera según la racha: de periodoInicial a periodoFinal.
    private float PeriodoActual()
    {
        float avance = rachaRequerida > 1 ? Mathf.Clamp01(racha / (float)(rachaRequerida - 1)) : 1f;
        return Mathf.Lerp(periodoInicial, periodoFinal, avance);
    }

    private Pulso CrearPulso(float t)
    {
        pulsosCreados++;

        // Nunca dos brillos saltados seguidos, y nunca en los primeros pulsos.
        bool puedeSaltar = pulsosCreados > pulsosSegurosAlInicio && anterior.brilla;
        bool brilla = !(puedeSaltar && Random.value < probabilidadSaltarBrillo);

        return new Pulso { t = t, brilla = brilla };
    }

    protected override void Update()
    {
        if (!minijuegoActivo || PausaManager.juegoPausado) return;

        float dt = Time.unscaledDeltaTime;
        tiempo += dt;
        tiempoRestante -= dt;

        // Cuando pasa el pulso siguiente, se programa uno nuevo con el ritmo de ahora.
        if (tiempo >= siguiente.t)
        {
            anterior = siguiente;
            siguiente = CrearPulso(anterior.t + PeriodoActual());
        }

        // Brillo que pasó sin que el jugador presionara.
        if (anterior.brilla && !anterior.acertado && !anterior.revisado && tiempo > anterior.t + tolerancia)
        {
            anterior.revisado = true;
            BajarRacha(rachaPerdidaPorBrilloPerdido);
        }

        ActualizarOverlay();
        ActualizarTextoProgreso();

        if (tiempoRestante <= 0f)
            FallarMinijuego();
    }

    private void ActualizarOverlay()
    {
        if (overlay == null) return;

        float distancia = float.MaxValue;
        if (anterior.brilla) distancia = Mathf.Min(distancia, Mathf.Abs(tiempo - anterior.t));
        if (siguiente.brilla) distancia = Mathf.Min(distancia, Mathf.Abs(tiempo - siguiente.t));

        float brillo = 1f - Mathf.Clamp01(distancia / anchoBrillo);
        overlay.alpha = Mathf.Lerp(alphaOscuro, 0f, brillo);
    }

    private void OnResolverPerformed(InputAction.CallbackContext context)
    {
        if (!minijuegoActivo || yaResuelto || PausaManager.juegoPausado) return;

        bool esAnterior = Mathf.Abs(tiempo - anterior.t) <= Mathf.Abs(tiempo - siguiente.t);
        Pulso p = esAnterior ? anterior : siguiente;
        float distancia = Mathf.Abs(tiempo - p.t);

        if (distancia <= tolerancia && p.brilla)
        {
            if (p.acertado) return; // doble toque en el mismo brillo: se ignora

            p.acertado = true;
            p.revisado = true;
            if (esAnterior) anterior = p; else siguiente = p;

            racha++;
            Sonidos.ReproducirQte(b => b.pestilloAcierto);
            ActualizarTextoProgreso();

            if (racha >= rachaRequerida)
                ResolverMinijuego();
            return;
        }

        // Fuera de tiempo o en un brillo saltado.
        errores++;
        Sonidos.ReproducirQte(b => b.pestilloFallo);
        BajarRacha(rachaPerdidaPorError);

        if (errores >= erroresMaximos)
            FallarMinijuego();
    }

    private void BajarRacha(int cantidad)
    {
        racha = Mathf.Max(0, racha - cantidad);
        ActualizarTextoProgreso();
    }

    private void ActualizarTextoProgreso()
    {
        if (PanelMensajesMonitor.Instance == null) return;

        string texto = $"{mensajeInstruccion}\n";
        texto += $"Racha: {racha}/{rachaRequerida}\n";
        texto += $"Errores: {errores}/{erroresMaximos}\n";
        texto += $"Tiempo: {Mathf.Max(0, tiempoRestante):F1}s";

        PanelMensajesMonitor.Instance.MostrarMensajeInmediato(texto, colorMensaje);
    }

    private void ResolverMinijuego()
    {
        if (yaResuelto) return;
        yaResuelto = true;
        minijuegoActivo = false;
        RestaurarTiempo();

        if (overlay != null) overlay.alpha = 0f;

        if (GameManager.Instance != null)
            GameManager.Instance.ModificarPolea(bonoSiResuelve);

        Sonidos.ReproducirQte(b => b.poleaDestrabada);
        IndicadoresSonido.Mostrar(indicadorLiberada, IndicadoresSonido.Lado.Frente, true, 2f);

        if (PanelMensajesMonitor.Instance != null)
            PanelMensajesMonitor.Instance.MostrarMensaje("¡Polea liberada!", Color.green, 2f);

        Terminar();
    }

    private void FallarMinijuego()
    {
        if (yaResuelto) return;
        yaResuelto = true;
        minijuegoActivo = false;
        RestaurarTiempo();

        if (GameManager.Instance != null)
            GameManager.Instance.ModificarPolea(-dañoSiFalla);

        if (PanelMensajesMonitor.Instance != null)
            PanelMensajesMonitor.Instance.MostrarMensaje("¡No lograste liberar la polea!", Color.red, 3f);

        Terminar();
    }
}
