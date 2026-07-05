namespace TSQR.Communities.WebApi.Controllers.Dtos;

public record CreateCountryRequest(string Name, string Code);
public record CreateCityRequest(string Name, int CountryId);
public record CreateNeighbourhoodRequest(string Name, int CityId);
public record CreateCommunityRequest(int NeighbourhoodId, string Name, string Description, string? ContactEmail, string? ContactPhone);
public record UpdateCommunityRequest(int Id, string Name, string Description, string? ContactEmail, string? ContactPhone);
public record QuickRegisterCommunityRequest(string Country, string City, string Neighbourhood, string Name, string Description, string? ContactEmail, string? ContactPhone);
