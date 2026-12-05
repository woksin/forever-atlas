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

Keep the `certs/` directory private (`0700`); Docker mounts just the three readable files, not the private directory or raw PEM keys. Move the unencrypted private keys to secure offline storage; do not include them in support requests. App-to-Chronicle traffic validates TLS using `ca.pem`. Browser traffic is HTTP on loopback only. The app's allowed Host names are `localhost` and `127.0.0.1`; keep these defaults. Chronicle's administrative, Workbench, telemetry and health listeners have no host port mappings.

## Start, inspect and stop

```sh
node scripts/local.mjs start
curl -fsS http://localhost:8080/alive
curl -fsS http://localhost:8080/health
docker compose ps
```

Adjust the port in the URLs if you changed `FA_PORT`. `start` loads the versioned images and waits for the health checks. `docker compose stop app` followed by `docker compose stop chronicle` stops the writers without deleting data. Use `docker compose up -d --wait` after stopping; use the script again if the images are not loaded. Never use `down -v` to stop the system. Both Chronicle's event files and its SQLite read-model sink are in the `atlas-data` volume. These are not game files; the bundle does not mount the game directory.

## From source

Use the .NET 11 SDK, Node 24 and Corepack as in CI. After the backend and frontend checks in CI, publish the built Vite site with the server. Given the frontend build in `ForeverAtlas/wwwroot`, the Linux publish command is:

```sh
dotnet publish ForeverAtlas/ForeverAtlas.csproj -c Release -r linux-x64 --self-contained \
  -p:PublishProfile=LinuxX64 -p:CratisProxiesSkip=true -o artifacts/publish/linux-x64
```

Use `-r win-x64 -p:PublishProfile=WindowsX64` for backend development on Windows, not for production packaging. The [tag workflow](release.md) assembles the Compose and image bundle. For ordinary source development use the repository's Aspire guide, not the production settings from this bundle.
