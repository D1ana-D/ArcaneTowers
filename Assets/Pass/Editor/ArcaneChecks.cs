using UnityEditor;
using UnityEngine;

namespace ATBridge
{
    public static class ArcaneChecks
    {
        sealed class Silent : IStage
        {
            public void Pic(string sprite, double x, double y, double w, double h, bool flip, double alpha) {}
            public void Box(double x, double y, double w, double h, string hex, double alpha, double radius) {}
            public void Oval(double x, double y, double w, double h, string hex, double alpha) {}
            public void Label(string text, double x, double y, int size, string hex) {}
            public void Cue(string key) {}
        }

        static int checks;
        static void Verify(bool ok, string name)
        {
            if (!ok) throw new System.InvalidOperationException("Arcane Towers — " + name);
            checks++;
        }

        [MenuItem("Tools/Arcane Towers/Run checks")]
        public static void Run()
        {
            checks = 0;
            Match m = new Match();
            m.g = new Silent();
            m.Reset(true);
            m.nextThink = Match.Limit + 1;
            Verify(m.Total(0) == 6000 && m.Total(1) == 6000, "HP на старті");
            Verify(m.Seconds() == 240 && m.armies[0].energy == 5 && m.armies[1].energy == 5, "старт");
            for (int i = 0; i < 59; i++) m.Step();
            Verify(m.armies[0].energy == 5, "енергія до двох секунд");
            m.Step();
            Verify(m.armies[0].energy == 6, "енергія за дві секунди");
            for (int i = 0; i < 360; i++) m.Step();
            Verify(m.armies[0].energy == 10 && m.armies[0].charge == 0, "ліміт");
            m.ticks = Match.Hz * 180;
            m.armies[0].energy = 4;
            for (int i = 0; i < Match.Hz; i++) m.Step();
            Verify(m.armies[0].energy == 5, "подвійна швидкість");
            m.Reset(true);
            Verify(!m.PlayCard(0, 0, 1125, 267) && !m.PlayCard(1, 0, 475, 267), "чужі береги");
            m.Key("3");
            m.Click(475, 267);
            Army p = m.armies[0];
            Verify(p.energy == 0 && p.deck[2] == Match.Fire && p.deck[5] == Match.Golem, "черга");
            Verify(!m.PlayCard(0, 1, 475, 645) && p.plays == 1, "недостатньо енергії");
            Verify(m.PlayCard(1, 3, 1125, 645), "дракон суперника");
            Fighter golem = m.troops[0];
            Fighter dragon = m.troops[1];
            Verify(!m.Allowed(golem, dragon) && m.Allowed(golem, m.Fort(1, 0)), "цілі голема");
            Fighter unit = new Fighter();
            unit.side = 0;
            unit.kind = Match.Warrior;
            Verify(!m.Allowed(unit, dragon), "обмеження воїна");
            unit.kind = Match.Archer;
            Verify(m.Allowed(unit, dragon), "лучниця проти дракона");
            m.Spell(0, Match.Fire, dragon.x, dragon.y);
            Verify(dragon.hp == 20 && golem.hp == golem.maxHp, "вогняна куля");
            m.Spell(1, Match.Heal, dragon.x, dragon.y);
            Verify(dragon.hp == dragon.maxHp, "зцілення");
            m.Key("space");
            m.Step();
            Verify(m.ticks == 0, "пауза");
            m.Key("space");
            m.Hurt(m.Fort(1, 2), 3000);
            Verify(m.state == Match.Over && m.winner == 0, "знищення фортеці");
            m.Key("space");
            Verify(m.troops.Count == 0 && m.effects.Count == 0 && m.armies[0].energy == 5, "перезапуск");
            m.Hurt(m.Fort(0, 2), 2800);
            m.Hurt(m.Fort(1, 1), 1500);
            m.ticks = Match.Limit - 1;
            m.Step();
            Verify(m.state == Match.Over && m.winner == 0, "кількість башт має пріоритет");
            m.Reset(true);
            m.Hurt(m.Fort(0, 1), 1);
            m.TimeOut();
            Verify(m.winner == 1, "сума HP");
            m.Reset(true);
            m.TimeOut();
            Verify(m.winner == -1 && m.state == Match.Over, "нічия");
            m.Reset(true);
            for (int i = 0; i < Match.Limit && m.state == Match.Playing; i++) m.Step();
            Verify(m.armies[1].plays > 0 && m.winner == 1, "матч проти комп’ютера");
            Verify(Resources.LoadAll<Texture2D>("ATDuel").Length >= 31, "текстури");
            Verify(Resources.LoadAll<AudioClip>("ATDuel").Length >= 11, "звуки");
            Verify(Resources.Load<Font>("ATDuel/DejaVuSans-Bold") != null, "шрифт");
            Debug.Log("Arcane Towers — перевірок пройдено " + checks);
        }
    }
}
