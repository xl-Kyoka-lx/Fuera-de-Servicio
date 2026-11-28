using UnityEngine;
using UnityEngine.InputSystem;

public class AmbienteGente : MonoBehaviour
{
    private AudioSource fuente;
    private float esperaProxima = -1f;
    private float inactivo;
    private bool yaSonoPorInactividad;

    private void Awake()
    {
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
    }

    private void Update()
    {
        var b = Sonidos.Biblioteca;
        if (b == null || PantallaFueraDeServicio.Mostrando) return;

        if (fuente.isPlaying) fuente.volume = b.volumenGente * Configuracion.VolumenAmbiente;

        if (PausaJuego.Pausado) return;

        if (esperaProxima < 0f) esperaProxima = ProximaEspera(b);

        if (HuboInput())
        {
            inactivo = 0f;
            yaSonoPorInactividad = false;
        }
        else
        {
            inactivo += Time.deltaTime;
        }

        if (fuente.isPlaying) return;

        esperaProxima -= Time.deltaTime;

        bool porInactividad = !yaSonoPorInactividad
                              && b.segundosInactivoParaGente > 0f
                              && inactivo >= b.segundosInactivoParaGente;

        if (esperaProxima <= 0f || porInactividad)
        {
            if (porInactividad) yaSonoPorInactividad = true;
            Sonar(b);
            esperaProxima = ProximaEspera(b);
        }
    }

    private static float ProximaEspera(BibliotecaSonidos b)
    {
        return Random.Range(b.intervaloGenteMin, Mathf.Max(b.intervaloGenteMin, b.intervaloGenteMax));
    }

    private static bool HuboInput()
    {
        var teclado = Keyboard.current;
        if (teclado != null && teclado.anyKey.isPressed) return true;

        var mouse = Mouse.current;
        if (mouse == null) return false;
        return mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.delta.ReadValue().sqrMagnitude > 0.01f;
    }

    private void Sonar(BibliotecaSonidos b)
    {
        float popularidad = GameManager.Instance != null ? GameManager.Instance.GameData.contadorPopularidad : 50f;

        AudioClip[] grupo;
        string texto;
        if (popularidad >= b.popularidadFeliz) { grupo = b.genteFeliz; texto = "*gente conversando contenta*"; }
        else if (popularidad <= b.popularidadEnojada) { grupo = b.genteEnojada; texto = "*gente reclamando*"; }
        else { grupo = b.genteNormal; texto = "*murmullo de gente*"; }

        if (grupo == null || grupo.Length == 0) return;
        AudioClip clip = grupo[Random.Range(0, grupo.Length)];
        if (clip == null) return;

        float pan = Random.Range(-0.6f, 0.6f);
        fuente.panStereo = pan;
        fuente.clip = clip;
        fuente.volume = b.volumenGente * Configuracion.VolumenAmbiente;
        fuente.Play();

        IndicadoresSonido.Mostrar(texto, IndicadoresSonido.LadoDesdePan(pan), true, 4f);
    }
}
