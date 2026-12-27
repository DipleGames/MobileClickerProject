FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY SlashMonster.Api.csproj .
RUN dotnet restore
COPY Program.cs .
COPY Google/*.cs ./Google/
COPY Shop/*.cs ./Shop/
COPY Storage/*.cs ./Storage/
RUN dotnet publish -c Release -o /out --no-restore --no-self-contained

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "SlashMonster.Api.dll"]
