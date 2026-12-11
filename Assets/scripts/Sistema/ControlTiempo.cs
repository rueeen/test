using UnityEngine;

/// <summary>
/// Punto único para pausar el juego, para que la pausa y otros efectos
/// que tocan Time.timeScale (como el hitstop) no se pisen.
/// </summary>
public static class ControlTiempo
{
    public static bool EnPausa { get; private set; }

    public static void Pausar(bool pausar)
    {
        EnPausa = pausar;
        Time.timeScale = pausar ? 0f : 1f;
    }

    // Los estáticos sobreviven entre sesiones de Play si el Domain Reload está desactivado
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        EnPausa = false;
    }
}
