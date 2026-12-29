#!/bin/sh
# Builds win-x64/chromaprint.dll from the Chromaprint sources (https://acoustid.org/chromaprint).
# The Chromaprint releases only ship the fpcalc tool, not the library, so it is built here.
# Needs (Debian/Ubuntu): sudo apt install mingw-w64 cmake curl
# Usage: Libraries/native/build_chromaprint.sh [version]
set -eu

VERSION="${1:-1.6.2}"
TARGET_DIR="$(cd "$(dirname "$0")" && pwd)/win-x64"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

curl -sSfL -o "$WORK/src.tar.gz" \
    "https://github.com/acoustid/chromaprint/releases/download/v$VERSION/chromaprint-$VERSION.tar.gz"
tar xzf "$WORK/src.tar.gz" -C "$WORK"
SRC="$WORK/chromaprint-$VERSION"

cat > "$WORK/mingw64.cmake" <<'EOF'
set(CMAKE_SYSTEM_NAME Windows)
set(CMAKE_SYSTEM_PROCESSOR x86_64)
set(CMAKE_C_COMPILER x86_64-w64-mingw32-gcc)
set(CMAKE_CXX_COMPILER x86_64-w64-mingw32-g++)
set(CMAKE_RC_COMPILER x86_64-w64-mingw32-windres)
set(CMAKE_FIND_ROOT_PATH /usr/x86_64-w64-mingw32)
set(CMAKE_FIND_ROOT_PATH_MODE_PROGRAM NEVER)
set(CMAKE_FIND_ROOT_PATH_MODE_LIBRARY ONLY)
set(CMAKE_FIND_ROOT_PATH_MODE_INCLUDE BOTH)
EOF

# Kiss FFT (bundled with Chromaprint) instead of FFmpeg: no further DLLs needed.
# The C++ runtime is linked statically, so the DLL only depends on KERNEL32 and msvcrt.
cmake -S "$SRC" -B "$WORK/build" \
    -DCMAKE_TOOLCHAIN_FILE="$WORK/mingw64.cmake" \
    -DCMAKE_BUILD_TYPE=Release \
    -DFFT_LIB=kissfft -DKISSFFT_ROOT="$SRC/src/3rdparty/kissfft" \
    -DBUILD_SHARED_LIBS=ON -DBUILD_TOOLS=OFF -DBUILD_TESTS=OFF \
    "-DCMAKE_SHARED_LINKER_FLAGS=-static-libgcc -static-libstdc++ -Wl,-Bstatic -lwinpthread -Wl,-Bdynamic"
cmake --build "$WORK/build" -j"$(nproc)"

x86_64-w64-mingw32-strip -o "$TARGET_DIR/chromaprint.dll" "$WORK/build/src/libchromaprint.dll"
echo "Built $TARGET_DIR/chromaprint.dll (Chromaprint $VERSION)"
