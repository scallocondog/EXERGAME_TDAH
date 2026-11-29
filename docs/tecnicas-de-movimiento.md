# Técnicas de movimiento

| Fase | Técnica | Nivel | Código |
| --- | --- | --- | --- |
| Final | Flocking (boids de Reynolds) | Equilibrio (RF-14) | [`Flock.cs`](../unity/Assets/Scripts/Games/Equilibrio/Flock.cs) |
| 2 | Física predictiva (lanzamiento de proyectil) | Corta sin fallar (RF-13) | [`Projectile.cs`](../unity/Assets/Scripts/Games/CortaSinFallar/Projectile.cs) |
| 2 | Rutas (waypoints) | Corta sin fallar (RF-13) | [`WaypointFollower.cs`](../unity/Assets/Scripts/Games/CortaSinFallar/WaypointFollower.cs) |
| 1 | Wandering | Atrapa lo correcto (RF-11), difícil | [`Wandering.cs`](../unity/Assets/Scripts/Games/AtrapaLoCorrecto/Wandering.cs) |

# Corta sin fallar: física predictiva y rutas

Nivel: **Corta sin fallar (RF-13)**, en las tres dificultades. Las frutas y el
objeto prohibido pasan por la **zona de corte**, una franja horizontal de todo
el ancho de la pantalla. Inclinar el celular mueve un **puntero** sobre la
franja, y un *swing* (golpe brusco) corta lo que está debajo del puntero. Hay
que cortar las frutas (acierto) y dejar pasar el objeto prohibido (cortarlo es
error): mide reacción e inhibición.

Pruebas: [`CortaSinFallar/Tests/`](../unity/Assets/Scripts/Games/CortaSinFallar/Tests/)
(`ProjectileTests`, `WaypointFollowerTests`, `CortaSinFallarTests`).

![Trayectorias de las frutas y ruta del prohibido](img/tecnicas-corta.png)

Cada línea es el recorrido real calculado por las reglas del juego (medio,
semilla fija, sin cortar nada).

## Física predictiva: lanzamiento de proyectil

Las frutas se lanzan desde abajo en **tiro parabólico** sin rozamiento:

```
x(t) = x0 + vx·t
y(t) = y0 + vy·t − ½·g·t²
```

Lo "predictivo" es que el problema se resuelve **al revés y antes de lanzar**.
El juego elige dónde quiere la cima (siempre dentro de la zona de corte) y
despeja las velocidades:

1. Altura de la cima: `h = vy² / (2·g)`  →  `vy = √(2·g·h)`.
2. Tiempo de subida: en la cima `vy(t) = vy − g·t = 0`  →  `tCima = vy / g`.
3. En ese tiempo tiene que recorrer el ancho: `vx = (xCima − x0) / tCima`.

Con la parábola ya conocida, el juego **predice cuándo se va a poder cortar**
la fruta: despeja `t` en `y(t) = borde inferior de la zona` (una ecuación de
segundo grado) y obtiene los dos instantes en que la cruza, subiendo y bajando.
Ese intervalo es la ventana de corte:

- un *swing* dentro de la ventana es **acierto**, y el tiempo de reacción se
  mide desde que la fruta entró a la zona;
- si la fruta vuelve a caer sin que la corten, es **omisión**.

La posición nunca se integra cuadro a cuadro: es una fórmula cerrada del
tiempo. Por eso lo que el juego predice y lo que se ve coinciden exactamente,
también después de una pausa.

| Dificultad | Gravedad `g` | Tiempo en la zona (cima a 0,7) | Fruta cada |
| --- | --- | --- | --- |
| Fácil | 0,9 | 1,15 s | 2,4 s |
| Medio | 1,3 | 0,96 s | 1,8 s |
| Difícil | 1,8 | 0,82 s | 1,3 s |

Más gravedad, con la cima a la misma altura, da un vuelo más corto y menos
tiempo para reaccionar.

## Rutas (waypoints)

El objeto prohibido cruza la pantalla siguiendo una **ruta**: una lista
ordenada de cinco puntos que entra por un costado, sube a la zona de corte,
baja, vuelve a subir y sale por el otro lado (zigzag).

En cada cuadro:

1. Va en línea recta hacia el waypoint actual, a velocidad constante.
2. Si en este cuadro le alcanza para llegar, se para en el waypoint y pasa al
   siguiente.
3. **Lo que le sobra del recorrido de ese cuadro lo sigue usando hacia el
   próximo**, así la velocidad no tiene saltos al doblar.
4. Al llegar al último waypoint, termina y sale de la pantalla.

