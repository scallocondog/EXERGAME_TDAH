# Sistema visual — pantallas del juego

Responsable: **Santiago Callocondo**. Requisitos: RF-08 (interfaz), RF-10,
RF-16; RNF-05, RNF-06.

Esto es lo que hay que construir en Unity UI. La maqueta navegable está en
[maqueta/](maqueta/): se abre con doble clic en `index.html`, no necesita
servidor ni Unity. `index.html#menu` abre directo en una pantalla (también
`#pausa` y `#sin-mando`) y `?tema=claro` elige el tema.

El estilo sale del diseño **"MoviMente TV"** hecho en Claude Design (frames de
1920 × 1080). Tiene dos direcciones con los mismos tokens: **B oscuro**, la
recomendada y la que se construye, y **A claro**, tipo Wii U, que se ve mejor con
proyector en una sala muy iluminada. En la maqueta se cambia con la tecla T. Los
íconos del diseño están en [iconos/](iconos/).

---

## 1. La pantalla es una TV, no un monitor

Todo se decide desde ahí: el jugador está a **2 o 3 metros**, de pie, con el
celular en la mano y mirando al frente.

| Regla | Valor |
| --- | --- |
| Resolución de diseño | 1920 × 1080 |
| Zona segura | 96 px a los lados, 54 px arriba y abajo (las TV recortan el borde) |
| Texto más chico permitido | 32 px |
| Contraste mínimo | 4.5:1; los textos de apoyo también |
| Elementos por pantalla | Los menos posibles; una sola decisión a la vez |

En Unity: UI Toolkit, con el `PanelSettings` en *Scale With Screen Size*,
referencia 1920×1080, *Match* 0.5 (§9). Los tamaños de este documento son en px
de esa referencia.

---

## 2. Color

Parte de la misma base petróleo que el mando (`controller/public/styles.css`):
mando y TV tienen que sentirse una sola cosa. Los valores son los de B; la
columna A es la de las superficies que cambian en el tema claro.

| Token | B oscuro | A claro | Para qué |
| --- | --- | --- | --- |
| `text` | `#f3f8f9` | `#22343c` | Títulos y texto principal |
| `text-soft` | `#a9c3cc` | `#4d6470` | Texto de apoyo |
| `card` | `#1b4250` | `#ffffff` | Tarjetas, píldoras y fichas |
| `card-edge` | `#2a5b6c` | `#d6e2e8` | Borde de 4 px de las tarjetas |
| `card-drop` | `#0b222a` | `#cddbe2` | Sombra sólida de 10 px hacia abajo |
| `card-focus` | `#22566a` | `#f2fbff` | Fondo de la tarjeta con foco |
| `focus` | `#1eb0f5` | `#0b86c7` | Borde del foco |
| `focus-halo` | `#1eb0f5` al 35 % | `#1eb0f5` al 40 % | Halo del foco |
| `bar` | `#0e2730` | `#ffffff` | Barra inferior y caja de la demo |
| `panel` | `#163a47` | `#ffffff` | Panel de pausa y de mando desconectado |
| `dim` | `#081820` al 78 % | perla al 82 % | Capa que atenúa el juego detrás de la pausa |

Iguales en los dos temas:

| Token | Valor | Para qué |
| --- | --- | --- |
| `pad1` | `#1eb0f5` (texto `#06222e`) | Mando 1 y el "¡Jugar!" de la tarjeta con foco |
| `pad2` | `#f08cbf` (texto `#3a0f24`) | Mando 2 (RF-20) |
| `action` | `#6fdcb6` (texto `#12302a`) | Acción principal: empezar, jugar otra vez |
| `hit` | `#58cfa6` | Acierto, "+10", racha |
| `star` | `#efc05f` (texto `#3a2a06`) | Estrellas, récord, tiempo por acabarse |
| `miss` | `#e79a86` al 50 % | Borde del error |
| `time-fill` | `#7fd3f7` (A: `#1eb0f5`) | Barra de tiempo del HUD |

**El foco es celeste, no verde.** El celeste contrasta 5,4:1 sobre petróleo; en
A apenas llega a 2,3:1 sobre perla, por eso ahí el borde se oscurece a
`#0b86c7` y el celeste queda como halo. El verde queda para la acción y el
acierto.

**Texto sobre color.** Sobre el verde de acción el texto es `#12302a`, porque el
blanco no alcanza contraste. Los nombres de juego nunca van en blanco sobre el
color del juego.

**El error no es rojo.** Un rojo de alarma en pantalla completa es exactamente
la penalización humillante que prohíbe RNF-05. El error usa el coral apagado, a
la mitad de intensidad que el acierto, y dura menos.

Fondo quieto: en B, un degradado radial suave de `#1a4452` a `#12303b` en los
menús y uno vertical de `#173d4a` a `#12303b` en la partida; en A, franjas
horizontales tenues de 6 px, como el menú de Wii. Sin texturas y sin nada que se
mueva detrás del contenido.

