using System.Collections.Generic;

namespace Wars
{
    /// <summary>The historic years the player can choose. See Era for how land is written.</summary>
    public static partial class History
    {
        // Flags drawn by FlagLibrary.
        private const string
            Empire = "draw:h 111111 FFFFFF DD0000",
            Habsburg = "draw:h 111111 FFCC00",
            AustriaHungary = "draw:h C8102E FFFFFF 2E7D3A",
            Soviet = "draw:h CC0000;star FFD700 .2 .72 .16;sickle FFD700 .2 .4 .13",
            Qing = "draw:h F6C915;wave 1E5AA8;disc D62718 .8 .72 .1",
            FiveStripes = "draw:h DF1B12 FFB600 01639D FFFFFF 111111",
            OldSpain = "draw:h FFFFFF;saltire B5121B .09",
            Prussia = "draw:h 111111 FFFFFF 111111",
            Mughal = "draw:h 0B6B3A;disc FFD34D .5 .5 .22",
            Yugoslavia = "draw:h 1B4F9C FFFFFF D2232A",
            RedYugoslavia = "draw:h 1B4F9C FFFFFF D2232A;star D2232A .5 .5 .3",
            EastGermany = "draw:h 111111 DD0000 FFCE00;disc DD0000 .5 .5 .24;star FFCE00 .5 .5 .16",
            OldPersia = "draw:h 239F40 FFFFFF DA0000;disc E8B429 .5 .5 .12",
            OldEgypt = "draw:h 0B7A3B;moon FFFFFF .45 .5 .3 0B7A3B;star FFFFFF .62 .5 .1",
            Ethiopia = "draw:h 078930 FCDD09 DA121A",
            Dominion = "draw:h C8102E;canton gb",
            SouthAfrica = "draw:h FF7F00 FFFFFF 00247D",
            SouthVietnam = "draw:h FFCD00;bar DA251D .5 .06;bar DA251D .34 .06;bar DA251D .66 .06",
            Papal = "draw:v FFD700 FFFFFF",
            Venice = "draw:h 9B1B1B;disc E9B93A .42 .5 .22;bar E9B93A .08 .05;bar E9B93A .92 .05",
            Korea = "draw:h FFFFFF;disc CD2E3A .5 .5 .25",
            Rhine = "draw:h 1E7A46 FFFFFF 4A90D9",
            Maratha = "draw:h F28C28",
            Sikh = "draw:h F2A900;disc 1B2A6B .5 .5 .2",
            Arab = "draw:h 111111 FFFFFF 1C7C3C;tri C8102E",
            Siam = "draw:h C8102E;disc FFFFFF .5 .5 .24",
            Burma = "draw:h FFFFFF;disc C98A1B .5 .5 .26",
            Vietnam = "draw:h FFD100;disc D62718 .5 .5 .2",
            Steppe = "draw:h 3D9BC1;disc FFE14D .5 .5 .2",
            Bukhara = "draw:h 1C7C3C;moon FFD34D .3 .5 .2 1C7C3C",
            Khiva = "draw:h 111111 1C7C3C",
            Savoy = "draw:h C8102E;cross FFFFFF .5 .16",
            Italy = "draw:v 009246 FFFFFF CE2B37",
            Serbia = "draw:h C6363C 0C4076 FFFFFF",
            Tibet = "draw:h 2B4C9B D62718 2B4C9B D62718 2B4C9B D62718;tri FFFFFF;disc F6C915 .5 .62 .14",
            Hawaii = "draw:h FFFFFF C8102E 1B4F9C FFFFFF C8102E 1B4F9C FFFFFF;canton gb",
            Yemen = "draw:h C8102E;bar FFFFFF .5 .1",
            Nejd = "draw:v FFFFFF 1C7C3C 1C7C3C 1C7C3C",
            Java = "draw:h C8102E;moon FFFFFF .5 .5 .28 C8102E",
            Funj = "draw:h F2C14E 1C7C3C",
            Kongo = "draw:h C8102E;cross FFD34D .5 .14",
            RoyalPortugal = "draw:h FFFFFF;disc C8102E .5 .5 .28;disc FFFFFF .5 .5 .18;disc 1B4F9C .5 .5 .1",
            OldPoland = "draw:h C8102E FFFFFF C8102E;disc C8102E .5 .5 .12",
            OldOttoman = "draw:h C8102E;disc 1C7C3C .5 .5 .34;moon FFD34D .5 .5 .23 1C7C3C",
            Native = "draw:h B5482A F3E3C3 2B7A78 F3E3C3 B5482A";

        public static readonly Dictionary<string, string> Groups = new Dictionary<string, string>
        {
            ["$FRENCH_AFRICA"] = "DZA TUN MAR SEN MLI MRT GIN CIV BFA NER BEN TCD CAF COG GAB MDG DJI COM",
            ["$FRENCH_ISLANDS"] = "NCL PYF WLF SPM BLM MAF ATF",
            ["$INDOCHINA"] = "VNM LAO KHM",
            ["$BRITISH_AFRICA"] = "SDN SDS GHA NGA SLE GMB KEN UGA ZMB ZWE MWI BWA LSO SWZ SOL",
            ["$BRITISH_ISLANDS"] = "JAM TTO BRB BHS BLZ GUY GRD LCA VCT DMA ATG KNA AIA MSR VGB CYM TCA BMU FLK SGS SHN MUS SYC MDV MLT GIB FJI SLB KIR TUV TON VUT NRU PCN IOT IMN JEY GGY",
            ["$RAJ"] = "IND PAK BGD MMR LKA KAS",
            ["$BRITISH_ASIA"] = "MYS SGP BRN HKG KWT BHR QAT ARE OMN YEM@44.55,12,46.5,13.95 YEM@46.5,12,54,20",
            ["$BRITISH_1939"] = "GBR $BRITISH_AFRICA TZA $BRITISH_ISLANDS $RAJ $BRITISH_ASIA CYP CYN ISR PSX JOR",
            ["$FRENCH_1939"] = "$FRENCH_AFRICA TGO CMR SYR LBN $FRENCH_ISLANDS $INDOCHINA",
            ["$SOVIETS"] = "RUS UKR BLR $SOVIET_SOUTH",
            ["$PORTUGUESE"] = "AGO MOZ GNB CPV STP TLS MAC",
            ["$SPANISH_AFRICA"] = "SAH GNQ",
            ["$DUTCH"] = "IDN SUR ABW CUW SXM",
            ["$SOVIET_SOUTH"] = "GEO ARM AZE KAZ UZB TKM KGZ TJK",
            ["$YUGOSLAVS"] = "SRB KOS MKD MNE BIH HRV SVN",
            ["$TRANSYLVANIA"] = "ROU@20,45.65,26.08,46.7 ROU@20,46.7,24.8,47.9 ROU@20,45.1,22.1,45.7",
            ["$GALICIA"] = "UKR@23,48,25.9,50 UKR=Chernivtsi POL=Lesser_Poland_Voivodeship+Podkarpackie_Voivodeship",
            ["$KALININGRAD"] = "RUS=Kaliningrad",
            ["$PRUSSIAN_POLAND"] = "POL=Silesian_Voivodeship+Lower_Silesian_Voivodeship+Opole_Voivodeship+Lubusz_Voivodeship+West_Pomeranian_Voivodeship+Pomeranian_Voivodeship+Warmian-Masurian_Voivodeship",
            ["$GERMAN_POLAND_1939"] = "POL=Lower_Silesian_Voivodeship+Opole_Voivodeship+Lubusz_Voivodeship+West_Pomeranian_Voivodeship+Warmian-Masurian_Voivodeship",
            ["$ALSACE"] = "FRA=Moselle+Bas-Rhin+Haut-Rhin",
            ["$KARS"] = "TUR=Kars+Ardahan+Artvin+Iğdır",
            ["$SOUTH_TYROL"] = "ITA=Trentino-South_Tyrol+Trentino+Trieste+Gorizia",
            ["$LOMBARDY"] = "ITA=Milan+Monza_and_Brianza+Pavia+Cremona+Lodi+Como+Lecco+Varese+Novara+Sondrio",
            ["$VOJVODINA"] = "SRB@18.5,44.95,21.3,46.2",
            ["$LEVANT"] = "SYR LBN ISR PSX JOR IRQ KWT",
            ["$HEJAZ"] = "SAU=Tabuk+Makkah+'Asir+Al-Baha+Al_Madinah",
            ["$AMUR"] = "RUS=Amur+Jewish+Khabarovsk_Krai+Primorsky_Krai+Sakhalin",
            ["$MANCHURIA"] = "CHN=Heilongjiang+Jilin+Liaoning",
            ["$OCCUPIED_CHINA"] = "CHN=Hebei+Beijing+Tianjin+Shandong+Shanxi+Jiangsu+Shanghai+Zhejiang+Anhui",
            ["$GERMAN_PACIFIC"] = "FSM PLW MHL MNP",
            ["$EAST_GERMANY"] = "DEU=Brandenburg+Berlin+Saxony+Saxony-Anhalt+Thuringia+Mecklenburg-Western_Pomerania",
            ["$SPANISH_AMERICA"] = "MEX GTM HND SLV NIC CRI PAN COL VEN ECU PER BOL CHL CUB PRI DOM TTO",
            ["$THIRTEEN"] = "USA=Maine+New_Hampshire+Massachusetts+Rhode_Island+Connecticut+New_York+New_Jersey+Pennsylvania+Delaware+Maryland+Virginia+West_Virginia+North_Carolina+South_Carolina+Vermont USA@-77.5,38.5,-76.5,39.2",
            ["$SPANISH_WEST"] = "USA=Texas+New_Mexico+Arizona+California+Utah+Nevada+Colorado+Florida",
        };

