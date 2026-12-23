#See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/Template/Api/Api.csproj", "src/Template/Api/"]
COPY ["src/Template/Services/Services.csproj", "src/Template/Services/"]
COPY ["src/Template/Command/Command.csproj", "src/Template/Command/"]
COPY ["src/Template/Domain/Domain.csproj", "src/Template/Domain/"]
RUN dotnet restore "src/Template/Api/Api.csproj"
COPY . .
WORKDIR "/src/src/Template/Api"
RUN dotnet build "Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Template.Api.dll"]