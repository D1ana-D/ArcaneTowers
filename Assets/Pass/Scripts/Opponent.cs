using System;

namespace ATBridge
{
    public partial class Match
    {
        public void Think()
        {
            Army bot = armies[1];
            nextThink = ticks + 28;
            double best = 0;
            int slot = -1;
            double x = 0;
            double y = 0;
            for (int i = 0; i < 4; i++)
            {
                int card = bot.deck[i];
                if (costs[card] > bot.energy) continue;
                if (card >= Fire)
                {
                    foreach (Fighter u in troops)
                    {
                        if (u.hp <= 0 || u.side != (card == Fire ? 0 : 1)) continue;
                        double value = SpellValue(card, u);
                        if (value > best) { best = value; slot = i; x = u.x; y = u.y; }
                    }
                    if (card == Fire)
                    {
                        for (int k = 0; k < 3; k++)
                        {
                            Fighter b = Fort(0, k);
                            if (b.hp > 0 && b.hp <= 115 && best < 90)
                            { best = 90; slot = i; x = b.x; y = b.y; }
                        }
                    }
                    continue;
                }
                for (int lane = 0; lane < 2; lane++)
                {
                    double value = LaneValue(lane, card);
                    if (value > best) { best = value; slot = i; x = SpawnX(1); y = Road(lane); }
                }
            }
            if (slot >= 0 && PlayCard(1, slot, x, y)) nextThink = ticks + (easy ? 223 : 47);
        }

        public double SpellValue(int card, Fighter center)
        {
            int count = 0;
            int benefit = 0;
            foreach (Fighter v in troops)
            {
                if (v.hp <= 0 || v.side != center.side || Distance(center.x, center.y, v.x, v.y) > Radius) continue;
                count++;
                benefit += card == Fire ? Math.Min(270, v.hp) : Math.Min(320, v.maxHp - v.hp);
            }
            if (card == Fire) return count > 1 ? 22 + benefit / 24.0 : 0;
            return benefit >= 245 ? 4 + benefit / 22.0 : 0;
        }

        public double LaneValue(int lane, int card)
        {
            double danger = 0;
            bool flying = false;
            bool cover = false;
            foreach (Fighter u in troops)
            {
                if (u.lane != lane || u.hp <= 0) continue;
                if (u.side == 0 && u.x > 777)
                {
                    danger += u.x > 950 ? 15 : 8;
                    if (u.kind == Dragon) flying = true;
                }
                if (u.side == 1 && u.kind == Golem) cover = true;
            }
            Army bot = armies[1];
            if (danger == 0 && bot.energy < 5 && bot.plays % 3 == 1) return 0;
            double value = 8 + (1500 - Fort(0, lane).hp) / 240.0;
            if (card == Golem) value += danger > 0 ? -7 : (cover ? 0 : 6);
            else value += danger;
            if (flying) value += card == Archer || card == Dragon ? 14 : -12;
            if (cover && card == Archer) value += 8;
            return value + (ticks + lane * 13 + card * 7) % 17 / 4.0;
        }
    }
}
