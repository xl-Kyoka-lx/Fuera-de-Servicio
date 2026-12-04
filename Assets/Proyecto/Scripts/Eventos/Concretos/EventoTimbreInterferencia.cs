using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

// Timbre con interferencia: la señal de "cabina de abajo lista" llega con ruido.
// La cabina de abajo repite un código de timbres (cortos y largos) y hay que copiarlo con la tecla de avisar:
// toque corto = timbre corto, mantener = timbre largo.
// Si el código sale mal, las dos cabinas se confunden: la salida se retrasa unos segundos y baja la popularidad.
public class EventoTimbreInterferencia : EventoBase
{
    [Header("Mensajes (salen en la TV)")]
    public string mensajeInicial = "¡Interferencia en la señal! Memoriza el código";
    public string mensajeRepetir = "Repite el código con {teclaTimbre}\n(toque = •   mantener = —)";
    public string mensajeExito = "¡Señal clara! Cabina de abajo lista";
    public string mensajeConfusion = "¡Se confundieron las cabinas! Coordinando de nuevo...";
    public Color colorMensaje = Color.yellow;
    public Color colorActual = Color.white;
    public Color colorError = Color.red;

    [Header("Indicadores de sonido (accesibilidad)")]
    public string indicadorCorto = "*timbre corto*";
    public string indicadorLargo = "*timbre laaargo*";

    [Header("Código")]
    public int largoMinimo = 3;
    public int largoMaximo = 5;

    [Header("Cómo suena el código (segundos)")]
    public float esperaAntesDeEmpezar = 0.8f;
    public float duracionCorto = 0.25f;
    public float duracionLargo = 0.8f;
    public float pausaEntreTimbres = 0.4f;

    [Header("Interferencia")]
    [Tooltip("Probabilidad por cuadro de que la señal se vea con ruido mientras suena el código")]
    [Range(0f, 1f)] public float probabilidadRuido = 0.25f;
    public string caracteresRuido = "#%&*~/\\|";

    [Header("Repetir")]
    [Tooltip("Mantener la tecla más que esto cuenta como timbre largo")]
    public float umbralLargo = 0.35f;
    [Tooltip("Segundos sin presionar nada antes de que cuente como error")]
    public float tiempoMaximoSinPresionar = 4f;

    [Header("Castigo si se equivoca")]
    [Tooltip("Segundos que se retrasa la salida (el reloj sigue corriendo y no se puede partir)")]
    public float segundosDeRetraso = 10f;
    public float popularidadPerdida = 5f;

    [Header("Tiempo")]
    [Tooltip("Congela el juego mientras suena y se repite el código. El retraso nunca congela")]
    public bool detenerTiempo = true;

    [Header("---input---")]
    public InputActionAsset inputActions;

    private enum Estado { Esperando, Sonando, Repitiendo, Retraso, Fin }

    private Estado estado;
    private readonly List<bool> codigo = new List<bool>(); // true = largo
    private readonly List<bool> respuesta = new List<bool>();
    private InputAction accionTimbre;

    private float reloj;
    private int indiceSonando;
    private bool timbreEncendido;
    private float inicioPresion = -1f;
    private float sinPresionar;
    private float retrasoRestante;
    private bool tiempoDetenido;

    private void Awake()
    {
        var asset = inputActions != null ? inputActions : Controles.Asset;
        if (inputActions != null) Controles.Aplicar(inputActions);
        accionTimbre = asset.FindActionMap("Gameplay")?.FindAction(Controles.Timbre);
        if (accionTimbre == null)
            Debug.LogError($"EventoTimbreInterferencia: no se encontró la acción '{Controles.Timbre}'");
    }

    private void OnEnable()
    {
        accionTimbre?.Enable();
    }

    protected override void Start()
    {
        base.Start();

        GenerarCodigo();

        estado = Estado.Esperando;
        reloj = esperaAntesDeEmpezar;
        indiceSonando = -1;

        if (detenerTiempo)
        {
            PausaJuego.Pedir(this);
            tiempoDetenido = true;
        }

        Mostrar(mensajeInicial);
    }

    private void OnDestroy()
    {
        RestaurarTiempo();
    }

    private void RestaurarTiempo()
    {
        if (!tiempoDetenido) return;
        tiempoDetenido = false;
        PausaJuego.Liberar(this);
    }

    private void GenerarCodigo()
    {
        int largo = Random.Range(Mathf.Max(1, largoMinimo), Mathf.Max(largoMinimo, largoMaximo) + 1);

        // Siempre mezcla cortos y largos.
        do
        {
            codigo.Clear();
            for (int i = 0; i < largo; i++)
                codigo.Add(Random.value < 0.5f);
        } while (largo > 1 && (codigo.TrueForAll(x => x) || codigo.TrueForAll(x => !x)));
    }

    protected override void Update()
    {
        if (PausaManager.juegoPausado) return;

        switch (estado)
        {
            case Estado.Esperando:
            case Estado.Sonando:
                ActualizarSonando(Time.unscaledDeltaTime);
                break;
            case Estado.Repitiendo:
                ActualizarRepitiendo(Time.unscaledDeltaTime);
                break;
            case Estado.Retraso:
                ActualizarRetraso();
                break;
        }
    }

    // ---- La cabina de abajo toca el código ----

