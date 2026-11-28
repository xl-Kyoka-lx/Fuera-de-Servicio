using UnityEngine;

[CreateAssetMenu(fileName = "ResumenDiaData", menuName = "Ascensor/Resumen Día")]
public class ResumenDiaData : ScriptableObject
{
    [Header("=== SNAPSHOT DEL INICIO ===")]
    public int dineroInicioDia;
    public float limpiezaInicioDia;
    public float poleaInicioDia;

    [Header("=== CONTADORES DEL DÍA ===")]
    public int eventosOcurridos;
    public int pasajerosTotalesTransportados;

    [Header("=== EVENTOS CAUSADOS POR LA GENTE ===")]
    [Tooltip("Basura + polea trabada de hoy")]
    public int eventosDeLaGente;
    public int poleasTrabadas;
    [Tooltip("Eventos de la gente del día anterior, para saber si ensucian más que antes")]
    public int eventosDeLaGenteAyer;

    [Tooltip("Dinero ganado el día anterior, para que el protagonista compare cómo le fue hoy")]
    public int dineroGanadoAyer;
    [Tooltip("Día de la partida en que se inició este resumen")]
    public int diaIniciado;

    [Header("=== SNAPSHOT DEL FINAL ===")]
    public int dineroFinDia;

    [Header("=== PROPIEDADES CALCULADAS ===")]
    public int DineroGanado => dineroFinDia - dineroInicioDia;
    public int PasajerosTransportados => pasajerosTotalesTransportados;

    public void IniciarDia(int dineroActual, float limpieza, float polea, int dia)
    {
        bool diaNuevo = dia != diaIniciado;
        if (diaNuevo)
        {
            dineroGanadoAyer = DineroGanado;
            eventosDeLaGenteAyer = eventosDeLaGente;
        }
        diaIniciado = dia;

        dineroInicioDia = dineroActual;
        limpiezaInicioDia = limpieza;
        poleaInicioDia = polea;

        eventosOcurridos = 0;
        pasajerosTotalesTransportados = 0;

        eventosDeLaGente = 0;
        poleasTrabadas = 0;

        dineroFinDia = dineroActual;

        Debug.Log($"📊 Resumen del día iniciado. Dinero inicial: ${dineroInicioDia}");
    }

    public void TerminarDia(int dineroActual)
    {
        dineroFinDia = dineroActual;

        Debug.Log($"📊 Resumen cerrado. Dinero: ${dineroInicioDia} → ${dineroFinDia}. Ganancia: ${DineroGanado}");
    }

    public void RegistrarEvento() { eventosOcurridos++; }
    public void RegistrarEventoDeLaGente(bool esPolea)
    {
        eventosDeLaGente++;
        if (esPolea) poleasTrabadas++;
    }
    public void RegistrarPasajeroTransportado() { pasajerosTotalesTransportados++; }

    public void Resetear()
    {
        dineroInicioDia = 0;
        limpiezaInicioDia = 100;
        poleaInicioDia = 100;

        eventosOcurridos = 0;
        pasajerosTotalesTransportados = 0;

        eventosDeLaGente = 0;
        poleasTrabadas = 0;
        eventosDeLaGenteAyer = 0;
        dineroGanadoAyer = 0;
        diaIniciado = 0;

        dineroFinDia = 0;

        Debug.Log("📊 Resumen reseteado");
    }
}