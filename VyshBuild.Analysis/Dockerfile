FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["VyshBuild.Analysis/VyshBuild.Analysis.csproj", "VyshBuild.Analysis/"]
RUN dotnet restore "VyshBuild.Analysis/VyshBuild.Analysis.csproj"
COPY . .
RUN dotnet publish "VyshBuild.Analysis/VyshBuild.Analysis.csproj" -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
EXPOSE 8080
ENTRYPOINT ["dotnet", "VyshBuild.Analysis.dll"]