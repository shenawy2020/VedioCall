# ============================================================================
# Stage 1: Build Angular Frontend
# ============================================================================
FROM node:20-alpine AS frontend-build
WORKDIR /src
COPY frontend/package.json frontend/package-lock.json* ./
RUN npm ci --legacy-peer-deps 2>/dev/null || npm install --legacy-peer-deps
COPY frontend/ ./
RUN npm run build -- --configuration production --output-path=dist

# ============================================================================
# Stage 2: Build .NET Backend
# ============================================================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS backend-build
WORKDIR /src
COPY src/MCCVideoCall.API/MCCVideoCall.API.csproj .
RUN dotnet restore
COPY src/MCCVideoCall.API/ .
RUN dotnet publish -c Release -o /app/publish

# ============================================================================
# Stage 3: Final Runtime Image
# ============================================================================
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# تثبيت الحزم المطلوبة
RUN apt-get update && apt-get install -y --no-install-recommends \
    curl \
    && rm -rf /var/lib/apt/lists/*

# إنشاء مجلد للـ logs
RUN mkdir -p /app/logs /app/wwwroot

# نسخ الـ Backend
COPY --from=backend-build /app/publish .

# نسخ الـ Frontend (لخدمته من الـ Backend مباشرة)
COPY --from=frontend-build /src/dist /app/wwwroot

# المتغيرات البيئية الافتراضية
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:80
ENV ConnectionStrings__DefaultConnection=""
ENV Jwt__Key=""
ENV VideoCall__Provider=mock
ENV VideoCall__TokenEncryptionKey=""
ENV VideoCall__BaseUrl=""
ENV Cors__AllowedOrigins="*"

# فحص صحة الحاوية
HEALTHCHECK --interval=30s --timeout=10s --retries=3 \
    CMD curl -f http://localhost:80/health || exit 1

EXPOSE 80

ENTRYPOINT ["dotnet", "MCCVideoCall.API.dll"]
