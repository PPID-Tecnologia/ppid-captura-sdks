# Imagem de compilação do SDK MAUI (só Android), para compilar sem instalar nada no Windows:
#   docker build -t ppid-captura-maui maui/docker
# O workload maui-android do SDK 10 já traz os pacotes de compilação do net9.0-android
# (Microsoft.Android.Sdk.net9 e Microsoft.Maui.Sdk.net9), então um único SDK compila os dois alvos.
# O que falta para o net9 é a plataforma Android 35 no Android SDK, instalada abaixo junto com a 36.
FROM mcr.microsoft.com/dotnet/sdk:10.0
RUN apt-get update && apt-get install -y --no-install-recommends openjdk-17-jdk-headless unzip && rm -rf /var/lib/apt/lists/*
ENV JAVA_HOME=/usr/lib/jvm/java-17-openjdk-amd64
# Conjunto fixo: manifestos Android 37.x não trazem mais o net9.0-android.
RUN dotnet workload install maui-android --version 10.0.404
ENV ANDROID_HOME=/opt/android-sdk USER=root HOME=/root
# Projeto descartável só para baixar as dependências do Android SDK de cada alvo (licenças aceitas).
RUN mkdir -p /tmp/p && cd /tmp/p && \
    printf '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFrameworks>net9.0-android;net10.0-android</TargetFrameworks><SupportedOSPlatformVersion>24</SupportedOSPlatformVersion></PropertyGroup></Project>' > P.csproj && \
    dotnet build -t:InstallAndroidDependencies -f net10.0-android -p:AndroidSdkDirectory=/opt/android-sdk -p:AcceptAndroidSDKLicenses=True && \
    dotnet build -t:InstallAndroidDependencies -f net9.0-android -p:AndroidSdkDirectory=/opt/android-sdk -p:AcceptAndroidSDKLicenses=True && \
    cd / && rm -rf /tmp/p
