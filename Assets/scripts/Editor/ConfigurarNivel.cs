using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Menú Herramientas > Configurar nivel: arma capas, animaciones de enemigos, prefabs,
/// UI y contenido de la escena. Es idempotente: lo que ya existe no se duplica.
/// </summary>
public static class ConfigurarNivel
{
    private const string RutaPack = "Assets/sprites/Legacy-Fantasy - High Forest 2.3/";
    private const string RutaMob = RutaPack + "Mob/";
    private const string RutaTiles = RutaPack + "Assets/Tiles.png";
    private const string RutaRocas = RutaPack + "Assets/Props-Rocks.png";
    private const string RutaHud = RutaPack + "HUD/Base-01.png";
    private const string RutaAnimEnemigos = "Assets/Animations/Enemigos/";
    private const string RutaAtaque = "Assets/Animations/Player/Attack.anim";
    private const string RutaPrefabs = "Assets/Prefabs/";
    private const string RutaGenerados = "Assets/sprites/Generados/";
    private const string RutaSinFriccion = "Assets/Physics/PlayerSinFriccion.physicsMaterial2D";
    private const string RutaMaterialPolvo = "Assets/Materials/Polvo.mat";
    private const string NombreTilemapAntiguo = "Tilemap (antiguo, vacio)";
    private const int Ppu = 16;

    private static readonly string[] SpritesCofreCerrado = { "Tiles_347", "Tiles_348", "Tiles_365", "Tiles_366" };
    private static readonly string[] SpritesCofreAbierto = { "Tiles_349", "Tiles_350", "Tiles_367", "Tiles_368" };

    private static StringBuilder resumen;

    private struct Prefabs
    {
        public GameObject caracol, jabali, abeja, moneda, corazon, checkpoint, meta;
    }

