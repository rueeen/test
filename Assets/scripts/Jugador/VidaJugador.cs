using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Vida del jugador: daño con empuje, invulnerabilidad temporal con parpadeo,
/// muerte con animación y reaparición en el último checkpoint.
/// </summary>
[RequireComponent(typeof(PlayerController), typeof(Rigidbody2D))]
public class VidaJugador : MonoBehaviour, IDaniable
{
    [Header("Vida")]
    [Tooltip("Vida con la que empieza y a la que vuelve al reaparecer")]
    public int vidaMaxima = 3;
    [Tooltip("Vida actual (solo lectura en juego)")]
    public int vidaActual;

    [Header("Daño")]
    [Tooltip("Velocidad del empuje al recibir daño (x: alejándose del golpe, y: hacia arriba)")]
    public Vector2 fuerzaEmpuje = new Vector2(7f, 9f);
    [Tooltip("Segundos sin control tras recibir daño")]
    public float tiempoSinControl = 0.3f;
    [Tooltip("Segundos de invulnerabilidad tras recibir daño o reaparecer")]
    public float tiempoInvulnerable = 1f;
    [Tooltip("Segundos entre cada cambio del parpadeo")]
    public float intervaloParpadeo = 0.08f;

    [Header("Muerte")]
    [Tooltip("Segundos entre la muerte y la reaparición")]
    public float tiempoAntesDeReaparecer = 1.5f;
    [Tooltip("Si es falso, el jugador no reaparece al morir (lo desactiva el Game Over)")]
    public bool reaparecerTrasMorir = true;

    /// <summary>(vida actual, vida máxima)</summary>
    public event Action<int, int> OnVidaCambiada;
    public event Action OnDanio;
    public event Action OnMuerte;
    public event Action OnReaparicion;

    public bool EstaMuerto { get; private set; }
    public bool EsInvulnerable => EstaMuerto || contadorInvulnerable > 0f;

    private PlayerController controller;
    private PlayerRespawn respawn;
    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private float contadorInvulnerable;

    private static readonly int ParamDead = Animator.StringToHash("Dead");
    private static readonly int EstadoIdle = Animator.StringToHash("Idle");

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        respawn = GetComponent<PlayerRespawn>();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        vidaActual = vidaMaxima;
    }

    private void Update()
    {
        if (contadorInvulnerable <= 0f) return;

        contadorInvulnerable -= Time.deltaTime;
        if (spriteRenderer == null) return;
        spriteRenderer.enabled = contadorInvulnerable <= 0f || EstaMuerto ||
                                 Mathf.FloorToInt(contadorInvulnerable / intervaloParpadeo) % 2 == 0;
    }

    public void RecibirDanio(int cantidad, Vector2 origen)
    {
        if (EsInvulnerable || cantidad <= 0) return;

        if (!QuitarVida(cantidad)) return;

        // Empuje alejándose del golpe; si viene justo de encima, hacia atrás de donde mira
        float diferencia = rb.position.x - origen.x;
        float direccion = Mathf.Abs(diferencia) > 0.05f ? Mathf.Sign(diferencia) : (controller.mirandoDerecha ? -1f : 1f);
        rb.linearVelocity = new Vector2(direccion * fuerzaEmpuje.x, fuerzaEmpuje.y);
        controller.BloquearControl(tiempoSinControl);
    }

    /// <summary>
    /// Daño sin empuje (por ejemplo, al caer al vacío). Devuelve true si el jugador sigue vivo.
    /// </summary>
    public bool RecibirDanioSinEmpuje(int cantidad)
    {
        if (EstaMuerto) return false;
        return QuitarVida(cantidad, true);
    }

    /// <summary>Recupera vida sin pasar del máximo. Devuelve true si curó algo.</summary>
    public bool Curar(int cantidad)
    {
        if (EstaMuerto || vidaActual >= vidaMaxima || cantidad <= 0) return false;
        vidaActual = Mathf.Min(vidaActual + cantidad, vidaMaxima);
        OnVidaCambiada?.Invoke(vidaActual, vidaMaxima);
        return true;
    }

    // Devuelve true si el jugador sigue vivo tras el daño
    private bool QuitarVida(int cantidad, bool porCaida = false)
    {
        vidaActual = Mathf.Max(vidaActual - cantidad, 0);
        OnVidaCambiada?.Invoke(vidaActual, vidaMaxima);
        OnDanio?.Invoke();

        if (vidaActual <= 0)
        {
            Morir(porCaida);
            return false;
        }

        contadorInvulnerable = tiempoInvulnerable;
        return true;
    }

    private void Morir(bool porCaida)
    {
        EstaMuerto = true;
        contadorInvulnerable = 0f;
        if (spriteRenderer != null) spriteRenderer.enabled = true;

        controller.DesactivarInput(true);
        rb.linearVelocity = new Vector2(0f, Mathf.Min(rb.linearVelocity.y, 0f));
        // Si cayó al vacío se congela fuera de cámara en vez de seguir cayendo
        if (porCaida) rb.simulated = false;
        if (animator != null) animator.SetTrigger(ParamDead);

        OnMuerte?.Invoke();

        if (reaparecerTrasMorir) StartCoroutine(ReaparecerTrasEspera());
    }

    private IEnumerator ReaparecerTrasEspera()
    {
        yield return new WaitForSeconds(tiempoAntesDeReaparecer);
        Revivir();
    }

    /// <summary>Restaura la vida y lleva al jugador al último checkpoint.</summary>
    public void Revivir()
    {
        rb.simulated = true;
        if (respawn != null) respawn.Reaparecer();

        vidaActual = vidaMaxima;
        EstaMuerto = false;
        contadorInvulnerable = tiempoInvulnerable;

        if (animator != null)
        {
            animator.ResetTrigger(ParamDead);
            animator.Play(EstadoIdle, 0, 0f);
        }
        controller.DesactivarInput(false);

        OnVidaCambiada?.Invoke(vidaActual, vidaMaxima);
        OnReaparicion?.Invoke();
    }
}
