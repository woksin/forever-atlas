<!-- Unverified in a live Forever client -->
# Forever Atlas addon

**Unverified in a live Forever client.** The addon observes data exposed by the client; it does not perform gameplay actions or send data anywhere.

1. Extract the zip into `Interface/AddOns` under the Forever client folder. The resulting path must be `Interface/AddOns/ForeverAtlas/ForeverAtlas.toc`.
2. Enable Forever Atlas in the client's AddOns list and log in. The TOC's interface number is a placeholder: `/dump select(4, GetBuildInfo())` reports the client's number where those APIs are available.
3. Open the bank or a profession window if you want a snapshot of the data the client exposes there. Run `/fatlas status` to see the completeness and age of each section for the current character.
4. Run `/fatlas export`, then log out or `/reload` to let the client write SavedVariables. Choose `WTF/Account/<account>/SavedVariables/ForeverAtlas.lua` in the companion's manual import. Do not upload or share the file unless you intend to share its character data.

Run `/fatlas export` for each new import; reimporting the same generation is a no-op. Bank data is unknown until successfully observed. Professions are partial, and unavailable APIs can leave other sections unobserved. The file contains observations, not a live view of the account.
