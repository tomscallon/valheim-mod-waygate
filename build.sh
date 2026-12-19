#!/usr/bin/env bash
# Linux/CI build without a game install.
# Reference assemblies (compile-only, never shipped) go in .refs/:
#   .refs/game/valheim_Data/Managed/   publicized game + Unity 6000 refs
#                                      (NuGet: Digitalroot.Valheim.Common.References,
#                                       Digitalroot.References.Unity)
#                                      + Splatform stub (see .refs/stub)
#   .refs/profile/BepInEx/core/        BepInEx.dll, 0Harmony.dll (BepInExPack)
#   .refs/profile/BepInEx/plugins/ValheimModding-Jotunn/Jotunn.dll
set -euo pipefail
cd "$(dirname "$0")"
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
VALHEIM_INSTALL="$PWD/.refs/game" R2_PROFILE="$PWD/.refs/profile" \
  dotnet build src/Waygate/Waygate.csproj -c Release -p:Deploy=false
dotnet run --project tests/Waygate.Tests -c Release
mkdir -p dist
cp src/Waygate/bin/Release/net48/Waygate.dll dist/Waygate.dll
echo "dist/Waygate.dll ready"
