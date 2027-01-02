# ADR 0003: Defer a second deployed environment

- **Status:** Accepted
- **Date:** 2026-12-23

## Context

The API deploys to one Azure environment, which has no customers today. A second environment would add infrastructure cost and maintenance. The [backend test strategy](../backend-test-strategy.md) already exercises the Functions host, MongoDB, and Blob Storage locally using synthetic data.

## Decision

Use the existing Azure environment during pre-customer development. The immediate release improvement is to make the existing backend checks a prerequisite for deploying the commit under test. Revisit a separate deployed test environment and a pre-release smoke test when planning customer onboarding, or sooner if deployed configuration needs validation outside the current environment.

## Consequences

The local host tests cover HTTP behavior and service integration. Verifying deployed Azure configuration requires access to the existing Azure environment. [Issue #80](https://github.com/epenelle/althera-portal/issues/80) tracks defining infrastructure in the repository and can support provisioning a separate test environment when it is needed.

## Alternatives considered

Provision a second Azure environment now and verify releases there before promotion. That would exercise deployed configuration in isolation, with recurring cost and maintenance ahead of a customer-facing release.
