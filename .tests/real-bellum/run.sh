# Our built DLL and the real Bellum Civile in one test world, without the game. Build our mod first. Exit code 0 = all passed.
# bash .tests/real-bellum/run.sh [BellumCivile.dll]   without a path: the installed one. Needs Bellum Civile 1.5.11 or newer.
# To test a version that is not on Nexus: clone github.com/Vonbalt/BellumCivile, then in it (it doesn't install itself)
#   dotnet build BellumCivile.csproj -c Release "-p:GameFolder=D:\Gaming\Steam\steamapps\common\Mount & Blade II Bannerlord"
dll=$(cygpath -ma "${1:-D:/Gaming/Steam/steamapps/common/Mount & Blade II Bannerlord/Modules/BellumCivile/bin/Win64_Shipping_Client/BellumCivile.dll}")
grep -q CanLeaveService "$dll" || { echo "Not there, or too old for this test: $dll"; exit 1; }
cd "$(dirname "$0")" || exit 1
rm -f bin/Release/net472/RealBellum.exe
dotnet build RealBellum.csproj -c Release -v q -nologo "-p:BcDll=$dll" 2>&1 | grep "error" | sort -u | head -15
./bin/Release/net472/RealBellum.exe
