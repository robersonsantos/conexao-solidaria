FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/ConexaoSolidaria.Campanhas.API/ConexaoSolidaria.Campanhas.API.csproj", "src/ConexaoSolidaria.Campanhas.API/"]
COPY ["src/ConexaoSolidaria.Campanhas.Application/ConexaoSolidaria.Campanhas.Application.csproj", "src/ConexaoSolidaria.Campanhas.Application/"]
COPY ["src/ConexaoSolidaria.Campanhas.Domain/ConexaoSolidaria.Campanhas.Domain.csproj", "src/ConexaoSolidaria.Campanhas.Domain/"]
COPY ["src/ConexaoSolidaria.Campanhas.Infrastructure/ConexaoSolidaria.Campanhas.Infrastructure.csproj", "src/ConexaoSolidaria.Campanhas.Infrastructure/"]
RUN dotnet restore "src/ConexaoSolidaria.Campanhas.API/ConexaoSolidaria.Campanhas.API.csproj"
COPY . .
RUN dotnet publish "src/ConexaoSolidaria.Campanhas.API/ConexaoSolidaria.Campanhas.API.csproj" -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "ConexaoSolidaria.Campanhas.API.dll"]
