#!/usr/bin/env bash
# Run from the repository root. Reference-only check, no editor or activation.
set -euo pipefail
n=Unity/Assets/Northline
grep -q '^m_EditorVersion: 6000\.7\.1f1[[:space:]]*$' Unity/ProjectSettings/ProjectVersion.txt || {
    echo "Update the pinned Unity image and reference assemblies for this editor version." >&2
    exit 1
}
for file in Client/world/{District.glb,boxes.json} Client/art/Arena.otf Tools/materials.json; do
    git ls-files --error-unmatch -- "$file" >/dev/null
done

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
(
    cd "$work"
    curl -fsSL --retry 3 https://nuget.bepinex.dev/v3/package/unityengine.modules/6000.7.1/unityengine.modules.6000.7.1.nupkg -o engine.zip
    curl -fsSL --retry 3 https://api.nuget.org/v3-flatcontainer/netstandard.library.ref/2.1.0/netstandard.library.ref.2.1.0.nupkg -o std.zip
    sha256sum --check <<'HASH'
0c3ae8563720c06058c41543b4e908268f2bf3f9a5680991d0c707512e517450  engine.zip
46ea2fcbd10a817685b85af7ce0c397d12944bdc81209e272de1e05efd33c78a  std.zip
HASH
    unzip -jq engine.zip lib/net45/UnityEngine.{CoreModule,PhysicsModule}.dll
    unzip -jq std.zip ref/netstandard2.1/netstandard.dll
    chmod u+r ./*.dll
)
args=(-noconfig -nostdlib -target:library "-out:$work/Match.dll"
    "-r:$work/netstandard.dll" "-r:$work/UnityEngine.CoreModule.dll" "-r:$work/UnityEngine.PhysicsModule.dll"
    "$n"/{MatchState,MatchSimulation,DefusalRound,DefusalHall,DefusalBots,WeaponHandling,CampusRoutes,BotFocus,Editor/BotChecks}.cs)
if command -v dotnet >/dev/null; then
    sdk=$(dotnet --list-sdks | tail -1 | awk '{gsub(/[][]/,"",$2); print $2 "/" $1}')
    dotnet "$sdk/Roslyn/bincore/csc.dll" "${args[@]}"
else
    mcs -langversion:latest "${args[@]}"
fi
test -s "$work/Match.dll"
echo "Match simulation and BotChecks compiled. Unity Editor and Player have not run."
