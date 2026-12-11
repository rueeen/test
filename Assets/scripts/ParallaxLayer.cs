using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Capa de fondo con parallax que se repite horizontalmente sin fin y siempre cubre la cámara.
/// factor = 0: la capa queda fija en el mundo (como el suelo).
/// factor = 1: la capa acompaña a la cámara (parece infinitamente lejana).
/// Requiere un SpriteRenderer; el sprite debe repetirse bien en horizontal.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class ParallaxLayer : MonoBehaviour
{
    [Range(0f, 1f)] public float factorX = 0.5f;
    [Range(0f, 1f)] public float factorY = 0.2f;

    [Tooltip("Repite el sprite en horizontal para que nunca se vea el borde")]
    public bool repetirHorizontal = true;

    [Tooltip("Escala la capa si es más baja que la vista de la cámara (útil para el cielo)")]
    public bool cubrirAltoCamara = false;

    [Tooltip("Posición de cámara para la que la capa está colocada en la escena. El parallax se mide desde aquí, no desde donde empiece la cámara.")]
    public Vector2 referenciaCamara = new Vector2(3.5f, 6f);

    public Camera camara;

    private SpriteRenderer sr;
    private float anchoRepeticion;
    private Vector3 posicionInicial;
    private Vector3 camaraInicial;
    private bool iniciado;

    private void OnEnable()
    {
        CinemachineCore.CameraUpdatedEvent.AddListener(AlActualizarCamara);
    }

    private void OnDisable()
    {
        CinemachineCore.CameraUpdatedEvent.RemoveListener(AlActualizarCamara);
    }

    private void Start()
    {
        if (camara == null) camara = Camera.main;
        sr = GetComponent<SpriteRenderer>();
        if (camara == null || sr.sprite == null) return;

        float altoVista = camara.orthographicSize * 2f;
        float anchoVista = altoVista * camara.aspect;

        if (cubrirAltoCamara)
        {
            float altoSprite = sr.sprite.bounds.size.y * transform.localScale.y;
            if (altoSprite < altoVista * 1.05f)
            {
                float escala = altoVista * 1.05f / sr.sprite.bounds.size.y;
                transform.localScale = new Vector3(escala, escala, 1f);
            }
        }

        anchoRepeticion = sr.sprite.bounds.size.x * transform.localScale.x;

        if (repetirHorizontal)
        {
            // Suficientes copias para cubrir la vista más una de margen a cada lado
            int copias = Mathf.CeilToInt(anchoVista / anchoRepeticion) + 3;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(copias * sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
        }

        posicionInicial = transform.position;
        camaraInicial = new Vector3(referenciaCamara.x, referenciaCamara.y, camara.transform.position.z);
        iniciado = true;
        Actualizar();
    }

    private void AlActualizarCamara(CinemachineBrain brain)
    {
        if (brain != null && brain.OutputCamera == camara) Actualizar();
    }

    // Respaldo por si la cámara no la mueve Cinemachine
    private void LateUpdate() => Actualizar();

    private void Actualizar()
    {
        if (!iniciado || camara == null) return;

        Vector3 cam = camara.transform.position;
        Vector3 delta = cam - camaraInicial;

        float x = posicionInicial.x + delta.x * factorX;
        float y = posicionInicial.y + delta.y * factorY;

        if (repetirHorizontal && anchoRepeticion > 0f)
        {
            // Desplaza la capa un número entero de repeticiones para mantenerla centrada en la cámara.
            // Como el contenido se repite, el salto es invisible.
            float saltos = Mathf.Round((cam.x - x) / anchoRepeticion);
            x += saltos * anchoRepeticion;
        }

        if (cubrirAltoCamara)
        {
            // Nunca dejar ver por encima ni por debajo de la capa
            float medioAlto = sr.bounds.extents.y;
            float medioVista = camara.orthographicSize;
            float centroSprite = y + (sr.bounds.center.y - transform.position.y);
            float min = cam.y + medioVista - medioAlto; // borde superior de la capa >= borde superior de la vista
            float max = cam.y - medioVista + medioAlto; // borde inferior de la capa <= borde inferior de la vista
            y += Mathf.Clamp(centroSprite, min, max) - centroSprite;
        }

        transform.position = new Vector3(x, y, posicionInicial.z);
    }
}