Como la ruta cruza la zona de corte dos veces, el jugador tiene que **frenar el
impulso de cortar** justo cuando el prohibido pasa por ahí (inhibición). Cortarlo
es **error**; dejarlo pasar no se reporta, igual que el distractor de Atrapa lo
correcto.

| Dificultad | Velocidad del prohibido | Prohibido cada |
| --- | --- | --- |
| Fácil | 0,35 | 7 s |
| Medio | 0,45 | 5 s |
| Difícil | 0,6 | 3,5 s |

## El puntero: elegir qué cortar

Sin puntero, el *swing* cortaba todo lo que estuviera en la franja: si la fruta
y el prohibido pasaban a la vez, no había forma de elegir. El puntero lo
resuelve:

1. La inclinación lateral, suavizada, mueve el puntero hasta el 90 % del ancho
   del campo (`PointerReach`).
2. Al hacer *swing*, se apunta con la posición que tenía el puntero **0,15 s
   antes** (`AimDelaySeconds`): el propio latigazo mueve el celular y, si se
   usara la posición del momento, el puntero se desviaría.
3. Se corta todo lo que esté en la franja a menos de medio ancho del puntero
   (`CutHalfWidth`), y el tajo se dibuja donde se apuntó, corte o no algo.

| Dificultad | Medio ancho del corte |
| --- | --- |
| Fácil | 0,30 |
| Medio | 0,25 |
| Difícil | 0,20 |

En los niveles altos el corte es más angosto: hay que apuntar mejor.

## Qué verifican las pruebas

- La fórmula inversa deja la cima exactamente donde se pidió, y el vuelo vuelve
  a la altura de salida en el doble del tiempo de subida.
- Los instantes predichos para una altura coinciden con la posición calculada.
- La ventana predicha coincide, cuadro a cuadro, con lo que se simula.
- *Swing* dentro de la ventana: acierto con el tiempo de reacción correcto;
  antes de que llegue: no corta; sin *swing*: omisión.
- El prohibido pasa por cada waypoint en orden, a velocidad constante, y usa el
  sobrante al doblar; su ruta cruza la zona de corte y sale del campo.
- Cortar al prohibido es error; dejarlo pasar no cuenta.
- El puntero sigue la inclinación y no sale del campo; un *swing* lejos de la
  fruta no la corta; se apunta con la posición de 0,15 s antes del latigazo, y
  con una fruta y la piedra en la franja a la vez, el puntero elige cuál.
- Solo el *swing* corta; en pausa no se mueve ni se corta nada; la misma semilla
  da la misma partida.
- PlayMode (`CortaSceneTests`): la escena real lanza frutas, y un *swing* con una
  fruta en la zona y debajo del puntero la corta y registra el acierto.

## Cómo verlo en Unity

Servidor corriendo → escena `Scenes/MainMenu` → Play → escanear el QR → elegir
Corta sin fallar y la dificultad con el mando. Para abrir la escena sola,
`Scenes/Game_CortaSinFallar`: la dificultad sale del objeto **Corta** →
`CortaView` → **Difficulty**.

# Atrapa lo correcto: wandering

Nivel: **Atrapa lo correcto (RF-11), dificultad difícil**.
Código: [`unity/Assets/Scripts/Games/AtrapaLoCorrecto/Wandering.cs`](../unity/Assets/Scripts/Games/AtrapaLoCorrecto/Wandering.cs).
Pruebas: [`Tests/WanderingTests.cs`](../unity/Assets/Scripts/Games/AtrapaLoCorrecto/Tests/WanderingTests.cs).

## Qué hace

En fácil y medio los objetos caen recto. En difícil cada objeto **pasea de lado
a lado mientras cae**: cambia de rumbo de forma suave e impredecible, y el
jugador tiene que seguirlo con la canasta en vez de solo esperarlo debajo.

![Recorridos en fácil y en difícil](img/wandering-atrapa.png)

Cada línea es el recorrido real de un objeto calculado por las reglas del juego
(misma semilla en los dos paneles).

## Cómo funciona (Wandering de Reynolds)

En cada cuadro, para cada objeto:

1. **Jitter:** el ángulo de un punto sobre un círculo se corre un poco al azar
   (hasta 40 rad/s).
2. **Círculo adelante:** el círculo se proyecta por delante del objeto, en la
   dirección en que ya se mueve (su velocidad lateral más la caída).
3. **Objetivo:** centro del círculo + el punto del borde. Eso da la velocidad
   lateral deseada, limitada a `WanderSpeed`.
4. **Steering:** la velocidad lateral se acerca a la deseada de a poco
   (`SteeringRate`), así el giro nunca es brusco.
5. **Borde:** si llega al borde del campo rebota, para que siempre se pueda
   atrapar.

