using System.Collections.Generic;
using UnityEngine;

public static class ComentariosNoche
{
    public const string Hablante = "Tú";

    public static int eventosParaMucho = 3;

    public static List<LineaDialogo> Lineas(GameData data, ResumenDiaData resumen)
    {
        var lineas = new List<LineaDialogo>();
        if (data == null) return lineas;

        Agregar(lineas, ComentarioGente(resumen));
        Agregar(lineas, ComentarioDinero(data));
        return lineas;
    }

    private static string ComentarioGente(ResumenDiaData resumen)
    {
        if (resumen == null) return null;

        int hoy = resumen.eventosDeLaGente;
        int ayer = resumen.eventosDeLaGenteAyer;

        if (hoy == 0)
            return Elegir(
                "Hoy nadie ensució la cabina. Así da gusto trabajar.",
                "Un día tranquilo. Ojalá la gente fuera siempre así de cuidadosa.");

        if (ayer > 0 && hoy > ayer)
            return Elegir(
                "La gente últimamente ensucia más. Antes no era así.",
                "Cada día hay más basura. No es como al inicio.");

        if (hoy >= eventosParaMucho)
            return Elegir(
                "Me gustaría que la gente fuera más consciente. Este ascensor es de todos.",
                "Colillas, latas, cosas en la polea... ¿tanto cuesta usar un basurero?");

        if (resumen.poleasTrabadas > 0)
            return Elegir(
                "Otra vez algo trabado en la polea. ¿Quién tira cosas a los rieles?",
                "Alguien tiró basura desde la calle y trabó la polea. Seguro ni se dio cuenta.");

        return Elegir(
            "Un poco de basura, como siempre. Nada que no se pueda limpiar.",
            "Algunos siguen dejando sus cosas tiradas. Papá decía que con el tiempo aprenden.");
    }

    private static string ComentarioDinero(GameData data)
    {
        int neto = Economia.Calcular(data).Neto;
        int dinero = data.dineroTotal;

        if (neto <= 0)
            return data.diaActual == 1 ? null : Elegir(
                "Los pasajeros no dejan mucho, pero con la ayuda de la municipalidad se puede.",
                "El ascensor no da mucho, pero entre la gente y la municipalidad, se mantiene.");

        if (dinero < neto)
            return Elegir(
                "No sé si me va a alcanzar...",
                "Papá... ¿qué hacías cuando no alcanzaba?");

        if (dinero < neto * 2)
            return Elegir(
                "Está algo más complicado ahora. No es como al inicio.",
                "Cada vez cuesta más llegar a fin de día.");

        return Elegir(
            "Por ahora alcanza. Hay que cuidar cada peso.",
            "Alcanza, pero no sé por cuánto tiempo.");
    }

    private static string Elegir(params string[] opciones)
    {
        return opciones[Random.Range(0, opciones.Length)];
    }

    private static void Agregar(List<LineaDialogo> lineas, string texto)
    {
        if (string.IsNullOrEmpty(texto)) return;
        lineas.Add(new LineaDialogo { hablante = Hablante, texto = texto, imagen = "" });
    }
}
