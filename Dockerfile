# Build stage — .NET 9 Alpine SDK
FROM mcr.microsoft.com/dotnet/sdk:9.0-alpine AS build
WORKDIR /src
COPY . .
RUN dotnet restore src/DockerBosun.Host/DockerBosun.Host.csproj \
 && dotnet publish src/DockerBosun.Host/DockerBosun.Host.csproj -c Release -o /app --no-restore

# Runtime stage — .NET 9 Alpine ASP.NET runtime (the bot hosts Kestrel for the RPC server)
# + Docker CLI (for /update and /upgrade)
FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine
RUN apk add --no-cache docker-cli docker-cli-buildx docker-cli-compose
WORKDIR /app
COPY --from=build /app .
# The bot reads its config from env (BOSUN_*) and cluster.json (BOSUN_CLUSTER_FILE).
ENTRYPOINT ["dotnet", "DockerBosun.Host.dll"]
