using UnityEngine;

/// <summary>
/// Abeja: vuela en un patrón senoidal alrededor de su origen. Si el jugador se acerca,
/// avisa, se lanza en picada hacia donde estaba y vuelve a su ruta. No usa gravedad
/// (Rigidbody2D cinemático) y su collider es trigger para no empujar al jugador.
/// Estados del Animator: Volar, Ataque, Golpe.
/// </summary>
public class EnemigoAbeja : EnemigoBase
{
    private enum Estado { Volando, Aviso, Picada, Regresando }

    [Header("Vuelo")]
    [Tooltip("Amplitud del vuelo en x e y")]
    public Vector2 amplitud = new Vector2(1.5f, 0.5f);
    [Tooltip("Frecuencia del vuelo en x e y (ciclos por segundo)")]
    public Vector2 frecuencia = new Vector2(0.25f, 0.6f);

    [Header("Picada")]
    [Tooltip("Distancia a la que detecta al jugador")]
    public float rangoDeteccion = 5f;
    [Tooltip("Capas del jugador")]
    public LayerMask capaJugador;
    [Tooltip("Segundos de aviso antes de lanzarse")]
    public float tiempoAviso = 0.35f;
    [Tooltip("Velocidad de la picada")]
    public float velocidadPicada = 9f;
    [Tooltip("Velocidad al volver a su ruta")]
    public float velocidadRetorno = 3f;
    [Tooltip("Segundos antes de poder volver a atacar")]
    public float tiempoEntreAtaques = 1.5f;

    private Estado estado = Estado.Volando;
    private Vector2 origen;
    private Vector2 objetivoPicada;
    private float tiempoVuelo;
    private float temporizador;
    private float contadorAtaque;

    protected override void Awake()
    {
        base.Awake();
        rb.bodyType = RigidbodyType2D.Kinematic;
        origen = rb.position;
        Reproducir("Volar");
    }

    protected override void Update()
    {
        base.Update();
        if (temporizador > 0f) temporizador -= Time.deltaTime;
        if (contadorAtaque > 0f) contadorAtaque -= Time.deltaTime;
    }

    private void FixedUpdate()
    {
        if (Muerto) return;
        if (Aturdido)
        {
            Reproducir("Golpe");
            return;
        }

        switch (estado)
        {
            case Estado.Volando:
                tiempoVuelo += Time.fixedDeltaTime;
                MoverHacia(PuntoRuta(), float.MaxValue);
                Reproducir("Volar");
                if (contadorAtaque <= 0f && BuscarJugador(out Vector2 jugador))
                {
                    objetivoPicada = jugador;
                    estado = Estado.Aviso;
                    temporizador = tiempoAviso;
                    Mirar(jugador.x - rb.position.x);
                    Reproducir("Ataque");
                }
                break;

            case Estado.Aviso:
                if (temporizador <= 0f) estado = Estado.Picada;
                break;

            case Estado.Picada:
                if (MoverHacia(objetivoPicada, velocidadPicada)) estado = Estado.Regresando;
                break;

            case Estado.Regresando:
                Reproducir("Volar");
                if (MoverHacia(PuntoRuta(), velocidadRetorno))
                {
                    estado = Estado.Volando;
                    contadorAtaque = tiempoEntreAtaques;
                }
                break;
        }
    }

    private Vector2 PuntoRuta()
    {
        float x = Mathf.Sin(tiempoVuelo * frecuencia.x * Mathf.PI * 2f) * amplitud.x;
        float y = Mathf.Sin(tiempoVuelo * frecuencia.y * Mathf.PI * 2f) * amplitud.y;
        return origen + new Vector2(x, y);
    }

    // Devuelve true al llegar al destino
    private bool MoverHacia(Vector2 destino, float velocidad)
    {
        Vector2 siguiente = Vector2.MoveTowards(rb.position, destino, velocidad * Time.fixedDeltaTime);
        Mirar(siguiente.x - rb.position.x);
        rb.MovePosition(siguiente);
        return Vector2.Distance(siguiente, destino) < 0.05f;
    }

    private bool BuscarJugador(out Vector2 posicion)
    {
        var jugador = Physics2D.OverlapCircle(rb.position, rangoDeteccion, capaJugador);
        posicion = jugador != null ? (Vector2)jugador.bounds.center : Vector2.zero;
        return jugador != null;
    }

    protected override void Empujar(Vector2 origenGolpe)
    {
        base.Empujar(origenGolpe);
        // Cinemática: se aparta moviendo la posición en vez de con velocidad
        Vector2 direccion = (rb.position - origenGolpe).normalized;
        rb.position += direccion * 0.6f;
    }

    protected override void AlRecibirGolpe(Vector2 origenGolpe)
    {
        estado = Estado.Regresando;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, rangoDeteccion);
    }
}
