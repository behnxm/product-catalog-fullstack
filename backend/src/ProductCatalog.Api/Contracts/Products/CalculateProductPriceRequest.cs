namespace ProductCatalog.Api.Contracts.Products;

public sealed record CalculateProductPriceRequest(
    IReadOnlyList<Guid> SelectedOptionIds);
