using System;
using UnityEngine;

/// <summary>
/// Final del nivel: al tocarla, el jugador deja de responder y se completa el nivel.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class MetaNivel : MonoBehaviour
{
    [Header("Aspecto")]
    [Tooltip("Sprite que se muestra al llegar (opcional, por ejemplo un cofre abierto)")]
    public Sprite spriteAlcanzada;
    [Tooltip("Renderer de la meta (opcional)")]
    public SpriteRenderer spriteRenderer;

    public static event Action OnMetaAlcanzada;

    private bool alcanzada;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (alcanzada) return;
        var controller = otro.GetComponentInParent<PlayerController>();
        if (controller == null) return;
        var vida = controller.GetComponent<VidaJugador>();
        if (vida != null && vida.EstaMuerto) return;

        alcanzada = true;
        controller.DesactivarInput(true);
        if (spriteRenderer != null && spriteAlcanzada != null) spriteRenderer.sprite = spriteAlcanzada;

        OnMetaAlcanzada?.Invoke();
        if (GestorNivel.Instancia != null) GestorNivel.Instancia.CompletarNivel();
    }
}
