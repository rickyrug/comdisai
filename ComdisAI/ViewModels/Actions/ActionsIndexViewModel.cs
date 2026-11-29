using ActionModel = ComdisAI.Models.Actions;

namespace ComdisAI.ViewModels.Actions;

public sealed class ActionsIndexViewModel
{
    public IReadOnlyList<ActionModel> Actions { get; set; } = [];
    public IReadOnlyDictionary<string, string> UserNames { get; set; } = new Dictionary<string, string>();
}
