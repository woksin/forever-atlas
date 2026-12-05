# Run the single-machine stack

Use a trusted Linux amd64 machine (or Windows with Docker Desktop in Linux container mode and a WSL2 shell). Prerequisites: Docker Engine 28+ with Compose v2 supporting `up --wait`, Node.js 24, OpenSSL 3, and a local filesystem. Run from the extracted bundle directory. Do not use a network share for SQLite, run replicas, share a volume between projects, forward ports, or put the app behind a public proxy. Anyone with local access to the app port can use the app; Chronicle's credentials do not authenticate browser users.

## Configure

```sh
umask 077
cp .env.example .env
mkdir -m 700 certs
```

Edit `.env` privately. Set `FA_VERSION` to the bundle version without `alpha-v`, choose a free `FA_PORT`, and set independent secrets for each empty password. Use random hex strings (for example, generate each with `openssl rand -hex 32` without recording terminal output); the client secret must be URI-safe. Do not keep copies in source control, command arguments, or screenshots. Docker host administrators can read container configuration including environment variables. Never share expanded Compose configuration or `docker inspect` output.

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

Adjust the port in the URLs if you changed `FA_PORT`. `start` loads the versioned images and waits for the health checks. `docker compose stop app` followed by `docker compose stop chronicle` stops the writers without deleting data. Use `docker compose up -d --wait` after stopping; use the script again if the images are not loaded. Never use `down -v` to stop the system. Both Chronicle's event files and its SQLite read-model sink are in the `atlas-data` volume. These are not game files; the bundle does not mount the game directory.

## Optional LAN device pairing

Keep the default setup if you do not need access from another device. Pairing is for a trusted private LAN, not the public Internet, guest networks, or a reverse proxy. Restrict access to the LAN listener with a host firewall. Use a dedicated hostname and HTTPS with a certificate that your devices trust and that matches that hostname. Do not bypass certificate warnings; HTTP exposes workspace traffic, codes and credentials to other devices on the network.

A deployment needs two different port numbers on the **same application process**: a direct loopback listener for the owner and a LAN listener for devices. The app refuses to start if the loopback listener uses the configured LAN port, even on a different address. The stock bridge-mode Compose service cannot provide direct loopback administration from the host browser. In native hosting, bind Kestrel's admin endpoint to `127.0.0.1` (optionally `[::1]`) and the LAN endpoint to the chosen LAN interface. For Compose on Docker Engine for Linux, load the images with the normal start procedure, then stop the default stack and use a local override like the following. Do not use this override on Docker Desktop or publish Chronicle beyond host loopback.

For example, use `atlas.home.arpa` (local DNS must resolve it to this server's LAN address), port `8443`, and your server's actual LAN IP in place of `192.168.1.23`. Set `FA_LAN_CERT_PASSWORD` privately in `.env` for a TLS PFX readable by UID 1654. Mount only that PFX, not the CA key. Use Compose v2 with `!reset` support. The app keeps using the existing Chronicle TLS certificate name and authentication; only its host network route changes.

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

Use `docker compose -f docker-compose.yml -f compose.lan.yaml up -d --wait` and the same file list for subsequent Compose operations. In this example the owner always opens `http://127.0.0.1:8080` **on the host** (not the LAN address). A preconfigured LAN listener refuses requests until enabled. In **Settings → Paired devices**, choose **Enable LAN access**, then **Create pairing code**. Open the displayed LAN address on the other device, choose a name, and submit that code within five minutes. A code is single-use; create a new one if it expires or runs out of attempts. Pair only devices you control; any paired device can access the instance's workspace data. Use **Refresh device list** for the latest seen times and **Revoke access** as soon as a device is lost. Disabling LAN access disconnects all devices; it does not revoke their credentials. Advisor and MCP access remain loopback-only.

The application owns the device registry separately from workspaces. In this override it is under `/data/paired-devices`, outside the `/data/state` database archive. If recovering from a full volume snapshot, stop the app and move the old registry out of its configured location before restarting. Enable LAN access and re-pair trusted devices rather than restoring revoked credentials. Before returning to bridge mode, disable LAN access and remove the override. Do not put credential cookies, pairing codes or the registry in support requests.

If the app reports that a disable or revoke could not be saved, it has restricted access in the running process and attempted to discard the stale registry. If the log says the discard also failed, the restriction may be lost on restart. Before restarting, remove the stale registry or remove the LAN listener and its settings. Keep LAN access off until storage is writable and the stale registry is gone, then re-pair trusted devices.

## From source

Use the .NET 11 SDK, Node 24 and Corepack as in CI. After the backend and frontend checks in CI, publish the built Vite site with the server. Given the frontend build in `ForeverAtlas/wwwroot`, the Linux publish command is:

```sh
dotnet publish ForeverAtlas/ForeverAtlas.csproj -c Release -r linux-x64 --self-contained \
  -p:PublishProfile=LinuxX64 -p:CratisProxiesSkip=true -o artifacts/publish/linux-x64
```

Use `-r win-x64 -p:PublishProfile=WindowsX64` for backend development on Windows, not for production packaging. The [tag workflow](release.md) assembles the Compose and image bundle. For ordinary source development use the repository's Aspire guide, not the production settings from this bundle.
