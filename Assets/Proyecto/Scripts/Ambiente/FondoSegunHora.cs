using UnityEngine;

// Va en el objeto del fondo (el que tiene el SpriteRenderer del cielo).
// Pone encima copias con el atardecer y la noche, y las hace aparecer poco a poco según la hora del reloj:
// día → atardecer → noche. Si una etapa no tiene imagen, se salta.
[RequireComponent(typeof(SpriteRenderer))]
public class FondoSegunHora : MonoBehaviour
{
    [Header("Atardecer")]
    [Tooltip("Imagen de atardecer. Debe tener el mismo tamaño y Pixels Per Unit que la del fondo actual")]
    public Sprite spriteAtardecer;

    [Tooltip("Hora del juego en que empieza a aparecer el atardecer")]
    public float horaInicioAtardecer = 17f;

    [Tooltip("Cuántas horas del juego tarda en aparecer del todo (0 = cambio de golpe)")]
    public float horasTransicion = 1f;

    [Header("Noche")]
    [Tooltip("Imagen de noche. Debe tener el mismo tamaño y Pixels Per Unit que la del fondo actual. Vacío = no hay noche")]
    public Sprite spriteNoche;

    [Tooltip("Hora del juego en que empieza a aparecer la noche (después del atardecer)")]
    public float horaInicioNoche = 19.5f;

    [Tooltip("Cuántas horas del juego tarda en aparecer del todo (0 = cambio de golpe)")]
    public float horasTransicionNoche = 1f;

    [Header("Reloj")]
    [Tooltip("Si se deja vacío, se busca solo en la escena")]
    public ClockManager reloj;

    private SpriteRenderer capaAtardecer;
    private SpriteRenderer capaNoche;

    private void Start()
    {
        if (reloj == null) reloj = FindAnyObjectByType<ClockManager>();

        var fondo = GetComponent<SpriteRenderer>();
        capaAtardecer = CrearCapa("Atardecer", spriteAtardecer, fondo, 1);
        capaNoche = CrearCapa("Noche", spriteNoche, fondo, 2);

        Actualizar();
    }

    private SpriteRenderer CrearCapa(string nombre, Sprite sprite, SpriteRenderer fondo, int ordenExtra)
    {
        if (sprite == null) return null;

        var go = new GameObject(nombre);
        go.transform.SetParent(transform, false);

        var capa = go.AddComponent<SpriteRenderer>();
        capa.sprite = sprite;
        capa.sortingLayerID = fondo.sortingLayerID;
        capa.sortingOrder = fondo.sortingOrder + ordenExtra;
        capa.flipX = fondo.flipX;
        capa.flipY = fondo.flipY;
        capa.sharedMaterial = fondo.sharedMaterial;
        return capa;
    }

    private void Update() => Actualizar();

    private void Actualizar()
    {
        if (reloj == null) return;

        float hora = reloj.HoraDecimal;
        AplicarAlfa(capaAtardecer, Progreso(hora, horaInicioAtardecer, horasTransicion));
        AplicarAlfa(capaNoche, Progreso(hora, horaInicioNoche, horasTransicionNoche));
    }

    private static float Progreso(float hora, float inicio, float duracion)
    {
        if (duracion <= 0f) return hora >= inicio ? 1f : 0f;
        return Mathf.Clamp01((hora - inicio) / duracion);
    }

    private static void AplicarAlfa(SpriteRenderer capa, float t)
    {
        if (capa == null) return;
        var c = capa.color;
        c.a = t;
        capa.color = c;
        capa.enabled = t > 0f;
    }
}
