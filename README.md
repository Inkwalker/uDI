# uDI
Micro dependency injection framework for Unity

Mark fields on an `InjectableBehaviour` with an injection attribute.

| Attribute | Lookup |
| --- | --- |
| `[Inject]` | Global service registry |
| `[InjectSelf]` | The same GameObject |
| `[InjectParent]` | The same GameObject and its parents, including inactive objects |
| `[InjectChildren]` | The same GameObject and its children, including inactive objects |

Dependencies are required by default. Use `Optional = true` on any injection attribute to allow a missing dependency.

## Running the tests

Open the demo project in Unity and choose **Window > General > Test Runner**.
Select **Run All** in both **EditMode** and **PlayMode**.

- **EditMode** covers service registration, field injection, and diagnostics.
- **PlayMode** covers the demo service prefab, automatic injection, duplicate services, and cleanup.

The tests live under `Assets/Tests` and are excluded from the uDI package.
