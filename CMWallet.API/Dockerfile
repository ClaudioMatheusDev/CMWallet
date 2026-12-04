# Build a partir da raiz do repositório:
#   docker build -f CMWallet.API/Dockerfile -t cmwallet-api .

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Restaura primeiro só com os .csproj, para reaproveitar o cache quando apenas o código muda.
COPY CMWallet.API/CMWallet.API.csproj CMWallet.API/
COPY CMWallet.Application/CMWallet.Application.csproj CMWallet.Application/
COPY CMWallet.Domain/CMWallet.Domain.csproj CMWallet.Domain/
COPY CMWallet.Infrastructure/CMWallet.Infrastructure.csproj CMWallet.Infrastructure/
RUN dotnet restore CMWallet.API/CMWallet.API.csproj

COPY CMWallet.API/ CMWallet.API/
COPY CMWallet.Application/ CMWallet.Application/
COPY CMWallet.Domain/ CMWallet.Domain/
COPY CMWallet.Infrastructure/ CMWallet.Infrastructure/
RUN dotnet publish CMWallet.API/CMWallet.API.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# A imagem Debian já inclui o tzdata, necessário para resolver o fuso "America/Sao_Paulo" (FusoHorario).
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "CMWallet.API.dll"]
