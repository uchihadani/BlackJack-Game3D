# Dirección visual de 23 al Filo

## Recorrido

Desde `00_Bootstrap`, elegir **Nueva partida**. Acercarse al respaldo de la silla, apuntar al centro y pulsar **E**. El Dealer se acerca y apoya las manos sobre el borde del tapete. Para jugar hace falta la sesión que se crea al comenzar la partida desde el menú. Si se abre `10_GameRoom` directamente, se pueden inspeccionar el reposo y la aparición.

![Entrada a la sala](Entrada.png)

![Vista desde la mesa](Mesa.png)

[Ver los diez clips del Dealer en tres manos grabadas en Unity](Dealer.mp4)

Elegí la apuesta con **Subir** y **Bajar**, y confirmá con **Repartir**. **Todo** apuesta el saldo disponible. Podés usar el mouse, las flechas y Enter o la navegación del mando. **Pedir** suma una carta. **Plantarse** cede el turno al Dealer. El objetivo es llegar a 23 sin pasarse.

Con **Esc** se congela la animación. **Q** permite levantarse. Al volver a la silla se recuperan las cartas y cualquier decisión pendiente, sin repetir la apuesta. En el mando, el botón sur sirve para sentarse y el botón este para levantarse.

![Menú principal](Portada.png)

## Qué condicionaba la vista

La cámara original arrancaba de frente a la silla. En coordenadas de la escena, el respaldo llega a 6,15 y la vista de pie estaba a 5,42. Al sentarse, los ojos quedaban a 4,77 frente a un tapete de 4,18. La combinación ocultaba la mesa al entrar y reducía el espacio de juego a una franja al sentarse.

La sala conserva sus modelos y texturas. La lámpara concentra la luz sobre el paño verde y las luces de apoyo separan del fondo la radio, el televisor y la tienda. La marquesina de ámbar, los rombos y el ojo de fósforo verde identifican la sala incluso de lejos.

## Ajustes en Unity

| Elemento | Dónde ajustarlo | Valor de partida |
| --- | --- | --- |
| Entrada | `10_GameRoom`, objetos `PlayerSpawn` y `PlayerRig` | Posición (4.8, 3.02, 39), giro de 224° |
| Mirada inicial | `PlayerRig.prefab`, objeto `CameraPivot` | 11° hacia abajo, campo vertical de 60° |
| Altura sobre el suelo | `PlayerModeController` en el prefab | 4,6 de pie y 3,55 en la silla |
| Inclinación al sentarse | `PlayerModeController.seatedPitch` | 19° hacia abajo |
| Imagen 3D | `PixelRenderTexture` y `PixelViewport` | 480 × 270 en 16:9, altura fija y ancho adaptable, filtrado puntual |
| Sombreado y tramado | `Sala/PixelDisplay.mat` | Intensidad de borde 0,45 y 40 niveles de color |
| Decoración e iluminación local | `Environment/Sala` en la escena | La marquesina se eleva a 11,1 para despejar la silueta desde la silla |
| Dealer | `Assets/Prefabs/DealerAnimation/Dealer.prefab` | Origen del paño en (−0.287, 4.18, 24.51). La instancia referencia al `PlayerModeController` de la sala |
| Cartas y materiales | `Assets/GameContent/Dealer` | El atlas contiene cuatro filas de palos. La quinta incluye el dorso y el 1 fijo de Miau |

El material de pantalla procesa la vista 3D antes de superponer la interfaz. El menú usa una captura del propio tapete con un degradado para leer los botones. Si se reconstruye la base desde el editor, mantener sincronizadas las medidas de `PhaseOneProjectBuilder`, el prefab y el volumen de interacción.

## El Dealer

El cubo y los guantes pertenecen a `AnimacionDealer.fbx`. El ojo de fósforo del televisor reaparece en el mascarón y en el dorso. La cornamenta usa el hierro, el latón y el ámbar de la sala. El violeta señala una oferta o tensión y el rojo acompaña una derrota o una crisis. Al ganar, incluso con un 23 inicial, el ojo y los guantes se vuelven azules. La máscara conserva su color.

### Material revisado en las ramas

| Rama al integrar el Dealer | Qué se aprovechó |
| --- | --- |
| `main` (`db893f4`) y `Animations_and_model3d` (`3d99490`) | Ambas tenían el mismo árbol de archivos, incluido el modelo con diez clips. Se conserva el FBX original como dependencia del prefab. |
| `FedeBurnierotto` (`47ac827`) y `visual/sala-pixel-art` (`0a3b12a`) | Las dos versiones de la sala coincidían. Se mantuvieron la cámara, el tramado, los materiales y los objetos de la mesa. |
| `UI` (`52ab359`) | El prototipo de UI Toolkit ya estaba integrado. La mesa usa el sistema de botones y el EventSystem de la escena jugable. |
| `AssetsySprites` (`608c9b2`) | Aporta la lupa y la moneda. Ambos modelos quedan disponibles en esa rama para la presentación de objetos. |

### Flujo de animación

`DealerTable` coordina la animación con la información pública de la sesión. `DealerActor` mezcla los estados de `Dealer.controller` por nombre. Cada estado usa el nombre de su clip. `DealerCards` anima las dos filas y el volteo de la carta oculta. Las decisiones, el cálculo del total y los pagos siguen en la sesión.

| Momento | Clip del FBX | Segundo del [video](Dealer.mp4) |
| --- | --- | --- |
| Explorar | `Idle` | 0 |
| Sentarse | `Aparicion_Dealer` | 4,4 |
| Confirmar la apuesta | `Inicio_Mano` | 7,2 |
| Repartir | `Reparto_Cartas` | 8,5 |
| Esperar la decisión | `Espera_decision_de_reparto` | 10,5 |
| Ofrecer una carta | `Aparicion_Carta` | 12,1 |
| Sostener la oferta | `Estatico_aparicion_Carta` | 13,3 |
| Entregar una carta adicional | `Reparto_otra_carta_mas` | 16 |
| Victoria del jugador | `Dealer_molesto_jugadorGana` | 16,6 y 37,2 |
| Derrota del jugador | `Risa_Dealer_pierdeJugador` | 27,9 |

Las dos esperas tienen muy poco movimiento en el FBX. Al decidir si pedir o plantarse, el Dealer mantiene la última pose del reparto. Mientras sostiene una oferta, la pose se reproduce en bucle.

En `10_GameRoom`, el componente `DealerRoomFeedback` de `Luz de la mesa` sigue la mano que reparte. El tapete se atenúa durante la oferta y el resplandor del letrero acompaña la risa. Las fichas saltan al bajar la mano del Dealer después de una victoria. La pausa congela estos efectos y levantarse restablece las luces y las fichas.

En Test Runner, `DealerTablePlayModeTests` verifica los clips y el encuadre con semillas fijas. La 0 interrumpe el reparto con Apagón. La 10 da un 23 inicial. La 13 presenta Tercer ojo durante el turno del Dealer. Con la 15, pedir lleva a una derrota y plantarse a una victoria.

Las pilas de fichas siguen siendo decorativas. La mesa permite jugar manos, resolver ofertas, cerrar rondas y saldar la deuda completa cuando hay fondos. La administración de objetos, los pagos parciales y la tienda quedan fuera de esta integración.
