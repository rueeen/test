using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Ataque cuerpo a cuerpo del jugador. El daño se aplica en el frame del Animation Event
/// "EjecutarGolpe" del clip de ataque; si el clip no lo tiene, tras retrasoGolpe segundos.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class AtaqueJugador : MonoBehaviour
{
    [Header("Golpe")]
    [Tooltip("Daño que hace cada golpe")]
    public int danio = 1;
    [Tooltip("Tamaño de la caja de golpe")]
    public Vector2 tamanoHitbox = new Vector2(1.8f, 1.6f);
    [Tooltip("Centro de la caja respecto a los pies del jugador, mirando a la derecha")]
    public Vector2 desplazamientoHitbox = new Vector2(1.1f, 1.1f);
    [Tooltip("Capas que reciben el golpe")]
    public LayerMask capaEnemigos;
    [Tooltip("Segundos mínimos entre ataques")]
    public float cooldown = 0.45f;
    [Tooltip("Segundos hasta el golpe si el clip no tiene el evento EjecutarGolpe")]
    public float retrasoGolpe = 0.3f;

    [Header("Sensación de impacto")]
    [Tooltip("Segundos que se congela el juego al acertar (hitstop)")]
    public float duracionHitstop = 0.05f;
    [Tooltip("Fuerza de la sacudida de cámara al acertar (necesita CinemachineImpulseSource)")]
    public float fuerzaSacudida = 0.25f;

    public event Action OnAtaque;
    public event Action OnAcierto;

    private PlayerController controller;
    private VidaJugador vida;
    private Animator animator;
    private CinemachineImpulseSource fuenteImpulso;
    private InputAction atacarAction;

    private float contadorCooldown;
    private bool golpePendiente;
    private float temporizadorGolpe;
    private bool usaEventoAnimacion;
    private bool enHitstop;

    private readonly HashSet<IDaniable> golpeados = new HashSet<IDaniable>();
    private readonly List<Collider2D> resultados = new List<Collider2D>();
    private ContactFilter2D filtro;

    private static readonly int ParamAttack = Animator.StringToHash("Attack");
    private const string NombreEvento = "EjecutarGolpe";

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        vida = GetComponent<VidaJugador>();
        animator = GetComponent<Animator>();
        fuenteImpulso = GetComponent<CinemachineImpulseSource>();
        atacarAction = InputSystem.actions?.FindAction("Attack");
        if (atacarAction == null)
            Debug.LogError("AtaqueJugador: falta la acción 'Attack' en las Input Actions del proyecto.", this);

        filtro = new ContactFilter2D { useTriggers = true };
        filtro.SetLayerMask(capaEnemigos);
        usaEventoAnimacion = ClipTieneEvento();
    }

    private bool ClipTieneEvento()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return false;
        foreach (var clip in animator.runtimeAnimatorController.animationClips)
            foreach (var evento in clip.events)
                if (evento.functionName == NombreEvento) return true;
        return false;
    }

    private void Update()
    {
        if (atacarAction == null || ControlTiempo.EnPausa) return;

        if (contadorCooldown > 0f) contadorCooldown -= Time.deltaTime;

        if (golpePendiente && !usaEventoAnimacion)
        {
            temporizadorGolpe -= Time.deltaTime;
            if (temporizadorGolpe <= 0f) EjecutarGolpe();
        }

        if (atacarAction.WasPressedThisFrame() && PuedeAtacar()) Atacar();
    }

    private bool PuedeAtacar()
    {
        return contadorCooldown <= 0f && controller.PuedeControlar && (vida == null || !vida.EstaMuerto);
    }

    private void Atacar()
    {
        contadorCooldown = cooldown;
        golpeados.Clear();
        golpePendiente = true;
        temporizadorGolpe = retrasoGolpe;
        if (animator != null) animator.SetTrigger(ParamAttack);
        OnAtaque?.Invoke();
    }

    /// <summary>Lo llama el Animation Event del clip de ataque.</summary>
    public void EjecutarGolpe()
    {
        if (!golpePendiente) return;
        golpePendiente = false;
        if (vida != null && vida.EstaMuerto) return;

        bool acierto = false;
        Physics2D.OverlapBox(CentroHitbox(), tamanoHitbox, 0f, filtro, resultados);
        foreach (var colision in resultados)
        {
            var objetivo = colision.GetComponentInParent<IDaniable>();
            // HashSet: cada enemigo una sola vez aunque tenga varios colliders
            if (objetivo == null || objetivo is VidaJugador || !golpeados.Add(objetivo)) continue;
            objetivo.RecibirDanio(danio, transform.position);
            acierto = true;
        }

        if (!acierto) return;
        if (fuenteImpulso != null) fuenteImpulso.GenerateImpulse(fuerzaSacudida);
        if (duracionHitstop > 0f && !enHitstop) StartCoroutine(Hitstop());
        OnAcierto?.Invoke();
    }

    private IEnumerator Hitstop()
    {
        if (ControlTiempo.EnPausa) yield break;
        enHitstop = true;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(duracionHitstop);
        // Si se pausó durante el hitstop, la pausa decide el timeScale
        if (!ControlTiempo.EnPausa) Time.timeScale = 1f;
        enHitstop = false;
    }

    private Vector2 CentroHitbox()
    {
        bool derecha = controller == null || controller.mirandoDerecha;
        var desplazamiento = new Vector2(derecha ? desplazamientoHitbox.x : -desplazamientoHitbox.x, desplazamientoHitbox.y);
        return (Vector2)transform.position + desplazamiento;
    }

    private void OnDrawGizmosSelected()
    {
        if (controller == null) controller = GetComponent<PlayerController>();
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.8f);
        Gizmos.DrawWireCube(CentroHitbox(), tamanoHitbox);
    }
}