---

## 3. Tipografía

Una sola familia: **Nunito** en 700 y 800 (en Unity, los TTF de
`unity/Assets/UI/Fuentes/`). Nada de pesos finos: a 3 metros desaparecen.

| Uso | Tamaño | Peso |
| --- | --- | --- |
| Número de la cuenta regresiva | 240 px | 800 |
| Código de sala (una ficha por letra) | 160 px | 800 |
| Puntaje final | 144 px | 800 |
| Título de pantalla | 72 px | 800 |
| Puntaje del HUD | 64 px | 800 |
| Instrucción principal | 56 px | 800 |
| Nombre de dificultad | 52 px | 800 |
| Nombre de juego, opciones y botones | 44 px | 800 |
| Texto de apoyo | 36–44 px | 700 |
| Píldoras de la barra superior | 32 px | 800 |
| Mínimo absoluto | 32 px | 700 |

Frases cortas, en segunda persona y en positivo: "Inclina para mover la
canasta", no "El jugador deberá inclinar el dispositivo".

---

## 4. El foco (RF-08)

No hay cursor ni hover: el jugador mueve el foco inclinando el celular y
confirma con el botón.

El foco se marca con **varias señales a la vez**, nunca solo con color:

1. Borde de 8 px en `focus` (las demás tarjetas tienen 4 px en `card-edge`).
2. Halo de 14 px en `focus-halo` alrededor.
3. Fondo `card-focus`.
4. Escala 1.07 en las tarjetas y 1.06 en botones y opciones.
5. En las tarjetas de juego y de dificultad aparece la píldora "¡Jugar!" con el
   ícono del botón, como el "Start" de Wii U.

Reglas de navegación, para quien lo implemente en Unity:

- Inclinar mueve **una opción por vez**, con un enfriamiento de **350 ms**: si no,
  el foco cruza el menú entero de un golpe.
- Umbral de entrada 20°, de salida 10° (los mismos de `GestureSettings`), para
  que el foco no vibre entre dos opciones.
- **Confirmar es siempre el botón del mando.** Nunca por permanencia: un niño
  con TDAH deja el foco encima de cosas que no quiere elegir.
- El foco nunca se pierde: al entrar a una pantalla hay uno puesto, y en los
  extremos se queda quieto en vez de dar la vuelta.
- Dónde empieza: en Dificultad, en la última elegida; en Instrucciones, en
  "empezar" y no en el audio; en la pausa, en "Seguir jugando".
- Los menús los maneja el Mando 1.
- Al mover el foco, el mando vibra `tap`. **Lo manda Unity**, con
  `{ "t": "haptic", "slot": n, "pattern": "tap" }`: el mando no sabe cuándo
  cambió el foco, solo manda ángulos. El patrón ya existe en `haptics.js`.

---

## 5. Movimiento

| Transición | Duración |
| --- | --- |
| Cambio de foco | 120 ms |
| Entrar o salir de una pantalla, abrir un panel | 220 ms, fundido y 24 px hacia arriba |
| Cada número de la cuenta | 220 ms, escala de 0,9 a 1 y fundido; sin "¡YA!" con destello |
| Acierto: borde verde de 16 px | 200 ms, entra y sale |
| Acierto: "+10" | 600 ms, sube 60 px y se desvanece |
| Acierto: "3 seguidos" | 900 ms; aparece desde 3 aciertos seguidos |
| Acierto: puntaje | 200 ms contando hacia arriba |
| Error: borde coral de 10 px al 50 % | 150 ms |
| Error: el objeto | 150 ms, se desvanece sin caer ni rebotar |
| Aparición de cada estrella | 300 ms, una tras otra |
| Demostración del gesto | 2,4 s en bucle: el celular ±18° y la canasta ±170 px |
| Corta: tajo de cada latigazo | 0,22 s, cruza la franja y se afina |
| Corta: fruta cortada | 0,7 s, dos mitades que salen volando con jugo |
| Corta: lo prohibido cortado | 0,15 s, se desvanece; nunca explota |

Lo único que se anima en bucle es la **demostración del gesto** en la pantalla de
instrucciones. Todo lo demás se queda quieto cuando termina de entrar: RNF-05
pide pantallas sin distractores y una animación en bucle es un distractor.

---

## 6. Las pantallas

| # | Pantalla | Requisito | Qué decide el jugador |
| --- | --- | --- | --- |
| 1 | Sala y QR | RF-01 | Nada: conecta el celular |
| 2 | Elegir juego | RF-08, RF-09 | Cuál de los cuatro |
| 3 | Elegir dificultad | RF-09 | Fácil, medio o difícil |
| 4 | Instrucciones | RF-10 | Cuándo empezar |
| 5 | Cuenta regresiva | CU-06 | Nada |
| 6 | Partida y HUD | RF-15 | Jugar |
| 7 | Pausa | RF-19 | Seguir, reiniciar o salir |
| 8 | Resultados | RF-16, RF-17 | Repetir o cambiar de juego |
| 9 | Mando desconectado | RF-07, CU-08 | Nada: el juego espera |

