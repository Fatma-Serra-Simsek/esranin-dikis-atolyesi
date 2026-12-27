using System.Net;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EsraAtolye.IntegrationTests.Notifications;

/// <summary>g7-05: G7 ortak kararlarındaki e-posta tablosu (bellekteki IEmailSender ile).</summary>
public sealed class G7EmailIntegrationTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Quote_flow_sends_expected_emails_to_workshop_and_customer()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, email) = await h.RegisterCustomerAsync();
        h.Emails.Clear();

        var rejectedId = await h.CreateCustomOrderAsync(customer, await h.CreateFabricAsync());
        var requested = Assert.Single(h.Emails.SentEmails);
        Assert.Equal(G7TestHost.WorkshopEmail, requested.ToEmail);
        Assert.StartsWith("Yeni teklif talebi: OZ-", requested.Subject);
        Assert.Contains("24 saat", requested.TextBody);
        Assert.Contains($"/panel/ozel-siparis/{rejectedId}", requested.TextBody);

        h.Emails.Clear();
        await h.QuoteAsync(staff, rejectedId, price: 2150m);
        var provided = Assert.Single(h.Emails.SentEmails);
        Assert.Equal(email, provided.ToEmail);
        Assert.StartsWith("Teklifiniz hazır: OZ-", provided.Subject);
        Assert.Contains("Kargo hariç", provided.TextBody);
        Assert.Contains("14 gün", provided.TextBody);

        h.Emails.Clear();
        using (await h.ExpectAsync(HttpStatusCode.OK, HttpMethod.Post, $"/api/custom-orders/{rejectedId}/reject", customer)) { }
        var rejected = Assert.Single(h.Emails.SentEmails);
        Assert.Equal(G7TestHost.WorkshopEmail, rejected.ToEmail);
        Assert.StartsWith("Teklif reddedildi: OZ-", rejected.Subject);
    }

    [Fact]
    public async Task Status_changes_send_customer_emails_except_Approved_and_Sewing_and_Together_shipping_sends_one_email()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, email) = await h.RegisterCustomerAsync();
        var (_, variantId) = await h.SeedVariantAsync(price: 600m);
        await ShoppingTestHost.AddToCartAsync(h.Client, customer, variantId, 1);

        var fabric = await h.CreateFabricAsync();
        var id = await h.CreateCustomOrderAsync(customer, fabric);
        await h.QuoteAsync(staff, id);
        h.Emails.Clear();
        await h.ApproveAsync(customer, id);
        Assert.Empty(h.Emails.SentEmails);

        await h.AddCustomOrderToCartAsync(customer, id);
        var (orderId, _) = await h.CheckoutAndPayAsync(customer, "Together");
        Assert.Contains(h.Emails.SentEmails, m => m.ToEmail == G7TestHost.WorkshopEmail && m.Subject.StartsWith("Özel sipariş ödendi: OZ-"));
        var confirmation = Assert.Single(h.Emails.SentEmails, m => m.ToEmail == email && m.Subject.StartsWith("Siparişiniz alındı"));
        Assert.Contains("Özel dikim: Elbise (OZ-", confirmation.TextBody);
        Assert.Contains("Hepsi birlikte gelsin", confirmation.TextBody);

        h.Emails.Clear();
        using (await h.SetCustomOrderStatusAsync(staff, id, "Cutting")) { }
        Assert.StartsWith("Siparişiniz hazırlanıyor: OZ-", Assert.Single(h.Emails.SentEmails).Subject);

        h.Emails.Clear();
        using (await h.SetCustomOrderStatusAsync(staff, id, "Sewing")) { }
        Assert.Empty(h.Emails.SentEmails);

        using (await h.SetOrderStatusAsync(staff, orderId, "Preparing")) { }
        Assert.Empty(h.Emails.SentEmails);

        using (await h.SetCustomOrderStatusAsync(staff, id, "Shipped", "YK333")) { }
        var shipped = Assert.Single(h.Emails.SentEmails);
        Assert.Equal(email, shipped.ToEmail);
        Assert.StartsWith("Siparişiniz kargoda: OZ-", shipped.Subject);
        Assert.Contains("YK333", shipped.TextBody);
        Assert.Contains("Keten Elbise", shipped.TextBody);

        h.Emails.Clear();
        using (await h.SetCustomOrderStatusAsync(staff, id, "Completed")) { }
        Assert.StartsWith("Siparişiniz tamamlandı: OZ-", Assert.Single(h.Emails.SentEmails).Subject);
    }

    [Fact]
    public async Task Product_shipping_delivery_and_cancellation_send_customer_emails()
    {
        await using var h = await G7TestHost.CreateAsync(factory);
        var staff = await h.CreateStaffTokenAsync();
        var (_, customer, email) = await h.RegisterCustomerAsync();
        var (_, variantId) = await h.SeedVariantAsync(price: 600m);
        await ShoppingTestHost.AddToCartAsync(h.Client, customer, variantId, 1);
        var (orderId, _) = await h.CheckoutAndPayAsync(customer);

        h.Emails.Clear();
        using (await h.SetOrderStatusAsync(staff, orderId, "Preparing")) { }
        Assert.Empty(h.Emails.SentEmails);
        using (await h.SetOrderStatusAsync(staff, orderId, "Shipped", "YK444")) { }
        var shipped = Assert.Single(h.Emails.SentEmails);
        Assert.Equal(email, shipped.ToEmail);
        Assert.StartsWith("Hazır ürünlerinizin durumu: ES-", shipped.Subject);
        Assert.Contains("YK444", shipped.TextBody);

        h.Emails.Clear();
        using (await h.SetOrderStatusAsync(staff, orderId, "Delivered")) { }
        Assert.Contains("teslim edildi", Assert.Single(h.Emails.SentEmails).TextBody);

        await ShoppingTestHost.AddToCartAsync(h.Client, customer, variantId, 1);
        var (secondId, _) = await h.CheckoutAndPayAsync(customer);
        h.Emails.Clear();
        using (await h.SetOrderStatusAsync(staff, secondId, "Cancelled")) { }
        var cancelled = Assert.Single(h.Emails.SentEmails);
        Assert.Contains("ödemesi iade edildi", cancelled.TextBody);
        Assert.Contains("690,00 TL", cancelled.TextBody);
    }
}
