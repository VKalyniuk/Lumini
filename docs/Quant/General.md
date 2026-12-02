# General notes on implementing the Quant application

*The owner's brief, written in Ukrainian and translated to English on 2026-10-20 so that every
agent reads it at the same token cost as the rest of the repository. The content is the owner's
and is treated as Decided.*

This document collects the general recommendations and wishes for how the project is built.

The project must fit organically into the structure of the Lumini projects and must be able to
use the whole Lumini infrastructure wherever it needs it: user and role management, the
organization structure, mailings and the rest.

## Application

A new application type is needed: Quant. Create a new organization under the Platform: Quant
Platform. At that organization's level create the application entity. In that organization
create a Quant Admin role that holds every permission of the Quant application. All those
permissions are also duplicated in the Platform Admin role.

## Architecture

For now two services are to be built, each in its own zone:

- **Quant** - a web project and a BFF, exactly like the Platform
- **Quant Compute** - an API service that encapsulates the backend logic, the design and the
  storage of models. Its architecture is the same as that of any other API service

## Development mechanics

Development runs in the same Spec Driven Development (SDD) mode as everything in Lumini. To
speed up decisions and answers, two agents are to be developed. Their prompts must be designed
well; look for suitable existing prompts whose parts can be reused. The spec archive folders
are to be separated: the current one is the platform's; Quant needs a folder of its own.

Everything that can run in parallel must run in parallel, to save time.

The main agent designs the specs and approves the PRs. Implementing the code and tracking the
PR merges are done by subagents. I want to speed up writing the Quant MVP as much as possible,
but never at the cost of quality. What we speed up is that most answers come from specialised
agents rather than from me.

### Product Owner (PO)

The main agent turns to the PO for every business, design and functionality question. The
agent must know the inheritance rules of the organization hierarchy. It must decide from the
generally accepted rules of how users behave in similar systems. The PO goes up the hierarchy
to the human (the CTO) only when a decision cannot be made unambiguously and no generally
known approach applies.

### Tech Lead (TL)

The main agent turns to the TL for every question of architecture, performance, code
organisation rules and the like. The TL answers from the knowledge gathered from the current
architecture of the Lumini projects. The current projects should cover almost every area of
architecture and technical design. When a question comes up that Lumini has not addressed yet
and the generally accepted solutions (in other projects on the internet) are ambiguous, the TL
asks up the hierarchy, to the human - the CTO.