        private const string OldLands =
            "KEN:Maasai Lands;UGA:Buganda;RWA:Rwanda;BDI:Burundi;ZWE:Rozvi Empire;ZMB:Lunda Empire;MWI:Maravi;TZA:Swahili Coast;SOM:Somali Lands;SOL:Isaaq Lands;DJI:Afar Lands;" +
            "NAM:Herero Lands;BWA:Tswana Lands;LSO:Basotho;SWZ:Swazi;CIV:Kong Empire;BFA:Mossi Kingdoms;MLI:Bambara Empire;MRT:Trarza;SEN:Jolof;GMB:Wuli;GIN:Futa Jallon;SLE:Temne Lands;LBR:Grain Coast;TGO:Ewe Lands;" +
            "CAF:Zande Lands;CMR:Mandara;SDS:Shilluk Kingdom;GAB:Orungu;COG:Loango;TCD:Wadai;NER:Agadez;GHA:Ashanti Empire;BEN:Dahomey;NGA:Oyo Empire;MDG:Merina Kingdom;SAH:Sahrawi Lands;ERI:Medri Bahri;GNB:Kaabu;" +
            "NZL:Maori Lands;AUS:Aboriginal Lands;PNG:Papua;LKA:Kandy;BRN:Brunei Sultanate;MYS:Malay Sultanates;NPL:Gorkha;BTN:Bhutan;GUY:Guiana;BLZ:Maya Lands;TWN:Taiwan;ZAF:Xhosa Lands;FLK:Falkland Islands;" +
            "FJI:Fiji;QAT:Qatar;BHR:Bahrain;ARE:Trucial Coast;KWT:Kuwait;URY:Charrua Lands;PRY:Guarani Lands;SGP:Temasek;HKG:Canton Islands";

        // Most of these peoples had no flag like the ones of today, so these are made from their own colours and signs.
        private const string OldFlags =
            "KEN:h 111111 B5121B 111111;disc FFFFFF .5 .5 .2;disc B5121B .5 .5 .11|" +
            "UGA:v 1B4F9C FFFFFF 1B4F9C;disc B5732A .5 .5 .16|" +
            "RWA:v C8102E FAD201 1C7C3C|" +
            "BDI:h C8102E 1C7C3C C8102E;saltire FFFFFF .06;disc FFFFFF .5 .5 .22;disc 8B5A2B .5 .5 .13|" +
            "ZWE:h 111111 F2C14E 8B1A1A|" +
            "ZMB:h 1C7C3C;disc F28C28 .5 .5 .25|" +
            "MWI:h C8102E;disc F28C28 .5 0 .6;disc FFD34D .5 0 .35|" +
            "TZA:v B5121B B5121B 1C7C3C|" +
            "SOM:h 4A90D9;moon FFFFFF .5 .5 .26 4A90D9|" +
            "SOL:h 1C7C3C FFFFFF C8102E|" +
            "DJI:h 4A90D9 FFFFFF 1C7C3C|" +
            "NAM:h C8102E 111111 C8102E;disc FFFFFF .5 .5 .13|" +
            "BWA:h 6DA9D2 FFFFFF 111111 FFFFFF 6DA9D2|" +
            "LSO:h 1B4F9C FFFFFF 1C7C3C;disc 8B5A2B .5 .5 .13|" +
            "SWZ:h 1B4F9C F2C14E 8B1A1A F2C14E 1B4F9C|" +
            "CIV:h F28C28 FFFFFF F28C28;moon 1C7C3C .5 .5 .14 FFFFFF|" +
            "BFA:v 8B1A1A FFFFFF 8B1A1A;disc 111111 .5 .5 .15|" +
            "MLI:v 1C7C3C F2C14E 1C7C3C|" +
            "MRT:h 1C7C3C;moon F2C14E .5 .5 .25 1C7C3C|" +
            "SEN:h F2C14E 1C7C3C F2C14E;star C8102E .5 .5 .16|" +
            "GMB:h 1B4F9C F2C14E 1B4F9C|" +
            "GIN:h FFFFFF 1C7C3C|" +
            "SLE:h 1C7C3C FFFFFF 4A90D9|" +
            "LBR:v F2C14E 1C7C3C F2C14E|" +
            "TGO:h 1C7C3C F2C14E C8102E F2C14E 1C7C3C|" +
            "CAF:v 8B1A1A F2C14E 111111|" +
            "CMR:v 1C7C3C C8102E F2C14E|" +
            "SDS:h 111111 FFFFFF 1C7C3C;tri 1B4F9C|" +
            "GAB:h 1C7C3C F2C14E 1B4F9C|" +
            "COG:v FFFFFF 1B4F9C F2C14E|" +
            "TCD:v 1C7C3C 111111 1C7C3C|" +
            "NER:h F28C28 F7F7F2 F28C28;disc C8102E .5 .5 .14|" +
            "GHA:h F2C14E 111111 1C7C3C;disc F2C14E .5 .5 .13|" +
            "BEN:h FFFFFF;disc 1B4F9C .5 .5 .28;star F2C14E .5 .5 .18|" +
            "NGA:h 8B1A1A F2C14E 1C7C3C;disc FFFFFF .5 .5 .13|" +
            "MDG:v FFFFFF C8102E|" +
            "SAH:h 111111 FFFFFF 1C7C3C;moon C8102E .5 .5 .14 FFFFFF|" +
            "ERI:h 1C7C3C 4A90D9;tri C8102E|" +
            "GNB:h F2C14E 1C7C3C C8102E|" +
            "NZL:h 111111 C8102E;bar FFFFFF .5 .14|" +
            "AUS:h 111111 B5121B;disc FFD34D .5 .5 .25|" +
            "PNG:v 111111 C8102E;star F2C14E .5 .5 .22|" +
            "LKA:h 8B1A1A;disc F2C14E .5 .5 .22;star 8B1A1A .5 .5 .14;bar F2C14E .04 .08;bar F2C14E .96 .08|" +
            "BRN:h F7E017;moon C8102E .5 .5 .22 F7E017|" +
            "MYS:h FFFFFF F2C14E 111111|" +
            "NPL:h C8102E;bar 1B4F9C .03 .06;bar 1B4F9C .97 .06;moon FFFFFF .36 .5 .17 C8102E;disc FFFFFF .66 .5 .13|" +
            "BTN:h F2C14E F28C28;disc FFFFFF .5 .5 .18|" +
            "GUY:h 1C7C3C;tri F2C14E|" +
            "BLZ:v C8102E 111111 F2C14E FFFFFF;disc 1C7C3C .5 .5 .18|" +
            "TWN:h 4A90D9;disc F2C14E .5 .5 .22|" +
            "ZAF:h FFFFFF 111111 FFFFFF;disc C8102E .5 .5 .13|" +
            "FLK:h 1B4F9C FFFFFF 1B4F9C|" +
            "FJI:h 4A90D9;saltire FFFFFF .05;disc 8B5A2B .5 .5 .16|" +
            "QAT:v FFFFFF 8D1B3D 8D1B3D|" +
            "BHR:v FFFFFF C8102E C8102E|" +
            "ARE:h FFFFFF C8102E FFFFFF|" +
            "KWT:h C8102E;moon FFFFFF .35 .5 .2 C8102E|" +
            "URY:h FFFFFF 4A90D9 FFFFFF;disc F2C14E .5 .5 .15|" +
            "PRY:h C8102E FFFFFF 1B4F9C;disc 1C7C3C .5 .5 .14|" +
            "SGP:v C8102E FFFFFF C8102E|" +
            "HKG:h 1B4F9C C8102E;disc FFFFFF .5 .5 .16";

