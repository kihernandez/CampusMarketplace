
# Build the application
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy the web project file and restore dependencies
COPY CampusMarketplace.Web/CampusMarketplace.Web.csproj CampusMarketplace.Web/
RUN dotnet restore CampusMarketplace.Web/CampusMarketplace.Web.csproj

# Copy the rest of the source code
COPY . .

# Publish the web application
RUN dotnet publish CampusMarketplace.Web/CampusMarketplace.Web.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Run the published application
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

# Render routes traffic to port 8080
ENV ASPNETCORE_URLS=http://0.0.0.0:10000
EXPOSE 10000

ENTRYPOINT ["dotnet", "CampusMarketplace.Web.dll"]
