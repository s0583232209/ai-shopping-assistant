// בדיקות ל-ImageSelector: תמונת צבע, תמונה כללית, ומחרוזת ריקה כשאין תמונה (D-05).
using Shop.Domain.Entities;
using Shop.Services.Classes;

namespace Shop.Services.Tests;

public class ImageSelectorTests
{
    private const int Black = 1;
    private const int White = 2;

    private readonly ImageSelector _selector = new();

    // תמונת השחור לפני הכללית בכוונה, כדי להוכיח שבלי צבע נבחרת הכללית ולא הראשונה ברשימה
    private static List<ProductImage> Images() => new()
    {
        new() { ColorId = Black, Url = "black.jpg" },
        new() { ColorId = null, Url = "general.jpg" }
    };

    [Fact]
    public void Select_ColorWithImage_ReturnsColorImage()
    {
        Assert.Equal("black.jpg", _selector.Select(Images(), Black));
    }

    [Fact]
    public void Select_ColorWithoutImage_ReturnsGeneralImage()
    {
        Assert.Equal("general.jpg", _selector.Select(Images(), White));
    }

    [Fact]
    public void Select_NoColor_ReturnsGeneralImage()
    {
        Assert.Equal("general.jpg", _selector.Select(Images(), null));
    }

    [Fact]
    public void Select_OnlyColorImages_NoColor_ReturnsEmpty()
    {
        var images = new List<ProductImage> { new() { ColorId = Black, Url = "black.jpg" } };

        Assert.Equal("", _selector.Select(images, null));
    }

    [Fact]
    public void Select_NoImages_ReturnsEmpty()
    {
        // ה-client מציג placeholder (אושר בכרטיס 2.4)
        Assert.Equal("", _selector.Select(new List<ProductImage>(), null));
    }
}
