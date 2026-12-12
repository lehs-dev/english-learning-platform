FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/EStudy.Api/EStudy.Api.csproj src/EStudy.Api/
COPY src/EStudy.Application/EStudy.Application.csproj src/EStudy.Application/
COPY src/EStudy.Domain/EStudy.Domain.csproj src/EStudy.Domain/
COPY src/EStudy.Infrastructure/EStudy.Infrastructure.csproj src/EStudy.Infrastructure/
RUN dotnet restore src/EStudy.Api/EStudy.Api.csproj --disable-parallel
COPY src/ src/
RUN dotnet publish src/EStudy.Api/EStudy.Api.csproj \
    -c Release \
    --no-restore \
    -m:1 \
    -p:UseSharedCompilation=false \
    -nr:false \
    -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends ffmpeg espeak-ng \
    && rm -rf /var/lib/apt/lists/*
RUN install -d -m 0700 -o "$APP_UID" /var/lib/estudy/keys
COPY --from=build /publish/ ./
USER $APP_UID
ENTRYPOINT ["dotnet", "EStudy.Api.dll"]
