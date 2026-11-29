using ComdisAI.Models;

namespace ComdisAI.ViewModels.Customers;

public sealed class CustomersIndexViewModel
{
    public IReadOnlyList<Customer> Customers { get; set; } = [];
    public IReadOnlyDictionary<string, string> UserNames { get; set; } = new Dictionary<string, string>();
}
