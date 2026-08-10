FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /app

# Copy csproj files and restore dependencies
COPY src/PGMS.Api/PGMS.Api.csproj src/PGMS.Api/
COPY src/PGMS.Application/PGMS.Application.csproj src/PGMS.Application/
COPY src/PGMS.Domain/PGMS.Domain.csproj src/PGMS.Domain/
COPY src/PGMS.Infrastructure/PGMS.Infrastructure.csproj src/PGMS.Infrastructure/
COPY src/PGMS.Shared/PGMS.Shared.csproj src/PGMS.Shared/
RUN dotnet restore src/PGMS.Api/PGMS.Api.csproj

# Copy the rest of the files and build the app
COPY src/ src/
RUN dotnet publish src/PGMS.Api/PGMS.Api.csproj -c Release -o /out

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /out .
ENV ASPNETCORE_HTTP_PORTS=80
ENV DOTNET_USE_POLLING_FILE_WATCHER=true
EXPOSE 80
ENTRYPOINT ["dotnet", "PGMS.Api.dll"]
