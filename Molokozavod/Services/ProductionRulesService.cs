using Molokozavod.Models;

namespace Molokozavod.Services;

public sealed class ProductionRulesService
{
    private static readonly Dictionary<string, string[]> AllowedRawProducts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Молоко цельное"] = ["Молоко пакетированное", "Снежок", "Топленое молоко"],
        ["Молоко пакетированное"] = ["Снежок", "Топленое молоко"],
        ["Топленое молоко"] = ["Ряженка"]
    };

    public bool IsProductAllowed(string rawName, string productName) =>
        AllowedRawProducts.TryGetValue(rawName, out var products) && products.Contains(productName, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<string> GetAllowedTransitions(Batch batch, DateTime now)
    {
        var percent = (now - batch.ProductionDateTime).TotalHours / batch.ShelfLifeHours * 100;
        if (batch.StatusName == "Произведено")
        {
            if (percent >= 100) return ["На утилизации"];
            if (percent > 75) return batch.ProductName.Equals("Молоко пакетированное", StringComparison.OrdinalIgnoreCase) ? ["На переработке"] : ["На переработке"];
            return ["Реализовано", "На переработке", "На утилизации"];
        }
        if (batch.StatusName == "На переработке") return ["Переработано"];
        if (batch.StatusName == "На утилизации") return ["Утилизировано"];
        if (batch.StatusName == "Переработано" && (batch.ProductName == "Молоко пакетированное" || batch.ProductName == "Топленое молоко")) return ["Произведено"];
        return [];
    }

    public string GetAgeBucket(Batch batch, DateTime now)
    {
        var percent = (now - batch.ProductionDateTime).TotalHours / batch.ShelfLifeHours * 100;
        return percent >= 100 ? "Истёк срок" : percent > 75 ? "Более 75%" : "Менее 75%";
    }
}
