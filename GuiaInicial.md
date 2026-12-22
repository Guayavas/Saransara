# HABLA CONMIGO — Especificación Maestra de Producto, Arte y Arquitectura (Unity + Antigravity)

> **Fuente Única de Verdad:** Este documento rige todo el diseño, arte, código, privacidad y rendimiento de **Habla Conmigo** en Unity (Android e iOS). Todo agente, skill o script generado debe respetar estrictamente el alcance, las exclusiones y las reglas de arquitectura aquí definidas.

---

## 1. Visión del Producto y Principios Rectores

**Habla Conmigo** es una aplicación móvil educativa **100% offline-first** en orientación **Horizontal (Landscape)**, creada para estimular el lenguaje, la comprensión emocional y la resolución de problemas cotidianos en niños con TEA o retrasos en el habla.

### Principios Innegociables
1. **Alternativa activa y atractiva ("anti brain-rot"):** Debe ser cálida, divertida y visualmente estimulante para enganchar al niño frente al consumo pasivo de videos, pero evitando estímulos agresivos (sustos, ruidos estridentes, zumbidos de error, luces estroboscópicas o diseños perturbadores). Cada palabra o decisión provoca una reacción lúdica inmediata.
2. **Progresión por Nivel Comunicativo con Estrellas (NO por edad):** El contenido se adapta mediante niveles `★`, `★★` y `★★★` según la capacidad comunicativa y motora real del niño.
3. **Privacidad Local por Diseño:** Las fotos y grabaciones de voz familiares **NUNCA** salen del dispositivo. Viven solo en almacenamiento privado local, sobreviven a actualizaciones de la app y se eliminan por completo al desinstalarla.
4. **Modelado Verbal Limpio:** Ningún personaje usa muletillas animales (ej. prohibido terminar frases con "guau") ni habla infantilizada. Toda locución usa español claro, pausado y natural.
5. **Filosofía *Ponytail* (Código Limpio y Anti-Relleno):**
   - Prohibida la sobre-ingeniería, capas abstractas innecesarias o paquetes externos cuando Unity resuelve el problema de forma nativa.
   - Arquitectura guiada por datos (`ScriptableObjects`) para agregar tarjetas, niveles o cuentos sin reescribir código.
   - Tolerancia a toques repetidos o accidentales en toda interfaz infantil.

---

## 2. Control de Alcance (Anti-Scope Creep)

### ✅ INCLUIDO EN EL MVP (v1.0)
- **100% Offline** desde el primer inicio (sin login, sin registro en nube, sin internet obligatorio).
- Múltiples **Perfiles Locales de Niño** (ej. hermanos con distinto nivel de estrellas).
- **Elenco de 3 Personajes 3D Low-Poly** (Perrito protagonista + Niño + Niña) con esqueleto/animaciones compartidas y caras 2D intercambiables.
- **4 Actividades Nucleares:**
  1. *Tarjetas Vivas* (80–100 tarjetas base con voces pre-generadas en lote + tarjetas ilimitadas personalizadas por la familia), con dos modos: **Explorar (libre)** y **Jugar/Encontrar (escalable por estrellas)**.
  2. *La Caja Mágica / Huevo Sorpresa* (causa-efecto y pistas auditivas).
  3. *Arma la Acción* (teatro de frases por casillas escalable de `★` a `★★★`).
  4. *Cuentos de Aventura Cotidiana* (2 cuentos piloto interactivos en 2.5D estilo *Paper Mario*).
- **Personalización Familiar Local:** Cámara/galería (con compresión automática) + grabación de voz con micrófono + respaldo automático de **TTS nativo del sistema operativo** (Android/iOS) si el cuidador no graba voz.
- **Zona Cuidador Protegida:** Bloqueo por PIN de 4 dígitos + recuperación **100% offline** mediante 2 preguntas de seguridad locales.
- **Panel de Progreso Simple:** Indicadores visuales claros (🟢/🟡/🔵) por área, notas locales del cuidador y botón ligero **"Copiar resumen en texto"** (para compartir por WhatsApp con papás o terapeutas).
- **Guía Breve Inicial para Cuidadores:** Pantalla concisa recordando buenas prácticas y aclarando que la app es un complemento de acompañamiento, no un reemplazo de terapia profesional.
- **Ajustes Sensoriales (3 modos)**, **Selector de Calidad Gráfica** (*Bajo / Medio / Alto*) y **Temporizador de Descanso Amable** (*"Ya es hora de descansar"*).

