# Lamsat Beauty Backend

ASP.NET Core 10 Web API, simple structure: Models, Services, Controllers. No Clean Architecture, no Repository pattern. Services use EF Core DbContext directly.

## Business model

- No stock. Catalog products are designs executed before and available to be made again on order.
- Custom requests are designs the customer brings; on acceptance they become orders.
- Deposit before production (default 50 percent of the price, overridable per product and in settings).
- Payments are manual: Vodafone Cash, InstaPay, cash on delivery for the remaining balance, cash. A payment counts only after the owner confirms it.

## Models

Category, Product (design), ProductImage, Customer, Order, OrderItem, CustomRequest, CustomRequestImage, Payment, PaymentReceipt, StoreSettings, AdminUser.

Order flow: PendingConfirmation, AwaitingDeposit, InProduction, ReadyForDelivery, Delivered, Cancelled.
An order holds one or more OrderItem lines (product snapshot, color, quantity, unit price, line total, line deposit). `POST /api/orders` accepts the legacy single `productId` shape or an `items` array of `{ productId, quantity, color }`; duplicate product and color lines merge. The order deposit is the combined sum of line deposits, and production still waits for that combined deposit to be confirmed. The create response and `GET /api/orders/{id}/invoice` (customer upload token header) or `GET /api/admin/orders/{id}/invoice` (admin JWT) return the payment invoice: lines, items total, delivery fee, grand total, deposit due and paid, and balance remaining.
Custom request flow: New, Contacted, Quoted, Accepted, Rejected, Withdrawn.

## Run locally

1. Create a PostgreSQL database.
2. Copy .env.example to .env next to the project file and put real values (database, Jwt__Key at least 32 bytes, and AdminSeed__Email/AdminSeed__Password until the first Owner is created). ASP.NET Core Identity enforces a seed password of at least 8 characters with an uppercase letter, a number, and a non-alphanumeric character. Set AllowedHosts to the API hostname in production. If hosted behind a reverse proxy, set ForwardedHeaders__KnownProxies__0 to that trusted proxy's IP; do not trust forwarded headers from arbitrary clients. .env is gitignored, never commit it. Real environment variables, when set, win over .env values, so hosting panels can supply the same keys directly.
3. `dotnet restore`
4. `dotnet build`
5. `dotnet ef database update` to apply the checked-in migrations, including the ASP.NET Core Identity schema.
6. Run `dotnet run` using the `LamsatBeauty.Api` launch profile; it sets Development, configures HTTP/HTTPS ports, and opens `/swagger`. The raw OpenAPI document is at `/openapi/v1.json`. Both are available only in Development. On first run, if no admin exists, the Owner account is created from the AdminSeed values in .env; after that the seed is ignored. Outside Development, startup requires a non-wildcard AllowedHosts value.

In Swagger UI, call `POST /api/admin/auth/login` to authorize protected endpoints. The UI keeps the access and rotating refresh tokens in memory and refreshes the access token before the next protected request when less than 60 seconds remain. Tokens are not persisted; closing or reloading the page requires logging in again. `POST /api/admin/auth/refresh` remains available for manual use.

## Docker and cloud hosting

Build the Linux container image from the repository root with `docker build -t lamsat-beauty-api:latest .`. The image listens on port `8080`, runs as the non-root user provided by the official .NET runtime image, and exposes `/health` for the host's health check. The GitHub Actions workflow at `.github/workflows/publish-container.yml` also builds a `linux/amd64` image on pushes and publishes it to `ghcr.io/abdoawwad93/lamsat-backend` with branch, commit, and default-branch `latest` tags. In Altare, create a Docker App using `ghcr.io/abdoawwad93/lamsat-backend:latest` and port `8080`. GHCR packages are private by default; configure Altare with a GitHub token that can read packages, or deliberately change the package visibility if it is safe to publish the image.

Set configuration in the cloud provider's environment/secrets settings, not in the image. Required settings include `ConnectionStrings__Default`, `Jwt__Issuer`, `Jwt__Audience`, `Jwt__Key` (at least 32 bytes), and a non-wildcard `AllowedHosts`. Configure `Cors__AllowedOrigins__0` for the frontend, all four `AWS_*` Neon storage settings, and the three `NeonStorage__Buckets__*` values. Set `AdminSeed__Email` and `AdminSeed__Password` only if an initial owner account still needs to be seeded. The Docker build context excludes `.env` files.

The app expects TLS to terminate at the cloud reverse proxy. Configure `ForwardedHeaders__KnownProxies__0` with the trusted proxy IP supplied by your host; do not trust forwarded headers from arbitrary addresses. Apply EF migrations separately before deploying schema-dependent changes; the container does not update the database on startup.

## Neon object storage

The app has three configured bucket names: `NeonStorage__Buckets__ProductImages`, `NeonStorage__Buckets__CustomOrderImages`, and `NeonStorage__Buckets__PaymentReceipts`, plus the four `AWS_*` connection values. The product-image bucket must use `public_read` because product image URLs are public. The custom-order image and payment-receipt buckets must remain private; admins retrieve those images through authenticated API routes. Choose each bucket's access level when creating it; Neon does not allow changing it later. The API does not fall back to local disk and validates each bucket's configuration when that bucket is used.

Customer upload routes do not require an admin login. Order/custom-request creation returns a scoped upload capability token, sent in the `X-Customer-Upload-Token` header when uploading. Tokens are resource- and purpose-scoped, expire after 30 days, and are not admin access tokens. Custom requests accept up to five reference images; each order accepts one payment receipt image. Uploads are limited to 5 MiB and validated by image extension and file signature. The related EF migration must be applied before these uploads can be persisted.

## Endpoints so far

Public: GET /api/categories, GET /api/products, GET /api/products/{slug}, GET /api/settings, POST /api/orders, GET /api/orders/{id}/invoice, POST /api/custom-requests, POST /api/custom-requests/{id}/reference-images, POST /api/payment-receipt.
Admin: POST /api/admin/auth/login, POST /api/admin/auth/refresh, POST /api/admin/auth/logout, GET /api/admin/orders, GET /api/admin/orders/{id}/invoice, GET /api/admin/orders/{orderId}/payment-receipt, PATCH /api/admin/orders/{id}/status, POST /api/admin/orders/{id}/payments, POST /api/admin/payments/{id}/confirm, GET /api/admin/custom-requests, GET /api/admin/custom-requests/{id}/reference-image (legacy), GET /api/admin/custom-requests/{id}/reference-images/{imageId}, PATCH /api/admin/custom-requests/{id}/status, POST /api/admin/custom-requests/{id}/quote, POST /api/admin/custom-requests/{id}/convert, GET/POST /api/admin/products, PUT/DELETE /api/admin/products/{id}, POST /api/admin/products/{id}/images, DELETE /api/admin/products/images/{imageId}, POST /api/admin/categories, PUT/DELETE /api/admin/categories/{id}, GET/PUT /api/admin/settings.

Next: first build and migrations, backend hosting and database, wiring the frontend admin dashboard to the admin endpoints, and entering the real products, photos and WhatsApp number.
