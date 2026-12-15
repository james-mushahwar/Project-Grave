# Unity Project Copilot Instructions

## Project Context
- **Engine & Pipeline**: Unity 6000.3.0f1 using URP.
- **Language**: Modern C# aligned with the project's .NET / C# version.
- **Goal**: Write clean, maintainable, performance-conscious Unity code that matches existing scripts in the repo.

## Style & Mimicry Rules
- Match the naming, formatting, bracing, and comment style of some of my early files such as 'GameManagers', and changes done before September 2026.
- Prefer small, focused methods with early returns over deeply nested blocks.
- Avoid unrequested refactors, renames, or edits to unrelated code.
- If a refactor or additional logic is recommended by you, ask me first and specify what changes you want to make.
- Ask or flag assumptions before making large architectural changes or adding new packages.
- Check for existing behvaiour in my current scripts, reuse classes and interfaces where appropriate and ask me when you want to reuse some functionality.

## Unity & C# Conventions
- **Fields & Properties**: Use `[SerializeField] private` for Inspector-assigned fields; use `PascalCase` for public properties/methods and `_camelCase` for private/serialized fields (update to match your style).
- **Component Lookup**: Cache `GetComponent` / `Camera.main` / `Find` results rather than calling them inside `Update` or hot loops.
- **Allocations**: Avoid LINQ, closures, and per-frame allocations in `Update`, `FixedUpdate`, and `LateUpdate`.
- **Lifecycle & Events**: Unsubscribe from events in `OnDisable` or `OnDestroy`; keep `Awake` for wiring and `Start` for initialization requiring other objects.
- **Async & Coroutines**: State clearly whether `async/await` or coroutines are used, and handle cancellation/destruction cleanly.

## Testing & Verification
- When explicitly asked to add or update tests, follow existing Edit Mode / Play Mode test conventions.
- Point out edge cases, null/missing-reference risks, and Unity Editor / Play Mode steps needed to verify changes.
- Do not create or modify test scripts unless I explicitly ask for tests.
