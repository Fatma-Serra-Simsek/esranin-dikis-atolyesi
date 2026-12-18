using EsraAtolye.Application.Common.Logging;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.Application.Notifications;

internal sealed class OrderPaidEmailHandler(
    IOrderReader orderReader,
    IUserContactLookup userContactLookup,
    IEmailSender emailSender,
    INotificationSettings settings,
    IAppLogger<OrderPaidEmailHandler> logger)
    : IDomainEventHandler<OrderPaid>
{
    public async Task Handle(OrderPaid domainEvent, CancellationToken cancellationToken = default)
    {
        OrderDetailDto? order;
        UserContactDto? customer;
        try
        {
            order = await orderReader.GetByIdAsync(domainEvent.OrderId, cancellationToken);
            if (order is null)
            {
                logger.LogError(null, "Sipariş e-postası için sipariş bulunamadı. OrderNo: {OrderNo}", domainEvent.OrderNo);
                return;
            }

            customer = await userContactLookup.GetByIdAsync(domainEvent.UserId, cancellationToken);
            if (customer is null)
            {
                logger.LogError(null, "Sipariş e-postası için müşteri bilgisi bulunamadı. OrderNo: {OrderNo}", domainEvent.OrderNo);
                return;
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Sipariş e-postası verileri okunurken hata oluştu. OrderNo: {OrderNo}", domainEvent.OrderNo);
            return;
        }

        var customerEmail = OrderEmailTemplates.BuildCustomerOrderConfirmation(
            order,
            customer.FullName,
            settings.FrontendBaseUrl);

        await TrySendAsync(
            customer.Email,
            customerEmail,
            domainEvent.OrderNo,
            "müşteri sipariş özeti",
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(settings.WorkshopEmail))
        {
            var workshopEmail = OrderEmailTemplates.BuildWorkshopNewOrderNotification(
                order,
                customer.FullName,
                settings.FrontendBaseUrl);

            await TrySendAsync(
                settings.WorkshopEmail,
                workshopEmail,
                domainEvent.OrderNo,
                "atölye yeni sipariş bildirimi",
                cancellationToken);
        }
    }

    private async Task TrySendAsync(
        string recipient,
        EmailContent content,
        string orderNo,
        string kind,
        CancellationToken cancellationToken)
    {
        try
        {
            await emailSender.SendAsync(
                recipient,
                content.Subject,
                content.HtmlBody,
                content.TextBody,
                cancellationToken);
        }
        catch (Exception ex)
        {
            // E-posta adresleri ve teslimat adresi loglanmaz; yalnızca sipariş numarası yazılır.
            logger.LogError(ex, "E-posta gönderilemedi ({EmailKind}). OrderNo: {OrderNo}", kind, orderNo);
        }
    }
}
