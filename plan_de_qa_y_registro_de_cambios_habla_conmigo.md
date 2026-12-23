# Plan Maestro de QA, Mejoras y Registro de Cambios — *Habla Conmigo*

* **Proyecto:** Habla Conmigo (App de apoyo comunicativo para niños con TEA / retraso del lenguaje)
* **Entorno técnico:** Unity 2022.3 LTS · URP Mobile (Android / iOS) · TextMeshPro · Landscape 1920×1080 · 100% Offline-first
* **Fase actual:** Pruebas en dispositivo móvil (QA) y pulido pre-lanzamiento
* **Última actualización:** 23/12/2026

---

## 1. Registro de Cambios (Changelog de QA)

Actualiza esta tabla conforme vayas completando y validando cada bloque en Unity y en dispositivo móvil.

| Versión | Fecha | Bloque / Sprint | Resumen de cambios aplicados | Estado |
| :--- | :--- | :--- | :--- | :--- |
| `v0.9-qa0` | 23/12/2026 | Levantamiento QA | Registro inicial de bugs y mejoras detectados en pruebas móviles y planificación en 4 sprints. | Completado |
| `v0.9-qa1` | 23/12/2026 | **Sprint QA-1** | Sincronización de fin de audio/TTS en cuentos (`BUG-01`), separación galería/cámara (`BUG-02`), normalización de orientación EXIF/`UIImageOrientation`/`WebCamTexture` (`BUG-03`) y cámara nativa + modal fallback a pantalla completa (`MEJ-05`). | En pruebas |
| `v0.9-qa2` | 23/12/2026 | **Sprint QA-2** | Eliminación de `"con"` colgante en nivel ★ (`BUG-04`), reglas semánticas/conectores dinámicos/concordancia y filtrado positivo en niveles ★★/★★★ (`BUG-05`), y respaldo TTS en Unity Editor Windows (`BUG-06`). | En pruebas |
| `v0.9-qa3` | 23/12/2026 | **Sprint QA-3** | Música diferenciada por escena con *crossfade*, *ducking* automático y SFX suaves en `CooldownButton` (`MEJ-01`), límite finito de 8 tarjetas con progreso y cierre en *Tarjetas Vivas* (`MEJ-02`), y celebración pastel reutilizable `LevelCelebrationOverlay` respetando `Calma Total` en las 4 actividades (`MEJ-03`). | En pruebas |
| `v0.9-qa4` | 23/12/2026 | **Sprint QA-4** | Botón permanente de Guía Rápida (`QuickGuideController`) con 4 pestañas, aviso de complemento terapéutico, recorrido guiado interactivo reutilizable (`GuidedTourController`) respetando `Calma Total` y persistencia en `parental_config.json` (`MEJ-04`). | En pruebas |

**Archivos creados/modificados en `v0.9-qa1`:**
- `Assets/Plugins/Android/HablaConmigoTTSListener.java` (nuevo)
- `Assets/Plugins/Android/HablaConmigoTempPhotoProvider.java` (nuevo)
- `Assets/Plugins/Android/HablaConmigoMediaActivity.java` (nuevo)
- `Assets/Plugins/Android/AndroidManifest.xml` (modificado)
- `Assets/_Project/Plugins/iOS/NativeTTSBridge.mm` (modificado)
- `Assets/_Project/Plugins/iOS/NativeMediaBridge.mm` + `.meta` (nuevos)
- `Assets/_Project/Scripts/Editor/IosMediaPlistPostProcessor.cs` (nuevo)
- `Assets/_Project/Scripts/Audio/NativeTTSBridge.cs` (modificado)
- `Assets/_Project/Scripts/Audio/AudioManager.cs` (modificado)
- `Assets/_Project/Scripts/Activities/StoriesActivityController.cs` (modificado)
- `Assets/_Project/Scripts/Data/NativeMediaBridge.cs` (nuevo)
- `Assets/_Project/Scripts/Data/MediaFileManager.cs` (modificado)
- `Assets/_Project/Scripts/Caregiver/CustomCardCreator.cs` (modificado)
- `Assets/_Project/Scripts/Editor/Sprint5SceneSetup.cs` (modificado)

