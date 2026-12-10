//ההגדרות של הקריאה ל-Cohere (D-113, D-117, D-118). ממולאות מסעיף Cohere בהגדרות (IOptions, D-77)
namespace Shop.Infrastructure.Options;

public class CohereOptions
{
    public string BaseUrl { get; set; } = "https://api.cohere.com";   // Cohere:BaseUrl
    public string Model { get; set; } = "embed-v4.0";                 // Cohere:Model (D-113)
    public string ApiKey { get; set; } = "";                          // Cohere:ApiKey: user-secrets / env (D-117)
    public int QueryTimeoutSeconds { get; set; } = 3;                 // search_products.text (D-118)
    public int DocumentsTimeoutSeconds { get; set; } = 30;            // seed data, one batch (D-118)
}