Como el círculo va por delante, el objeto tiende a seguir el rumbo que traía, y
el punto que se mueve al azar hace que ese rumbo cambie poco a poco. Por eso el
recorrido es ondulado y sin zigzag.

## Decisiones de diseño

| Decisión | Motivo |
| --- | --- |
| Solo en difícil | En fácil y medio no se agrega movimiento que distraiga (RNF-05). |
| Solo movimiento lateral; la caída sigue a velocidad fija | El jugador tiene el mismo tiempo que sin wandering, y los tiempos de reacción se pueden comparar (RF-15). |
| Velocidad lateral máxima 0,25 (el campo mide 2) | Se nota el paseo, pero el objeto sigue siendo atrapable. |
| Azar con semilla (`System.Random`), no `Time.time` ni Perlin | La misma semilla da la misma partida: se puede probar sin Unity y repetir un caso. |
| Vive en las reglas, no en la escena | La escena solo dibuja `item.X`; el wandering funciona igual en las pruebas y en el juego. |

## Parámetros

| Dónde | Parámetro | Valor |
| --- | --- | --- |
| `AtrapaTuning` | `WanderSpeed` (fácil / medio / difícil) | 0 / 0 / 0,25 |
| `Wandering` | `CircleDistance` | 1 |
| `Wandering` | `CircleRadius` | 0,8 |
| `Wandering` | `JitterRadiansPerSecond` | 40 |
| `Wandering` | `SteeringRate` | 3 |

## Qué verifican las pruebas

- Fácil y medio: los objetos no se mueven de lado.
- Difícil: la mayoría se aleja más de 0,1 de donde apareció, nunca sale del
  campo y nunca salta de lado más de lo que permite `WanderSpeed` en un cuadro.
- Difícil: la caída mantiene su velocidad.
- La misma semilla da exactamente el mismo recorrido.
- Siguiendo al objeto con la canasta, se lo atrapa (acierto).

## Cómo verlo en Unity

Servidor corriendo → escena `Scenes/MainMenu` → Play → escanear el QR → elegir
Atrapa lo correcto en difícil (se abre con dos estrellas en medio). Para
verlo sin desbloquear: escena `Scenes/Game_AtrapaLoCorrecto` → objeto
**Atrapa** → `AtrapaView` → **Difficulty = Hard** → Play.

# Equilibrio: flocking

Nivel: **Equilibrio (RF-14)**, en las tres dificultades. El jugador inclina el
celular y mueve una **guía**; una bandada de 10 peces la sigue con flocking.
Por un camino de **tres carriles** (izquierda, centro, derecha) bajan **aros**,
cada uno en un carril distinto del anterior: si al menos el 60 % de los peces
cruza dentro del aro es acierto; si no, omisión. Inclinar de golpe **asusta** a los peces y la
bandada se abre; con calma se vuelve a juntar sola. Mide autorregulación y
control motor: gana el que guía con el celular estable.

Código: [`Flock.cs`](../unity/Assets/Scripts/Games/Equilibrio/Flock.cs) (técnica),
[`EquilibrioRules.cs`](../unity/Assets/Scripts/Games/Equilibrio/EquilibrioRules.cs) (juego).
Pruebas: [`Equilibrio/Tests/`](../unity/Assets/Scripts/Games/Equilibrio/Tests/)
(`FlockTests`, `EquilibrioTests`).

## Cómo funciona (boids de Reynolds)

Ningún pez sabe dónde está la bandada: cada uno mira solo a sus vecinos (radio
0,35) y suma cuatro fuerzas, cada una con tope `MaxForce`. Las de *steering*
son (velocidad deseada − velocidad actual) por `Responsiveness`:

1. **Separación:** se aparta de los que están a menos de 0,11, más fuerte cuanto
   más se metieron en ese radio (desde cero en el borde: si el empuje saltara
   de golpe, la bandada temblaría al quedarse quieta). Es un empuje puro: no
   resta la velocidad del pez, así apartarse no lo frena. Evita que se amontonen.
2. **Alineación:** iguala la velocidad media de los vecinos. Hace que naden
   hacia el mismo lado.
3. **Cohesión:** va hacia el centro de los vecinos *moviéndose con ellos*: la
   velocidad deseada es la media de los vecinos más un tirón hacia su centro.
   Mantiene el grupo. Con la cohesión clásica (deseada = ir al centro), cada pez
   frenaba al grupo entero y la bandada llegaba a los aros a la mitad de la
   velocidad; una prueba lo verifica.
4. **Seguimiento de la guía:** *seek* con frenado (*arrive*): a toda velocidad
   lejos de la guía y cada vez más lento al llegar. Es lo único que frena a la
   bandada: por eso se queda quieta junto a la guía.

