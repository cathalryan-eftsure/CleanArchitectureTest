using MinimalClean.Architecture.Web.Domain.CartAggregate;
using MinimalClean.Architecture.Web.Domain.CartAggregate.Specifications;

namespace MinimalClean.Architecture.Web.CartFeatures.RemoveItem;

public record RemoveCartItemCommand(CartId CartId, int ProductId) : ICommand<Result<CartDto>>;

public class RemoveCartItemHandler(
  IRepository<Cart> cartRepository)
  : ICommandHandler<RemoveCartItemCommand, Result<CartDto>>
{
  public async ValueTask<Result<CartDto>> Handle(RemoveCartItemCommand request, CancellationToken cancellationToken)
  {
    var cartSpec = new CartByIdSpec(request.CartId);
    var cart = await cartRepository.FirstOrDefaultAsync(cartSpec, cancellationToken);
    if (cart == null)
    {
      return Result.NotFound("Cart not found");
    }

    if (!cart.RemoveItem(request.ProductId))
    {
      return Result.NotFound("Item not found in cart");
    }

    await cartRepository.UpdateAsync(cart, cancellationToken);

    // Map to DTO
    var items = cart.Items.Select(i => new CartItemDto(
      i.ProductId,
      i.Quantity,
      i.UnitPrice,
      i.Quantity * i.UnitPrice
    )).ToList();

    var total = items.Sum(i => i.TotalPrice);

    return new CartDto(cart.Id, items, total);
  }
}
