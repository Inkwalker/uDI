# uDI

A micro dependency injection framework for Unity. Mark fields with an attribute, and uDI fills them
with services or with components from the GameObject hierarchy.

Requires Unity 6000.0 or later.

## Quick start

Create a service:

```csharp
using uDI;
using UnityEngine;

public interface IScore
{
    void Add(int points);
}

[RegisterAs(typeof(IScore))]
public class ScoreService : ServiceBehaviour, IScore
{
    int total;

    public void Add(int points) => total += points;
}
```

A service is registered under its own class. Add `[RegisterAs]` for each interface or base class that
should also resolve to it. Subclasses inherit the attribute.

Then inject it, by class or by interface:

```csharp
using uDI;
using UnityEngine;

public class Coin : InjectableBehaviour
{
    [Inject] IScore score;
    [InjectSelf] Collider hitbox;
    [InjectChild(Optional = true)] Renderer[] renderers;

    // Called right after the fields are injected.
    protected override void OnInjected() => hitbox.isTrigger = true;

    void OnTriggerEnter(Collider other) => score.Add(1);
}
```

- `OnInjected()` still runs when a required dependency is missing, so that field can be null.
- If you override `Awake`, call `base.Awake()` before using injected fields.

Where you put the service decides how long it lives:

| Location | Lifetime |
| --- | --- |
| Active prefab in `Assets/Resources/Services/` | Created before the first scene loads, kept until the game exits |
| Active GameObject in a scene | Registered in `Awake`, removed when it is destroyed |

An inactive service is not registered until its GameObject is activated. For prefabs in `Resources/Services/`, uDI logs a warning.

## Attributes

| Attribute | Lookup | Arrays and `List<T>` |
| --- | --- | --- |
| `[Inject]` | Service registry | No |
| `[InjectSelf]` | The same GameObject | Yes |
| `[InjectParent]` | The same GameObject and its ancestors | Yes |
| `[InjectChild]` | The same GameObject and its descendants | Yes |

- Dependencies are required by default, and a missing one logs an error. Set `Optional = true` to allow it.
- `[InjectParent]` and `[InjectChild]` skip inactive objects unless you set `IncludeInactive = true`.

## Manual use

- `ServiceRegistry.Get<T>()` returns a service, or throws if it is not registered.
- `ServiceRegistry.Register(service)` and `Unregister(service)` work with any object, including plain C# classes.
- `Injector.Inject(gameObject)` injects every `InjectableBehaviour` under an object before it is activated. `OnInjected()` then runs before `Awake`.
- `Injector.Inject(injectableBehaviour)` injects one script and calls `OnInjected()`, even if it was already injected. Use it to reinject a script, but not from its own `OnInjected()`.
- `Injector.Inject(monoBehaviour)` injects a `MonoBehaviour` that cannot inherit from `InjectableBehaviour`. It does not call `OnInjected()`.

## Known limitations

- Services in the same scene can inject each other freely, and so can global services. A service in a scene that loads later is not available.
- An injected service may not have run its own `OnInjected()` yet. Call into other services from `Start`, not from `OnInjected()`.
- The first service to wake in a loading scene searches that scene for active services, so the cost grows with the number of GameObjects. Services created or activated later only search their own root hierarchy.
- Only one instance of each service type can exist. A duplicate destroys its GameObject, but code after `base.Awake()` in that duplicate still runs.

## More information

- [Full guide](https://github.com/Inkwalker/uDI#readme)
- [Changelog](CHANGELOG.md)
- [MIT License](LICENSE.md)
