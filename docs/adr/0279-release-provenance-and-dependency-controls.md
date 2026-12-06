# 0279 — Release provenance and dependency controls

Status: Accepted for source implementation; integration lock-file bootstrap and hosted verification pending.

## Context

[B-478](../product/BACKLOG.md#security-review-follow-ups-b-026) follows the [alpha release procedure](../operations/release.md) and [B-026 threat review](../security/threat-review.md). The release checksum detects changed bytes, but on its own does not identify the workflow that built them. Direct dependency versions also do not constrain all transitive restores.

## Decision

- Keep dependency refreshes manual. Pin actions to full commits, require reviewed NuGet lock files in PR CI and on release tags, and retain immutable Yarn installs. Record portable and self-contained RID graphs separately rather than letting a release restore change the portable graph.
- Evaluate declared SPDX licenses against an allow-list: all `AND` terms must pass, an `OR` needs one allowed alternative, and parentheses override precedence. MPL-2.0 is approved only for unmodified dependencies. Packages with reviewed non-SPDX metadata are exceptions for a specific ID, version and license file or URL. Otherwise missing or unapproved metadata blocks CI. This does not replace review of redistribution terms.
- Scan changed commits with redacted Gitleaks output. For pinned Gitleaks and Syft releases, validate the upstream checksum file using GitHub's release asset digest before using it to verify the downloaded tool. The scan does not prove that no secrets exist.
- Publish `SHA256SUMS` and separate .NET and installed JS CycloneDX inventories. These are the verification path while the user-owned repository is private, not proof of origin. Once public, a separate tag job downloads and rechecks the assets before attesting them and the two-image Docker archive. It alone has attestation and OIDC permissions, and public draft publication requires its success. No registry is published to; retain the protected draft-release and CurseForge approval paths.
- Package only the addon's TOC entries and public documentation with fixed ZIP entry order, timestamps and modes. Verify exact membership, regular file types and every entry's bytes against the sources before uploading. Keep the Connector filename separate from the addon's versioned filename so CurseForge only receives the checksum-approved addon. Attestation verifies build origin, not live-client compatibility.

## Consequences

The integration build must generate and commit the NuGet locks before CI or tag packaging can pass; no unlocked CI fallback is provided. At integration, confirm the hashes for the pinned Gitleaks and Syft releases. The [release procedure](../operations/release.md#bootstrap-and-refresh-dependency-locks) records the restore inputs and how reviewers and downloaders verify the assets. Verify the CI gates and rehearse a tagged draft release before publishing.
