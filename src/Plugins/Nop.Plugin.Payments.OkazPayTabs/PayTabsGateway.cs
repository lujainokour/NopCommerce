using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Directory;
using Nop.Services.Configuration;
using Nop.Services.Directory;

namespace Nop.Plugin.Payments.OkazPayTabs;

/// <summary>Only the Jordan API is allowed. The test transaction prefix is checked before redirect or approval.</summary>
public sealed class PayTabsGateway(ISettingService settings, IDataProtectionProvider protection, ICurrencyService currencies, CurrencySettings currencySettings)
{
    public const string SystemName = "Payments.OkazPayTabs";
    private const string Domain = "https://secure-jordan.paytabs.com";
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20) };
    public IDataProtector Protector => protection.CreateProtector("OKAZ.PayTabs.Sandbox.ServerKey.v1");
    public Task<OkazPayTabsSettings> SettingsAsync() => settings.LoadSettingAsync<OkazPayTabsSettings>();
    public async Task<bool> IsConfiguredAsync()
    {
        var s = await SettingsAsync();
        return s.ConfirmedTestProfile && s.ProfileId > 0 && !string.IsNullOrWhiteSpace(s.ProtectedServerKey)
            && (await currencies.GetCurrencyByIdAsync(currencySettings.PrimaryStoreCurrencyId))?.CurrencyCode == "JOD";
    }
    private async Task<JsonDocument> PostAsync(string action, object body, OkazPayTabsSettings config)
    {
        if (!await IsConfiguredAsync()) throw new InvalidOperationException("The Jordan sandbox profile is not configured.");
        using var req = new HttpRequestMessage(HttpMethod.Post, Domain + "/payment/" + action);
        req.Headers.TryAddWithoutValidation("authorization", Protector.Unprotect(config.ProtectedServerKey));
        req.Content = JsonContent.Create(body);
        using var response = await Client.SendAsync(req);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException("MEPS rejected the sandbox request. Check the test profile configuration.");
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }
    public static string Field(JsonElement json, string key) => json.TryGetProperty(key, out var value) ? value.ToString() : "";
    public static string CartId(Order order) => "OKAZ-" + order.OrderGuid.ToString("N");
    public static bool IsTestReference(string reference) => reference.StartsWith("TST", StringComparison.Ordinal) && reference.Length <= 100;
    public async Task<(string reference,string redirect)> CreateAsync(Order order, string returnUrl, string? callbackUrl)
    {
        var s = await SettingsAsync();
        var data = new Dictionary<string,object> {
            ["profile_id"]=s.ProfileId, ["tran_type"]="sale", ["tran_class"]="ecom",
            ["cart_id"]=CartId(order), ["cart_currency"]="JOD", ["cart_amount"]=Math.Round(order.OrderTotal,3),
            ["cart_description"]="OKAZ student project order " + order.Id, ["paypage_lang"]="en", ["return"]=returnUrl
        };
        if (callbackUrl != null) data["callback"]=callbackUrl;
        using var result = await PostAsync("request", data, s);
        var reference = Field(result.RootElement,"tran_ref");
        var redirect = Field(result.RootElement,"redirect_url");
        if (!IsTestReference(reference) || !Uri.TryCreate(redirect,UriKind.Absolute,out var uri) || uri.Scheme!="https" || uri.Host!="secure-jordan.paytabs.com")
            throw new InvalidOperationException("A verified sandbox payment page was not returned. No redirect was made.");
        return (reference,redirect);
    }
    public async Task<bool> IsApprovedAsync(Order order)
    {
        if (!IsTestReference(order.AuthorizationTransactionId ?? "")) return false;
        var s = await SettingsAsync();
        using var result = await PostAsync("query", new {profile_id=s.ProfileId,tran_ref=order.AuthorizationTransactionId},s);
        var j=result.RootElement;
        return Field(j,"tran_ref")==order.AuthorizationTransactionId && Field(j,"cart_id")==CartId(order)
          && string.Equals(Field(j,"tran_type"),"sale",StringComparison.OrdinalIgnoreCase)
          && Field(j,"cart_currency")=="JOD"
          && decimal.TryParse(Field(j,"cart_amount"),NumberStyles.Number,CultureInfo.InvariantCulture,out var total)
          && total==Math.Round(order.OrderTotal,3)
          && j.TryGetProperty("payment_result",out var payment) && Field(payment,"response_status")=="A";
    }
}
