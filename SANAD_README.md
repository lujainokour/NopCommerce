# SANAD — Every step matters

## Run locally
1. Open `src/NopCommerce.sln` from the full NopCaneStore project folder in Visual Studio.
2. Select Nop.Web as startup project. Run the HTTPS project profile (Ctrl+F5).
3. Browse https://localhost:59579/ (use the HTTPS URL displayed by Visual Studio if different).
4. Admin: https://localhost:59579/admin using the administrator account configured during nopCommerce installation.
5. The homepage includes the supplied MP4 video, four collections and the AI product finder.

## Catalog and AI
- Four categories, 15 products each (60 products total). Unique SKUs, concept photos, illustrative JOD prices, stock and descriptions.
- The assistant is a locally trained multinomial Naive Bayes intent classifier with English and Arabic examples. It ranks real store products by matched category, budget and availability. It does not call an external AI service or offer clinical advice.
- Example: "I need a folding cane for travel", budget 35 JOD. Try Arabic too.
- The original sample catalog is unpublished, not deleted.

## Test
- Use SANAD10 for 10% off the subtotal or SANAD5 for 5 JOD off.
- Demonstration order #1001 was successfully placed. 22.900 JOD item, 2.290 JOD discount, 3.000 JOD ground shipping, 23.610 JOD total.
- Guest checkout and offline check/money-order payment are enabled. There is no real card processing or delivery.

## Customizations backup
The ZIP contains the changed source files, theme head, CSS, generated logo, all 60 concept product images and homepage MP4. It is not an independent distribution of nopCommerce. The full runnable local source is NopCaneStore.

For another computer, obtain nopCommerce 5.00.2, install the compatible Ledger theme and relevant plugins, and configure a new dedicated SQL database using the usual nopCommerce installation flow. Back up the existing database before using the seed on it: SANAD's initial seed unpublishes previously published non-SANAD catalog products, updates store and checkout settings, and creates the demo catalog. The local marker in App_Data prevents rerunning the seed on the current installed store. Do not copy database credentials or sample/private customers to a submission archive. A fresh install should be launched once to finish nopCommerce installation and restarted to initialize SANAD.

## Presentation
Open the seven-slide English SANAD presentation in ChatGPT. The included speaker script is intended to accompany the presentation and live demo.
Refinement: the compact responsive header keeps account, wishlist, compare, search and cart functions. The live demo database has the stock Apple, HP and Nike manufacturer records unpublished; if recreating on a clean sample database, unpublish these three under Catalog > Manufacturers. No records were deleted.
