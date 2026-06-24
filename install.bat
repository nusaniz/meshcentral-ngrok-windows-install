@echo off
:: Menentukan direktori asli tempat install.exe dijalankan secara portable (mencari process parent di luar folder Temp)
for /f "delims=" %%i in ('powershell -NoProfile -Command "$curr = $pid; $res = ''; while ($curr -and $curr -ne 0) { $p = Get-CimInstance Win32_Process -Filter ('ProcessId = ' + $curr); if (-not $p) { break }; $val = $p.ExecutablePath; if ($val -and $val -notlike '*\powershell.exe' -and $val -notlike '*\cmd.exe' -and $val -notlike '*\wextract.exe' -and $val -notlike '*\explorer.exe' -and $val -notlike '*\Temp\*' -and $val -notlike 'C:\Windows\*') { $res = $val; break }; $curr = $p.ParentProcessId }; if ($res) { Split-Path -Parent $res } else { $pwd.Path }"') do set "LAUNCH_DIR=%%i"

if defined LAUNCH_DIR (
    cd /d "%LAUNCH_DIR%"
) else (
    cd /d "%~dp0"
)

:: Memastikan script dijalankan sebagai Administrator
net session >nul 2>&1
if %errorLevel% neq 0 (
    echo [ERROR] Script ini harus dijalankan sebagai Administrator!
    echo Silakan klik kanan file "install.bat" ini lalu pilih "Run as administrator".
    pause
    exit /b
)

echo ==========================================================
echo        AUTOMATIC INSTALLER: NODE, NGROK, MESHCENTRAL
echo                     (VERSI FULL CMD)
echo ==========================================================
echo.

:: ----------------------------------------------------
:: 1. CEK / INSTAL NODE.JS DAN NPM
:: ----------------------------------------------------
echo [1/5] Memeriksa instalasi Node.js dan NPM...
node -v >nul 2>&1
if %errorlevel% neq 0 (
    echo Node.js tidak terdeteksi. Mengunduh installer Node.js LTS v22...
    
    rem Mengunduh installer MSI menggunakan curl bawaan CMD Windows
    curl -L -o node_installer.msi https://nodejs.org/dist/v22.11.0/node-v22.11.0-x64.msi
    if not exist node_installer.msi (
        echo [ERROR] Gagal mengunduh Node.js. Periksa koneksi internet Anda.
        pause
        exit /b
    )
    
    echo Menjalankan instalasi Node.js - silakan tunggu proses pasif hingga selesai...
    msiexec /i node_installer.msi /passive /norestart
    
    rem Menghapus file installer setelah selesai
    del node_installer.msi
    
    rem Memperbarui PATH pada sesi CMD aktif saat ini
    if exist "C:\Program Files\nodejs" (
        set "PATH=%PATH%;C:\Program Files\nodejs"
    )
    if exist "C:\Program Files (x86)\nodejs" (
        set "PATH=%PATH%;C:\Program Files (x86)\nodejs"
    )
    if exist "%APPDATA%\npm" (
        set "PATH=%PATH%;%APPDATA%\npm"
    )

    rem Memeriksa kembali apakah instalasi berhasil setelah update PATH
    node -v >nul 2>&1
    if %errorlevel% neq 0 (
        echo [INFO] Node.js telah diinstal, namun sistem memerlukan restart terminal.
        echo Silakan tutup jendela CMD ini dan jalankan kembali script "install.bat".
        pause
        exit /b
    ) else (
        echo Node.js berhasil diinstal!
    )
) else (
    echo Node.js sudah terinstal.
    echo Versi Node: 
    node -v
    echo Versi NPM: 
    call npm -v
)
echo.

:: ----------------------------------------------------
:: 2. CEK / INSTAL NGROK & KONFIGURASI
:: ----------------------------------------------------
echo [2/5] Memeriksa instalasi Ngrok...
set "NGROK_CMD=ngrok"

