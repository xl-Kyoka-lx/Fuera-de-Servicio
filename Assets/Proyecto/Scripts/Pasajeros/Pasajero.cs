using System;
using System.Collections;
using UnityEngine;

public enum EstadoPasajero
{
    EsperandoEnAnden,
    Subiendo,
    DentroDelAscensor,
    Bajando,
    Terminado,
    CambiandoDeAnden,
    Retirandose
}

public enum RolPasajero
{
    SubeEnInicio,
    SubeEnFinal
}

public enum EmocionPasajero
{
    Feliz,
    Neutro,
    Enojado
}

public class Pasajero : MonoBehaviour
{
    [Header("=== CONFIGURACIÓN ===")]
    public float duracionPop = 0.2f;
    public float tiempoAntesDeSubir = 1f;
    public float tiempoAntesDeBajar = 1f;

    [Header("=== EMOCIONES ===")]
    [Range(0, 100)] public float felicidad = 50f;
    [Tooltip("Cuánto se aleja cada pasajero, hacia arriba o hacia abajo, de la popularidad general")]
    public float variacionFelicidad = 25f;
    private float sesgoFelicidad = 0f;
    public EmocionPasajero emocionActual = EmocionPasajero.Neutro;

    [Header("=== EMOJIS FLOTANTES ===")]
    public GameObject emojiFelizPrefab;
    public GameObject emojiEnojadoPrefab;
    public Transform puntoEmoji;
    public Vector3 escalaEmoji = new Vector3(0.15f, 0.15f, 1f);

    [Header("=== EMOJIS CONSTANTES (DENTRO) ===")]
    public float intervaloEmojiMin = 3f;
    public float intervaloEmojiMax = 5f;

    private Coroutine corrutinaEmojisConstantes;

    [Header("=== ESTADO ===")]
    public EstadoPasajero estado = EstadoPasajero.EsperandoEnAnden;
    public RolPasajero rol = RolPasajero.SubeEnInicio;

    [NonSerialized] public PasajeroBondadosoData datosBondadoso;
    public bool EsBondadoso => datosBondadoso != null && !string.IsNullOrEmpty(datosBondadoso.id);

    [NonSerialized] public PasajeroBondadosoData datosRegreso;
    public bool EsRegreso => datosRegreso != null;

    [HideInInspector] public bool viajaGratis = false;
    private bool yaSePreguntoSiTienePlata = false;

    private bool pagoPorAdelantado = false;
    public bool PagoPorAdelantado => pagoPorAdelantado;

    public int CobrarPorAdelantado()
    {
        if (pagoPorAdelantado) return 0;
        pagoPorAdelantado = true;

        int pago = CalcularPago();
        MostrarPago(pago);
        return pago;
    }

    private AscensorManager ascensorManager;
    private int ascensorIndex = 0;
    private bool inicializado = false;
    private Vector3 escalaOriginal;
    private Transform spawnPadre;

    public int AscensorIndex => ascensorIndex;
    public bool EstaEsperando => estado == EstadoPasajero.EsperandoEnAnden;
    public bool EstaAfuera => estado == EstadoPasajero.EsperandoEnAnden
                           || estado == EstadoPasajero.Subiendo
                           || estado == EstadoPasajero.CambiandoDeAnden;

    public Action<Pasajero> OnPasajeroTerminado;

    public Func<Pasajero, bool> PuedeSubir;
    private Vector3 destinoFila;
    private float velocidadFila;
    private bool tieneDestino = false;
    public bool Deslizando => tieneDestino;

    private bool enTransito = false;

    [Header("=== AL CAMINAR ===")]
    [Tooltip("Hacia dónde mira el dibujo original. Al caminar se da vuelta (espejo) para mirar hacia donde va")]
    public bool spriteMiraALaDerecha = true;

