# One file, three images: "api", "migrations" and "importer". See docker-compose.yml.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Project files first: packages are only downloaded again when one of these files changes.
COPY dotnet-tools.json ./
COPY src/TennisElo.Core/*.csproj src/TennisElo.Core/
COPY src/TennisElo.Infrastructure/*.csproj src/TennisElo.Infrastructure/
COPY src/TennisElo.Api/*.csproj src/TennisElo.Api/
COPY src/TennisElo.Importer/*.csproj src/TennisElo.Importer/
RUN dotnet tool restore \
    && dotnet restore src/TennisElo.Importer \
    && dotnet restore src/TennisElo.Api --use-current-runtime -p:PublishReadyToRun=true

COPY src/ src/

FROM build AS publish-api
# ReadyToRun compiles to machine code now rather than at each startup: the free host is slow and restarts often.
RUN dotnet publish src/TennisElo.Api --no-restore --configuration Release --output /app \
    --use-current-runtime --no-self-contained -p:PublishReadyToRun=true

FROM build AS publish-importer
RUN dotnet publish src/TennisElo.Importer --no-restore --configuration Release --output /app

# A bundle is a program that applies the migrations, without the SDK or the source code.
# EF Core starts the API to find the DbContext, so a connection string must exist. It is never opened.
FROM build AS publish-migrations
RUN ConnectionStrings__TennisElo="Host=unused" dotnet ef migrations bundle \
    --project src/TennisElo.Infrastructure \
    --startup-project src/TennisElo.Api \
    --configuration Release \
    --output /app/migrate

# The final images only contain the runtime and the program, and do not run as root.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS migrations
WORKDIR /app
COPY --from=publish-migrations /app .
USER $APP_UID
ENTRYPOINT ["./migrate"]

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS importer
WORKDIR /app
COPY --from=publish-importer /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "TennisElo.Importer.dll"]

# Last on purpose: it is the image built when no target is given, as on Render.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=publish-api /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "TennisElo.Api.dll"]
