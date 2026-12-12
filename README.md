# EcomTemplate API — Luxe by Kes Backend

This repository contains the ASP.NET Core backend for the Luxe by Kes fashion ecommerce platform. The paired frontend is the Next.js application in `../EcomTemplate_FRONTEND`. The public brand is Luxe, with the tagline **Be Yourself Stylish**, selling bags, outfits, and fashion accessories.

This README is a continuation guide for developers and coding agents. It documents the solution structure, technology stack, configuration, authentication, API responsibilities, data flow, payment integration, migrations, local development, and safety rules.

## Responsibilities

The API owns:

- Customer registration, login, refresh, email verification, and password recovery.
- Admin authentication and dashboard authorization.
- Product, category, banner, and product-image data.
- Guest and authenticated carts.
- Checkout previews, order creation, order history, and invoices.
- Paystack payment initialization and verification.
- Customer profiles and uploaded profile images.
- Contact messages.
- Store and checkout settings.
- Admin product, order, customer, message, transaction, and settings operations.

The frontend should call this API through its centralized endpoint definitions. Do not duplicate business rules in the frontend.

## Technology stack

- **Runtime:** .NET 9.
- **Web framework:** ASP.NET Core Web API.
- **Language:** C# with nullable reference types and implicit usings enabled.
- **Persistence:** Entity Framework Core 9.
- **Database:** PostgreSQL through Npgsql.
- **Authentication:** JWT Bearer authentication with issuer, audience, lifetime, and signing-key validation.
- **Authorization:** ASP.NET Core authorization and role claims.
- **Caching:** Redis through StackExchange.Redis, with localhost fallback.
- **Object/image storage:** Cloudinary.
- **Validation:** FluentValidation.
- **Object mapping:** AutoMapper.
- **Mediation:** MediatR is referenced by the Application project.
- **API documentation:** Swashbuckle/Swagger and Microsoft OpenAPI.
- **Logging:** Serilog console and rolling file sinks.
- **Error handling:** Hellang ProblemDetails plus custom exception middleware.
- **Rate limiting:** AspNetCoreRateLimit with an in-memory limiter.
- **Configuration loading:** ASP.NET configuration plus DotNetEnv for a root `.env` file.

## Solution structure

```text
EcomTemplate.sln
├── EcomTemplate.API/
│   ├── Controller/
│   │   ├── Admin/                  Admin auth, dashboard, products, settings
│   │   └── Customer/               Customer auth, products, cart, checkout, orders
│   ├── Middleware/                 API-key and exception middleware
│   ├── Program.cs                  Dependency injection and HTTP pipeline
│   ├── appsettings*.json           Non-secret defaults
│   ├── wwwroot/uploads/            Local uploaded files
│   └── EcomTemplate.API.csproj
├── EcomTemplate.Application/
│   ├── DTOs/AdminDTOs/             Admin request/response contracts
│   ├── DTOs/CustomerDTOs/           Customer request/response contracts
│   ├── Interfaces/                 Repository and service contracts
│   ├── Mapping/                    AutoMapper profiles
│   └── EcomTemplate.Application.csproj
├── EcomTemplate.Domain/
│   ├── Entities/Admin/              Admin profile and store settings
│   ├── Entities/Customer/           Products, carts, orders, payments, profiles
│   └── EcomTemplate.Domain.csproj
└── EcomTemplate.Infrastructure/
    ├── Data/                       AppDbContext and cache service
    ├── Options/                    Typed checkout, email, and Paystack options
    ├── Persistence/Migrations/     EF Core migrations and model snapshot
    ├── Repositories/Admin/         Admin persistence
    ├── Repositories/Customer/      Customer persistence
    ├── Services/Admin/             Admin business services
    ├── Services/Customer/          Customer business services
    └── EcomTemplate.Infrastructure.csproj
```

## Project dependency direction

- `EcomTemplate.Domain` contains core entities and should remain independent of web concerns.
- `EcomTemplate.Application` contains DTOs, interfaces, mapping, and application contracts. It references Domain.
- `EcomTemplate.Infrastructure` implements persistence and services. It references Application and Domain.
- `EcomTemplate.API` exposes controllers and configures dependency injection, middleware, authentication, CORS, Swagger, and the HTTP pipeline.