**Archivos modificados en `v0.9-qa2`:**
- `Assets/_Project/Scripts/Data/BuildActionCatalogSO.cs` (modificado)
- `Assets/_Project/Scripts/Activities/BuildActionActivityController.cs` (modificado)
- `Assets/_Project/Scripts/Editor/Sprint4SceneSetup.cs` (modificado)
- `Assets/_Project/Scripts/Audio/NativeTTSBridge.cs` (modificado)
- `Assets/_Project/Scripts/Audio/AudioManager.cs` (modificado)

**Archivos creados/modificados en `v0.9-qa3`:**
- `Assets/_Project/Scripts/Audio/AudioPaletteSO.cs` (nuevo)
- `Assets/_Project/Scripts/Audio/AudioManager.cs` (modificado)
- `Assets/_Project/Scripts/UI/CooldownButton.cs` (modificado)
- `Assets/_Project/Scripts/UI/ProfileSelectController.cs` (modificado)
- `Assets/_Project/Scripts/UI/KidHubController.cs` (modificado)
- `Assets/_Project/Scripts/UI/LevelCelebrationOverlay.cs` (nuevo)
- `Assets/_Project/Scripts/Activities/CardsActivityController.cs` (modificado)
- `Assets/_Project/Scripts/Activities/MagicBoxActivityController.cs` (modificado)
- `Assets/_Project/Scripts/Activities/BuildActionActivityController.cs` (modificado)
- `Assets/_Project/Scripts/Activities/StoriesActivityController.cs` (modificado)
- `Assets/_Project/Scripts/Editor/SprintQA3AudioAndScenesSetup.cs` (nuevo)

**Archivos creados/modificados en `v0.9-qa4`:**
- `Assets/_Project/Scripts/Data/LocalStorageModels.cs` (modificado)
- `Assets/_Project/Scripts/UI/QuickGuideController.cs` (nuevo)
- `Assets/_Project/Scripts/UI/GuidedTourController.cs` (nuevo)
- `Assets/_Project/Scripts/UI/ProfileSelectController.cs` (modificado)
- `Assets/_Project/Scripts/UI/KidHubController.cs` (modificado)
- `Assets/_Project/Scripts/Caregiver/CaregiverPanelController.cs` (modificado)
- `Assets/_Project/Scripts/Editor/SprintQA4GuideAndTourSetup.cs` (nuevo)

---

## 2. Catálogo de Hallazgos (Bugs y Mejoras)

### 2.1 Errores Detectados (Bugs)

| ID | Módulo / Escena | Prioridad | Sprint | Estado | Descripción del fallo | Solución definida |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **BUG-01** | Cuentos Cotidianos (`06_Activity_Stories`) | Alta | QA-1 | `[~]` En pruebas | Al seleccionar una acción interactiva y comenzar su narración, salta inmediatamente a la siguiente escena cortando el audio a medias. | Bloquear el avance automático hasta que el audio/TTS termine por completo + pausa breve natural (~0.6 s), sin agregar botón manual de "Continuar". |
| **BUG-02** | Zona Cuidador — Galería (`07_CaregiverPanel`) | Alta | QA-1 | `[~]` En pruebas | Al tocar **"Elegir foto"** para cargar desde galería, se vuelve a ejecutar la acción de tomar foto con la cámara. | Corregir el enlace del botón y la llamada nativa en `MediaFileManager` para abrir el selector de galería del sistema operativo. |
| **BUG-03** | Zona Cuidador — Cámara (`07_CaregiverPanel`) | Alta | QA-1 | `[~]` En pruebas | Al tomar una fotografía para personalizar una tarjeta, la imagen aparece **de cabeza (patas arriba / invertida 180°)** en el *preview*. | Corregir orientación vertical y rotación leyendo EXIF / `videoRotationAngle` + `videoVerticallyMirrored` antes de mostrar y guardar la textura. |
| **BUG-04** | Arma la Acción — Nivel ★ (`05_Activity_BuildAction`) | Media | QA-2 | `[~]` En pruebas | En frases cortas de 2 palabras (nivel 1 estrella), la oración siempre termina con el conector suelto `"con"`. | Insertar conectores dinámicamente solo cuando exista una casilla posterior activa y ocupada. |
| **BUG-05** | Arma la Acción — Niveles ★★/★★★ (`05_Activity_BuildAction`) | Media | QA-2 | `[~]` En pruebas | Permite construir frases ilógicas o con carga negativa (ej. *"El perrito come el juguete triste"*, *"Niño lee una manzana tranquilo"*). | Implementar reglas de compatibilidad semántica y conectores adecuados entre verbo → objeto → contexto/emoción, filtrando opciones válidas. |
| **BUG-06** | Audio / Narración en Editor (`AudioManager` / `NativeTTSBridge`) | Media | QA-2 | `[~]` En pruebas | La narración se escucha en el celular, pero no emite sonido en el Editor de Unity, obligando a compilar *builds* para validar cambios. | Reproducir clips `.ogg` vía `AudioSource` y agregar respaldo de voz de escritorio en `NativeTTSBridge` bajo `#if UNITY_EDITOR_WIN`. |