        private const string Flags1962 =
            "AFG:v 111111 C8102E 1C7C3C;disc FFFFFF .5 .5 .14|" +
            "MMR:h C8102E;box 1B2A6B .22 .75 .44 .5;star FFFFFF .22 .75 .18|" +
            "COD:h 1B4F9C;star F2C14E .5 .5 .3|" +
            "RWA:v C8102E FAD201 1C7C3C|" +
            "LAO:h C8102E;disc FFFFFF .5 .5 .24|" +
            "MRT:h 1C7C3C;moon FFD34D .45 .5 .26 1C7C3C;star FFD34D .62 .5 .1|" +
            "BFA:h 111111 FFFFFF C8102E";

        public static readonly List<Era> Eras = new List<Era> { Of1520(), Of1683(), Of1756(), Of1812(), Of1870(), Of1914(), Of1939(), Of1941(), Of1945(), Of1950(), Of1962(), Of1990(), OfToday() };

        internal static Dictionary<string, string> Names(string text)
        {
            var names = new Dictionary<string, string>();
            foreach (string pair in text.Split(';')) names[pair.Substring(0, 3)] = pair.Substring(4);
            return names;
        }

        // "KEN:h 111111|UGA:v FFFFFF": which flag each country had, for FlagPainter.
        private static Dictionary<string, string> Flags(string text)
        {
            var flags = new Dictionary<string, string>();
            foreach (string pair in text.Split('|')) flags[pair.Substring(0, 3)] = "draw:" + pair.Substring(4);
            return flags;
        }

        private static Era Of1683() => new Era
            {
                Year = 1683, Month = 7, Title = "The Ottoman Empire", PeopleShare = 0.075, MoneyPerMillion = 450, Range = 7f, OldNames = Names(OldLands), Flags = Flags(OldFlags),
                About = "The Ottoman army stands before Vienna. Sultans, kings and emperors share the world.",
                Friends = new[] { "AUT POL VNC PAP", "GBR PRT", "TUR FRA" },
                Wars = new[] { (0, "TUR", "AUT"), (5, "FRA", "ESP"), (14, "RUS", "TUR") },
            }
            .Add("TUR", "Ottoman Empire", OldOttoman, 30, 17, 180, 62, "TUR GRC BGR SRB KOS MKD MNE ALB BIH ROU HUN MDA UKR=Odessa+Kherson+Mykolaiv+Zaporizhzhia+Vinnytsia+Khmelnytskyi RUS=Sevastopol+Autonomous_Republic_of_Crimea+Krasnodar_Krai+Republic_of_Adygea HRV@17,45,19.6,46 $LEVANT EGY LBY TUN DZA $HEJAZ CYP CYN GEO ERI")
            .Add("AUT", "Habsburg Empire", Habsburg, 8, 8, 90, 60, "AUT CZE SVK SVN HRV@14.9,45.1,17,46.6 HUN@16,46.2,18.05,48 POL=Lower_Silesian_Voivodeship+Opole_Voivodeship+Silesian_Voivodeship HRV=Primorje-Gorski+Lika-Senj")
            .Add("DEU", "German States", Empire, 11, 10, 50, 48, "DEU")
            .Add("PRU", "Brandenburg-Prussia", Prussia, 1.6, 1.8, 35, 62, "DEU=Brandenburg+Berlin+Saxony-Anhalt POL=Warmian-Masurian_Voivodeship $KALININGRAD")
            .Add("ITA", "Italian States", "draw:h FFFFFF;cross C8102E .5 .16", 2.5, 3, 12, 40, "ITA")
            .Add("VNC", "Venice", Venice, 2.4, 3.2, 28, 52, "ITA@11,45,13.95,46.6 ITA=Brescia+Bergamo HRV=Istria+Zadar+Šibenik-Knin+Split-Dalmatia+Dubrovnik-Neretva GRC=Ionian_Islands")
            .Add("SAV", "Savoy", Savoy, 1.5, 1.6, 15, 50, "ITA@6.5,43.8,8.55,46.2")
            .Add("TUS", "Tuscany", "draw:h C8102E FFFFFF C8102E", 1, 1.3, 8, 42, "ITA=Florence+Siena+Pisa+Livorno+Grosseto+Arezzo+Prato+Pistoia+Lucca+Massa-Carrara")
            .Add("PAP", "Papal States", Papal, 2.2, 2.4, 10, 36, "ITA=Rome+Viterbo+Rieti+Perugia+Terni+Frosinone+Latina+Ancona+Macerata+Fermo+Ascoli_Piceno+Pesaro_and_Urbino+Rimini+Forlì-Cesena+Ravenna+Ferrara+Bologna VAT SMR")
            .Add("ESP", "Spanish Empire", OldSpain, 22, 14, 110, 50, "ESP BEL LUX GIB USA=Navassa_Island $SPANISH_AMERICA ARG URY PRY PHL GUM MNP $SPANISH_WEST $LOMBARDY ITA@13.8,40,19,42.35 ITA@11,36,18,40 ITA@8,38.5,10,41.3 ITA=Teramo+L'Aquila")
            .Add("PRT", "Portuguese Empire", RoyalPortugal, 4.5, 2.8, 30, 46, "PRT BRA $PORTUGUESE IND=Goa")
            .Add("FRA", "Kingdom of France", "draw:h F7F7F2;disc E3B23C .3 .68 .09;disc E3B23C .7 .68 .09;disc E3B23C .5 .3 .09", 21.5, 20, 200, 68, "FRA HTI CAN=Quebec+New_Brunswick+Nova_Scotia+Prince_Edward_Island USA=Louisiana+Illinois+Michigan+Wisconsin+Arkansas+Mississippi LCA DMA GRD")
            .Add("GBR", "England", "draw:h FFFFFF;cross C8102E .5 .18", 9, 10.7, 45, 60, "GBR IRL IMN JEY GGY $THIRTEEN CAN=Newfoundland_and_Labrador JAM BRB BHS BMU ATG KNA MSR AIA VGB CYM TCA SHN")
            .Add("DNK", "Denmark-Norway", null, 1.6, 1.9, 35, 55, "DNK NOR ISL GRL FRO VIR")
            .Add("SWE", "Swedish Empire", null, 2.7, 2.6, 65, 66, "SWE FIN ALD EST LVA POL=West_Pomeranian_Voivodeship")
            .Add("POL", "Poland-Lithuania", OldPoland, 9, 6, 70, 58, "POL=Masovian_Voivodeship+Łódź_Voivodeship+Lublin_Voivodeship+Podlaskie_Voivodeship+Lesser_Poland_Voivodeship+Podkarpackie_Voivodeship+Greater_Poland_Voivodeship+Kuyavian-Pomeranian_Voivodeship+Pomeranian_Voivodeship+Świętokrzyskie_Voivodeship+Lubusz_Voivodeship LTU BLR UKR=Volyn+Rivne+Zhytomyr+Lviv+Ternopil+Ivano-Frankivsk+Cherkasy+Kirovohrad+Zakarpattia+Chernivtsi")
            .Add("RUS", "Tsardom of Russia", null, 14, 9, 140, 50, "RUS@28,49,180,82 RUS=Chukotka_Autonomous_Okrug+Rostov+Volgograd+Astrakhan+Republic_of_Kalmykia+Stavropol_Krai+Republic_of_Dagestan+Chechen_Republic+Republic_of_Ingushetia+Kabardino-Balkaria+Karachay-Cherkess_Republic+Republic_of_North_Ossetia-Alania+Russia UKR=Chernihiv+Sumy+Kharkiv+Poltava+Kyiv+Luhansk+Donetsk+Dnipropetrovsk")
            .More("SWE", "RUS=Leningrad+Saint_Petersburg")
            .Add("IRN", "Safavid Persia", "draw:h 1C7C3C;disc FFD34D .5 .5 .24", 9, 5.5, 70, 50, "IRN AZE ARM AFG")
            .Add("IND", "Mughal Empire", Mughal, 130, 80, 320, 50, "IND PAK BGD KAS")
            .Add("MHR", "Maratha Kingdom", Maratha, 12, 7, 90, 56, "IND=Maharashtra+Tamil_Nadu")
            .More("PRT", "IND=Goa")
            .Add("CHN", "Qing Empire", Qing, 130, 80, 360, 56, "CHN TWN $AMUR")
            .Add("TIB", "Tibet", Tibet, 1.2, 0.6, 12, 34, "CHN=Tibet")
            .Add("DZU", "Dzungar Khanate", "draw:h 1D7874 F2C14E", 1.5, 0.8, 70, 56, "CHN=Xinjiang")
            .Add("MNG", "Khalkha Mongols", "draw:h 2B6CB0;disc FFFFFF .5 .5 .2", 0.7, 0.4, 40, 48, "MNG")
            .Add("JPN", "Tokugawa Japan", null, 28, 15, 180, 60, "JPN")
            .Add("KOR", "Joseon", Korea, 9, 5, 50, 44, "KOR PRK")
            .Add("VNM", "Dai Viet", Vietnam, 5, 2.6, 60, 48, "VNM")
            .Add("THA", "Ayutthaya", Siam, 3, 1.8, 45, 46, "THA")
            .Add("LAO", "Lan Xang", "draw:h C8102E;disc FFFFFF .5 .5 .2", 0.7, 0.3, 12, 36, "LAO")
            .Add("KHM", "Cambodia", null, 1, 0.5, 14, 34, "KHM")
            .Add("MMR", "Burma", Burma, 4, 2, 50, 46, "MMR")
            .Add("IDN", "Mataram Sultanate", Java, 8, 4.2, 45, 42, "IDN")
            .Add("NLD", "Dutch Republic", null, 2.5, 4.8, 60, 66, "NLD SUR CUW ABW SXM LKA ZAF=Western_Cape IDN=Jakarta+Banten+West_Java+Maluku+North_Maluku+South_Sulawesi")
            .Add("KAZ", "Kazakh Khanate", Steppe, 2, 0.9, 60, 48, "KAZ KGZ")
            .Add("UZB", "Bukhara", Bukhara, 2.5, 1.2, 40, 44, "UZB TJK")
            .Add("TKM", "Khiva", Khiva, 0.8, 0.4, 20, 42, "TKM")
            .Add("MAR", "Morocco", "draw:h C1272D", 4, 2, 70, 50, "MAR")
            .Add("OMN", "Oman", "draw:h C8102E", 0.6, 0.5, 18, 50, "OMN ARE")
            .Add("SAU", "Arabian Tribes", Arab, 1.5, 0.6, 24, 38, "SAU=Eastern+Northern_Borders+Al-Jowf+Najran+Jazan+Riyadh+Al-Qassim+Ha'il")
            .Add("YEM", "Yemen", Yemen, 2.5, 1, 22, 42, "YEM")
            .Add("ETH", "Ethiopian Empire", Ethiopia, 3, 1.2, 45, 46, "ETH")
            .Add("SDN", "Funj Sultanate", Funj, 3, 1, 28, 40, "SDN")
            .Add("KAN", "Kanem-Bornu", "draw:h 1C7C3C F2C14E", 4, 1.6, 40, 44, "TCD NER")
            .Add("COD", "Kongo", Kongo, 5, 1.6, 36, 38, "COD COG")
            .Add("NAT", "Native American Nations", Native, 2.5, 0.9, 45, 34, "USA=Ohio+Indiana+Kentucky+Tennessee+Alabama+Georgia+Missouri+Iowa+Minnesota+North_Dakota+South_Dakota+Nebraska+Kansas+Oklahoma+Montana+Wyoming+Idaho+Oregon+Alaska USA@-125,45.6,-117,49.1")
            .Add("CAN", "First Nations", "draw:v 111111 F2C14E C8102E FFFFFF", 0.6, 0.3, 18, 32, "CAN=Ontario+Manitoba+Saskatchewan+Alberta+British_Columbia+Yukon+Northwest_Territories+Nunavut")
            .Add("HAW", "Hawaii", "draw:h FFD34D C8102E", 0.25, 0.1, 6, 34, "USA@-180,-5,-150,30 USA=Wake_Island");

