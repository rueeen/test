using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Estadísticas del nivel al terminarlo.</summary>
public struct ResumenNivel
{
    public int monedas;
    public int monedasTotales;
    public int enemigos;
    public int enemigosTotales;
    public float tiempo;
    public int muertes;
    public float mejorTiempo;
    public bool nuevoRecord;
}

/// <summary>
/// Lleva la cuenta del nivel (monedas, enemigos, tiempo, muertes), guarda el mejor
/// tiempo y avisa del fin de nivel y del Game Over. Singleton ligero: uno por escena.
/// </summary>
[DefaultExecutionOrder(-50)]
public class GestorNivel : MonoBehaviour
{
    public static GestorNivel Instancia { get; private set; }

    [Header("Reglas")]
    [Tooltip("Si está activo, al gastar los intentos se muestra Game Over. Si no, vidas infinitas con checkpoints")]
    public bool usarGameOver = false;
    [Tooltip("Muertes permitidas antes del Game Over (solo con usarGameOver)")]
    public int intentos = 3;

    [Header("Estado (solo lectura)")]
    [Tooltip("Monedas recogidas")]
    public int monedasRecogidas;
    [Tooltip("Monedas que había al empezar")]
    public int monedasTotales;
    [Tooltip("Enemigos derrotados")]
    public int enemigosDerrotados;
    [Tooltip("Enemigos que había al empezar")]
    public int enemigosTotales;
    [Tooltip("Veces que ha muerto el jugador")]
    public int muertes;
    [Tooltip("Segundos de juego")]
    public float tiempoNivel;

    /// <summary>(recogidas, totales)</summary>
    public event Action<int, int> OnMonedasCambiadas;
    public event Action<ResumenNivel> OnNivelCompletado;
    public event Action OnGameOver;

    public bool NivelCompletado { get; private set; }
    public bool EnGameOver { get; private set; }
    public bool Terminado => NivelCompletado || EnGameOver;

    private VidaJugador jugador;

    private string ClaveMejorTiempo => "MejorTiempo_" + SceneManager.GetActiveScene().name;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;
    }

    private void OnEnable()
    {
        Moneda.OnMonedaRecogida += AlRecogerMoneda;
        EnemigoBase.OnEnemigoMuerto += AlMorirEnemigo;
    }

    private void OnDisable()
    {
        Moneda.OnMonedaRecogida -= AlRecogerMoneda;
        EnemigoBase.OnEnemigoMuerto -= AlMorirEnemigo;
        if (jugador != null) jugador.OnMuerte -= AlMorirJugador;
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    private void Start()
    {
        monedasTotales = 0;
        foreach (var moneda in FindObjectsByType<Moneda>(FindObjectsSortMode.None)) monedasTotales += moneda.valor;
        enemigosTotales = FindObjectsByType<EnemigoBase>(FindObjectsSortMode.None).Length;

        jugador = FindFirstObjectByType<VidaJugador>();
        if (jugador != null) jugador.OnMuerte += AlMorirJugador;

        OnMonedasCambiadas?.Invoke(monedasRecogidas, monedasTotales);
    }

    private void Update()
    {
        if (!Terminado) tiempoNivel += Time.deltaTime;
    }

    private void AlRecogerMoneda(Moneda moneda)
    {
        monedasRecogidas += moneda.valor;
        OnMonedasCambiadas?.Invoke(monedasRecogidas, monedasTotales);
    }

    private void AlMorirEnemigo(EnemigoBase enemigo)
    {
        enemigosDerrotados++;
    }

    private void AlMorirJugador()
    {
        muertes++;
        if (!usarGameOver || muertes < intentos || Terminado) return;

        EnGameOver = true;
        // Se avisa antes de que VidaJugador decida reaparecer
        jugador.reaparecerTrasMorir = false;
        StartCoroutine(MostrarGameOver(jugador.tiempoAntesDeReaparecer));
    }

    private IEnumerator MostrarGameOver(float espera)
    {
        yield return new WaitForSeconds(espera);
        OnGameOver?.Invoke();
    }

    /// <summary>Termina el nivel. Lo llama MetaNivel.</summary>
    public void CompletarNivel()
    {
        if (Terminado) return;
        NivelCompletado = true;

        float mejor = PlayerPrefs.GetFloat(ClaveMejorTiempo, float.MaxValue);
        bool record = tiempoNivel < mejor;
        if (record)
        {
            mejor = tiempoNivel;
            PlayerPrefs.SetFloat(ClaveMejorTiempo, mejor);
            PlayerPrefs.Save();
        }

        OnNivelCompletado?.Invoke(new ResumenNivel
        {
            monedas = monedasRecogidas,
            monedasTotales = monedasTotales,
            enemigos = enemigosDerrotados,
            enemigosTotales = enemigosTotales,
            tiempo = tiempoNivel,
            muertes = muertes,
            mejorTiempo = mejor,
            nuevoRecord = record
        });
    }

    public static void ReiniciarNivel()
    {
        ControlTiempo.Pausar(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public static void SalirDelJuego()
    {
        ControlTiempo.Pausar(false);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>Formato mm:ss.cc</summary>
    public static string FormatearTiempo(float segundos)
    {
        int minutos = (int)(segundos / 60f);
        float resto = segundos - minutos * 60f;
        return $"{minutos:00}:{resto:00.00}";
    }
}
