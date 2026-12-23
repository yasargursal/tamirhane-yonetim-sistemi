# 1) Arayüzü derle
FROM node:26-alpine AS frontend
WORKDIR /src
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

# 2) API'yi derle
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src
COPY backend/src/Api/Api.csproj ./
RUN dotnet restore
COPY backend/src/Api/ ./
RUN dotnet publish -c Release -o /out --no-restore

# 3) Yalnızca çalışması gerekenler. Derleme araçları ve kaynak kod son pakete girmez.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=backend /out ./
COPY --from=frontend /src/dist ./wwwroot
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Api.dll"]
