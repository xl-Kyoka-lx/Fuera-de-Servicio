using UnityEngine;

// Va en el objeto del fondo (el que tiene el SpriteRenderer del cielo).
// Pone encima una copia con la imagen de atardecer y la hace aparecer poco a poco según la hora del reloj.
[RequireComponent(typeof(SpriteRenderer))]
public class FondoSegunHora : MonoBehaviour
{
    [Tooltip("Imagen de atardecer. Debe tener el mismo tamaño y Pixels Per Unit que la del fondo actual")]
    public Sprite spriteAtardecer;

    [Tooltip("Hora del juego en que empieza a aparecer el atardecer")]
    public float horaInicioAtardecer = 17f;

    [Tooltip("Cuántas horas del juego tarda en aparecer del todo (0 = cambio de golpe)")]
    public float horasTransicion = 1f;

    [Tooltip("Si se deja vacío, se busca solo en la escena")]
    public ClockManager reloj;

    private SpriteRenderer capaAtardecer;

    private void Start()
    {
        if (reloj == null) reloj = FindFirstObjectByType<ClockManager>();
        if (spriteAtardecer == null) return;

        var fondo = GetComponent<SpriteRenderer>();
        var go = new GameObject("Atardecer");
        go.transform.SetParent(transform, false);

        capaAtardecer = go.AddComponent<SpriteRenderer>();
        capaAtardecer.sprite = spriteAtardecer;
        capaAtardecer.sortingLayerID = fondo.sortingLayerID;
        capaAtardecer.sortingOrder = fondo.sortingOrder + 1;
        capaAtardecer.flipX = fondo.flipX;
        capaAtardecer.flipY = fondo.flipY;
        capaAtardecer.sharedMaterial = fondo.sharedMaterial;

        Actualizar();
    }

    private void Update() => Actualizar();

    private void Actualizar()
    {
        if (capaAtardecer == null || reloj == null) return;

        float hora = reloj.HoraDecimal;
        float t = horasTransicion <= 0f
            ? (hora >= horaInicioAtardecer ? 1f : 0f)
            : Mathf.Clamp01((hora - horaInicioAtardecer) / horasTransicion);

        var c = capaAtardecer.color;
        c.a = t;
        capaAtardecer.color = c;
        capaAtardecer.enabled = t > 0f;
    }
}
