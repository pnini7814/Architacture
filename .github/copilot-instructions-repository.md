# Repository Layer Instructions

## Overview
The Repository layer handles all data access operations using Entity Framework Core 9.0 with SQL Server. This layer abstracts database interactions and provides a clean interface to the Service layer through repository interfaces.

## Architecture Pattern
- **Pattern**: Repository Pattern with Dependency Injection
- **Database**: SQL Server (connection string in `Program.cs`: `srv2\pupils;WebApiShopDB`)
- **ORM**: Entity Framework Core 9.0
- **EF Tools**: EF Core Power Tools (regenerate entities using `efpt.config.json`)

## Project Structure
```
Repository/
??? WebApiShopDBContext.cs          # DbContext - DO NOT edit manually, auto-generated
??? [Entity]Repositories.cs          # Concrete repository implementations
??? I[Entity]Repositories.cs         # Repository interfaces
??? efpt.config.json                # EF Core Power Tools configuration
??? Repository.csproj               # Package: Microsoft.EntityFrameworkCore.SqlServer
```

## Key Files and Responsibilities

### WebApiShopDBContext.cs
- **Auto-generated file** by EF Core Power Tools
- Contains all DbSet definitions for entities: `Users`, `Products`, `Orders`, `OrderItems`, `Categories`
- Defines entity configurations and relationships using FluentAPI (Fluent API only, no data annotations)
- **Important**: Never manually edit - regenerate when database schema changes
- Location: `Database = WebApiShopDB; Server = srv2\pupils; Integrated Security = True`

### Repository Interfaces (IuserRepositories.cs, IProductRepositories.cs, etc.)
- Define contract methods for repository operations
- Return `Task<T>` for async operations
- Methods should include:
  - `GetAll()` ? `Task<IEnumerable<T>>`
  - `GetById(int id)` ? `Task<T?>`
  - `Create(T entity)` ? `Task<T>`
  - `Update(int id, T entity)` ? `Task`
  - `Delete(int id)` ? `Task`
- Naming conventions: `IuserRepositories`, `IProductRepositories`, `IOrderRepositories`, `IcategoryRepositories`, `IOrderRepositories`

### Repository Implementations (userRepositories.cs, ProductRepositories.cs, etc.)
- Implement the corresponding interface
- Use `WebApiShopDBContext` via constructor dependency injection
- **Always use async patterns**: `FindAsync()`, `ToListAsync()`, `FirstOrDefaultAsync()`, `SaveChangesAsync()`
- Naming conventions follow pattern: `userRepositories`, `ProductRepositories` (NOT `UserRepository`)

## Common Patterns and Best Practices

### 1. Async/Await Pattern (REQUIRED)
```csharp
public async Task<IEnumerable<User>> GetUsers()
{
    return await _webApiShopDBContext.Users.ToListAsync();
}

public async Task<User?> GetUserById(int Id)
{
    return await _webApiShopDBContext.Users.FindAsync(Id);
}
```

### 2. Create/Insert Pattern
```csharp
public async Task<User> CreateUser(User user)
{
    await _webApiShopDBContext.Users.AddAsync(user);
    await _webApiShopDBContext.SaveChangesAsync();
    return user;
}
```

### 3. Update Pattern
```csharp
public async Task UpdateUser(int id, User loggedUser)
{
    _webApiShopDBContext.Users.Update(loggedUser);
    await _webApiShopDBContext.SaveChangesAsync();
}
```

### 4. Delete Pattern (Not currently implemented - use as template)
```csharp
public async Task DeleteUser(int id)
{
    var user = await _webApiShopDBContext.Users.FindAsync(id);
    if (user != null)
    {
        _webApiShopDBContext.Users.Remove(user);
        await _webApiShopDBContext.SaveChangesAsync();
    }
}
```

### 5. Query Pattern with Filters (e.g., ProductRepositories)
```csharp
public async Task<IEnumerable<Product>> GetProducts(int[]? categoryId, decimal maxPrice, decimal minPrice)
{
    var query = _webApiShopDBContext.Products.Where(product =>
        (minPrice == 0 ? true : product.Price >= minPrice) &&
        (maxPrice == 0 ? true : product.Price <= maxPrice) &&
        (categoryId.Length == 0 ? true : categoryId.Contains(product.ProductId)))
        .OrderBy(product => product.Price);

    return await query.ToListAsync();
}
```

## Entity Relationships
- **User** ? **Order** (One-to-Many): User has multiple Orders
- **Product** ? **OrderItem** (One-to-Many): Product appears in multiple OrderItems
- **Order** ? **OrderItem** (One-to-Many): Order contains multiple OrderItems
- **Category** ? **Product** (One-to-Many): Category has multiple Products

## Important Naming Conventions
- Interface names: `I[EntityName]Repositories` (e.g., `IuserRepositories` - note lowercase 'u')
- Implementation names: `[EntityName]Repositories` (e.g., `userRepositories`)
- DbContext parameter name: `_webApiShopDBContext`
- Async methods always return `Task<T>` or `Task`

## Dependency Injection Setup
Registered in `Program.cs`:
```csharp
builder.Services.AddScoped<IuserRepositories, userRepositories>();
builder.Services.AddScoped<IuserServices, userServices>();
builder.Services.AddScoped<IpasswordServic, passwordServic>();
// NOTE: Additional services may need to be registered
// Services: ProductService, OrderServices, CategoryService
// Repositories: IProductRepositories, IOrderRepositories, IcategoryRepositories
builder.Services.AddDbContext<WebApiShopDBContext>(options => 
    options.UseSqlServer("Data Source = srv2\\pupils; Initial Catalog = WebApiShopDB; ..."));
```

## EF Core Power Tools
- Configuration file: `efpt.config.json`
- When database schema changes:
  1. Update the database schema
  2. Run EF Core Power Tools: right-click project ? "Generate DbContext from Database"
  3. Select entities to include from tables in `efpt.config.json`
  4. This automatically regenerates `WebApiShopDBContext.cs` and entity classes

## Testing the Repository Layer
- Mock the `WebApiShopDBContext` or use an in-memory database for unit tests
- All public methods should be testable through the interface
- Verify that `SaveChangesAsync()` is called for operations that modify data

## Known Issues and Workarounds
- **No Delete Endpoint**: `Delete(int id)` method is not implemented in any repository (only stubs exist in controllers)
- **Password not hashed**: Passwords are stored as plain text (security concern - should use hashing service before storage)
- **Login query**: `login()` method performs direct password comparison without hashing validation
