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

        Agregar(lineas, ComentarioGanancia(data, resumen));
        Agregar(lineas, ComentarioGente(resumen));
        Agregar(lineas, ComentarioDinero(data));
        return lineas;
    }

    public static float margenParecido = 0.2f;

    private static string ComentarioGanancia(GameData data, ResumenDiaData resumen)
    {
        if (resumen == null) return null;

        if (data.diaActual <= 1)
            return Elegir(
                "Mi primer día a cargo. No estuvo tan mal.",
                "Primer día listo. Papá hacía que pareciera fácil.");

        int hoy = resumen.DineroGanado;
        int ayer = resumen.dineroGanadoAyer;
        int etapa = Mathf.Clamp(data.Semana - 1, 0, 2);

        bool mejor = hoy > ayer * (1f + margenParecido) && hoy > 0;
        bool peor = hoy <= 0 || hoy < ayer * (1f - margenParecido);

        if (mejor)
            switch (etapa)
            {
                case 0: return Elegir(
                    "¡Hoy me fue mejor que ayer! Creo que le estoy agarrando la mano.",
                    "Subió más gente que ayer. Papá estaría contento.");
                case 1: return Elegir(
                    "Hoy fue un buen día. Ojalá se repita.",
                    "Más que ayer. Me sirve para respirar un poco.");
                default: return Elegir(
                    "Hoy me fue mejor, pero no sé cuánto va a durar.",
                    "Un buen día. Ya casi no me acordaba de cómo era eso.");
            }

        if (peor)
            switch (etapa)
            {
                case 0: return Elegir(
                    "Hoy gané menos que ayer. Mañana será mejor.",
                    "Un día flojo, pero recién estoy empezando.");
                case 1: return Elegir(
                    "Menos que ayer... no puedo seguir así.",
                    "Cada vez deja menos el ascensor. Algo tengo que hacer.");
                default: return Elegir(
                    "Otra vez menos que ayer. Ya ni me sorprende.",
                    "Papá... ¿cómo lo aguantaste tantos años?");
            }

        switch (etapa)
        {
            case 0: return Elegir(
                "Un día parecido a ayer. Poco a poco.",
                "Ni mejor ni peor que ayer. Vamos bien.");
            case 1: return Elegir(
                "Igual que ayer. No sé si eso es bueno.",
                "Otro día más, igual que el anterior.");
            default: return Elegir(
                "Lo mismo de siempre. Subir, bajar, cobrar.",
                "Un día igual a todos. Estoy cansado.");
        }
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
