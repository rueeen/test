using System;
using UnityEngine;

/// <summary>
/// Final del nivel: al tocarla, el jugador deja de responder y se completa el nivel.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class MetaNivel : MonoBehaviour
{
    [Header("Aspecto")]
    [Tooltip("Visual antes de llegar (por ejemplo, el cofre cerrado)")]
    public GameObject visualCerrado;
    [Tooltip("Visual al llegar (por ejemplo, el cofre abierto)")]
    public GameObject visualAbierto;

    public static event Action OnMetaAlcanzada;

    private bool alcanzada;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        MostrarAbierto(false);
    }

    private void MostrarAbierto(bool abierto)
    {
        if (visualCerrado != null) visualCerrado.SetActive(!abierto);
        if (visualAbierto != null) visualAbierto.SetActive(abierto);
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
        MostrarAbierto(true);

        OnMetaAlcanzada?.Invoke();
        if (GestorNivel.Instancia != null) GestorNivel.Instancia.CompletarNivel();
    }
}
