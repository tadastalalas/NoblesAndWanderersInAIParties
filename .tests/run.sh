# Builds and runs the unit tests. Build the mod first. Exit code 0 = all passed.
cd "$(dirname "$0")" || exit 1
rm -f bin/Release/net472/WipUnitTests.exe
dotnet build WipUnitTests.csproj -c Release -v q -nologo 2>&1 | grep "error" | sort -u | head -15
./bin/Release/net472/WipUnitTests.exe
