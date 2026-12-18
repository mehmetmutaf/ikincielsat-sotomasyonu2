using System;
using System.Drawing;
using IkinciElSatisOtomasyonu.Veri;

namespace IkinciElSatisOtomasyonu.Arayuz
{
    /// <summary>
    /// Trigger'lı tablo: AFTER UPDATE (GuncellenmeTarihi) ve
    /// INSTEAD OF DELETE (soft delete) işlemleri için ekstra butonlar içerir.
    /// </summary>
    public class IlanlarForm : TabloForm
    {
        public IlanlarForm()
            : base(
                "İlanlar",
                "İlan yönetimi — TR_Ilanlar_AfterUpdate + TR_Ilanlar_InsteadOfDelete",
                new[]
                {
                    "İlan ID", "Satıcı ID", "Kategori ID", "Başlık",
                    "Açıklama", "Fiyat", "Durum", "Fırsat mı? (1/0)"
                },
                "Başlık",
                "Trigger'lar: AFTER UPDATE → GuncellenmeTarihi otomatik yazılır. " +
                "INSTEAD OF DELETE → fiziksel silme yerine Silindi=1, Durum=Pasif. " +
                "Fırsat: 1 yapıp 'Fırsat Yap' ile hızlı satış vitrinine gönderin.")
        {
        }

        protected override void EkstraButonlariKur()
        {
            EkstraEkle("Soft Delete", "delete", Tema.Mercan, (s, e) =>
                Guvenli("Soft Delete", () =>
                {
                    Sil();
                    TriggerSonuc("INSTEAD OF DELETE tetikleyicisi çalıştı: satır korundu, " +
                                 "Silindi=1 ve Durum=Pasif olarak işaretlendi.");
                }));

            EkstraEkle("Satışa Çıkar", "refresh", Tema.TurkuazKoyu, (s, e) =>
                Guvenli("Satışa Çıkar", () => DurumDegistir("Yayinda")));

            EkstraEkle("Fırsat Yap", "bolt", Tema.Mercan, (s, e) =>
                Guvenli("Fırsat Yap", () => FirsatDegistir(true)));

            EkstraEkle("Fırsatı Kaldır", "close", Tema.Lacivert2, (s, e) =>
                Guvenli("Fırsatı Kaldır", () => FirsatDegistir(false)));

            EkstraEkle("Trigger Bilgisi", "info", Tema.Lacivert2, (s, e) =>
                Guvenli("Trigger Bilgisi", TriggerBilgisiGoster));
        }

        protected override void Ekle()
        {
            int id = DbHelper.Ekle("usp_Ilanlar_Ekle",
                DbHelper.Par("@KullaniciID", DbHelper.Tamsayi(A(1))),
                DbHelper.Par("@KategoriID", DbHelper.Tamsayi(A(2))),
                DbHelper.Par("@Baslik", A(3)),
                DbHelper.Par("@Aciklama", A(4)),
                DbHelper.Par("@Fiyat", DbHelper.Ondalik(A(5))),
                DbHelper.Par("@Durum", A(6) ?? "Yayinda"),
                DbHelper.Par("@FirsatMi", DbHelper.Tamsayi(A(7)) ?? 0));

            Bagla(DbHelper.Listele("usp_Ilanlar_Listele",
                DbHelper.Par("@Baslik", Filtre),
                DbHelper.Par("@SadeceAktif", 0)), "Eklendi · yeni IlanID: " + id);
            TriggerSonuc("İlan eklendi. Fırsat mı: " + ((DbHelper.Tamsayi(A(7)) ?? 0) == 1 ? "Evet" : "Hayır") + ".");
        }

        protected override void Listele()
        {
            Bagla(DbHelper.Listele("usp_Ilanlar_Listele",
                DbHelper.Par("@Baslik", Filtre),
                DbHelper.Par("@SadeceAktif", 0)));
        }

        protected override void Guncelle()
        {
            int? id = DbHelper.Tamsayi(A(0));
            if (!id.HasValue) { Durum("Güncellemek için İlan ID girin.", true); return; }

            // Mevcut kayıtı (Aciklama/FirsatMi dahil) procedure ile oku.
            var mevcut = DbHelper.Listele("usp_vw_IlanDetaylari_Listele",
                DbHelper.Par("@IlanID", id.Value));
            if (mevcut.Rows.Count == 0) { Durum("İlan bulunamadı.", true); return; }
            var satir = mevcut.Rows[0];

            string durum = A(6);
            if (durum == null) durum = satir["Durum"].ToString();

            object firsat = DbHelper.Tamsayi(A(7));
            if (firsat == null) firsat = satir["FirsatMi"];

            DbHelper.Calistir("usp_Ilanlar_Guncelle",
                DbHelper.Par("@IlanID", id.Value),
                DbHelper.Par("@KategoriID", DbHelper.Tamsayi(A(2)) ?? Convert.ToInt32(satir["KategoriID"])),
                DbHelper.Par("@Baslik", A(3) ?? satir["Baslik"].ToString()),
                DbHelper.Par("@Aciklama", A(4) ?? satir["Aciklama"].ToString()),
                DbHelper.Par("@Fiyat", DbHelper.Ondalik(A(5)) ?? Convert.ToDecimal(satir["Fiyat"])),
                DbHelper.Par("@Durum", durum),
                DbHelper.Par("@FirsatMi", firsat));

            Listele();
            TriggerSonuc("AFTER UPDATE tetikleyicisi GuncellenmeTarihi alanını güncelledi.");
            Durum("İlan güncellendi · ID: " + id.Value);
        }