Keep dependencies flowing inward. Controllers should coordinate requests and responses; business rules belong in application/infrastructure services, not in controllers or frontend code.

## Local setup

### Prerequisites

- .NET SDK 9.
- PostgreSQL.
- Redis, unless local fallback behavior is sufficient for the feature being tested.
- Cloudinary account for image operations.
- Paystack account/configuration for payment flows.
- SMTP provider if email verification or password recovery is being tested.

### Environment variables

`Program.cs` loads a root `.env` file when present. The following values are required at startup:

```env
DB_HOST=localhost
DB_PORT=5432
DB_NAME=luxe_by_kes
DB_USER=postgres
DB_PASSWORD=your-password
JWT_KEY=replace-with-a-long-secret
JWT_ISSUER=luxe-api
JWT_AUDIENCE=luxe-frontend
CLOUDINARY_CLOUD_NAME=...
CLOUDINARY_API_KEY=...
CLOUDINARY_API_SECRET=...
```

Optional or override values include:

```env
REDIS_HOST=localhost
SMTP_HOST=...
SMTP_USERNAME=...
SMTP_PASSWORD=...
EMAIL_FROM=no-reply@example.com
FRONTEND_BASE_URL=http://localhost:3000
PAYSTACK_SECRET_KEY=...
PAYSTACK_PUBLIC_KEY=...
PAYSTACK_BASE_URL=https://api.paystack.co
PAYSTACK_CALLBACK_URL=http://localhost:3000/checkout/payment-callback
```

Never commit `.env`, JWT secrets, SMTP passwords, Cloudinary secrets, Paystack secret keys, or production connection strings.

### Restore, migrate, and run

From the API repository root:

```bash
dotnet restore EcomTemplate.sln
dotnet ef database update --project EcomTemplate.Infrastructure --startup-project EcomTemplate.API
dotnet run --project EcomTemplate.API
```

The API development profile is defined in `EcomTemplate.API/Properties/launchSettings.json`. The frontend currently expects the API on port 5242 unless `NEXT_PUBLIC_API_BASE_URL` is changed.

## HTTP pipeline

`Program.cs` configures the application in these major stages:

1. Loads `.env` values.
2. Configures Serilog and rolling API logs.
3. Persists ASP.NET Data Protection keys under `EcomTemplate.API/App_Data/DataProtection-Keys`.
4. Builds the PostgreSQL connection string from `DB_*` values.
5. Registers Cloudinary and Redis.
6. Registers repositories, services, AutoMapper, and typed options.
7. Configures JWT Bearer authentication.
8. Configures rate limiting.
9. Registers controllers and Swagger.
10. Allows the configured local frontend origins through the `AllowFrontend` CORS policy.
11. Enables static files, authentication, authorization, rate limiting, API-key middleware, and controllers.

In development, Swagger is available at the application root through Swagger UI. In non-development environments HTTPS redirection and exception handling are enabled.

## API areas

Controllers are grouped by customer and admin responsibilities.

### Customer controllers

- `AuthController`: registration, login, refresh, verification, and recovery.
- `ProductController`: product reads.
- `CategoryController`: categories and category product groupings.
- `BannersUsersController`: public banners.
- `CustomerCartController`: authenticated cart operations and guest-cart merge.
- `CustomerCheckoutController`: checkout preview and confirmation.
- `CustomerOrdersController`: customer order access.
- `InvoiceController`: invoice retrieval.
- `PaymentController`: payment creation, initialization, and verification.
- `CustomerProfileController`: profile reads, updates, and image operations.
- `ContactMessagesController`: contact submission.

### Admin controllers

- `AdminAuthController`: admin registration/login/refresh.
- `DashboardController`: dashboard overview/statistics.
- `ProductsController`: admin product operations.
- `DashboardOrderController`: admin order list and management.
- `DashboardCustomerController`: admin customer information.
- `AdminBannersController`: banner administration.
- `CheckoutSettingsController`: checkout defaults.
- `StoreSettingsController`: store configuration.

Exact routes and request contracts are defined in controller attributes and DTOs. When changing an endpoint, update the paired frontend endpoint builder in `EcomTemplate_FRONTEND/lib/api_endpoints.ts` and the relevant frontend types.

## Authentication model

Customer and admin authentication are separate.

### Customer JWT

