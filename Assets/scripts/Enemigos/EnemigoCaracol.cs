using UnityEngine;

/// <summary>
/// Caracol: patrulla despacio y se da la vuelta ante paredes o bordes.
/// Al recibir un golpe se esconde en la concha y es invulnerable un rato.
/// Estados del Animator: Caminar, Esconder, Muerte.
/// </summary>
public class EnemigoCaracol : EnemigoBase
{
    [Header("Patrulla")]
    [Tooltip("Velocidad al caminar")]
    public float velocidad = 0.8f;
    [Tooltip("Dirección inicial (-1 izquierda, 1 derecha)")]
    public int direccionInicial = -1;

    [Header("Escondite")]
    [Tooltip("Segundos que pasa escondido (e invulnerable) tras un golpe")]
    public float tiempoEscondido = 1.5f;

    private int direccion;
    private float contadorEscondido;

    private bool Escondido => contadorEscondido > 0f;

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
        if (Muerto || !Escondido) return;

        contadorEscondido -= Time.deltaTime;
        if (!Escondido) Reproducir("Caminar");
    }

    private void FixedUpdate()
    {
        if (Muerto || Aturdido) return;

        if (Escondido)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        if (DebeGirar(direccion))
        {
            direccion = -direccion;
            Mirar(direccion);
        }
        rb.linearVelocity = new Vector2(direccion * velocidad, rb.linearVelocity.y);
    }

    protected override bool PuedeRecibirDanio() => !Escondido;

    protected override void AlRecibirGolpe(Vector2 origen)
    {
        contadorEscondido = tiempoEscondido;
        Reproducir("Esconder", true);
    }
}
