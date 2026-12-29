FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/ClinicQueue.Persistence/ClinicQueue.Persistence.csproj", "src/ClinicQueue.Persistence/"]
COPY ["src/Appointment.API/Appointment.API.csproj", "src/Appointment.API/"]
COPY ["src/QueueManagement.GrpcService/QueueManagement.GrpcService.csproj", "src/QueueManagement.GrpcService/"]

RUN dotnet restore "src/Appointment.API/Appointment.API.csproj"

COPY . .

WORKDIR /src/src/Appointment.API
RUN dotnet publish "Appointment.API.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5212
ENV ASPNETCORE_URLS=http://+:5212
ENTRYPOINT ["dotnet", "Appointment.API.dll"]
