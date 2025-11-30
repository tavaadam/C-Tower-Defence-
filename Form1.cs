using NDP_TowerDefenceOyunu;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NDP_TowerDefenceOyunu
{
    public partial class Form1 : Form
    {

        Timer gameTimer;
        int dalgaSayisi = 0;
        int maxDalga = 5;
        bool oyunBitti = false;
        bool oyunKazandi = false;
        List<Dusman> dusmanlar = new List<Dusman>();
        List<Kule> kuleler = new List<Kule>();
        List<Point> yol;
        List<Projectile> projectiles = new List<Projectile>();
        int hucreBoyutu = 40;
        int altin = 5000;
        int maxKuleSayisi = 5;
        Kule seciliKule = null;
        string seciliKuleTipi = "Okcu";
        Queue<Dusman> spawnQueue = new Queue<Dusman>();
        int spawnDelay = 0;
        int spawnInterval = 20; // her 20 tick’te bir düşman çıkar

        private List<Point> GetYol()
        {
            int w = this.ClientSize.Width;
            int h = this.ClientSize.Height;

            return new List<Point>
    {
        new Point(0, h / 5),          // başlangıç sol
        new Point(w / 3, h / 5),      // sağa
        new Point(w / 3, h / 2),      // aşağı
        new Point(2 * w / 3, h / 2),  // sağa
        new Point(2 * w / 3, h / 3),  // yukarı
        new Point(w, h / 3),          // sağa → bitiş
    };
        }

        public Form1()
        {
            InitializeComponent();

            this.gameTimer = new Timer();
            this.gameTimer.Interval = 150;
            this.gameTimer.Tick += GameLoop;
            this.gameTimer.Start();

            BaslatYeniDalga(1);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                // Sol tık: kule ekle
                if (kuleler.Count < maxKuleSayisi)
                {
                    int gridX = (e.X / hucreBoyutu) * hucreBoyutu;
                    int gridY = (e.Y / hucreBoyutu) * hucreBoyutu;
                    Point konum = new Point(gridX, gridY);

                    if (seciliKuleTipi == "OkcuKulesi")
                    {
                        if (altin >= 200)
                        {
                            kuleler.Add(new OkcuKulesi(konum));
                            altin -= 200;
                        }
                        else
                        {
                            MessageBox.Show("Yeterli Altın Yok");
                        }
                    }
                    else if (seciliKuleTipi == "TopcuKulesi")
                    {
                        if (altin >= 300)
                        {
                            kuleler.Add(new TopcuKulesi(konum));
                            altin -= 300;
                        }
                        else
                        {
                            MessageBox.Show("Yeterli Altın Yok");
                        }
                    }
                    else if (seciliKuleTipi == "BuyucuKulesi")
                    {
                        if (altin >= 400)
                        {
                            kuleler.Add(new BuyucuKulesi(konum));
                            altin -= 400;
                        }
                        else
                        {
                            MessageBox.Show("Yeterli Altın Yok!");
                        }
                    }
                }
            }
            else if (e.Button == MouseButtons.Right)
            {
                // Sağ tık: kule sat
                var kule = kuleler.FirstOrDefault(k =>
                    Math.Abs((k.Konum.X + 20) - e.X) < 20 &&
                    Math.Abs((k.Konum.Y + 20) - e.Y) < 20);

                if (kule != null)
                {
                    altin += kule.Fiyat / 2; // yarı fiyatına sat
                    kuleler.Remove(kule);
                }
            }
            else if (e.Button == MouseButtons.Middle)
            {
                // Orta tık: kule taşı
                if (seciliKule == null)
                {
                    seciliKule = kuleler.FirstOrDefault(k =>
                        Math.Abs(k.Konum.X - e.X) < 20 && Math.Abs(k.Konum.Y - e.Y) < 20);
                }
                else
                {
                    seciliKule.Konum = e.Location;
                    seciliKule = null;
                }
            }
        }


        int currentWave = 0;
        int can = 10;

        private void GameLoop(object sender, EventArgs e)
        {
            // 1. Doğma gecikmesi
            spawnDelay++;
            if (spawnQueue.Count > 0 && spawnDelay >= spawnInterval)
            {
                dusmanlar.Add(spawnQueue.Dequeue());
                spawnDelay = 0;
            }

            // 2. Düşmanları hareket ettir
            foreach (var dusman in dusmanlar.ToList())
            {
                dusman.HareketEt();

                if (dusman.BittiMi()) // Yolun sonuna ulaştıysa
                {
                    can--;
                    dusmanlar.Remove(dusman);
                }
            }
            if (can <= 0)
            {
                gameTimer.Stop();
                MessageBox.Show("Kaybettin :c");
                return;
            }

            // 3. Kulelerin saldırılarını kontrol et
            foreach (var kule in kuleler)
            {
                foreach (var dusman in dusmanlar)
                {
                    double dx = (kule.Konum.X + 20) - dusman.Konum.X;
                    double dy = (kule.Konum.Y + 20) - dusman.Konum.Y;
                    double mesafe = Math.Sqrt(dx * dx + dy * dy);

                    if (mesafe <= kule.Menzil)
                    {
                        // cooldown kontrolü inside Saldir (veya burada yapabilirsin)
                        kule.Saldir(dusman, projectiles);
                    }
                }
            }
            // 4. Mermileri hareket ettir
            foreach (var p in projectiles.ToList())
            {
                p.HareketEt();
                if (p.Patladı)
                {
                    projectiles.Remove(p);
                }
            }

            // 5. Ölen düşmanları sil ve ödül ekle
            foreach (var dusman in dusmanlar.Where(d => d.OlduMu()).ToList())
            {
                altin += dusman.Odul;
                dusmanlar.Remove(dusman);
            }

            // 6. Dalga kontrolü
            if (dusmanlar.Count == 0 && spawnQueue.Count == 0) // tüm düşmanlar öldüyse
            {
                dalgaSayisi++;
                if (dalgaSayisi <= maxDalga)
                {
                    BaslatYeniDalga(dalgaSayisi);
                }
                else if (!oyunKazandi)
                {
                    oyunKazandi = true;
                    gameTimer.Stop();
                    MessageBox.Show("Tüm dalgalar bitti! Oyun kazandınız");
                }
            }

            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            // Yeni yol oluştur
            var yeniYol = GetYol();

            // Her düşmana yeni yolu ver, target index korunur
            foreach (var d in dusmanlar)
            {
                int index = d.currentTargetIndex;

                d.yol = yeniYol;

                // index taşmışsa düzelt
                if (index >= yeniYol.Count)
                    index = yeniYol.Count - 1;

                d.currentTargetIndex = index;

                // Düşmanı bulunduğu segmentin başlangıç noktasına koy
                d.Konum = yeniYol[index];
            }

            // Spawn sırasında da yol güncel olsun
            this.yol = yeniYol;

            Invalidate();
        }

        private void BaslatYeniDalga(int wave)
        {
            var yol = GetYol();
            switch (wave)
            {
                case 1:
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    break;
                case 2:
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    break;
                case 3:
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    break;
                case 4:
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    break;
                case 5:
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    break;
                default:
                    break;
            }
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;

            // --- GRID ÇİZİMİ ---
            for (int x = 0; x < this.ClientSize.Width; x += hucreBoyutu)
                g.DrawLine(Pens.LightGray, x, 0, x, this.ClientSize.Height);

            for (int y = 0; y < this.ClientSize.Height; y += hucreBoyutu)
                g.DrawLine(Pens.LightGray, 0, y, this.ClientSize.Width, y);

            // Yol çizimi
            var yol = GetYol();

            for (int i = 0; i < yol.Count - 1; i++)
            {
                g.DrawLine(Pens.Brown, yol[i], yol[i + 1]); // kırmızı çizgi ile yol
            }

            foreach (var kule in kuleler)
            {
                Brush b = Brushes.Blue; // Varsayılan okçu kulesi mavi
                if (kule is TopcuKulesi)
                    b = Brushes.Green;
                else if (kule is BuyucuKulesi)
                    b = Brushes.Purple;

                g.FillEllipse(b, new Rectangle(kule.Konum.X, kule.Konum.Y, 40, 40));
                g.DrawEllipse(Pens.Gray,
                kule.Konum.X + 20 - kule.Menzil,
                kule.Konum.Y + 20 - kule.Menzil,
                kule.Menzil * 2,
                kule.Menzil * 2);
            }
            // Düşman çizimi + can barı
            foreach (var d in dusmanlar)
            {
                g.FillEllipse(Brushes.Red, d.Konum.X - 10, d.Konum.Y - 10, 20, 20);

                // can barı boyutları
                int barWidth = 30;
                int barHeight = 5;
                int barX = d.Konum.X - barWidth / 2;
                int barY = d.Konum.Y - 20;
                // Can yüzdesi
                double ratio = (double)d.can / d.maxCan;
                int filledWidth = (int)(barWidth * ratio);
                // arkaplan doluluk ve çerçevesi
                g.FillRectangle(Brushes.Red, barX, barY, barWidth, barHeight);
                g.FillRectangle(Brushes.Green, barX, barY, filledWidth, barHeight);
                g.DrawRectangle(Pens.Black, barX, barY, barWidth, barHeight);
            }
            // Mermi çizimleri
            foreach (var p in projectiles)
            {
                
                if (p.Tur == "Okcu")
                {
                    Point start = new Point(p.Sahip.Konum.X + 20, p.Sahip.Konum.Y + 20);
                    g.DrawLine(Pens.Black,
            p.Pozisyon.X - 5, p.Pozisyon.Y,
            p.Pozisyon.X + 5, p.Pozisyon.Y);

                }
                else if (p.Tur == "Topcu")
                    g.FillEllipse(Brushes.Gray, p.Pozisyon.X - 5, p.Pozisyon.Y - 5, 10, 10);
                else if (p.Tur == "Buyucu")
                    g.FillEllipse(Brushes.Purple, p.Pozisyon.X - 6, p.Pozisyon.Y - 6, 12, 12);
            }

            g.DrawString("Altın: " + altin, this.Font, Brushes.Black, new PointF(10, 10));
            g.DrawString("Kule Sayısı: " + kuleler.Count + "/" + maxKuleSayisi, this.Font, Brushes.Black, new PointF(10, 30));
            g.DrawString("Can: " + can, this.Font, Brushes.Black, new PointF(10, 50));
            g.DrawString("Seçili Kule: " + seciliKuleTipi, this.Font, Brushes.Black, new PointF(10, 70));

        }

        private void rbOkcu_CheckedChanged(object sender, EventArgs e)
        {
            if (rbOkcu.Checked) seciliKuleTipi = "OkcuKulesi";
        }

        private void rbTopcu_CheckedChanged(object sender, EventArgs e)
        {
            if (rbTopcu.Checked) seciliKuleTipi = "TopcuKulesi";
        }

        private void rbBuyucu_CheckedChanged(object sender, EventArgs e)
        {
            if (rbBuyucu.Checked) seciliKuleTipi = "BuyucuKulesi";
        }

        private void Okcu(object sender, MouseEventArgs e)
        {

        }

        private void Topcu(object sender, MouseEventArgs e)
        {

        }

        private void Buyucu(object sender, MouseEventArgs e)
        {

        }
    }

    public class Projectile
    {
        public Point Pozisyon { get; set; }
        public Point Hedef { get; set; }
        public int Hiz { get; set; }
        public Kule Sahip { get; set; }
        public Dusman HedefDusman { get; set; }
        public string Tur { get; set; }
        public bool Patladı { get; set; } = false;

        public Projectile(Point start, Dusman hedefDusman, string Tur, Kule Sahip)
        {
            Pozisyon = start;
            HedefDusman = hedefDusman;
            this.Hedef = HedefDusman != null ? new Point(hedefDusman.Konum.X, hedefDusman.Konum.Y) : start;
            Hiz = 30;
            this.Tur = Tur;
            this.Sahip = Sahip;
        }

        public void HareketEt()
        {
            if (HedefDusman == null || HedefDusman.OlduMu())
            {
                Patladı = true;
                return;
            }

            float dx = HedefDusman.Konum.X - Pozisyon.X;
            float dy = HedefDusman.Konum.Y - Pozisyon.Y;
            double uzaklik = Math.Sqrt(dx * dx + dy * dy);

            if (uzaklik <= 0.5)
            {
                Patladı = true;
                return;
            }
            // eğer hedefe uzaktaysa ilerle, değilse hedefi yakala ve hasar uygula
            if (uzaklik > Hiz)
            {
                double nx = Pozisyon.X + (dx / uzaklik * Hiz);
                double ny = Pozisyon.Y + (dy / uzaklik * Hiz);
                Pozisyon = new Point((int)Math.Round(nx), (int)Math.Round(ny));
            }
            else
            {
                // hedefe çarpma
                Pozisyon = Hedef;

                // Mermi hedefe ulaştığında hasar uygula (Okcu için Sahip.Hasar)
                if (Tur == "Okcu" && HedefDusman != null && Sahip != null)
                {
                    HedefDusman.can -= Sahip.Hasar;
                }
                else if (Tur == "Topcu" && HedefDusman != null)
                {
                    HedefDusman.can -= Sahip.Hasar * 2;
                }
                else if (Tur == "Buyucu" && HedefDusman != null)
                {
                    HedefDusman.can -= Sahip.Hasar;
                    if (!HedefDusman.Yavaslatildi)
                    {
                        HedefDusman.Hiz = Math.Max(1, HedefDusman.Hiz - 5);
                        HedefDusman.Yavaslatildi = true;
                    }
                }
            }
        }
    }

    public abstract class Kule
    {
        public int Hasar { get; set; }
        public int Menzil { get; set; }
        public double AtisHizi { get; set; }
        public int Fiyat { get; set; }
        public Point Konum { get; set; }
        public DateTime SonAtısZamani { get; set; }

        public Kule(int Hasar, int Menzil, double AtisHizi, int Fiyat, Point Konum)
        {
            this.Hasar = Hasar;
            this.Menzil = Menzil;
            this.AtisHizi = AtisHizi;
            this.Fiyat = Fiyat;
            this.Konum = Konum;
            this.SonAtısZamani = DateTime.MinValue;
        }
        public abstract void Saldir(Dusman hedef, List<Projectile> projectiles);

    }

    public class OkcuKulesi : Kule
    {
        public OkcuKulesi(Point konum) :
        base(50, 120, 6, 200, konum)
        { }
        public override void Saldir(Dusman hedef, List<Projectile> projectiles)
        {
            double secondsSince = (DateTime.Now - SonAtısZamani).TotalSeconds;
            if (secondsSince < (1.0 / AtisHizi)) return;

            var proje = new Projectile(
            new Point(Konum.X + 20, Konum.Y + 20),
            hedef,
            "Okcu",
            this
        );
            projectiles.Add(proje);
            SonAtısZamani = DateTime.Now;

        }
    }

    public class TopcuKulesi : Kule
    {
        public TopcuKulesi(Point konum) : base(100, 180, 5, 300, konum) { }

        public override void Saldir(Dusman hedef, List<Projectile> projectiles)
        {
            double secondsSince = (DateTime.Now - SonAtısZamani).TotalSeconds;
            if (secondsSince < (1.0 / AtisHizi)) return;

            var proje = new Projectile(
             new Point(Konum.X + 20, Konum.Y + 20),
             hedef,
             "Topcu",
             this
         );
            projectiles.Add(proje);
            SonAtısZamani = DateTime.Now;
        }
    }

    public class BuyucuKulesi : Kule
    {
        public BuyucuKulesi(Point konum) : base(70, 80, 1, 400, konum) { }

        public override void Saldir(Dusman hedef, List<Projectile> projectiles)
        {
            double secondsSince = (DateTime.Now - SonAtısZamani).TotalSeconds;
            if (secondsSince < (1.0 / AtisHizi)) return;

            var proje = new Projectile(
            new Point(Konum.X + 20, Konum.Y + 20),
            hedef,
            "Buyucu",
            this
        );
            projectiles.Add(proje);
            SonAtısZamani = DateTime.Now;
        }
    }


    public abstract class Dusman
    {
        public int can { get; set; }
        public int maxCan { get; set; }
        public int Hiz { get; set; } = 4;
        public int Odul { get; set; }
        public List<Point> yol { get; set; }
        public Point Konum { get; set; }
        public int currentTargetIndex = 0;
        public bool Yavaslatildi { get; set; } = false;

        public Dusman(List<Point> yol, int can, int Hiz, int Odul)
        {
            this.yol = yol;
            Konum = yol[0];
            this.can = can;
            this.maxCan = can;
            this.Hiz = Hiz;
            this.Odul = Odul;
        }

        public virtual void HareketEt()
        {
            if (currentTargetIndex >= yol.Count) return;

            Point hedef = yol[currentTargetIndex];
            if (Konum.X != hedef.X)
            {
                int stepX = (hedef.X > Konum.X) ? Hiz : -Hiz;

                // Aşmayı engelle: hedefi geçme, tam üzerine otur
                int yeniX = Konum.X + stepX;
                if ((stepX > 0 && yeniX > hedef.X) || (stepX < 0 && yeniX < hedef.X))
                    yeniX = hedef.X;

                Konum = new Point(yeniX, Konum.Y);
                return; // X tamamlanmadan Y'ye geçme
            }

            // X eşitse Y ekseni üzerinde hizalan
            if (Konum.Y != hedef.Y)
            {
                int stepY = (hedef.Y > Konum.Y) ? Hiz : -Hiz;

                int yeniY = Konum.Y + stepY;
                if ((stepY > 0 && yeniY > hedef.Y) || (stepY < 0 && yeniY < hedef.Y))
                    yeniY = hedef.Y;

                Konum = new Point(Konum.X, yeniY);
                return;
            }

            // Hem X hem Y hedefle eşitse: bir sonraki segmente geç
            currentTargetIndex++;
        }



        public bool BittiMi()
        {
            return currentTargetIndex >= yol.Count;
        }

        public bool OlduMu()
        {
            return can <= 0;
        }
    }

    public class Iskelet : Dusman
    {
        public Iskelet(List<Point> yol) : base(yol, can: 2000, Hiz: 10, Odul: 10) { }
    }

    public class Goblin : Dusman
    {
        public Goblin(List<Point> yol) : base(yol, can: 4000, Hiz: 15, Odul: 20) { }
    }

    public class Golem : Dusman
    {
        public Golem(List<Point> yol) : base(yol, can: 12000, Hiz: 5, Odul: 50) { }
    }
}