    [Header("=== ENTRAR Y SALIR DE LA CABINA ===")]
    [Tooltip("Al subir camina hasta la puerta por detrás de la cabina y se desvanece; al bajar sale caminando de detrás de ella. Desmarcado = el 'pop' de antes")]
    public bool caminarAlEntrarYSalir = true;
    [Tooltip("Sorting Layer que usa desde que toca la cabina hasta que sale de ella (la misma de la cabina). Vacío = no cambia de capa")]
    public string capaDetrasDeCabina = "Ascensor";
    [Tooltip("Order in Layer dentro de esa capa: menor que la cabina (0) para quedar detrás de ella. Fuera de la cabina usa su capa normal (Pasajeros), delante de las rejas")]
    public int ordenDetrasDeCabina = -1;
    [Tooltip("Segundos que tarda en desvanecerse al entrar y en aparecer al salir")]
    public float duracionFundido = 0.25f;
    [Tooltip("Sorting Layer que usa siempre fuera de la cabina (delante de las rejas). Se fuerza desde el código, así no importa lo que tenga el prefab")]
    public string capaNormal = "Pasajeros";
    [Tooltip("Order in Layer fuera de la cabina")]
    public int ordenNormal = 0;

    public void MarcarBondadoso(PasajeroBondadosoData datos)
    {
        datosBondadoso = datos;
        RefrescarEmocionPorPopularidad();
    }

    public void Inicializar(RolPasajero rolAsignado, int index, AscensorManager manager, Transform padre = null, bool conPop = true)
    {
        rol = rolAsignado;
        ascensorIndex = index;
        ascensorManager = manager;
        spawnPadre = padre;
        estado = EstadoPasajero.EsperandoEnAnden;
        inicializado = true;

        sesgoFelicidad = UnityEngine.Random.Range(-variacionFelicidad, variacionFelicidad);
        RefrescarEmocionPorPopularidad();
        ActualizarEmocion();

        escalaOriginal = transform.localScale;
        AplicarCapaNormal();

        if (!conPop)
        {
            MostrarEmoji();
            return;
        }

        transform.localScale = Vector3.zero;

        StartCoroutine(EfectoPop());

        StartCoroutine(MostrarEmojiDespuesDePop());
    }

    public void IrA(Vector3 posicion, float velocidad)
    {
        posicion.z = transform.position.z;
        velocidadFila = velocidad;

        if ((posicion - transform.position).sqrMagnitude < 0.000001f)
        {
            tieneDestino = false;
            return;
        }

        destinoFila = posicion;
        tieneDestino = true;
    }

    private void MirarHacia(float dx)
    {
        if (Mathf.Abs(dx) < 0.0001f) return;

        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;

        bool vaALaDerecha = dx > 0f;
        sr.flipX = vaALaDerecha != spriteMiraALaDerecha;
    }

    private void MoverHaciaDestino()
    {
        if (!tieneDestino) return;

        MirarHacia(destinoFila.x - transform.position.x);
        transform.position = Vector3.MoveTowards(transform.position, destinoFila, velocidadFila * Time.deltaTime);

        if ((transform.position - destinoFila).sqrMagnitude < 0.000001f)
        {
            transform.position = destinoFila;
            tieneDestino = false;
        }
    }

    private IEnumerator MostrarEmojiDespuesDePop()
    {
        yield return new WaitForSeconds(duracionPop);
        MostrarEmoji();
    }

    private void Update()
    {
        if (!inicializado || ascensorManager == null) return;

        if (estado == EstadoPasajero.EsperandoEnAnden || estado == EstadoPasajero.CambiandoDeAnden)
            MoverHaciaDestino();

        if (estado == EstadoPasajero.CambiandoDeAnden && !enTransito && !tieneDestino)
        {
            timerEmojiEspera = 0f;
            estado = EstadoPasajero.EsperandoEnAnden;
        }

        if (estado == EstadoPasajero.EsperandoEnAnden)
        {
            ProcesarEspera();
        }
    }

