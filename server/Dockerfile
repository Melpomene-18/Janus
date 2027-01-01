# We start off by building.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# We copy only the project files first, so that our restore step is cached.
# Furthermore, it only reruns when our dependencies change.
COPY Janus.Api/Janus.Api.csproj Janus.Api/
RUN dotnet restore Janus.Api/Janus.Api.csproj

# Now we copy the source and then publish.
COPY Janus.Api/ Janus.Api/
RUN dotnet publish Janus.Api/Janus.Api.csproj -c Release -o /app

# Now we run.
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .

# Expose port 10000 for Render specifically (their default).
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000
ENTRYPOINT ["dotnet", "Janus.Api.dll"]