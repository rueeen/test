using UnityEngine;

/// <summary>
/// Animación de objeto recogible: sube y baja con un seno y gira "de canto"
/// escalando en X. Se mueve el hijo visual para no desplazar el trigger.
/// </summary>
public class Flotacion : MonoBehaviour
{
    [Header("Flotación")]
    [Tooltip("Objeto que se anima (por defecto, el primer hijo)")]
    public Transform visual;
    [Tooltip("Altura del vaivén")]
    public float amplitud = 0.15f;
    [Tooltip("Velocidad del vaivén")]
    public float velocidad = 2.5f;

    [Header("Giro")]
    [Tooltip("Velocidad del giro de canto (0 = sin giro)")]
    public float velocidadGiro = 3f;
    [Tooltip("Ancho mínimo durante el giro (0-1)")]
    [Range(0f, 1f)] public float anchoMinimo = 0.15f;

    private Vector3 posicionBase;
    private Vector3 escalaBase;
    private float fase;

    private void Awake()
    {
        if (visual == null) visual = transform.childCount > 0 ? transform.GetChild(0) : transform;
        posicionBase = visual.localPosition;
        escalaBase = visual.localScale;
        // Desfase según la posición para que no se muevan todas a la vez
        fase = transform.position.x * 0.7f;
    }

    private void Update()
    {
        float t = Time.time + fase;
        visual.localPosition = posicionBase + Vector3.up * (Mathf.Sin(t * velocidad) * amplitud);
        if (velocidadGiro > 0f)
        {
            float ancho = Mathf.Lerp(anchoMinimo, 1f, Mathf.Abs(Mathf.Cos(t * velocidadGiro)));
            visual.localScale = new Vector3(escalaBase.x * ancho, escalaBase.y, escalaBase.z);
        }
    }
}
