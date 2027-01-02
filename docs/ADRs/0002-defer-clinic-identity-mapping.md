# ADR 0002: Defer clinic identity mapping

- **Status:** Accepted
- **Date:** 2026-12-23

## Context

The portal uses the authentication provider and its organization ID to scope patient records, orders, and scans. The only supported provider today is Clerk. A clinic should be able to retain access to its records if its Clerk organization changes, and it may eventually need to use multiple organizations or switch providers.

## Decision

Keep using the Clerk organization as the clinic identity until a clinic needs to change its organization, use multiple organizations, or move to another identity provider.

## Consequences

The portal currently treats a different Clerk organization as a different clinic. Before supporting a change of organization or provider for an existing clinic, plan how to preserve access to its patient records, orders, and scans.

## Alternatives considered

Give each clinic a stable Portal-owned ID and map one or more provider organizations to it. That would let multiple Clerk organizations represent the same clinic and preserve clinic identity across provider changes. It would also add a mapping to manage and require a migration for existing data. There is no immediate need for either workflow.
