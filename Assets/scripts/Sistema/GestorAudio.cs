using UnityEngine;

/// <summary>
/// Reproduce los efectos de sonido escuchando los eventos del juego.
/// Los clips se asignan en el Inspector; si un campo está vacío, ese sonido no suena.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class GestorAudio : MonoBehaviour
{
    [Header("Efectos")]
    [Tooltip("Al saltar")]
    public AudioClip salto;
    [Tooltip("Al atacar (aunque no acierte)")]
    public AudioClip ataque;
    [Tooltip("Al acertar un golpe a un enemigo")]
    public AudioClip golpe;
    [Tooltip("Al recibir daño el jugador")]
    public AudioClip danio;
    [Tooltip("Al recoger una moneda")]
    public AudioClip moneda;
    [Tooltip("Al morir el jugador")]
    public AudioClip muerte;

    [Header("Volumen")]
    [Tooltip("Volumen general de los efectos")]
    [Range(0f, 1f)] public float volumen = 0.8f;

    private AudioSource fuente;
    private PlayerController controller;
    private AtaqueJugador ataqueJugador;
    private VidaJugador vida;

    private void Awake()
    {
        fuente = GetComponent<AudioSource>();
        fuente.playOnAwake = false;
    }

    private void Start()
    {
        controller = FindFirstObjectByType<PlayerController>();
        if (controller == null) return;
        ataqueJugador = controller.GetComponent<AtaqueJugador>();
        vida = controller.GetComponent<VidaJugador>();

        controller.OnSalto += AlSaltar;
        if (ataqueJugador != null)
        {
            ataqueJugador.OnAtaque += AlAtacar;
            ataqueJugador.OnAcierto += AlAcertar;
        }
        if (vida != null)
        {
            vida.OnDanio += AlRecibirDanio;
            vida.OnMuerte += AlMorir;
        }
        Moneda.OnMonedaRecogida += AlRecogerMoneda;
    }

    private void OnDestroy()
    {
        Moneda.OnMonedaRecogida -= AlRecogerMoneda;
        if (controller != null) controller.OnSalto -= AlSaltar;
        if (ataqueJugador != null)
        {
            ataqueJugador.OnAtaque -= AlAtacar;
            ataqueJugador.OnAcierto -= AlAcertar;
        }
        if (vida != null)
        {
            vida.OnDanio -= AlRecibirDanio;
            vida.OnMuerte -= AlMorir;
        }
    }

    private void AlSaltar() => Reproducir(salto);
    private void AlAtacar() => Reproducir(ataque);
    private void AlAcertar() => Reproducir(golpe);
    private void AlRecibirDanio() => Reproducir(danio);
    private void AlMorir() => Reproducir(muerte);
    private void AlRecogerMoneda(Moneda m) => Reproducir(moneda);

    /// <summary>Reproduce un clip suelto (también se puede usar desde otros scripts).</summary>
    public void Reproducir(AudioClip clip)
    {
        if (clip != null) fuente.PlayOneShot(clip, volumen);
    }
}
