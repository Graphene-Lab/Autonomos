# Autonomos

**Always-on, 24/7 autonomous AI agents running on the cloud.**

An **Autonomo** is not a one-shot chat prompt — it is a persistent, event-driven AI worker that takes ownership of an ongoing role. Give it instructions, connect the tools and channels it operates in, and it works continuously on your behalf: listening to events, talking with people or external systems over hours, days, or weeks, making bounded decisions, and reporting back to you when a result is ready or your judgment is needed.

---

## What You Can Run as an Autonomo

- **Continuous Office Roles** — Automate ongoing operational responsibilities such as **team management**, project follow-ups, HR candidate screening, customer onboarding, or back-office triage.
- **Multi-Day Outreach & Negotiation (Business & Personal)** — An Autonomo acts as your live representative with the outside world across asynchronous conversations:
  - *Business:* Contacting 10 suppliers to request quotes, answering clarifying questions as replies trickle in, comparing terms, and bringing you the best options to approve.
  - *Personal:* Finding a house or apartment to rent — reaching out to owners, verifying your requirements across multi-day message threads, filtering mismatches, and reporting back when a deal is ready to finalize.
- **Machine & Equipment Supervision** — Connect factory machines, IoT controllers, or internal telemetry channels so an Autonomo monitors live machine events, coordinates diagnostics or maintenance tasks with staff, and escalates anomalies immediately.

---

## Sovereign & Zero-Trust by Design

Autonomos is an **independent, self-hostable agent server** executing turns through **`AIOrchestrator` (`AgentHarness`)**, with optional native integration into **Graphene Cloud** (`RouterServer` / `EncryptedMessaging` / `SecureStorage`) and **AgentBridge**:

- **Deploy anywhere:** Run standalone on your own server/VPS/on-prem infrastructure, or integrate natively with **Graphene Cloud**.
- **Flexible enterprise & sovereign auth:** Plug directly into your organization's existing IAM / SSO (**Keycloak**, OIDC), or sign in with a zero-account **Graphene Cloud** cryptographic identity.
- **Secrets never enter LLM prompts:** Connector credentials and signing keys live encrypted at rest behind a pluggable storage port and are injected strictly at the C# tool boundary — never exposed in chat transcripts or model context.

---

## How It Works

![How an Autonomo Works](docs/how-it-works.svg)

1. **Sign In**
   Open the Autonomos web interface (or connect directly from desktop **AgentBridge**). Authenticate with your **Graphene Cloud** identity or your organization's **Keycloak / OIDC SSO**.
2. **Connect External Apps & Machines (Two-Way Connectors)**
   Enable integrations with one click (OAuth or token) — project management tools (**ClickUp**, **Jira**, **Team To Do**), CRMs, ERPs (**Odoo**), email, or custom machine channels. Connectors are **two-way**: the Autonomo both receives live events from them and acts back on them through scoped tools.
3. **Connect Your User Channels (Two-Way Delivery & Feedback)**
   Link the channels where your Autonomo should reach you — **Web UI (`GiraffeAI`)**, desktop **AgentBridge / TUI**, or **Telegram**. Each Autonomo gets its own dedicated conversation thread: notifications arrive there, and anything you reply back enters the Autonomo as a new command event.
4. **Describe the Role & Start**
   Write what the Autonomo is responsible for in plain language. Webhook subscriptions, signing secrets, polling fallbacks, and schedules are configured automatically behind the scenes.

---

## Example: The Team Manager Autonomo

1. **Setup:** A manager creates a *Team Manager* Autonomo, connects **ClickUp** (or Jira / Team To Do), and links **Telegram** and desktop **AgentBridge** as user channels.
2. **Project Creation & Assignment:** In the *Team Manager* chat thread, the manager writes: *"Create the Q1 Launch project and assign the backend, QA, and billing tasks across Anna and Marco."* The Autonomo creates the project structure and assigns the tasks via the PM API.
3. **Autonomous Monitoring & Issue Resolution:**
   - The Autonomo subscribes to PM events (status transitions, new comments, approaching or missed deadlines).
   - When an employee hits an issue or leaves a question, the Autonomo communicates with them directly on the task to gather missing details or unblock routine problems — without interrupting the manager on every minor step.
4. **Reporting & Two-Way Feedback Loop:**
   - Once a deliverable is marked done, the Autonomo verifies completeness and reports to the manager: *"Anna finished Task #42 — summary below."*
   - If the manager isn't satisfied and replies *"Q4 figures are missing — send it back,"* that reply enters the Autonomo as an owner event. The Autonomo moves the task status back in ClickUp and informs the employee exactly what needs to be revised.

---

## Architecture

