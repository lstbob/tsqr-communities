namespace TSQR.Communities.Application.CountryCommands;

public record CreateCountryCommand(string Name, string Code);

public sealed class CreateCountryCommandHandler(ILocationRepository repository)
    : IInteractor<CreateCountryCommand, Result<CountryId>>
{
    public async Task<Result<CountryId>> ExecuteAsync(CreateCountryCommand command, CancellationToken ct = default)
    {
        var codeResult = CountryCode.Create(command.Code);
        if (codeResult.IsFailure)
            return Result<CountryId>.Failure(codeResult.Error);

        var country = await repository.AddCountryAsync(command.Name, codeResult.Value, ct);
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return country.Id;
    }
}
