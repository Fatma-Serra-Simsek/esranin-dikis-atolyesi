using EsraAtolye.Application.Common.Logging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Payments;
using EsraAtolye.Domain.Payments;

namespace EsraAtolye.UnitTests.Payments;

public sealed class HandlePaymentCallbackTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 17, 0, 0, TimeSpan.Zero);

    private static (HandlePaymentCallbackCommandHandler Handler, Payment Payment, StubGateway Gateway, StubOutcomeHandler Outcome, StubUnitOfWork Uow)
        CreateScenario(
            GatewayRetrieveResult? retrieveOverride = null,
            PaymentOutcomeResult? outcomeOverride = null,
            int concurrencyFailures = 0)
    {
        var payment = Payment.CreatePending(
            Guid.NewGuid(),
            "Fake",
            1090m,
            [
                new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 1000m),
                new PaymentItemDraft(PaymentItemType.Shipping, "shipping-1", 90m)
            ],
            Now);

        var repo = new InMemoryPaymentRepository(payment);
        var retrieve = retrieveOverride ?? new GatewayRetrieveResult(
            true,
            payment.Id.ToString(),
            "prov-1",
            "SUCCESS",
            1090m,
            true,
            [
                new GatewayRetrieveItem("item-1", "tx-1", 1000m),
                new GatewayRetrieveItem("shipping-1", "tx-2", 90m)
            ],
            null);

        var gateway = new StubGateway(retrieve);
        var outcome = new StubOutcomeHandler(outcomeOverride ?? new PaymentOutcomeResult(PaymentOutcomeKind.Approved));
        var uow = new StubUnitOfWork(concurrencyFailures);
        var urls = new StubPaymentUrls();

        var handler = new HandlePaymentCallbackCommandHandler(
            repo,
            gateway,
            outcome, new NoopRefundService(),
            urls,
            uow,
            TimeProvider.System,
            new NullAppLogger<HandlePaymentCallbackCommandHandler>());

        return (handler, payment, gateway, outcome, uow);
    }

    [Fact]
    public async Task Successful_callback_marks_succeeded_saves_items_and_redirects_success()
    {
        var (handler, payment, _, outcome, uow) = CreateScenario();

        var result = await handler.Handle(new HandlePaymentCallbackCommand("tok", "127.0.0.1"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentStatus.Succeeded, payment.Status);
        Assert.Equal("tx-1", payment.Items.Single(i => i.ItemRef == "item-1").TransactionId);
        Assert.Equal(1, outcome.Calls);
        Assert.Equal(1, uow.SaveCalls);
        Assert.Contains($"status=success&orderId={payment.OrderId}", result.Value.RedirectUrl);
    }

    [Fact]
    public async Task Failed_payment_marks_failed_and_redirects_with_reason()
    {
        var p2 = Payment.CreatePending(
            Guid.NewGuid(),
            "Fake",
            1090m,
            [new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 1090m)],
            Now);

        var repo = new InMemoryPaymentRepository(p2);
        var gw = new StubGateway(new GatewayRetrieveResult(true, p2.Id.ToString(), "prov-2", "FAILURE", 0m, true, [], null));
        var oh = new StubOutcomeHandler(new PaymentOutcomeResult(PaymentOutcomeKind.Failed, "payment-failed"));
        var uow = new StubUnitOfWork();
        var sut = new HandlePaymentCallbackCommandHandler(
            repo, gw, oh, new NoopRefundService(), new StubPaymentUrls(), uow, TimeProvider.System,
            new NullAppLogger<HandlePaymentCallbackCommandHandler>());

        var result = await sut.Handle(new HandlePaymentCallbackCommand("tok", "127.0.0.1"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentStatus.Failed, p2.Status);
        Assert.Contains("status=failed", result.Value.RedirectUrl);
        Assert.Contains("reason=payment-failed", result.Value.RedirectUrl);
    }

    [Fact]
    public async Task Mismatched_amount_or_invalid_signature_returns_400_and_does_not_process()
    {
        var p1 = Payment.CreatePending(Guid.NewGuid(), "Fake", 500m, [new PaymentItemDraft(PaymentItemType.OrderItem, "i1", 500m)], Now);
        var gwBadPrice = new StubGateway(new GatewayRetrieveResult(true, p1.Id.ToString(), "p1", "SUCCESS", 499m, true, [], null));
        var oh1 = new StubOutcomeHandler(new PaymentOutcomeResult(PaymentOutcomeKind.Approved));
        var sut1 = new HandlePaymentCallbackCommandHandler(
            new InMemoryPaymentRepository(p1), gwBadPrice, oh1, new NoopRefundService(), new StubPaymentUrls(), new StubUnitOfWork(),
            TimeProvider.System, new NullAppLogger<HandlePaymentCallbackCommandHandler>());

        var badPriceRes = await sut1.Handle(new HandlePaymentCallbackCommand("tok", "127.0.0.1"), CancellationToken.None);
        Assert.True(badPriceRes.IsFailure);
        Assert.Equal("Payments.InvalidCallback", badPriceRes.Error.Code);
        Assert.Equal(0, oh1.Calls);

        var gwBadSig = new StubGateway(new GatewayRetrieveResult(true, p1.Id.ToString(), "p1", "SUCCESS", 500m, false, [], null));
        var sut2 = new HandlePaymentCallbackCommandHandler(
            new InMemoryPaymentRepository(p1), gwBadSig, oh1, new NoopRefundService(), new StubPaymentUrls(), new StubUnitOfWork(),
            TimeProvider.System, new NullAppLogger<HandlePaymentCallbackCommandHandler>());

        var badSigRes = await sut2.Handle(new HandlePaymentCallbackCommand("tok", "127.0.0.1"), CancellationToken.None);
        Assert.True(badSigRes.IsFailure);
        Assert.Equal(0, oh1.Calls);
    }

    [Fact]
    public async Task Repeated_callback_is_idempotent_and_does_not_reprocess()
    {
        var (handler, payment, _, outcome, uow) = CreateScenario();

        var first = await handler.Handle(new HandlePaymentCallbackCommand("tok", "127.0.0.1"), CancellationToken.None);
        var second = await handler.Handle(new HandlePaymentCallbackCommand("tok", "127.0.0.1"), CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal(1, outcome.Calls);
        Assert.Equal(1, uow.SaveCalls);
        Assert.Equal(first.Value.RedirectUrl, second.Value.RedirectUrl);
        Assert.Equal(PaymentStatus.Succeeded, payment.Status);
    }

    [Fact]
    public async Task RefundRequired_outcome_triggers_gateway_refund_and_marks_payment_refunded()
    {
        var (handler, payment, gateway, _, _) = CreateScenario(
            outcomeOverride: new PaymentOutcomeResult(PaymentOutcomeKind.RefundRequired, "out-of-stock-refunded"));

        var result = await handler.Handle(new HandlePaymentCallbackCommand("tok", "127.0.0.1"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentStatus.Refunded, payment.Status);
        var refund = Assert.Single(gateway.Refunds);
        Assert.NotNull(refund.Items);
        Assert.Equal(2, refund.Items.Count);
        Assert.Contains("reason=out-of-stock-refunded", result.Value.RedirectUrl);

        Assert.Equal("out-of-stock-refunded", payment.OutcomeReason);

        // Tekrarlanan callback: ilk sebep korunur, iade tekrar istenmez.
        var repeat = await handler.Handle(new HandlePaymentCallbackCommand("tok", "127.0.0.1"), CancellationToken.None);
        Assert.True(repeat.IsSuccess);
        Assert.Equal(result.Value.RedirectUrl, repeat.Value.RedirectUrl);
        Assert.Single(gateway.Refunds);
    }

    [Fact]
    public async Task Failed_gateway_refund_does_not_mark_payment_refunded()
    {
        var payment = Payment.CreatePending(
            Guid.NewGuid(),
            "Fake",
            500m,
            [new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 500m)],
            Now);

        var gateway = new StubGateway(
            new GatewayRetrieveResult(
                true,
                payment.Id.ToString(),
                "prov-1",
                "SUCCESS",
                500m,
                true,
                [new GatewayRetrieveItem("item-1", "tx-1", 500m)],
                null),
            refundSuccess: false);

        var outcome = new StubOutcomeHandler(new PaymentOutcomeResult(PaymentOutcomeKind.RefundRequired, "out-of-stock-refunded"));
        var uow = new StubUnitOfWork();
        var sut = new HandlePaymentCallbackCommandHandler(
            new InMemoryPaymentRepository(payment),
            gateway,
            outcome, new NoopRefundService(),
            new StubPaymentUrls(),
            uow,
            TimeProvider.System,
            new NullAppLogger<HandlePaymentCallbackCommandHandler>());

        var result = await sut.Handle(new HandlePaymentCallbackCommand("tok", "127.0.0.1"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Single(gateway.Refunds);
        Assert.Equal(PaymentStatus.RefundFailed, payment.Status);
        Assert.Equal("refund-pending", payment.OutcomeReason);
        Assert.Equal(2, uow.SaveCalls);
        Assert.Contains("reason=refund-pending", result.Value.RedirectUrl);
    }

    [Fact]
    public async Task Concurrency_conflict_with_refund_required_requests_refund_only_once()
    {
        var orderId = Guid.NewGuid();
        var initial = Payment.CreatePending(
            orderId,
            "Fake",
            500m,
            [new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 500m)],
            Now);
        var paymentId = initial.Id;
        var current = initial;

        var repo = new ReloadablePaymentRepository(
            () => current,
            () =>
            {
                var reloaded = Payment.CreatePending(
                    orderId,
                    "Fake",
                    500m,
                    [new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 500m)],
                    Now);
                typeof(EsraAtolye.Domain.Common.Entity<Guid>)
                    .GetProperty(nameof(Payment.Id))!
                    .SetValue(reloaded, paymentId);
                current = reloaded;
                return reloaded;
            });

        var gateway = new StubGateway(new GatewayRetrieveResult(
            true,
            paymentId.ToString(),
            "prov-1",
            "SUCCESS",
            500m,
            true,
            [new GatewayRetrieveItem("item-1", "tx-1", 500m)],
            null));
        var outcome = new StubOutcomeHandler(new PaymentOutcomeResult(PaymentOutcomeKind.RefundRequired, "out-of-stock-refunded"));
        var uow = new StubUnitOfWork(remainingConcurrencyFailures: 1, onClearTracker: repo.MarkCleared);

        var handler = new HandlePaymentCallbackCommandHandler(
            repo,
            gateway,
            outcome, new NoopRefundService(),
            new StubPaymentUrls(),
            uow,
            TimeProvider.System,
            new NullAppLogger<HandlePaymentCallbackCommandHandler>());

        var result = await handler.Handle(new HandlePaymentCallbackCommand("tok", "127.0.0.1"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, outcome.Calls);
        Assert.Single(gateway.Refunds);
        Assert.Equal(PaymentStatus.Refunded, current.Status);
        Assert.Contains("reason=out-of-stock-refunded", result.Value.RedirectUrl);
    }

    [Fact]
    public async Task Callback_without_conversation_id_finds_payment_by_provider_token()
    {
        var p4 = Payment.CreatePending(
            Guid.NewGuid(),
            "iyzico",
            500m,
            [new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 500m)],
            Now);
        p4.SetProviderToken("form-token-1");

        // iyzico başarısız ödemede conversationId göndermiyor.
        var gw = new StubGateway(new GatewayRetrieveResult(false, null, null, "FAILURE", 0m, false, [], "Yetersiz bakiye."));
        var oh = new StubOutcomeHandler(new PaymentOutcomeResult(PaymentOutcomeKind.Failed, "payment-failed"));
        var sut = new HandlePaymentCallbackCommandHandler(
            new InMemoryPaymentRepository(p4), gw, oh, new NoopRefundService(), new StubPaymentUrls(), new StubUnitOfWork(), TimeProvider.System,
            new NullAppLogger<HandlePaymentCallbackCommandHandler>());

        var found = await sut.Handle(new HandlePaymentCallbackCommand("form-token-1", "127.0.0.1"), CancellationToken.None);
        Assert.True(found.IsSuccess);
        Assert.Equal(PaymentStatus.Failed, p4.Status);
        Assert.Contains("reason=payment-failed", found.Value.RedirectUrl);

        var unknown = await sut.Handle(new HandlePaymentCallbackCommand("baska-token", "127.0.0.1"), CancellationToken.None);
        Assert.True(unknown.IsFailure);
    }

    [Fact]
    public async Task Provider_failure_status_marks_failed_and_redirects_without_signature()
    {
        var p3 = Payment.CreatePending(
            Guid.NewGuid(),
            "Fake",
            500m,
            [new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 500m)],
            Now);

        // iyzico reddedilen kartta status=failure dönebilir; imza ve tutar gelmez.
        var gw = new StubGateway(new GatewayRetrieveResult(false, p3.Id.ToString(), null, "FAILURE", 0m, false, [], "Kart reddedildi."));
        var oh = new StubOutcomeHandler(new PaymentOutcomeResult(PaymentOutcomeKind.Failed, "payment-failed"));
        var sut = new HandlePaymentCallbackCommandHandler(
            new InMemoryPaymentRepository(p3), gw, oh, new NoopRefundService(), new StubPaymentUrls(), new StubUnitOfWork(), TimeProvider.System,
            new NullAppLogger<HandlePaymentCallbackCommandHandler>());

        var result = await sut.Handle(new HandlePaymentCallbackCommand("tok", "127.0.0.1"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentStatus.Failed, p3.Status);
        Assert.Contains("reason=payment-failed", result.Value.RedirectUrl);
    }

    [Fact]
    public async Task Concurrency_conflict_clears_tracker_and_retries_once()
    {
        var orderId = Guid.NewGuid();
        var initial = Payment.CreatePending(
            orderId,
            "Fake",
            500m,
            [new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 500m)],
            Now);
        var paymentId = initial.Id;
        var current = initial;

        var repo = new ReloadablePaymentRepository(
            () => current,
            () =>
            {
                // Simulates EF Core reloading a fresh Pending row after ClearTracker().
                var reloaded = Payment.CreatePending(
                    orderId,
                    "Fake",
                    500m,
                    [new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 500m)],
                    Now);
                typeof(EsraAtolye.Domain.Common.Entity<Guid>)
                    .GetProperty(nameof(Payment.Id))!
                    .SetValue(reloaded, paymentId);
                current = reloaded;
                return reloaded;
            });

        var gateway = new StubGateway(new GatewayRetrieveResult(
            true,
            paymentId.ToString(),
            "prov-1",
            "SUCCESS",
            500m,
            true,
            [new GatewayRetrieveItem("item-1", "tx-1", 500m)],
            null));
        var outcome = new StubOutcomeHandler(new PaymentOutcomeResult(PaymentOutcomeKind.Approved));
        var uow = new StubUnitOfWork(remainingConcurrencyFailures: 1, onClearTracker: repo.MarkCleared);

        var handler = new HandlePaymentCallbackCommandHandler(
            repo,
            gateway,
            outcome, new NoopRefundService(),
            new StubPaymentUrls(),
            uow,
            TimeProvider.System,
            new NullAppLogger<HandlePaymentCallbackCommandHandler>());

        var result = await handler.Handle(new HandlePaymentCallbackCommand("tok", "127.0.0.1"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, uow.ClearCalls);
        Assert.Equal(1, uow.SaveCalls);
        Assert.Equal(2, outcome.Calls);
        Assert.Equal(PaymentStatus.Succeeded, current.Status);
    }

    [Fact]
    public async Task Second_consecutive_concurrency_conflict_is_not_retried_again()
    {
        var orderId = Guid.NewGuid();
        var initial = Payment.CreatePending(
            orderId,
            "Fake",
            500m,
            [new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 500m)],
            Now);
        var paymentId = initial.Id;
        var current = initial;

        var repo = new ReloadablePaymentRepository(
            () => current,
            () =>
            {
                var reloaded = Payment.CreatePending(
                    orderId,
                    "Fake",
                    500m,
                    [new PaymentItemDraft(PaymentItemType.OrderItem, "item-1", 500m)],
                    Now);
                typeof(EsraAtolye.Domain.Common.Entity<Guid>)
                    .GetProperty(nameof(Payment.Id))!
                    .SetValue(reloaded, paymentId);
                current = reloaded;
                return reloaded;
            });

        var gateway = new StubGateway(new GatewayRetrieveResult(
            true,
            paymentId.ToString(),
            "prov-1",
            "SUCCESS",
            500m,
            true,
            [new GatewayRetrieveItem("item-1", "tx-1", 500m)],
            null));
        var outcome = new StubOutcomeHandler(new PaymentOutcomeResult(PaymentOutcomeKind.Approved));
        var uow = new StubUnitOfWork(remainingConcurrencyFailures: 2, onClearTracker: repo.MarkCleared);

        var handler = new HandlePaymentCallbackCommandHandler(
            repo,
            gateway,
            outcome, new NoopRefundService(),
            new StubPaymentUrls(),
            uow,
            TimeProvider.System,
            new NullAppLogger<HandlePaymentCallbackCommandHandler>());

        await Assert.ThrowsAsync<ConcurrencyException>(() =>
            handler.Handle(new HandlePaymentCallbackCommand("tok", "127.0.0.1"), CancellationToken.None));
        Assert.Equal(1, uow.ClearCalls);
        Assert.Equal(2, outcome.Calls);
    }

    private sealed class ReloadablePaymentRepository(Func<Payment> current, Func<Payment> reload) : IPaymentRepository
    {
        private bool _cleared;

        public void MarkCleared() => _cleared = true;

        public Task<Payment?> GetPaidByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Payment?>(null);

        public Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var entity = _cleared ? reload() : current();
            _cleared = false;
            return Task.FromResult<Payment?>(entity.Id == id ? entity : null);
        }

        public Task<Payment?> GetByProviderTokenAsync(string token, CancellationToken cancellationToken = default) =>
            Task.FromResult<Payment?>(null);

        public void Add(Payment p) { }
    }

    private sealed class NoopRefundService : IPaymentRefundService
    {
        public Task<EsraAtolye.Domain.Common.Result<decimal>> RefundItemsAsync(
            Guid orderId,
            IReadOnlyCollection<Guid> orderItemIds,
            IReadOnlyCollection<string> shippingRefs,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(EsraAtolye.Domain.Common.Result.Success(0m));

        public Task<IReadOnlySet<string>> GetRefundedItemRefsAsync(Guid orderId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlySet<string>>(new HashSet<string>());
    }

    private sealed class InMemoryPaymentRepository(Payment payment) : IPaymentRepository
    {
        public Task<Payment?> GetPaidByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Payment?>(payment.OrderId == orderId ? payment : null);

        public Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(id == payment.Id ? payment : null);

        public Task<Payment?> GetByProviderTokenAsync(string token, CancellationToken cancellationToken = default) =>
            Task.FromResult(token == payment.ProviderToken ? payment : null);

        public void Add(Payment p) { }
    }

    private sealed class StubGateway(GatewayRetrieveResult retrieve, bool refundSuccess = true) : IPaymentGateway
    {
        public string ProviderName => "Fake";
        public List<GatewayRefundRequest> Refunds { get; } = [];

        public Task<GatewayInitializeResult> InitializeAsync(GatewayInitializeRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new GatewayInitializeResult(true, "tok", "<form/>", null));

        public Task<GatewayRetrieveResult> RetrieveAsync(string token, CancellationToken cancellationToken = default) =>
            Task.FromResult(retrieve);

        public Task<GatewayRefundResult> RefundAsync(GatewayRefundRequest request, CancellationToken cancellationToken = default)
        {
            Refunds.Add(request);
            return Task.FromResult(new GatewayRefundResult(refundSuccess, refundSuccess ? null : "İade başarısız."));
        }
    }

    private sealed class StubOutcomeHandler(PaymentOutcomeResult result) : IPaymentOutcomeHandler
    {
        public int Calls { get; private set; }

        public Task<PaymentOutcomeResult> HandleAsync(Guid orderId, bool paymentSucceeded, DateTimeOffset occurredAt, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(result);
        }
    }

    private sealed class StubUnitOfWork(int remainingConcurrencyFailures = 0, Action? onClearTracker = null) : IUnitOfWork
    {
        private int _remaining = remainingConcurrencyFailures;
        public int SaveCalls { get; private set; }
        public int ClearCalls { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (_remaining > 0)
            {
                _remaining--;
                throw new ConcurrencyException("Çakışma");
            }

            SaveCalls++;
            return Task.FromResult(1);
        }

        public void ClearTracker()
        {
            ClearCalls++;
            onClearTracker?.Invoke();
        }
    }

    private sealed class StubPaymentUrls : IPaymentUrls
    {
        public string CallbackUrl => "http://localhost:5080/api/payments/iyzico/callback";
        public string FrontendBaseUrl => "http://localhost:5173";
    }

    private sealed class NullAppLogger<T> : IAppLogger<T>
    {
        public void LogWarning(string message, params object?[] args) { }
        public void LogError(Exception? exception, string message, params object?[] args) { }
    }
}
