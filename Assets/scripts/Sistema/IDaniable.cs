using UnityEngine;

/// <summary>
/// Cualquier cosa que pueda recibir daño (jugador, enemigos).
/// </summary>
public interface IDaniable
{
    /// <param name="cantidad">Puntos de vida que se quitan.</param>
    /// <param name="origen">Posición desde donde llega el golpe (para el empuje).</param>
    void RecibirDanio(int cantidad, Vector2 origen);
}
