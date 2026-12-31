@echo off
rem Build SearchDesk.exe (single file, no console window) into dist\
setlocal
python -m pip install --upgrade pywebview pyinstaller || goto :error
python -m PyInstaller --noconfirm --clean --onefile --noconsole --name SearchDesk --collect-all webview app.py || goto :error
echo.
echo Built: dist\SearchDesk.exe
goto :eof
:error
echo Build failed. See the messages above.
exit /b 1
