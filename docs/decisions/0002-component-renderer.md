# ADR 0002: Keep Cratis Components with the MUI renderer

**Status:** Accepted design; renderer integration is in progress.

## Context

The application needs a coherent visual treatment without replacing the framework's command forms, dialogs, data pages, and query binding. The scaffold already supplies the Cratis-owned components and provider boundaries.

## Decision

Use `@cratis/components.mui` for supported presentation slots and keep the Cratis composites. For direct MUI components, provide a MUI `ThemeProvider` using the same application tokens. Verify the installed adapter's API and peer dependencies. If it cannot be integrated compatibly, retain the scaffold's built-in renderer and document the incompatibility rather than replacing the composites.

## Consequences

The adapter does not necessarily render every slot or change the behavior of a composite. Verify the theme on actual forms, dialogs, and data pages. PrimeReact and rewriting the shared components are not part of this milestone.
