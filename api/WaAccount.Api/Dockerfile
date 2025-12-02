# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# Use the official Azure Functions dotnet-isolated runtime image (Linux)
FROM mcr.microsoft.com/azure-functions/dotnet-isolated:4-dotnet-isolated9.0 AS base

# Install Jura font required for PDF generation
RUN apt-get update && \
    apt-get install -y fonts-jura && \
    apt-get install -y fonts-inter && \
    apt-get clean && \
    rm -rf /var/lib/apt/lists/*

WORKDIR /home/site/wwwroot
EXPOSE 80

# Build stage (Linux SDK image)
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["WaAccount.Api/WaAccount.Api.csproj", "WaAccount.Api/"]
RUN dotnet restore "./WaAccount.Api/WaAccount.Api.csproj"
COPY . .
WORKDIR "/src/WaAccount.Api"
RUN dotnet build "./WaAccount.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Publish stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./WaAccount.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Final image: Azure Functions runtime on Linux (matches production Linux + Functions runtime)
FROM base AS final
WORKDIR /home/site/wwwroot
COPY --from=publish /app/publish .
ENV AzureWebJobsScriptRoot=/home/site/wwwroot \
    AzureFunctionsJobHost__Logging__Console__IsEnabled=true \
    FUNCTIONS_WORKER_RUNTIME=dotnet-isolated

# The base Azure Functions image already provides the correct entrypoint for the Functions host
EXPOSE 80