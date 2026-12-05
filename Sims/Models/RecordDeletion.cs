namespace Sims.Models;

public sealed record RecordDeletion(string Type, string Label, string Id, string Action, string? CancelUrl, string Requirement);