```mermaid
flowchart LR
  subgraph ext["External Connectors (Two-Way)"]
    pm["PM Tools (ClickUp, Jira, Team To Do)"]
    biz["CRMs / ERPs / Email"]
    iot["Devices & Factory Machines"]
  end

  subgraph srv["AutonomoServer (Standalone Cloud / On-Prem)"]
    gate["Auth and Transport Gate"]
    queue[("Durable Event Queue")]
    state[("Pluggable Storage: Config + Memory + Activity Log")]
    worker["Stateless Autonomo Worker"]
    runtime["IAgentRuntime (AIOrchestrator + Scoped Tools)"]
  end

  subgraph usr["User Channels (Two-Way)"]
    web["Web UI (HTTPS + SSE)"]
    ab["AgentBridge Desktop and TUI (RouterServer / SSE)"]
    tg["Telegram Bot"]
  end

  llm["LLM Provider (Local or Cloud)"]

  ext -->|"Webhooks / Cursor Polls / Streams"| queue
  usr -->|"Commands & Feedback"| gate
  gate --> queue
  queue --> worker
  state <--> worker
  worker -->|"Instruction + Memory + Chat + Events"| runtime
  runtime <--> llm
  runtime -->|"Tool Actions (API / Router)"| ext
  runtime -->|"Notify / Report"| usr
```

### Deployment Modes

Because `Autonomos.Core` is host- and storage-agnostic (Hexagonal Ports & Adapters), the same core runs in two deployment modes:

1. **Standalone Server (Default):** Run `AutonomoServer` directly on any Linux/Windows/Docker host with HTTPS + Keycloak/OIDC auth, pluggable storage (SQLite, PostgreSQL, or `SecureStorage`), and any local or cloud LLM.
2. **Graphene Cloud Mode (*Optional — Sync Replica & Agent Node*):** When paired with **Graphene Cloud**, the Graphene Cloud Server stays a pure encrypted sync & routing server with no agentic logic, while Autonomos runs on a dedicated **Sync Replica & Agent Node** (Graphene Sync Client + AgentBridge) in a separate geographic location — giving both automatic bidirectional file sync and off-site disaster redundancy. See [docs/sync-replica-agent-node.md](docs/sync-replica-agent-node.md) for the full write-up and diagram.

### Core Design Principles

- **Zero-RAM Sleep / Wake Execution:** Idle Autonomos are not kept as running OS processes or containers. Only lightweight webhook receivers and timer/poller schedulers stay active 24/7; idle Autonomos rest on disk at `0 MB` RAM. When an event arrives, it is persisted immediately to a **Durable Event Queue** (`HTTP 200` fast ack), and a stateless worker hydrates that Autonomo into memory for the duration of a single turn.
- **Unified Trigger Stream (Push + Cursor Poll + Timers):** Native webhooks, C# cursor-based diff pollers (which check external APIs deterministically and wake the LLM *only* when data actually changed), scheduled timers (for silence/overdue checks and periodic digests), and owner replies all enter the same `AutonomoEvent` pipeline.
- **Two-Way Channels & Authority Isolation:** Both External Connectors and User Channels pair an inbound event producer with outbound capabilities, separated by an explicit trust boundary (`TrustRole.Owner` vs. `TrustRole.External`) so untrusted external comments or emails can never spoof owner instructions.
- **Stateless `IAgentRuntime` with Per-Turn Isolation:** `AutonomoServer` drives `AIOrchestrator` (`AgentHarness`) behind a decoupled `IAgentRuntime` interface (in-process by default, extractable to a standalone microservice when needed). Each turn receives an isolated execution context (scoped tools, per-request connector credentials, and model configuration) with zero cross-tenant static state.
- **Rolling History Cushion & Unified Activity Store:** Every chat message, raw event, and completed turn outcome is archived once in a unified chronological `IActivityStore`. Instead of sending unbounded history on every turn, the host maintains a compact **25-turn cushion** (`AutonomoMemory`): once 25 turns accumulate, the oldest 20 are folded into a rolling summary (preserving `(#eventId)` references) while the newest 5 stay verbatim, paired with an on-demand `get_event(id)` lookup tool.
- **Loop & Burst Guardrails:** Events for the same `autonomoId` are serialized (with micro-batching when bursts arrive simultaneously), self-authored connector events are filtered out to prevent echo loops, and per-Autonomo hourly rate limits act as a circuit breaker.
- **Swappable Auth & Transport Boundary:** A single Stage-1 authentication gate verifies either **Keycloak / OIDC** Bearer JWTs (`HTTPS` + `SSE`) or **Graphene Cloud** cryptographic sessions (`RouterServer` + `EncryptedMessaging`), passing one verified `OwnerId` into the core `IAutonomoService`.
