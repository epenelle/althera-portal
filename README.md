# Quick start

Install the .NET 10 SDK, Azure Functions Core Tools v4, and Node.js 20 or later. Configure local credentials for Clerk, MongoDB, and Azure Blob Storage before starting the app. Keep local settings and secrets out of version control.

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
