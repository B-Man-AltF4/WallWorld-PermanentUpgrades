#!/bin/sh
# Usage: build.sh <BepInEx core folder> [game folder]
# Example: ./build.sh "$HOME/.local/share/Steam/steamapps/common/Wall World/BepInEx/core"
set -e
cd "$(dirname "$0")"
CORE="$1"
GAME="${2:-$HOME/.local/share/Steam/steamapps/common/Wall World}"
M="$GAME/WallWorld_Data/Managed"
csc -nologo -target:library -out:PermanentUpgrades.dll -deterministic+ -optimize+ -noconfig -nostdlib+ \
  -r:"$M/mscorlib.dll" -r:"$M/System.dll" -r:"$M/System.Core.dll" -r:"$M/netstandard.dll" \
  -r:"$M/UnityEngine.dll" -r:"$M/UnityEngine.CoreModule.dll" -r:"$M/Assembly-CSharp.dll" \
  -r:"$M/Assembly-CSharp-firstpass.dll" -r:"$M/Zenject.dll" -r:"$M/Zenject-usage.dll" -r:"$M/UnityEngine.Physics2DModule.dll" \
  -r:"$M/UnityEngine.InputLegacyModule.dll" -r:"$M/UnityEngine.UI.dll" -r:"$M/UnityEngine.UIModule.dll" \
  -r:"$M/Unity.TextMeshPro.dll" -r:"$M/Unity.InputSystem.dll" -r:"$M/UnityEngine.AudioModule.dll" -r:"$M/UnityEngine.TextRenderingModule.dll" -r:"$M/Sirenix.Serialization.dll" \
  -r:"$CORE/BepInEx.dll" -r:"$CORE/0Harmony.dll" src/*.cs
