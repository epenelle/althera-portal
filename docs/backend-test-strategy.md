# Backend test strategy

The backend runs on the Azure Functions v4 isolated worker. We use fast tests for application behavior and a small suite against a locally running Functions host for the HTTP contract.

| Test layer | What it covers |
| --- | --- |
| Portal tests | Configuration validation and application behavior that can run without a Functions host. |
| In-process API tests | Request validation, error responses, and patient and order flows through real handlers and application services. ASP.NET Core TestServer maps the routes explicitly and uses test doubles for external services. |
| Functions host tests | Core Tools starts a clean publish of the real app. HTTP requests exercise trigger routes and methods, host startup, production service registration, and JSON responses. The suite creates and reads a patient, verifies that order creation commits orders with consecutive numbers in MongoDB, and checks that upload authorization issues a URL that accepts an upload to Azurite. |

The host suite uses the real Clerk token validator with an ephemeral signing key and a loopback JWKS endpoint. Development auth bypass is disabled. The fixture generates a separate MongoDB database and blob container for each run, removes them after the tests, and stops the host and JWKS server. The script starts Azurite with temporary storage and removes the publish directory and emulator data on exit. The suite uses synthetic data and needs no Azure, Atlas, or Clerk credentials.

Keep validation permutations and business rules in the fast suites. Add host tests for behavior that depends on trigger metadata, host configuration, or an external-service boundary. The host suite uses a single-node MongoDB replica set because the order repository assigns the order number and inserts the order in one transaction. A local host cannot verify deployed Azure configuration or managed identity. Verify those separately with smoke tests against a deployed test environment when needed.

## Run locally

Use the .NET SDK from `global.json`. Run the standard repository checks from the root:

```bash
bash scripts/check.sh
```

For the Functions host suite, install Azure Functions Core Tools 4.17.0 and Azurite 3.38.0 on your PATH. These are the versions used in CI. Free up the default Azurite ports 10000–10002 and MongoDB port 27017 before starting. From the repository root:

```bash
docker compose -p functions-host-tests -f docker-compose.yaml -f docker-compose.tests.yaml up -d --wait --wait-timeout 60 mongodb
bash scripts/test-functions-host.sh
docker compose -p functions-host-tests -f docker-compose.yaml -f docker-compose.tests.yaml down --volumes
```

The Compose override initializes replica set `rs0`. The startup command waits until MongoDB has a writable primary, and the last command removes the test project's MongoDB volume. If you already have a writable `rs0` replica set on loopback port 27017, run only the test script. It creates its own database.

GitHub Actions runs both backend jobs on pushes and pull requests. The fast job builds the solution and runs the tests outside the `FunctionsHost` category. The host job starts MongoDB and runs the same test script as above, then removes the CI containers and volume even if the tests fail.
