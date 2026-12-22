# Run the single-machine stack

Use a trusted Linux amd64 machine (or Windows with Docker Desktop in Linux container mode and a WSL2 shell). Prerequisites: Docker Engine 28+ with Compose v2 supporting `up --wait`, Node.js 24, OpenSSL 3, and a local filesystem. Run from the extracted bundle directory. Do not use a network share for SQLite, run replicas, share a volume between projects, forward ports, or put the app behind a public proxy. Anyone with local access to the app port can use the app; Chronicle's credentials do not authenticate browser users.

## Configure

```sh
umask 077
cp .env.example .env
mkdir -m 700 certs
```

Edit `.env` privately. Set `FA_VERSION` to the bundle version without `alpha-v` (or a local version when building from source), choose a free `FA_PORT`, and set independent secrets for each empty password. Use random hex strings (for example, generate each with `openssl rand -hex 32` without recording terminal output); the client secret must be URI-safe. Do not keep copies in source control, command arguments, or screenshots. Docker host administrators can read container configuration including environment variables. Never share expanded Compose configuration or `docker inspect` output.

Create a private local CA, a server certificate for the internal Docker name `chronicle`, and a separate encryption certificate. These are initial install steps, not replacement steps for an existing installation. OpenSSL prompts for export passwords; use the matching values from `.env`.

```sh
cd certs
openssl req -x509 -newkey rsa:3072 -noenc -sha256 -days 365 \
  -subj '/CN=Forever Atlas local CA' -addext 'basicConstraints=critical,CA:TRUE' \
  -addext 'keyUsage=critical,keyCertSign,cRLSign' -keyout ca.key -out ca.pem
openssl req -new -newkey rsa:3072 -noenc -subj '/CN=chronicle' -keyout tls.key -out tls.csr
printf '%s\n' 'basicConstraints=critical,CA:FALSE' 'subjectAltName=DNS:chronicle' \
  'keyUsage=critical,digitalSignature,keyEncipherment' 'extendedKeyUsage=serverAuth' > tls.ext
openssl x509 -req -in tls.csr -CA ca.pem -CAkey ca.key -CAcreateserial -sha256 -days 365 \
  -extfile tls.ext -out tls.pem
openssl pkcs12 -export -inkey tls.key -in tls.pem -certfile ca.pem -out chronicle-tls.pfx
openssl req -x509 -newkey rsa:3072 -noenc -sha256 -days 730 \
  -subj '/CN=Forever Atlas Chronicle encryption' \
  -addext 'keyUsage=critical,digitalSignature,keyEncipherment' -keyout encryption.key -out encryption.pem
openssl pkcs12 -export -inkey encryption.key -in encryption.pem -out chronicle-encryption.pfx
chmod 644 ca.pem chronicle-tls.pfx chronicle-encryption.pfx
cd ..
```

Keep the `certs/` directory private (`0700`); Docker mounts just the three readable files, not the private directory or raw PEM keys. Move the unencrypted private keys to secure offline storage; do not include them in support requests. App-to-Chronicle traffic validates TLS using `ca.pem`. By default, browser traffic is HTTP on loopback only. Keep the default localhost addresses unless explicitly setting up the optional LAN listener below. Chronicle's administrative, Workbench, telemetry and health listeners have no host port mappings.

## Start, inspect and stop

```sh
node scripts/local.mjs start
curl -fsS http://localhost:8080/alive
curl -fsS http://localhost:8080/health
docker compose ps
```

Adjust the port in the URLs if you changed `FA_PORT`. `start` loads the versioned images and waits for the health checks. The Chronicle image in this bundle is built from the digest-pinned `cratis/chronicle:19.237.3`, matching the Chronicle kernel version used for local development. The Compose image tag is the bundle version, not the Chronicle version.

`docker compose stop app` followed by `docker compose stop chronicle` stops the writers without deleting data. Use `docker compose up -d --no-build --wait` after stopping; use the script again if the images are not loaded. Never use `down -v` to stop the system. The named `atlas-data` volume keeps the Chronicle event databases, the SQLite read models that the app reads through Chronicle, and `market.db` together for [offline backup and restore](backup-restore.md). Keep this shared layout; Chronicle writes the sink next to its event store. These are not game files; the bundle does not mount the game directory.

## Optional LAN device pairing

Keep the default setup if you do not need access from another device. Pairing is for a trusted private LAN, not the public Internet, guest networks, or a reverse proxy. Restrict access to the LAN listener with a host firewall. The app requires HTTPS for pairing and paired-device requests by default. Use a dedicated hostname and a certificate your devices trust that matches that hostname. Do not bypass certificate warnings.

**Unsafe override:** `LocalWeb__AllowInsecureLan=true` permits plaintext if you also set `LocalWeb__LanScheme=http` and configure the Kestrel LAN endpoint for HTTP. Settings shows a warning while the override is enabled. HTTP exposes codes, credentials and workspace traffic to interception and impersonation. Do not use it with real data or credentials; leave the override unset for normal operation.

