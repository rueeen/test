using UnityEngine;

/// <summary>
/// Nubes de polvo a los pies del jugador al aterrizar y al darse la vuelta en el suelo.
/// El ParticleSystem no emite solo: se usan ráfagas con Emit.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PolvoJugador : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Sistema de partículas del polvo (en un hijo a los pies)")]
    public ParticleSystem particulas;

    [Header("Cantidad")]
    [Tooltip("Partículas al aterrizar")]
    public int particulasAterrizaje = 10;
    [Tooltip("Partículas al cambiar de dirección")]
    public int particulasGiro = 5;
    [Tooltip("Velocidad de caída mínima para levantar polvo al aterrizar")]
    public float velocidadMinimaAterrizaje = 4f;

    private PlayerController controller;
    private Rigidbody2D rb;
    private float velocidadCaidaPrevia;

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        controller.OnAterrizaje += AlAterrizar;
        controller.OnCambioDireccion += AlGirar;
    }

    private void OnDisable()
    {
        controller.OnAterrizaje -= AlAterrizar;
        controller.OnCambioDireccion -= AlGirar;
    }

    private void FixedUpdate()
    {
        // Se guarda la última velocidad de caída real: el choque con el suelo la anula antes de aterrizar
        if (controller.enSuelo) return;
        float vy = rb.linearVelocity.y;
        if (vy < -0.1f) velocidadCaidaPrevia = -vy;
        else if (vy > 0.1f) velocidadCaidaPrevia = 0f;
    }

    private void AlAterrizar()
    {
        if (velocidadCaidaPrevia >= velocidadMinimaAterrizaje) Emitir(particulasAterrizaje);
        velocidadCaidaPrevia = 0f;
    }

    private void AlGirar()
    {
        Emitir(particulasGiro);
    }

    private void Emitir(int cantidad)
    {
        if (particulas != null && cantidad > 0) particulas.Emit(cantidad);
    }
}
