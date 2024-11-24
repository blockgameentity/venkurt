@echo off
dotnet publish -r win-x64 -c Release /p:PublishSingleFile=false /p:PublishReadyToRun=true /p:PublishTrimmed=true
cd venkurt\bin\Release\net8.0-windows\win-x64\publish
del /f /q venkurt.pdb
del /f /q LibGit2Sharp.xml
upx -9 venkurt.exe
del /f /q installer.exe
del /f /q pub.7z
7z a pub.7z *.*
call "C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvarsall.bat" x86
mt.exe -manifest C:\Users\knight\Desktop\proj\venkurt\manifest.xml -outputresource:"C:\Users\knight\Desktop\proj\venkurt\lzma\bin\7zSD.sfx;#1"
copy /b ..\..\..\..\..\..\lzma\bin\7zSD.sfx + ..\..\..\..\..\..\config.txt + pub.7z installer.exe
pause
exit