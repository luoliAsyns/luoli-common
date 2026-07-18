# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY . .
RUN dotnet restore Demo.Host/Demo.Host.csproj
RUN dotnet publish Demo.Host/Demo.Host.csproj -c Release -o /app

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
RUN addgroup -S app && adduser -S app -G app
USER app
WORKDIR /app
COPY --chown=app:app --from=build /app .
ENV ASPNETCORE_URLS=http://+:80
EXPOSE 80
EXPOSE 5001
HEALTHCHECK --interval=10s --timeout=5s --retries=3 \
  CMD wget --spider -q http://localhost:80/healthz || exit 1
ENTRYPOINT ["dotnet", "Demo.Host.dll"]
