FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY MeasurementConsumer.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Debug -o /app --no-restore

# Debug stage: keeps the SDK and adds the remote debugger. Selected by
# docker-compose.debug.yml; it must stay above the runtime stage, which is the default target.
FROM build AS debug
RUN apt-get update \
 && apt-get install -y --no-install-recommends curl unzip \
 && rm -rf /var/lib/apt/lists/* \
 && curl -sSL https://aka.ms/getvsdbgsh | bash /dev/stdin -v latest -l /vsdbg
ENTRYPOINT ["dotnet", "run", "--no-launch-profile"]

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "MeasurementConsumer.dll"]
