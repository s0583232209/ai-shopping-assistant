// הגדרה עסקית של החנות, כזוג מפתח וערך (למשל אחוז המחיר בחלופות).
// במסד ולא בקובץ הגדרות, כדי שמנהל חנות ישנה אותה בלי פריסה (D-11).
namespace Shop.Domain.Entities;

public class StoreSetting
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
}
