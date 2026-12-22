using System;

namespace ATBridge
{
    public partial class Match
    {
        public bool Inside(double x, double y, double w, double h)
        {
            return mouseX >= x && mouseX <= x + w && mouseY >= y && mouseY <= y + h;
        }

        public double SlotX(int i) { return 505 + 148 * i; }
        public void Notify(string text)
        {
            message = text;
            messageUntil = ticks + 47;
        }

        public void Select(int index)
        {
            if (index < 0 || index >= 4 || state != Playing) return;
            Army player = armies[0];
            messageUntil = 0;
            if (costs[player.deck[index]] > player.energy)
            {
                selected = -1;
                Notify("Бракує енергії");
                return;
            }
            selected = selected == index ? -1 : index;
            g.Cue("pick");
        }

        public void Key(string key)
        {
            if (key == "m") { muted = !muted; return; }
            if (state == Ready || state == Over)
            {
                if (key == "space" || key == "enter") { Reset(true); g.Cue("deploy"); }
                return;
            }
            if (key == "esc" && selected != -1) { selected = -1; return; }
            if (key == "space" || key == "esc")
            {
                state = state == Playing ? Paused : Playing;
                selected = -1;
                return;
            }
            for (int i = 0; i < 4; i++)
                if (key == "" + (i + 1)) Select(i);
        }

        public void Click(double x, double y)
        {
            mouseX = x;
            mouseY = y;
            if (Inside(1460, 20, 113, 49)) { Key("m"); return; }
            if (state != Playing)
            {
                if (state == Ready && Inside(602, 438, 396, 54)) { easy = x < 800; g.Cue("pick"); return; }
                if (Inside(638, 516, 324, 70)) Key("space");
                if (state == Paused && Inside(664, 602, 272, 44)) Reset(true);
                return;
            }
            if (Inside(1394, 20, 57, 49)) { Key("space"); return; }
            for (int i = 0; i < 4; i++)
            {
                if (Inside(SlotX(i), selected == i ? 718 : 735, 138, 151)) { Select(i); return; }
            }
            if (x < 0 || x > 1600 || y < 0 || y > 900) return;
            if (selected == -1) { Notify("Спочатку вибери карту внизу"); return; }
            if (PlayCard(0, selected, x, y)) { selected = -1; messageUntil = 0; }
            else Notify("Натисни на одну з двох синіх зон");
        }
    }
}
