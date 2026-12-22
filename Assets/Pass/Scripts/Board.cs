using System;

namespace ATBridge
{
    public partial class Match
    {
        public string Ink = "0d1926", Gold = "edc984", White = "fff6df", Soft = "b9ccd7";
        public string Tint(int side) { return side == 0 ? "63d5ff" : "ff7661"; }
        public string Badge(int side) { return side == 0 ? "14628c" : "972f2b"; }
        public void Bar(Fighter f, double y, double width)
        {
            bool building = f.kind >= Tower;
            double h = building ? 26 : 8;
            double x = f.x - width * 0.5;
            g.Box(x - 2, y - 2, width + 4, h + 4, Ink, 0.96, 5);
            g.Box(x, y, width, h, "310f19", 0.9, 3);
            double w = width * f.hp / f.maxHp;
            g.Box(x, y, w, h, Badge(f.side), 1, 3);
            g.Box(x, y, w, building ? 3 : h, Tint(f.side), 1, 2);
            if (building) g.Label("" + f.hp, f.x, y + 14, 18, White);
        }

        public void Building(Fighter f)
        {
            double x = f.x;
            double y = f.y;
            if (f.hp <= 0)
            {
                g.Oval(x, y, 105, 36, "231919", 0.44);
                for (int j = 0; j < 20; j++)
                    g.Box(x + Math.Sin(j * 19) * 34 - 8, y + Math.Cos(j * 9) * 13 - 11, 12 + j % 8, 9 + j % 7, j % 2 == 0 ? "686150" : "938876", 1, 3);
                return;
            }
            string faction = f.side == 0 ? "Blue" : "Red";
            if (f.kind == Keep)
            {
                g.Pic(faction + "Keep", x + (f.side == 0 ? 16 : -16), y, 361, 361, false, 1);
                Bar(f, y - 159, 157);
            }
            else
            {
                for (int i = 0; i < 5; i++) g.Oval(x + 7, y + 2, 116 - i * 8, 53 - i * 5, "291e12", 0.16);
                double h = f.lane == 0 ? 132 : 119;
                g.Pic(faction + (f.lane == 0 ? "ArcherTower" : "GateTower"), x, y + 22 - 0.5 * h, 0, h, false, 1);
                Bar(f, y - h - 12, 106);
            }
            if (f.flash > 0) g.Oval(x, y - 24, 97, 83, "ffb64e", f.flash * 2.6);
        }

        public void UnitSprite(Fighter u)
        {
            if (u.hp <= 0) return;
            bool air = u.kind == Dragon;
            double h = u.kind == Golem ? 83 : (air ? 67 : 64);
            int frame = u.swing > 0 ? 2 : (u.moving || air ? Whole(u.walk * 6 + (air ? ticks * 0.09 : 0)) % 2 : 0);
            double bob = air ? 21 + Math.Sin(ticks * 0.2) * 4 : (frame == 1 ? 2 : 0);
            double y = u.y + 14 - bob;
            int dir = u.faceLeft ? -1 : 1;
            g.Oval(u.x + 3, u.y + 6, h * 0.88, 19, "10131a", 0.39);
            g.Oval(u.x, u.y + 6, h * 0.68, 12, Tint(u.side), 0.55);
            double dx = frame == 2 ? dir * 7 : 0;
            g.Pic((u.side == 0 ? "b" : "r") + u.kind + frame, u.x + dx, y - h * 0.5, 0, h, u.faceLeft, 1);
            if (u.flash > 0) g.Oval(u.x, y - 29, 41, 44, "ffdf93", 0.38);
            Bar(u, y - h - 12, 49);
        }