### 2.2 Mejoras Planificadas (Corto Plazo)

| ID | Módulo / Escena | Prioridad | Sprint | Estado | Situación actual | Mejora definida |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **MEJ-01** | Audio Global (`AudioManager` / `CooldownButton`) | Media | QA-3 | `[~]` En pruebas | Falta música ambiental y los botones no emiten sonido de retroalimentación al presionarse. | Música suave para inicio/Hub y melodías diferenciadas por minijuego con *ducking* automático + SFX táctiles en botones, respetando los modos sensoriales. |
| **MEJ-02** | Tarjetas Vivas (`03_Activity_Cards`) | Media | QA-3 | `[~]` En pruebas | La actividad funciona de forma indefinida sin cierre. | Establecer límite configurable de tarjetas/rondas por partida (ej. 8–10) con cierre predecible y opciones de repetir o volver al Hub. |
| **MEJ-03** | Todas las actividades | Media | QA-3 | `[~]` En pruebas | Al completar un nivel falta una retroalimentación visual más gratificante. | Agregar animación/efecto visual de celebración amable al finalizar cada actividad (suavizado sin partículas en `Calma Total`). |
| **MEJ-04** | Inicio / Hub / Cuidador (`01_ProfileSelect`, `02_KidHub`, `07_CaregiverPanel`) | Media | QA-4 | `[~]` En pruebas | No hay botón permanente de instrucciones ni recorrido guiado para entender la app y la Zona Cuidador. | Agregar botón permanente de **"Guía rápida"** y un sistema reutilizable de **recorrido guiado interactivo** paso a paso. |
| **MEJ-05** | Zona Cuidador — Cámara (`07_CaregiverPanel`) | Alta | QA-1 | `[~]` En pruebas | Tomar fotos desde el recuadro pequeño de *preview* en tiempo real es incómodo. | Abrir cámara nativa (o modal a pantalla completa con confirmación `✓`) y colocar la foto ya corregida en el recuadro de *preview*. |

---

## 3. Reglas de Trabajo para Todos los Sprints

* **Entorno en Antigravity:** Abrir un **chat nuevo** por cada Sprint, usar **Orquestador (Neon)** (o **Gemini Neon**), mantener activa únicamente la skill `ponytail` (`/ponytail full`) y dejar apagado cualquier MCP externo (`bb-mcp`).
* **Restricciones técnicas:** Compatibilidad estricta con **Unity 2022.3 LTS**, **TextMeshPro**, **Landscape 1920×1080**, **100% offline-first** y **sin editar archivos `.unity` en YAML a mano** (todo cambio de escena vía script de Editor).
* **Principios pedagógicos y sensoriales:** Respetar `Dinámico`, `Equilibrado` y `Calma Total` (en `Calma Total`, expresiones 2D 100% legibles y cero música/partículas/movimientos bruscos), usar `CooldownButton` contra spam táctil y mantener siempre el error amable (sin zumbidos ni "X" roja).
* **Control de versiones:** Realizar un `git commit` limpio al validar cada Sprint antes de iniciar el siguiente.

---

## 4. Plan de Ejecución por Sprints

### Sprint QA-1 — Narración de Cuentos y Cámara/Galería (Crítico)
**Alcance:** `BUG-01`, `BUG-02`, `BUG-03`, `MEJ-05`

