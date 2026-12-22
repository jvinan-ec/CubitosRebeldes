# Jefe VR — prototipo móvil contra el jefe

Juego de Jonathan: **1 Quest (el jefe) + 1 móvil (el héroe)** en la
misma WiFi. Un solo proyecto Unity, **dos APK**: uno para Quest y
otro para el móvil. El rol se decide al compilar con un símbolo:

- APK Quest → símbolo `JEFE_QUEST` (jefe, anfitrión de la partida)
- APK móvil → símbolo `JEFE_MOVIL` (héroe, busca al jefe por WiFi)

## Qué hace ya el prototipo

- Arena de 20×20 m creada por código (suelo, muros, cartel de vidas).
- **Jefe (Quest):** cámara y manos reales por OpenXR, manos rojas
  visibles. Ataque aplastón con el gatillo de cualquier mando o
  golpeando hacia abajo con la mano. Vida 300.
- **Héroe (móvil):** joystick táctil a la izquierda, arrastrar a la
  derecha para mirar, botón DISPARO abajo a la derecha. Vida 100.
  Cada disparo que toca al jefe le quita 10.
- **Red LAN por UDP** (puerto 47831), sin servidores ni paquetes
  externos: el móvil encuentra a las Quest por broadcast en la
  misma WiFi. Posiciones 15 veces/s, vidas 4 veces/s.
- **Fin de partida:** si el jefe llega a 0 gana el héroe; si el
  héroe llega a 0 gana el jefe. Revancha con tecla R (Editor/móvil
  con teclado) o gatillo en Quest.
- En el Editor sin gafas se puede probar la lógica: al darle a Play
  salen dos botones para elegir rol (jefe: WASD + ratón + Espacio;
  héroe: WASD + ratón + clic).

## Qué NO está hecho todavía (honesto)

- **No hay APK compilados.** Este proyecto se preparó en un entorno
  Linux sin Unity, así que nadie ha compilado ni probado el código
  en un dispositivo todavía. La primera compilación puede dar
  errores pequeños que corregiremos juntos con lo que veas.
- Sin sonido, sin modelos bonitos (todo son cápsulas y esferas),
  sin más de 1 héroe, sin online fuera de casa. Eso viene después
  de que el prototipo se juegue.

## Qué necesitas instalar en tu PC (una sola vez)

1. **Unity Hub** desde unity.com/download.
2. En Unity Hub, instala **Unity 6 LTS** (la última 6000.x que te
   ofrezca) marcando estos módulos:
   - **Android Build Support** (con Android SDK & NDK Tools y
     OpenJDK que propone el propio instalador).
   - **Microsoft Visual Studio** si no lo tienes (para editar C#;
     opcional, sirve cualquier editor).
3. Cuenta gratuita de Unity (Personal) e inicia sesión en Hub.
4. En las **Quest**: modo desarrollador activado (app Meta Horizon
   en el móvil → tu visor → Ajustes → Modo desarrollador). Sin eso
   no se puede instalar el APK.
5. En el **móvil**: permitir instalar APK (al abrir el archivo te
   lo pedirá; o depuración USB si prefieres instalar por cable).

## Abrir el proyecto

1. Copia la carpeta `jefe-vr` a tu PC.
2. Unity Hub → **Add → Add project from disk** → elige `jefe-vr`.
3. Ábrelo con Unity 6 LTS. Si avisa de que la versión no coincide
   exactamente, acepta abrirlo con la tuya.
4. Abre la escena `Assets/Scenes/Main.unity` (doble clic). Solo
   tiene un objeto `Bootstrap` con el script `GameManager`; todo
   lo demás se crea al jugar.
   - Si la escena diera algún error al abrir (nunca se abrió en
     Unity), crea una escena nueva vacía, añade un objeto vacío
     llamado `Bootstrap`, arrástrale el script
     `Assets/Scripts/GameManager.cs` y guarda como `Main`.
5. Prueba rápida en PC: botón **Play** → elige un rol. Para probar
   los dos a la vez en el mismo PC harían falta dos instancias;
   lo normal es probar ya con Quest + móvil.

## Configurar Quest (OpenXR) — una sola vez

