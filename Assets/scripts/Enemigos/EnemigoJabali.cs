using UnityEngine;

/// <summary>
/// Jabalí: patrulla caminando; si ve al jugador delante se prepara y embiste
/// hasta chocar, llegar a un borde o recorrer distanciaCarga.
/// Estados del Animator: Reposo, Caminar, Correr, Muerte.
/// </summary>
public class EnemigoJabali : EnemigoBase
{
    private enum Estado { Patrulla, Preparando, Cargando, Descanso }

    [Header("Patrulla")]
    [Tooltip("Velocidad al caminar")]
    public float velocidadPatrulla = 1.5f;
    [Tooltip("Dirección inicial (-1 izquierda, 1 derecha)")]
    public int direccionInicial = -1;

    [Header("Embestida")]
    [Tooltip("Distancia a la que ve al jugador delante")]
    public float rangoVision = 7f;
    [Tooltip("Capas del jugador")]
    public LayerMask capaJugador;
    [Tooltip("Segundos que se prepara antes de embestir")]
    public float tiempoPreparacion = 0.4f;
    [Tooltip("Velocidad de la embestida")]
    public float velocidadCarga = 9f;
    [Tooltip("Distancia máxima de la embestida")]
    public float distanciaCarga = 8f;
    [Tooltip("Segundos de descanso tras embestir")]
    public float tiempoDescanso = 0.8f;

    private Estado estado = Estado.Patrulla;
    private int direccion;
    private float temporizador;
    private float inicioCarga;

    protected override void Awake()
    {
        base.Awake();
        direccion = direccionInicial >= 0 ? 1 : -1;
        Mirar(direccion);
        Reproducir("Caminar");
    }

    protected override void Update()
    {
        base.Update();
        if (temporizador > 0f) temporizador -= Time.deltaTime;
    }

    private void FixedUpdate()
    {
        if (Muerto || Aturdido) return;

        switch (estado)
        {
            case Estado.Patrulla:
                if (DebeGirar(direccion))
                {
                    direccion = -direccion;
                    Mirar(direccion);
                }
                Mover(velocidadPatrulla);
                if (VeAlJugador()) CambiarEstado(Estado.Preparando);
                break;

            case Estado.Preparando:
                Mover(0f);
                if (temporizador <= 0f) CambiarEstado(Estado.Cargando);
                break;

            case Estado.Cargando:
                Mover(velocidadCarga);
                if (DebeGirar(direccion) || Mathf.Abs(rb.position.x - inicioCarga) >= distanciaCarga)
                    CambiarEstado(Estado.Descanso);
                break;

            case Estado.Descanso:
                Mover(0f);
                if (temporizador <= 0f) CambiarEstado(Estado.Patrulla);
                break;
        }
    }

    private void CambiarEstado(Estado nuevo)
    {
        estado = nuevo;
        switch (nuevo)
        {
            case Estado.Patrulla:
                Reproducir("Caminar");
                break;
            case Estado.Preparando:
                temporizador = tiempoPreparacion;
                Reproducir("Reposo");
                break;
            case Estado.Cargando:
                inicioCarga = rb.position.x;
                Reproducir("Correr");
                break;
            case Estado.Descanso:
                temporizador = tiempoDescanso;
                Reproducir("Reposo");
                break;
        }
    }

    private void Mover(float velocidad)
    {
        rb.linearVelocity = new Vector2(direccion * velocidad, rb.linearVelocity.y);
    }

    private bool VeAlJugador()
    {
        Vector2 ojos = colision.bounds.center;
        // El suelo también bloquea la vista
        var impacto = Physics2D.Raycast(ojos, Vector2.right * direccion, rangoVision, capaJugador | capaSuelo);
        return impacto.collider != null && (capaJugador.value & (1 << impacto.collider.gameObject.layer)) != 0;
    }

    protected override void AlRecibirGolpe(Vector2 origen)
    {
        // Un golpe corta la embestida
        if (estado == Estado.Cargando || estado == Estado.Preparando) CambiarEstado(Estado.Descanso);
    }

    private void OnDrawGizmosSelected()
    {
        var c = GetComponent<Collider2D>();
        if (c == null) return;
        int dir = Application.isPlaying ? direccion : (direccionInicial >= 0 ? 1 : -1);
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(c.bounds.center, c.bounds.center + Vector3.right * dir * rangoVision);
    }
}
