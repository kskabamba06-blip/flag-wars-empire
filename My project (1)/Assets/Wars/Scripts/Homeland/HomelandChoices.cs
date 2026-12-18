using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    // Every 3 to 7 months the player must choose, and the game remembers it.
    public partial class Homeland
    {
        private class Choice
        {
            public string Id;
            public Func<bool> Can;
            public Func<Question> Ask;
        }

        private List<Choice> choices;

        private void Choices()
        {
            foreach (var l in S.Laters.FindAll(x => x.Month <= game.Month))
            {
                S.Laters.Remove(l);
                Remember(l);
            }
            if (game.Month < S.NextChoice || game.Questions.Count > 0) return;
            S.NextChoice = game.Month + random.Next(3, 8);
            choices ??= AllChoices();
            var can = choices.FindAll(c => !S.Used.Contains(c.Id) && c.Can());
            if (can.Count == 0)
            {
                S.Used.RemoveAll(u => choices.Exists(c => c.Id == u && c.Id != "vote")); // all of them happened: they may happen again
                return;
            }
            var next = can[random.Next(can.Count)];
            S.Used.Add(next.Id);
            var q = next.Ask();
            if (q != null) game.Questions.Add(q);
        }

        // ---------- Small helpers ----------

        private double Coins(double months) => Math.Max(0.0002, S.People * PerPerson * months / 1e6);
        private static string Cash(double millions) => "$" + Ui.Short(Math.Round(Math.Abs(millions) * 1e6));
        private void Happier(float by) => Me.Mood = Mathf.Clamp(Me.Mood + by, 0f, 100f);
        private void Give(Stuff s, double perPerson) => S.Have[(int)s] = Math.Max(0, S.Have[(int)s] + S.People * perPerson);
        private void Newcomers(double part) => S.People = Math.Max(2, S.People + (part > 0 ? Math.Max(2, S.People * part) : S.People * part));
        private void Famous(int times) { for (int i = 0; i < Math.Abs(times); i++) S.Used.Add(times > 0 ? "fame+" : "fame-"); }
        private void Say(string what) => game.News.Add(what);
        private void Soon(string id, int months, string who = "") => S.Laters.Add(new Later { Id = id, Month = game.Month + months, Who = who });
        private Realm ById(string id) => game.Of(game.Map.NationById(id));
        private Person Somebody => S.Leaders[random.Next(S.Leaders.Count)];

        private Question Make(string title, string text, MapNation flag, string yes, Action onYes, string no, Action onNo, string third = null, Action onThird = null) => new Question
        {
            Kind = Ask.Nothing, Title = title, Text = text, Flag = flag ?? Me.Nation, Yes = yes, No = no, Third = third, OnYes = onYes, OnNo = onNo, OnThird = onThird,
        };

        private Realm Neighbour()
        {
            foreach (string id in Land.Near) if (ById(id) is Realm r && !r.Dead && !game.AreEnemies(r, Me)) return r;
            return null;
        }

        private Realm BigOne(bool friendly = false)
        {
            var list = game.Realms.FindAll(r => r != Me && !r.Dead && !r.Tiny && r.Nation.GdpMillions > 400000 && !game.AreEnemies(r, Me) && (!friendly || game.Feeling(r, Me) > -10f));
            return list.Count == 0 ? null : list[random.Next(list.Count)];
        }

        // ---------- What comes back later ----------

        private void Remember(Later l)
        {
            var who = ById(l.Who);
            if (who != null && who.Dead) return;
            switch (l.Id)
            {
                case "family":
                    NewHero((Job)random.Next(6));
                    Say("Remember the tired family? One of them became a hero of your country.");
                    break;
                case "ruins":
                    game.Questions.Add(Make("The old ruins", "Your scientists found an old city under the sand. What do you do with it?", null,
                        "Open a museum", () => { Famous(2); Happier(4f); Print("An old city was found", "People from many countries want to see it."); },
                        "Sell the old things", () => { Me.Money += Coins(8); Famous(-1); Say("You earned a lot of money, but the world is a little sad."); },
                        "Learn from it", () => { S.Ideas += Math.Max(12, S.People); Say("Your scientists learned a lot from the old city."); }));
                    break;
                case "claim":
                    if (who == null || game.AreFriends(who, Me) || game.Feeling(who, Me) > 10f || game.AtWar(who)) return;
                    if (S.People < 20000) // too small for a real war
                    {
                        if (Chance(0.4f)) { Say(who.Name + " was angry about your land, but it found better things to do."); return; }
                        game.Questions.Add(Make("Soldiers at your border", "Soldiers of " + who.Name + " stand at your border. They did not forget your answer.", who.Nation,
                            "Give them food and money", () => { Give(Stuff.Food, -3); Me.Money = Math.Max(0, Me.Money - Coins(4)); game.Warm(who, 20f); Say("They take it and go home."); },
                            "Show them you are not afraid", () => { if (S.Soldiers >= S.People * 0.08 || S.Traps > game.Month || Chance(0.35f)) { Happier(12f); Famous(2); Print("They did not give up", "The little country stood together, and the soldiers of " + who.Name + " went home."); } else { Newcomers(-0.15); Give(Stuff.Food, -3); Happier(-10f); Say("They broke some houses and took your food."); } },
                            "Ask the world for help", () => { if (Recognised >= 5) { Famous(1); Say("The whole world is watching. The soldiers go home."); } else { Give(Stuff.Food, -3); Newcomers(-0.06); Say("Nobody knows your country yet. Nobody comes."); } }));
                        return;
                    }
                    if (Chance(new[] { 0.15f, 0.3f, 0.5f, 0.65f }[(int)game.Difficulty] * (1f - 0.1f * Mathf.Min(8, S.Levels[(int)Place.MissileBase]))) && game.DeclareWar(who, Me))
                        game.Questions.Add(new Question { Title = "War!", Flag = who.Nation, Yes = "Defend the country", Text = who.Name + " did not forget your answer. Its soldiers are coming! Set traps, dig tunnels and ask for peace." });
                    else Say(who.Name + " was angry about your land, but it found better things to do.");
                    break;
                case "promise":
                    if (S.Levels[(int)Place.Clinic] >= 2 || S.Laws[(int)Law.Share]) { Happier(8f); Say("You kept your promise to the workers. They are proud of you."); }
                    else { Happier(-14f); Say("You forgot your promise to the workers. They are very angry."); }
                    break;
                case "thanks":
                    if (who == null) return;
                    if (!Knows(who)) Recognise(who);
                    Give(Stuff.Food, 3);
                    game.Warm(who, 25f);
                    Print("They did not forget", who.Name + " remembers that you helped, and sends food and friends.");
                    break;
                case "base":
                    if (who == null || S.BaseOf != l.Who) return;
                    game.Questions.Add(Make("The foreign base", "The time is over. " + who.Name + " wants to keep its soldiers in your country for two more years.", who.Nation,
                        "They may stay", () => { S.BaseUntil = game.Month + 24; Soon("base", 24, l.Who); game.Warm(who, 10f); },
                        "They must go", () => { S.BaseOf = ""; S.BaseUntil = -1; Happier(8f); game.Warm(who, -15f); Say("The last foreign soldier left. People wave their flags."); }));
                    break;
                case "company":
                    Happier(-6f);
                    S.Green = Math.Max(0, S.Green - 1);
                    Say("The oil company left a lot of dirt behind.");
                    break;
                case "friendspy":
                    if (Foreign() is Thing t) { Learn(t, false); Say("The spy you helped sent you a present: a secret plan."); }
                    break;
            }
        }

        // ---------- The choices ----------

        private List<Choice> AllChoices()
        {
            var list = new List<Choice>();
            void Add(string id, Func<bool> can, Func<Question> ask) => list.Add(new Choice { Id = id, Can = can, Ask = ask });
            bool Small() => S.People < 400;
            bool Big() => S.People >= 400;

            Add("family", Small, () => Make("A tired family", "A family with two children stands at your door. They walked for many days and they are hungry.", null,
                "Come in!", () => { Newcomers(0.05); Give(Stuff.Food, -0.5); Happier(3f); Soon("family", 14); Say("The family stays with you."); },
                "Only give them food", () => { Give(Stuff.Food, -0.5); Say("They thank you and walk on."); },
                "Send them away", () => { Happier(-6f); Say("Your people did not like that."); }));

            Add("dirty", () => S.People < 3000, () => Make("The water smells bad", "Something is wrong with the well. What do you do?", null,
                "Dig a new well", () => { Give(Stuff.Stone, -1); Say("The new well is clean."); },
                "Cook the water first", () => { Give(Stuff.Wood, -1); S.Ideas += 3; Say("Hot water is clean water. Your scientists write that down."); },
                "Drink it anyway", () => { if (Chance(0.65f)) { Newcomers(-0.1); Happier(-10f); Say("Many people got sick."); } else Say("You were lucky. Nobody got sick."); }));

            Add("storm", () => true, () => Make(Land.Storm == "flood" ? "The river is rising!" : Land.Storm == "blizzard" ? "A blizzard is coming!" : "A sandstorm is coming!", "You can only save one thing in time.", null,
                "Save the food", () => { Give(Stuff.Wood, -1.5); Happier(-3f); Say("The food is safe, but some roofs are gone."); },
                "Save the houses", () => { Give(Stuff.Food, -2); Say("The houses stand, but a lot of food is gone."); },
                "Save the tools", () => { S.Ideas += Math.Max(5, S.People * 0.2); Give(Stuff.Food, -1); Give(Stuff.Wood, -1); Say("Your scientists thank you."); }));

            Add("claim", () => Neighbour() != null && game.Month > 8 && S.People > 25, () =>
            {
                var r = Neighbour();
                return Make("The president of " + r.Name + " calls", "\"Who are you? Suddenly people live there! Maybe this land is ours after all.\"", r.Nation,
                    "This is our home!", () => { game.Warm(r, -25f); Happier(8f); Soon("claim", 6, r.Nation.Id); Say("Your people are proud of you. But " + r.Name + " is angry."); },
                    "Let us be good neighbours", () => { game.Warm(r, 14f); Give(Stuff.Food, -1); Say("You send bread and salt to " + r.Name + "."); },
                    "Pay them every year", () => { Me.Money -= Coins(3); game.Warm(r, 25f); Happier(-6f); Say(r.Name + " is happy with the money."); });
            });

            Add("thief", Small, () =>
            {
                var p = Somebody;
                return Make("Somebody took food", p.Name + " took bread at night, for a sick child. What do you do?", null,
                    "Forgive and help", () => { Happier(6f); Give(Stuff.Food, -0.3); Say("The child is healthy again."); },
                    "Work for it", () => { Give(Stuff.Wood, 0.8); Happier(1f); Say("That was fair, people say."); },
                    "Send them away", () => { Newcomers(-0.04); Happier(-7f); Say("It is quiet in the village tonight."); });
            });

            Add("wedding", Small, () =>
            {
                Person a = S.Leaders.Find(x => IsWoman(x.Name)), b = S.Leaders.Find(x => !IsWoman(x.Name));
                return Make("A wedding!", (a?.Name ?? "Lina") + " and " + (b?.Name ?? "Omar") + " want to marry. Everybody wants a party.", null,
                    "A big party!", () => { Give(Stuff.Food, -1.5); Happier(12f); Say("They danced until the morning."); },
                    "A small party", () => { Give(Stuff.Food, -0.4); Happier(4f); Say("It was a nice evening."); });
            });

            Add("trader", () => Foreign() != null && S.People < 5000, () =>
            {
                var t = Foreign();
                double price = Coins(5);
                return Make("A trader from far away", "\"I know how to make something new: " + t.Name + ". I tell you the secret for " + Cash(price) + ".\"", null,
                    "Buy the secret", () => { if (Me.Money < price) { Say("You don't have enough money. The trader laughs and leaves."); return; } Me.Money -= price; Learn(t, false); },
                    "No, thank you", () => Say("The trader walks on."),
                    "Trade it for food", () => { if (S.Have[0] < S.People * 3) { Say("You don't have enough food for that."); return; } Give(Stuff.Food, -3); Learn(t, false); });
            });

            Add("animals", Small, () => Make("Noise in the night", "Wild animals come to your farm every night and eat your food.", null,
                "Build a fence", () => { Give(Stuff.Wood, -1); Say("The fence is good. The animals stay outside."); },
                "Leave them some food", () => { Give(Stuff.Food, -1); Famous(1); Say("Now the animals come every evening, and the children love them."); },
                "Make a lot of noise", () => { if (Chance(0.5f)) Say("It worked! They never came back."); else { Give(Stuff.Food, -2); Say("They were not afraid. They ate even more."); } }));

            Add("test", () => S.Jobs[(int)Job.Scientist] > 0, () => Make("A dangerous idea", "Your scientists have a crazy idea. It can be something great, or it can go boom.", null,
                "Try it!", () =>
                {
                    if (Chance(0.55f) && NextThing() is Thing t) Learn(t, true);
                    else { Give(Stuff.Wood, -1.5); Happier(-6f); Say("BOOM! The roof of the laboratory is gone."); }
                },
                "Too dangerous", () => Say("The scientists are a little sad."),
                "Try it far away", () => { Give(Stuff.Food, -1); if (Chance(0.4f) && NextThing() is Thing t) Learn(t, true); else Say("There was a big bang far away. Nobody was hurt."); }));

            Add("base", () => S.People > 150 && S.BaseUntil < game.Month && BigOne(true) != null, () =>
            {
                var r = BigOne(true);
                void Yes(double more) { S.BaseOf = r.Nation.Id; S.BaseUntil = game.Month + 24; Me.Money += Coins(6 * more); game.Warm(r, 35f); if (!Knows(r)) Recognise(r); Happier(-4f); Soon("base", 24, r.Nation.Id); Say("Soldiers of " + r.Name + " build a base in your country."); }
                return Make(r.Name + " calls you", "\"We want a base for our soldiers in your land for two years. We pay you every month, and nobody will dare to attack you.\"", r.Nation,
                    "Yes, welcome", () => Yes(1),
                    "No, this is our land", () => { Happier(6f); game.Warm(r, -10f); },
                    "Only for more money", () => { if (Chance(0.5f)) Yes(2); else { game.Warm(r, -8f); Say(r.Name + " laughs and ends the call."); } });
            });

            Add("hire", () => S.Soldiers > 20 && WorkingAway <= 0 && !game.AtWar(Me) && BigOne() != null, () =>
            {
                var r = BigOne();
                void Go(double part) { S.WorkAway = Math.Floor(S.Soldiers * part); S.Soldiers -= S.WorkAway; S.WorkAwayUntil = game.Month + 12; S.WorkAwayFor = r.Nation.Id; game.Warm(r, 15f); Say("Your soldiers guard ships and bridges for " + r.Name + " for one year."); }
                return Make("Soldiers for hire", r.Name + " wants to pay for your soldiers for one year. But then they can't protect your own country.", r.Nation,
                    "Send half of them", () => Go(0.5),
                    "Nobody goes", () => Happier(3f),
                    "Send only a few", () => Go(0.2));
            });

            Add("threat", () => S.Soldiers > 100 && BigOne() != null, () =>
            {
                var r = BigOne();
                return Make("An angry call", "\"Your army is growing too fast. Stop it, or you will be sorry!\" says the leader of " + r.Name + ".", r.Nation,
                    "We only defend ourselves", () => { if (Chance(0.6f)) Say(r.Name + " believes you."); else { game.Warm(r, -18f); Say(r.Name + " does not believe you."); } },
                    "We will be smaller", () => { S.Soldiers *= 0.7; game.Warm(r, 15f); Happier(2f); },
                    "We are not afraid!", () => { game.Warm(r, -35f); Happier(9f); Famous(1); Soon("claim", 8, r.Nation.Id); });
            });

            Add("company", () => S.Mines[(int)Stuff.Oil], () => Make("The oil company", "A huge company wants your oil. It pays a lot, but it is not very clean.", null,
                "Sell it to them", () => { Me.Money += Coins(14); S.Have[(int)Stuff.Oil] *= 0.2; Soon("company", 10); Say("A lot of money arrives."); },
                "Our oil stays ours", () => { Happier(5f); Give(Stuff.Oil, 0.4); Say("People are proud: the oil belongs to everybody."); },
                "Only if it stays clean", () => { if (Chance(0.5f)) { Me.Money += Coins(8); Say("They say yes! Clean and fair."); } else Say("They say no and leave."); }));

            Add("sick", () => S.People > 60, () => Make("People are sick", "A new sickness is in the country, and more people catch it every day.", null,
                "Everybody stays home", () => { Me.Money -= Coins(2); Give(Stuff.Food, -1.5); Happier(-5f); Say("It was hard, but the sickness is gone."); },
                "Look for a medicine", () =>
                {
                    if (Knows("Medicine") || Chance(0.4f)) { Happier(8f); Famous(1); if (!Knows("Herbs")) Learn(Inventions.Find("Herbs"), true); Say("The medicine works!"); }
                    else { Newcomers(-0.1); Happier(-8f); Say("They did not find it in time."); }
                },
                "It will go away", () => { if (Chance(0.3f)) Say("You were lucky."); else { Newcomers(-0.16); Happier(-12f); Say("It did not go away. Many people died."); } }));

            Add("refugees", () => game.Wars.Count > 0 && S.People > 40, () =>
            {
                var f = game.Wars[random.Next(game.Wars.Count)].Fighters[0].Nation;
                return Make("People run from a war", "There is war in " + f.Name + ". Many families ask if they can live with you.", f,
                    "Everybody is welcome", () => { Newcomers(0.22); Give(Stuff.Food, -2); Famous(2); Happier(S.People > Room ? -5f : 2f); Say("New people, new friends, new ideas."); S.Ideas += S.People * 0.2; },
                    "Only some of them", () => { Newcomers(0.08); Give(Stuff.Food, -0.7); Famous(1); },
                    "The door is closed", () => { Famous(-2); Happier(-4f); });
            });

            Add("prayer", () => S.People > 80, () => Make("A house to pray", "People of different faiths live in your country now. They all ask for a place to pray.", null,
                "Build a place for everyone", () => { Give(Stuff.Stone, -1.5); Give(Stuff.Wood, -1); S.Laws[(int)Law.Faith] = true; Happier(10f); foreach (var f in S.Folks) f.Calm += 10f; Say("They helped each other to build. It was a good day."); },
                "They can pray at home", () => Happier(-3f),
                "No, work is more important", () => { Happier(-12f); Famous(-1); foreach (var f in S.Folks) f.Calm -= 12f; Say("People are very hurt."); }));

            Add("birthday", () => game.Month >= 12, () => Make("Happy birthday, " + Me.Name + "!", "Your country is another year older. How do you celebrate?", null,
                "With fireworks", () => { Me.Money -= Coins(1.5); Happier(10f); Famous(1); if (!Knows("Gunpowder") && Knows("Coal")) Say("How do fireworks work? Coal and sand, says an old woman."); },
                "With a big dinner", () => { Give(Stuff.Food, -1.5); Happier(8f); },
                "We work today", () => { Give(Stuff.Wood, 1); Give(Stuff.Stone, 1); Happier(-6f); }));

            Add("reporter", () => S.People > 60 && game.Month > 12, () => Make("A reporter arrives", "\"My newspaper has millions of readers. May I look around?\"", null,
                "Show everything", () => { if (Me.Mood > 50f) { Famous(3); Say("The whole world reads about your happy people."); } else { Famous(-1); Say("The whole world reads how sad your people are."); } },
                "Show only the nice things", () => { if (Chance(0.6f)) Famous(2); else { Famous(-2); Say("The reporter saw the trick and wrote about it."); } },
                "No photos!", () => Say("What do they hide there? the newspaper asks.")));

            Add("spy", () => S.People > 120 && BigOne() != null, () =>
            {
                var r = BigOne();
                return Make("You caught a spy!", "The spy works for " + r.Name + " and is very afraid.", r.Nation,
                    "Send the spy home", () => { game.Warm(r, 18f); Famous(1); Say(r.Name + " is surprised and thanks you."); },
                    "Ask for a secret", () => { game.Warm(r, -12f); if (Chance(0.6f) && Foreign() is Thing t) Learn(t, false); else Say("The spy knows nothing."); },
                    "Become friends", () => { if (Chance(0.5f)) Soon("friendspy", 7); Say("You drink tea together, and then the spy goes home."); });
            });

            Add("hungry", () => S.Have[0] > S.People * 4 && Neighbour() != null || S.Have[0] > S.People * 8 && BigOne() != null, () =>
            {
                var r = Neighbour() ?? BigOne();
                return Make(r.Name + " needs help", "There was no rain in a part of " + r.Name + ", and children are hungry. You have enough food.", r.Nation,
                    "Send a lot of food", () => { Give(Stuff.Food, -3); game.Warm(r, 30f); Famous(2); Happier(4f); Soon("thanks", 11, r.Nation.Id); },
                    "Sell them food", () => { Give(Stuff.Food, -2); Me.Money += Coins(5); game.Warm(r, 2f); },
                    "We need it ourselves", () => game.Warm(r, -8f));
            });

            Add("school", () => !S.Laws[(int)Law.School] && S.People > 50, () => Make("The children ask you", "\"We want to learn to read and to count! Can we have a school?\"", null,
                "Yes, for free!", () => { S.Laws[(int)Law.School] = true; Happier(8f); Say("The first school opens."); },
                "They can help on the farm", () => { Give(Stuff.Food, 2); Happier(-4f); },
                "One book for everybody", () => { S.Ideas += Math.Max(4, S.People * 0.1); Happier(1f); }));

            Add("strike", () => S.People > 200 && Me.Mood < 70f, () => Make("Nobody works today", "The workers sit on the ground. They want more money and more doctors.", null,
                "Pay them more", () => { Me.Money -= Coins(3); Happier(12f); Say("They go back to work and sing."); },
                "Promise them doctors", () => { Happier(6f); Soon("promise", 12); Say("They will remember your promise."); },
                "Go back to work!", () => { Happier(-13f); Give(Stuff.Food, -1); }));

            Add("pirates", () => S.People > 300, () => Make("Robbers!", "Robbers stopped the trucks and camels with your goods.", null,
                "Chase them", () => { if (S.Soldiers > S.People * 0.05 || Chance(0.4f)) { Me.Money += Coins(3); Happier(5f); Say("You got everything back, and their gold too!"); } else { S.Soldiers *= 0.85; Say("They were stronger. Some soldiers did not come back."); } },
                "Pay them", () => { Me.Money -= Coins(3); Say("They let the trucks go. For now."); },
                "Take another road", () => { Me.Money -= Coins(1); Say("It is longer, but it is safe."); }));

            Add("genius", () => Invented >= 6 && BigOne() != null, () =>
            {
                var r = BigOne();
                return Make("They want your best scientist", r.Name + " offers your best scientist a big house and a lot of money.", r.Nation,
                    "Pay more than they do", () => { Me.Money -= Coins(4); NewHero(Job.Scientist); },
                    "Goodbye and good luck", () => { S.Ideas *= 0.7; game.Warm(r, 20f); Me.Money += Coins(3); Say(r.Name + " says thank you with a present."); },
                    "Nobody may leave", () => { Happier(-10f); Famous(-2); Say("People feel like birds in a cage."); });
            });

            Add("water", () => Neighbour() != null, () =>
            {
                var r = Neighbour();
                return Make("Thirsty neighbours", "Farmers from " + r.Name + " come to your well every day with their animals.", r.Nation,
                    "Share the water", () => { Give(Stuff.Water, -2); game.Warm(r, 18f); Happier(3f); if (!Knows(r) && Chance(0.5f)) Recognise(r); },
                    "Sell the water", () => { Give(Stuff.Water, -2); Me.Money += Coins(2); },
                    "This is our water", () => { game.Warm(r, -15f); });
            });

            Add("football", () => S.People > 100 && Recognised > 0, () =>
            {
                var r = game.Of(game.Map.NationById(S.Friendly[random.Next(S.Friendly.Count)]));
                if (r == null || r.Dead) return null;
                return Make("The first football match", r.Name + " wants to play football against your country. The whole world will watch!", r.Nation,
                    "Train hard", () => { Give(Stuff.Food, -1); if (Chance(0.55f)) { Happier(14f); Famous(2); Print("What a match!", Me.Name + " won against " + r.Name + "!"); } else { Happier(-2f); Famous(1); Say("You lost, but the whole world clapped."); } },
                    "Just have fun", () => { game.Warm(r, 15f); Famous(1); if (Chance(0.25f)) { Happier(16f); Print("What a match!", Me.Name + " won against " + r.Name + "!"); } else Say("You lost, and everybody laughed together."); },
                    "We have no time", () => game.Warm(r, -5f));
            });

            Add("vote", () => S.People > 1000, () => Make("The people want to vote", "\"We want to say what happens in our country, too.\"", null,
                "Yes, everybody votes", () => { Famous(3); if (Me.Mood > 45f) { Happier(14f); Print("The first election", "The people of " + Me.Name + " voted, and they want you to go on!"); } else { Happier(4f); Say("It was close, but they want you to go on. Be better to them!"); } },
                "Later", () => Happier(-5f),
                "I decide here", () => { Happier(-13f); Famous(-3); }));

            Add("quake", () => S.People > 150, () => Make("The ground shakes!", "An earthquake broke some houses. People wait under the stones.", null,
                "Everybody digs!", () => { Give(Stuff.Food, -1); Happier(5f); Newcomers(-0.01); Say("You saved almost all of them."); },
                "Ask the world for help", () => { if (Recognised > 10) { Me.Money += Coins(4); Famous(1); Say("Helpers come from everywhere."); } else { Newcomers(-0.05); Say("Nobody knows your country yet. Nobody comes."); } },
                "Send the soldiers", () => { if (S.Soldiers > S.People * 0.03) { Happier(8f); Say("The soldiers are heroes today."); } else { Newcomers(-0.04); Say("You have too few soldiers for that."); } }));

            Add("statue", () => Big() && Me.Mood > 55f, () => Make("A statue of you", "People like you. They want to build a big statue of you in the middle of the city.", null,
                "Yes, a big one!", () => { Give(Stuff.Stone, -2); Happier(-2f); Famous(1); Say("It is very big. Maybe too big."); },
                "Build a clinic instead", () => { Give(Stuff.Stone, -1); Happier(8f); if (S.Levels[(int)Place.Clinic] < S.Levels[0]) S.Levels[(int)Place.Clinic]++; },
                "Make a statue of the first ten", () => { Give(Stuff.Stone, -1.5); Happier(12f); Famous(1); Say("The first ten people cry a little."); }));

            Add("space", () => Knows("Satellite"), () => Make("Pictures from space", "Your satellite sees every storm in the world before it comes.", null,
                "Tell every country for free", () => { foreach (var r in game.Realms) if (r != Me && !r.Dead) game.Warm(r, 10f); Famous(3); },
                "Sell the pictures", () => Me.Money += Coins(10),
                "Keep it a secret", () => { S.NextSpy = game.Month; Say("Your spies like that."); }));

            Add("night", () => S.People < 2000 && S.Soldiers < S.People * 0.15 && S.Levels[(int)Place.Wall] < 2, () => Make("Lights in the dark", "Somebody comes at night, with many lamps. Bandits!", null,
                "Wake everybody up", () => { if (S.Levels[(int)Place.Wall] > 0 || Chance(0.65f)) { Happier(8f); Say("Everybody came out with sticks and lamps, and the bandits ran away."); } else { Give(Stuff.Food, -2); Newcomers(-0.03); Say("They took a lot of food."); } },
                "Give them food", () => { Give(Stuff.Food, -2); Say("They take it and leave."); },
                "Hide in the ground", () => { Give(Stuff.Food, -1); Give(Stuff.Wood, -1); S.Tunnels = Math.Max(S.Tunnels, game.Month + 10); Say("The tunnels are good. You can use them again."); }));

            Add("language", () => S.Folks.Count > 0, () =>
            {
                var f = S.Folks[random.Next(S.Folks.Count)];
                return Make("A letter from " + f.Name, "\"Our children want to learn in our own language, and keep our own holidays.\"", game.Map.NationById(f.Id),
                    "Of course!", () => { f.Calm = Mathf.Min(100f, f.Calm + 20f); Me.Money -= Coins(1); Say("People in " + f.Name + " smile for the first time."); },
                    "Only the holidays", () => f.Calm = Mathf.Min(100f, f.Calm + 5f),
                    "No, one country, one language", () => { f.Calm = Mathf.Max(0f, f.Calm - 22f); Famous(-1); });
            });

            Add("rebuild", () => S.Folks.Count > 0, () =>
            {
                var f = S.Folks[random.Next(S.Folks.Count)];
                double price = Math.Max(Coins(2), f.People * 10 / 1e6);
                return Make("Broken houses", "The war broke many houses in " + f.Name + ". To build them again costs " + Cash(price) + ".", game.Map.NationById(f.Id),
                    "Build all of them", () => { Me.Money -= price; f.Calm = Mathf.Min(100f, f.Calm + 25f); Famous(1); },
                    "Build half of them", () => { Me.Money -= price * 0.5; f.Calm = Mathf.Min(100f, f.Calm + 9f); },
                    "They can do it themselves", () => f.Calm = Mathf.Max(0f, f.Calm - 16f));
            });

            Add("pilgrims", () => S.Folks.Exists(f => f.Holy), () => Make("Millions of pilgrims", "It is the time of the great journey to Makkah. It is very hot, and more people come than ever before.", null,
                "Water, shade and doctors", () => { Me.Money -= Coins(3); Give(Stuff.Water, -2); S.Pilgrims = true; foreach (var f in S.Folks) f.Calm = Mathf.Min(100f, f.Calm + 18f); Famous(3); Say("Everybody came home safe. The whole world says thank you."); },
                "Ask other countries to help", () => { foreach (var f in S.Folks) f.Calm = Mathf.Min(100f, f.Calm + 7f); Me.Money -= Coins(1); Famous(1); },
                "They can care for themselves", () => { S.Pilgrims = false; foreach (var f in S.Folks) f.Calm = Mathf.Max(0f, f.Calm - 35f); Famous(-4); foreach (var r in game.Realms) if (r != Me) game.Warm(r, -10f); }));

            Add("seller", () => Foreign(true) != null && S.People > 100, () =>
            {
                var t = Foreign(true);
                double price = Coins(7);
                return Make("A man with dark glasses", "\"I sell something strong, and nobody must know: " + t.Name + ". Only " + Cash(price) + ".\"", null,
                    "Buy it", () => { if (Me.Money < price) { Say("You don't have enough money. He is gone already."); return; } Me.Money -= price; if (Chance(0.75f)) Learn(t, false); else Say("It was a trick! The box is full of sand."); if (Chance(0.3f)) { Famous(-2); Say("Somebody told the newspapers about it."); } },
                    "Tell the other countries", () => { Famous(2); Say("They catch him. Other countries like that."); },
                    "Say no", () => Say("He is gone as fast as he came."));
            });

            Add("robot", () => Knows("Computer"), () => Make("The thinking machine", "A computer tells you: \"I can plan the whole country better than you.\"", null,
                "Let it try", () => { if (Chance(0.6f)) { Me.Money += Coins(8); S.Ideas += S.People * 0.5; Say("It is really good at it."); } else { Happier(-12f); Say("It sent everybody to bed at six. People are angry."); } },
                "Only for the trains", () => { Me.Money += Coins(3); Say("The trains are never late now."); },
                "People decide here", () => Happier(6f)));

            Add("trees", () => S.Green >= 2, () => Make("The birds are back", "Birds live in your new trees. A company wants to cut them down for wood.", null,
                "Protect the trees", () => { Happier(6f); Famous(2); },
                "Cut half of them", () => { Give(Stuff.Wood, 5); S.Green = Math.Max(0, S.Green - 1); Happier(-5f); },
                "Plant even more", () => { Give(Stuff.Water, -1.5); S.Green = Math.Min(10, S.Green + 1); }));

            Add("song", Small, () => Make("A song for the country", "Every country has a song. What should yours be about?", null,
                "About freedom", () => { Happier(6f); Famous(1); },
                "About the first ten people", () => Happier(9f),
                "About food", () => { Happier(5f); Give(Stuff.Food, 1); Say("Everybody is hungry after the song."); }));

            Add("old", Small, () => Make("The old woman", "An old woman says: \"I know where water sleeps under the ground. But I only tell you if you let me stay.\"", null,
                "You can stay", () => { Newcomers(0.01); for (int i = 0; i < S.Ground.Length; i++) if (S.Ground[i] == 9 && !S.Dug[i]) { Dug9(i); break; } },
                "We don't believe you", () => Say("She smiles and goes away."),
                "First show us", () => { if (Chance(0.4f)) { Give(Stuff.Water, 4); Say("She shows you a small spring."); } else Say("She smiles and goes away."); }));
            return list;
        }

        private void Dug9(int tile)
        {
            S.Dug[tile] = true;
            S.Used.Add("lake");
            S.Have[1] += S.People * 8;
            Print("A lake under the ground!", "There is a big lake deep under " + Me.Name + ".");
        }
    }
}
