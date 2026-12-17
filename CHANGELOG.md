# Changelog

## [Unreleased]
### Changed
- No longer depends on HHG.Common.
- Handlers are cleared when entering Play mode, so domain-reload-free Play mode starts clean.
- Publishing with an id always reaches global handlers, even when nothing subscribed to that id.
- Handlers with the same order run in the order they subscribed.
- Subscribing the same callback twice registers it once.
- Added runtime tests.
- Removed `using System;`.
### Fixed
- `ICancellable.OnCancelled` subscribed to `Completed` instead of `Cancelled`.
