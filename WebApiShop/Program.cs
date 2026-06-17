using Microsoft.EntityFrameworkCore;
using Repository;
using Service;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped < IuserRepositories, userRepositories>();
builder.Services.AddScoped<IuserServices, userServices>();
builder.Services.AddScoped<IpasswordServic ,passwordServic>();
builder.Services.AddDbContext<WebApiShopDBContext>(options => 
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=srv2\\pupils;Initial Catalog=WebApiShopDB;Integrated Security=True;Trust Server Certificate=True;Pooling=false"));

builder.Services.AddExceptionHandler<Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware>();
builder.Services.AddProblemDetails();

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
// Configure the HTTP request pipeline.
app.UseExceptionHandler();
app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseAuthorization();

app.MapControllers();

app.Run();
