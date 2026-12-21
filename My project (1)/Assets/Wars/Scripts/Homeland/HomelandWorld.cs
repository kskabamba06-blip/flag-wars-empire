using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    // The new country and the world around it: who recognises it, spies, conquered peoples and the fitnah.
    public partial class Homeland
    {
        // What it takes to win: all three. Each level needs more.
        public int ToJoinUn => new[] { 70, 100, 120, 140 }[(int)game.Difficulty]; // countries that must recognise you
        public double RichPeople => new[] { 250000.0, 500000, 1000000, 2000000 }[(int)game.Difficulty];
        public int RichPlace => game.Difficulty == Difficulty.Easy ? 3 : 1; // the place in the row of the richest people
        public float LandGoal => new[] { 0.03f, 0.05f, 0.07f, 0.1f }[(int)game.Difficulty];
        public int GoalsDone => (S.WonUn ? 1 : 0) + (S.WonRich ? 1 : 0) + (S.WonEmpire ? 1 : 0);

        // ---------- The world gets to know you ----------

        /// <summary>From 0 (nobody heard of you) to 100.</summary>
        public float Fame
        {
            get
            {
                double f = 9 * Math.Log10(Math.Max(1, S.People / 10)) + Invented * 0.7 + S.Firsts * 5 + Math.Min(12, Better * 0.6) + S.Green * 0.8 + (Knows("Radio") ? 4 : 0) + (Knows("Satellite") ? 4 : 0) + extraFame;
                return Mathf.Clamp((float)f, 0f, 100f);
            }
        }
        private float extraFame
        {
            get { float n = 0f; foreach (string u in S.Used) if (u == "fame+") n += 2f; else if (u == "fame-") n -= 2f; return n; }
        }

        public bool Knows(Realm r) => S.Friendly.Contains(r.Nation.Id);

        public float RecogniseChance(Realm r) => Knows(r) ? 0f : Mathf.Clamp01((Fame - 16f) / 115f + game.Feeling(Me, r) / 110f);

        /// <summary>One messenger travels for you: one country every month.</summary>
        public bool CanAskNow(Realm r) => S.NextAsk <= game.Month && game.CanAsk(r) && !Knows(r);

        /// <summary>The player asks a country to recognise the new one. False when it says no.</summary>
        public bool AskToRecognise(Realm r)
        {
            if (!CanAskNow(r)) return false;
            S.NextAsk = game.Month + 1;
            r.AskAgain = game.Month + 4;
            if (!Chance(RecogniseChance(r))) { game.News.Add(r.Name + " does not recognise you yet."); return false; }
            Recognise(r);
            return true;
        }

        private void Recognise(Realm r)
        {
            if (Knows(r)) return;
            S.Friendly.Add(r.Nation.Id);
            game.Warm(r, 8f);
            int n = Recognised;
            if (n == 1) Print("The first friend", r.Name + " is the first country that recognises " + Me.Name + ".");
            else if (n % 25 == 0) Print(n + " countries recognise " + Me.Name, "More and more countries say: this is a real country.");
            else game.News.Add(r.Name + " recognises " + Me.Name + " as a real country.");
        }

        private void SpreadWord()
        {
            float fame = Fame;
            if (fame < 15f) return;
            foreach (var r in game.Realms)
            {
                if (r == Me || r.Dead || Knows(r) || game.AreEnemies(Me, r) || game.Feeling(Me, r) < -30f) continue;
                if (Chance((fame - 13f) / 100f * 0.007f * (1f + game.Feeling(Me, r) / 60f))) Recognise(r);
            }
        }

        // ---------- Spies ----------

        public double SpyPrice => Math.Max(0.0005, S.People * 12 / 1e6);
        public float SpyChance => 0.45f + (Knows("Phone") ? 0.1f : 0f) + (Knows("Satellite") ? 0.2f : 0f);
        public bool CanSpy => S.NextSpy <= game.Month && Me.Money >= SpyPrice && Foreign() != null;

        /// <summary>Sends a spy to steal an invention. Returns what happened.</summary>
        public string SendSpy(Realm to)
        {
            if (!CanSpy) return "Your spies need time and money.";
            Me.Money -= SpyPrice;
            S.NextSpy = game.Month + 6;
            if (Chance(SpyChance))
            {
                var t = Foreign(Chance(0.4f)) ?? Foreign();
                Learn(t, false);
                return "Your spy came back with a secret: " + t.Name + "!";
            }
            if (Chance(0.35f)) return "Your spy came back with empty hands.";
            game.Warm(to, -45f);
            if (game.Feeling(Me, to) < -70f && S.People > 20000 && Chance(0.5f) && game.DeclareWar(to, Me)) return "They caught your spy, and now it is war!";
            return "They caught your spy, and they are very angry.";
        }

        // ---------- The people of conquered lands ----------

        private Dictionary<string, double> crowd; // how many people lived on one square kilometre of each country at the start
        private int landSeen = -1;

        private static readonly Vector2 Makkah = new Vector2(39.83f, 21.42f), Madinah = new Vector2(39.61f, 24.47f);

        private void CountFolks()
        {
            if (landSeen == game.LandVersion) return;
            landSeen = game.LandVersion;
            if (crowd == null)
            {
                crowd = new Dictionary<string, double>();
                var land = new Dictionary<string, double>();
                foreach (var r in game.Map.Regions) { land.TryGetValue(r.OriginalOwner.Id, out double a); land[r.OriginalOwner.Id] = a + r.AreaKm2; }
                foreach (var r in game.Realms)
                    if (land.TryGetValue(r.Nation.Id, out double km2)) crowd[r.Nation.Id] = r.FirstPeople / Math.Max(1, km2);
            }
            var now = new List<Folk>();
            foreach (var r in game.Map.Regions)
            {
                if (r.Owner != Me.Nation || r.Id == FreeLand.RegionId) continue;
                string id = r.OriginalOwner.Id;
                var f = now.Find(x => x.Id == id);
                if (f == null)
                {
                    f = S.Folks.Find(x => x.Id == id) ?? new Folk { Id = id, Name = r.OriginalOwner.Name };
                    f.People = 0;
                    f.Holy = false;
                    f.Places.Clear();
                    now.Add(f);
                }
                crowd.TryGetValue(id, out double per);
                f.People += r.AreaKm2 * per;
                if (f.Places.Count < 14) f.Places.Add(r.Center);
                if (game.Map.NationAt(Makkah) == Me.Nation && r.Contains(Makkah) || r.Contains(Madinah)) f.Holy = true;
            }
            bool first = S.Folks.Count == 0 && now.Count > 0, holy = now.Exists(f => f.Holy) && !S.Used.Contains("holy");
            S.Folks = now;
            if (first)
                game.Questions.Add(new Question
                {
                    Title = "You rule other people now", Flag = game.Map.NationById(now[0].Id) ?? Me.Nation, Yes = "I understand",
                    Text = "These people did not choose you. Respect their faith, be fair and share your food. If you treat them badly, somebody starts a fitnah, and it can end your whole empire! Look in the Peace window.",
                });
            if (!holy) return;
            S.Used.Add("holy");
            game.Questions.Add(new Question
            {
                Title = "The holy cities", Flag = Me.Nation, Yes = "We care for them", No = "Not now",
                Text = "You are now responsible for Makkah and Madinah. Nobody may fight there, and nothing there can be broken. Millions of pilgrims come every year. Will you keep them safe and care for them? It costs money every month.",
                OnYes = () => { S.Pilgrims = true; foreach (var f in S.Folks) f.Calm += 10f; foreach (var r in game.Realms) if (r != Me) game.Warm(r, 4f); },
                OnNo = () => S.Pilgrims = false,
            });
            Print("The holy cities are safe", "There was no fighting in Makkah and Madinah. " + Me.Name + " must protect them now.");
        }

        public float CalmGoal(Folk f, List<string> why = null)
        {
            float goal = 30f;
            void Add(float change, string reason) { goal += change; why?.Add((change > 0 ? "+" : "") + Mathf.RoundToInt(change) + "  " + reason); }
            if (S.Laws[(int)Law.Faith]) Add(22f, "every faith is respected"); else Add(-25f, "their faith is not respected");
            if (S.Laws[(int)Law.Share]) Add(14f, "food for the poor");
            if (S.Laws[(int)Law.School]) Add(6f, "free school");
            if (Me.Tax == Tax.High) Add(-18f, "high taxes"); else if (Me.Tax == Tax.Low) Add(9f, "low taxes");
            if (S.Laws[(int)Law.Duty]) Add(-14f, "everyone must serve in the army");
            if (Me.Mood > 70f) Add(6f, "your own people are happy");
            if (S.Soldiers > f.People * 0.004) Add(6f, "enough soldiers keep order");
            if (S.Folks.Exists(x => x.Holy)) { if (S.Pilgrims) Add(10f, "pilgrims are safe"); else Add(-35f, "nobody cares for the pilgrims"); }
            return Mathf.Clamp(goal, 0f, 100f);
        }

        private void CareForFolks()
        {
            CountFolks();
            foreach (var f in S.Folks)
            {
                f.Calm = Mathf.Clamp(Mathf.MoveTowards(f.Calm, CalmGoal(f), 2f), 0f, 100f);
                if (f.Calm < 30f && !S.Fitnah.On && game.Month - f.Warned > 10)
                {
                    f.Warned = game.Month;
                    game.Questions.Add(new Question
                    {
                        Title = "People are whispering", Flag = game.Map.NationById(f.Id) ?? Me.Nation, Yes = "OK",
                        Text = "The people of " + f.Name + " are angry with you. If nothing changes, somebody will start a fitnah. Look in the Peace window.",
                    });
                }
                else if (f.Calm < 24f && !S.Fitnah.On && game.Month - f.Warned > 3 && game.Month >= S.Fitnah.Quiet && Chance(0.12f + (24f - f.Calm) / 60f)) StartFitnah(f);
            }
            if (S.Fitnah.On) FitnahSpreads();
        }

        // ---------- The fitnah ----------

        internal void StartFitnah(Folk f)
        {
            string name = Names[random.Next(Names.Length)];
            var s = S.Fitnah = new Strife { On = true, Leader = name, Woman = IsWoman(name), Folk = f.Name, Since = game.Month, NextTalk = game.Month + 1, NextSearch = game.Month + 1, NextFight = game.Month + 1, NextFair = game.Month + 2 };
            foreach (var x in S.Folks) s.Cities.AddRange(x.Places);
            s.Cities.Add(Land.Middle);
            // At least a few places, so that a small empire has a fight too.
            for (int i = 0; s.Cities.Count < 5; i++) s.Cities.Add(f.Places[0] + new Vector2(0.5f * Mathf.Cos(i * 2.1f), 0.5f * Mathf.Sin(i * 2.1f)));
            foreach (var c in s.Cities) s.Lost.Add(c == f.Places[0]);
            for (int i = 0; i < s.Cities.Count / 6 + 1; i++) Spread(s, false);
            Print("Fitnah!", name + " from " + f.Name + " says: " + Me.Name + " is not fair to us. The first cities do not obey any more.");
            game.Story.Tell(game.Month, "The fitnah of " + name + " begins", true);
            game.Questions.Add(new Question
            {
                Title = "A fitnah begins!", Flag = game.Map.NationById(f.Id) ?? Me.Nation, Yes = "Open the Peace window", OnYes = () => WantsPeaceWindow = true,
                Text = name + " from " + f.Name + " tells everybody to rise up against you. It spreads from city to city like a country that fights your country. If it takes all cities, your whole empire is gone!",
            });
        }

        /// <summary>The screen should show the Peace window.</summary>
        public bool WantsPeaceWindow;

        private void FitnahSpreads()
        {
            var s = S.Fitnah;
            float calm = 0f;
            foreach (var f in S.Folks) calm += f.Calm / S.Folks.Count;
            if (S.Folks.Count == 0 || s.LostCount == 0) { EndFitnah(); return; }
            float speed = Mathf.Clamp(0.62f - calm / 130f - (s.Found ? 0.22f : 0f), 0.08f, 0.6f) * new[] { 0.7f, 1f, 1.25f, 1.45f }[(int)game.Difficulty];
            for (int tries = 0; tries < 1 + s.LostCount / 4; tries++)
                if (Chance(speed)) Spread(s);
            if (calm > 55f && Chance(0.35f)) Free(1);
            if (s.LostCount == 0) { EndFitnah(); return; }
            if (s.LostCount < s.Cities.Count) return;
            game.Story.Tell(game.Month, "The fitnah took the whole empire", true);
            game.Finish(false, "The fitnah of " + s.Leader + " took every city. Your whole empire is gone.");
        }

        // It goes to the closest city that is still quiet. The capital falls last.
        private void Spread(Strife s, bool tell = true)
        {
            int best = -1;
            float near = float.MaxValue;
            for (int i = 0; i < s.Cities.Count; i++)
            {
                if (s.Lost[i]) continue;
                float far = s.Cities[i] == Land.Middle ? 1e6f : 0f;
                float closest = float.MaxValue;
                for (int k = 0; k < s.Cities.Count; k++) if (s.Lost[k]) closest = Mathf.Min(closest, (s.Cities[i] - s.Cities[k]).magnitude);
                if (far + closest >= near) continue;
                near = far + closest;
                best = i;
            }
            if (best < 0) return;
            s.Lost[best] = true;
            if (tell) game.News.Add("The fitnah took another city. It holds " + s.LostCount + " of " + s.Cities.Count + ".");
        }

        private void Free(int cities)
        {
            var s = S.Fitnah;
            for (int i = s.Lost.Count - 1; i >= 0 && cities > 0; i--)
                if (s.Lost[i]) { s.Lost[i] = false; cities--; }
        }

        private void EndFitnah()
        {
            var s = S.Fitnah;
            s.On = false;
            s.Quiet = game.Month + 18;
            foreach (var f in S.Folks) f.Calm = Mathf.Max(f.Calm, 42f);
            Me.Mood = Mathf.Min(100f, Me.Mood + 10f);
            Print("The fitnah is over", "People talk to each other again. " + Me.Name + " is still one country.");
            game.Story.Tell(game.Month, "The fitnah is over", true);
        }

        public double FairPrice { get { double n = 0; foreach (var f in S.Folks) n += f.People; return Math.Max(0.001, n * 12 / 1e6); } }

        /// <summary>0 = talk, 1 = be fair, 2 = look for who started it, 3 = send soldiers. The month when it can be done again.</summary>
        public int NextTry(int way) { var s = S.Fitnah; return way == 0 ? s.NextTalk : way == 1 ? s.NextFair : way == 2 ? s.NextSearch : s.NextFight; }

        public string AgainstFitnah(int way)
        {
            var s = S.Fitnah;
            if (!s.On || NextTry(way) > game.Month) return null;
            string result;
            if (way == 0)
            {
                s.NextTalk = game.Month + 3;
                foreach (var f in S.Folks) f.Calm = Mathf.Min(100f, f.Calm + 5f);
                if (Chance(S.Laws[(int)Law.Faith] ? 0.6f : 0.3f)) { Free(1); result = "You listened to the people. One city trusts you again."; }
                else result = "They talked with you, but they don't trust you yet.";
            }
            else if (way == 1)
            {
                if (Me.Money < FairPrice) return "You don't have enough money.";
                s.NextFair = game.Month + 4;
                Me.Money -= FairPrice;
                foreach (var f in S.Folks) f.Calm = Mathf.Min(100f, f.Calm + 16f);
                Free(1 + s.Cities.Count / 8);
                result = "You gave back what was taken from them. They calm down.";
            }
            else if (way == 2)
            {
                if (s.Found) return "You know who it is already.";
                s.NextSearch = game.Month + 2;
                if (Chance(0.35f + (Knows("Phone") ? 0.15f : 0f) + (Knows("Satellite") ? 0.15f : 0f)))
                {
                    s.Found = true;
                    Free(1);
                    result = s.Woman ? "You found her! Without her the fitnah is much slower." : "You found him! Without him the fitnah is much slower.";
                }
                else result = "Nobody wants to tell you where they hide.";
            }
            else
            {
                if (S.Soldiers < 10) return "You don't have enough soldiers.";
                s.NextFight = game.Month + 2;
                double need = 0;
                foreach (var f in S.Folks) need += f.People * 0.0015;
                double part = S.Soldiers / Math.Max(1, need);
                S.Soldiers *= 0.93;
                if (game.WarOf(Me)?.Find(Me.Nation) is Fighter me) { me.Active *= 0.93; me.Reserve *= 0.93; }
                foreach (var f in S.Folks) f.Calm = Mathf.Max(0f, f.Calm - 7f);
                if (Chance(Mathf.Clamp((float)part, 0.15f, 0.85f))) { Free(1 + s.Cities.Count / 6); result = "Your soldiers took back some cities. But the people are angrier now."; }
                else result = "Your soldiers could not take back the city, and the people are angrier now.";
            }
            if (s.LostCount == 0) EndFitnah();
            return result;
        }

        // ---------- Winning ----------

        private void CheckWin()
        {
            if (!S.WonEmpire && game.PlayerShare >= LandGoal)
            {
                S.WonEmpire = true;
                Reached("An empire!", Me.Name + " holds " + Mathf.RoundToInt(game.PlayerShare * 100f) + "% of the world's land.");
            }
            if (!S.WonUn && Recognised >= ToJoinUn)
            {
                S.WonUn = true;
                Reached("The United Nations said yes!", Recognised + " countries recognise " + Me.Name + ", and your flag flies with all the others.");
            }
            if (!S.WonRich && AllPeople >= RichPeople && RichRank <= RichPlace)
            {
                S.WonRich = true;
                Reached("The richest people in the world!", "The people of " + Me.Name + " are among the richest in the world now.");
            }
            if (GoalsDone == 3 && !S.Used.Contains("won all"))
            {
                S.Used.Add("won all");
                game.Questions.Clear();
                game.Finish(true, "You did all three! The United Nations, money and an empire: " + Me.Name + " began with ten people and nothing.");
            }
        }

        // One of the three goals is done. Only all three together win the game.
        private void Reached(string title, string text)
        {
            Print(title, text);
            if (GoalsDone == 3) return;
            game.Questions.Add(new Question { Title = title, Flag = Me.Nation, Yes = "Go on",
                Text = text + " " + (GoalsDone == 1 ? "That is one of the three goals. Two more, and you win!" : "That is two of the three goals. One more, and you win!") });
        }

        /// <summary>The place of the country when all countries stand in a row, with the richest people first.</summary>
        public int RichRank
        {
            get
            {
                double mine = Rich(Me);
                int better = 0;
                foreach (var r in game.Realms) if (r != Me && !r.Dead && !r.Tiny && r.Nation.Population > 500000 && Rich(r) > mine) better++;
                return better + 1;
            }
        }
        private static double Rich(Realm r) => r.Nation.GdpMillions / Math.Max(0.00001, r.Nation.Population / 1e6);

        // ---------- The real alliances ----------

        // Countries that promised to defend each other, as far as I could check in December 2026.
        public static readonly string[] Allies =
        {
            "USA GBR FRA DEU ITA CAN TUR POL ESP PRT NLD BEL LUX DNK NOR SWE FIN ISL EST LVA LTU CZE SVK HUN ROU BGR GRC HRV SVN ALB MNE MKD", // NATO
            "SAU PAK TUR", "SAU ARE KWT BHR QAT OMN", "TUR QAT", "TUR AZE", "SAU EGY JOR", "USA JPN", "USA KOR", "USA PHL", "USA AUS", "AUS NZL", "AUS FJI",
            "RUS BLR KAZ KGZ TJK", "RUS PRK", "CHN PRK", "CHN PAK", "MLI BFA NER", "CYP GRC",
        };
    }
}