### ❌ ELIMINADO DEFINITIVAMENTE (PROHIBIDO IMPLEMENTAR)
- Login con correo/contraseña, verificación 2FA, recuperación por correo/SMS o cuentas obligatorias.
- Subida de fotografías o grabaciones de voz familiares a servidores o bases de datos en la nube.
- Rol de Administrador, paneles web, logs remotos o formularios PQRS.
- Generación/exportación de reportes en PDF.
- Notificaciones push externas, anuncios, compras integradas o builds de PC/WebGL.
- Mecánicas tipo Tamagotchi puro sin objetivo comunicativo directo.

### ⏳ FASE 2 (Solo dejar arquitectura/interfaces listas, NO implementar en v1.0)
- Sincronización opcional en la nube (ej. Firebase) únicamente para **perfiles y métricas de progreso** (jamás fotos ni audios) mediante la interfaz `IProgressSyncService`.
- **Módulos Enchufables en el Hub:** Dejar el sistema de menú preparado para activar a futuro un módulo de **Escritura** (para niños no verbales que sí escriben) y un módulo de **Matemáticas Cotidianas** desde la Zona Cuidador.
- Paquetes descargables de nuevos cuentos vía **Unity Addressables**.
- Multilenguaje (v1.0 es 100% en español latinoamericano neutro).

---

## 3. Diseño Pedagógico, Estrellas y Accesibilidad Motora

### Reglas de Accesibilidad Motora
- **Cero teclado obligatorio para el niño:** Las tarjetas muestran siempre **imagen clara + palabra escrita debajo** (aprovechable por quien empieza a leer, accesible por imagen y voz para quien no).
- **Plan B en todo arrastre (Drag & Drop):** Toda casilla arrastrable debe aceptar también **"tocar ficha y luego tocar casilla"** con zona de encaje magnética amplia, evitando frustración en niños con motricidad fina en desarrollo.
- **Protección anti-spam táctil:** Cooldown corto (`0.35s`) en botones principales para evitar disparos múltiples accidentales.

### Escala de Dificultad por Estrellas (`★` / `★★` / `★★★`)

| Nivel | Perfil y Enfoque Motor | Comportamiento en los 4 Juegos |
| :--- | :--- | :--- |
| **★ (1 Estrella)** *Exploro* | Pre-verbal, onomatopeyas, niños pequeños (2–3 años) o motricidad inicial. **Solo toque simple** en botones grandes. | Máx. **2–3 opciones**. *Caja Mágica:* causa–efecto directo (tocar para abrir y escuchar). *Arma la Acción:* 2 casillas simples con 3 opciones. *Cuentos:* tocar el objeto o sonido clave para avanzar la escena. |
| **★★ (2 Estrellas)** *Construyo* | Palabras sueltas, comprensión básica. **Toque o arrastre asistido.** | **3–4 opciones**. *Caja Mágica:* escucha pista y elige qué está escondido antes de abrir. *Arma la Acción:* 3 casillas (*Quién + Qué hace + Con qué*). *Cuentos:* elegir qué emoción siente el personaje o qué objeto resuelve el problema. |
| **★★★ (3 Estrellas)** *Aventurero* | Conecta palabras sueltas (ej. 5 años), inicio de frases. **Arrastre, selección múltiple y orden secuencial (1º, 2º, 3º).** | **Más opciones y casillas**. *Arma la Acción:* 3–4 casillas (sumando *Dónde* o *Cómo se siente*) y combinaciones graciosas. *Cuentos:* armar una frase corta o completar 2 pasos/conteo sencillo para avanzar. |

### Detalle de las 4 Actividades Nucleares
1. **Tarjetas Vivas (Vocabulario + Emociones + Familia):** 80–100 tarjetas base divididas en categorías (*Familia, Objetos, Animales, Comida, Acciones, Emociones*) + todas las tarjetas locales creadas por los cuidadores. Ofrece dos modos claros:
   - **Explorar (libre):** navegar por categorías y tocar tarjetas (imagen + palabra escrita debajo) para escuchar voz y practicar libremente.
   - **Jugar / Encontrar (escalable por estrellas):** desafíos progresivos (`★`: escuchar y elegir entre 2 tarjetas con imagen y palabra; `★★`: escuchar y elegir entre 3 solo imagen; `★★★`: alternar entre 4 figuras o modo inverso figura → 3 palabras con apoyo auditivo) con error amable.
