# Etap 1: budowanie. Obraz z pełnym SDK, potrzebny tylko do kompilacji.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Najpierw sam plik projektu i restore: ta warstwa trafia do cache,
# dopóki nie zmienią się zależności, więc kolejne buildy są szybsze.
COPY src/Edytor.Api/Edytor.Api.csproj src/Edytor.Api/
RUN dotnet restore src/Edytor.Api/Edytor.Api.csproj

COPY src/ src/
RUN dotnet publish src/Edytor.Api/Edytor.Api.csproj -c Release -o /app --no-restore

# Etap 2: uruchamianie. Mały obraz z samym runtime, bez SDK i kodu źródłowego.
FROM mcr.microsoft.com/dotnet/aspnet:10.0

# Wersja wpisywana w obraz podczas budowania (pipeline poda tu SHA commita).
ARG APP_VERSION=dev
ENV APP_VERSION=$APP_VERSION \
    ConnectionStrings__Edytor="Data Source=/data/edytor.db"

WORKDIR /app

# Katalog na bazę SQLite; montowany jako wolumen, żeby dane przetrwały wymianę kontenera.
RUN mkdir /data && chown app:app /data

COPY --from=build /app .

# Aplikacja działa jako zwykły użytkownik "app", nie root.
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Edytor.Api.dll"]
