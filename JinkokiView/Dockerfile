FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["JinkokiView/JinkokiView.csproj", "JinkokiView/"]
RUN dotnet restore "JinkokiView/JinkokiView.csproj"
COPY . .
WORKDIR "/src/JinkokiView"
RUN dotnet build "./JinkokiView.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./JinkokiView.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app

USER root
RUN mkdir -p /app/DataProtection-Keys \
    && chown -R $APP_UID:$APP_UID /app/DataProtection-Keys
USER $APP_UID
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "JinkokiView.dll"]
