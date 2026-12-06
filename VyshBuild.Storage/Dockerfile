FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["VyshBuild.Storage/VyshBuild.Storage.csproj", "VyshBuild.Storage/"]
RUN dotnet restore "VyshBuild.Storage/VyshBuild.Storage.csproj"
COPY . .
RUN dotnet publish "VyshBuild.Storage/VyshBuild.Storage.csproj" -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
EXPOSE 8080
ENTRYPOINT ["dotnet", "VyshBuild.Storage.dll"]