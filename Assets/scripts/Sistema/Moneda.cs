using System;
using UnityEngine;

/// <summary>
/// Moneda recogible. Avisa con OnMonedaRecogida y se destruye.
/// La animación la hace el componente Flotacion.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Moneda : MonoBehaviour
{
    [Header("Valor")]
    [Tooltip("Monedas que suma al recogerla")]
    public int valor = 1;

    public static event Action<Moneda> OnMonedaRecogida;

    private bool recogida;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (recogida || otro.GetComponentInParent<PlayerController>() == null) return;
        recogida = true;
        OnMonedaRecogida?.Invoke(this);
        Destroy(gameObject);
    }
}
