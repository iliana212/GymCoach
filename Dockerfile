FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project files first: the (slow) restore layer is cached until a package changes.
COPY GymCoach.Domain/GymCoach.Domain.csproj GymCoach.Domain/
COPY GymCoach.Application/GymCoach.Application.csproj GymCoach.Application/
COPY GymCoach.Infrastructure/GymCoach.Infrastructure.csproj GymCoach.Infrastructure/
COPY GymCoach.API/GymCoach.API.csproj GymCoach.API/
RUN dotnet restore GymCoach.API/GymCoach.API.csproj

COPY . .
RUN dotnet publish GymCoach.API/GymCoach.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# curl is only used by the container HEALTHCHECK.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=5s --start-period=30s --retries=5 \
    CMD curl -fsS http://localhost:8080/health/ready || exit 1

# Do not run as root ($APP_UID is defined by the base image).
USER $APP_UID
ENTRYPOINT ["dotnet", "GymCoach.API.dll"]
