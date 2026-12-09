using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Domain.Entities;

namespace Shop.Infrastructure.Data
{
    public class SeedDataLoader
    {
        private const string ResourceName = "Shop.Infrastructure.Data.SeedData.json";
        private readonly AppDbContext _db;
        public SeedDataLoader(AppDbContext db)
        {
            _db = db;
        }
        public async Task RunAsync()
        {

            await _db.Database.MigrateAsync();
            if (await _db.Products.AnyAsync())
            {
                return;
            }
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
    }

}
