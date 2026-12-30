@echo off
setlocal
cd /d "%~dp0"
py -3 -m pip install --upgrade pip
if errorlevel 1 goto fail
py -3 -m pip install -r requirements.txt pyinstaller
if errorlevel 1 goto fail
py -3 -m PyInstaller --noconfirm --clean --onefile --windowed --name DrawPad --add-data "web;web" --collect-all aiohttp --collect-all qrcode --collect-all PIL --collect-all mss app.py
if errorlevel 1 goto fail
echo Build complete: dist\DrawPad.exe
pause
exit /b 0
:fail
echo Build failed. Check the error above.
pause
exit /b 1
