FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project files first: the (slow) restore layer is cached until a package changes.
COPY GymCoach.Domain/GymCoach.Domain.csproj GymCoach.Domain/
COPY GymCoach.Application/GymCoach.Application.csproj GymCoach.Application/
COPY GymCoach.Infrastructure/GymCoach.Infrastructure.csproj GymCoach.Infrastructure/
COPY GymCoach.MCP/GymCoach.MCP.csproj GymCoach.MCP/
RUN dotnet restore GymCoach.MCP/GymCoach.MCP.csproj

COPY . .
RUN dotnet publish GymCoach.MCP/GymCoach.MCP.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "GymCoach.MCP.dll"]