        internal static Era Of1812() => new Era
            {
                Year = 1812, Month = 6, Title = "Napoleon's wars", PeopleShare = 0.125, MoneyPerMillion = 600, Range = 8f, OldNames = Names(OldLands), Flags = Flags(OldFlags),
                About = "Napoleon rules half of Europe and marches on Russia. Britain rules the seas.",
                Friends = new[] { "FRA ITA NAP RHN POL DNK CHE", "GBR ESP PRT CAN", "GBR RUS", "GBR SIC", "RUS SWE" },
                Wars = new[] { (0, "FRA", "GBR"), (0, "FRA", "RUS"), (1, "USA", "CAN"), (9, "PRU", "FRA") },
            }
            .Add("FRA", "French Empire", null, 44, 42, 600, 80, "FRA BEL NLD LUX MCO DEU=Rhineland-Palatinate+Saarland+Free_Hanseatic_Bremen+Hamburg ITA@6.5,43.8,9.2,46.2 ITA@9.6,41.3,12.75,44.25 SVN HRV=Istria+Zadar+Šibenik-Knin+Split-Dalmatia+Dubrovnik-Neretva+Primorje-Gorski+Lika-Senj ITA=Rieti SEN VAT")
            .Add("ITA", "Kingdom of Italy", Italy, 6.5, 7, 70, 58, "$LOMBARDY ITA@10,44.3,14,47 ITA=Brescia+Bergamo+Verbano-Cusio-Ossola+Parma+Piacenza+Forlì-Cesena+Rimini+Pesaro_and_Urbino+Ancona+Macerata+Fermo+Ascoli_Piceno+Ravenna SMR")
            .Add("NAP", "Naples", "draw:h 4A90D9 FFFFFF C8102E", 5, 4, 45, 46, "ITA@13,39,19,42.75 ITA@15.9,38,17.5,39.1")
            .Add("SIC", "Sicily", "draw:h FFD34D C8102E", 1.6, 1.4, 14, 42, "ITA@11,36,15.6,38.25")
            .Add("SAR", "Sardinia", Savoy, 0.4, 0.4, 6, 42, "ITA@8,38.5,10,41.3")
            .Add("RHN", "Rhine Confederation", Rhine, 14, 14, 120, 56, "DEU=Bavaria+Baden-Württemberg+Hesse+Thuringia+Saxony+Saxony-Anhalt+Lower_Saxony+North_Rhine-Westphalia+Mecklenburg-Western_Pomerania")
            .Add("PRU", "Prussia", Prussia, 5, 5.5, 70, 68, "DEU=Brandenburg+Berlin $PRUSSIAN_POLAND $KALININGRAD LTU=Klaipėda")
            .Add("POL", "Duchy of Warsaw", null, 4.2, 3.2, 60, 60, "POL=Masovian_Voivodeship+Łódź_Voivodeship+Lublin_Voivodeship+Greater_Poland_Voivodeship+Kuyavian-Pomeranian_Voivodeship+Lesser_Poland_Voivodeship+Świętokrzyskie_Voivodeship")
            .Add("TUR", "Ottoman Empire", null, 25, 22, 200, 50, "TUR GRC BGR SRB KOS MKD MNE ALB BIH ROU $LEVANT EGY CYP CYN $HEJAZ")
            .Add("AUT", "Austrian Empire", Habsburg, 22, 18, 220, 62, "AUT CZE SVK HUN $TRANSYLVANIA $VOJVODINA UKR@23,48,25.9,50 UKR=Chernivtsi POL=Podkarpackie_Voivodeship HRV=Međimurje+Varaždin+Krapina-Zagorje+Zagreb+Sisak-Moslavina+Karlovac+Brod-Posavina+Vukovar-Syrmia+Osijek-Baranja+Požega-Slavonia+Bjelovar-Bilogora+Koprivnica-Križevci+Virovitica-Podravina")
            .Add("RUS", "Russian Empire", null, 42, 36, 560, 68, "RUS@28,42,180,82 RUS=Chukotka_Autonomous_Okrug+Russia UKR@26.45,44,41,53 UKR=Volyn+Rivne BLR LTU=Vilnius+Kaunas+Utena+Alytus+Panevėžys+Šiauliai+Telšiai+Marijampolė+Tauragė LVA EST FIN ALD MDA GEO AZE POL=Podlaskie_Voivodeship USA=Alaska")
            .Add("ESP", "Spanish Empire", "draw:h AA151B F1BF00 F1BF00 AA151B", 25, 20, 150, 48, "ESP $SPANISH_AMERICA PHL GUM MNP $SPANISH_WEST GNQ USA=Navassa_Island")
            .Add("GBR", "British Empire", null, 60, 45, 330, 74, "GBR IRL $BRITISH_ISLANDS BGD IND=West_Bengal+Bihar+Jharkhand+Odisha+Uttar_Pradesh+Andhra_Pradesh+Tamil_Nadu+Kerala+Assam+Meghalaya+Tripura+Karnataka LKA SLE ZAF=Western_Cape+Northern_Cape+Eastern_Cape AUS=New_South_Wales+Tasmania+Victoria+Queensland SUR CUW ABW SXM USA=Oregon+Idaho USA@-125,45.6,-117,49.1")
            .Add("CAN", "British Canada", Dominion, 0.7, 0.8, 22, 58, "CAN")
            .Add("ARG", "United Provinces", "ar", 1.1, 1, 20, 46, "ARG URY PRY")
            .Add("USA", "United States", null, 8, 11, 40, 58, "$THIRTEEN USA=Ohio+Indiana+Illinois+Kentucky+Tennessee+Alabama+Mississippi+Georgia+Missouri+Louisiana+Arkansas+Iowa+Minnesota+Wisconsin+Michigan+North_Dakota+South_Dakota+Nebraska+Kansas+Oklahoma+Montana+Wyoming")
            .Add("HAW", "Hawaii", Hawaii, 0.2, 0.1, 5, 36, "USA@-180,-5,-150,30 USA=Wake_Island")
            .Add("DNK", "Denmark-Norway", null, 2, 2.2, 40, 54, "DNK NOR ISL GRL FRO VIR DEU=Schleswig-Holstein")
            .Add("SWE", "Sweden", null, 2.4, 2.6, 45, 60, "SWE")
            .Add("CHE", "Switzerland", null, 1.8, 2, 20, 60, "CHE LIE")
            .Add("IRN", "Qajar Persia", "draw:h FFFFFF;disc E8B429 .5 .5 .24", 6, 4, 60, 44, "IRN ARM")
            .Add("AFG", "Durrani Empire", "draw:h 1C7C3C FFFFFF 1C7C3C", 6, 3, 70, 46, "AFG PAK KAS")
            .Add("IND", "Maratha Empire", Maratha, 70, 38, 180, 50, "IND=Maharashtra+Madhya_Pradesh+Chhattisgarh+Gujarat+Rajasthan+Haryana+Delhi+Uttarakhand+Dadra_and_Nagar_Haveli_and_Daman_and_Diu+Puducherry+Sikkim+Nagaland+Manipur+Mizoram+Arunachal_Pradesh+Lakshadweep+Andaman_and_Nicobar_Islands")
            .Add("SIK", "Sikh Empire", Sikh, 12, 7, 85, 60, "PAK=Punjab IND=Punjab+Jammu_and_Kashmir+Himachal_Pradesh+Chandigarh+Ladakh")
            .Add("HYD", "Hyderabad", "draw:h F2C14E;disc FFFFFF .5 .5 .24", 12, 6, 40, 42, "IND=Telangana")
            .Add("PRT", "Portuguese Empire", RoyalPortugal, 8, 5, 70, 54, "PRT BRA $PORTUGUESE IND=Goa")
            .Add("CHN", "Qing Empire", Qing, 370, 225, 800, 46, "CHN MNG TWN $AMUR")
            .Add("JPN", "Tokugawa Japan", null, 31, 20.5, 170, 52, "JPN")
            .Add("KOR", "Joseon", Korea, 13, 7.5, 50, 40, "KOR PRK")
            .Add("VNM", "Nguyen Vietnam", Vietnam, 8, 4.4, 80, 50, "VNM")
            .Add("THA", "Siam", Siam, 5, 3, 60, 48, "THA LAO KHM")
            .Add("MMR", "Burma", Burma, 5, 2.6, 70, 48, "MMR")
            .Add("IDN", "East Indies Sultanates", Java, 7, 3.8, 40, 38, "IDN")
            .More("GBR", "IDN=Jakarta+Banten+West_Java+Central_Java+East_Java+Yogyakarta+Maluku+North_Maluku")
            .Add("KAZ", "Kazakh Khanate", Steppe, 2.5, 1.1, 50, 42, "KAZ")
            .Add("KGZ", "Kokand", "draw:h FFFFFF;moon C8102E .5 .5 .25 FFFFFF", 2, 1, 30, 42, "KGZ TJK")
            .Add("UZB", "Bukhara", Bukhara, 2.5, 1.3, 35, 42, "UZB")
            .Add("TKM", "Khiva", Khiva, 0.8, 0.4, 18, 42, "TKM")
            .Add("MAR", "Morocco", "draw:h C1272D", 4.5, 2.5, 50, 44, "MAR")
            .Add("DZA", "Algiers", "draw:h C8102E 1C7C3C F2C14E", 3, 1.6, 30, 44, "DZA")
            .Add("TUN", "Tunis", null, 1.5, 0.9, 16, 42, "TUN")
            .Add("LBY", "Tripoli", "draw:h C8102E 1C7C3C C8102E", 0.8, 0.5, 14, 42, "LBY")
            .Add("SAU", "Emirate of Diriyah", Nejd, 2, 0.9, 40, 48, "SAU=Eastern+Northern_Borders+Al-Jowf+Najran+Jazan+Riyadh+Al-Qassim+Ha'il QAT BHR")
            .Add("OMN", "Oman", "draw:h C8102E", 1, 0.8, 20, 48, "OMN ARE")
            .Add("YEM", "Yemen", Yemen, 2.5, 1.1, 20, 40, "YEM")
            .Add("ETH", "Ethiopian Empire", Ethiopia, 4, 1.6, 45, 44, "ETH ERI")
            .Add("SDN", "Funj Sultanate", Funj, 4, 1.3, 24, 34, "SDN")
            .Add("NGA", "Sokoto Caliphate", "draw:h 1E7A46 FFFFFF", 10, 4, 80, 48, "NGA NER")
            .Add("COD", "Kongo", Kongo, 7, 2, 34, 34, "COD COG")
            .Add("MDG", "Merina Kingdom", "draw:v FFFFFF C8102E", 2, 0.8, 24, 42, "MDG")
            .Add("HTI", "Haiti", null, 0.6, 0.5, 22, 50, "HTI");

