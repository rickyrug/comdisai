using ComdisAI.Models;

namespace ComdisAI.ViewModels.Statuses;

public sealed class StatusesIndexViewModel
{
    public IReadOnlyList<Status> Statuses { get; set; } = [];
    public IReadOnlyDictionary<string, string> UserNames { get; set; } = new Dictionary<string, string>();
}
