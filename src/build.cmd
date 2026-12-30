@echo off
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
"%CSC%" /nologo /o /out:check.exe /main:Check check.cs purrr.cs || exit /b 1
.\check.exe %* || exit /b 1
del check.exe
"%CSC%" /nologo /o /target:winexe /win32manifest:app.manifest /win32icon:purrr.ico /resource:purrr.ico /out:purrr.exe purrr.cs
