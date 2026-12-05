# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY nuget.config .

COPY TSQR.Communities.sln .
COPY src/TSQR.Communities.WebApi/ ./src/TSQR.Communities.WebApi/
COPY src/TSQR.Communities.Application/ ./src/TSQR.Communities.Application/
COPY src/TSQR.Communities.Domain/ ./src/TSQR.Communities.Domain/
COPY src/TSQR.Communities.Infrastructure/ ./src/TSQR.Communities.Infrastructure/

RUN --mount=type=secret,id=nuget_token \
    GITHUB_PACKAGES_TOKEN="$(cat /run/secrets/nuget_token)" \
    dotnet restore ./src/TSQR.Communities.WebApi/TSQR.Communities.WebApi.csproj
RUN dotnet publish ./src/TSQR.Communities.WebApi/TSQR.Communities.WebApi.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update && apt-get install -y curl --no-install-recommends && rm -rf /var/lib/apt/lists/*
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "TSQR.Communities.WebApi.dll"]
