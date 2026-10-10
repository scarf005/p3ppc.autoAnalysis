# Set Working Directory
Split-Path $MyInvocation.MyCommand.Path | Push-Location
[Environment]::CurrentDirectory = $PWD

Remove-Item "$env:RELOADEDIIMODS/p3ppc.autoAnalysis/*" -Force -Recurse
dotnet publish "./p3ppc.autoAnalysis.csproj" -c Release -o "$env:RELOADEDIIMODS/p3ppc.autoAnalysis" /p:OutputPath="./bin/Release" /p:ReloadedILLink="true"

# Restore Working Directory
Pop-Location