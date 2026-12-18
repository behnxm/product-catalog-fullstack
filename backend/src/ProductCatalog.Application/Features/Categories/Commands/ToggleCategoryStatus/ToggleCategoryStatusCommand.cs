using Mediator;

namespace ProductCatalog.Application.Features.Categories.Commands.ToggleCategoryStatus;

public sealed record ToggleCategoryStatusCommand(Guid Id, bool IsActive) : ICommand;
