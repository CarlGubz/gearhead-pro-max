# escape=`
# Gearhead Mech Pro Web - Windows container image.
#
# The worker is a Windows desktop engine (WinForms + VTK/OpenGL + Windows mesher and solver binaries), so the image is
# a Windows Server image, run with Windows containers (Docker Desktop in Windows-containers mode, Windows Server with
# the Containers feature, AKS Windows node pools, Azure Container Instances for Windows).
#
# The image is made from the published folder, which already holds the self-contained web host, the self-contained
# worker and a software OpenGL. Build that first, on a Windows machine with Visual Studio 2026 (or its Build Tools):
#
#   .\deploy\Publish-GearheadWeb.ps1                        -> publish\GearheadMechProWeb
#   .\deploy\Install-SoftwareOpenGL.ps1 -WorkerDirectory publish\GearheadMechProWeb\app -Download
#   docker build -t gearhead-mech-pro-web:latest .
#
# The full Windows Server image is used rather than Server Core or Nano Server: the worker needs the complete
# user32/GDI and OpenGL stack of a desktop Windows, which the smaller images do not carry.

ARG WINDOWS_VERSION=ltsc2022
FROM mcr.microsoft.com/windows/server:${WINDOWS_VERSION}

SHELL ["powershell", "-NoProfile", "-Command", "$ErrorActionPreference = 'Stop';"]

WORKDIR C:\gearhead
COPY publish/GearheadMechProWeb/ C:/gearhead/

# Fails the build early when the published folder is incomplete
RUN if (-not (Test-Path C:\gearhead\GearheadMechPro.Web.exe)) { throw 'Run deploy\Publish-GearheadWeb.ps1 first.' }; `
    if (-not (Test-Path C:\gearhead\app\GearheadMechPro.com)) { throw 'The worker (app\) is missing from the published folder.' }; `
    if (-not (Test-Path C:\gearhead\app\opengl32.dll)) { Write-Warning 'No software OpenGL in app\ - the workers cannot draw without a GPU. See deploy\Install-SoftwareOpenGL.ps1.' }; `
    New-Item -ItemType Directory -Force C:\data | Out-Null

ENV ASPNETCORE_ENVIRONMENT=Production `
    ASPNETCORE_URLS=http://+:8080 `
    Gearhead__Storage__DataRoot=C:\data `
    Gearhead__Workers__ExecutablePath=C:\gearhead\app\GearheadMechPro.com

VOLUME C:\data
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=10s --start-period=30s --retries=3 `
    CMD curl.exe -fsS http://localhost:8080/healthz || exit 1

ENTRYPOINT ["C:\\gearhead\\GearheadMechPro.Web.exe"]
