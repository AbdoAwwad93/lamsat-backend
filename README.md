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

1. Create a PostgreSQL database and set the connection string in appsettings.json (or user secrets).
2. Set a real Jwt:Key (32+ characters) in user secrets, never commit it.
3. `dotnet ef migrations add InitialCreate`
4. `dotnet ef database update`
5. Set `AdminSeed:Username` and `AdminSeed:Password` in user secrets or environment (never commit them). On first run, if no admin exists, the Owner account is created from them; after that the seed is ignored.
6. `dotnet run`, then open /openapi/v1.json in Development.

## Endpoints so far

Public: GET /api/categories, GET /api/products, GET /api/products/{slug}, GET /api/settings, POST /api/orders, POST /api/custom-requests.
Admin: POST /api/admin/auth/login, GET /api/admin/orders, PATCH /api/admin/orders/{id}/status, GET /api/admin/custom-requests, GET /api/admin/products, GET /api/admin/settings.

Next: admin CRUD for products/categories/settings, quote and convert custom request to order, payment recording and confirmation, image upload, frontend wiring. Hosting decided later.
