# ADR 0001: Keep Portal independent of the API host

- **Status:** Accepted
- **Date:** 2026-12-14

## Context

Azure Functions currently hosts the API, but it is an implementation detail. Application behavior should remain reusable if the API moves to a different host, such as an ASP.NET Core web application.

## Decision

Keep domain and application behavior, authentication and its configuration validation, and infrastructure integrations in the host-independent Portal project. Portal must not depend on Azure Functions. Azure Functions owns its triggers, endpoint mapping, HTTP adaptation, and host-specific configuration and composition. Hosts must explicitly configure the shared services and enforce authorization on their endpoints. Test shared behavior in PortalTests without referencing the Functions project.

## Consequences

A replacement host can reuse Portal services and supply its own endpoint mappings and composition. Host adapters still need to map requests and responses, configure dependencies and authentication, and enforce access control; replacing the host is not automatic. Shared services may depend on host-neutral .NET abstractions and external service SDKs.

## Alternatives considered

Keeping shared behavior in Azure Functions would couple application logic and its tests to the current host, making a future host replacement more expensive.
