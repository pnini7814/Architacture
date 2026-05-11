# Plan: Divide WebApiShop into Microservices

## TL;DR
Extract your monolith gradually using the **strangler pattern**, starting with the independent Product Catalog Service. Use **REST APIs for synchronous queries** and a **message bus for asynchronous events** (Order creation → Product inventory updates). Keep a **shared database initially**, then migrate to per-service databases as each service stabilizes. This hybrid approach minimizes disruption while improving scalability. **First priority: Extract Product Catalog** (zero dependencies), **then Shared Identity Service**, **then User Service with proper auth**, **finally Order Service** (most complex). Also address **critical security flaws** (plaintext passwords, hardcoded configs) during extraction.

---

## Steps

### Phase 1: Foundation & Security Hardening
1. **Fix critical security issues before extracting services**:
   - Replace plaintext passwords with bcrypt hashing in `Entities/User.cs`
   - Move hardcoded connection string from `WebApiShop/Program.cs` to `appsettings.json` (per environment)
   - Implement JWT token-based authentication instead of plain login
   - Create an `IAuthenticationService` interface for token generation/validation

2. **Set up message bus infrastructure**:
   - Add NuGet dependency: `MassTransit` or `Brevo` (RabbitMQ) to `WebApiShop/WebApiShop.csproj`
   - Create shared `Events` folder with domain events: `ProductCreated`, `OrderCreated`, `InventoryReserved`
   - Register message bus in `WebApiShop/Program.cs` configuration

3. **Create API Gateway project** (new project):
   - Route all requests through a centralized gateway
   - Implement JWT validation at gateway level
   - Forward authenticated requests to appropriate microservices

---

### Phase 2: Extract Product Catalog Service (Easiest - No Dependencies)
1. **Create new project**: `ProductCatalog.Service`
2. **Move files**:
   - `Entities/Product.cs`, `Entities/Category.cs` → ProductCatalog.Service/Entities/
   - `Service/ProductService.cs`, `Service/IProductService.cs` → ProductCatalog.Service/Services/
   - `Repository/ProductRepositories.cs`, `Repository/IProductRepositories.cs` → ProductCatalog.Service/Repositories/
   - `Service/CategoryService.cs`, `Service/ICategoryService.cs` → ProductCatalog.Service/Services/
   - `Repository/categoryRepositories.cs`, `Repository/IcategoryRepositories.cs` → ProductCatalog.Service/Repositories/

3. **Create dedicated DbContext**:
   - Copy `Repository/WebApiShopDBContext.cs` → `ProductCatalogDbContext` (only Product + Category tables)
   - Update Program.cs in new service to wire up this context

4. **Expose REST endpoints**:
   - Keep existing endpoints: `GET /api/products`, `POST /api/products`, `GET /api/categories`, `POST /api/categories`
   - Publish `ProductCreated` event to message bus when product added

5. **Update API Gateway**:
   - Route `/api/products/*` and `/api/categories/*` → ProductCatalog.Service

---

### Phase 3: Extract Identity & Password Service (Shared Utility)
1. **Create new project**: `Identity.Service`
2. **Move files**:
   - `Entities/password.cs` → Identity.Service/Entities/
   - `Service/IpasswordServic.cs`, `Service/passwordServic.cs` → Identity.Service/Services/

3. **Create REST endpoint**:
   - `POST /api/identity/validate-password` → returns strength level and feedback

4. **Update API Gateway**:
   - Route `/api/identity/*` → Identity.Service
   - Other services call this via HTTP client (or direct service reference if same deployment)

---

### Phase 4: Extract User Service (Authentication & Profile)
1. **Create new project**: `User.Service`
2. **Move files**:
   - `Entities/User.cs` → User.Service/Entities/
   - `Service/userServices.cs`, `Service/IuserServices.cs` → User.Service/Services/
   - `Repository/userRepositories.cs`, `Repository/IuserRepositories.cs` → User.Service/Repositories/

3. **Implement proper authentication**:
   - Use bcrypt for password hashing (implement `IAuthenticationService`)
   - Generate JWT tokens on login (valid 1 hour, with refresh tokens)
   - Endpoints: `POST /api/users/register`, `POST /api/users/login`, `GET /api/users/{id}` (auth required)

4. **Create dedicated DbContext**:
   - `UserDbContext` (only User table) in new service

5. **Update API Gateway**:
   - Route `/api/users/*` → User.Service
   - Validate JWT tokens globally at gateway

---

### Phase 5: Extract Order Service (Most Complex - Depends on Product & User)
1. **Create new project**: `Order.Service`
2. **Move files**:
   - `Entities/Order.cs`, `Entities/OrderItem.cs` → Order.Service/Entities/
   - `Service/OrderServices.cs`, `Service/IOrderServices.cs` → Order.Service/Services/
   - `Repository/OrderRepositories.cs`, `Repository/IOrderRepositories.cs` → Order.Service/Repositories/

3. **Implement inter-service communication**:
   - When creating order: call Product.Service REST API to validate products & get current prices
   - Call User.Service REST API to validate user exists
   - Subscribe to `ProductCreated` event (via message bus) to cache product info locally

4. **Create dedicated DbContext**:
   - `OrderDbContext` (Order + OrderItem tables)

5. **Implement saga pattern for order creation**:
   - Order created → Reserve inventory (publish `InventoryReserved` event)
   - Product.Service listens and updates stock
   - Handle failure scenarios (inventory unavailable → rollback order)

6. **Update API Gateway**:
   - Route `/api/orders/*` → Order.Service

---

### Phase 6: Deploy & Migrate Database
1. **Database migration strategy** (hybrid approach):
   - **Short-term** (Months 1-2): Keep shared SQL Server database with separate schemas
     - Schema `[dbo].Users`, `[dbo].Products`, `[dbo].Orders` (logical separation)
     - Each service DbContext connects to same server, filters by schema
   - **Long-term** (Month 3+): Migrate each service to separate database
     - Each service gets own SQL Server instance (or managed database)
     - Use event log pattern for eventual consistency across services

2. **Deployment approach**:
   - Host each service separately (Docker containers, Kubernetes, or Azure App Services)
   - API Gateway runs on main entry point (port 5000)
   - Services run on internal ports (5001, 5002, 5003, etc.)

3. **Update API Gateway routing**:
   - Product.Service: http://product-service:5001
   - Identity.Service: http://identity-service:5002
   - User.Service: http://user-service:5003
   - Order.Service: http://order-service:5004

---

## Verification

- **Phase 1**: Run existing tests on main app; verify JWT auth works end-to-end
- **Phase 2**: Test Product Catalog Service independently; verify API Gateway routes `/api/products` correctly; confirm old monolith still works (strangler pattern)
- **Phase 3**: Test Identity Service password validation endpoint
- **Phase 4**: Test User registration/login via API Gateway; verify JWT tokens issued; test token validation
- **Phase 5**: Test Order creation with Product Service integration; simulate inventory failures and verify rollback
- **Phase 6**: Verify each service can be deployed independently; test scaling one service without affecting others

---

## Decisions

- **Architecture**: Strangler fig pattern (new services intercept requests, old monolith remains until fully replaced)
- **Communication**: REST for synchronous queries (service-to-service), message bus for asynchronous events
- **Database**: Hybrid (shared SQL Server with per-service schemas initially; migrate to separate databases later)
- **Extraction order**: Product Catalog → Identity → User → Orders (dependencies-first approach)
- **Security**: JWT tokens + bcrypt passwords required before any service extraction
- **Priority**: Scalability achieved through independent service deployment and ability to scale high-load services (Orders) separately