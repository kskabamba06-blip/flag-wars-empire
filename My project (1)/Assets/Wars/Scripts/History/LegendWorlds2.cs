namespace Wars
{
    /// <summary>The worlds of the newer legends. Some are made from another year, with what changed in between.</summary>
    public static partial class LegendWorlds
    {
        private const string
            Kalmar = "draw:h F2C14E;cross B5121B .5 .14",
            Ottoman = "draw:h B5121B;disc 2F6B4F .5 .5 .34;moon F2C14E .5 .5 .23 2F6B4F",
            Rome = "draw:h 7B1E3A;cross F2C14E .5 .12",
            Hungary = "draw:h B5121B FFFFFF B5121B FFFFFF B5121B FFFFFF B5121B FFFFFF",
            Mamluk = "draw:h F2C14E;moon FFFFFF .5 .5 .26 F2C14E",
            Horde = "draw:h F2C14E;moon 2B6CB0 .5 .5 .26 F2C14E",
            Ming = "draw:h B5121B;disc F2C14E .5 .5 .24",
            Timurid = "draw:h 111111;disc F2C14E .3 .5 .1;disc F2C14E .5 .5 .1;disc F2C14E .7 .5 .1",
            Moscow = "draw:h B5121B;disc F2C14E .5 .5 .22",
            Pontic = "UKR=Kherson+Zaporizhzhia+Mykolaiv+Odessa+Donetsk+Luhansk+Dnipropetrovsk+Kharkiv",
            Volga = "RUS=Republic_of_Tatarstan+Chuvash_Republic+Mari_El_Republic+Udmurt_Republic+Ulyanovsk+Bashkortostan+Perm_Krai";

        /// <summary>The year 1453: a young sultan wants the city that nobody has taken for hundreds of years.</summary>
        public static Era Of1453() => new Era
            {
                Year = 1453, Month = 1, Title = "The city of the Caesars", PeopleShare = 0.055, MoneyPerMillion = 420, Range = 5f, Old = true, OldNames = History.Names(Empty),
                Friends = new[] { "TUR SRB WAL", "HUN ALB", "ARA NAP", "FRA SCO" },
                Wars = new[] { (3, "TUR", "BYZ"), (6, "FRA", "GBR"), (42, "TUR", "HUN"), (77, "TUR", "SRB") },
            }
            .FarLands("Aztec Empire", "Maya Cities", "Inca Empire", "Kingdoms of West Africa")
            .Add("RUS", "Grand Duchy of Moscow", Moscow, 4, 2, 50, 52, "RUS@24,49,62,72 RUS=Republic_of_Mordovia+Penza")
            .Add("SIB", "Siberian Peoples", null, 0.6, 0, 0, 22, Siberia)
            .Add("NOV", "Novgorod Republic", "draw:h FFFFFF 3B6EA8", 0.8, 0.7, 16, 50, "RUS=Novgorod+Pskov+Leningrad+Saint_Petersburg+Karelia+Arkhangelsk+Vologda+Murmansk+Komi_Republic+Nenets_Autonomous_Okrug")
            .Add("KZN", "Khanate of Kazan", "draw:h 2F6B4F;moon FFFFFF .5 .5 .26 2F6B4F", 0.8, 0.4, 25, 48, Volga)
            .Add("GOL", "Great Horde", Horde, 1, 0.5, 40, 50, "RUS=Volgograd+Astrakhan+Republic_of_Kalmykia+Rostov+Saratov+Samara+Stavropol_Krai+Krasnodar_Krai+Republic_of_Adygea+Voronezh+Belgorod " + Caucasus + " UKR=Donetsk+Luhansk")
            .Add("NOG", "Nogai Horde", "draw:h 3D9BC1;moon F2C14E .5 .5 .26 3D9BC1", 0.5, 0, 30, 46, "RUS=Orenburg KAZ=West_Kazakhstan+Atyrau+Aktobe+Mangystau")
            .Add("CRM", "Crimean Khanate", "draw:h 3B6EA8;disc F2C14E .5 .5 .22", 0.5, 0.3, 20, 50, "RUS=Sevastopol+Autonomous_Republic_of_Crimea UKR=Kherson+Zaporizhzhia")
            .Add("LTU", "Grand Duchy of Lithuania", "draw:h B5121B;disc FFFFFF .5 .5 .24", 3.5, 1.8, 45, 52, "LTU BLR UKR=Volyn+Rivne+Zhytomyr+Kyiv+Chernihiv+Sumy+Poltava+Cherkasy+Kirovohrad+Vinnytsia+Khmelnytskyi+Kharkiv+Dnipropetrovsk+Mykolaiv+Odessa RUS=Smolensk+Bryansk+Kursk+Kaluga+Oryol")
            .Add("POL", "Kingdom of Poland", "draw:h B5121B;disc FFFFFF .5 .5 .26", 3.5, 2, 40, 54, "POL UKR=Lviv+Ternopil+Ivano-Frankivsk")
            .Add("PRU", "Teutonic Order", "draw:h FFFFFF;cross 111111 .5 .14", 0.5, 0.5, 15, 56, "POL=Pomeranian_Voivodeship+Warmian-Masurian_Voivodeship $KALININGRAD")
            .Add("LVA", "Livonian Order", "draw:h FFFFFF;cross B5121B .5 .14", 0.6, 0.4, 12, 54, "LVA EST")
            .Add("DEU", "Holy Roman Empire", "draw:h F2C14E;disc 111111 .5 .5 .28", 12, 7, 80, 54, "DEU AUT CZE SVN LIE POL=West_Pomeranian_Voivodeship+Lubusz_Voivodeship+Lower_Silesian_Voivodeship+Opole_Voivodeship+Silesian_Voivodeship")
            .Add("DNK", "Kalmar Union", Kalmar, 1.5, 1.2, 25, 52, "DNK NOR ISL FRO GRL DEU=Schleswig-Holstein SWE=Skåne+Blekinge+Halland+Gotland")
            .Add("SWE", "Sweden", "draw:h 3B6EA8;bar F2C14E .5 .12", 0.8, 0.5, 15, 50, "SWE@11,57.55,25,70 SWE=Kalmar+Kronoberg+Jönköping+Östergötland+Västra_Götaland FIN ALD")
            .Add("FRA", "Kingdom of France", "draw:h 1F3A93;disc F2C14E .3 .66 .1;disc F2C14E .7 .66 .1;disc F2C14E .5 .3 .1", 13, 8, 60, 62, Gaul + " MCO")
            .Add("BUR", "Burgundy", "draw:h 2B6CB0;saltire B5121B .1", 2.5, 2.4, 30, 58, "BEL LUX NLD@3,50,8,54 FRA=Nord+Pas-de-Calais+Somme+Côte-d’Or+Saône-et-Loire+Yonne+Nièvre+Haute-Saône+Doubs+Jura")
            .Add("GBR", "Kingdom of England", "draw:h FFFFFF;cross B5121B .5 .16", 3, 2.4, 30, 58, "GBR IMN JEY GGY FRA=Gironde+Landes+Pas-de-Calais")
            .Add("SCO", "Kingdom of Scotland", "draw:h 2B6CB0;saltire FFFFFF .1", 0.6, 0.4, 12, 48, "GBR@-8,55.28,0,61")
            .Add("IRL", "Irish Lords", "draw:h 1E7A46;disc F2C14E .5 .5 .22", 0.6, 0.2, 12, 38, "IRL GBR@-8.5,53.9,-5.4,55.25")
            .Add("CHE", "Swiss Confederacy", "draw:h B5121B;cross FFFFFF .5 .14", 0.6, 0.5, 20, 62, "CHE")
            .Add("ITA", "Italian City-States", "draw:h FFFFFF;cross B5121B .5 .16", 4, 4, 30, 50, "ITA SMR FRA=Haute-Corse+Corse-du-Sud")
            .Add("SAV", "Savoy", "draw:h B5121B;cross FFFFFF .5 .16", 0.6, 0.5, 10, 50, "ITA=Aosta+Turin+Cuneo+Asti+Vercelli+Biella FRA=Savoie+Haute-Savoie+Alpes-Maritimes")
            .Add("VNC", "Venice", "draw:h 9B1B1B;disc E9B93A .42 .5 .22;bar E9B93A .08 .05;bar E9B93A .92 .05", 1.5, 2.5, 25, 60, "ITA=Venice+Treviso+Padua+Rovigo+Vicenza+Verona+Brescia+Bergamo+Belluno+Udine+Pordenone HRV=Zadar+Šibenik-Knin+Split-Dalmatia GRC=Crete+Ionian_Islands")
            .Add("PAP", "Papal States", "draw:v F2C14E FFFFFF", 1.5, 1.2, 12, 44, "ITA=Rome+Viterbo+Rieti+Perugia+Terni+Frosinone+Latina+Ancona+Macerata+Fermo+Ascoli_Piceno+Pesaro_and_Urbino+Rimini+Forlì-Cesena+Ravenna+Ferrara+Bologna VAT")
            .Add("NAP", "Kingdom of Naples", "draw:h F2C14E B5121B F2C14E B5121B F2C14E", 2.5, 1.6, 25, 50, SouthItaly + " ITA=Naples+Caserta+Benevento+Avellino+L'Aquila+Teramo+Pescara+Chieti+Isernia+Campobasso")
            .Add("ESP", "Castile", "draw:h B5121B FFFFFF;disc F2C14E .25 .72 .14", 4, 2.5, 35, 52, "ESP")
            .Add("ARA", "Crown of Aragon", "draw:h F2C14E B5121B F2C14E B5121B F2C14E B5121B F2C14E", 1.8, 1.6, 20, 56, "ESP=Huesca+Lleida+Girona+Barcelona+Tarragona+Zaragoza+Teruel+Castellón+Valencia+Alicante+Balearic_Islands FRA=Pyrénées-Orientales MLT " + Sicily + " " + Sardinia)
            .Add("GRA", "Emirate of Granada", "draw:h B5121B;disc F2C14E .5 .5 .2", 0.4, 0.4, 12, 46, "ESP=Granada+Málaga+Almería GIB")
            .Add("PRT", "Kingdom of Portugal", "draw:h FFFFFF;cross 1F3A93 .5 .14", 1, 0.8, 18, 52, "PRT ESP=Ceuta")
            .Add("MAR", "Marinid Morocco", "draw:h B5121B;star 2F6B4F .5 .5 .24", 2.5, 1.2, 35, 44, "MAR SAH ESP=Melilla")
            .Add("DZA", "Zayyanids of Tlemcen", "draw:h F2C14E 2F6B4F", 1.5, 0.6, 20, 40, "DZA@-9,18,3.5,38")
            .Add("TUN", "Hafsid Sultanate", "draw:h FFFFFF;moon B5121B .5 .5 .26 FFFFFF", 1.8, 1, 25, 46, "TUN DZA@3.5,18,12,38 " + WestLibya)
            .Add("SRB", "Serbian Despotate", "draw:h B5121B;cross FFFFFF .5 .12", 0.8, 0.4, 15, 48, "SRB@18.9,42,23,44.95 KOS")
            .Add("BIH", "Kingdom of Bosnia", "draw:h 1F3A93;disc F2C14E .5 .5 .22", 0.7, 0.4, 14, 46, "BIH")
            .Add("HUN", "Kingdom of Hungary", Hungary, 4, 2.6, 50, 62, "HUN SVK HRV $VOJVODINA UKR=Zakarpattia SRB=Belgrade ROU=Satu_Mare+Arad+Bihor+Timiș+Caraș-Severin+Maramureș+Sălaj+Cluj+Bistrița-Năsăud+Hunedoara+Alba+Sibiu+Brașov+Covasna+Harghita+Mureș BIH=Una-Sana_Canton+Banja_Luka+Posavina_Canton+Brčko+Doboj")
            .More("VNC", "HRV=Zadar+Šibenik-Knin+Split-Dalmatia")
            .Add("ALB", "League of Lezhë", "draw:h B5121B;disc 111111 .5 .5 .26", 0.3, 0.1, 10, 62, "ALB MNE")
            .Add("WAL", "Wallachia", "draw:h 3B6EA8 F2C14E", 0.5, 0.3, 14, 48, "ROU@22.1,43.5,30,45.7 ROU=Brăila+Buzău")
            .Add("MOL", "Moldavia", "draw:h B5121B;disc F2C14E .5 .5 .22", 0.4, 0.2, 14, 50, "MDA ROU=Botoșani+Iași+Vaslui+Galați+Suceava+Neamț+Bacău+Vrancea UKR=Chernivtsi")
            .Add("TUR", "Ottoman Sultanate", Ottoman, 5, 4, 110, 92, "TUR@25.5,35.8,36.5,42.2 TUR=Samsun+Sinop+Amasya+Tokat+Çorum BGR MKD GRC=Centre_Macedonia+East_Macedonia_and_Thrace+West_Macedonia+Thessalia+Epirus+Mount_Athos ROU=Tulcea+Constanța GRC")
            .Add("BYZ", "Byzantine Rome", Rome, 0.25, 0.3, 15, 60, "TUR=Istanbul GRC=Peloponnese")
            .Add("ATH", "Duchy of Athens", "draw:h 3B6EA8;disc F2C14E .5 .5 .2", 0.1, 0.1, 4, 40, "GRC=Attica+Central_Greece+West_Greece")
            .More("VNC", "GRC=Crete+Ionian_Islands")
            .Add("KAR", "Karaman", "draw:h 2B7A78;moon FFFFFF .5 .5 .26 2B7A78", 0.8, 0.5, 25, 50, "TUR=Konya+Karaman+Aksaray+Niğde+Nevşehir+Mersin+Antalya+Isparta+Burdur+Kayseri+Kırşehir")
            .Add("TRB", "Empire of Trebizond", "draw:h F2C14E;disc B5121B .5 .5 .22", 0.2, 0.2, 6, 46, "TUR=Trabzon+Rize+Giresun+Artvin+Gümüşhane+Ordu")
            .Add("GEO", "Kingdom of Georgia", "draw:h FFFFFF;cross B5121B .5 .16", 0.6, 0.3, 15, 48, "GEO")
            .Add("UZB", "Timurid Empire", Timurid, 5, 3, 70, 50, "UZB TJK TKM AFG IRN=Razavi_Khorasan+North_Khorasan+South_Khorasan+Golestan+Mazandaran+Semnan+Sistan_and_Baluchestan")
            .Add("IRN", "Qara Qoyunlu", "draw:h 111111;disc F2C14E .5 .5 .24", 4, 2, 60, 50, "IRN=West_Azerbaijan+East_Azerbaijan+Ardabil+Gilan+Kurdistan+Kermanshah+Ilam+Hamadan+Zanjan+Qazvin+Tehran+Alborz+Qom+Markazi+Lorestan+Khuzestan+Isfahan+Fars+Bushehr+Kohgiluyeh_and_Boyer-Ahmad+Chaharmahal_and_Bakhtiari+Kerman+Yazd+Hormozgan IRQ KWT AZE ARM TUR=Van+Hakkâri+Ağrı+Iğdır+Kars+Ardahan+Bitlis+Muş+Şırnak+Siirt+Erzurum")
            .Add("AKK", "Aq Qoyunlu", "draw:h FFFFFF;disc 2B6CB0 .5 .5 .24", 1, 0.5, 30, 52, "TUR=Diyarbakır+Batman+Mardin+Şanlıurfa+Adıyaman+Malatya+Elazığ+Tunceli+Bingöl+Erzincan+Sivas+Bayburt")
            .Add("KAZ", "Uzbek Khanate", "draw:h 3D9BC1;disc F2C14E .5 .5 .2", 1, 0.4, 40, 50, "KAZ UZB=Karakalpakstan+Xorazm RUS=Tyumen+Kurgan")
            .Add("MGH", "Moghulistan", "draw:h 2B7A78;disc F2C14E .5 .5 .22", 1, 0.4, 35, 48, "KGZ KAZ=East_Kazakhstan+Almaty+Jambyl+Pavlodar CHN=Xinjiang")
            .Add("CHN", "Ming China", Ming, 75, 45, 500, 56, "CHN HKG MAC")
            .More("MGH", "CHN=Xinjiang")
            .Add("MNG", "Oirat Mongols", "draw:h 2B6CB0;disc F2C14E .5 .5 .2", 1, 0.6, 60, 62, "MNG CHN=Inner_Mongolia RUS=Republic_of_Buryatia+Tuva_Republic+Zabaykalsky_Krai+Altai_Republic")
            .Add("TIB", "Tibet", "draw:h B5121B F2C14E", 1, 0, 12, 36, "CHN=Tibet+Qinghai BTN")
            .Add("JUR", "Jurchen Tribes", null, 0.6, 0, 20, 40, "CHN=Heilongjiang+Jilin RUS=Amur+Jewish+Khabarovsk_Krai+Primorsky_Krai")
            .Add("KOR", "Joseon", "draw:h FFFFFF;disc B5121B .5 .5 .24", 5, 2.5, 50, 52, "KOR PRK")
            .Add("JPN", "Muromachi Japan", "draw:h FFFFFF;disc B5121B .5 .5 .28", 10, 5, 80, 56, "JPN")
            .Add("AIN", "Ainu Lands", null, 0.05, 0, 2, 28, "JPN=Hokkaidō RUS=Sakhalin")
            .Add("RYU", "Ryukyu Kingdom", "draw:h FFFFFF;disc B5121B .5 .5 .18", 0.1, 0.1, 3, 36, "JPN=Okinawa_Prefecture")
            .Add("VNM", "Dai Viet", "draw:h F2C14E;disc B5121B .5 .5 .2", 3.5, 1.5, 45, 56, "VNM@102,13.5,110,24")
            .Add("CMP", "Champa", "draw:h 2B7A78 FFFFFF", 0.6, 0.3, 12, 44, "VNM@104,10.5,110,13.5")
            .Add("KHM", "Khmer Kingdom", "draw:h 7A1020;disc FFFFFF .5 .5 .22", 1.5, 0.6, 20, 44, "KHM VNM@104,8,107.5,10.5")
            .Add("THA", "Ayutthaya", "draw:h B5121B;disc FFFFFF .5 .5 .24", 2, 1, 30, 50, "THA")
            .Add("LNA", "Lan Na", "draw:h F2C14E B5121B", 0.5, 0.2, 12, 44, "THA@97,17.6,102,21")
            .Add("LAO", "Lan Xang", "draw:h B5121B;disc FFFFFF .5 .5 .2", 0.5, 0.2, 12, 42, "LAO")
            .Add("MMR", "Kingdom of Ava", "draw:h F2C14E;disc FFFFFF .5 .5 .22", 1.5, 0.6, 25, 46, "MMR")
            .Add("PEG", "Hanthawaddy", "draw:h 7A1020 F2C14E", 0.8, 0.5, 15, 44, "MMR@94,9,99,18.5")
            .Add("IDN", "Majapahit and the Islands", null, 5, 2, 30, 40, Islands)
            .Add("MLK", "Malacca Sultanate", "draw:h F2C14E;disc FFFFFF .5 .5 .2", 0.3, 0.4, 8, 46, "MYS@99,1,105,7 SGP")
            .Add("IND", "Delhi Sultanate", "draw:h 2F6B4F;bar 111111 .5 .16", 20, 8, 80, 46, "IND PAK=Punjab+Islamabad_Capital_Territory+Khyber_Pakhtunkhwa")
            .Add("JAU", "Jaunpur Sultanate", "draw:h 2F6B4F;moon FFFFFF .5 .5 .24 2F6B4F", 8, 3.5, 50, 46, "IND=Uttar_Pradesh+Bihar")
            .Add("BEN", "Bengal Sultanate", "draw:h 2F6B4F;disc FFFFFF .5 .5 .22", 10, 4.5, 60, 46, "BGD IND=West_Bengal+Jharkhand+Tripura")
            .Add("GUJ", "Gujarat Sultanate", "draw:h B5121B;moon FFFFFF .5 .5 .26 B5121B", 5, 3, 40, 48, "IND=Gujarat+Dadra_and_Nagar_Haveli_and_Daman_and_Diu")
            .Add("MLW", "Malwa and the Rajputs", "draw:h F28C28;disc 7A1020 .5 .5 .22", 9, 3.5, 60, 50, "IND=Madhya_Pradesh+Rajasthan+Chhattisgarh")
            .Add("BAH", "Bahmani Sultanate", "draw:h 2F6B4F;star F2C14E .5 .5 .3", 10, 5, 70, 50, "IND=Maharashtra+Telangana+Goa")
            .Add("VIJ", "Vijayanagara Empire", "draw:h B5121B;disc F2C14E .5 .5 .24", 14, 7, 110, 54, "IND=Karnataka+Andhra_Pradesh+Tamil_Nadu+Kerala+Puducherry+Lakshadweep")
            .Add("ORI", "Gajapati Kingdom", "draw:h F2C14E 7A1020", 4, 1.8, 40, 50, "IND=Odisha")
            .Add("KAS", "Kashmir", "draw:h FFFFFF 2B6CB0", 1, 0.5, 12, 42, Kashmir)
            .Add("KMR", "Ahom Kingdom", "draw:h B5121B F2C14E", 1, 0.3, 12, 42, Assam)
            .Add("PAK", "Sindh and Multan", "draw:h F28C28 FFFFFF", 2, 0.8, 25, 42, "PAK=Sindh+Balochistan+Federally_Administered_Tribal_Areas")
            .Add("NPL", "Nepal Kingdoms", "draw:h B5121B;moon FFFFFF .5 .5 .26 B5121B", 0.8, 0.2, 8, 40, "NPL")
            .Add("LKA", "Kingdom of Kotte", "draw:h F2C14E 7A1020", 0.8, 0.4, 10, 40, "LKA")
            .Add("EGY", "Mamluk Sultanate", Mamluk, 6, 5, 70, 54, "EGY SYR LBN ISR PSX JOR $HEJAZ LBY@19,20,27,34 TUR=Hatay+Adana+Osmaniye+Kahramanmaraş+Gaziantep+Kilis")
            .Add("CYP", "Kingdom of Cyprus", "draw:h FFFFFF;cross F2C14E .5 .14", 0.1, 0.1, 3, 40, "CYP CYN")
            .Add("SAU", "Arabian Tribes", "draw:h 2F6B4F F3E3C3", 1, 0, 14, 38, "SAU=Eastern+Northern_Borders+Al-Jowf+Najran+Jazan+Riyadh+Al-Qassim+Ha'il QAT BHR")
            .Add("OMN", "Oman and Hormuz", "draw:h B5121B FFFFFF", 0.5, 0.3, 10, 42, "OMN ARE")
            .Add("YEM", "Tahirid Yemen", "draw:h B5121B;bar FFFFFF .5 .1", 1.5, 0.6, 18, 42, "YEM")
            .Add("ETH", "Ethiopian Empire", "draw:h 2F6B4F;cross F2C14E .5 .14", 3, 1.2, 50, 50, "ETH ERI")
            .Add("ADL", "Adal Sultanate", "draw:h FFFFFF;moon 2F6B4F .5 .5 .26 FFFFFF", 0.8, 0.3, 20, 46, "DJI SOL SOM@41,2,52,12")
            .Add("SDN", "Nubian Kingdoms", "draw:h F2C14E;cross 7B1E3A .5 .14", 1.2, 0.3, 14, 40, "SDN SDS")
            .Add("MLI", "Mali Empire", "draw:h F2C14E 2F6B4F", 2, 0.8, 30, 44, "MLI MRT SEN GMB GIN")
            .Add("TCD", "Kanem-Bornu", "draw:h 2F6B4F F2C14E", 1.2, 0.4, 20, 42, "TCD NER NGA=Borno_State+Yobe_State LBY=Murzuq+Ghat+Sabha+Wadi_al_Hayaa+Ash_Shati+Jufra")
            .Add("SNG", "Songhai", "draw:h 2B7A78;disc F2C14E .5 .5 .22", 1, 0.5, 25, 50, "MLI@-4,13,4.5,18.5 NER@0,12,4,18")
            .Add("KNG", "Kingdom of Kongo", "draw:h B5121B;cross F2C14E .5 .14", 2, 0.5, 25, 40, "AGO@11,-10,17,-5 COD@12,-7,17,-4 COG@11,-5,16,-3.5")
            .Add("ZWE", "Kingdom of Mutapa", "draw:h 2F6B4F;disc F2C14E .5 .5 .22", 1, 0.4, 15, 38, "ZWE MOZ@30,-20,36,-14")
            .Add("TZA", "Swahili Cities", "draw:h B5121B FFFFFF", 0.6, 0.5, 8, 36, "TZA@38,-11,41,-4 KEN@38.5,-5,42,-1.5");

        /// <summary>The year 1391: Timur turns against the Golden Horde.</summary>
        public static Era Of1391()
        {
            var era = Of1453();
            era.Year = 1391;
            era.Title = "The man of iron";
            era.PeopleShare = 0.05;
            era.Friends = new[] { "TUR SRB", "GOL KZN", "ARA SIC", "FRA SCO" };
            era.Wars = new[] { (5, "UZB", "GOL"), (95, "UZB", "IND"), (115, "UZB", "TUR"), (119, "UZB", "EGY") };
            era.Change("MEX", "Tepanec and Aztec Cities").Change("PER", "Chimu and the Andes")
                .Drop("KZN").Drop("NOG").Drop("CRM").Drop("KAZ").Drop("JAU").Drop("GUJ").Drop("MLK").Drop("SNG")
                .Change("ALB", "Albanian Lords", land: "ALB")
                .Change("RUS", strength: 48)
                .Change("GOL", "Golden Horde", null, 5, 3, 130, 66, "RUS=Volgograd+Astrakhan+Republic_of_Kalmykia+Rostov+Saratov+Samara+Orenburg+Stavropol_Krai+Krasnodar_Krai+Republic_of_Adygea+Voronezh+Belgorod+Sevastopol+Autonomous_Republic_of_Crimea+Tyumen+Kurgan+Chelyabinsk+Penza+Republic_of_Mordovia "
                    + Volga + " " + Caucasus + " " + Pontic + " KAZ")
                .Change("LTU", land: "LTU BLR UKR=Volyn+Rivne+Zhytomyr+Kyiv+Chernihiv+Sumy+Poltava+Cherkasy+Kirovohrad+Vinnytsia+Khmelnytskyi RUS=Bryansk+Kursk+Kaluga+Oryol")
                .Change("DNK", "Denmark and Norway", "dk")
                .Change("GBR", land: "GBR IMN JEY GGY FRA=Gironde+Landes+Pyrenees-Atlantics+Lot-et-Garonne+Pas-de-Calais")
                .Change("ARA", land: "ESP=Huesca+Lleida+Girona+Barcelona+Tarragona+Zaragoza+Teruel+Castellón+Valencia+Alicante+Balearic_Islands FRA=Pyrénées-Orientales MLT " + Sardinia)
                .Change("NAP", land: SouthItaly + " ITA=Naples+Caserta+Benevento+Avellino+L'Aquila+Teramo+Pescara+Chieti+Isernia+Campobasso " + Sicily)
                .Change("PRT", land: "PRT")
                .Change("SRB", "Serbia", land: "SRB@18.9,42,23,45 KOS MNE")
                .Change("BIH", land: "BIH HRV=Split-Dalmatia+Dubrovnik-Neretva")
                .Change("HUN", land: "HUN SVK HRV $VOJVODINA $TRANSYLVANIA UKR=Zakarpattia ROU=Satu_Mare+Arad+Bihor+Timiș+Caraș-Severin+Maramureș+Sălaj+Cluj+Bistrița-Năsăud")
                .Change("TUR", "Ottoman Sultanate", null, 3, 2.5, 90, 70, "TUR@25.5,36.5,34,42.2 TUR=Kırklareli+Edirne+Tekirdağ+Çanakkale BGR@22,41,29,42.75 MKD GRC")
                .Change("BYZ", land: "TUR=Istanbul GRC=Peloponnese+Thessalia")
                .Change("KAR", land: "TUR=Konya+Karaman+Aksaray+Niğde+Nevşehir+Mersin+Antalya+Isparta+Burdur+Kayseri+Kırşehir+Afyonkarahisar")
                .Change("AKK", land: "TUR=Diyarbakır+Batman+Mardin+Şanlıurfa+Sivas+Tokat+Amasya+Yozgat")
                .Change("UZB", "Timurid Empire", null, 12, 8, 200, 96, "UZB TJK TKM AFG IRN AZE ARM KGZ@69,39,75,41.5 KAZ=Turkistan+Jambyl")
                .Change("IRN", "Jalayirids", "draw:h 2B6CB0;moon FFFFFF .5 .5 .26 2B6CB0", 2, 1.2, 30, 46, "IRQ KWT IRN=Khuzestan+Ilam")
                .Add("BGR", "Bulgarian Tsardoms", "draw:h FFFFFF 2F6B4F B5121B", 0.5, 0.3, 12, 40, "BGR@22,42.75,29,44.3")
                .Add("MUZ", "Muzaffarids of Fars", "draw:h 7A1020;disc F2C14E .5 .5 .22", 1.5, 0.8, 25, 44, "IRN=Fars+Kerman+Yazd+Bushehr+Hormozgan+Kohgiluyeh_and_Boyer-Ahmad")
                .Add("QQY", "Qara Qoyunlu", "draw:h 111111;disc F2C14E .5 .5 .24", 0.6, 0.3, 20, 48, "TUR=Van+Hakkâri+Ağrı+Bitlis+Muş+Erzurum+Kars+Iğdır")
                .Change("MGH", land: "KGZ KAZ=East_Kazakhstan+Almaty+Pavlodar")
                .More("MGH", "CHN=Xinjiang")
                .Change("MNG", "Northern Yuan", strength: 50)
                .Change("KOR", "Goryeo").Change("JPN", "Muromachi Japan")
                .Change("CMP", land: "VNM@104,10.5,110,16.2")
                .Change("IDN", "Majapahit Empire", people: 6, money: 3, army: 40, strength: 48)
                .Change("EGY", land: "EGY SYR LBN ISR PSX JOR LBY@19,20,27,34 TUR=Hatay+Adana+Osmaniye+Kahramanmaraş+Gaziantep+Kilis")
                .Change("SAU", land: "SAU QAT BHR")
                .Change("MLW", "Rajput Kingdoms", land: "IND=Rajasthan")
                .Change("IND", "Delhi Sultanate", null, 30, 12, 120, 44)
                .Change("ORI", "Eastern Ganga Kingdom")
                .Change("YEM", "Rasulid Yemen").Change("ADL", "Ifat Sultanate").Change("SDN", "Makuria and Alodia")
                .Change("MLI", land: "MLI MRT SEN GMB GIN NER@0,12,4,18")
                .Change("ZWE", "Great Zimbabwe");
            return era;
        }

        /// <summary>The year 1187: Salah al-Din turns against the Crusader kingdoms.</summary>
        public static Era Of1187()
        {
            var era = Of1219();
            era.Year = 1187;
            era.Month = 1;
            era.Title = "The sultan and the Crusaders";
            era.PeopleShare = 0.044;
            era.Friends = new[] { "CRU ANT", "EGY ZNG", "DEU SIC" };
            era.Wars = new[] { (5, "EGY", "CRU"), (17, "EGY", "ANT") };
            era.Drop("MNC").Drop("LAT").Drop("EPR").Drop("NCA").Drop("TRB").Drop("JIN")
                .Change("MNG", "Mongol Tribes", "draw:h 2B6CB0 F3E3C3", 1, 0.4, 40, 50, "MNG RUS=Republic_of_Buryatia+Zabaykalsky_Krai")
                .Change("UZB", "Khwarazm", null, 4, 2.5, 70, 56, "UZB TKM IRN KAZ=Kyzylorda+Mangystau+Baikonur")
                .Change("IND", "Rajput Kingdoms", "draw:h F28C28;disc FFFFFF .5 .5 .22", 35, 14, 140, 52, "IND BGD")
                .Change("EGY", "Ayyubid Sultanate", null, 6, 4.4, 75, 90, "EGY SYR JOR YEM " + Cyrenaica + " TUR=Diyarbakır+Mardin+Şanlıurfa+Batman+Siirt")
                .Change("CRU", "Kingdom of Jerusalem", "draw:h FFFFFF;cross F2C14E .5 .16", 0.6, 0.5, 40, 64, "ISR PSX LBN=South+Nabatieh JOR=Madaba+Karak+Tafilah+Aqaba+Balqa+Irbid+Ajloun+Jerash")
                .Change("SAU", land: "SAU QAT BHR")
                .Change("GBR", "Angevin Empire", null, 6, 4, 50, 62, "GBR IRL IMN JEY GGY FRA@-5,42.6,1.3,49.9")
                .Change("VNC", land: "ITA=Venice+Treviso+Padua+Rovigo HRV=Istria")
                .Change("LVA", "Baltic Tribes", "")
                .More("LVA", "EST")
                .Change("JPN", "Kamakura Japan")
                .Add("JIN", "Jin Dynasty", "draw:h D6A51E;disc 111111 .5 .5 .22", 45, 24, 400, 62, "CHN=Henan+Shaanxi+Shandong+Shanxi+Hebei+Inner_Mongolia+Beijing+Tianjin+Liaoning+Jilin+Heilongjiang RUS=Primorsky_Krai")
                .More("XIX", "CHN=Ningxia+Gansu")
                .Add("KHI", "Kara Khitai", "draw:h 3B6EA8;disc F2C14E .5 .5 .22", 3, 1.5, 70, 54, "CHN=Xinjiang KGZ KAZ=East_Kazakhstan+Almaty+Jambyl+Turkistan UZB=Fergana+Andijan+Namangan+Tashkent+Samarqand+Sirdaryo+Jizzakh+Qashqadaryo+Surxondaryo TJK")
                .More("SIB", "RUS=Altai_Republic+Tuva_Republic+Republic_of_Khakassia")
                .Add("SEL", "Seljuks of Iran", "draw:h 3B6EA8;moon F2C14E .5 .5 .26 3B6EA8", 4, 2.4, 60, 46, "IRN=Tehran+Alborz+Qazvin+Zanjan+Hamadan+Markazi+Qom+Isfahan+Semnan+Mazandaran+Gilan+Lorestan+Kermanshah+Kurdistan+Yazd+Chaharmahal_and_Bakhtiari")
                .Add("FRS", "Salghurids of Fars", "draw:h 7A1020;disc F2C14E .5 .5 .22", 1.5, 0.8, 25, 44, "IRN=Fars+Bushehr+Kohgiluyeh_and_Boyer-Ahmad+Kerman+Hormozgan")
                .Add("GHR", "Ghurid Empire", "draw:h 7A1020;star F2C14E .5 .5 .28", 9, 4.5, 110, 62, "AFG PAK IRN=South_Khorasan+Sistan_and_Baluchestan")
                .Add("SEN", "Sena Kingdom", "draw:h F2C14E;disc B5121B .5 .5 .22", 14, 5, 60, 44, "IND=West_Bengal+Bihar+Jharkhand BGD")
                .Add("ZNG", "Zengids of Mosul", "draw:h 3B6EA8 F2C14E", 1.2, 0.8, 20, 48, "IRQ=Nineveh+Duhok+Erbil+Kirkuk+Sulaymaniyah")
                .Add("ANT", "Antioch and Tripoli", "draw:h B5121B;cross F2C14E .5 .14", 0.35, 0.3, 25, 60, "LBN=North+Mount_Lebanon+Beirut+Beqaa SYR=Tartus+Latakia TUR=Hatay")
                .Add("CIL", "Armenian Cilicia", "draw:h B5121B F2C14E", 0.4, 0.3, 10, 48, "TUR=Adana+Mersin+Osmaniye")
                .Add("BYZ", "Byzantine Empire", Rome, 10, 8, 120, 56, "GRC TUR=Istanbul+Çanakkale+Kırklareli+Edirne+Tekirdağ+Bursa+Balıkesir+İzmir+Aydın+Manisa+Bilecik+Yalova+Kocaeli+Sakarya+Muğla+Denizli+Uşak+Antalya+Trabzon+Rize+Giresun+Artvin ALB MKD BGR@22,41,28.6,42.7 CYP CYN");
            return era;
        }

        /// <summary>The year 218 BC: Hannibal leaves Spain for Italy.</summary>
        public static Era Of218BC()
        {
            var era = Of334BC();
            era.Year = -218;
            era.Title = "Elephants over the Alps";
            era.PeopleShare = 0.02;
            era.MoneyPerMillion = 350;
            era.Friends = new[] { "CAR GAU", "ITA SIC" };
            era.Wars = new[] { (4, "CAR", "ESP"), (9, "CAR", "ITA") };
            era.Drop("SAM").Drop("ETR").Drop("KLG").Drop("DEC").Drop("PAK").Drop("CHU").Drop("WEI").Drop("QIS").Drop("YAN").Drop("SHU")
                .Change("MEX", "Olmec and Zapotec Cities")
                .Change("ITA", "Roman Republic", null, 4, 3.5, 230, 70, "ITA SMR VAT FRA=Haute-Corse+Corse-du-Sud")
                .Change("SIC", "Syracuse", land: "ITA=Syracuse")
                .Change("CAR", "Carthage", null, 4, 4, 90, 92, "TUN MLT " + NorthAlgeria + " " + WestLibya + " ESP@-7.5,36,0.8,41.0 ESP=Balearic_Islands+Ceuta+Melilla GIB")
                .Change("ESP", "Iberian Tribes", null, 2, 0, 60, 52, Iberia)
                .Change("MKD", "Kingdom of Macedon", null, 2, 1.5, 30, 64, "MKD GRC=Centre_Macedonia+West_Macedonia+East_Macedonia_and_Thrace+Thessalia+Mount_Athos BGR@22,41,24.5,42.6")
                .Change("IRN", "Seleucid Empire", "draw:h 1F3A93;star F2C14E .5 .5 .4", 14, 10, 140, 60, "IRN IRQ KWT SYR TUR")
                .Change("IND", "Maurya Empire", "draw:h 2F6B4F;disc F2C14E .5 .5 .26", 45, 20, 400, 56, "IND BGD PAK NPL KAS AFG=Kandahar+Helmand+Zabul+Kabul+Nangarhar")
                .Change("QIN", "Qin Empire", null, 20, 10, 600, 72, "CHN=Shaanxi+Gansu+Ningxia+Shanxi+Henan+Hebei+Shandong+Beijing+Tianjin+Liaoning+Hubei+Hunan+Anhui+Jiangxi+Jiangsu+Shanghai+Zhejiang+Fujian+Sichuan+Chongqing+Guizhou")
                .Change("YUE", "Baiyue Peoples", land: "CHN=Guangdong+Guangxi+Hainan+Paracel_Islands HKG MAC VNM")
                .Change("MNG", "Xiongnu", strength: 56)
                .Add("DIA", "Dian Kingdom", "draw:h 2F6B4F;disc F2C14E .5 .5 .2", 1, 0.3, 15, 40, "CHN=Yunnan")
                .Add("GAU", "Gauls of the Po", "draw:h 2F6B4F;disc F2C14E .3 .5 .14;disc F2C14E .7 .5 .14", 1, 0.4, 45, 50, "ITA@6.5,44.4,12.4,46.6")
                .Add("GRC", "Greek Leagues", "draw:h 3B6EA8;disc FFFFFF .5 .5 .22", 1.5, 1.4, 30, 50, "GRC=Peloponnese+Attica+Central_Greece+West_Greece+South_Aegean+North_Aegean+Crete")
                .Add("TUR", "Pergamon and Bithynia", "draw:h 7A1020;disc F2C14E .5 .5 .2", 3, 2.4, 40, 52, "TUR@25.5,36,32,42.2 TUR=Kastamonu+Sinop+Samsun+Çorum+Amasya+Tokat+Ordu+Giresun+Trabzon+Rize+Artvin")
                .Add("ARM", "Kingdom of Armenia", "draw:h B5121B;star F2C14E .5 .5 .28", 1, 0.5, 25, 46, "ARM AZE TUR=Erzurum+Kars+Ardahan+Iğdır+Ağrı+Van+Muş+Bitlis")
                .Add("TKM", "Parthia", "draw:h F2C14E;disc 7A1020 .5 .5 .22", 1, 0.5, 35, 56, "TKM IRN=North_Khorasan+Razavi_Khorasan+Golestan")
                .Add("AFG", "Greco-Bactria", "draw:h 2B6CB0;star F2C14E .5 .5 .3", 2, 1.2, 40, 56, "AFG UZB TJK")
                .More("IND", "AFG=Kandahar+Helmand+Zabul+Kabul+Nangarhar")
                .Add("TRC", "Thracian Tribes", "draw:h 7A1020 F2C14E", 1, 0, 30, 44, "BGR " + TurkishThrace)
                .More("MKD", "BGR@22,41,24.5,42.6")
                .Add("EGY", "Ptolemaic Egypt", "draw:h FFFFFF;star 1F3A93 .5 .5 .3", 6, 6, 80, 56, "EGY LBN ISR PSX JOR CYP CYN " + Cyrenaica + " TUR=Antalya+Mersin");
            return era;
        }

        /// <summary>The year 550 BC: Cyrus has beaten the Medes.</summary>
        public static Era Of550BC()
        {
            var era = Of334BC();
            era.Year = -550;
            era.Title = "The king of kings";
            era.PeopleShare = 0.016;
            era.MoneyPerMillion = 320;
            era.Friends = new[] { "LYD EGY BAB GRC" };
            era.Wars = new[] { (37, "IRN", "LYD"), (139, "IRN", "BAB") };
            era.Drop("MKD").Drop("EPI")
                .Change("SAM", "Italic Peoples", land: "ITA SMR")
                .Change("MEX", "Olmec Cities").Change("PER", "Chavin Culture")
                .Change("ITA", "Roman Kingdom", "draw:h B5121B;disc F2C14E .5 .5 .16", 0.3, 0.2, 8, 50, "ITA=Rome VAT")
                .Change("ETR", "Etruscan Cities", null, 1.5, 1.2, 30, 54, "ITA=Florence+Siena+Pisa+Livorno+Grosseto+Arezzo+Prato+Pistoia+Lucca+Massa-Carrara+Perugia+Terni+Viterbo+La_Spezia+Bologna+Modena+Reggio_Emilia+Parma+Ferrara+Mantua+Latina+Frosinone+Caserta+Naples+Salerno")
                .Change("SIC", "Greek Cities of Sicily", land: "ITA=Syracuse+Catania+Messina+Agrigento+Ragusa+Enna+Caltanissetta")
                .Change("CAR", land: "TUN MLT " + NorthAlgeria + " " + WestLibya + " ITA=Trapani+Palermo ITA=Cagliari+Carbonia-Iglesias+Medio_Campidano ESP=Balearic_Islands")
                .Change("IRN", "Persian Empire", "draw:h 7A1020;disc F2C14E .5 .5 .26;star 7A1020 .5 .5 .2", 6, 4, 150, 92, "IRN AZE ARM TKM TUR@34.6,36.9,45,42.2")
                .Change("IND", "The Sixteen Great Kingdoms", "draw:h F28C28 FFFFFF", 20, 8, 150, 48, "IND BGD")
                .Change("PAK", "Gandhara and the Indus Kingdoms", land: "PAK KAS IND=Punjab+Jammu_and_Kashmir+Ladakh+Himachal_Pradesh+Chandigarh")
                .Change("LKA", "Sinhala Kingdom")
                .Change("WEI", "State of Jin", land: "CHN=Shanxi+Hebei")
                .Change("CHU", land: "CHN=Hubei+Hunan+Anhui+Jiangxi")
                .Change("YUE", "State of Yue and the Yue Peoples")
                .Change("JPN", "Jomon and Yayoi Peoples")
                .Change("ETH", "Kingdom of D'mt")
                .Change("SRM", "Sauromatae").Change("KAZ", "Massagetae and Saka")
                .Add("TRT", "Tartessos", "draw:h F2C14E 7A1020", 0.4, 0.4, 10, 44, "ESP=Huelva+Seville+Cádiz+Córdoba")
                .Add("MGD", "Magadha", "draw:h 2F6B4F;disc F2C14E .5 .5 .24", 6, 3, 80, 58, "IND=Bihar+Jharkhand")
                .Add("WUU", "State of Wu", "draw:h 2B7A78;disc FFFFFF .5 .5 .22", 2.5, 1.2, 40, 56, "CHN=Jiangsu+Shanghai")
                .Add("ZHO", "Zhou King and the Small States", "draw:h F2C14E;disc B5121B .5 .5 .22", 6, 3, 60, 44, "CHN=Henan")
                .Add("TRC", "Thracian Tribes", "draw:h 7A1020 F2C14E", 1, 0, 30, 44, "BGR " + TurkishThrace)
                .Add("GRC", "Greek City-States", "draw:h 3B6EA8;disc FFFFFF .5 .5 .22", 2, 1.8, 50, 58, "GRC MKD ALB")
                .Add("LYD", "Lydia", "draw:h F2C14E;disc 7A1020 .5 .5 .22", 2, 2.6, 60, 60, "TUR@25.5,35.8,34.6,42.2 TUR=Istanbul")
                .Add("CIL", "Cilicia", "draw:h B5482A F2C14E", 0.5, 0.3, 12, 44, "TUR=Adana+Mersin+Osmaniye")
                .Add("BAB", "Babylon", "draw:h 1F3A93;star F2C14E .5 .5 .3", 4, 4, 100, 58, "IRQ KWT SYR LBN ISR PSX JOR SAU=Tabuk+Al-Jowf+Ha'il TUR=Hatay+Gaziantep+Kilis+Şanlıurfa+Mardin")
                .Add("EGY", "Egypt of the Pharaohs", "draw:h F2C14E;disc 1F3A93 .5 .5 .22", 3.5, 3, 60, 54, "EGY CYP CYN " + Cyrenaica)
                .Add("AFG", "Bactria", "draw:h 2B6CB0;disc F2C14E .5 .5 .22", 1.5, 0.6, 40, 50, "AFG UZB TJK TKM@60,35,66,40");
            return era;
        }

        /// <summary>The year 1568: Oda Nobunaga marches on Kyoto. Japan is split between many clans.</summary>
        public static Era Of1568()
        {
            var era = History.Of1568World();
            era.Title = "The unifier of Japan";
            era.Friends = new[] { "ODA TOK", "TAK HOJ", "ESP AUT", "TUR CRM" };
            era.Wars = new[] { (8, "ODA", "MIY"), (30, "ODA", "ASA"), (44, "ODA", "TAK"), (100, "ODA", "MOR") };
            era.Change("JPN", "Clans of the North", "draw:h FFFFFF;disc 2B6CB0 .5 .5 .24", 3, 1.6, 50, 50, "JPN")
                .Add("ODA", "Oda Clan", "draw:h F2C14E;disc 111111 .5 .5 .26;disc F2C14E .5 .5 .12", 2, 1.4, 60, 92, "JPN=Aichi_Prefecture+Gifu_Prefecture")
                .Add("TOK", "Tokugawa Clan", "draw:h FFFFFF;disc 111111 .5 .5 .24;disc FFFFFF .5 .5 .16", 0.5, 0.3, 12, 64, "JPN=Shizuoka_Prefecture")
                .Add("TAK", "Takeda Clan", "draw:h B5121B;disc 111111 .5 .5 .24", 1.2, 0.8, 45, 72, "JPN=Yamanashi_Prefecture+Nagano_Prefecture")
                .Add("HOJ", "Hōjō Clan", "draw:h FFFFFF;disc 111111 .38 .5 .12;disc 111111 .62 .5 .12", 1.5, 1, 35, 62, "JPN=Kanagawa_Prefecture+Tokyo+Saitama_Prefecture+Gunma_Prefecture+Chiba_Prefecture")
                .Add("UES", "Uesugi Clan", "draw:h 1F3A93;disc FFFFFF .5 .5 .22", 1, 0.6, 30, 70, "JPN=Niigata_Prefecture+Toyama_Prefecture")
                .Add("ASA", "Asakura and Azai Clans", "draw:h FFFFFF;disc 2F6B4F .5 .5 .22", 0.8, 0.6, 25, 56, "JPN=Fukui_Prefecture+Shiga_Prefecture")
                .Add("IKK", "Ikko Monks", "draw:h F28C28;disc FFFFFF .5 .5 .2", 0.6, 0.4, 30, 58, "JPN=Ishikawa_Prefecture")
                .Add("MIY", "Miyoshi Clan", "draw:h 7A1020;disc F2C14E .5 .5 .22", 1.8, 1.4, 35, 52, "JPN=Kyōto_Prefecture+Ōsaka_Prefecture+Nara_Prefecture+Hyōgo_Prefecture+Wakayama_Prefecture+Tokushima_Prefecture+Kagawa_Prefecture+Mie_Prefecture")
                .Add("MOR", "Mōri Clan", "draw:h FFFFFF;disc 111111 .5 .62 .14;bar 111111 .28 .08", 1.8, 1.2, 60, 70, "JPN=Hiroshima_Prefecture+Yamaguchi_Prefecture+Shimane_Prefecture+Tottori_Prefecture+Okayama_Prefecture")
                .Add("CHS", "Chōsokabe Clan", "draw:h 111111;disc FFFFFF .5 .5 .2", 0.5, 0.3, 15, 56, "JPN=Kōchi_Prefecture+Ehime_Prefecture")
                .Add("OTM", "Ōtomo Clan", "draw:h 2B6CB0;disc FFFFFF .5 .5 .2", 1.2, 0.8, 30, 56, "JPN=Ōita_Prefecture+Fukuoka_Prefecture+Saga_Prefecture+Nagasaki_Prefecture+Kumamoto_Prefecture")
                .Add("SHM", "Shimazu Clan", "draw:h FFFFFF;cross 111111 .5 .12", 0.6, 0.4, 25, 64, "JPN=Kagoshima_Prefecture+Miyazaki_Prefecture")
                .Add("AIN", "Ainu Lands", "draw:h 2B6CB0 FFFFFF", 0.05, 0, 2, 28, "JPN=Hokkaidō RUS=Sakhalin")
                .More("RYU", "JPN=Okinawa_Prefecture");
            return era;
        }
    }
}
