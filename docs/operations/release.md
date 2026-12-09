# Stage and verify an alpha release

Do not publish a supported public alpha before the [security review](security.md), release-artifact testing, and [addon policy/client review](https://github.com/woksin/forever-atlas/blob/main/docs/integrations/addon-release.md). This workflow creates a draft prerelease; a maintainer must explicitly publish it after review. Staged artifacts are not evidence of compatibility.

## One-time GitHub configuration

- Protect `alpha-v*` tags with a repository ruleset so only designated release maintainers can create them; restrict updates and deletion. Use signed, approved tags on reviewed commits that have passed CI. Verify the tag signature and commit before approval; the workflow's `--verify-tag` checks existence, not signature.
- **Before pushing the first `alpha-v*` tag, pre-create both GitHub environments:** `alpha-release` for the `github-release` job and `curseforge-release` for the `curseforge` job. Restrict both to the protected `alpha-v*` tags and configure required independent reviewers with self-review disabled and no bypass for ordinary publishers. This is a hard gate: do not push the first tag or use either publication job without these controls. GitHub can auto-create missing environments without protection rules; the workflow cannot enforce environment configuration in YAML.
- Leave CurseForge upload unconfigured by default. Only after an authorized project exists and verification is recorded, set its repo variable `CF_PROJECT_ID` and the exact tested `CF_GAME_VERSION_NAME` and `CF_GAME_VERSION_TYPE_ID` (the Forever flavor's type from the official WoW upload API, not an invented ID). Store `CF_API_KEY` as a **`curseforge-release` environment secret only**. Never set it at repository or organization scope, put it in a URL, or log it.

## Bootstrap and refresh dependency locks

Generate and commit the NuGet lock files at the integration build before running CI or cutting a release tag. Use the same .NET SDK series as CI and run these commands from the repository root. For a deliberate dependency refresh, add `--force-evaluate` and review the lock-file diffs before committing.

```bash
dotnet restore ForeverAtlas.sln
dotnet restore ForeverAtlas/ForeverAtlas.csproj -r linux-x64 \
  -p:SelfContained=true -p:Configuration=Release -p:PublishProfile=LinuxX64 \
  -p:AtlasReleaseRid=linux-x64 -p:CratisProxiesSkip=true
dotnet restore ForeverAtlas.Connector/ForeverAtlas.Connector.csproj -r win-x64 \
  -p:SelfContained=true -p:Configuration=Release -p:AtlasReleaseRid=win-x64
```

Commit the portable `packages.lock.json` files and the `packages.linux-x64.lock.json` and `packages.win-x64.lock.json` files generated for the release projects and their project references. CI and release fail if the expected tracked locks are missing or out of date. Dependency updates, including Yarn lock-file changes, are manual. PR CI checks restored NuGet and installed npm package licenses, and scans new commits with Gitleaks. Review missing or unapproved license declarations before changing the allow-list or version-specific exceptions.

At integration, confirm the upstream SHA-256 hashes and checksum assets for the pinned Gitleaks and Syft versions before releasing. The workflows verify each publisher's checksum file against the asset digest in the GitHub release API, then verify the selected archive before unpacking it.

## Package and inspect

An `alpha-v<app-semver>` push runs the package job. It builds against committed proxies, runs executable specs, builds and lints the web app with immutable Yarn install, publishes a self-contained Linux x64 backend with the web assets, and builds two Linux container images. It packages the addon at its independent TOC version and stages a self-contained Windows x64 Connector ZIP for developer evaluation. `SHA256SUMS` covers every staged file except itself, including the .NET and JavaScript CycloneDX SBOMs. The SBOMs inventory the published .NET and installed JS dependencies; they are not a full inventory of the container base images.

While this user-owned repository is private, use `SHA256SUMS` to check asset integrity and the SBOMs to inspect dependencies; GitHub attestations are skipped. Once the repository is public, the separate `attest` job downloads the packaged assets, rechecks `SHA256SUMS` and attests the assets and bundled image archive. Public draft releases require that job to pass. Earlier private builds do not gain attestations automatically.

The protected GitHub job attaches the staged files to a draft prerelease on the existing tag. It does not use the shared Cratis release action: the tag already exists and must not be inferred from PR labels or created by this workflow. Only the draft-release job has `contents: write`; only `attest` has `attestations: write` and `id-token: write`. Actions are pinned by full SHA; no PR event triggers this workflow.

Check the exact workflow run and tag, and for the release record:

- Compare SHA-256 for the addon, Connector and self-host packages. Inspect the addon ZIP for the single addon directory and no SavedVariables, executable, tools or private generated advice. Check the included source licenses and third-party redistribution terms.
- On a clean machine without the .NET SDK or npm, install the bundle, check the default ports, run the demo and synthetic manual import, restart, rehearse a backup/restore and document upgrade/rollback. Verify against both databases and note the platform and versions. Review loopback and browser security limitations before public distribution.
- Record the tested addon interface/client build, schema compatibility (app imports v1; addon optional extension fields are not consumed by the v1 importer), test report, changelog, known issues and checksums. Record no real player data. If the live client cannot be tested, leave the addon as an unverified developer artifact; do not list it as compatible.
- Platform code signing and site deployment are not provided by this release job. PR CI checks proxy drift and runs Connector specs with the rest of the suite; there is no separate Windows or browser test job. Images are in the GitHub bundle; no GHCR publication or native installer is configured.

## Verify a downloaded addon ZIP

Download `SHA256SUMS` and the addon ZIP from the [official GitHub release](https://github.com/woksin/forever-atlas/releases). In the download directory, set `archive` to the actual ZIP filename (the addon and app versions can differ). The computed checksum must match before extracting the ZIP:

```bash
archive=ForeverAtlas-0.2.1.zip
shasum -a 256 "./$archive" | grep -Fx -f - SHA256SUMS
```

For releases built while the repository was private, this checksum and the published SBOMs are the available checks; neither proves build origin. For a release built after the repository goes public, also require this check with an authenticated, current GitHub CLI, using the actual release tag:

```bash
tag=alpha-v0.2.1
gh attestation verify "$archive" --repo woksin/forever-atlas \
  --signer-workflow woksin/forever-atlas/.github/workflows/release.yml \
  --source-ref "refs/tags/$tag" --deny-self-hosted-runners
```

A successful attestation verifies provenance from the named workflow, not compatibility with the game client.

## Optional CurseForge upload

The job is skipped on tag pushes, on PRs, on non-tag dispatches, if the opt-in is off, or if the project variable is missing. The API token is only available to the upload step; that step fails without it.

Compute and record the SHA-256 of the exact addon ZIP that passed review. Do not take the expected digest from a checksum asset on the same published release. Dispatch **Alpha release** on the existing published `alpha-v…` tag with `publish_curseforge=true` and `expected_sha256` set to the recorded 64-character hex digest. For example, with `tag` set to the published tag and `reviewed_sha256` to the recorded digest, run `gh workflow run release.yml --ref "$tag" -f publish_curseforge=true -f expected_sha256="$reviewed_sha256"` (the workflow must also exist on the default branch).

Before approving the `curseforge-release` deployment, the reviewer must compare the digest in the workflow run title with the independently verified digest in the release record. After approval, the job downloads the GitHub addon ZIP and checks it against the dispatch digest, then resolves one exact tested name/flavor via the official [CurseForge Upload API](https://support.curseforge.com/support/solutions/articles/9000197321) and submits it as an alpha file. It has no GitHub release write permission. Do not publish based on an upload receipt alone: verify the platform's project/file listing and supported game version, then record its URL and artifact SHA-256. When prerequisites are absent, use the approved manual procedure in the addon checklist; no account creation or browser login is automated.