Las fuerzas de todos los peces se calculan con las posiciones del mismo cuadro
y recién después se mueven, así el orden de los peces no cambia el resultado.
La velocidad nunca pasa de `MaxSpeed`. Un cuadro lento se parte en pasos de
1/60 s, así la bandada no oscila si Unity se traba un instante.

**La calma** une la técnica con el objetivo del juego. Las reglas miden qué tan
rápido cambia la inclinación (suavizada para no confundir el temblor del sensor
con un movimiento brusco). Si pasa de `CalmTiltRate`, la calma baja; si no,
sube sola. Con miedo (calma 0):

- el radio de separación se triplica y su peso también: los peces se abren;
- la cohesión y la alineación se apagan;
- el seguimiento de la guía baja al 30 %.

Al volver la calma, la cohesión junta otra vez la bandada sin que el jugador
haga nada: el error se corrige, no se castiga (RNF-05).

## Decisiones de diseño

| Decisión | Motivo |
| --- | --- |
| Lo brusco se mide con la inclinación, no con el gesto de sacudir | Sacudir se confunde con el swing (docs/gestos.md); así el minijuego no usa gestos discretos, como Atrapa lo correcto. |
| Aros que bajan por un camino que serpentea | Las métricas (RF-15) necesitan ensayos: cada aro es uno, con acierto u omisión y tiempo de reacción. |
| Sin errores de comisión | No hay nada "prohibido": no pasar por un aro es una omisión. |
| Tres carriles separados 0,62 y cambio de carril en cada aro | Con el celular quieto (derecho, inclinado o apoyado en la mesa) la bandada pasa como mucho por un carril: un tercio de aciertos, una estrella. Dos estrellas desbloquean la dificultad siguiente, así que nunca se desbloquea sin guiar. Los carriles están tan separados que ninguna posición fija pasa por dos a la vez. |
| La guía sigue la posición de la inclinación, no su velocidad | Igual que la canasta: mantener el celular inclinado deja la bandada quieta en ese lugar. |
| Azar con semilla (`System.Random`) y física sin Unity | La misma semilla da la misma partida y todo se prueba sin abrir la escena. |

## Parámetros

| Dónde | Parámetro | Valor |
| --- | --- | --- |
| `EquilibrioTuning` | `GateHalfWidth` (fácil / medio / difícil) | 0,30 / 0,25 / 0,20 |
| `EquilibrioTuning` | `GateIntervalSeconds` | 3,2 / 2,6 / 2,1 |
| `EquilibrioTuning` | `GateTravelSeconds` | 4,0 / 3,4 / 2,8 |
| `EquilibrioRules` | `LaneX`, `LaneJitter` | 0,62, ±0,04 |
| `EquilibrioTuning` | `CalmTiltRate` | 3,0 / 2,4 / 1,8 |
| `EquilibrioRules` | Peces, `PassRatio` | 10, 60 % |
| `FlockSettings` | `MaxSpeed`, `MaxForce`, `Responsiveness` | 1,6, 5, 4 |
| `FlockSettings` | Radios: vecinos, separación, frenado | 0,35, 0,11, 0,35 |
| `FlockSettings` | Pesos: separación, alineación, cohesión, seguimiento | 1,5, 0,6, 0,8, 1 |

## Qué verifican las pruebas

- Cada regla por separado: la separación aparta a dos peces pegados, la
  cohesión junta a los dispersos y la alineación iguala sus velocidades.
- Con todas juntas, la bandada nada casi a velocidad máxima hacia la guía,
  llega, frena y no se amontona.
- Con miedo se abre más de 1,5 veces y con calma vuelve a su tamaño.
- La velocidad nunca pasa del máximo, un pez fuera de su zona vuelve y un
  cuadro lento da lo mismo que varios cortos.
- Guiando con calma hacia cada aro, todos son aciertos con tiempo de reacción;
  en difícil, al menos el 80 %.
- Dejar la bandada lejos del aro es omisión, nunca error.
- Inclinar de un lado al otro baja la calma y abre la bandada; un barrido lento
  no asusta y la calma vuelve sola.
- El camino usa los tres carriles y cambia de carril en cada aro.
- Con el celular quieto (derecho, en un carril o entre dos) no se llega a dos
  estrellas, en las tres dificultades y con cinco semillas.
- En pausa no se mueve nada y la misma semilla da la misma partida.

## Cómo verlo en Unity

Servidor corriendo → escena `Scenes/MainMenu` → Play → escanear el QR → elegir
Equilibrio y la dificultad con el mando. Para abrir la escena sola,
`Scenes/Game_Equilibrio`: la dificultad sale del objeto **Equilibrio** →
`EquilibrioView` → **Difficulty**.
