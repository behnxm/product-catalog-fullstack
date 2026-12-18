using Mediator;

namespace ProductCatalog.Application.Features.Products.Commands.ToggleProductStatus;

public sealed record ToggleProductStatusCommand(Guid Id, bool IsActive) : ICommand;
