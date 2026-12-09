FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["GymSportComplex.Common/GymSportComplex.Common.csproj", "GymSportComplex.Common/"]
COPY ["GymSportComplex.AccessControl.API/GymSportComplex.AccessControl.API.csproj", "GymSportComplex.AccessControl.API/"]
RUN dotnet restore "GymSportComplex.AccessControl.API/GymSportComplex.AccessControl.API.csproj"
COPY GymSportComplex.Common/ GymSportComplex.Common/
COPY GymSportComplex.AccessControl.API/ GymSportComplex.AccessControl.API/
WORKDIR "/src/GymSportComplex.AccessControl.API"
RUN dotnet publish "GymSportComplex.AccessControl.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS final
WORKDIR /app
EXPOSE 5107
ENV ASPNETCORE_URLS=http://+:5107
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "GymSportComplex.AccessControl.API.dll"]
