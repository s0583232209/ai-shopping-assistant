// כל מחלקות הבדיקות שמשתמשות במסד shop_test משויכות ל-Collection הזו (D-99).
// כך xUnit יוצר TestDatabaseFixture אחד בלבד, שמכין את המסד פעם אחת, והמחלקות לא רצות במקביל זו לזו.
// בלי זה, כל מחלקה מקבלת fixture משלה, ושניהם מוחקים וזורעים את אותו מסד באותו זמן.
namespace Shop.Infrastructure.Tests;

[CollectionDefinition(Name)]
public class DatabaseCollection : ICollectionFixture<TestDatabaseFixture>
{
    public const string Name = "Database";

    // אין כאן קוד: המחלקה רק מחברת בין השם של ה-Collection ל-fixture
}