        protected override void Sil()
        {
            int? id = DbHelper.Tamsayi(A(0));
            if (!id.HasValue) { Durum("Silmek için İlan ID girin.", true); return; }

            DbHelper.Calistir("usp_Ilanlar_Sil", DbHelper.Par("@IlanID", id.Value));
            Listele();
            Durum("İlan soft delete ile kapatıldı · ID: " + id.Value);
        }

        private void DurumDegistir(string yeniDurum)
        {
            int? id = DbHelper.Tamsayi(A(0));
            if (!id.HasValue) { Durum("İlan ID girin.", true); return; }

            var mevcut = DbHelper.Listele("usp_vw_IlanDetaylari_Listele",
                DbHelper.Par("@IlanID", id.Value));
            if (mevcut.Rows.Count == 0) { Durum("İlan bulunamadı.", true); return; }
            var satir = mevcut.Rows[0];

            DbHelper.Calistir("usp_Ilanlar_Guncelle",
                DbHelper.Par("@IlanID", id.Value),
                DbHelper.Par("@KategoriID", satir["KategoriID"]),
                DbHelper.Par("@Baslik", satir["Baslik"]),
                DbHelper.Par("@Aciklama", satir["Aciklama"]),
                DbHelper.Par("@Fiyat", satir["Fiyat"]),
                DbHelper.Par("@Durum", yeniDurum),
                DbHelper.Par("@FirsatMi", satir["FirsatMi"]));

            Listele();
            TriggerSonuc("İlan durumu '" + yeniDurum + "' yapıldı; AFTER UPDATE tetikleyicisi " +
                         "GuncellenmeTarihi'ni güncelledi.");
        }

        private void FirsatDegistir(bool firsatMi)
        {
            int? id = DbHelper.Tamsayi(A(0));
            if (!id.HasValue) { Durum("İlan ID girin.", true); return; }

            var mevcut = DbHelper.Listele("usp_vw_IlanDetaylari_Listele",
                DbHelper.Par("@IlanID", id.Value));
            if (mevcut.Rows.Count == 0) { Durum("İlan bulunamadı.", true); return; }
            var satir = mevcut.Rows[0];

            DbHelper.Calistir("usp_Ilanlar_Guncelle",
                DbHelper.Par("@IlanID", id.Value),
                DbHelper.Par("@KategoriID", satir["KategoriID"]),
                DbHelper.Par("@Baslik", satir["Baslik"]),
                DbHelper.Par("@Aciklama", satir["Aciklama"]),
                DbHelper.Par("@Fiyat", satir["Fiyat"]),
                DbHelper.Par("@Durum", satir["Durum"]),
                DbHelper.Par("@FirsatMi", firsatMi ? 1 : 0));

            Listele();
            TriggerSonuc(firsatMi
                ? "İlan 'Fırsat Ürünleri' vitrinine eklendi. Ana menüdeki Fırsat Ürünleri raporunda görünecek."
                : "İlan fırsat vitrinininden çıkarıldı.");
            Durum("Fırsat durumu güncellendi · ID: " + id.Value);
        }

        private void TriggerBilgisiGoster()
        {
            int? id = DbHelper.Tamsayi(A(0));
            if (!id.HasValue) { Durum("İlan ID girin.", true); return; }

            var tablo = DbHelper.Listele("usp_vw_IlanDetaylari_Listele",
                DbHelper.Par("@IlanID", id.Value));
            if (tablo.Rows.Count == 0) { Durum("İlan bulunamadı.", true); return; }

            var satir = tablo.Rows[0];
            string guncelleme = satir["GuncellenmeTarihi"] == DBNull.Value
                ? "-"
                : Convert.ToDateTime(satir["GuncellenmeTarihi"]).ToString("dd.MM.yyyy HH:mm");

            TriggerSonuc("Durum: " + satir["Durum"] + "  ·  Fırsat: " + (Convert.ToInt32(satir["FirsatMi"]) == 1 ? "Evet" : "Hayır") +
                         "  ·  Silindi: " + satir["Silindi"] + "  ·  Son güncelleme: " + guncelleme);
        }
    }
}
