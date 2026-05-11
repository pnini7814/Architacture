# WebApiShop Project Instructions

## Project Summary

**WebApiShop** is a .NET 9 ASP.NET Core Web API for an e-commerce platform. It provides RESTful endpoints for managing users, products, orders, and categories. The application uses Entity Framework Core with SQL Server for data persistence and includes password strength validation using the Zxcvbn library.

### Current Functionality
- **User Management**: Register, login, update user profile
- **Product Management**: Browse products with filtering by category and price
- **Order Management**: Create and manage orders with order items
- **Category Management**: Manage product categories
- **Password Validation**: Check password strength during registration and updates
- **Frontend**: HTML/JavaScript interface for login, registration, and profile updates

## Tech Stack

| Layer | Technology | Version | Purpose |
|-------|-----------|---------|---------|
| **Framework** | ASP.NET Core | 9.0 | Web API framework |
| **Language** | C# | 13.0 | Primary language |
| **Database** | SQL Server | 2016+ | Data persistence |
| **ORM** | Entity Framework Core | 9.0.11 | Database access layer |
| **Mapping** | AutoMapper | 12.0.1 | DTO ? Entity mapping |
| **Password Validation** | zxcvbn-core | 8.0.0-beta0002 | Password strength analysis |
| **API Documentation** | Swagger/Swashbuckle | 10.1.0 | API exploration |
| **Frontend** | HTML/CSS/JavaScript | - | User interface |

## Project Structure

```
WebApiShop/
??? WebApiShop/                      # Main API project (Entry Point)
?   ??? Program.cs                   # DI setup, middleware configuration
?   ??? appsettings.json             # Configuration
?   ??? appsettings.Development.json # Dev-specific config
?   ??? Controllers/                 # HTTP endpoint handlers
?   ?   ??? UsersController.cs
?   ?   ??? ProductControllers.cs
?   ?   ??? OrderController.cs
?   ?   ??? CategoryController.cs
?   ?   ??? PasswordController.cs
?   ??? wwwroot/                     # Static files & frontend
?       ??? home.html/home.js        # Login/Register
?       ??? src/update.html/.js      # User profile
?
??? Service/                          # Business Logic Layer
?   ??? IuserServices.cs             # Service interfaces
?   ??? userServices.cs              # Service implementations
?   ??? IProductService.cs
?   ??? ProductService.cs
?   ??? IOrderServices.cs
?   ??? OrderServices.cs
?   ??? ICategoryService.cs
?   ??? CategoryService.cs
?   ??? IpasswordServic.cs
?   ??? passwordServic.cs
?   ??? AutoMapping.cs               # AutoMapper profile (DTO mappings)
?
??? Repository/                       # Data Access Layer
?   ??? WebApiShopDBContext.cs       # Entity Framework DbContext (AUTO-GENERATED)
?   ??? [Entity]Repositories.cs      # Repository implementations
?   ??? I[Entity]Repositories.cs     # Repository interfaces
?   ??? efpt.config.json             # EF Core Power Tools config
?
??? DTOs/                            # Data Transfer Objects
?   ??? DTOs.cs                      # All DTO definitions (record types)
?
??? Entities/                        # Domain Entities
    ??? User.cs                      # Entity definitions
    ??? Product.cs
    ??? Order.cs
    ??? OrderItem.cs
    ??? Category.cs
    ??? password.cs                  # Support entity
```

## Layered Architecture

```
???????????????????????????????????????
?   Frontend (HTML/JS in wwwroot)     ?
???????????????????????????????????????
?   Controllers (WebApiShop)          ? ? HTTP Requests/Responses
???????????????????????????????????????
?   Service Layer                     ? ? Business Logic
???????????????????????????????????????
?   Repository Layer                  ? ? Data Abstraction
???????????????????????????????????????
?   Entity Framework Core + SQL Server? ? Data Persistence
???????????????????????????????????????
```

## Dependency Injection (Program.cs)

```csharp
// Database
builder.Services.AddDbContext<WebApiShopDBContext>(options => 
    options.UseSqlServer("Data Source = srv2\\pupils; Initial Catalog = WebApiShopDB; ..."));

// Services
builder.Services.AddScoped<IuserServices, userServices>();
builder.Services.AddScoped<IpasswordServic, passwordServic>();
// ... other services registered similarly

// AutoMapper
builder.Services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());

// Swagger
builder.Services.AddSwaggerGen();
```

