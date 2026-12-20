namespace Nop.Web.Sanad;

public static class SanadCatalog
{
    public record Collection(string Key, string Name, string Slug, string Description, string[] Models, decimal BasePrice);
    public static readonly Collection[] Collections =
    [
        new("wood", "Wooden Canes", "wooden-canes", "Warm, classic wood finishes and carefully shaped handles for everyday elegance.",
        ["Olive Heritage", "Walnut Classic", "Ajloun Artisan", "Cedar Walk", "Oak Companion", "Heritage Crook", "Olive Signature", "Walnut Derby", "Carved Horizon", "Amber Grain", "Forest Trail", "Classic Chestnut", "Olive Comfort", "Royal Walnut", "Crafted Tradition"], 24.90m),
        new("adjust", "Adjustable Canes", "adjustable-canes", "Lightweight, height-adjustable designs with comfortable grips and practical everyday features.",
        ["Everyday Onyx", "Burgundy Move", "Navy Flex", "Golden Reach", "Silver Active", "Olive Balance", "Teal Move", "Charcoal Comfort", "Bronze Flex", "Blue Horizon", "Mauve Reach", "Earth Companion", "Copper Active", "Forest Adjust", "Rose Mobility"], 19.90m),
        new("quad", "Quad Canes", "quad-canes", "Four-point base designs offering a wider contact footprint and convenient adjustable handles.",
        ["Quad Essential", "Wide Base Classic", "Compact Quad", "Night Stability", "Silver Quad", "Olive Quad", "Burgundy Support", "Navy Four", "Urban Quad", "Bronze Base", "Light Quad", "Comfort Four", "Teal Quad", "Forest Four", "Premium Quad"], 32.90m),
        new("fold", "Folding Canes", "folding-canes", "Portable folding models that pack away for visits, travel, and daily routines.",
        ["Travel Onyx", "Fold & Go", "Travel Olive", "Rose Journey", "Midnight Travel", "Floral Companion", "Silver Escape", "Navy Fold", "Travel Sand", "Burgundy Journey", "Pocket Companion", "Ocean Fold", "Garden Walk", "City Travel", "Signature Fold"], 22.90m)
    ];

    public static decimal Price(Collection c, int i) => c.BasePrice + (i % 5) * 2m + (i / 5) * 3m;
    public static string Sku(Collection c, int i) => $"OKAZ-{c.Key.ToUpperInvariant()}-{i + 1:00}";
    public static string ProductName(Collection c, int i) => $"{c.Models[i]} Walking Cane";
    public static string ShortDescription(Collection c, int i) => $"{c.Models[i]} combines a thoughtfully designed handle and everyday practicality with OKAZ's understated style.";
    public static string FullDescription(Collection c, int i) => $"<p>{ShortDescription(c,i)}</p><p>{c.Description}</p><ul><li>Comfort-focused handle design</li><li>Rubber contact tip or base</li><li>Designed for everyday use</li><li>Model: {Sku(c,i)}</li></ul><p>Choose a product based on your preferred features and fit. Ask a qualified mobility professional if you need help choosing the appropriate walking aid.</p>";
}
