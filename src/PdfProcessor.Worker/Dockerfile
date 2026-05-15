FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /build

# Restore (layer-cached separately from full source copy)
COPY src/PdfProcessor.Worker/PdfProcessor.Worker.csproj    src/PdfProcessor.Worker/
COPY src/PdfProcessor.Common/PdfProcessor.Common.csproj   src/PdfProcessor.Common/
RUN dotnet restore src/PdfProcessor.Worker/PdfProcessor.Worker.csproj

COPY . .
RUN dotnet publish src/PdfProcessor.Worker/PdfProcessor.Worker.csproj -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/uploads && chown app:app /app/uploads
USER app
ENTRYPOINT ["dotnet", "PdfProcessor.Worker.dll"]
