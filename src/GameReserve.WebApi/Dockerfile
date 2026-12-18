FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS base
WORKDIR /app
EXPOSE 5110
ENV ASPNETCORE_URLS=http://+:5110
USER app

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG configuration=Release
WORKDIR /src

COPY src/GameReserve.WebApi/GameReserve.WebApi.csproj src/GameReserve.WebApi/
COPY src/SharedKernel/SharedKernel.csproj src/SharedKernel/

COPY src/Modules/Games/Games.Domain/Games.Domain.csproj src/Modules/Games/Games.Domain/
COPY src/Modules/Games/Games.Application/Games.Application.csproj src/Modules/Games/Games.Application/
COPY src/Modules/Games/Games.Infrastructure/Games.Infrastructure.csproj src/Modules/Games/Games.Infrastructure/

COPY src/Modules/Identity/Identity.Domain/Identity.Domain.csproj src/Modules/Identity/Identity.Domain/
COPY src/Modules/Identity/Identity.Application/Identity.Application.csproj src/Modules/Identity/Identity.Application/
COPY src/Modules/Identity/Identity.Infrastructure/Identity.Infrastructure.csproj src/Modules/Identity/Identity.Infrastructure/

COPY src/Modules/Payments/Payments.Domain/Payments.Domain.csproj src/Modules/Payments/Payments.Domain/
COPY src/Modules/Payments/Payments.Application/Payments.Application.csproj src/Modules/Payments/Payments.Application/
COPY src/Modules/Payments/Payments.Infrastructure/Payments.Infrastructure.csproj src/Modules/Payments/Payments.Infrastructure/

COPY src/Modules/Reservations/Reservations.Domain/Reservations.Domain.csproj src/Modules/Reservations/Reservations.Domain/
COPY src/Modules/Reservations/Reservations.Application/Reservations.Application.csproj src/Modules/Reservations/Reservations.Application/
COPY src/Modules/Reservations/Reservations.Infrastructure/Reservations.Infrastructure.csproj src/Modules/Reservations/Reservations.Infrastructure/

RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages \
    dotnet restore "src/GameReserve.WebApi/GameReserve.WebApi.csproj"

COPY src/ src/


WORKDIR "/src/src/GameReserve.WebApi"
RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages \
    dotnet publish "GameReserve.WebApi.csproj" -c $configuration -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "GameReserve.WebApi.dll"]
