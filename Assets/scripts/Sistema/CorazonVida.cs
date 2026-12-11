using System;
using UnityEngine;

/// <summary>
/// Recupera vida al jugador sin pasar del máximo.
/// Si el jugador ya tiene la vida llena, el corazón se queda donde está.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class CorazonVida : MonoBehaviour
{
    [Header("Curación")]
    [Tooltip("Vida que recupera")]
    public int cantidad = 1;

    public static event Action<CorazonVida> OnCorazonRecogido;

    private bool recogido;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    // Stay en vez de Enter: si llega con la vida llena y luego recibe daño encima, lo recoge
    private void OnTriggerStay2D(Collider2D otro)
    {
        if (recogido) return;
        var vida = otro.GetComponentInParent<VidaJugador>();
        if (vida == null || !vida.Curar(cantidad)) return;

        recogido = true;
        OnCorazonRecogido?.Invoke(this);
        Destroy(gameObject);
    }
}
