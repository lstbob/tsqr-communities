using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using TSQR.Communities.Application;
using TSQR.Communities.Infrastructure.Dapper;
using TSQR.Communities.Infrastructure.Dapper.Mappings;
using TSQR.Communities.Infrastructure.Dapper.Repositories;
using TSQR.Communities.WebApi.Controllers.Dtos;
using TSQR.Communities.WebApi.Middleware;
using TSQR.Communities.WebApi.Queries;

TypeHandlerRegistrations.EnsureRegistered();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSection["Key"] ?? throw new InvalidOperationException("JWT Key not configured.");
var jwtIssuer = jwtSection["Issuer"] ?? "tsqr-autheo";
var jwtAudience = jwtSection["Audience"] ?? "tsqr-services";

builder
    .Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero,
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

builder
    .Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = ctx =>
        {
            var firstError = ctx.ModelState.FirstOrDefault(kvp => kvp.Value?.Errors.Count > 0);
            var error = firstError.Value?.Errors.FirstOrDefault();
            var code = firstError.Key;
            var message = error?.ErrorMessage ?? "Validation failed.";
            return new BadRequestObjectResult(new ErrorResponse(code, message));
        };
    });

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddScoped<ISqlUnitOfWork>(_ => new DapperUnitOfWork(connectionString));
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ISqlUnitOfWork>());

builder.Services.AddSingleton<ISqlEntityMapping<Country>, CountryMapping>();
builder.Services.AddSingleton<ISqlEntityMapping<City>, CityMapping>();
builder.Services.AddSingleton<ISqlEntityMapping<Neighbourhood>, NeighbourhoodMapping>();
builder.Services.AddSingleton<ISqlEntityMapping<Community>, CommunityMapping>();

builder.Services.AddScoped<IRepository<Country, CountryId>, SqlRepository<Country, CountryId>>();
builder.Services.AddScoped<IRepository<City, CityId>, SqlRepository<City, CityId>>();
builder.Services.AddScoped<IRepository<Neighbourhood, NeighbourhoodId>, SqlRepository<Neighbourhood, NeighbourhoodId>>();
builder.Services.AddScoped<IRepository<Community, CommunityId>, SqlRepository<Community, CommunityId>>();

builder.Services.AddSingleton<IDashboardQueries>(_ => new DashboardQueries(connectionString));
builder.Services.AddSingleton<IGeographyQueries>(_ => new GeographyQueries(connectionString));

builder.Services.AddApplicationFeatures();

builder.Services.AddScoped<IInteractor<GetDashboardStatsQuery, DashboardStats>, GetDashboardStatsHandler>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.MapOpenApi();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
