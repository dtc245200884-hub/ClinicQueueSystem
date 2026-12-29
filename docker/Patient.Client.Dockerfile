FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Patient.Client/Patient.Client.csproj", "src/Patient.Client/"]
RUN dotnet restore "src/Patient.Client/Patient.Client.csproj"

COPY . .
WORKDIR /src/src/Patient.Client
RUN dotnet publish "Patient.Client.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080
ENTRYPOINT ["dotnet", "Patient.Client.dll"]
