# Trazabilidad — requisito ↔ responsable ↔ código ↔ prueba

Tabla viva: se actualiza en el PR que implementa cada requisito.
Estado: ⬜ pendiente · 🟨 en progreso · ✅ hecho y probado.

## Requisitos funcionales

| ID | Requisito | Responsable | Dónde vive | Prueba | Estado |
| --- | --- | --- | --- | --- | --- |
| RF-01 | Sala con código y QR | Piero | `server/src/rooms/`, `server/src/index.js`, `unity/.../Net/` | CU-01 (`relay.test.js`, `GameLinkTests`) | 🟨 servidor y Unity listos (QR en `RoomQrLoader`); la sala se ve en la TV cuando falta el mando, al empezar una partida y en el menú (`RoomView`, escena `MainMenu`); falta probarlo con celular |
| RF-02 | Conexión por QR sin instalar | Santiago | `controller/public/` | CU-02 (`room-code.test.js`) | 🟨 mando listo; falta probarlo desde un celular |
| RF-03 | Permiso de sensores | Santiago | `controller/public/js/sensors.js` | CU-03 | 🟨 implementado; falta probar el permiso en un iPhone real |
| RF-04 | Envío de orientación y aceleración | Piero | `controller/public/js/`, `server/src/relay/`, `server/src/validation/` | CU-02 (`relay.test.js`, `socketio-transport.test.js`, `tests/validation/rf-04-*.test.js`) | 🟨 mando, relay y validación listos; falta probarlo desde un celular |
| RF-05 | Calibración y recentrado | Santiago (mando) / Piero (Unity) | `controller/public/js/calibration.js`, `unity/.../Gestures/` | CU-03, CU-07 (`calibration.test.js`, `GestureRecognizerTests`) | 🟨 las dos mitades listas; falta probarlas juntas |
| RF-06 | Reconocimiento de 5 gestos | Piero | `unity/.../Gestures/` | CU-06 (`GestureRecognizerTests`) | 🟨 probado con datos simulados; falta ajustar umbrales con celular real |
| RF-07 | Estado de conexión y reconexión | Piero | `unity/.../Net/`, `server/src/relay/`, `controller/public/js/connection.js` | CU-08 (`relay.test.js`, `GameLinkTests`) | 🟨 servidor, cliente Unity y mando listos; `GameRunner` pausa y retoma con `pad_state` (`SessionBridgeTests`); falta probarlo con celular |
| RF-08 | Menús navegados desde el mando | Santiago | `controller/public/js/main.js`, `docs/ux/`, `unity/Assets/UI/` | CU-04 (`FocusListTests`) | 🟨 mando y diseño listos; en Unity, los menús de pausa, resultados, elegir juego y dificultad se manejan inclinando (`SessionScreensView`, `MenuScreensView`); en Dificultad, pausa vuelve a elegir juego; falta probarlo con celular |
| RF-09 | Elegir minijuego y dificultad | Piero | `unity/.../Games/Core/GameMenu.cs`, `unity/.../Games/Unity/MinigameRegistry.cs`, `unity/Assets/UI/Scripts/MenuScreensView.cs` | CU-05 (`MinigameCatalogTests`, `GameMenuTests`, `MinigameRegistryTests`, `MenuFlowTests`) | 🟨 escena `MainMenu` (primera del build): sala, elegir juego (los cuatro) y dificultad; la dificultad elegida llega al minijuego (`CoreSystems.Launch`) y "Salir" / "Elegir otro juego" vuelven al menú; probado en el editor simulando el mando; falta probarlo con celular |
| RF-10 | Instrucciones visuales y de audio | Santiago | `docs/ux/`, `unity/Assets/UI/` | CU-06 (`SessionScreensTests`) | 🟨 pantalla de instrucciones en Unity con la demostración del gesto; faltan las locuciones grabadas y que la frase suene en la partida |
| RF-11 | Atrapa lo correcto | Piero | `unity/.../Games/AtrapaLoCorrecto/` | CU-06 (`AtrapaLoCorrectoTests`, `AtrapaSceneTests`, `WanderingTests`) | 🟨 reglas, escena 3D y Wandering en difícil ([técnicas de movimiento](tecnicas-de-movimiento.md)); probada con celular; modelos 3D de `unity/Assets/Art/AtrapaLoCorrecto/` en lugar de las formas primitivas; falta probar los modelos con celular |
| RF-12 | Sigue la secuencia | Piero | `unity/.../Games/SigueLaSecuencia/` | CU-06 (`SigueLaSecuenciaTests`, `SecuenciaSceneTests`) | 🟨 reglas: la TV muestra la secuencia paso a paso y el jugador la repite; crece un gesto por ronda hasta un tope; un error u omisión repite la misma y dos rondas falladas seguidas la acortan; difícil suma el swing (docs/gestos.md); escena `Game_SigueLaSecuencia` con primitivas y en el menú; falta probarlo con celular, los sonidos de cada paso y el arte de Santiago |
| RF-13 | Corta sin fallar | Piero | `unity/.../Games/CortaSinFallar/` | CU-06 (`CortaSinFallarTests`, `ProjectileTests`, `WaypointFollowerTests`) | 🟨 reglas con física predictiva y waypoints ([técnicas de movimiento](tecnicas-de-movimiento.md)) y escena 3D (`CortaSceneTests`); puntero por inclinación para elegir qué cortar; falta probar el swing con celular |
| RF-14 | Equilibrio (opcional) | Piero | `unity/.../Games/Equilibrio/` | CU-06 (`EquilibrioTests`, `FlockTests`, `EquilibrioSceneTests`) | 🟨 guiar una bandada por un camino de aros con flocking ([técnicas de movimiento](tecnicas-de-movimiento.md)); inclinar de golpe dispersa a los peces; escena `Game_Equilibrio` con primitivas; falta probarlo con celular y los modelos y la voz de Santiago |
| RF-15 | Métricas por partida | Misael | `unity/Assets/Scripts/Metrics/`, `unity/Assets/UI/Scripts/ScoreBoard.cs` | CU-06 (`SessionMetricsTests`, `ScoreBoardTests`) | 🟨 aciertos, errores, omisiones, promedio de reacción, duración y puntaje implementados; falta verificar una partida completa con celular |
| RF-16 | Resumen con puntaje y estrellas | Santiago | `docs/ux/`, `unity/Assets/UI/` | CU-09 (`ScoreBoardTests`, `HudTextTests`) | 🟨 pantalla de resultados en Unity con estrellas, puntaje, resumen, mejor puntaje y aviso de nuevo récord; falta prueba visual con celular |
| RF-17 | Guardado local de puntajes | Misael | `unity/Assets/Scripts/Storage/` | CU-09 (`ScoreStoreTests`) | 🟨 mejores puntajes por juego y dificultad y dificultad máxima desbloqueada en PlayerPrefs; el menú RF-09 solo deja elegir las dificultades desbloqueadas; falta verificar persistencia en una partida real |
| RF-18 | Vibración en aciertos y errores | Santiago | `controller/public/js/haptics.js` | CU-06 | 🟨 el mando vibra al recibir `haptic`; `GameRunner` manda `hit`/`miss` en cada acierto o error; falta probarlo con celular |
| RF-19 | Pausar, reanudar, reintentar, salir | Piero | `unity/.../Games/Core/`, `controller/public/js/main.js` | CU-06 (`GameSessionTests`) | 🟨 lógica en `GameSession`, botón `pause` conectado en `GameRunner`; menú de pausa en la TV (`SessionScreensView`: seguir, volver a empezar, salir); "Salir" vuelve al menú de juegos (RF-09) |
| RF-20 | Dos mandos (deseable) | Piero | `server/src/rooms/`, `unity/.../Net/` | CU-02 (`room-registry.test.js`) | 🟨 slots 1 y 2 en servidor y mando; falta Unity |