2. **La Caja Mágica / El Huevo Sorpresa:** Objeto 3D central que se agita suavemente emitiendo una pista sonora o voz familiar. Al resolver/tocar, se abre con una revelación divertida (objeto 3D o foto familiar + confeti suave + pronunciación clara).
3. **Arma la Acción (Teatro de Frases):** El niño llena las casillas según su nivel de estrellas (ej. `[Perrito] + [Come] + [Manzana]` o `[Niña] + [Patea] + [Pelota]`). El personaje 3D representa la acción en el escenario mientras el narrador dice la frase completa. Si hace combinaciones graciosas (ej. `[Perrito] + [Duerme] + [Pelota]`), ejecuta una reacción cómica tierna.
4. **Cuentos de Aventura Cotidiana (2.5D estilo *Paper Mario*):** Historias sociales cortas de 5–6 escenas interactivas con humor suave cotidiano (caídas graciosas, pequeños imprevistos) que enseñan emociones y resolución de problemas:
   - **Cuento Piloto 1 — "¡Oh no, se cayó el pastel!":** Cocina/comedor cotidiano; manejo de la frustración, reconocer tristeza/sorpresa, pedir ayuda y encontrar una solución juntos.
   - **Cuento Piloto 2 — "Vamos a la tienda":** Salida cotidiana a comprar mandado; identificar productos (`★`), cortesía y emociones si se cae una bolsa (`★★`), pedir en frase corta y conteo visual simple de monedas/objetos (`★★★`).

---

## 4. Elenco, Dirección de Arte (2.5D + Low-Poly Estilizado) y Audio

### Elenco (3 Personajes con Base Compartida)
- **Perrito Protagonista:** Amigable, tierno y expresivo (puente afectivo donde el niño se proyecta). En *Tarjetas* y *Caja Mágica* aparece discretamente en una esquina solo para saludar y celebrar sin tapar el contenido; en *Arma la Acción* y *Cuentos* actúa en escena.
- **Niño y Niña:** Compañeros humanos cotidianos que anclan las historias a situaciones reales de casa, escuela y calle.
- **Habla:** Voz clara y natural en español, sin tics de animal ni exageraciones estridentes.

### Estilo Visual: *"Libro Pop-Up / Low-Poly Estilizado (inspiración PS1 suave + Paper Mario)"*
- **Personajes 3D:** Modelados en **Blockbench** (estilo low-poly estilizado con texturas limpias y proporciones tiernas cabezoncitas). Los 3 personajes comparten el **mismo esqueleto base** para reutilizar un único set de 6–7 animaciones (*Idle, Talk, Walk, Celebrate, Encourage, Surprised, Sad/Trip*).
- **Expresiones Faciales 2D sobre 3D:** Ojos y boca se cambian mediante sprites/UV offset 2D sobre el rostro (máxima expresividad con coste casi nulo en tablets).
- **Props Geométricos:** Generados de forma ligera con **Sculta** (`.glb`) o Blockbench (caja mágica, huevo, frutas, mesas, mostrador, pastel, monedas).
- **Escenarios 2.5D por Capas:** Compuestos en 2–3 planos PNG pre-renderizados (fondo, plano medio, primer plano) desde Blender o escena limpia, logrando profundidad y paralaje suave con casi cero coste de GPU.
- **Plan B para Personajes (si se requiere mayor redondez):** Generar imagen frontal en pose T/A → convertir a `.glb` gratuito en Hugging Face (`TRELLIS.2` / `Hunyuan3D-2`) → decimar en Blender (< 2,500 tris) + auto-rig en Mixamo.

### Paleta de Colores y Tipografía (UI Horizontal)
- Sin blanco puro (`#FFFFFF`) ni neones saturados.
  - Fondo cálido: `#F7F4EC` / Cielo pastel: `#CFE9F7`
  - Primarios: `#4A90E2` (azul calma) y `#5CC489` (verde acierto)
  - Acentos lúdicos: `#F6B84C` (ámbar recompensa) y `#F28C7D` (coral suave)
  - Texto principal: `#2C3A47`
