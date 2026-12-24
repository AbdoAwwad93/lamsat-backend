# Lamsat Beauty Backend

ASP.NET Core 10 Web API, simple structure: Models, Services, Controllers. No Clean Architecture, no Repository pattern. Services use EF Core DbContext directly.

## Business model

- No stock. Catalog products are designs executed before and available to be made again on order.
- Custom requests are designs the customer brings; on acceptance they become orders.
- Deposit before production (default 50 percent of the price, overridable per product and in settings).
- Payments are manual: Vodafone Cash, InstaPay, cash on delivery for the remaining balance, cash. A payment counts only after the owner confirms it.

## Models

Category, Product (design), ProductImage, Customer, Order, CustomRequest, Payment, StoreSettings, AdminUser.

Order flow: PendingConfirmation, AwaitingDeposit, InProduction, ReadyForDelivery, Delivered, Cancelled.
Custom request flow: New, Contacted, Quoted, Accepted, Rejected, Withdrawn.

## Run locally

1. Create a PostgreSQL database.
2. Copy .env.example to .env next to the project file and put real values (database, Jwt__Key at least 32 bytes, and AdminSeed__Email/AdminSeed__Password until the first Owner is created). ASP.NET Core Identity enforces a seed password of at least 8 characters with an uppercase letter, a number, and a non-alphanumeric character. Set AllowedHosts to the API hostname in production. If hosted behind a reverse proxy, set ForwardedHeaders__KnownProxies__0 to that trusted proxy's IP; do not trust forwarded headers from arbitrary clients. .env is gitignored, never commit it. Real environment variables, when set, win over .env values, so hosting panels can supply the same keys directly.
3. `dotnet restore`
4. `dotnet build`
5. `dotnet ef database update` to apply the checked-in migrations, including the ASP.NET Core Identity schema.
6. Run with `ASPNETCORE_ENVIRONMENT=Development`, then open /openapi/v1.json. On first run, if no admin exists, the Owner account is created from the AdminSeed values in .env; after that the seed is ignored. Outside Development, startup requires a non-wildcard AllowedHosts value.

## Neon object storage

Product images are uploaded to Neon Object Storage using its S3-compatible endpoint. Set the four `AWS_*` values and `NeonStorage__Bucket` in `.env` from the Neon storage credentials for the production branch; the API does not fall back to local disk. The bucket must be created with `public_read` access because product image URLs are served publicly. Choose this access level when creating the bucket; Neon does not allow changing a bucket's access level later. The API only uploads and deletes objects, so its storage credential should have write access. Storage configuration is validated when an image operation runs, not at application startup.

## Endpoints so far

Public: GET /api/categories, GET /api/products, GET /api/products/{slug}, GET /api/settings, POST /api/orders, POST /api/custom-requests.
Admin: POST /api/admin/auth/login, POST /api/admin/auth/refresh, POST /api/admin/auth/logout, GET /api/admin/orders, PATCH /api/admin/orders/{id}/status, POST /api/admin/orders/{id}/payments, POST /api/admin/payments/{id}/confirm, GET /api/admin/custom-requests, PATCH /api/admin/custom-requests/{id}/status, POST /api/admin/custom-requests/{id}/quote, POST /api/admin/custom-requests/{id}/convert, GET/POST /api/admin/products, PUT/DELETE /api/admin/products/{id}, POST /api/admin/products/{id}/images, DELETE /api/admin/products/images/{imageId}, POST /api/admin/categories, PUT/DELETE /api/admin/categories/{id}, GET/PUT /api/admin/settings.

Next: first build and migrations, backend hosting and database, wiring the frontend admin dashboard to the admin endpoints, and entering the real products, photos and WhatsApp number.