        public void Particle(Effect e)
        {
            double p = 1 - e.life / e.duration;
            double a = 1 - p;
            string c = Tint(e.side);
            if (e.target != null)
            {
                for (int i = 0; i < 5; i++)
                {
                    double t = Math.Max(0, p - i * 0.036);
                    double x = e.x + (e.endX - e.x) * t;
                    double y = e.y + (e.endY - e.y) * t - Math.Sin(t * Math.PI) * 17;
                    g.Oval(x, y, 15 - i, 15 - i, e.type == "ember" ? "ff671d" : c, 0.8 - i * 0.13);
                    if (i == 0) g.Oval(x, y, 7, 7, White, 1);
                }
                return;
            }
            bool spell = e.type == "flame" || e.type == "bloom";
            bool ruins = e.type == "ruins";
            if (spell) c = e.type == "flame" ? "ff681f" : "58ffb1";
            if (e.type == "spark" || ruins) c = "ffb653";
            if (e.type == "dust") c = "d3c5ad";
            double radius = spell ? Radius : (ruins ? 94 : 42);
            g.Oval(e.x, e.y, radius * 2, radius * (spell ? 2 : 1), c, a * 0.47);
            for (int j = 0; j < (spell || ruins ? 28 : 9); j++)
            {
                double d = radius * (0.16 + 0.84 * p) * (1 - j % 4 * 0.095);
                double x = e.x + Math.Cos(j * 2.4) * d;
                double y = e.y + Math.Sin(j * 2.4) * d;
                if (ruins) y += 130 * p * p - 68 * p;
                if (e.type == "bloom")
                {
                    g.Box(x - 7, y - 2, 14, 4, "b9ffd6", a, 1);
                    g.Box(x - 2, y - 7, 4, 14, "b9ffd6", a, 1);
                }
                else if (ruins && j % 2 == 0) g.Box(x, y, 16, 13, "564b40", a, 2);
                else g.Oval(x, y, 6 + 13 * a, 6 + 13 * a, j % 3 == 0 ? White : c, a);
            }
        }

        public void Aim()
        {
            if (selected == -1 || state != Playing) return;
            int card = armies[0].deck[selected];
            if (card < Fire)
            {
                for (int i = 0; i < 2; i++)
                {
                    double x = SpawnX(0);
                    double y = Road(i);
                    bool hover = Inside(x - 100, y - 95, 200, 190);
                    g.Box(x - 100, y - 95, 200, 190, "47d5ff", hover ? 0.39 : 0.18, 26);
                    g.Oval(x, y, 102, 102, Tint(0), 0.83);
                    g.Oval(x, y, 92, 92, Ink, 0.87);
                    g.Pic("b" + card + "0", x, y, 0, 73, false, 0.92);
                    g.Box(x - 69, y + 54, 138, 31, Ink, 0.9, 10);
                    g.Label(i == 0 ? "Верхня" : "Нижня", x, y + 69, 18, White);
                }
            }
            else if (mouseY < 730 || mouseX < 240 || mouseX > 1360)
            {
                string c = card == Fire ? "ff743a" : "42ffb9";
                g.Oval(mouseX, mouseY, Radius * 2, Radius * 2, c, 0.29);
                for (int i = 0; i < 48; i++)
                    g.Oval(mouseX + Math.Cos(i * Math.PI / 24) * Radius, mouseY + Math.Sin(i * Math.PI / 24) * Radius, 7, 7, White, 0.91);
                g.Oval(mouseX, mouseY, 13, 13, White, 1);
            }
        }

        public void Draw()
        {
            g.Pic("field", 800, 450, 1600, 900, false, 1);
            foreach (Fighter b in forts) if (b.kind == Keep) Building(b);
            foreach (Fighter b in forts) if (b.kind == Tower) Building(b);
            foreach (Fighter u in troops) UnitSprite(u);
            foreach (Effect e in effects) Particle(e);
            Aim();
            Top();
            Hand();
            if (state != Playing) Dialog();
            g.Box(1460, 20, 113, 49, Ink, 0.91, 13);
            g.Label(muted ? "Тиша" : "Звук", 1516, 44, 21, muted ? Soft : White);
        }
    }
}
