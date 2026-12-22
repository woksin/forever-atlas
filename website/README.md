# Static release site

Open `index.html` directly to preview this site. It has no build step, scripts or third-party assets. Images are referenced from `../docs/screenshots/`, so preview from a repository checkout. If hosting is approved, publish `website/` and `docs/screenshots/` with the same relative layout over HTTPS. This change does not deploy the site or configure GitHub Pages.

Replace the download status with exact GitHub asset and checksum links only after the release is verified. Add the CurseForge URL only after the approved listing is visible and tested. Update the compatibility notes, guides, privacy and support links before deployment. Screenshots must use original material, show only demo data and be labelled as demo.

Pages: `index.html` (landing), `features.html` (grouped overview), `install.html`, `faq.html`, `docs.html` (links to `docs/user/` on GitHub, pinned to `main`), `privacy.html` and `limitations.html` (short summaries of `docs/user/privacy.md` and `docs/user/limitations.md`). Keep the summaries in step with those docs.
