FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/EventTicketHub.Api/EventTicketHub.Api.csproj", "src/EventTicketHub.Api/"]
COPY ["src/EventTicketHub.Application/EventTicketHub.Application.csproj", "src/EventTicketHub.Application/"]
COPY ["src/EventTicketHub.Domain/EventTicketHub.Domain.csproj", "src/EventTicketHub.Domain/"]
COPY ["src/EventTicketHub.Infrastructure/EventTicketHub.Infrastructure.csproj", "src/EventTicketHub.Infrastructure/"]
RUN dotnet restore "src/EventTicketHub.Api/EventTicketHub.Api.csproj"

COPY . .
WORKDIR "/src/src/EventTicketHub.Api"
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
COPY --from=build /app/publish .
RUN chown -R appuser:appgroup /app
USER appuser

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "EventTicketHub.Api.dll"]
