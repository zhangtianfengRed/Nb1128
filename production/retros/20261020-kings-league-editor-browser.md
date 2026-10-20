# Kings League migration retrospective

## What worked

Independent binary parsing supplied true animation/skin/event metadata before mapping game actions. Source and wrapper hashes separated presentation changes from preserved business state. Separate runtime, integration and review lanes identified API ambiguity, idle-prefix errors, locomotion gaps and time-zero control cues without violating the user's no-compilation request.

## What slowed work

The initial HTML approach encountered a 3.6 browser runtime missing its binary reader, and the user then redirected delivery to Unity and expanded from browser to a full-roster migration. User interruptions left two agent lanes paused; coordination resumed them explicitly. Bulk metadata generation briefly produced metadata for metadata; only the new subtree was cleaned and generation was guarded.

## Reusable learning

Match runtime to the actual skeleton export version, isolate incompatible runtime namespaces when retaining business code, use genuine source animation/event metadata, and preserve gameplay roots/identity while migrating visual descendants. Contact-like action names are not necessarily contact events. Pool reset and mesh/bone origin transformations deserve explicit review.

## Promotion recommendation

No standards update now. Existing standards already require independent review, evidence boundaries and explicit human gates. This task has no Unity compile or rendered acceptance yet, so record its migration pattern as a candidate rather than promote an unvalidated integration as stable guidance. Revisit project-level guidance after the user's editor pass.
