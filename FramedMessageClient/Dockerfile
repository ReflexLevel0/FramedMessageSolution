FROM mcr.microsoft.com/dotnet/runtime:11.0 AS base
USER $APP_UID
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["FramedMessageClient/FramedMessageClient.csproj", "FramedMessageClient/"]
RUN dotnet restore "FramedMessageClient/FramedMessageClient.csproj"
COPY . .
WORKDIR "/src/FramedMessageClient"
RUN dotnet build "./FramedMessageClient.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./FramedMessageClient.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV SERVER_IP ""
ENV SERVER_PORT ""
ENV INPUT_FILE ""
ENTRYPOINT ["sh", "-c", "exec dotnet FramedMessageClient.dll \"$SERVER_IP\" \"$SERVER_PORT\" \"$INPUT_FILE\""]
