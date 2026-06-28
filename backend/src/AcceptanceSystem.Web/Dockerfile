FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["Directory.Build.props", "."]
COPY ["Directory.Packages.props", "."]
COPY ["src/AcceptanceSystem.Domain/AcceptanceSystem.Domain.csproj", "src/AcceptanceSystem.Domain/"]
COPY ["src/AcceptanceSystem.Application/AcceptanceSystem.Application.csproj", "src/AcceptanceSystem.Application/"]
COPY ["src/AcceptanceSystem.Infrastructure/AcceptanceSystem.Infrastructure.csproj", "src/AcceptanceSystem.Infrastructure/"]
COPY ["src/AcceptanceSystem.Web/AcceptanceSystem.Web.csproj", "src/AcceptanceSystem.Web/"]
RUN dotnet restore "src/AcceptanceSystem.Web/AcceptanceSystem.Web.csproj"
COPY . .
WORKDIR "/src/src/AcceptanceSystem.Web"
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AcceptanceSystem.Web.dll"]