- Tipografía: Sans-serif redondeada libre de licencia (*Nunito* o *Fredoka*) en TextMeshPro SDF.

### Regulación Sensorial (3 Modos por Perfil)
- **Dinámico (por defecto):** Animaciones vivas, partículas suaves lentas al acertar, música instrumental muy baja y feedback cálido.
- **Equilibrado:** Animaciones moderadas, sin música de fondo (solo voz y feedback suave).
- **Calma Total:** Paleta suavizada, animaciones reducidas, sin partículas, solo voz clara y transiciones por fundido.
- **Regla de Error:** Un error nunca emite zumbidos ni muestra "X" rojas agresivas; la opción se atenúa suavemente y el personaje invita con calma a intentar de nuevo.

### Estrategia de Audio y Voces (0 Lag, < 5 MB)
1. **Tarjetas base (80–100 palabras) + Narración de Cuentos:** Pre-generadas en lote desde PC mediante script Python (`edge-tts`, español latino natural) e importadas a Unity en formato **Vorbis `.ogg` Mono 22 kHz**. Peso estimado total: ~2–4 MB, cero latencia en tablets baratas. *(Si el desarrollador decide grabar voces propias para cuentos, reemplaza los `.ogg` manteniendo el mismo ID sin tocar código).*
2. **Tarjetas familiares personalizadas:** Grabación local con micrófono del dispositivo (`WAV/OGG` mono, máx. 10 s).
3. **Respaldo automático:** Puente nativo ligero en C# hacia `Android TextToSpeech` / `iOS AVSpeechSynthesizer` (0 MB extra) únicamente si el cuidador crea una tarjeta con texto sin grabar audio.

---

## 5. Presupuesto Técnico, Optimización y Flujo Git

- **Motor:** Unity 6 LTS (o Unity 2022.3 LTS) con **URP Mobile**.
- **Orientación:** Fija en **Landscape** (`LandscapeLeft` + `LandscapeRight`).
- **Plataformas:** Android (API 26+, ARM64, IL2CPP) e iOS (iOS 14+, ARM64) desde **un único código base**, aislando permisos de cámara/micrófono y TTS nativo con `#if UNITY_ANDROID` / `#if UNITY_IOS`.
- **Flujo `git worktree` (Anti-corrupción de Builds):** Mantener `Library/` en `.gitignore` y usar dos worktrees locales (`HablaConmigo-Android/` y `HablaConmigo-iOS/`) sobre el mismo repositorio Git para nunca ejecutar *Switch Platform* dentro de Unity.
- **Rendimiento Objetivo (Tablets Android 2–3 GB RAM):**
  - 30–60 FPS estables, carga de escena `< 2 s`, inicio de actividad `< 1.5 s`, tamaño inicial APK `< 100 MB`.
  - **Presupuesto 3D:** Personaje `≤ 2,500` triángulos (`≤ 25` huesos); prop `≤ 500` triángulos; máx. `10,000` triángulos simultáneos en cámara; Draw Calls `< 35`.
  - **Texturas & Shaders:** Paleta/atlas compartido (256×256 o 512×512 px) + shader ligero **Mobile Toon/Matte URP** (sin post-procesado pesado ni shadow maps costosos en calidad Baja; usar *blob shadow* proyectado).
- **Perfiles de Calidad Gráfica (Editable en Zona Cuidador + Autodetección):**
  - `Bajo`: Escala 75%, 30 FPS cap, blob shadows, sin MSAA, partículas desactivadas.
  - `Medio`: Escala 90%, 60 FPS, MSAA 2x, partículas limitadas.
  - `Alto`: Escala 100%, 60 FPS, MSAA 4x, sombras suaves ligeras.

---

## 6. Arquitectura de Software y Datos Locales (Unity C#)

