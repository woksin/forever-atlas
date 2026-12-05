# 0279 — Release provenance and dependency controls

Status: Accepted for source implementation; integration lock-file bootstrap and hosted verification pending.

## Context

[B-478](../product/BACKLOG.md#security-review-follow-ups-b-026) follows the [alpha release procedure](../operations/release.md) and [B-026 threat review](../security/threat-review.md). The release checksum detects changed bytes, but on its own does not identify the workflow that built them. Direct dependency versions also do not constrain all transitive restores.

## Decision

- Keep dependency refreshes manual. Pin actions to full commits, require reviewed NuGet lock files in PR CI and on release tags, and retain immutable Yarn installs. Record portable and self-contained RID graphs separately rather than letting a release restore change the portable graph.
- Check declared licenses against an exact allow-list and scan changed commits using checksum-pinned Gitleaks with redacted output. Missing or unapproved license metadata blocks the gate for review. These checks do not replace a review of redistribution terms or prove that no secrets exist.
- Produce separate .NET and installed JS CycloneDX inventories. Attest the release assets and the two-image Docker archive using the tagged GitHub workflow, and publish `SHA256SUMS` with the assets. No registry is published to. Give only the trusted tag build attestation and OIDC permissions; retain the protected draft-release and CurseForge approval paths.
- Package only the addon's TOC entries and public documentation with fixed ZIP entry order, timestamps and modes. Check the archive itself for exact membership and regular files before uploading it. Attestation verifies build origin, not live-client compatibility.

## Consequences

The integration build must generate and commit the NuGet locks before CI or tag packaging can pass; no unlocked CI fallback is provided. The [release procedure](../operations/release.md#bootstrap-and-refresh-dependency-locks) records the restore inputs and how reviewers and downloaders verify the assets. Verify the CI gates and rehearse a tagged draft release before publishing.
