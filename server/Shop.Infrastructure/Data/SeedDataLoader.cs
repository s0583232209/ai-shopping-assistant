using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shop.Domain.Entities;
using Shop.Services.Exceptions;
using Shop.Services.Interfaces;
using System.Text.Json;
namespace Shop.Infrastructure.Data
{
    public class SeedDataLoader
    {
        private const string ResourceName = "Shop.Infrastructure.Data.SeedData.json";
        private readonly AppDbContext _db;
        private readonly IEmbeddingService _embeddingService;
        private readonly ILogger<SeedDataLoader> _logger;

        public SeedDataLoader(AppDbContext db, IEmbeddingService embeddingService, ILogger<SeedDataLoader> logger)
        {
            _db = db;
            _embeddingService = embeddingService;
            _logger = logger;
        }
        public async Task RunAsync()
        {
            await _db.Database.MigrateAsync();

            // Seed only an empty database (D-07)
            if (!await _db.Products.AnyAsync())
            {
                await SeedCatalogAsync();
            }

            // Every startup: products without an embedding get one (D-115).
            // Covers a fresh seed, and an earlier startup when Cohere was unavailable
            await FillMissingEmbeddingsAsync();
        }
        private async Task SeedCatalogAsync()
        {
            SeedDataFile seed = ReadSeedFile();
            List<Category> categories = seed.Categories.Select(name => new Category { Name = name }).ToList();
            List<Size> sizes = seed.Sizes.Select(size => new Size { Name = size.Name, SortOrder = size.SortOrder }).ToList();
            List<Audience> audiences = seed.Audiences.Select(name => new Audience { Name = name }).ToList();
            List<Color> colors = seed.Colors.Select(name => new Color { Name = name }).ToList();
            _db.Categories.AddRange(categories);
            _db.Audiences.AddRange(audiences);
            _db.Colors.AddRange(colors);
            _db.Sizes.AddRange(sizes);

            Dictionary<string, Category> categoriesByName = categories.ToDictionary(c => c.Name);
            Dictionary<string, Audience> audiencesByName = audiences.ToDictionary(a => a.Name);
            Dictionary<string, Color> colorsByName = colors.ToDictionary(c => c.Name);
            Dictionary<string, Size> sizesByName = sizes.ToDictionary(s => s.Name);
            foreach (KeyValuePair<string, string> setting in seed.Settings)
            {
                _db.StoreSettings.Add(new StoreSetting { Key = setting.Key, Value = setting.Value });
            }
            foreach (SeedProduct seedProduct in seed.Products)
            {

                var product = new Product
                {
                    Name = seedProduct.Name,
                    Description = seedProduct.Description,
                    Price = seedProduct.Price,
                    Category = Lookup(categoriesByName, seedProduct.Category, "category", seedProduct.Name),
                    Audience = Lookup(audiencesByName, seedProduct.Audience, "audience", seedProduct.Name)
                };
                foreach (SeedVariant seedVariant in seedProduct.Variants)
                {
                    product.Variants.Add(new ProductVariant
                    {
                        Size = Lookup(sizesByName, seedVariant.Size, "size", seedProduct.Name),
                        Color = Lookup(colorsByName, seedVariant.Color, "color", seedProduct.Name),
                        Stock = seedVariant.Stock
                    });
                }
                product.Images.Add(new ProductImage { Url = seedProduct.Image });
                _db.Products.Add(product);
            }
            await _db.SaveChangesAsync();
        }




        private static SeedDataFile ReadSeedFile()
        {
            using Stream? stream = typeof(SeedDataLoader).Assembly.GetManifestResourceStream(ResourceName);
            // Null means the file is not embedded, or the name is wrong (D-93): failclearly instead of silently
            if (stream == null)
            {
                throw new InvalidOperationException(
                    $"Embedded resource '{ResourceName}' not found. Check <EmbeddedResource> in Shop.Infrastructure.csproj.");
            }

            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            SeedDataFile? seed = JsonSerializer.Deserialize<SeedDataFile>(stream, options);

            if (seed == null)
            {
                throw new InvalidOperationException($"Embedded resource '{ResourceName}' is empty or not valid JSON.");
            }

            return seed;
        }
        private static T Lookup<T>(Dictionary<string, T> byName, string name, string kind, string productName)
        {
            if (!byName.TryGetValue(name, out T? entity))
            {
                throw new InvalidOperationException($"Unknown {kind} '{name}' in product '{productName}' in SeedData.json.");
            }

            return entity;
        }

        private async Task FillMissingEmbeddingsAsync()
        {
            // Tracked (no AsNoTracking): SaveChanges below writes the new embeddings
            List<Product> products = await _db.Products
                .Include(p => p.Category)
                .Include(p => p.Audience)
                .Where(p => p.Embedding == null)
                .OrderBy(p => p.Id)
                .ToListAsync();

            if (products.Count == 0)
            {
                return;
            }

            List<string> texts = products.Select(BuildEmbeddingText).ToList();

            List<float[]> vectors;
            try
            {
                // All products in one call (P-14)
                vectors = await _embeddingService.EmbedDocumentsAsync(texts, CancellationToken.None);
            }
            catch (EmbeddingUnavailableException ex)
            {
                // The server still starts. These products rank last until a later startup fills them (D-115)
                _logger.LogWarning(ex, "{Count} products have no embedding because Cohere is unavailable", products.Count);
                return;
            }

            for (int i = 0; i < products.Count; i++)
            {
                products[i].Embedding = vectors[i];
            }

            await _db.SaveChangesAsync();
            _logger.LogInformation("Saved embeddings for {Count} products", products.Count);
        }

        // The text Cohere embeds for a product (P-13): name, description, category and audience.
        // No colors or sizes: they come from stock and are filtered in WHERE
        public static string BuildEmbeddingText(Product product)
        {
            return $"{product.Name}. {product.Description} {product.Category.Name}, {product.Audience.Name}.";
        }
    }
}
