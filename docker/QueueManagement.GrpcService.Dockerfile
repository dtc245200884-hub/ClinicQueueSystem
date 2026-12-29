FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/ClinicQueue.Persistence/ClinicQueue.Persistence.csproj", "src/ClinicQueue.Persistence/"]
COPY ["src/QueueManagement.GrpcService/QueueManagement.GrpcService.csproj", "src/QueueManagement.GrpcService/"]

RUN dotnet restore "src/QueueManagement.GrpcService/QueueManagement.GrpcService.csproj"

COPY . .
WORKDIR /src/src/QueueManagement.GrpcService
RUN dotnet publish "QueueManagement.GrpcService.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5234
ENTRYPOINT ["dotnet", "QueueManagement.GrpcService.dll"]
