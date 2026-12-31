FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/IdentityLab.Api/IdentityLab.Api.csproj", "src/IdentityLab.Api/"]
RUN dotnet restore "src/IdentityLab.Api/IdentityLab.Api.csproj"
COPY . .
RUN dotnet publish "src/IdentityLab.Api/IdentityLab.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "IdentityLab.Api.dll"]
