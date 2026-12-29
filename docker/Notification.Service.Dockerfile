FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Notification.Service/Notification.Service.csproj", "src/Notification.Service/"]
RUN dotnet restore "src/Notification.Service/Notification.Service.csproj"

COPY . .
WORKDIR /src/src/Notification.Service
RUN dotnet publish "Notification.Service.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5220
ENV ASPNETCORE_URLS=http://+:5220
ENTRYPOINT ["dotnet", "Notification.Service.dll"]
