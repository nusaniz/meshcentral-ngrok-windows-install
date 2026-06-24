using System;
using System.IO;
using System.Diagnostics;
using System.Security.Principal;
using System.Net;

namespace AutomaticInstaller
{
    class Program
    {
        static void Main(string[] args)
        {
            // Menentukan direktori asli tempat install.exe dijalankan secara portable (mencari process parent di luar folder Temp)
            string launchDir = null;
            try
            {
                string psCommand = "$curr = $pid; $res = ''; while ($curr -and $curr -ne 0) { $p = Get-CimInstance Win32_Process -Filter ('ProcessId = ' + $curr); if (-not $p) { break }; $val = $p.ExecutablePath; if ($val -and $val -notlike '*\\powershell.exe' -and $val -notlike '*\\cmd.exe' -and $val -notlike '*\\wextract.exe' -and $val -notlike '*\\explorer.exe' -and $val -notlike '*\\Temp\\*' -and $val -notlike 'C:\\Windows\\*') { $res = $val; break }; $curr = $p.ParentProcessId }; if ($res) { Split-Path -Parent $res } else { $pwd.Path }";
                string output, error;
                int psExitCode = RunProcess("powershell.exe", "-NoProfile -Command \"" + psCommand.Replace("\"", "\\\"") + "\"", out output, out error);
                if (psExitCode == 0 && !string.IsNullOrEmpty(output))
                {
                    launchDir = output.Trim();
                }
            }
            catch
            {
                launchDir = null;
            }

            if (!string.IsNullOrEmpty(launchDir))
            {
                try
                {
                    Directory.SetCurrentDirectory(launchDir);
                }
                catch {}
            }
            else
            {
                try
                {
                    Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
                }
                catch {}
            }

            // Memastikan script dijalankan sebagai Administrator
            bool isAdmin = false;
            try
            {
                WindowsIdentity identity = WindowsIdentity.GetCurrent();
                WindowsPrincipal principal = new WindowsPrincipal(identity);
                isAdmin = principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                isAdmin = false;
            }

            if (!isAdmin)
            {
                Console.WriteLine("[ERROR] Script ini harus dijalankan sebagai Administrator!");
                Console.WriteLine("Silakan klik kanan file \"install.exe\" ini lalu pilih \"Run as administrator\".");
                Console.WriteLine("Tekan sembarang tombol untuk keluar...");
                Console.ReadKey();
                return;
            }

            Console.WriteLine("==========================================================");
            Console.WriteLine("        AUTOMATIC INSTALLER: NODE, NGROK, MESHCENTRAL");
            Console.WriteLine("                     (VERSI FULL CMD)");
            Console.WriteLine("==========================================================");
            Console.WriteLine();

            // ----------------------------------------------------
            // 1. CEK / INSTAL NODE.JS DAN NPM
            // ----------------------------------------------------
            Console.WriteLine("[1/5] Memeriksa instalasi Node.js dan NPM...");
            string outNodeCheck, errNodeCheck;
            int nodeCheckResult = RunProcess("cmd.exe", "/c node -v", out outNodeCheck, out errNodeCheck);

            if (nodeCheckResult != 0)
            {
                Console.WriteLine("Node.js tidak terdeteksi. Mengunduh installer Node.js LTS v22...");

                try
                {
                    using (WebClient client = new WebClient())
                    {
                        // Memastikan TLS 1.2 diaktifkan untuk pengunduhan HTTPS yang aman
                        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                        client.DownloadFile("https://nodejs.org/dist/v22.11.0/node-v22.11.0-x64.msi", "node_installer.msi");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[ERROR] Gagal mengunduh Node.js. Periksa koneksi internet Anda.");
                    Console.WriteLine(ex.Message);
                    Console.WriteLine("Tekan sembarang tombol untuk keluar...");
                    Console.ReadKey();
                    return;
                }

                if (!File.Exists("node_installer.msi"))
                {
                    Console.WriteLine("[ERROR] Gagal mengunduh Node.js. Periksa koneksi internet Anda.");
                    Console.WriteLine("Tekan sembarang tombol untuk keluar...");
                    Console.ReadKey();
                    return;
                }

                Console.WriteLine("Menjalankan instalasi Node.js - silakan tunggu proses pasif hingga selesai...");
                try
                {
                    using (Process msiProcess = Process.Start("msiexec", "/i node_installer.msi /passive /norestart"))
                    {
                        msiProcess.WaitForExit();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[ERROR] Gagal menjalankan installer Node.js: " + ex.Message);
                }

                try
                {
                    if (File.Exists("node_installer.msi"))
                    {
                        File.Delete("node_installer.msi");
                    }
                }
                catch {}

                // Memperbarui PATH pada sesi aktif saat ini
                string currentPath = Environment.GetEnvironmentVariable("PATH") ?? "";
                if (Directory.Exists(@"C:\Program Files\nodejs"))
                {
                    currentPath += @";C:\Program Files\nodejs";
                }
                if (Directory.Exists(@"C:\Program Files (x86)\nodejs"))
                {
                    currentPath += @";C:\Program Files (x86)\nodejs";
                }
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string npmPath = Path.Combine(appData, "npm");
                if (Directory.Exists(npmPath))
                {
                    currentPath += ";" + npmPath;
                }
                Environment.SetEnvironmentVariable("PATH", currentPath);

                // Memeriksa kembali apakah instalasi berhasil setelah update PATH
                nodeCheckResult = RunProcess("cmd.exe", "/c node -v", out outNodeCheck, out errNodeCheck);
                if (nodeCheckResult != 0)
                {
                    Console.WriteLine("[INFO] Node.js telah diinstal, namun sistem memerlukan restart terminal.");
                    Console.WriteLine("Silakan tutup jendela ini dan jalankan kembali installer.");
                    Console.WriteLine("Tekan sembarang tombol untuk keluar...");
                    Console.ReadKey();
                    return;
                }
                else
                {
                    Console.WriteLine("Node.js berhasil diinstal!");
                }
            }
            else
            {
                Console.WriteLine("Node.js sudah terinstal.");
                Console.Write("Versi Node: " + outNodeCheck);
                string outNpm, errNpm;
                RunProcess("cmd.exe", "/c npm -v", out outNpm, out errNpm);
                Console.Write("Versi NPM: " + outNpm);
            }
            Console.WriteLine();

            // ----------------------------------------------------
            // 2. CEK / INSTAL NGROK & KONFIGURASI
            // ----------------------------------------------------
            Console.WriteLine("[2/5] Memeriksa instalasi Ngrok...");
            string ngrokCmd = "ngrok";

            string outWhere, errWhere;
            int whereResult = RunProcess("cmd.exe", "/c where ngrok", out outWhere, out errWhere);

            if (whereResult != 0)
            {
                if (!File.Exists("ngrok.exe"))
                {
                    Console.WriteLine("Ngrok tidak terdeteksi. Mengunduh Ngrok Windows 64-bit...");
                    try
                    {
                        using (WebClient client = new WebClient())
                        {
                            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                            client.DownloadFile("https://bin.equinox.io/c/bNyj1mQVY4c/ngrok-v3-stable-windows-amd64.zip", "ngrok_archive.zip");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("[ERROR] Gagal mengunduh Ngrok.");
                        Console.WriteLine(ex.Message);
                        Console.WriteLine("Tekan sembarang tombol untuk keluar...");
                        Console.ReadKey();
                        return;
                    }

                    if (!File.Exists("ngrok_archive.zip"))
                    {
                        Console.WriteLine("[ERROR] Gagal mengunduh Ngrok.");
                        Console.WriteLine("Tekan sembarang tombol untuk keluar...");
                        Console.ReadKey();
                        return;
                    }

                    Console.WriteLine("Mengekstrak file zip Ngrok menggunakan CMD [tar]...");
                    string outTar, errTar;
                    RunProcess("tar", "-xf ngrok_archive.zip", out outTar, out errTar);

                    Console.WriteLine("Menghapus file zip...");
                    try
                    {
                        if (File.Exists("ngrok_archive.zip"))
                        {
                            File.Delete("ngrok_archive.zip");
                        }
                    }
                    catch {}

                    ngrokCmd = @".\ngrok.exe";
                }
                else
                {
                    Console.WriteLine("Menemukan file ngrok.exe di folder aktif.");
                    ngrokCmd = @".\ngrok.exe";
                }
            }
            else
            {
                Console.WriteLine("Ngrok terdeteksi secara global di sistem.");
            }

            // Konfigurasi Authtoken Ngrok
            Console.WriteLine();
            Console.Write("Silakan masukkan atau tempel (paste) Authtoken Ngrok Anda: ");
            string ngrokToken = Console.ReadLine();

            // Menjalankan perintah konfigurasi authtoken
            string outAuth, errAuth;
            RunProcess("cmd.exe", "/c " + ngrokCmd + " config add-authtoken " + ngrokToken, out outAuth, out errAuth);

            // Menjalankan Ngrok otomatis pada port 443 di jendela baru
            Console.WriteLine("Menjalankan Ngrok otomatis di port 443...");
            try
            {
                ProcessStartInfo ngrokStart = new ProcessStartInfo();
                ngrokStart.FileName = "cmd.exe";
                ngrokStart.Arguments = "/c start \"Ngrok-Tunnel\" " + ngrokCmd + " http 443";
                ngrokStart.UseShellExecute = true;
                Process.Start(ngrokStart);
            }
            catch (Exception ex)
            {
                Console.WriteLine("[WARNING] Gagal membuka jendela baru Ngrok secara otomatis: " + ex.Message);
            }
            Console.WriteLine();

            // ----------------------------------------------------
            // 3. CEK / INSTAL MESHCENTRAL
            // ----------------------------------------------------
            Console.WriteLine("[3/5] Memeriksa instalasi MeshCentral...");
            if (!Directory.Exists(@"node_modules\meshcentral"))
            {
                Console.WriteLine("MeshCentral belum terinstal. Memulai instalasi via npm...");

                // Memastikan file package.json lokal dibuat agar npm menginstal di direktori ini
                if (!File.Exists("package.json"))
                {
                    Console.WriteLine("Membuat file package.json lokal di direktori saat ini...");
                    string outInit, errInit;
                    RunProcess("cmd.exe", "/c npm init -y", out outInit, out errInit);
                }

                string outInstall, errInstall;
                int npmInstallResult = RunProcess("cmd.exe", "/c npm install meshcentral", out outInstall, out errInstall);
                if (npmInstallResult != 0)
                {
                    Console.WriteLine("[ERROR] Terjadi kesalahan saat menginstal MeshCentral.");
                    Console.WriteLine(errInstall);
                    Console.WriteLine("Tekan sembarang tombol untuk keluar...");
                    Console.ReadKey();
                    return;
                }
            }
            else
            {
                Console.WriteLine("MeshCentral sudah terinstal.");
            }
            Console.WriteLine();

            // ----------------------------------------------------
            // 4. JALANKAN MESHCENTRAL PERTAMA KALI (GENERATE CONFIG)
            // ----------------------------------------------------
            Console.WriteLine("[4/5] Menjalankan MeshCentral pertama kali untuk menghasilkan config.json...");
            try
            {
                ProcessStartInfo meshInit = new ProcessStartInfo();
                meshInit.FileName = "cmd.exe";
                meshInit.Arguments = "/c start \"MeshCentral-Init\" cmd /c \"node node_modules\\meshcentral\"";
                meshInit.UseShellExecute = true;
                Process.Start(meshInit);
            }
            catch (Exception ex)
            {
                Console.WriteLine("[WARNING] Gagal menginisialisasi MeshCentral secara otomatis: " + ex.Message);
            }

            Console.WriteLine("Menunggu 15 detik agar MeshCentral selesai menginisialisasi file konfigurasi...");
            System.Threading.Thread.Sleep(15000);

            Console.WriteLine("Menghentikan sementara MeshCentral...");
            string outKill, errKill;
            RunProcess("taskkill", "/fi \"WINDOWTITLE eq MeshCentral-Init\" /t /f", out outKill, out errKill);
            Console.WriteLine();

            // ----------------------------------------------------
            // 5. EDIT CONFIG.JSON & JALANKAN ULANG
            // ----------------------------------------------------
            Console.WriteLine("[5/5] Mengedit konfigurasi config.json...");
            if (File.Exists(@"meshcentral-data\config.json"))
            {
                Console.WriteLine(@"Membuka meshcentral-data\config.json di Notepad...");
                try
                {
                    Process.Start("notepad.exe", @"meshcentral-data\config.json");
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[ERROR] Gagal membuka Notepad: " + ex.Message);
                }
            }
            else
            {
                Console.WriteLine("[WARNING] File meshcentral-data\\config.json tidak ditemukan secara otomatis.");
                Console.WriteLine("Silakan periksa apakah folder \"meshcentral-data\" telah terbuat di direktori ini.");
            }

            while (true)
            {
                Console.WriteLine();
                Console.Write("Apakah config.json sudah selesai diedit dan disimpan? (Y/N): ");
                string configOk = Console.ReadLine();
                if (configOk != null && configOk.Trim().Equals("Y", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }
                Console.WriteLine("Silakan edit dan simpan perubahan Anda pada file config.json terlebih dahulu di Notepad.");
            }

            Console.WriteLine();
            Console.WriteLine("==========================================================");
            Console.WriteLine("Proses instalasi dan konfigurasi awal selesai.");
            Console.WriteLine("Menjalankan MeshCentral sekarang...");
            Console.WriteLine("==========================================================");

            try
            {
                ProcessStartInfo finalRun = new ProcessStartInfo();
                finalRun.FileName = "node";
                finalRun.Arguments = @"node_modules\meshcentral";
                finalRun.UseShellExecute = false;
                using (Process finalProcess = Process.Start(finalRun))
                {
                    finalProcess.WaitForExit();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ERROR] Gagal menjalankan MeshCentral: " + ex.Message);
            }

            Console.WriteLine("Tekan sembarang tombol untuk keluar...");
            Console.ReadKey();
        }

        /// <summary>
        /// Fungsi pembantu untuk menjalankan proses eksternal secara sinkron
        /// </summary>
        static int RunProcess(string filename, string arguments, out string output, out string error)
        {
            using (Process process = new Process())
            {
                process.StartInfo.FileName = filename;
                process.StartInfo.Arguments = arguments;
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.RedirectStandardOutput = true;
                process.StartInfo.RedirectStandardError = true;
                process.StartInfo.CreateNoWindow = true;

                process.Start();

                output = process.StandardOutput.ReadToEnd();
                error = process.StandardError.ReadToEnd();

                process.WaitForExit();
                return process.ExitCode;
            }
        }
    }
}