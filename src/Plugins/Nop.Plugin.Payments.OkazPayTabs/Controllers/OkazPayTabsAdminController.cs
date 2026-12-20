using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Nop.Services.Configuration;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Payments.OkazPayTabs.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class OkazPayTabsAdminController(ISettingService settings, IDataProtectionProvider protection) : BasePaymentController
{
    private const string Page = "~/Plugins/Payments.OkazPayTabs/Views/Configure.cshtml";
    [HttpGet]
    [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
    public async Task<IActionResult> Configure()
    {
        var s=await settings.LoadSettingAsync<OkazPayTabsSettings>();
        return View(Page,new ConfigurationModel(s.ProfileId,s.ConfirmedTestProfile,!string.IsNullOrWhiteSpace(s.ProtectedServerKey)));
    }
    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
    public async Task<IActionResult> Configure(int profileId, string? serverKey, bool confirmedTestProfile=false)
    {
        var s=await settings.LoadSettingAsync<OkazPayTabsSettings>();
        if (confirmedTestProfile && (profileId<=0 || (string.IsNullOrWhiteSpace(serverKey) && (string.IsNullOrWhiteSpace(s.ProtectedServerKey) || profileId!=s.ProfileId))))
            return View(Page,new ConfigurationModel(profileId,false,!string.IsNullOrWhiteSpace(s.ProtectedServerKey), Error:"Enter a valid Test Profile ID and its server key."));
        if (s.ProfileId!=profileId) s.ProtectedServerKey=null;
        s.ProfileId=profileId;
        s.ConfirmedTestProfile=confirmedTestProfile;
        if (!string.IsNullOrWhiteSpace(serverKey))
            s.ProtectedServerKey=protection.CreateProtector("OKAZ.PayTabs.Sandbox.ServerKey.v1").Protect(serverKey.Trim());
        await settings.SaveSettingAsync(s);
        ModelState.Clear();
        return View(Page,new ConfigurationModel(s.ProfileId,s.ConfirmedTestProfile,!string.IsNullOrWhiteSpace(s.ProtectedServerKey),Saved:true));
    }
}