        private static Era Of1914() => new Era
            {
                Year = 1914, Month = 7, Title = "World War 1", PeopleShare = 0.22, MoneyPerMillion = 1100, Range = 9f,
                About = "Two big alliances face each other in Europe. One spark can start a world war.",
                Friends = new[] { "DEU AUT TUR", "GBR FRA RUS BEL SRB MNE", "GBR CAN AUS NZL ZAF JPN PRT" },
                Wars = new[] { (1, "AUT", "SRB"), (10, "ITA", "AUT"), (15, "BGR", "SRB"), (33, "USA", "DEU") },
            }
            .Add("DEU", "German Empire", Empire, 78, 245, 850, 88, "DEU $ALSACE $PRUSSIAN_POLAND POL=Greater_Poland_Voivodeship+Kuyavian-Pomeranian_Voivodeship TZA RWA BDI NAM CMR TGO WSM $GERMAN_PACIFIC")
            .Add("AUT", "Austria-Hungary", AustriaHungary, 52, 100, 480, 62, "AUT HUN CZE SVK SVN HRV BIH $GALICIA")
            .Add("TUR", "Ottoman Empire", null, 23, 25, 280, 52, "TUR $LEVANT $HEJAZ YEM")
            .Add("GBR", "British Empire", null, 380, 430, 720, 84, "GBR IRL $BRITISH_AFRICA EGY $BRITISH_ISLANDS $RAJ $BRITISH_ASIA CYP CYN")
            .Add("FRA", "French Empire", null, 85, 165, 800, 80, "FRA $FRENCH_AFRICA $FRENCH_ISLANDS $INDOCHINA")
            .More("DEU", "$ALSACE")
            .Add("RUS", "Russian Empire", null, 170, 235, 1400, 60, "RUS FIN ALD EST LVA LTU BLR MDA $SOVIET_SOUTH UKR@26.45,44,41,53 UKR=Volyn+Rivne POL=Masovian_Voivodeship+Łódź_Voivodeship+Lublin_Voivodeship+Podlaskie_Voivodeship+Świętokrzyskie_Voivodeship $KARS")
            .More("DEU", "$KALININGRAD LTU=Klaipėda")
            .Add("ITA", "Kingdom of Italy", Italy, 38, 97, 350, 58, "ITA LBY ERI SOM SMR VAT")
            .Add("SRB", "Serbia", Serbia, 4.5, 4.6, 200, 66, "SRB KOS MKD")
            .Add("MNE", "Montenegro", Serbia, 0.4, 0.4, 30, 54, "MNE")
            .Add("ROU", "Romania", null, 7.8, 12, 150, 46, "ROU")
            .More("AUT", "$VOJVODINA $TRANSYLVANIA $SOUTH_TYROL")
            .Add("BGR", "Bulgaria", null, 4.7, 7, 180, 60, "BGR")
            .Add("GRC", "Greece", null, 4.8, 8, 110, 50, "GRC")
            .Add("ALB", "Albania", null, 0.8, 0.6, 12, 30, "ALB")
            .Add("BEL", "Belgium", null, 18, 38, 120, 56, "BEL COD")
            .Add("NLD", "Netherlands", null, 55, 70, 120, 56, "NLD $DUTCH")
            .Add("ESP", "Spain", null, 20.5, 42, 140, 48, "ESP $SPANISH_AFRICA")
            .Add("PRT", "Portugal", null, 14, 11, 60, 44, "PRT $PORTUGUESE")
            .Add("DNK", "Denmark", null, 3, 12, 40, 56, "DNK ISL GRL FRO VIR")
            .Add("SWE", "Sweden", null, 5.6, 17.5, 90, 62, "SWE")
            .Add("NOR", "Norway", null, 2.4, 6, 40, 58, "NOR")
            .Add("CHE", "Switzerland", null, 3.9, 16.5, 110, 64, "CHE LIE")
            .Add("USA", "United States", null, 108, 530, 200, 78, "USA PRI PHL GUM ASM")
            .Add("CAN", "Canada", Dominion, 7.9, 35, 60, 70, "CAN")
            .Add("AUS", "Australia", null, 5, 25, 55, 70, "AUS PNG NFK HMD")
            .More("DEU", "PNG@141,-6.5,157,0")
            .Add("NZL", "New Zealand", null, 1.1, 6, 25, 70, "NZL COK NIU")
            .Add("ZAF", "South Africa", Dominion, 6, 10, 40, 60, "ZAF")
            .Add("JPN", "Empire of Japan", null, 70, 85, 320, 70, "JPN KOR PRK TWN")
            .Add("CHN", "Republic of China", FiveStripes, 437, 241, 600, 34, "CHN")
            .Add("TIB", "Tibet", Tibet, 1.5, 0.8, 8, 28, "CHN=Tibet")
            .Add("MNG", "Mongolia", "draw:h F2C14E C8102E", 0.7, 0.4, 12, 32, "MNG")
            .Add("IRN", "Persia", OldPersia, 11, 11, 30, 28, "IRN")
            .Add("AFG", "Afghanistan", "draw:h 222222;disc FFFFFF .5 .5 .2", 5.7, 4, 50, 38, "AFG")
            .Add("THA", "Siam", Siam, 8.7, 7.3, 40, 42, "THA")
            .Add("SAU", "Emirate of Nejd", Nejd, 2, 1.2, 35, 42, "SAU=Eastern+Northern_Borders+Al-Jowf+Najran+Jazan+Riyadh+Al-Qassim+Ha'il")
            .Add("ETH", "Ethiopian Empire", Ethiopia, 8, 4, 100, 44, "ETH")
            .Add("MEX", "Mexico", null, 15, 26, 80, 42, "MEX")
            .Add("BRA", "Brazil", null, 23.7, 19, 70, 44, "BRA")
            .Add("ARG", "Argentina", null, 7.7, 29, 50, 52, "ARG");

