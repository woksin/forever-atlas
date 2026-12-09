# Self-host Forever Atlas

The Docker Compose bundle is a developer preview for one owner on one trusted host. The bundle runs the web app and its matching Chronicle kernel; it does not need a .NET SDK, npm, or a cloud account. Linux amd64 is the bundle target. Clean-machine installation, container restart and LAN pairing are not yet verified.

## Run it on one machine

1. Follow the [install guide](../operations/install.md) to obtain and verify a release bundle when one is available. Developers can instead [build the app and Compose images from source](../operations/self-host.md#build-from-source).
2. Follow [single-machine setup](../operations/self-host.md) to configure the local certificates and start the services. Open `http://127.0.0.1:8080` on the host, or use your configured `FA_PORT`.
3. Start with demo data or use the [manual import](getting-started.md#5-first-import-manual) to select a SavedVariables file yourself. The stack does not read files on your gaming PC. The Connector and addon are separate from the server bundle.
4. Keep the named data volume between starts. Follow [backup and restore](../operations/backup-restore.md) before an upgrade or move. To rehearse a restart and check that re-importing the same file makes no duplicate records, use the [manual restart check](../operations/self-host.md#manual-restart-check) in a disposable project with synthetic data.

## Access from another device

The default Compose setup exposes only the local app port on `127.0.0.1`. Chronicle has no published ports. Do not change the app port to a wildcard or LAN address, forward it, or put it behind a proxy: the local browser session is not LAN authentication.

If you need browser access from another device you own, follow the [optional LAN device pairing setup](../operations/self-host.md#optional-lan-device-pairing) on Docker Engine for Linux. It requires a separate HTTPS listener with a trusted certificate and a firewall allowlist. The owner enables access and issues a one-time code from the separate loopback listener. A paired browser can read and change your workspace data; revoke a lost device promptly. Pairing does not enable remote Connector access or make public Internet hosting supported.
