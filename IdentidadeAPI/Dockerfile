FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["src/ConexaoSolidaria.Identidade.API/ConexaoSolidaria.Identidade.API.csproj", "src/ConexaoSolidaria.Identidade.API/"]
COPY ["src/ConexaoSolidaria.Identidade.Application/ConexaoSolidaria.Identidade.Application.csproj", "src/ConexaoSolidaria.Identidade.Application/"]
COPY ["src/ConexaoSolidaria.Identidade.Domain/ConexaoSolidaria.Identidade.Domain.csproj", "src/ConexaoSolidaria.Identidade.Domain/"]
COPY ["src/ConexaoSolidaria.Identidade.Infrastructure/ConexaoSolidaria.Identidade.Infrastructure.csproj", "src/ConexaoSolidaria.Identidade.Infrastructure/"]
RUN dotnet restore "src/ConexaoSolidaria.Identidade.API/ConexaoSolidaria.Identidade.API.csproj"

COPY src/ src/
RUN dotnet publish "src/ConexaoSolidaria.Identidade.API/ConexaoSolidaria.Identidade.API.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=build /app/publish .

USER $APP_UID
ENTRYPOINT ["dotnet", "ConexaoSolidaria.Identidade.API.dll"]
