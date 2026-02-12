# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj and restore dependencies
COPY ["starter.api/starter.api.csproj", "starter.api/"]
COPY ["iam.plugin/iam.plugin.csproj", "iam.plugin/"]
RUN dotnet restore "starter.api/starter.api.csproj"

# Copy everything else and build
COPY . .
WORKDIR "/src/starter.api"
RUN dotnet build "starter.api.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "starter.api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

# Copy published files
COPY --from=publish /app/publish .

# Run as non-root user
USER $APP_UID

ENTRYPOINT ["dotnet", "starter.api.dll"]
