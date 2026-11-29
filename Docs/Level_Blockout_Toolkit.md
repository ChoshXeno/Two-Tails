# Codex-Ready Level Blockout Toolkit

Open a saved greybox scene and choose **Tools > Two Tails > Blockout Toolkit**. Work in Edit Mode. For additive scenes, make the intended scene active before creating or exporting.

1. Pick a Profile preset and click **Assign checked-in profile**, or use **Create profile asset** for level-specific edits. **Edit profile in Inspector** opens the selected asset. Profile edits apply wherever that asset is assigned. Save the scene to persist its assignment.
2. Select a marker type and click **Create Marker**. It starts selected at world origin with identity rotation, regardless of the group transform. Move or rotate it with Unity's standard tools. Use Inspector **Size** for the annotation volume. To register existing geometry, select one or more static mesh roots and click **Register Selected Geometry**. Registration preserves names, transforms, mesh references and Colliders. Set its Geometry Type, Surface Type, Shape Constraint, Conversion Preference, notes, replacement asset and linked gameplay markers in Inspector.
3. Add notes, route order and next IDs, puzzle references, or environment overrides where relevant. Use **Custom Visual** for an individual shape, tint and opacity. Category switches hide overlays in the Scene View and do not change marker semantics or exported data. Greybox meshes remain visible when overlays are hidden. Locked Geometry is an exported instruction, not an edit lock.
4. Run **Validate**, then **Export Level Blueprint**. Review errors and warnings. Export preserves the diagnostics so a later session can distinguish incomplete design from confirmed instructions.

Annotation objects are grouped by category under an EditorOnly root. They have no Collider or runtime simulation. Geometry and puzzle placeholder cubes keep normal renderers and Colliders under Blockout Geometry. Player build processing removes their marker metadata while leaving the authored objects. Profile settings and explicit overrides are design data. The toolkit does not apply them to the running game.

JSON schema 2 separates scene identity from the Level Profile. Each marker has a stored GUID, scene display name, type, sequence, display name and qualified ID. Use the GUID for persistent links and the qualified ID to disambiguate human references. The scene's EditorOnly Blockout Profile object stores a high-water counter per type. Deletion and Undo leave reserved numbers consumed. Duplicating a marker assigns a fresh GUID and number. Moving it to another scene keeps the GUID and allocates a destination number. Renaming the scene changes its display name and preserves its stored ID.

Mesh exports include local vertices, submesh topology and indices, local and world bounds, world XZ projections in the same vertex order, elevation limits and asset identifiers where available. Read projected vertices together with triangle indices to recover the footprint, including holes and intentional gaps. This captures static MeshFilter geometry, including compiled ProBuilder meshes, without claiming to serialize their editing history. Preserve Surface is the default. Use the original blockout scene as the source of truth. Preserve caves, overhangs, stacked surfaces and jump gaps, and seek explicit approval before changing gameplay-critical geometry. The conversion preference documents a future choice and runs no conversion.

## Level handoff saved in the repository

Source is the [Level & Puzzle Design Handoff](https://app.notion.com/p/4240be84637f81ffa0c3d10663e843c9), read on 2026-11-29. The checked-in Profile assets record the rules without requiring a connection.

- **Tutorial** uses a readable rainy dusk around 6 PM with thunder. Explicit Dark Zones and confirmed caves and fallen-log maze use the existing animal-specific night vision. Leaving a zone restores surrounding visibility. Do not infer darkness from an overhang. The confirmed route goes from separate Fox and Monkey starts through cave/shaft, trunk bridge reunion, fallen-log maze, two river log seesaws and the cave rock bridge to Sanctuary. Exact cutscene staging remains open.
- **Level 1 – Forest** uses the night forest baseline and existing animal night vision. Light Zones denote intentional local light. Unmarked areas stay on the night baseline.
- **Sanctuary** includes a vegetated refuge, gathering area, swap and collectible functions, and routes back to Levels 1–3. The handoff markout, Explore, End / Boss Gate, unlocks, return points and cutscene timing are unresolved or proposals.
- **Level 2, Level 3 and Custom** carry editable TBD settings where design is unconfirmed.

Explicit environmental marks override their matching defaults. Confirmed gameplay constraints apply throughout. Cosmetic inference may use terrain, routes, existing assets and the Cozy Stylized 3D direction when the profile permits it. Keep vegetation exclusions, player routes, puzzle clearances and landings open. Keep locked geometry, collision and gameplay visibility intact. Do not infer hazards, climbability, puzzle conditions, spawn points or alternative paths. Record material assumptions and conflicts.

## Verification

Unity 6000.6.8f1 compiled the toolkit. Disposable additive scene checks exercised marker creation and Undo, Inspector serialization and save/reopen persistence, non-solid tagging and Collider absence, category filter state, export file output and separate Tutorial/Level 1 visibility modes. Additional checks exercised duplicate IDs, broken route references, puzzle notes and overlap warnings, as well as export of a non-readable irregular mesh's triangle indices. The Editor Window was opened. Disposable scenes were closed and the temporary imported scene deleted.

Actual Scene View appearance across every marker shape, production player build stripping, package-authored ProBuilder face reconstruction, and full-scale export performance were not tested.

The identification update passed a two-preview-scene check of origin and rotation under a transformed parent, independent numbering, duplicate GUID allocation, cross-scene move, no number reuse after deletion, original mesh and world matrix during registration, registration Undo, and JSON identity and terrain fields. Save/reopen of the new identity counters was blocked by the open unsaved additive scene. Unity does not save Preview Scenes. Real restart, scene rename, cross-scene copy and multi-selection button interaction were not independently exercised.
