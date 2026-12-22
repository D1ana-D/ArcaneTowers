using System;

namespace ATBridge
{
    public partial class Match
    {
        public string Clock()
        {
            int s = Seconds();
            return "" + Whole(s / 60.0) + ":" + (s % 60 < 10 ? "0" : "") + (s % 60);
        }

        public void Top()
        {
            g.Box(520, 19, 560, 59, Ink, 0.93, 17);
            g.Box(548, 19, 156, 4, Tint(0), 1, 2);
            g.Box(896, 19, 156, 4, Tint(1), 1, 2);
            g.Label("СИНІ", 598, 49, 21, Tint(0));
            g.Label("" + Score(0), 681, 48, 30, White);
            g.Label("" + Score(1), 919, 48, 30, White);
            g.Label("ЧЕРВОНІ", 1004, 49, 21, Tint(1));
            g.Box(723, 9, 154, 77, Gold, 1, 17);
            g.Box(725, 11, 150, 73, Ink, 1, 15);
            g.Label(Clock(), 800, 46, 39, Seconds() <= 60 ? "ffb674" : White);
            if (Seconds() <= 60)
            {
                g.Box(703, 91, 194, 35, Ink, 0.94, 11);
                g.Label("ЕНЕРГІЯ  ×2", 800, 108, 18, Gold);
            }
            if (state == Playing)
            {
                g.Box(1394, 20, 57, 49, Ink, 0.93, 13);
                g.Box(1412, 34, 7, 21, White, 1, 2);
                g.Box(1426, 34, 7, 21, White, 1, 2);
            }
        }

        public void Icon(int card, double x, double y, double size)
        {
            if (card < Fire) { g.Pic("b" + card + "0", x, y, 0, size, false, 1); return; }
            bool fire = card == Fire;
            string c = fire ? "fc5826" : "23ea9f";
            for (int i = 0; i < 10; i++)
            {
                double w = size * (1.08 - i * 0.071);
                g.Oval(x, y, w, w, c, 0.08 + i * 0.024);
            }
            if (fire)
            {
                for (int j = 0; j < 14; j++)
                {
                    double t = j / 14.0;
                    double d = (1 - t) * 0.51 * size;
                    g.Oval(x + (0.61 * t - 0.12) * size, y - (0.61 * t - 0.12) * size, d, d, j % 2 == 0 ? "ff8429" : "ffb827", 0.91);
                }
                g.Oval(x - 0.12 * size, y + 0.12 * size, 0.35 * size, 0.35 * size, "fff3ad", 1);
            }
            else
            {
                g.Box(x - size * 0.29, y - size * 0.09, size * 0.58, size * 0.18, White, 1, 3);
                g.Box(x - size * 0.09, y - size * 0.29, size * 0.18, size * 0.58, White, 1, 3);
            }
        }

        public void Hand()
        {
            Army player = armies[0];
            g.Box(253, 737, 1094, 148, "081220", 0.94, 24);
            g.Label("ЕНЕРГІЯ", 371, 769, 19, Soft);
            g.Label("" + player.energy + " / 10", 371, 809, 35, "ccafff");
            for (int j = 0; j < 10; j++)
            {
                double x = 278 + 19 * j;
                g.Box(x, 842, 15, 18, "474360", 1, 4);
                if (j < player.energy) g.Box(x, 842, 15, 18, "be8cff", 1, 4);
                else if (j == player.energy) g.Box(x, 842, 15 * player.charge / 60.0, 18, "ad85f8", 1, 4);
            }
            for (int i = 0; i < 4; i++)
            {
                int id = player.deck[i];
                bool active = selected == i;
                bool hot = Inside(SlotX(i), 731, 138, 155);
                bool can = player.energy >= costs[id];
                double x = SlotX(i);
                double y = active ? 718 : 739;
                g.Box(x, y, 138, 144, active || hot ? Gold : (can ? "6f98ad" : "485264"), 1, 14);
                g.Box(x + 3, y + 3, 132, 138, active ? "285078" : "193347", 1, 12);
                g.Oval(x + 69, y + 57, 101, 101, "86dbff", 0.11);
                Icon(id, x + 69, y + 57, 97);
                g.Box(x + 4, y + 106, 130, 34, Ink, 0.92, 9);
                g.Label(titles[id], x + 69, y + 122, 19, White);
                g.Oval(x + 20, y + 21, 31, 31, "8050c9", 1);
                g.Label("" + costs[id], x + 20, y + 20, 20, White);
                g.Label("" + (i + 1), x + 119, y + 20, 17, Soft);
                if (!can) g.Box(x, y, 138, 144, Ink, 0.49, 14);
            }
            int next = player.deck[4];
            g.Label("НАСТУПНА", 1217, 766, 18, Soft);
            Icon(next, 1217, 813, 60);
            g.Label(titles[next] + "  ·  " + costs[next], 1217, 857, 18, White);
            string hint = "";
            if (selected >= 0)
            {
                int card = player.deck[selected];
                hint = card < Fire ? "Обери синю зону на своїй дорозі" : (card == Fire ? "Вкажи ціль для вогняної кулі" : "Вкажи, де зцілити свої війська");
            }
            if (messageUntil > ticks) hint = message;
            if (hint != "")
            {
                g.Box(545, 522, 510, 46, Ink, 0.94, 14);
                g.Label(hint, 800, 545, 22, White);
            }
        }

