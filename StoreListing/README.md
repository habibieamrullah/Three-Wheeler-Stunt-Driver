# Materi Google Play: Mad Bajaj

| Isian Play Console | File |
| --- | --- |
| Ikon aplikasi 512x512 | `graphics/icon-512.png` |
| Feature graphic 1024x500 | `graphics/feature-1024x500.png` |
| Screenshot ponsel 1920x1080 (juga bisa untuk tablet) | `screenshots/id/`, `screenshots/en/` |
| Judul, deskripsi singkat, deskripsi lengkap, catatan rilis | `text/id-ID.md`, `text/en-US.md` |
| Kebijakan privasi (isi email kontak, lalu hosting) | `privacy-policy.html` |

## Isian lain yang disarankan
- Aplikasi atau game: **Game**, kategori **Balapan** (Racing), gratis
- Iklan: **Ya, berisi iklan**
- ID iklan (Advertising ID): **Ya**, untuk **Iklan** dan **Analisis**
- Target usia: **13 tahun ke atas**. Kalau memilih usia di bawah 13, aturan Families berlaku dan setelan iklannya harus diubah.
- Rating konten: tidak ada kekerasan, judi, konten seksual, atau chat antar pemain. Jawab "ya" untuk iklan.
- Akses aplikasi: semua fitur terbuka tanpa login

## Keamanan data (Data safety)
Game ini sendiri tidak mengirim data. SDK AdMob yang mengumpulkan dan membagikannya. Cocokkan lagi dengan panduan Google: https://developers.google.com/admob/android/privacy/play-data-disclosure
- Mengumpulkan atau membagikan data: **Ya**; dienkripsi saat dikirim: **Ya**
- Lokasi: perkiraan lokasi (dari alamat IP)
- Aktivitas aplikasi: interaksi aplikasi
- Info dan performa aplikasi: diagnostik
- ID perangkat atau ID lainnya
- Tujuan: iklan atau pemasaran, analisis, pencegahan penipuan

## Membuat ulang gambar
`python StoreListing/make_graphics.py` (butuh Pillow dan render dari `ProjectSetup.AllAndStoreCapture`).
