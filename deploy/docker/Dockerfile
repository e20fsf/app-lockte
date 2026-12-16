# LOCKTE web app for Linux containers (Ubuntu host, docker compose). Build from the repository root:
#   docker build -f deploy/docker/Dockerfile --build-arg LOCKTE_VERSION=v1.0.5-20261216-0900-00000 -t lockte-web .
# The image holds the app, Chromium headless shell (PDF reports) with its libraries, and TH Sarabun New. Angsana New is
# Microsoft-licensed: it is never in the image — compose mounts the server's copy into /usr/local/share/fonts/lockte.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
# Not "VERSION": a build arg is an environment variable in RUN, and MSBuild would take it as $(Version) — restore then
# fails with no message ("RestoreTask returned false but did not log an error").
ARG LOCKTE_VERSION=dev
ENV MSBUILDTERMINALLOGGER=false
WORKDIR /src
COPY . .
RUN dotnet restore src/Lockte.Web/Lockte.Web.csproj -r linux-x64
RUN dotnet publish src/Lockte.Web/Lockte.Web.csproj --no-restore -c Release -r linux-x64 --self-contained false -o /app \
        -p:InformationalVersion=${LOCKTE_VERSION} -p:IncludeSourceRevisionInInformationalVersion=false \
    && rm -f /app/appsettings.Development.json

FROM mcr.microsoft.com/dotnet/aspnet:10.0
ENV TZ=Asia/Bangkok \
    PLAYWRIGHT_BROWSERS_PATH=/ms-playwright \
    ASPNETCORE_HTTP_PORTS=8080 \
    Reports__BrowsersPath=/ms-playwright \
    Reports__InstallBrowser=false \
    DataProtection__KeysPath=/keys \
    Monitor__DiskPath=/keys \
    ReverseProxy__Enabled=true
COPY --from=build /app /app
# Chromium headless shell + the libraries it needs (Playwright's own list for this OS), fontconfig for local() fonts,
# The app runs as the image's user "app": Playwright's node ships as rwxr--r--, so it gets a+x.
# tzdata for Asia/Bangkok (dates on screens and reports are local time), curl for the health check.
RUN apt-get update \
    && apt-get install -y --no-install-recommends tzdata fontconfig curl \
    && /app/.playwright/node/linux-x64/node /app/.playwright/package/cli.js install-deps chromium-headless-shell \
    && /app/.playwright/node/linux-x64/node /app/.playwright/package/cli.js install --only-shell chromium \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /keys /usr/local/share/fonts/lockte \
    && chown app:app /keys \
    && chmod -R a+rX /ms-playwright /app \
    && chmod a+x /app/.playwright/node/linux-x64/node
USER app
WORKDIR /app
VOLUME /keys
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --start-period=90s CMD curl -fsS -o /dev/null http://localhost:8080/Account/Login || exit 1
ENTRYPOINT ["dotnet", "/app/Lockte.Web.dll"]
