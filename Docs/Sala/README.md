# Dirección visual de 23 al Filo

## Recorrido

Desde `00_Bootstrap`, elegir **Nueva partida**. La entrada muestra el tapete bajo la lámpara, el respaldo que marca dónde sentarse y el televisor a la derecha. Para tomar asiento, acercarse al respaldo y apuntar al centro de la silla. Al levantarse se recupera la inclinación de exploración.

![Entrada a la sala](Entrada.png)

![Vista desde la mesa](Mesa.png)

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
| Decoración e iluminación local | `Environment/Sala` en la escena | Instancia de `Assets/GameContent/Environment/Sala/Sala.prefab` |

El material de pantalla procesa la vista 3D antes de superponer la interfaz. El menú usa una captura del propio tapete con un degradado para leer los botones. Si se reconstruye la base desde el editor, mantener sincronizadas las medidas de `PhaseOneProjectBuilder`, el prefab y el volumen de interacción.

## Alcance y próxima fase

El arranque conecta la sesión y las preferencias con las escenas. Las reglas de cartas, deuda, presión y objetos permanecen en las capas de dominio y aplicación. En esta iteración las pilas de fichas son decorativas. El reparto, la mano del Dealer y las apuestas visibles corresponden a la fase 4 del [plan del proyecto](../Roadmap).

Para esa fase conviene validar primero el tamaño de los índices de las cartas a 270 píxeles de alto. Después, reservar el centro para las manos y comprobar que los mensajes y las decisiones se lean en 4:3, 16:9 y pantallas panorámicas.
