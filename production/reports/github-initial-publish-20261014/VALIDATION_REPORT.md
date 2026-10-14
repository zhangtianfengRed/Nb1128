# Initial GitHub publication validation

Scope: first import of the existing project to the user-selected GitHub remote, with no Unity build or gameplay changes.

- Git remote: https://github.com/zhangtianfengRed/Nb.git; initial remote HEAD lookup returned no refs. Branch: main.
- Root .gitignore excludes SVN metadata, Unity caches/build output/UserSettings, generated Client IDE project files, dependency/compiler caches, logs and local environment/signing credentials. Existing local files are retained.
- Editable PSD source is managed by Git LFS; two source PSDs exceed100MiB. Assets, .meta files, vendored plugins, Packages/ProjectSettings, versioned BuildInputs, documentation and production evidence are included.
- ChessProtocol source is imported as ordinary files. Its original nested .git remains local; the published tree must not contain an unresolved gitlink.
- A real local BuildTool signing private key and its .meta are excluded. Independent targeted configuration/common credential review found no further real secret to exclude; this is not an exhaustive guarantee. See REVIEW.md for scope and limitations.
- Ordinary per-object staging was replaced with a packed initial import because it was progressing very slowly. Candidate paths still come from Git's ignore-aware enumeration; LFS clean filtering is applied to PSDs. Import writes version-control metadata only, not source files.
- Before pushing, verify tree modes, required files, ignored paths, non-LFS blob sizes and all LFS pointers/objects. After pushing, compare remote refs/heads/main with local HEAD; delivery outcome is reported in the chat and local Git publication record.

No client compilation or runtime testing is required for these version-control-only changes. Repository access and remote upload are verified separately from project build health. No force push is used.
