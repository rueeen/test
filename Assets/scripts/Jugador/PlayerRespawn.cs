using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Puntos de reaparición del jugador:
/// - Punto seguro: última posición en el suelo lejos de bordes. Al caer al vacío se pierde
///   1 de vida y se vuelve aquí.
/// - Checkpoint: donde reaparece tras morir. Lo actualizan los objetos Checkpoint.
/// </summary>
[RequireComponent(typeof(PlayerController), typeof(Rigidbody2D))]
public class PlayerRespawn : MonoBehaviour
{
    [Header("Caída al vacío")]
    [Tooltip("Por debajo de esta altura se considera que el jugador cayó al vacío")]
    public float alturaMuerte = -10f;
    [Tooltip("Vida que se pierde al caer al vacío")]
    public int danioCaida = 1;

    [Header("Punto seguro")]
    [Tooltip("Distancia a cada lado que debe tener suelo para guardar el punto seguro")]
    public float margenBorde = 0.8f;
    [Tooltip("Segundos entre cada guardado del punto seguro")]
    public float intervaloGuardado = 0.25f;

    private PlayerController controller;
    private VidaJugador vida;
    private Rigidbody2D rb;
    private Vector2 puntoSeguro;
    private Vector2 puntoCheckpoint;
    private float temporizador;

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        vida = GetComponent<VidaJugador>();
        rb = GetComponent<Rigidbody2D>();
        puntoSeguro = rb.position;
        puntoCheckpoint = rb.position;
    }

    private void FixedUpdate()
    {
        if (vida != null && vida.EstaMuerto) return;

        if (rb.position.y < alturaMuerte)
        {
            // Sin VidaJugador se comporta como antes: solo vuelve al punto seguro
            if (vida == null || vida.RecibirDanioSinEmpuje(danioCaida))
                VolverAPuntoSeguro();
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

    /// <summary>Guarda el punto donde se reaparece tras morir.</summary>
    public void EstablecerCheckpoint(Vector2 punto)
    {
        puntoCheckpoint = punto;
        puntoSeguro = punto;
    }

    /// <summary>Lleva al jugador al último checkpoint (tras morir).</summary>
    public void Reaparecer()
    {
        puntoSeguro = puntoCheckpoint;
        Teletransportar(puntoCheckpoint);
    }

    /// <summary>Lleva al jugador al último punto seguro (tras caer al vacío).</summary>
    public void VolverAPuntoSeguro()
    {
        Teletransportar(puntoSeguro);
    }

    private void Teletransportar(Vector2 punto)
    {
        Vector3 anterior = transform.position;
        rb.linearVelocity = Vector2.zero;
        rb.position = punto + Vector2.up * 0.5f;
        transform.position = rb.position;
        // La cámara salta con el jugador en vez de cruzar el nivel con suavizado
        CinemachineCore.OnTargetObjectWarped(transform, transform.position - anterior);
    }
}