        private static Era Of1939() => new Era
            {
                Year = 1939, Flags = Flags("AFG:v 111111 C8102E 1C7C3C;disc FFFFFF .5 .5 .14"), Month = 8, Title = "World War 2 begins", PeopleShare = 0.285, MoneyPerMillion = 1300, Range = 22f,
                About = "Germany is about to attack Poland. Japan is already fighting in China.",
                Friends = new[] { "DEU ITA SVK", "GBR FRA POL", "GBR CAN AUS NZL ZAF", "RUS MNG" },
                Wars = new[] { (0, "JPN", "CHN"), (1, "DEU", "POL"), (3, "RUS", "FIN"), (14, "ITA", "GRC"), (22, "DEU", "RUS"), (28, "JPN", "USA") },
            }
            .Add("DEU", "Germany", Empire, 86, 425, 1400, 92, "DEU AUT CZE $GERMAN_POLAND_1939")
            .Add("SVK", "Slovakia", null, 2.6, 4, 45, 46, "SVK")
            .Add("ITA", "Kingdom of Italy", Italy, 58, 165, 800, 56, "ITA LBY ERI SOM ETH ALB SMR VAT")
            .Add("GBR", "British Empire", null, 480, 560, 900, 82, "$BRITISH_1939")
            .Add("FRA", "French Empire", null, 110, 240, 1000, 70, "FRA $FRENCH_1939")
            .Add("RUS", "Soviet Union", Soviet, 171, 430, 1900, 64, "$SOVIETS")
            .More("DEU", "$KALININGRAD LTU=Klaipėda")
            .Add("POL", "Poland", null, 35, 67, 700, 56, "POL=Masovian_Voivodeship+Łódź_Voivodeship+Lublin_Voivodeship+Podlaskie_Voivodeship+Lesser_Poland_Voivodeship+Podkarpackie_Voivodeship+Greater_Poland_Voivodeship+Kuyavian-Pomeranian_Voivodeship+Pomeranian_Voivodeship+Silesian_Voivodeship+Świętokrzyskie_Voivodeship BLR=Brest+Grodno UKR=Volyn+Rivne+Lviv+Ternopil+Ivano-Frankivsk LTU=Vilnius")
            .Add("FIN", "Finland", null, 3.7, 12.5, 180, 74, "FIN ALD")
            .Add("ROU", "Romania", null, 20, 25, 320, 48, "ROU MDA UKR=Chernivtsi")
            .Add("HUN", "Hungary", null, 9.2, 26, 130, 50, "HUN UKR=Zakarpattia")
            .Add("YUG", "Yugoslavia", Yugoslavia, 15.7, 21, 300, 46, "$YUGOSLAVS")
            .More("ITA", "HRV=Istria")
            .Add("BGR", "Bulgaria", null, 6.4, 10, 140, 48, "BGR")
            .Add("GRC", "Greece", null, 7.2, 19, 180, 54, "GRC")
            .Add("BEL", "Belgium", null, 22, 48, 200, 54, "BEL COD RWA BDI")
            .Add("NLD", "Netherlands", null, 78, 110, 160, 52, "NLD $DUTCH")
            .Add("IRL", "Ireland", null, 2.9, 9, 12, 46, "IRL")
            .Add("ESP", "Spain", null, 26, 53, 350, 46, "ESP $SPANISH_AFRICA")
            .Add("PRT", "Portugal", null, 18, 17, 70, 44, "PRT $PORTUGUESE")
            .Add("DNK", "Denmark", null, 3.9, 21, 30, 50, "DNK ISL GRL FRO")
            .Add("TUR", "Turkey", null, 17, 24, 200, 52, "TUR")
            .Add("USA", "United States", null, 148, 900, 380, 84, "USA PRI PHL GUM ASM VIR")
            .Add("CAN", "Canada", Dominion, 11.3, 55, 80, 72, "CAN")
            .Add("AUS", "Australia", null, 8, 42, 90, 72, "AUS PNG NFK HMD")
            .Add("NZL", "New Zealand", null, 1.6, 10, 30, 70, "NZL COK NIU WSM")
            .Add("ZAF", "South Africa", SouthAfrica, 11, 24, 50, 60, "ZAF NAM")
            .Add("CHN", "Republic of China", "tw", 350, 190, 1600, 38, "CHN")
            .Add("JPN", "Empire of Japan", null, 230, 270, 1100, 80, "JPN KOR PRK TWN $MANCHURIA $OCCUPIED_CHINA $GERMAN_PACIFIC")
            .Add("TIB", "Tibet", Tibet, 1.6, 0.8, 8, 26, "CHN=Tibet")
            .Add("EGY", "Egypt", OldEgypt, 16.5, 18, 30, 36, "EGY")
            .Add("IRQ", "Iraq", Arab, 4, 4, 30, 36, "IRQ")
            .Add("SAU", "Saudi Arabia", null, 3.5, 3, 25, 36, "SAU")
            .Add("IRN", "Iran", OldPersia, 14.5, 19, 110, 36, "IRN")
            .Add("THA", "Thailand", null, 15, 12, 60, 44, "THA");

