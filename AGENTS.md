# Agent instructions

This file applies to the entire repository. Before changing a subproject, also read its configuration files and any more specific `AGENTS.md` instructions, if present.

## Repository map

- `app/clinic-client/`: Next.js 16, React 19, and TypeScript frontend.
- `app/backend/azure-functions/`: HTTP endpoints and Azure Functions v4 host configuration, targeting .NET 10.
- `app/backend/Portal/`: domain models, DTOs, services, and access to MongoDB and Azure Blob Storage. The solution file is `althera-portal.slnx`.
- `app/backend/PortalTests/`: tests for host-independent Portal behavior.
- `.github/workflows/`: API deployment.

## Working practices

- Follow the repository's [work-conventions skill](.agents/skills/work-conventions/SKILL.md) for branch, worktree, commit, and PR title conventions.
- Keep changes focused and consistent with nearby files. Avoid unrelated refactors and dependency updates.
- Keep the API host replaceable: put shared application, domain, authentication, configuration validation, and infrastructure integration logic in `Portal`, without Azure Functions dependencies. Add code to `azure-functions` only when it is specific to Azure Functions, such as triggers, HTTP endpoint mapping, and host configuration.
- When a change spans the frontend and API, check the routes, HTTP methods, DTOs, and JSON serialization together.
- Enforce access control on the server. Clerk in the frontend does not, by itself, protect an HTTP function. Check authorization explicitly for affected routes.
- Treat patient and order data as sensitive: do not put real values in logs, examples, screenshots, or tests. Never commit keys, tokens, or connection strings.
- The project is not in production yet. Breaking changes are acceptable when they simplify the implementation; update all affected callers and contracts in the same change.
- Change infrastructure, secrets, deployment workflows, or remote data only when required by the task. Report any required configuration changes.
- When all requirements are satisfied, open a pull request with concise description of what changes. Focus explaination on rationale, design decisions, trade-offs and impact of changes.

## Verification

Run the checks relevant to the changed files, then report the commands actually run and their results.

Run `bash scripts/check.sh` from the repository root to build and test the .NET solution and run the frontend type check, lint check, and production build. For new or corrected logic, add a useful test when the infrastructure allows it and describe any necessary manual verification. If a check requires unavailable services or environment variables, state exactly what prevented it instead of claiming full validation.

## Handoff

Summarize the files changed, why they changed, the checks performed, and any remaining limitations. Do not claim to have run a check that was not run.
