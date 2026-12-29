FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/ConexaoSolidaria.Doacoes.Worker/ConexaoSolidaria.Doacoes.Worker.csproj", "src/ConexaoSolidaria.Doacoes.Worker/"]
COPY ["src/ConexaoSolidaria.Doacoes.Application/ConexaoSolidaria.Doacoes.Application.csproj", "src/ConexaoSolidaria.Doacoes.Application/"]
COPY ["src/ConexaoSolidaria.Doacoes.Infrastructure/ConexaoSolidaria.Doacoes.Infrastructure.csproj", "src/ConexaoSolidaria.Doacoes.Infrastructure/"]
RUN dotnet restore "src/ConexaoSolidaria.Doacoes.Worker/ConexaoSolidaria.Doacoes.Worker.csproj"
COPY . .
RUN dotnet publish "src/ConexaoSolidaria.Doacoes.Worker/ConexaoSolidaria.Doacoes.Worker.csproj" -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "ConexaoSolidaria.Doacoes.Worker.dll"]
