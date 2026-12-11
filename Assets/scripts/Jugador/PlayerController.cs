using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    // variables movimiento
    [Header("Movimiento")]
    [Tooltip("Velocidad horizontal máxima")]
    public float velocidadMovimiento = 7f;
    [Tooltip("Unidades/s² para alcanzar la velocidad máxima en el suelo")]
    public float aceleracion = 70f;
    [Tooltip("Unidades/s² para frenar en el suelo")]
    public float desaceleracion = 90f;
    [Tooltip("Multiplicador de control en el aire (0-1)")]
    [Range(0f, 1f)] public float controlAereo = 0.8f;
    [Tooltip("Hacia dónde mira el personaje")]
    public bool mirandoDerecha = true;

    [Header("Sprint")]
    [Tooltip("Multiplicador de velocidad al mantener Sprint (se decide en el suelo y se mantiene en el aire)")]
    public float multiplicadorSprint = 1.5f;

    // variables salto
    [Header("Salto")]
    [Tooltip("Capas que cuentan como suelo")]
    public LayerMask layerSuelo;
    [Tooltip("Punto a los pies desde donde se comprueba el suelo")]
    public Transform controlSuelo;
    [Tooltip("Radio de la comprobación de suelo")]
    public float rangoColision = 0.2f;
    [Tooltip("Velocidad vertical inicial del salto")]
    public float velocidadSalto = 16f;
    [Tooltip("Gravedad mientras sube con el botón pulsado")]
    public float escalaGravedad = 4f;
    [Tooltip("Multiplicador de gravedad al caer")]
    public float multiplicadorCaida = 1.6f;
    [Tooltip("Multiplicador de gravedad al soltar el botón mientras sube (salto corto)")]
    public float multiplicadorSaltoCorto = 2.5f;
    [Tooltip("Velocidad máxima de caída")]
    public float velocidadCaidaMaxima = 22f;
    [Tooltip("Segundos en los que aún se puede saltar tras dejar el suelo")]
    public float coyoteTime = 0.1f;
    [Tooltip("Segundos que se recuerda una pulsación de salto antes de tocar el suelo")]
    public float jumpBuffer = 0.12f;

    [Header("Estado (solo lectura)")]
    [Tooltip("Dirección horizontal leída del input (-1 a 1)")]
    public float direccionMovimiento;
    [Tooltip("Si está tocando el suelo")]
    public bool enSuelo;
    [Tooltip("Si está corriendo con Sprint")]
    public bool esprintando;

    /// <summary>Falso mientras el control está bloqueado (daño) o desactivado (muerte, meta).</summary>
    public bool PuedeControlar => !inputDesactivado && contadorBloqueo <= 0f;

    public event System.Action OnSalto;
    public event System.Action OnAterrizaje;
    /// <summary>Se lanza al darse la vuelta estando en el suelo.</summary>
    public event System.Action OnCambioDireccion;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private InputAction moverAction;
    private InputAction saltarAction;
    private InputAction sprintAction;

    private float contadorCoyote;
    private float contadorBuffer;
    private bool saltoMantenido;
    private float bloqueoSuelo;
    private float contadorBloqueo;
    private bool inputDesactivado;
    private bool sprintMantenido;

    private static readonly int ParamSpeed = Animator.StringToHash("Speed");
    private static readonly int ParamVelY = Animator.StringToHash("VelY");
    private static readonly int ParamGrounded = Animator.StringToHash("Grounded");

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        moverAction = InputSystem.actions?.FindAction("Move");
        saltarAction = InputSystem.actions?.FindAction("Jump");
        if (moverAction == null || saltarAction == null)
            Debug.LogError("PlayerController: faltan las acciones 'Move' o 'Jump' en las Input Actions del proyecto.", this);
        sprintAction = InputSystem.actions?.FindAction("Sprint");
        if (sprintAction == null)
            Debug.LogError("PlayerController: falta la acción 'Sprint' en las Input Actions del proyecto.", this);

        rb.gravityScale = escalaGravedad;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.freezeRotation = true;
    }

    // Input y temporizadores: cada frame
    private void Update()
    {
        if (moverAction == null || saltarAction == null || ControlTiempo.EnPausa) return;

        if (contadorBloqueo > 0f) contadorBloqueo -= Time.deltaTime;
        if (!PuedeControlar)
        {
            direccionMovimiento = 0f;
            saltoMantenido = false;
            sprintMantenido = false;
            contadorBuffer = 0f;
            ActualizarAnimator();
            return;
        }

        direccionMovimiento = moverAction.ReadValue<Vector2>().x;
        saltoMantenido = saltarAction.IsPressed();
        sprintMantenido = sprintAction != null && sprintAction.IsPressed();

        if (saltarAction.WasPressedThisFrame())
            contadorBuffer = jumpBuffer;
        else
            contadorBuffer -= Time.deltaTime;

        if (direccionMovimiento > 0.01f && !mirandoDerecha) Voltear();
        else if (direccionMovimiento < -0.01f && mirandoDerecha) Voltear();

        ActualizarAnimator();
    }

    // Física: paso fijo
    private void FixedUpdate()
    {
        bool estabaEnSuelo = enSuelo;
        EnSuelo();
        if (enSuelo && !estabaEnSuelo) OnAterrizaje?.Invoke();
        // El sprint solo empieza o termina en el suelo; en el aire se conserva el impulso
        if (enSuelo) esprintando = sprintMantenido && Mathf.Abs(direccionMovimiento) > 0.01f;

        if (enSuelo) contadorCoyote = coyoteTime;
        else contadorCoyote -= Time.fixedDeltaTime;

        // Durante el bloqueo por daño no se frena, para que el empuje se note
        if (contadorBloqueo <= 0f) Caminar();
        Saltar();
        AjustarGravedad();
    }

    /// <summary>Quita el control al jugador durante unos segundos (por ejemplo, al recibir daño).</summary>
    public void BloquearControl(float segundos)
    {
        contadorBloqueo = Mathf.Max(contadorBloqueo, segundos);
    }

    /// <summary>Desactiva o reactiva el input del jugador (muerte, fin de nivel).</summary>
    public void DesactivarInput(bool desactivar)
    {
        inputDesactivado = desactivar;
        if (!desactivar) return;
        direccionMovimiento = 0f;
        saltoMantenido = false;
        sprintMantenido = false;
        contadorBuffer = 0f;
    }

    private void Caminar()
    {
        float objetivo = direccionMovimiento * velocidadMovimiento * (esprintando ? multiplicadorSprint : 1f);
        float tasa = Mathf.Abs(objetivo) > 0.01f ? aceleracion : desaceleracion;
        if (!enSuelo) tasa *= controlAereo;

        float vx = Mathf.MoveTowards(rb.linearVelocity.x, objetivo, tasa * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
    }

    private void Saltar()
    {
        if (contadorBuffer > 0f && contadorCoyote > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, velocidadSalto);
            contadorBuffer = 0f;
            contadorCoyote = 0f; // evita un segundo salto en el mismo intervalo
            enSuelo = false;
            bloqueoSuelo = 0.1f;
            OnSalto?.Invoke();
        }
    }

    private void AjustarGravedad()
    {
        float vy = rb.linearVelocity.y;
        if (vy < 0f)
            rb.gravityScale = escalaGravedad * multiplicadorCaida;
        else if (vy > 0f && !saltoMantenido)
            rb.gravityScale = escalaGravedad * multiplicadorSaltoCorto;
        else
            rb.gravityScale = escalaGravedad;

        if (vy < -velocidadCaidaMaxima)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -velocidadCaidaMaxima);
    }

    private void Voltear()
    {
        mirandoDerecha = !mirandoDerecha;
        if (spriteRenderer != null) spriteRenderer.flipX = !mirandoDerecha;
        if (enSuelo) OnCambioDireccion?.Invoke();
    }

    private void EnSuelo()
    {
        // Justo después de saltar se ignora el suelo un instante para no "re-aterrizar"
        // mientras el círculo aún lo toca. Los baches del terreno no cuentan como estar en el aire.
        if (bloqueoSuelo > 0f)
        {
            bloqueoSuelo -= Time.fixedDeltaTime;
            enSuelo = false;
            return;
        }
        enSuelo = Physics2D.OverlapCircle(controlSuelo.position, rangoColision, layerSuelo);
    }

    private void ActualizarAnimator()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        animator.SetFloat(ParamSpeed, Mathf.Abs(direccionMovimiento));
        animator.SetFloat(ParamVelY, rb.linearVelocity.y);
        animator.SetBool(ParamGrounded, enSuelo);
    }

    private void OnDrawGizmosSelected()
    {
        if (controlSuelo == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(controlSuelo.position, rangoColision);
    }
}
