using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Base común de los enemigos: vida, daño por contacto, parpadeo y empuje al recibir
/// un golpe, y muerte con animación. Las animaciones se cambian con Animator.Play
/// usando los nombres de estado de cada controlador.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public abstract class EnemigoBase : MonoBehaviour, IDaniable
{
    [Header("Vida")]
    [Tooltip("Golpes que aguanta")]
    public int vidaMaxima = 2;

    [Header("Contacto")]
    [Tooltip("Daño que hace al jugador al tocarlo")]
    public int danioContacto = 1;

    [Header("Reacción al golpe")]
    [Tooltip("Velocidad del empuje al recibir un golpe")]
    public float fuerzaEmpuje = 4f;
    [Tooltip("Segundos sin moverse por su cuenta tras recibir un golpe")]
    public float tiempoAturdido = 0.3f;
    [Tooltip("Segundos que dura el parpadeo al recibir un golpe")]
    public float duracionParpadeo = 0.2f;
    [Tooltip("Color del parpadeo")]
    public Color colorGolpe = new Color(1f, 0.45f, 0.45f, 1f);

    [Header("Muerte")]
    [Tooltip("Estado del Animator que se reproduce al morir")]
    public string estadoMuerte = "Muerte";
    [Tooltip("Segundos hasta destruirse si no se encuentra el clip de muerte")]
    public float tiempoDestruir = 0.6f;

    [Header("Entorno")]
    [Tooltip("Capas que cuentan como suelo y pared")]
    public LayerMask capaSuelo;
    [Tooltip("Hacia dónde mira el sprite original")]
    public bool spriteMiraDerecha = false;

    public static event Action<EnemigoBase> OnEnemigoMuerto;

    public bool Muerto { get; private set; }
    protected bool Aturdido => contadorAturdido > 0f;

    protected Rigidbody2D rb;
    protected Animator animator;
    protected SpriteRenderer spriteRenderer;
    protected Collider2D colision;
    protected int vidaActual;

    private float contadorAturdido;
    private int estadoActual;
    private Coroutine parpadeo;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponentInChildren<Animator>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        colision = GetComponent<Collider2D>();
        vidaActual = vidaMaxima;
    }

    // Toda la lógica de los enemigos va en el paso fijo de física
    protected virtual void FixedUpdate()
    {
        if (contadorAturdido > 0f) contadorAturdido -= Time.fixedDeltaTime;
    }

    public void RecibirDanio(int cantidad, Vector2 origen)
    {
        if (Muerto || cantidad <= 0 || !PuedeRecibirDanio()) return;

        vidaActual -= cantidad;
        if (parpadeo != null) StopCoroutine(parpadeo);
        parpadeo = StartCoroutine(Parpadeo());

        if (vidaActual <= 0)
        {
            Morir();
            return;
        }

        Empujar(origen);
        AlRecibirGolpe(origen);
    }

    /// <summary>Permite a cada enemigo ignorar golpes (por ejemplo, el caracol escondido).</summary>
    protected virtual bool PuedeRecibirDanio() => true;

    /// <summary>Reacción propia de cada enemigo tras un golpe que no lo mata.</summary>
    protected virtual void AlRecibirGolpe(Vector2 origen) { }

    protected virtual void Empujar(Vector2 origen)
    {
        contadorAturdido = tiempoAturdido;
        if (rb.bodyType != RigidbodyType2D.Dynamic) return;
        float direccion = Mathf.Sign(rb.position.x - origen.x);
        rb.linearVelocity = new Vector2(direccion * fuerzaEmpuje, fuerzaEmpuje * 0.5f);
    }

    protected virtual void Morir()
    {
        Muerto = true;
        foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        Reproducir(estadoMuerte);
        OnEnemigoMuerto?.Invoke(this);
        Destroy(gameObject, DuracionMuerte());
    }

    private float DuracionMuerte()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return tiempoDestruir;
        foreach (var clip in animator.runtimeAnimatorController.animationClips)
            if (clip.name == estadoMuerte) return clip.length;
        return tiempoDestruir;
    }

    private IEnumerator Parpadeo()
    {
        if (spriteRenderer == null) yield break;
        float fin = Time.time + duracionParpadeo;
        while (Time.time < fin)
        {
            spriteRenderer.color = colorGolpe;
            yield return new WaitForSeconds(0.05f);
            spriteRenderer.color = Color.white;
            yield return new WaitForSeconds(0.05f);
        }
        spriteRenderer.color = Color.white;
        parpadeo = null;
    }

    /// <summary>Cambia de animación solo si no se está reproduciendo ya.</summary>
    protected void Reproducir(string estado, bool reiniciar = false)
    {
        if (animator == null || string.IsNullOrEmpty(estado)) return;
        int hash = Animator.StringToHash(estado);
        if (hash == estadoActual && !reiniciar) return;
        if (!animator.HasState(0, hash)) return;
        estadoActual = hash;
        animator.Play(hash, 0, 0f);
    }

    /// <summary>Gira el sprite hacia la dirección (-1 izquierda, 1 derecha).</summary>
    protected void Mirar(float direccion)
    {
        if (spriteRenderer == null || Mathf.Abs(direccion) < 0.01f) return;
        bool haciaDerecha = direccion > 0f;
        spriteRenderer.flipX = haciaDerecha != spriteMiraDerecha;
    }

    /// <summary>¿Hay pared justo delante o falta suelo delante?</summary>
    protected bool DebeGirar(float direccion)
    {
        Bounds b = colision.bounds;
        Vector2 frente = new Vector2(direccion > 0f ? b.max.x : b.min.x, b.min.y);
        bool pared = Physics2D.Raycast(frente + Vector2.up * (b.size.y * 0.5f), Vector2.right * direccion, 0.15f, capaSuelo);
        bool suelo = Physics2D.Raycast(frente + new Vector2(direccion * 0.15f, 0.2f), Vector2.down, 0.6f, capaSuelo);
        return pared || !suelo;
    }

    private void OnCollisionStay2D(Collision2D otro) => DaniarContacto(otro.collider);
    private void OnTriggerStay2D(Collider2D otro) => DaniarContacto(otro);

    private void DaniarContacto(Collider2D otro)
    {
        if (Muerto || danioContacto <= 0) return;
        var vida = otro.GetComponentInParent<VidaJugador>();
        // VidaJugador ignora el golpe mientras es invulnerable
        if (vida != null) vida.RecibirDanio(danioContacto, transform.position);
    }
}
