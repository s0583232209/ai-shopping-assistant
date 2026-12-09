
namespace Shop.Infrastructure.Data
{
    internal record SeedProduct(
    string Name,
    string Description,
    decimal Price,
    string Category,
    string Audience,
    List<SeedVariant> Variants,
    string Image
    );
}
