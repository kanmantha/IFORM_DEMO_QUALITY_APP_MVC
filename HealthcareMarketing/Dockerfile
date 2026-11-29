FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY HealthcareMarketing.slnx ./
COPY src/HealthcareMarketing.Shared/HealthcareMarketing.Shared.csproj src/HealthcareMarketing.Shared/
COPY src/HealthcareMarketing.Api/HealthcareMarketing.Api.csproj src/HealthcareMarketing.Api/
COPY src/HealthcareMarketing.Web/HealthcareMarketing.Web.csproj src/HealthcareMarketing.Web/

RUN dotnet restore HealthcareMarketing.slnx

COPY src/ src/

RUN dotnet publish src/HealthcareMarketing.Api/HealthcareMarketing.Api.csproj \
    -c Release -o /app/api --no-restore
RUN dotnet publish src/HealthcareMarketing.Web/HealthcareMarketing.Web.csproj \
    -c Release -o /app/web --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/api ./api
COPY --from=build /app/web ./web

ENV ASPNETCORE_ENVIRONMENT=Production \
    PORT=8080 \
    ApiSettings__BaseUrl=http://127.0.0.1:5101

EXPOSE 8080

# Blazor Server and the Web API share one free Render web service.
CMD ["sh", "-c", "(cd /app/api && ASPNETCORE_URLS=http://127.0.0.1:5101 dotnet HealthcareMarketing.Api.dll) & (cd /app/web && ASPNETCORE_URLS=http://0.0.0.0:8080 dotnet HealthcareMarketing.Web.dll)"]
