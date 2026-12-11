using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Pantalla de Game Over. Solo aparece si GestorNivel.usarGameOver está activo.
/// </summary>
public class PantallaGameOver : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Panel de la pantalla")]
    public GameObject panel;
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
        if (gestor != null) gestor.OnGameOver += Mostrar;
    }

    private void OnDestroy()
    {
        if (gestor != null) gestor.OnGameOver -= Mostrar;
    }

    private void Mostrar()
    {
        if (panel != null) panel.SetActive(true);
        if (botonReintentar != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(botonReintentar.gameObject);
    }
}
