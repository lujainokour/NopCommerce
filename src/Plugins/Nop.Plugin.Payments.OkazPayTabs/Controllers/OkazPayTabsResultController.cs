using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Payments;
using Nop.Services.Configuration;
using Nop.Services.Directory;
using Nop.Services.Orders;
using Nop.Web.Controllers;

namespace Nop.Plugin.Payments.OkazPayTabs.Controllers;

public class OkazPayTabsResultController(ISettingService settings,IDataProtectionProvider protection,
    ICurrencyService currencies,CurrencySettings currencySettings,IOrderService orders,IOrderProcessingService processing) : BasePublicController
{
    private static readonly SemaphoreSlim Sync=new(1,1);
    private async Task<bool> VerifyAsync(Guid orderGuid)
    {
        await Sync.WaitAsync();
        try
        {
            var order=await orders.GetOrderByGuidAsync(orderGuid);
            if (order==null || order.PaymentMethodSystemName!=PayTabsGateway.SystemName) return false;
            if (order.PaymentStatus==PaymentStatus.Paid) return true;
            if (!processing.CanMarkOrderAsPaid(order) || order.PaymentStatus!=PaymentStatus.Pending) return false;
            var gateway=new PayTabsGateway(settings,protection,currencies,currencySettings);
            if (!await gateway.IsApprovedAsync(order)) return false;
            order.AuthorizationTransactionResult="MEPS sandbox sale verified against PayTabs";
            order.CaptureTransactionId=order.AuthorizationTransactionId;
            await orders.UpdateOrderAsync(order);
            await processing.MarkOrderAsPaidAsync(order);
            return true;
        }
        catch { return false; }
        finally { Sync.Release(); }
    }

    // The browser POST is only a trigger. Its status parameters are never trusted.
    [AcceptVerbs("GET","POST")]
    [IgnoreAntiforgeryToken]
    [Route("okaz/paytabs/return/{orderGuid:guid}")]
    public async Task<IActionResult> Return(Guid orderGuid)
    {
        var paid=await VerifyAsync(orderGuid);
        return View("~/Plugins/Payments.OkazPayTabs/Views/Result.cshtml",paid);
    }

    // The callback uses the same independent transaction query and works on a reachable HTTPS store.
    [HttpPost]
    [IgnoreAntiforgeryToken]
    [Route("okaz/paytabs/callback/{orderGuid:guid}")]
    public async Task<IActionResult> Callback(Guid orderGuid)
    {
        return await VerifyAsync(orderGuid) ? Ok() : StatusCode(409);
    }
}
