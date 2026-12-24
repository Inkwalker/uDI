# uDI
Micro dependency injection framework for Unity

## Installation with Unity Package Manager (UPM)

Open your project in Unity 6000.7.0f1 or later and choose **Window > Package Manager**.

### From Git

1. Make sure Git is installed and available on your `PATH`.
2. Click **+** and select **Install package from git URL**.
3. Paste the following URL into the input field.

   ```text
   https://github.com/Inkwalker/uDI.git?path=/Packages/xyz.inkwalker.udi
   ```

4. Click **Install**. Check that **uDI** appears under **In Project**.

### From a local copy

If you already have this repository on disk, click **+ > Install package from disk** and select
`Packages/xyz.inkwalker.udi/package.json` inside the repository.

## Usage

Mark fields on an `InjectableBehaviour` with an injection attribute.

| Attribute | Lookup |
| --- | --- |
| `[Inject]` | Global service registry |
| `[InjectSelf]` | The same GameObject |
| `[InjectParent]` | The same GameObject and its ancestors |
| `[InjectChild]` | The same GameObject and its descendants |

Dependencies are required by default. Use `Optional = true` on any injection attribute to allow a missing dependency.

`[InjectParent]` and `[InjectChild]` skip inactive ancestors and descendants by default. Set `IncludeInactive = true` to include them. Unity still searches the target GameObject itself. This option applies to single components, arrays, and lists.

```csharp
[InjectParent(IncludeInactive = true)] Canvas canvas;
[InjectChild(IncludeInactive = true, Optional = true)] Renderer[] renderers;
```

## Collecting components

Use an array or `List<T>` with any of the three relative attributes to collect all matches in Unity's lookup order.

```csharp
using System.Collections.Generic;
using UnityEngine;
using uDI;

public class Character : InjectableBehaviour
{
    [InjectSelf] Collider[] colliders;
    [InjectParent] List<AudioSource> audioSources;
    [InjectChild(Optional = true)] Renderer[] renderers;
}
```

With no matches, uDI assigns an empty collection and logs an error unless the field is optional.
Single-component fields still receive the first match. Global `[Inject]` looks up the declared field type as a single service.

## Running the tests

Open the demo project in Unity and choose **Window > General > Test Runner**.
Select **Run All** in both **EditMode** and **PlayMode**.

- **EditMode** covers service registration, field injection, and diagnostics.
- **PlayMode** covers the demo service prefab, automatic injection, duplicate services, and cleanup.

The tests live under `Assets/Tests` and are excluded from the uDI package.