Pausa y mando desconectado son **capas encima de la partida**, no pantallas
aparte: el juego se ve atenuado detrás para no perder el contexto.

### Barras de los menús (pantallas 2 y 3)

Arriba, a la izquierda, el logo o el juego elegido (ícono y nombre); a la
derecha, una píldora por mando y el indicador de música. La música y la pausa se
controlan desde el celular, así que la píldora de música es solo un indicador y
no una opción más. El Mando 2 se une en cualquier momento con el mismo código:
mientras no está, su píldora va punteada y muestra el código ("Mando 2 · TCXG").

Abajo, una barra de 150 px con cómo se usa el mando: "Inclina para elegir ·
Botón para entrar", cada frase con su ícono.

### Pantalla 1 — Sala y QR

QR de 512 px en una tarjeta blanca a la izquierda. A la derecha, el título
"Conecta tu celular" con el ícono de audio, el código en cuatro fichas de 160 px
y una sola frase: "Escanea el código con la cámara". Debajo, el estado del mando:
"Esperando mando…" en punteado → "Mando 1 conectado" en celeste con un ✓. Nada
más en pantalla.

### Pantalla 2 — Elegir juego

Cuatro tarjetas de 720 × 280 en dos filas, cada una con el ícono del juego a
224 px y su nombre.

### Pantalla 3 — Dificultad

Tres tarjetas de 480 × 540. La velocidad se lee sin texto: 1, 2 o 3 flechas y el
color (verde, amarillo, violeta).

### Pantalla 4 — Instrucciones (RF-10)

La más importante y la más fácil de arruinar. Lleva exactamente esto:

1. Una frase de una línea con el gesto.
2. Al lado, el botón de audio, que repite la locución (RNF-06).
3. La demostración del gesto, en bucle y sin texto encima. En Atrapa, el
   celular del Mando 1 se inclina y la canasta lo sigue; en Corta, el celular da
   un latigazo, cruza un tajo y la fruta de la franja se parte en dos.
4. Un botón: "Toca el botón para empezar".

Hay dos opciones con foco, audio y empezar, y el foco empieza en empezar. Sin
párrafos, sin lista de reglas, sin puntajes. Si no se entiende sin leer, está
mal hecha.

### Pantalla 5 — Cuenta regresiva

El número de 240 px en un círculo, sobre el juego atenuado, y debajo la frase
del gesto con su ícono. La canasta ya se puede mover para practicar.

### Pantalla 6 — HUD

Solo dos datos: **tiempo** arriba a la izquierda (reloj, barra y número) y
**puntaje** arriba a la derecha (estrella y número), en píldoras semitransparentes
sobre el juego. Nada de contadores de errores ni de vidas en pantalla.

En Atrapa lo correcto hay además un panel a la izquierda con qué atrapar: la
palabra "Atrapa", el dibujo del objeto, su nombre y el ícono de audio. No es un
dato de desempeño: es la consigna, dicha sin depender de leer. Si juegan dos, el
panel lleva el color del mando.

Retroalimentación:

- **Acierto:** `+10` que sube y se desvanece sobre el objeto, borde de pantalla
  en `accent` 200 ms, vibración `hit`. La racha aparece en chico y en positivo
  ("3 seguidos").
- **Error:** el objeto se desvanece, borde en `miss` más fino y más corto que el
  del acierto, vibración `miss`. **Sin texto**, sin "fallaste", sin sonido de
  bocina, sin sacudir la pantalla, y el puntaje no baja.

### Pantalla 7 — Pausa (RF-19)

Se abre con el botón de pausa del celular. Panel con "Juego en pausa" y tres
opciones, cada una con su ícono: "Seguir jugando", "Volver a empezar" y "Salir",
con la nota "no se guarda el puntaje" debajo de Salir.

### Pantalla 8 — Resultados (RF-16)

Tres estrellas grandes (la del medio más grande y más alta) que aparecen de a
una, "¡Muy bien!", el puntaje de 144 px y la palabra "puntos". Siempre hay al
menos una estrella. Si superó su récord, la píldora amarilla "¡Nuevo récord!".
Debajo, en chico y en tono neutro: aciertos y tiempo de reacción. Dos botones:
"Jugar otra vez" (verde, con el foco) y "Elegir otro juego".

**Decisión que conviene discutir:** RF-15 manda calcular errores y omisiones,
pero esta pantalla no los muestra. Calcularlos es una cosa y ponerle a un niño
"12 errores" en la TV es otra; RNF-05 prohíbe la penalización humillante. Las
métricas completas quedan guardadas para el equipo (`Metrics/`), no para el
jugador. Si el curso exige mostrarlas, se ponen fuera de la pantalla del niño.

