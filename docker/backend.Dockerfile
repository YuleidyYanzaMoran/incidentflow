# Backend .NET 11 — compilación en dos etapas.
# Publica el primer .csproj que no sea de pruebas. Para elegir otro: --build-arg API_PROJECT=ruta/Proyecto.csproj
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY . .
ARG API_PROJECT=""
RUN set -e; \
    if [ -z "$API_PROJECT" ]; then \
      API_PROJECT=$(find . -maxdepth 4 -name '*.csproj' ! -ipath '*test*' | head -n 1); \
    fi; \
    [ -n "$API_PROJECT" ] || { echo "No se encontró ningún .csproj en backend/"; exit 1; }; \
    echo "Publicando: $API_PROJECT"; \
    dotnet publish "$API_PROJECT" -c Release -o /app/publish /p:UseAppHost=false; \
    basename "$API_PROJECT" .csproj > /app/publish/.entry

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["sh", "-c", "exec dotnet \"$(cat .entry).dll\""]
