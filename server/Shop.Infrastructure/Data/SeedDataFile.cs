
namespace Shop.Infrastructure.Data
{
    internal record SeedDataFile(
        
        List<SeedProduct> Products,
        List<SeedSize> Sizes,
        List<string> Colors,
        List<string> Audiences,
        Dictionary<string, string> Settings,
        List<string> Categories
    );
}
