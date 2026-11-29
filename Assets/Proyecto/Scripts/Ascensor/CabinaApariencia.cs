using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class CabinaApariencia : MonoBehaviour
{
    [Tooltip("0 o 1. Tiene que ser el mismo para la misma cabina en la escena del día y en la de la noche")]
    public int numeroCabina;

    private SpriteRenderer sr;
    private Sprite spriteOriginal;
    private Color colorOriginal;

    private AscensorManager.AscensorData cabina;
    private bool aplicadoAlguna;
    private AparienciaAscensor.Estado estadoAplicado;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        spriteOriginal = sr.sprite;
        colorOriginal = sr.color;
    }

    private void Start()
    {
        var manager = FindAnyObjectByType<AscensorManager>();
        if (manager == null) return;

        foreach (var a in manager.ascensores)
        {
            if (a != null && a.ascensorTransform == transform)
            {
                cabina = a;
                break;
            }
        }
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.GameData == null) return;

        var config = AparienciaAscensor.Instancia;
        var estado = config != null ? config.EstadoDeCabina(numeroCabina, gm.GameData.contadorLimpieza) : null;

        if (aplicadoAlguna && estado == estadoAplicado) return;
        if (aplicadoAlguna && !EstaAbajo()) return;

        Aplicar(estado);
    }

    private bool EstaAbajo()
    {
        return cabina == null || (cabina.estaAbajo && !cabina.enMovimiento);
    }

    private void Aplicar(AparienciaAscensor.Estado estado)
    {
        aplicadoAlguna = true;
        estadoAplicado = estado;

        if (estado == null)
        {
            sr.sprite = spriteOriginal;
            sr.color = colorOriginal;
            return;
        }

        sr.sprite = estado.sprite != null ? estado.sprite : spriteOriginal;
        sr.color = colorOriginal * estado.tinte;
    }
}
