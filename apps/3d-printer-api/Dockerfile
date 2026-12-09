FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props .editorconfig dotnet-tools.json Fancy3DBay.slnx ./
COPY src/Fancy3DBay.Domain/Fancy3DBay.Domain.csproj src/Fancy3DBay.Domain/
COPY src/Fancy3DBay.Application/Fancy3DBay.Application.csproj src/Fancy3DBay.Application/
COPY src/Fancy3DBay.Infrastructure/Fancy3DBay.Infrastructure.csproj src/Fancy3DBay.Infrastructure/
COPY src/Fancy3DBay.Api/Fancy3DBay.Api.csproj src/Fancy3DBay.Api/
RUN dotnet restore src/Fancy3DBay.Api/Fancy3DBay.Api.csproj && dotnet tool restore

COPY src/ src/

FROM build AS bundle
ARG RID=linux-x64
# A self-contained bundle runs without the SDK, so the migration image stays small.
RUN dotnet ef migrations bundle --project src/Fancy3DBay.Infrastructure \
    --self-contained -r $RID --output /out/efbundle --force

FROM build AS publish
RUN dotnet publish src/Fancy3DBay.Api/Fancy3DBay.Api.csproj -c Release --no-restore -o /app

# Applies pending migrations and exits; build with `--target migrations` and run as a Job before the api rolls out.
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0 AS migrations
WORKDIR /app
RUN apt-get update && apt-get upgrade -y && rm -rf /var/lib/apt/lists/*
COPY --from=bundle /out/efbundle .
USER $APP_UID
ENTRYPOINT ["/bin/sh", "-c", "exec ./efbundle --connection \"$ConnectionStrings__DefaultConnection\""]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get upgrade -y && rm -rf /var/lib/apt/lists/*
COPY --from=publish /app .

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Fancy3DBay.Api.dll"]
