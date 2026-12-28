# Aturan desain Claude Meter

Aturan tampilan yang dipilih atau dikoreksi Radit, dengan alasan dan tanggalnya. Aturan baru ditambahkan di bawah.

## Batang pemakaian

- **Setiap batang punya garis patokan.** Garis itu menandai posisi pemakaian kalau jatah dipakai rata sampai reset. Isi yang melewati garis berarti boros, isi yang masih jauh di kiri garis berarti irit. Alasan: tanpa garis, pemakaian harus dibandingkan sendiri dengan sisa waktu. (28 Des 2026)
- **Warna batang mengikuti laju, bukan angka.** Hijau kalau sesuai patokan atau lebih lambat, kuning kalau lebih dari 10 poin di atas patokan, merah kalau limit habis. Radit memilih ini dari tiga rancangan (garis saja, garis dengan warna laju, garis dengan kalimat). Alasan: boros atau irit langsung terbaca tanpa membaca kalimat, dan tinggi panel tetap. Aturan lama (hijau di bawah 50%, kuning 50–79%, merah 80% ke atas) hanya dipakai kalau waktu reset tidak diketahui. (28 Des 2026)
- **Jatah yang belum terpakai digambar pucat** dari ujung isi sampai garis patokan. (28 Des 2026)
- **Ikon tray memakai aturan warna yang sama** dengan batang 5 jam, supaya ikon dan panel tidak bertentangan. (28 Des 2026)
- **Tanda di atas batang tidak boleh memotong isi menjadi titik.** Celah di kiri dan kanan garis patokan dihilangkan dalam jarak 8 px dari kedua ujung batang. (28 Des 2026)

## Animasi

- **Hanya batang yang bergerak.** Saat panel dibuka, isi dan garis patokan tumbuh dari nol selama seperempat detik. Saat angka berubah, batang bergerak dari posisi lama ke posisi baru. Angka persen dan sisa waktu langsung tampil pada nilai akhirnya, supaya membaca tidak tertunda. Jendela panel sendiri tidak dianimasikan. Radit memilih ini sesudah tahu bebannya: panel digambar ulang selama animasi berjalan. (28 Des 2026)
- **Refresh memutar animasi yang sama seperti saat panel dibuka.** Begitu tombol refresh diklik, batang tumbuh lagi dari nol ke angka terakhir. Kalau data baru datang, batang bergeser dari posisinya saat itu. Pengecekan otomatis tiap 10 menit tidak memutarnya. Alasan: Radit ingin refresh terasa seperti aplikasi baru dibuka; sebelumnya batang diam kalau angkanya sama. (28 Des 2026)
- **Animasi mengikuti pengaturan Windows.** Kalau "Animation effects" dimatikan, batang langsung tampil di posisinya. (28 Des 2026)