### Estructura de Carpetas
```text
Assets/
└── _Project/
    ├── Art/
    │   ├── Models/          # .glb exportados de Blockbench y Sculta
    │   ├── Backgrounds25D/  # Capas PNG de escenarios (Fondo, Medio, Frente)
    │   ├── Materials/       # Shared Palette Material + Mobile Toon Shader
    │   ├── Audio/           # Clips .ogg generados por script + SFX suaves
    │   └── UI/              # Sprites limpios e iconos táctiles
    ├── Data/
    │   ├── Cards/           # ScriptableObjects: WordCardSO
    │   ├── Stories/         # ScriptableObjects: StoryChapterSO
    │   └── Config/          # SensoryPresetsSO, QualityProfilesSO
    ├── Prefabs/
    ├── Scenes/
    │   ├── 00_Boot.unity
    │   ├── 01_ProfileSelect.unity
    │   ├── 02_KidHub.unity
    │   ├── 03_Activity_Cards.unity
    │   ├── 04_Activity_MagicBox.unity
    │   ├── 05_Activity_BuildAction.unity
    │   ├── 06_Activity_Story.unity
    │   └── 07_CaregiverPanel.unity
    └── Scripts/
        ├── Core/            # AppBootstrap, SceneRouter, SessionTimer, ModuleRegistry
        ├── Data/            # LocalStorageService, MediaFileManager, JSON DTOs
        ├── Audio/           # AudioManager, NativeTTSBridge (Android/iOS)
        ├── Sync/            # IProgressSyncService (NoOpSyncService en v1.0)
        ├── Characters/      # CharacterActorController, Face2DSwitcher, VoiceBounce
        ├── Activities/      # Lógica modular por actividad + IActivityResultReporter
        ├── Caregiver/       # ParentalGateController, ProgressAggregator, CustomCardCreator
        └── UI/              # Botones con cooldown, DragOrTapSlot, Accesibilidad
Tools/
└── generate_tts_cards.py    # Script Python (edge-tts) para generar lote de .ogg desde CSV
```

### Notas de Alcance para Sprint 5 (Personalización y Zona Cuidador)
- En *La Caja Mágica* (`★★` y `★★★`), las **tarjetas base curadas** (`magic_box_quiz = true` en `Tools/cards_base.csv`, solo sonidos cotidianos reconocibles) usan su `<id>_clue.ogg`/`.mp3` suavizado (con respaldo temporal hablado de `audioHint` mientras no exista el archivo).
- Las tarjetas de categoría **`Familia`** y las **personalizadas** entran a `★★` y `★★★` **únicamente** si tienen foto + audio real grabado (`clueAudioClip`); si solo tienen foto, siguen visibles en *Tarjetas Vivas* pero nunca salen como adivinanza en *La Caja Mágica*.
- El cambio de **modo sensorial** (*Dinámico / Equilibrado / Calma Total*) vivirá en la **configuración del perfil / Zona Cuidador**.
- En `07_CaregiverPanel`, la primera pestaña se titula **`Tarjetas`** (*Mis tarjetas personalizadas*) y abarca las 6 categorías (*Familia, Objetos, Animales, Comida, Acciones, Emociones*), evitando confusión con una sección exclusiva de familia.
- **Reemplazo de tarjeta base y deduplicación:** Cada tarjeta personalizada puede vincularse opcionalmente a una tarjeta base (`replacesBaseCardId`) desde un selector desplegable; al cargar en *Tarjetas Vivas* y *La Caja Mágica*, se prioriza la personalizada y se oculta la tarjeta base reemplazada (además de deduplicar automáticamente coincidencias por palabra en la misma categoría ignorando tildes y mayúsculas). Al eliminar la personalizada, la tarjeta base vuelve a aparecer.
- **Captura directa con cámara (`Tomar foto`):** Vista previa en vivo con `WebCamTexture` y permisos nativos Android/iOS (prioriza cámara trasera, permite alternar cámara, corrige rotación/espejo y guarda en PNG local máx. `512×512`); la opción `Foto prueba` existe únicamente en Unity Editor.
- **Scrollbars verticales visibles:** Las listas desplazables de `07_CaregiverPanel` incluyen barra vertical (permanente en el modal de reemplazo de tarjeta base; auto-ocultable en *Mis tarjetas personalizadas* y *Observaciones del Cuidador*).

---

## Fase 2 / Sprint Opcional: Personalización Visual del Elenco

> **Estado:** Solo documentado (NO implementar en el MVP v1.0).

- Los modelos 3D (`nino`, `nina`, `perrito`) ya separan materiales lógicos (`skin`, `hair`, `clothes`, `pants`, `shoes`), permitiendo a futuro variar tonos de piel, cabello y color de ropa en runtime con `MaterialPropertyBlock` sin duplicar prefabs.
- En una fase posterior se podrá evaluar cambio de prendas/accesorios sin afectar el flujo del MVP.