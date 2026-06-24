# Panduan Instalasi dan Konfigurasi MeshCentral & ngrok (Windows)

Dokumen ini berisi panduan untuk melakukan instalasi lengkap Node.js, ngrok (64-bit), dan MeshCentral di direktori `D:\server` menggunakan program pembantu `install.exe`.

---

## Langkah 1: Proses Instalasi

1. Pastikan Anda berada di direktori `D:\server` yang awalnya hanya berisi file berikut:
   ```text
   D:\server
    └── install.exe
   ```
2. Jalankan file **`install.exe`** (klik ganda atau jalankan via Command Prompt dengan hak akses Administrator jika diperlukan).
3. Program akan otomatis mengunduh dan mengonfigurasi komponen yang diperlukan. Setelah proses instalasi selesai, struktur direktori Anda akan berubah menjadi:
   ```text
   D:\server
    ├── install.exe
    ├── meshcentral-backups/
    ├── meshcentral-data/
    ├── meshcentral-files/
    ├── ngrok.exe
    ├── node_modules/
    ├── package-lock.json
    └── package.json
   ```

---

## Langkah 2: Autentikasi ngrok

Jika sistem mendeteksi bahwa ngrok belum pernah dikonfigurasi sebelumnya di komputer ini:
1. Jendela terminal akan meminta Anda untuk memasukkan **authtoken ngrok**.
2. Salin (*copy*) token dari dasbor akun ngrok Anda, lalu tempel (*paste*) ke dalam terminal tersebut dan tekan **Enter**.

---

## Langkah 3: Konfigurasi `config.json`

Setelah proses instalasi dasar dan pengaturan ngrok selesai, program akan otomatis membuka file konfigurasi `meshcentral-data/config.json` menggunakan aplikasi Notepad.

Silakan lakukan penyesuaian pada bagian `"settings"` dengan aturan berikut:

1. **Mengaktifkan Parameter**: Hilangkan tanda garis bawah (`_`) di depan nama parameter untuk mengaktifkannya.
2. **Mengubah Nilai**:
   * Ganti nilai `"cert"` dengan alamat URL subdomain ngrok Anda (tanpa `https://`, contoh: `nama-subdomain.ngrok-free.app`).
   * Pastikan `"WANonly"` diatur ke `true` (tanpa tanda `_`).
   * Pastikan `"port"` dan `"aliasPort"` diatur ke `443` (tanpa tanda `_`).
3. **Menambahkan Parameter Baru**: Tambahkan dua baris berikut di dalam blok `"settings"`:
   * `"trustedproxy": "127.0.0.1",`
   * `"ignoreAgentHashcheck": true,`

### Contoh Hasil Konfigurasi

Sesuaikan struktur di dalam bagian `"settings"` agar menjadi seperti di bawah ini:

```json
  "settings": {
    "cert": "contoh-subdomain.ngrok-free.app",
    "WANonly": true,
    "trustedproxy": "127.0.0.1",
    "ignoreAgentHashcheck": true,
    "_LANonly": true,
    "_sessionKey": "MyReallySecretPassword1",
    "port": 443,
    "aliasPort": 443,
    "_redirPort": 80,
    "_redirAliasPort": 80
  },
```

4. Simpan perubahan dengan menekan tombol **Ctrl + S**, lalu tutup Notepad.

---

## Langkah 4: Selesai

Setelah Anda menutup Notepad, sistem akan membaca konfigurasi yang baru disimpan. MeshCentral dan ngrok akan langsung dijalankan secara otomatis dan siap untuk digunakan.