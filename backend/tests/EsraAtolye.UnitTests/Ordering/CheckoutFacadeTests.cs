using EsraAtolye.Application.Tailoring.CustomOrders;
using CustomOrderStatus = EsraAtolye.Domain.Tailoring.CustomOrderStatus;
using EsraAtolye.Application.Cart;
using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Ordering.Addresses;
using EsraAtolye.Application.Ordering.Checkout;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Application.Ordering.Shipping;
using EsraAtolye.Application.Payments;
using EsraAtolye.Domain.Cart;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Ordering;
using EsraAtolye.Domain.Payments;

namespace EsraAtolye.UnitTests.Ordering;

/// <summary>g5-19: CheckoutFacade kuralları sahte arayüzlerle.</summary>
public sealed class CheckoutFacadeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);

    private sealed class Scenario
    {
        public Guid UserId { get; } = Guid.NewGuid();
        public Address Address { get; }
        public FakeCartReader Cart { get; } = new();
        public FakeVariantLookup Variants { get; } = new();
        public FakeAddressRepository Addresses { get; } = new();
        public FakeOrderRepository Orders { get; } = new();
        public FakePaymentService Payments { get; } = new();
        public CountingUnitOfWork UnitOfWork { get; } = new();
        public FakeCustomOrders CustomOrders { get; } = new();
        public FakeCartWriter CartWriter { get; } = new();

        public Scenario()
        {
            Address = Address.Create(UserId, "Ev", "Ayşe Yılmaz", "+90 555 111 22 33", "İstanbul", "Kadıköy", "Moda Cad. No:10", true);
            Addresses.Items.Add(Address);
        }

        public CheckoutFacade CreateFacade() =>
            new(
                Cart,
                CartWriter,
                Variants,
                CustomOrders,
                Addresses,
                Orders,
                new SequentialOrderNumbers(),
                new ShippingFeeCalculator(new FixedShippingSettings(90m, 1500m)),
                new FakeUserContacts(),
                Payments,
                UnitOfWork,
                new FixedTimeProvider(Now));

        public Guid AddVariantLine(int quantity, int stock = 5, bool available = true, decimal price = 600m)
        {
            var variantId = Guid.NewGuid();
            Variants.Items[variantId] = new ProductVariantSnapshot(variantId, Guid.NewGuid(), "Keten Elbise", "M", price, null, stock, available);
            Cart.Lines.Add(new CartLineSnapshot(Guid.NewGuid(), CartItemKind.Product, variantId, null, quantity));
            return variantId;
        }

        public Task<Result<PaymentStartResult>> CheckoutAsync(Guid? addressId = null) =>
            CreateFacade().CheckoutAsync(UserId, addressId ?? Address.Id, null, "127.0.0.1");
    }

    [Fact]
    public async Task Empty_cart_returns_CartEmpty_and_creates_nothing()
    {
        var s = new Scenario();

        var result = await s.CheckoutAsync();

        Assert.True(result.IsFailure);
        Assert.Equal("Ordering.CartEmpty", result.Error.Code);
        Assert.Empty(s.Orders.Added);
        Assert.Equal(0, s.Payments.Calls);
        Assert.Equal(0, s.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Product_not_on_sale_returns_ProductUnavailable()
    {
        var s = new Scenario();
        s.AddVariantLine(1, available: false);

        var result = await s.CheckoutAsync();

        Assert.Equal("Ordering.ProductUnavailable", result.Error.Code);
        Assert.Empty(s.Orders.Added);
        Assert.Equal(0, s.Payments.Calls);
    }

    [Fact]
    public async Task Deleted_variant_returns_ProductUnavailable()
    {
        var s = new Scenario();
        var variantId = s.AddVariantLine(1);
        s.Variants.Items.Remove(variantId);

        var result = await s.CheckoutAsync();

        Assert.Equal("Ordering.ProductUnavailable", result.Error.Code);
        Assert.Empty(s.Orders.Added);
    }

    [Fact]
    public async Task Quantity_above_stock_returns_InsufficientStock()
    {
        var s = new Scenario();
        s.AddVariantLine(quantity: 3, stock: 2);

        var result = await s.CheckoutAsync();

        Assert.Equal("Ordering.InsufficientStock", result.Error.Code);
        Assert.Empty(s.Orders.Added);
        Assert.Equal(0, s.Payments.Calls);
    }

    [Fact]
    public async Task Unknown_or_foreign_address_returns_AddressNotFound()
    {
        var s = new Scenario();
        s.AddVariantLine(1);

        var result = await s.CheckoutAsync(Guid.NewGuid());

        Assert.Equal("Ordering.AddressNotFound", result.Error.Code);
        Assert.Empty(s.Orders.Added);
    }

    [Fact]
    public async Task Successful_checkout_cancels_previous_pending_orders_and_sends_basket_with_shipping_item()
    {
        var s = new Scenario();
        s.AddVariantLine(quantity: 2, price: 600m); // 1200 < 1500 eşik: kargo 90
        var previous = CreatePendingOrder(s.UserId);
        s.Orders.Pending.Add(previous);

        var result = await s.CheckoutAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Cancelled, previous.Status);

        var order = Assert.Single(s.Orders.Added);
        Assert.Equal(OrderStatus.PendingPayment, order.Status);
        Assert.Equal(ShippingMode.Together, order.ShippingMode);
        Assert.Equal(1290m, order.Total);

        var request = Assert.Single(s.Payments.Requests);
        Assert.Equal(order.Id, request.OrderId);
        Assert.Equal(1290m, request.Amount);
        Assert.Equal(request.Amount, request.Items.Sum(i => i.Price));
        Assert.Contains(request.Items, i => i.ItemType == PaymentItemType.Shipping && i.Price == 90m && i.Category == "Kargo");
        Assert.Equal(1, s.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Free_shipping_basket_has_no_shipping_item()
    {
        var s = new Scenario();
        s.AddVariantLine(quantity: 3, price: 500m); // 1500 = eşik: kargo 0

        var result = await s.CheckoutAsync();

        Assert.True(result.IsSuccess);
        var request = Assert.Single(s.Payments.Requests);
        Assert.DoesNotContain(request.Items, i => i.ItemType == PaymentItemType.Shipping);
        Assert.Equal(1500m, request.Amount);
    }

    [Fact]
    public async Task Payment_initialization_failure_cancels_new_order_and_returns_InitializationFailed()
    {
        var s = new Scenario();
        s.AddVariantLine(1);
        s.Payments.Fail = true;

        var result = await s.CheckoutAsync();

        Assert.True(result.IsFailure);
        Assert.Equal("Payments.InitializationFailed", result.Error.Code);
        var order = Assert.Single(s.Orders.Added);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(1, s.UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Custom_order_line_that_is_not_approved_returns_409_and_is_removed_from_cart()
    {
        var s = new Scenario();
        var customOrderId = Guid.NewGuid();
        s.CustomOrders.Add(customOrderId, s.UserId, CustomOrderStatus.Quoted, 2150m);
        s.Cart.Lines.Add(new CartLineSnapshot(Guid.NewGuid(), CartItemKind.CustomOrder, null, customOrderId, 1));

        var result = await s.CheckoutAsync();

        Assert.Equal("Ordering.CustomOrderUnavailable", result.Error.Code);
        Assert.Equal([customOrderId], s.CartWriter.Removed);
        Assert.Empty(s.Orders.Added);
    }

    [Fact]
    public async Task Approved_custom_order_is_added_as_order_item_with_quote_price_and_no_stock()
    {
        var s = new Scenario();
        var customOrderId = Guid.NewGuid();
        s.CustomOrders.Add(customOrderId, s.UserId, CustomOrderStatus.Approved, 2150m);
        s.AddVariantLine(quantity: 1, price: 600m);
        s.Cart.Lines.Add(new CartLineSnapshot(Guid.NewGuid(), CartItemKind.CustomOrder, null, customOrderId, 1));

        var result = await s.CheckoutAsync();

        Assert.True(result.IsSuccess);
        var order = Assert.Single(s.Orders.Added);
        var custom = Assert.Single(order.Items, i => i.Kind == OrderItemKind.CustomOrder);
        Assert.Equal(customOrderId, custom.CustomOrderId);
        Assert.Null(custom.ProductVariantId);
        Assert.Null(custom.Size);
        Assert.Equal(2150m, custom.UnitPrice);
        Assert.Equal(1, custom.Quantity);
        Assert.StartsWith("Özel dikim: Elbise (OZ-", custom.ProductName);
        // Toplam 2750 TL: eşik (1500) aşıldığı için Together'da kargo ücretsiz.
        Assert.Equal(2750m, order.Total);
    }

    internal static Order CreatePendingOrder(Guid userId, int quantity = 1, Guid? variantId = null) =>
        Order.Create(
            $"ES-2026-{Random.Shared.Next(100000, 999999)}",
            userId,
            ShippingMode.Together,
            90m,
            ShippingAddress.Create("Ayşe Yılmaz", "+90 555 111 22 33", "İstanbul", "Kadıköy", "Moda Cad. No:10"),
            [new OrderItemDraft(OrderItemKind.Product, variantId ?? Guid.NewGuid(), null, "Keten Elbise", "M", 600m, quantity)],
            Now).Value;

    internal sealed class FakeCustomOrders : ICustomOrderCartInfo
    {
        private readonly Dictionary<Guid, CustomOrderCartInfoDto> _items = [];

        public void Add(Guid id, Guid userId, CustomOrderStatus status, decimal price) =>
            _items[id] = new CustomOrderCartInfoDto(id, "OZ-2026-000045", userId, status, price, 14, "Elbise", null);

        public Task<IReadOnlyDictionary<Guid, CustomOrderCartInfoDto>> GetAsync(
            IReadOnlyCollection<Guid> customOrderIds,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, CustomOrderCartInfoDto>>(
                _items.Where(kv => customOrderIds.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value));
    }

    internal sealed class FakeCartWriter : ICartWriter
    {
        public List<Guid> Removed { get; } = [];

        public Task ClearUserCartAsync(Guid userId, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task RemoveCustomOrderItemsAsync(Guid userId, IReadOnlyCollection<Guid> customOrderIds, CancellationToken cancellationToken = default)
        {
            Removed.AddRange(customOrderIds);
            return Task.CompletedTask;
        }
    }

    internal sealed class FakeCartReader : ICartReader
    {
        public List<CartLineSnapshot> Lines { get; } = [];

        public Task<IReadOnlyList<CartLineSnapshot>> GetUserCartLinesAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CartLineSnapshot>>(Lines);
    }

    internal sealed class FakeVariantLookup : IProductVariantLookup
    {
        public Dictionary<Guid, ProductVariantSnapshot> Items { get; } = [];

        public Task<IReadOnlyDictionary<Guid, ProductVariantSnapshot>> GetByIdsAsync(
            IReadOnlyCollection<Guid> variantIds,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, ProductVariantSnapshot>>(
                Items.Where(kv => variantIds.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value));
    }

    internal sealed class FakeAddressRepository : IAddressRepository
    {
        public List<Address> Items { get; } = [];

        public Task<IReadOnlyList<Address>> ListByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Address>>(Items.Where(a => a.UserId == userId).ToList());

        public Task<Address?> GetByIdForUserAsync(Guid id, Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(a => a.Id == id && a.UserId == userId));

        public void Add(Address address) => Items.Add(address);

        public void Remove(Address address) => Items.Remove(address);
    }

    internal sealed class FakeOrderRepository : IOrderRepository
    {
        public List<Order> Pending { get; } = [];

        public List<Order> Added { get; } = [];

        public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Pending.Concat(Added).SingleOrDefault(o => o.Id == id));

        public Task<IReadOnlyList<Order>> ListPendingByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Order>>(
                Pending.Where(o => o.UserId == userId && o.Status == OrderStatus.PendingPayment).ToList());

        public Task<IReadOnlyList<Order>> ListPaidByCustomOrderIdAsync(Guid customOrderId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Order>>([]);

        public void Add(Order order) => Added.Add(order);
    }

    private sealed class SequentialOrderNumbers : IOrderNumberGenerator
    {
        private int _next = 1;

        public Task<string> NextAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult($"ES-2026-{_next++:D6}");
    }

    private sealed class FixedShippingSettings(decimal fee, decimal freeThreshold) : IShippingSettings
    {
        public decimal Fee => fee;

        public decimal FreeThreshold => freeThreshold;
    }

    private sealed class FakeUserContacts : IUserContactLookup
    {
        public Task<UserContactDto?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<UserContactDto?>(new UserContactDto(userId, "Ayşe Yılmaz", "ayse@example.com"));
    }

    internal sealed class FakePaymentService : IPaymentService
    {
        public bool Fail { get; set; }

        public int Calls => Requests.Count;

        public List<PaymentStartRequest> Requests { get; } = [];

        public Task<Result<PaymentStartResult>> StartAsync(PaymentStartRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return Task.FromResult(Fail
                ? Result.Failure<PaymentStartResult>(PaymentsErrors.InitializationFailed)
                : Result.Success(new PaymentStartResult(request.OrderId, Guid.NewGuid(), request.Amount, "<div></div>")));
        }
    }

    internal sealed class CountingUnitOfWork : IUnitOfWork
    {
        public int SaveCalls { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCalls++;
            return Task.FromResult(1);
        }

        public void ClearTracker()
        {
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
