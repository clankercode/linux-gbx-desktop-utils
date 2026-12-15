#!/bin/sh
# Publish the self-contained single-file binaries inside the portable build image.
# Output lands in /out.
set -eu

dotnet publish src/GbxInfo/GbxInfo.csproj \
    -c Release -r linux-x64 --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -p:EnableCompressionInSingleFile=true \
    -p:PublishTrimmed=false \
    -o /out/gbx-info

dotnet publish src/GbxThumbnailer/GbxThumbnailer.csproj \
    -c Release -r linux-x64 --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -p:EnableCompressionInSingleFile=true \
    -o /out/gbx-thumbnailer