#### Prompt para Antigravity IDE
```text
/ponytail full

Revisa los scripts actuales de `06_Activity_Stories` (cuentos), `AudioManager`, `NativeTTSBridge`, y el flujo de captura/selección de imágenes en `07_CaregiverPanel` (`CustomCardCreator`, `MediaFileManager` o equivalentes) en `Assets/_Project/`. Proyecto en Unity 2022.3 LTS, 100% offline-first, sin editar YAML de escenas a mano.

Ejecuta ÚNICAMENTE el Sprint QA-1 con estos 4 arreglos:

1. BUG-01 — Esperar fin real de narración en `06_Activity_Stories` (sin botón "Continuar"):
   - Al elegir una acción interactiva y comenzar la narración de respuesta/escena, bloquea la transición automática hasta que el `AudioClip` o el `NativeTTSBridge` termine realmente de reproducirse.
   - Agrega un callback/estado real de finalización en `NativeTTSBridge` (usando `UtteranceProgressListener` en Android y `AVSpeechSynthesizerDelegate` en iOS, con un respaldo calculado por duración estimada del texto + margen de seguridad si el sistema operativo no dispara el evento).
   - Añade una pausa natural breve (~0.6 s) al finalizar el audio antes de pasar a la siguiente escena. NO agregues un botón manual de "Continuar" para no romper el ritmo de la historia.

2. BUG-02 — Separar correctamente Galería y Cámara en Zona Cuidador:
   - Revisa los listeners de los botones "Elegir foto" (galería) y "Tomar foto" (cámara) en `07_CaregiverPanel` y en su generador de Editor.
   - Asegura que "Elegir foto" invoque el selector de galería nativo (Android/iOS) y cargue la imagen elegida en el preview sin lanzar el flujo de cámara.

3. BUG-03 — Corregir foto de cabeza (invertida 180° / patas arriba):
   - Corrige la orientación de las fotos capturadas y cargadas desde galería leyendo la orientación EXIF (Android/iOS) y/o `videoRotationAngle` + `videoVerticallyMirrored` (si usa `WebCamTexture`), aplicando la rotación/volteo vertical correspondiente sobre la `Texture2D` antes de mostrarla en el preview y antes de guardarla en disco.
   - Verifica también que el `RawImage` del preview no mantenga `uvRect` o rotaciones residuales de capturas previas.

4. MEJ-05 — Flujo cómodo para tomar fotos:
   - Sustituye la captura incómoda dentro del recuadro pequeño de preview por una llamada a la cámara nativa del dispositivo (preferido en Android/iOS, devolviendo la foto confirmada con el visto nativo del sistema) o, si se usa `WebCamTexture` como fallback, un modal de cámara a pantalla completa con botón grande de captura y confirmación (✓ / Repetir) que cierre la vista y coloque la foto ya corregida en el recuadro de preview de la tarjeta.

Reglas:
- NO toques `04_Activity_MagicBox` ni `05_Activity_BuildAction`.
- NO ejecutes Python ni hagas git commit/push.
- Al terminar, indícame si debo correr algún menú en Unity y qué verificar exactamente en el celular.
```

#### Checklist de verificación
- [ ] Compila en Unity con 0 errores en rojo.
- [ ] En celular, la narración de acciones en ambos cuentos se escucha completa y avanza sola al terminar.
- [ ] En Zona Cuidador, **"Elegir foto"** abre la galería y carga la imagen derecha.
- [ ] En Zona Cuidador, **"Tomar foto"** abre flujo cómodo de cámara y muestra/guarda la foto derecha (no de cabeza).
- [ ] Commit: `git commit -m "QA-1: sincronizar audio de cuentos y corregir camara/galeria en Zona Cuidador"`

---

### Sprint QA-2 — Lógica en *Arma la Acción* y Audio en Unity Editor
**Alcance:** `BUG-04`, `BUG-05`, `BUG-06`

