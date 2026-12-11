using UnityEngine;

/// <summary>
/// Mueve esta capa una fracción del desplazamiento de la cámara.
/// factor = 0: la capa no se mueve (se queda en el mundo, como el suelo).
/// factor = 1: la capa acompaña a la cámara (parece infinitamente lejana).
/// </summary>
public class ParallaxLayer : MonoBehaviour
{
    [Range(0f, 1f)] public float factorX = 0.5f;
    [Range(0f, 1f)] public float factorY = 0.2f;
    public Transform camara;

    private Vector3 posicionInicial;
    private Vector3 camaraInicial;

    private void Start()
    {
        if (camara == null && Camera.main != null) camara = Camera.main.transform;
        posicionInicial = transform.position;
        if (camara != null) camaraInicial = camara.position;
    }

    private void LateUpdate()
    {
        if (camara == null) return;
        Vector3 delta = camara.position - camaraInicial;
        transform.position = new Vector3(
            posicionInicial.x + delta.x * factorX,
            posicionInicial.y + delta.y * factorY,
            posicionInicial.z);
    }
}