### Pantalla 9 — Mando desconectado

El ícono del celular en un círculo punteado, con el número del mando que falta;
"Esperando tu mando…" y una línea de qué hacer. Sin alarma, sin cuenta atrás, sin
opciones y sin amenaza de perder la partida: RNF-07 garantiza que no se pierde.
El juego se congela; al reconectar, la capa se va y vuelve la pausa, así el niño
decide cuándo seguir.

---

## 7. Audio (RNF-06)

El jugador no necesita leer. Cada pantalla tiene su locución; la voz dice lo
mismo que el texto grande, ni más ni menos.

| Pantalla | Locución |
| --- | --- |
| Sala | "Escanea el código con la cámara de tu celular" |
| Elegir juego | "Elige un juego inclinando el celular" |
| Dificultad | "¿Qué tan rápido quieres jugar?" |
| Instrucciones | La frase del gesto, tal cual |
| Cuenta regresiva | "Tres, dos, uno, ¡ya!" |
| Acierto | Tono corto y agradable, sin palabras |
| Error | Tono neutro, más bajo que el de acierto |
| Resultados | "¡Muy bien! Conseguiste [n] estrellas" |
| Sin mando | "Esperando tu mando" |

Volumen parejo entre pantallas y ningún sonido que sobresalte (RNF-05).

---

## 8. Assets

### Íconos

[iconos/](iconos/), en SVG, del diseño "MoviMente TV".

| Archivo | Qué es |
| --- | --- |
| `juego-atrapa.svg`, `juego-secuencia.svg`, `juego-corta.svg`, `juego-equilibrio.svg` | Ícono de cada juego, con su color (naranja, azul, violeta, verde) |
| `dificultad-facil.svg`, `dificultad-medio.svg`, `dificultad-dificil.svg` | 1, 2 y 3 flechas sobre verde, amarillo y violeta |
| `estrella.svg` | Estrella de resultados y del puntaje del HUD |
| `ui-*.svg` | Íconos de interfaz de un color (audio, botón, celular, check, estrella, inclinar, jugar, música, música apagada, pausa, reiniciar, reloj, salir, swing) |

Los `ui-*` son blancos para teñirlos con el color del tema: en Unity, con el
tinte de la imagen. La maqueta los lleva copiados en línea en `index.html` con
`currentColor`, porque las máscaras CSS con archivos no cargan al abrirla con
doble clic.

### Modelos de los minijuegos (RF-11 a RF-14)

Las piezas de juego y el resto del ambiente están en `unity/Assets/Art/Escenario/`
y los comparten los cuatro minijuegos. Son **originales del proyecto**: salen de
los scripts de Blender de `Fuente~/` (Unity no importa las carpetas con `~`), sin
contenido de terceros. El origen queda anotado en `Modelos/License.txt`. Los
árboles y arbustos vienen de un kit CC0, aparte (ver *Vegetación del kit de
Quaternius*).

| Dónde | Qué hay |
| --- | --- |
| `Fuente~/comun.py` | Utilidades de modelado y la paleta (`PALETA`) |
| `Fuente~/piezas.py` | Las 11 piezas de juego |
| `Fuente~/ambiente.py` | El kit de ambiente: 19 piezas para armar fondos |
| `Modelos/` | Los FBX exportados y `License.txt` |
| `Texturas/Paleta.png` | La única textura de los modelos: 8 × 8 celdas de 16 px, una por color de la paleta |
| `Texturas/Cielo_*.png` | El cielo quieto de Atrapa, Corta y Secuencia |
| `Materiales/` | `Paleta.mat` (todos los modelos menos la gema guía), `Paleta_Brillo.mat` (la gema), cielos, suelos, `Pizarra.mat` y `Agua.mat` |
| `Prefabs/` | Un prefab por pieza de juego y los cuatro fondos armados |
| `Prefabs/Kit/` | Un prefab por pieza del kit |

**Piezas de juego.** Cada una se distingue por la silueta **y** por el color,
nunca solo por el color (RNF-06).

| Minijuego | Campo | Prefab | Color | Silueta |
| --- | --- | --- | --- | --- |
| Atrapa y Corta | categoría / fruta 0 | `Naranja` | naranja | redonda, con hoja |
| Atrapa y Corta | categoría / fruta 1 | `PezCaricatura` | azul | pez de perfil, alargado |
| Atrapa y Corta | categoría / fruta 2 | `Uvas` | morado | racimo |
| Atrapa | *Basket Model* | `CanastaMimbre` | mimbre | cuenco tejido con borde trenzado |
| Corta | *Forbidden Model* | `PiedraRedonda` | gris cálido | roca redondeada y facetada, sin puntas (RNF-05) |
| Secuencia | *Arrow Pad Model* | `FlechaRedonda` | blanca | flecha gruesa y redondeada |
| Secuencia | *Pad Plate Model* | `PlacaRedonda` | el de su dirección | placa de botón redondeada |
| Secuencia | *Swing Pad Model* | `GiroRedondo` | blanca | flecha circular (solo en difícil) |
| Secuencia | *Step Model* | `SigueLaSecuencia/Prefabs/Step` | el de su estado | ficha de progreso (la de antes) |
| Equilibrio | *Fish Model* | `PezArriba` | azul | pez visto desde arriba |
| Equilibrio | *Guide Model* | `GemaGuia` | cristal claro, con brillo | gema tallada |
| Equilibrio | *Buoy Model* | `AroDorado` | dorado | aro, uno en cada borde de la abertura |

