# Priest preview scene addendum

- Change: prepend the authored Priest source prefab to `BadNorthPreview.prefabs`; Start/Show(0) now selects Priest.
- Scope: one new serialized reference line only; the original 17 references retain their order and every other scene byte is unchanged. No runtime script change.
- Resolved actual source root: fileID `1001`, GUID `1e79bd907acb582bab72429706339e70`.
- Reference validation: 18 entries, 18 unique GUIDs; Priest is first; original 17 entries match the baseline exactly.
- Actions/controller: Priest_Idle, Priest_Run, Priest_Walk, Priest_Cast, Priest_Heal, Priest_Hit, Priest_Death. All seven action names map to controller states; no BadNorthAttackPreview component is attached to Priest.
- Byte validation: removing the inserted line from the final scene reproduces `preview-scene-before.unity.txt` exactly.
- Before SHA256: `2d1c5ecc80050d89b9ee914c766c17c3360d8074aeb7d05a4428f35761eae762`
- After SHA256: `ad96e582d2779cdcf710ccbee9adec2ab6defc46238d24f1d243cc39ee5424ca`
- Not run: Unity launch, compilation or Play Mode. User editor remains the final action/visual validation gate.