Customer authentication is handled by `AuthService` and `TokenService`. The API issues access/refresh tokens and the frontend stores them in its persisted Zustand auth store. JWT validation requires:

- Valid issuer.
- Valid audience.
- Valid lifetime.
- Valid signing key.
- Role claims using `ClaimTypes.Role`.

Do not weaken JWT validation to make local development work. Fix missing environment values or local configuration instead.

### Admin JWT

Admin authentication uses the admin auth service and `AdminTokenService`. Admin routes are consumed by the dashboard frontend through `adminFetch`, which sends the admin access token as a Bearer token and redirects on unauthorized responses.

### API key middleware

`EcomTemplate.API/Middleware/ApiKeyMiddleware.cs` is part of the request pipeline. Check its implementation and environment/configuration before changing or bypassing API-key behavior. Do not expose private API keys in the frontend.

## Database and migrations

Entity Framework models live in `EcomTemplate.Domain/Entities`. `AppDbContext` and persistence configuration live in `EcomTemplate.Infrastructure/Data`. Migrations are under `EcomTemplate.Infrastructure/Persistence/Migrations`.

Important domain groups include:

- Customer authentication and refresh tokens.
- Customer profiles and delivery addresses.
- Products, images, variants, attributes, categories, and reviews.
- Guest/authenticated carts and cart items.
- Orders, order items, order addresses, payments, and invoices.
- Banners and home sections.
- Contact messages.
- Admin profiles and store settings.

Use migrations for schema changes. Do not edit an applied migration or the model snapshot by hand unless you understand the EF consequences. Create a new migration with a descriptive name, review the generated SQL/model diff, then apply it to the intended database.

## Checkout and Paystack flow

The frontend uses the checkout preview and confirmation endpoints before payment. Payment integration is implemented by `PaymentService` and `PaymentController`, with Paystack options bound from configuration and environment variables.

Expected high-level flow:

1. Frontend loads cart and checkout settings.
2. Frontend requests checkout preview.
3. Frontend confirms/creates the order.
4. Frontend initializes Paystack using the returned order/payment information.
5. Paystack redirects to the configured callback URL.
6. Frontend asks the API to verify the payment reference.
7. API verifies with Paystack and updates payment/order state.

Keep server-side amount and order validation authoritative. Never trust a client-provided amount, payment status, or order ownership.

## Files and images

Local uploaded files are served from `wwwroot/uploads`. The frontend has URL normalization for local backend uploads and remote image URLs. Cloudinary is registered as a singleton from required environment variables.

Before changing upload behavior, inspect `ProductsController`, `CustomerProfileController`, the relevant repository/service, and the frontend `lib/product-image.ts` helper together.

## Error handling and logging

- Serilog writes to console and rolling files under `logs/`.
- `ExceptionMiddleware` and ProblemDetails handle unexpected failures.
- `UnauthorizedException` represents unauthorized application behavior.
- Controllers should return stable HTTP status codes and DTO-shaped responses.
- Avoid returning stack traces, secrets, database connection details, or provider credentials.

When adding a new exception or validation path, check how the frontend displays the response. The frontend generally reads `error`, `message`, or `title` fields from failed responses.

## CORS and frontend integration

The `AllowFrontend` policy currently permits local ports 3000, 3001, and 3002 on both localhost and 127.0.0.1. If the frontend port or deployed origin changes, update CORS deliberately and keep production origins explicit.

The paired frontend expects the API base URL to include the scheme and host, for example `http://localhost:5242`. It builds routes such as `/api/Product/all`, `/api/cart`, `/api/checkout/preview`, and `/api/Payments/paystack/initialize` from that base.

## Safe change workflow

1. Identify the controller, interface, service, repository, entity, DTO, and frontend consumer involved.
2. Confirm whether the change affects customer or admin authentication.
3. Preserve DTO compatibility unless a coordinated frontend/backend change is intended.
4. Add or update validation at the API boundary and enforce business rules server-side.
5. If the data model changes, create an EF migration and review it.
6. Check CORS, static files, authentication, and rate limiting implications.
7. Run restore/build and, when relevant, apply migrations to a development database.
8. Test success, validation failure, unauthorized access, not-found behavior, and provider failure paths.
9. Update the paired frontend endpoint/types/docs when the contract changes.

