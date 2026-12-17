using System.Collections.Generic;

namespace Wars
{
    /// <summary>A thing people can know how to make. Two things put together can give a new one.</summary>
    public class Thing
    {
        public string Name, A, B, About;
        public int Step;       // 0 = found in nature
        public int Weapon;     // how strong soldiers are with it
        public bool WorldFirst; // nobody in the world has it yet
    }

    /// <summary>Everything that can be invented in "From Zero", and what makes it.</summary>
    public static class Inventions
    {
        public static readonly List<Thing> All = new List<Thing>();
        private static readonly Dictionary<string, Thing> byName = new Dictionary<string, Thing>();
        public static readonly string[] Nature = { "Water", "Fire", "Wood", "Stone", "Sand", "Seeds", "Wind" };

        static Inventions()
        {
            foreach (string n in Nature) Add(n, null, null, "Found in nature.");
            Add("Iron", null, null, "You found it in the ground.");
            Add("Coal", null, null, "You found it in the ground.");
            Add("Oil", null, null, "You found it in the ground.");
            Add("Gold", null, null, "You found it in the ground.");

            Add("Tools", "Stone", "Wood", "All work goes faster.");
            Add("Glass", "Sand", "Fire", "Windows make people happy, and it sells well.");
            Add("Bricks", "Stone", "Fire", "Buildings cost less.");
            Add("Bread", "Seeds", "Fire", "More food from every farm.");
            Add("Herbs", "Seeds", "Water", "Sick people get better.");
            Add("Paper", "Wood", "Water", "Scientists learn faster.");
            Add("Canal", "Water", "Stone", "Much more food.");
            Add("Bow", "Wood", "Wind", "Your first weapon.", 8);
            Add("Iron bars", "Iron", "Fire", "The start of many things.");
            Add("Wheel", "Tools", "Wood", "Traders come more often.");
            Add("Sword", "Iron bars", "Stone", "A real weapon.", 16);
            Add("Shield", "Iron bars", "Wood", "You lose fewer soldiers.", 4);
            Add("Greenhouse", "Glass", "Seeds", "Farms work even in the desert and in the ice.");
            Add("Medicine", "Herbs", "Glass", "People live longer, and more children are born.");
            Add("Books", "Paper", "Iron bars", "Printed books: scientists learn much faster.");
            Add("Steam", "Water", "Fire", "Hot water can push things.");
            Add("Gunpowder", "Coal", "Sand", "It goes boom!");
            Add("Steel", "Iron bars", "Coal", "Strong buildings and strong machines.");
            Add("Steam engine", "Steam", "Iron bars", "Miners and builders work much faster.");
            Add("Guns", "Steel", "Gunpowder", "Swords are out of date now.", 34);
            Add("Electricity", "Steam engine", "Wheel", "Power for everything.");
            Add("Lamp", "Electricity", "Glass", "Light at night: people are happy and work more.");
            Add("Fuel", "Oil", "Fire", "Machines drink it.");
            Add("Motor", "Fuel", "Steam engine", "Machines that move.");
            Add("Truck", "Motor", "Wheel", "Trade brings more money.");
            Add("Radio", "Electricity", "Iron bars", "The whole world can hear you.");
            Add("Water machine", "Electricity", "Water", "Makes clean water out of salt water.");
            Add("Tank", "Truck", "Guns", "Now you can design your own tank!", 54);
            Add("Ship", "Steel", "Water", "Trade and soldiers over the sea.");
            Add("Wings", "Wood", "Wheel", "Lighter than you think.");
            Add("Aircraft", "Wings", "Motor", "You rule the sky.", 64);
            Add("Chip", "Electricity", "Sand", "Yes, computers are made of sand!");
            Add("Computer", "Chip", "Lamp", "Scientists learn at double speed.");
            Add("Solar panel", "Chip", "Glass", "Free power from the sun.");
            Add("Rocket", "Gunpowder", "Fuel", "Straight up!");
            Add("Missile", "Rocket", "Computer", "It flies by itself. Use it wisely.", 76);
            Add("Satellite", "Rocket", "Radio", "You see the whole world from above. Spies are caught less.");
            Add("Phone", "Radio", "Computer", "Everybody talks to everybody.");
            Add("Drone", "Aircraft", "Computer", "An aircraft without a pilot.", 82);
            Add("Robot", "Computer", "Motor", "Robots do the hard work.");
            Add("Air shield", "Missile", "Satellite", "Enemy missiles can't reach you.", 86);
            Add("Super medicine", "Medicine", "Computer", "It heals almost everything. Nobody else has it!", 0, true);
            Add("Star power", "Solar panel", "Gold", "Clean power for the whole world. Nobody else has it!", 0, true);
            Add("Flying city", "Robot", "Aircraft", "Houses in the sky. Nobody else has it!", 0, true);
            Add("Space plane", "Rocket", "Aircraft", "Around the world in an hour. Nobody else has it!", 88, true);

            foreach (var t in All) t.Step = StepOf(t, 0);
        }

        private static void Add(string name, string a, string b, string about, int weapon = 0, bool first = false)
        {
            var t = new Thing { Name = name, A = a, B = b, About = about, Weapon = weapon, WorldFirst = first };
            All.Add(t);
            byName[name] = t;
        }

        private static int StepOf(Thing t, int deep) => t.A == null || deep > 20 ? 0 : 1 + System.Math.Max(StepOf(byName[t.A], deep + 1), StepOf(byName[t.B], deep + 1));

        public static Thing Find(string name) => name != null && byName.TryGetValue(name, out var t) ? t : null;

        public static Thing Mix(string a, string b) => All.Find(t => t.A != null && (t.A == a && t.B == b || t.A == b && t.B == a));
    }
}