    public void SalirParaCambiar(Vector3 salida, float velocidad)
    {
        if (estado != EstadoPasajero.EsperandoEnAnden) return;

        estado = EstadoPasajero.CambiandoDeAnden;
        enTransito = true;
        IrA(salida, velocidad);
    }

    public void EntrarEnAnden(int nuevoIndice, Transform nuevoPadre, float escala, Vector3 entrada)
    {
        if (estado != EstadoPasajero.CambiandoDeAnden) return;

        ascensorIndex = nuevoIndice;
        spawnPadre = nuevoPadre;
        transform.SetParent(nuevoPadre, true);
        entrada.z = transform.position.z;
        transform.position = entrada;
        escalaOriginal = Vector3.one * escala;
        transform.localScale = escalaOriginal;

        tieneDestino = false;
        enTransito = false;
    }

    // true mientras camina hacia la cabina: ya cuenta como pasajero de la cabina.
    private bool anotadoEnCabina = false;

    public void Retirarse(Vector3 salida, float velocidad)
    {
        if (!EstaAfuera || anotadoEnCabina) return;

        StopAllCoroutines();
        tieneDestino = false;
        transform.localScale = escalaOriginal;
        PonerDelanteDeCabina();
        estado = EstadoPasajero.Retirandose;
        salida.z = transform.position.z;
        StartCoroutine(SecuenciaRetirarse(salida, velocidad));
    }

    private IEnumerator SecuenciaRetirarse(Vector3 salida, float velocidad)
    {
        MirarHacia(salida.x - transform.position.x);

        while ((transform.position - salida).sqrMagnitude > 0.000001f)
        {
            transform.position = Vector3.MoveTowards(transform.position, salida, velocidad * PausaManager.Dt);
            yield return null;
        }

        estado = EstadoPasajero.Terminado;
        OnPasajeroTerminado?.Invoke(this);
        Destroy(gameObject);
    }

    private void ProcesarEspera()
    {
        var asc = ascensorManager.ascensores[ascensorIndex];
        bool ascensorEstaAbajo = asc.estaAbajo;
        bool ascensorEnMovimiento = asc.enMovimiento;

        bool ascensorEnMiLugar = (rol == RolPasajero.SubeEnInicio && ascensorEstaAbajo)
                              || (rol == RolPasajero.SubeEnFinal && !ascensorEstaAbajo);

        bool puertaCerrada = ProcesoPartida.Instance != null && ProcesoPartida.Instance.PuertaCerrada(ascensorIndex);

        bool leToca = !tieneDestino && (PuedeSubir == null || PuedeSubir(this));

        if (ascensorEnMiLugar && !ascensorEnMovimiento && !puertaCerrada && leToca)
        {
            IniciarSubida();
            return;
        }

        timerEmojiEspera += Time.deltaTime;
        if (timerEmojiEspera >= intervaloEmojiEspera)
        {
            timerEmojiEspera = 0f;
            MostrarEmoji();
        }
    }

    private float timerEmojiEspera = 0f;
    public float intervaloEmojiEspera = 3f;

    private void IniciarSubida()
    {
        estado = EstadoPasajero.Subiendo;
        StartCoroutine(SecuenciaSubida());
    }

