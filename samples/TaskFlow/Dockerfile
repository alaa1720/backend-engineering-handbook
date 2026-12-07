FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY samples/TaskFlow/src/ ./samples/TaskFlow/src/
RUN dotnet restore samples/TaskFlow/src/TaskFlow.Api/TaskFlow.Api.csproj
RUN dotnet publish samples/TaskFlow/src/TaskFlow.Api/TaskFlow.Api.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TaskFlow.Api.dll"]
