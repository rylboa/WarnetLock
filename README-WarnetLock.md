# WarnetLock

Tool Administrator buat ngunci PC client warnet, supaya pelanggan tidak bisa
kabur dari halaman billing lewat Task Manager, menu shutdown, dan jalan pintas
Windows lainnya.

WarnetLock adalah pasangan KioskGuard:

- **WarnetLock** = tool operator, jalan dari akun Administrator, minta hak Admin + password
- **KioskGuard** = penjaga di akun user client, buka halaman billing fullscreen
  dan blokir `Alt+F4` / `Alt+Tab` / tombol `Win`

Keduanya dirilis terpisah, versinya tidak harus sama.

## Syarat

- Windows 10/11 64-bit
- Akun **Administrator** buat operator, akun **user client** (Standard User) buat pelanggan
- Hak Administrator pas menjalankan WarnetLock

## Download & Pasang

1. Ambil zip terbaru dari tab **Releases**, cari yang namanya `WarnetLock-vX.Y.Z-win-x64.zip`
2. Extract, copy `WarnetLock.exe` ke `C:\Warnet\` di PC client
3. Tidak perlu install .NET, exe sudah self-contained

> `WarnetLock.exe` jangan ditaruh di Startup dan jangan bisa diakses user client.
> Ini tool operator, bukan program yang jalan otomatis.

## Pemakaian

1. Login sebagai **Administrator** di PC client
2. Jalankan `C:\Warnet\WarnetLock.exe`, setujui permintaan hak Admin (UAC)
3. Masukkan password operator
4. Aktifkan penguncian buat user client
5. Logout, login sebagai user client, lalu tes:
   - `Ctrl+Alt+Del` > Task Manager harus tertolak / tidak bisa dibuka
   - Menu shutdown / restart dari Start tidak tersedia buat user client
   - Halaman billing dari KioskGuard tetap muncul fullscreen

Buat membuka kunci pas maintenance, ulangi langkah di atas dari akun Administrator,
lalu nonaktifkan pengunciannya. Jangan membuka kunci dari akun user client.

## Update

1. Download zip WarnetLock versi terbaru dari Releases
2. Login Administrator, pastikan WarnetLock tidak sedang jalan
3. Timpa `C:\Warnet\WarnetLock.exe` dengan yang baru
4. Setting penguncian yang sudah aktif tidak perlu diulang, kecuali disebut
   lain di catatan rilisnya

## Troubleshooting

**Exe tidak mau jalan / langsung nutup**
Klik kanan > Run as administrator. WarnetLock memang butuh hak Admin,
tanpa itu penguncian tidak bisa diterapkan.

**Windows SmartScreen bilang "Windows protected your PC"**
Itu karena exe belum ditandatangani sertifikat. Klik **More info** >
**Run anyway**, asal file-nya download dari Releases repo ini.

**User client masih bisa buka Task Manager**
Pastikan penguncian diterapkan ke akun user client, bukan akun Administrator,
dan user client sudah logout-login setelah penguncian diaktifkan.

**Operator ikut terkunci**
Penguncian kepasang di akun yang salah. Login Administrator lain / Safe Mode,
jalankan WarnetLock, nonaktifkan penguncian buat akun operator.

## Rilis Versi Baru (Developer)

```bash
git tag warnetlock-v1.0.0
git push origin warnetlock-v1.0.0
```

Tag berawalan `warnetlock-v` memicu workflow `release-warnetlock.yml`:
build `WarnetLock.csproj`, zip exe + README ini, lalu bikin GitHub Release.
Tag KioskGuard pakai awalan `kioskguard-v` dan tidak ikut terpicu.
