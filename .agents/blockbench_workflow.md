# Flujo Obligatorio Blockbench (`bb-mcp`) → Unity

Cada vez que se pida crear un personaje o prop nuevo en Blockbench:

1. **Proyecto nuevo y vacío:** Llamar primero a `create_project` con `format: "free"` (*Generic Model*). Nunca sobreescribir el modelo anterior que esté abierto.
2. **Aprobación visual antes de exportar:** Modelar con meshes suavizados (Smooth Shading, presupuesto según `GuiaInicial.md`), mostrar capturas/resumen y esperar el visto bueno visual del usuario antes de guardar o exportar.
3. **Rutas de exportación tras aprobación** (vía `export_model`):
   - **Fuente editable `.bbmodel`** (`codec_id: "project"`): `ArtSources/Blockbench/<Characters o Props>/<nombre>.bbmodel` (fuera de `Assets/`).
   - **Modelo `.glb`** (`codec_id: "gltf"`, `options: { encoding: "binary", scale: 16, embed_textures: true }`): `Assets/_Project/Art/Models/<Characters o Props>/<nombre>.glb`.
4. **Integración en Unity:** Nunca editar escenas `.unity` en YAML a mano. Usar los menús de Editor:
   - `HablaConmigo/Sprint 2/Sincronizar Personajes (Elenco)` para los `.glb` del elenco (`perrito`, `nino`, `nina`).
   - `HablaConmigo/Modelos/Convertir .glb Seleccionado a Prefab` para un único `.glb` seleccionado en el Project.
