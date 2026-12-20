using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Configuration;
using Nop.Services.Directory;
using Nop.Services.Orders;
using Nop.Services.Helpers;
using Nop.Services.Payments;
using Nop.Services.Plugins;

namespace Nop.Plugin.Payments.OkazPayTabs;

public class OkazPayTabsProcessor(ISettingService settings, IDataProtectionProvider protection, ICurrencyService currencies,
    CurrencySettings currencySettings, IOrderService orders, IHttpContextAccessor context, IWebHelper webHelper)
    : BasePlugin, IPaymentMethod
{
    private PayTabsGateway Gateway => new(settings,protection,currencies,currencySettings);
    public Task<bool> HidePaymentMethodAsync(IList<ShoppingCartItem> cart) => HiddenAsync();
    private async Task<bool> HiddenAsync() => !await Gateway.IsConfiguredAsync();
    public async Task<ProcessPaymentResult> ProcessPaymentAsync(ProcessPaymentRequest request) =>
        await Gateway.IsConfiguredAsync() ? new() {NewPaymentStatus=PaymentStatus.Pending} : new() {Errors=new[]{"MEPS sandbox is not configured."}};
    public async Task PostProcessPaymentAsync(PostProcessPaymentRequest request)
    {
        var order=request.Order;
        var root=webHelper.GetStoreLocation().TrimEnd('/');
        var returnUrl=$"{root}/okaz/paytabs/return/{order.OrderGuid:N}";
        var callback=Uri.TryCreate(root,UriKind.Absolute,out var host) && !host.IsLoopback && host.Scheme=="https"
            ? $"{root}/okaz/paytabs/callback/{order.OrderGuid:N}" : null;
        try
        {
            if (order.PaymentStatus!=PaymentStatus.Pending || !string.IsNullOrEmpty(order.AuthorizationTransactionId))
            {
                context.HttpContext!.Response.Redirect(returnUrl);
                return;
            }
            var (reference,redirect)=await Gateway.CreateAsync(order,returnUrl,callback);
            order.AuthorizationTransactionId=reference;
            order.AuthorizationTransactionResult="MEPS sandbox transaction initiated";
            await orders.UpdateOrderAsync(order);
            context.HttpContext!.Response.Redirect(redirect);
        }
        catch
        {
            // Never claim success. The order remains unpaid and the user sees a clear pending status.
            context.HttpContext!.Response.Redirect(returnUrl);
        }
    }
    public Task<decimal> GetAdditionalHandlingFeeAsync(IList<ShoppingCartItem> cart)=>Task.FromResult(0m);
    public Task<CapturePaymentResult> CaptureAsync(CapturePaymentRequest r)=>Task.FromResult(new CapturePaymentResult{Errors=new[]{"Not supported in this demo"}});
    public Task<RefundPaymentResult> RefundAsync(RefundPaymentRequest r)=>Task.FromResult(new RefundPaymentResult{Errors=new[]{"Not supported in this demo"}});
    public Task<VoidPaymentResult> VoidAsync(VoidPaymentRequest r)=>Task.FromResult(new VoidPaymentResult{Errors=new[]{"Not supported in this demo"}});
    public Task<ProcessPaymentResult> ProcessRecurringPaymentAsync(ProcessPaymentRequest r)=>Task.FromResult(new ProcessPaymentResult{Errors=new[]{"Not supported"}});
    public Task<CancelRecurringPaymentResult> CancelRecurringPaymentAsync(CancelRecurringPaymentRequest r)=>Task.FromResult(new CancelRecurringPaymentResult{Errors=new[]{"Not supported"}});
    public Task<bool> CanRePostProcessPaymentAsync(Order order)=>Task.FromResult(false);
    public Task<IList<string>> ValidatePaymentFormAsync(IFormCollection form)=>Task.FromResult<IList<string>>(new List<string>());
    public Task<ProcessPaymentRequest> GetPaymentInfoAsync(IFormCollection form)=>Task.FromResult(new ProcessPaymentRequest());
    public override string GetConfigurationPageUrl()=>$"{webHelper.GetStoreLocation()}Admin/OkazPayTabsAdmin/Configure";
    public Type GetPublicViewComponent()=>typeof(PaymentInfoViewComponent);
    public Task<string> GetPaymentMethodDescriptionAsync()=>Task.FromResult("Test payment only. Use MEPS hosted checkout with a sandbox card. No real money is collected.");
    public bool SupportCapture=>false;
    public bool SupportPartiallyRefund=>false;
    public bool SupportRefund=>false;
    public bool SupportVoid=>false;
    public RecurringPaymentType RecurringPaymentType=>RecurringPaymentType.NotSupported;
    public PaymentMethodType PaymentMethodType=>PaymentMethodType.Redirection;
    public bool SkipPaymentInfo=>false;
}

public class PaymentInfoViewComponent : Nop.Web.Framework.Components.NopViewComponent
{
    public Microsoft.AspNetCore.Mvc.IViewComponentResult Invoke()=>View("~/Plugins/Payments.OkazPayTabs/Views/PaymentInfo.cshtml");
}

