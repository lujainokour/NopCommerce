using Nop.Core.Domain;
using Nop.Core.Domain.Catalog;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Discounts;
using Nop.Services.Media;
using Nop.Services.Seo;
using Nop.Services.Stores;
using Nop.Services.Topics;

namespace Nop.Web.Sanad;

/// <summary>OKAZ brand migration and a native nopCommerce configurable product.</summary>
public static class OkazSeeder
{
    private record Finish(string Name, string File, decimal Extra, string Code, string Description);
    private record Material(string Name, decimal Extra, string Code, string Description, Finish[] Finishes);
    private static readonly Material[] Materials =
    [
        new("Solid oak wood",0m,"OAK","Natural grain and a warm tactile finish.",
        [
            new("Honey oak","okaz-01.jpg",0m,"HONEY","Natural honey grain"),
            new("Smoked oak","okaz-02.jpg",2m,"SMOKE","Dark smoked woodgrain"),
            new("Carved oak","okaz-03.jpg",4m,"CARVED","Pale oak with a carved wave motif")
        ]),
        new("Lightweight aluminum",5m,"ALU","A slim metallic look with a brushed or satin finish.",
        [
            new("Brushed silver","okaz-04.jpg",0m,"SILVER","Fine silver brushing"),
            new("Midnight blue","okaz-05.jpg",2m,"BLUE","Blue anodized metal"),
            new("Forest satin","okaz-06.jpg",4m,"GREEN","Forest-green satin metal")
        ]),
        new("Exposed carbon fiber",20m,"CF","Distinctive visible woven twill finish.",
        [
            new("Graphite twill","okaz-07.jpg",0m,"GRAPHITE","Traditional black woven pattern"),
            new("Ocean twill","okaz-08.jpg",2m,"OCEAN","Blue-black woven pattern"),
            new("Crimson twill","okaz-09.jpg",4m,"CRIMSON","Burgundy-red woven pattern")
        ])
    ];