1. **Window → Package Manager → + → Add package by name**:
   `com.unity.xr.management` y luego `com.unity.xr.openxr`.
   (O instálalos desde la lista «Unity Registry»: XR Plugin
   Management y OpenXR Plugin.)
2. **Edit → Project Settings → XR Plug-in Management**: pestaña
   **Android**, marca **OpenXR** y **Initialize XR on Startup**.
3. En **XR Plug-in Management → OpenXR** (pestaña Android):
   - Interaction Profiles: añade **Oculus Touch Controller Profile**.
   - Feature Groups: marca **Meta Quest Support** si aparece
     (puede pedir instalar el paquete Meta OpenXR; acéptalo).
4. **File → Build Profiles** (en Unity 6; en versiones anteriores
   File → Build Settings): plataforma **Android → Switch Platform**.
   Añade la escena `Main` a la lista de escenas (Add Open Scenes).
5. **Edit → Project Settings → Player → Android**:
   - Company/Product Name: los que quieras (ej. Jonathan / Jefe VR).
   - **Scripting Define Symbols**: escribe `JEFE_QUEST`.
   - Other Settings → **Minimum API Level**: Android 10 (API 29) o
     superior. **Target Architectures**: solo **ARM64**.
   - Internet Access: **Require** (para la red local).
6. Conecta las Quest por USB, acepta en el visor el aviso de
   depuración, y en Build Profiles elige tu visor en **Run Device**.
7. **Build And Run** → guarda como `JefeVR-Quest.apk`. Se instala
   y arranca en las Quest: verás la arena y «Esperando al héroe».

## Compilar el APK del móvil

1. **Edit → Project Settings → Player → Android → Scripting Define
   Symbols**: cambia `JEFE_QUEST` por `JEFE_MOVIL`.
2. **XR Plug-in Management → Android**: desmarca **OpenXR** para
   esta compilación (el móvil no es VR; si queda marcado, el APK
   puede arrancar en modo VR y verse mal).
3. **Build** (sin Run, o Build And Run con el móvil por USB) →
   guarda como `JefeVR-Movil.apk` y pásalo al móvil para instalarlo.
4. Recuerda: al volver a compilar para Quest, pon otra vez
   `JEFE_QUEST` y marca OpenXR. Es el único cambio entre APK.

## Primera prueba (lo que probarás tú)

1. Quest y móvil en **la misma WiFi** (nada de datos móviles).
2. Abre el juego en las Quest: arena, tus manos rojas, cartel
   «Esperando al héroe en la WiFi...».
3. Abre el juego en el móvil: debe poner «Conectado al jefe» y
   verás al jefe gigante rojo; en las Quest verás al héroe azul.
4. Muévete con el joystick, apunta con la mira `+` y dispara:
   la vida del jefe baja de 10 en 10.
5. En Quest, gatillo o golpe hacia abajo cerca del héroe: su vida
   baja de 20 en 20 y en el móvil se ve el anillo naranja.
6. Alguien llega a 0 → cartel de ganador. Gatillo en Quest para
   la revancha.
7. Cuéntame qué ves y qué falla (foto o captura si puedes) y
   corregimos por partes, como con SaberLights.

## Si algo falla

- **El móvil no encuentra al jefe:** misma WiFi en los dos,
  desactiva VPN, y prueba a abrir primero el juego en Quest.
  Algunos routers bloquean el broadcast entre dispositivos
  («aislamiento de clientes»): desactívalo en el router.
- **En Quest se ve en 2D o negro:** revisa OpenXR marcado en la
  pestaña Android y el símbolo `JEFE_QUEST`.
- **En el móvil arranca como VR:** desmarca OpenXR y recompila.
- **Errores rojos al abrir el proyecto:** cópiame el texto exacto
  de la consola y lo arreglo en el código.

## Estructura

- `Assets/Scripts/GameManager.cs` — partida, vidas, arena, fin.
- `Assets/Scripts/BossController.cs` — jefe Quest (XR + manos).
- `Assets/Scripts/HeroController.cs` — héroe móvil (táctil).
- `Assets/Scripts/LanLink.cs` — red local UDP y descubrimiento.
- `Assets/Scripts/NetUtil.cs` — formato de mensajes.
- `Assets/Scenes/Main.unity` — escena con el objeto Bootstrap.
