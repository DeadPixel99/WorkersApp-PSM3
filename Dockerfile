# ============================================================
# Experiment 3 / PSM3 — WorkersApp Multi-Stage Dockerfile
# ASP.NET Core 8.0 + PostgreSQL (Npgsql)
# ============================================================

# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY WorkersApp/WorkersApp.csproj WorkersApp/
RUN dotnet restore WorkersApp/WorkersApp.csproj

COPY WorkersApp/ WorkersApp/
WORKDIR /src/WorkersApp
RUN dotnet publish -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Security: non-root user
RUN groupadd -r appuser && useradd -r -g appuser -s /bin/false appuser

COPY --from=build /app/publish .

# Use port 8080 (non-privileged)
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

# Switch to non-root
USER appuser

HEALTHCHECK --interval=30s --timeout=5s --retries=3 \
  CMD curl -f http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "WorkersApp.dll"]
