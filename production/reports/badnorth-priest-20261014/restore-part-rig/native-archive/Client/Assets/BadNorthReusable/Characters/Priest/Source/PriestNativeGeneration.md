# Native Priest image generation

Mode: built-in image_gen; no CLI fallback. 2026-10-14.

PriestNativeColor.png is an opaque RGB lookup image for the complete 128×128 logical native UV domain. Actual PNG dimensions are independent of the logical domain. Original native encoded sprites and original PartTex SDF masks supply all shape. Generated alpha is ignored for body geometry.

PriestNativeStaff.png is a new simplified detached weapon sprite. Source pixels are retained unchanged; native weapon placement/pivot is importer/Prefab work.

References: original Archer 128×128 lookup enlargement, and approved previous Priest concept as palette reference. User requested substantially fewer details and original Bad North assembly; the new artwork is not labelled as extracted original game content.

Final saved images: [PriestNativeColor.png](D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Texture2D/PriestNativeColor.png), [PriestNativeStaff.png](D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Texture2D/PriestNativeStaff.png), [PriestNativeMitre.png](D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Texture2D/PriestNativeMitre.png).

Built-in prompt set: [initial color prompt](D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Source/PriestNativeColorPrompt.txt), [eye-location correction](D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Source/PriestNativeColorEyeCorrectionPrompt.txt), [skin/robe distinction](D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Source/PriestNativeColorSkinCorrectionPrompt.txt), [final palette and removal of old cap](D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Source/PriestNativeFinalPalettePrompt.txt), [staff prompt](D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Source/PriestNativeStaffPrompt.txt), [simple mitre prompt](D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Source/PriestNativeMitrePrompt.txt). Final ColorTex removes the ambiguous brown/gold cap and narrows the slate-blue band against the ivory garment. A separate low-detail white/gold-cross headwear sprite supplies identity. The intermediate boot-field correction was rejected after native decoding showed a large brown lower body; it is recorded as an abandoned iteration, not final art. Actual eye/garment placement is verified on native decoding rather than assumed from prompt coordinates.
