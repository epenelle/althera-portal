# Quick start

Install the .NET 10 SDK, Azure Functions Core Tools v4, Node.js 20 or later, and Docker with Compose. Configure local credentials for Clerk and Azure Blob Storage before starting the app. Keep local settings and secrets out of version control.

From the repository root, start the local MongoDB instance:

```bash
docker compose up -d mongodb
```

In `app/backend/azure-functions/local.settings.json`, set these entries inside `Values` (preserving the other local settings). Also replace the sample `Clerk__JwksUrl` with the JWKS URL for your Clerk instance (`https://<your-clerk-domain>/.well-known/jwks.json`); the sample value is only a placeholder and must not be used as-is. Configure your Azure Blob Storage connection string and container name there as well.

```json
"MongoDB__ConnectionString": "mongodb://localhost:27017",
"MongoDB__DatabaseName": "althera_local",
"MongoDB__PatientsCollection": "patients",
"MongoDB__OrdersCollection": "orders"
```

MongoDB creates the database and collections on first use. Data persists in the Docker volume `mongodb_data` across container restarts. Stop the container with `docker compose stop mongodb`. The local database starts empty and does not use Atlas data.

From the repository root, start the API:

```bash
cd app/backend/azure-functions
func start
```

In another terminal, start the frontend:

```bash
cd app/clinic-client
npm ci
npm run dev
```

The frontend runs at http://localhost:3000. Set `NEXT_PUBLIC_API_BASE_URL` to the local API base URL, including `/api`.

To run the build and static checks from the repository root:

```bash
bash scripts/check.sh
```
