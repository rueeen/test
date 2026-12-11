using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD: corazones de vida, monedas y tiempo. Se actualiza por eventos;
/// solo el reloj se refresca cada frame (y únicamente cuando cambia la centésima mostrada).
/// </summary>
public class HUDJuego : MonoBehaviour
{
    [Header("Vida")]
    [Tooltip("Contenedor donde se crean los corazones")]
    public Transform contenedorCorazones;
    [Tooltip("Imagen modelo de un corazón (se clona por cada punto de vida)")]
    public Image plantillaCorazon;
    [Tooltip("Sprite de corazón lleno")]
    public Sprite corazonLleno;
    [Tooltip("Sprite de corazón vacío")]
    public Sprite corazonVacio;

    [Header("Textos")]
    [Tooltip("Texto del contador de monedas")]
    public TMP_Text textoMonedas;
    [Tooltip("Texto del tiempo del nivel")]
    public TMP_Text textoTiempo;

    private readonly List<Image> corazones = new List<Image>();
    private VidaJugador jugador;
    private GestorNivel gestor;
    private int ultimoTiempoMostrado = -1;

    private void Start()
    {
        if (plantillaCorazon != null) plantillaCorazon.gameObject.SetActive(false);

        jugador = FindFirstObjectByType<VidaJugador>();
        if (jugador != null)
        {
            jugador.OnVidaCambiada += ActualizarVida;
            ActualizarVida(jugador.vidaActual, jugador.vidaMaxima);
        }

        gestor = GestorNivel.Instancia;
        if (gestor != null)
        {
            gestor.OnMonedasCambiadas += ActualizarMonedas;
            ActualizarMonedas(gestor.monedasRecogidas, gestor.monedasTotales);
        }
    }

    private void OnDestroy()
    {
        if (jugador != null) jugador.OnVidaCambiada -= ActualizarVida;
        if (gestor != null) gestor.OnMonedasCambiadas -= ActualizarMonedas;
    }

    private void Update()
    {
        if (gestor == null || textoTiempo == null) return;
        int centesimas = Mathf.FloorToInt(gestor.tiempoNivel * 100f);
        if (centesimas == ultimoTiempoMostrado) return;
        ultimoTiempoMostrado = centesimas;
        textoTiempo.text = GestorNivel.FormatearTiempo(gestor.tiempoNivel);
    }

    private void ActualizarVida(int actual, int maxima)
    {
        if (plantillaCorazon == null || contenedorCorazones == null) return;

        while (corazones.Count < maxima)
        {
            var nuevo = Instantiate(plantillaCorazon, contenedorCorazones);
            nuevo.gameObject.SetActive(true);
            corazones.Add(nuevo);
        }
        for (int i = 0; i < corazones.Count; i++)
        {
            corazones[i].gameObject.SetActive(i < maxima);
            corazones[i].sprite = i < actual ? corazonLleno : corazonVacio;
        }
    }

    private void ActualizarMonedas(int recogidas, int totales)
    {
        if (textoMonedas != null) textoMonedas.text = $"{recogidas}/{totales}";
    }
}
