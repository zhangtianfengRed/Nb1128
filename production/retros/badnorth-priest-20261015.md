# Priest shoulder attachment follow-up

The user's Unity screenshot showed the restored eight-piece rig still connected sleeve tips to the lower edges of the torso's baked-in shoulders. Earlier checks accepted any opaque intersection in a broad region, including sleeve or hand overlap with the robe, and therefore missed the visible narrow connection.

The repair embeds the sleeve roots within the round shoulders and separates static ShoulderSocket fitting offsets from animated Shoulder joints. All seven clip paths must follow the new hierarchy, and sockets must have no animation bindings. This allows fitting changes without animation restoring the old positions.

Leader and independent reviewer inspected enlarged before/after Idle, Run, Cast and Heal renders: the original narrow tips and background notches are replaced by broad joins. This is offline pose evidence, not Unity runtime acceptance. Final serialized checks and residual gates are recorded in production/reports/badnorth-priest-20261015/shoulder-connection/.

Standards-promotion review: no new project-wide rule is needed. Store the character-specific fitting workflow in Priest/README.md and enforce the scoped sleeve-root geometry and socket-binding contract in its asset verifier. Preserve the user's chosen artwork and unrelated local changes; do not treat previous static PASS as overriding a new user screenshot.

## Original-character motion feel

Investigation traced the perceived subtle wobble to original body sprite swaps at roughly6Hz, sometimes combined with smooth BounceAnim, rather than a time-dependent character shader. The authored cutout Priest now approximates that cadence with a common BodyFeel step layer while feet stay grounded; the whole connected upper body and held staff share the motion. Original artwork and other characters remain untouched.

Validation must interpret Constant/Infinity tangents from final serialized YAML rather than evaluating the generation pose function. Independent review checked921samples and key neighborhoods, zero Cast-to-Heal world-matrix discontinuity, static socket fitting, death settling and preserved materials. Main inspected the four-phase comparison and reran the focused verifier. The .65s first-frame reset was verified in the original source. This is a restrained transform approximation, not identical sprite deformation or Unity runtime acceptance. No new general standard required; keep the editable controls and approximation boundary in the character README.
