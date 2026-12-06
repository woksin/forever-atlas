# ADR 0329: Version information, manual release checks and licences

**Status:** Implemented for B-528, unverified.

## Decision

Settings shows the running assembly's informational version without build metadata, the SavedVariables schema supported by the importer, and the installed Forever Atlas addon's TOC version from the selected workspace's last Connector inventory scan. The scan time is shown, and without an observation the installed addon version is unknown, not the version from this source tree. No addon or Connector changes.

The release channel is browser-local and defaults to Stable. Beta includes previews and stable releases; Stable excludes both releases flagged as prereleases and preview tags. The Settings search index links to the choice, and the changed-settings list can reset it. This preference does not change workspace history, backups, or source connection settings.

## Release check boundary

A click invokes an Arc command. Before outbound I/O the handler requires a mutation admitted by the existing local or paired browser session boundary (origin, request header and session; paired devices must also pass the existing grant check). Loading Settings, changing the channel and resetting it do not check the feed. There is no polling, persistence of results, installer, updater or forwarding of player data. The app/schema query reads local assembly/importer metadata only.

Set server config `ReleaseCheck:Enabled` to `false` (`ReleaseCheck__Enabled=false` as an environment variable) for offline use. The default destination is `https://api.github.com/repos/woksin/forever-atlas/releases?per_page=20`. If setting `ReleaseCheck:FeedUrl`, only the exact default or the same endpoint without the pagination parameter is accepted; no client URL is accepted. The check never follows redirects, cookies, proxies or pagination. It gets only the feed, with a five-second deadline and a 512 KiB JSON limit. The only fields read are the tag, name, prerelease flag, publication time and release page URL. Only an exact GitHub release page for that project's validated tag can be linked. Requests carry no credentials or propagated tracing headers. Failures and offline mode are displayed without retrying in the background.

Compare published, supported version tags by SemVer precedence against the installed app, stripping the workflow's `alpha-v` tag wrapper for comparison. Drafts aren't available to an unauthenticated feed request; an entry must also have a publication date. The result is limited to the returned page and is not a guarantee of what's available on GitHub. No assets, release body, download URL or instructions are consumed.

## Attribution

The static inventory is derived from the web dependencies in `ForeverAtlas/package.json`, C# project references, shipped CSS and icons, the addon TOC and `docs/integrations`/licence ADRs. It groups direct runtime libraries, not all transitive packages (the release dependency inventories cover those). Upstream projects cited for player data and optional interfaces aren't distributed with Atlas. Unknown licence terms stay unknown. ATT's MIT code licence does not cover the item-source extract; that database remains unbundled under [ADR 0110](0110-att-item-source-licence.md). Maintain the inventory when dependencies, upstream source pins or distribution change.

## Verification still needed

Generate Arc proxies and verify build, route and response shapes, unauthenticated and cross-origin refusal, first load with no network check, offline mode, malformed/oversize/redirected and slow feed responses, stable vs beta matching, the browser reset flow, and bilingual licence navigation and links.
