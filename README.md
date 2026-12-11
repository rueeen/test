# Plataformero 2D — High Forest

Plataformero 2D en Unity **6000.2.0f1** (URP 2D) con el pack *Legacy-Fantasy – High Forest 2.3*.
Un nivel con combate, tres tipos de enemigos, monedas, checkpoints, HUD, menú de pausa y meta.

## Controles

| Acción | Teclado y ratón | Gamepad |
|---|---|---|
| Moverse | A / D o ← / → | Stick izquierdo o cruceta |
| Saltar (mantener = más alto) | Espacio | A / Cruz (botón sur) |
| Atacar | Clic izquierdo o Enter | X / Cuadrado (botón oeste) |
| Sprint | Shift izquierdo | Pulsar stick izquierdo |
| Pausa | Escape | Start |

En los menús se navega con flechas o stick y se confirma con Enter o el botón sur.

## Puesta en marcha

1. Abre `Assets/Scenes/SampleScene.unity`.
2. Ejecuta **Herramientas > Configurar nivel**. La escena del repositorio ya viene configurada, así que solo hace falta si cambias algo o partes de una escena sin configurar.
3. Pulsa Play.

### Qué hace `Herramientas > Configurar nivel`

Es idempotente: lo que ya existe no se duplica ni se sobrescribe, y al terminar muestra un resumen en la consola.

1. Crea las capas `Jugador` y `Enemigos` y ajusta la matriz de colisiones 2D: los enemigos no chocan entre sí.
2. Corta en cuadrícula las hojas de sprites de los enemigos (PPU 16, filtro point) y genera sus clips y AnimatorControllers en `Assets/Animations/Enemigos/`.
3. Añade el Animation Event `EjecutarGolpe` a `Assets/Animations/Player/Attack.anim`, en la mitad del clip.
4. Añade al `Player` los componentes `VidaJugador`, `AtaqueJugador`, `PolvoJugador` (con su sistema de partículas) y `CinemachineImpulseSource`, y un `CinemachineImpulseListener` a la cámara.
5. Crea los prefabs que falten en `Assets/Prefabs/` (Enemigos, Coleccionables, Nivel), el `GestorNivel`, el `GestorAudio`, el `EventSystem` y el Canvas `UI` con HUD, pausa, fin de nivel y Game Over.
6. Coloca enemigos, monedas, pociones de vida, 2 checkpoints y la meta sobre el suelo, usando raycasts. Cada grupo se coloca solo si su raíz (`Enemigos`, `Coleccionables`, `Checkpoints`, `Meta`) está vacía, así que para recolocar un grupo basta con borrar sus hijos.
7. Elimina el objeto vacío `Tilemap (antiguo, vacio)`.

Si faltan los recursos de TextMeshPro, abre la ventana *TMP Importer*. Pulsa **Import TMP Essentials** y vuelve a ejecutar el menú.

## Scripts

### Jugador (`Assets/scripts/Jugador/`)
| Script | Qué hace |
|---|---|
| `PlayerController` | Movimiento con aceleración, salto variable, coyote time, jump buffer, sprint, y bloqueo y desactivación del control. |
| `VidaJugador` | Vida, daño con empuje, invulnerabilidad con parpadeo, muerte animada y reaparición en el checkpoint. |
| `AtaqueJugador` | Ataque con hitbox `OverlapBox` en el frame del evento `EjecutarGolpe`, cooldown, hitstop y sacudida de cámara. |
| `PlayerRespawn` | Punto seguro para las caídas al vacío (que quitan 1 de vida) y punto de checkpoint para tras morir. |
| `PolvoJugador` | Partículas de polvo al aterrizar y al girar en el suelo. |

### Enemigos (`Assets/scripts/Enemigos/`)
| Script | Qué hace |
|---|---|
| `EnemigoBase` | Base común: vida, daño por contacto, parpadeo, empuje, muerte animada y evento `OnEnemigoMuerto`. |
| `EnemigoCaracol` | Patrulla, gira ante paredes y bordes, y se esconde (invulnerable) tras un golpe. |
| `EnemigoJabali` | Patrulla, y si ve al jugador delante se prepara y embiste. |
| `EnemigoAbeja` | Vuelo senoidal sin gravedad, picada hacia el jugador y regreso a su ruta. |

### Sistema (`Assets/scripts/Sistema/`)
| Script | Qué hace |
|---|---|
| `IDaniable` | Interfaz común para recibir daño. |
| `ControlTiempo` | Pausa centralizada (`Time.timeScale`) para que la pausa y el hitstop no se pisen. |
| `GestorNivel` | Cuenta monedas, enemigos, tiempo y muertes; guarda el mejor tiempo en `PlayerPrefs`; Game Over opcional. |
| `Moneda` | Moneda recogible (evento `OnMonedaRecogida`). |
| `CorazonVida` | Poción que recupera 1 de vida sin superar el máximo. |
| `Flotacion` | Animación de flotar y girar de los objetos recogibles. |
| `Checkpoint` | Fija el punto de reaparición tras morir; su runa se ilumina al activarse. |
| `MetaNivel` | Final del nivel: abre el cofre, detiene el input y completa el nivel. |
| `GestorAudio` | Efectos de sonido por eventos; los `AudioClip` se asignan en el Inspector. |
| `ParallaxLayer` | Fondo con parallax infinito sincronizado con Cinemachine. |

### UI (`Assets/scripts/UI/`)
| Script | Qué hace |
|---|---|
| `HUDJuego` | Corazones de vida, contador de monedas y tiempo, actualizados por eventos. |
| `MenuPausa` | Pausa con Escape o Start: Continuar, Reiniciar nivel y Salir. |
| `PantallaFinNivel` | Resumen al completar el nivel (monedas, enemigos, tiempo, mejor tiempo, muertes). |
| `PantallaGameOver` | Pantalla de Game Over, solo si `GestorNivel.usarGameOver` está activo. |

### Editor (`Assets/scripts/Editor/`)
| Script | Qué hace |
|---|---|
| `ConfigurarNivel` | Menú `Herramientas > Configurar nivel` descrito arriba. |

## Ajustes útiles

- **Game Over:** en el objeto `GestorNivel` activa `usarGameOver` y fija `intentos`. Por defecto las vidas son infinitas con checkpoints.
- **Dificultad:** vida y daño están en los prefabs de `Assets/Prefabs/Enemigos/` y en `VidaJugador.vidaMaxima` del `Player`.
- **Mejor tiempo:** se guarda en `PlayerPrefs` con la clave `MejorTiempo_<escena>`.

## Pasos manuales pendientes

- **Sonidos:** el pack no trae audio. Asigna los clips (salto, ataque, golpe, daño, moneda, muerte) en el componente `GestorAudio`.
- **Sprites que no trae el pack:** los corazones del HUD se generaron como sprites propios (`Assets/sprites/Generados/`). La poción de vida y la moneda salen del tileset del pack.
