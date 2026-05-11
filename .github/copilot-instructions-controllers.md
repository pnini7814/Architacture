# Controller Layer Instructions

## Overview
Controllers handle HTTP requests and responses following the RESTful API pattern. All controllers inherit from `ControllerBase` and use dependency injection to access Service layer interfaces.

## Architecture Pattern
- **Pattern**: Repository Pattern with Service Layer abstraction
- **Routing**: `[Route("api/[controller]")]` with conventional routing
- **Response Format**: JSON with DTOs (Data Transfer Objects)
- **Async/Await**: All endpoints are async (`Task<T>`)

## Project Structure
```
WebApiShop/Controllers/
??? UsersController.cs              # User management endpoints
??? ProductControllers.cs            # Product endpoints
??? CategoryController.cs            # Category endpoints
??? OrderController.cs               # Order endpoints
??? PasswordController.cs            # Password validation endpoints
```

## Standard Controller Template

### 1. UsersController.cs Pattern
```csharp
[Route("api/[controller]")]
[ApiController]
public class UsersController : ControllerBase
{
    IuserServices Services;  // Injected via constructor
    
    public UsersController(IuserServices services)
    {
        this.Services = services;
    }
    
    // HTTP methods follow: GET, GET by ID, POST, PUT, DELETE
}
```

### 2. Controller Attributes (REQUIRED)
- `[Route("api/[controller]")]` - Sets the base route for all endpoints
- `[ApiController]` - Enables automatic model validation and error handling
- **Important**: Missing these attributes will cause routing to fail

## Endpoint Conventions

### GET All Entities
```csharp
[HttpGet]
public async Task<IEnumerable<UserDTO>> Get()
{
    return await Services.GetUsers();
}
```
- Returns: `IEnumerable<UserDTO>`
- Status: 200 OK (implicit)

### GET by ID
```csharp
[HttpGet("{id}")]
public async Task<ActionResult<UserDTO>> Get(int id)
{
    UserDTO user = await Services.GetUserById(id);
    if (user.UserId == id)
        return Ok(user);
    return NotFound();
}
```
- Returns: `ActionResult<T>` to allow multiple return types
- Checks entity exists before returning `Ok(user)`
- Returns 404 NotFound if entity doesn't exist

### POST (Create)
```csharp
[HttpPost]
public async Task<ActionResult<UserDTO>> Post([FromBody] UserDTO user)
{
    UserDTO _service = await Services.CreateUser(user);
    if (_service != null)
        return CreatedAtAction(nameof(Get), new { Id = _service.UserId }, _service);
    return NoContent();
}
```
- Uses `[FromBody]` attribute to bind request body
- Returns: `CreatedAtAction()` with Location header pointing to GET endpoint
- Returns 204 NoContent if creation fails

### PUT (Update)
```csharp
[HttpPut("{id}")]
public async Task<ActionResult> Put(int id, [FromBody] UserDTO loggedUser)
{
    try
    {
        await Services.UpdateUser(id, loggedUser);
        return Ok();
    }
    catch (Exception ex)
    {
        return BadRequest(ex.Message);
    }
}
```
- Uses try-catch for error handling
- Returns: 200 OK on success
- Returns: 400 BadRequest with exception message on failure

### DELETE
```csharp
[HttpDelete("{id}")]
public void Delete(int id)
{
    // Implementation stub - not currently used
}
```
- **Note**: All Delete methods are currently empty stubs

### Custom Routes
```csharp
[HttpPost("login")]
public async Task<ActionResult<UserDTO>> Post1([FromBody] LoginUserDTO loggedUser)
{
    UserDTO? user = await Services.login(loggedUser);
    if (user != null)
        return CreatedAtAction(nameof(Get), new { user.UserId }, user);
    return NoContent();
}
```
- Custom route: `POST api/users/login`
- Method name `Post1` follows pattern when multiple POST methods exist

## HTTP Status Code Conventions

| Code | Usage | Example |
|------|-------|---------|
| 200 OK | Successful GET/PUT | Return single entity or list |
| 201 Created | Successful POST | Use `CreatedAtAction()` |
| 204 No Content | Operation successful but no data | When creation fails |
| 400 Bad Request | Invalid input or validation error | Exception handling, weak password |
| 404 Not Found | Entity doesn't exist | GET by ID with no result |
| 500 Internal Server Error | Unhandled exception | Avoid - handle in try-catch |

## Parameter Binding Attributes

| Attribute | Usage |
|-----------|-------|
| `[FromBody]` | Bind request body (POST/PUT with objects) |
| `[FromRoute]` | Bind URL path parameters (id in `{id}`) |
| `[FromQuery]` | Bind query string parameters (e.g., `?maxPrice=100`) |

