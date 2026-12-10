// ההגדרות של הקריאה ל-ai-service (SPEC §8). .NET ממלא אותן מההגדרות בעלייה (IOptions, D-77, D-110).namespace Shop.Infrastructure.Options;
namespace Shop.Infrastructure.Options;

public class AiServiceOptions
{
    public string BaseUrl { get; set; } = "";         // from AiService:BaseUrl (env AiService__BaseUrl)
    public int TimeoutSeconds { get; set; } = 60;     // from AiService:TimeoutSeconds. Default 60 (D-108)
    public string InternalApiKey { get; set; } = "";  // from INTERNAL_API_KEY (D-19), set in AddInfrastructure
}