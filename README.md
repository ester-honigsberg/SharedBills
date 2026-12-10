# SharedBills – Shared Utility Bills Calculator

A full-stack app for calculating and splitting electricity and water bills between co-owners of a property (or between a landlord and tenants), with emailed summary reports and an optional AI assistant.

## Features
- Per-partner calculation based on tariffs, days of consumption and VAT, including proportional splitting of the shared water difference.
- Meter reading validation: overlapping periods, readings lower than the previous one, and meter replacement.
- Summary reports by email (a separate email per meter type) using the **Outbox pattern**: the app works fully offline and queued emails are sent once a connection is available.
- **AI Agent** that answers questions about readings and calculations, flags consumption anomalies and prepares calculations for approval.
- Hebrew (RTL) UI with a bundled font, so it works without internet access.

## Tech stack
- **Frontend:** React 19, TypeScript, Vite, custom hooks
- **Backend:** .NET, Entity Framework Core, SQLite, MailKit, background service
- **AI:** Claude Messages API (tool use)
- **Tests:** unit tests for calculations, reading validation, anomaly detection and the agent loop (with a fake model client)

## Project structure
```
backend/    .NET API (SharedBills.Api) and tests (SharedBills.Tests)
frontend/   React app
```
Each folder has its own `README.md` with more detail.

## Getting started
**Backend**
```bash
cd backend/SharedBills.Api
dotnet ef database update
dotnet run
```
Create a migration after changing the data model: `dotnet ef migrations add <Name>`.

**Frontend**
```bash
cd frontend
npm install
npm run dev
```
The API address is set with `VITE_API_URL` (see `.env.example`).

**Tests**
```bash
cd backend
dotnet test
```

## Local configuration (not committed)
Create `backend/SharedBills.Api/appsettings.Local.json` (see `appsettings.Local.example.json`):
- `Email` – SMTP settings used to send reports.
- `Agent:ApiKey` – API key for the AI assistant (or the `ANTHROPIC_API_KEY` environment variable).

Without a key the assistant is shown as not configured and the rest of the app works as usual.

## AI Agent – design decisions
- Manual tool-use loop with a maximum number of rounds and truncation of oversized tool results.
- **Human-in-the-loop:** actions that change data (saving a calculation) require explicit user approval, enforced in code rather than only in the prompt.
- Money amounts are computed in deterministic code, never by the model; anomaly detection is rule-based.
- Tool results are treated as data, not instructions (prompt-injection awareness).
- Partner email addresses are never sent to the model.
- Failures (network, invalid key, rate limits) are mapped to clear user-facing messages, and the agent is optional: the rest of the app does not depend on it.

## Security
Access is protected by a password (PBKDF2 hash, lockout after failed attempts, reset by email code when online or via a local config flag when offline). Intended for local use; do not expose the server to a network without HTTPS.
