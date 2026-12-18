namespace Wars
{
    /// <summary>More years to join: 1520, 1756, 1870, 1950 and 1990.</summary>
    public static partial class History
    {
        private const string
            HolyRoman = "draw:h F2C14E;disc 111111 .5 .5 .28",
            Moscow = "draw:h B5121B;disc F2C14E .5 .5 .22",
            Castile = "draw:h FFFFFF;saltire B5121B .09",
            OldFrance = "draw:h 1F3A93;disc F2C14E .3 .66 .1;disc F2C14E .7 .66 .1;disc F2C14E .5 .3 .1",
            Ming = "draw:h B5121B;disc F2C14E .5 .5 .24",
            Safavid = "draw:h 1C7C3C;disc FFD34D .5 .5 .24",
            Aztec = "draw:h 2B7A78;disc F2C14E .5 .5 .26;disc B5121B .5 .5 .12",
            Inca = "draw:h B5121B F28C28 F2C14E 1C7C3C 4A90D9 5B2A86",
            Iraq1990 = "draw:h C8102E FFFFFF 111111;star 1C7C3C .3 .5 .1;star 1C7C3C .5 .5 .1;star 1C7C3C .7 .5 .1";

        // Order inside a year matters: a country later in the list takes land from the ones before it.

        private static Era Of1520() => new Era
            {
                Year = 1520, Month = 9, Title = "The age of empires", PeopleShare = 0.058, MoneyPerMillion = 430, Range = 6f, OldNames = Names(OldLands), Flags = Flags(OldFlags),
                About = "Suleiman becomes sultan, Charles V rules half of Europe, and Spanish ships reach Mexico.",
                Friends = new[] { "ESP AUT DEU", "HUN POL", "GBR ESP", "TUR CRM" },
                Wars = new[] { (0, "ESP", "AZT"), (8, "FRA", "ESP"), (10, "TUR", "HUN"), (67, "AFG", "IND") },
            }
            .Add("NAT", "Native American Nations", Native, 2, 0.5, 40, 30, "USA CAN")
            .Add("MEX", "Peoples of Mexico", Native, 2, 0.6, 30, 32, "MEX")
            .Add("AZT", "Aztec Empire", Aztec, 6, 2.4, 120, 50, "MEX@-101,16,-96,21")
            .Add("GTM", "Maya City-States", "draw:h 1C7C3C F2C14E", 1.5, 0.5, 30, 36, "GTM BLZ HND SLV MEX=Yucatán+Quintana_Roo+Campeche+Chiapas+Tabasco")
            .Add("COL", "Chibcha Lands", Native, 1.5, 0.4, 20, 30, "COL VEN NIC CRI")
            .Add("PER", "Inca Empire", Inca, 10, 4, 150, 54, "PER ECU BOL CHL@-75,-36,-66,-17 ARG@-70,-33,-64,-22")
            .Add("CHL", "Mapuche Lands", Native, 1, 0.2, 20, 30, "CHL@-76,-56,-66,-36 ARG URY PRY")
            .Add("BRA", "Peoples of the Amazon", Native, 2, 0.3, 30, 24, "BRA GUY SUR FRA=French_Guiana")
            .Add("POL", "Poland-Lithuania", OldPoland, 7, 4, 60, 56, "POL LTU BLR UKR")
            .Add("TUR", "Ottoman Empire", OldOttoman, 13, 9, 150, 72, "TUR GRC BGR SRB KOS MKD MNE ALB BIH SYR LBN ISR PSX JOR EGY $HEJAZ ROU=Tulcea+Constanța")
            .Add("CRM", "Crimean Khanate", "draw:h 3B6EA8;disc F2C14E .5 .5 .22", 0.5, 0.3, 30, 52, "RUS=Sevastopol+Autonomous_Republic_of_Crimea UKR=Kherson+Zaporizhzhia+Mykolaiv+Odessa")
            .Add("WAL", "Wallachia", "draw:h 3B6EA8 F2C14E", 0.6, 0.3, 14, 44, "ROU=Mehedinți+Dolj+Olt+Teleorman+Giurgiu+Călărași+Ialomița+Brăila+Buzău+Prahova+Dâmbovița+Argeș+Vâlcea+Gorj+Ilfov+Bucharest")
            .Add("MOL", "Moldavia", "draw:h B5121B;disc F2C14E .5 .5 .22", 0.5, 0.2, 14, 46, "MDA ROU=Botoșani+Iași+Vaslui+Galați+Suceava+Neamț+Bacău+Vrancea UKR=Chernivtsi")
            .Add("HUN", "Bohemia and Hungary", "draw:h B5121B FFFFFF B5121B FFFFFF B5121B FFFFFF B5121B FFFFFF", 5, 3, 60, 50, "HUN SVK CZE HRV $TRANSYLVANIA $VOJVODINA UKR=Zakarpattia SRB=Belgrade ROU=Satu_Mare+Arad+Bihor+Timiș+Caraș-Severin+Maramureș")
            .Add("AUT", "Habsburg Austria", Habsburg, 1.5, 1.4, 25, 56, "AUT SVN ITA=Trentino-South_Tyrol+Trentino+Trieste+Gorizia")
            .Add("DEU", "Holy Roman Empire", HolyRoman, 12, 8, 70, 50, "DEU POL=West_Pomeranian_Voivodeship+Lubusz_Voivodeship+Lower_Silesian_Voivodeship+Opole_Voivodeship")
            .More("HUN", "POL=Lower_Silesian_Voivodeship+Opole_Voivodeship+Silesian_Voivodeship")
            .Add("CHE", "Swiss Confederacy", "draw:h C8102E;cross FFFFFF .5 .14", 0.8, 0.7, 25, 64, "CHE LIE")
            .Add("FRA", "Kingdom of France", OldFrance, 15, 11, 80, 64, "FRA MCO $LOMBARDY ITA=Novara")
            .Add("ESP", "Spain of Charles V", Castile, 8, 7, 100, 66, "ESP BEL LUX NLD CUB PRI DOM HTI JAM PAN ITA@13.8,40,19,42.35 ITA@11,36,18,40 ITA@8,38.5,10,41.3 ITA=Teramo+L'Aquila LBY=Tripoli_District DZA=Oran MLT GIB")
            .Add("PRT", "Kingdom of Portugal", RoyalPortugal, 1.3, 1.6, 20, 56, "PRT CPV STP IND=Goa MYS=Melaka MAR=Grand_Casablanca")
            .Add("GBR", "Kingdom of England", "draw:h FFFFFF;cross C8102E .5 .18", 2.8, 2.4, 30, 56, "GBR IRL IMN JEY GGY")
            .Add("SCO", "Kingdom of Scotland", "draw:h 2B6CB0;saltire FFFFFF .1", 0.6, 0.4, 14, 48, "GBR@-8,55.28,0,61")
            .Add("DNK", "Kalmar Union", "draw:h F2C14E;cross B5121B .5 .14", 2, 1.4, 30, 54, "DNK NOR SWE FIN ALD ISL GRL FRO DEU=Schleswig-Holstein")
            .Add("PRU", "Teutonic Prussia", "draw:h FFFFFF;cross 111111 .5 .14", 0.4, 0.3, 12, 50, "POL=Warmian-Masurian_Voivodeship $KALININGRAD")
            .Add("LVA", "Livonian Order", "draw:h FFFFFF;cross C8102E .5 .14", 0.6, 0.4, 12, 50, "LVA EST")
            .Add("RUS", "Grand Duchy of Moscow", Moscow, 6, 3, 80, 54, "RUS@24,49,62,72 RUS=Republic_of_Mordovia+Penza")
            .Add("SIB", "Khanate of Sibir", "draw:h 2B7A78 F2C14E", 0.5, 0.1, 20, 36, "RUS@60,49,190,83 RUS=Chukotka_Autonomous_Okrug+Russia+Jewish+Primorsky_Krai")
            .Add("KZN", "Khanate of Kazan", "draw:h 2F6B4F;moon FFFFFF .5 .5 .26 2F6B4F", 0.8, 0.4, 30, 48, "RUS=Republic_of_Tatarstan+Chuvash_Republic+Mari_El_Republic+Udmurt_Republic+Ulyanovsk+Bashkortostan+Perm_Krai")
            .Add("AST", "Khanate of Astrakhan", "draw:h 3D9BC1;moon F2C14E .5 .5 .26 3D9BC1", 0.3, 0.2, 20, 44, "RUS=Volgograd+Astrakhan+Republic_of_Kalmykia+Rostov+Saratov+Samara+Orenburg+Stavropol_Krai+Krasnodar_Krai+Republic_of_Adygea+Voronezh+Belgorod RUS=Republic_of_Dagestan+Chechen_Republic+Republic_of_Ingushetia+Kabardino-Balkaria+Karachay-Cherkess_Republic+Republic_of_North_Ossetia-Alania UKR=Donetsk+Luhansk")
            .More("CRM", "RUS=Krasnodar_Krai+Republic_of_Adygea")
            .Add("VNC", "Venice", Venice, 2, 2.6, 30, 56, "ITA@11,45,13.95,46.6 ITA=Brescia+Bergamo HRV=Istria+Zadar+Šibenik-Knin+Split-Dalmatia GRC=Ionian_Islands+Crete CYP CYN")
            .Add("ITA", "Italian States", "draw:h FFFFFF;cross C8102E .5 .16", 3, 3.2, 25, 44, "ITA=Florence+Siena+Pisa+Livorno+Grosseto+Arezzo+Prato+Pistoia+Lucca+Massa-Carrara+Liguria+Savona+Imperia+La_Spezia+Parma+Piacenza+Modena+Reggio_Emilia+Mantua FRA=Haute-Corse+Corse-du-Sud")
            .Add("SAV", "Savoy", Savoy, 0.8, 0.6, 12, 46, "ITA=Aosta+Turin+Cuneo+Asti+Vercelli+Biella+Alessandria FRA=Savoie+Haute-Savoie")
            .Add("PAP", "Papal States", Papal, 1.8, 1.6, 15, 40, "ITA=Rome+Viterbo+Rieti+Perugia+Terni+Frosinone+Latina+Ancona+Macerata+Fermo+Ascoli_Piceno+Pesaro_and_Urbino+Rimini+Forlì-Cesena+Ravenna+Ferrara+Bologna VAT SMR")
            .Add("MAR", "Morocco", "draw:h C1272D", 3, 1.4, 40, 46, "MAR SAH")
            .More("PRT", "MAR=Grand_Casablanca")
            .Add("DZA", "Regency of Algiers", "draw:h C8102E 1C7C3C F2C14E", 1.5, 0.8, 25, 52, "DZA")
            .Add("TUN", "Hafsid Tunis", "draw:h FFFFFF;moon C8102E .5 .5 .26 FFFFFF", 1.2, 0.8, 18, 40, "TUN LBY")
            .More("ESP", "LBY=Tripoli_District DZA=Oran")
            .Add("IRN", "Safavid Persia", Safavid, 6, 4, 90, 60, "IRN AZE ARM IRQ KWT AFG=Herat+Farah+Nimruz")
            .Add("GEO", "Georgian Kingdoms", "draw:h FFFFFF;cross B5121B .5 .16", 0.6, 0.3, 15, 44, "GEO")
            .Add("UZB", "Shaybanid Uzbeks", Bukhara, 2.5, 1.2, 60, 56, "UZB TKM TJK AFG=Balkh+Jowzjan+Samangan+Faryab+Kunduz+Takhar+Badakhshan+Baghlan+Sar-e_Pol")
            .Add("KAZ", "Kazakh Khanate", Steppe, 1, 0.4, 50, 50, "KAZ")
            .Add("MGH", "Moghulistan", "draw:h 2B7A78;disc F2C14E .5 .5 .22", 1, 0.4, 35, 46, "KGZ CHN=Xinjiang")
            .Add("AFG", "Babur's Kabul", "draw:h 1C7C3C;disc FFFFFF .5 .5 .22", 1.5, 0.8, 25, 70, "AFG=Kabul+Kapisa+Parwan+Logar+Maidan_Wardak+Ghazni+Nangarhar+Laghman+Kunar+Nuristan+Bamyan+Paktia+Khost+Paktika+Zabul+Kandahar+Urozgan+Helmand+Ghōr+Badghis PAK=Federally_Administered_Tribal_Areas")
            .Add("IND", "Lodi Sultanate", "draw:h 2F6B4F;bar 111111 .5 .16", 25, 10, 120, 44, "IND PAK=Punjab+Islamabad_Capital_Territory+Khyber_Pakhtunkhwa")
            .Add("SND", "Sindh and Multan", "draw:h F28C28 FFFFFF", 2, 0.8, 25, 40, "PAK=Sindh+Balochistan")
            .Add("KAS", "Kashmir", "draw:h FFFFFF 2B6CB0", 1, 0.5, 12, 40, "KAS IND=Jammu_and_Kashmir+Ladakh PAK=Gilgit-Baltistan+Azad_Kashmir")
            .Add("MEW", "Rajput Kingdoms", "draw:h F28C28;disc 7A1020 .5 .5 .22", 8, 3, 80, 60, "IND=Rajasthan")
            .Add("GUJ", "Gujarat Sultanate", "draw:h B5121B;moon FFFFFF .5 .5 .26 B5121B", 5, 3.5, 50, 48, "IND=Gujarat+Dadra_and_Nagar_Haveli_and_Daman_and_Diu")
            .Add("MLW", "Malwa Sultanate", "draw:h 2F6B4F;disc F2C14E .5 .5 .2", 4, 1.8, 40, 42, "IND=Madhya_Pradesh")
            .Add("BEN", "Bengal Sultanate", "draw:h 2F6B4F;disc FFFFFF .5 .5 .22", 12, 5, 70, 46, "BGD IND=West_Bengal+Bihar+Jharkhand+Tripura")
            .Add("ORI", "Gajapati Kingdom", "draw:h F2C14E 7A1020", 4, 1.6, 40, 46, "IND=Odisha+Chhattisgarh")
            .Add("DEC", "Deccan Sultanates", "draw:h 2F6B4F;star F2C14E .5 .5 .28", 12, 6, 90, 50, "IND=Maharashtra+Telangana+Goa")
            .More("PRT", "IND=Goa")
            .Add("VIJ", "Vijayanagara Empire", "draw:h B5121B;disc F2C14E .5 .5 .24", 18, 9, 150, 58, "IND=Karnataka+Andhra_Pradesh+Tamil_Nadu+Kerala+Puducherry")
            .Add("ASM", "Ahom Kingdom", "draw:h B5121B F2C14E", 1, 0.3, 14, 42, "IND=Assam+Arunachal_Pradesh+Nagaland+Meghalaya+Manipur+Mizoram")
            .Add("LKA", "Kingdom of Kotte", "draw:h F2C14E 7A1020", 0.8, 0.4, 10, 38, "LKA")
            .Add("CHN", "Ming China", Ming, 110, 60, 700, 56, "CHN HKG MAC")
            .More("MGH", "CHN=Xinjiang")
            .Add("TIB", "Tibet", Tibet, 1, 0.4, 10, 30, "CHN=Tibet+Qinghai")
            .Add("MNG", "Northern Yuan", "draw:h 2B6CB0;disc FFFFFF .5 .5 .2", 1.2, 0.5, 70, 60, "MNG CHN=Inner_Mongolia RUS=Republic_of_Buryatia+Tuva_Republic+Zabaykalsky_Krai")
            .Add("JUR", "Jurchen Tribes", "draw:h 2B7A78 F2C14E", 0.6, 0.1, 25, 40, "CHN=Heilongjiang+Jilin RUS=Amur+Jewish+Khabarovsk_Krai+Primorsky_Krai")
            .Add("KOR", "Joseon", Korea, 8, 4, 60, 48, "KOR PRK")
            .Add("JPN", "Sengoku Japan", "draw:h FFFFFF;disc C8102E .5 .5 .28", 15, 7, 300, 56, "JPN")
            .Add("RYU", "Ryukyu Kingdom", "draw:h FFFFFF;disc C8102E .5 .5 .18", 0.1, 0.1, 3, 36, "JPN=Okinawa_Prefecture")
            .Add("TWN", "Formosan Peoples", "draw:h 6B8E23 F2C14E", 0.1, 0, 2, 28, "TWN")
            .Add("VNM", "Dai Viet", Vietnam, 5, 2, 60, 50, "VNM")
            .Add("KHM", "Cambodia", null, 1, 0.4, 15, 34, "KHM VNM@104,8,107,10.8")
            .Add("THA", "Ayutthaya", Siam, 2.5, 1.4, 40, 50, "THA")
            .Add("LAO", "Lan Xang", "draw:h C8102E;disc FFFFFF .5 .5 .2", 0.6, 0.2, 15, 40, "LAO")
            .Add("MMR", "Burmese Kingdoms", Burma, 3, 1.2, 40, 44, "MMR")
            .Add("IDN", "Sultanates of the Islands", Java, 9, 4, 50, 40, "IDN MYS SGP BRN TLS")
            .More("PRT", "MYS=Melaka")
            .Add("PHL", "Barangays of the Philippines", null, 0.8, 0.2, 10, 26, "PHL")
            .Add("SAU", "Arabian Tribes", Arab, 1, 0.3, 20, 36, "SAU=Eastern+Northern_Borders+Al-Jowf+Najran+Jazan+Riyadh+Al-Qassim+Ha'il QAT BHR")
            .Add("OMN", "Oman and Hormuz", "draw:h C8102E", 0.5, 0.4, 12, 42, "OMN ARE")
            .Add("YEM", "Yemen", Yemen, 2, 0.8, 20, 40, "YEM")
            .Add("ETH", "Ethiopian Empire", Ethiopia, 3, 1.2, 60, 48, "ETH ERI")
            .Add("ADL", "Adal Sultanate", "draw:h FFFFFF;moon 1C7C3C .5 .5 .26 FFFFFF", 1, 0.4, 30, 50, "DJI SOL SOM@41,2,52,12")
            .Add("SDN", "Funj Sultanate", Funj, 2, 0.6, 25, 40, "SDN")
            .Add("SNG", "Songhai Empire", "draw:h 2B7A78;disc F2C14E .5 .5 .22", 3, 1.2, 60, 56, "MLI NER@0,12,6,24")
            .Add("KAN", "Kanem-Bornu", "draw:h 1C7C3C F2C14E", 2, 0.6, 30, 44, "TCD NER@6,12,16,24 NGA=Borno_State+Yobe_State")
            .Add("NDO", "Ndongo and the Mbundu", "draw:h 8B1A1A F2C14E", 1, 0.2, 15, 34, "AGO")
            .Add("COD", "Kingdom of Kongo", Kongo, 2.5, 0.6, 30, 40, "AGO@11,-10,17,-5 COD@12,-7,17,-4 COG@11,-5,16,-3.5")
            .Add("ZWE", "Kingdom of Mutapa", "draw:h 1C7C3C;disc F2C14E .5 .5 .22", 1, 0.3, 15, 36, "ZWE MOZ");

        /// <summary>1568: the same world as 1520 a few lifetimes on. Only the world of the Oda Nobunaga legend uses it.</summary>
        internal static Era Of1568World()
        {
            var era = Of1520();
            era.Year = 1568;
            era.Month = 9;
            era.PeopleShare = 0.062;
            era.Drop("AZT").Drop("MEX").Drop("GTM").Drop("PER").Drop("COL").Drop("KZN").Drop("AST").Drop("PRU").Drop("MGH").Drop("MLW").Drop("GUJ").Drop("SND").Drop("KAS").Drop("LVA").Drop("WAL").Drop("MOL")
                .Change("TUR", land: "TUR GRC BGR SRB KOS MKD MNE ALB BIH HRV SYR LBN ISR PSX JOR EGY $HEJAZ ROU HUN@17.5,45.7,21.5,47.8 IRQ KWT YEM LBY DZA MDA UKR=Chernivtsi")
                .Change("HUN", "Royal Hungary", AustriaHungary, 1.5, 1, 30, 48, "SVK HRV@13,44.5,17.3,46.6 HUN@16,46.5,17.5,48 HUN@17.5,47.8,23,48.6")
                .Change("AUT", "Habsburg Austria", null, 4, 3.2, 70, 58, "AUT SVN CZE ITA=Trentino-South_Tyrol+Trentino+Trieste+Gorizia")
                .Add("TRS", "Transylvania", "draw:h 1B4F9C F2C14E C8102E", 1, 0.5, 20, 46, "$TRANSYLVANIA ROU=Satu_Mare+Arad+Bihor+Maramureș")
                .Change("ESP", "Spain of Philip II", null, 30, 14, 150, 70, "ESP BEL LUX NLD $SPANISH_AMERICA HTI JAM PHL MLT GIB $LOMBARDY ITA@13.8,40,19,42.35 ITA@11,36,18,40 ITA@8,38.5,10,41.3 ITA=Teramo+L'Aquila")
                .Change("FRA", land: "FRA MCO")
                .Change("PRT", "Portuguese Empire", null, 1.5, 2.6, 30, 56, "PRT BRA $PORTUGUESE IND=Goa MYS=Melaka")
                .Change("DNK", "Denmark-Norway", "dk", 1.5, 1.2, 30, 54, "DNK NOR ISL GRL FRO DEU=Schleswig-Holstein SWE=Skåne+Blekinge+Halland+Gotland")
                .Add("SWE", "Sweden", "draw:h 1B4F9C;cross F2C14E .4 .14", 1, 0.8, 30, 58, "SWE@11,57.55,25,70 SWE=Kalmar+Kronoberg+Jönköping+Östergötland+Västra_Götaland+Värmland FIN ALD EST")
                .Change("POL", "Poland-Lithuania", null, 8, 5, 60, 56, "POL LTU BLR UKR LVA $KALININGRAD")
                .Change("RUS", "Tsardom of Russia", null, 8, 4, 120, 56, "RUS@24,44,62,72 RUS=Republic_of_Mordovia+Penza+Republic_of_Tatarstan+Chuvash_Republic+Mari_El_Republic+Udmurt_Republic+Ulyanovsk+Bashkortostan+Perm_Krai+Volgograd+Astrakhan+Saratov+Samara")
                .Change("CRM", land: "RUS=Sevastopol+Autonomous_Republic_of_Crimea+Krasnodar_Krai+Republic_of_Adygea+Rostov UKR=Kherson+Zaporizhzhia+Mykolaiv+Odessa+Donetsk+Luhansk")
                .Add("NOG", "Nogai Horde", "draw:h 3D9BC1;moon F2C14E .5 .5 .26 3D9BC1", 0.4, 0.1, 30, 42, "RUS=Orenburg+Republic_of_Kalmykia KAZ=West_Kazakhstan+Atyrau")
                .Change("UZB", "Khanate of Bukhara")
                .Add("YRK", "Yarkent Khanate", "draw:h 2B7A78;disc F2C14E .5 .5 .22", 1, 0.4, 30, 44, "CHN=Xinjiang KGZ")
                .Change("IND", "Mughal Empire", Mughal, 60, 30, 300, 62, "IND PAK KAS")
                .Change("ORI", land: "IND=Odisha")
                .Change("VIJ", "Southern Kingdoms", land: "IND=Karnataka+Tamil_Nadu+Kerala+Puducherry")
                .Change("DEC", land: "IND=Maharashtra+Telangana+Andhra_Pradesh")
                .Change("MMR", "Toungoo Empire", null, 4, 2, 80, 66, "MMR")
                .Change("THA", "Ayutthaya", strength: 40)
                .Change("CHN", land: "CHN HKG")
                .Change("PHL", "Spanish Philippines", Castile)
                .Change("SNG", strength: 48)
                .More("AUT", "POL=Lower_Silesian_Voivodeship+Opole_Voivodeship+Silesian_Voivodeship");
            return era;
        }

        private static Era Of1756() => new Era
            {
                Year = 1756, Month = 8, Title = "The Seven Years' War", PeopleShare = 0.1, MoneyPerMillion = 520, Range = 7.5f, OldNames = Names(OldLands), Flags = Flags(OldFlags),
                About = "Prussia marches into Saxony. Britain and France fight for the world, from Canada to India.",
                Friends = new[] { "PRU GBR HAN PRT", "AUT FRA RUS SWE SAX ESP" },
                Wars = new[] { (0, "PRU", "SAX"), (0, "GBR", "FRA"), (1, "PRU", "AUT"), (10, "GBR", "BNG"), (12, "RUS", "PRU"), (12, "FRA", "PRU"), (13, "SWE", "PRU"), (65, "ESP", "GBR") },
            }
            .Add("NAT", "Native American Nations", Native, 2, 0.5, 40, 34, "USA CAN=Ontario+Manitoba+Saskatchewan+Alberta+British_Columbia+Yukon+Northwest_Territories+Nunavut")
            .Add("TUR", "Ottoman Empire", OldOttoman, 25, 14, 160, 48, "TUR GRC BGR SRB KOS MKD MNE ALB BIH ROU MDA $LEVANT EGY LBY $HEJAZ CYP CYN UKR=Odessa+Mykolaiv")
            .Add("CRM", "Crimean Khanate", "draw:h 3B6EA8;disc F2C14E .5 .5 .22", 0.6, 0.3, 40, 46, "RUS=Sevastopol+Autonomous_Republic_of_Crimea+Krasnodar_Krai+Republic_of_Adygea UKR=Kherson+Zaporizhzhia")
            .Add("AUT", "Habsburg Monarchy", Habsburg, 17, 14, 200, 62, "AUT CZE SVK SVN HUN HRV $TRANSYLVANIA $VOJVODINA BEL LUX $LOMBARDY ITA=Mantua")
            .Add("DEU", "German States", HolyRoman, 9, 7, 60, 44, "DEU")
            .Add("SAX", "Saxony", "draw:h FFFFFF 1C7C3C", 1.7, 1.6, 20, 40, "DEU=Saxony")
            .Add("HAN", "Hanover", "draw:h C8102E;disc FFFFFF .5 .5 .2", 0.8, 0.7, 25, 56, "DEU=Lower_Saxony+Free_Hanseatic_Bremen")
            .Add("PRU", "Prussia", Prussia, 4.5, 4.4, 150, 86, "DEU=Brandenburg+Berlin+Saxony-Anhalt POL=Lower_Silesian_Voivodeship+Opole_Voivodeship+Silesian_Voivodeship+West_Pomeranian_Voivodeship+Warmian-Masurian_Voivodeship $KALININGRAD")
            .Add("FRA", "Kingdom of France", OldFrance, 25, 22, 330, 70, "FRA CAN=Quebec+New_Brunswick+Prince_Edward_Island USA=Louisiana+Illinois+Michigan+Wisconsin+Arkansas+Mississippi+Indiana+Ohio+Missouri+Iowa+Minnesota HTI SEN IND=Puducherry")
            .Add("GBR", "Great Britain", "draw:h 1B4F9C;saltire FFFFFF .08;cross C8102E .5 .14", 8.5, 15, 120, 72, "GBR IRL IMN JEY GGY $THIRTEEN USA=Georgia CAN=Newfoundland_and_Labrador+Nova_Scotia JAM BRB BHS BMU ATG KNA MSR AIA VGB CYM SHN GIB")
            .Add("NLD", "Dutch Republic", null, 2, 4, 40, 50, "NLD SUR CUW ABW SXM ZAF=Western_Cape LKA@79,5,82,7.5 IDN=Jakarta+Banten+West_Java+Central_Java+East_Java+Yogyakarta+Maluku+North_Maluku+South_Sulawesi")
            .Add("DNK", "Denmark-Norway", null, 2, 2, 50, 50, "DNK NOR ISL GRL FRO VIR DEU=Schleswig-Holstein")
            .Add("SWE", "Sweden", null, 2.2, 1.8, 45, 50, "SWE FIN ALD DEU=Mecklenburg-Western_Pomerania")
            .Add("POL", "Poland-Lithuania", OldPoland, 12, 6, 30, 34, "POL LTU BLR UKR@22,47.5,31.5,52 LVA@26,55.6,28.5,57")
            .Add("RUS", "Russian Empire", null, 22, 14, 330, 64, "RUS EST LVA UKR=Chernihiv+Sumy+Kharkiv+Poltava+Kyiv+Luhansk+Donetsk+Dnipropetrovsk+Kirovohrad+Cherkasy")
            .More("PRU", "POL=Lower_Silesian_Voivodeship+Opole_Voivodeship+Silesian_Voivodeship+West_Pomeranian_Voivodeship+Warmian-Masurian_Voivodeship $KALININGRAD")
            .More("AUT", "UKR=Zakarpattia")
            .More("TUR", "UKR=Chernivtsi")
            .More("CRM", "RUS=Krasnodar_Krai+Republic_of_Adygea+Sevastopol+Autonomous_Republic_of_Crimea")
            .Add("ESP", "Spanish Empire", OldSpain, 25, 16, 120, 50, "ESP $SPANISH_AMERICA $SPANISH_WEST ARG URY PRY PHL GUM MNP USA=Navassa_Island")
            .Add("PRT", "Portuguese Empire", RoyalPortugal, 6, 4, 30, 40, "PRT BRA $PORTUGUESE IND=Goa")
            .Add("NAP", "Two Sicilies", "draw:h FFFFFF;disc F2C14E .5 .5 .2", 6, 4, 30, 40, "ITA@13.8,37,19,42.35 ITA@11,36,16,38.4 ITA=Teramo+L'Aquila")
            .Add("SAR", "Sardinia-Savoy", Savoy, 3, 2.4, 40, 50, "ITA@6.5,43.8,8.55,46.2 ITA@8,38.5,10,41.3 FRA=Savoie+Haute-Savoie+Alpes-Maritimes")
            .Add("VNC", "Venice", Venice, 2, 2.4, 15, 38, "ITA@11,45,13.95,46.6 ITA=Brescia+Bergamo HRV=Istria+Zadar+Šibenik-Knin+Split-Dalmatia GRC=Ionian_Islands")
            .Add("TUS", "Tuscany", "draw:h C8102E FFFFFF C8102E", 1, 1.2, 8, 36, "ITA=Florence+Siena+Pisa+Livorno+Grosseto+Arezzo+Prato+Pistoia+Lucca+Massa-Carrara")
            .Add("PAP", "Papal States", Papal, 2.5, 2, 10, 30, "ITA=Rome+Viterbo+Rieti+Perugia+Terni+Frosinone+Latina+Ancona+Macerata+Fermo+Ascoli_Piceno+Pesaro_and_Urbino+Rimini+Forlì-Cesena+Ravenna+Ferrara+Bologna VAT SMR")
            .Add("ITA", "Genoa and Parma", "draw:h FFFFFF;cross C8102E .5 .16", 1, 1.2, 8, 34, "ITA=Liguria+Savona+Imperia+La_Spezia+Parma+Piacenza+Modena+Reggio_Emilia FRA=Haute-Corse+Corse-du-Sud")
            .Add("CHE", "Switzerland", null, 1.5, 1.6, 20, 56, "CHE LIE")
            .Add("IRN", "Persia", Safavid, 6, 3.5, 60, 44, "IRN AZE ARM")
            .Add("GEO", "Kartli-Kakheti", "draw:h FFFFFF;cross C8102E .5 .16", 0.4, 0.2, 12, 46, "GEO")
            .Add("AFG", "Durrani Empire", "draw:h 1C7C3C FFFFFF 1C7C3C", 6, 3, 90, 66, "AFG PAK KAS IND=Punjab+Jammu_and_Kashmir+Ladakh+Chandigarh+Haryana")
            .Add("IND", "Mughal Empire", Mughal, 30, 14, 100, 34, "IND=Delhi+Uttar_Pradesh+Uttarakhand")
            .Add("MHR", "Maratha Empire", Maratha, 50, 25, 200, 62, "IND=Maharashtra+Madhya_Pradesh+Gujarat+Rajasthan+Chhattisgarh+Goa+Dadra_and_Nagar_Haveli_and_Daman_and_Diu+Himachal_Pradesh")
            .More("PRT", "IND=Goa")
            .Add("BNG", "Nawab of Bengal", "draw:h 1C7C3C;moon FFFFFF .5 .5 .24 1C7C3C", 30, 14, 60, 40, "BGD IND=West_Bengal+Bihar+Jharkhand+Odisha+Tripura")
            .Add("HYD", "Hyderabad", "draw:h F2C14E;disc FFFFFF .5 .5 .24", 15, 7, 60, 42, "IND=Telangana+Andhra_Pradesh")
            .Add("MYR", "Mysore", "draw:h C8102E F2C14E", 6, 3, 50, 48, "IND=Karnataka+Kerala")
            .Add("ARC", "Carnatic", "draw:h 1C7C3C FFFFFF", 6, 2.6, 30, 36, "IND=Tamil_Nadu")
            .More("FRA", "IND=Puducherry")
            .Add("ASM", "Ahom Kingdom", "draw:h B5121B F2C14E", 1.5, 0.5, 20, 40, "IND=Assam+Arunachal_Pradesh+Nagaland+Meghalaya+Manipur+Mizoram")
            .Add("NPL", "Gorkha", null, 1, 0.3, 20, 50, "NPL")
            .Add("CHN", "Qing Empire", Qing, 200, 110, 800, 58, "CHN MNG TWN $AMUR")
            .Add("TIB", "Tibet", Tibet, 1.2, 0.5, 10, 28, "CHN=Tibet")
            .Add("JPN", "Tokugawa Japan", null, 30, 16, 200, 50, "JPN")
            .Add("KOR", "Joseon", Korea, 15, 7, 60, 40, "KOR PRK")
            .Add("VNM", "Dai Viet", Vietnam, 7, 3, 70, 46, "VNM")
            .Add("THA", "Ayutthaya", Siam, 3, 1.6, 50, 38, "THA")
            .Add("LAO", "Lao Kingdoms", "draw:h C8102E;disc FFFFFF .5 .5 .2", 0.8, 0.3, 12, 34, "LAO")
            .Add("KHM", "Cambodia", null, 1, 0.4, 12, 30, "KHM")
            .Add("MMR", "Konbaung Burma", Burma, 4, 2, 80, 66, "MMR")
            .Add("IDN", "East Indies Sultanates", Java, 8, 4, 40, 38, "IDN")
            .More("NLD", "IDN=Jakarta+Banten+West_Java+Central_Java+East_Java+Yogyakarta+Maluku+North_Maluku+South_Sulawesi")
            .Add("KAZ", "Kazakh Khanate", Steppe, 2, 0.8, 50, 40, "KAZ")
            .Add("KGZ", "Kokand", "draw:h FFFFFF;moon C8102E .5 .5 .25 FFFFFF", 1.5, 0.7, 25, 40, "KGZ TJK UZB=Fergana+Andijan+Namangan")
            .Add("UZB", "Bukhara", Bukhara, 2.5, 1.2, 35, 40, "UZB=Bukhara+Navoiy+Samarqand+Qashqadaryo+Surxondaryo+Jizzakh+Sirdaryo+Tashkent")
            .Add("TKM", "Khiva", Khiva, 0.8, 0.4, 20, 40, "TKM UZB=Xorazm+Karakalpakstan")
            .Add("MAR", "Morocco", "draw:h C1272D", 4, 2, 60, 46, "MAR")
            .Add("DZA", "Algiers", "draw:h C8102E 1C7C3C F2C14E", 3, 1.4, 30, 44, "DZA")
            .Add("TUN", "Tunis", null, 1.2, 0.8, 16, 40, "TUN")
            .Add("SAU", "Emirate of Diriyah", Nejd, 1.5, 0.6, 25, 44, "SAU=Eastern+Northern_Borders+Al-Jowf+Najran+Jazan+Riyadh+Al-Qassim+Ha'il QAT BHR")
            .Add("OMN", "Oman", "draw:h C8102E", 0.8, 0.6, 20, 46, "OMN ARE")
            .Add("YEM", "Yemen", Yemen, 2.5, 1, 20, 40, "YEM")
            .Add("ETH", "Ethiopian Empire", Ethiopia, 4, 1.4, 40, 40, "ETH")
            .Add("SDN", "Funj Sultanate", Funj, 3.5, 1, 25, 34, "SDN")
            .Add("COD", "Kongo", Kongo, 6, 1.6, 30, 34, "COD COG")
            .Add("CAN", "First Nations", "draw:v 111111 F2C14E C8102E FFFFFF", 0.5, 0.2, 15, 30, "CAN=Ontario+Manitoba+Saskatchewan+Alberta+British_Columbia+Yukon+Northwest_Territories+Nunavut")
            .Add("HAW", "Hawaii", "draw:h FFD34D C8102E", 0.3, 0.1, 6, 34, "USA@-180,-5,-150,30 USA=Wake_Island");

        private static Era Of1870() => new Era
            {
                Year = 1870, Month = 7, Title = "Europe before the big wars", PeopleShare = 0.16, MoneyPerMillion = 870, Range = 8.5f, OldNames = Names(OldLands), Flags = Flags(OldFlags),
                About = "France declares war on Prussia. The German states stand together, and a new empire is about to be born.",
                Friends = new[] { "PRU BAV WUR", "GBR POR", "RUS PRU" },
                Wars = new[] { (0, "FRA", "PRU"), (0, "BAV", "FRA"), (0, "WUR", "FRA"), (2, "ITA", "PAP") },
            }
            .Add("PRU", "North German Confederation", Empire, 30, 70, 950, 90, "DEU $PRUSSIAN_POLAND POL=Greater_Poland_Voivodeship+Kuyavian-Pomeranian_Voivodeship $KALININGRAD LTU=Klaipėda")
            .Add("BAV", "Bavaria", "draw:h FFFFFF 4A90D9 FFFFFF 4A90D9", 4.8, 9, 120, 60, "DEU=Bavaria")
            .Add("WUR", "Baden and Württemberg", "draw:h 111111 C8102E F2C14E", 3.2, 6, 70, 58, "DEU=Baden-Württemberg")
            .Add("FRA", "French Empire", null, 38, 72, 500, 66, "FRA DZA SEN NCL PYF VNM@104,8,107.5,11.5 KHM")
            .Add("RUS", "Russian Empire", null, 82, 80, 900, 58, "RUS FIN ALD EST LVA LTU BLR UKR MDA GEO ARM AZE KAZ KGZ TJK UZB=Tashkent+Samarqand+Sirdaryo+Jizzakh POL=Masovian_Voivodeship+Łódź_Voivodeship+Lublin_Voivodeship+Podlaskie_Voivodeship+Świętokrzyskie_Voivodeship")
            .Add("AUT", "Austria-Hungary", AustriaHungary, 36, 45, 600, 60, "AUT HUN CZE SVK SVN HRV $GALICIA $VOJVODINA $TRANSYLVANIA $SOUTH_TYROL")
            .More("PRU", "LTU=Klaipėda")
            .Add("ITA", "Kingdom of Italy", Italy, 26, 30, 300, 54, "ITA SMR")
            .More("AUT", "$SOUTH_TYROL")
            .Add("PAP", "Papal States", Papal, 0.7, 0.6, 12, 24, "ITA=Rome+Viterbo+Frosinone+Latina VAT")
            .Add("GBR", "British Empire", null, 230, 200, 450, 84, "GBR IRL $BRITISH_ISLANDS $RAJ AUS NZL SGP HKG MYS=Penang+Melaka GMB SLE NGA=Lagos ZAF=Western_Cape+Northern_Cape+Eastern_Cape+KwaZulu-Natal LSO YEM='Adan")
            .Add("CAN", "Dominion of Canada", Dominion, 3.7, 4, 30, 50, "CAN")
            .Add("TUR", "Ottoman Empire", null, 30, 20, 300, 48, "TUR BGR MKD ALB KOS BIH GRC=Centre_Macedonia+East_Macedonia_and_Thrace+West_Macedonia+Epirus+Thessalia+Crete+North_Aegean $LEVANT LBY $HEJAZ YEM=Sa'dah+Hajjah+Al_Hudaydah+Sanaa+Ta'izz CYP CYN")
            .Add("GRC", "Greece", null, 1.5, 1.4, 30, 40, "GRC=Attica+Peloponnese+Central_Greece+West_Greece+South_Aegean+Ionian_Islands")
            .Add("SRB", "Serbia", Serbia, 1.3, 1, 60, 46, "SRB@18.9,43.2,23,44.9")
            .Add("MNE", "Montenegro", Serbia, 0.2, 0.1, 15, 52, "MNE")
            .Add("ROU", "Romania", null, 4.5, 3.5, 50, 38, "ROU")
            .More("AUT", "$TRANSYLVANIA")
            .Add("EGY", "Khedivate of Egypt", OldEgypt, 7, 6, 60, 40, "EGY SDN SDS")
            .Add("TUN", "Tunis", null, 1.1, 0.8, 10, 30, "TUN")
            .Add("ESP", "Spain", null, 16, 16, 100, 44, "ESP CUB PRI PHL GUM MNP GNQ")
            .Add("PRT", "Portugal", null, 4.3, 3.5, 30, 40, "PRT $PORTUGUESE")
            .Add("NLD", "Netherlands", null, 3.6, 7, 60, 48, "NLD $DUTCH")
            .Add("BEL", "Belgium", null, 5, 9, 80, 50, "BEL")
            .Add("DNK", "Denmark", null, 1.8, 2.5, 35, 50, "DNK ISL GRL FRO VIR")
            .Add("SWE", "Sweden-Norway", null, 5.9, 6, 70, 52, "SWE NOR")
            .Add("CHE", "Switzerland", null, 2.7, 4.5, 100, 58, "CHE LIE")
            .Add("USA", "United States", null, 39, 98, 50, 66, "USA")
            .Add("HAW", "Hawaii", Hawaii, 0.06, 0.05, 2, 30, "USA@-180,-5,-150,30 USA=Wake_Island")
            .Add("CHN", "Qing Empire", Qing, 360, 190, 900, 40, "CHN MNG TWN")
            .Add("KSH", "Kashgaria", "draw:h 1C7C3C;moon FFFFFF .5 .5 .26 1C7C3C", 1, 0.4, 40, 44, "CHN=Xinjiang")
            .Add("JPN", "Empire of Japan", null, 34, 25, 100, 50, "JPN")
            .Add("KOR", "Joseon", Korea, 16, 8, 40, 30, "KOR PRK")
            .Add("VNM", "Nguyen Vietnam", Vietnam, 10, 5, 60, 36, "VNM")
            .More("FRA", "VNM@104,8,107.5,11.5")
            .Add("THA", "Siam", Siam, 6, 4, 50, 40, "THA LAO")
            .Add("MMR", "Burma", Burma, 4, 2, 40, 36, "MMR@93,19.5,102,29")
            .More("GBR", "MMR@92,9,99,19.5")
            .Add("AFG", "Afghanistan", "draw:h 222222;disc FFFFFF .5 .5 .2", 4.5, 3, 50, 42, "AFG")
            .Add("IRN", "Persia", OldPersia, 8, 6, 40, 32, "IRN")
            .Add("UZB", "Bukhara", Bukhara, 2.5, 1.4, 25, 32, "UZB=Bukhara+Navoiy+Qashqadaryo+Surxondaryo")
            .Add("KHV", "Khiva", Khiva, 0.7, 0.4, 15, 34, "UZB=Xorazm+Karakalpakstan TKM")
            .Add("KOK", "Kokand", "draw:h FFFFFF;moon C8102E .5 .5 .25 FFFFFF", 1.5, 0.7, 20, 30, "UZB=Fergana+Andijan+Namangan")
            .Add("SAU", "Emirate of Nejd", Nejd, 1.5, 0.6, 25, 36, "SAU=Eastern+Northern_Borders+Al-Jowf+Najran+Jazan+Riyadh+Al-Qassim+Ha'il QAT")
            .Add("OMN", "Oman", "draw:h C8102E", 0.8, 0.6, 15, 38, "OMN ARE")
            .Add("ETH", "Ethiopian Empire", Ethiopia, 6, 2, 80, 40, "ETH")
            .Add("MAR", "Morocco", "draw:h C1272D", 5, 2.6, 50, 40, "MAR")
            .Add("TRV", "Boer Republics", "draw:h C8102E FFFFFF 1B4F9C;bar 1C7C3C .1 .2", 0.3, 0.2, 15, 46, "ZAF=Free_State+Gauteng+Limpopo+North_West+Mpumalanga")
            .Add("COD", "Congo Kingdoms", Kongo, 6, 1.5, 30, 30, "COD")
            .Add("MEX", "Mexico", null, 9, 6, 50, 40, "MEX")
            .Add("BRA", "Empire of Brazil", null, 10, 8, 100, 46, "BRA")
            .Add("ARG", "Argentina", null, 1.8, 2.4, 40, 46, "ARG")
            .Add("URY", "Uruguay", null, 0.4, 0.4, 10, 34, "URY")
            .Add("PRY", "Paraguay", null, 0.2, 0.1, 5, 20, "PRY")
            .Add("NPL", "Nepal", null, 4, 1.5, 30, 48, "NPL");

        private static Era Of1950() => new Era
            {
                Year = 1950, Flags = Flags(Flags1962), Month = 6, Title = "The Korean War", PeopleShare = 0.31, MoneyPerMillion = 1450, Range = 60f,
                About = "North Korea crosses into the South. The new United Nations and the new China are both pulled in.",
                Friends = new[] { "USA GBR FRA CAN AUS NZL BEL NLD TUR KOR", "RUS CHN PRK POL CZE ROU BGR HUN ALB MNG GDR", "VMH CHN" },
                Wars = new[] { (0, "PRK", "KOR"), (0, "VMH", "FRA"), (1, "USA", "PRK"), (4, "CHN", "KOR"), (4, "CHN", "TIB") },
            }
            .Add("USA", "United States", null, 152, 1700, 1500, 94, "USA PRI GUM ASM VIR $GERMAN_PACIFIC")
            .Add("RUS", "Soviet Union", Soviet, 180, 510, 2800, 88, "$SOVIETS EST LVA LTU MDA")
            .Add("GBR", "British Empire", null, 140, 350, 700, 78, "GBR $BRITISH_AFRICA TZA $BRITISH_ISLANDS $BRITISH_ASIA CYP CYN LBY ERI")
            .Add("FRA", "French Empire", null, 90, 220, 550, 62, "FRA $FRENCH_AFRICA TGO CMR $FRENCH_ISLANDS $INDOCHINA")
            .Add("VMH", "Viet Minh", "draw:h DA251D;star FFCD00 .5 .5 .3", 10, 3, 250, 62, "VNM@102,19.5,108,23.5")
            .Add("DEU", "West Germany", null, 50, 265, 10, 30, "DEU")
            .Add("GDR", "East Germany", "draw:h 111111 DD0000 FFCE00", 18, 50, 50, 40, "$EAST_GERMANY")
            .Add("ITA", "Italy", null, 47, 165, 250, 50, "ITA SMR VAT SOM")
            .Add("POL", "Poland", null, 25, 60, 200, 50, "POL")
            .Add("CZE", "Czechoslovakia", null, 12.4, 45, 150, 52, "CZE SVK")
            .Add("YUG", "Yugoslavia", RedYugoslavia, 16.4, 25, 400, 60, "$YUGOSLAVS")
            .Add("CHN", "People's Republic of China", null, 550, 240, 5000, 62, "CHN")
            .Add("TIB", "Tibet", Tibet, 1.2, 0.5, 8, 22, "CHN=Tibet")
            .Add("TWN", "Republic of China", "tw", 7.5, 10, 500, 50, "TWN")
            .Add("KOR", "South Korea", null, 20, 12, 100, 36, "KOR")
            .Add("PRK", "North Korea", null, 9.6, 7, 190, 66, "PRK")
            .Add("JPN", "Japan", null, 83, 160, 75, 30, "JPN")
            .Add("IND", "India", null, 360, 220, 300, 50, "IND KAS")
            .Add("PAK", "Pakistan", null, 75, 50, 150, 48, "PAK BGD")
            .Add("IDN", "Indonesia", null, 75, 65, 200, 40, "IDN")
            .Add("NLD", "Netherlands", null, 10, 60, 100, 52, "NLD SUR ABW CUW SXM IDN=Papua+West_Papua")
            .Add("BEL", "Belgium", null, 8.6, 47, 80, 52, "BEL COD RWA BDI")
            .Add("ESP", "Spain", null, 28, 60, 350, 44, "ESP $SPANISH_AFRICA")
            .Add("PRT", "Portugal", null, 8.4, 18, 70, 42, "PRT $PORTUGUESE")
            .Add("DNK", "Denmark", null, 4.3, 30, 30, 52, "DNK GRL FRO")
            .Add("FIN", "Finland", null, 4, 14, 40, 62, "FIN ALD")
            .Add("CAN", "Canada", Dominion, 13.7, 100, 50, 70, "CAN")
            .Add("AUS", "Australia", null, 8.2, 60, 60, 70, "AUS PNG NRU NFK HMD")
            .Add("NZL", "New Zealand", null, 1.9, 14, 20, 68, "NZL COK NIU WSM")
            .Add("ZAF", "South Africa", SouthAfrica, 13.6, 35, 30, 56, "ZAF NAM")
            .Add("ETH", "Ethiopian Empire", Ethiopia, 18, 9, 50, 38, "ETH")
            .Add("EGY", "Egypt", OldEgypt, 21, 25, 80, 40, "EGY PSX=Gaza")
            .Add("JOR", "Jordan", null, 1.2, 1.5, 25, 50, "JOR PSX=West_Bank")
            .Add("IRQ", "Iraq", Arab, 5.2, 7, 45, 38, "IRQ")
            .Add("IRN", "Iran", OldPersia, 17, 25, 120, 38, "IRN")
            .Add("TUR", "Turkey", null, 21, 34, 400, 56, "TUR");

        private static Era Of1990() => new Era
            {
                Year = 1990, Month = 10, Title = "The end of the Cold War", PeopleShare = 0.65, MoneyPerMillion = 4300, Range = 999f,
                About = "The Berlin Wall has fallen and Germany is one again. Iraq has taken Kuwait, and the world gathers against it.",
                Friends = new[] { "USA GBR FRA DEU ITA CAN BEL NLD DNK NOR PRT ESP TUR", "USA SAU EGY SYR", "USA JPN", "USA KOR", "RUS CUB", "CHN PRK", "USA AUS NZL" },
                Wars = new[] { (3, "USA", "IRQ"), (3, "SAU", "IRQ") },
            }
            .Add("USA", "United States", null, 250, 5960, 2100, 96, "USA PRI GUM ASM VIR")
            .Add("RUS", "Soviet Union", Soviet, 290, 1500, 3900, 90, "$SOVIETS EST LVA LTU MDA")
            .Add("DEU", "Germany", null, 79, 1600, 545, 74, "DEU")
            .Add("GBR", "United Kingdom", null, 57, 1100, 300, 84, "GBR HKG BMU FLK GIB")
            .Add("FRA", "France", null, 57, 1270, 550, 82, "FRA")
            .Add("ITA", "Italy", null, 57, 1180, 390, 66, "ITA")
            .Add("POL", "Poland", null, 38, 65, 310, 56, "POL")
            .Add("CZE", "Czechoslovakia", null, 15.6, 50, 200, 58, "CZE SVK")
            .Add("YUG", "Yugoslavia", RedYugoslavia, 23.5, 80, 180, 56, "$YUGOSLAVS")
            .Add("IRQ", "Iraq", Iraq1990, 17.4, 50, 1000, 62, "IRQ KWT")
            .Add("SAU", "Saudi Arabia", null, 16, 117, 150, 58, "")
            .Add("IRN", "Iran", null, 56, 120, 500, 56, "")
            .Add("EGY", "Egypt", null, 56, 90, 450, 58, "")
            .Add("SYR", "Syria", null, 12, 20, 400, 50, "")
            .Add("ISR", "Israel", null, 4.6, 60, 140, 82, "")
            .Add("TUR", "Turkey", null, 56, 200, 650, 64, "")
            .Add("YEM", "Yemen", null, 12, 8, 60, 36, "YEM")
            .Add("ETH", "Ethiopia", "draw:h 078930 FCDD09 DA121A;star 111111 .3 .5 .14", 48, 12, 400, 44, "ETH ERI")
            .Add("SDN", "Sudan", null, 21, 20, 70, 38, "SDN SDS")
            .Add("SOM", "Somalia", null, 7, 1, 50, 28, "SOM SOL")
            .Add("ZAF", "South Africa", SouthAfrica, 37, 115, 85, 64, "ZAF")
            .Add("CHN", "China", null, 1140, 360, 3000, 70, "")
            .Add("IND", "India", null, 870, 320, 1260, 62, "")
            .Add("PAK", "Pakistan", null, 115, 40, 550, 56, "")
            .Add("IDN", "Indonesia", null, 182, 110, 280, 48, "IDN TLS")
            .Add("JPN", "Japan", null, 123, 3100, 250, 72, "")
            .Add("KOR", "South Korea", null, 43, 280, 650, 70, "")
            .Add("PRK", "North Korea", null, 20, 15, 1100, 56, "")
            .Add("VNM", "Vietnam", null, 66, 10, 1000, 60, "")
            .Add("TWN", "Taiwan", null, 20, 165, 370, 66, "")
            .Add("PRT", "Portugal", null, 10, 80, 60, 52, "PRT MAC")
            .Add("CUB", "Cuba", null, 10.6, 28, 180, 52, "")
            .Add("BRA", "Brazil", null, 150, 460, 300, 54, "")
            .Add("CAN", "Canada", null, 27.7, 590, 87, 72, "");
    }
}
