using Microsoft.Extensions.DependencyInjection;
using TSQR.Communities.Application.CountryCommands;
using TSQR.Communities.Application.CityCommands;
using TSQR.Communities.Application.NeighbourhoodCommands;
using TSQR.Communities.Application.CommunityCommands;
using TSQR.Communities.Application.MembershipCommands;

namespace TSQR.Communities.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddCountryFeatures(this IServiceCollection services)
    {
        services.AddScoped<IInteractor<CreateCountryCommand, Result<CountryId>>, CreateCountryCommandHandler>();
        return services;
    }

    public static IServiceCollection AddCityFeatures(this IServiceCollection services)
    {
        services.AddScoped<IInteractor<CreateCityCommand, Result<CityId>>, CreateCityCommandHandler>();
        return services;
    }

    public static IServiceCollection AddNeighbourhoodFeatures(this IServiceCollection services)
    {
        services.AddScoped<IInteractor<CreateNeighbourhoodCommand, Result<NeighbourhoodId>>, CreateNeighbourhoodCommandHandler>();
        return services;
    }

    public static IServiceCollection AddCommunityFeatures(this IServiceCollection services)
    {
        services.AddScoped<IInteractor<CreateCommunityCommand, Result<CommunityId>>, CreateCommunityCommandHandler>();
        services.AddScoped<IInteractor<UpdateCommunityCommand, Result>, UpdateCommunityCommandHandler>();
        services.AddScoped<IInteractor<ConfirmCommunityCommand, Result>, ConfirmCommunityCommandHandler>();
        services.AddScoped<IInteractor<SuspendCommunityCommand, Result>, SuspendCommunityCommandHandler>();
        services.AddScoped<IInteractor<ArchiveCommunityCommand, Result>, ArchiveCommunityCommandHandler>();
        services.AddScoped<IInteractor<QuickRegisterCommunityCommand, Result<CommunityId>>, QuickRegisterCommunityCommandHandler>();
        return services;
    }

    public static IServiceCollection AddMembershipFeatures(this IServiceCollection services)
    {
        services.AddScoped<IInteractor<JoinCommunityCommand, Result<MembershipResult>>, JoinCommunityCommandHandler>();
        services.AddScoped<IInteractor<LeaveCommunityCommand, Result>, LeaveCommunityCommandHandler>();
        services.AddScoped<IInteractor<SwitchActiveCommunityCommand, Result<MembershipResult>>, SwitchActiveCommunityCommandHandler>();
        return services;
    }

    public static IServiceCollection AddApplicationFeatures(this IServiceCollection services)
    {
        services.AddCountryFeatures();
        services.AddCityFeatures();
        services.AddNeighbourhoodFeatures();
        services.AddCommunityFeatures();
        services.AddMembershipFeatures();
        return services;
    }
}
