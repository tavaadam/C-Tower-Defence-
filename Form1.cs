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
        // ==== SABİT OYUN DÜNYASI ====
        const int WORLD_WIDTH = 800;
        const int WORLD_HEIGHT = 500;

        // ==== Oyun İçerikleri ====
        Timer gameTimer;

        int dalgaSayisi = 0;
        int maxDalga = 5;
        int altin = 800;
        int can = 20;

        int hucreBoyutu = 40;
        int maxKuleSayisi = 3;

        bool oyunBitti = false;
        bool oyunKazandi = false;
        bool tasimaModu = false;
        bool ctrlBasili = false;

        // ==== Oyun Nesneleri ====
        List<Dusman> dusmanlar = new List<Dusman>();
        List<Kule> kuleler = new List<Kule>();
        List<Point> yol;
        List<Projectile> projectiles = new List<Projectile>();

        Queue<Dusman> spawnQueue = new Queue<Dusman>();
        int spawnDelay = 0;
        int spawnInterval = 5; // her 5 tick’te bir düşman çıkar

        Kule seciliKule = null;
        string seciliKuleTipi = "OkcuKulesi";

        Rectangle btnOkcu; Rectangle btnTopcu; Rectangle btnBuyucu;
        Rectangle kulePanel;

        // ==== Yardımcı Metotlar ====
        bool HucreBosMu(Point konum)
        {
            return !kuleler.Any(k =>
                k.Konum.X == konum.X &&
                k.Konum.Y == konum.Y
            );
        }
        double Distance(Point a, Point b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }
        private List<Point> GetYol()
        {
            int w = WORLD_WIDTH;
            int h = WORLD_HEIGHT;

            return new List<Point>
    {new Point(0, h / 5),new Point(w / 3, h / 5),new Point(w / 3, h / 2),new Point(2 * w / 3, h / 2),new Point(2 * w / 3, h / 3),new Point(w, h / 3),};
        }

        public Form1()
        {
            InitializeComponent();

            yol = GetYol();

            kulePanel = new Rectangle(0, 40, 140, this.ClientSize.Height - 40);

            this.gameTimer = new Timer();
            this.gameTimer.Interval = 150;
            this.gameTimer.Tick += GameLoop;
            this.gameTimer.Start();
            this.KeyPreview = true;
            this.KeyDown += Form1_KeyDown;
            this.KeyUp += Form1_KeyUp;

            BaslatYeniDalga(1);
        }
        void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.ControlKey)
                ctrlBasili = true;
        }

        void Form1_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.ControlKey)
                ctrlBasili = false;
        }

        void DrawKuleButon(Graphics g, string ad, int y, int fiyat, Brush renk, Font f)
        {
            Rectangle r = new Rectangle(10, y, 120, 40);

            bool secili = seciliKuleTipi.StartsWith(ad);

            g.FillRectangle(secili ? Brushes.Goldenrod : Brushes.DimGray, r);
            g.FillEllipse(renk, r.X + 5, r.Y + 5, 30, 30);
            g.DrawRectangle(Pens.Black, r);

            g.DrawString(ad, f, Brushes.White, r.X + 45, r.Y + 5);
            g.DrawString(fiyat.ToString(), f, Brushes.Gold, r.X + 45, r.Y + 20);
        }
        void CizOkcuKulesi(Graphics g, Kule kule)
        {
            int x = kule.Konum.X;
            int y = kule.Konum.Y;
            int s = 40;

            Brush govde =
                kule.Seviye == 1 ? Brushes.SteelBlue :
                kule.Seviye == 2 ? Brushes.DodgerBlue :
                Brushes.Gold;

            // Ana kare
            g.FillRectangle(govde, x, y, s, s);
            g.DrawRectangle(Pens.Black, x, y, s, s);

            // Üstte küçük ok işareti
            Point[] ok =
            {new Point(x + s/2, y + 6),new Point(x + s/2 - 6, y + 14),new Point(x + s/2 + 6, y + 14)};
            g.FillPolygon(Brushes.Black, ok);

            using (Pen p = new Pen(Color.Black, 1))
            {
                int cx = kule.Konum.X + 20;
                int cy = kule.Konum.Y + 20;

                g.DrawEllipse(
                    p,
                    cx - kule.Menzil,
                    cy - kule.Menzil,
                    kule.Menzil * 2,
                    kule.Menzil * 2
                );
            }
        }
        void CizTopcuKulesi(Graphics g, Kule kule)
        {
            int x = kule.Konum.X;
            int y = kule.Konum.Y;
            int s = 42;

            Brush govde =
                kule.Seviye == 1 ? Brushes.DimGray :
                kule.Seviye == 2 ? Brushes.Gray :
                Brushes.DarkRed;

            // Sabit yuvarlak kule
            g.FillEllipse(govde, x, y, s, s);
            g.DrawEllipse(Pens.Black, x, y, s, s);

            // Menzil
            using (Pen p = new Pen(Color.Black, 1))
            {
                int cx = x + s / 2;
                int cy = y + s / 2;
                g.DrawEllipse(p, cx - kule.Menzil, cy - kule.Menzil,
                                  kule.Menzil * 2, kule.Menzil * 2);
            }
            // Seviye 3 → patlama halkası
            if (kule is TopcuKulesi topcu && topcu.PatlamaAktif)
            {
                int r = kule.Menzil * 2;

                using (Pen glow = new Pen(Color.OrangeRed, 4))
                {
                    g.DrawEllipse(glow, x + s / 2 - r / 2, y + s / 2 - r / 2, r, r);
                }
            }
        }
        void CizBuyucuKulesi(Graphics g, Kule kule)
        {
            int x = kule.Konum.X;
            int y = kule.Konum.Y;
            int s = 40;

            Brush taban =
                kule.Seviye == 1 ? Brushes.Indigo :
                kule.Seviye == 2 ? Brushes.MediumPurple :
                Brushes.Magenta;

            // Üçgen taban
            Point[] ucgen =
            {new Point(x + s/2, y),new Point(x, y + s),new Point(x + s, y + s)};
            g.FillPolygon(taban, ucgen);
            g.DrawPolygon(Pens.Black, ucgen);

            // Enerji küresi
            int r = kule.Seviye == 3 ? 12 : 8;
            Brush enerji =
                kule.Seviye == 3 ? Brushes.Cyan : Brushes.LightBlue;

            g.FillEllipse(
                enerji, x + s / 2 - r, y + s / 2 - r, r * 2, r * 2
            );

            using (Pen p = new Pen(Color.Black, 1))
            {
                int cx = kule.Konum.X + 20;
                int cy = kule.Konum.Y + 20;

                g.DrawEllipse(
                    p,
                    cx - kule.Menzil,
                    cy - kule.Menzil,
                    kule.Menzil * 2,
                    kule.Menzil * 2
                );
            }
        }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            // ALT PANEL KULE SEÇİMİ
            if (e.Y > this.ClientSize.Height - 90)
            {
                Point p = e.Location;

                if (btnOkcu.Contains(p))
                    seciliKuleTipi = "OkcuKulesi";
                else if (btnTopcu.Contains(p))
                    seciliKuleTipi = "TopcuKulesi";
                else if (btnBuyucu.Contains(p))
                    seciliKuleTipi = "BuyucuKulesi";

                Invalidate();
                return;
            }
            if (e.Y > this.ClientSize.Height - 90)
                return;
            // PANEL TIKLAMA
            if (e.Y > 40 && e.X < 140)
            {
                if (e.Y > 80 && e.Y < 120) seciliKuleTipi = "OkcuKulesi";
                else if (e.Y > 140 && e.Y < 180) seciliKuleTipi = "TopcuKulesi";
                else if (e.Y > 200 && e.Y < 240) seciliKuleTipi = "BuyucuKulesi";
                return;
            }

            int gridX = (e.X / hucreBoyutu) * hucreBoyutu;
            int gridY = (e.Y / hucreBoyutu) * hucreBoyutu;
            Point gridKonum = new Point(gridX, gridY);

            if (gridX < 0 || gridY < 0 || gridX + hucreBoyutu > WORLD_WIDTH || gridY + hucreBoyutu > WORLD_HEIGHT)
                return;

            // CTRL + SOL TIK → UPGRADE
            if (e.Button == MouseButtons.Left && ctrlBasili)
            {
                var kule = kuleler.FirstOrDefault(k =>
                    Math.Abs((k.Konum.X + 20) - e.X) < 20 &&
                    Math.Abs((k.Konum.Y + 20) - e.Y) < 20);

                if (kule != null)
                {
                    if (kule.Seviye >= kule.MaxSeviye)
                    {
                        MessageBox.Show("Bu kule maksimum seviyede!");
                        return;
                    }
                    int bedel = kule.YukseltmeBedeli();
                    if (altin >= bedel)
                    {
                        altin -= bedel;
                        kule.Yukselt();
                    }
                    else
                        MessageBox.Show("Yetersiz altın!");
                }
                ctrlBasili = false;
                return;
            }
            // SAĞ TIK → SAT
            if (e.Button == MouseButtons.Right)
            {
                var kule = kuleler.FirstOrDefault(k =>
                    Math.Abs((k.Konum.X + 20) - e.X) < 20 &&
                    Math.Abs((k.Konum.Y + 20) - e.Y) < 20);

                if (kule != null)
                {
                    altin += kule.Fiyat / 2;
                    kuleler.Remove(kule);
                    if (seciliKule == kule)
                    {
                        seciliKule = null;
                        tasimaModu = false;
                    }
                }
                return;
            }
            // SOL TIK
            if (e.Button == MouseButtons.Left)
            {
                // TAŞIMA MODUNDAYSA -> BIRAK
                if (tasimaModu && seciliKule != null)
                {
                    if (!HucreBosMu(gridKonum) || yol.Any(p => Distance(p, gridKonum) < 30))
                        return; // geçersiz hücreye bırakma

                    seciliKule.Konum = gridKonum;
                    seciliKule = null;
                    tasimaModu = false; // taşıma modu kapansın
                    return;
                }

                // KULE SEÇ
                var tiklananKule = kuleler.FirstOrDefault(k =>
                    Math.Abs((k.Konum.X + 20) - e.X) < 20 &&
                    Math.Abs((k.Konum.Y + 20) - e.Y) < 20);

                if (tiklananKule != null)
                {
                    seciliKule = tiklananKule;
                    tasimaModu = true;
                    Invalidate();
                    return;
                }

                // YENİ KULE EKLE
                if (kuleler.Count < maxKuleSayisi)
                {
                    if (!HucreBosMu(gridKonum))
                        return;
                    if (yol.Any(p => Distance(p, gridKonum) < 30))
                        return;
                    if (seciliKuleTipi == "OkcuKulesi" && altin >= 200)
                    {
                        kuleler.Add(new OkcuKulesi(gridKonum));
                        altin -= 200;
                    }
                    else if (seciliKuleTipi == "TopcuKulesi" && altin >= 300)
                    {
                        kuleler.Add(new TopcuKulesi(gridKonum));
                        altin -= 300;
                    }
                    else if (seciliKuleTipi == "BuyucuKulesi" && altin >= 400)
                    {
                        kuleler.Add(new BuyucuKulesi(gridKonum));
                        altin -= 400;
                    }
                }
            }
        }

        // ==== Oyun Döngüsü ====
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
                Dusman enYakin = null;
                double minMesafe = double.MaxValue;

                Point kuleMerkez = new Point(
                    kule.Konum.X + 20,
                    kule.Konum.Y + 20
                );

                foreach (var dusman in dusmanlar)
                {
                    if (dusman.can <= 0) continue;

                    double dx = kuleMerkez.X - dusman.Konum.X;
                    double dy = kuleMerkez.Y - dusman.Konum.Y;
                    double mesafe = Math.Sqrt(dx * dx + dy * dy);

                    if (mesafe <= kule.Menzil && mesafe < minMesafe)
                    {
                        minMesafe = mesafe;
                        enYakin = dusman;
                    }
                }

                kule.SonHedef = enYakin;

                //  sadece seçilen hedefe saldır
                if (enYakin != null)
                {
                    kule.Saldir(enYakin, projectiles, dusmanlar);
                }
            }
            // 4. Mermileri hareket ettir
            foreach (var p in projectiles.ToList())
            {
                p.HareketEt();

                if (p.Carpti)
                {
                    p.Patladı = true;
                    p.Carpti = false;
                }
                else if (p.Patladı)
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
            if (dusmanlar.Count == 0 && spawnQueue.Count == 0)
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
            Invalidate();
        }
        private void BaslatYeniDalga(int wave)
        {
            switch (wave)
            {
                case 1:
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    break;
                case 2:
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    break;
                case 3:
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Iskelet(yol));

                    break;
                case 4:
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Goblin(yol));
                    break;
                case 5:
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    spawnQueue.Enqueue(new Golem(yol));
                    break;
                default:
                    break;
            }
        }

        void DrawAltKuleButon(Graphics g, string ad, int x, int y, int fiyat, Brush renk, Font f)
        {
            Rectangle r = new Rectangle(x, y, 130, 40);
            bool secili = seciliKuleTipi.StartsWith(ad);

            g.FillRectangle(secili ? Brushes.Goldenrod : Brushes.DimGray, r);
            g.FillEllipse(renk, r.X + 5, r.Y + 5, 30, 30);
            g.DrawRectangle(Pens.Black, r);

            g.DrawString(ad, f, Brushes.White, r.X + 45, r.Y + 3);
            g.DrawString(fiyat.ToString(), f, Brushes.Gold, r.X + 45, r.Y + 20);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;

            // ================= ARKAPLAN =================
            g.Clear(Color.ForestGreen);

            // ================= ÜST BAR =================
            Rectangle hudRect = new Rectangle(0, 0, ClientSize.Width, 40);
            g.FillRectangle(new SolidBrush(Color.FromArgb(180, 20, 20, 20)), hudRect);
            g.DrawLine(new Pen(Color.Gold, 2), 0, 40, ClientSize.Width, 40);

            Font hudFont = new Font("Segoe UI", 10, FontStyle.Bold);

            string hudText =
                $"Altın {altin}     Kule Sayısı {kuleler.Count}/{maxKuleSayisi}     Can  {can}     Dalga Sayısı {dalgaSayisi}/{maxDalga}";

            SizeF hudSize = g.MeasureString(hudText, hudFont);
            float hudX = ClientSize.Width / 2f - hudSize.Width / 2f;

            g.DrawString(hudText, hudFont, Brushes.White, hudX, 10);

            // ================= ALT KULE PANELİ =================
            int altPanelYukseklik = 90;
            Rectangle altPanel = new Rectangle(
                0,
                this.ClientSize.Height - altPanelYukseklik,
                this.ClientSize.Width,
                altPanelYukseklik
            );
            // arka plan
            g.FillRectangle(
                new SolidBrush(Color.FromArgb(220, 25, 25, 25)),
                altPanel
            );
            // üst çizgi
            g.DrawLine(
                new Pen(Color.Gold, 2),
                0,
                altPanel.Top,
                this.ClientSize.Width,
                altPanel.Top
            );
            Font panelFont = new Font("Segoe UI", 9, FontStyle.Bold);

            int butonGenislik = 140;
            int butonYukseklik = 40;
            int bosluk = 20;

            int toplamGenislik = 3 * butonGenislik + 2 * bosluk;
            int baslangicX = (this.ClientSize.Width - toplamGenislik) / 2;
            int butonY = this.ClientSize.Height - 90 + 25;

            btnOkcu = new Rectangle(baslangicX, butonY, butonGenislik, butonYukseklik);
            btnTopcu = new Rectangle(baslangicX + butonGenislik + bosluk, butonY, butonGenislik, butonYukseklik);
            btnBuyucu = new Rectangle(baslangicX + 2 * (butonGenislik + bosluk), butonY, butonGenislik, butonYukseklik);

            DrawAltKuleButon(g, "Okcu", baslangicX, butonY, 200, Brushes.SteelBlue, panelFont);
            DrawAltKuleButon(g, "Topcu", baslangicX + butonGenislik + bosluk, butonY, 300, Brushes.DarkGreen, panelFont);
            DrawAltKuleButon(g, "Buyucu", baslangicX + 2 * (butonGenislik + bosluk), butonY, 400, Brushes.MediumPurple, panelFont);

            // ================= GRID (HAFİF) =================
            using (Pen gridPen = new Pen(Color.FromArgb(30, Color.Black)))
            {
                for (int x = 0; x < WORLD_WIDTH; x += hucreBoyutu)
                    g.DrawLine(gridPen, x, 0, x, ClientSize.Height);

                for (int y = 0; y < ClientSize.Height; y += hucreBoyutu)
                    g.DrawLine(gridPen, 0, y, ClientSize.Width, y);
            }

            // ================= YOL =================
            using (Pen kenar = new Pen(Color.FromArgb(160, 60, 40), 48))
            {
                kenar.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                kenar.EndCap = System.Drawing.Drawing2D.LineCap.Round;

                for (int i = 0; i < yol.Count - 1; i++)
                    g.DrawLine(kenar, yol[i], yol[i + 1]);
            }

            using (Pen yolPen = new Pen(Color.SaddleBrown, 40))
            {
                yolPen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                yolPen.EndCap = System.Drawing.Drawing2D.LineCap.Round;

                for (int i = 0; i < yol.Count - 1; i++)
                    g.DrawLine(yolPen, yol[i], yol[i + 1]);
            }

            // ================= KULELER =================
            foreach (var kule in kuleler)
            {
                if (kule is OkcuKulesi)
                    CizOkcuKulesi(g, kule);
                else if (kule is TopcuKulesi)
                    CizTopcuKulesi(g, kule);
                else if (kule is BuyucuKulesi)
                    CizBuyucuKulesi(g, kule);

                if (kule == seciliKule)
                {
                    int cx = kule.Konum.X + 20;
                    int cy = kule.Konum.Y + 20;
                    int r = kule.Menzil;

                    Color menzilRenk =
                        kule is OkcuKulesi ? Color.FromArgb(80, 70, 130, 255) :
                        kule is TopcuKulesi ? Color.FromArgb(80, 255, 120, 0) :
                        Color.FromArgb(80, 170, 80, 255);

                    using (Pen p = new Pen(Color.FromArgb(120, menzilRenk), 3))
                    {
                        p.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
                        g.DrawEllipse(p, cx - r, cy - r, r * 2, r * 2);
                    }
                    g.DrawRectangle(
                        new Pen(Color.Gold, 3),
                        kule.Konum.X - 2,
                        kule.Konum.Y - 2,
                        44,
                        44
                    );
                }

                g.DrawString(
                    "Lv." + kule.Seviye, this.Font, Brushes.White, kule.Konum.X + 6, kule.Konum.Y + 10
                );
            }
            // ================= DÜŞMANLAR =================
            foreach (var d in dusmanlar)
            {
                Brush govde = Brushes.Red;
                int size = 20;
                string isim = "Dusman";

                // === TÜR AYRIMI ===
                if (d.tur == "Goblin")
                {
                    govde = Brushes.LimeGreen;
                    size = 20;
                    isim = "Goblin";
                }
                else if (d.tur == "Iskelet")
                {
                    govde = Brushes.Gainsboro;
                    size = 18;
                    isim = "Iskelet";
                }
                else if (d.tur == "Golem")
                {
                    govde = Brushes.DimGray;
                    size = 30;
                    isim = "Golem";
                }

                int x = (int)d.Konum.X;
                int y = (int)d.Konum.Y;

                // === ŞEKİL ÇİZİMİ ===
                if (d.tur == "Iskelet")
                {
                    Point[] diamond =
                    {new Point(x, y - size / 2), new Point(x + size / 2, y), new Point(x, y + size / 2),new Point(x - size / 2, y)};
                    g.FillPolygon(govde, diamond);
                    g.DrawPolygon(Pens.Black, diamond);
                }
                else
                {
                    g.FillEllipse(
                        govde,
                        x - size / 2,
                        y - size / 2,
                        size,
                        size
                    );
                    g.DrawEllipse(Pens.Black,
                        x - size / 2,
                        y - size / 2,
                        size,
                        size);
                }

                // === İSİM ===
                Font nameFont = new Font("Segoe UI", 7, FontStyle.Bold);
                SizeF textSize = g.MeasureString(isim, nameFont);

                g.DrawString(
                    isim,
                    nameFont,
                    Brushes.White,
                    x - textSize.Width / 2,
                    y + size / 2 + 2
                );

                // === CAN BAR ===
                int barWidth = size + 10;
                int barHeight = 5;
                int barX = x - barWidth / 2;
                int barY = y - size / 2 - 8;

                double oran = (double)d.can / d.maxCan;
                int dolu = (int)(barWidth * oran);

                g.FillRectangle(Brushes.DarkRed, barX, barY, barWidth, barHeight);
                g.FillRectangle(Brushes.LimeGreen, barX, barY, dolu, barHeight);
                g.DrawRectangle(Pens.Black, barX, barY, barWidth, barHeight);
            }

            // ================= MERMİLER =================
            foreach (var p in projectiles)
            {
                if (p.Tur == "Okcu")
                {
                    Point hedef = p.HedefDusman.Konum;
                    float dx = hedef.X - p.Pozisyon.X;
                    float dy = hedef.Y - p.Pozisyon.Y;
                    double len = Math.Sqrt(dx * dx + dy * dy);
                    if (len == 0) len = 1;

                    dx /= (float)len;
                    dy /= (float)len;

                    Point uc = new Point(
                        p.Pozisyon.X + (int)(dx * 12),
                        p.Pozisyon.Y + (int)(dy * 12));

                    g.DrawLine(Pens.Black, p.Pozisyon, uc);
                }
                else if (p.Tur == "Topcu" && !p.PatlamaOlustu)
                {
                    g.FillEllipse(Brushes.DarkGray,
                        p.Pozisyon.X - 6, p.Pozisyon.Y - 6, 12, 12);
                }
                else if (p.Tur == "Topcu" && p.PatlamaOlustu)
                {
                    using (Pen patlama = new Pen(Color.OrangeRed, 3))
                    {
                        patlama.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
                        g.DrawEllipse(patlama,
                            p.Pozisyon.X - p.PatlamaYaricapi,
                            p.Pozisyon.Y - p.PatlamaYaricapi,
                            p.PatlamaYaricapi * 2,
                            p.PatlamaYaricapi * 2);
                    }
                }
                else if (p.Tur == "Buyucu")
                {
                    using (Pen enerji = new Pen(Color.Cyan, 2))
                    {
                        enerji.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                        enerji.EndCap = System.Drawing.Drawing2D.LineCap.Round;

                        Random r = new Random(p.Pozisyon.X + p.Pozisyon.Y);
                        Point mid = new Point(
                            (p.Pozisyon.X + p.HedefDusman.Konum.X) / 2 + r.Next(-5, 6),
                            (p.Pozisyon.Y + p.HedefDusman.Konum.Y) / 2 + r.Next(-5, 6));

                        g.DrawLine(enerji, p.Pozisyon, mid);
                        g.DrawLine(enerji, mid, p.HedefDusman.Konum);
                    }
                }
            }
        }
    }
    public interface ISaldirabilir
    {
        void Saldir(Dusman hedef, List<Projectile> projectiles, List<Dusman> dusmanlar);
    }
    public interface IYukseltilebilir
    {
        void Yukselt();
        int YukseltmeBedeli();
    }
    public class Projectile
    {
        public Point Baslangic { get; set; }
        public Point Pozisyon { get; set; }
        public Point Hedef { get; set; }
        public int Hiz { get; set; }
        public Kule Sahip { get; set; }
        public Dusman HedefDusman { get; set; }
        public string Tur { get; set; }
        public bool Patladı { get; set; } = false;
        public int PatlamaYaricapi { get; set; } = 0;
        public bool PatlamaOlustu { get; set; } = false;
        public int ZincirSayisi { get; set; } = 0;
        public List<Dusman> TumDusmanlar { get; set; }
        public bool Carpti { get; set; } = false;

        public Projectile(Point start, Dusman hedefDusman, string Tur, Kule Sahip, List<Dusman> dusmanlar)
        {
            Baslangic = start;
            Pozisyon = start;
            HedefDusman = hedefDusman;
            this.Hedef = HedefDusman != null ? new Point(hedefDusman.Konum.X, hedefDusman.Konum.Y) : start;
            Hiz = 30;
            this.Tur = Tur;
            this.Sahip = Sahip;
            TumDusmanlar = dusmanlar;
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

            // ÇARPMA ANI
            if (uzaklik < Hiz)
            {
                // menzil dışındaysa hasar verme
                double dx0 = HedefDusman.Konum.X - Baslangic.X;
                double dy0 = HedefDusman.Konum.Y - Baslangic.Y;
                double totalDistance = Math.Sqrt(dx0 * dx0 + dy0 * dy0);

                if (totalDistance > Sahip.Menzil)
                {
                    Patladı = true;
                    return;
                }

                Pozisyon = HedefDusman.Konum;
                Carpti = true;

                // HASAR
                if (Tur == "Okcu")
                {
                    HedefDusman.can -= Sahip.Hasar;
                }
                else if (Tur == "Topcu")
                {
                    if (PatlamaYaricapi > 0)
                    {
                        PatlamaOlustu = true;

                        foreach (var d in TumDusmanlar)
                        {
                            double dx2 = d.Konum.X - Pozisyon.X;
                            double dy2 = d.Konum.Y - Pozisyon.Y;
                            if (Math.Sqrt(dx2 * dx2 + dy2 * dy2) <= PatlamaYaricapi)
                                d.can -= Sahip.Hasar;
                        }
                    }
                    else
                    {
                        HedefDusman.can -= Sahip.Hasar * 2;
                    }
                }
                else if (Tur == "Buyucu")
                {
                    HedefDusman.can -= Sahip.Hasar;

                    Dusman onceki = HedefDusman;
                    int zincir = ZincirSayisi;

                    foreach (var d in TumDusmanlar)
                    {
                        if (zincir <= 0) break;
                        if (d == onceki || d.OlduMu()) continue;

                        double dx2 = d.Konum.X - onceki.Konum.X;
                        double dy2 = d.Konum.Y - onceki.Konum.Y;
                        if (Math.Sqrt(dx2 * dx2 + dy2 * dy2) < 80)
                        {
                            d.can -= Sahip.Hasar / 2;
                            onceki = d;
                            zincir--;
                        }
                    }
                }
                return;
            }

            // HAREKET
            float nx = (float)(dx / uzaklik);
            float ny = (float)(dy / uzaklik);

            Pozisyon = new Point(
                Pozisyon.X + (int)(nx * Hiz),
                Pozisyon.Y + (int)(ny * Hiz)
            );
        }
    }
    public abstract class Kule : ISaldirabilir, IYukseltilebilir
    {
        public int Hasar { get; set; }
        public int Menzil { get; set; }
        public double AtisHizi { get; set; }
        public int Fiyat { get; set; }
        public Point Konum { get; set; }
        public DateTime SonAtısZamani { get; set; }
        public int Seviye { get; set; } = 1;
        public int MaxSeviye { get; set; } = 3;
        public Dusman SonHedef { get; set; }

        public Kule(int Hasar, int Menzil, double AtisHizi, int Fiyat, Point Konum)
        {
            this.Hasar = Hasar;
            this.Menzil = Menzil;
            this.AtisHizi = AtisHizi;
            this.Fiyat = Fiyat;
            this.Konum = Konum;
            this.SonAtısZamani = DateTime.MinValue;
        }
        public abstract void Saldir(Dusman hedef, List<Projectile> projectiles, List<Dusman> dusmanlar);

        public virtual int YukseltmeBedeli()
        {
            if (Seviye >= MaxSeviye) return -1;
            return Fiyat / 2 * Seviye;
        }

        public virtual void Yukselt()
        {
            if (Seviye >= MaxSeviye) return;

            Seviye++;

            Hasar += 20;
            Menzil += 10;

            if (Seviye == 3)
                AtisHizi += 3;   // SEVİYE 3 OK YAĞMURU
            else
                AtisHizi += 0.5;
        }
    }

    public class OkcuKulesi : Kule
    {
        public OkcuKulesi(Point konum) : base(12, 120, 7, 200, konum) { }
        public override void Saldir(Dusman hedef, List<Projectile> projectiles, List<Dusman> dusmanlar)
        {
            double secondsSince = (DateTime.Now - SonAtısZamani).TotalSeconds;
            if (secondsSince < (1.0 / AtisHizi)) return;

            SonHedef = hedef;

            var proje = new Projectile(
            new Point(Konum.X + 20, Konum.Y + 20),
            hedef,
            "Okcu",
            this,
            dusmanlar
        );
            projectiles.Add(proje);
            SonAtısZamani = DateTime.Now;
        }
    }

    public class TopcuKulesi : Kule
    {
        public TopcuKulesi(Point konum) : base(20, 180, 2, 300, konum) { }
        public DateTime SonPatlamaZamani { get; private set; }
        public bool PatlamaAktif =>
            (DateTime.Now - SonPatlamaZamani).TotalMilliseconds < 200;
        public override void Saldir(Dusman hedef, List<Projectile> projectiles, List<Dusman> dusmanlar)
        {
            double secondsSince = (DateTime.Now - SonAtısZamani).TotalSeconds;
            if (secondsSince < (1.0 / AtisHizi)) return;

            Point merkez = new Point(Konum.X + 20, Konum.Y + 20);

            foreach (var d in dusmanlar)
            {
                if (d.OlduMu()) continue;

                double dx = d.Konum.X - merkez.X;
                double dy = d.Konum.Y - merkez.Y;

                if (Math.Sqrt(dx * dx + dy * dy) <= Menzil)
                {
                    d.can -= Hasar;
                }
            }
            var proje = new Projectile(merkez, hedef, "Topcu", this, dusmanlar);

            // Seviye 3 → büyük patlama
            proje.PatlamaYaricapi = (Seviye == 3) ? 60 : 0;

            projectiles.Add(proje);

            SonPatlamaZamani = DateTime.Now;
            SonAtısZamani = DateTime.Now;
        }
    }
    public class BuyucuKulesi : Kule
    {
        public BuyucuKulesi(Point konum) : base(10, 80, 1, 400, konum) { }

        public override void Saldir(Dusman hedef, List<Projectile> projectiles, List<Dusman> dusmanlar)
        {
            double secondsSince = (DateTime.Now - SonAtısZamani).TotalSeconds;
            if (secondsSince < (1.0 / AtisHizi)) return;

            List<Dusman> zincir = new List<Dusman>();
            zincir.Add(hedef);

            Dusman onceki = hedef;

            for (int i = 0; i < 4; i++) // toplam 5 düşman
            {
                Dusman enYakin = null;
                double min = double.MaxValue;

                foreach (var d in dusmanlar)
                {
                    if (d.OlduMu() || zincir.Contains(d)) continue;

                    double dx = d.Konum.X - onceki.Konum.X;
                    double dy = d.Konum.Y - onceki.Konum.Y;
                    double mesafe = Math.Sqrt(dx * dx + dy * dy);

                    if (mesafe < 80 && mesafe < min)
                    {
                        min = mesafe;
                        enYakin = d;
                    }
                }
                if (enYakin != null)
                {
                    zincir.Add(enYakin);
                    onceki = enYakin;
                }
                else break;
            }

            //  HASAR VER
            foreach (var d in zincir)
                d.can -= Hasar;

            var proje = new Projectile(
                new Point(Konum.X + 20, Konum.Y + 20),
                hedef,
                "Buyucu",
                this,
                dusmanlar
            );
            proje.ZincirSayisi = zincir.Count - 1;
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
        public string tur;

        public Dusman(List<Point> yol, int can, int Hiz, int Odul, string tur)
        {
            this.yol = yol;
            Konum = yol[0];
            this.can = can;
            this.maxCan = can;
            this.Hiz = Hiz;
            this.Odul = Odul;
            this.tur = tur;
        }

        public virtual void HareketEt()
        {
            if (currentTargetIndex >= yol.Count) return;

            Point hedef = yol[currentTargetIndex];
            if (Konum.X != hedef.X)
            {
                int stepX = (hedef.X > Konum.X) ? Hiz : -Hiz;

                int yeniX = Konum.X + stepX;
                if ((stepX > 0 && yeniX > hedef.X) || (stepX < 0 && yeniX < hedef.X))
                    yeniX = hedef.X;

                Konum = new Point(yeniX, Konum.Y);
                return;
            }

            if (Konum.Y != hedef.Y)
            {
                int stepY = (hedef.Y > Konum.Y) ? Hiz : -Hiz;

                int yeniY = Konum.Y + stepY;
                if ((stepY > 0 && yeniY > hedef.Y) || (stepY < 0 && yeniY < hedef.Y))
                    yeniY = hedef.Y;

                Konum = new Point(Konum.X, yeniY);
                return;
            }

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
        public Iskelet(List<Point> yol) : base(yol, can: 2500, Hiz: 10, Odul: 25, "Iskelet") { }
    }

    public class Goblin : Dusman
    {
        public Goblin(List<Point> yol) : base(yol, can: 6000, Hiz: 15, Odul: 45, "Goblin") { }
    }

    public class Golem : Dusman
    {
        public Golem(List<Point> yol) : base(yol, can: 20000, Hiz: 8, Odul: 75, "Golem") { }
    }
}
