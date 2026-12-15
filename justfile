# dolphin-gbx — common tasks. Builds capped at 2 threads (system etiquette).

export MSBUILDDISABLENODEREUSE := "1"

default: build

# flock serializes builds when parallel implementation agents share this machine.
build:
    flock --close /tmp/dolphin-gbx.build.lock dotnet build -m:2

# NB: `-m:2` silently breaks MTP-mode `dotnet test` (runs 0 tests) — build first, test bare.
test: build
    flock --close /tmp/dolphin-gbx.build.lock dotnet test --no-build

publish:
    flock --close /tmp/dolphin-gbx.build.lock dotnet publish src/GbxThumbnailer/GbxThumbnailer.csproj -m:2 -c Release -r linux-x64 -o artifacts/gbx-thumbnailer
    flock --close /tmp/dolphin-gbx.build.lock dotnet publish src/GbxInfo/GbxInfo.csproj -m:2 -c Release -r linux-x64 -o artifacts/gbx-info

# GPL-free gbx-info: no GBX.NET.LZO, so the binary links no GPL code. Gbx bodies are then
# reported as "body was not decompressed" instead of being inflated.
publish-nolzo:
    flock --close /tmp/dolphin-gbx.build.lock dotnet publish src/GbxInfo/GbxInfo.csproj -m:2 -c Release -r linux-x64 -p:WithLzo=false -o artifacts/gbx-info-nolzo

# Portable build: Ubuntu 18.04 container, so the binaries carry a GLIBC_2.27 / GLIBCXX_3.4.22
# baseline and run on Ubuntu 18.04+, Debian 9+, RHEL 8+, Fedora, and Arch. Building on a modern
# host instead would stamp the host's much newer glibc and the binary would die elsewhere.
publish-portable:
    docker build -t gbx-build:18.04 -f packaging/Dockerfile.portable .
    mkdir -p artifacts/portable
    docker run --rm --user "$(id -u):$(id -g)" -e HOME=/tmp/home -e DOTNET_CLI_HOME=/tmp/home -e NUGET_PACKAGES=/tmp/nuget -v "$PWD:/src" -v "$PWD/artifacts/portable:/out" gbx-build:18.04 /usr/local/bin/publish-portable

# musl build for Alpine and other musl distros. libSkiaSharp is C++, so the target still needs
# libstdc++ and libgcc (Alpine: apk add libstdc++ libgcc).
publish-musl:
    flock --close /tmp/dolphin-gbx.build.lock dotnet publish src/GbxThumbnailer/GbxThumbnailer.csproj -m:2 -c Release -r linux-musl-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o artifacts/gbx-thumbnailer-musl
    flock --close /tmp/dolphin-gbx.build.lock dotnet publish src/GbxInfo/GbxInfo.csproj -m:2 -c Release -r linux-musl-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:PublishTrimmed=false -o artifacts/gbx-info-musl

install: publish
    install -Dm755 artifacts/gbx-thumbnailer/gbx-thumbnailer "$HOME/.local/bin/gbx-thumbnailer"
    install -Dm755 artifacts/gbx-info/gbx-info "$HOME/.local/bin/gbx-info"
    install -Dm644 packaging/gbx.xml "$HOME/.local/share/mime/packages/gbx.xml"
    install -Dm644 packaging/gbx.thumbnailer "$HOME/.local/share/thumbnailers/gbx.thumbnailer"
    install -Dm644 packaging/gbx-info.desktop "$HOME/.local/share/applications/gbx-info.desktop"
    update-mime-database "$HOME/.local/share/mime"
    update-desktop-database "$HOME/.local/share/applications"
    xdg-mime default gbx-info.desktop application/x-gbx-map
    @echo "note: this build carries the build host's glibc. Use 'just install-portable' for a binary that runs on older distributions."

# Install the container-built portable binaries instead of the host-built ones.
install-portable: publish-portable
    install -Dm755 artifacts/portable/gbx-thumbnailer/gbx-thumbnailer "$HOME/.local/bin/gbx-thumbnailer"
    install -Dm755 artifacts/portable/gbx-info/gbx-info "$HOME/.local/bin/gbx-info"
    install -Dm644 packaging/gbx.xml "$HOME/.local/share/mime/packages/gbx.xml"
    install -Dm644 packaging/gbx.thumbnailer "$HOME/.local/share/thumbnailers/gbx.thumbnailer"
    install -Dm644 packaging/gbx-info.desktop "$HOME/.local/share/applications/gbx-info.desktop"
    update-mime-database "$HOME/.local/share/mime"
    update-desktop-database "$HOME/.local/share/applications"
    xdg-mime default gbx-info.desktop application/x-gbx-map

uninstall:
    rm -f "$HOME/.local/bin/gbx-thumbnailer" "$HOME/.local/bin/gbx-info"
    rm -f "$HOME/.local/share/mime/packages/gbx.xml"
    rm -f "$HOME/.local/share/thumbnailers/gbx.thumbnailer"
    rm -f "$HOME/.local/share/applications/gbx-info.desktop"
    update-mime-database "$HOME/.local/share/mime"
    update-desktop-database "$HOME/.local/share/applications"

# Headless KIO preview. Usage: just verify-preview /path/to/file.Map.Gbx
verify-preview FILE:
    mkdir -p artifacts
    g++ -std=c++20 -fPIC -O1 "$HOME/.llm-general/systems/xsm/kio-preview-test.cpp" -o artifacts/kio-preview-test \
      -I/usr/include/qt6 -I/usr/include/qt6/QtCore -I/usr/include/qt6/QtGui -I/usr/lib/qt6/mkspecs/linux-g++ \
      -I/usr/include/KF6/KIOGui -I/usr/include/KF6/KIOCore -I/usr/include/KF6/KCoreAddons -I/usr/include/KF6/KIO \
      -lKF6KIOGui -lKF6KIOCore -lKF6CoreAddons -lQt6Gui -lQt6Core
    cd artifacts && QT_ASSUME_STDERR_HAS_CONSOLE=1 QT_FORCE_STDERR_LOGGING=1 QT_QPA_PLATFORM=offscreen QT_LOGGING_RULES='kf.kio.gui.debug=true' ./kio-preview-test "{{FILE}}"

clean:
    dotnet clean -m:2
    rm -rf artifacts
