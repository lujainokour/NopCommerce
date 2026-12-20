using Microsoft.AspNetCore.Mvc;
using Nop.Core.Domain.Payments;
using Nop.Services.Orders;
using Nop.Web.Controllers;

namespace Nop.Plugin.Payments.OkazCliq.Controllers;

public class OkazCliqResultController(IOrderService orders, IOrderProcessingService processing) : BasePublicController
{
    private static readonly SemaphoreSlim Sync = new(1, 1);

    private async Task<bool> VerifyAsync(Guid orderGuid)
    {
        await Sync.WaitAsync();
        try
        {
            var order = await orders.GetOrderByGuidAsync(orderGuid);
            if (order == null || order.PaymentMethodSystemName != CliqGateway.SystemName) return false;
            if (order.PaymentStatus == PaymentStatus.Paid) return true;
            if (!processing.CanMarkOrderAsPaid(order) || order.PaymentStatus != PaymentStatus.Pending) return false;
            if (!await CliqGateway.IsAcceptedAsync(order)) return false;
            order.AuthorizationTransactionResult = "CliQ sandbox payment accepted by JoPACC (no real money)";
            order.CaptureTransactionId = order.AuthorizationTransactionId;
            await orders.UpdateOrderAsync(order);
            await processing.MarkOrderAsPaidAsync(order);
            return true;
        }
        catch { return false; }
        finally { Sync.Release(); }
    }

    [AcceptVerbs("GET", "POST")]
    [IgnoreAntiforgeryToken]
    [Route("okaz/cliq/return/{orderGuid:guid}")]
    public async Task<IActionResult> Return(Guid orderGuid)
    {
        var paid = await VerifyAsync(orderGuid);
        return View("~/Plugins/Payments.OkazCliq/Views/Result.cshtml", paid);
    }
}