    [MenuItem("Herramientas/Configurar nivel")]
    public static void Ejecutar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Configurar nivel", "Sal del modo Play antes de configurar el nivel.", "Aceptar");
            return;
        }

        resumen = new StringBuilder("Configurar nivel terminado:\n");
        try
        {
            int capaJugador = AsegurarCapa("Jugador");
            int capaEnemigos = AsegurarCapa("Enemigos");
            ConfigurarColisiones(capaJugador, capaEnemigos);

            var controladores = CrearAnimacionesEnemigos();
            AgregarEventoAtaque();
            ConfigurarJugador(capaJugador, capaEnemigos);

            var prefabs = CrearPrefabs(capaJugador, capaEnemigos, controladores);
            AsegurarGestorNivel();
            CrearUI();
            ColocarContenido(prefabs);
            EliminarTilemapAntiguo();

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
        }
        finally
        {
            Debug.Log(resumen.ToString());
        }
    }

    // ───────────────────────── 1. Capas y colisiones ─────────────────────────

    private static int AsegurarCapa(string nombre)
    {
        int existente = LayerMask.NameToLayer(nombre);
        if (existente >= 0) return existente;

        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var capas = tagManager.FindProperty("layers");
        for (int i = 8; i < 32; i++)
        {
            var capa = capas.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(capa.stringValue)) continue;
            capa.stringValue = nombre;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            resumen.AppendLine($"- Capa '{nombre}' creada ({i})");
            return i;
        }
        throw new System.InvalidOperationException("No quedan capas libres para " + nombre);
    }

    private static void ConfigurarColisiones(int capaJugador, int capaEnemigos)
    {
        int capaSuelo = LayerMask.NameToLayer("Ground");
        var ajustes = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Physics2DSettings.asset")[0]);
        var matriz = ajustes.FindProperty("m_LayerCollisionMatrix");

        void Fijar(int a, int b, bool chocan)
        {
            foreach (var (fila, columna) in new[] { (a, b), (b, a) })
            {
                var elemento = matriz.GetArrayElementAtIndex(fila);
                uint valor = elemento.uintValue;
                elemento.uintValue = chocan ? valor | (1u << columna) : valor & ~(1u << columna);
            }
        }

        Fijar(capaEnemigos, capaEnemigos, false);
        Fijar(capaEnemigos, capaJugador, true);
        if (capaSuelo >= 0)
        {
            Fijar(capaEnemigos, capaSuelo, true);
            Fijar(capaJugador, capaSuelo, true);
        }
        ajustes.ApplyModifiedPropertiesWithoutUndo();
        resumen.AppendLine("- Matriz 2D: Enemigos no chocan entre sí; sí con Jugador y Ground");
    }

    // ───────────────────────── 2. Sprites y animaciones de enemigos ─────────────────────────

    private static Dictionary<string, RuntimeAnimatorController> CrearAnimacionesEnemigos()
    {
        var abajo = new Vector2(0.5f, 0f);
        var centro = new Vector2(0.5f, 0.5f);
        var resultado = new Dictionary<string, RuntimeAnimatorController>
        {
            ["Caracol"] = CrearControlador("Caracol", new[]
            {
                ("Caminar", Cortar(RutaMob + "Snail/walk-Sheet.png", 48, 32, abajo), 8f, true),
                ("Esconder", Cortar(RutaMob + "Snail/Hide-Sheet.png", 48, 32, abajo), 16f, false),
                ("Muerte", Cortar(RutaMob + "Snail/Dead-Sheet.png", 48, 32, abajo), 12f, false),
            }),
            ["Jabali"] = CrearControlador("Jabali", new[]
            {
                ("Caminar", Cortar(RutaMob + "Boar/Walk/Walk-Base-Sheet.png", 48, 32, abajo), 10f, true),
                ("Reposo", Cortar(RutaMob + "Boar/Idle/Idle-Sheet.png", 48, 32, abajo), 6f, true),
                ("Correr", Cortar(RutaMob + "Boar/Run/Run-Sheet.png", 48, 32, abajo), 14f, true),
                ("Muerte", Cortar(RutaMob + "Boar/Hit-Vanish/Hit-Sheet.png", 48, 32, abajo), 8f, false),
            }),
            ["Abeja"] = CrearControlador("Abeja", new[]
            {
                ("Volar", Cortar(RutaMob + "Small Bee/Fly/Fly-Sheet.png", 64, 64, centro), 12f, true),
                ("Ataque", Cortar(RutaMob + "Small Bee/Attack/Attack-Sheet.png", 64, 64, centro), 12f, true),
                ("Golpe", Cortar(RutaMob + "Small Bee/Hit/Hit-Sheet.png", 64, 64, centro), 12f, true),
            }),
        };
        resumen.AppendLine("- Animaciones y controladores en " + RutaAnimEnemigos);
        return resultado;
    }

    /// <summary>Corta la hoja en celdas fijas (si no lo está ya) y devuelve los sprites en orden.</summary>
    private static Sprite[] Cortar(string ruta, int ancho, int alto, Vector2 pivote)
    {
        var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
        var textura = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        int columnas = textura.width / ancho;
        int filas = textura.height / alto;

        var fabrica = new SpriteDataProviderFactories();
        fabrica.Init();
        var proveedor = fabrica.GetSpriteEditorDataProviderFromObject(importador);
        proveedor.InitSpriteEditorDataProvider();
        var actuales = proveedor.GetSpriteRects().OrderBy(r => -r.rect.y).ThenBy(r => r.rect.x).ToArray();

        var esperados = new List<Rect>();
        for (int f = 0; f < filas; f++)
            for (int c = 0; c < columnas; c++)
                esperados.Add(new Rect(c * ancho, textura.height - (f + 1) * alto, ancho, alto));

        bool cortado = actuales.Length == esperados.Count &&
                       actuales.Select((r, i) => r.rect == esperados[i] && r.alignment == SpriteAlignment.Custom && r.pivot == pivote).All(x => x);
        bool importado = importador.spritePixelsPerUnit == Ppu && importador.filterMode == FilterMode.Point &&
                         importador.textureCompression == TextureImporterCompression.Uncompressed;
        if (!cortado || !importado)
        {
            string nombreBase = Path.GetFileNameWithoutExtension(ruta);
            var nuevos = new SpriteRect[esperados.Count];
            for (int i = 0; i < esperados.Count; i++)
            {
                // Reutiliza los IDs existentes para no romper referencias
                var r = i < actuales.Length ? actuales[i] : new SpriteRect { spriteID = GUID.Generate() };
                r.name = $"{nombreBase}_{i}";
                r.rect = esperados[i];
                r.alignment = SpriteAlignment.Custom;
                r.pivot = pivote;
                r.border = Vector4.zero;
                nuevos[i] = r;
            }
            proveedor.SetSpriteRects(nuevos);
            var nombres = proveedor.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nombres?.SetNameFileIdPairs(nuevos.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            proveedor.Apply();

            importador.textureType = TextureImporterType.Sprite;
            importador.spriteImportMode = SpriteImportMode.Multiple;
            importador.spritePixelsPerUnit = Ppu;
            importador.filterMode = FilterMode.Point;
            importador.textureCompression = TextureImporterCompression.Uncompressed;
            importador.mipmapEnabled = false;
            importador.SaveAndReimport();
        }

        return AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>()
            .OrderBy(s => -s.rect.y).ThenBy(s => s.rect.x).ToArray();
    }

    private static RuntimeAnimatorController CrearControlador(string enemigo, (string estado, Sprite[] frames, float fps, bool bucle)[] estados)
    {
        string carpeta = RutaAnimEnemigos + enemigo + "/";
        AsegurarCarpeta(carpeta);

        string rutaControlador = carpeta + enemigo + ".controller";
        var controlador = AssetDatabase.LoadAssetAtPath<AnimatorController>(rutaControlador);
        if (controlador == null) controlador = AnimatorController.CreateAnimatorControllerAtPath(rutaControlador);
        var maquina = controlador.layers[0].stateMachine;

        AnimatorState primero = null;
        foreach (var (estado, frames, fps, bucle) in estados)
        {
            var clip = CrearClip(carpeta + estado + ".anim", frames, fps, bucle);
            var nodo = maquina.states.Select(s => s.state).FirstOrDefault(s => s.name == estado);
            if (nodo == null) nodo = maquina.AddState(estado);
            nodo.motion = clip;
            if (primero == null) primero = nodo;
        }
        maquina.defaultState = primero;
        EditorUtility.SetDirty(controlador);
        return controlador;
    }

    private static AnimationClip CrearClip(string ruta, Sprite[] frames, float fps, bool bucle)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, ruta);
        }
        clip.ClearCurves();
        clip.frameRate = fps;

        // Una clave por frame y otra al final para que el último dure lo mismo que los demás
        var claves = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i <= frames.Length; i++)
            claves[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[Mathf.Min(i, frames.Length - 1)] };
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), claves);

        var ajustes = AnimationUtility.GetAnimationClipSettings(clip);
        ajustes.loopTime = bucle;
        AnimationUtility.SetAnimationClipSettings(clip, ajustes);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    // ───────────────────────── 3. Evento de golpe en el ataque ─────────────────────────

    private static void AgregarEventoAtaque()
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(RutaAtaque);
        if (clip == null)
        {
            resumen.AppendLine("- AVISO: no se encontró " + RutaAtaque + " (se usará retrasoGolpe)");
            return;
        }
        var eventos = AnimationUtility.GetAnimationEvents(clip).ToList();
        if (eventos.Any(e => e.functionName == "EjecutarGolpe")) return;

        eventos.Add(new AnimationEvent { functionName = "EjecutarGolpe", time = clip.length * 0.5f });
        AnimationUtility.SetAnimationEvents(clip, eventos.ToArray());
        EditorUtility.SetDirty(clip);
        resumen.AppendLine($"- Evento EjecutarGolpe añadido a Attack.anim en {clip.length * 0.5f:F2}s");
    }

    // ───────────────────────── 4. Jugador y cámara ─────────────────────────

    private static void ConfigurarJugador(int capaJugador, int capaEnemigos)
    {
        var controller = Object.FindFirstObjectByType<PlayerController>();
        if (controller == null)
        {
            resumen.AppendLine("- AVISO: no hay PlayerController en la escena");
            return;
        }
        var jugador = controller.gameObject;
        Undo.RecordObject(jugador, "Configurar jugador");
        jugador.tag = "Player";
        jugador.layer = capaJugador;

        Asegurar<VidaJugador>(jugador);
        var ataque = Asegurar<AtaqueJugador>(jugador);
        ataque.capaEnemigos = 1 << capaEnemigos;
        EditorUtility.SetDirty(ataque);

        bool impulsoNuevo = jugador.GetComponent<CinemachineImpulseSource>() == null;
        var impulso = Asegurar<CinemachineImpulseSource>(jugador);
        if (impulsoNuevo)
        {
            impulso.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            impulso.ImpulseDefinition.ImpulseDuration = 0.15f;
            impulso.DefaultVelocity = new Vector3(0.3f, -1f, 0f);
            EditorUtility.SetDirty(impulso);
        }

        ConfigurarPolvo(jugador);

        var camara = Object.FindFirstObjectByType<CinemachineCamera>();
        if (camara != null)
        {
            var escucha = Asegurar<CinemachineImpulseListener>(camara.gameObject);
            escucha.Use2DDistance = true;
            EditorUtility.SetDirty(escucha);
        }
        resumen.AppendLine("- Player: tag Player, capa Jugador, VidaJugador, AtaqueJugador, PolvoJugador, CinemachineImpulseSource; ImpulseListener en la cámara");
    }

    private static void ConfigurarPolvo(GameObject jugador)
    {
        var polvo = Asegurar<PolvoJugador>(jugador);
        if (polvo.particulas != null) return;

        var go = new GameObject("Polvo");
        go.transform.SetParent(jugador.transform, false);
        Undo.RegisterCreatedObjectUndo(go, "Crear polvo");
        var ps = go.AddComponent<ParticleSystem>();

        var principal = ps.main;
        principal.duration = 1f;
        principal.loop = true;
        principal.playOnAwake = true;
        principal.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        principal.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
        principal.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
        principal.startColor = new Color(0.86f, 0.8f, 0.64f, 0.85f);
        principal.gravityModifier = -0.1f;
        principal.simulationSpace = ParticleSystemSimulationSpace.World;
        principal.maxParticles = 60;

        var emision = ps.emission;
        emision.rateOverTime = 0f;

        // Cono hacia arriba y abierto: el polvo sale hacia los lados
        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Cone;
        forma.rotation = new Vector3(-90f, 0f, 0f);
        forma.angle = 75f;
        forma.radius = 0.35f;

        var gradiente = new Gradient();
        gradiente.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        var color = ps.colorOverLifetime;
        color.enabled = true;
        color.color = gradiente;

        var tamano = ps.sizeOverLifetime;
        tamano.enabled = true;
        tamano.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.4f));

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = MaterialPolvo();
        renderer.sortingLayerName = "Personaje";
        renderer.sortingOrder = 1;

        polvo.particulas = ps;
        EditorUtility.SetDirty(polvo);
    }

    private static Material MaterialPolvo()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterialPolvo);
        if (material != null) return material;

        var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) return MaterialSprites();
        AsegurarCarpeta("Assets/Materials/");
        // Sin textura: cuadrados de color sólido, acordes al pixel art
        material = new Material(shader);
        AssetDatabase.CreateAsset(material, RutaMaterialPolvo);
        return material;
    }

    // ───────────────────────── 5. Prefabs ─────────────────────────

    private static Prefabs CrearPrefabs(int capaJugador, int capaEnemigos, Dictionary<string, RuntimeAnimatorController> controladores)
    {
        AsegurarCarpeta(RutaPrefabs + "Enemigos/");
        AsegurarCarpeta(RutaPrefabs + "Coleccionables/");
        AsegurarCarpeta(RutaPrefabs + "Nivel/");

        var material = MaterialSprites();
        var sinFriccion = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(RutaSinFriccion);
        int mascaraSuelo = LayerMask.GetMask("Ground");
        int mascaraJugador = 1 << capaJugador;

        var p = new Prefabs();

        // Caracol
        p.caracol = ObtenerPrefab(RutaPrefabs + "Enemigos/Caracol.prefab", () =>
        {
            var caracol = NuevoEnemigo<EnemigoCaracol>("Caracol", capaEnemigos, controladores["Caracol"], material, sinFriccion, 3f);
            var cajaCaracol = caracol.AddComponent<BoxCollider2D>();
            cajaCaracol.size = new Vector2(1.6f, 1.3f);
            cajaCaracol.offset = new Vector2(0f, 0.65f);
            var datosCaracol = caracol.GetComponent<EnemigoCaracol>();
            datosCaracol.capaSuelo = mascaraSuelo;
            datosCaracol.vidaMaxima = 2;
            return caracol;
        });

        // Jabalí
        p.jabali = ObtenerPrefab(RutaPrefabs + "Enemigos/Jabali.prefab", () =>
        {
            var jabali = NuevoEnemigo<EnemigoJabali>("Jabali", capaEnemigos, controladores["Jabali"], material, sinFriccion, 5f);
            var cajaJabali = jabali.AddComponent<BoxCollider2D>();
            cajaJabali.size = new Vector2(2.3f, 1.5f);
            cajaJabali.offset = new Vector2(-0.1f, 0.75f);
            var datosJabali = jabali.GetComponent<EnemigoJabali>();
            datosJabali.capaSuelo = mascaraSuelo;
            datosJabali.capaJugador = mascaraJugador;
            datosJabali.vidaMaxima = 3;
            return jabali;
        });

        // Abeja
        p.abeja = ObtenerPrefab(RutaPrefabs + "Enemigos/Abeja.prefab", () =>
        {
            var abeja = NuevoEnemigo<EnemigoAbeja>("Abeja", capaEnemigos, controladores["Abeja"], material, sinFriccion, 1f);
            abeja.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var circuloAbeja = abeja.AddComponent<CircleCollider2D>();
            circuloAbeja.isTrigger = true;
            circuloAbeja.radius = 0.6f;
            circuloAbeja.offset = new Vector2(0f, -0.1f);
            var datosAbeja = abeja.GetComponent<EnemigoAbeja>();
            datosAbeja.capaSuelo = mascaraSuelo;
            datosAbeja.capaJugador = mascaraJugador;
            datosAbeja.vidaMaxima = 1;
            datosAbeja.estadoMuerte = "Golpe";
            return abeja;
        });

        // Moneda
        p.moneda = ObtenerPrefab(RutaPrefabs + "Coleccionables/Moneda.prefab", () =>
        {
            var moneda = new GameObject("Moneda");
            moneda.AddComponent<CircleCollider2D>().radius = 0.4f;
            moneda.AddComponent<Moneda>();
            moneda.AddComponent<Flotacion>();
            NuevoVisual("Visual", moneda.transform, SpriteTile("Tiles_424"), material, "Decoracion", 50, new Vector3(0f, 0.5f, 0f), 1.6f);
            return moneda;
        });

        // Corazón (poción roja del pack)
        p.corazon = ObtenerPrefab(RutaPrefabs + "Coleccionables/CorazonVida.prefab", () =>
        {
            var corazon = new GameObject("CorazonVida");
            corazon.AddComponent<CircleCollider2D>().radius = 0.45f;
            corazon.AddComponent<CorazonVida>();
            corazon.AddComponent<Flotacion>().velocidadGiro = 0f;
            NuevoVisual("Visual", corazon.transform, SpriteTile("Tiles_445"), material, "Decoracion", 50, new Vector3(0f, 0.6f, 0f), 1.5f);
            return corazon;
        });

        // Checkpoint: piedra con una runa que se ilumina
        p.checkpoint = ObtenerPrefab(RutaPrefabs + "Nivel/Checkpoint.prefab", () =>
        {
            var checkpoint = new GameObject("Checkpoint");
            var cajaCheckpoint = checkpoint.AddComponent<BoxCollider2D>();
            cajaCheckpoint.size = new Vector2(1.6f, 3f);
            cajaCheckpoint.offset = new Vector2(0f, 1.5f);
            var piedra = NuevoVisual("Piedra", checkpoint.transform, SpriteRocas("Props-Rocks_25"), material, "Decoracion", 20, Vector3.zero, 1f);
            ApoyarEnSuelo(piedra);
            var runa = NuevoVisual("Runa", checkpoint.transform, SpriteRocas("Props-Rocks_48"), material, "Decoracion", 21, Vector3.zero, 0.75f);
            runa.transform.localPosition = piedra.bounds.center - runa.bounds.center;
            var datosCheckpoint = checkpoint.AddComponent<Checkpoint>();
            datosCheckpoint.spriteRenderer = runa;
            datosCheckpoint.colorInactivo = new Color(0.25f, 0.25f, 0.3f, 1f);
            return checkpoint;
        });

        // Meta: cofre de 2x2 tiles que se abre
        p.meta = ObtenerPrefab(RutaPrefabs + "Nivel/MetaNivel.prefab", () =>
        {
            var meta = new GameObject("MetaNivel");
            var cajaMeta = meta.AddComponent<BoxCollider2D>();
            cajaMeta.size = new Vector2(2f, 2.5f);
            cajaMeta.offset = new Vector2(0f, 1.25f);
            var datosMeta = meta.AddComponent<MetaNivel>();
            datosMeta.visualCerrado = NuevoCofre("Cerrado", meta.transform, SpritesCofreCerrado, material);
            datosMeta.visualAbierto = NuevoCofre("Abierto", meta.transform, SpritesCofreAbierto, material);
            datosMeta.visualAbierto.SetActive(false);
            return meta;
        });

        return p;
    }

    private static GameObject NuevoEnemigo<T>(string nombre, int capa, RuntimeAnimatorController controlador, Material material, PhysicsMaterial2D sinFriccion, float masa) where T : EnemigoBase
    {
        var go = new GameObject(nombre) { layer = capa };
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = material;
        sr.sortingLayerName = "Personaje";
        sr.sortingOrder = -1;
        var primerClip = controlador.animationClips.FirstOrDefault();
        if (primerClip != null)
        {
            var curva = AnimationUtility.GetObjectReferenceCurve(primerClip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
            if (curva != null && curva.Length > 0) sr.sprite = curva[0].value as Sprite;
        }

        var animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = controlador;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.gravityScale = 3f;
        rb.mass = masa;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.sharedMaterial = sinFriccion;

        go.AddComponent<T>();
        return go;
    }

    private static SpriteRenderer NuevoVisual(string nombre, Transform padre, Sprite sprite, Material material, string capaOrden, int orden, Vector3 posicion, float escala)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posicion;
        go.transform.localScale = Vector3.one * escala;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = material;
        sr.sortingLayerName = capaOrden;
        sr.sortingOrder = orden;
        return sr;
    }

    private static void ApoyarEnSuelo(SpriteRenderer sr)
    {
        // Coloca el borde inferior del sprite en y = 0 del padre
        sr.transform.localPosition += Vector3.up * (sr.transform.parent.position.y - sr.bounds.min.y);
    }

    private static GameObject NuevoCofre(string nombre, Transform padre, string[] sprites, Material material)
    {
        var cofre = new GameObject(nombre);
        cofre.transform.SetParent(padre, false);
        // Orden: arriba-izquierda, arriba-derecha, abajo-izquierda, abajo-derecha
        var centros = new[] { new Vector3(-0.5f, 1.5f), new Vector3(0.5f, 1.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) };
        for (int i = 0; i < 4; i++)
        {
            var sr = NuevoVisual("Tile" + i, cofre.transform, SpriteTile(sprites[i]), material, "Decoracion", 30, Vector3.zero, 1f);
            sr.transform.localPosition = centros[i] - (sr.bounds.center - padre.position);
        }
        return cofre;
    }

    /// <summary>Devuelve el prefab si ya existe (respeta los cambios hechos a mano); si no, lo crea.</summary>
    private static GameObject ObtenerPrefab(string ruta, System.Func<GameObject> crear)
    {
        var existente = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (existente != null) return existente;

        var temporal = crear();
        var prefab = PrefabUtility.SaveAsPrefabAsset(temporal, ruta);
        Object.DestroyImmediate(temporal);
        resumen.AppendLine("- Prefab creado: " + ruta);
        return prefab;
    }

    // ───────────────────────── 5b. Gestor y UI ─────────────────────────

    private static void AsegurarGestorNivel()
    {
        if (Object.FindFirstObjectByType<GestorNivel>() == null)
        {
            var go = new GameObject("GestorNivel");
            go.AddComponent<GestorNivel>();
            Undo.RegisterCreatedObjectUndo(go, "Crear GestorNivel");
            resumen.AppendLine("- GestorNivel creado");
        }
        if (Object.FindFirstObjectByType<GestorAudio>() == null)
        {
            var go = new GameObject("GestorAudio");
            go.AddComponent<AudioSource>().playOnAwake = false;
            go.AddComponent<GestorAudio>();
            Undo.RegisterCreatedObjectUndo(go, "Crear GestorAudio");
            resumen.AppendLine("- GestorAudio creado (asigna los AudioClip en el Inspector)");
        }
    }

    private static void CrearUI()
    {
        AsegurarEventSystem();
        if (Object.FindFirstObjectByType<HUDJuego>(FindObjectsInactive.Include) != null) return;

        if (TMP_Settings.instance == null)
        {
            TMP_PackageResourceImporterWindow.ShowPackageImporterWindow();
            resumen.AppendLine("- PENDIENTE: importa 'TMP Essential Resources' en la ventana que se abrió y vuelve a ejecutar Herramientas > Configurar nivel para crear la UI");
            return;
        }

        PrepararSpritesHud();
        var panelMarron = SpriteHud("Base-01_59");
        var panelMadera = SpriteHud("Base-01_67");
        var corazonLleno = SpriteGenerado("Corazon", true);
        var corazonVacio = SpriteGenerado("CorazonVacio", false);

        var canvasGo = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 };
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var escalador = canvasGo.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920, 1080);
        escalador.matchWidthOrHeight = 0.5f;
        Undo.RegisterCreatedObjectUndo(canvasGo, "Crear UI");
        var raiz = canvasGo.transform;

        // HUD
        var hud = NuevoRect("HUD", raiz, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(330, 200));
        NuevaImagen(hud.gameObject, panelMarron, 0.25f);
        var columnaHud = hud.gameObject.AddComponent<VerticalLayoutGroup>();
        columnaHud.padding = new RectOffset(22, 22, 20, 20);
        columnaHud.spacing = 8;
        columnaHud.childControlHeight = columnaHud.childControlWidth = true;
        columnaHud.childForceExpandHeight = columnaHud.childForceExpandWidth = false;

        var filaVida = NuevaFila("Vida", hud, 48);
        var plantilla = NuevoRect("Corazon", filaVida, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48, 48));
        var imagenCorazon = NuevaImagen(plantilla.gameObject, corazonLleno, 1f);
        imagenCorazon.preserveAspect = true;
        Dimensionar(plantilla.gameObject, 48, 48);

        var filaMonedas = NuevaFila("Monedas", hud, 48);
        var iconoMoneda = NuevoRect("Icono", filaMonedas, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48, 48));
        NuevaImagen(iconoMoneda.gameObject, SpriteTile("Tiles_424"), 1f).preserveAspect = true;
        Dimensionar(iconoMoneda.gameObject, 48, 48);
        var textoMonedas = NuevoTexto("Texto", filaMonedas, "0/0", 38, TextAlignmentOptions.Left);
        Dimensionar(textoMonedas.gameObject, 200, 48);

        var filaTiempo = NuevaFila("Tiempo", hud, 48);
        var iconoReloj = NuevoRect("Icono", filaTiempo, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
        NuevaImagen(iconoReloj.gameObject, SpriteHud("Base-01_80"), 1f).preserveAspect = true;
        Dimensionar(iconoReloj.gameObject, 48, 40);
        var textoTiempo = NuevoTexto("Texto", filaTiempo, "00:00.00", 38, TextAlignmentOptions.Left);
        Dimensionar(textoTiempo.gameObject, 200, 48);

        var datosHud = hud.gameObject.AddComponent<HUDJuego>();
        datosHud.contenedorCorazones = filaVida;
        datosHud.plantillaCorazon = imagenCorazon;
        datosHud.corazonLleno = corazonLleno;
        datosHud.corazonVacio = corazonVacio;
        datosHud.textoMonedas = textoMonedas;
        datosHud.textoTiempo = textoTiempo;

        // Pausa
        var pausa = NuevoRect("MenuPausa", raiz, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var (panelPausa, cajaPausa) = NuevoPanel(pausa, "Panel", panelMadera, new Vector2(520, 470));
        NuevoTitulo(cajaPausa, "Pausa");
        var menu = pausa.gameObject.AddComponent<MenuPausa>();
        menu.panel = panelPausa;
        menu.botonContinuar = NuevoBoton(cajaPausa, "Continuar", panelMarron);
        menu.botonReiniciar = NuevoBoton(cajaPausa, "Reiniciar nivel", panelMarron);
        menu.botonSalir = NuevoBoton(cajaPausa, "Salir", panelMarron);
        panelPausa.SetActive(false);

        // Fin de nivel
        var fin = NuevoRect("PantallaFinNivel", raiz, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var (panelFin, cajaFin) = NuevoPanel(fin, "Panel", panelMadera, new Vector2(680, 680));
        NuevoTitulo(cajaFin, "¡Nivel completado!");
        var textoResumen = NuevoTexto("Resumen", cajaFin, "", 34, TextAlignmentOptions.Center);
        Dimensionar(textoResumen.gameObject, 560, 250);
        var pantallaFin = fin.gameObject.AddComponent<PantallaFinNivel>();
        pantallaFin.panel = panelFin;
        pantallaFin.textoResumen = textoResumen;
        pantallaFin.botonReintentar = NuevoBoton(cajaFin, "Reintentar", panelMarron);
        pantallaFin.botonSalir = NuevoBoton(cajaFin, "Salir", panelMarron);
        panelFin.SetActive(false);

        // Game Over
        var gameOver = NuevoRect("PantallaGameOver", raiz, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var (panelGameOver, cajaGameOver) = NuevoPanel(gameOver, "Panel", panelMadera, new Vector2(520, 380));
        NuevoTitulo(cajaGameOver, "Game Over");
        var pantallaGameOver = gameOver.gameObject.AddComponent<PantallaGameOver>();
        pantallaGameOver.panel = panelGameOver;
        pantallaGameOver.botonReintentar = NuevoBoton(cajaGameOver, "Reintentar", panelMarron);
        pantallaGameOver.botonSalir = NuevoBoton(cajaGameOver, "Salir", panelMarron);
        panelGameOver.SetActive(false);

        resumen.AppendLine("- UI creada: HUD, menú de pausa, fin de nivel y Game Over");
    }

    private static void AsegurarEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        // ObjectFactory llama a Reset, que asigna las acciones de UI por defecto
        ObjectFactory.AddComponent<InputSystemUIInputModule>(go);
        Undo.RegisterCreatedObjectUndo(go, "Crear EventSystem");
        resumen.AppendLine("- EventSystem con InputSystemUIInputModule creado");
    }

    private static RectTransform NuevoRect(string nombre, Transform padre, Vector2 anclaMin, Vector2 anclaMax, Vector2 pivote, Vector2 posicion, Vector2 tamano)
    {
        var go = new GameObject(nombre, typeof(RectTransform)) { layer = 5 };
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = anclaMin;
        rt.anchorMax = anclaMax;
        rt.pivot = pivote;
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tamano;
        return rt;
    }

    private static Image NuevaImagen(GameObject go, Sprite sprite, float multiplicadorPixeles)
    {
        var imagen = go.AddComponent<Image>();
        imagen.sprite = sprite;
        if (sprite != null && sprite.border != Vector4.zero)
        {
            imagen.type = Image.Type.Sliced;
            imagen.pixelsPerUnitMultiplier = multiplicadorPixeles;
        }
        return imagen;
    }

    private static void Dimensionar(GameObject go, float ancho, float alto)
    {
        var elemento = go.GetComponent<LayoutElement>();
        if (elemento == null) elemento = go.AddComponent<LayoutElement>();
        elemento.preferredWidth = ancho;
        elemento.preferredHeight = alto;
    }

    private static RectTransform NuevaFila(string nombre, Transform padre, float alto)
    {
        var fila = NuevoRect(nombre, padre, Vector2.zero, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(0, alto));
        var grupo = fila.gameObject.AddComponent<HorizontalLayoutGroup>();
        grupo.spacing = 10;
        grupo.childAlignment = TextAnchor.MiddleLeft;
        grupo.childControlHeight = grupo.childControlWidth = true;
        grupo.childForceExpandHeight = grupo.childForceExpandWidth = false;
        Dimensionar(fila.gameObject, -1, alto);
        return fila;
    }

    private static TextMeshProUGUI NuevoTexto(string nombre, Transform padre, string texto, float tamano, TextAlignmentOptions alineacion)
    {
        var rt = NuevoRect(nombre, padre, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = texto;
        tmp.fontSize = tamano;
        tmp.alignment = alineacion;
        tmp.color = new Color(1f, 0.96f, 0.86f);
        tmp.raycastTarget = false;
        return tmp;
    }

    private static (GameObject panel, Transform caja) NuevoPanel(RectTransform pantalla, string nombre, Sprite fondo, Vector2 tamano)
    {
        var panel = NuevoRect(nombre, pantalla, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        panel.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

        var caja = NuevoRect("Caja", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, tamano);
        NuevaImagen(caja.gameObject, fondo, 0.2f);
        var columna = caja.gameObject.AddComponent<VerticalLayoutGroup>();
        columna.padding = new RectOffset(50, 50, 40, 40);
        columna.spacing = 18;
        columna.childAlignment = TextAnchor.MiddleCenter;
        columna.childControlHeight = columna.childControlWidth = true;
        columna.childForceExpandHeight = columna.childForceExpandWidth = false;
        return (panel.gameObject, caja);
    }

    private static void NuevoTitulo(Transform caja, string texto)
    {
        var titulo = NuevoTexto("Titulo", caja, texto, 56, TextAlignmentOptions.Center);
        titulo.fontStyle = FontStyles.Bold;
        Dimensionar(titulo.gameObject, 420, 80);
    }

    private static Button NuevoBoton(Transform caja, string texto, Sprite fondo)
    {
        var rt = NuevoRect("Boton" + texto.Replace(" ", ""), caja, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 76));
        var imagen = NuevaImagen(rt.gameObject, fondo, 0.25f);
        var boton = rt.gameObject.AddComponent<Button>();
        boton.targetGraphic = imagen;
        var colores = boton.colors;
        colores.normalColor = new Color(0.85f, 0.85f, 0.85f);
        colores.highlightedColor = new Color(1f, 0.92f, 0.65f);
        colores.selectedColor = new Color(1f, 0.92f, 0.65f);
        colores.pressedColor = new Color(0.7f, 0.6f, 0.45f);
        boton.colors = colores;
        Dimensionar(rt.gameObject, 360, 76);
        NuevoTexto("Texto", rt, texto, 34, TextAlignmentOptions.Center);
        return boton;
    }

    // ───────────────────────── 6. Contenido de la escena ─────────────────────────

    private static void ColocarContenido(Prefabs p)
    {
        Physics2D.SyncTransforms();
        var rocas = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(t => t.name.StartsWith("Roca_") || t.name.StartsWith("Pino_") || t.name.StartsWith("Arbusto_"))
            .Select(t => t.position.x).ToList();

        int creados = 0;

        var enemigos = AsegurarRaiz("Enemigos");
        if (enemigos.childCount == 0)
        {
            // Los jabalíes van en los tramos llanos más largos para que la embestida tenga recorrido
            creados += Colocar(p.abeja, enemigos, 13f, 3.5f, rocas, false);
            creados += Colocar(p.jabali, enemigos, 22f, 0f, rocas, false);
            creados += Colocar(p.caracol, enemigos, 32f, 0f, rocas, false);
            creados += Colocar(p.abeja, enemigos, 50f, 3.5f, rocas, false);
            creados += Colocar(p.jabali, enemigos, 71f, 0f, rocas, false);
            creados += Colocar(p.abeja, enemigos, 89.5f, 3.5f, rocas, false);
            creados += Colocar(p.caracol, enemigos, 100f, 0f, rocas, false);
        }

        var coleccionables = AsegurarRaiz("Coleccionables");
        if (coleccionables.childCount == 0)
        {
            // Monedas en grupos (flotan, no tapan la decoración); las de los fosos usan altura fija
            foreach (var x in new[] { 7f, 8f, 9f, 17f, 18.5f, 23f, 24f, 49.5f, 57f, 62f, 67f, 68f, 69f, 82.5f, 85f, 98f, 99f, 109f })
                creados += Colocar(p.moneda, coleccionables, x, 1f, rocas, false);
            foreach (var (x, y) in new[] { (27.5f, 6f), (28.5f, 6.8f), (29.5f, 6f), (76f, 10f), (77f, 10f), (94f, 6.5f) })
                creados += ColocarEn(p.moneda, coleccionables, new Vector2(x, y));

            creados += Colocar(p.corazon, coleccionables, 44f, 0.5f, rocas, true);
            creados += Colocar(p.corazon, coleccionables, 90f, 0.5f, rocas, true);
        }

        var checkpoints = AsegurarRaiz("Checkpoints");
        if (checkpoints.childCount == 0)
        {
            creados += Colocar(p.checkpoint, checkpoints, 39f, 0f, rocas, true);
            creados += Colocar(p.checkpoint, checkpoints, 80.5f, 0f, rocas, true);
        }

        var metaRaiz = AsegurarRaiz("Meta");
        if (metaRaiz.childCount == 0)
        {
            float xMeta = QuitarCofreDecorativo(out bool habiaCofre);
            creados += Colocar(p.meta, metaRaiz, xMeta, 0f, rocas, !habiaCofre);
        }

        resumen.AppendLine($"- Objetos colocados en la escena: {creados}");
    }

    private static Transform AsegurarRaiz(string nombre)
    {
        var existente = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == nombre);
        if (existente != null) return existente.transform;
        var go = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(go, "Crear " + nombre);
        return go.transform;
    }

    /// <summary>Coloca el prefab sobre el suelo en x (más una altura), apartándolo de la decoración si se pide.</summary>
    private static int Colocar(GameObject prefab, Transform padre, float x, float altura, List<float> decoracion, bool evitarDecoracion)
    {
        // Prueba la x pedida y luego a ambos lados: debe haber suelo y, si se pide, nada de decoración cerca
        float[] desplazamientos = evitarDecoracion ? new[] { 0f, 1.2f, -1.2f, 2.4f, -2.4f } : new[] { 0f };
        foreach (float d in desplazamientos)
        {
            float candidata = x + d;
            if (evitarDecoracion && decoracion.Any(dx => Mathf.Abs(dx - candidata) < 0.9f)) continue;
            float? suelo = SueloEn(candidata);
            if (suelo.HasValue) return ColocarEn(prefab, padre, new Vector2(candidata, suelo.Value + altura));
        }

        // Sin hueco libre de decoración: mejor tapar algo que no colocarlo
        float? sueloOriginal = SueloEn(x);
        if (sueloOriginal.HasValue) return ColocarEn(prefab, padre, new Vector2(x, sueloOriginal.Value + altura));

        resumen.AppendLine($"- AVISO: sin suelo en x={x} para {prefab.name}");
        return 0;
    }

    private static float? SueloEn(float x)
    {
        var impacto = Physics2D.Raycast(new Vector2(x, 30f), Vector2.down, 60f, LayerMask.GetMask("Ground"));
        return impacto.collider != null ? impacto.point.y : (float?)null;
    }

    private static int ColocarEn(GameObject prefab, Transform padre, Vector2 posicion)
    {
        var instancia = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        instancia.transform.position = posicion;
        Undo.RegisterCreatedObjectUndo(instancia, "Colocar " + prefab.name);
        return 1;
    }

    /// <summary>Quita el cofre decorativo del final del tilemap y devuelve su x para poner ahí la meta.</summary>
    private static float QuitarCofreDecorativo(out bool habiaCofre)
    {
        const float xPorDefecto = 110f;
        habiaCofre = false;
        var decoracion = GameObject.Find("Decoracion")?.GetComponent<Tilemap>();
        if (decoracion == null) return xPorDefecto;

        var nombres = new HashSet<string>(SpritesCofreCerrado.Concat(SpritesCofreAbierto));
        var celdas = new List<Vector3Int>();
        foreach (var celda in decoracion.cellBounds.allPositionsWithin)
        {
            var sprite = decoracion.GetSprite(celda);
            if (sprite != null && nombres.Contains(sprite.name)) celdas.Add(celda);
        }
        if (celdas.Count == 0) return xPorDefecto;

        int xMax = celdas.Max(c => c.x);
        var cofre = celdas.Where(c => c.x >= xMax - 1).ToList();
        Undo.RecordObject(decoracion, "Quitar cofre decorativo");
        foreach (var celda in cofre) decoracion.SetTile(celda, null);
        habiaCofre = true;
        resumen.AppendLine("- Cofre decorativo del final sustituido por la meta");
        return cofre.Average(c => decoracion.GetCellCenterWorld(c).x);
    }

    // ───────────────────────── 7. Limpieza ─────────────────────────

    private static void EliminarTilemapAntiguo()
    {
        var antiguo = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(t => t.name == NombreTilemapAntiguo);
        if (antiguo == null) return;
        Undo.DestroyObjectImmediate(antiguo.gameObject);
        resumen.AppendLine($"- Eliminado '{NombreTilemapAntiguo}'");
    }

    // ───────────────────────── Utilidades ─────────────────────────

    private static T Asegurar<T>(GameObject go) where T : Component
    {
        var componente = go.GetComponent<T>();
        if (componente != null) return componente;
        return Undo.AddComponent<T>(go);
    }

    private static void AsegurarCarpeta(string ruta)
    {
        string actual = "";
        foreach (var parte in ruta.TrimEnd('/').Split('/'))
        {
            string siguiente = actual.Length == 0 ? parte : actual + "/" + parte;
            if (!AssetDatabase.IsValidFolder(siguiente)) AssetDatabase.CreateFolder(actual, parte);
            actual = siguiente;
        }
    }

    private static Material MaterialSprites()
    {
        var jugador = Object.FindFirstObjectByType<PlayerController>();
        var sr = jugador != null ? jugador.GetComponent<SpriteRenderer>() : null;
        return sr != null ? sr.sharedMaterial : null;
    }

    private static Sprite SpriteTile(string nombre) => BuscarSprite(RutaTiles, nombre);
    private static Sprite SpriteRocas(string nombre) => BuscarSprite(RutaRocas, nombre);
    private static Sprite SpriteHud(string nombre) => BuscarSprite(RutaHud, nombre);

    private static Sprite BuscarSprite(string ruta, string nombre)
    {
        var sprite = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().FirstOrDefault(s => s.name == nombre);
        if (sprite == null) resumen.AppendLine($"- AVISO: no se encontró el sprite {nombre} en {ruta}");
        return sprite;
    }

    /// <summary>Filtro point, sin compresión y bordes de 9-slice para los paneles del HUD.</summary>
    private static void PrepararSpritesHud()
    {
        var importador = (TextureImporter)AssetImporter.GetAtPath(RutaHud);
        var fabrica = new SpriteDataProviderFactories();
        fabrica.Init();
        var proveedor = fabrica.GetSpriteEditorDataProviderFromObject(importador);
        proveedor.InitSpriteEditorDataProvider();
        var rects = proveedor.GetSpriteRects();

        bool cambios = importador.filterMode != FilterMode.Point || importador.textureCompression != TextureImporterCompression.Uncompressed;
        foreach (var r in rects)
        {
            Vector4 borde = r.name == "Base-01_59" ? new Vector4(6, 6, 6, 6) : r.name == "Base-01_67" ? new Vector4(8, 8, 8, 8) : r.border;
            if (borde == r.border) continue;
            r.border = borde;
            cambios = true;
        }
        if (!cambios) return;

        proveedor.SetSpriteRects(rects);
        proveedor.Apply();
        importador.filterMode = FilterMode.Point;
        importador.textureCompression = TextureImporterCompression.Uncompressed;
        importador.SaveAndReimport();
    }

    /// <summary>Corazón de 11x10 píxeles generado (el pack no trae uno).</summary>
    private static Sprite SpriteGenerado(string nombre, bool lleno)
    {
        string ruta = RutaGenerados + nombre + ".png";
        if (!File.Exists(ruta))
        {
            AsegurarCarpeta(RutaGenerados);
            string[] forma =
            {
                "..XXX.XXX..",
                ".XRRRXRRRX.",
                "XRWRRRRRRRX",
                "XRRRRRRRRRX",
                "XRRRRRRRRRX",
                ".XRRRRRRRX.",
                "..XRRRRRX..",
                "...XRRRX...",
                "....XRX....",
                ".....X.....",
            };
            var borde = new Color32(40, 20, 24, 255);
            var relleno = lleno ? new Color32(214, 54, 64, 255) : new Color32(70, 52, 56, 255);
            var brillo = lleno ? new Color32(255, 170, 170, 255) : relleno;
            var textura = new Texture2D(11, 10, TextureFormat.RGBA32, false);
            for (int y = 0; y < 10; y++)
                for (int x = 0; x < 11; x++)
                {
                    char c = forma[9 - y][x];
                    textura.SetPixel(x, y, c == 'X' ? borde : c == 'R' ? relleno : c == 'W' ? brillo : new Color32(0, 0, 0, 0));
                }
            File.WriteAllBytes(ruta, textura.EncodeToPNG());
            Object.DestroyImmediate(textura);
            AssetDatabase.ImportAsset(ruta);

            var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
            importador.textureType = TextureImporterType.Sprite;
            importador.spriteImportMode = SpriteImportMode.Single;
            importador.spritePixelsPerUnit = Ppu;
            importador.filterMode = FilterMode.Point;
            importador.textureCompression = TextureImporterCompression.Uncompressed;
            importador.mipmapEnabled = false;
            importador.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }
}
