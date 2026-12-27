# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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
