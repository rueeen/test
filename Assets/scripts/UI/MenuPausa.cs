using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Menú de pausa con la acción "Pausa" (Escape / Start): Continuar, Reiniciar nivel y Salir.
/// </summary>
public class MenuPausa : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Panel del menú (se activa al pausar)")]
    public GameObject panel;
    [Tooltip("Botón Continuar")]
    public Button botonContinuar;
    [Tooltip("Botón Reiniciar nivel")]
    public Button botonReiniciar;
    [Tooltip("Botón Salir")]
    public Button botonSalir;

    private InputAction pausaAction;

    private void Awake()
    {
        pausaAction = InputSystem.actions?.FindAction("Pausa");
        if (pausaAction == null)
            Debug.LogError("MenuPausa: falta la acción 'Pausa' en las Input Actions del proyecto.", this);

        if (botonContinuar != null) botonContinuar.onClick.AddListener(() => Pausar(false));
        if (botonReiniciar != null) botonReiniciar.onClick.AddListener(GestorNivel.ReiniciarNivel);
        if (botonSalir != null) botonSalir.onClick.AddListener(GestorNivel.SalirDelJuego);
        if (panel != null) panel.SetActive(false);
    }

    private void Update()
    {
        if (pausaAction == null || !pausaAction.WasPressedThisFrame()) return;

        bool terminado = GestorNivel.Instancia != null && GestorNivel.Instancia.Terminado;
        if (terminado && !ControlTiempo.EnPausa) return;
        Pausar(!ControlTiempo.EnPausa);
    }

    public void Pausar(bool pausar)
    {
        ControlTiempo.Pausar(pausar);
        if (panel != null) panel.SetActive(pausar);
        if (pausar && botonContinuar != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(botonContinuar.gameObject);
    }

    private void OnDestroy()
    {
        // Si la escena se descarga en pausa, el juego no debe quedarse congelado
        if (ControlTiempo.EnPausa) ControlTiempo.Pausar(false);
    }
}
