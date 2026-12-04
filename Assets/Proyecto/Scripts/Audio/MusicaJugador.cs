using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

// Música que pone el propio jugador: lee canciones de una carpeta y las toca al azar durante el gameplay.
// No hay que ponerlo en ninguna escena; se crea solo al entrar a una escena que no sea el menú.
// - Empieza con fade in al iniciar el gameplay.
// - Se apaga con fade out al perder (junto con el resto del audio) y al volver al menú.
// - Usa el slider de volumen de música de Opciones.
// - Las canciones nuevas que se copien a la carpeta entran en la próxima canción, sin reiniciar el juego.
public class MusicaJugador : MonoBehaviour
{
    public const string EscenaMenu = "Menu inicio";
    private const float DuracionFadeIn = 3f;
    private const float DuracionFadeOut = 2f;
    private const float VolumenBase = 0.7f;
    private const float EsperaSinCanciones = 5f;

    private static readonly string[] Extensiones = { ".mp3", ".ogg", ".wav" };

    public static string Carpeta => Path.Combine(Application.persistentDataPath, "Musica");

    private static MusicaJugador instancia;

    private AudioSource fuente;
    private float fade;
    private bool apagando;
    private bool cargando;
    private float proximoIntento;
    private string ultima;
    private readonly HashSet<string> fallidas = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        instancia = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Registrar()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // En el navegador el jugador no tiene una carpeta donde poner canciones: no se usa.
#else
        CrearCarpeta();
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
#endif
    }

    public static void CrearCarpeta()
    {
        try { Directory.CreateDirectory(Carpeta); }
        catch (System.Exception e) { Debug.LogWarning($"No se pudo crear la carpeta de música: {e.Message}"); }
    }

    public static void AbrirCarpeta()
    {
        CrearCarpeta();
        Application.OpenURL(new System.Uri(Carpeta).AbsoluteUri);
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (modo != LoadSceneMode.Single) return;

        if (escena.name == EscenaMenu)
        {
            if (instancia != null) instancia.Apagar();
            return;
        }

        if (instancia == null && !PantallaFueraDeServicio.Mostrando)
        {
            var go = new GameObject("MusicaJugador");
            DontDestroyOnLoad(go);
            instancia = go.AddComponent<MusicaJugador>();
        }
    }

    private void Awake()
    {
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.loop = false;
        fuente.ignoreListenerPause = true;
        fuente.volume = 0f;
    }

    private void OnDestroy()
    {
        if (instancia == this) instancia = null;
        LiberarClip();
    }

    private void Apagar()
    {
        if (apagando) return;
        apagando = true;
        if (instancia == this) instancia = null;
    }

    private void Update()
    {
        if (!apagando && PantallaFueraDeServicio.Mostrando) Apagar();

        float dt = Time.unscaledDeltaTime;
        if (apagando)
        {
            fade = Mathf.MoveTowards(fade, 0f, dt / DuracionFadeOut);
            if (fade <= 0f) { Destroy(gameObject); return; }
        }
        else if (fuente.isPlaying)
        {
            fade = Mathf.MoveTowards(fade, 1f, dt / DuracionFadeIn);
        }

        fuente.volume = VolumenBase * Configuracion.VolumenMusica * fade;

        if (!apagando && !cargando && !fuente.isPlaying && Time.unscaledTime >= proximoIntento)
            StartCoroutine(SiguienteCancion());
    }

    private IEnumerator SiguienteCancion()
    {
        cargando = true;

        var canciones = ListarCanciones();
        if (canciones.Count == 0)
        {
            proximoIntento = Time.unscaledTime + EsperaSinCanciones;
            cargando = false;
            yield break;
        }

        if (canciones.Count > 1) canciones.Remove(ultima);
        string ruta = canciones[Random.Range(0, canciones.Count)];
        ultima = ruta;

        using (var pedido = UnityWebRequestMultimedia.GetAudioClip(new System.Uri(ruta).AbsoluteUri, TipoDeAudio(ruta)))
        {
            // Se guarda comprimida en memoria y se descomprime al tocarla, así una canción larga no pesa tanto.
            ((DownloadHandlerAudioClip)pedido.downloadHandler).compressed = true;
            yield return pedido.SendWebRequest();

            AudioClip clip = null;
            if (pedido.result == UnityWebRequest.Result.Success)
                clip = DownloadHandlerAudioClip.GetContent(pedido);

            if (clip == null || clip.length <= 0f)
            {
                Debug.LogWarning($"No se pudo leer la canción \"{Path.GetFileName(ruta)}\": {pedido.error}. Se salta.");
                fallidas.Add(ruta);
                if (clip != null) Destroy(clip);
                proximoIntento = Time.unscaledTime + 0.5f;
                cargando = false;
                yield break;
            }

            if (apagando)
            {
                Destroy(clip);
                cargando = false;
                yield break;
            }

            LiberarClip();
            clip.name = Path.GetFileNameWithoutExtension(ruta);
            fuente.clip = clip;
            fuente.Play();
            Debug.Log($"Música del jugador: {clip.name}");
        }

        cargando = false;
    }

    private List<string> ListarCanciones()
    {
        var lista = new List<string>();
        try
        {
            if (!Directory.Exists(Carpeta)) return lista;
            foreach (var archivo in Directory.GetFiles(Carpeta))
            {
                string ext = Path.GetExtension(archivo).ToLowerInvariant();
                if (System.Array.IndexOf(Extensiones, ext) >= 0 && !fallidas.Contains(archivo))
                    lista.Add(archivo);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"No se pudo leer la carpeta de música: {e.Message}");
        }
        return lista;
    }

    private static AudioType TipoDeAudio(string ruta)
    {
        switch (Path.GetExtension(ruta).ToLowerInvariant())
        {
            case ".mp3": return AudioType.MPEG;
            case ".ogg": return AudioType.OGGVORBIS;
            case ".wav": return AudioType.WAV;
            default: return AudioType.UNKNOWN;
        }
    }

    private void LiberarClip()
    {
        if (fuente != null && fuente.clip != null)
        {
            var viejo = fuente.clip;
            fuente.Stop();
            fuente.clip = null;
            Destroy(viejo);
        }
    }
}
