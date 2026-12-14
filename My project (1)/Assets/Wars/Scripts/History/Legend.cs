using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>One great conqueror of history, and the game of standing against that conqueror.</summary>
    public class Legend
    {
        public string Id;             // in saved games
        public string Name;           // the person
        public string About;
        public string Nation;         // the country the legend leads
        public string[] Rivals;       // the countries the player can choose
        public string[] RivalTips;
        public float[] Power;         // the legend's soldiers fight as if they were this many times more, for every rival
        public float[] Courage = { 7f, 7f }; // how much harder the rival defends the last of its land
        public Rect[] Home;           // the homeland of every rival: lose it, and the game is lost (none = all its land)
        public string[] HomeNames;
        public (int month, string nation)[] Leaves = { }; // allies that change sides
        public string BySea;          // this rival is an island: the legend comes with ships
        public int FleetAfter;        // and needs so many months to build them
        public int[] ComesAfter;      // in this month the legend comes for that rival, if the war has not started by then
        public float Reach;           // how far from the capital it conquers, in degrees
        public Vector2 Capital;       // take it and hold it, and the legend is beaten (for Khalid his camp in the middle of Arabia, not a holy city)
        public string CapitalName;
        public int Last;              // how many months the player must survive
        public string EndText;        // what happened at the end of that time
        /// <summary>How long a month takes. Time goes slowly here, and can't be made faster.</summary>
        public float MonthSeconds;
        /// <summary>What really happened, told when its month comes. "Army" is how many new soldiers the legend gets then, as a part of its army.</summary>
        public (int month, string title, string text, float army)[] Story;

        private readonly Func<Era> make;
        private Era era;
        public Era Era => era ??= make();
        public Legend(Func<Era> world) { make = world; }

        public int RivalNumber(string rival) => Mathf.Max(0, Array.IndexOf(Rivals, rival));
        public Rect HomeOf(string rival) => Home != null && Array.IndexOf(Rivals, rival) >= 0 ? Home[RivalNumber(rival)] : default; // nothing for other countries
        public static Legend Find(string id) => All.Find(x => x.Id == id);
        /// <summary>"the Mongol Empire", but "Byzantine Rome".</summary>
        public static string The(string country) => country.EndsWith("Empire") || country.EndsWith("Dynasty") || country.EndsWith("Caliphate") ? "the " + country : country;

        public static readonly List<Legend> All = new List<Legend>
        {
            new Legend(LegendWorlds.Of633)
            {
                Id = "khalid", Name = "Khalid ibn al-Walid", Nation = "SAU",
                About = "Arabia is united. People say that Khalid, the Sword of God, never lost a battle. Now he rides against the two giants of the world.",
                Rivals = new[] { "TUR", "IRN" },
                RivalTips = new[] { "Rich and big, but tired after a long war. Syria will be attacked first.", "Weak after years of war, and Khalid comes for you first." },
                Power = new[] { 2.2f, 1.87f }, ComesAfter = new[] { 16, 5 },
                Reach = 50f, Capital = new Vector2(47.2f, 24.2f), CapitalName = "Al-Yamama", Last = 107, MonthSeconds = 10f,
                EndText = "It is the end of 641, and your country still stands. By then, the real Persia was almost gone, and the real Rome had lost Syria and was losing Egypt.",
                Story = new[]
                {
                    (3, "The battle of the Chains", "April 633. Khalid crossed the desert with about 18,000 men and beat the Persians near Kuwait. It is said that some Persian soldiers had tied themselves together with chains, so that nobody could run away.", 0.1f),
                    (17, "Through the desert", "In 634, Khalid led his men from Iraq to Syria through a desert with almost no water. He appeared where nobody expected him.", 0.15f),
                    (20, "Damascus", "In September 634, Damascus fell to the Arab armies. It was one of the greatest cities of Rome.", 0.1f),
                    (43, "Yarmouk", "August 636. In real history, the Arab army met the great army of Rome at the river Yarmouk. The battle took six days. Rome lost, and with it all of Syria.", 0.25f),
                    (46, "Al-Qadisiyyah", "In about November 636, the real Persian army lost a great battle here, even with its war elephants. Soon after that it lost its capital, Ctesiphon.", 0.2f),
                    (63, "A humble general", "In 638, Caliph Umar sent Khalid home, so that people would thank God for the victories and not one man. Khalid obeyed. But the armies march on.", 0f),
                    (83, "To Egypt", "In December 639, the general Amr ibn al-As entered Egypt with only about 4,000 men. Two years later, Alexandria gave up.", 0.2f),
                },
            },
            new Legend(LegendWorlds.Of1219)
            {
                Id = "genghis", Name = "Genghis Khan", Nation = "MNG",
                About = "He united the tribes of the steppe. His riders are faster than the news of them, and nobody has stopped them yet.",
                Rivals = new[] { "UZB", "JIN" },
                RivalTips = new[] { "Your governor killed his traders. He is coming with everything he has.", "You have fought him for eight years and lost the north. Can you hold the Yellow River?" },
                Power = new[] { 1.6f, 1.68f }, ComesAfter = new[] { 6, 6 },
                Reach = 75f, Capital = new Vector2(102.8f, 47.2f), CapitalName = "Karakorum", Last = 98, MonthSeconds = 11f,
                EndText = "It is August 1227. Genghis Khan has died, his generals ride home to choose a new Khan, and your country still stands.",
                Story = new[]
                {
                    (4, "The anger of the Khan", "Autumn 1219. The governor of Otrar had called the Khan's traders spies and killed them. The real Mongols surrounded his city for about five months.", 0.1f),
                    (8, "Bukhara", "In February 1220, Genghis Khan crossed a desert that everybody thought no army could cross, and suddenly stood before Bukhara.", 0.15f),
                    (22, "Urgench", "In April 1221, the rich old capital of Khwarazm fell after one of the hardest fights of the whole war.", 0.1f),
                    (29, "The leap into the Indus", "November 1221. Prince Jalal al-Din fought to the last, then jumped with his horse into the river Indus and got away. It is said that even Genghis Khan admired him.", 0.1f),
                    (47, "The river Kalka", "May 1223. Two Mongol generals, Jebe and Subutai, had ridden around the Caspian Sea. At the Kalka they beat the princes of the Rus.", 0.15f),
                    (79, "The last war", "In 1226, old Genghis Khan rode out once more, against the Western Xia.", 0.15f),
                },
            },
            new Legend(LegendWorlds.Of334BC)
            {
                Id = "alexander", Name = "Alexander the Great", Nation = "MKD",
                About = "He is only twenty-one, and Aristotle was his teacher. He wants to reach the end of the world, and he never loses a battle.",
                Rivals = new[] { "IRN", "IND" },
                RivalTips = new[] { "The biggest empire in the world. But size did not save the real Persia.", "You have time and thousands of elephants, but he grows stronger with every land he takes." },
                Power = new[] { 2.9f, 2.2f }, ComesAfter = new[] { 6, 54 },
                Reach = 70f, Capital = new Vector2(22.5f, 40.8f), CapitalName = "Pella", Last = 137, MonthSeconds = 8f,
                EndText = "It is June 323 BC. Alexander has died in Babylon, only thirty-two years old, and your country still stands.",
                Story = new[]
                {
                    (4, "The river Granicus", "May 334 BC. Alexander crossed the sea into Asia with about 40,000 men. In his first battle there he was almost killed, but he won.", 0.1f),
                    (22, "Issus", "November 333 BC. In real history, Alexander rode straight at the Great King Darius, who fled and left even his family behind.", 0.2f),
                    (30, "The city in the sea", "In 332 BC, the city of Tyre stood on an island. Alexander built a road through the sea to reach it. It took him seven months.", 0.1f),
                    (45, "Gaugamela", "October 331 BC. In real history, Alexander met a much bigger Persian army on an open plain, and broke it. After that, the empire was his.", 0.25f),
                    (87, "Over the mountains", "In 327 BC, Alexander led his army over the high mountains towards India.", 0.2f),
                    (100, "The elephants of Porus", "May 326 BC. At the river Hydaspes, King Porus fought so bravely with his elephants that Alexander let him stay king.", 0.1f),
                    (103, "We want to go home", "After eight years of marching, Alexander's soldiers would not go any farther. People said that the Nanda Empire had a huge army. The real Alexander turned around.", 0f),
                },
            },
            new Legend(LegendWorlds.Of1812)
            {
                Id = "napoleon", Name = "Napoleon", Nation = "FRA",
                About = "From a small island to Emperor of the French. Most of Europe must march when he calls. Only two big rivals are left.",
                Rivals = new[] { "RUS", "GBR" },
                RivalTips = new[] { "More than 600,000 men are coming. You have a lot of land, and the winter.", "You are safe behind the sea. For now." },
                Power = new[] { 3.5f, 1.32f }, Courage = new[] { 7f, 20f }, ComesAfter = new[] { 6, 3 },
                BySea = "GBR", FleetAfter = 9, Leaves = new[] { (14, "PRU"), (19, "AUT") },
                Home = new[] { Rect.MinMaxRect(20f, 44f, 46f, 71f), Rect.MinMaxRect(-11f, 49.8f, 2.2f, 61f) },
                HomeNames = new[] { "Russia west of the river Volga", "Britain and Ireland" },
                Reach = 48f, Capital = new Vector2(2.35f, 48.85f), CapitalName = "Paris", Last = 41, MonthSeconds = 24f,
                EndText = "It is June 1815, the month of Waterloo. The time of Napoleon is over, and your country still stands.",
                Story = new[]
                {
                    (5, "Over the Niemen", "June 1812. Napoleon crossed the river Niemen into Russia with one of the biggest armies the world had ever seen.", 0.1f),
                    (8, "Borodino", "September 1812. In real history, about 70,000 men were killed or hurt here in one day. A week later Napoleon stood in Moscow, and the city burned.", 0.05f),
                    (11, "The Russian winter", "The real Grand Army marched home through the snow without food. Only a small part of it came back.", -0.15f),
                    (14, "Prussia changes sides", "March 1813. After the terrible winter, the king of Prussia left Napoleon and joined his enemies.", 0f),
                    (19, "Austria changes sides", "August 1813. Austria tried to make peace between Napoleon and his enemies. He said no, so Austria joined them.", 0f),
                    (21, "The battle of the Nations", "October 1813. Near Leipzig, half of Europe fought against Napoleon, in the biggest battle that Europe had ever seen.", 0.1f),
                    (27, "The island of Elba", "April 1814. The real Napoleon gave up his crown and was sent to a small island. Few people thought that he would come back.", 0f),
                    (38, "He is back!", "March 1815. Napoleon left his island with about a thousand men. The soldiers sent to catch him joined him instead.", 0.3f),
                },
            },
        };
    }
}
