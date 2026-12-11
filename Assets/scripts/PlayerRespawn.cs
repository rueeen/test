using UnityEngine;

/// <summary>
/// Si el jugador cae por debajo de alturaMuerte, reaparece en el último punto seguro:
/// una posición en el suelo lejos de bordes (con suelo a ambos lados).
/// </summary>
[RequireComponent(typeof(PlayerController), typeof(Rigidbody2D))]
public class PlayerRespawn : MonoBehaviour
{
    public float alturaMuerte = -10f;
    [Tooltip("Distancia a cada lado que debe tener suelo para guardar el punto seguro")]
    public float margenBorde = 0.8f;
    public float intervaloGuardado = 0.25f;

    private PlayerController controller;
    private Rigidbody2D rb;
    private Vector2 puntoSeguro;
    private float temporizador;

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        puntoSeguro = rb.position;
    }

    private void FixedUpdate()
    {
        if (rb.position.y < alturaMuerte)
        {
            Reaparecer();
            return;
        }

        temporizador -= Time.fixedDeltaTime;
        if (controller.enSuelo && temporizador <= 0f && HaySueloAmbosLados())
        {
            puntoSeguro = rb.position;
            temporizador = intervaloGuardado;
        }
    }

    private bool HaySueloAmbosLados()
    {
        Vector2 origen = rb.position + Vector2.up * 0.5f;
        float distancia = 1.2f;
        return Physics2D.Raycast(origen + Vector2.left * margenBorde, Vector2.down, distancia, controller.layerSuelo) &&
               Physics2D.Raycast(origen + Vector2.right * margenBorde, Vector2.down, distancia, controller.layerSuelo);
    }

    public void Reaparecer()
    {
        rb.linearVelocity = Vector2.zero;
        rb.position = puntoSeguro + Vector2.up * 0.5f;
        transform.position = rb.position;
    }
}
