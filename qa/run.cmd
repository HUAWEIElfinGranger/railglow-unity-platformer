@echo off
setlocal
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Install Windows .NET Framework 4.x with the 64-bit compiler.
  exit /b 1
)
pushd "%~dp0"
set "REF=..\reference\Assets\Railglow"
set "LIB=..\reference\Assets\Railglow"
if /i "%~1"=="starter" set "LIB=..\starter\Assets\Railglow"
if /i "%~1"=="starter-check" set "LIB=..\starter\Assets\Railglow"
:choose
set "OUT=%TEMP%\railglow-%RANDOM%-%RANDOM%"
if exist "%OUT%" goto :choose
mkdir "%OUT%" || goto :fail
if /i "%~1"=="check" (
  "%CSC%" /nologo /optimize+ /out:"%OUT%\check.exe" "%REF%\Game.cs" "%REF%\RouteTest.cs" Check.cs || goto :fail
  "%OUT%\check.exe" || goto :fail
  "%CSC%" /nologo /optimize+ /out:"%OUT%\audit.exe" "%REF%\Game.cs" Audit.cs || goto :fail
  "%OUT%\audit.exe" . || goto :fail
  goto :ok
)
"%CSC%" /nologo /optimize+ /out:"%OUT%\Preview.exe" /r:System.Drawing.dll /r:System.Windows.Forms.dll "%LIB%\Game.cs" "%LIB%\Canvas.cs" "%REF%\RouteTest.cs" RailWindow.cs || goto :fail
if /i "%~1"=="capture" (
  "%OUT%\Preview.exe" --capture "%OUT%\images" || goto :fail
  echo Frames saved in "%OUT%\images"
  goto :ok
)
if /i "%~1"=="starter-check" (
  "%OUT%\Preview.exe" --capture "%OUT%\images" --starter || goto :fail
  echo Practice frames saved in "%OUT%\images"
  goto :ok
)
if /i "%~1"=="starter" (
  "%OUT%\Preview.exe" --starter || goto :fail
) else (
  "%OUT%\Preview.exe" || goto :fail
)
:ok
popd
exit /b 0
:fail
popd
exit /b 1