#### Prompt para Antigravity IDE
```text
/ponytail full

Revisa los scripts y datos de `05_Activity_BuildAction` (Arma la Acción), `AudioManager` y `NativeTTSBridge` en `Assets/_Project/`. Proyecto en Unity 2022.3 LTS, 100% offline-first, sin editar YAML de escenas a mano.

Ejecuta ÚNICAMENTE el Sprint QA-2 con estos 3 arreglos:

1. BUG-04 — Eliminar conector colgante "con" en nivel ★ (2 casillas):
   - Revisa el ensamblador de frases en `05_Activity_BuildAction`.
   - Inserta preposiciones o conectores ("con", "un/una", "en", etc.) ÚNICAMENTE si la casilla siguiente está habilitada en el nivel actual y contiene una ficha asignada.
   - Verifica que en nivel ★ (2 casillas: Quién + Qué hace) la oración resultante nunca termine con "con" ni palabras sueltas (ej. "El perrito salta", "La niña lee").

2. BUG-05 — Coherencia semántica y conectores correctos en niveles ★★ y ★★★:
   - Define metadatos o etiquetas de compatibilidad en las fichas de `05_Activity_BuildAction` para que cada verbo especifique:
     * Qué categoría/subconjunto de objetos admite (ej. `come` → alimentos como manzana/pan; `lee` → libro/cuento; `juega` → pelota/juguete; `dibuja` → lápiz/cuaderno).
     * Qué conector natural usa el verbo con su objeto (ej. "come una manzana", "lee un libro", "juega con la pelota", no "lee una manzana" ni "come el juguete").
     * Qué emociones o lugares son coherentes y seguros/positivos para la 4.ª casilla en nivel ★★★ (evitando combinaciones negativas o absurdas como "come el juguete triste").
   - Al elegir un verbo (o al generar la bandeja de opciones del turno), filtra automáticamente las fichas válidas de las casillas siguientes para garantizar siempre oraciones gramaticalmente correctas, lógicas y adecuadas para niños con TEA.
   - Si el niño cambia el verbo cuando ya había fichas colocadas incompatibles, limpia o ajusta suavemente esas casillas sin mostrar errores bruscos.

3. BUG-06 — Escuchar narración de cuentos y TTS dentro del Editor de Unity (Windows):
   - En `AudioManager` / `06_Activity_Stories`, asegura que si existe un `AudioClip` `.ogg` asignado se reproduzca directamente vía `AudioSource` en Editor y móvil.
   - En `NativeTTSBridge`, agrega un respaldo exclusivo `#if UNITY_EDITOR_WIN` (usando SAPI/PowerShell ligero o `System.Speech` de forma asíncrona y no bloqueante, cancelable al detener PlayMode o cambiar de escena) para que cualquier texto que use TTS (cuentos sin `.ogg` o frases armadas en *Arma la Acción*) se escuche en voz alta en el Editor de Unity con callback de finalización compatible con BUG-01.

Reglas:
- NO rompas las escenas ya configuradas en Sprints anteriores ni la compatibilidad Android/iOS (todo el código de voz de escritorio debe ir aislado en `#if UNITY_EDITOR_WIN`).
- NO ejecutes Python ni hagas git commit/push.
- Al terminar, indícame qué menú ejecutar (si aplica) y qué casos probar en Unity Editor.
```

#### Checklist de verificación
- [ ] En Unity Editor (PlayMode) se escucha la narración de cuentos y frases de *Arma la Acción*.
- [ ] En *Arma la Acción* nivel ★ no aparece `"con"` al final de frases de 2 palabras.
- [ ] En niveles ★★ y ★★★ todas las combinaciones posibles son lógicas, gramaticales y positivas.
- [ ] Al detener PlayMode en Unity, la voz del Editor se detiene limpiamente.
- [ ] Commit: `git commit -m "QA-2: reglas semanticas en Arma la Accion y soporte TTS en Unity Editor"`

---

### Sprint QA-3 — Música Diferenciada, SFX de Botones, Fin en *Tarjetas Vivas* y Celebración
**Alcance:** `MEJ-01`, `MEJ-02`, `MEJ-03`

#### Prompt para Antigravity IDE
```text
/ponytail full

Revisa `AudioManager`, `CooldownButton`, `02_KidHub`, `03_Activity_Cards`, `04_Activity_MagicBox`, `05_Activity_BuildAction` y `06_Activity_Stories` en `Assets/_Project/`. Proyecto en Unity 2022.3 LTS, 100% offline-first, sin editar YAML de escenas a mano.

Ejecuta ÚNICAMENTE el Sprint QA-3 con estas 3 mejoras:

