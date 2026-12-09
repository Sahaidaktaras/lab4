FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["GymSportComplex.Common/GymSportComplex.Common.csproj", "GymSportComplex.Common/"]
COPY ["GymSportComplex.Producer.API/GymSportComplex.Producer.API.csproj", "GymSportComplex.Producer.API/"]
RUN dotnet restore "GymSportComplex.Producer.API/GymSportComplex.Producer.API.csproj"
COPY GymSportComplex.Common/ GymSportComplex.Common/
COPY GymSportComplex.Producer.API/ GymSportComplex.Producer.API/
WORKDIR "/src/GymSportComplex.Producer.API"
RUN dotnet publish "GymSportComplex.Producer.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS final
WORKDIR /app
EXPOSE 5106
ENV ASPNETCORE_URLS=http://+:5106
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "GymSportComplex.Producer.API.dll"]
