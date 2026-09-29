using System.Security.Cryptography;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var users = new List<User>
{
    new("u1", "owner@example.com", "Owner"),
    new("u2", "sam@example.com", "Sam")
};
var board = new Board("b1", "Website Relaunch");
board.Members.Add(new BoardMember("u1", BoardRole.Owner));
board.Members.Add(new BoardMember("u2", BoardRole.Member));
var backlog = new BoardList("l1", "Backlog", Rank.Between(null, null));
var progress = new BoardList("l2", "In Progress", Rank.Between("U", null));
backlog.Cards.Add(new Card("c1", "Audit current IA", Rank.Between(null, null), ["research"], [], null));
progress.Cards.Add(new Card("c2", "Build design system tokens", Rank.Between(null, null), ["frontend"], ["u2"], DateOnly.Parse("2026-08-12")));
board.Lists.AddRange([backlog, progress, new BoardList("l3", "Done", Rank.Between("j", null))]);

app.MapGet("/health", () => new { ok = true, service = "kanban-board-net" });

app.MapGet("/api/boards/{boardId}", (string boardId, HttpRequest request) =>
{
    var userId = request.Headers["x-user-id"].FirstOrDefault() ?? "u1";
    if (board.Id != boardId || !board.Members.Any(member => member.UserId == userId)) return Results.NotFound();
    return Results.Ok(board);
});

app.MapPost("/api/cards", (CreateCardRequest input, HttpRequest request) =>
{
    var userId = request.Headers["x-user-id"].FirstOrDefault() ?? "u1";
    if (!board.Members.Any(member => member.UserId == userId)) return Results.Forbid();
    var list = board.Lists.SingleOrDefault(item => item.Id == input.ListId);
    if (list is null) return Results.NotFound();
    var rank = Rank.Between(list.Cards.LastOrDefault()?.Rank, null);
    var card = new Card(Guid.NewGuid().ToString("N"), input.Title, rank, input.Label is null ? [] : [input.Label], [], null);
    list.Cards.Add(card);
    board.Activity.Add(new Activity(card.Id, userId, "card.created", new { input.Title }));
    return Results.Created($"/api/cards/{card.Id}", card);
});

app.MapPost("/api/cards/move", (MoveCardRequest input, HttpRequest request) =>
{
    var userId = request.Headers["x-user-id"].FirstOrDefault() ?? "u1";
    if (!board.Members.Any(member => member.UserId == userId)) return Results.Forbid();
    var source = board.Lists.SingleOrDefault(list => list.Cards.Any(card => card.Id == input.CardId));
    var target = board.Lists.SingleOrDefault(list => list.Id == input.ToListId);
    var card = source?.Cards.SingleOrDefault(item => item.Id == input.CardId);
    if (source is null || target is null || card is null) return Results.NotFound();
    source.Cards.Remove(card);
    var before = input.BeforeCardId is null ? null : target.Cards.SingleOrDefault(item => item.Id == input.BeforeCardId);
    var after = input.AfterCardId is null ? null : target.Cards.SingleOrDefault(item => item.Id == input.AfterCardId);
    card = card with { Rank = Rank.Between(after?.Rank, before?.Rank) };
    target.Cards.Add(card);
    target.Cards.Sort((a, b) => string.CompareOrdinal(a.Rank, b.Rank));
    board.Activity.Add(new Activity(card.Id, userId, "card.moved", new { fromListId = source.Id, toListId = target.Id, card.Rank }));
    return Results.Ok(card);
});

app.MapPost("/api/invitations", (InviteRequest input, HttpRequest request) =>
{
    var userId = request.Headers["x-user-id"].FirstOrDefault() ?? "u1";
    var member = board.Members.SingleOrDefault(item => item.UserId == userId);
    if (member?.Role != BoardRole.Owner) return Results.Forbid();
    var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace("+", "-").Replace("/", "_");
    var invite = new Invitation(input.Email.ToLowerInvariant(), Hash(token), DateTimeOffset.UtcNow.AddDays(7));
    board.Invitations.Add(invite);
    return Results.Created("/api/invitations", new { invite, inviteUrl = $"/invites/{token}" });
});

app.Run();

static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

public enum BoardRole { Owner, Member }
public sealed record User(string Id, string Email, string Name);
public sealed record BoardMember(string UserId, BoardRole Role);
public sealed record Card(string Id, string Title, string Rank, List<string> Labels, List<string> AssigneeIds, DateOnly? DueDate);
public sealed record BoardList(string Id, string Title, string Rank)
{
    public List<Card> Cards { get; } = [];
}
public sealed record Activity(string CardId, string ActorId, string Action, object Metadata);
public sealed record Invitation(string Email, string TokenHash, DateTimeOffset ExpiresAt);
public sealed record Board(string Id, string Name)
{
    public List<BoardMember> Members { get; } = [];
    public List<BoardList> Lists { get; } = [];
    public List<Activity> Activity { get; } = [];
    public List<Invitation> Invitations { get; } = [];
}
public sealed record CreateCardRequest(string ListId, string Title, string? Label);
public sealed record MoveCardRequest(string CardId, string ToListId, string? BeforeCardId, string? AfterCardId);
public sealed record InviteRequest(string Email);

public static class Rank
{
    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    public static string Between(string? before, string? after)
    {
        if (before is not null && after is not null && string.CompareOrdinal(before, after) >= 0) throw new InvalidOperationException("before rank must be lower than after rank");
        var prefix = "";
        var position = 0;
        while (true)
        {
            var low = Index(before, position, Alphabet[0]);
            var high = Index(after, position, Alphabet[^1]);
            if (high - low > 1) return prefix + Alphabet[(low + high) / 2];
            prefix += before is not null && position < before.Length ? before[position] : Alphabet[0];
            position += 1;
        }
    }
    private static int Index(string? value, int position, char fallback) => Alphabet.IndexOf(value is not null && position < value.Length ? value[position] : fallback);
}