### Key DI Patterns
- **Scoped**: Services and Repositories (created per HTTP request)
- **DbContext**: Scoped (tied to request lifecycle)
- **AutoMapper**: Registered via assembly scan

## Database Connection

**Current Settings (Hard-coded in Program.cs)**
```
Server: srv2\pupils
Database: WebApiShopDB
Auth: Integrated Security (Windows Authentication)
Connection String: Data Source = srv2\pupils; Initial Catalog = WebApiShopDB; Integrated Security = True; Trust Server Certificate=True; Pooling=false
```

?? **TODO**: Move connection string to `appsettings.json` for environment-specific configs

## Entity Relationships

```
User (1) ??????? (Many) Order
            Orders collection

Product (1) ??????? (Many) OrderItem
            OrderItems collection

Order (1) ??????? (Many) OrderItem
            OrderItems collection

Category (1) ??????? (Many) Product
            Products collection
```

## Data Transfer Objects (DTOs)

All DTOs are defined in `DTOs/DTOs.cs` as C# record types:

```csharp
public record UserDTO(int UserId, string UserName, string Password, 
                      string FirstName, string LastName);
public record LoginUserDTO([EmailAddress][Required] string UserName, 
                          [Required] string Password);
public record ProductDTO(int ProductId, string ProductName, decimal Price, 
                        string CategoryName, string Description);
public record OrderDTO(int OrderId, DateOnly OrderDate, decimal OrderSum, 
                      int UserId, ICollection<OrderItemDTO> OrderItems);
public record OrderItemDTO(int OrderItemId, int ProductId, int OrderId, int Quantity);
public record CategoryDTO(int CategoryId, string CategoryName);
```

### Why DTOs?
- Hide internal entity structure from API consumers
- Enable independent evolution of entities and API contracts
- Allow DTO-specific validations and annotations (`[EmailAddress]`, `[Required]`)

## Coding Guidelines

### 1. Naming Conventions
```csharp
// Classes (PascalCase)
public class userServices { }
public class ProductRepositories { }

// Methods (PascalCase)
public async Task GetUsers() { }
public async Task UpdateUser(int id, UserDTO user) { }

// Parameters (camelCase)
public async Task CreateUser(UserDTO user) { }

// Private fields (camelCase, with underscore prefix)
private readonly IuserServices _userServices;
private WebApiShopDBContext _context;

// Constants (ALL_CAPS)
private const string CONNECTION_STRING = "...";
```

### 2. Async/Await Pattern (REQUIRED)
```csharp
// ? CORRECT - Always use async
public async Task<UserDTO> GetUserById(int id)
{
    return await _repository.GetUserById(id);
}

// ? WRONG - Never block on async
public UserDTO GetUserById(int id)
{
    return _repository.GetUserById(id).Result;  // Causes deadlocks!
}
```

### 3. Null Safety
```csharp
// Use nullable reference types (enabled in project)
public async Task<UserDTO?> GetUserById(int id)
{
    UserDTO? user = await _service.GetUserById(id);
    if (user == null)
        return NotFound();
    return Ok(user);
}
```

### 4. Constructor Dependency Injection
```csharp
// ? CORRECT - Use DI
public UsersController(IuserServices services)
{
    _services = services;
}

// ? WRONG - Never instantiate
public UsersController()
{
    _services = new userServices();  // Hard to test, tight coupling
}
```

### 5. Exception Handling
```csharp
// Service layer: Throw meaningful exceptions
if (password.Level < 3)
    throw new Exception("password is too weak");

// Controller layer: Catch and return appropriate HTTP status
try
{
    await _service.UpdateUser(id, user);
    return Ok();
}
catch (Exception ex)
{
    return BadRequest(ex.Message);
}
```

### 6. AutoMapper Usage
```csharp
// Service layer handles all mapping
User entity = _mapper.Map<UserDTO, User>(userDto);
UserDTO dto = _mapper.Map<User, UserDTO>(entity);

// Controllers never manually map
```

## Build & Run

### Prerequisites
- .NET 9 SDK installed
- SQL Server instance at `srv2\pupils` with database `WebApiShopDB`
- Visual Studio 2022 or Visual Studio Code with C# extension

