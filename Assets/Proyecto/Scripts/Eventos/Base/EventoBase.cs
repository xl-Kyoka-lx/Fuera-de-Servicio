using UnityEngine;
using System;

public abstract class EventoBase : MonoBehaviour
{
    public event Action OnTerminado;

 
    public float duracionMaxima = 10f;

    protected float timer = 0f;
    protected bool terminado = false;

    protected virtual bool CausadoPorLaGente => false;

    protected virtual void Start() { }

    protected virtual void Update()
    {
        
    }


    protected void Terminar()
    {
        if (terminado) return;
        terminado = true;
        if (GameManager.Instance != null && GameManager.Instance.ResumenDia != null)
        {
            GameManager.Instance.ResumenDia.RegistrarEvento();
            if (CausadoPorLaGente)
                GameManager.Instance.ResumenDia.RegistrarEventoDeLaGente(this is EventoPoleaTrabada);
        }

        OnTerminado?.Invoke();

        Destroy(gameObject);
    }
}