        private static Era Of1941() => new Era
            {
                Year = 1941, Flags = Flags("AFG:v 111111 C8102E 1C7C3C;disc FFFFFF .5 .5 .14"), Month = 6, Title = "World War 2 at its height", PeopleShare = 0.29, MoneyPerMillion = 1300, Range = 24f,
                About = "Germany holds most of Europe and turns on the Soviet Union. Can you change what happens?",
                Friends = new[] { "DEU ITA SVK ROU HUN BGR FIN HRV", "DEU JPN", "GBR CAN AUS NZL ZAF", "GBR RUS", "RUS MNG" },
                Wars = new[] { (0, "DEU", "GBR"), (0, "DEU", "RUS"), (0, "JPN", "CHN"), (6, "JPN", "USA") },
            }
            .Add("VIC", "Vichy France", "fr", 75, 95, 160, 42, "FRA $FRENCH_1939")
            .Add("DEU", "Germany", Empire, 190, 640, 3400, 92, "DEU AUT CZE POL BEL NLD LUX DNK NOR SRB KOS GRC SVN FRA@-6,46.75,8.6,51.5 FRA=Gironde+Landes+Charente-Maritime+Deux-Sèvres")
            .Add("SVK", "Slovakia", null, 2.6, 4, 50, 46, "SVK")
            .Add("HRV", "Croatia", null, 6.3, 8, 70, 42, "HRV BIH")
            .Add("ITA", "Kingdom of Italy", Italy, 52, 165, 950, 52, "ITA LBY ALB MNE HRV=Istria+Zadar+Split-Dalmatia SMR VAT")
            .Add("ROU", "Romania", null, 16, 21, 480, 50, "ROU")
            .Add("BGR", "Bulgaria", null, 8, 12, 200, 48, "BGR MKD")
            .Add("FIN", "Finland", null, 3.7, 12.5, 400, 76, "FIN ALD")
            .Add("GBR", "British Empire", null, 490, 620, 1900, 82, "$BRITISH_1939 ETH ERI SOM ISL")
            .Add("RUS", "Soviet Union", Soviet, 195, 470, 3600, 66, "$SOVIETS EST LVA LTU MDA")
            .More("DEU", "$KALININGRAD")
            .Add("HUN", "Hungary", null, 14, 30, 200, 50, "HUN UKR=Zakarpattia")
            .Add("IRL", "Ireland", null, 2.9, 9, 12, 46, "IRL")
            .Add("ESP", "Spain", null, 26, 50, 350, 46, "ESP $SPANISH_AFRICA")
            .Add("PRT", "Portugal", null, 18, 17, 70, 44, "PRT $PORTUGUESE")
            .Add("IDN", "Dutch East Indies", "nl", 72, 60, 90, 44, "$DUTCH")
            .Add("COD", "Belgian Congo", "be", 14, 9, 30, 42, "COD RWA BDI")
            .Add("TUR", "Turkey", null, 18, 26, 300, 52, "TUR")
            .Add("USA", "United States", null, 152, 1150, 1400, 86, "USA PRI PHL GUM ASM VIR")
            .Add("CAN", "Canada", Dominion, 11.5, 73, 260, 76, "CAN")
            .Add("AUS", "Australia", null, 8.2, 50, 240, 76, "AUS PNG NFK HMD")
            .Add("NZL", "New Zealand", null, 1.6, 11, 60, 74, "NZL COK NIU WSM")
            .Add("ZAF", "South Africa", SouthAfrica, 11.4, 27, 120, 62, "ZAF NAM")
            .Add("CHN", "Republic of China", "tw", 350, 190, 2400, 40, "CHN")
            .Add("JPN", "Empire of Japan", null, 240, 290, 1700, 84, "JPN KOR PRK TWN $MANCHURIA $OCCUPIED_CHINA CHN=Hainan $GERMAN_PACIFIC")
            .Add("TIB", "Tibet", Tibet, 1.6, 0.8, 8, 26, "CHN=Tibet")
            .Add("EGY", "Egypt", OldEgypt, 17, 19, 40, 36, "EGY")
            .Add("IRQ", "Iraq", Arab, 4, 4, 30, 34, "IRQ")
            .Add("SAU", "Saudi Arabia", null, 3.6, 3, 25, 36, "SAU")
            .Add("IRN", "Iran", OldPersia, 15, 20, 120, 36, "IRN")
            .Add("THA", "Thailand", null, 15.5, 12.5, 80, 46, "THA");

        private static Era Of1945() => new Era
            {
                Year = 1945, Flags = Flags("AFG:v 111111 C8102E 1C7C3C;disc FFFFFF .5 .5 .14"), Month = 9, Title = "After World War 2", PeopleShare = 0.295, MoneyPerMillion = 1200, Range = 40f,
                About = "The great war is over and the world is tired. Two giants, America and the Soviet Union, look at each other.",
                Friends = new[] { "USA GBR FRA CAN AUS NZL BEL NLD", "RUS POL YUG CZE ROU BGR HUN ALB MNG PRK GDR", "USA CHN" },
                Wars = new[] { (9, "YUG", "GRC"), (57, "PRK", "KOR") },
            }
            .Add("USA", "United States", null, 146, 1645, 3000, 94, "USA PRI GUM ASM VIR PHL $GERMAN_PACIFIC")
            .Add("RUS", "Soviet Union", Soviet, 170, 400, 4000, 86, "$SOVIETS EST LVA LTU MDA")
            .Add("GBR", "British Empire", null, 520, 640, 1800, 82, "$BRITISH_1939 LBY ERI SOM")
            .Add("FRA", "French Empire", null, 108, 160, 600, 62, "FRA $FRENCH_AFRICA TGO CMR $FRENCH_ISLANDS $INDOCHINA")
            .Add("DEU", "West Germany", null, 47, 180, 60, 50, "DEU")
            .Add("GDR", "East Germany", "draw:h 111111 DD0000 FFCE00;bar FFFFFF .5 .04", 19, 55, 40, 48, "$EAST_GERMANY")
            .Add("ITA", "Italy", null, 45, 92, 160, 42, "ITA SMR VAT")
            .Add("POL", "Poland", null, 24, 45, 300, 52, "POL")
            .Add("CZE", "Czechoslovakia", null, 14, 40, 140, 52, "CZE SVK")
            .Add("YUG", "Yugoslavia", RedYugoslavia, 15.5, 18, 450, 60, "$YUGOSLAVS")
            .Add("ALB", "Albania", null, 1.1, 0.9, 40, 42, "ALB")
            .Add("ROU", "Romania", null, 16, 18, 200, 44, "ROU")
            .Add("JPN", "Japan", null, 72, 100, 90, 44, "JPN")
            .Add("KOR", "South Korea", null, 18, 12, 50, 40, "KOR")
            .Add("PRK", "North Korea", null, 9, 8, 80, 48, "PRK")
            .Add("CHN", "Republic of China", "tw", 530, 220, 3200, 46, "CHN TWN")
            .Add("TIB", "Tibet", Tibet, 1.6, 0.8, 8, 26, "CHN=Tibet")
            .Add("BEL", "Belgium", null, 25, 50, 80, 54, "BEL COD RWA BDI")
            .Add("NLD", "Netherlands", null, 80, 55, 140, 50, "NLD $DUTCH")
            .Add("IRL", "Ireland", null, 2.9, 9, 12, 46, "IRL")
            .Add("ESP", "Spain", null, 27, 60, 350, 46, "ESP $SPANISH_AFRICA")
            .Add("PRT", "Portugal", null, 19, 18, 70, 44, "PRT $PORTUGUESE")
            .Add("DNK", "Denmark", null, 4.2, 22, 30, 54, "DNK GRL FRO")
            .Add("FIN", "Finland", null, 3.8, 14, 60, 66, "FIN ALD")
            .Add("CAN", "Canada", Dominion, 12, 85, 250, 76, "CAN")
            .Add("AUS", "Australia", null, 7.4, 52, 200, 74, "AUS PNG NRU NFK HMD")
            .Add("NZL", "New Zealand", null, 1.7, 12, 50, 72, "NZL COK NIU WSM")
            .Add("ZAF", "South Africa", SouthAfrica, 12, 32, 80, 60, "ZAF NAM")
            .Add("ETH", "Ethiopian Empire", Ethiopia, 15, 8, 70, 40, "ETH")
            .Add("EGY", "Egypt", OldEgypt, 19, 22, 50, 40, "EGY")
            .Add("IRQ", "Iraq", Arab, 4.8, 6, 35, 36, "IRQ")
            .Add("IRN", "Iran", OldPersia, 16, 22, 90, 38, "IRN")
            .Add("TUR", "Turkey", null, 19, 26, 400, 56, "TUR");

