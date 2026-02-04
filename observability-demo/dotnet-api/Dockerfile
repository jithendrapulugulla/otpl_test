FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ObservabilityDemo.csproj", "./"]
RUN dotnet restore "ObservabilityDemo.csproj"
COPY . .
RUN dotnet build "ObservabilityDemo.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ObservabilityDemo.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
EXPOSE 8080
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ObservabilityDemo.dll"]