### Example with QueryString (ProductControllers.cs)
```csharp
[HttpGet]
public async Task<IEnumerable<ProductDTO>> Get(
    [FromQuery] int[]? categoryId, 
    [FromQuery] decimal maxPrice, 
    [FromQuery] decimal minPrice)
{
    return await Services.GetProducts(categoryId, maxPrice, minPrice);
}
```

## Dependency Injection

### Registration (in Program.cs)
```csharp
builder.Services.AddScoped<IuserServices, userServices>();
builder.Services.AddScoped<IpasswordServic, passwordServic>();
```

### Constructor Injection Pattern (REQUIRED)
```csharp
private IuserServices _services;

public UsersController(IuserServices services)
{
    _services = services;
}
```
- Never instantiate services with `new` keyword
- Always use constructor injection
- Use private read-only field naming convention: `_serviceName`

## DTO Data Transfer Objects

### Key DTOs
- `UserDTO(int UserId, string UserName, string Password, string FirstName, string LastName)`
- `ProductDTO(int ProductId, string ProductName, decimal Price, string CategoryName, string Description)`
- `OrderDTO(int OrderId, DateOnly OrderDate, decimal OrderSum, int UserId, ICollection<OrderItemDTO> OrderItems)`
- `LoginUserDTO([EmailAddress][Required] string UserName, [Required] string Password)`

### Usage
- Controllers accept and return DTOs, NOT entities
- Service layer maps Entities ? DTOs using AutoMapper
- DTOs provide API contract and hide internal entity structure

## Naming Conventions

| Item | Convention | Example |
|------|-----------|---------|
| Class | PascalCase | `UsersController`, `ProductControllers` |
| Route parameter | lowercase | `{id}` |
| Method | Action name | `Get`, `Post`, `Post1`, `Put`, `Delete` |
| Interface injection field | `_camelCase` or `FieldName` | `Services`, `_services` |
| DTO parameter | PascalCase | `user`, `loggedUser` |

## Common Patterns

### 1. Standard CRUD Naming
```csharp
[HttpGet] Get()              // GET /api/users
[HttpGet("{id}")] Get(id)    // GET /api/users/5
[HttpPost] Post()            // POST /api/users
[HttpPut("{id}")] Put(id)    // PUT /api/users/5
[HttpDelete("{id}")] Delete(id) // DELETE /api/users/5
```

### 2. Error Handling Pattern (Preferred)
```csharp
try
{
    await Services.UpdateUser(id, user);
    return Ok();
}
catch (Exception ex)
{
    return BadRequest(ex.Message);
}
```

### 3. Null Checking Pattern
```csharp
UserDTO? user = await Services.GetUserById(id);
if (user != null)
    return Ok(user);
return NotFound();
```

### 4. CreatedAtAction Pattern
```csharp
UserDTO result = await Services.CreateUser(user);
if (result != null)
    return CreatedAtAction(nameof(Get), new { Id = result.UserId }, result);
return NoContent();
```

## API Contract Examples

### User Management
```
GET    /api/users           ? Get all users
GET    /api/users/5         ? Get user by ID
POST   /api/users           ? Create new user
POST   /api/users/login     ? Login user
PUT    /api/users/5         ? Update user
DELETE /api/users/5         ? Delete user (stub)
```

### Products
```
GET    /api/productcontrollers              ? Get all products
GET    /api/productcontrollers/5            ? Get product by ID
GET    /api/productcontrollers?minPrice=10&maxPrice=100&categoryId=2 ? Filter products
```

### Password Validation
```
POST   /api/password        ? Validate password strength
POST   /api/password/check  ? Check password hardness
```

## Known Issues and Workarounds

### 1. Null Reference Exception Risk (userServices.cs)
- `GetUserById()` can return null, but controller assumes it has a value
- **Fix**: Add null check before accessing `user.UserId`

### 2. Multiple GET Methods (ProductControllers.cs)
- Two `Get()` methods with different signatures cause routing ambiguity
- **Issue**: ASP.NET may not route correctly
- **Fix**: Use `[Route]` attribute to differentiate or use action names

### 3. Method Naming (UsersController.cs)
- `Post1()` method for login endpoint is unclear
- **Better**: Use `[HttpPost("login")] Login()` naming

### 4. Delete Endpoint Not Implemented
- All controllers have empty `Delete()` stubs
- **Implementation needed** when deleting functionality is required

### 5. No Authentication/Authorization
- No `[Authorize]` attributes on endpoints
- Passwords stored plaintext, comparison without hashing
- **Security concern**: Implement JWT or similar before production

### 6. Missing Controller Attributes
- CategoryController missing `[Route("api/[controller]")]` and `[ApiController]`
- Any new controller MUST include these attributes
- **Result of missing**: Routes will not work, validation won't run