        private static Era Of1962() => new Era
            {
                Year = 1962, Flags = Flags(Flags1962), Month = 10, Title = "The Cold War", PeopleShare = 0.39, MoneyPerMillion = 1700, Range = 999f,
                About = "Soviet missiles are in Cuba, and the whole world holds its breath.",
                Friends = new[] { "USA GBR FRA DEU ITA CAN BEL NLD LUX DNK NOR ISL PRT GRC TUR", "RUS POL GDR CZE HUN ROU BGR MNG", "RUS CUB", "USA JPN", "USA KOR", "USA TWN", "USA SVM", "CHN PRK", "CHN VNM", "USA AUS NZL", "EGY SYR", "USA PHL" },
                Wars = new[] { (0, "VNM", "SVM"), (1, "CHN", "IND"), (35, "PAK", "IND"), (56, "ISR", "EGY") },
            }
            .Add("USA", "United States", null, 187, 2220, 2800, 96, "USA PRI GUM ASM VIR $GERMAN_PACIFIC")
            .Add("RUS", "Soviet Union", Soviet, 221, 915, 3600, 92, "$SOVIETS EST LVA LTU MDA")
            .Add("GBR", "United Kingdom", null, 95, 510, 430, 84, "GBR KEN ZMB ZWE MWI BWA LSO SWZ GMB $BRITISH_ISLANDS SGP BRN HKG BHR QAT ARE OMN MYS=Sabah+Sarawak+Labuan YEM=Hadhramaut+Al_Mahrah+Lahij+'Adan+Abyan+Shabwah+Ad_Dali'")
            .Add("JAM", "Jamaica", null, 1.6, 4.5, 2, 30, "JAM")
            .Add("TTO", "Trinidad and Tobago", null, 0.9, 4.5, 2, 30, "TTO")
            .Add("FRA", "France", null, 47.5, 380, 700, 82, "FRA DJI COM $FRENCH_ISLANDS")
            .Add("DEU", "West Germany", null, 56, 610, 400, 80, "DEU")
            .Add("GDR", "East Germany", EastGermany, 17, 95, 130, 72, "$EAST_GERMANY")
            .Add("ITA", "Italy", null, 51, 345, 400, 62, "ITA")
            .Add("POL", "Poland", null, 30, 107, 270, 62, "POL")
            .Add("CZE", "Czechoslovakia", null, 14, 95, 200, 66, "CZE SVK")
            .Add("YUG", "Yugoslavia", RedYugoslavia, 19, 63, 300, 60, "$YUGOSLAVS")
            .Add("CHN", "China", null, 665, 430, 2700, 60, "CHN")
            .Add("TWN", "Taiwan", null, 11.5, 20, 550, 60, "TWN")
            .Add("JPN", "Japan", null, 95, 430, 240, 66, "JPN")
            .Add("KOR", "South Korea", null, 26.5, 34, 600, 60, "KOR")
            .Add("PRK", "North Korea", null, 11.5, 13, 340, 60, "PRK")
            .Add("VNM", "North Vietnam", null, 17, 13, 280, 68, "VNM")
            .Add("SVM", "South Vietnam", SouthVietnam, 15, 14, 220, 44, "VNM@104,8,110,16.95")
            .Add("IND", "India", null, 455, 380, 800, 54, "IND KAS")
            .Add("PAK", "Pakistan", null, 105, 70, 260, 52, "PAK BGD")
            .Add("IDN", "Indonesia", null, 98, 100, 350, 48, "IDN")
            .Add("MYS", "Malaya", null, 7.5, 13, 20, 46, "MYS=Perlis+Kedah+Kelantan+Perak+Penang+Selangor+Negeri_Sembilan+Melaka+Johor+Pahang+Terengganu+Kuala_Lumpur+Putrajaya")
            .Add("PRT", "Portugal", null, 22, 40, 120, 52, "PRT $PORTUGUESE")
            .Add("ESP", "Spain", null, 31, 125, 340, 52, "ESP $SPANISH_AFRICA")
            .Add("NLD", "Netherlands", null, 12.5, 110, 140, 62, "NLD SUR ABW CUW SXM")
            .Add("DNK", "Denmark", null, 4.7, 45, 46, 62, "DNK GRL FRO")
            .Add("ETH", "Ethiopian Empire", Ethiopia, 24, 15, 70, 42, "ETH ERI")
            .Add("SOM", "Somalia", null, 2.9, 3, 10, 36, "SOM SOL")
            .Add("SDN", "Sudan", "draw:h 1B4F9C F2C14E 1C7C3C", 12, 11, 18, 38, "SDN SDS")
            .Add("EGY", "Egypt", "draw:h C8102E FFFFFF 111111;star 1C7C3C .36 .5 .13;star 1C7C3C .64 .5 .13", 27, 40, 180, 54, "EGY")
            .Add("SYR", "Syria", "draw:h 1C7C3C FFFFFF 111111;star C8102E .25 .5 .12;star C8102E .5 .5 .12;star C8102E .75 .5 .12", 4.8, 11, 70, 48, "SYR")
            .Add("ISR", "Israel", null, 2.3, 13, 130, 76, "ISR")
            .Add("JOR", "Jordan", null, 1.7, 3, 45, 48, "JOR")
            .Add("IRN", "Iran", OldPersia, 23, 55, 200, 48, "IRN")
            .Add("IRQ", "Iraq", "draw:v 111111 FFFFFF 1C7C3C;star C8102E .5 .5 .26;disc F2C14E .5 .5 .1", 7.2, 21, 80, 46, "IRQ")
            .Add("YEM", "North Yemen", "draw:h C8102E FFFFFF 111111;star 1C7C3C .5 .5 .14", 5.4, 5, 20, 38, "YEM=Sa'dah+Hajjah+Al_Jawf+Al_Hudaydah+Ta'izz+Ma'rib+Sanaa+Raymah+Al_Bayda'+'Amran+Ibb+Al_Mahwit+Dhamar")
            .Add("ZAF", "South Africa", SouthAfrica, 18, 65, 40, 62, "ZAF NAM")
            .Add("AUS", "Australia", null, 10.7, 95, 60, 72, "AUS PNG NRU NFK HMD")
            .Add("NZL", "New Zealand", null, 2.5, 24, 15, 68, "NZL COK NIU")
            .Add("CAN", "Canada", Dominion, 18.6, 170, 125, 78, "CAN")
            .Add("CUB", "Cuba", null, 7.3, 14, 200, 58, "CUB")
            .Add("CYP", "Cyprus", null, 0.6, 1.3, 5, 40, "CYP CYN");

        // Only the armies are written here, in rough numbers. No war is on at the start.
        private static Era OfToday() => new Era
            {
                Year = Cities.Today, Month = 1, Title = "The world today", PeopleShare = 1, MoneyPerMillion = 12000, Range = 999f,
                About = "Today's borders, today's armies. What happens next is up to you.",
                Friends = new[] { "USA GBR FRA DEU ITA CAN", "POL DEU", "GBR POL", "ESP PRT FRA", "BEL NLD LUX DEU", "NOR SWE FIN DNK", "GRC FRA", "TUR AZE", "USA JPN", "USA KOR", "USA AUS NZL", "RUS BLR", "CHN PRK", "CHN PAK", "SAU ARE KWT BHR", "SAU EGY", "BRA ARG", "EST LVA LTU POL" },
            }
            .Add("USA", "United States of America", null, 0, 0, 1300, 96, "")
            .Add("CHN", "China", null, 0, 0, 2000, 86, "")
            .Add("RUS", "Russia", null, 0, 0, 1300, 80, "")
            .Add("IND", "India", null, 0, 0, 1450, 72, "")
            .Add("PRK", "North Korea", null, 0, 0, 1200, 56, "")
            .Add("KOR", "South Korea", null, 0, 0, 500, 78, "")
            .Add("JPN", "Japan", null, 0, 0, 240, 78, "")
            .Add("PAK", "Pakistan", null, 0, 0, 650, 64, "")
            .Add("IRN", "Iran", null, 0, 0, 600, 60, "")
            .Add("TUR", "Turkey", null, 0, 0, 400, 72, "")
            .Add("UKR", "Ukraine", null, 0, 0, 800, 72, "")
            .Add("EGY", "Egypt", null, 0, 0, 440, 64, "")
            .Add("VNM", "Vietnam", null, 0, 0, 480, 60, "")
            .Add("IDN", "Indonesia", null, 0, 0, 400, 58, "")
            .Add("BRA", "Brazil", null, 0, 0, 360, 60, "")
            .Add("GBR", "United Kingdom", null, 0, 0, 145, 82, "")
            .Add("FRA", "France", null, 0, 0, 200, 82, "")
            .Add("DEU", "Germany", null, 0, 0, 182, 76, "")
            .Add("ITA", "Italy", null, 0, 0, 165, 70, "")
            .Add("POL", "Poland", null, 0, 0, 210, 70, "")
            .Add("ESP", "Spain", null, 0, 0, 120, 68, "")
            .Add("GRC", "Greece", null, 0, 0, 140, 64, "")
            .Add("ISR", "Israel", null, 0, 0, 170, 80, "")
            .Add("SAU", "Saudi Arabia", null, 0, 0, 250, 62, "")
            .Add("IRQ", "Iraq", null, 0, 0, 190, 50, "")
            .Add("SYR", "Syria", null, 0, 0, 80, 40, "")
            .Add("TWN", "Taiwan", null, 0, 0, 170, 70, "")
            .Add("AUS", "Australia", null, 0, 0, 58, 76, "")
            .Add("CAN", "Canada", null, 0, 0, 65, 72, "")
            .Add("MEX", "Mexico", null, 0, 0, 220, 52, "")
            .Add("COL", "Colombia", null, 0, 0, 260, 54, "")
            .Add("ARG", "Argentina", null, 0, 0, 75, 50, "")
            .Add("DZA", "Algeria", null, 0, 0, 130, 56, "")
            .Add("MAR", "Morocco", null, 0, 0, 195, 55, "")
            .Add("NGA", "Nigeria", null, 0, 0, 140, 46, "")
            .Add("ETH", "Ethiopia", null, 0, 0, 160, 46, "")
            .Add("ZAF", "South Africa", null, 0, 0, 70, 56, "")
            .Add("THA", "Thailand", null, 0, 0, 360, 56, "")
            .Add("MMR", "Myanmar", null, 0, 0, 200, 46, "")
            .Add("KAZ", "Kazakhstan", null, 0, 0, 40, 48, "");
    }
}