    private IEnumerator SecuenciaSubida()
    {
        yield return new WaitForSeconds(tiempoAntesDeSubir);

        bool puertaCerrada = ProcesoPartida.Instance != null && ProcesoPartida.Instance.PuertaCerrada(ascensorIndex);

        if (puertaCerrada || !ascensorManager.HayEspacioEn(ascensorIndex))
        {
            estado = EstadoPasajero.EsperandoEnAnden;
            yield break;
        }

        if (!yaSePreguntoSiTienePlata)
        {
            yaSePreguntoSiTienePlata = true;

            var decisiones = DecisionesManager.Instance;
            if (decisiones != null && decisiones.QuierePreguntarSinPlata(this))
            {
                bool respondio = false;
                bool dejarSubir = false;
                decisiones.PreguntarSinPlata(r => { dejarSubir = r; respondio = true; });

                while (!respondio) yield return null;

                if (!dejarSubir)
                {
                    estado = EstadoPasajero.EsperandoEnAnden;
                    if (PasajeroSpawner.Instance != null) PasajeroSpawner.Instance.Despedir(this);
                    else Retirarse(transform.position, 1f);
                    yield break;
                }

                viajaGratis = true;

                puertaCerrada = ProcesoPartida.Instance != null && ProcesoPartida.Instance.PuertaCerrada(ascensorIndex);
                if (puertaCerrada || !ascensorManager.HayEspacioEn(ascensorIndex))
                {
                    estado = EstadoPasajero.EsperandoEnAnden;
                    yield break;
                }
            }
        }

        // Se anota en la cabina ANTES de caminar hacia ella, así el contador de pasajeros
        // sube al instante y no cuando termina la animación.
        puertaCerrada = ProcesoPartida.Instance != null && ProcesoPartida.Instance.PuertaCerrada(ascensorIndex);
        if (puertaCerrada || !ascensorManager.IntentarSubirPasajero(ascensorIndex, this))
        {
            estado = EstadoPasajero.EsperandoEnAnden;
            yield break;
        }
        anotadoEnCabina = true;

        float velocidadCaminar = velocidadFila > 0f ? velocidadFila : 1f;

        if (caminarAlEntrarYSalir) yield return StartCoroutine(CaminarDentroDeCabina(velocidadCaminar));
        else yield return StartCoroutine(PopYDesaparecer());

        anotadoEnCabina = false;

        estado = EstadoPasajero.DentroDelAscensor;

        if (EsRegreso)
        {
            if (BondadososManager.Instance != null)
                BondadososManager.Instance.AlSubirDeRegreso(this);
            datosRegreso = null;
        }
        else if (BondadososManager.Instance != null)
            BondadososManager.Instance.AlSubirPasajero(this);

        if (GameManager.Instance != null && GameManager.Instance.ResumenDia != null)
            GameManager.Instance.ResumenDia.RegistrarPasajeroTransportado();

        var asc = ascensorManager.ascensores[ascensorIndex];
        transform.SetParent(asc.ascensorTransform);

        if (asc.puntoInterior != null)
        {
            transform.position = asc.puntoInterior.position;
            transform.position += new Vector3(
                UnityEngine.Random.Range(-0.2f, 0.2f),
                UnityEngine.Random.Range(-0.1f, 0.1f),
                0
            );
        }

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = false;

        if (puntoEmoji != null)
        {
            var srHijo = puntoEmoji.GetComponent<SpriteRenderer>();
            if (srHijo != null) srHijo.enabled = false;
        }

        IniciarEmojisConstantes();
    }

    private IEnumerator PopYDesaparecer()
    {
        float timer = 0f;
        while (timer < duracionPop)
        {
            timer += Time.deltaTime;
            float t = timer / duracionPop;
            float escala = Mathf.Lerp(1.5f, 0f, t);
            transform.localScale = escalaOriginal * escala;
            yield return null;
        }
    }

    // Distancia (en X) entre el centro del pasajero y el de la cabina a la que recién se tocan.
    private float DistanciaDeContacto()
    {
        float medioCabina = 0.5f;
        var asc = ascensorManager.ascensores[ascensorIndex];
        if (asc.ascensorTransform != null)
        {
            var srCabina = asc.ascensorTransform.GetComponent<SpriteRenderer>();
            if (srCabina != null) medioCabina = srCabina.bounds.extents.x;
        }
        var sr = GetComponent<SpriteRenderer>();
        return medioCabina + (sr != null ? sr.bounds.extents.x : 0f);
    }

