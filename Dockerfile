FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY --from=common . ./tsqr-common
RUN rm -f ./tsqr-common/nuget.config && \
    dotnet pack ./tsqr-common/src/TSQR.Common/TSQR.Common.csproj -c Release -o /tmp/nupkg

COPY nuget.config .
RUN dotnet nuget remove source github-lstbob && \
    dotnet nuget add source /tmp/nupkg --name local-common
COPY TSQR.Communities.sln .
COPY src/TSQR.Communities.WebApi/ ./src/TSQR.Communities.WebApi/
COPY src/TSQR.Communities.Application/ ./src/TSQR.Communities.Application/
COPY src/TSQR.Communities.Domain/ ./src/TSQR.Communities.Domain/
COPY src/TSQR.Communities.Infrastructure/ ./src/TSQR.Communities.Infrastructure/

RUN dotnet restore ./src/TSQR.Communities.WebApi/TSQR.Communities.WebApi.csproj
RUN dotnet publish ./src/TSQR.Communities.WebApi/TSQR.Communities.WebApi.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update && apt-get install -y curl --no-install-recommends && rm -rf /var/lib/apt/lists/*
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "TSQR.Communities.WebApi.dll"]
