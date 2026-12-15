# Stage 1: Build React SPA
FROM node:22-alpine AS client-build
WORKDIR /app/client
COPY client/package*.json ./
RUN npm ci
COPY client/ ./
RUN npm run build

# Stage 2: Build .NET 9 API
FROM mcr.microsoft.com/dotnet/sdk:9.0-alpine AS api-build
WORKDIR /app
COPY DriveVault.sln ./
COPY src/DriveVault.Entities/DriveVault.Entities.csproj src/DriveVault.Entities/
COPY src/DriveVault.DataAccess/DriveVault.DataAccess.csproj src/DriveVault.DataAccess/
COPY src/DriveVault.Business/DriveVault.Business.csproj src/DriveVault.Business/
COPY src/DriveVault.Api/DriveVault.Api.csproj src/DriveVault.Api/
RUN dotnet restore src/DriveVault.Api/DriveVault.Api.csproj

COPY src/ src/
COPY --from=client-build /app/client/dist src/DriveVault.Api/wwwroot
RUN dotnet publish src/DriveVault.Api/DriveVault.Api.csproj -c Release -o /out --no-restore

# Stage 3: Minimal Runtime Image
FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=api-build /out ./
ENTRYPOINT ["dotnet", "DriveVault.Api.dll"]
