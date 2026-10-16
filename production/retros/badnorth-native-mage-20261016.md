# Native mage and short weapons retrospective

The previous Mage used an authored split-part Priest even though the user wanted the new PC assembler. The correction must be judged by source hierarchy/material/action identity, not just resemblance or successful reference validation. Native PC composition now provides the body and motions; only equipment is customized.

The screenshot was a reference for comfortable color intensity and relationships, not a request to copy its brown palette. User explicitly retained Mage gray-blue/warm-white. Preserve approved color decisions when changing another aspect of the design.

Independent review found recipe level drift: a legacy level field did not control the current C# composer, which reads squadLevel. Reconstructing from the actual persisted controls caught the mismatch before handoff. Early single-character images and a fixed-scale weapon comparison were more useful than waiting for complete integration.

Final protection review also caught a snapshot script reusing its output path variable as a loop iterator, writing JSON into an unused old texture meta. Restoring exact archive bytes and using dedicated path variables corrected it; strict meta protection was added even inside intentionally changed asset directories. A review script initially counted zero transforms because archived CRLF text was not normalized; positive-count guards and a normalized rerun prevented a vacuous pass. These reinforce existing baseline and meaningful-verification requirements.

Project standards already require stable palette keys, actual animated grip inspection, protected authored sources and offline/runtime evidence boundaries. No new standard is needed; apply those existing rules and record this correction here. Unity execution and human visual acceptance remain unrun under the persistent user constraint.
