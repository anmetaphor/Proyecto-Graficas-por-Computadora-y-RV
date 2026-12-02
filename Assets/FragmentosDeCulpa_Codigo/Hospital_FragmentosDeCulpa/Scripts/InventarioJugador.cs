using System;
using System.Collections.Generic;
using UnityEngine;

public static class InventarioJugador
{
    static readonly HashSet<string> llaves = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public static event Action AlCambiar;
    public static IEnumerable<string> Llaves => llaves;

    public static bool Tiene(string id) => !string.IsNullOrEmpty(id) && llaves.Contains(id);

    public static void Agregar(string id)
    {
        if (!string.IsNullOrEmpty(id) && llaves.Add(id)) AlCambiar?.Invoke();
    }

    public static void Quitar(string id)
    {
        if (!string.IsNullOrEmpty(id) && llaves.Remove(id)) AlCambiar?.Invoke();
    }

    public static void Limpiar()
    {
        llaves.Clear();
        AlCambiar?.Invoke();
    }

    // Por si el proyecto tiene desactivado "Domain Reload" al entrar a Play
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarEstatico()
    {
        llaves.Clear();
        AlCambiar = null;
    }
}
