using System;
using System.Windows.Forms;
using IkinciElSatisOtomasyonu.Veri;

namespace IkinciElSatisOtomasyonu.Arayuz
{
    public class KategorilerForm : TabloForm
    {
        public KategorilerForm()
            : base(
                "Kategoriler",
                "Kategoriye tıklayın → 'İlanları Gör' ile o kategorinin ilanlarını (farklı şehirlerden) görün. Örn: Beyaz Eşya, Televizyon, Telefon, Laptop, Kıyafet.",
                new[] { "Kategori No (güncelle/sil)", "Kategori Adı", "Üst Kategori No (isteğe bağlı)", "Açıklama" },
                "Kategori adı",
                null)
        {
            Grid.CellClick += (s, e) => SatirdanDoldur();
            Grid.CellDoubleClick += (s, e) => { SatirdanDoldur(); VitrinAc(); };
        }

        private void SatirdanDoldur()
        {
            if (Grid.CurrentRow == null) return;
            try
            {
                var r = Grid.CurrentRow;
                if (r.Cells["KategoriID"] != null && r.Cells["KategoriID"].Value != null)
                { var v = r.Cells["KategoriID"].Value.ToString(); AlanYaz(0, v); _seciliId = DbHelper.Tamsayi(v); }
                if (r.Cells["KategoriAdi"] != null && r.Cells["KategoriAdi"].Value != null)
                { var v = r.Cells["KategoriAdi"].Value.ToString(); AlanYaz(1, v); _seciliAd = v; }
                if (r.Cells["UstKategoriID"] != null)
                    AlanYaz(2, r.Cells["UstKategoriID"].Value == DBNull.Value ? "" : r.Cells["UstKategoriID"].Value.ToString());
                if (r.Cells["Aciklama"] != null)
                    AlanYaz(3, r.Cells["Aciklama"].Value == DBNull.Value ? "" : r.Cells["Aciklama"].Value.ToString());
            }
            catch { }
        }

        private int? _seciliId;
        private string _seciliAd;

        private void VitrinAc()
        {
            int? id = DbHelper.Tamsayi(A(0));
            string ad = A(1);
            if (!id.HasValue) id = _seciliId;
            if (string.IsNullOrEmpty(ad)) ad = _seciliAd;
            if (!id.HasValue && string.IsNullOrEmpty(ad))
            {
                Durum("Listeden bir kategori seçin (satıra tıklayın).", true);
                return;
            }
            using (var f = new KategoriVitrinForm(id, string.IsNullOrEmpty(ad) ? "Kategori" : ad))
                f.ShowDialog();
        }

        protected override void EkstraButonlariKur()
        {
            EkstraEkle("İlanları Gör", "eye", Tema.Mercan, (s, e) => Guvenli("İlanları Gör", VitrinAc));
        }

        protected override void Ekle()
        {
            int id = DbHelper.Ekle("usp_Kategoriler_Ekle",
                DbHelper.Par("@KategoriAdi", A(1)),
                DbHelper.Par("@UstKategoriID", DbHelper.Tamsayi(A(2))),
                DbHelper.Par("@Aciklama", A(3)));

            Bagla(DbHelper.Listele("usp_Kategoriler_Listele",
                DbHelper.Par("@KategoriAdi", Filtre)), "Eklendi · yeni kategori no: " + id);
        }

        protected override void Listele()
        {
            Bagla(DbHelper.Listele("usp_Kategoriler_Listele",
                DbHelper.Par("@KategoriAdi", Filtre)));
        }

        protected override void Guncelle()
        {
            int? id = DbHelper.Tamsayi(A(0)); if (!id.HasValue) id = _seciliId;
            if (!id.HasValue) { Durum("Güncellemek için listeden kategori seçin veya Kategori No girin.", true); return; }

            DbHelper.Calistir("usp_Kategoriler_Guncelle",
                DbHelper.Par("@KategoriID", id.Value),
                DbHelper.Par("@KategoriAdi", A(1) ?? _seciliAd),
                DbHelper.Par("@UstKategoriID", DbHelper.Tamsayi(A(2))),
                DbHelper.Par("@Aciklama", A(3)));

            Listele();
            Durum("Kategori güncellendi · No: " + id.Value);
        }

        protected override void Sil()
        {
            int? id = DbHelper.Tamsayi(A(0)); if (!id.HasValue) id = _seciliId;
            if (!id.HasValue) { Durum("Silmek için listeden kategori seçin veya Kategori No girin.", true); return; }

            DbHelper.Calistir("usp_Kategoriler_Sil", DbHelper.Par("@KategoriID", id.Value));
            Listele();
            Durum("Kategori silindi · No: " + id.Value);
        }
    }
}
