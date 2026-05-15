FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /build

COPY src/PdfProcessor.Api/PdfProcessor.Api.csproj       src/PdfProcessor.Api/
COPY src/PdfProcessor.Common/PdfProcessor.Common.csproj src/PdfProcessor.Common/
RUN dotnet restore src/PdfProcessor.Api/PdfProcessor.Api.csproj

COPY . .
RUN dotnet publish src/PdfProcessor.Api/PdfProcessor.Api.csproj -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/uploads && chown app:app /app/uploads
USER app
ENTRYPOINT ["dotnet", "PdfProcessor.Api.dll"]
