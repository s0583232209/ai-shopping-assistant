namespace Shop.Services.Interfaces;

public interface IEmbeddingService
{
    // Product texts, all in one call (seed data). input_type = search_document
    // Throws EmbeddingUnavailableException when Cohere cannot be used (D-115)
    Task<List<float[]>> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken ct);

    // The customer's free text (search_products.text). input_type = search_query
    // Throws EmbeddingUnavailableException when Cohere cannot be used (D-115)
    Task<float[]> EmbedQueryAsync(string text, CancellationToken ct);
}