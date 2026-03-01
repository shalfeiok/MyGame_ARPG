# Layer boundaries
- Platform: OS/window/input/time.
- Render: GPU abstractions.
- Engine: ECS/main loop/jobs/resources.
- Domain: deterministic gameplay math/rules only.
- Application: transaction/use-case orchestration.
- Infrastructure: persistence/logging/validation.
- UI: UI state + bindings to Application.

Dependency rule: Domain has no dependency on Veldrid/SDL/ImGui.
