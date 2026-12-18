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
            new Legend(LegendWorlds.Of550BC)
            {
                Id = "cyrus", Name = "Cyrus the Great", Nation = "IRN",
                About = "He was the king of a small land, and he has just beaten the mighty Medes. He will build the biggest empire the world has seen so far.",
                Rivals = new[] { "LYD", "BAB" },
                RivalTips = new[] { "The richest king in the world, with fine riders. He comes for you first.", "The greatest city in the world, with huge walls. But not all your people love their king." },
                Power = new[] { 1.2f, 0.95f }, Courage = new[] { 15f, 20f }, ComesAfter = new[] { 37, 139 },
                Reach = 32f, Capital = new Vector2(53.17f, 30.2f), CapitalName = "Pasargadae", Last = 148, MonthSeconds = 7f,
                EndText = "It is the year 538 BC. Cyrus rules the biggest empire the world has seen so far, and your country still stands.",
                Story = new[]
                {
                    (2, "King of the Medes and the Persians", "550 BC. Cyrus has just beaten his own grandfather, the king of the Medes. The Median army changed sides and joined him.", 0.1f),
                    (37, "A great empire will fall", "547 BC. Croesus, king of Lydia, asked an oracle about war. It said that if he crossed the river Halys, a great empire would fall. It was his own.", 0.1f),
                    (39, "Camels against horses", "At Thymbra, Cyrus put his camels in front. The horses of Lydia hated their smell and ran away. Soon the city of Sardis fell.", 0.15f),
                    (80, "To the far east", "In the next years Cyrus rode east, to Bactria and to the edge of India.", 0.15f),
                    (139, "Opis", "September 539 BC. Cyrus beat the army of Babylon at Opis on the river Tigris.", 0.15f),
                    (140, "The dry river", "October 539 BC. It is said that Cyrus turned the river away from Babylon, and his men walked in along the dry riverbed. The city fell almost without a fight.", 0.1f),
                    (144, "Free to go home", "Cyrus let the peoples that Babylon had taken away go home, and let them keep their own customs. His words were written on a clay cylinder that still exists.", 0f),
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
            new Legend(LegendWorlds.Of218BC)
            {
                Id = "hannibal", Name = "Hannibal", Nation = "CAR",
                About = "As a boy he swore that he would never be a friend of Rome. Now he leads an army with war elephants, and he will cross any mountain to reach it.",
                Rivals = new[] { "ITA", "ESP" },
                RivalTips = new[] { "Huge numbers of men and strong walls. The real Rome lost battle after battle, but it never gave up.", "Your tribes are free and brave, but he comes for you first, on his way to Italy." },
                Power = new[] { 2.2f, 1.4f }, ComesAfter = new[] { 9, 4 },
                Reach = 22f, Capital = new Vector2(10.32f, 36.85f), CapitalName = "Carthage", Last = 190, MonthSeconds = 5.5f,
                EndText = "It is the year 202 BC. Hannibal has gone home to Africa to face the Roman general Scipio at Zama, and your country still stands.",
                Story = new[]
                {
                    (4, "Over the Ebro", "Spring 218 BC. Hannibal left Spain with about 90,000 men and 37 war elephants. Rome had told Carthage never to cross the river Ebro.", 0.1f),
                    (9, "The Alps", "October 218 BC. Snow, ice and mountain tribes. Hannibal crossed the Alps in about fifteen days, but he lost almost half of his army.", -0.1f),
                    (11, "The Trebia", "December 218 BC. On a freezing morning Hannibal tricked the Romans into wading through an icy river, while his brother Mago waited hidden behind them.", 0.15f),
                    (17, "Lake Trasimene", "June 217 BC. In the morning fog by a lake, Hannibal waited on the hills and caught a whole Roman army on the narrow shore.", 0.1f),
                    (31, "Cannae", "August 216 BC. Hannibal let the Romans push into the middle of his line, then closed both sides around them. Generals still study this battle today.", 0.2f),
                    (87, "At the gates of Rome", "211 BC. Hannibal marched right up to Rome, but the city did not open its gates, and he never had the machines to break its walls.", 0f),
                    (138, "The Metaurus", "207 BC. Hannibal's brother Hasdrubal crossed the Alps to help him, but the Romans caught him at the river Metaurus before the brothers could meet.", -0.15f),
                    (172, "Scipio in Africa", "204 BC. The Roman general Scipio landed in Africa, and Carthage called Hannibal home.", -0.1f),
                },
            },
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
            new Legend(LegendWorlds.Of1187)
            {
                Id = "saladin", Name = "Salah al-Din", Nation = "EGY",
                About = "He has united Egypt and Syria. He is famous for his courage and for his mercy, and now he wants Jerusalem back.",
                Rivals = new[] { "CRU", "ANT" },
                RivalTips = new[] { "Your king is new and your lords quarrel. You have strong castles, but little water in summer.", "Strong castles by the sea, and ships can bring help. He comes for you after Jerusalem." },
                Power = new[] { 0.45f, 0.5f }, Courage = new[] { 50f, 40f }, ComesAfter = new[] { 5, 17 },
                Reach = 18f, Capital = new Vector2(36.3f, 33.5f), CapitalName = "Damascus", Last = 74, MonthSeconds = 14f,
                EndText = "It is March 1193. Salah al-Din has died in Damascus. He had given so much away that he left almost no money. Your country still stands.",
                Story = new[]
                {
                    (3, "The broken truce", "Early 1187. Reynald of Chatillon attacked a peaceful caravan, even though there was a truce. Salah al-Din swore to punish him.", 0.1f),
                    (6, "Hattin", "4 July 1187. Salah al-Din kept the Crusader army away from water on a hot summer day, then beat it on the Horns of Hattin.", 0.2f),
                    (9, "Jerusalem", "October 1187. Jerusalem gave up after a short siege. Salah al-Din let its people leave in peace, and many who could not pay were set free anyway.", 0.1f),
                    (11, "Tyre holds", "Conrad of Montferrat arrived by ship just in time and held the city of Tyre. It became the base of the Crusaders.", -0.05f),
                    (31, "Acre", "August 1189. The Crusaders surrounded Acre, and Salah al-Din surrounded them. The siege lasted almost two years.", 0.05f),
                    (54, "Richard the Lionheart", "June 1191. King Richard of England arrived with a big fleet. A month later Acre gave up.", -0.1f),
                    (56, "Arsuf", "September 1191. Richard beat Salah al-Din's army at Arsuf. It is said that when Richard was sick, Salah al-Din sent him fruit and snow from the mountains.", 0f),
                    (68, "Peace", "September 1192. The two great enemies made peace. Pilgrims could visit Jerusalem again, and the Crusaders kept the coast.", 0f),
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
            new Legend(LegendWorlds.Of1391)
            {
                Id = "timur", Name = "Tamerlane", Nation = "UZB",
                About = "Timur limps from an old wound, but he has never lost a battle. From Samarkand he wants to rule the whole world of Genghis Khan.",
                Rivals = new[] { "GOL", "TUR" },
                RivalTips = new[] { "Big and rich, and the steppe is wide. Your Khan was once Timur's friend. He comes for you first.", "The Thunderbolt Sultan has a fast and strong army. Timur comes for you last." },
                Power = new[] { 1.9f, 1.7f }, ComesAfter = new[] { 5, 115 },
                Reach = 40f, Capital = new Vector2(66.97f, 39.65f), CapitalName = "Samarkand", Last = 169, MonthSeconds = 6.3f,
                EndText = "It is February 1405. Timur has died of a fever on the road to China, and your country still stands.",
                Story = new[]
                {
                    (3, "Into the steppe", "1391. Timur led his army for months across the empty steppe to find Tokhtamysh, the Khan of the Golden Horde. Food ran so short that his soldiers hunted on the way.", 0.1f),
                    (5, "The river Kondurcha", "June 1391. Timur finally caught the Golden Horde, and beat it in a battle that lasted three days.", 0.15f),
                    (51, "The river Terek", "April 1395. Timur beat Tokhtamysh again, then burned the rich trading cities of the Golden Horde. It never became strong again.", 0.15f),
                    (95, "Delhi", "December 1398. Timur crossed into India and beat the Sultan of Delhi, even though the Sultan had war elephants in armour.", 0.15f),
                    (115, "Sivas", "August 1400. Timur turned west and took Sivas, a city of the Ottoman Sultan Bayezid, who was called the Thunderbolt.", 0.1f),
                    (121, "Ibn Khaldun", "January 1401. Outside Damascus, the great historian Ibn Khaldun met Timur and talked with him about history and kings. He wrote down everything he saw.", 0.05f),
                    (138, "Ankara", "July 1402. Timur and Sultan Bayezid met near Ankara with two huge armies. Some of Bayezid's men changed sides, and Bayezid was taken prisoner.", 0.25f),
                    (166, "To China", "At the end of 1404, Timur set out with 200,000 men to conquer Ming China, in the middle of winter.", 0f),
                },
            },
            new Legend(LegendWorlds.Of1453)
            {
                Id = "mehmed", Name = "Mehmed the Conqueror", Nation = "TUR",
                About = "He is twenty-one and speaks many languages. He has one dream: the great city that nobody has taken for a thousand years.",
                Rivals = new[] { "BYZ", "HUN" },
                RivalTips = new[] { "One great city with the strongest walls in the world, but very few soldiers. Hold out!", "Hunyadi is a great general, and Belgrade is a strong castle on the Danube." },
                Power = new[] { 0.5f, 1f }, Courage = new[] { 80f, 20f }, ComesAfter = new[] { 3, 42 },
                Reach = 25f, Capital = new Vector2(26.55f, 41.68f), CapitalName = "Edirne", Last = 104, MonthSeconds = 10f,
                EndText = "It is the end of 1461. The last pieces of old Rome are gone, and your country still stands.",
                Story = new[]
                {
                    (2, "The great cannon", "Early 1453. A cannon maker called Orban built a giant gun for the Sultan. It took about sixty oxen to pull it, and it threw huge stone balls.", 0.1f),
                    (3, "Ships over the hills", "April 1453. A great chain closed the harbour of Constantinople. So Mehmed's men pulled about seventy ships over the hills on greased logs, and put them in the water behind the chain.", 0.1f),
                    (4, "Constantinople", "29 May 1453. After 53 days, the walls that had stood for a thousand years were broken. The last emperor, Constantine, fell fighting. Mehmed was only 21.", 0.15f),
                    (42, "Belgrade", "July 1456. John Hunyadi broke the siege of Belgrade. Church bells rang at noon for this battle, and in many places they still do.", -0.15f),
                    (77, "Serbia", "In 1459 the last Serbian lands became part of the Ottoman Empire.", 0.1f),
                    (103, "Trebizond", "August 1461. The last Greek empire, at Trebizond on the Black Sea, gave up to Mehmed.", 0.05f),
                },
            },
            new Legend(LegendWorlds.Of1568)
            {
                Id = "nobunaga", Name = "Oda Nobunaga", Nation = "ODA",
                About = "When he was young, people called him the Fool of Owari. Now his gunners and his clever plans are uniting a Japan torn apart by a hundred years of war.",
                Rivals = new[] { "TAK", "MOR" },
                RivalTips = new[] { "The best riders in Japan, led by Takeda Shingen. He waits for the right moment.", "Lords of the west and of the sea. He comes for you last, with everything." },
                Power = new[] { 0.65f, 0.6f }, Courage = new[] { 35f, 35f }, ComesAfter = new[] { 44, 100 },
                Reach = 9f, Capital = new Vector2(136.76f, 35.42f), CapitalName = "Gifu", Last = 166, MonthSeconds = 6.3f,
                EndText = "It is June 1582. At the temple of Honno-ji, Nobunaga's own general Akechi Mitsuhide turned against him, and Nobunaga died. Your country still stands.",
                Story = new[]
                {
                    (1, "Into Kyoto", "October 1568. Nobunaga marched into Kyoto, the capital, and made Ashikaga Yoshiaki the new Shogun.", 0.1f),
                    (10, "Guns from far away", "Portuguese traders had brought guns to Japan. Nobunaga bought thousands of them and trained his foot soldiers to use them.", 0.1f),
                    (21, "The river Ane", "July 1570. Nobunaga and his friend Tokugawa Ieyasu beat the Azai and Asakura clans by the river Ane.", 0.1f),
                    (28, "Mikatagahara", "January 1573. The great Takeda Shingen beat Tokugawa in the snow. A few months later Shingen died, and his army went home.", 0f),
                    (45, "Nagashino", "June 1575. Behind wooden fences, Nobunaga's gunners fired in turns, and the famous Takeda riders fell. Guns had changed war in Japan.", 0.2f),
                    (54, "Azuchi Castle", "1576. Nobunaga built Azuchi Castle, with a tower seven floors high, painted in gold.", 0.05f),
                    (163, "The end of the Takeda", "Spring 1582. Oda armies marched into the mountains of Kai, and the Takeda clan was gone.", 0.1f),
                    (164, "The castle in the lake", "Nobunaga's general Hideyoshi built a dam around the castle of Takamatsu and flooded it.", 0.05f),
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
