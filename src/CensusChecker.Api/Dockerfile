# Build context is the repository root (see docker-compose.yml).
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props ./
COPY data/Data.targets data/
COPY src/CensusChecker.Core/CensusChecker.Core.csproj src/CensusChecker.Core/
COPY src/CensusChecker.Rag/CensusChecker.Rag.csproj src/CensusChecker.Rag/
COPY src/CensusChecker.Api/CensusChecker.Api.csproj src/CensusChecker.Api/
RUN dotnet restore src/CensusChecker.Api/CensusChecker.Api.csproj

COPY data/rules data/rules
COPY data/guidance data/guidance
COPY src/CensusChecker.Core/ src/CensusChecker.Core/
COPY src/CensusChecker.Rag/ src/CensusChecker.Rag/
COPY src/CensusChecker.Api/ src/CensusChecker.Api/
RUN dotnet publish src/CensusChecker.Api/CensusChecker.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build --chown=$APP_UID:$APP_UID /app .
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
ENTRYPOINT ["dotnet", "CensusChecker.Api.dll"]
