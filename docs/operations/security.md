# Alpha security limitations

This bundle is for development and evaluation on a trusted computer. Do not expose it to an untrusted user or network. Its loopback binding and configured Host allowlist are defense in depth, not a full local-browser security boundary. The application does not yet provide the per-install session, Origin and CSRF protections, tested workspace/device isolation, deletion verification or redacted support export required for general public use. Do not publish the preview as a supported public alpha before the security review closes relevant blockers. Use synthetic data for evaluation.

Report vulnerabilities through [GitHub private vulnerability reporting](https://github.com/woksin/forever-atlas/security/advisories/new) if enabled. Otherwise ask a maintainer for a private channel without disclosing the details publicly. Never include real SavedVariables, secrets, passwords, or bug reproductions with personal data.
