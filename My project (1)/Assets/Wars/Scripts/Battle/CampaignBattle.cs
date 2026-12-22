using UnityEngine;

namespace Wars
{
    // Leading a battle in 3D from the map. Only for wars on this computer: online every player has to see the same war.
    public partial class CampaignScreen
    {
        private BattleScreen battle;

        private void DrawBattleButton()
        {
            if (online || Game.Ending != null || Game.Player.Dead || placing != null) return;
            var war = Game.WarOf(Game.Player);
            if (war == null || !war.Started || war.Winner >= 0) return;
            var me = war.Find(Game.Player.Nation);
            if (me == null || me.Out) return;
            var r = Panel(new Rect(Ui.Width / 2f - 130f, 94f, 260f, 54f));
            float wait = war.NextBattle - war.Clock;
            if (wait > 0f)
            {
                Ui.Label(r, "Your army rests: " + Mathf.CeilToInt(wait), Ui.Centre);
                return;
            }
            if (!Ui.IconButton(new Rect(r.x + 5f, r.y + 4f, r.width - 10f, 44f), "swords", "Lead a battle", true)) return;
            Vector2 looksAt = View.Unproject(Map3D.Centre, out Vector2 at) ? at : Vector2.zero;
            var plan = war.PlanBattle(me, looksAt, Game.YearNow);
            if (plan == null) { Say("There is no front on land for a battle now."); return; }
            plan.Level = (int)Game.Difficulty;
            plan.Night = EarthBackdrop.Night;
            window = Window.None;
            Select(null);
            battle = new BattleScreen(war, plan, Ours, Theirs);
        }

        private void PlayBattle()
        {
            battle.Update();
            if (battle.Counted) changed = true;
            if (battle.Done) EndBattle();
        }

        private void EndBattle()
        {
            if (battle == null) return;
            battle.Close();
            battle = null;
            dirty = true;
            namesAt = 0f;
        }
    }
}
