using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using ETicaretSiparisYonetimi.Models;

namespace ETicaretSiparisYonetimi.Data
{
    public class VeriTabani
    {
        private readonly string _baglantiCumlesi;

        public VeriTabani(string baglantiCumlesi)
        {
            if (string.IsNullOrWhiteSpace(baglantiCumlesi))
                throw new ArgumentException("Bağlantı cümlesi boş olamaz.", nameof(baglantiCumlesi));

            _baglantiCumlesi = baglantiCumlesi;
        }

        private SqlConnection BaglantiOlustur()
        {
            return new SqlConnection(_baglantiCumlesi);
        }

        public int SiparisKaydet(Siparis siparis)
        {
            if (siparis == null)
                throw new ArgumentNullException(nameof(siparis), "Sipariş nesnesi boş olamaz.");

            if (siparis.Kalemler.Count == 0)
                throw new InvalidOperationException("En az bir sipariş kalemi olmadan sipariş kaydedilemez.");

            using (SqlConnection baglanti = BaglantiOlustur())
            {
                baglanti.Open();
                using (SqlTransaction islem = baglanti.BeginTransaction())
                {
                    try
                    {
                        string siparisEkleSql = @"
                            INSERT INTO Siparisler (MusteriId, SiparisTarihi, ToplamTutar, Durum)
                            VALUES (@MusteriId, @SiparisTarihi, @ToplamTutar, @Durum);
                            SELECT CAST(SCOPE_IDENTITY() AS int);";

                        int yeniSiparisId;
                        using (SqlCommand cmdSiparis = new SqlCommand(siparisEkleSql, baglanti, islem))
                        {
                            cmdSiparis.Parameters.Add("@MusteriId", SqlDbType.Int).Value = siparis.MusteriId;
                            cmdSiparis.Parameters.Add("@SiparisTarihi", SqlDbType.DateTime).Value = siparis.SiparisTarihi;
                            cmdSiparis.Parameters.Add("@ToplamTutar", SqlDbType.Decimal).Value = siparis.ToplamTutar;
                            cmdSiparis.Parameters.Add("@Durum", SqlDbType.NVarChar, 50).Value = siparis.Durum.ToString();

                            object sonuc = cmdSiparis.ExecuteScalar();
                            yeniSiparisId = Convert.ToInt32(sonuc);
                        }

                        string detayEkleSql = @"
                            INSERT INTO SiparisDetaylari (SiparisId, UrunId, Adet, BirimFiyat)
                            VALUES (@SiparisId, @UrunId, @Adet, @BirimFiyat);";

                        string stokDusSql = @"
                            UPDATE Urunler
                            SET Stok = Stok - @Adet
                            WHERE UrunId = @UrunId AND Stok >= @Adet;";

                        foreach (SiparisKalemi kalem in siparis.Kalemler)
                        {
                            using (SqlCommand cmdStok = new SqlCommand(stokDusSql, baglanti, islem))
                            {
                                cmdStok.Parameters.Add("@UrunId", SqlDbType.Int).Value = kalem.UrunId;
                                cmdStok.Parameters.Add("@Adet", SqlDbType.Int).Value = kalem.Adet;

                                int etkilenenSatir = cmdStok.ExecuteNonQuery();
                                if (etkilenenSatir == 0)
                                    throw new InvalidOperationException($"'{kalem.UrunAd}' için yeterli stok bulunmuyor.");
                            }

                            using (SqlCommand cmdDetay = new SqlCommand(detayEkleSql, baglanti, islem))
                            {
                                cmdDetay.Parameters.Add("@SiparisId", SqlDbType.Int).Value = yeniSiparisId;
                                cmdDetay.Parameters.Add("@UrunId", SqlDbType.Int).Value = kalem.UrunId;
                                cmdDetay.Parameters.Add("@Adet", SqlDbType.Int).Value = kalem.Adet;
                                cmdDetay.Parameters.Add("@BirimFiyat", SqlDbType.Decimal).Value = kalem.BirimFiyat;
                                cmdDetay.ExecuteNonQuery();
                            }
                        }

                        islem.Commit();
                        siparis.SiparisId = yeniSiparisId;
                        return yeniSiparisId;
                    }
                    catch
                    {
                        islem.Rollback();
                        throw;
                    }
                }
            }
        }

        public DataTable SiparisleriListele()
        {
            DataTable tablo = new DataTable();

            string sorgu = @"
                SELECT SiparisId, MusteriId, SiparisTarihi, ToplamTutar, Durum
                FROM Siparisler
                ORDER BY SiparisTarihi DESC;";

            using (SqlConnection baglanti = BaglantiOlustur())
            using (SqlCommand cmd = new SqlCommand(sorgu, baglanti))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                da.Fill(tablo);
            }

            return tablo;
        }
    }
}
