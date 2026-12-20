using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Nop.Core.Domain.Orders;

namespace Nop.Plugin.Payments.OkazCliq;

/// <summary>Client for the JoPACC sandbox Payment Initiation Service (CliQ). No credentials are needed in the sandbox.</summary>
public static class CliqGateway
{
    public const string SystemName = "Payments.OkazCliq";
    private const string Base = "https://jpcjofsdev.apigw-az-eu.webmethods.io";
    private const string Path = "/gateway/RFC%20-%20Payment%20Initiation%20Services%20%28PIS%29/v0.4.3/PIS/initiation";
    private static readonly HttpClient Http = new() { BaseAddress = new Uri(Base), Timeout = TimeSpan.FromSeconds(30) };

    public static string EndToEnd(Order order) => "OKAZ-" + order.OrderGuid.ToString("N");
    private static decimal Amount(Order order) => Math.Round(order.OrderTotal, 3);

    /// <summary>Starts the CliQ payment and returns the sandbox messageId.</summary>
    public static async Task<string> InitiateAsync(Order order)
    {
        var amount = Amount(order);
        var body = new
        {
            groupHeader = new
            {
                batchBooking = "true",
                numberOfTrx = "1",
                paymentMethod = "DOMESTIC.CLIQ",
                totalTrxAmount = new { amount, currency = "JOD" },
                batchPurpose = "PIS.IPS.Initiation.ecom"
            },
            instructionsInfo = new[]
            {
                new
                {
                    trxAmount = new { amount, currency = "JOD" },
                    identifications = new { endToEnd = EndToEnd(order) },
                    remittanceInformation = new { unstructured = new[] { "OKAZ order " + order.CustomOrderNumber } }
                }
            }
        };
        using var req = new HttpRequestMessage(HttpMethod.Post, Path) { Content = JsonContent.Create(body) };
        req.Headers.Add("x-interactions-id", Guid.NewGuid().ToString());
        req.Headers.Add("x-idempotency-key", Guid.NewGuid().ToString());
        using var res = await Http.SendAsync(req);
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        if (root.GetProperty("totalResult").GetString() != "Accepted")
            throw new InvalidOperationException("Sandbox did not accept the payment.");
        return root.GetProperty("messageId").GetString()!;
    }

    /// <summary>Asks the sandbox again (never trusts the browser) and checks status, amount and reference.</summary>
    public static async Task<bool> IsAcceptedAsync(Order order)
    {
        var messageId = order.AuthorizationTransactionId;
        if (string.IsNullOrWhiteSpace(messageId)) return false;
        using var req = new HttpRequestMessage(HttpMethod.Get, Path + "/" + Uri.EscapeDataString(messageId));
        req.Headers.Add("x-interactions-id", Guid.NewGuid().ToString());
        using var res = await Http.SendAsync(req);
        if (!res.IsSuccessStatusCode) return false;
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        if (root.GetProperty("messageId").GetString() != messageId) return false;
        if (root.GetProperty("totalResult").GetString() != "Accepted") return false;
        var items = root.GetProperty("instructionsInfo");
        if (items.GetArrayLength() != 1) return false;
        var item = items[0];
        if (item.GetProperty("result").GetString() != "Accepted") return false;
        if (item.GetProperty("identifications").GetProperty("endToEnd").GetString() != EndToEnd(order)) return false;
        var trx = item.GetProperty("trxAmount");
        return trx.GetProperty("currency").GetString() == "JOD"
            && trx.GetProperty("amount").GetDecimal() == Amount(order);
    }
}