## Useful commands

```bash
dotnet restore EcomTemplate.sln
dotnet build EcomTemplate.sln
dotnet run --project EcomTemplate.API
dotnet ef migrations list --project EcomTemplate.Infrastructure --startup-project EcomTemplate.API
dotnet ef migrations add DescriptiveName --project EcomTemplate.Infrastructure --startup-project EcomTemplate.API
dotnet ef database update --project EcomTemplate.Infrastructure --startup-project EcomTemplate.API
```

Use PowerShell equivalents if working on Windows. Do not run database update commands against production without an explicit deployment plan and backup/rollback strategy.

## Known maintenance notes

- Project and namespace names still use `EcomTemplate`; this is not automatically a reason to rename namespaces.
- Some configuration defaults still use generic EcomTemplate email/display values; update them only as a deliberate content/configuration task.
- The API has generated Data Protection keys under `App_Data`; protect them and understand their deployment persistence requirements.
- The API contains migrations with historical names and dates. Preserve migration order.
- The frontend currently reports a successful production build, but frontend and backend changes should still be tested together for contract changes.

## Security rules

- Never commit secrets or real customer/payment data.
- Never log JWTs, passwords, Paystack secret keys, SMTP passwords, or full payment payloads.
- Do not trust prices, quantities, ownership, roles, or payment status supplied by clients.
- Keep JWT issuer/audience/signing-key validation enabled.
- Keep authorization attributes and admin/customer separation intact.
- Treat uploaded files and image URLs as untrusted input.
- Review CORS and rate-limit changes as security-sensitive.

## Paired frontend

The companion frontend is at `../EcomTemplate_FRONTEND`. Its detailed README documents the Next.js route catalog, CSS brand tokens, Zustand stores, API endpoint builders, cart behavior, checkout screens, and frontend validation commands. Keep both READMEs synchronized when API contracts, environment variables, route names, or payment behavior change.

## Ownership

This is a private/proprietary project for Luxe by Kes. Keep infrastructure details, credentials, customer information, payment data, and production logs private.

## Implemented customer features: code map

### Registration and email verification

`AuthController` exposes `POST /api/auth/register`. The frontend sends the registration DTO and password, while `AuthService.Register` creates the customer profile, hashes the password with `PasswordHasher<CustomerAuth>`, generates a cryptographically random verification token, stores its 24-hour expiry, and sends a Luxe-branded verification email through `IEmailSender`.

The verification URL is built from `EmailOptions.FrontendBaseUrl` and points to the frontend `/verify-email` route. That page posts the token to `POST /api/auth/verify-email`. The API validates the token and expiry, sets `EmailVerifiedAt`, then clears the token so it cannot be reused. Customer login rejects accounts that have not been verified.

To send real mail, configure `SMTP_HOST`, `SMTP_PORT`, `SMTP_USERNAME`, `SMTP_PASSWORD`, `EMAIL_FROM`, and `FRONTEND_BASE_URL`. `EmailSender` uses `System.Net.Mail.SmtpClient`; if SMTP is absent, it logs an explicit warning and no email is delivered.

### Forgot password and reset password

`POST /api/auth/forgot-password` accepts `EmailRequestDto`. `AuthService.ForgotPassword` finds the customer auth record, generates a cryptographically random one-hour reset token, persists it, builds a frontend `/reset-password?token=...` link, and sends a Luxe-branded reset email. The endpoint intentionally returns the same generic message for known and unknown addresses to avoid account enumeration.

`POST /api/auth/reset-password` accepts `ResetPasswordDto`. `AuthService.ResetPassword` requires a matching, unexpired token, hashes the new password with `PasswordHasher<CustomerAuth>`, clears both reset fields, and saves the change. The frontend validates password strength and confirmation before making the request.

### Cart, checkout, payments, profile, orders, and admin

Cart controllers and repositories support guest and authenticated carts. Checkout services calculate server-side previews and confirmations; clients are not trusted for final totals. Payment initialization and verification are handled by `PaymentController` and `PaymentService` with Paystack options loaded from environment-backed configuration. Customer profile, order, invoice, and contact controllers use authenticated services and repositories. Admin authentication has a separate token service and protects product CRUD, banners, settings, dashboard statistics, customers, orders, transactions, and messages.
