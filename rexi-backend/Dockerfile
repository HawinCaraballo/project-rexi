# Imagen de producción de la API de Rexi (.NET 10).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Rexi.sln ./
COPY src/Rexi.API/Rexi.API.csproj src/Rexi.API/
COPY src/Rexi.Application/Rexi.Application.csproj src/Rexi.Application/
COPY src/Rexi.Domain/Rexi.Domain.csproj src/Rexi.Domain/
COPY src/Rexi.Infrastructure/Rexi.Infrastructure.csproj src/Rexi.Infrastructure/
RUN dotnet restore src/Rexi.API/Rexi.API.csproj
COPY src/ src/
RUN dotnet publish src/Rexi.API/Rexi.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Rexi.API.dll"]
