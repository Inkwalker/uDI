# uDI
Micro dependency injection framework for Unity

## Installation with Unity Package Manager (UPM)

Open your project in Unity 6000.0 or later and choose **Window > Package Manager**.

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

## Creating services

Both global and scene services inherit from `ServiceBehaviour` and share one registry.
Where you place the service determines how long it lives.

### Global service

1. Create `ExampleGlobalService.cs` with the following code.

   ```csharp
   using uDI;

   public class ExampleGlobalService : ServiceBehaviour { }
   ```

2. Attach the script to an active GameObject.
3. Drag the GameObject into `Assets/Resources/Services/` to create a prefab. Create the folders if needed.
4. Remove the scene instance and keep the prefab root active. An inactive service is instantiated but not registered
   until it is activated, and uDI logs a warning.

uDI instantiates and registers the prefab before the first scene loads. It persists across scene changes.

### Scene service

1. Create `ExampleSceneService.cs`. A scene service can inject global services and other services in its scene.

   ```csharp
   using uDI;

   public class ExampleSceneService : ServiceBehaviour
   {
       [Inject] ExampleGlobalService globalService;
   }
   ```

2. Attach the script to an active GameObject in the target scene and save the scene.
   Keep any prefab for this service outside `Resources/Services/`.

The service registers in `Awake` and unregisters when Unity destroys it on scene unload.

Services in the same scene can inject each other, including in a cycle. The first one to wake registers every
active service in its scene before any of them is injected. An injected service may not have run its own
`OnInjected()` yet, so call into other services from `Start` instead. A service in a scene that loads later
is not available.

If you load scenes additively, keep only one instance of each service type across all loaded scenes.

### Registering by interface or base class

A service is registered only under its own class by default. Add `[RegisterAs]` to also resolve it by an
interface or base class. Repeat the attribute to add several types.

```csharp
using uDI;

[RegisterAs(typeof(IMusicPlayer))]
[RegisterAs(typeof(IVolumeControl))]
public class AudioService : ServiceBehaviour, IMusicPlayer, IVolumeControl { }
```

`[Inject] AudioService`, `[Inject] IMusicPlayer` and `[Inject] IVolumeControl` all resolve to the same instance.
Subclasses inherit the attribute. If two services use the same type, the first one registered keeps it and uDI logs a warning.

## Usage

Mark fields on an `InjectableBehaviour` with an injection attribute.
Use `[Inject]` for both global and scene services.

```csharp
using UnityEngine;
using uDI;

public class ExampleInjectedScript : InjectableBehaviour
{
    [Inject] ExampleGlobalService globalService;
    [Inject] ExampleSceneService sceneService;

    protected override void OnInjected()
    {
        Debug.Log($"Injected {globalService} and {sceneService}");
    }
}
```

Override `OnInjected()` for setup that needs injected fields. It runs right after injection, in both
`InjectableBehaviour` and `ServiceBehaviour` scripts. It still runs when a required dependency is missing,
so that field can be null.

Injection normally happens in `Awake`. If you inject an inactive object with `Injector.Inject(gameObject)`,
`OnInjected()` runs before `Awake`.

To refresh the dependencies of one script, for example after reparenting it, call `Injector.Inject(script)`.
This injects an `InjectableBehaviour` even if it was already injected, and calls `OnInjected()` again.
Do not call it from the script's own `OnInjected()`.

If you override `Awake`, call `base.Awake()` before using injected fields.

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

Open the demo project in Unity 6000.7.0f1 and choose **Window > General > Test Runner**.
Select **Run All** in both **EditMode** and **PlayMode**.

- **EditMode** covers service registration, field injection, and diagnostics.
- **PlayMode** covers the demo service prefab, automatic injection, scene service dependencies, duplicate services, and cleanup.

The tests live under `Assets/Tests` and are excluded from the uDI package.
