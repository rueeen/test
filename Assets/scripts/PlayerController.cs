using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    private Rigidbody2D rb;
    // variables movimiento
    public float velocidadMovimiento = 5f;
    public float direccionMovimiento;
    public bool mirandoDerecha = true;

    // variables salto
    public LayerMask layerSuelo;
    public Transform controlSuelo;
    public float rangoColision;
    public float velocidadSalto = 600.0f;
    public bool puedoSaltar;

    private InputAction moverAction;
    private InputAction saltarAction;


    public void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        moverAction = InputSystem.actions.FindAction("Move");
        saltarAction = InputSystem.actions.FindAction("Jump");

    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        EnSuelo();
        Movimiento();
    }

    private void Movimiento()
    {
        direccionMovimiento = moverAction.ReadValue<Vector2>().x;
        Caminar();

        if (puedoSaltar)
        {
            if (saltarAction.WasPressedThisFrame())
            {
                rb.AddForce(new Vector2(0, velocidadSalto));
            }
        }
    }

    private void Caminar()
    {
        rb.linearVelocity = new Vector2(direccionMovimiento * velocidadMovimiento, rb.linearVelocity.y);

        if (rb.linearVelocity != Vector2.zero)
        {
            if (direccionMovimiento > 0 && mirandoDerecha == false)
            {
                Voltear();
            }
            else if (direccionMovimiento < 0 && mirandoDerecha == true)
            {
                Voltear();
            }
        }
    }

    private void Voltear()
    {
        mirandoDerecha = !mirandoDerecha;
        transform.localScale = new Vector2(transform.localScale.x * -1, transform.localScale.y);
    }

    private void EnSuelo()
    {
        puedoSaltar = Physics2D.OverlapCircle(controlSuelo.position, rangoColision, layerSuelo);
    }

    private void OnDrawGizmosSelected()
    {
        if (controlSuelo == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(controlSuelo.position, rangoColision);
    }
}
