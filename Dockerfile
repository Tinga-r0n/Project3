# Base Image
FROM mcr.microsoft.com/dotnet/aspnet:6.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 81

# Build Image
FROM mcr.microsoft.com/dotnet/sdk:6.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore "RaffleWebApi.csproj" --runtime linux-x64
RUN dotnet build "RaffleWebApi.csproj" -c Release --no-restore

# Publish the application
FROM build AS publish
RUN dotnet publish "RaffleWebApi.csproj" -c Release -o /app/publish --no-restore

# Final Image
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet","RaffleWebApi.dll"]