    private void ActualizarSonando(float dt)
    {
        reloj -= dt;

        if (reloj <= 0f)
        {
            if (timbreEncendido)
            {
                // Termina el timbre actual: pausa antes del siguiente.
                timbreEncendido = false;
                reloj = pausaEntreTimbres;
            }
            else
            {
                indiceSonando++;
                if (indiceSonando >= codigo.Count)
                {
                    EmpezarARepetir();
                    return;
                }

                estado = Estado.Sonando;
                timbreEncendido = true;
                bool largo = codigo[indiceSonando];
                reloj = largo ? duracionLargo : duracionCorto;

                Sonidos.ReproducirQte(b => b.timbreCabinaAbajo);
                IndicadoresSonido.Mostrar(largo ? indicadorLargo : indicadorCorto, IndicadoresSonido.Lado.Frente, true, 1f);
            }
        }

        if (estado == Estado.Sonando)
            MostrarCodigoSonando();
    }

    private void MostrarCodigoSonando()
    {
        var sb = new StringBuilder();
        sb.Append(mensajeInicial).Append('\n');

        bool ruido = Random.value < probabilidadRuido;

        for (int i = 0; i <= indiceSonando && i < codigo.Count; i++)
        {
            if (i > 0) sb.Append("  ");

            bool esActual = i == indiceSonando && timbreEncendido;
            string simbolo = Simbolo(codigo[i]);

            if (ruido && !esActual && caracteresRuido.Length > 0)
                simbolo = caracteresRuido[Random.Range(0, caracteresRuido.Length)].ToString();

            if (esActual)
                sb.Append($"<size=150%><color=#{ColorUtility.ToHtmlStringRGB(colorActual)}>{simbolo}</color></size>");
            else
                sb.Append(simbolo);
        }

        Mostrar(sb.ToString());
    }

    // ---- El jugador repite el código ----

    private void EmpezarARepetir()
    {
        estado = Estado.Repitiendo;
        respuesta.Clear();
        inicioPresion = -1f;
        sinPresionar = 0f;
        MostrarRespuesta(false);
    }

    private void ActualizarRepitiendo(float dt)
    {
        if (accionTimbre == null) { Confundirse(); return; }

        if (accionTimbre.WasPressedThisFrame())
            inicioPresion = Time.unscaledTime;

        if (inicioPresion >= 0f)
        {
            sinPresionar = 0f;
            float mantenido = Time.unscaledTime - inicioPresion;

            if (accionTimbre.WasReleasedThisFrame() || !accionTimbre.IsPressed())
            {
                inicioPresion = -1f;
                AgregarRespuesta(mantenido >= umbralLargo);
                return;
            }

            MostrarRespuesta(mantenido >= umbralLargo);
            return;
        }

        sinPresionar += dt;
        if (sinPresionar >= tiempoMaximoSinPresionar)
            Confundirse();
    }

    private void AgregarRespuesta(bool largo)
    {
        Sonidos.ReproducirQte(b => b.timbreCabinaAbajo);

        int i = respuesta.Count;
        respuesta.Add(largo);

        if (codigo[i] != largo)
        {
            MostrarRespuesta(false, true);
            Confundirse();
            return;
        }

        if (respuesta.Count >= codigo.Count)
        {
            Acertar();
            return;
        }

        MostrarRespuesta(false);
    }

    private void MostrarRespuesta(bool manteniendoLargo, bool ultimoMalo = false)
    {
        var sb = new StringBuilder();
        sb.Append(mensajeRepetir).Append('\n');

        for (int i = 0; i < codigo.Count; i++)
        {
            if (i > 0) sb.Append("  ");

            if (i < respuesta.Count)
            {
                string s = Simbolo(respuesta[i]);
                bool malo = ultimoMalo && i == respuesta.Count - 1;
                sb.Append(malo ? $"<color=#{ColorUtility.ToHtmlStringRGB(colorError)}>{s}</color>" : s);
            }
            else if (i == respuesta.Count && inicioPresion >= 0f)
            {
                sb.Append($"<color=#{ColorUtility.ToHtmlStringRGB(colorActual)}>{(manteniendoLargo ? "—" : "•")}</color>");
            }
            else
            {
                sb.Append('_');
            }
        }

        Mostrar(sb.ToString());
    }

    private static string Simbolo(bool largo) => largo ? "—" : "•";

    // ---- Resultados ----

    private void Acertar()
    {
        estado = Estado.Fin;
        RestaurarTiempo();

        if (PanelMensajesMonitor.Instance != null)
            PanelMensajesMonitor.Instance.MostrarMensaje(mensajeExito, Color.green, 2f);

        Terminar();
    }

    private void Confundirse()
    {
        if (estado == Estado.Retraso || estado == Estado.Fin) return;

        estado = Estado.Retraso;
        RestaurarTiempo();

        Sonidos.ReproducirQte(b => b.pestilloFallo);

        if (GameManager.Instance != null)
            GameManager.Instance.ModificarPopularidad(-popularidadPerdida);

        // El evento sigue "en curso" mientras dura el retraso: así no se puede partir, pero el reloj corre.
        retrasoRestante = segundosDeRetraso;
        ActualizarRetraso();
    }

    private void ActualizarRetraso()
    {
        retrasoRestante -= Time.deltaTime;

        if (retrasoRestante <= 0f)
        {
            estado = Estado.Fin;
            if (PanelMensajesMonitor.Instance != null)
                PanelMensajesMonitor.Instance.MostrarMensaje("Cabina de abajo lista", colorMensaje, 2f);
            Terminar();
            return;
        }

        Mostrar($"{mensajeConfusion}\n<color=#{ColorUtility.ToHtmlStringRGB(colorError)}>{Mathf.CeilToInt(retrasoRestante)}s</color>");
    }

    private void Mostrar(string texto)
    {
        if (PanelMensajesMonitor.Instance != null)
            PanelMensajesMonitor.Instance.MostrarMensajeInmediato(texto, colorMensaje);
    }
}
