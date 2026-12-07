FROM mcr.microsoft.com/dotnet/runtime:11.0 AS base
USER $APP_UID
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["FramedMessageServer/FramedMessageServer.csproj", "FramedMessageServer/"]
RUN dotnet restore "FramedMessageServer/FramedMessageServer.csproj"
COPY . .
WORKDIR "/src/FramedMessageServer"
RUN dotnet build "./FramedMessageServer.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./FramedMessageServer.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV IP_ADDRESS ""
ENV PORT ""
ENV MAX_CONCURRENT_CONNECTIONS ""
ENTRYPOINT ["sh", "-c", "exec dotnet FramedMessageServer.dll \"$IP_ADDRESS\" \"$PORT\" \"$MAX_CONCURRENT_CONNECTIONS\""]
