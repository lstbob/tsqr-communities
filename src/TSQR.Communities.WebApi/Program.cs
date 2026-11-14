using TSQR.Common.WebApi;
using TSQR.Communities.Application;
using TSQR.Communities.Infrastructure.Dapper;
using TSQR.Communities.Infrastructure.Dapper.Mappings;
using TSQR.Communities.Infrastructure.Dapper.Queries;
using TSQR.Communities.WebApi.Authorization;
using TSQR.Communities.WebApi.Controllers.Dtos;
using TSQR.Communities.WebApi.Queries;

TypeHandlerRegistrations.EnsureRegistered();

var builder = WebApplication.CreateBuilder(args);

builder.AddTsqrApiDefaults(options =>
{
    options.ServiceName = "tsqr-communities";
    options.ConfigureAuthorization = authorization =>
    {
        authorization.AddPolicy(AuthorizationPolicies.PlatformAdmin, policy =>
            policy.RequireRole(AuthorizationRoles.Admin));

        authorization.AddPolicy(AuthorizationPolicies.CommunityModerator, policy =>
            policy.RequireRole(AuthorizationRoles.Admin, AuthorizationRoles.LocationCoordinator));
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

builder.Services.AddScoped<ICommunityQueries, CommunityQueries>();
builder.Services.AddScoped<IDashboardQueries, DashboardQueries>();
builder.Services.AddScoped<IGeographyQueries, GeographyQueries>();

builder.Services.AddApplicationFeatures();

builder.Services.AddScoped<IInteractor<GetDashboardStatsQuery, DashboardStats>, GetDashboardStatsHandler>();

var app = builder.Build();

app.UseTsqrApiDefaults();
app.Run();