1. MEJ-01 — Música de fondo diferenciada + SFX de botones:
   - Extiende `AudioManager` con un canal dedicado de música de fondo (`musicSource`) con transición suave (*crossfade*) entre escenas y una configuración centralizada (`AudioPaletteSO` o similar) que asigne pistas distintas para:
     * Inicio / Hub (`01_ProfileSelect` y `02_KidHub`)
     * `03_Activity_Cards` (Tarjetas Vivas)
     * `04_Activity_MagicBox` (La Caja Mágica)
     * `05_Activity_BuildAction` (Arma la Acción)
     * `06_Activity_Stories` (Cuentos Cotidianos)
   - Implementa *ducking* automático: cuando se reproduzca una voz, palabra o narración, la música baja suavemente de volumen y vuelve a subir gradualmente al terminar la voz.
   - Respeta estrictamente los modos sensoriales: `Dinámico` (música suave normal), `Equilibrado` (música muy tenue al ~50%), `Calma Total` (música silenciada por completo).
   - Agrega SFX suaves y amables al presionar botones integrándolos directamente en `CooldownButton` (sin sobrecargar en `Calma Total`, donde el clic sea muy sutil o silenciado según preset).
   - Crea un script de Editor que genere clips suaves temporales (`.wav` limpios y cálidos, nada estridente) en `Assets/_Project/Art/Audio/Music/` y `Assets/_Project/Art/Audio/SFX/` y los vincule automáticamente para que sean 100% reemplazables después sin tocar código.

2. MEJ-02 — Límite de rondas en `03_Activity_Cards` (Tarjetas Vivas):
   - Agrega un progreso claro y finito por sesión en `03_Activity_Cards` (configurable desde Inspector/ScriptableObject, por defecto 8 o 10 tarjetas exploradas/escuchadas, mostrando un indicador visual amigable de progreso sin presión).
   - Al completar el límite de la ronda, registra la sesión en `ActivitySessionLogger` y muestra un panel cálido de cierre con la celebración de fin de nivel y dos botones grandes: "Jugar otra vez" y "Volver al Hub".
   - Mantiene intacta la posibilidad de filtrar por categorías durante la partida.

3. MEJ-03 — Animación y efecto visual de celebración al completar actividades:
   - Crea un componente reutilizable (`LevelCelebrationOverlay` o similar) invocado al completar cualquiera de las 4 actividades (`03_Activity_Cards`, `04_Activity_MagicBox`, `05_Activity_BuildAction`, `06_Activity_Stories`).
   - En `Dinámico` y `Equilibrado`: muestra una celebración cálida en paleta pastel (estrellitas/destellos suaves animados, brillo amable y reacción `Celebrate` + expresión feliz del personaje activo, más una fanfarria corta y suave).
   - En `Calma Total`: cero partículas ni destellos parpadeantes; muestra únicamente un mensaje cálido tranquilo con aparición suave (*fade*) y la expresión feliz del personaje.

Reglas:
- NO modifiques la lógica de pistas/descripciones de `04_Activity_MagicBox` (solo conecta su música y la celebración de cierre).
- NO adelantes todavía la tienda ni el sistema complejo de monedas/premios.
- NO ejecutes Python ni hagas git commit/push.
- Al terminar, indícame qué menú de Editor ejecutar y qué verificar en PlayMode.
```

#### Checklist de verificación
- [ ] Música diferenciada suena en Hub y cambia suavemente en cada minijuego.
- [ ] La música baja automáticamente (*ducking*) cuando suena una voz o narración.
- [ ] Los botones emiten sonido suave de confirmación táctil.
- [ ] En `Calma Total` no hay música ni partículas de celebración.
- [ ] *Tarjetas Vivas* concluye al llegar al límite de tarjetas y muestra el panel de celebración + repetir/volver.
- [ ] Commit: `git commit -m "QA-3: musica por escena, SFX de botones, limite en Tarjetas Vivas y celebracion"`

---

### Sprint QA-4 — Guía Rápida Permanente y Recorrido Guiado (Usabilidad)
**Alcance:** `MEJ-04`

#### Prompt para Antigravity IDE
```text
/ponytail full

Revisa `01_ProfileSelect`, `02_KidHub`, `07_CaregiverPanel`, `ProfileSelectController`, `ParentalGateController` y `LocalStorageService` en `Assets/_Project/`. Proyecto en Unity 2022.3 LTS, TextMeshPro, Landscape 1920x1080, 100% offline-first, sin editar YAML de escenas a mano.

Ejecuta ÚNICAMENTE el Sprint QA-4 (MEJ-04 — Botón permanente de Guía Rápida y Recorrido Guiado):

