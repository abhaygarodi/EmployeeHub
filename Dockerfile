# ---------- Build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Restore first, in its own layer, so it is cached until the project file changes.
COPY src/EmployeeHub.Web/EmployeeHub.Web.csproj src/EmployeeHub.Web/
RUN dotnet restore src/EmployeeHub.Web/EmployeeHub.Web.csproj

COPY src/ src/
RUN dotnet publish src/EmployeeHub.Web/EmployeeHub.Web.csproj -c Release -o /app/publish --no-restore

# ---------- Runtime stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# The SQLite database lives in a folder the non-root "app" user can write to.
RUN mkdir -p /app/data && chown "$APP_UID" /app/data
USER $APP_UID

ENV ConnectionStrings__Default="Data Source=/app/data/employeehub.db"
EXPOSE 8080
ENTRYPOINT ["dotnet", "EmployeeHub.Web.dll"]
