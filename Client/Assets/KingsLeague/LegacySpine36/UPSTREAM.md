# Spine 3.6 runtime source

Source: https://github.com/EsotericSoftware/spine-runtimes/tree/3.6/spine-csharp/src

Branch head verified on 2026-10-20:
`654c20e5b0e523040b6366bbd1042510d2645134`.

The 41 C# files come from the official `spine-csharp/src` tree. Their license
headers are retained. `LICENSE.txt` is the upstream repository license.
`SOURCE_HASHES.json` records the integrated source hashes.

Local compatibility changes: replace the `Spine` namespace with
`KingsLeague.Spine36` (including qualified Animation references); add a standalone
`KingsLeague.Spine36.asmdef` with no Unity engine dependency. Animation, binary,
atlas, constraint, mesh and clipping algorithms are unchanged. The existing
project Spine 4.2 package is retained for its other consumers.

`../Runtime` provides a separate Unity MeshRenderer adapter; it does not use or
replace the Spine 4.2 Unity importer. `../Editor` provides an explicitly opened
preview window, with no import-on-load or editor startup hook.

Validation limit: the user explicitly prohibited compilation, Unity startup,
asset refresh/import and Play Mode. This addition was reviewed statically;
Unity compilation, GPU appearance, blend modes, clipping and all motion previews
must be verified when the user next opens the editor.
