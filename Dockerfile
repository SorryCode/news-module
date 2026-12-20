# syntax=docker/dockerfile:1

# ---------- Етап 1: збирання ----------
# Компіляція завжди виконується на архітектурі збирача (швидко), результат — переносимий .dll.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Спочатку лише файли проєктів — щоб шар restore кешувався, поки не змінилися залежності.
COPY Directory.Build.props ./
COPY src/NewsModule.Domain/NewsModule.Domain.csproj src/NewsModule.Domain/
COPY src/NewsModule.Application/NewsModule.Application.csproj src/NewsModule.Application/
COPY src/NewsModule.Infrastructure/NewsModule.Infrastructure.csproj src/NewsModule.Infrastructure/
COPY src/NewsModule.Web/NewsModule.Web.csproj src/NewsModule.Web/
RUN dotnet restore src/NewsModule.Web/NewsModule.Web.csproj

COPY src/ src/
RUN dotnet publish src/NewsModule.Web/NewsModule.Web.csproj \
      -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Етап 2: мінімальний образ виконання ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_EnableDiagnostics=0 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false

# Оновлюємо системні пакети до виправлених версій (патчі безпеки Debian), інакше Trivy
# зупинить збірку через вразливості базового образу.
RUN apt-get update \
    && apt-get upgrade -y --no-install-recommends \
    && rm -rf /var/lib/apt/lists/*

# Каталоги для даних (монтуються як Docker volumes). Власник — непривілейований користувач app.
RUN mkdir -p /app/uploads /app/keys && chown -R app:app /app/uploads /app/keys

COPY --from=build --chown=app:app /app/publish .

# Запуск від непривілейованого користувача (створений у базових образах .NET 8).
USER app
EXPOSE 8080

# Перевірка працездатності без curl/wget: читаємо /health через bash /dev/tcp.
HEALTHCHECK --interval=15s --timeout=5s --start-period=40s --retries=5 \
  CMD bash -c 'exec 3<>/dev/tcp/127.0.0.1/8080; printf "GET /health HTTP/1.0\r\nHost: localhost\r\n\r\n" >&3; head -n1 <&3 | grep -q " 200 "' || exit 1

ENTRYPOINT ["dotnet", "NewsModule.Web.dll"]
