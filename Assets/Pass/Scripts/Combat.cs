using System;

namespace ATBridge
{
    public partial class Match
    {
        public double Distance(double x, double y, double tx, double ty)
        {
            double dx = x - tx;
            double dy = y - ty;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        public bool Allowed(Fighter unit, Fighter enemy)
        {
            if (enemy.hp <= 0 || enemy.side == unit.side) return false;
            if (unit.kind == Golem) return enemy.kind >= Tower;
            if (unit.kind == Warrior) return enemy.kind != Dragon;
            return true;
        }

        public double Gap(Fighter u, Fighter v)
        {
            return Distance(u.x, u.y, v.x, v.y) - v.size;
        }

        public Fighter Nearest(Fighter u)
        {
            bool fixedPoint = u.kind >= Tower;
            double best = fixedPoint ? u.reach : Math.Max(u.reach, 211);
            Fighter result = null;
            int count = troops.Count + (fixedPoint ? 0 : forts.Length);
            for (int i = 0; i < count; i++)
            {
                Fighter v = i < troops.Count ? troops[i] : forts[i - troops.Count];
                if (!Allowed(u, v)) continue;
                double d = Gap(u, v);
                if (d <= best) { best = d; result = v; }
            }
            return result;
        }

        public void Walk(Fighter u, double x, double y)
        {
            double distance = Distance(u.x, u.y, x, y);
            if (distance < 0.1) return;
            double ratio = Math.Min(1.0, u.speed / (Hz * distance));
            if (Math.Abs(x - u.x) > 1) u.faceLeft = x < u.x;
            u.x += (x - u.x) * ratio;
            u.y += (y - u.y) * ratio;
            double limit = 14 + Math.Max(0, Math.Abs(u.x - 800) - 116);
            u.y = Math.Max(Road(u.lane) - limit, Math.Min(Road(u.lane) + limit, u.y));
            u.moving = true;
            u.walk += 1.0 / Hz;
        }

        public void FollowRoad(Fighter u)
        {
            int enemy = 1 - u.side;
            Fighter goal = Fort(enemy, u.lane);
            if (goal.hp == 0) goal = Fort(enemy, 2);
            double crossing = u.side == 0 ? 1030 : 570;
            if ((u.side == 0 && u.x < crossing) || (u.side == 1 && u.x > crossing))
            {
                double offset = u.kind == Archer ? -10 : (u.kind == Dragon ? 10 : 0);
                Walk(u, crossing, Road(u.lane) + offset);
            }
            else Walk(u, goal.x, goal.y);
        }

        public void Act(Fighter u)
        {
            if (u.hp <= 0) return;
            u.flash -= 1.0 / Hz;
            u.swing -= 1.0 / Hz;
            u.wait -= 1.0 / Hz;
            u.moving = false;
            Fighter v = Nearest(u);
            if (v == null)
            {
                if (u.kind < Tower) FollowRoad(u);
                return;
            }
            if (Gap(u, v) > u.reach)
            {
                if (u.kind < Tower) Walk(u, v.x, v.y);
                return;
            }
            if (Math.Abs(v.x - u.x) > 1) u.faceLeft = v.x < u.x;
            if (u.wait > 0) return;
            u.wait = u.period;
            u.swing = 0.29;
            if (u.reach < 60)
            {
                g.Cue("strike");
                Hurt(v, u.damage);
            }
            else
            {
                Effect e = Fx(u.kind == Dragon ? "ember" : "bolt", u.x, u.y - (u.kind >= Tower ? 58 : 26), u.side, 0.24);
                e.target = v;
                e.endX = v.x;
                e.endY = v.y - 14;
                e.damage = u.damage;
                g.Cue("arrow");
            }
        }

        public void Hurt(Fighter victim, int amount)
        {
            if (victim.hp <= 0 || state != Playing) return;
            victim.hp = Math.Max(0, victim.hp - amount);
            victim.flash = 0.13;
            Fx("spark", victim.x, victim.y - 17, victim.side, 0.22);
            if (victim.hp != 0) return;
            if (victim.kind >= Tower)
            {
                Fx("ruins", victim.x, victim.y - 38, victim.side, 0.83);
                g.Cue("collapse");
                if (victim.kind == Keep) Finish(1 - victim.side, "Головну фортецю зруйновано");
            }
            else
            {
                armies[1 - victim.side].kills++;
                Fx("dust", victim.x, victim.y, victim.side, 0.38);
            }
        }

        public void Spell(int side, int card, double x, double y)
        {
            bool fire = card == Fire;
            Fx(fire ? "flame" : "bloom", x, y, side, 0.72);
            g.Cue(fire ? "blast" : "cure");
            foreach (Fighter u in troops)
            {
                if (u.hp <= 0 || Distance(x, y, u.x, u.y) > Radius) continue;
                if (fire && u.side != side) Hurt(u, 270);
                if (!fire && u.side == side) u.hp = Math.Min(u.maxHp, u.hp + 320);
            }
            if (fire)
                foreach (Fighter b in forts)
                    if (b.side != side && Distance(x, y, b.x, b.y) <= Radius) Hurt(b, 115);
        }

        public Effect Fx(string type, double x, double y, int side, double life)
        {
            Effect e = new Effect();
            e.type = type;
            e.x = x;
            e.y = y;
            e.side = side;
            e.duration = life;
            e.life = life;
            effects.Add(e);
            return e;
        }

        public void AdvanceEffects()
        {
            for (int i = effects.Count - 1; i >= 0 && state == Playing; i--)
            {
                Effect e = effects[i];
                e.life -= 1.0 / Hz;
                if (e.target != null)
                {
                    e.endX = e.target.x;
                    e.endY = e.target.y - 14;
                }
                if (e.life > 0) continue;
                effects.RemoveAt(i);
                if (e.target != null) Hurt(e.target, e.damage);
            }
        }
    }
}