### Building
```powershell
cd WebApiShop
dotnet build
```

### Running
```powershell
dotnet run
```

### With HTTPS
```powershell
dotnet run --launch-profile https
```

**Endpoints**:
- API: `https://localhost:5001/api/`
- Swagger: `https://localhost:5001/swagger/ui`
- Frontend: `https://localhost:5001/`

## API Endpoints

### Users
```
GET    /api/users               ? Get all users
GET    /api/users/{id}          ? Get user by ID
POST   /api/users               ? Register (create) user
POST   /api/users/login         ? Login user
PUT    /api/users/{id}          ? Update user
DELETE /api/users/{id}          ? Delete user (NOT IMPLEMENTED)
```

### Products
```
GET    /api/productcontrollers              ? Get all products
GET    /api/productcontrollers/{id}         ? Get product by ID
GET    /api/productcontrollers?minPrice=X&maxPrice=Y&categoryId=Z ? Filter products
```

### Orders
```
GET    /api/order               ? Get all orders
GET    /api/order/{id}          ? Get order by ID
POST   /api/order               ? Create order
PUT    /api/order/{id}          ? Update order
DELETE /api/order/{id}          ? Delete order (NOT IMPLEMENTED)
```

### Categories
```
GET    /api/category            ? Get all categories
GET    /api/category/{id}       ? Get category by ID
POST   /api/category            ? Create category
PUT    /api/category/{id}       ? Update category
DELETE /api/category/{id}       ? Delete category (NOT IMPLEMENTED)
```

### Password Validation
```
POST   /api/password            ? Validate password strength (returns 400 if weak)
POST   /api/password/check      ? Check password (returns strength info)
```

## Testing Workflow

### Using Swagger
1. Run the application: `dotnet run`
2. Navigate to: `https://localhost:5001/swagger/ui`
3. Test endpoints directly from Swagger UI

### Using cURL
```bash
# Get all users
curl https://localhost:5001/api/users

# Create user
curl -X POST https://localhost:5001/api/users \
  -H "Content-Type: application/json" \
  -d '{"userName":"test@email.com","password":"SecurePass123!","firstName":"John","lastName":"Doe"}'

# Login
curl -X POST https://localhost:5001/api/users/login \
  -H "Content-Type: application/json" \
  -d '{"userName":"test@email.com","password":"SecurePass123!"}'
```

### Using the Frontend
1. Open `https://localhost:5001/` (served from `wwwroot/home.html`)
2. Register a new account (front-end validates password strength)
3. Login with credentials
4. Update profile

## Existing Issues & Known Workarounds

### ?? Critical Issues

1. **Plaintext Password Storage**
   - Passwords stored without hashing in database
   - Login compares plaintext passwords
   - **Fix**: Use `BCrypt.Net-Core` or similar for hashing
   
2. **No Authentication/Authorization**
   - No JWT or session tokens
   - All endpoints accessible without credentials
   - **Fix**: Implement JWT-based authentication middleware

3. **Null Reference Exceptions**
   - `GetUserById()` returns `UserDTO?` but controller assumes non-null
   - **Fix**: Add null checks in controllers

### ?? Code Quality Issues

1. **Hard-ction String** (Program.cs)
   -ction string embedded in code
   - **Fix**: Move to `appsettings.json` and read via `IConfiguration`

2. **Incomplete DI Registrations** (Program.cs)
   - Missing: `IProductService`, `IOrderServices`, `ICategoryService`
   - Missing: `IProductRepositories`, `IOrderRepositories`, `IcategoryRepositories`
   - **Fix**: Add all service and repository registrations to `Program.cs`

3. **Multiple GET Methods** (ProductControllers.cs)
   - Two overloaded `Get()` methods cause routing ambiguity
   - **Fix**: Use `[Route]` attributes or rename methods

4. **Naming Inconsistencies**
   - Interface: `IuserServices` (lowercase 'u')
   - Implementation: `userServices` (lowercase 'u')
   - Class: `password` (lowercase)
   - **Better**: Follow PascalCase convention

5. **Missing Controller Attributes** (CategoryController.cs)
   - Missing `[Route("api/[controller]")]` and `[ApiController]` attributes
   - **Fix**: Add required attributes to all controllers

