# ADR 0090 — Bundle the local alpha as one Compose project

**Status:** Accepted for developer-preview packaging; distribution verification pending.

## Context

The app's SQLite read models are projected by Chronicle while the app reads the same sink. There's no verified native Chronicle installer. An Aspire development container is not an acceptable public deployment default. The app lacks enough local-browser protections for network or multi-user use.

## Decision

Package the Linux x64 self-contained app and pinned Chronicle production kernel as container images with an example Compose config. Keep one private, local data volume for the kernel and the sink; use one kernel and one app. Publish only the app's loopback port and restrict Host. Authenticate the scoped Chronicle client over validated TLS on the private Compose network. Preserve encryption keys separately from data archives. Quiesce both writers for one backup, and restore into an empty project using the original release before any upgrade.

Version tags stage checksummed GitHub prerelease artifacts. CurseForge uses an independent, explicit dispatch and protected environment, not an automatic side effect of tagging. The addon version remains independent from the app version. Operations and release instructions live in [operations](../operations/README.md).

Before pushing the first `alpha-v*` tag, maintainers must pre-create both GitHub environments with required independent reviewers: `alpha-release` for the `github-release` job and `curseforge-release` for the `curseforge` job. This is a hard gate: do not push the tag or run either publication job without those protections. See the [release instructions](../operations/release.md).

## Consequences

A release candidate needs Docker, Node and certificates but no .NET SDK, MongoDB or cloud account at runtime. GitHub bundles are larger than pulling registry layers, but preserve a matched app and kernel for rollback without introducing a registry publishing token. The backup causes downtime and cannot exclude individual provider records. Native installation, remote access, automated public publication, a Settings restore button and public support claims are deferred. Install and restore must be proved on built release artifacts before publication.