La gema guía es casi blanca a propósito: en celeste se perdía entre los peces
azules. La barra de la abertura del aro es blanca (`#f3f8f9`, *Opening Color*) y ni
la guía ni los aros proyectan sombra: sobre el agua, la sombra parecía un segundo
aro.

**Fondos.** Uno por escena, en el campo *Environment Model*:

| Escena | Prefab | Qué tiene | Ajustes de la escena |
| --- | --- | --- | --- |
| Atrapa | `Huerto_Atrapa` | Colinas, árboles del kit al fondo y a los lados, cerca blanca solo a los lados, arbustos del kit, flores y rocas en las esquinas de abajo | *Item Size* 1,2; *Ground Y* −0,15 |
| Corta | `Jardin_Corta` | Terraza con baranda detrás del campo, seto de arbustos del kit, cerezos (árboles del kit con hojas rosadas), pagoda a la derecha y colinas | *Item Size* 1,3 |
| Equilibrio | `Arrecife_Equilibrio` | Visto desde arriba: agua turquesa oscura (`#24767a`), bancos de arena y corales a los dos lados | *Guide Size* 0,6; *Buoy Size* 0,7 |
| Secuencia | `Templo_Secuencia` | Pizarra detrás del tablero, plataforma, dos columnas, frontón; árboles del kit y colinas al fondo, arbustos del kit, flores y una roca al frente | — |

Reglas para armar o tocar un fondo:

- Lo que decora va en los bordes del cuadro. Dentro del rectángulo del campo
  (x −6 a 6, y 0 a 7) nada queda delante de z = 0.
- Las dos esquinas de arriba quedan libres: ahí van las píldoras del HUD.
- Ninguna pieza del fondo repite el color o la silueta de una pieza de juego. En
  Equilibrio los corales y las algas son salmón, lila y verde, y la arena
  termina antes de donde pueden llegar los aros y el pez.
- Nada se mueve ni brilla en bucle, y no hay rojos de alarma (RNF-05).
- Para saber si algo se ve o queda tapado, `Camera.WorldToViewportPoint`: lo
  que importa es el cuadro de la TV, no la vista de la escena.
- Equilibrio se ve desde arriba: las piezas del kit se acuestan con
  `Quaternion.AngleAxis(giro, Vector3.forward) * Quaternion.Euler(-90, 0, 0)`.

### Vegetación del kit de Quaternius

