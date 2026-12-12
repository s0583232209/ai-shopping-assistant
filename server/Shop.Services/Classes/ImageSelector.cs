// בוחר את התמונה של כרטיס מוצר (D-05): תמונה של הצבע המבוקש אם יש, ואחרת התמונה הכללית (ColorId = NULL).
// אין תמונה מתאימה: מחרוזת ריקה, וה-client מציג תמונת placeholder (אושר בכרטיס 2.4).
using Shop.Domain.Entities;

namespace Shop.Services.Classes;

public class ImageSelector
{
    public string Select(List<ProductImage> images, int? colorId)
    {
        // 1. An image for the requested color (not used yet: cards pass null, there are only general images)
        if (colorId != null)
        {
            ProductImage? colorImage = images.FirstOrDefault(i => i.ColorId == colorId);
            if (colorImage != null)
            {
                return colorImage.Url;
            }
        }

        // 2. The general image of the product
        ProductImage? generalImage = images.FirstOrDefault(i => i.ColorId == null);
        if (generalImage != null)
        {
            return generalImage.Url;
        }

        // 3. No image at all
        return "";
    }
}