# Kanban Board .NET Upskill Lab

This is the ASP.NET Core + React twin of [elirc/newcodex3-17-kanban-board](https://github.com/elirc/newcodex3-17-kanban-board). It is much smaller than the TypeScript version: the whole API is one file, [Program.cs](../server/Program.cs) (115 lines), with in-memory collections instead of a database. Use it to practise minimal APIs, records, and the same rank algorithm in C#.

## Before You Start

- [KanbanBoard.Api.csproj](../server/KanbanBoard.Api.csproj) targets `net8.0` with no package references, so `dotnet run --project server/KanbanBoard.Api.csproj` should work on a machine with the .NET 8 SDK. Not verified here.
- All state lives in local variables built at startup ([Program.cs](../server/Program.cs#L7-L19)); it resets on restart. No CORS is configured, and the client never calls the API anyway.
- The client's [tsconfig.json](../client/tsconfig.json) extends `../../../tsconfig.base.json`, which exists only in the parent monorepo [elirc/newcodex3](https://github.com/elirc/newcodex3).
- There are no tests. Every exercise below is checkable by reading or `grep`.

## What Exists vs The TypeScript Twin

| Capability | TS twin | This repo |
| --- | --- | --- |
| Load board (members only, 404 otherwise) | yes | yes, [Program.cs](../server/Program.cs#L23-L28) |
| Create card with end-of-list rank | yes | yes, [Program.cs](../server/Program.cs#L30-L41) |
| Move card between neighbours | yes, transactional | yes, but not atomic (see findings), [Program.cs](../server/Program.cs#L43-L59) |
| Update labels/assignees/due date | yes | **no** |
| Create invitation (owner only, hashed token, 7 days) | yes | yes, [Program.cs](../server/Program.cs#L61-L70) |
| Accept invitation | yes | **no** |
| Activity log | per card, in DB | one in-memory list on the board |
| Identity | `x-user-id` header, default `demo-user` | `x-user-id` header, default `u1` (the owner) |

Routes are `/api/boards/{boardId}`, `/api/cards`, `/api/cards/move`, and `/api/invitations`. Note the card routes are not under `/api/boards` as they are in the TS twin.

## Files To Read

1. [Program.cs](../server/Program.cs#L7-L19) - seed state: 2 users, 1 board, 3 lists, 2 cards.
2. [Program.cs](../server/Program.cs#L43-L59) - card move.
3. [Program.cs](../server/Program.cs#L97-L115) - `Rank.Between`, a line-for-line port of the TS `rankBetween`.
4. [Program.cs](../server/Program.cs#L76-L95) - domain records.
5. [App.tsx](../client/src/App.tsx) - local-only drag/drop mock.

## Findings From Reading The Code

Items marked *verify* are reasoned from framework behaviour and need a running API to prove.

1. **Move is not atomic.** [Program.cs](../server/Program.cs#L51) removes the card from its source list before computing the new rank on line 54. If `Rank.Between` throws (neighbours passed in the wrong order), the request fails and the card is gone from the board. The TS twin does everything inside a transaction.
2. **Unknown neighbours are ignored.** Lines 52-53 turn an unknown `BeforeCardId`/`AfterCardId` into `null`, so the card silently goes to an end of the list. The TS twin returns 409.
3. **`Results.Forbid()` without authentication.** No `AddAuthentication` call exists, and `Forbid` asks the authentication service to issue the challenge. Expect a 500 instead of 403 for non-members and non-owners. *verify*
4. **Board response leaks secrets.** `GET /api/boards/{id}` returns the whole `Board` record, including `Invitations` (with `TokenHash`) and the full `Activity` list.
5. **Shared mutable state.** `List<T>` fields are mutated by concurrent requests with no lock. Fine for a demo, a data race under load.
6. **Hash format differs across stacks.** `Convert.ToHexString` produces uppercase hex; the TS twin's `digest("hex")` is lowercase. The token is base64 with `+`/`/` replaced but `=` padding kept (44 characters), while the TS twin uses unpadded base64url. The two stacks could not verify each other's tokens without normalising.
7. **Client/server seed drift.** The server assigns card `c2` to `u2` (Sam) and `c1` to nobody; the client mock shows `c1` assigned to Sam and `c2` to Maya, a user the server does not have.

## Exercises

1. **List the routes.** Goal: write the HTTP surface from memory, then check it.
   **Check:** `grep -n "app.Map" server/Program.cs` prints 5 lines (health plus 4 API routes). Compare with the table above and name the two TS flows that are missing.

2. **Default identity.** Goal: explain who you are when you send no headers.
   **Check:** `grep -c '?? "u1"' server/Program.cs` prints `4`, one per API route. `u1` is the seeded `Owner` (line 13), so a header-less request can invite people.

3. **Port check.** Goal: confirm `Rank.Between` matches the TS algorithm.
   **Check:** put [Program.cs](../server/Program.cs#L100-L113) beside the twin's `rank.ts`. Both throw when `before >= after` (ordinal), pick `(low + high) / 2` with integer division, and append `before[position]` or the min char. So the seed ranks are the same: lists `U`, `j`, `r`, both cards `U`.

4. **Break the move.** Goal: describe a request that loses a card.
   **Check:** send `AfterCardId` = a card with a **higher** rank than `BeforeCardId` in the target list. Line 54 calls `Rank.Between(after.Rank, before.Rank)`, which throws, but line 51 has already removed the card. Write the fix as a reordering of lines 51-55 (do not edit source in this lab).

5. **Status code audit.** Goal: list what a non-member gets from each route.
   **Check:** `grep -n "Forbid" server/Program.cs` prints lines 33, 46, 65. `GET /api/boards/{id}` instead returns `NotFound` (line 26). Explain why returning 404 for reads is a deliberate choice, and what finding 3 means for the other three.

6. **UI parity.** Goal: compare the client mock with the TS twin's.
   **Check:** [App.tsx](../client/src/App.tsx#L21-L25) has the same same-list drop bug as the TS twin: the `dragged.listId` branch returns first, so dropping a card on its own list removes it. The Invite button (line 32) has no handler.

## C#/.NET Concepts To Practice

- **Top-level statements and minimal APIs:** routes are lambdas whose parameters are bound from route, body (`CreateCardRequest`), and services (`HttpRequest`).
- **Positional records with extra members:** `BoardList` and `Board` are records whose `List<T>` properties are mutable even though the record is "immutable". `card with { Rank = ... }` (line 54) creates a copy, which is why the old card must be removed first.
- **Collection expressions:** `[]`, `["research"]`, and `board.Lists.AddRange([...])`.
- **Index from end:** `Alphabet[^1]` (line 108) is the last character.
- **`string.CompareOrdinal`:** used for both the guard and the sort (line 56), so ordering never depends on culture. Compare with the database-collation risk in the TS twin.

## Interview Prep

- Why are integer positions fragile for drag/drop, and how does `Rank.Between` avoid rewriting every card? Senior answer: compaction, concurrent moves, audit history.
- What is the difference between returning `Results.NotFound()` and `Results.Forbid()` to a non-member?
- When is it acceptable to keep state in memory in a web API, and what breaks first?

## Contribution Practice

1. Compute the rank before removing the card, and reject unknown neighbour ids.
2. Return a DTO from `GET /api/boards/{id}` without invitations.
3. Add the missing accept-invitation endpoint, comparing hashes the same way the create endpoint computes them.
4. Add `Rank.Between` unit tests (pure static method).

## Risk Register

| Risk | Evidence | Fix |
| --- | --- | --- |
| Card lost on failed move | [Program.cs](../server/Program.cs#L51-L54) | Validate and compute rank before mutating |
| Token hashes exposed | [Program.cs](../server/Program.cs#L27) returns `board` | DTO without invitations |
| `Forbid` without auth scheme | [Program.cs](../server/Program.cs#L33) | `Results.StatusCode(403)` or real auth |
| In-memory, unsynchronised state | [Program.cs](../server/Program.cs#L7-L19) | EF Core/Postgres |
| Invite delivery mocked | [Program.cs](../server/Program.cs#L69) | Email outbox |

## Verification Notes

Re-verified on 2026-10-06 by reading every file in this repo. Grep checks above were executed. No `dotnet` or `npm` commands were run.
