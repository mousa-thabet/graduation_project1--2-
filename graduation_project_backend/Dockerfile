FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY graduation_project_backend.csproj ./
RUN dotnet restore graduation_project_backend.csproj

COPY . ./
RUN dotnet publish graduation_project_backend.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish ./
RUN mkdir -p /app/App_Data/Media && chown -R $APP_UID:$APP_UID /app/App_Data

USER $APP_UID
ENTRYPOINT ["dotnet", "graduation_project_backend.dll"]
