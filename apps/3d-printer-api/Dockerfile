FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props Fancy3DBay.slnx ./
COPY src/Fancy3DBay.Domain/Fancy3DBay.Domain.csproj src/Fancy3DBay.Domain/
COPY src/Fancy3DBay.Application/Fancy3DBay.Application.csproj src/Fancy3DBay.Application/
COPY src/Fancy3DBay.Infrastructure/Fancy3DBay.Infrastructure.csproj src/Fancy3DBay.Infrastructure/
COPY src/Fancy3DBay.Api/Fancy3DBay.Api.csproj src/Fancy3DBay.Api/
RUN dotnet restore src/Fancy3DBay.Api/Fancy3DBay.Api.csproj

COPY src/ src/
RUN dotnet publish src/Fancy3DBay.Api/Fancy3DBay.Api.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Fancy3DBay.Api.dll"]
