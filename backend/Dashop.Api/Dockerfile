# ---- Stage 1: build. Has the SDK (compiler, NuGet). Thrown away after publish; only /out is kept. ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# The project file first, alone: the restore layer below is rebuilt only when the packages change,
# not on every code change.
COPY Dashop.Api.csproj .
RUN dotnet restore

# Then the code (changes often, so it comes after the restore).
COPY . .
RUN dotnet publish -c Release -o /out --no-restore

# ---- Stage 2: run. Only the ASP.NET runtime, no SDK: smaller and nothing to build code with. ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Port 8080 inside the container (a non-root user may not use ports below 1024).
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# The folder for the JSON data files. Made while we are still root, and given to the "app" user,
# because the API writes users.json, stations.json and messages.json here.
RUN mkdir Data && chown app:app Data

COPY --from=build /out .

# Not root: if the API were broken into, the attacker is not root in the container.
USER app
ENTRYPOINT ["dotnet", "Dashop.Api.dll"]
