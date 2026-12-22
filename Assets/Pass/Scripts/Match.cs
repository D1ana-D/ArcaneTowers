using System;
using System.Collections.Generic;

namespace ATBridge
{
    public class Army
    {
        public int energy = 5;
        public int[] deck = new int[] {0, 1, 2, 3, 4, 5};
        public int plays = 0;
        public int kills = 0;
        public int charge = 0;
    }

    public class Fighter
    {
        public int side, kind, lane, hp, maxHp;
        public double x, y, reach, speed, wait, period, flash, swing, walk, size;
        public int damage;
        public bool moving, faceLeft;
    }

    public class Effect
    {
        public string type;
        public double x, y, endX, endY, life, duration;
        public int side, damage;
        public Fighter target;
    }

    public partial class Match
    {
        public IStage g;
        public const int Warrior = 0, Archer = 1, Golem = 2, Dragon = 3;
        public const int Fire = 4, Heal = 5, Tower = 6, Keep = 7;
        public const int Ready = 0, Playing = 1, Paused = 2, Over = 3;
        public const int Hz = 30, Limit = 240 * Hz;
        public const int Radius = 125;

        public string[] titles = new string[] {"Воїн", "Лучниця", "Голем", "Дракон", "Вогонь", "Зцілення"};
        public int[] costs = new int[] {3, 3, 5, 4, 4, 3};
        public int[] health = new int[] {560, 250, 1200, 290};
        public int[] power = new int[] {86, 59, 162, 76};
        public int[] ranges = new int[] {17, 172, 20, 120};
        public int[] speeds = new int[] {81, 71, 47, 93};
        public double[] periods = new double[] {0.84, 1.05, 1.5, 1.02};
        public int ticks, state, winner, selected;
        public bool easy = true;
        public bool muted = false;
        public Army[] armies;
        public Fighter[] forts;
        public List<Fighter> troops = new List<Fighter>();
        public List<Effect> effects = new List<Effect>();
        public string reason, message;
        public int nextThink, messageUntil;
        public double mouseX, mouseY;

        public double Road(int lane) { return lane == 0 ? 267 : 645; }
        public double SpawnX(int side) { return side == 0 ? 475 : 1125; }
        public Fighter Fort(int side, int lane) { return forts[side * 3 + lane]; }
        public int Seconds() { return (int)Math.Ceiling((Limit - ticks) / 30.0); }
        public int Whole(double value) { return (int)Math.Floor(value); }

        public void Reset(bool start)
        {
            ticks = 0;
            nextThink = easy ? 125 : 76;
            state = start ? Playing : Ready;
            selected = -1;
            winner = -1;
            reason = "";
            message = "";
            messageUntil = 0;
            troops.Clear();
            effects.Clear();
            armies = new Army[] {new Army(), new Army()};
            forts = new Fighter[6];
            for (int k = 0; k < 6; k++)
            {
                Fighter f = new Fighter();
                f.side = k < 3 ? 0 : 1;
                f.lane = k % 3;
                bool main = f.lane == 2;
                f.kind = main ? Keep : Tower;
                f.x = main ? 159 : 353;
                if (f.side == 1) f.x = 1600 - f.x;
                f.y = main ? 452 : Road(f.lane);
                f.hp = main ? 3000 : 1500;
                f.maxHp = f.hp;
                f.size = main ? 90 : 41;
                f.damage = main ? 90 : 68;
                f.reach = main ? 246 : 224;
                f.period = main ? 0.89 : 1.03;
                forts[k] = f;
            }
        }

        public int Total(int side)
        {
            return Fort(side, 0).hp + Fort(side, 1).hp + Fort(side, 2).hp;
        }

        public int Score(int side)
        {
            return (Fort(1 - side, 0).hp == 0 ? 1 : 0) + (Fort(1 - side, 1).hp == 0 ? 1 : 0);
        }

        public void Finish(int side, string why)
        {
            if (state != Playing) return;
            winner = side;
            reason = why;
            state = Over;
            selected = -1;
            g.Cue(side == 0 ? "victory" : (side == 1 ? "defeat" : "draw"));
        }

        public void TimeOut()
        {
            int towers = Score(0) - Score(1);
            int hp = Total(0) - Total(1);
            if (towers != 0) Finish(towers > 0 ? 0 : 1, "Час вийшов. Вирішили знищені башти");
            else if (hp != 0) Finish(hp > 0 ? 0 : 1, "Час вийшов. Вирішив запас HP споруд");
            else Finish(-1, "Час вийшов. Башти й сумарні HP рівні");
        }

        public void Step()
        {
            if (state != Playing) return;
            ticks++;
            for (int s = 0; s < 2; s++)
            {
                Army a = armies[s];
                if (a.energy >= 10) a.charge = 0;
                else
                {
                    a.charge += ticks <= 180 * Hz ? 1 : 2;
                    if (a.charge >= 2 * Hz) { a.charge -= 2 * Hz; a.energy++; }
                }
            }
            if (ticks >= Limit) { TimeOut(); return; }
            AdvanceEffects();
            if (state != Playing) return;
            if (ticks >= nextThink) Think();
            for (int j = 0; j < forts.Length && state == Playing; j++) Act(forts[j]);
            for (int i = 0; i < troops.Count && state == Playing; i++)
                Act(troops[ticks % 2 == 0 ? i : troops.Count - 1 - i]);
            for (int i = troops.Count - 1; i >= 0; i--)
                if (troops[i].hp <= 0) troops.RemoveAt(i);
        }

        public bool PlayCard(int side, int slot, double x, double y)
        {
            if (state != Playing || slot < 0 || slot >= 4 || x < 0 || x > 1600 || y < 0 || y > 900) return false;
            Army a = armies[side];
            int card = a.deck[slot];
            if (a.energy < costs[card]) return false;
            int lane = y < 450 ? 0 : 1;
            if (card < Fire && (Math.Abs(x - SpawnX(side)) > 100 || Math.Abs(y - Road(lane)) > 95)) return false;
            a.energy -= costs[card];
            a.plays++;
            a.deck[slot] = a.deck[4];
            a.deck[4] = a.deck[5];
            a.deck[5] = card;
            if (card < Fire)
            {
                Fighter u = new Fighter();
                u.kind = card;
                u.side = side;
                u.faceLeft = side == 1;
                u.lane = lane;
                u.x = SpawnX(side);
                u.y = Road(lane) + (a.plays % 3 - 1) * 11;
                u.size = card == Golem ? 24 : 16;
                u.hp = health[card];
                u.maxHp = u.hp;
                u.reach = ranges[card];
                u.damage = power[card];
                u.speed = speeds[card];
                u.period = periods[card];
                troops.Add(u);
                Fx("spawn", u.x, u.y, side, 0.48);
                g.Cue("deploy");
            }
            else Spell(side, card, x, y);
            return true;
        }
    }
}
