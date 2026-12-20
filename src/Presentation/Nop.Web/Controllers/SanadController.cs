using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Nop.Services.Catalog;
using Nop.Web.Sanad;

namespace Nop.Web.Controllers;

public class SanadController : BasePublicController
{
    private readonly IProductService _products;
    public SanadController(IProductService products) => _products=products;
    private static readonly Dictionary<string,string[]> Training = new()
    {
        ["wood"]=["wooden olive wood natural handcrafted traditional classic style artisan", "walnut cedar oak grain carving heritage brown elegant handmade", "gift for grandparent vintage classic wood", "خشب خشبية زيتون تراث طبيعي كلاسيكي هدية"],
        ["adjust"]=["adjustable height fit lightweight daily everyday aluminium aluminum adjustable length", "height adjustment telescopic grip light practical everyday", "tall short height budget simple walking cane", "طول قابل تعديل خفيف يومية ارتفاع ألمنيوم"],
        ["quad"]=["wide base four feet quad four point base larger footprint", "four legged wide stable base broad base quad", "four rubber feet compact base", "رباعية اربع أربع قاعدة قواعد واسعة أربعة أرجل ثبات ثابت ثابتة استقرار توازن"],
        ["fold"]=["folding collapsible travel portable compact pack bag trip", "foldable travel holiday suitcase compact storage folding", "collapsible cane carry portable small travel", "طي قابلة للسفر سفر حقيبة محمولة صغيرة تنطوي"]
    };
    private static string Norm(string w)=>w.Replace('أ','ا').Replace('إ','ا').Replace('آ','ا').Replace('ة','ه').Replace('ى','ي');
    private static IEnumerable<string> Forms(string w)
    {
        w=Norm(w); yield return w;
        if(w.Length>3&&w.Any(ch=>ch>='\u0600'&&ch<='\u06FF')) // Arabic: also try without common prefixes (ال، ب، ل، و، لل)
        {
            foreach(var pre in new[]{"لل","ال","ب","ل","و","ف"}) if(w.StartsWith(pre)&&w.Length-pre.Length>=3) yield return w[pre.Length..];
        }
    }
    private static string[] Tokens(string s)=>Regex.Matches(s.ToLowerInvariant(), @"[\p{L}\p{N}]+").SelectMany(x=>Forms(x.Value)).ToArray();
    private sealed record Faq(string[] Keys,string Reply,(string Text,string Url)[] Links);
    private static readonly Faq[] Faqs=
    {
        new(new[]{"hello","hi","hey","good morning","good evening","مرحبا","اهلا","هلا","السلام","صباح","مساء"},"Hello! I'm the OKAZ assistant. Ask me about delivery, payment, vouchers, our collections or your custom cane, or tell me what kind of cane you need.",new (string,string)[0]),
        new(new[]{"thanks","thank","thx","شكرا","يعطيك","مشكور"},"You're welcome! Anything else I can help with?",new (string,string)[0]),
        new(new[]{"deliver","delivery","shipping","ship","shipment","arrive","days","توصيل","شحن","يوصل","توصل","التوصيل","الشحن"},"Ground shipping is 3 JOD, Next Day Air is 6 JOD and 2nd Day Air is 7 JOD. Delivery is free on orders over 75 JOD.",new[]{("Shipping & returns","/shipping-returns")}),
        new(new[]{"pay","payment","paying","cash","cliq","card","visa","دفع","الدفع","ادفع","كاش","كليك","بطاقه","فيزا","استلام"},"You can pay in two ways: Cash on delivery, or CliQ (a test payment through the JoPACC sandbox, where no real money is moved).",new (string,string)[0]),
        new(new[]{"voucher","coupon","discount","code","promo","offer","sale","خصم","كوبون","قسيمه","عرض","كود","تخفيض"},"Use code OKAZ10 for 10% off, or OKAZ5 for 5 JOD off. Enter the code in your cart before checkout.",new[]{("Open my cart","/cart")}),
        new(new[]{"custom","signature","design","engrave","personal","own cane","تصميم","صمم","اصمم","تصميمي","خاصه","مخصصه","نقش"},"OKAZ Signature lets you design your own cane: choose the material and finish. Prices start from 29.90 JOD.",new[]{("Design your cane","/okaz-signature")}),
        new(new[]{"categories","collections","collection","types","range","catalog","فئات","اقسام","انواع","مجموعات","منتجات"},"We have 4 collections with 15 models each: Wooden, Adjustable, Quad and Folding canes. Prices start from 19.90 JOD.",new[]{("Wooden","/wooden-canes"),("Adjustable","/adjustable-canes"),("Quad","/quad-canes"),("Folding","/folding-canes")}),
        new(new[]{"return","refund","exchange","warranty","استرجاع","ارجاع","استبدال","كفاله","ضمان"},"For returns and exchanges, please read our Shipping & returns page, or contact us and we will help.",new[]{("Shipping & returns","/shipping-returns"),("Contact us","/contactus")}),
        new(new[]{"contact","phone","email","call","support","help","human","تواصل","اتصال","رقم","هاتف","دعم","مساعده","موظف"},"You can reach the OKAZ team through our contact page.",new[]{("Contact us","/contactus")}),
        new(new[]{"track","order","status","orders","طلب","طلبي","طلبات","تتبع"},"You can see your orders and their status in My account, under Orders. Guests can contact us with their order number.",new[]{("My orders","/order/history"),("Contact us","/contactus")}),
        new(new[]{"price","prices","cheap","cheapest","cost","expensive","how much","سعر","اسعار","كم","ارخص","رخيص","تكلفه"},"Canes start from 19.90 JOD (Adjustable). Tell me your budget, for example \"folding cane under 30\", and I will suggest models.",new (string,string)[0]),
        new(new[]{"who","about","okaz","what are you","bot","assistant","مين","انت","عن المتجر","اوكاز"},"OKAZ is an online store for walking canes inspired by Jordanian heritage. I'm its shopping assistant: I answer store questions and suggest canes by need and budget.",new (string,string)[0]),
        new(new[]{"pain","hurt","hurts","knee","back","doctor","توجعني","بتوجعني","يوجعني","ركبتي","ظهري","doctor","medical","injury","surgery","arthritis","diagnose","الم","وجع","دكتور","طبيب","اصابه","عمليه","علاج"},"I can't give medical advice. For which cane suits your condition, please ask a doctor or physiotherapist. I can still show you models by style and budget.",new (string,string)[0]),
    };
    private static readonly string[] ArReplies=
    {
        "أهلاً! أنا مساعد OKAZ. اسألني عن التوصيل أو الدفع أو أكواد الخصم أو مجموعاتنا أو تصميم عكازتك، أو احكيلي شو نوع العكاز اللي بدك إياه.",
        "العفو! في إشي ثاني بقدر أساعدك فيه؟",
        "الشحن الأرضي 3 دنانير، وشحن اليوم التالي 6 دنانير، وشحن اليومين 7 دنانير. والتوصيل مجاني للطلبات فوق 75 دينار.",
        "عندك طريقتين للدفع: الدفع كاش عند الاستلام، أو CliQ (دفع تجريبي عبر JoPACC sandbox ما بتنسحب فيه فلوس حقيقية).",
        "استخدم الكود OKAZ10 لخصم 10%، أو OKAZ5 لخصم 5 دنانير. أدخل الكود في السلة قبل إتمام الطلب.",
        "OKAZ Signature بتخليك تصمم عكازتك بنفسك: بتختار الخامة واللون. الأسعار بتبدأ من 29.90 دينار.",
        "عندنا 4 مجموعات، في كل وحدة 15 موديل: خشبية، قابلة للتعديل، رباعية القاعدة، وقابلة للطي. الأسعار بتبدأ من 19.90 دينار.",
        "للإرجاع والاستبدال شوف صفحة Shipping & returns، أو تواصل معنا وبنساعدك.",
        "بتقدر تتواصل مع فريق OKAZ من صفحة اتصل بنا.",
        "بتقدر تشوف طلباتك وحالتها من حسابي ثم الطلبات. وإذا كنت زائر، تواصل معنا ومعك رقم الطلب.",
        "العكازات بتبدأ من 19.90 دينار (القابلة للتعديل). احكيلي ميزانيتك، مثلاً \"عكاز قابل للطي أقل من 30\"، وبقترح عليك موديلات.",
        "OKAZ متجر إلكتروني للعكازات مستوحى من التراث الأردني. أنا مساعد التسوق: بجاوب على أسئلة المتجر وبقترح عكازات حسب احتياجك وميزانيتك.",
        "ما بقدر أعطي نصيحة طبية. لتعرف أي عكاز بناسب حالتك اسأل طبيب أو أخصائي علاج طبيعي. بس بقدر أعرض عليك موديلات حسب الشكل والميزانية.",
    };
    private static readonly string[] ProductWords={"wood","wooden","adjust","adjustable","height","quad","fold","folding","travel","lightweight","grip","base","legs","feet","stable","walnut","olive","خشب","خشبيه","طول","رباعيه","طي","سفر","ثبات","عكاز","عكازه","عكازات","cane","canes","recommend","suggest","need","looking","اقترح","بدي","ابحث","محتاج"};
    [HttpGet]
    [Route("okaz/chat")]
    public async Task<IActionResult> Chat(string q="")
    {
        q=(q??"").Trim(); if(q.Length>240)q=q[..240];
        if(q.Length<2)return Json(new{reply="Ask me anything about OKAZ, or describe the cane you need.",items=Array.Empty<object>(),links=Array.Empty<object>()});
        var isAr=q.Any(c=>c>='\u0600'&&c<='\u06FF'); var words=Tokens(q).ToHashSet(); var lower=Norm(q.ToLowerInvariant());
        int Score(IEnumerable<string> keys)=>keys.Count(k=>{k=Norm(k); return k.Contains(' ')?lower.Contains(k):words.Contains(k);});
        var best=Faqs.Select(f=>(f,s:Score(f.Keys))).OrderByDescending(x=>x.s).First();
        var product=Score(ProductWords);
        decimal? budget=null; var m=Regex.Match(q,@"(\d{1,4}(?:[.,]\d{1,2})?)\s*(?:jod|jd|دينار|د\.?ا)?",RegexOptions.IgnoreCase);
        if(m.Success&&(product>0||q.ToLowerInvariant().Contains("under")||q.Contains("اقل")||q.Contains("budget"))&&decimal.TryParse(m.Groups[1].Value.Replace(',','.'),System.Globalization.NumberStyles.Any,System.Globalization.CultureInfo.InvariantCulture,out var b)&&b>=5)budget=b;
        // a clear question (delivery, payment, voucher ...) wins unless the sentence is mostly about choosing a cane
        if(best.s>0&&(product==0||best.s>=product)&&!(product>=2&&best.f.Keys.Contains("hello")))
            return Json(new{reply=isAr?ArReplies[Array.IndexOf(Faqs,best.f)]:best.f.Reply,items=Array.Empty<object>(),links=best.f.Links.Select(l=>new{text=l.Text,url=l.Url})});
        var (message,items)=await MatchAsync(q,budget);
        if(isAr)message=items.Count==0?"ما لقيت موديلات متوفرة ضمن ميزانيتك. جرّب ميزانية أعلى أو تصفح المجموعات.":product==0?"هذه موديلات متوفرة للبداية. احكيلي أكثر: خشبي، قابل للتعديل، رباعي القاعدة أو للسفر؟":"هذه أقرب الموديلات المتوفرة لطلبك:";
        return Json(new{reply=message,items,links=Array.Empty<object>()});
    }
    [HttpGet]
    [Route("sanad/assistant")]
    [Route("okaz/assistant")]
    public async Task<IActionResult> Assistant(string q="", decimal? budget=null)
    {
        q=(q??"").Trim(); if(q.Length>240)q=q[..240];
        if(q.Length<2)return Json(new{message="Describe your preferred cane style or features so OKAZ can match your request.",items=Array.Empty<object>()});
        var (message,items)=await MatchAsync(q,budget);
        return Json(new{message,items});
    }
    private async Task<(string message,List<object> items)> MatchAsync(string q, decimal? budget)
    {
        var words=Tokens(q); var corpus=Training.ToDictionary(k=>k.Key,v=>v.Value.SelectMany(Tokens).ToArray());
        var vocab=corpus.Values.SelectMany(x=>x).Distinct().ToHashSet(); var known=words.Where(vocab.Contains).ToArray();
        var scores=corpus.ToDictionary(k=>k.Key,v=>known.Sum(w=>Math.Log((v.Value.Count(x=>x==w)+1d)/(v.Value.Length+vocab.Count))));
        var ordered=SanadCatalog.Collections.OrderByDescending(c=>scores[c.Key]).ToArray();
        var candidates=new List<object>();
        foreach(var c in ordered)
        {
            var models=Enumerable.Range(0,15).OrderByDescending(i=>Tokens(c.Models[i]).Intersect(words).Count()).ThenBy(i=>SanadCatalog.Price(c,i));
            foreach(var i in models)
            {
                var p=await _products.GetProductBySkuAsync(SanadCatalog.Sku(c,i));
                if(p==null || !p.Published || p.Deleted || p.StockQuantity<1 || (budget.HasValue && p.Price>budget.Value))continue;
                candidates.Add(new{name=p.Name,price=p.Price,category=c.Name,description=p.ShortDescription,url=$"/okaz-{c.Key}-{i+1:00}",image=$"/media/sanad/{c.Key}-{i+1:00}.jpg"});
                if(candidates.Count>=3)break;
            }
            if(candidates.Count>=3)break;
        }
        string message=candidates.Count==0?"No available products match your budget. Try increasing it or browsing the collection.":known.Length==0?"Here are available entry-level options. Try mentioning wood, adjustable height, four-point base or travel for a more specific match.":$"Based on your preferences, the closest collection is {ordered[0].Name}. Here are available models within your selected budget.";
        return (message,candidates);
    }
}
