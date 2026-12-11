using System;
using UnityEngine;

/// <summary>
/// Al tocarlo, el jugador reaparecerá aquí cuando muera.
/// Necesita un Collider2D marcado como trigger.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [Header("Reaparición")]
    [Tooltip("Desplazamiento del punto de reaparición respecto al checkpoint")]
    public Vector2 desplazamiento = Vector2.zero;

    [Header("Aspecto")]
    [Tooltip("Renderer que cambia al activarse (opcional)")]
    public SpriteRenderer spriteRenderer;
    [Tooltip("Color mientras no está activado")]
    public Color colorInactivo = new Color(0.55f, 0.55f, 0.55f, 1f);
    [Tooltip("Color una vez activado")]
    public Color colorActivo = Color.white;

    [Header("Estado (solo lectura)")]
    [Tooltip("Si ya fue activado")]
    public bool activado;

    public static event Action<Checkpoint> OnCheckpointActivado;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null) spriteRenderer.color = activado ? colorActivo : colorInactivo;
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (activado) return;
        var respawn = otro.GetComponentInParent<PlayerRespawn>();
        if (respawn == null) return;

        activado = true;
        respawn.EstablecerCheckpoint((Vector2)transform.position + desplazamiento);
        if (spriteRenderer != null) spriteRenderer.color = colorActivo;
        OnCheckpointActivado?.Invoke(this);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere((Vector2)transform.position + desplazamiento, 0.25f);
    }
}