Los árboles y arbustos de Atrapa, Corta y Secuencia son del [Stylized Nature
MegaKit](https://quaternius.itch.io/stylized-nature-megakit) de Quaternius, versión
Standard (la gratuita), licencia CC0 (`License.txt` al lado). Están en
`unity/Assets/Art/Kits/NaturalezaQuaternius/`, aparte de los modelos propios.

| Modelo | Dónde va |
| --- | --- |
| `Modelos/CommonTree_1`, `CommonTree_2`, `CommonTree_5` | Los árboles de los tres fondos |
| `Prefabs/Cerezo_1`, `Prefabs/Cerezo_2` | Los árboles 1 y 2 con hojas rosadas (`HojasCerezo.mat`): los cerezos de Corta |
| `Modelos/Bush_Common` | Los arbustos y el seto de Corta |

Cómo se adaptó:

- Al repo pasan solo los modelos que se usan (de la carpeta `FBX (Unity)` del zip)
  y sus texturas bajadas a 512 px, sin mapas normales.
- La versión gratuita no trae el shader estilizado de las imágenes del kit: los
  materiales son URP Lit. Las hojas son tarjetas con recorte (*Alpha Clipping* 0,5
  y las dos caras). Sus texturas, `HojasArbol.png` y `HojasArbusto.png`, se pasaron
  a blanco conservando la forma, y el color lo pone el material: verdes cercanos a
  la paleta (`#a3da72` y `#96cf69`) y rosa en los cerezos (`#f7b9cb`). El kit las
  trae en un verde oliva oscuro.
- Las texturas de hojas tienen *Mip Maps Preserve Coverage*: sin eso, los árboles
  lejanos se ven ralos.
- Cada FBX cambia sus materiales por los de `Materiales/` con el *Remap* del
  importador: no se extrae ningún material del FBX.
- Lo que no se usa del kit, a propósito: rocas y piedras (en Corta se confunden
  con la piedra que no se corta, y en las otras escenas se veían oscuras y
  pesadas), flores (traen rojos y naranjas que compiten con la naranja), hongos
  naranjas y árboles secos (RNF-05). Equilibrio no usa el kit: no trae nada de
  arrecife ni visto desde arriba.
- En Corta la franja tapa las copas altas: los cerezos de los lados están más
  bajos y anchos (1,25 en X y Z) y los árboles del fondo, chicos, con la copa
  entera debajo de la franja.

### Cómo agregar o cambiar un modelo

1. Solo modelos originales o con licencia CC0 (Kenney, Quaternius); CC-BY, con
   el crédito en el `License.txt`. El repo es público: nada del Asset Store ni
   sin licencia clara.
2. El mismo estilo que lo que ya hay: low-poly redondeado, colores planos y
   suaves de la paleta. Si un kit trae texturas, se bajan a 512 px y el color se
   lleva a la paleta desde el material.
3. Distinguible a 3 m por silueta **y** color, nada amenazante y un FBX liviano.
4. **Si es original**, se agrega una función en `piezas.py` o `ambiente.py` y se
   exporta desde `unity/Assets/Art/Escenario`:

   ```
   blender -b --factory-startup --python Fuente~/piezas.py -- Modelos Texturas/Paleta.png <carpeta de previas>
   blender -b --factory-startup --python Fuente~/ambiente.py -- Modelos Texturas/Paleta.png <carpeta de previas>
   ```

   Cada script reexporta todos sus FBX: se commitean solo los que cambiaron (los
   demás, `git checkout`) y se borra `Fuente~/__pycache__`. Los colores nuevos van
   **al final** de `PALETA`: cada color es una celda de `Paleta.png` según su
   posición, y uno metido en el medio cambia el color de todos los modelos ya
   exportados. Ejes: la +Y de Blender queda como −Z en Unity (mirando a la
   cámara), la X como −X y la Z como Y.
5. **Si viene de un kit CC0**, va en su propia carpeta (por ejemplo
   `Art/Kits/<Kit>/`) con el `License.txt` del kit al lado, no en
   `Escenario/Modelos/`, cuya nota dice que todo lo de ahí es original.
6. Un prefab que corrija orientación, escala y material, y el prefab en el campo
   de la vista. Sin tocar código, salvo que haga falta un campo nuevo.
7. Una fila en las tablas de esta sección.

### Campos de arte de cada escena

Las vistas dibujan con primitivas; cada campo de esta tabla, si tiene un prefab, lo
pone en su lugar. Vacío, todo sigue funcionando como antes. Los que dicen "se
escala" se ajustan solos (lado más largo = el tamaño indicado); los fondos van tal
cual, armados a la escala de la escena: el campo va de x −6 a 6 y de y 0 a 7, y el
fondo detrás de z = 1. Nada del fondo se mueve en bucle (RNF-05).

| Escena | Componente → campo | Qué es | Cómo armarlo |
| --- | --- | --- | --- |
| Todas | `AtrapaView`, `CortaView`, `EquilibrioView`, `SecuenciaView` → **Environment Model** | Fondo de la escena | Reemplaza el piso o fondo plano; lo que es del juego (franja de corte, panel de la categoría, abertura del aro) se sigue dibujando encima |
| Atrapa | `AtrapaView` → **Category Models** | Las tres categorías, en orden | Se escalan a *Item Size* |
| Atrapa | `AtrapaView` → **Basket Model** | La canasta | Se escala al ancho de la canasta y se apoya en *Ground Y* |
| Atrapa | `AtrapaView` → **Ground Y** | Altura del suelo del fondo | Donde se apoya la canasta para que no quede enterrada en el pasto. Si se cambia el fondo, se mide de nuevo |
| Corta | `CortaView` → **Fruit Models**, **Forbidden Model** | Las frutas (las mismas de Atrapa) y lo prohibido | Se escalan a *Item Size* |
| Equilibrio | `EquilibrioView` → **Fish Model** | El pez | Mirando hacia +Y; se escala a *Fish Size* |
| Equilibrio | `EquilibrioView` → **Buoy Model** | Boya o poste del aro | Va uno en cada borde de la abertura; se escala a *Buoy Size*. La abertura sigue siendo la barra que se pinta de verde |
| Equilibrio | `EquilibrioView` → **Guide Model** | La guía que mueve el celular | Burbuja, luz o gema; se escala a *Guide Size* |
| Sigue la secuencia | `SecuenciaView` → **Arrow Pad Model** | Botón con flecha | La flecha apunta hacia +Y (adelante); la vista lo gira para cada dirección y lo pone delante de la placa de color, que es la que se enciende |
| Sigue la secuencia | `SecuenciaView` → **Pad Plate Model** | Placa de cada dirección | De frente a la cámara; se estira a *Pad Size* y se tiñe con el color de su dirección. Vacío, un bloque. El botón del swing sigue con su cilindro |
| Sigue la secuencia | `SecuenciaView` → **Swing Pad Model** | Botón del centro | Solo en difícil |
| Sigue la secuencia | `SecuenciaView` → **Step Model** | Ficha de progreso | Se tiñe con el color de su estado: conviene un material claro y de un solo color |

### Modelos anteriores, sin uso

Los modelos de Kenney (Food Kit y Nature Kit, CC0) y los fondos de
`Art/AtrapaLoCorrecto/`, `Art/CortaSinFallar/`, `Art/Equilibrio/` y
`Art/SigueLaSecuencia/` siguen en el repo, pero ninguna escena los usa, salvo la
ficha `SigueLaSecuencia/Prefabs/Step`. Volver a uno es ponerlo en su campo; el
fondo del río de Equilibrio, en cambio, ya no llena el cuadro: las extensiones que
lo completaban estaban en la escena y se quitaron.

Del kit propio, `ArbolRedondo`, `Cerezo` y `Arbusto` quedaron sin uso desde que
la vegetación viene del kit de Quaternius; siguen en `Escenario/Prefabs/Kit/` y en
`ambiente.py` de respaldo.

### Audio (RNF-06)

`unity/Assets/Audio/`. Todo en WAV mono de 44,1 kHz.

| Archivo | Qué es | Nivel |
| --- | --- | --- |
| `Efectos/Acierto.wav` | Dos notas que suben (Do6 → Mi6), 0,34 s | −22 dB RMS |
| `Efectos/Error.wav` | Una nota grave y quieta (Re4), 0,17 s: la mitad que el acierto | −28 dB RMS |
| `Voces/*.wav` | Las locuciones de la tabla de §7 | −18 dB RMS, todas iguales |
| `Voces/CuentaRegresiva.wav` | "Tres", "dos", "uno", una palabra por segundo | igual que las voces |

**Las voces son temporales:** salen de la voz sintética de Windows (Helena,
español de España) para poder probar ya. Se reemplazan por una grabación con los
mismos nombres de archivo y el mismo nivel.

Qué suena y cuándo lo decide `SessionSounds` (`unity/Assets/UI/Scripts/`), y lo
reproduce `SessionAudio`, que va dentro del prefab `CoreSystems`: así todo
minijuego tiene sonido sin agregar nada a su escena.

| Momento de la partida | Suena |
| --- | --- |
| Acierto / error | `Acierto` / `Error`. La omisión no suena, igual que no vibra |
| Empieza o se retoma la cuenta regresiva | `CuentaRegresiva` |
| Arranca el juego | `Ya` |
| Se cae el mando | `EsperandoTuMando` |
| Pausa del jugador | Nada |
| Termina la partida | `MuyBien` |

Una voz nueva corta a la anterior: nunca hablan dos a la vez (RNF-05).

---

## 9. En Unity (UI Toolkit)

Las pantallas de la partida ya están en Unity, en `unity/Assets/UI/`. Se usa UI
Toolkit y no Canvas: el UXML y el USS son texto, se revisan en el PR y pasan
casi directo desde la maqueta (bordes redondeados, temas con variables).

| Qué | Dónde |
| --- | --- |
| Estructura: sala, instrucciones, cuenta, HUD, pausa, sin mando y resultados | `Pantallas/Partida.uxml` |
| Tokens de §2; la clase `tema-claro` en la raíz pasa de B a A | `Pantallas/Tema.uss` |
| Medidas, en px de 1920 × 1080 | `Pantallas/Partida.uss` |
| Panel: *Scale With Screen Size*, 1920 × 1080, *Match* 0.5 | `Pantallas/PanelTv.asset` |
| Íconos y fondos, SVG importados como *Vector Image* | `Iconos/`, `Fondos/` |
| Nunito 700 y 800, licencia OFL | `Fuentes/` |
| Código: `SessionScreensView` y una vista por pantalla | `Scripts/` |
| Menú (sala, elegir juego, dificultad): estructura, medidas y código | `Pantallas/Menu.uxml`, `Pantallas/Menu.uss`, `Scripts/MenuScreensView.cs` (escena `MainMenu`) |

`SessionScreensView` va en el prefab `CoreSystems`, en el hijo "Pantallas de la
partida", junto al audio: toda escena que use `GameRunner` tiene estas pantallas
sin agregar nada. La casilla *Light Theme* del componente pasa al tema A.

Qué decide la UI y qué no:

- Qué pantalla se ve sale de `SessionScreens.For`: si falta un mando antes de
  empezar, la sala con el código y el QR; con la pausa y el mando desconectado,
  el HUD queda detrás.
- Inclinar el Mando 1 mueve el foco de los menús de pausa y de resultados
  (`FocusList`) y le manda `tap` al mando.
- Confirmar en las instrucciones y el botón de pausa los sigue resolviendo
  `SessionControls` (Piero). Por eso, en Unity, el audio de las instrucciones es
  un indicador y no una opción con foco: si la tuviera, el botón igual empezaría
  la cuenta.
- "Salir" y "Elegir otro juego" avisan con el evento `GameMenuRequested`;
  `GameMenuReturn`, en el mismo objeto del prefab, carga la escena `MainMenu`.
- El menú lo maneja el Mando 1: inclinar mueve el foco, el botón entra y, en
  Dificultad, pausa vuelve a elegir juego (el mando no tiene otro botón). Un
  minijuego que todavía no esté en el catálogo se ve apagado con "Pronto" y sin
  foco; hoy están los cuatro.
- Diseño del menú: cada tarjeta de juego tiene a la izquierda un escenario con
  el color de su juego (el mismo de su ícono) y, debajo del nombre, una ficha con
  el gesto con que se juega (inclinar o latigazo). En Dificultad, debajo del
  nombre va el récord del jugador (estrella y puntaje) si ya jugó esa dificultad;
  las cerradas apagan el ícono y el nombre y muestran un candado
  (`Iconos/UiCandado.svg`). La ayuda de abajo son fichas sueltas. Al cambiar de
  pantalla, la nueva entra una vez con fundido y 24 px (§5) y se queda quieta.
- Al entrar al menú, Unity le manda al mando el estado `playing`: si se salió
  desde la pausa, eso le quita la capa "Juego en pausa" que tapaba el botón.
- El puntaje en pantalla usa `Metrics/` (RF-15): 10 por acierto. Estrellas: 3 con el 80 % de aciertos o más,
  2 con el 50 % o más y 1 si no. Solo se ven las ganadas, nunca un hueco.
- El "+10" y "3 seguidos" salen debajo del puntaje: la UI no sabe dónde está el
  objeto, y `AtrapaView` ya tiñe la canasta en el acierto.
- Los récords se guardan por juego y dificultad en la PC. Dos estrellas en fácil
  desbloquean medio; dos en medio desbloquean difícil. En Dificultad, las
  cerradas se ven apagadas y el foco no llega a ellas.

Diferencias con la maqueta, por lo que USS no tiene: sin bordes punteados (el
chip "Esperando mando…" y el círculo del mando desconectado van con borde liso),
sin `box-shadow` (la sombra y el halo son los contenedores `.sombra` y `.halo`) y
sin números tabulares.

---

## 10. Qué falta

- Grabar las locuciones y reemplazar las temporales de `Audio/Voces/`.
- Que suene la frase del gesto en las instrucciones: `SessionSounds` todavía no
  tiene esa voz, y cambia según el minijuego.
- Probar en una partida real la lectura del mejor puntaje y la píldora
  "¡Nuevo récord!" del guardado local (RF-17).
- `Diagnostics/SessionDebugHud` (de Piero) ya no está en ninguna escena: las de
  Atrapa y Corta lo traían y dibujaba con `OnGUI` encima de estas pantallas. Si
  no se usa en otra, se puede borrar.
- Decidir si se borran los modelos anteriores de Kenney y sus fondos (§8): ya no
  los usa ninguna escena, salvo la ficha `Step` de Sigue la secuencia.
- `UiMusicaOff.svg` de Unity usa `clipPath` en vez de la máscara del original:
  el importador de SVG de Unity 6.3 falla con máscaras.
- El diseño anuncia secciones de componentes, tokens y movimiento, Unity y mando
  que no vinieron en la exportación: pedirlas a Claude Design antes de tocar el
  mando.

---

## 11. Neon Saber: concepto, no aprobado

La maqueta trae además [maqueta/neon-saber.html](maqueta/neon-saber.html), un
concepto del mismo proyecto de Claude Design para un juego de cortar con sables.
Está copiado **tal cual, como referencia visual**, y **no se construye así**:

- Fondo animado (láseres que pulsan, rejilla y arcos que avanzan) y viñeta:
  distractores (RNF-05).
- Neón saturado rojo, rosa y cian con mucho brillo: no son colores calmados.
- Fallar reinicia el combo a 0 y baja el multiplicador a la mitad: castiga el
  error, cuando el error se corrige y no se castiga.
- "COMBO", "SCORE" y "AUTOPLAY" en inglés y a 12–13 px, bajo el mínimo de 32 px.
- Dos sables y cubos de un color por sable, cuando el mando es un solo celular;
  y no hay objetos prohibidos que evitar, que es lo que pide Corta sin fallar
  (RF-13).

Si se quiere usar su idea (pista en perspectiva, objetos que se acercan), hay
que rediseñarlo contra estas reglas y acordarlo con Piero, que tiene el
minijuego.
