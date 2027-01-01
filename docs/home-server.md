# Running ClosetAI on a Windows home server

This runs the API in Docker on a Windows laptop so a Raspberry Pi kiosk and phones on the home network can use it. It uses `docker-compose.prod.yml` with SQLite, so there is no separate database server.

> **Keep this on your home network.** The API has no authentication: anyone who can reach the port can see and change the closet and its photos. Do not set up port forwarding on the router, and do not expose it through a public tunnel.

Commands below are for PowerShell. Run `docker compose` commands from the repository folder.

## 1. Install Docker Desktop

1. In PowerShell as administrator, run `wsl --install`, then restart Windows.
2. Install [Docker Desktop](https://www.docker.com/products/docker-desktop/) and keep the WSL 2 option selected.
3. In Docker Desktop, open **Settings > General**, check that the WSL 2 based engine is on, and turn on **Start Docker Desktop when you sign in**.
4. In the Windows power settings, set the laptop to never sleep while plugged in and to do nothing when the lid closes. The API is unreachable while the laptop sleeps.

## 2. Get the code

```powershell
git clone https://github.com/MarcusB16/ClosetAI.git
cd ClosetAI
```

## 3. Optional settings

Everything has a default. To change something, create a file named `.env` in the repository folder. Git ignores it. Never commit it, because it can hold your API key.

| Variable | Default | Purpose |
|---|---|---|
| `ANTHROPIC_API_KEY` | empty | Uses Claude for styling and photo tagging. When empty, the API uses the rules-based stylist and a fake photo tagger. |
| `API_PORT` | `5080` | Port on the laptop. If you change it, use the new port everywhere below. |
| `API_TZ` | `UTC` | Time zone that decides when "today" starts, for example `America/Chicago`. |

Example:

```
API_TZ=America/Chicago
```

After changing `.env`, run the command in step 4 again.

## 4. Start it

```powershell
docker compose -f docker-compose.prod.yml up -d --build
```

On first start the API creates the database and **adds the demo closet**, because the database is empty. Later starts apply any new migrations and keep your data. `POST /api/demo/reset` is disabled in Production.

## 5. Check that it is healthy

```powershell
docker compose -f docker-compose.prod.yml ps
curl.exe http://localhost:5080/health
```

`ps` should show `healthy` after about 30 seconds, and `/health` should return `Healthy`. It returns `Unhealthy` with status 503 if the database cannot be reached. If something is wrong, read the logs:

```powershell
docker compose -f docker-compose.prod.yml logs --tail 100 api
```

Docker reports an unhealthy container but does not restart it for that reason. To restart it yourself, run `docker compose -f docker-compose.prod.yml restart`.

## 6. Open it to the home network

1. Find the laptop's address. Run `ipconfig` and use the **IPv4 Address** of the Wi-Fi or Ethernet adapter, for example `192.168.1.20`. Ignore the `vEthernet (WSL)` adapter.
2. In the router, reserve that address for the laptop so it does not change.
3. In **Settings > Network & internet**, open the current network's properties and set it to **Private network**.
4. In PowerShell as administrator, allow the port on private networks only:

   ```powershell
   New-NetFirewallRule -DisplayName "ClosetAI API" -Direction Inbound -Protocol TCP -LocalPort 5080 -Action Allow -Profile Private
   ```

5. From a phone on the same Wi-Fi, open `http://<laptop-ip>:5080/health`.

If it works on the laptop but not on the phone, look in **Windows Defender Firewall > Advanced settings > Inbound Rules** for a rule that blocks Docker Desktop, because block rules override allow rules. Guest Wi-Fi networks often stop devices from reaching each other too.

## 7. Connect the kiosk and phones

Use `http://<laptop-ip>:5080` as the API address, with no `/api` at the end. The mobile app reads it when its bundle is built, so set it in `mobile/.env.local` and restart Expo:

```
EXPO_PUBLIC_API_BASE_URL=http://192.168.1.20:5080
```

Current limits:

- **Web browsers, including a browser-based Pi kiosk:** the API does not send CORS headers, so a web build of the app served from another address cannot call it. This needs a backend change first.
- **Release builds of the phone app** block plain `http://`. Expo Go and development builds work. See `mobile/README.md`.

## Restarts and Windows Update

The container uses `restart: unless-stopped`, so it comes back whenever Docker starts, unless you stopped it yourself. Docker Desktop starts only **after someone signs in to Windows**. After a Windows Update reboot, sign in to the laptop, wait a minute or two, and check `/health`.

## Update to a new version

Back up first (see below), then:

```powershell
git pull
docker compose -f docker-compose.prod.yml up -d --build
```

Migrations run on startup, and your data stays in the volumes.

## Back up and restore

Data lives in two named volumes:

- `closetai-prod_closet-data`: the SQLite database
- `closetai-prod_closet-media`: uploaded photos

> `docker compose -f docker-compose.prod.yml down` keeps the volumes. Adding `-v` **deletes them and all your data**.

To back up, stop the API so the database files are consistent, then archive both volumes:

```powershell
mkdir -Force "$HOME\closet-backups"
docker compose -f docker-compose.prod.yml stop
docker run --rm -v closetai-prod_closet-data:/closet/data:ro -v closetai-prod_closet-media:/closet/media:ro -v "$HOME\closet-backups:/backup" alpine tar czf "/backup/closet-$(Get-Date -Format yyyy-MM-dd).tgz" -C /closet data media
docker compose -f docker-compose.prod.yml start
```

Copy the archive to another device. It contains your photos, so keep it private.

To restore, replace the file name with your backup. This **overwrites the current closet**. On a new laptop, do step 4 first so the volumes exist.

```powershell
docker compose -f docker-compose.prod.yml stop
docker run --rm -v "$HOME\closet-backups:/backup:ro" alpine tar tzf /backup/closet-2027-01-31.tgz
docker run --rm -v closetai-prod_closet-data:/closet/data -v closetai-prod_closet-media:/closet/media -v "$HOME\closet-backups:/backup:ro" alpine sh -c "rm -rf /closet/data/* /closet/media/* && tar xzf /backup/closet-2027-01-31.tgz -C /closet"
docker compose -f docker-compose.prod.yml start
```

The first `docker run` only lists the archive. If it fails, stop there, because the next command deletes the current data before it restores.
