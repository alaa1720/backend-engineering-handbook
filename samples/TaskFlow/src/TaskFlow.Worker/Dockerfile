FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY samples/TaskFlow/src/ ./samples/TaskFlow/src/
RUN dotnet restore samples/TaskFlow/src/TaskFlow.Worker/TaskFlow.Worker.csproj
RUN dotnet publish samples/TaskFlow/src/TaskFlow.Worker/TaskFlow.Worker.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TaskFlow.Worker.dll"]