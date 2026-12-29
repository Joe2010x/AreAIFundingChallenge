# --- build ------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY FundingAssistant.sln ./
COPY src/FundingAssistant.Core/FundingAssistant.Core.csproj src/FundingAssistant.Core/
COPY src/FundingAssistant.Api/FundingAssistant.Api.csproj src/FundingAssistant.Api/

RUN dotnet restore src/FundingAssistant.Api/FundingAssistant.Api.csproj

COPY src/FundingAssistant.Core src/FundingAssistant.Core
COPY src/FundingAssistant.Api src/FundingAssistant.Api
COPY data data
COPY docs docs

RUN dotnet publish src/FundingAssistant.Api/FundingAssistant.Api.csproj -c Release -o /app/publish --no-restore

# --- runtime ----------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish ./
COPY --from=build /src/data ./data

ENV ASPNETCORE_URLS=http://+:8080
ENV FUNDING_SEED_DIR=/app/data/seed
EXPOSE 8080

ENTRYPOINT ["dotnet", "FundingAssistant.Api.dll"]