    // Camina por delante de todo (rejas incluidas) hasta tocar la cabina; desde ahí pasa por detrás
    // de ella, como si entrara, llega al centro y se desvanece.
    private IEnumerator CaminarDentroDeCabina(float velocidad)
    {
        var asc = ascensorManager.ascensores[ascensorIndex];
        Vector3 puerta = transform.position;
        if (asc.ascensorTransform != null) puerta.x = asc.ascensorTransform.position.x;

        float contacto = DistanciaDeContacto();
        bool adentro = false;
        MirarHacia(puerta.x - transform.position.x);

        while (true)
        {
            if (!adentro && Mathf.Abs(transform.position.x - puerta.x) <= contacto)
            {
                PonerDetrasDeCabina();
                adentro = true;
            }
            if ((transform.position - puerta).sqrMagnitude <= 0.000001f) break;

            transform.position = Vector3.MoveTowards(transform.position, puerta, velocidad * Time.deltaTime);
            yield return null;
        }

        float t = 0f;
        while (t < duracionFundido)
        {
            t += Time.deltaTime;
            CambiarAlfa(1f - Mathf.Clamp01(t / duracionFundido));
            yield return null;
        }
        CambiarAlfa(0f);
    }

    // Aparece detrás de la cabina y camina hacia la salida hasta asomarse por el costado.
    private IEnumerator SalirDeCabina(Vector3 puerta, Vector3 salida, float velocidad)
    {
        PonerDetrasDeCabina();
        CambiarAlfa(0f);

        float distanciaParaSalir = DistanciaDeContacto();

        float t = 0f;
        while (true)
        {
            t += Time.deltaTime;
            CambiarAlfa(Mathf.Clamp01(t / Mathf.Max(0.01f, duracionFundido)));
            transform.position = Vector3.MoveTowards(transform.position, salida, velocidad * Time.deltaTime);

            bool yaSalio = Mathf.Abs(transform.position.x - puerta.x) >= distanciaParaSalir;
            bool llego = (transform.position - salida).sqrMagnitude < 0.000001f;
            if ((yaSalio && t >= duracionFundido) || llego) break;
            yield return null;
        }

        PonerDelanteDeCabina();
    }

