# syntax=docker/dockerfile:1
#
# Build and run Agenda.Api. Build context is the repository root, because the
# solution uses central package management: Directory.Packages.props and
# Directory.Build.props have to be restored alongside the projects.
#
#   docker build -f backend/Dockerfile -t agenda-api .

# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only what restore needs first, so a code change does not invalidate the
# restore layer.
COPY Directory.Build.props Directory.Packages.props Agenda.slnx ./
COPY backend/src/Agenda.Domain/Agenda.Domain.csproj                 backend/src/Agenda.Domain/
COPY backend/src/Agenda.Application/Agenda.Application.csproj       backend/src/Agenda.Application/
COPY backend/src/Agenda.Infrastructure/Agenda.Infrastructure.csproj backend/src/Agenda.Infrastructure/
COPY backend/src/Agenda.Api/Agenda.Api.csproj                       backend/src/Agenda.Api/
RUN dotnet restore backend/src/Agenda.Api/Agenda.Api.csproj

COPY backend/src/ backend/src/
RUN dotnet publish backend/src/Agenda.Api/Agenda.Api.csproj \
      -c Release \
      -o /app/publish \
      --no-restore \
      /p:UseAppHost=false

# ---------- test (optional stage: `docker build --target test`) ----------
FROM build AS test
COPY backend/tests/ backend/tests/
RUN dotnet test Agenda.slnx -c Release

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# The database is a file, so it needs a writable directory that is not the
# application directory — /data is where the compose volume is mounted.
RUN mkdir -p /data && chown -R app:app /data
USER app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    ConnectionStrings__Agenda="Data Source=/data/agenda.db"

EXPOSE 8080
VOLUME ["/data"]

COPY --from=build /app/publish .


# No HEALTHCHECK here: the aspnet runtime image ships neither curl nor wget, and
# adding one of them just to carry a health probe is not worth the extra
# surface. The application exposes /health for whatever
# is orchestrating it to call.
ENTRYPOINT ["dotnet", "Agenda.Api.dll"]
