using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using MinimalClean.Architecture.Web.Domain.CartAggregate;

namespace MinimalClean.Architecture.Web.CartFeatures.RemoveItem;

public sealed class RemoveCartItemRequest
{
  public const string Route = "/cart/{CartId}/items/{ProductId}";

  public Guid CartId { get; init; }
  public int ProductId { get; init; }
}

public class RemoveCartItemEndpoint(IMediator mediator)
  : FastEndpoints.Endpoint<RemoveCartItemRequest,
             Results<Ok<CartResponse>,
                     NotFound,
                     ValidationProblem,
                     ProblemHttpResult>,
             RemoveCartItemMapper>
{
  public override void Configure()
  {
    Delete(RemoveCartItemRequest.Route);
    AllowAnonymous();

    Summary(s =>
    {
      s.Summary = "Remove item from cart";
      s.Description = "Removes an item from the cart entirely. Returns the updated cart with the remaining items.";
      s.ExampleRequest = new RemoveCartItemRequest
      {
        CartId = Guid.Parse("12345678-1234-1234-1234-123456789012"),
        ProductId = 1
      };
      s.ResponseExamples[200] = new CartResponse(
        Guid.Parse("12345678-1234-1234-1234-123456789012"),
        new List<CartItemResponse>(),
        0m);

      // Document possible responses
      s.Responses[200] = "Item removed successfully";
      s.Responses[404] = "Cart or item not found";
      s.Responses[400] = "Invalid request data";
    });

    // Add tags for API grouping
    Tags("Cart");

    // Add additional metadata
    Description(builder => builder
      .Produces<CartResponse>(200, "application/json")
      .ProducesProblem(404)
      .ProducesProblem(400));
  }

  public override async Task<Results<Ok<CartResponse>, NotFound, ValidationProblem, ProblemHttpResult>>
    ExecuteAsync(RemoveCartItemRequest request, CancellationToken ct)
  {
    var cartId = CartId.From(request.CartId);
    var command = new RemoveCartItemCommand(cartId, request.ProductId);
    var result = await mediator.Send(command, ct);

    if (result.Status == ResultStatus.NotFound)
    {
      return TypedResults.NotFound();
    }

    if (!result.IsSuccess)
    {
      return TypedResults.Problem(result.Errors.FirstOrDefault() ?? "An error occurred");
    }

    var response = Map.FromEntity(result.Value);
    return TypedResults.Ok(response);
  }
}

public sealed class RemoveCartItemValidator : FastEndpoints.Validator<RemoveCartItemRequest>
{
  public RemoveCartItemValidator()
  {
    RuleFor(x => x.ProductId)
      .GreaterThan(0)
      .WithMessage("Product ID must be greater than 0");
  }
}

public sealed class RemoveCartItemMapper
  : FastEndpoints.Mapper<RemoveCartItemRequest, CartResponse, CartDto>
{
  public override CartResponse FromEntity(CartDto e)
  {
    var items = e.Items.Select(i => new CartItemResponse(
      i.ProductId,
      i.Quantity,
      i.UnitPrice,
      i.TotalPrice
    )).ToList();

    return new CartResponse(e.Id.Value, items, e.Total);
  }
}
