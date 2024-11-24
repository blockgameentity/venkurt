@echo off
cd src
dotnet publish -r win-x64 /p:DebugType=none /p:DebugSymbols=false /p:PublishSingleFile=true /p:PublishTrimmed=true --self-contained
pause