1. Botón permanente de "Guía rápida" (`?` / "Ayuda"):
   - Agrega un botón siempre visible, limpio y con `CooldownButton` en la esquina superior de `01_ProfileSelect` (y un acceso equivalente discreto para adultos en `02_KidHub` o dentro de `07_CaregiverPanel`) que abra un panel claro de **Guía Rápida** en cualquier momento.
   - Contenido estructurado por pestañas o tarjetas breves y legibles para cuidadores:
     * Cómo empezar (perfiles y niveles `★ / ★★ / ★★★`).
     * Las 4 actividades (qué entrena cada una en 1 línea clara).
     * Modos sensoriales (`Dinámico`, `Equilibrado`, `Calma Total`).
     * Zona Cuidador (PIN de 4 dígitos, creación de tarjetas con foto/voz y consulta de progreso).
   - Incluye un botón claro dentro del panel: **"Iniciar recorrido guiado"**.

2. Sistema reutilizable de Recorrido Guiado paso a paso (`GuidedTourController`):
   - Crea un overlay ligero y reutilizable que oscurezca suavemente el fondo y destaque con un marco/foco el elemento actual de la interfaz junto a una tarjeta explicativa corta con botones **"Anterior"**, **"Siguiente"** y **"Saltar / Cerrar"** (sin bloquear al usuario si quiere salir en cualquier paso).
   - Implementa dos recorridos breves:
     * **Tour de Inicio (`01_ProfileSelect`):** señala perfiles, selector de estrellas, botón de Guía Rápida y acceso a Zona Cuidador.
     * **Tour de Zona Cuidador (`07_CaregiverPanel`):** al entrar por primera vez a Zona Cuidador (o al pedirlo desde la ayuda), explica paso a paso las pestañas/funciones principales (crear tarjeta personalizada con foto y voz, ajustar modo sensorial y revisar progreso).
   - Guarda en `parental_config.json` (vía `LocalStorageService`) si el recorrido inicial ya fue visto para no repetirlo automáticamente cada vez, pero permitiendo relanzarlo siempre desde el botón de Guía Rápida.
   - Respeta los modos sensoriales (transiciones suaves sin parpadeos en `Calma Total`) y el diseño responsivo en 4:3, 16:9 y 20:9.

3. Generador seguro en Editor:
   - Crea o actualiza un menú `HablaConmigo/Sprint QA-4/Configurar Guia y Recorrido` que agregue/conecte el botón y los paneles en `01_ProfileSelect`, `02_KidHub` y `07_CaregiverPanel` sin romper referencias existentes.

Reglas:
- NO modifiques la lógica de los 4 minijuegos.
- NO ejecutes Python ni hagas git commit/push.
- Al terminar, indícame el menú de Editor a ejecutar y qué verificar en PlayMode.
```

#### Checklist de verificación
- [ ] Botón permanente de **Guía rápida** visible y funcional en `01_ProfileSelect` y accesible en Zona Cuidador.
- [ ] El **Recorrido guiado** destaca los elementos reales y permite avanzar, retroceder y saltar sin errores.
- [ ] El estado "visto" persiste en `parental_config.json` y puede relanzarse manualmente cuando se desee.
- [ ] Commit: `git commit -m "QA-4: boton permanente de guia rapida y recorrido guiado interactivo"`

---

## 5. Backlog / Fase Posterior (Por Definir)

| ID | Módulo | Estado | Notas de diseño pendientes |
| :--- | :--- | :--- | :--- |
| **FUT-01** | La Caja Mágica (`04_Activity_MagicBox`) | Congelado | La lógica actual de pistas y descripción auditiva está validada y **se mantiene intacta**. Pendiente definir únicamente mejoras visuales en presentación y efectos de apertura (o modelo `.glb` propio). |
| **FUT-02** | Sistema de Recompensas y Personalización | Congelado | Esquema acordado: **recompensa mínima garantizada + bonificación por desempeño** (sin castigar severamente los errores). Pendiente definir: (1) unidad de premio y rangos mínimo/máximo, (2) uso según nivel (colección visual en ★ vs. canje por ropa/accesorios en ★★/★★★ aprovechando materiales separados `clothes`/`pants`/`shoes`/`hair`), y (3) control parental en Zona Cuidador. |