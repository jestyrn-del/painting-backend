# Этап 1. Сборка приложения
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Копируем файл проекта и восстанавливаем зависимости
COPY ["Engineering-backend.csproj", "./"]

RUN dotnet restore "Engineering-backend.csproj"

# Копируем исходный код
COPY . .

# Компиляция
RUN dotnet publish "Engineering-backend.csproj" \
	-c Release \
	-o /app/publish \
	--no-restore

# Этап 2. Запуск приложения
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

# Настройки ASP.NET Core
ENV ASPNETCORE_HTTP_PORTS=8080
ENV ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Engineering-backend.dll"]