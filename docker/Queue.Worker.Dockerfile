FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/ClinicQueue.Persistence/ClinicQueue.Persistence.csproj", "src/ClinicQueue.Persistence/"]
COPY ["src/Queue.Worker/Queue.Worker.csproj", "src/Queue.Worker/"]

RUN dotnet restore "src/Queue.Worker/Queue.Worker.csproj"

COPY . .
WORKDIR /src/src/Queue.Worker
RUN dotnet publish "Queue.Worker.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Queue.Worker.dll"]