    private void PonerDetrasDeCabina()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null || string.IsNullOrEmpty(capaDetrasDeCabina)) return;

        sr.sortingLayerName = capaDetrasDeCabina;
        sr.sortingOrder = ordenDetrasDeCabina;

        if (puntoEmoji != null)
        {
            var srHijo = puntoEmoji.GetComponent<SpriteRenderer>();
            if (srHijo != null) srHijo.enabled = false;
        }
    }

    private void PonerDelanteDeCabina()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;
        CambiarAlfa(1f);
        AplicarCapaNormal();

        if (puntoEmoji != null)
        {
            var srHijo = puntoEmoji.GetComponent<SpriteRenderer>();
            if (srHijo != null) srHijo.enabled = true;
        }
    }

    private void AplicarCapaNormal()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null || string.IsNullOrEmpty(capaNormal)) return;
        sr.sortingLayerName = capaNormal;
        sr.sortingOrder = ordenNormal;
    }

    private void CambiarAlfa(float alfa)
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;
        var c = sr.color;
        c.a = alfa;
        sr.color = c;
    }

    private IEnumerator EfectoPop()
    {
        float timer = 0f;
        while (timer < duracionPop)
        {
            timer += Time.deltaTime;
            float t = timer / duracionPop;
            float escala = Mathf.Sin(t * Mathf.PI) * 1.2f;
            transform.localScale = escalaOriginal * escala;
            yield return null;
        }
        transform.localScale = escalaOriginal;
    }

    public void BajarDelAscensor(Vector3 posicionSalida, Vector3 puerta, bool estacionAbajo, float retraso = 0f)
    {
        if (estado != EstadoPasajero.DentroDelAscensor) return;

        DetenerEmojisConstantes();

        estado = EstadoPasajero.Bajando;

        StartCoroutine(SecuenciaBajada(posicionSalida, puerta, estacionAbajo, retraso));
    }

    private IEnumerator SecuenciaBajada(Vector3 posicionSalida, Vector3 puerta, bool estacionAbajo, float retraso)
    {
        if (retraso > 0f)
            yield return new WaitForSeconds(retraso);

        Transform padre = spawnPadre;
        float velocidad = 1f;
        Vector3 escalaLlegada = escalaOriginal;
        if (PasajeroSpawner.Instance != null &&
            PasajeroSpawner.Instance.DatosDeLlegada(ascensorIndex, estacionAbajo, out var p, out var escala, out var vel))
        {
            padre = p;
            escalaLlegada = Vector3.one * escala;
            velocidad = vel;
            puerta.y = p.position.y;
            posicionSalida.y = p.position.y;
        }

        transform.SetParent(padre, true);
        puerta.z = transform.position.z;
        posicionSalida.z = transform.position.z;
        transform.position = puerta;
        escalaOriginal = escalaLlegada;
        transform.localScale = caminarAlEntrarYSalir ? escalaOriginal : Vector3.zero;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = true;

        if (puntoEmoji != null)
        {
            var srHijo = puntoEmoji.GetComponent<SpriteRenderer>();
            if (srHijo != null) srHijo.enabled = true;
        }

        MirarHacia(posicionSalida.x - puerta.x);

        if (caminarAlEntrarYSalir) yield return StartCoroutine(SalirDeCabina(puerta, posicionSalida, velocidad));
        else yield return StartCoroutine(EfectoPop());

        if (GameManager.Instance != null)
            GameManager.Instance.PasajeroCompleto();

        if (!pagoPorAdelantado)
        {
            int pago = CalcularPago();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SumarDinero(pago);
                Debug.Log($"💰 Pasajero pagó ${pago} (Emoción: {emocionActual})");
            }
            MostrarPago(pago);
        }
        pagoPorAdelantado = false;

        MostrarEmoji();

        if (EsBondadoso && BondadososManager.Instance != null)
        {
            var datos = datosBondadoso;
            yield return StartCoroutine(BondadososManager.Instance.Encuentro(this, datos));

            if (datos.vuelve && PasajeroSpawner.Instance != null)
            {
                var rolRegreso = estacionAbajo ? RolPasajero.SubeEnInicio : RolPasajero.SubeEnFinal;
                if (PasajeroSpawner.Instance.VolverAHacerFila(this, rolRegreso))
                {
                    datosBondadoso = null;
                    datosRegreso = datos;
                    viajaGratis = false;
                    yaSePreguntoSiTienePlata = true;
                    rol = rolRegreso;
                    timerEmojiEspera = 0f;
                    estado = EstadoPasajero.EsperandoEnAnden;
                    yield break;
                }
            }
        }

        MirarHacia(posicionSalida.x - transform.position.x);
        while ((transform.position - posicionSalida).sqrMagnitude > 0.000001f)
        {
            transform.position = Vector3.MoveTowards(transform.position, posicionSalida, velocidad * Time.deltaTime);
            yield return null;
        }

        estado = EstadoPasajero.Terminado;
        OnPasajeroTerminado?.Invoke(this);
        Destroy(gameObject);
    }

    [Header("=== PAGO ===")]
    public Color colorPago = new Color(0.4f, 1f, 0.4f);
    public Color colorSinPago = new Color(1f, 0.4f, 0.4f);

    private void MostrarPago(int pago)
    {
        float alto = 1f;
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null) alto = sr.bounds.size.y;

        Vector3 cabeza = transform.position + Vector3.up * (alto * 0.6f);

        if (viajaGratis) TextoFlotante.Mostrar("Gratis", cabeza, colorPago, alto);
        else if (pago > 0) TextoFlotante.Mostrar($"+${pago}", cabeza, colorPago, alto);
        else TextoFlotante.Mostrar("$0", cabeza, colorSinPago, alto);
    }

    public int CalcularPago()
    {
        RefrescarEmocionPorPopularidad();

        if (viajaGratis) return 0;

        int pagoBase = 10;
        if (GameManager.Instance != null && GameManager.Instance.GameData != null)
            pagoBase = GameManager.Instance.GameData.pagoPorPasajero;

        switch (emocionActual)
        {
            case EmocionPasajero.Feliz:
                return UnityEngine.Random.value > 0.5f ? pagoBase * 2 : pagoBase;

            case EmocionPasajero.Neutro:
                return pagoBase;

            case EmocionPasajero.Enojado:
                return UnityEngine.Random.value > 0.5f ? 0 : pagoBase / 2;

            default:
                return pagoBase;
        }
    }

    private void RefrescarEmocionPorPopularidad()
    {
        if (EsBondadoso)
        {
            felicidad = 100f;
            emocionActual = EmocionPasajero.Feliz;
            return;
        }

        if (GameManager.Instance == null) return;

        float popularidad = GameManager.Instance.GameData.contadorPopularidad;
        felicidad = Mathf.Clamp(popularidad + sesgoFelicidad, 0f, 100f);

        if (felicidad >= 70f) emocionActual = EmocionPasajero.Feliz;
        else if (felicidad <= 30f) emocionActual = EmocionPasajero.Enojado;
        else emocionActual = EmocionPasajero.Neutro;
    }

    public void ModificarFelicidad(float cantidad)
    {
        felicidad = Mathf.Clamp(felicidad + cantidad, 0, 100);
        ActualizarEmocion();
    }

    private void ActualizarEmocion()
    {
        EmocionPasajero anterior = emocionActual;

        if (felicidad >= 70) emocionActual = EmocionPasajero.Feliz;
        else if (felicidad <= 30) emocionActual = EmocionPasajero.Enojado;
        else emocionActual = EmocionPasajero.Neutro;

        if (anterior != emocionActual && inicializado && estado == EstadoPasajero.DentroDelAscensor)
        {
            MostrarEmoji();
        }
    }

    private void MostrarEmoji()
    {
        RefrescarEmocionPorPopularidad();

        GameObject prefabEmoji = emocionActual switch
        {
            EmocionPasajero.Feliz => emojiFelizPrefab,
            EmocionPasajero.Enojado => emojiEnojadoPrefab,
            _ => null
        };

        if (prefabEmoji == null) return;

        Vector3 posicionEmoji = puntoEmoji != null ? puntoEmoji.position : transform.position + Vector3.up * 0.5f;

        GameObject emoji = Instantiate(prefabEmoji, posicionEmoji, Quaternion.identity);
        emoji.transform.SetParent(null);

        emoji.transform.localScale = escalaEmoji;

        FloatingEmoji floatScript = emoji.GetComponent<FloatingEmoji>();
        if (floatScript == null)
            floatScript = emoji.AddComponent<FloatingEmoji>();

        floatScript.Inicializar(0.5f, 1.5f, escalaEmoji);
    }

    private void IniciarEmojisConstantes()
    {
        if (corrutinaEmojisConstantes != null)
            StopCoroutine(corrutinaEmojisConstantes);

        corrutinaEmojisConstantes = StartCoroutine(LoopEmojisConstantes());
    }

    private void DetenerEmojisConstantes()
    {
        if (corrutinaEmojisConstantes != null)
        {
            StopCoroutine(corrutinaEmojisConstantes);
            corrutinaEmojisConstantes = null;
        }
    }

    private IEnumerator LoopEmojisConstantes()
    {
        while (estado == EstadoPasajero.DentroDelAscensor)
        {
            float espera = UnityEngine.Random.Range(intervaloEmojiMin, intervaloEmojiMax);
            yield return new WaitForSeconds(espera);

            if (estado != EstadoPasajero.DentroDelAscensor) yield break;

            MostrarEmoji();
        }
    }
}