## Requisitos no funcionales

| ID | Requisito | Responsable | Cómo se verifica | Estado |
| --- | --- | --- | --- | --- |
| RNF-01 | < 100 ms de latencia | Misael | `npm run test:latency` + medición en LAN | 🟨 relay local probado; falta medición de gesto a pantalla en Wi-Fi real |
| RNF-02 | 60 fps (30 mínimo) | Piero | Unity Profiler en la escena más pesada | ⬜ |
| RNF-03 | Chrome Android y Safari iOS | Misael | Prueba manual en ambos dispositivos | ⬜ |
| RNF-04 | HTTPS, sin datos personales | Misael | Revisión de PR + inspección de red | 🟨 servidor local respondió por HTTPS y récords usan PlayerPrefs sin cuentas; falta inspección de tráfico con celular |
| RNF-05 | Usabilidad TDAH | Santiago | Checklist de la sección 10 de CLAUDE.md | 🟨 aplicado en el mando, en el diseño y en las pantallas de la partida en Unity |
| RNF-06 | Accesibilidad sin leer | Santiago | Prueba con audio y sin texto | 🟨 tamaños e íconos definidos; voces temporales y efectos en `unity/Assets/Audio/`, enganchados con `SessionAudio` (`SessionSoundsTests`); falta grabar las voces y oírlas en la partida |
| RNF-07 | Desconexión no pierde la partida | Misael | Apagar Wi-Fi a mitad de partida | 🟨 lógica de pausa y reconexión cubierta por pruebas automáticas; falta apagar Wi-Fi en una partida real |
| RNF-08 | Minijuegos independientes | Piero | Agregar un minijuego de prueba sin tocar Net ni Gestures (`FakeRules` en `Games/Core/Tests`) | 🟨 base lista; se confirma con el primer minijuego real |
| RNF-09 | Alcance ético | Misael | Revisión de todo texto visible al jugador | 🟨 búsqueda en textos de mando y UI sin lenguaje clínico; falta revisión visual de todas las escenas |
