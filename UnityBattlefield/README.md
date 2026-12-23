# Batalla en el bosque (Unity)

Versión animada del combate de MiddlEarth Wars: los diez personajes del juego MAUI se mueven, atacan y caen sobre un campo de batalla 2D en un bosque. Dos jugadores locales, por turnos.

## Abrir y jugar

1. En Unity Hub, añade la carpeta `UnityBattlefield` y ábrela con **Unity 6000.7.1f1**.
2. Abre `Assets/Scenes/ForestBattle.unity` y pulsa Play.

Se juega con los botones de la pantalla o con el teclado. Las teclas de movimiento siguen la pantalla, por eso cambian según el jugador:

| Acción | Jugador 1 | Jugador 2 |
| --- | --- | --- |
| Avanzar | `D` o `→` | `A` o `←` |
| Retroceder | `A` o `←` | `D` o `→` |
| Atacar | `Espacio` | `Espacio` |
| Sanar | `H` | `H` |

Para crear el ejecutable de Windows: menú **Middlearth > Build for Windows**. Queda en `Builds/Windows/MiddlearthForest.exe`.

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
- Los textos están solo en español.

## Organización

| Carpeta | Contenido |
| --- | --- |
| `Assets/Scripts/Domain` | Reglas en C# puro, sin Unity |
| `Assets/Scripts/Presentation` | Personajes, bosque, efectos y pantalla |
| `Assets/Tests` | Pruebas de reglas (EditMode) y de la escena (PlayMode) |
| `ArtPipeline` | Scripts de Python que generan los sprites y el bosque |

Cada personaje es una sola imagen sobre una malla que el código deforma. `FighterRig.cs` indica, por personaje, dónde están el arma y los pies.

## Regenerar las imágenes

Con Python, Pillow y numpy, desde `ArtPipeline`:

```
python cutouts.py
python forest.py
```

`cutouts.py` recorta los retratos de `CombatFantasyGame/Resources/Images`. `forest.py` necesita que los recortes ya existan.
