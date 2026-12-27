# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.1.0] - 2026-12-27

### Added

- `InjectableBehaviour.OnInjected()`, a callback that runs right after a script's fields are injected.
- `[RegisterAs]`, which registers a service under an interface or base class. It can be applied several times.
- `Injector.Inject(InjectableBehaviour)`, which injects or reinjects a single script and calls `OnInjected()`.

### Changed

- Services in the same scene can inject each other in any order, including in a cycle. The first one to wake registers
  every active service in its scene before any of them is injected.
- `ServiceRegistry` no longer returns services that have been destroyed.
- **Breaking:** removed `InjectableBehaviour.EnsureInjected()`. Use `Injector.Inject(script)`, and check `IsInjected`
  first if the script must not be injected again.
- `Injector.Inject(this)` in an `InjectableBehaviour` now uses the new overload, so it also calls `OnInjected()`.
- **Breaking:** services are registered only under their concrete type by default. Add `[RegisterAs]` to services
  that are injected by interface or base class.
- Inactive services in `Resources/Services` prefabs are still instantiated, but are no longer registered until they
  are activated. A warning is logged for each one.

### Fixed

- In the Editor, a missing required component on an `[InjectSelf]` field, or on an `[InjectChild]` field of an inactive
  object, now logs an error. Previously it was not reported.
- Compiler warnings about static fields (UAL0010 and UAL0013) in Unity 6000.7.

## [1.0.0] - 2026-12-27

First release.

### Added

- `InjectableBehaviour`, a base class that injects marked fields in `Awake`.
- `[Inject]` for services, and `[InjectSelf]`, `[InjectParent]` and `[InjectChild]` for components in the GameObject hierarchy.
- `Optional` on every injection attribute, and `IncludeInactive` on `[InjectParent]` and `[InjectChild]`.
- Array and `List<T>` injection for the three hierarchy attributes.
- `ServiceBehaviour`, a base class for services that register by concrete type, base type and interface.
- Automatic creation of persistent services from prefabs in `Resources/Services` before the first scene loads.
- `ServiceRegistry` and `Injector` for manual registration, lookup and injection.
- Inspector foldout that lists each dependency and its status.
