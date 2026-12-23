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
2. Copy .env.example to .env next to the project file and put real values (database, Jwt__Key 32+ characters, AdminSeed__Username and AdminSeed__Password for the first Owner). .env is gitignored, never commit it. Real environment variables, when set, win over .env values, so hosting panels can supply the same keys directly.
3. `dotnet build`
4. `dotnet ef migrations add InitialCreate`
5. `dotnet ef database update`
6. `dotnet run`, then open /openapi/v1.json in Development. On first run, if no admin exists, the Owner account is created from the AdminSeed values in .env; after that the seed is ignored.

## Endpoints so far

Public: GET /api/categories, GET /api/products, GET /api/products/{slug}, GET /api/settings, POST /api/orders, POST /api/custom-requests.
Admin: POST /api/admin/auth/login, POST /api/admin/auth/refresh, POST /api/admin/auth/logout, GET /api/admin/orders, PATCH /api/admin/orders/{id}/status, POST /api/admin/orders/{id}/payments, POST /api/admin/payments/{id}/confirm, GET /api/admin/custom-requests, PATCH /api/admin/custom-requests/{id}/status, POST /api/admin/custom-requests/{id}/quote, POST /api/admin/custom-requests/{id}/convert, GET/POST /api/admin/products, PUT/DELETE /api/admin/products/{id}, POST /api/admin/products/{id}/images, DELETE /api/admin/products/images/{imageId}, POST /api/admin/categories, PUT/DELETE /api/admin/categories/{id}, GET/PUT /api/admin/settings.

Next: first build and migrations, backend hosting and database, wiring the frontend admin dashboard to the admin endpoints, and entering the real products, photos and WhatsApp number.
