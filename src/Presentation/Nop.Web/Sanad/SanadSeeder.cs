using Nop.Core.Domain;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Cms;
using Nop.Core.Domain.Discounts;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Shipping;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Discounts;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Stores;
using Nop.Services.Topics;

namespace Nop.Web.Sanad;

public static class SanadSeeder
{
    public static async Task RunAsync(WebApplication app)
    {
        var root = app.Environment.ContentRootPath;
        var marker = Path.Combine(root, "App_Data", "sanad-seed-v1.completed");
        if (File.Exists(marker)) return;
        var assets = Path.Combine(root, "wwwroot", "media", "sanad");
        if (!File.Exists(Path.Combine(assets, "logo.png")) || SanadCatalog.Collections.Any(c => !File.Exists(Path.Combine(assets, $"{c.Key}-01.jpg")))) return;
        await using var scope = app.Services.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var categoryService = sp.GetRequiredService<ICategoryService>();
        var productService = sp.GetRequiredService<IProductService>();
        var pictures = sp.GetRequiredService<IPictureService>();
        var urls = sp.GetRequiredService<IUrlRecordService>();
        var settings = sp.GetRequiredService<ISettingService>();
        var stores = sp.GetRequiredService<IStoreService>();
        var topics = sp.GetRequiredService<ITopicService>();
        var discounts = sp.GetRequiredService<IDiscountService>();
        var existingCategories = await categoryService.GetAllCategoriesAsync(showHidden: true);
        var existingProducts = await productService.SearchProductsAsync(showHidden: true);
        var now = DateTime.UtcNow;
        // Keep sample records recoverable in the admin database; hide them from storefront.
        foreach (var c in existingCategories.Where(c => !SanadCatalog.Collections.Any(x => x.Name == c.Name) && c.Published))
        { c.Published = false; c.ShowOnHomepage = false; await categoryService.UpdateCategoryAsync(c); }
        foreach (var p in existingProducts.Where(p => !(p.Sku ?? "").StartsWith("SANAD-") && p.Published))
        { p.Published = false; p.ShowOnHomepage = false; await productService.UpdateProductAsync(p); }
        foreach (var collection in SanadCatalog.Collections)
        {
            var category = existingCategories.FirstOrDefault(c => c.Name == collection.Name);
            if (category == null)
            {
                var catPicture = await pictures.InsertPictureAsync(await File.ReadAllBytesAsync(Path.Combine(assets,$"{collection.Key}-01.jpg")), "image/jpeg", collection.Slug, collection.Name);
                category = new Category { Name = collection.Name, Description = $"<p>{collection.Description}</p>", MetaTitle = collection.Name + " | SANAD", MetaDescription = collection.Description, PictureId = catPicture.Id, CategoryTemplateId = 1, PageSize = 15, PageSizeOptions = "15,30,60", AllowCustomersToSelectPageSize = true, ShowOnHomepage = true, Published = true, DisplayOrder = Array.IndexOf(SanadCatalog.Collections, collection) + 1, CreatedOnUtc = now, UpdatedOnUtc = now };
                await categoryService.InsertCategoryAsync(category);
            }
            await urls.SaveSlugAsync(category, await urls.ValidateSeNameAsync(category, collection.Slug, collection.Name, true), 0);
            for (int i = 0; i < 15; i++)
            {
                var sku = SanadCatalog.Sku(collection,i);
                var p = await productService.GetProductBySkuAsync(sku);
                if (p != null) continue;
                p = new Product { Name = SanadCatalog.ProductName(collection,i), Sku = sku, ShortDescription = SanadCatalog.ShortDescription(collection,i), FullDescription = SanadCatalog.FullDescription(collection,i), MetaTitle = SanadCatalog.ProductName(collection,i) + " | SANAD", MetaDescription = SanadCatalog.ShortDescription(collection,i), ProductTypeId = (int)ProductType.SimpleProduct, ProductTemplateId = 1, VisibleIndividually = true, Published = true, ShowOnHomepage = i == 0, AllowCustomerReviews = true, IsShipEnabled = true, IsTaxExempt = true, Price = SanadCatalog.Price(collection,i), ManageInventoryMethodId=(int)ManageInventoryMethod.ManageStock, StockQuantity=20+i, DisplayStockAvailability=true, OrderMinimumQuantity=1, OrderMaximumQuantity=10, Weight=0.5m, Length=85m, Width=12m, Height=8m, CreatedOnUtc=now, UpdatedOnUtc=now };
                await productService.InsertProductAsync(p);
                await categoryService.InsertProductCategoryAsync(new ProductCategory { ProductId=p.Id, CategoryId=category.Id, DisplayOrder=i+1, IsFeaturedProduct=i==0 });
                await urls.SaveSlugAsync(p, await urls.ValidateSeNameAsync(p, "sanad-" + collection.Key + "-" + (i+1).ToString("00"), p.Name, true),0);
                var image = Path.Combine(assets,$"{collection.Key}-{i+1:00}.jpg");
                if (!File.Exists(image)) image = Path.Combine(assets,$"{collection.Key}-01.jpg");
                var pic = await pictures.InsertPictureAsync(await File.ReadAllBytesAsync(image), "image/jpeg", sku.ToLowerInvariant(), p.Name);
                await productService.InsertProductPictureAsync(new ProductPicture { ProductId=p.Id, PictureId=pic.Id, DisplayOrder=1 });
            }
        }
        var storeInfo=await settings.LoadSettingAsync<StoreInformationSettings>();
        storeInfo.DefaultStoreTheme="Ledger"; storeInfo.AllowCustomerToSelectTheme=false; storeInfo.StoreClosed=false;
        storeInfo.FacebookLink=""; storeInfo.XLink=""; storeInfo.YoutubeLink=""; storeInfo.InstagramLink="";
        var logo=await pictures.InsertPictureAsync(await File.ReadAllBytesAsync(Path.Combine(assets,"logo.png")), "image/png", "sanad-logo", "SANAD | سند");
        storeInfo.LogoPictureId=logo.Id; await settings.SaveSettingAsync(storeInfo);
        var english=(await sp.GetRequiredService<ILanguageService>().GetAllLanguagesAsync()).FirstOrDefault(l=>l.LanguageCulture.StartsWith("en"));
        foreach(var store in await stores.GetAllStoresAsync())
        { store.Name="SANAD | سند"; store.CompanyName="SANAD"; store.DefaultTitle="SANAD — Every step matters"; store.HomepageTitle="SANAD | Walking canes for everyday independence"; store.HomepageDescription="Discover carefully selected wooden, adjustable, quad and folding walking canes."; store.DefaultMetaDescription=store.HomepageDescription; if(english!=null)store.DefaultLanguageId=english.Id; await stores.UpdateStoreAsync(store); }
        var widget=await settings.LoadSettingAsync<WidgetSettings>(); widget.ActiveWidgetSystemNames.RemoveAll(x=>x.Contains("Swiper",StringComparison.OrdinalIgnoreCase)||x.Contains("Asyntai",StringComparison.OrdinalIgnoreCase)); await settings.SaveSettingAsync(widget);
        var shop=await settings.LoadSettingAsync<OrderSettings>(); shop.CheckoutDisabled=false; shop.AnonymousCheckoutAllowed=true; shop.OnePageCheckoutEnabled=true; await settings.SaveSettingAsync(shop);
        var pay=await settings.LoadSettingAsync<PaymentSettings>(); pay.ActivePaymentMethodSystemNames=["Payments.CheckMoneyOrder"]; await settings.SaveSettingAsync(pay);
        await settings.SetSettingAsync("checkmoneyorderpaymentsettings.descriptiontext", "Pay offline by check or money order. This is a demonstration store; no online card payment will be collected.");
        var shipping=await settings.LoadSettingAsync<ShippingSettings>(); shipping.ActiveShippingRateComputationMethodSystemNames=["Shipping.FixedByWeightByTotal"]; shipping.FreeShippingOverXEnabled=true; shipping.FreeShippingOverXValue=75m; await settings.SaveSettingAsync(shipping);
        var methods=await sp.GetRequiredService<IShippingMethodsService>().GetAllShippingMethodsAsync();
        for (int j=0;j<methods.Count;j++) await settings.SetSettingAsync($"ShippingRateComputationMethod.FixedByWeightByTotal.Rate.ShippingMethodId{methods[j].Id}",j==0?3m:5m+j);
        var disc=await discounts.GetAllDiscountsAsync();
        foreach(var d in new[]{new Discount { Name="SANAD Welcome 10%", CouponCode="SANAD10", UsePercentage=true, DiscountPercentage=10m }, new Discount { Name="SANAD 5 JOD voucher", CouponCode="SANAD5", UsePercentage=false, DiscountAmount=5m }})
        { if(disc.Any(x=>x.CouponCode==d.CouponCode))continue; d.DiscountTypeId=(int)DiscountType.AssignedToOrderSubTotal; d.RequiresCouponCode=true; d.IsActive=true; d.DiscountLimitationId=(int)DiscountLimitationType.Unlimited; await discounts.InsertDiscountAsync(d); }
        var pages=new Dictionary<string,(string title,string body)>{
           ["HomepageText"]=("Welcome to SANAD", "<p>Our collection brings together traditional craftsmanship and practical designs for daily life.</p>"),
           ["AboutUs"]=("Our story", "<p>SANAD means support. Inspired by the warmth of Jordanian heritage and the olive tree, our store celebrates dignity, comfort and everyday independence.</p><p>We offer wooden, adjustable, quad and folding walking canes so every shopper can explore a style that suits their preferences.</p>"),
           ["ShippingInfo"]=("Shipping & returns", "<p>For this student demonstration store, standard delivery is calculated at checkout and orders of 75 JOD or more qualify for free shipping.</p><p>Contact the store for return requests. Products must be unused and in their original packaging.</p>"),
           ["PrivacyInfo"]=("Privacy notice", "<p>We use account, order and delivery details to support the shopping experience. The local product recommendation assistant uses the search text for matching products and does not request medical or identity information.</p>"),
           ["ConditionsOfUse"]=("Conditions of use", "<p>SANAD is a demonstration e-commerce project. Prices and catalogue details are illustrative. Product selection assistance is informational and is not a substitute for professional mobility assessment.</p>")};
        foreach(var pair in pages){var t=await topics.GetTopicBySystemNameAsync(pair.Key); if(t==null)continue;t.Title=pair.Value.title;t.Body=pair.Value.body;t.Published=true;await topics.UpdateTopicAsync(t);}
        await File.WriteAllTextAsync(marker, $"SANAD initialized {DateTime.UtcNow:O}\n60 products, 4 categories, 2 vouchers");
        app.Logger.LogInformation("SANAD seed completed: 60 products, 4 categories, 2 vouchers");
    }
}
