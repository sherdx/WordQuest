# WordQuest agent instructions

WordQuest is a C# Unity 2D educational arcade desktop project. During environment setup, create development infrastructure and temporary validation content only. Implement gameplay or final art, audio, animation, levels, characters, scoring, or educational content only on explicit instruction.

## Project structure

- Keep first-party content in `Assets/_Game` and licensed third-party dependencies in `Assets/ThirdParty`. Unity's official TextMeshPro essential resources use their standard `Assets/TextMesh Pro` path.
- Place player code in `Scripts/Core`, `Gameplay`, `UI`, `Managers`, `Data`, or `Utilities` according to responsibility. Keep UnityEditor code under `Scripts/Editor`.
- Keep scenes, prefabs, ScriptableObjects, materials, settings, fonts, and media in their named folders. Place automated tests in `Tests/EditMode` and `Tests/PlayMode`.

## C# and assets

- Use namespaces under `WordQuest`, PascalCase for types and methods, camelCase for private fields and locals, and four spaces. Favor focused components, explicit dependencies, and serialized private fields for Inspector references.
- Keep gameplay decisions testable outside UI and animation. Avoid global mutable state, per-frame allocations, and frame-rate-dependent movement.
- Use Unity's Input System, Universal 2D, and Unity UI/TextMeshPro. Preserve 1920 × 1080 defaults, support resizing, and preserve the 60 FPS desktop target.
- Preserve asset GUIDs and commit each asset with its Unity-generated `.meta` file. Keep Visible Meta Files and Force Text enabled. See [asset pipeline](Documentation/ASSET_PIPELINE.md).

## Working and testing

- Run the scripts under `Tools` from PowerShell. Close this project's interactive Editor before batch execution. Do not terminate other Unity projects.
- Run compilation and relevant Edit/Play tests after C# or package changes. Rebuild and smoke-test after rendering, input, startup, or build changes. Inspect exit codes, XML, markers, and logs before claiming results.
- Use the official Unity CLI and Pipeline for live Editor operations only after checking local connection and package compatibility. Use project editor scripts and batch mode for repeatable tests and builds.
- Keep changes scoped. Use succinct imperative commits, such as `chore: initialize WordQuest environment`. Never stage credentials, license files, editor caches, machine settings, logs, temporary validation scenes, or build output. Keep this repository local until the owner explicitly authorizes publishing.
