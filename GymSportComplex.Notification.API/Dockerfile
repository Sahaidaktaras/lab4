FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["GymSportComplex.Common/GymSportComplex.Common.csproj", "GymSportComplex.Common/"]
COPY ["GymSportComplex.Notification.API/GymSportComplex.Notification.API.csproj", "GymSportComplex.Notification.API/"]
RUN dotnet restore "GymSportComplex.Notification.API/GymSportComplex.Notification.API.csproj"
COPY GymSportComplex.Common/ GymSportComplex.Common/
COPY GymSportComplex.Notification.API/ GymSportComplex.Notification.API/
WORKDIR "/src/GymSportComplex.Notification.API"
RUN dotnet publish "GymSportComplex.Notification.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS final
WORKDIR /app
EXPOSE 5108
ENV ASPNETCORE_URLS=http://+:5108
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "GymSportComplex.Notification.API.dll"]