    public static async Task RunAsync(WebApplication app)
    {
        var root=app.Environment.ContentRootPath;
        var baseMarker=Path.Combine(root,"App_Data","sanad-seed-v1.completed");
        if (!File.Exists(baseMarker)) return;
        var brandMarker=Path.Combine(root,"App_Data","okaz-brand-v1.completed");
        var studioMarker=Path.Combine(root,"App_Data","okaz-studio-v1.completed");
        if(File.Exists(brandMarker)&&File.Exists(studioMarker))return;
        var assets=Path.Combine(root,"wwwroot","media","sanad");
        await using var scope=app.Services.CreateAsyncScope();
        var sp=scope.ServiceProvider;
        var products=sp.GetRequiredService<IProductService>();
        var pictures=sp.GetRequiredService<IPictureService>();
        var urls=sp.GetRequiredService<IUrlRecordService>();
        var settings=sp.GetRequiredService<ISettingService>();
        if (!File.Exists(brandMarker)&&File.Exists(Path.Combine(assets,"okaz-logo.png")))
        {
            var logo=await pictures.InsertPictureAsync(await File.ReadAllBytesAsync(Path.Combine(assets,"okaz-logo.png")),"image/png","okaz-logo","OKAZ");
            var storeInfo=await settings.LoadSettingAsync<StoreInformationSettings>();
            storeInfo.LogoPictureId=logo.Id;
            await settings.SaveSettingAsync(storeInfo);
            var stores=sp.GetRequiredService<IStoreService>();
            foreach(var store in await stores.GetAllStoresAsync())
            {
                store.Name="OKAZ";store.CompanyName="OKAZ";
                store.DefaultTitle="OKAZ - Every step matters";
                store.HomepageTitle="OKAZ | Walking canes for everyday independence";
                store.HomepageDescription="Explore walking canes and design a personalized finish with OKAZ.";
                store.DefaultMetaDescription=store.HomepageDescription;
                await stores.UpdateStoreAsync(store);
            }
            var topics=sp.GetRequiredService<ITopicService>();
            foreach(var key in new[]{"HomepageText","AboutUs","ShippingInfo","PrivacyInfo","ConditionsOfUse"})
            {
                var t=await topics.GetTopicBySystemNameAsync(key);
                if(t==null)continue;
                t.Title=t.Title?.Replace("SANAD","OKAZ");
                t.Body=t.Body?.Replace("SANAD means support.","OKAZ celebrates individual style and everyday independence.").Replace("SANAD","OKAZ");
                await topics.UpdateTopicAsync(t);
            }
            var categories=sp.GetRequiredService<ICategoryService>();
            foreach(var category in (await categories.GetAllCategoriesAsync(showHidden:true)).Where(c=>SanadCatalog.Collections.Any(x=>x.Name==c.Name)))
            {
                category.MetaTitle=category.Name+" | OKAZ";
                await categories.UpdateCategoryAsync(category);
            }
            foreach(var c in SanadCatalog.Collections)
            for(int i=0;i<15;i++)
            {
                var oldSku=$"SANAD-{c.Key.ToUpperInvariant()}-{i+1:00}";
                var p=await products.GetProductBySkuAsync(oldSku)??await products.GetProductBySkuAsync(SanadCatalog.Sku(c,i));
                if(p==null)continue;
                p.Sku=SanadCatalog.Sku(c,i);
                p.ShortDescription=SanadCatalog.ShortDescription(c,i);
                p.FullDescription=SanadCatalog.FullDescription(c,i);
                p.MetaTitle=p.Name+" | OKAZ";p.MetaDescription=p.ShortDescription;
                p.UpdatedOnUtc=DateTime.UtcNow;
                await products.UpdateProductAsync(p);
                await urls.SaveSlugAsync(p,await urls.ValidateSeNameAsync(p,$"okaz-{c.Key}-{i+1:00}",p.Name,true),0);
            }
            var ds=sp.GetRequiredService<IDiscountService>();
            foreach(var d in (await ds.GetAllDiscountsAsync()).Where(d=>d.CouponCode=="SANAD10"||d.CouponCode=="SANAD5"))
            {
                d.CouponCode=d.CouponCode.Replace("SANAD","OKAZ");d.Name=d.Name.Replace("SANAD","OKAZ");await ds.UpdateDiscountAsync(d);
            }
            var manufacturers=sp.GetRequiredService<IManufacturerService>();
            foreach(var m in (await manufacturers.GetAllManufacturersAsync(showHidden:true)).Where(m=>m.Published&&new[]{"Apple","HP","Nike"}.Contains(m.Name)))
            {m.Published=false;await manufacturers.UpdateManufacturerAsync(m);}
            await File.WriteAllTextAsync(brandMarker,"OKAZ brand migrated "+DateTime.UtcNow.ToString("O"));
        }

        if(File.Exists(studioMarker)||Materials.SelectMany(m=>m.Finishes).Any(f=>!File.Exists(Path.Combine(assets,f.File))))return;
        var catalog=await settings.LoadSettingAsync<CatalogSettings>();catalog.AjaxProcessAttributeChange=true;await settings.SaveSettingAsync(catalog);
        var attributes=sp.GetRequiredService<IProductAttributeService>();
        var parser=sp.GetRequiredService<IProductAttributeParser>();
        var product=await products.GetProductBySkuAsync("OKAZ-STUDIO");
        if(product==null)
        {
            product=new Product { Name="OKAZ Signature | Design your cane",Sku="OKAZ-STUDIO",
                ShortDescription="Make it yours. Choose your material, then select a distinctive color and finish. Your preview and price update with every choice.",
                FullDescription="<h3>Designed around your style</h3><p>Choose solid oak, lightweight aluminum or exposed carbon fiber. Each has three distinct finish concepts, from natural woodgrain to brushed metal and visible woven carbon.</p><p>All pictured options are illustrative design concepts for this demonstration store. Ask a qualified mobility professional about an appropriate cane type and fit.</p>",
                MetaTitle="Design your cane | OKAZ Signature",MetaDescription="Choose your walking cane material, color and finish.",
                ProductTypeId=(int)ProductType.SimpleProduct,ProductTemplateId=1,VisibleIndividually=true,Published=true,ShowOnHomepage=false,AllowCustomerReviews=true,
                IsShipEnabled=true,IsTaxExempt=true,Price=29.90m,ManageInventoryMethodId=(int)ManageInventoryMethod.ManageStockByAttributes,
                AllowAddingOnlyExistingAttributeCombinations=true,DisplayStockAvailability=true,DisplayStockQuantity=false,OrderMinimumQuantity=1,OrderMaximumQuantity=10,
                Weight=0.5m,Length=85m,Width=12m,Height=8m,CreatedOnUtc=DateTime.UtcNow,UpdatedOnUtc=DateTime.UtcNow };
            await products.InsertProductAsync(product);
        }
        await urls.SaveSlugAsync(product,await urls.ValidateSeNameAsync(product,"okaz-signature",product.Name,true),0);

        async Task<ProductAttributeMapping> Mapping(string name,string description,string prompt,AttributeControlType control,int order,string condition=null)
        {
            var attr=(await attributes.GetAllProductAttributesAsync(name)).FirstOrDefault(a=>a.Name==name);
            if(attr==null){attr=new ProductAttribute{Name=name,Description=description};await attributes.InsertProductAttributeAsync(attr);}
            var map=(await attributes.GetProductAttributeMappingsByProductIdAsync(product.Id)).FirstOrDefault(a=>a.ProductAttributeId==attr.Id);
            if(map==null){map=new ProductAttributeMapping{ProductId=product.Id,ProductAttributeId=attr.Id,TextPrompt=prompt,IsRequired=true,AttributeControlTypeId=(int)control,DisplayOrder=order,ConditionAttributeXml=condition};await attributes.InsertProductAttributeMappingAsync(map);}
            return map;
        }
        async Task<ProductAttributeValue> Value(ProductAttributeMapping map,string name,decimal extra,int order,bool selected,int picId=0)
        {
            var v=(await attributes.GetProductAttributeValuesAsync(map.Id)).FirstOrDefault(x=>x.Name==name);
            if(v==null){v=new ProductAttributeValue{ProductAttributeMappingId=map.Id,Name=name,AttributeValueTypeId=(int)AttributeValueType.Simple,PriceAdjustment=extra,Quantity=1,DisplayOrder=order,IsPreSelected=selected,ImageSquaresPictureId=picId};await attributes.InsertProductAttributeValueAsync(v);}
            return v;
        }
        var materialMap=await Mapping("OKAZ Material","Choose the cane construction.","1. Choose your material",AttributeControlType.RadioList,1);
        var order=0;
        var existingPictures=await products.GetProductPicturesByProductIdAsync(product.Id);
        foreach(var material in Materials)
        {
            var materialValue=await Value(materialMap,material.Name,material.Extra,order,order==0);
            var condition=parser.AddProductAttribute("",materialMap,materialValue.Id.ToString());
            var finishMap=await Mapping("OKAZ "+material.Code+" finish",material.Description,"2. Choose color and finish",AttributeControlType.ImageSquares,2+order,condition);
            for(int i=0;i<material.Finishes.Length;i++)
            {
                var f=material.Finishes[i];var sku="OKAZ-STUDIO-"+material.Code+"-"+f.Code;
                var imageOrder=order*3+i;
                var pp=existingPictures.FirstOrDefault(p=>p.DisplayOrder==imageOrder);
                int picId;
                if(pp==null)
                {
                    var img=await pictures.InsertPictureAsync(await File.ReadAllBytesAsync(Path.Combine(assets,f.File)),"image/jpeg",sku.ToLowerInvariant(),f.Name+" "+material.Name+" walking cane");
                    picId=img.Id;await products.InsertProductPictureAsync(new ProductPicture{ProductId=product.Id,PictureId=picId,DisplayOrder=imageOrder});
                }
                else picId=pp.PictureId;
                var v=await Value(finishMap,f.Name+" — "+f.Description,f.Extra,i,i==0,picId);
                if(!(await attributes.GetProductAttributeValuePicturesAsync(v.Id)).Any(x=>x.PictureId==picId))
                    await attributes.InsertProductAttributeValuePictureAsync(new ProductAttributeValuePicture{ProductAttributeValueId=v.Id,PictureId=picId});
                var xml=parser.AddProductAttribute(condition,finishMap,v.Id.ToString());
                if(await attributes.GetProductAttributeCombinationBySkuAsync(sku)==null)
                {
                    var combination=new ProductAttributeCombination{ProductId=product.Id,AttributesXml=xml,StockQuantity=12,AllowOutOfStockOrders=false,Sku=sku,NotifyAdminForQuantityBelow=2};
                    await attributes.InsertProductAttributeCombinationAsync(combination);
                    await attributes.InsertProductAttributeCombinationPictureAsync(new ProductAttributeCombinationPicture{ProductAttributeCombinationId=combination.Id,PictureId=picId});
                }
            }
            order++;
        }
        await File.WriteAllTextAsync(studioMarker,"OKAZ Signature initialized: 3 materials, 9 purchasable finishes "+DateTime.UtcNow.ToString("O"));
        app.Logger.LogInformation("OKAZ Signature initialized with 3 materials and 9 finish combinations");
    }
}
