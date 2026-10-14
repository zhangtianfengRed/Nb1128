# Initial GitHub publication

User authorizes committing and pushing this project to https://github.com/zhangtianfengRed/Nb.git, with caches ignored. Remote HEAD lookup found an empty repository. Existing root was an SVN checkout; initialize a new main Git branch without changing local SVN metadata or game files.

Scope: source code, Unity Assets/Packages/ProjectSettings, authored art, build inputs, protocol source, server, spreadsheets, documentation and project workflow records. Exclude local caches, generated IDE projects, logs, build outputs and secrets. Preserve Photoshop source through Git LFS. Include ChessProtocol files as ordinary tracked source while leaving its local nested Git metadata untouched.

Owners: root initializes, stages, commits and pushes; gitignore_setup owns ignore rules; review_git_publish independently checks exclusions and potentially sensitive files. No Unity launch/build is needed for this version-control-only task.

Validation: inspect staged paths/modes/file sizes, Git LFS tracking, ignore rules and independent review; push without force and verify remote branch SHA equals local HEAD. Record any authorization/network failure accurately.
