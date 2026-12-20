using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Services.Helpers;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Plugins;

namespace Nop.Plugin.Payments.OkazCliq;

public class OkazCliqProcessor(IOrderService orders, IHttpContextAccessor context, IWebHelper webHelper) : BasePlugin, IPaymentMethod
{
    public Task<bool> HidePaymentMethodAsync(IList<ShoppingCartItem> cart) => Task.FromResult(false);
    public Task<ProcessPaymentResult> ProcessPaymentAsync(ProcessPaymentRequest request) =>
        Task.FromResult(new ProcessPaymentResult { NewPaymentStatus = PaymentStatus.Pending });

    public async Task PostProcessPaymentAsync(PostProcessPaymentRequest request)
    {
        var order = request.Order;
        var returnUrl = $"{webHelper.GetStoreLocation().TrimEnd('/')}/okaz/cliq/return/{order.OrderGuid:N}";
        try
        {
            if (order.PaymentStatus == PaymentStatus.Pending && string.IsNullOrEmpty(order.AuthorizationTransactionId))
            {
                order.AuthorizationTransactionId = await CliqGateway.InitiateAsync(order);
                order.AuthorizationTransactionResult = "CliQ sandbox payment initiated";
                await orders.UpdateOrderAsync(order);
            }
        }
        catch
        {
            // Never claim success: the order stays unpaid and the result page says so.
        }
        context.HttpContext!.Response.Redirect(returnUrl);
    }

    public Task<decimal> GetAdditionalHandlingFeeAsync(IList<ShoppingCartItem> cart) => Task.FromResult(0m);
    public Task<CapturePaymentResult> CaptureAsync(CapturePaymentRequest r) => Task.FromResult(new CapturePaymentResult { Errors = new[] { "Not supported in this demo" } });
    public Task<RefundPaymentResult> RefundAsync(RefundPaymentRequest r) => Task.FromResult(new RefundPaymentResult { Errors = new[] { "Not supported in this demo" } });
    public Task<VoidPaymentResult> VoidAsync(VoidPaymentRequest r) => Task.FromResult(new VoidPaymentResult { Errors = new[] { "Not supported in this demo" } });
    public Task<ProcessPaymentResult> ProcessRecurringPaymentAsync(ProcessPaymentRequest r) => Task.FromResult(new ProcessPaymentResult { Errors = new[] { "Not supported" } });
    public Task<CancelRecurringPaymentResult> CancelRecurringPaymentAsync(CancelRecurringPaymentRequest r) => Task.FromResult(new CancelRecurringPaymentResult { Errors = new[] { "Not supported" } });
    public Task<bool> CanRePostProcessPaymentAsync(Order order) => Task.FromResult(false);
    public Task<IList<string>> ValidatePaymentFormAsync(IFormCollection form) => Task.FromResult<IList<string>>(new List<string>());
    public Task<ProcessPaymentRequest> GetPaymentInfoAsync(IFormCollection form) => Task.FromResult(new ProcessPaymentRequest());
    public override string GetConfigurationPageUrl() => string.Empty;
    public Type GetPublicViewComponent() => typeof(CliqPaymentInfoViewComponent);
    public Task<string> GetPaymentMethodDescriptionAsync() => Task.FromResult("Pay with CliQ (JoPACC test environment). No real money is moved.");
    public bool SupportCapture => false;
    public bool SupportPartiallyRefund => false;
    public bool SupportRefund => false;
    public bool SupportVoid => false;
    public RecurringPaymentType RecurringPaymentType => RecurringPaymentType.NotSupported;
    public PaymentMethodType PaymentMethodType => PaymentMethodType.Redirection;
    public bool SkipPaymentInfo => false;
}

public class CliqPaymentInfoViewComponent : Nop.Web.Framework.Components.NopViewComponent
{
    public Microsoft.AspNetCore.Mvc.IViewComponentResult Invoke() => View("~/Plugins/Payments.OkazCliq/Views/PaymentInfo.cshtml");
}
