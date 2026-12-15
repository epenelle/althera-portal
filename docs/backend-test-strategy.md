# Backend test strategy

The backend runs on the Azure Functions v4 isolated worker. We use fast tests for application behavior and a small suite against a locally running Functions host for the HTTP contract.

| Test layer | What it covers |
| --- | --- |
| Portal tests | Configuration validation and application behavior that can run without a Functions host. |
| In-process API tests | Request validation, error responses, and patient and order flows through real handlers and application services. ASP.NET Core TestServer maps the routes explicitly and uses test doubles for external services. |
| Functions host tests | Core Tools starts a clean publish of the real app. HTTP requests exercise trigger routes and methods, host startup, production service registration, and JSON responses. The suite creates and reads a patient through MongoDB and verifies that the upload endpoint rejects missing and expired tokens and issues a URL that accepts an upload to Azurite. |

The host suite uses the real Clerk token validator with an ephemeral signing key and a loopback JWKS endpoint. Development auth bypass is disabled. The fixture generates a separate MongoDB database and blob container for each run, removes them after the tests, and stops the host and JWKS server. The script starts Azurite with temporary storage and removes the publish directory and emulator data on exit. The suite uses synthetic data and needs no Azure, Atlas, or Clerk credentials.

Keep validation permutations and business rules in the fast suites. Add host tests for behavior that depends on trigger metadata, host configuration, or an external-service boundary. Order creation uses a MongoDB transaction and remains in the fast suite until a host test needs a replica set. A local host cannot verify deployed Azure configuration or managed identity. Verify those separately with smoke tests against a deployed test environment when needed.

## Run locally

Use the .NET SDK from `global.json`. Run the standard repository checks from the root:

```bash
bash scripts/check.sh
```

For the Functions host suite, install Azure Functions Core Tools 4.17.0 and Azurite 3.38.0 on your PATH. These are the versions used in CI. The test script needs the default Azurite ports 10000–10002 available, and MongoDB must listen on loopback port 27017. From the repository root:

```bash
docker compose -p functions-host-tests up -d mongodb
bash scripts/test-functions-host.sh
docker compose -p functions-host-tests down --volumes
```

The last command removes the test project's MongoDB volume. If you already have a local MongoDB running on port 27017, run only the test script. It uses a separate database.

GitHub Actions runs both backend jobs on pushes and pull requests. The fast job builds the solution and runs the tests outside the `FunctionsHost` category. The host job starts MongoDB and runs the same test script as above, then removes the CI containers and volume even if the tests fail.
