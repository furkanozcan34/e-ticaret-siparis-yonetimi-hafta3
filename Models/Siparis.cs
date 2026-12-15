using System;
using System.Collections.Generic;
using System.Linq;

namespace ETicaretSiparisYonetimi.Models
{
    public enum SiparisDurumu
    {
        Beklemede,
        Onaylandi,
        Kargoda,
        Tamamlandi,
        IptalEdildi
    }

    public class SiparisKalemi
    {
        public int UrunId { get; }
        public string UrunAd { get; }
        public decimal BirimFiyat { get; }
        public int Adet { get; }

        public decimal AraToplam => BirimFiyat * Adet;

        public SiparisKalemi(int urunId, string urunAd, decimal birimFiyat, int adet)
        {
            if (urunId <= 0)
                throw new ArgumentException("Geçerli bir ürün ID girilmelidir.", nameof(urunId));

            if (string.IsNullOrWhiteSpace(urunAd))
                throw new ArgumentException("Ürün adı boş olamaz.", nameof(urunAd));

            if (birimFiyat <= 0)
                throw new ArgumentException("Birim fiyat sıfırdan büyük olmalıdır.", nameof(birimFiyat));

            if (adet <= 0)
                throw new ArgumentException("Adet en az 1 olmalıdır.", nameof(adet));

            UrunId = urunId;
            UrunAd = urunAd.Trim();
            BirimFiyat = birimFiyat;
            Adet = adet;
        }
    }

    public class Siparis
    {
        private readonly List<SiparisKalemi> _kalemler = new List<SiparisKalemi>();

        public int SiparisId { get; set; }
        public int MusteriId { get; }
        public DateTime SiparisTarihi { get; }
        public SiparisDurumu Durum { get; private set; }

        public IReadOnlyCollection<SiparisKalemi> Kalemler => _kalemler.AsReadOnly();
        public decimal ToplamTutar => _kalemler.Sum(k => k.AraToplam);

        public Siparis(int musteriId, DateTime? siparisTarihi = null)
        {
            if (musteriId <= 0)
                throw new ArgumentException("Geçerli bir müşteri ID girilmelidir.", nameof(musteriId));

            MusteriId = musteriId;
            SiparisTarihi = siparisTarihi ?? DateTime.Now;
            Durum = SiparisDurumu.Beklemede;
        }

        public void KalemEkle(SiparisKalemi kalem)
        {
            if (kalem == null)
                throw new ArgumentNullException(nameof(kalem), "Sipariş kalemi boş olamaz.");

            if (Durum == SiparisDurumu.IptalEdildi || Durum == SiparisDurumu.Tamamlandi)
                throw new InvalidOperationException("Tamamlanmış veya iptal edilmiş siparişe kalem eklenemez.");

            _kalemler.Add(kalem);
        }

        public void DurumGuncelle(SiparisDurumu yeniDurum)
        {
            if (Durum == SiparisDurumu.IptalEdildi && yeniDurum != SiparisDurumu.IptalEdildi)
                throw new InvalidOperationException("İptal edilmiş bir siparişin durumu değiştirilemez.");

            Durum = yeniDurum;
        }
    }
}
