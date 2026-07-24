# Build context is the repository root (see docker-compose.yml), so paths below are relative to it.

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy csproj files first and restore, so this layer is cached unless a project reference changes.
COPY src/DocuMind.Domain/DocuMind.Domain.csproj src/DocuMind.Domain/
COPY src/DocuMind.Application/DocuMind.Application.csproj src/DocuMind.Application/
COPY src/DocuMind.Infrastructure/DocuMind.Infrastructure.csproj src/DocuMind.Infrastructure/
COPY src/DocuMind.Api/DocuMind.Api.csproj src/DocuMind.Api/
RUN dotnet restore src/DocuMind.Api/DocuMind.Api.csproj

COPY src/ src/
RUN dotnet publish src/DocuMind.Api/DocuMind.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "DocuMind.Api.dll"]
