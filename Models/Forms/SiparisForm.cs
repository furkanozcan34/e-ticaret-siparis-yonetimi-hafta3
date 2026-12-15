using System;
using System.Windows.Forms;
using ETicaretSiparisYonetimi.Data;
using ETicaretSiparisYonetimi.Models;

namespace ETicaretSiparisYonetimi.Forms
{
    public class SiparisForm : Form
    {
        private readonly VeriTabani _veriTabani;
        private Siparis _aktifSiparis;

        public SiparisForm(string baglantiCumlesi)
        {
            _veriTabani = new VeriTabani(baglantiCumlesi);
            Text = "Sipariş Yönetimi";
            Width = 600;
            Height = 400;
        }

        public void YeniSiparisBaslat(int musteriId)
        {
            _aktifSiparis = new Siparis(musteriId);
        }

        public void UrunEkle(int urunId, string urunAd, decimal birimFiyat, int adet)
        {
            if (_aktifSiparis == null)
                throw new InvalidOperationException("Önce aktif bir sipariş başlatılmalıdır.");

            SiparisKalemi kalem = new SiparisKalemi(urunId, urunAd, birimFiyat, adet);
            _aktifSiparis.KalemEkle(kalem);
        }

        public decimal AktifToplamTutar()
        {
            return _aktifSiparis?.ToplamTutar ?? 0m;
        }

        public int SiparisiKaydet()
        {
            if (_aktifSiparis == null)
                throw new InvalidOperationException("Kaydedilecek aktif sipariş bulunmuyor.");

            int kayitId = _veriTabani.SiparisKaydet(_aktifSiparis);
            _aktifSiparis = null;
            return kayitId;
        }
    }
}
