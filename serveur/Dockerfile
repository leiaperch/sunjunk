# Contexte : la racine du projet.  docker build -f serveur/Dockerfile -t sunjunk-serveur .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY jeu/Assets/Scripts/Sim jeu/Assets/Scripts/Sim
COPY jeu/Assets/Scripts/Net jeu/Assets/Scripts/Net
COPY serveur/*.cs serveur/*.csproj serveur/
RUN dotnet publish serveur/Coop.Server.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER app
ENV COOP_PORT=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Coop.Server.dll"]
