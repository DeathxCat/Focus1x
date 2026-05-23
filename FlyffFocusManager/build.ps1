$ErrorActionPreference = "Stop"

Write-Host "Building FlyffFocusManager..."
dotnet publish .\FlyffFocusManager\FlyffFocusManager.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o .\publish
Write-Host "Done. Run .\publish\FlyffFocusManager.exe"
