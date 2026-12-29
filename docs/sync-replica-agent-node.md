# Autonomos — Sync Replica & Agent Node Architecture

## 1. Why Agentic Logic Moves from the Cloud Server to a Sync Replica & Agent Node

In **Graphene Cloud**, file-change monitoring and bidirectional synchronization are **client-side only**:

- The **Graphene Cloud Server** stores and synchronizes encrypted files and routes encrypted messages, without executing local file watchers or agentic logic on server-side files.
- If an AI agent modified files directly on the server's filesystem, those changes would bypass client-side file monitoring and would **not** propagate to connected user devices.

To solve this cleanly — while simultaneously adding **geographic disaster redundancy** — the agentic runtime moves out of the Cloud Server and onto a dedicated **Sync Replica & Agent Node** (built on the Graphene desktop sync client + AgentBridge):

```text
Graphene Cloud Server (Pure Sync & Routing)  <--->  Sync Replica & Agent Node (Graphene Sync Client + AgentBridge + Autonomos)
```

---

## 2. Responsibilities of Each Node

### A. Graphene Cloud Server *(Pure Sync & Routing — No Agentic Logic)*
- Remains a completely normal, lean Graphene Cloud Server with zero agentic functions.
- Handles encrypted file synchronization across all user devices and the Sync Replica & Agent Node.
- Runs `RouterServer` for zero-trust `EncryptedMessaging` (and encrypted relay/tunneling when the node sits behind an on-premises firewall/NAT).
- Runs **zero** LLM loops, **zero** `AIOrchestrator` tools, and **zero** connector credentials.

### B. Sync Replica & Agent Node *(Always-On Graphene Sync Client + AgentBridge + Autonomos)*
- A dedicated, always-on client machine hosted in a **different geographic location** from the Cloud Server (e.g., the company's office or a second datacenter).
- Runs the **Graphene desktop sync client** paired with **AgentBridge** and the full **Autonomos** engine (`Autonomos.Core`, Connectors, Durable Event Queue, Stateless Workers, and `AIOrchestrator`).
- **Continuous Bidirectional File Sync:**
  - Whenever any user adds or edits a file via Graphene Cloud (desktop client or Web Explorer), the Graphene Sync Client automatically pulls the update onto the Sync Replica & Agent Node.
  - Whenever an Autonomo creates or modifies a document/spreadsheet on the Sync Replica & Agent Node (using `FileTool`, `WordTool`, `SpreadsheetTool`, etc.), the Graphene Sync Client detects the local change and synchronizes it back to the Cloud Server — and out to every connected user device.
- **Zero-RAM Sleep / Wake Execution:** Idle Autonomos still rest on disk at `0 MB` RAM; only lightweight listeners, the durable event queue, and the worker pool stay active 24/7 inside the node.
- **Geographic Disaster Redundancy:** Because the Sync Replica & Agent Node continuously maintains a live synchronized copy of the workspace in another geographic location, company data survives catastrophic failures (e.g., fire or earthquake) at the primary Cloud Server location.

---

## 3. Architecture Diagram

```mermaid
flowchart LR
  subgraph ext["External Systems (Two-Way)"]
    pm["PM Tools (ClickUp, Jira, Team To Do)"]
    biz["CRMs / ERPs / Email"]
    iot["Devices & Factory Machines"]
  end

  subgraph cloud["Graphene Cloud Server (Pure Sync & Routing — No Agentic Logic)"]
    sync["Encrypted File Sync Server"]
    router["RouterServer (Encrypted Messaging & Relay)"]
  end

  subgraph node["Sync Replica & Agent Node (Graphene Sync Client + AgentBridge + Autonomos)"]
    client["Graphene Sync Client (Local Replica & File Watcher)"]
    gate["Auth & Transport Gate"]
    queue[("Durable Event Queue")]
    state[("Encrypted Storage: Config + Memory + Activity Log")]
    worker["Stateless Autonomo Worker"]
    runtime["IAgentRuntime (AIOrchestrator + Scoped Tools)"]
  end

  subgraph usr["User Devices & Channels (Two-Way)"]
    web["Web UI (HTTPS + SSE)"]
    ab["User Desktop / TUI (AgentBridge)"]
    tg["Telegram Bot"]
  end

  llm["LLM Provider (Local or Cloud)"]

  sync <-->|"Continuous Bidirectional File Sync (Geo-Redundancy)"| client
  client <-->|"Read / Write Synced Workspace Files"| runtime
  client -->|"Synced File-Change Events"| queue

  ext -->|"Webhooks (Direct or via RouterServer) / Cursor Polls"| queue
  usr <-->|"Commands & Notifications"| router
  router <-->|"Encrypted Messaging"| gate
  gate --> queue
  queue --> worker
  state <--> worker
  worker -->|"Instruction + Memory + Chat + Events"| runtime
  runtime <--> llm
  runtime -->|"Outbound Tool Calls (API / Router)"| ext
  runtime -->|"Notify / Report (IUserNotifier)"| usr
```

---

## 4. End-to-End Flow Example

1. **File change or owner command arrives:**
   - A manager drops `Q1_Budget.xlsx` into their Graphene Cloud folder, or sends a command via **AgentBridge**, **Web UI**, or **Telegram**.
   - The Cloud Server syncs `Q1_Budget.xlsx` to the **Sync Replica & Agent Node** (and routes commands over `RouterServer`).
2. **Event ingestion and single-turn execution:**
   - External SaaS events (ClickUp webhooks, Email polls, IoT telemetry), synced local file-change events, scheduled wakeups, and owner replies all enter the **Durable Event Queue** on the Sync Replica & Agent Node.
   - A stateless worker wakes the target Autonomo, loads its `Instruction`, rolling `AutonomoMemory`, and recent owner `ChatMessage`s, and runs one turn via `IAgentRuntime` (`AIOrchestrator`).
3. **Actions and file edits propagate automatically:**
   - If the Autonomo writes a report or edits a spreadsheet locally, the **Graphene Sync Client** detects the disk edit and automatically syncs it back to the **Graphene Cloud Server** and out to all user devices.
   - External API actions execute via scoped connector tools (`ClickUpTool`, `OdooTool`, `EMailTool`), and owner updates go out via `IUserNotifier` (Web SSE, AgentBridge, Telegram).

---

## 5. Key Benefits & Deployment Notes

- **Untouched Cloud Server:** The Graphene Cloud Server stays lean, auditable, and strictly dedicated to encrypted sync and routing.
- **Out-of-the-Box Tool Compatibility:** Existing `AIOrchestrator` file tools (`FileTool`, `WordTool`, `SpreadsheetTool`, `AllToMarkdown`) operate directly on the local synced workspace without custom server-side sync hooks.
- **Built-In Disaster Recovery:** Hosting the Sync Replica & Agent Node in a separate physical location automatically provides continuous off-site backup.
- **NAT / Firewall Friendly:** When the Sync Replica & Agent Node runs on-premises without a public IP, cursor-based pollers and `RouterServer` work with zero open inbound ports, and external webhooks (ClickUp, Telegram) can be forwarded through the Cloud Server's `RouterServer` relay to `IWebhookRouter`.
