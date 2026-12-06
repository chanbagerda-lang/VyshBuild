FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["VyshBuild.Gateway/VyshBuild.Gateway.csproj", "VyshBuild.Gateway/"]
RUN dotnet restore "VyshBuild.Gateway/VyshBuild.Gateway.csproj"
COPY . .
RUN dotnet publish "VyshBuild.Gateway/VyshBuild.Gateway.csproj" -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
EXPOSE 8080
ENTRYPOINT ["dotnet", "VyshBuild.Gateway.dll"]