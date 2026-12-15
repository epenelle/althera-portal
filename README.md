# Quick start

Install the .NET 10 SDK, Azure Functions Core Tools v4, Node.js 20 or later, and Docker with Compose. The Compose stack provides local MongoDB; start Azurite separately for local Blob Storage. Configure local credentials for Clerk before starting the app. Keep local settings and secrets out of version control.

From the repository root, start the local MongoDB instance:

```bash
docker compose up -d
```

Start Azurite separately; it is no longer part of Docker Compose. In `app/backend/azure-functions/local.settings.json`, set these entries inside `Values` (preserving the other local settings). If you use Clerk sign-in, also set `Clerk__JwksUrl` to the JWKS URL for your Clerk instance (`https://<your-clerk-domain>/.well-known/jwks.json`):

```json
"MongoDB__ConnectionString": "mongodb://localhost:27017",
"MongoDB__DatabaseName": "althera_local",
"MongoDB__PatientsCollection": "patients",
"MongoDB__OrdersCollection": "orders",
"BlobStorage__ConnectionString": "UseDevelopmentStorage=true",
"BlobStorage__ContainerName": "uploads"
```

MongoDB creates the database and collections on first use. MongoDB data persists in the Docker volume `mongodb_data` across container restarts. Stop the container with `docker compose stop`. The local database starts empty and does not use Atlas data. Use an Azure Blob Storage connection string and container name in deployed environments instead of `UseDevelopmentStorage=true`.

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
