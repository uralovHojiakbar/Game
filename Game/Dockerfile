# -------- Build stage --------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Game.csproj ./
RUN dotnet restore

COPY . ./
RUN dotnet publish -c Release -o /app/publish --no-restore

# -------- Runtime stage --------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Render port binding (PORT bo'lmasa 10000 ishlaydi)
ENV ASPNETCORE_URLS=http://0.0.0.0:${PORT:-10000}

COPY --from=build /app/publish ./

CMD ["dotnet", "Game.dll"]