where ngrok >nul 2>&1
if %errorlevel% neq 0 (
    if not exist ngrok.exe (
        echo Ngrok tidak terdeteksi. Mengunduh Ngrok Windows 64-bit...
        curl -L -o ngrok_archive.zip https://bin.equinox.io/c/bNyj1mQVY4c/ngrok-v3-stable-windows-amd64.zip
        if not exist ngrok_archive.zip (
            echo [ERROR] Gagal mengunduh Ngrok.
            pause
            exit /b
        )
        
        echo Mengekstrak file zip Ngrok menggunakan CMD [tar]...
        tar -xf ngrok_archive.zip
        
        echo Menghapus file zip...
        del ngrok_archive.zip
        
        set "NGROK_CMD=.\ngrok.exe"
    ) else (
        echo Menemukan file ngrok.exe di folder aktif.
        set "NGROK_CMD=.\ngrok.exe"
    )
) else (
    echo Ngrok terdeteksi secara global di sistem.
)

:: Konfigurasi Authtoken Ngrok
echo.
echo Silakan masukkan atau tempel (paste) Authtoken Ngrok Anda:
set /p NGROK_TOKEN="Authtoken: "

:: Menjalankan perintah konfigurasi authtoken
%NGROK_CMD% config add-authtoken %NGROK_TOKEN%

:: Menjalankan Ngrok otomatis pada port 443 di jendela baru
echo Menjalankan Ngrok otomatis di port 443...
start "Ngrok-Tunnel" %NGROK_CMD% http 443
echo.

:: ----------------------------------------------------
:: 3. CEK / INSTAL MESHCENTRAL
:: ----------------------------------------------------
echo [3/5] Memeriksa instalasi MeshCentral...
if not exist node_modules\meshcentral (
    echo MeshCentral belum terinstal. Memulai instalasi via npm...
    
    rem Memastikan file package.json lokal dibuat agar npm menginstal di direktori ini
    if not exist package.json (
        echo Membuat file package.json lokal di direktori saat ini...
        call npm init -y >nul
    )
    
    rem Menggunakan 'call' agar CMD tidak berhenti setelah proses npm selesai
    call npm install meshcentral
    if %errorlevel% neq 0 (
        echo [ERROR] Terjadi kesalahan saat menginstal MeshCentral.
        pause
        exit /b
    )
) else (
    echo MeshCentral sudah terinstal.
)
echo.

:: ----------------------------------------------------
:: 4. JALANKAN MESHCENTRAL PERTAMA KALI (GENERATE CONFIG)
:: ----------------------------------------------------
echo [4/5] Menjalankan MeshCentral pertama kali untuk menghasilkan config.json...
:: Membuka MeshCentral di jendela baru dengan judul CMD spesifik agar bisa dihentikan otomatis
start "MeshCentral-Init" cmd /c "node node_modules\meshcentral"

echo Menunggu 15 detik agar MeshCentral selesai menginisialisasi file konfigurasi...
timeout /t 15 /nobreak

echo Menghentikan sementara MeshCentral...
taskkill /fi "WINDOWTITLE eq MeshCentral-Init" /t /f >nul 2>&1
echo.

:: ----------------------------------------------------
:: 5. EDIT CONFIG.JSON & JALANKAN ULANG
:: ----------------------------------------------------
echo [5/5] Mengedit konfigurasi config.json...
if exist meshcentral-data\config.json (
    echo Membuka meshcentral-data\config.json di Notepad...
    notepad meshcentral-data\config.json
) else (
    echo [WARNING] File meshcentral-data\config.json tidak ditemukan secara otomatis.
    echo Silakan periksa apakah folder "meshcentral-data" telah terbuat di direktori ini.
)

:confirm_config
echo.
set /p CONFIG_OK="Apakah config.json sudah selesai diedit dan disimpan? (Y/N): "
if /i "%CONFIG_OK%" NEQ "Y" (
    echo Silakan edit dan simpan perubahan Anda pada file config.json terlebih dahulu di Notepad.
    goto confirm_config
)

echo.
echo ==========================================================
echo Proses instalasi dan konfigurasi awal selesai.
echo Menjalankan MeshCentral sekarang...
echo ==========================================================
node node_modules\meshcentral
pause