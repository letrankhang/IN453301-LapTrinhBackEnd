# syntax=docker/dockerfile:1
# Multi-stage Dockerfile for EduHub.Api (.NET 10). Build context = this folder (the solution root).
# No password or connection string here: configuration arrives as environment variables at run time.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# The project file first: the restore layer stays cached until a package changes.
COPY src/EduHub.Api/EduHub.Api.csproj src/EduHub.Api/
RUN dotnet restore src/EduHub.Api/EduHub.Api.csproj
COPY src/EduHub.Api/ src/EduHub.Api/
RUN dotnet publish src/EduHub.Api/EduHub.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
# Do not run as root (APP_UID is defined by the base image).
USER $APP_UID
ENTRYPOINT ["dotnet", "EduHub.Api.dll"]
