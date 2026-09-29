# Kanban Board .NET Upskill Lab

This .NET + React clone mirrors the TypeScript Kanban project while teaching the same concepts in C#:

- Lexicographic rank strings for drag/drop persistence.
- Board membership checks in API handlers.
- Invite tokens hashed at rest.
- Activity logging coupled to card mutations.

## Fast Track

Inferred commands only:

- API: `dotnet run --project server/KanbanBoard.Api.csproj`
- Client: `npm run dev` from `client`

## Files To Read

1. [Program.cs](../server/Program.cs) - compact ASP.NET Core API with domain records and rank helper.
2. [App.tsx](../client/src/App.tsx) - nested React board state and drag/drop.

## Interview Prep

Explain why integer positions are fragile for drag/drop and how `Rank.Between` avoids rewriting every card. A senior answer also mentions rank compaction, concurrent moves, and audit history.

## Risk Register

| Risk | Evidence | Fix |
| --- | --- | --- |
| In-memory data | [Program.cs](../server/Program.cs) | Replace with EF Core/Postgres |
| Invite delivery is mocked | [Program.cs](../server/Program.cs) | Add email outbox |
| Drag/drop client is local only | [App.tsx](../client/src/App.tsx) | Reconcile with server ranks |

## Verification Notes

Created as a scaffold. No installs, builds, or tests were run.
