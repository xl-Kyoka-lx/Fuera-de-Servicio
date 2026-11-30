using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DialogoManager : MonoBehaviour
{
    public static DialogoManager Instance { get; private set; }

    public event System.Action<string> OnDialogoTerminado;

    public TextAsset archivoJson;

    public GameObject panelDialogo;
    public TextMeshProUGUI textoHablante;
    public TextMeshProUGUI textoContenido;
    public GameObject indicadorContinuar; 

    [System.Serializable]
    public class Retrato
    {
        [Tooltip("Nombre del personaje tal como aparece en 'hablante' (por ejemplo Camila), o el valor de 'imagen' en el JSON")]
        public string nombre;
        public Sprite sprite;
    }

    [Header("Retratos")]
    [Tooltip("Image del panel de diálogo donde se muestra la cara de quien habla. Se oculta si el personaje no tiene retrato")]
    public Image imagenRetrato;
    [Tooltip("Retrato de cada personaje")]
    public List<Retrato> retratos = new List<Retrato>();

    [Tooltip("Ya no se usa: la velocidad sale de la barra Velocidad_Texto en Opciones")]
    public float velocidadTipeo = 0.03f;
    public InputActionAsset inputActions;
    public string actionMapName = "Gameplay";
    public string actionName = "Avanzar texto";

    private InputAction inputContinuar;

    private List<Dialogo> dialogosCargados = new List<Dialogo>();
    private Dialogo dialogoActual;
    private int indiceLineaActual = 0;
    private bool escribiendo = false;
    private bool esperandoInput = false;
    private Coroutine corrutinaTipeo;

    public GameData gameDataFallback;

    [Header("Preguntas: botones hechos a mano")]
    [Tooltip("Botones armados en la escena, en el orden de las respuestas (el 1 es la primera opción). Se ocultan solos hasta que sale una pregunta. Si falta alguno, se crean por código con los valores de abajo")]
    public Button[] botonesPropios;
    [Tooltip("Si está marcado, el texto de cada botón se reemplaza por el de la respuesta. Desmárcalo para dejar el texto que le pusiste en la escena")]
    public bool usarTextoDeLaRespuesta = true;

    [Header("Preguntas: botones creados por código (respaldo)")]
    [Tooltip("Posición de los botones dentro del panel de diálogo (centro de la fila)")]
    public Vector2 posicionBotones = new Vector2(0f, 100f);
    public Vector2 tamanoBoton = new Vector2(200f, 32f);
    public float separacionBotones = 40f;
    public Color colorBoton = new Color(0f, 1f, 0.81f, 1f);
    public Color colorTextoBoton = new Color(0.2f, 0.2f, 0.2f, 1f);
    public float tamanoTextoBoton = 24f;
    [Tooltip("Si queda vacío se usa el sprite de botón por defecto de Unity")]
    public Sprite spriteBoton;

    public const string IdPregunta = "pregunta";

    private DecisionUI.Opcion[] opcionesPregunta;
    private readonly List<GameObject> botonesPregunta = new List<GameObject>();

    public bool HayPreguntaActiva => opcionesPregunta != null;

    private void Awake()
    {
        Instance = this; 

        CargarDialogos();

        if (inputActions != null)
        {
            Controles.Aplicar(inputActions);
            inputContinuar = inputActions.FindActionMap(actionMapName)?.FindAction(actionName);
        }
    }
    private void Start()
    {
        if (panelDialogo != null) panelDialogo.SetActive(false);
        if (indicadorContinuar != null) indicadorContinuar.SetActive(false);
        LimpiarBotones();

        ValidarPlaceholders();
    }

    private void ValidarPlaceholders()
    {
        string[] validos = {
        "dineroGanado", "pasajerosTransportados", "eventos",
        "dineroTotal", "limpieza", "polea", "hora", "dia", "semana",
        "teclaAcelerar", "teclaFrenar", "teclaTimbre", "teclaPausa", "teclaContinuar"
    };

        foreach (var dialogo in dialogosCargados)
        {
            foreach (var linea in dialogo.lineas)
            {
                var matches = System.Text.RegularExpressions.Regex.Matches(
                    linea.texto, @"\{([^}]+)\}");

                foreach (System.Text.RegularExpressions.Match match in matches)
                {
                    string clave = match.Groups[1].Value.Trim();

                    if (System.Array.IndexOf(validos, clave) < 0)
                    {
                        Debug.LogWarning($"Placeholder desconocido '{{{clave}}}' en diálogo '{dialogo.id}'");
                    }
                }
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void OnEnable()
    {
        if (inputContinuar != null)
        {
            inputContinuar.Enable();
            inputContinuar.performed += OnContinuarPerformed;
        }
    }

    private void OnDisable()
    {
        if (inputContinuar != null)
        {
            inputContinuar.performed -= OnContinuarPerformed;
            inputContinuar.Disable();
        }
    }

    private void CargarDialogos()
    {
        if (archivoJson == null)
        {
            Debug.LogError("DialogoManager: archivoJson no asignado");
            return;
        }

        try
        {
            DialogosWrapper wrapper = JsonUtility.FromJson<DialogosWrapper>(archivoJson.text);
            dialogosCargados = wrapper.dialogos;
            Debug.Log($"{dialogosCargados.Count} diálogos cargados");
        }
        catch (System.Exception e)
        {
            Debug.LogError($" Error al parsear diálogos: {e.Message}");
        }
    }

    public void MostrarDialogo(string id)
    {
        Dialogo dialogo = dialogosCargados.Find(d => d.id == id);

        if (dialogo == null)
        {
            Debug.LogWarning($" Diálogo '{id}' no encontrado");
            return;
        }

        Abrir(dialogo, null);
    }

    public void MostrarDialogoDirecto(string id, List<LineaDialogo> lineas)
    {
        if (lineas == null || lineas.Count == 0) return;

        Abrir(new Dialogo { id = id, lineas = lineas }, null);
    }

    private bool sinSaltar = false;
    private float segundosPorLetraForzados = -1f;

    public void MostrarDialogoSinSaltar(string id, List<LineaDialogo> lineas, float segundosPorLetra)
    {
        if (lineas == null || lineas.Count == 0) return;

        Abrir(new Dialogo { id = id, lineas = lineas }, null);
        sinSaltar = true;
        segundosPorLetraForzados = segundosPorLetra;
    }

    public void CerrarDialogo()
    {
        if (dialogoActual != null) TerminarDialogo();
    }

    public void MostrarPregunta(string hablante, string texto, params DecisionUI.Opcion[] opciones)
    {
        var lineas = new List<LineaDialogo> { new LineaDialogo { hablante = hablante, texto = texto } };
        Abrir(new Dialogo { id = IdPregunta, lineas = lineas }, opciones != null && opciones.Length > 0 ? opciones : null);
    }

    private void Abrir(Dialogo dialogo, DecisionUI.Opcion[] opciones)
    {
        LimpiarBotones();
        opcionesPregunta = opciones;
        sinSaltar = false;
        segundosPorLetraForzados = -1f;

        dialogoActual = dialogo;
        indiceLineaActual = 0;

        if (EstadoJuegoManager.Instance != null)
            EstadoJuegoManager.Instance.CambiarEstado(EstadoJuego.EnDialogo);

        if (panelDialogo != null) panelDialogo.SetActive(true);
        MostrarLineaActual();
    }

    private void MostrarLineaActual()
    {
        if (dialogoActual == null) return;
        if (indiceLineaActual >= dialogoActual.lineas.Count)
        {
            TerminarDialogo();
            return;
        }

        LineaDialogo linea = dialogoActual.lineas[indiceLineaActual];

        if (textoHablante != null)
            textoHablante.text = linea.hablante;

        MostrarRetrato(linea);

        if (textoContenido != null)
        {
            textoContenido.text = "";
            if (corrutinaTipeo != null) StopCoroutine(corrutinaTipeo);
            corrutinaTipeo = StartCoroutine(EscribirTexto(linea.texto));
        }

        if (indicadorContinuar != null)
            indicadorContinuar.SetActive(false);
    }
    private IEnumerator EscribirTexto(string textoCompleto)
    {
        float timeout = 3f;
        float timer = 0f;

        while ((GameManager.Instance == null || GameManager.Instance.gameData == null) && timer < timeout)
        {
            timer += Time.unscaledDeltaTime;
            yield return null;
        }

        if (GameManager.Instance == null || GameManager.Instance.gameData == null)
        {
            Debug.LogError("GameManager nunca estuvo listo. Mostrando texto sin reemplazar.");
        }
        else
        {
            Debug.Log($"GameManager listo después de {timer:F2}s");
        }

        textoCompleto = ReemplazarPlaceholders(textoCompleto);

        escribiendo = true;
        esperandoInput = false;

        for (int i = 0; i < textoCompleto.Length; i++)
        {
            textoContenido.text = textoCompleto.Substring(0, i + 1);
            yield return PausaManager.Esperar(segundosPorLetraForzados > 0f ? segundosPorLetraForzados : Configuracion.SegundosPorLetra);
        }

        textoContenido.text = textoCompleto;
        corrutinaTipeo = null;
        TerminoDeEscribir();
    }

    private void TerminoDeEscribir()
    {
        escribiendo = false;
        esperandoInput = true;

        if (opcionesPregunta != null)
            CrearBotones();
        else if (indicadorContinuar != null && !sinSaltar)
            indicadorContinuar.SetActive(true);
    }

    private void Update()
    {
        if (dialogoActual == null || PausaManager.juegoPausado) return;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            Continuar();
    }

    private void OnContinuarPerformed(InputAction.CallbackContext context)
    {
        Continuar();
    }

    private void Continuar()
    {
        if (dialogoActual == null || sinSaltar) return;

        if (escribiendo)
        {
            if (corrutinaTipeo != null) StopCoroutine(corrutinaTipeo);
            corrutinaTipeo = null;

            LineaDialogo linea = dialogoActual.lineas[indiceLineaActual];
            textoContenido.text = ReemplazarPlaceholders(linea.texto);

            TerminoDeEscribir();
            return;
        }

        if (esperandoInput && opcionesPregunta == null)
        {
            SiguienteLinea();
        }
    }

    private void CrearBotones()
    {
        LimpiarBotones();
        if (opcionesPregunta == null) return;
        if (UsarBotonesPropios()) return;
        if (panelDialogo == null) return;

        Sprite sprite = spriteBoton;
        if (sprite == null)
        {
            try { sprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd"); }
            catch { sprite = null; }
        }

        int n = opcionesPregunta.Length;
        for (int i = 0; i < n; i++)
        {
            DecisionUI.Opcion op = opcionesPregunta[i];

            var go = new GameObject("Boton_" + op.texto, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(panelDialogo.transform, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = posicionBotones + new Vector2((i - (n - 1) / 2f) * (tamanoBoton.x + separacionBotones), 0f);
            rt.sizeDelta = tamanoBoton;

            var img = go.GetComponent<Image>();
            img.color = colorBoton;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }

            go.GetComponent<Button>().onClick.AddListener(() => ElegirOpcion(op.accion));

            var textoGo = new GameObject("Texto", typeof(RectTransform));
            textoGo.transform.SetParent(go.transform, false);

            var t = textoGo.AddComponent<TextMeshProUGUI>();
            if (textoContenido != null) t.font = textoContenido.font;
            t.text = op.texto;
            t.enableAutoSizing = true;
            t.fontSizeMin = 10f;
            t.fontSizeMax = tamanoTextoBoton;
            t.color = colorTextoBoton;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;

            var trt = t.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(6f, 0f);
            trt.offsetMax = new Vector2(-6f, 0f);

            botonesPregunta.Add(go);
        }
    }

    private void ElegirOpcion(System.Action accion)
    {
        if (opcionesPregunta == null) return;

        TerminarDialogo();
        accion?.Invoke();
    }

    private bool UsarBotonesPropios()
    {
        int n = opcionesPregunta.Length;
        if (botonesPropios == null || botonesPropios.Length < n) return false;
        for (int i = 0; i < n; i++)
            if (botonesPropios[i] == null) return false;

        for (int i = 0; i < n; i++)
        {
            DecisionUI.Opcion op = opcionesPregunta[i];
            Button b = botonesPropios[i];

            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() => ElegirOpcion(op.accion));

            if (usarTextoDeLaRespuesta)
            {
                var t = b.GetComponentInChildren<TMP_Text>(true);
                if (t != null) t.text = op.texto;
            }

            b.gameObject.SetActive(true);
        }
        return true;
    }

    private void LimpiarBotones()
    {
        foreach (var b in botonesPregunta)
            if (b != null) Destroy(b);
        botonesPregunta.Clear();

        if (botonesPropios == null) return;
        foreach (var b in botonesPropios)
        {
            if (b == null) continue;
            b.onClick.RemoveAllListeners();
            b.gameObject.SetActive(false);
        }
    }

    private void SiguienteLinea()
    {
        indiceLineaActual++;

        if (indiceLineaActual >= dialogoActual.lineas.Count)
        {
            TerminarDialogo();
        }
        else
        {
            MostrarLineaActual();
        }
    }

    private void TerminarDialogo()
    {
        string idTerminado = dialogoActual != null ? dialogoActual.id : "";

        dialogoActual = null;
        indiceLineaActual = 0;
        escribiendo = false;
        esperandoInput = false;
        sinSaltar = false;
        segundosPorLetraForzados = -1f;

        if (corrutinaTipeo != null) StopCoroutine(corrutinaTipeo);
        corrutinaTipeo = null;

        LimpiarBotones();
        opcionesPregunta = null;

        if (panelDialogo != null) panelDialogo.SetActive(false);
        if (indicadorContinuar != null) indicadorContinuar.SetActive(false);

        if (EstadoJuegoManager.Instance != null)
        EstadoJuegoManager.Instance.CambiarEstado(EstadoJuego.Jugando);

        OnDialogoTerminado?.Invoke(idTerminado);
    }

    private string ReemplazarPlaceholders(string texto)
    {
        texto = Controles.ReemplazarTeclas(texto);

        if (GameManager.Instance == null || GameManager.Instance.ResumenDia == null)
        {
            Debug.LogWarning("⚠️ No hay ResumenDiaData disponible");
            return texto;
        }

        var data = GameManager.Instance.GameData;
        var resumen = GameManager.Instance.ResumenDia;

        texto = texto.Replace("{dineroGanado}", resumen.DineroGanado.ToString());
        texto = texto.Replace("{pasajerosTransportados}", resumen.PasajerosTransportados.ToString());
        texto = texto.Replace("{eventos}", resumen.eventosOcurridos.ToString());

        if (data != null)
        {
            texto = texto.Replace("{dineroTotal}", data.dineroTotal.ToString());
            texto = texto.Replace("{limpieza}", data.contadorLimpieza.ToString("F0"));
            texto = texto.Replace("{polea}", data.contadorGrasa.ToString("F0"));
            texto = texto.Replace("{hora}", data.horaActual.ToString());
            texto = texto.Replace("{dia}", data.diaActual.ToString());
            texto = texto.Replace("{semana}", data.Semana.ToString());
        }

        return texto;
    }

    public bool HayDialogoActivo() => dialogoActual != null;

    private void MostrarRetrato(LineaDialogo linea)
    {
        if (imagenRetrato == null) return;

        Sprite sprite = BuscarRetrato(linea.imagen);
        if (sprite == null) sprite = BuscarRetrato(linea.hablante);

        imagenRetrato.sprite = sprite;
        imagenRetrato.enabled = sprite != null;
    }

    private Sprite BuscarRetrato(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return null;

        string buscado = nombre.Trim();
        foreach (var r in retratos)
        {
            if (r != null && r.sprite != null && string.Equals(r.nombre?.Trim(), buscado, System.StringComparison.OrdinalIgnoreCase))
                return r.sprite;
        }
        return null;
    }
}