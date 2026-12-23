# Middlearth Wars – Nardnia Edition

Combate de fantasía por turnos para dos jugadores en el mismo dispositivo. Este repositorio contiene **dos juegos independientes** con los mismos personajes:

| | Clásico | Bosque |
| --- | --- | --- |
| Qué es | El juego original, hecho para un proyecto universitario | La versión animada, en un campo de batalla 2D |
| Carpeta | [`CombatFantasyGame/`](CombatFantasyGame/README.md) | [`UnityBattlefield/`](UnityBattlefield/README.md) |
| Tecnología | .NET MAUI 9 y SQLite | Unity 6000.7.1f1 y archivos JSON |
| Plataformas | Android | Android y Windows |
| Identificador en Android | `com.andrewjey.middlearthwars` | `com.andrewjey.middlearthforest` |
| Etiquetas de versión | `clasico-vX.Y.Z` | `bosque-vX.Y.Z` |

Los dos viven en `main` y se pueden instalar en el mismo teléfono. El README de cada carpeta explica cómo abrirlo, jugarlo y modificarlo.

## Trabajar en un juego sin tocar el otro

- Ninguno usa archivos del otro. Las imágenes, la música y las fuentes que comparten están copiadas en cada carpeta.
- Un cambio de reglas, textos o imágenes en uno **no llega al otro**. Si debe estar en los dos, hay que hacerlo dos veces.
- Crea una rama por cambio y empieza su nombre por el juego, por ejemplo `clasico/nuevo-sonido` o `bosque/nuevo-escenario`.

## Compilar

**Clásico**, desde la raíz del repositorio:

```bash
dotnet publish CombatFantasyGame/CombatFantasyGame.csproj -f net9.0-android -c Release
```

**Bosque**, desde el menú de Unity: **Middlearth > Build for Android** o **Middlearth > Build for Windows**.

## Publicar una versión

Cada juego lleva su propia numeración. Publicar uno no obliga a publicar el otro.

1. Sube el número de versión y guárdalo en `main`:

   | | Clásico | Bosque |
   | --- | --- | --- |
   | Versión visible | `android:versionName` en `CombatFantasyGame/Platforms/Android/AndroidManifest.xml` | **Version** en **Edit > Project Settings > Player** |
   | Número interno, siempre mayor que el anterior | `ApplicationVersion` en `CombatFantasyGame/CombatFantasyGame.csproj` | **Bundle Version Code**, en la misma ventana |

   En el clásico, `versionName` manda sobre las líneas `ApplicationDisplayVersion` del `.csproj`. Cámbialas también, para que digan lo mismo.

2. Compila el juego con su clave de firma. El README de cada carpeta dice cómo.
3. Crea la etiqueta y el release con los archivos compilados. Por ejemplo, para el Bosque:

   ```bash
   git tag -a bosque-v1.0.0 -m "Bosque 1.0.0"
   git push origin bosque-v1.0.0
   gh release create bosque-v1.0.0 UnityBattlefield/Builds/Android/MiddlearthForest.apk --title "Bosque 1.0.0" --notes "Primera versión"
   ```

Android solo actualiza un juego instalado si la versión nueva está firmada **con la misma clave** que la anterior. Guarda una copia de cada clave y de su contraseña fuera del repositorio, que las ignora a propósito.

La etiqueta `v1.0.5` es anterior a esta separación. Conserva el juego clásico con la escopeta, antes de la espada y de la regla de perder el turno al fallar.

El APK de ese release usa el identificador `com.andrewjey.middearthwars`, sin la «l» de «middlearth». El proyecto actual usa `com.andrewjey.middlearthwars`, así que una versión nueva del clásico se instala como otra aplicación y no actualiza la de `v1.0.5`.
