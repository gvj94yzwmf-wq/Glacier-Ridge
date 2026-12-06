Glacier Ridge — portable Unity source snapshot

This archive is a self-contained copy of the project source and Unity project configuration,
including current working-tree edits. It includes Assets (with Unity .meta files), Packages
(manifest and lockfile), ProjectSettings, Tools, and .gitignore.

Unity-generated or machine-local data is intentionally omitted: Library, Temp, Logs,
UserSettings, .git history, generated IDE project files, and test/build outputs.

To open: extract the Glacier-Ridge folder and open that folder in Unity Hub with the editor
version recorded in ProjectSettings/ProjectVersion.txt. On first open, Unity recreates its
Library cache and resolves the pinned packages from Packages/packages-lock.json; package
resolution may require network access.
