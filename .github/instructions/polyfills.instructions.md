---
applyTo: 'touki/Framework/Polyfills/**/*.cs'
---

# Polyfill conventions for `touki/Framework/Polyfills/`

These two rules are non-negotiable. The full workflow lives in the
[`polyfill-dotnet-api`](../../.agents/skills/polyfill-dotnet-api/SKILL.md)
skill; this file restates the rules at the file-pattern level so agents that
don't auto-invoke the skill still pick them up.

## Rule 1: namespace = BCL namespace being polyfilled

Files under `touki/Framework/Polyfills/<BclNamespace>/` declare the BCL
namespace they are polyfilling, **not** a `Touki.*` namespace:

- `Polyfills/System/Foo.cs` -> `namespace System;`
- `Polyfills/System.Text/Foo.cs` -> `namespace System.Text;`
- `Polyfills/System.Buffers/Foo.cs` -> `namespace System.Buffers;`

Touki-specific code that is **not** a polyfill of a modern .NET API stays
under `touki/Framework/Touki/...` with `Touki.*` namespaces.

## Rule 2: no `#if NETFRAMEWORK` inside `touki/Framework/`

Everything under `touki/Framework/` compiles only for the downlevel targets
(`net472` and `netstandard2.0`). Don't add preprocessor conditions inside this
tree; split target-specific code into separate files instead:

- Code that only works on .NET Framework (for example, it depends on
  `Microsoft.IO.Redist`) goes in a `*.NetFramework.cs` file. The project file
  removes those files from the `netstandard2.0` build.
- Code that only the `netstandard2.0` build needs goes under
  `touki/Standard/`, using the same layout and namespace rules.

On `netstandard2.0`, the build compiles generated copies of these polyfills
with top-level `public` rewritten to `internal`, so they can't collide with
the real BCL members when a modern runtime loads the package. Keep file-scoped
namespaces and start top-level type declarations in column 0. For the selected
compatibility files that extend public Touki partial types, the build instead
internalizes their members and leaves the shared types public.

## Source-preference order (summary)

The full preference order with examples is in the
[`polyfill-dotnet-api`](../../.agents/skills/polyfill-dotnet-api/SKILL.md)
skill. Headline:

1. Microsoft-shipped package (`System.Memory`, `Microsoft.Bcl.*`,
   `Microsoft.IO.Redist`).
2. PolySharp source-gen for compiler attributes.
3. Hand-rolled polyfill in this directory - **last resort**, only with
   a real caller. Don't polyfill for completeness.

See [references/polyfill-layout.md](../../.agents/skills/polyfill-dotnet-api/references/polyfill-layout.md)
for the user-facing description and the `extern alias` recipe for type-name conflicts.