        public void Dialog()
        {
            bool start = state == Ready;
            bool pause = state == Paused;
            g.Box(0, 0, 1600, 900, "06101a", 0.29, 0);
            g.Box(477, 209, 646, 471, "07121d", 0.26, 34);
            g.Box(480, 198, 640, 470, Gold, 1, 29);
            g.Box(483, 201, 634, 464, Ink, 1, 27);
            g.Box(512, 229, 128, 2, Gold, 0.55, 1);
            g.Box(960, 229, 128, 2, Gold, 0.55, 1);
            g.Label(start ? "БИТВА ЗА ДВА МОСТИ" : "ARCANE TOWERS", 800, 230, 19, Gold);
            string title = start ? "ARCANE TOWERS" : (pause ? "Пауза" : (winner < 0 ? "Нічия" : (winner == 0 ? "Перемога" : "Поразка")));
            g.Label(title, 800, 295, 52, White);
            if (start)
            {
                g.Label("Ти за синіх. Зруйнуй червону фортецю.", 800, 360, 23, White);
                g.Label("Вибери карту й натисни на синю зону.", 800, 398, 21, Soft);
                g.Box(602, 438, 396, 54, "20374a", 1, 13);
                g.Box(easy ? 602 : 800, 438, 198, 54, "20607d", 1, 13);
                g.Label("Легко", 701, 464, 21, easy ? White : Soft);
                g.Label("Звичайно", 899, 464, 21, easy ? Soft : White);
            }
            else if (pause)
            {
                g.Label("1–4   Вибір карти      •      Esc   Скасування", 800, 365, 22, White);
                g.Label("Пробіл   Пауза      •      M   Звук", 800, 411, 22, Soft);
                g.Label("Заклинання діють на обох берегах.", 800, 463, 20, Soft);
                g.Label("Почати спочатку", 800, 624, 21, Gold);
            }
            else
            {
                g.Label(reason, 800, 355, 23, White);
                g.Label("Знищено башт      " + Score(0) + "   /   " + Score(1), 800, 399, 21, Soft);
                g.Label("HP споруд      " + Total(0) + "   /   " + Total(1), 800, 437, 21, Soft);
                g.Label("Використано карт      " + armies[0].plays + "   /   " + armies[1].plays, 800, 475, 21, Soft);
                g.Label("Сині   /   Червоні", 800, 622, 19, Soft);
            }
            bool hot = Inside(638, 516, 324, 70);
            g.Box(638, 520, 324, 70, "976533", 1, 16);
            g.Box(638, 516, 324, 70, hot ? "ffdfa2" : Gold, 1, 16);
            g.Label(start ? "Почати бій" : (pause ? "Продовжити" : "Грати знову"), 800, 550, 28, Ink);
            if (start) g.Label("1–4   Карти       Пробіл   Пауза       M   Звук", 800, 622, 18, Soft);
        }
    }
}