6. **Empty Delete Endpoints**
   - All `Delete()` methods in controllers are stubs
   - **Action**: Implement when deletion feature needed

7. **Service Layer Instantiation** (userServices.cs)
   - `passwordServic passwordServic = new passwordServic();` inside method
   - **Fix**: Inject `IpasswordServic` via constructor instead

8. **No Error Logging**
   - Exceptions caught and converted to HTTP responses without logging
   - **Fix**: Add `ILogger<T>` injection for diagnostics
### ?? Feature Gaps

1. **No Input Validation**
   - Controllers don't validate DTOs beyond data annotations
   - **Add**: FluentValidation or Data Annotations validation middleware

2. **No Pagination**
   - GET endpoints return all records
   - **Add**: Skip/Take pagination for large datasets

3. **No Filtering/Sorting**
   - Only product filtering by category/price implemented
   - **Extend**: Add filtering to other entities

4. **No Soft Delete**
   - Hard delete only (not implemented)
   - **Consider**: Add `IsActive` or `DeletedAt` flags

## Development Workflow

### Adding a New Endpoint
1. **Define DTO** in `DTOs/DTOs.cs`
2. **Create/Update Service Interface** in `Service/I*.cs`
3. **Implement Service** in `Service/*.cs` with business logic
4. **Add Repository Methods** if database queries needed
5. **Create/Update Controller** in `WebApiShop/Controllers/*.cs`
6. **Test** via Swagger or frontend

### Updating Database Schema
1. Modify database directly or create migration
2. Run EF Core Power Tools: right-click Repository project ? "EF Core Power Tools" ? "Reverse Engineer"
3. Select tables to regenerate (config in `efpt.config.json`)
4. This updates `Entities/*.cs` and `WebApiShopDBContext.cs`
5. Add AutoMapper mapping if new properties added

### Building & Running
```powershell
# Restore dependencies
dotnet restore

# Build solution
dotnet build

# Run API
cd WebApiShop
dotnet run

# Run with specific profile
dotnet run --launch-profile https

# Run with watch (auto-restart on changes)
dotnet watch run
```

## Useful Commands

```powershell
# Solution-wide
dotnet build                    # Compile all projects
dotnet clean                    # Remove build artifacts
dotnet test                     # Run unit tests (if test project exists)

# Individual project
dotnet build Service/           # Build specific project
dotnet publish WebApiShop/      # Publish for deployment

# Database
# Use SQL Server Management Studio or:
# dotnet ef migrations add InitialCreate
# dotnet ef database update
```

## Tools & Resources

### Visual Studio Tools
- **Swagger UI**: Built-in at `/swagger/ui`
- **EF Core Power Tools**: Generate DbContext from database
- **NuGet Package Manager**: Manage dependencies

### Recommended Extensions
- C# Dev Kit (VS Code)
- REST Client (VS Code - for testing endpoints)

### Documentation
- ASP.NET Core: https://learn.microsoft.com/en-us/aspnet/core/
- Entity Framework Core: https://learn.microsoft.com/en-us/ef/core/
- AutoMapper: https://docs.automapper.org/

## Security Considerations (Before Production)

- [ ] Implement password hashing (BCrypt)
- [ ] Add JWT authentication
- [ ] Add authorization roles/claims
- [ ] Implement HTTPS (already configured)
- [ ] Add rate limiting
- [ ] Validate all input data
- [ ] Add CORS policy configuration
- [ ] Implement logging and monitoring
- [ ] Store sensitive config in secrets manager
- [ ] Add request validation attributes
- [ ] Implement SQL injection protection (EF Core provides this)

## Frontend Files

- **home.html/home.js**: Login and registration interface
- **style.css**: Styling for frontend
- **update.html/update.js**: User profile update page
- All served from `wwwroot/` directory

## Git Repository

- **GitHub**: https://github.com/pnini7814/WebApiShop
- **Branch**: main
- **Setup**: Standard git workflow

## Next Steps for New Contributors

1. Read these instructions completely
2. Clone/setup repository locally
3. Verify database connection works
4. Run `dotnet build` to ensure clean build
5. Run `dotnet run` and test endpoints via Swagger
6. Review controller code to understand patterns
7. Review service layer for business logic
8. Review repository layer for data access patterns
9. Start with small bug fixes or feature additions
10. Follow established patterns and conventions