A deployment needs two different port numbers on the **same application process**: a direct loopback listener for the owner and a LAN listener for devices. The app refuses to start if the loopback listener uses the configured LAN port, even on a different address. The stock bridge-mode Compose service cannot provide direct loopback administration from the host browser. In native hosting, bind Kestrel's admin endpoint to `127.0.0.1` (optionally `[::1]`) and the LAN endpoint to the chosen LAN interface. For Compose on Docker Engine for Linux, load the images with the normal start procedure, then stop the default stack and use a local override like the following. Do not use this override on Docker Desktop or publish Chronicle beyond host loopback.

For example, use `atlas.home.arpa` (local DNS must resolve it to this server's LAN address), port `8443`, and your server's actual LAN IP in place of `192.168.1.23`. For native hosting, set `LocalWeb__LanHost=atlas.home.arpa`, `LocalWeb__LanPort=8443`, and `AllowedHosts='localhost;127.0.0.1;[::1];atlas.home.arpa'`. Set `Kestrel__Endpoints__Admin__Url=http://127.0.0.1:8080` and `Kestrel__Endpoints__Lan__Url=https://192.168.1.23:8443`. Set `Kestrel__Endpoints__Lan__Certificate__Path` to the absolute path of your server PFX and supply `Kestrel__Endpoints__Lan__Certificate__Password` privately.

If you do not already have a trusted certificate, create a dedicated self-signed CA and use it to sign the LAN server certificate. Run from the bundle directory, with the private `certs/` directory created above. Use the same DNS name here and in `LocalWeb__LanHost`.

```sh
umask 077
cd certs
openssl req -x509 -newkey rsa:3072 -noenc -sha256 -days 365 \
  -subj '/CN=Forever Atlas LAN CA' -addext 'basicConstraints=critical,CA:TRUE' \
  -addext 'keyUsage=critical,keyCertSign,cRLSign' -keyout atlas-lan-ca.key -out atlas-lan-ca.pem
openssl req -new -newkey rsa:3072 -noenc -subj '/CN=atlas.home.arpa' \
  -keyout atlas-lan.key -out atlas-lan.csr
printf '%s\n' 'basicConstraints=critical,CA:FALSE' 'subjectAltName=DNS:atlas.home.arpa' \
  'keyUsage=critical,digitalSignature,keyEncipherment' 'extendedKeyUsage=serverAuth' > atlas-lan.ext
openssl x509 -req -in atlas-lan.csr -CA atlas-lan-ca.pem -CAkey atlas-lan-ca.key -CAcreateserial \
  -sha256 -days 365 -extfile atlas-lan.ext -out atlas-lan.pem
openssl pkcs12 -export -inkey atlas-lan.key -in atlas-lan.pem -out atlas-lan.pfx
cd ..
```

The final command prompts for the PFX password. Install only `atlas-lan-ca.pem` as a trusted CA on the devices you control. Keep both private keys out of the container, source control and support requests. Remove the CA from device trust stores when it is retired.

For Compose, set `FA_LAN_CERT_PASSWORD` privately in `.env` to the export password. The mounted PFX must be readable by UID 1654 (for example, `chmod 644 certs/atlas-lan.pfx` with `certs/` kept private on the host). Mount only that PFX. Use Compose v2 with `!reset` support. The app keeps using the existing Chronicle TLS certificate name and authentication; only its host network route changes.

```yaml
# compose.lan.yaml (operator override; leave docker-compose.yml unchanged)
services:
  chronicle:
    ports:
      - '127.0.0.1:35000:35000'
      - '127.0.0.1:35001:35001'
  app:
    network_mode: host
    ports: !reset []
    extra_hosts:
      - 'chronicle:127.0.0.1'
    volumes:
      - type: bind
        source: ./certs/atlas-lan.pfx
        target: /certs/atlas-lan.pfx
        read_only: true
        bind:
          create_host_path: false
    environment:
      ASPNETCORE_URLS: !reset null
      LocalWeb__PublishedPort: !reset null
      LocalWeb__LanHost: atlas.home.arpa
      LocalWeb__LanPort: '8443'
      LocalWeb__LanScheme: https
      LocalWeb__DeviceStateDirectory: /data/paired-devices
      AllowedHosts: 'localhost;127.0.0.1;[::1];atlas.home.arpa'
      Kestrel__Endpoints__Admin__Url: http://127.0.0.1:8080
      Kestrel__Endpoints__Lan__Url: https://192.168.1.23:8443
      Kestrel__Endpoints__Lan__Certificate__Path: /certs/atlas-lan.pfx
      Kestrel__Endpoints__Lan__Certificate__Password: ${FA_LAN_CERT_PASSWORD:?Set the LAN PFX password}
```

Use `docker compose -f docker-compose.yml -f compose.lan.yaml up -d --no-build --wait` and the same file list for subsequent Compose operations. In this example the owner always opens `http://127.0.0.1:8080` **on the host** (not the LAN address). A preconfigured LAN listener refuses requests until enabled. In **Settings → Paired devices**, choose **Enable LAN access**, then **Create pairing code**. Open the displayed LAN address on the other device, choose a name, and submit that code within five minutes. A code is single-use and locks after five unsuccessful submissions; create a new one if it expires or runs out of attempts. Pair only devices you control; any paired device can access the instance's workspace data. Use **Refresh device list** for the latest seen and expiry times and **Revoke access** as soon as a device is lost. Disabling LAN access disconnects all devices; it does not revoke their credentials. Advisor and MCP access remain loopback-only.

A device credential expires on the earlier of 90 days after issuance or 30 days without use. Set `LocalWeb__DeviceCredentialLifetimeDays` to change the absolute lifetime of new credentials and `LocalWeb__DeviceCredentialIdleDays` to change the idle window the server applies to devices. Both are positive whole days. Credentials issued before this update use 90 days from their original issuance, not from upgrade. Use the device list to see the earlier deadline; an expired device must pair again. Last use is checkpointed at most hourly, except on other registry updates, so a restart can lose recent activity and require re-pairing earlier.

The application owns the device registry separately from workspaces. In this override it is under `/data/paired-devices`, outside the `/data/state` database archive. If recovering from a full volume snapshot, stop the app and move the old registry out of its configured location before restarting. Enable LAN access and re-pair trusted devices rather than restoring revoked credentials. Before returning to bridge mode, disable LAN access and remove the override. Do not put credential cookies, pairing codes or the registry in support requests.

If the app reports that a disable or revoke could not be saved, it has restricted access in the running process and attempted to discard the stale registry. If the log says the discard also failed, the restriction may be lost on restart. Before restarting, remove the stale registry or remove the LAN listener and its settings. Keep LAN access off until storage is writable and the stale registry is gone, then re-pair trusted devices.

## Build from source

Use a fresh source checkout, the .NET 11 SDK, Node.js 24 and Corepack. Build the Vite frontend from the same revision, then publish the app with it:

```sh
corepack enable
(cd ForeverAtlas && yarn install --immutable && yarn build)
node scripts/local.mjs package
```

`package` runs self-contained Release publishes for `win-x64`, `osx-arm64` and `linux-x64` under `artifacts/publish/<RID>/`. Pass a RID to publish only that target, for example `node scripts/local.mjs package linux-x64`. These are app binaries with the .NET runtime and web UI, not standalone installers: they do not include Chronicle, the Connector or the addon. Native startup with a compatible Chronicle kernel and SQLite sink has not been verified on clean machines.

For the Linux amd64 Compose stack, publish `linux-x64`, follow [Configure](#configure) in the source checkout and set `FA_VERSION` to a version such as `0.0.0-local`. Then build and start the pinned images:

```sh
docker compose build
docker compose up -d --no-build --wait --wait-timeout 240
```

The [tag workflow](release.md) assembles the downloadable bundle. For ordinary source development use Aspire, not the production Compose settings.

## Manual restart check

This procedure is pending verification. Use a fresh test Compose project, a free loopback port, and the synthetic file `fixtures/savedvariables/ForeverAtlas.v1.lua` from the source revision matching the app. Do not use a live workspace, game files or the LAN override.

1. Start the stack and check that both `app` and `chronicle` are healthy in `docker compose ps`. Open the app at `127.0.0.1` on `FA_PORT`. From another device on the same LAN, the server's LAN IP on `FA_PORT` must not serve the app.
2. In a fresh non-demo workspace, preview and confirm the synthetic SavedVariables file in Settings. Wait for the roster and Import history to update. Check for Fixture Mage and Fixture Priest, Fixture Mage's bag quantity of 20 for item 4306, and one import entry. Note the workspace and the import timestamp.
3. From the same Compose project and with the same configuration, restart both containers and wait for readiness. Do not remove volumes or re-import to recover the data.

   ```sh
   docker compose restart chronicle app
   docker compose up -d --no-build --wait --wait-timeout 240
   docker compose ps
   ```

4. Reload the browser to renew its loopback session. Before importing anything, verify that the same workspace, roster, bag quantity and Import history entry survived. Confirm both containers are healthy.
5. In the same workspace, preview the exact same file again. It must be recognized as already imported. Confirm the import anyway, then verify that the roster and bag quantity are unchanged and Import history still has only the original entry and timestamp.
6. Record the source revision or release version, Chronicle version, host platform and outcome for each check. If any check fails, record the failure rather than marking the release verified. Stop the test stack without deleting its volumes.

### Owner proof for workspace erasure

After deleting the workspace, open its erasure dialog in Settings to request a code. On the Docker host, in the checkout used to start Compose, run `node scripts/local.mjs erasure-code` and enter the code in the dialog with `ERASE`. The code expires after ten minutes or first use. Do not share it. If it expires, request another code in the dialog. Neither a paired LAN device nor an MCP grant can start or retry erasure. See [workspace erasure and residual copies](../adr/0280-workspace-erasure.md) before proceeding.
