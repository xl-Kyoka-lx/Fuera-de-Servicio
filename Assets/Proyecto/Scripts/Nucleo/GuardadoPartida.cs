using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

public static class GuardadoPartida
{
    [Serializable]
    private class Partida
    {
        public int dineroTotal;
        public float contadorPopularidad;
        public float contadorLimpieza;
        public float contadorGrasa;
        public int horaActual;
        public int diaActual;
        public int semanaCobrosCalculada;
        public int cobroElectricidad;
        public int cobroDeudas;
        public int cobroMultas;
        public int dineroRecaudadoTotal;
        public float popularidadMinima;
        public int maxGanadoEnUnDia;
        public int maxPerdidoEnUnDia;
        public int ganadoHoy;
        public int perdidoHoy;
        public EstadoTienda estadoTienda;
        public List<string> bondadososVistos;
        public List<string> dialogosPasajerosVistos;
        public string resumenDia;
    }

    [Serializable]
    private class Archivo
    {
        public string datos;
        public string firma;
    }

    private static readonly byte[] ClaveFirma = Encoding.UTF8.GetBytes("FdS-ascensor-7c1e9a42-polea-b83f");

    private static string Firmar(string datos)
    {
        using (var hmac = new HMACSHA256(ClaveFirma))
            return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(datos)));
    }

    private static string Ruta => Path.Combine(Application.persistentDataPath, "partida.json");

    public static bool Existe => File.Exists(Ruta);

    public static void Guardar(GameData d, ResumenDiaData resumen)
    {
        if (d == null) return;

        var p = new Partida
        {
            dineroTotal = d.dineroTotal,
            contadorPopularidad = d.contadorPopularidad,
            contadorLimpieza = d.contadorLimpieza,
            contadorGrasa = d.contadorGrasa,
            horaActual = d.horaActual,
            diaActual = d.diaActual,
            semanaCobrosCalculada = d.semanaCobrosCalculada,
            cobroElectricidad = d.cobroElectricidad,
            cobroDeudas = d.cobroDeudas,
            cobroMultas = d.cobroMultas,
            dineroRecaudadoTotal = d.dineroRecaudadoTotal,
            popularidadMinima = d.popularidadMinima,
            maxGanadoEnUnDia = d.maxGanadoEnUnDia,
            maxPerdidoEnUnDia = d.maxPerdidoEnUnDia,
            ganadoHoy = d.ganadoHoy,
            perdidoHoy = d.perdidoHoy,
            estadoTienda = d.estadoTienda,
            bondadososVistos = d.bondadososVistos,
            dialogosPasajerosVistos = d.dialogosPasajerosVistos,
            resumenDia = resumen != null ? JsonUtility.ToJson(resumen) : null
        };

        try
        {
            string temporal = Ruta + ".tmp";
            string datos = JsonUtility.ToJson(p);
            var archivo = new Archivo { datos = datos, firma = Firmar(datos) };
            File.WriteAllText(temporal, JsonUtility.ToJson(archivo));
            if (File.Exists(Ruta)) File.Delete(Ruta);
            File.Move(temporal, Ruta);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Guardado] No se pudo guardar la partida: {e.Message}");
        }
    }

    public static bool Cargar(GameData d, ResumenDiaData resumen)
    {
        if (d == null || !Existe) return false;

        Partida p;
        try
        {
            var archivo = JsonUtility.FromJson<Archivo>(File.ReadAllText(Ruta));
            if (archivo == null || string.IsNullOrEmpty(archivo.datos) || archivo.firma != Firmar(archivo.datos))
            {
                Debug.LogWarning("[Guardado] La partida guardada fue modificada o está dañada, se empieza de cero.");
                return false;
            }
            p = JsonUtility.FromJson<Partida>(archivo.datos);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Guardado] La partida guardada está dañada, se empieza de cero: {e.Message}");
            return false;
        }
        if (p == null) return false;

        d.dineroTotal = p.dineroTotal;
        d.contadorPopularidad = Mathf.Clamp(p.contadorPopularidad, 0f, 100f);
        d.contadorLimpieza = Mathf.Clamp(p.contadorLimpieza, 0f, 100f);
        d.contadorGrasa = Mathf.Clamp(p.contadorGrasa, 0f, 100f);
        d.horaActual = p.horaActual;
        d.diaActual = Mathf.Max(1, p.diaActual);
        d.semanaCobrosCalculada = p.semanaCobrosCalculada;
        d.cobroElectricidad = p.cobroElectricidad;
        d.cobroDeudas = p.cobroDeudas;
        d.cobroMultas = p.cobroMultas;
        d.dineroRecaudadoTotal = p.dineroRecaudadoTotal;
        d.popularidadMinima = p.popularidadMinima;
        d.maxGanadoEnUnDia = p.maxGanadoEnUnDia;
        d.maxPerdidoEnUnDia = p.maxPerdidoEnUnDia;
        d.ganadoHoy = p.ganadoHoy;
        d.perdidoHoy = p.perdidoHoy;
        d.estadoTienda = p.estadoTienda ?? new EstadoTienda();
        d.bondadososVistos = p.bondadososVistos ?? new List<string>();
        d.dialogosPasajerosVistos = p.dialogosPasajerosVistos ?? new List<string>();

        d.eventoOcurriendo = false;
        d.ascensorEnMovimiento = false;
        d.ascensorAveriado = false;
        d.resumenNocheMostrado = false;

        if (resumen != null && !string.IsNullOrEmpty(p.resumenDia))
            JsonUtility.FromJsonOverwrite(p.resumenDia, resumen);

        return true;
    }

    public static void Borrar()
    {
        try
        {
            if (File.Exists(Ruta)) File.Delete(Ruta);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Guardado] No se pudo borrar la partida guardada: {e.Message}");
        }
    }
}
