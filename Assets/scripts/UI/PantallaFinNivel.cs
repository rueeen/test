using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Pantalla de nivel completado con el resumen: monedas, enemigos, tiempo y muertes.
/// </summary>
public class PantallaFinNivel : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Panel de la pantalla")]
    public GameObject panel;
    [Tooltip("Texto con las estadísticas")]
    public TMP_Text textoResumen;
    [Tooltip("Botón Reintentar")]
    public Button botonReintentar;
    [Tooltip("Botón Salir")]
    public Button botonSalir;

    private GestorNivel gestor;

    private void Awake()
    {
        if (botonReintentar != null) botonReintentar.onClick.AddListener(GestorNivel.ReiniciarNivel);
        if (botonSalir != null) botonSalir.onClick.AddListener(GestorNivel.SalirDelJuego);
        if (panel != null) panel.SetActive(false);
    }

    private void Start()
    {
        gestor = GestorNivel.Instancia;
        if (gestor != null) gestor.OnNivelCompletado += Mostrar;
    }

    private void OnDestroy()
    {
        if (gestor != null) gestor.OnNivelCompletado -= Mostrar;
    }

    private void Mostrar(ResumenNivel r)
    {
        if (textoResumen != null)
        {
            string record = r.nuevoRecord ? "  <color=#FFD54A>¡Nuevo récord!</color>" : "";
            textoResumen.text =
                $"Monedas: {r.monedas}/{r.monedasTotales}\n" +
                $"Enemigos: {r.enemigos}/{r.enemigosTotales}\n" +
                $"Tiempo: {GestorNivel.FormatearTiempo(r.tiempo)}{record}\n" +
                $"Mejor tiempo: {GestorNivel.FormatearTiempo(r.mejorTiempo)}\n" +
                $"Muertes: {r.muertes}";
        }
        if (panel != null) panel.SetActive(true);
        if (botonReintentar != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(botonReintentar.gameObject);
    }
}
