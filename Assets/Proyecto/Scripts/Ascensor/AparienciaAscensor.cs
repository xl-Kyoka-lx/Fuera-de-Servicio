using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "AparienciaAscensor", menuName = "Ascensor/Apariencia")]
public class AparienciaAscensor : ScriptableObject
{
    [Serializable]
    public class Estado
    {
        public string nombre;
        [Tooltip("Dibujo de la cabina en este estado. Vacío = se usa el dibujo que tiene la cabina en la escena")]
        public Sprite sprite;
        [Tooltip("Color que se multiplica sobre el dibujo. Blanco = sin cambio")]
        public Color tinte = Color.white;
    }

    [Tooltip("Aspectos de una cabina, de más limpio a más sucio. El primero es el normal")]
    public List<Estado> estados = new List<Estado>();

    [Tooltip("Cada vez que la limpieza baja de uno de estos valores, UNA cabina empeora un estado. " +
             "La primera se sortea y después se van turnando")]
    public List<float> umbrales = new List<float> { 60f, 30f };

    private static AparienciaAscensor instancia;
    private static int cabinaSorteada = -1;

    public static AparienciaAscensor Instancia
    {
        get
        {
            if (instancia == null) instancia = Resources.Load<AparienciaAscensor>("AparienciaAscensor");
            return instancia;
        }
    }

    public Estado EstadoDeCabina(int numeroCabina, float limpieza)
    {
        if (estados.Count == 0) return null;

        int pasos = 0;
        foreach (float u in umbrales)
            if (limpieza < u) pasos++;

        if (pasos == 0)
        {
            cabinaSorteada = -1;
            return estados[0];
        }

        if (cabinaSorteada < 0) cabinaSorteada = UnityEngine.Random.Range(0, 2);

        int nivel = numeroCabina == cabinaSorteada ? (pasos + 1) / 2 : pasos / 2;
        return estados[Mathf.Clamp(nivel, 0, estados.Count - 1)];
    }
}
