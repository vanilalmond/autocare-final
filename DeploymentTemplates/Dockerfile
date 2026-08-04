# File overview: Container build instructions for publishing and running the AutoCare ASP.NET Core application.
# Review environment-specific values, credentials, ports, and host names before deployment.

# Optional production container build for AutoCare.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["AutoCare.csproj", "./"]
RUN dotnet restore "./AutoCare.csproj"
COPY . .
RUN dotnet publish "./AutoCare.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AutoCare.dll"]
