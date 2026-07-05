namespace TSQR.Communities.Application.CountryCommands;

public record CreateCountryCommand(string Name, string Code);

public sealed class CreateCountryCommandHandler(IRepository<Country, CountryId> repository)
    : IInteractor<CreateCountryCommand, Result<CountryId>>
{
    public async Task<Result<CountryId>> ExecuteAsync(CreateCountryCommand command, CancellationToken ct = default)
    {
        var country = new Country(command.Name, command.Code);
        await repository.AddAsync(country, ct);
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return country.Id;
    }
}
