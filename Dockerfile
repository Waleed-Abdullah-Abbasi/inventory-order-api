FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/InventoryOrderAPI/InventoryOrderAPI.csproj ./InventoryOrderAPI/
RUN dotnet restore ./InventoryOrderAPI/InventoryOrderAPI.csproj
COPY src/InventoryOrderAPI/. ./InventoryOrderAPI/
WORKDIR /src/InventoryOrderAPI
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "InventoryOrderAPI.dll"]
