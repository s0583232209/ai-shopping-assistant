// נתוני טבלאות עזר משותפים לבדיקות. הרשימות לא ממוינות בכוונה, כדי להוכיח שהקוד ממיין.
using Shop.Domain.Entities;
using Shop.Services.DTOs;

namespace Shop.Services.Tests.Fakes;

public static class LookupTestData
{
    public static CatalogLookups Create()
    {
        return new CatalogLookups(
            new List<Category>
            {
                new() { Id = 1, Name = "חולצות" },
                new() { Id = 2, Name = "גופיות" }
            },
            new List<Audience>
            {
                new() { Id = 1, Name = "נשים" },
                new() { Id = 2, Name = "גברים" }
            },
            new List<Color>
            {
                new() { Id = 1, Name = "שחור" },
                new() { Id = 2, Name = "לבן" }
            },
            new List<Size>
            {
                new() { Id = 1, Name = "M", SortOrder = 102 },
                new() { Id = 2, Name = "XS", SortOrder = 100 },
                new() { Id = 3, Name = "S", SortOrder = 101 }
            });
    }
}
