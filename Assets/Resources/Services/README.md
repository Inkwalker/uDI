# Persistent services

Drop a prefab here whose root has a `ServiceBehaviour` subclass to have it auto-instantiated and
registered before any scene loads (see `ServiceBootstrap`). The prefab root must be saved **active**,
or its `Awake` will never run.

Only prefabs are loaded from this folder; other files (like this one) are ignored.
