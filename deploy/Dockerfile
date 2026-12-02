# Build từ thư mục gốc của repo:  docker compose -f deploy/docker-compose.yml build
# Hai image: "api" (ASP.NET Core) và "web" (Caddy: phục vụ giao diện Vue, HTTPS, chuyển /api sang api).

# ---------- Giao diện Vue ----------
FROM node:22-alpine AS client
WORKDIR /src/client
COPY client/package.json client/package-lock.json ./
RUN npm ci
COPY client/ ./
RUN npm run build

# ---------- Backend ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Restore trước khi chép mã nguồn để Docker giữ cache gói NuGet giữa các lần build.
COPY src/HotelDesk.Domain/HotelDesk.Domain.csproj src/HotelDesk.Domain/
COPY src/HotelDesk.Application/HotelDesk.Application.csproj src/HotelDesk.Application/
COPY src/HotelDesk.Infrastructure/HotelDesk.Infrastructure.csproj src/HotelDesk.Infrastructure/
COPY src/HotelDesk.Api/HotelDesk.Api.csproj src/HotelDesk.Api/
RUN dotnet restore src/HotelDesk.Api/HotelDesk.Api.csproj
COPY src/ src/
RUN dotnet publish src/HotelDesk.Api/HotelDesk.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
# Chạy bằng tài khoản thường "app" có sẵn trong image .NET, không chạy bằng root.
USER $APP_UID
ENTRYPOINT ["dotnet", "HotelDesk.Api.dll"]

# ---------- Web server + HTTPS ----------
FROM caddy:2-alpine AS web
COPY deploy/caddy/ /etc/caddy/
COPY --from=client /src/client/dist /srv
