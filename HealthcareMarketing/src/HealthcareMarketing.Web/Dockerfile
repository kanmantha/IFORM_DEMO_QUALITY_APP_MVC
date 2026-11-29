FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY HealthcareMarketing.slnx ./
COPY src/HealthcareMarketing.Shared/HealthcareMarketing.Shared.csproj src/HealthcareMarketing.Shared/
COPY src/HealthcareMarketing.Api/HealthcareMarketing.Api.csproj src/HealthcareMarketing.Api/
COPY src/HealthcareMarketing.Web/HealthcareMarketing.Web.csproj src/HealthcareMarketing.Web/

RUN dotnet restore HealthcareMarketing.slnx

COPY src/ ./

RUN dotnet publish src/HealthcareMarketing.Web/HealthcareMarketing.Web.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish ./

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080

ENTRYPOINT ["dotnet", "HealthcareMarketing.Web.dll"]
