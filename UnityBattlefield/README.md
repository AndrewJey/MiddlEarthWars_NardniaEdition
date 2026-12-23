# Batalla en el bosque (Unity)

Versión animada del combate de MiddlEarth Wars: los diez personajes del juego MAUI se mueven, atacan y caen sobre un campo de batalla 2D en un bosque. Dos jugadores locales, por turnos.

## Abrir y jugar

1. En Unity Hub, añade la carpeta `UnityBattlefield` y ábrela con **Unity 6000.7.1f1**.
2. Abre `Assets/Scenes/ForestBattle.unity` y pulsa Play.

Desde el menú se empieza una partida (cada jugador escribe su nombre y elige personaje), se continúa la última guardada, y se ven las estadísticas, las reglas y los créditos. También se cambia el idioma y se activa el modo nocturno, que lleva el bosque a la noche.

Se juega con los botones de la pantalla o con el teclado. Las teclas de movimiento siguen la pantalla, por eso cambian según el jugador:

| Acción | Jugador 1 | Jugador 2 |
| --- | --- | --- |
| Avanzar | `D` o `→` | `A` o `←` |
| Retroceder | `A` o `←` | `D` o `→` |
| Atacar | `Espacio` | `Espacio` |
| Sanar | `H` | `H` |
| Volver | `Esc` | `Esc` |

En Android, el botón o gesto de volver hace lo mismo que `Esc`. Mientras se escribe un nombre, la primera vez solo termina la escritura.

### Crear los ejecutables

| Menú | Resultado | Necesita |
| --- | --- | --- |
| **Middlearth > Build for Windows** | `Builds/Windows/MiddlearthForest.exe` | Nada más |
| **Middlearth > Build for Android** | `Builds/Android/MiddlearthForest.apk` | El módulo **Android Build Support** de Unity Hub, con OpenJDK y SDK/NDK |

El APK es para teléfonos de 64 bits con Android 8 o posterior y se juega en horizontal. Se instala junto al juego MAUI, sin reemplazarlo.

### Firma para publicar

Sin configurar nada, el APK se firma con la clave de pruebas de este PC. Sirve para probar, pero no para publicar: si la clave cambia, los jugadores tienen que desinstalar el juego para actualizarlo y pierden sus partidas.

Antes del primer release, crea una clave propia en **Edit > Project Settings > Player > Android > Publishing Settings > Keystore Manager** y guárdala fuera del repositorio. Unity no recuerda las contraseñas: hay que escribirlas cada vez que se abre el proyecto.

Para Windows se publica la carpeta `Builds/Windows` completa en un `.zip`, sin las subcarpetas que terminen en `DoNotShip`, si las hay. El `.exe` solo no funciona.

Los pasos para numerar y publicar una versión están en el [README principal](../README.md#publicar-una-versión).

### Probar en Android

Hace falta un teléfono. Esta versión de Unity ya no compila para x86_64, y los emuladores de PC cierran el juego: la traducción de ARM64 de Android 14 (imágenes "Google APIs") no conoce `SEVL` ni `WFE`, dos instrucciones que usa el motor de Unity.

## Idiomas

Español, inglés, portugués y japonés. La primera vez se usa el idioma del dispositivo, o inglés si no es uno de los cuatro. Se cambia en el menú y el juego lo recuerda.

Los textos están en `Texts.cs` (combate) y `TextsScreens.cs` (menús, reglas y créditos). Cada uno lleva sus cuatro traducciones juntas, así que el proyecto no compila si falta una.

## Fuentes

| Fuente | Uso |
| --- | --- |
| LifeCraft (WarCraft) | Títulos y resultado |
| StarCraft | Botones |
| Ubuntu Mono | El resto de los textos |
| Exocet Heavy | Títulos y botones con acentos, que LifeCraft y StarCraft no tienen |

El japonés usa la fuente del sistema.

## Música y sonidos

La música es la del juego MAUI. Los efectos (ataques, impactos, magia, sanación, pasos y fallos) los genera `Tools/make_sounds.py`, así que no dependen de archivos de terceros. Para cambiarlos, edita el script y ejecútalo con Python y numpy:

```
python Tools/make_sounds.py
```

`FighterRig.cs` indica qué suena con cada personaje. Los volúmenes de la música y de los efectos están en el objeto `Battle` de la escena.

## Partidas guardadas y estadísticas

Se guardan en el dispositivo, en dos archivos JSON: `battles.json` y `records.json`. La pantalla de reglas muestra la carpeta; en Windows es `%USERPROFILE%\AppData\LocalLow\Middlearth\Middlearth Wars - Forest Battle`. No se comparten con el juego MAUI, que usa SQLite.

Si un archivo está dañado, el juego lo conserva con la extensión `.damaged` y empieza uno nuevo.

## Límites del campo

Se cambian en el objeto `Battle` de la escena, sin tocar código:

| Límite | Campo | Valor | Efecto |
| --- | --- | --- | --- |
| Espacio total | `cells` | 8 casillas | Nadie sale del campo |
| Máximo retroceso | `maxDistance` | 3 | No se puede retroceder si la distancia ya es la máxima |
| Máximo avance | — | distancia 0 | Los personajes quedan cara a cara y no se cruzan |
| Inicio | `startDistance` | 2 | Distancia al empezar |

Al llegar a un límite, el botón se desactiva y dice cuál es.

## Diferencias con el juego MAUI

El daño, la curación y los alcances son los mismos. Cambia esto:

- Un movimiento bloqueado por un límite no gasta el turno.
- Con la vida completa no se puede sanar, así que sanar no sirve para pasar el turno.
- El borde del campo es un límite nuevo.
- La vida nunca baja de 0 y morir por sangrado termina la batalla al instante.

## Organización

| Carpeta | Contenido |
| --- | --- |
| `Assets/Scripts/Domain` | Reglas, partida guardada y estadísticas en C# puro, sin Unity |
| `Assets/Scripts/Presentation` | Personajes, bosque, efectos, sonidos y guardado en disco |
| `Assets/Scripts/Presentation/Screens` | Una clase por pantalla; `Navigator.cs` decide cuál sigue |
| `Assets/Tests` | Pruebas de reglas (EditMode) y de la escena (PlayMode) |
| `ArtPipeline` | Retratos e icono originales, y los scripts de Python que generan con ellos los sprites, el bosque y el icono de Android |
| `Tools` | Script de Python que genera los sonidos |

Cada personaje es una sola imagen sobre una malla que el código deforma. `FighterRig.cs` indica, por personaje, dónde están el arma y los pies.

## Regenerar las imágenes

Con Python, Pillow y numpy, desde `ArtPipeline`:

```
python cutouts.py
python forest.py
python icon.py
```

`cutouts.py` recorta los retratos de `ArtPipeline/portraits`. `forest.py` necesita que los recortes ya existan. `icon.py` separa `ArtPipeline/app_icon.png` en las capas que usa Android.

Los retratos y el icono son copias de los del juego MAUI. Cambiarlos aquí no cambia el otro juego.
