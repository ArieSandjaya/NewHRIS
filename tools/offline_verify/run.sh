#!/bin/bash
# Compiles the pure-logic classes (no EF, no NuGet) with a tiny xunit shim and runs the tests that only need them.
# Needs the .NET 8 SDK (apt: dotnet-sdk-8.0); useful where api.nuget.org is not reachable.
set -e
cd "$(dirname "$0")"
mkdir -p build/Tests && cd build
python3 ../gen.py && mv Core.cs . 2>/dev/null || true
cp ../Shim.cs ../Globals.cs .
for f in LeaveConfigTests LeaveAllocationTests ReferenceDataTests PimLogicTests LeaveEntitlementTests UpstreamLeavePeriodTests UpstreamHolidayTests FifoConsumptionTests UpstreamOverlapTests LeaveRequestTests LeaveBalanceTests LeaveReportTests MailTemplateTests; do cp ../../../src/Ohrm.Core.Tests/$f.cs Tests/; done
REF=$(ls -d /usr/lib/dotnet/packs/Microsoft.NETCore.App.Ref/*/ref/net8.0); REFS=$(for f in $REF/*.dll; do echo -n "-r:$f "; done)
RUNTIME=$(ls /usr/lib/dotnet/shared/Microsoft.NETCore.App/ | head -1)
echo "{\"runtimeOptions\":{\"tfm\":\"net8.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$RUNTIME\"}}}" > v.runtimeconfig.json
dotnet /usr/lib/dotnet/sdk/*/Roslyn/bincore/csc.dll -nologo -target:exe -out:v.dll -nullable:enable -langversion:latest -nowarn:CS8981,CS1591,CS8618,CS8604,CS8602,CS8625 $REFS Core.cs Shim.cs Globals.cs Tests/*.cs
dotnet v.dll
