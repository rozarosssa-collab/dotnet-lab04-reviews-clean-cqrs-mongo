# Збірка з кореня репозиторію (контекст має бачити всі проєкти сервісу):
#   docker build -f Services/Catalog/Catalog.Api/Dockerfile -t catalog-api .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Services/Catalog/ Services/Catalog/
RUN dotnet publish Services/Catalog/Catalog.Api/Catalog.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
# рядок підключення передається змінною ConnectionStrings__CatalogDb
ENTRYPOINT ["dotnet", "Catalog.Api.dll"]
